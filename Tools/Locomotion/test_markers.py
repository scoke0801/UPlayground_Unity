"""다족 보행의 지지 검출과 보류 조건을 메모리의 합성 궤적으로 검사한다."""
import unittest

if __package__:
    from . import markers as m
else:
    import markers as m


def track(start, speed=1., repeat=1, floor=0., x=.5):
    # 한 바퀴가 1초, 진행은 +Z다. 지지 중에는 뒤로 가고 높게 든 다음 되돌아온다.
    cycle = 96//repeat
    points = []
    for frame in range(192):
        t = (frame-start) % cycle
        down = t <= cycle//2
        z = -(t if down else cycle-t)*speed/96
        points.append((x, floor+(0 if down else .12), z, x, .5, 0.))
    return points


def metadata(i, path):
    return dict(path=path, status="ok", method="BakeMesh", renderer="skin", vertex=str(i), weight="1",
                near="1", gap="0", floorGap="0", probes="24", candidates="32", bindBone=path, reason="")


def group(tracks, slot="Motion.Locomotion.Walk", markers=None):
    binding = dict(slot=slot, start="0", end="1", rate="1", sample="20", shape="rig", set="set",
                   clip="clip", fileId="11", name="Walk", loop="True", complex="False", prefab="one")
    if markers is None:
        markers = {i: metadata(i, f"leg{i}/toe") for i in tracks}
    m.validate(markers, tracks, tracks)
    return m.analyse_group([binding], markers, tracks, tracks, {}, "one")[0]


class MarkerTests(unittest.TestCase):
    def test_only_unskinned_control_alias_is_removed(self):
        markers = {0: metadata(0, "rear/MCH-toe.L/toe.L"), 1: metadata(1, "rear/DEF-Toe.L"),
                   2: metadata(2, "front/toe.L")}
        self.assertEqual(m.chains(markers), {0: 0, 1: 1, 2: 2})
        markers[0]["status"] = markers[2]["status"] = "missing"
        self.assertEqual(m.chains(markers), {1: 1, 2: 2})
        markers[1]["status"] = "missing"
        self.assertEqual(m.chains(markers), {0: 0, 1: 1, 2: 2})

    def test_independent_steps_and_seam(self):
        points = track(40, 1.8, repeat=2)
        steps = m.spans(points, 1., (0, 1))
        self.assertEqual([(e.start, e.steps) for e in steps], [(40, 24), (88, 24)])
        self.assertTrue(all(m.drift(points, e, 1., (0, 1), 1.8) < 1e-9 for e in steps))
        row = group({i: track(j, 1.8, 2) for i, j in enumerate([40, 2, 14, 16, 7, 22, 38, 30])})
        self.assertEqual(row["독립다리"], 8)
        self.assertAlmostEqual(row["시험속도"], 1.8)
        self.assertAlmostEqual(row["동일다리반복거리m"], .9)
        self.assertEqual(row["부분열횟수방향불일치"], 0)
        self.assertAlmostEqual(row["부분열최저속도"], 1.8)
        self.assertAlmostEqual(row["부분열최고속도"], 1.8)

    def test_same_contact_with_one_fast_step(self):
        points = track(12)
        for i in (32, 128):
            p = points[i]
            points[i] = (*p[:2], p[2]-.009, *p[3:])
        self.assertEqual([(e.start, e.steps) for e in m.spans(points, 1., (0, 1))], [(12, 48)])

    def test_reverse_slot_and_flying_motion_are_never_forward(self):
        tracks = {0: track(8), 1: track(37)}
        reverse = group(tracks, "Motion.Locomotion.Walk.B")
        self.assertIn("슬롯과 역방향", reverse["사유"])
        self.assertIsNone(reverse["시험속도"])
        self.assertIsNone(group(tracks, "Motion.Fly.Move")["시험속도"])
        self.assertIsNone(group({0: track(12, floor=.3), 1: track(42, floor=.3)})["시험속도"])

    def test_parent_and_same_vertex_never_count_as_two_feet(self):
        markers = {0: metadata(0, "arm/hand"), 1: metadata(0, "arm/hand/finger")}
        self.assertEqual(m.chains(markers), {1: 1})
        markers[1]["status"] = "missing"
        self.assertEqual(m.chains(markers), {1: 0})
        other = {0: metadata(0, "footL"), 1: metadata(0, "footR")}
        self.assertIn("같은 정점", group({0: track(4), 1: track(20)}, markers=other)["사유"])
        self.assertIn("같은 궤적", group({0: track(4), 1: track(4)})["사유"])

    def test_faster_pair_and_reviewed_skin_block_consensus(self):
        tracks = {i: track(i*5, 1.5 if i < 6 else 2.1) for i in range(8)}
        row = group(tracks)
        self.assertIn("다리·주기 속도 불일치", row["사유"])
        self.assertGreater(row["한발씩제외검증mm"], 200)
        self.assertIsNone(row["시험속도"])
        markers = {i: metadata(i, f"leg{i}") for i in range(2)}
        markers[0]["status"] = "review"
        self.assertIsNone(group({0: track(4), 1: track(20)}, markers=markers)["시험속도"])

    def test_loop_discontinuity_and_repeat_difference(self):
        points = track(72)
        for i in (0, 96):
            points[i] = (.5, 0, -.30, .5, .5, 0.)
        self.assertIn("경계 변위 급증", group({0: points, 1: track(25)})["사유"])
        points[96] = (.5, 0, -.31, .5, .5, 0.)
        self.assertIn("두 바퀴 불일치", group({0: points, 1: track(25)})["사유"])

    def test_mixed_survey_is_rejected(self):
        markers = {0: metadata(0, "foot")}
        points = track(15)
        different = points.copy()
        different[25] = (*points[25][:3], .6, .5, 0.)
        for skins in ({}, {0: different}, {0: points[:-1]}):
            with self.assertRaises(ValueError):
                m.validate(markers, {0: points}, skins)


if __name__ == "__main__":
    unittest.main()
