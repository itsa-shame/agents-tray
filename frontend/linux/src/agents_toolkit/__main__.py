"""`python3 -m agents_toolkit [--show | --exit | --screenshots <folder> | --render-icons <folder>]`."""

import sys

from agents_toolkit.app import main

sys.exit(main(sys.argv[1:]))
