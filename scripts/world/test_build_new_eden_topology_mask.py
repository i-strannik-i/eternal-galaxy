import unittest

from build_new_eden_topology_mask import classify_candidates, point_in_polygon, point_in_ring


class TopologyMaskGeometryTests(unittest.TestCase):
    def setUp(self):
        self.square = [[0, 0], [4, 0], [4, 4], [0, 4], [0, 0]]

    def test_point_in_ring(self):
        self.assertTrue(point_in_ring((2, 2), self.square))
        self.assertFalse(point_in_ring((5, 2), self.square))

    def test_polygon_hole(self):
        hole = [[1, 1], [3, 1], [3, 3], [1, 3], [1, 1]]
        self.assertFalse(point_in_polygon((2, 2), [self.square, hole]))
        self.assertTrue(point_in_polygon((0.5, 0.5), [self.square, hole]))

    def test_surface_priority(self):
        def bucket(polygon):
            return [((0, 0, 4, 4), polygon)]

        indexes = {
            "K": bucket([self.square]),
            "W": bucket([self.square]),
            "S": bucket([self.square]),
            "L": bucket([self.square]),
        }
        self.assertEqual(classify_candidates((2, 2), indexes), "K")
        indexes["K"] = []
        self.assertEqual(classify_candidates((2, 2), indexes), "W")
        indexes["W"] = []
        self.assertEqual(classify_candidates((2, 2), indexes), "S")
        indexes["S"] = []
        self.assertEqual(classify_candidates((2, 2), indexes), "L")
        indexes["L"] = []
        self.assertEqual(classify_candidates((2, 2), indexes), "O")


if __name__ == "__main__":
    unittest.main()
