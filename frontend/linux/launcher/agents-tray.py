"""Starts the Linux client from its install folder; the launcher `agents-tray` runs it. The package `agents_tray` sits
beside this file, which Python puts first on its path."""

import sys

from agents_tray.app import main

sys.exit(main(sys.argv[1:]))
