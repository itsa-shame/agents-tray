# S3 findings for R5: the agents' TUIs inside the tray's tmux, through a real terminal over `ssh -t`

Measured 2026-12-11 for [the plan](../PLAN.md) (its row S3). The scripts and raw logs of the runs are not kept in the
repository. Every row says where it was run.
"Measured" = seen in a run; "Inferred" = reasoned from sources or from neighbouring measurements, not run.

Systems:

| Name | What |
|---|---|
| Matrix | each release's own `tmux`, `libtinfo6`, `libutempter0` and `ncurses-base` (terminfo) taken from its `.deb` and run in a WSL 2 Ubuntu 26.04 with a pty driver playing the outer terminal (`TERM=xterm-256color`) and a pane program that logs every byte it gets. The Docker engine was down when the run started, so this replaced the containers; the final configuration was loaded once more in the five real images (part F) |
| tmux | 3.2a (Ubuntu 22.04, `3.2a-4ubuntu0.4`), 3.3a (Debian 12, `3.3a-3`), 3.4 (Ubuntu 24.04, `3.4-1ubuntu0.3`), 3.5a (Debian 13, `3.5a-3`), 3.6 (Ubuntu 26.04, `3.6a-2ubuntu0.1` in the matrix, `3.6a-2ubuntu0.3` on the VM), 3.7c (Debian 13 backports, `3.7c-1~bpo13+1`) |
| Server VM | Ubuntu 26.04.1 desktop (GNOME, Wayland), OpenSSH 10.2p1, address 192.0.2.3 here. A second `sshd` on a spare port with a throwaway key (no real `~/.ssh` used); tmux 3.6a run from its extracted package on a scratch socket with the candidate file as `-f`, started the R5 way: `tmux -u -S <socket> -f <conf> new-session -s <id> -c <folder> -- <program>`, later `attach-session -t =<id>` |
| Windows client | Windows 11 26300 VM, Windows Terminal 1.25.3131.0 running OpenSSH for Windows 9.5p2 (`ssh -t`), sends `TERM=xterm-256color` and no `LANG` |
| Linux client | the server VM's own desktop: Ptyxis 50.1 (VTE 0.84.0, the Ubuntu 26.04 default terminal) running `ssh -t … localhost`, `TERM=xterm-256color` |
| macOS client | a Mac on macOS 26.6 (Apple silicon), Terminal.app 2.15 (`TERM_PROGRAM_VERSION` 470.2), its own defaults but "Use Option as Meta key" on in the profile; measured directly (part G, screen locked), then through `ssh -t` into the server VM's tmux (part G2) |
| Agents | Claude Code 2.1.339 (its updater moved it to 2.1.345 during the run), Codex CLI 0.172.0 (the system-wide npm copy), Antigravity CLI 1.5.25. Only Codex was signed in for an SSH-started tmux: Claude said "Not logged in" outside tmux as well, agy said "not signed in" (its desktop sign-in is not seen from SSH); no sign-in was attempted |

Each agent's own output was recorded with `pipe-pane` from its first byte (the pane's program waited on `wait-for`
until the recording was on).

---

## A. What the agents ask of the terminal (measured, VM, tmux 3.6)

| | Claude Code 2.1.339 | Codex 0.172.0 | Antigravity 1.5.25 |
|---|---|---|---|
| Screen | main screen (inline) | alternate screen | alternate screen |
| Mouse | none | 1000, 1002, 1003, SGR 1006 | none |
| Bracketed paste, focus events | both | both | paste |
| Extended keys | modifyOtherKeys 2 (`CSI > 4;2 m`), kitty flags 5 after a `CSI ? u` query | modifyOtherKeys off (`CSI > 4;0 m`), kitty flags 5 | modifyOtherKeys 2, kitty flags 5 |
| Queries | DA1 (6×), XTVERSION, DECRQM 2026, OSC 11 direct and through tmux passthrough (`ESC Ptmux;…`, at start and again later: 7 in the run), OSC 7501 | DA1, cursor position, DECRQM 1007, OSC 10/11 | OSC 11, OSC 7501 |
| Colours in tmux | 256-colour SGR only | 24-bit SGR (377 + 20 at start) | 256-colour SGR only |
| Title | `Claude Code`, then `✳ Claude Code` | the thread's name and folder (`Respond ready \| site-a`), a spinner while working | none |
| Other | synchronized output 2026 | synchronized output, an OSC 8 link | — |

No tmux release answers `CSI ? u`, so the kitty keyboard protocol is never on inside tmux (matrix, 3.2a – 3.7c).

## B. Keys

### B1. What the outer terminals send, through tmux 3.6, to a pane that asked for modifyOtherKeys 2 (measured, VM)

A key logger as the pane's program asked for what Claude Code asks for.

| Key | Ptyxis (VTE 0.84) | Windows Terminal 1.25 |
|---|---|---|
| Enter / **Shift+Enter** / Ctrl+Enter | `\r` / **`\r`** / `\r` | `\r` / **`\r`** / `CSI 27;5;106~` (WT sends Ctrl+Enter as Ctrl+J) |
| Alt+Enter | `CSI 27;3;13~` | nothing: WT's own full-screen toggle |
| Ctrl+J | `CSI 27;5;106~` | `CSI 27;5;106~` |
| Esc | `ESC` | `ESC` |
| Ctrl+C / Ctrl+B / Ctrl+] / Ctrl+Backspace | `CSI 27;5;99~` / `CSI 27;5;98~` / — / — | `CSI 27;5;99~` / `CSI 27;5;98~` / `CSI 27;5;93~` / `CSI 27;5;104~` |
| Up / Shift+Up / Tab / Shift+Tab | `CSI A` / `CSI 1;2A` / `\t` / `CSI 27;2;9~` | the same |
| Focus in / out (attach, detach) | — | `CSI I` / `CSI O` |

Neither terminal sends Shift+Enter apart from Enter (no modifyOtherKeys, no kitty protocol), so no tmux option can make
it a newline there.

### B2. tmux releases: what a pane gets (matrix; the outer side sends the extended form `CSI 27;2;13~` or `CSI 13;2u` for Shift+Enter)

| Pane asked for | 3.2a, 3.3a, 3.4 | 3.5a, 3.6, 3.7c |
|---|---|---|
| nothing (Codex) | Shift+Enter and Ctrl+Enter: **dropped**; Alt+Enter `ESC \r`; Ctrl+C `\x03`; Shift+Tab `CSI Z` | Shift+Enter, Ctrl+Enter: `\r`; the rest plain |
| modifyOtherKeys 1 | Shift+Enter `CSI 13;2u`, Ctrl+Enter `CSI 13;5u`, Ctrl+letters plain | Shift+Enter `CSI 27;2;13~`, Ctrl+Enter `CSI 27;5;13~`, Ctrl+letters plain (3.5a also Shift+Tab `CSI 27;2;9~`) |
| modifyOtherKeys 2 (Claude, agy) | as mode 1 | every modified key in xterm form: Ctrl+C `CSI 27;5;99~`, Ctrl+J `CSI 27;5;106~`, Alt+Enter `CSI 27;3;13~`, Shift+Tab `CSI 27;2;9~` |
| kitty flags | as nothing | as nothing |
| bracketed paste | `ESC[200~ … ESC[201~` | the same |

3.2a and 3.3a also pass the paste brackets to a pane that did not ask for them; 3.4 and later strip them. With `extended-keys on`
and the `extkeys` feature, tmux turns modifyOtherKeys on in the outer terminal (3.2a once a pane asks, 3.3a and later
always; `CSI > 4;1 m`, from 3.5a `CSI > 4;2 m`); Windows Terminal and VTE ignore it.

### B3. Per agent, live

| Agent | Measured | Result |
|---|---|---|
| Claude Code (Ptyxis) | Shift+Enter | submits (it is `\r`) |
| | Ctrl+J, `\` then Enter, Alt+Enter | each a newline in the input |
| | Shift+Tab (`CSI 27;2;9~`), Ctrl+C (`CSI 27;5;99~`) | mode cycled, input cleared: Claude reads tmux's xterm form |
| | paste of three lines (Ctrl+Shift+V) | three lines in the input, not sent |
| Claude Code (WT) | Ctrl+Enter | is Ctrl+J: a newline (inferred from B1; Ctrl+J measured) |
| Codex (WT) | Ctrl+J | a newline; Enter sent the two-line prompt, the answer streamed |
| | Esc on its update prompt | skipped it (Esc arrives) |
| | Shift+Enter | not pressed: `\r` (B1), so it submits (inferred) |
| Antigravity (WT) | Up/Down in its menu, Ctrl+C (`CSI 27;5;99~`) twice | moved; "press ctrl+c again to exit", then it exited and the session ended |

## C. Screen, mouse, clipboard, title, sizes

| What was run | Result | Where |
|---|---|---|
| truecolor SGR from the pane, `RGB` claimed for `*` | passed as `38;2;…`/`48;2;…` on every release; the draft's `Tc` override is not needed for it | matrix |
| unicode (`é`, `✳`, `⏺`, `⎿`, CJK, emoji, a combining accent) | passed with `-u` or a UTF-8 `LANG`; **without both every non-ASCII character becomes `_`** | matrix, every release |
| Claude's and Codex's screens in WT and Ptyxis | colours, box drawing, `✳`, the input shading and links drawn right | VM |
| pane environment | `TERM=tmux-256color`, `COLORTERM=truecolor` (from the file), `TMUX`, `TERM_PROGRAM=tmux`, `TERM_PROGRAM_VERSION`; no `LANG` from tmux: the login's own (the VM's PAM set `en_US.UTF-8`, also for the Windows client) | VM, matrix |
| OSC 52 from the pane (`printf '\033]52;c;…\a'`) | tmux keeps a buffer and sends OSC 52 out: 3.2a and 3.3a with an empty selection (`52;;`), 3.4 and later with the pane's (`52;c;`). **WT: the Windows clipboard got it. Ptyxis: nothing (VTE has no OSC 52)** | matrix, VM |
| double-click on a word, `mouse on` | tmux selected it and its copy reached the Windows clipboard through OSC 52 | VM, WT |
| wheel over a main-screen pane with no mouse mode (as Claude's) | tmux copy mode over its history (`[0/176]`); `q` or scrolling down leaves | VM, WT, on a shell pane |
| wheel over Codex | went to Codex (its own transcript scroll, "Back to bottom · esc"); tmux stayed out of copy mode | VM, WT |
| right-click, Alt+right-click on a pane without mouse mode, defaults | **tmux's pane menu with Kill, Respawn, Split** (every release); after the two `unbind-key -n` lines: nothing | matrix |
| middle click | pastes tmux's newest buffer into the pane (not the terminal's primary selection) | matrix |
| OSC 0/2 from the pane, `set-titles on` | the outer title follows the agent (`✳ Claude Code`, `Respond ready \| site-a`); before the agent sets one it is the server's host name; tmux sends OSC 0 | VM (WT tab, Ptyxis window), matrix |
| OSC 8 link | dropped by 3.2a/3.3a; passed by 3.4 and later with `hyperlinks` in `terminal-features` | matrix |
| OSC 9 / OSC 777 written directly | dropped by tmux; inside passthrough passed (3.2a always, 3.3a and later with `allow-passthrough on`); BEL passed | matrix |
| `CSI ? 2026 h` (synchronized output) | consumed by tmux, not forwarded | matrix |
| WT maximized | window 209×51, Codex redrew right | VM |
| two clients (Ptyxis 80×24, WT 120×30) on one session, `window-size latest` | the window takes the size of the client used last; the other sees part of it | VM; matrix every release |
| closing WT (Codex's session) | session kept, Codex running; a new WT with `attach-session` showed the same screen and title | VM |
| hang-up of every client | session kept; a new client gets the whole screen (colours included) | matrix, every release |
| the agent exits | the session and the server end, the client prints `[exited]` and exits 0; WT closed the tab | VM (agy), matrix |
| the tmux server killed | clients print `[server exited]`, `ssh` exits 1; WT keeps the tab open with its "process exited with code 1" notice | VM |
| local `TERM` without terminfo on the server (`xterm-ghostty`, `alacritty`, `xterm-kitty`, `foot`, `wezterm`) | **tmux refuses: `missing or unsuitable terminal: <TERM>`, exit 1**; `TERM=dumb`: `open terminal failed: terminal does not support clear` | matrix, every release |

## D. Terminal answers typed into the agent

Seen once live: Windows Terminal attached (the second client) to Claude's session and Claude's input box got
`?61;4;6;7;14;21;22;23;24;28;32;42;52c` appended, which is Windows Terminal's answer to tmux's own DA1 query. It did not
happen in the 14 other Windows Terminal clients of the run (5 re-attaches to a key logger, 4 to Claude's session, 5 new
sessions and attaches of Codex, agy and a shell).

| What was run | Result |
|---|---|
| What tmux asks a new client | 3.2a, 3.3a: DA2, XTVERSION. 3.4, 3.5a: DA1, DA2, XTVERSION, OSC 10, OSC 11. 3.6, 3.7c: the same plus `CSI ? 2031 h`, `CSI ? 996 n` |
| WT's answers through Windows `ssh.exe`, timed on the server, 5 runs | always three reads: DA1 cut after 16 bytes, the rest 1.7 – 2.3 ms later, a 2-byte tail; WT answers DA1, DA2, OSC 10, OSC 11, not XTVERSION |
| Matrix: a new client's answers in two pieces with a gap, split after 1, 2 or 7 bytes, 3 runs each | 3.2a – 3.5a: **the answer is typed into the pane when the gap is longer than `escape-time`** (10 ms: from a 20 ms gap; 50 ms: from 60 ms; 100 ms: from 150 ms). 3.6 and 3.7c: never, at any gap up to 150 ms |
| Matrix: WT's exact three pieces | the same: 3.4 and 3.5a leak from a gap above `escape-time`; 3.6, 3.7c never |

So the live leak on 3.6 is not explained by a split answer; its cause is open. On 3.4 and 3.5a a gap over the
`escape-time` is enough, which a real network can produce (the pieces travel in separate packets). `escape-time 50`
covers gaps up to 50 ms and keeps Esc quick; a double Esc within 50 ms would reach the agent as Alt+Esc (inferred).

## E. The configuration, line by line

| Line | Draft | Decision and why |
|---|---|---|
| `prefix None`, `prefix2 None` | yes | kept: Claude's Ctrl+B and every other key reach the agent (`CSI 27;5;98~` arrived); `None` accepted by 3.2a – 3.7c |
| `unbind-key C-b` | yes | dropped: with no prefix the prefix table cannot be reached |
| `status off` | yes | kept |
| `destroy-unattached off`, `remain-on-exit off`, `exit-empty on` | yes | kept: measured detach/attach and the end of a run (C) |
| `default-terminal "tmux-256color"` | yes | kept; its terminfo is in `ncurses-base` on all five releases |
| `terminal-overrides ",*:Tc"` | yes | dropped: `RGB` in `terminal-features` gives truecolor on every release |
| `terminal-features ",*:RGB:clipboard:title:focus:extkeys:usstyle"` | yes | kept, `hyperlinks` added (OSC 8 on 3.4+; 3.2a/3.3a accept the name silently) |
| `extended-keys on` | yes | kept, not `always`: Codex asks for nothing and must get plain keys (B2); Claude and agy read the xterm form |
| `allow-passthrough on` | yes | kept: Claude asks the outer terminal for its background through it; 3.2a lacks the option and skips it under `-q` |
| `set-clipboard on` | yes | kept: OSC 52 from the pane and tmux's mouse copy reach a terminal with OSC 52 (WT measured) |
| `focus-events on` | yes | kept: focus in/out reached the pane (WT) |
| `set-titles on`, `set-titles-string "#{pane_title}"` | yes | kept: the title follows the agent |
| `set-environment -g COLORTERM truecolor` | yes | kept: set in the pane on every release; Codex draws 24-bit with it |
| `escape-time 10` | 10 | **50** (D) |
| `history-limit 50000` | yes | kept (not measured beyond the wheel into copy mode) |
| `mouse on` | yes | kept: without it the outer terminal's wheel over tmux's alternate screen would scroll nothing or send arrows (inferred); Codex gets the wheel, Claude's history scrolls in copy mode |
| `unbind-key -n MouseDown3Pane`, `unbind-key -n M-MouseDown3Pane` | no | **added**: the default pane menu offers Kill and Respawn of the agent's pane |
| `window-size latest` | yes | kept |
| `aggressive-resize on` | yes | dropped: every launch has its own session and window, nothing to share |

Every line loads without an error on 3.2a – 3.7c in the matrix (`source-file` prints nothing, no view mode). Without
`-q`, 3.2a shows an unknown option in view mode over the pane (measured with `allow-passthrough`); with `-q` it skips it.

## F. The final file on the five real images (Docker, one container at a time)

`apt-get install --no-install-recommends tmux` in a fresh container, then the file sourced into a running server from
the command line (errors would be printed there), the values shown, and a session started with `-u -f <file>`:

| Image | tmux | `source-file` | Values | Right-click bindings left | Pane | `tmux-256color` terminfo |
|---|---|---|---|---|---|---|
| ubuntu:22.04 | 3.2a | rc 0, no output | all as written; `allow-passthrough` absent (skipped by `-q`) | 0 | `TERM=tmux-256color`, `COLORTERM=truecolor` | yes |
| debian:12-slim | 3.3a | rc 0, no output | all as written | 0 | the same | yes |
| ubuntu:24.04 | 3.4 | rc 0, no output | all as written | 0 | the same | yes |
| debian:13-slim | 3.5a | rc 0, no output | all as written (`extended-keys-format xterm`, the default) | 0 | the same | yes |
| ubuntu:26.04 | 3.6 | rc 0, no output | all as written | 0 | the same | yes |

## G. macOS Terminal (Terminal.app 2.15, measured 2026-12-11)

There was no tmux on the Mac, and its screen was locked: a key press or a click would have gone to the lock screen. So
what needs neither was measured in a Terminal window with a logger as its program (raw mode, every read logged with its
time), driven by AppleScript; what passes through tmux is inferred from parts B – D.

| What was run | Result |
|---|---|
| the shell's environment in a new window | `TERM=xterm-256color`, `TERM_PROGRAM=Apple_Terminal`, `COLORTERM=truecolor` (Terminal sets it), `LC_CTYPE=UTF-8` |
| the tray's own `ssh -F <file>` | `ssh -G -F <file>` lists no `SendEnv`: macOS's `/etc/ssh/ssh_config` (`SendEnv LANG LC_*`) is not read, so no locale reaches the server, as from Windows, and `attach` sets `C.UTF-8` |
| queries | DA1 `CSI ? 1;2 c`, DA2 `CSI > 1;95;0 c`, OSC 10 / 11 `rgb:…` (ended with BEL as asked), the cursor position. No answer to XTVERSION, DECRQM (2026, 1004, 2004), `CSI ? 996 n`, the kitty query `CSI ? u`, XTQMODKEYS |
| tmux 3.6's queries to a new client in one write, 5 runs | the answers in two reads 0.1 – 0.2 ms apart every time (DA1, then DA2 + OSC 10 + OSC 11): far under `escape-time 50` |
| truecolor and 256-colour SGR | drawn; a 24-bit gradient is smooth |
| unicode (`é`, `✳`, `⏺`, `⎿`, CJK, emoji, a combining accent, box drawing) | drawn, wide characters in two cells |
| `CSI 4 m`; `CSI 4;3 m`; `CSI 21 m` | underline; underline and italic; nothing |
| tmux's styled underline `ESC[4::3m` (Smulx of the `usstyle` feature, what tmux sends for a pane's curly underline) | **a yellow background**, no underline: Terminal reads `4::3` as `43` |
| tmux's underline colour `ESC[58::2::r::g::bm` | ignored: the underline stays, in the text's colour |
| OSC 8 link | the sequences hidden, the text shown |
| OSC 52, `52;c;` (tmux 3.4+) and `52;;` (3.2a, 3.3a) | **the clipboard did not change** (its change count stayed): Terminal has no OSC 52 |
| OSC 0 / OSC 2 | the tab's title, shown in the window's title between the profile's own parts; OSC 1 adds a part of its own |
| a resize by AppleScript (columns, then rows) | a `SIGWINCH` for each |

### G2. Terminal.app in front of the tray's tmux (measured 2026-12-12)

The Mac's screen unlocked; Terminal.app windows ran `ssh -t -o ServerAliveInterval=5 -o ServerAliveCountMax=3 … --
'tmux -u -S <socket> attach-session -t =<session>'` (the runner's attach) into tmux 3.6 on the server VM (Ubuntu's
package, extracted, on a socket of its own, the tray's `tmux.conf` as `-f`); the ssh configuration was the run's own
`-F` file, as the tray's (no locale sent; the VM's login set `en_US.UTF-8`). Real key and mouse events (System Events,
CGEvent); "Use Option as Meta key" on. Panes: two key loggers (one asking what Claude asks: modifyOtherKeys 2, kitty 5,
focus, paste; one what Codex asks: the alternate screen, mouse 1000/1002/1003/1006, focus, paste) and the three agents
in a folder Claude trusts. tmux saw the client as `xterm-256color` with
`bpaste,ccolour,clipboard,hyperlinks,cstyle,extkeys,focus,RGB,title,usstyle`.

| Key | Terminal.app alone (— not run) | through tmux 3.6, to a pane asking modifyOtherKeys 2 |
|---|---|---|
| Enter / **Shift+Enter** | `\r` / **`\r`** | `\r` / **`\r`** |
| **Ctrl+Enter, Option+Enter** | **nothing at all** | nothing |
| Ctrl+J / Ctrl+C / Ctrl+B | `\n` / `\x03` / — | `CSI 27;5;106~` / `CSI 27;5;99~` / `CSI 27;5;98~` |
| Esc / Backspace / Tab | — | `ESC` / `\x7f` / `\t` |
| Option+f / Option+b / Option+Backspace | `ESC f` / — / — | `CSI 27;3;102~` / `CSI 27;3;98~` / `CSI 27;3;127~` |
| Up / Shift+Up / Option+Up / Shift+Tab | — / `CSI A` / — / — | `CSI A` / `CSI A` / `ESC CSI A` / `CSI 27;2;9~` |
| focus (attach, another window in front, back) | — | `CSI I` / `CSI O` |
| ⌘V of three lines | — | `ESC[200~one\rtwo\rthree ESC[201~` |

| What was run | Result |
|---|---|
| Claude Code 2.1 (not signed in over SSH) | `abc`, Ctrl+J, `def`: two lines in the input; Option+Enter: nothing; Ctrl+C cleared the input ("ctrl+c again to exit"); the wheel: tmux's copy mode; the window's title `✳ Claude Code` |
| Codex 0.172 (signed in) | Esc skipped its update offer; Ctrl+J a newline; Ctrl+C cleared; "Reply with one word: ready" answered `ready`; the wheel scrolled Codex's own transcript ("Back to bottom"), tmux stayed out of copy mode; title `Reply ready \| site-a` |
| Antigravity (not signed in) | Up / Down moved in its menu |
| wheel, click over the Codex-like pane | `CSI <64;x;y M` / `<65`; `<0 … M` and `m` |
| a drag and an **Option-drag** over the Codex-like pane | **both went to the pane** (Option-drag as Meta: `<8`, `<40`): Terminal made no selection, ⌘C copied nothing |
| OSC 52 from a pane, `set-clipboard on` | the Mac's clipboard did not change |
| OSC 2 from a pane, `set-titles on` | the tab's title |
| resize (100×28, 132×40, 120×30) | the pane followed |
| the window closed while attached | Terminal asked "terminate running processes (ssh)?"; after Terminate the session stayed, a new window attached showed the same screen |
| truecolor, unicode, `CSI 4 m`, a pane's `CSI 4:3 m` and `58:2::r:g:b` | drawn as in G; **the curly underline came out as a yellow background**, the underline colour was dropped |

So in Terminal.app the newline keys are Ctrl+J (Claude, Codex) and `\` + Enter (Claude): Shift+Enter submits, and
Ctrl+Enter and Option+Enter send nothing, so no tmux option can help. Copying out of a pane: no OSC 52, and every drag
(Option-drag too) goes to tmux while `mouse on`; what is left is Terminal's own selection with its mouse reporting
switched off (View › Allow Mouse Reporting, ⌘R; not run).

Proposed change (not applied here; backend files are the main tree's): take `usstyle` out of the features claimed for
every terminal in `tmux.conf`:

```
set -asq terminal-features ",*:RGB:clipboard:title:focus:extkeys:hyperlinks"
```

Evidence: Terminal.app draws tmux's `ESC[4::3m` as background colour 43 (measured alone and through tmux), and its
`TERM` is `xterm-256color` like Windows Terminal's, so no pattern can single it out. Without `usstyle` tmux draws a
styled underline as a plain one (inferred from tmux's fallback to SGR 4 without `Smulx`): WT and VTE lose only curly
and coloured underlines. An attach could still give them back per terminal with tmux's client flag `-T usstyle` where
the runner knows the terminal is WT or VTE (not measured). Nothing else in `tmux.conf` or the attach command needs to
change for Terminal.app.

### G3. Configuration version 2, Option keys with Meta off, Terminal's own selection (measured 2026-12-12)

The same route as G2, with the tray's `tmux.conf` version 2 (`usstyle` no longer claimed): tmux saw the client as
`bpaste,ccolour,clipboard,hyperlinks,cstyle,extkeys,focus,RGB,title`.

| What was run | Result |
|---|---|
| a pane's `CSI 4:3 m` (curly underline) | **no yellow background any more**, but no underline either: the text is drawn plain (tmux 3.6 without `Smulx`), not as a plain underline as G2 inferred |
| a pane's `CSI 4 m`, `58:2::r:g:b`, truecolor, unicode | as in G2: underline (its colour dropped), the gradient, the characters |
| the keys of G2, wheel, click, drag, Option-drag, paste of three lines, focus, the title, resize, OSC 52 | **the same bytes and results as in G2**: no difference from version 1 |
| "Use Option as Meta key" **off** (Terminal's default; the profile had it on and was put back) | through tmux: Option+f `ƒ`, Option+b `∫` (characters typed, no Alt key), Option+Backspace `\x7f`, Option+Up `CSI A`, Option+Enter `\r` (Enter). With it on (G2): Alt forms, Option+Enter nothing |
| View › Allow Mouse Reporting **off** (⌘R; the menu item's tick goes) | a drag over the pane's text is Terminal's own selection, ⌘C put the pane's text on the Mac's clipboard, the pane got neither the drag nor the wheel |
| ⌘R again | the tick is back; the wheel reaches the pane again (`CSI <64;…M`) |

So a Terminal.app user copies an agent's text with ⌘R (mouse reporting off), a drag and ⌘C, then ⌘R again; the agents'
Alt word keys need "Use Option as Meta key" on, and no Option or Shift key gives a newline (Ctrl+J does).

Applied as `tmux.conf` version 2 (6442ebb); what it cost and the per-client return of the feature are part H.

## H. tmux.conf version 2 in Windows Terminal and Ptyxis, and `-T usstyle` per client (measured 2026-12-12)

Version 2 claims `RGB:clipboard:title:focus:extkeys:hyperlinks` for every outer `TERM`, without `usstyle`. Checked on
the server VM with tmux 3.6a from Ubuntu's package (extracted into a scratch folder, nothing installed), the product's
file, its own socket and a user-level `sshd` on a spare port with throwaway keys; the terminals ran `ssh -t` into
`tmux -u -S <socket> attach-session -t =<session>` as the runner does. Panes: one that writes each underline style,
24-bit colours and unicode, and the key logger of part G2 (modifyOtherKeys 2, focus, paste).

| What was run | Result |
|---|---|
| What tmux 3.6 sets for an `xterm-256color` client under version 1 and version 2 (`#{client_termfeatures}`, `show-messages -T`) | the features differ by `usstyle` only; of 232 capabilities exactly four differ: `Smulx`, `Setulc`, `Setulc1`, `ol` (present under 1, missing under 2). Keys, mouse, clipboard, titles, focus, truecolor and links use the same capabilities under both |
| Version 2 with the client started as `tmux -T usstyle …` | the same 232 capabilities as version 1 |
| The bytes tmux sends to the client for each style, version 2 (`script` recording) | `CSI 4 m` for a plain underline; **nothing** for curly (`4:3`), double, dotted and dashed underlines; an underline colour (`58:2::r:g:b`, `58;5;n`) dropped, its plain underline kept |
| The same with `-T usstyle` | `CSI 4:3 m`, `4:2`, `4:4`, `4:5` as written; `CSI 58:2:255:0:0 m`, `CSI 58:5:196 m` |
| Windows Terminal 1.25 (OpenSSH for Windows 9.5p2), version 2 | the plain underline drawn; curly, double, dotted and dashed text **not underlined**; a red underline drawn in the text's colour; 24-bit colours, unicode, the title (`set-titles`) as before |
| Windows Terminal, version 2 with `-T usstyle` | every style drawn as written (curly as a wave, double, dotted, dashed) and the red underline colours drawn red |
| Ptyxis 50.1 (VTE 0.84), version 2 / with `-T usstyle` | the same as Windows Terminal in both cases |
| Keys through version 2 to the key logger (WT and Ptyxis): `abc`, Ctrl+J, Shift+Tab, Ctrl+C, Enter, Shift+Enter, Up; focus | `abc`, `CSI 27;5;106~`, `CSI 27;2;9~`, `CSI 27;5;99~`, `\r`, `\r`, `CSI A`; `CSI I` on attach (WT): as in B1 |
| The environment each terminal gives its shell | WT: `WT_SESSION` (and `WT_PROFILE_ID`), no `TERM_PROGRAM`; Ptyxis: `VTE_VERSION=8400`, `TERM=xterm-256color`, `COLORTERM=truecolor`, no `TERM_PROGRAM`. macOS Terminal sets `TERM_PROGRAM=Apple_Terminal` (part G) |
| Do the agents draw styled underlines? Strings in the programs on the VM (Claude Code 2.1.346, Codex 0.171.0, Antigravity CLI 1.5.25) | Codex's own SGR table holds `CURLY_UNDERLINE` → `CSI 4:3 m`, `4:4`, `4:5`, and `58;2;` / `58;5;` underline colours; Antigravity CLI is built on lipgloss v2 with `UnderlineStyle` and `UnderlineColor`; Claude Code's renderer knows `dashed` and `underlineColor` cell attributes. Whether a screen uses them in a given turn was not recorded (no agent was run) |

| RemoteSessionsTests on ubuntu:26.04 (Docker; the product's local runner in a Windows pseudo console, OpenSSH for Windows 9.5p2), its step "the agent ends by itself: the runner ends with 0" | **ssh.exe crashed at its exit** in 3 of 4 runs and the runner reported the crash code (`0xC0000005`, `0xC0000374` twice): twice with `--styled-underlines` passed (`WT_SESSION` in the test's environment) and once without it; the one run that passed had no flag. So the crash is OpenSSH for Windows' own at a session's end (R5's open item), not the feature's |

So version 2 loses curly and coloured underlines in Windows Terminal and VTE's terminals (the text is shown without
the curl, the colour falls back to the text's), and all three agents carry code that draws them. The configuration
stays as version 2 (no styled underlines claimed for anyone: macOS Terminal draws `4:3` as a yellow background), and
the local runner gives the feature back per client: `run --machine` passes `attach --styled-underlines` when its own
terminal is Windows Terminal (`WT_SESSION`) or a VTE terminal (`VTE_VERSION` ≥ 5200) and names no other terminal
(`TERM_PROGRAM`, `TERMINAL_EMULATOR` unset), and the server's `attach` starts its tmux client with `-T usstyle`
(`StyledUnderlines`, `TrayTmux`). conhost (the Console window method), VS Code's and JetBrains' terminals, Konsole,
kitty, Ghostty, WezTerm, Alacritty, foot and xterm get version 2 alone: not measured here, so no claim is made for them.

---

## For R5

- Start the client with `-u` (or a UTF-8 `LANG`): without both, tmux replaces non-ASCII with `_`. The pane inherits the
  login's `LANG`; tmux sets none.
- Check the local `TERM` on the server before `new-session`/`attach-session` (`infocmp "$TERM"`) and fall back to
  `TERM=xterm-256color` when it is missing: tmux refuses unknown terminals (Ghostty, Alacritty, kitty, foot, WezTerm
  when `ncurses-term` is not installed) and `dumb`.
- Shift+Enter is Enter in Windows Terminal and in VTE terminals (Ptyxis, GNOME Terminal), with any tmux option. Tell the
  user the agents' own newline keys: Claude Code Ctrl+J, `\` + Enter, Alt+Enter (not in WT, where it is full screen),
  Ctrl+Enter in WT; Codex Ctrl+J. A terminal that sends modifyOtherKeys gives Claude and agy a real Shift+Enter through
  tmux; Codex then gets Enter (3.5a+) or nothing (3.2a – 3.4).
- OSC 52 works where the terminal has it (WT); VTE terminals have none: Shift+drag is their own selection and copy.
- Closing the terminal detaches; the session and the agent stay. The agent's exit ends the session and the client exits
  0; a killed server makes `ssh` exit 1 and WT keeps the tab.
- The first title is the server's host name until the agent sets one (agy sets none); R5 may set the pane's title
  itself (`select-pane -T`) when it creates the session.
- The leak of a terminal answer into the agent's input (D) can still happen on 3.6 (once in 15 WT clients, cause open).
- macOS Terminal (G, G2): no OSC 52 and every drag goes to tmux, so nothing reaches the Mac's clipboard from a pane;
  the newline keys there are Ctrl+J and `\` + Enter (Ctrl+Enter and Option+Enter send nothing). Copying is ⌘R, a drag,
  ⌘C, ⌘R (G3). `usstyle` is no longer claimed (version 2): a pane's curly underline is plain text there, not yellow;
  the runner gives the feature back per client where the terminal draws it (H).

## Not measured

Styled underlines in conhost, IDE terminals and the other Linux emulators (H); the agents' screens recorded for styled
underlines in real turns (H: only their programs' strings); iTerm2 and other macOS terminals; other Linux
emulators (GNOME Terminal and other VTE terminals inferred from Ptyxis; Konsole, xterm, kitty, Ghostty, WezTerm,
Alacritty not run); IDE terminals (VS Code, JetBrains); a terminal that sends Shift+Enter apart (only simulated in the
matrix); Claude Code's and Antigravity's answers streaming and their scrolling over a long history (not signed in for
an SSH-started tmux; Claude's wheel inferred from a shell pane with the same modes); an agent's own OSC 52 copy command;
the answer leak over a real WAN and its cause on 3.6; OpenSSH for Windows 10.x; tmux 3.8; images, sixel and
notifications through passthrough from the agents themselves; `history-limit` against memory.
