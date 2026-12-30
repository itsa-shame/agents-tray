# Design code

The look every client follows: Windows 11 on WinUI tokens. The numbers live in the MAUI UI library (`Design/`,
`Resources/Styles.xaml`), the Windows client (`Design/`, `Resources/Theme.xaml`) and the Linux client
(`design/palette.py`, the CSS in `ui/theme.py`).

## Tokens

- Text: Segoe UI Variable Text, caption 12, body 14, subtitle 20; strong text in Segoe UI Semibold.
- A 4 px grid; radius 4 for controls and 2 for bars; meters 4 px high; icon buttons 28 px; icons are 12×12 stroke
  paths.
- WinUI's text, control and stroke colours for light and dark. The accent comes from the desktop, shaded like the
  Windows 11 palette and softened toward the surface by `AccentSoftness` 0.25.
- Colours are published as `<Token>Color` / `<Token>Brush` resources and used through `DynamicResource` only. A view
  never holds a colour or a size of its own: add a token.
- Buttons, meters and glyphs are drawn by the app (`CardButton`, `Meter`, `Glyph`): the toolkits' own looked too
  different from each other. `CardButton` takes every colour from resources, "no fill" included (`HitFillBrush`,
  black at 1/255, keeps the whole box clickable).

## The card

- 380 wide, as tall as its content up to the screen. Its 32 px title strip looks like a Windows 11 title bar (16 px
  mark, title, the session summary on the right) and holds nothing clickable.
- Sections, cut by full-width dividers: the launch line ("New agent", the default folder, a pin when pinned),
  subscriptions, active sessions, recent sessions, and a footer with the gear. Each header carries its section's
  actions on the right.
- Under a tray at the top (macOS's menu bar, GNOME's top bar, a top taskbar) the card opens downward and mirrored: the
  footer first, the launch line and the title strip last. On Windows the strip stays on top, being the window caption.
  Only the arrangement flips (`ReversibleStack`, grid rows); no view is rebuilt.
- Spacing follows a golden scale, 4 · 6 · 10 · 16 · 26. Rows sit 6 in from the edge with their content 10 further in,
  so every text starts and every button ends 16 from each edge (content width 348). Splits follow φ too: a limit's
  label and percentage take 133 (82 : 51); model pools stand in two columns of 166.

## Subscriptions

- A tile is 76 px square: the agent's 22 px mark inside two 3 px rings in a 48 px square (outer: 5-hour, inner:
  weekly or monthly; accent, caution or critical fill, clockwise from the top). Claude's mark keeps its colour; Codex's
  and Antigravity's take the text colour.
- Views: up to 4 tiles; 5 to 16 icons of 37 px in two rows (30 px rings, no name); more, a list with a search. Past a
  view's limit the card switches once to the next view and saves it. Tiles past 4 turn pages of 4 (dots between
  arrows); icons past 16 scroll under the app's own 8 px bar. The block keeps its height in every view.
- The default tile has a 6 px accent dot; the selected tile and history tab get a 16×3 accent bar that stays in the
  layout when transparent, so nothing shifts.
- The selected tile's details list each window as label, percentage and reset time; every tile's details share one
  grid cell, so switching tiles never resizes the card.
- A tile can be hidden or given a background: a disc up to the outer ring in one of Windows' accent hues at alpha 72
  (light) or 96 (dark). Turning a page slides the tiles in by 26 while they fade in (180 ms).
- Names that do not fit end in "…"; a name keeps at least 83 of the 348 even in Russian.

## Settings

- Laid out like a JetBrains IDE: a search box and the pages on the left (selected: a 3×16 accent bar and strong
  text), a divider, the page under its title on the right.
- Choices are radio rows with a mark drawn like WinUI's; a search marks hits with the accent behind the words.
- A page holds its tables, their help and single choices; it fits the window's first size without scrolling, in both
  languages (`e2e/specs/06-settings/fits.spec.ts` measures every page; `--screenshots` logs one that does not fit the
  made-up data). **A setting never stands under a table that grows**: single choices, a row's colours and a table's
  buttons go over it, under it only its help. What does not fit gets a page of its own. A form
  that acts on a row (an edit, a sync, an install, an import) opens in a sheet over the window: the window dims, a
  card (8 px corners, the surface colour, a hairline; at most 640 × 560 when it opens, 24 from the edges) holds the
  title, the path of steps as the Add machine window draws it, the step's page and the buttons (Back on the left; the
  step's action in the accent and Cancel / Close on the right). Tab stays in the card, Esc closes it. A grip in its
  bottom-right corner (on macOS the sheet window's edges) makes it bigger, up to the window, never smaller than it
  opened; the size stays for that sheet until the app quits. docs/settings-sheets/PLAN.md.
- Subscriptions: a select for the agent, then a bordered table with a toolbar ("+ − ✎", the master's and the copy's
  buttons) and rows (default, name, plan). "+" opens the Add subscription window; ✎ and a double click open the
  subscription's sheet (name, browser profile, common memory).
- Installations: the installs table with the tray's choice and a PATH mark and Install… / Switch version… /
  Uninstall… over it (their sheets say what each runs or why it cannot), and the freeze under it.
- Launch › Method and Agents › Configurations are laid out alike: selects on top, the last one the subscription ("All
  subscriptions" first), and one table whose radio marks the picked one's choice. A second table for the subscriptions
  left the window with a few of them.
- Agents › MCP server: the tokens that say what agents may do with others through the tray's own MCP server, in one table
  with a toolbar ("+ − ✎" and the two copies as text buttons). A token's sheet has its name, its rights (sending is
  indented under opening, which it needs, and greyed without it), the box for the skill and the subscriptions, each with
  the token it has now. The subscriptions grow, so they come last.
- Configurations: the table with the default; a configuration's sheet holds its flags and variables as rows that
  survive refreshes, the command line it adds, its problems, and the tray's own variables read-only.

## The mark and the tray icon

- The mark is a robot head with big antennas (`RobotMark`): XAML path data for the header and an inside test for the
  tray icon's rasterizer.
- In the tray icon the session count takes the place of the right antenna's ball, separated by a transparent ring;
  digits are drawn as rounded strokes (no font). Preview every state with `agents-toolkit --render-icons <folder>`.
- The face tells what the agents do, the colour whether they need you (`RobotFace`, `TrayAnimation`):

  | Sessions | Face | Left antenna | Badge |
  |---|---|---|---|
  | none | `>_<`, the mark | its ball | none |
  | all idle | `-_-` | its ball | grey |
  | one works | open eyes that roll once in two seconds | its ball | accent |
  | one waits for the user (a question, a permission) | wide eyes, open mouth, also while another works | a pulsing lamp, yellow (orange on a light panel) | as above |
  | a turn ended since the card was last open | as above | a steady green lamp, unless one waits | as above |

- A tick is 150 ms, and one that changes nothing sends nothing to the panel: about three updates a second while the icon
  moves, none while it does not. With the desktop's animations off nothing moves; each state still has its own look.
- macOS: the head and the badge stay a template image, which the system colours for the menu bar; the lamp is a view of
  its own over it, the icon's only colour.
