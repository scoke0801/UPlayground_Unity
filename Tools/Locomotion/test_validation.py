"""재생 TSV의 경계 조건을 검사한다. 합성 표본은 메모리에서만 만든다."""
import unittest
from itertools import product

if __package__:
    from . import validation as v
else:
    import validation as v


GUID = "a" * 32
LABEL = [GUID, "Motion.Locomotion.Walk", "b" * 32, "Assets/Walk.prefab"]


def playback(rows, count=1):
    lines = ["\t".join(v.HEADER)] + ["\t".join(map(str, row)) for row in rows]
    if count is not None:
        lines.append(f"# 완료\t{count}")
    return "\r\n".join(lines).encode("utf-8-sig")


def sample_rows(mode="발끝", slot="Motion.Locomotion.Walk", limit=1.5):
    joints = [0.002, 12] if mode == "발끝" else [0, 0]
    return [[GUID, slot, *LABEL[2:], mode, fps, rate, foot, 2, 2, 3,
             10, fps / 30 + foot + (rate != 1), 8, *joints]
            for fps, rate, foot in product((30, 60, 120), (1, limit), (0, 1))]


class ValidationTests(unittest.TestCase):
    def test_match_only_same_rate_foot_and_mode(self):
        rows = sample_rows() + sample_rows("IK 목표", "Motion.Locomotion.Run")
        summary, reports = v.analyze(playback(list(reversed(rows)), 3), {GUID: ("테스트", 1.5)})
        self.assertEqual((summary["reviewed"], summary["recorded"], summary["unreported"]), (3, 2, 1))
        self.assertEqual(len(reports["fps.csv"]), 8)
        self.assertTrue(all(r["after_mm_span"] == 3 for r in reports["fps.csv"]))
        ik, toe = reports["sets.csv"]
        self.assertEqual((toe["angle_delta_max"], toe["rate_pairs"], toe["higher_at_limit"]), (12, 6, 6))
        self.assertEqual(toe["limit_minus_base_mm_max"], 1)
        self.assertEqual(toe["travel_mps_max"], 3)
        self.assertNotIn("length_mm_max", ik)
        self.assertIsNone(reports["detail.csv"][0]["angle_delta"])
        self.assertIsNone(reports["fps.csv"][0]["length_mm_span"])
        self.assertFalse(summary["review_reasons"])

    def test_heel_schema_does_not_treat_legacy_or_ik_as_zero(self):
        data = playback([r + [6.4, .001, 7.6] for r in sample_rows()])
        header = ("\t".join(v.HEADER)).encode()
        data = data.replace(header, header + b"\t" + "\t".join(v.HEEL).encode(), 1)
        _, tables = v.analyze(data)
        self.assertEqual(tables["sets.csv"][0]["ankle_delta_max"], 6.4)
        self.assertEqual(tables["fps.csv"][0]["height_mm_span"], 0)
        self.assertIsNone(v.analyze(playback(sample_rows()))[1]["detail.csv"][0]["heel_mm"])
        with self.assertRaises(ValueError):
            v.analyze(data.replace("발끝".encode(), "IK 목표".encode()))

    def test_missing_support_is_not_measured_zero(self):
        rows = sample_rows()
        rows[0][10:13] = [0, 0, 0]
        rows[1][11:13] = [0, 0]
        summary, reports = v.analyze(playback(rows))
        missing, zero = reports["detail.csv"][:2]
        self.assertIsNone(missing["after_mm"])
        self.assertEqual(missing["offset_mm"], 8)
        self.assertEqual((zero["after_mm"], zero["change"]), (0, "동일"))
        self.assertIsNone(reports["fps.csv"][0]["after_mm_span"])
        self.assertEqual(reports["fps.csv"][0]["measured_fps"], 2)
        self.assertEqual(summary["review_reasons"], {"지지 후속 표본 없음": 1})
        self.assertEqual(summary["by_mode"][0]["rate_pairs"], 5)
        self.assertEqual(summary["by_mode"][0]["measured"], 11)

    def test_worse_slip_and_no_window(self):
        rows = sample_rows()
        rows[0][9:13] = [0, 0, 0, 0]
        rows[1][12] = 10.001
        summary, reports = v.analyze(playback(rows))
        self.assertEqual(summary["by_mode"][0]["increased"], 1)
        self.assertEqual(summary["review_reasons"]["지지 구간 미관측"], 1)
        self.assertEqual(reports["detail.csv"][1]["delta_mm"], 0.001)

    def test_short_modes_are_not_playback_samples(self):
        for mode in ("속도", "본 누락", "누락"):
            with self.subTest(mode=mode):
                summary, reports = v.analyze(playback([LABEL + [mode]]))
                self.assertEqual(summary["samples"], 0)
                self.assertEqual(summary["status"], "검토 필요")
                self.assertFalse(reports["fps.csv"])
                self.assertNotIn("after_mm_max", summary["by_mode"][0])

    def test_reject_incomplete_duplicate_or_mixed_records(self):
        rows = sample_rows()
        for malformed in (playback([], 0), playback(rows, None), playback(rows, 0),
                          playback(rows) + b"\n#broken", playback(rows[1:]),
                          playback(rows + [rows[0]]), playback(rows + [LABEL + ["속도"]]),
                          playback([LABEL + ["속도"]] * 2), playback([r for r in rows if r[6] == 1]),
                          playback(rows + sample_rows(slot="Motion.Locomotion.Run", limit=1.2), 2)):
            with self.subTest(tail=malformed[-60:]), self.assertRaises(ValueError):
                v.analyze(malformed)

    def test_reject_bad_numbers_and_unsupported_modes(self):
        for col, invalid in ((4, "실전"), (5, 90), (6, 0), (7, 2), (8, "NaN"), (8, 1),
                             (9, 0), (10, 0), (11, "-1"), (12, "inf"), (13, ""), (15, 181),
                             (4, "IK 목표")):
            rows = sample_rows()
            rows[0][col] = invalid
            with self.subTest(col=col, invalid=invalid), self.assertRaises(ValueError):
                v.analyze(playback(rows))

    def test_reject_catalog_with_stale_limit_or_missing_set(self):
        for catalog in ({GUID: ("테스트", 1.3)}, {}):
            with self.subTest(catalog=catalog), self.assertRaises(ValueError):
                v.analyze(playback(sample_rows()), catalog)


if __name__ == "__main__":
    unittest.main()
