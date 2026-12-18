"""한 바퀴 궤적의 루프 경계·다족·도약·자료 누락을 메모리에서 검사한다."""
import io
import math
import unittest
from pathlib import Path
from unittest.mock import patch

if __package__:
    from . import wildlife_stride as stride
else:
    import wildlife_stride as stride


def track(start=0, speed=1.5, cycles=1, n=120):
    points = []
    for i in range(n):
        phase = (i * cycles / n - start) % 1
        swing = max(0, (phase - .4) / .6)
        y = .05 * math.sin(math.pi * swing)**2
        z = speed * (swing - phase) / cycles
        points.append((0, y, z))
    return points


def case(slot="Move", legs=stride.BIPED, prefab="a"):
    profile = {"걷기기준mps": "1", "달리기기준mps": "3", "동작비교": "",
               "평상목표mps": "1", "평상필요배율": "1", "회피목표mps": "1.6", "회피필요배율": "1.6",
               "도주목표mps": "4", "도주필요배율": "1.333", "배율하한": ".35", "배율상한": "1.8"}
    return stride.Case({"종": "시험", "프리팹": prefab, "프리팹GUID": prefab,
                        "키": slot, "종GUID": "s", "클립GUID": "c"},
                       profile, 1, "다리", {leg: [leg] for leg in legs})


class StrideTests(unittest.TestCase):
    def test_boundary_support_counted_once_and_rate_is_forward(self):
        points = track(.8)
        row, spans = stride.measure(points, 1)
        self.assertEqual(len(spans), 1)
        self.assertEqual((spans[0].start, spans[0].steps), (96, 48))
        self.assertAlmostEqual(row["속도mps"], 1.5)
        self.assertAlmostEqual(stride.drift(points, spans, 1, 1.5), 0)
        self.assertAlmostEqual(stride.drift(points, spans, 1, 1), .2)

    def test_multiple_cycles_with_non_divisible_frame_count(self):
        row, spans = stride.measure(track(.8, cycles=3, n=247), 1)
        self.assertEqual(len(spans), 3)
        self.assertAlmostEqual(row["평균주기초"], 1 / 3)
        self.assertAlmostEqual(row["추정보폭m"], .5, delta=.01)

    def test_short_reversal_does_not_double_cycle_count(self):
        pts = track()
        spans = [stride.Contact(i, 18, 1.5, 0, 0) for i in (0, 25)]
        self.assertEqual(stride.cycle_count(pts, spans, 0, .05), 1)

    def test_alternating_and_synchronous_landings(self):
        sample = case(legs=stride.FEET)
        alternating = dict(zip(stride.FEET, map(track, (0, .5, .25, .75))))
        row, detail, events = stride.analyze(sample, 1, 120, alternating)
        self.assertEqual((row["보행유형"], row["측정발수"]), ("교대 지지", 4))
        self.assertEqual((len(events), len(detail)), (4, 4))
        self.assertEqual([e["시작프레임"] for e in events], [0, 30, 60, 90])
        self.assertEqual(row["지지시작순서"], "0=앞왼발|30=뒤왼발|60=앞오른발|90=뒤오른발")
        self.assertAlmostEqual(row["회피추정상한초과mps"], 0)
        self.assertAlmostEqual(row["속도시험후보mps"], 1.5)
        hopping = dict(zip(stride.FEET, map(track, (0, 0, .3, .3))))
        row, _, _ = stride.analyze(sample, 1, 120, hopping)
        self.assertEqual((row["보행유형"], row["앞발동시비"], row["뒤발동시비"]), ("도약 후보", 1, 1))
        self.assertEqual(row["속도시험후보mps"], "")

    def test_moving_parent_at_loop_does_not_create_stride(self):
        sample = case(slot="Flee")
        sample.paths = {leg: ["Rig/" + leg] for leg in stride.BIPED}
        rig = [(0, math.sin(math.pi * i / 120)**2, 1.4 * i / 120) for i in range(120)]
        tracks = {"Rig": rig, "Rig/왼발": rig, "Rig/오른발": rig}
        row, _, events = stride.analyze(sample, 1, 120, tracks)
        self.assertEqual((row["루프전진본"], row["루프불연속발수"]), ("Rig", 2))
        self.assertEqual((row["보행유형"], row["신뢰도"]), ("도약·루프 이동", "보류"))
        self.assertEqual((row["추정속도mps"], row["속도시험후보mps"], events), ("", "", []))

    def test_reverse_probe_is_diagnostic_only(self):
        backward = [(x, y, -z) for x, y, z in track()]
        row, spans = stride.measure(backward, 1)
        self.assertEqual((row["축대조"], spans), ("반대축 우세", []))
        sample = case()
        sample.paths["왼발"].insert(0, "왼발끝")
        row, _, _ = stride.analyze(sample, 1, 120, {"왼발": track(), "오른발": track(.5), "왼발끝": backward})
        self.assertEqual((row["반대축후보수"], row["반대축채택수"]), (1, 0))
        self.assertAlmostEqual(row["속도시험후보mps"], 1.5)

    def test_no_foot_regresses_even_when_whole_peak_improves(self):
        tracks = {"왼발": track(speed=1.078), "오른발": track(.5, 1.33)}
        row, detail, _ = stride.analyze(case(), 1, 120, tracks)
        self.assertLess(row["추정기준변위mm"], row["기존기준변위mm"])
        self.assertEqual((row["추정악화발수"], row["시험악화발수"]), (1, 0))
        self.assertAlmostEqual(row["속도시험후보mps"], 1.156, delta=.000002)
        self.assertTrue(all(leg["시험증감mm"] < .0001 for leg in detail))

    def test_trimmed_value_checks_the_whole_support_including_sideways_motion(self):
        points = [(0, 0, 0), (.1, 0, -.25), (0, 0, -.5), (0, .1, -.2)]
        spans = [stride.Contact(0, 2, 1, 0, 0)]
        peak = stride.drift(points, spans, 1, 1)
        self.assertEqual(stride.speed_limits(points, spans, 1, peak), (1, 1))

    def test_target_cap_and_duplicate_curves_withhold_trials(self):
        tracks = {"왼발": track(), "오른발": track(.5)}
        for slot, comparison, issue in (("Flee", "", "배율 범위"), ("Move", "이름 제외 동일", "동일 동작")):
            sample = case(slot)
            sample.profile["동작비교"] = comparison
            row, _, _ = stride.analyze(sample, 1, 120, tracks)
            self.assertEqual((row["신뢰도"], row["속도시험후보mps"]), ("높음", ""))
            self.assertIn(issue, row["적용권고"])

    def test_gait_gap_and_avoid_limits(self):
        p = case().profile
        p["회피목표mps"] = "1.6"
        current = stride.gait_window(p, .8, 4.2)
        trial = stride.gait_window(p, 1.15, 4.2)
        self.assertAlmostEqual(current["겹침mps"], -.03)
        self.assertGreater(trial["겹침mps"], 0)
        self.assertEqual((current["회피허용키"], trial["회피허용키"]), ("Flee", "Move+Flee"))
        p["회피목표mps"] = ""
        self.assertEqual(stride.gait_window(p, 1, 3)["회피허용키"], "정지")

    def test_avoidance_at_cap_restricts_normal_walk_proposal(self):
        tracks = {"왼발": track(speed=1.078), "오른발": track(.5, 1.33)}
        sample = case()
        sample.profile["회피목표mps"] = "1.89"
        self.assertAlmostEqual(stride.avoid_speed(sample.profile, 1), 1.05)
        row, detail, _ = stride.analyze(sample, 1, 120, tracks)
        self.assertAlmostEqual(row["평상단독후보mps"], 1.156)
        self.assertAlmostEqual(row["속도시험후보mps"], 1.106, delta=.000002)
        self.assertEqual((row["회피시험악화발수"], row["시험악화발수"]), (0, 0))
        self.assertTrue(all(leg["회피시험증감mm"] < .0001 for leg in detail))
        sample.profile["회피목표mps"] = "3"
        row, _, _ = stride.analyze(sample, 1, 120, tracks)
        self.assertEqual(row["속도시험후보mps"], "")
        self.assertGreater(row["회피추정상한초과mps"], 0)

    def test_partial_or_disagreeing_contacts_do_not_recommend_speed(self):
        for other in ([(0, 0, 0)] * 120, track(.5, 3), track(.5, cycles=2)):
            row, _, _ = stride.analyze(case(), 1, 120, {"왼발": track(), "오른발": other})
            self.assertEqual((row["신뢰도"], row["속도시험후보mps"]), ("보류", ""))

    def test_same_motion_separate_slots_and_shapes(self):
        rows = []
        for slot, shape, speed in (("Move", "a", 1.5), ("Move", "b", 2), ("Flee", "a", 1.5)):
            tracks = {"왼발": track(0, speed), "오른발": track(.5, speed)}
            rows.append(stride.analyze(case(slot, prefab=shape), 1, 120, tracks)[0])
        move, flee = stride.by_species(rows)
        self.assertEqual((move["기존기준mps"], flee["기존기준mps"]), (1, 3))
        self.assertEqual((move["체형수"], move["공통시험후보mps"]), (2, ""))
        self.assertEqual(flee["체형수"], 1)

    def test_alternate_slot_assessed_at_same_avoid_target(self):
        samples, details = [], []
        for slot in ("Move", "Flee"):
            sample = case(slot)
            sample.profile["동작비교"] = "이름 제외 동일"
            tracks = {"왼발": track(), "오른발": track(.5)}
            row, legs, _ = stride.analyze(sample, 1, 120, tracks)
            samples.append(row)
            details.extend(legs)
        comparison, = stride.avoid_comparison(samples, details)
        self.assertEqual(comparison["Flee전환악화발수"], 2)
        self.assertAlmostEqual(comparison["Flee전환최대증감mm"], 400)
        window, = stride.transitions(stride.by_species(samples), {"s": sample.profile})
        self.assertIn("동일 동작", window["전환검토"])
        self.assertEqual(window["기존회피허용키"], "Move+Flee")

    def test_measured_walk_and_avoid_flee_preserve_both_source_slots(self):
        samples, details = [], []
        for slot in ("Move", "Flee"):
            sample = case(slot)
            sample.label["클립fileID"] = "3" if slot == "Move" else "4"
            sample.profile.update({"보폭활성": "1", "회피달리기적용": "1", "보행공유적용": "0",
                                   "걷기기준mps": "1.2", "수동걷기기준mps": "1",
                                   "걷기기준출처": "StrideMoveSpeed", "회피목표mps": "3"})
            speed = 1.5 if slot == "Move" else 3
            tracks = {"왼발": track(speed=speed), "오른발": track(.5, speed)}
            row, legs, _ = stride.analyze(sample, 1, 120, tracks)
            samples.append(row)
            details.extend(legs)
        move, flee = samples
        self.assertEqual((move["지상선택상태"], flee["지상선택상태"]), ("평상", "회피|도주"))
        self.assertEqual((move["기존기준mps"], move["수동기준mps"], move["기준출처"]), (1.2, "1", "StrideMoveSpeed"))
        self.assertAlmostEqual(move["수동기준변위mm"], 200)
        self.assertAlmostEqual(move["기존기준변위mm"], 120)
        self.assertNotIn("회피기존필요배율", move)
        self.assertAlmostEqual(flee["회피기존필요배율"], 1)
        comparison, = stride.avoid_comparison(samples, details)
        self.assertEqual((comparison["회피선택키"], comparison["회피선택클립fileID"]), ("Flee", "4"))
        self.assertAlmostEqual(comparison["회피선택최대mm"], 0)
        self.assertGreater(comparison["수동Move최대mm"], 0)
        window, = stride.transitions(stride.by_species(samples), {"s": sample.profile})
        self.assertEqual((window["기존회피선택키"], window["기존회피상한mps"]), ("Flee", 5.4))

    def test_shared_ground_keeps_unused_flee_tracks_for_comparison(self):
        for slot in ("Move", "Flee"):
            sample = case(slot)
            sample.profile.update({"보폭활성": "1", "보행공유적용": "1", "회피달리기적용": "1"})
            row, _, events = stride.analyze(sample, 1, 120, {"왼발": track(), "오른발": track(.5)})
            self.assertEqual(len(events), 2)
            self.assertEqual(row["도주선택키"], "Move")
            self.assertEqual(row["속도시험후보mps"], "")
            if slot == "Move":
                self.assertEqual(row["지상선택상태"], "평상|회피|도주")
                self.assertAlmostEqual(row["도주상한초과mps"], 2.2)
            else:
                self.assertEqual(row["지상선택상태"], "")
                self.assertNotIn("도주상한초과mps", row)
        window = stride.gait_window(sample.profile, 1, 3)
        self.assertEqual((window["도주선택키"], window["회피허용키"]), ("Move", "Move"))
        self.assertAlmostEqual(window["도주상한초과mps"], 2.2)

    def test_unstaged_tracks_still_report_measurements_without_playback_basis(self):
        sample = case()
        sample.profile.update({"지상배율적용": "0", "걷기기준mps": "", "배율하한": "", "배율상한": ""})
        row, _, events = stride.analyze(sample, 1, 120, {"왼발": track(), "오른발": track(.5)})
        self.assertEqual((len(events), row["기존기준mps"], row["속도시험후보mps"]), (2, "", ""))
        self.assertIn("비단계", row["적용권고"])
        self.assertEqual(stride.gait_window(sample.profile, "", "")["회피허용키"], "대상 외")

    def test_survey_must_agree_with_all_slots(self):
        cases = {("p", "s", k, "c"): case(k) for k in ("Move", "Flee")}
        good = "OK 지상 1개체 2슬롯, 비행 제외 3개체"
        with patch.object(Path, "read_text", return_value=good):
            self.assertEqual(stride.check_survey(Path("."), cases, 3), good)
            with self.assertRaises(ValueError):
                stride.check_survey(Path("."), cases, 2)
        for bad in ("INCOMPLETE", good.replace("2슬롯", "1슬롯"), good.replace("1개체", "2개체")):
            with patch.object(Path, "read_text", return_value=bad), self.assertRaises(ValueError):
                stride.check_survey(Path("."), cases)

    def test_toe_and_ball_count_once(self):
        mode, paths = stride.markers({f"Rig_{side}_Leg_{joint}SHJnt"
                                      for side in "lr" for joint in ("Ball", "Toe", "Hip")})
        self.assertEqual(mode, "다리")
        self.assertEqual(set(paths), set(stride.BIPED))
        self.assertTrue(paths["왼발"][0].endswith("ToeSHJnt"))
        sample = case()
        sample.paths = paths
        row, details, events = stride.analyze(sample, 1, 120, {
            p: track(.5 * i) for i, paths in enumerate(paths.values()) for p in paths})
        self.assertEqual((row["측정발수"], len(details), len(events)), (2, 4, 2))

    def test_crawling_does_not_get_leg_speed(self):
        sample = case()
        sample.mode, sample.paths = stride.markers({"Body_Back_01_01SHJnt", "Body_Front_01_01SHJnt"})
        row, _, events = stride.analyze(sample, 1, 120, {p: track() for p in sample.paths["몸통"]})
        self.assertEqual((row["신뢰도"], row["추정속도mps"], events), ("해당 없음", "", []))
        wave = stride.body_wave(track(cycles=2), 1)
        self.assertEqual((wave["몸통주축"], wave["몸통반복수"], wave["몸통반복초"]), ("Z", 2, .5))
        self.assertNotIn("몸통반복수", stride.body_wave([(0, 0, 0)] * 120, 1))

    def test_track_order_and_errors(self):
        sample = case(legs=["foot"])
        key = ("p", "s", "Move", "c")
        lines = [f"p\ts\tMove\tc\t1\t120\t0\tfoot\t{i}\t0\t{y}\t{z}" for i, (_, y, z) in enumerate(track())]

        def read(data):
            source = "\t".join(stride.HEADER) + "\n" + "\n".join(data)
            return list(stride.load_tracks(io.StringIO(source), {key: sample}))

        self.assertEqual(read(reversed(lines))[0][-1]["foot"], track())
        for bad in ([], lines[1:], lines + lines[:1], [lines[0].replace("Move", "Flee")] + lines[1:],
                    [lines[0] + "nan"] + lines[1:], [lines[0].replace("foot", "other")] + lines[1:]):
            with self.assertRaises(ValueError):
                read(bad)


if __name__ == "__main__":
    unittest.main()
