import math
import unittest

from check_new_eden_spatial_contract import (
    TARGET, centre, draft_surface, from_xyz, grid_index, near_points, normalize, project, to_xyz,
)


class SpatialContractTests(unittest.TestCase):
    def test_axes_and_round_trip(self):
        for point, expected in (((0, 0), (1, 0, 0)), ((90, 0), (0, 0, 1))):
            for actual, component in zip(to_xyz(*point), expected):
                self.assertAlmostEqual(actual, component)
        for point in ((89.75, -29.75), (-179.75, 89.75), (179.75, -89.75), (0, 0)):
            lon, lat, radius = from_xyz(*to_xyz(*point, radius=100))
            self.assertAlmostEqual(lon, point[0])
            self.assertAlmostEqual(lat, point[1])
            self.assertAlmostEqual(radius, 100)

    def test_seam(self):
        for longitude in (-540, -180, 180, 540):
            self.assertEqual(normalize(longitude, 10), (-180, 10))
            self.assertEqual(to_xyz(longitude, 10), to_xyz(-180, 10))
            self.assertEqual(grid_index(longitude, 10, 0.5)[0], 0)
        self.assertEqual(grid_index(math.nextafter(180, 0), 0, 0.5)[0], 719)
        self.assertEqual(grid_index(math.nextafter(-180, 0), 0, 0.5)[0], 0)
        self.assertEqual(grid_index(math.nextafter(-180, -181), 0, 0.5)[0], 719)

    def test_poles_are_one_point_without_a_sample(self):
        for y in (-90, 90):
            for x in (-180, 0, 123, 180):
                self.assertEqual(to_xyz(x, y, radius=100), (0, math.copysign(100, y), 0))
            self.assertEqual(from_xyz(*to_xyz(0, y)), (None, float(y), 1.0))
            with self.assertRaises(ValueError):
                grid_index(0, y, 0.5)
        self.assertEqual(grid_index(0, math.nextafter(90, 0), 1), (180, 179))
        self.assertEqual(grid_index(0, math.nextafter(-90, 0), 1), (180, 0))

    def test_edges_go_east_and_north(self):
        self.assertEqual(grid_index(90, -30, 0.5), (540, 120))
        self.assertEqual(grid_index(math.nextafter(90, 0), math.nextafter(-30, -31), 0.5), (539, 119))
        self.assertEqual(grid_index(90, -30, 1), (270, 60))
        self.assertEqual(grid_index(math.nextafter(90, 0), math.nextafter(-30, -31), 1), (269, 59))
        self.assertEqual(grid_index(*centre(539, 120, 0.5), 1), (269, 60))

    def test_rejects_invalid_coordinates_or_radius(self):
        for point in ((float("nan"), 0), (0, float("inf")), (0, -90.001)):
            with self.assertRaises(ValueError):
                to_xyz(*point)
        with self.assertRaises(ValueError):
            grid_index(0, 0, 2)
        with self.assertRaises(ValueError):
            from_xyz(0, 0, 0)
        with self.assertRaises(ValueError):
            to_xyz(0, 0, radius=-1)

    def test_draft_overlay_retains_water_priority(self):
        for matches, expected in (([], "ocean"), (["land"], "land"),
                                  (["land", "water"], "water"), (["water", "land", "lake"], "lake")):
            self.assertEqual(draft_surface(iter(matches)), expected)

    def test_camera_zoom_keeps_target_and_enlarges_nearby_offset(self):
        self.assertEqual(len(set(near_points())), 720)
        for distance in (2, 5):
            for axis in project(to_xyz(*TARGET), distance):
                self.assertAlmostEqual(axis, 0)
        point = to_xyz(101.25, -30.25)
        self.assertGreater(math.hypot(*project(point, 2)), math.hypot(*project(point, 5)))


if __name__ == "__main__":
    unittest.main()
