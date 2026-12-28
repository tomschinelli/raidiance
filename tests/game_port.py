"""A free UDP port for the game, so that checks can run side by side on one PC. Hand it to the instances of one session
in their environment, and never set it for the whole check."""

import random
import socket

# The game reads this. UdpPortVariable in DirectConnection.cs has the same name, so change them together.
PORT_VARIABLE = "RAIDIANCE_PORT"
# Below the ports that Windows and Linux give to clients, or a joining game could take it first.
PORTS = range(20000, 30000)
# Each port comes up once, so that sessions which start at the same moment never get the same one.
_untried = iter(random.sample(PORTS, len(PORTS)))


def free_port():
    for port in _untried:
        # As the game takes it: on all addresses, of both kinds.
        with socket.socket(socket.AF_INET6, socket.SOCK_DGRAM) as probe:
            probe.setsockopt(socket.IPPROTO_IPV6, socket.IPV6_V6ONLY, 0)
            try:
                probe.bind(("::", port))
            except OSError:
                continue
        return port
