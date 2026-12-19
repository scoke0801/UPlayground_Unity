"""동일 전진 참조와 실제 방향 키를 구분한다."""
import unittest

from plan import forward_only, player_rate


class PlayerRateTests(unittest.TestCase):
    def test_walk_reaches_weak_input(self):
        rate = player_rate(1.73964, 4.76097, 7.42173)
        self.assertEqual(rate, 1.58)
        self.assertGreater(1.73964 * rate, 2.722)

    def test_transition_uses_relative_rate(self):
        self.assertEqual(player_rate(2, 4.5, 7), 1.5)

    def test_faster_gait_still_sets_ceiling(self):
        self.assertEqual(player_rate(2.54994, 4.32483, 0), 1.503)
        self.assertEqual(player_rate(3, 5, 6.5), 1.538)

    def test_missing_gaits(self):
        self.assertEqual(player_rate(0, 5, 0), 1.3)
        self.assertEqual(player_rate(2, 0, 0), 1.5)
        self.assertEqual(player_rate(0, 0, 0), 0)


def motion(key, asset, weapon=""):
    return dict(slot="Motion.Locomotion." + key, asset=asset, map=weapon)


class ForwardOnlyTests(unittest.TestCase):
    def setUp(self):
        self.basic = [motion("Walk", "a"), motion("Run", "b"), motion("Sprint", "c")]

    def test_repeat_is_no_strafe(self):
        self.assertTrue(forward_only(self.basic + [motion("Walk.B", "a")]))

    def test_strafe_or_back(self):
        for key in ("Walk.B", "Run.F.R45", "Walk.F.L90"):
            self.assertFalse(forward_only(self.basic + [motion(key, "motion")]))

    def test_weapon_equipped(self):
        self.assertFalse(forward_only(self.basic + [motion("Walk", "a", "weapon")]))

    def test_invalid(self):
        for values in (self.basic[1:], [], [motion("Walk", ""), motion("Run", "b")]):
            self.assertFalse(forward_only(values))


if __name__ == "__main__":
    unittest.main()
