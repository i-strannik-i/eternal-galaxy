import unittest

from build_new_eden_group5_relocation_candidate import (
    add_relocated_group_sample,
    remove_old_group_sample,
)


class Group5RelocationCandidateTests(unittest.TestCase):
    def test_old_group_sample_becomes_ocean(self):
        code, changed = remove_old_group_sample("L", True, False)
        self.assertEqual(code, "O")
        self.assertTrue(changed)

    def test_old_group_sample_covered_by_other_land_is_preserved(self):
        code, changed = remove_old_group_sample("L", True, True)
        self.assertEqual(code, "L")
        self.assertFalse(changed)

    def test_old_group_removal_rejects_non_land_sample(self):
        with self.assertRaises(ValueError):
            remove_old_group_sample("S", True, False)

    def test_new_group_is_added_only_over_ocean(self):
        code, changed = add_relocated_group_sample("O", True)
        self.assertEqual(code, "L")
        self.assertTrue(changed)

    def test_new_group_rejects_overlap_with_other_surface(self):
        with self.assertRaises(ValueError):
            add_relocated_group_sample("S", True)

    def test_samples_outside_old_and_new_group_are_unchanged(self):
        self.assertEqual(remove_old_group_sample("L", False, False), ("L", False))
        self.assertEqual(add_relocated_group_sample("O", False), ("O", False))


if __name__ == "__main__":
    unittest.main()
