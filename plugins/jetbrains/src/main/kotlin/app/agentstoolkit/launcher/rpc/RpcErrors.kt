package app.agentstoolkit.launcher.rpc

import java.io.IOException
import kotlin.time.Duration

/**
 * A JSON-RPC error (docs/protocol/README.md, "Errors"): the other end's answer to a request, or the answer this end
 * gives. [kind] is `data.kind` of a refusal (code [REFUSED]): `invalidArgument`, `failed`, ...
 */
class RpcException(val code: Int, message: String, val kind: String? = null) : Exception(message) {
    companion object {
        /** The call was refused or failed; [kind] says why. */
        const val REFUSED = -32000
        const val PARSE_ERROR = -32700
        const val INVALID_REQUEST = -32600
        const val METHOD_NOT_FOUND = -32601
        const val INVALID_PARAMS = -32602
        const val INTERNAL_ERROR = -32603

        const val KIND_INVALID_ARGUMENT = "invalidArgument"

        fun invalidParams(message: String) = RpcException(INVALID_PARAMS, message)

        fun methodNotFound(method: String) = RpcException(METHOD_NOT_FOUND, "No such method: $method")
    }
}

/** The connection ended before the answer came, or was already closed. */
class RpcClosedException(message: String, cause: Throwable? = null) : IOException(message, cause)

/** The other end did not answer in time. */
class RpcTimeoutException(method: String, timeout: Duration) : IOException("No answer to $method in $timeout")
