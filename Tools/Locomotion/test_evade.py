"""회피 진행률과 프레임 결합의 경계 조건을 검사한다."""
import tempfile
import unittest
from pathlib import Path

if __package__:
    from . import evade
else:
    import evade


class EvadeTests(unittest.TestCase):
    def setUp(self):
        self.data = []
        for i, (clip, root) in enumerate([(0, 0), (.6, .3), (2, 1), (2, 1)]):
            self.data.append(dict(frame=i, unity=70+i, slot="Motion.Action.Dodge.B",
                                  state="JumpBack" if 0 < i < 3 else "Idle", stable=1,
                                  odometerX=0, odometerZ=clip, rootX=0, rootY=0, rootZ=root, HipsY=.2,
                                  kccX=0, kccZ=1, invincible=0))

    def test_different_budget_same_phase(self):
        m = evade.measure(self.data)
        self.assertEqual((m["kcc_m"], m["clip_m"]), (1, 2))
        self.assertEqual((m["angle_deg"], m["phase_mae_pp"]), (0, 0))

    def test_reverse_and_early_stop_are_distinct(self):
        self.data[1].update(rootZ=-1, stable=0)
        self.data[2].update(rootZ=-1)
        m = evade.measure(self.data)
        self.assertEqual(m["angle_deg"], 180)
        self.assertEqual(m["phase_mae_pp"], 35)
        self.assertEqual(m["airborne"], 1)

    def test_torso_turn_follows_actual_travel_independently_of_root_data(self):
        points = [dict(ChestX=x, ChestY=y, ChestZ=z, HipsX=0, HipsY=0, HipsZ=0)
                  for x, y, z in [(0, 1, 0), (.6, 0, .8), (0, -1, 0), (-.6, 0, -.8), (0, 1, 0)]]
        self.assertEqual(evade.torso_rotation(points, 3+4j), 360)
        self.assertEqual(evade.torso_rotation(points, -3-4j), -360)
        self.assertIsNone(evade.torso_rotation(points, -4+3j))
        self.assertIsNone(evade.torso_rotation(points, 0j))
        self.assertIsNone(evade.torso_rotation(points[::2], 3+4j))

    def test_short_step_does_not_get_coerced_into_a_full_roll(self):
        for row in self.data:
            row.update(ChestX=0, ChestY=.45, ChestZ=row["rootZ"], HipsX=0, HipsZ=row["rootZ"])
            if row["state"] == "JumpBack":
                row.update(state="Dash", slot="Motion.Action.Dash.B")
        self.assertEqual(evade.measure(self.data)["torso_turn_deg"], 0)

    def test_incomplete_interval(self):
        with self.assertRaises(ValueError):
            evade.measure(self.data[:-1])

    def test_render_interpolation_cannot_mask_zero_motor_speed(self):
        self.data[1].update(kccZ=0, invincible=1)
        m = evade.measure(self.data)
        self.assertEqual((m["moving_frames"], m["stalled_frames"], m["protected_frames"]), (2, 1, 1))

    def test_invalid_sample_does_not_pass_as_small_error(self):
        self.data[1].update(odometerX=float("nan"))
        with self.assertRaises(ValueError):
            evade.measure(self.data)

    def test_old_capture_protection_is_unknown(self):
        for row in self.data:
            del row["invincible"]
        self.assertIsNone(evade.measure(self.data)["protected_frames"])

    def test_even_consistent_tables_cannot_skip_a_frame(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            self.data[-1].update(unity=74)
            for file in ("control", "frames", "pose"):
                evade.write(folder / f"{file}.csv", self.data)
            with self.assertRaises(ValueError):
                evade.timeline(folder)

    def test_stationary_is_not_perfect_alignment(self):
        self.data[2].update(rootZ=0)
        with self.assertRaises(ValueError):
            evade.measure(self.data)

    def test_reject_mismatched_unity_frames(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            for file in ("control", "frames"):
                evade.write(folder / f"{file}.csv", self.data)
            self.data[2].update(unity=73)
            evade.write(folder / "pose.csv", self.data)
            with self.assertRaises(ValueError):
                evade.timeline(folder)
