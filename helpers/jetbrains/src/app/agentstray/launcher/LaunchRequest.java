package app.agentstray.launcher;

import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.time.format.DateTimeParseException;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;

/** A launch request of the tray (docs/protocol/ide-helpers.md): which window, which tab, which command. */
final class LaunchRequest {
    static final int CONTRACT = 1;

    private static final Set<String> CLI_NAMES = Set.of("agents-tray-cli", "agents-tray-cli.exe");

    final int version;
    final String id;
    final String app;
    final String folder;
    final String title;
    final List<String> command;
    final Instant created;

    private LaunchRequest(int version, String id, String app, String folder, String title, List<String> command,
                          Instant created) {
        this.version = version;
        this.id = id;
        this.app = app;
        this.folder = folder;
        this.title = title;
        this.command = command;
        this.created = created;
    }

    /** The request in a file's text (a focus request has no command: an empty one); null when it is not one. */
    static LaunchRequest parse(String text) {
        Map<String, Object> json = MiniJson.object(text);
        if (json == null || !(json.get("version") instanceof Double version)) return null;

        List<String> command = new ArrayList<>();
        if (json.get("command") instanceof List<?> parts) {
            for (Object part : parts) {
                if (!(part instanceof String value)) return null;
                command.add(value);
            }
        }
        return new LaunchRequest(version.intValue(), string(json, "id"), string(json, "app"), string(json, "folder"),
                string(json, "title"), List.copyOf(command), instant(string(json, "created")));
    }

    /** Old requests are the tray's own business (it withdraws them after a minute): left alone here. */
    boolean isFresh(Duration maxAge) {
        return created != null && Duration.between(created, Instant.now()).compareTo(maxAge) <= 0;
    }

    /** Only the tray's own CLI with run: a request file cannot make the IDE run anything else. */
    boolean isTrayRun() {
        if (command.size() < 2 || !"run".equals(command.get(1))) return false;
        try {
            Path program = Path.of(command.get(0));
            return program.isAbsolute()
                    && CLI_NAMES.contains(program.getFileName().toString().toLowerCase(Locale.ROOT));
        } catch (RuntimeException error) {
            return false;
        }
    }

    private static String string(Map<String, Object> json, String name) {
        return json.get(name) instanceof String value ? value : null;
    }

    private static Instant instant(String text) {
        try {
            return text == null ? null : Instant.parse(text);
        } catch (DateTimeParseException error) {
            return null;
        }
    }
}
