import unittest

from audit_targon_island_group_5 import cell_footprint_intersection


class TargonIslandOverlapTests(unittest.TestCase):
    def test_detects_corner_intrusion_without_center_overlap(self):
        polygon = [[
            [0.0, 0.0], [1.0, 0.0], [1.0, 1.0],
            [0.0, 1.0], [0.0, 0.0],
        ]]
        result = cell_footprint_intersection(1.25, 0.25, polygon)
        self.assertIsNotNone(result)
        self.assertFalse(result["center_inside_targon"])
        self.assertEqual(result["relation"], "cell_corner_intrudes_into_targon")

    def test_detects_boundary_crossing_without_corner_inside(self):
        polygon = [[
            [0.0, 0.2], [1.0, 0.2], [1.0, 0.3],
            [0.0, 0.3], [0.0, 0.2],
        ]]
        result = cell_footprint_intersection(0.5, 0.75, polygon)
        self.assertIsNotNone(result)
        self.assertEqual(result["relation"], "boundary_crosses_cell_footprint")

    def test_ignores_non_intersecting_cell(self):
        polygon = [[
            [0.0, 0.0], [1.0, 0.0], [1.0, 1.0],
            [0.0, 1.0], [0.0, 0.0],
        ]]
        self.assertIsNone(cell_footprint_intersection(2.0, 2.0, polygon))


if __name__ == "__main__":
    unittest.main()
