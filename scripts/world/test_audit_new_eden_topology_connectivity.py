import unittest

from audit_new_eden_topology_connectivity import connected_components


class TopologyConnectivityTests(unittest.TestCase):
    def test_longitude_wrap_connects_date_line(self):
        rows = ["L...L"]
        components = connected_components(rows, frozenset("L"))
        self.assertEqual([len(component) for component in components], [2])

    def test_latitude_does_not_wrap(self):
        rows = ["L", ".", "L"]
        components = connected_components(rows, frozenset("L"))
        self.assertEqual([len(component) for component in components], [1, 1])

    def test_water_uses_four_neighbour_connectivity(self):
        rows = [".....", ".W...", "..W.."]
        components = connected_components(rows, frozenset("W"))
        self.assertEqual([len(component) for component in components], [1, 1])

    def test_land_can_use_diagonal_connectivity(self):
        rows = [".....", ".L...", "..L.."]
        components = connected_components(rows, frozenset("L"), diagonals=True)
        self.assertEqual([len(component) for component in components], [2])


if __name__ == "__main__":
    unittest.main()
