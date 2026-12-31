"""`python3 -m traika_client [--show | --exit | --screenshots <folder> | --render-icons <folder>]`."""

import sys

from traika_client.app import main

sys.exit(main(sys.argv[1:]))
