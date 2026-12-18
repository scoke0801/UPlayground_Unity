"""반복 경계를 통과하는 한 표본의 정상 이동과 급변을 구분한다."""
import math
import unittest

if __package__:
    from .loopcheck import measure
else:
    from loopcheck import measure


class BoundaryTests(unittest.TestCase):
    def test_fast_periodic_motion(self):
        cycle = [(math.cos(i * math.pi / 4), math.sin(i * math.pi / 4), 0) for i in range(8)]
        self.assertEqual(measure(cycle * 2)["확인"], "")

    def test_travel(self):
        row = measure([(0, 0, i * .1) for i in range(10)] * 2)
        self.assertEqual((row["경계한간격mm"], row["내부최대초과mm"], row["확인"]), (900., 800., "경계 급변"))

    def test_second_lap(self):
        track = [(0, 0, 0)] * 16
        track[-1] = (0, .03, 0)
        self.assertEqual(measure(track)["확인"], "두 바퀴 불일치")

    def test_missing(self):
        for track in ([(0, 0, 0)] * 9, [(math.nan, 0, 0)] * 10, []):
            with self.assertRaises(ValueError):
                measure(track)
