package app.agentstray.launcher;

import java.nio.file.Path;
import java.util.Locale;
import java.util.Map;

/** The tray's data folder and this IDE's launch method code, as the tray's backend spells them. */
final class TrayFolders {
    /** product-info.json's productCode -> the tray's code (LaunchAppIds.JetBrains in the backend). */
    private static final Map<String, String> PRODUCTS = Map.ofEntries(
            Map.entry("RD", "rider"), Map.entry("IU", "idea"), Map.entry("IC", "idea"), Map.entry("IE", "idea"),
            Map.entry("WS", "webstorm"), Map.entry("PY", "pycharm"), Map.entry("PC", "pycharm"),
            Map.entry("PE", "pycharm"), Map.entry("CL", "clion"), Map.entry("GO", "goland"),
            Map.entry("PS", "phpstorm"), Map.entry("RM", "rubymine"), Map.entry("RR", "rustrover"),
            Map.entry("DB", "datagrip"), Map.entry("DS", "dataspell"), Map.entry("QA", "aqua"));

    private TrayFolders() {
    }

    static String appId(String productCode) {
        String code = productCode == null ? "" : productCode.trim().toUpperCase(Locale.ROOT);
        return PRODUCTS.getOrDefault(code, "jetbrains-" + code.toLowerCase(Locale.ROOT));
    }

    /** AGENTS_TRAY_DATA when the tray set it, else its place per OS (the backend's AppPaths). */
    static Path dataFolder() {
        String set = System.getenv("AGENTS_TRAY_DATA");
        if (set != null && !set.isEmpty()) return Path.of(set);

        Path home = Path.of(System.getProperty("user.home"));
        String os = System.getProperty("os.name", "").toLowerCase(Locale.ROOT);
        if (os.startsWith("windows")) {
            String local = System.getenv("LOCALAPPDATA");
            return (local != null && !local.isEmpty() ? Path.of(local) : home.resolve("AppData").resolve("Local"))
                    .resolve("AgentsTray");
        }
        if (os.startsWith("mac")) return home.resolve("Library").resolve("Application Support").resolve("AgentsTray");

        String xdg = System.getenv("XDG_DATA_HOME");
        Path data = xdg != null && Path.of(xdg).isAbsolute() ? Path.of(xdg) : home.resolve(".local").resolve("share");
        return data.resolve("AgentsTray");
    }

    /** Whether two folders are the same one (case aside on Windows and macOS). */
    static boolean samePath(String a, String b) {
        if (a == null || b == null) return false;
        String os = System.getProperty("os.name", "").toLowerCase(Locale.ROOT);
        String left = normalize(a);
        String right = normalize(b);
        return os.startsWith("windows") || os.startsWith("mac") ? left.equalsIgnoreCase(right) : left.equals(right);
    }

    private static String normalize(String path) {
        try {
            String text = Path.of(path).toAbsolutePath().normalize().toString();
            while (text.length() > 1 && (text.endsWith("/") || text.endsWith("\\"))) text = text.substring(0, text.length() - 1);
            return text;
        } catch (RuntimeException error) {
            return path;
        }
    }
}
