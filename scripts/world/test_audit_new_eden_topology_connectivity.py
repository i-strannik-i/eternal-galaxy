import unittest

from audit_new_eden_topology_connectivity import (
    connected_components,
    source_grid_cell_for_point,
    water_neighbour_context,
)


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

    def test_subdegree_point_maps_to_containing_one_degree_cell(self):
        self.assertEqual(
            source_grid_cell_for_point(89.75, -29.75),
            (89.5, -29.5),
        )

    def test_negative_boundary_maps_to_correct_cell(self):
        self.assertEqual(
            source_grid_cell_for_point(-0.25, 0.25),
            (-0.5, 0.5),
        )

    def test_ocean_sample_touching_southern_sea_is_not_isolated_open_water(self):
        context = water_neighbour_context({
            "+1,+0": "S",
            "-1,+0": "L",
            "+0,+1": "L",
            "+0,-1": "S",
        })
        self.assertTrue(context["touches_other_open_water"])
        self.assertEqual(context["adjacent_open_water_codes"], ["S"])
        self.assertFalse(context["cardinally_enclosed_by_land"])

    def test_ocean_sample_surrounded_by_land_is_flagged(self):
        context = water_neighbour_context({
            "+1,+0": "L",
            "-1,+0": "L",
            "+0,+1": "L",
            "+0,-1": "L",
        })
        self.assertFalse(context["touches_other_open_water"])
        self.assertTrue(context["cardinally_enclosed_by_land"])


if __name__ == "__main__":
    unittest.main()
