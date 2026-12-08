package app.agentstray.launcher;

import com.intellij.openapi.application.ApplicationInfo;
import com.intellij.openapi.application.ApplicationManager;
import com.intellij.openapi.diagnostic.Logger;
import com.intellij.openapi.project.Project;
import com.intellij.openapi.project.ProjectManager;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.DirectoryStream;
import java.nio.file.Files;
import java.nio.file.NoSuchFileException;
import java.nio.file.Path;
import java.time.Duration;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.ScheduledFuture;
import java.util.concurrent.TimeUnit;

/**
 * Looks at the tray's request folders every second (docs/protocol/ide-helpers.md): a request for this IDE whose folder
 * is an open project is claimed (renamed), and its terminal tab opened on the UI thread; a focus request of a launch
 * this IDE runs shows that tab and brings the project's window forward.
 */
final class RequestWatcher {
    private static final Logger LOG = Logger.getInstance(RequestWatcher.class);
    private static final RequestWatcher INSTANCE = new RequestWatcher();
    private static final Duration REQUEST_MAX_AGE = Duration.ofMinutes(3);
    private static final Duration FOCUS_MAX_AGE = Duration.ofSeconds(10);

    private final TerminalTabs tabs = new TerminalTabs();
    private ScheduledExecutorService executor;
    private ScheduledFuture<?> task;
    private String appId;
    private Path ideFolder;

    private RequestWatcher() {
    }

    static RequestWatcher instance() {
        return INSTANCE;
    }

    synchronized void start() {
        if (task != null) return;
        appId = TrayFolders.appId(ApplicationInfo.getInstance().getBuild().getProductCode());
        ideFolder = TrayFolders.dataFolder().resolve("ide");
        executor = Executors.newSingleThreadScheduledExecutor(runnable -> {
            Thread thread = new Thread(runnable, "Agents Tray launch requests");
            thread.setDaemon(true);
            return thread;
        });
        task = executor.scheduleWithFixedDelay(this::tick, 1, 1, TimeUnit.SECONDS);
        LOG.info("Agents Tray: watching " + ideFolder + " as " + appId);
    }

    synchronized void stop() {
        if (task == null) return;
        task.cancel(false);
        executor.shutdownNow();
        task = null;
        executor = null;
    }

    private void tick() {
        try {
            takeRequests(ideFolder.resolve("requests"));
            takeFocus(ideFolder.resolve("focus"));
        } catch (RuntimeException error) {
            LOG.warn("Agents Tray: a pass over the requests failed", error);
        }
    }

    private void takeRequests(Path folder) {
        for (Path file : jsonFiles(folder)) {
            LaunchRequest request = LaunchRequest.parse(read(file));
            if (request == null || request.version > LaunchRequest.CONTRACT || !appId.equals(request.app)) continue;
            if (!request.isFresh(REQUEST_MAX_AGE)) continue;

            Project project = openProject(request.folder);
            if (project == null) continue; // not open (yet): the IDE is opening it, the next pass looks again
            if (!request.isTrayRun()) {
                LOG.warn("Agents Tray: skipped a request that does not run the tray's CLI: " + file.getFileName());
                continue;
            }

            Path claimed = file.resolveSibling(file.getFileName().toString().replace(".json", ".claimed"));
            try {
                Files.move(file, claimed);
            } catch (IOException error) {
                continue; // another window or IDE took it
            }

            ApplicationManager.getApplication().invokeLater(() -> {
                try {
                    tabs.open(project, request);
                } catch (RuntimeException error) {
                    LOG.warn("Agents Tray: the agent's terminal did not open", error);
                } finally {
                    deleteQuietly(claimed);
                }
            });
        }
    }

    private void takeFocus(Path folder) {
        for (Path file : jsonFiles(folder)) {
            LaunchRequest focus = LaunchRequest.parse(read(file));
            if (focus == null) continue;
            if (!focus.isFresh(FOCUS_MAX_AGE)) {
                deleteQuietly(file);
                continue;
            }
            if (!tabs.runs(focus.id)) continue; // another IDE's launch

            deleteQuietly(file);
            ApplicationManager.getApplication().invokeLater(() -> tabs.focus(focus.id));
        }
    }

    private static Project openProject(String folder) {
        for (Project project : ProjectManager.getInstance().getOpenProjects()) {
            if (!project.isDisposed() && TrayFolders.samePath(project.getBasePath(), folder)) return project;
        }
        return null;
    }

    private static List<Path> jsonFiles(Path folder) {
        List<Path> files = new ArrayList<>();
        try (DirectoryStream<Path> stream = Files.newDirectoryStream(folder, "*.json")) {
            for (Path file : stream) files.add(file);
        } catch (NoSuchFileException error) {
            // nothing asked yet
        } catch (IOException error) {
            LOG.warn("Agents Tray: " + folder + " cannot be read", error);
        }
        return files;
    }

    private static String read(Path file) {
        try {
            return Files.readString(file, StandardCharsets.UTF_8);
        } catch (IOException error) {
            return null;
        }
    }

    private static void deleteQuietly(Path file) {
        try {
            Files.deleteIfExists(file);
        } catch (IOException error) {
            LOG.warn("Agents Tray: " + file + " stays", error);
        }
    }
}
