namespace AgentsTray.Protocol;

/// <summary>Why a backend call failed, as a client tells it.</summary>
public enum BackendErrorCode
{
    /// <summary>A file or the settings database could not be read or written (a change is not saved).</summary>
    Storage,

    /// <summary>A subscription's token could not be protected (DPAPI, the key ring).</summary>
    TokenProtection,

    /// <summary>A download (a version list) failed or was cut off.</summary>
    Network,

    /// <summary>The call named something the backend does not know (an install it no longer finds).</summary>
    InvalidArgument,

    /// <summary>Anything else; the message says what.</summary>
    Failed,

    /// <summary>The backend could not be reached, or went away before it answered.</summary>
    Unavailable
}
