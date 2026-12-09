import unittest

from validate_new_eden_topology import point_in_feature, point_in_polygon, point_in_ring


class TopologyGeometryTests(unittest.TestCase):
    def setUp(self):
        self.square = [[0, 0], [4, 0], [4, 4], [0, 4], [0, 0]]

    def test_point_inside_ring(self):
        self.assertTrue(point_in_ring((2, 2), self.square))

    def test_point_outside_ring(self):
        self.assertFalse(point_in_ring((5, 2), self.square))

    def test_polygon_hole_is_excluded(self):
        hole = [[1, 1], [3, 1], [3, 3], [1, 3], [1, 1]]
        self.assertFalse(point_in_polygon((2, 2), [self.square, hole]))
        self.assertTrue(point_in_polygon((0.5, 0.5), [self.square, hole]))

    def test_multipolygon_is_supported(self):
        feature = {
            "geometry": {
                "type": "MultiPolygon",
                "coordinates": [
                    [self.square],
                    [[[10, 10], [12, 10], [12, 12], [10, 12], [10, 10]]],
                ],
            }
        }
        self.assertTrue(point_in_feature((11, 11), feature))
        self.assertFalse(point_in_feature((6, 6), feature))


if __name__ == "__main__":
    unittest.main()
