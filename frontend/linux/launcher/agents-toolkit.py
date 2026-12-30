"""Starts the Linux client from its install folder; the launcher `agents-toolkit` runs it. The package
`agents_toolkit` sits beside this file, which Python puts first on its path."""

import sys

from agents_toolkit.app import main

sys.exit(main(sys.argv[1:]))
