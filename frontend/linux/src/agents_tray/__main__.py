"""`python3 -m agents_tray [--show | --exit | --screenshots <folder> | --render-icons <folder>]`."""

import sys

from agents_tray.app import main

sys.exit(main(sys.argv[1:]))
