-- The plugin's own version, the one place it is written in Lua. The plugin root's VERSION file holds the same text,
-- for the tray's backend to read the installed version (a test checks that the two agree).
return {
  --- The helper's version: `ide.attach` `plugin`. The tray counts an older one as outdated.
  plugin = '2.0.0',
  --- The helper contract this build speaks: `ide.attach` `protocol`.
  protocol = 1,
}
