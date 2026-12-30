package app.agentstoolkit.launcher.rpc

import app.agentstoolkit.launcher.HostOs
import app.agentstoolkit.launcher.TrayFolders
import java.nio.file.Path
import java.security.MessageDigest

/** Where the backend listens (docs/protocol/ide-helpers.md, "The channel"). */
sealed interface Endpoint {
    /** A Windows named pipe, `\\.\pipe\AgentsToolkit-<hex>`. */
    data class Pipe(val path: String) : Endpoint {
        override fun toString() = path
    }

    /** A Unix domain socket file, `<data>/backend/backend.sock`. */
    data class UnixSocket(val path: Path) : Endpoint {
        override fun toString() = path.toString()
    }

    companion object {
        /** The backend's folder in the tray's data folder: its lock and channel. */
        const val BACKEND_FOLDER = "backend"

        /** The backend's socket file on macOS and Linux (BackendProtocol.SocketName). */
        const val SOCKET_NAME = "backend.sock"

        private const val PIPE_FOLDER = "\\\\.\\pipe\\"
        private const val PIPE_PREFIX = "AgentsToolkit-"
        private const val HASH_BYTES = 8

        /** The backend's channel for the tray's data folder on [os]. */
        fun of(dataFolder: Path, os: HostOs): Endpoint {
            val backend = dataFolder.resolve(BACKEND_FOLDER)
            return when (os) {
                HostOs.WINDOWS -> Pipe(PIPE_FOLDER + pipeName(backend.toAbsolutePath().normalize().toString()))
                HostOs.MAC, HostOs.LINUX -> UnixSocket(backend.resolve(SOCKET_NAME))
            }
        }

        /**
         * The pipe's name for a folder's full path, as the backend's NamedPipeTransport.NameFor makes it: the path
         * without a trailing separator, upper-cased character by character (.NET's ToUpperInvariant: no "ß" -> "SS"),
         * hashed with SHA-256 over its UTF-8; the first 8 bytes in lower-case hex after "AgentsToolkit-".
         */
        fun pipeName(fullPath: String): String {
            val folder = upperInvariant(trimEndingSeparator(fullPath))
            val hash = MessageDigest.getInstance("SHA-256").digest(folder.toByteArray(Charsets.UTF_8))
            val parent = folder.substringBeforeLast('\\', "").substringAfterLast('\\')
            val prefix = if (parent == upperInvariant(TrayFolders.OLD_FOLDER)) TrayFolders.OLD_FOLDER + "-" else PIPE_PREFIX
            return prefix + hash.take(HASH_BYTES).joinToString("") { byte -> "%02x".format(byte.toInt() and 0xff) }
        }

        /** Path.TrimEndingDirectorySeparator: one trailing separator goes, unless the path is a root ("C:\", "\"). */
        private fun trimEndingSeparator(path: String): String {
            val root = path.length == 1 || (path.length == 3 && path[1] == ':')
            return if (!root && path.length > 1 && (path.endsWith('\\') || path.endsWith('/'))) path.dropLast(1) else path
        }

        private fun upperInvariant(text: String): String {
            val out = StringBuilder(text.length)
            var index = 0
            while (index < text.length) {
                val codePoint = text.codePointAt(index)
                out.appendCodePoint(Character.toUpperCase(codePoint))
                index += Character.charCount(codePoint)
            }
            return out.toString()
        }
    }
}
