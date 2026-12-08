package app.agentstray.launcher;

import com.intellij.ide.impl.ProjectUtil;
import com.intellij.openapi.application.ApplicationManager;
import com.intellij.openapi.diagnostic.Logger;
import com.intellij.openapi.project.Project;

import java.lang.reflect.Method;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The agents' terminal tabs, through the terminal plugin's API by reflection, as its API differs between releases:
 * the tab builder of the reworked terminal (2025.3 and later: command, folder, name, closed when the process ends),
 * else the classic manager's session with a command (closed by a termination callback). Called on the UI thread.
 */
final class TerminalTabs {
    private static final Logger LOG = Logger.getInstance(TerminalTabs.class);
    private static final String TABS_MANAGER = "com.intellij.terminal.frontend.toolwindow.TerminalToolWindowTabsManager";
    private static final String TAB_BUILDER = "com.intellij.terminal.frontend.toolwindow.TerminalToolWindowTabBuilder";
    private static final String TAB = "com.intellij.terminal.frontend.toolwindow.TerminalToolWindowTab";
    private static final String CLASSIC_MANAGER = "org.jetbrains.plugins.terminal.TerminalToolWindowManager";

    /** The launches this IDE runs: their project and their tab's content. */
    private final Map<String, Opened> launches = new ConcurrentHashMap<>();

    boolean runs(String id) {
        return id != null && launches.containsKey(id);
    }

    void open(Project project, LaunchRequest request) {
        Object content;
        try {
            content = openWithTabBuilder(project, request);
        } catch (ReflectiveOperationException | RuntimeException error) {
            LOG.info("Agents Tray: no reworked terminal API, the classic one opens the tab (" + error + ")");
            content = null;
        }
        if (content == null) content = openClassic(project, request);
        launches.put(request.id, new Opened(project, content));
        LOG.info("Agents Tray: launch " + request.id + " runs in " + project.getName());
    }

    void focus(String id) {
        Opened opened = launches.get(id);
        if (opened == null || opened.project.isDisposed()) return;

        ProjectUtil.focusProjectWindow(opened.project, true);
        try {
            if (opened.content != null) {
                Class<?> contentType = type("com.intellij.ui.content.Content");
                Object manager = contentType.getMethod("getManager").invoke(opened.content);
                if (manager == null) {
                    launches.remove(id); // the tab was closed
                    return;
                }
                type("com.intellij.ui.content.ContentManager")
                        .getMethod("setSelectedContent", contentType, boolean.class)
                        .invoke(manager, opened.content, true);
            }
            Class<?> windows = type("com.intellij.openapi.wm.ToolWindowManager");
            Object manager = windows.getMethod("getInstance", Project.class).invoke(null, opened.project);
            Object window = windows.getMethod("getToolWindow", String.class).invoke(manager, "Terminal");
            if (window != null) type("com.intellij.openapi.wm.ToolWindow").getMethod("activate", Runnable.class)
                    .invoke(window, (Object) null);
        } catch (ReflectiveOperationException | RuntimeException error) {
            LOG.warn("Agents Tray: the agent's tab could not be shown", error);
        }
    }

    /** The reworked terminal's tab; null when this IDE has no such API. */
    private static Object openWithTabBuilder(Project project, LaunchRequest request) throws ReflectiveOperationException {
        Class<?> managerType = optionalType(TABS_MANAGER);
        if (managerType == null) return null;

        Class<?> builderType = type(TAB_BUILDER);
        Object manager = managerType.getMethod("getInstance", Project.class).invoke(null, project);
        Object builder = managerType.getMethod("createTabBuilder").invoke(manager);
        builder = builderType.getMethod("shellCommand", List.class).invoke(builder, request.command);
        builder = builderType.getMethod("workingDirectory", String.class).invoke(builder, request.folder);
        builder = builderType.getMethod("tabName", String.class).invoke(builder, title(request));
        builder = builderType.getMethod("requestFocus", boolean.class).invoke(builder, true);
        builder = builderType.getMethod("closeOnProcessTermination", boolean.class).invoke(builder, true);
        Object tab = builderType.getMethod("createTab").invoke(builder);
        return type(TAB).getMethod("getContent").invoke(tab);
    }

    /** The classic manager's session running the command; its tab closes when the process ends. */
    private static Object openClassic(Project project, LaunchRequest request) {
        try {
            Class<?> managerType = type(CLASSIC_MANAGER);
            Object manager = managerType.getMethod("getInstance", Project.class).invoke(null, project);
            Object widget = managerType
                    .getMethod("createNewSession", String.class, String.class, List.class, boolean.class, boolean.class)
                    .invoke(manager, request.folder, title(request), request.command, true, false);
            Object content = contentOf(managerType, manager, widget);
            closeWhenDone(managerType, manager, widget, content);
            return content;
        } catch (ReflectiveOperationException error) {
            throw new IllegalStateException("The terminal plugin has neither API this plugin knows", error);
        }
    }

    private static Object contentOf(Class<?> managerType, Object manager, Object widget)
            throws ReflectiveOperationException {
        Object window = managerType.getMethod("getToolWindow").invoke(manager);
        if (window == null) return null;

        Object contents = type("com.intellij.ui.content.ContentManager").getMethod("getContents")
                .invoke(type("com.intellij.openapi.wm.ToolWindow").getMethod("getContentManager").invoke(window));
        Method widgetOf = managerType.getMethod("findWidgetByContent", type("com.intellij.ui.content.Content"));
        for (Object content : (Object[]) contents) if (widgetOf.invoke(null, content) == widget) return content;
        return null;
    }

    private static void closeWhenDone(Class<?> managerType, Object manager, Object widget, Object content)
            throws ReflectiveOperationException {
        if (content == null) return;

        Class<?> disposableType = type("com.intellij.openapi.Disposable");
        Object disposable = type("com.intellij.openapi.util.Disposer").getMethod("newDisposable").invoke(null);
        Method close = managerType.getMethod("closeTab", type("com.intellij.ui.content.Content"));
        Runnable onEnd = () -> ApplicationManager.getApplication().invokeLater(() -> {
            try {
                close.invoke(manager, content);
            } catch (ReflectiveOperationException | RuntimeException error) {
                LOG.warn("Agents Tray: the ended agent's tab stays", error);
            }
        });
        type("com.intellij.terminal.ui.TerminalWidget").getMethod("addTerminationCallback", Runnable.class, disposableType)
                .invoke(widget, onEnd, disposable);
    }

    private static String title(LaunchRequest request) {
        return request.title == null || request.title.isBlank() ? "Agent" : request.title;
    }

    private static Class<?> type(String name) throws ClassNotFoundException {
        Class<?> found = optionalType(name);
        if (found == null) throw new ClassNotFoundException(name);
        return found;
    }

    /** The class from this plugin's loader, else the terminal plugin's (its content modules have loaders of their own). */
    private static Class<?> optionalType(String name) {
        for (ClassLoader loader : loaders()) {
            if (loader == null) continue;
            try {
                return Class.forName(name, true, loader);
            } catch (ClassNotFoundException | LinkageError ignored) {
                // try the next loader
            }
        }
        return null;
    }

    private static ClassLoader[] loaders() {
        ClassLoader own = TerminalTabs.class.getClassLoader();
        ClassLoader terminal = null;
        try {
            terminal = Class.forName(CLASSIC_MANAGER, false, own).getClassLoader();
        } catch (ClassNotFoundException | LinkageError ignored) {
            // no terminal plugin: nothing opens
        }
        return new ClassLoader[] {own, terminal, Thread.currentThread().getContextClassLoader()};
    }

    private record Opened(Project project, Object content) {
    }
}
