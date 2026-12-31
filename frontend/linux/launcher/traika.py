"""Starts the Linux client from its install folder; the launcher `traika` runs it. The package
`traika_client` sits beside this file, which Python puts first on its path."""

import sys

from traika_client.app import main

sys.exit(main(sys.argv[1:]))
