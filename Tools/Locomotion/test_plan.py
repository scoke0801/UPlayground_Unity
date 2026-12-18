"""동일 전진 참조와 실제 방향 키를 구분한다."""
import unittest

from plan import forward_only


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
