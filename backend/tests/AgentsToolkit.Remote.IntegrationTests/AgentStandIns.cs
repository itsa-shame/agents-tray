namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     What stands in for the agents' CLIs on a test server (R4): small POSIX scripts that play the terminal side of what
///     the tray runs there — Claude Code's native launcher (<c>--version</c>, <c>install &lt;version&gt;</c>,
///     <c>auth login</c>, which prints its link, reads the pasted code and writes the sign-in into its folder), Codex (<c>login
///     --device-auth</c>, which prints its link and code and writes its sign-in), and <c>curl</c> serving Claude's
///     installer. No account and no network are involved. The e2e sandbox's emulators play the same parts with a hub
///     behind them (model calls, token exchanges), which these tests do not run.
/// </summary>
internal static class AgentStandIns
{
    public const string Home = "/home/agents-toolkit";

    /// <summary>Where the originals are kept, read-only for the service user.</summary>
    public const string Stash = "/opt/agents-toolkit-stand-ins";

    /// <summary>The plan the <c>auth login</c> stand-in signs a folder in with.</summary>
    public const string Plan = "Max";

    private const string Claude =
        """
        #!/bin/sh
        # Claude Code's native launcher, played: its version is the name of the file the link points at.
        set -e
        self=$(readlink -f "$0")
        case "$1" in
          --version) echo "$(basename "$self") (Claude Code)" ;;
          install)
            mkdir -p "$HOME/.local/share/claude/versions"
            cp "$self" "$HOME/.local/share/claude/versions/$2"
            chmod 755 "$HOME/.local/share/claude/versions/$2"
            ln -sfn "$HOME/.local/share/claude/versions/$2" "$HOME/.local/bin/claude"
            echo "Claude Code $2 installed" ;;
          auth)
            # The sign-in into the folder Claude Code runs on (CLAUDE_CONFIG_DIR, else ~/.claude): its link, the code
            # pasted, then the account in .claude.json, where the tray reads the plan.
            [ "$2" = login ] || { echo "stand-in claude: $*"; exit 0; }
            echo "Browser didn't open? Use the url below to sign in:"
            echo "https://claude.ai/oauth/authorize?code=true&client_id=stand-in"
            printf 'Paste code here if prompted > '
            read code
            echo
            folder=${CLAUDE_CONFIG_DIR:-$HOME/.claude}
            mkdir -p "$folder"
            printf '{"oauthAccount":{"emailAddress":"user@example.com","planDisplayName":"Max"}}' > "$folder/.claude.json"
            echo "Login successful." ;;
          "")
            # A session (R5): the session file the server's scan reads, then a prompt that answers each line typed.
            # "write <name>" plays a turn (R6): busy, the file made in the folder, idle again.
            file="$HOME/.claude/sessions/$$.json"
            id="$(cat /proc/sys/kernel/random/uuid)"
            started="$(date +%s%3N)"
            mkdir -p "$HOME/.claude/sessions"
            state() {
              printf '{"pid":%s,"sessionId":"%s","cwd":"%s","startedAt":%s,"status":"%s"}' "$$" "$id" "$PWD" \
                "$started" "$1" > "$file.tmp" && mv "$file.tmp" "$file"
            }
            state idle
            trap 'rm -f "$file"' EXIT
            trap 'exit 129' HUP
            trap 'exit 143' TERM
            echo "stand-in claude in $PWD"
            while printf '> ' && read -r line; do
              [ "$line" = exit ] && break
              case "$line" in
                write\ *) state busy; sleep 3; echo "made by the agent" > "${line#write }"; sleep 3; state idle
                         echo "wrote ${line#write }" ;;
                *) echo "you said: $line" ;;
              esac
            done ;;
          *) echo "stand-in claude: $*" ;;
        esac
        """;

    private const string Codex =
        """
        #!/bin/sh
        # Codex, played: its sign-in through the device code, as on a machine without a browser.
        # The options before the command (-c analytics.enabled=false, as the tray starts it) are skipped.
        while [ "$1" = -c ]; do shift 2; done
        case "$1" in
          --version) echo "codex-cli 0.172.0" ;;
          login)
            [ "$2" = --device-auth ] || { echo "stand-in codex: no browser here, use --device-auth" >&2; exit 2; }
            echo "Follow these steps to sign in with ChatGPT using device code authorization:"
            echo "1. Open this link in your browser and sign in to your account"
            echo "   https://auth.openai.com/codex/device"
            echo "2. Enter this one-time code (expires in 15 minutes)"
            echo "   ABCD-EFGH"
            sleep 1
            folder=${CODEX_HOME:-$HOME/.codex}
            mkdir -p "$folder"
            printf '{"OPENAI_API_KEY":null,"tokens":{"id_token":"stand-in","access_token":"stand-in"}}' > "$folder/auth.json"
            echo "Successfully logged in" ;;
          *) echo "stand-in codex: $*" ;;
        esac
        """;

    private const string Curl =
        """
        #!/bin/sh
        # curl, played for Claude's installer only: it prints a script that installs the stand-in launcher 2.1.3.
        case "$*" in
          *claude.ai/install.sh*)
            cat <<'SCRIPT'
        set -e
        mkdir -p "$HOME/.local/share/claude/versions" "$HOME/.local/bin"
        cp /opt/agents-toolkit-stand-ins/claude "$HOME/.local/share/claude/versions/2.1.3"
        chmod 755 "$HOME/.local/share/claude/versions/2.1.3"
        ln -sfn "$HOME/.local/share/claude/versions/2.1.3" "$HOME/.local/bin/claude"
        echo "Claude Code 2.1.3 installed to ~/.local/bin/claude"
        SCRIPT
            ;;
          *) echo "stand-in curl: $*" >&2; exit 22 ;;
        esac
        """;

    /// <summary>The stand-ins put on the server: Claude 2.1.2 installed as its native installer would, Codex, curl.</summary>
    public static async Task InstallAsync(SetupServer server)
    {
        await server.RunAsync($"mkdir -p {Stash} && cd {Stash} && " + Write("claude", Claude) + " && " +
                              Write("codex", Codex) + " && " + Write("curl", Curl) + " && chmod 755 claude codex curl");
        await AsServiceUserAsync(server,
            "mkdir -p .local/bin .local/share/claude/versions && " +
            $"cp {Stash}/claude .local/share/claude/versions/2.1.2 && chmod 755 .local/share/claude/versions/2.1.2 && " +
            "ln -sfn $HOME/.local/share/claude/versions/2.1.2 .local/bin/claude && " +
            $"cp {Stash}/codex {Stash}/curl .local/bin/");
    }

    /// <summary>A shell command run as the service user in its home, with its HOME.</summary>
    public static Task<string> AsServiceUserAsync(SetupServer server, string command)
    {
        return server.RunAsync(
            $"cd {Home} && runuser -u agents-toolkit -- env HOME={Home} PATH={Home}/.local/bin:/usr/bin:/bin sh -c '{command.Replace("'", "'\\''")}'");
    }

    private static string Write(string name, string text)
    {
        var body = text.ReplaceLineEndings("\n");
        return $"printf '%s\\n' '{body.Replace("'", "'\\''")}' > {name}";
    }
}
