"""실제 기록과 분리한 소규모 LocCapture 회귀 검사."""
import csv
import json
import tempfile
import unittest
from pathlib import Path

if __package__:
    from . import play_control as pc
else:
    import play_control as pc


class PlayControlTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.folder = Path(temp.name) / "capture"
        self.folder.mkdir()
        self.out = self.folder.parent / "report"
        self.frames, self.controls, self.events = [], [], []
        for f in range(32):
            self.frames.append(dict(frame=f, unity=f+70, timeScale=1, dt=.05, unscaledDt=.05,
                                    motion="Move", weapon="NoWeapon", set="Set", clip="Walk",
                                    clipTime=f/5, stateRate=1, graphRate=1, strideRate=1, yaw=0,
                                    dx=.1 if f else "NaN", dz=0 if f else "NaN",
                                    kccX=2, kccZ=0, stable=1))
            self.controls.append(dict(frame=f, unity=f+70, state="GroundMove", blocked=0,
                                      slot="Motion.Locomotion.Walk", clipCycles=f/10))

    def add_event(self, frame, **overrides):
        event = dict(frame=frame, unity=70+frame, motion="Move", event="FootstepEvent",
                     clipCycles=self.controls[frame]["clipCycles"], start=.4, foot="L", release=0)
        self.events.append({**event, **overrides})

    def write(self, legacy=False):
        for name, columns, rows in (("frames", pc.FRAME_FIELDS, self.frames),
                                    ("control", pc.CONTROL_FIELDS, self.controls),
                                    ("events", pc.EVENT_FIELDS + ("" if legacy else " foot release"), self.events)):
            with (self.folder / (name + ".csv")).open("w", encoding="utf-8-sig", newline="") as dest:
                writer = csv.DictWriter(dest, fieldnames=columns.split(), extrasaction="ignore")
                writer.writeheader()
                writer.writerows(rows)

    def analyze(self, legacy=False):
        self.write(legacy)
        return pc.analyze(self.folder)

    def test_control_rows_missing_or_wrong_unity_id_are_rejected(self):
        self.controls[2]["unity"] += 1
        with self.assertRaises(ValueError):
            self.analyze()
        self.controls[2]["unity"] -= 1
        self.controls.pop(5)
        with self.assertRaises(ValueError):
            self.analyze()
        self.frames.pop(5)
        with self.assertRaises(ValueError):
            self.analyze()

    def test_missing_events_file_and_damaged_header_are_rejected(self):
        self.write()
        path = self.folder / "events.csv"
        path.unlink()
        with self.assertRaises(OSError):
            pc.analyze(self.folder)
        path.write_text("frame,unity,clipCycles,event,start,foot,release\n", encoding="utf-8")
        with self.assertRaises(ValueError):
            pc.analyze(self.folder)
        self.frames[2]["dt"] = "NaN"
        with self.assertRaises(ValueError):
            self.analyze()

    def test_event_late_by_one_frame_matches_once_across_transition(self):
        self.add_event(2, clipCycles=.1)
        self.add_event(3, unity=72, start=.6, clipCycles=.2)
        self.frames[3]["motion"] = self.frames[4]["motion"] = "Other"
        summary, tables = self.analyze()
        self.assertEqual([1, 2], [e["matchedFrame"] for e in tables["events"]])
        self.assertEqual((summary["requests"], summary["offsetEvents"]), (2, 2))
        self.events[-1]["unity"] = 71
        with self.assertRaises(ValueError):
            self.analyze()
        self.events[-1].update(unity=73, motion="Missing")
        with self.assertRaises(ValueError):
            self.analyze()

    def test_release_and_two_feet_do_not_count_as_duplicates(self):
        for f in (2, 12, 22):
            self.add_event(f)
            self.add_event(f, release=1)
            self.add_event(f, foot="R")
            self.add_event(f, start=.42)
        self.add_event(26, event="SpawnSkillEvent", start=1.2, foot="", release="")
        result, tables = self.analyze()
        self.assertEqual((result["requests"], result["releases"], result["unclassified"]), (9, 3, 0))
        self.assertEqual(len(tables["loops"]), 4)
        self.assertEqual((result["repeats"], result["duplicateCandidates"], result["missingCandidates"]),
                         (8, 0, 0))
        self.assertEqual(result["loopByKind"]["발소리 요청"]["repeats"], 6)
        self.assertEqual(result["loopByKind"]["해제"]["repeats"], 2)
        self.events[2]["release"] = 2
        with self.assertRaises(ValueError):
            self.analyze()

    def test_legacy_timestamps_and_missing_and_duplicate_candidates(self):
        for f in (2, 22, 22):
            self.add_event(f)
        result, tables = self.analyze(legacy=True)
        self.assertIsNone(result["requests"])
        self.assertIsNone(result["releases"])
        self.assertEqual(result["unclassified"], 3)
        self.assertIn("구분 불가", result["eventFormat"])
        self.assertEqual((result["missingCandidates"], result["duplicateCandidates"]), (1, 1))
        self.assertEqual(tables["loops"][0]["missingNearFrames"], "12")

    def test_loop_uses_clip_cycles_despite_speed_change_and_wall_contact(self):
        for f in range(11, len(self.frames)):
            self.frames[f].update(timeScale=.5, dt=.025, strideRate=.5, clipTime=2+(f-10)/10)
            self.controls[f].update(clipCycles=1+(f-10)/20)
        self.controls[13]["blocked"] = 1
        self.add_event(2)
        self.add_event(14)
        result, tables = self.analyze()
        self.assertEqual((result["repeats"], result["missingCandidates"]), (1, 0))
        self.assertFalse(result["shortGaits"])
        self.assertEqual(result["wallFrames"], {"제외": 1})
        self.assertEqual(len(tables["segments"]), 4)
        self.assertIsNone(tables["segments"][1]["speedFirst"])
        self.assertIsNone(tables["segments"][1]["accelFirst"])
        self.assertAlmostEqual(result["gameSeconds"], 11*.05 + 21*.025)

    def test_adjacent_frames_across_cycle_edge_are_a_repeat_not_a_gap(self):
        # 0.9에서 실행한 이벤트가 다음 바퀴에서는 2.0에 평가돼도 가운데 한 바퀴가 비지 않았다.
        self.add_event(9)
        self.add_event(20)
        self.add_event(30)
        result, _ = self.analyze()
        self.assertEqual((result["repeats"], result["missingCandidates"], result["duplicateCandidates"]),
                         (2, 0, 0))

    def test_interruption_and_unseen_boundaries_are_not_short_or_missing(self):
        self.add_event(2)
        self.add_event(22)
        self.frames[10].update(timeScale=0, dt=0)
        self.frames[11].update(dt=0)
        self.frames[12].update(graphRate=0)
        self.frames[13].update(dx=55, yaw=180)
        self.controls[0]["slot"] = self.controls[-1]["slot"] = "Motion.Locomotion.Run"
        result, tables = self.analyze()
        self.assertEqual(result["paused"], [[10, 11]])
        self.assertEqual((result["repeats"], result["missingCandidates"]), (0, 0))
        self.assertFalse(result["shortGaits"])
        resumed = next(s for s in tables["segments"] if s["firstFrame"] == 13)
        self.assertIsNone(resumed["speedFirst"])
        self.assertIsNone(resumed["yawStepFirst"])
        self.assertEqual(resumed["accelMax"], 0)

    def test_clip_reset_and_equipment_switch_do_not_connect_loops(self):
        self.add_event(2)
        for f in range(10, 32):
            self.controls[f]["clipCycles"] -= 1
            self.frames[f]["clipTime"] -= 2
        self.add_event(12)
        for f in range(20, 32):
            self.frames[f].update(weapon="Weapon", set="Other")
        result, tables = self.analyze()
        self.assertEqual(result["changeFrames"]["weapon"], [20])
        self.assertEqual(len(tables["loops"]), 3)
        self.assertEqual((result["repeats"], result["missingCandidates"]), (0, 0))
        self.assertFalse(result["shortGaits"])

    def test_no_events_do_not_establish_source_or_repetition(self):
        result, tables = self.analyze()
        self.assertEqual((result["repeats"], result["missingCandidates"]), (0, 0))
        self.assertEqual(tables["loops"][0]["kind"], "발소리 이벤트 미관측")
        self.assertNotIn("events", tables["loops"][0])

    def test_wall_uses_kcc_and_actual_slot_instead_of_state_or_rendered_speed(self):
        for f in range(3, 8):
            self.controls[f]["blocked"] = 1
        self.controls[3]["slot"] = "Motion.Locomotion.Idle"
        self.frames[3].update(kccX=0, dx=.2)
        self.frames[4].update(kccX=0)
        self.frames[5].update(strideRate=.5)
        self.frames[6].update(strideRate=.4, stable=0)
        self.frames[7].update(strideRate=.5, kccX="NaN", kccZ="NaN")
        self.frames[8].update(strideRate=.33)
        result, tables = self.analyze()
        self.assertEqual(result["wallFrames"], {"정지·대기": 1, "정지·보행 후보": 1, "이동·감속 후보": 1, "제외": 2})
        self.assertEqual(result["wallCandidates"], [[4, 5]])
        self.assertEqual(tables["segments"][1]["kccFirst"], 0)
        self.assertEqual(tables["segments"][1]["speedFirst"], 4)

    def test_only_complete_short_gait_and_extreme_frames_are_marked(self):
        self.controls[5]["slot"] = "Motion.Locomotion.Run"
        self.frames[4]["yaw"] = 359
        self.frames[5].update(yaw=2, dx=.3, strideRate=1.4)
        self.controls[9]["blocked"] = 1
        result, tables = self.analyze()
        self.assertEqual(result["shortGaits"], [5])
        self.assertEqual(result["directGaitChanges"], [5, 6])
        self.assertEqual(result["changes"]["slot"], 2)
        run = tables["segments"][1]
        self.assertEqual((run["firstFrame"], run["lastFrame"], run["yawStepMax"]), (5, 5, 3))
        self.assertEqual(run["yawTravelDeg"], 3)
        self.assertAlmostEqual(run["speedMax"], 6)
        self.assertAlmostEqual(run["accelMax"], 80)
        self.assertEqual((run["strideRateMax"], run["strideRateMaxFrame"]), (1.4, 5))

    def test_action_rate_is_only_a_candidate_and_death_is_excluded(self):
        for frame, state in enumerate(("Attack", "Dodge", "Hit", "Death", "Hit")):
            self.controls[frame].update(state=state, blocked=1)
            self.frames[frame].update(strideRate=1.2)
        self.frames[4].update(dt=0)
        result, _ = self.analyze()
        self.assertEqual(result["actionRateCandidates"], [[0, 2]])
        self.assertEqual(result["actionFrames"], {"attack": 1, "evade": 1, "hit": 1})
        self.assertEqual(result["deathFrames"], 1)
        self.assertEqual(result["gaitFrames"], 27)
        self.assertEqual(result["wallFrames"], {"제외": 5})

    def test_hit_stop_keeps_state_change_and_drops_derivatives(self):
        self.controls[3].update(state="Hit", slot="Motion.Reaction.Hit.F")
        self.frames[3].update(timeScale=.08, graphRate=.05, stateRate=0, dx=8)
        summary, tables = self.analyze()
        self.assertEqual(summary["changeFrames"]["state"], [3, 4])
        self.assertEqual(summary["actionFrames"]["hit"], 1)
        self.assertFalse(summary["actionRateCandidates"])
        hit = tables["segments"][1]
        self.assertEqual((hit["stateRateFirst"], hit["strideRateFirst"]), (0, 1))
        self.assertEqual(summary["rootDeltaSamples"], 29)
        self.assertAlmostEqual(summary["rootTravelM"], 2.9)
        self.assertIsNone(hit["speedFirst"])

    def test_death_without_clip_is_not_a_zero_speed_measurement(self):
        for frame, control in zip(self.frames, self.controls):
            frame.update(clip="None", clipTime="NaN", stateRate="NaN")
            control.update(state="Death", clipCycles="NaN")
        self.write()
        result = pc.report([self.folder], self.out)["captures"][0]
        self.assertEqual((result["gaitFrames"], result["deathFrames"]), (0, len(self.frames)))
        self.assertIsNone(result["rootTravelM"])
        for key in ("events", "loops"):
            with (self.out / (key + ".csv")).open(encoding="utf-8-sig") as source:
                rows = csv.DictReader(source)
                self.assertIn("capture", rows.fieldnames)
                self.assertEqual(list(rows), [])

    def test_repeat_report_is_byte_stable_and_invalid_input_preserves_it(self):
        self.add_event(2)
        self.write()

        def run():
            pc.report([self.folder], self.out)
            return {p.name: p.read_bytes() for p in self.out.iterdir()}

        original = run()
        self.assertEqual(original, run())
        self.assertEqual(json.loads(original["summary.json"])["frames"], 32)
        self.assertEqual(set(original), {"events.csv", "loops.csv", "segments.csv", "summary.json"})
        with self.assertRaises(ValueError):
            pc.report([self.folder], self.folder)
        self.controls.clear()
        self.write()
        with self.assertRaises(ValueError):
            run()
        self.assertEqual(original, {p.name: p.read_bytes() for p in self.out.iterdir()})


if __name__ == "__main__":
    unittest.main()
