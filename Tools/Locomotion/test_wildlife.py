"""야생동물의 이동 상태별 배율과 로컬 참조를 합성 자료로 검사한다."""
import unittest
from pathlib import Path
from unittest.mock import patch

if __package__:
    from . import wildlife
else:
    import wildlife


def profile(**changes):
    data = dict(IsFlying=0, UseStagedResponse=1, AlertDistance=6, AvoidDistance=4,
                FleeDistance=2, AvoidSpeed=1.6, MoveSpeed=0.75, FleeSpeed=5,
                WalkCycleSpeed=0.75, RunCycleSpeed=3.5, PlaybackSpeedRange="{x: 0.35, y: 1.8}")
    data.update(changes)
    return "\n".join(f"  {k}: {v}" for k, v in data.items())


def clip(local_id, guid="a"):
    return f"{{fileID: {local_id}, guid: {guid * 32}, type: 2}}"


def calibrated(**changes):
    values = dict(Move=clip(3), Flee=clip(4), StrideMoveClip=clip(3), StrideFleeClip=clip(4),
                  StrideMoveSpeed=1.06, StrideFleeSpeed=3.2, RunWhenAvoiding=0, SharedGroundGait=0)
    values.update(changes)
    return profile(**values)


class WildlifeTests(unittest.TestCase):
    def test_accelerating_escape_bridges_two_non_overlapping_speeds(self):
        def chosen(speed):
            row = wildlife.speeds(calibrated(StrideMoveSpeed=.18, StrideFleeSpeed=2.021355,
                                            StrideAvoidClip=clip(5, "c"), StrideAvoidSpeed=.36,
                                            RunWhenAvoiding=1, FleeSpeed=speed))
            return row["도주선택키"], row["도주기준mps"]
        self.assertEqual(chosen(.22), ("Move", .18))
        self.assertEqual(chosen(.4), ("StrideAvoidClip", .36))
        self.assertEqual(chosen(.95), ("Flee", 2.021355))

    def test_short_hop_keeps_full_escape_pace(self):
        row = wildlife.speeds(calibrated(MoveSpeed=.18, WalkCycleSpeed=.18, StrideMoveSpeed=0,
                                        AvoidSpeed=.4, FleeSpeed=1, StrideFleeSpeed=2.021355,
                                        StrideAvoidClip=clip(5, "c"), StrideAvoidSpeed=.36, RunWhenAvoiding=1))
        self.assertEqual(row["회피선택키"], "StrideAvoidClip")
        self.assertEqual(row["회피선택클립fileID"], "5")
        self.assertEqual(row["회피상한초과mps"], 0)
        self.assertEqual(row["회피기준mps"], .36)
        self.assertEqual(row["도주선택키"], "Flee")
        self.assertEqual(row["도주기준mps"], 2.021355)

    def test_missing_short_hop_does_not_claim_a_correction(self):
        row = wildlife.speeds(calibrated(StrideAvoidClip=clip(5), StrideAvoidSpeed=0, RunWhenAvoiding=1))
        self.assertEqual(row["전용회피적용"], 0)
        self.assertNotEqual(row["회피선택키"], "StrideAvoidClip")
        self.assertIn("회피", row["미적용보폭검토"])

    def test_avoid_uses_walk_and_flee_uses_run(self):
        row = wildlife.speeds(profile())
        self.assertEqual(row["회피필요배율"], 2.133333)
        self.assertEqual(row["회피제한후배율"], 1.8)
        self.assertEqual(row["회피상한초과mps"], 0.25)
        self.assertEqual(row["도주제한후배율"], 1.428571)
        self.assertEqual(row["속도검토"], "회피 상한 초과")

    def test_no_avoid_or_fallback_to_walk(self):
        for values in (dict(FreezesWhenApproached=1), dict(AvoidDistance=2), dict(AlertDistance=2)):
            row = wildlife.speeds(profile(**values))
            self.assertEqual(row["회피목표mps"], "")
            self.assertEqual(row["속도검토"], "")
        self.assertEqual(wildlife.speeds(profile(AvoidSpeed=0))["회피목표mps"], 0.75)

    def test_no_ground_clamp_for_flight_or_unstaged(self):
        for values in (dict(IsFlying=1), dict(UseStagedResponse=0)):
            row = wildlife.speeds(profile(**values))
            self.assertEqual(row["지상배율적용"], 0)
            self.assertNotIn("도주필요배율", row)

    def test_clamp_edges_and_invalid_data(self):
        row = wildlife.speeds(profile(AvoidSpeed=1.35, RunCycleSpeed=20))
        self.assertEqual(row["속도검토"], "도주 하한 미달")
        self.assertEqual(row["도주제한후배율"], 0.35)
        for values in (dict(WalkCycleSpeed=0), dict(PlaybackSpeedRange="{x: 1, y: 0.1}")):
            with self.assertRaises(ValueError):
                wildlife.speeds(profile(**values))

    def test_positive_measurements_override_independently_and_keep_manual_values(self):
        row = wildlife.speeds(calibrated())
        self.assertEqual((row["보폭활성"], row["걷기기준출처"], row["달리기기준출처"]),
                         (1, "StrideMoveSpeed", "StrideFleeSpeed"))
        self.assertEqual((row["수동걷기기준mps"], row["수동달리기기준mps"]), ("0.75", "3.5"))
        self.assertEqual((row["회피상한mps"], row["수동회피상한초과mps"], row["회피상한초과mps"]),
                         (1.908, .25, 0))
        self.assertEqual((row["도주선택클립fileID"], row["도주상한mps"]), ("4", 5.76))
        row = wildlife.speeds(calibrated(StrideMoveSpeed=0, StrideFleeSpeed=-1))
        self.assertEqual((row["보폭활성"], row["회피기준mps"], row["도주기준mps"]), (1, .75, 3.5))
        row = wildlife.speeds(calibrated(StrideFleeSpeed=0))
        self.assertEqual((row["걷기기준출처"], row["달리기기준출처"]), ("StrideMoveSpeed", "RunCycleSpeed"))

    def test_mismatch_in_either_clip_disables_both_values_and_switches(self):
        for changed in (dict(StrideMoveClip=clip(3, "b")), dict(StrideFleeClip=clip(3)),
                        dict(StrideMoveClip="{fileID: 0}"), dict(StrideFleeClip="", Flee="")):
            row = wildlife.speeds(calibrated(**changed, RunWhenAvoiding=1, SharedGroundGait=1))
            self.assertEqual((row["보폭활성"], row["회피달리기적용"], row["보행공유적용"]), (0, 0, 0))
            self.assertTrue(row["미적용보폭검토"])
            self.assertEqual((row["회피선택키"], row["도주선택키"], row["회피상한초과mps"]), ("Move", "Flee", .25))
            self.assertEqual((row["회피기준mps"], row["도주기준mps"]), (.75, 3.5))

    def test_avoid_switch_requires_overlap_and_includes_entry_equality(self):
        for speed, run, expected in ((1.35, 3.5, "Flee"), (1.349, 3.5, "Move"),
                                     (1.35, 4, "Move"), (1.4, 4, "Move"), (2, .75, "Move")):
            row = wildlife.speeds(calibrated(StrideMoveSpeed=0, StrideFleeSpeed=run,
                                             RunWhenAvoiding=1, AvoidSpeed=speed))
            self.assertEqual(row["회피선택키"], expected)
            self.assertEqual(row["회피선택클립fileID"], "4" if expected == "Flee" else "3")
            self.assertAlmostEqual(row["회피상한mps"], (run if expected == "Flee" else .75) * 1.8)
        row = wildlife.speeds(calibrated(FreezesWhenApproached=1, RunWhenAvoiding=1))
        self.assertEqual(row["회피선택키"], "")
        self.assertNotIn("회피필요배율", row)

    def test_geometric_entry_hysteresis_and_inactive_source(self):
        row = wildlife.speeds(calibrated(StrideMoveSpeed=1, StrideFleeSpeed=2.25,
                                        RunWhenAvoiding=1, FleeSpeed=1.49, AvoidSpeed=1.401))
        self.assertEqual((row["도주선택키"], row["회피선택키"]), ("Move", "Move"))
        selected = wildlife.selected_slots(row, 1, 2.25, running=True)
        self.assertEqual((selected["도주"], selected["회피"]), ("Flee", "Flee"))
        row.update({"도주목표mps": 1.25, "회피목표mps": 1.4})
        selected = wildlife.selected_slots(row, 1, 2.25, running=True)
        self.assertEqual((selected["도주"], selected["회피"]), ("Move", "Move"))
        row.update({"도주목표mps": 1.5, "회피목표mps": 1.8})
        self.assertEqual(wildlife.selected_slots(row, 1, 2.25)["도주"], "Flee")
        row.update({"보폭활성": 0, "도주목표mps": .5})
        self.assertEqual(wildlife.selected_slots(row, 1, 2.25)["도주"], "Flee")

    def test_shared_move_wins_over_avoid_and_flee(self):
        row = wildlife.speeds(calibrated(RunWhenAvoiding=1, SharedGroundGait=1, AvoidSpeed=2))
        self.assertEqual((row["회피선택키"], row["도주선택키"], row["도주선택클립fileID"]), ("Move", "Move", "3"))
        self.assertEqual((row["도주기준mps"], row["도주상한mps"], row["도주상한초과mps"]), (1.06, 1.908, 3.092))
        self.assertEqual((row["StrideFleeClipfileID"], row["달리기기준mps"]), ("4", "3.2"))

    def test_non_ground_or_nested_fields_never_activate_calibration(self):
        for change in (dict(IsFlying=1), dict(UseStagedResponse=0)):
            row = wildlife.speeds(calibrated(**change))
            self.assertEqual(row["보폭활성"], 0)
            self.assertTrue(row["미적용보폭검토"])
            self.assertNotIn("도주필요배율", row)
        raw = profile(Move=clip(3), Flee=clip(4), StrideMoveSpeed=1)
        row = wildlife.speeds(raw + f"\n  Nested:\n    StrideMoveClip: {clip(3)}\n    StrideFleeClip: {clip(4)}")
        self.assertEqual((row["보폭활성"], row["회피기준mps"]), (0, .75))

    def test_clip_file_id_must_belong_to_animation(self):
        text = "--- !u!74 &-10\nAnimationClip:\n  m_Name: A\n    path: Body/Foot\n--- !u!1 &22\nGameObject:\n"
        with patch.object(Path, "is_file", return_value=True), patch.object(Path, "read_text", return_value=text):
            details, paths, issue = wildlife.read_clip(Path("A.anim"), "-10")
            self.assertEqual((details["클립명"], paths, issue), ("A", {"Body/Foot"}, ""))
            for wrong in ("22", "0"):
                self.assertTrue(wildlife.read_clip(Path("A.anim"), wrong)[2])

    def test_same_guid_different_clip_ids_and_required_slots(self):
        key = "a" * 32
        data = (f"  Move: {{fileID: 3, guid: {key}, type: 2}}\n"
                f"  Flee: {{fileID: 4, guid: {key}, type: 2}}\n"
                "  Hop: {fileID: 0}\n")
        text = ("--- !u!74 &3\nAnimationClip:\n  m_Name: A\n  m_LoopTime: 1\n    path: Root\n"
                "--- !u!74 &4\nAnimationClip:\n  m_Name: B\n  m_LoopTime: 1\n    path: Root\n")
        with patch.object(Path, "is_file", return_value=True), patch.object(Path, "read_text", return_value=text):
            rows, paths = wildlife.profile_clips(data, {key: Path("clips.anim")}, {})
        self.assertEqual((rows["Move"]["클립명"], rows["Flee"]["클립명"]), ("A", "B"))
        self.assertEqual(rows["Move"]["이름제외SHA256"], rows["Flee"]["이름제외SHA256"])
        self.assertEqual(paths, {"Move": {"Root"}, "Flee": {"Root"}})
        self.assertTrue(rows["Idle"]["확인사항"])
        self.assertNotIn("Hop", rows)

    def test_animator_is_local_and_paths_start_below_it(self):
        objects = wildlife.documents("""--- !u!1 &1
GameObject:
  m_Name: Outside
--- !u!4 &2
Transform:
  m_GameObject: {fileID: 1}
  m_Father: {fileID: 0}
--- !u!4 &3
Transform:
  m_GameObject: {fileID: 4}
  m_Father: {fileID: 2}
--- !u!1 &5
GameObject:
  m_Name: Body
--- !u!4 &6
Transform:
  m_GameObject: {fileID: 5}
  m_Father: {fileID: 3}
""")
        self.assertEqual(wildlife.animator_paths(objects, "  m_GameObject: {fileID: 4}"), {"Body"})


if __name__ == "__main__":
    unittest.main()
