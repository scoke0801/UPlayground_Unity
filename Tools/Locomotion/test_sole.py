import math
import unittest

if __package__:
    from .sole import Interval, supports, summarize
else:
    from sole import Interval, supports, summarize


def cycle(heights, delta=0.):
    count = len(heights)
    return [Interval(h, heights[(i+1) % count], -.5/count + delta, -1./count, i // 3)
            for i, h in enumerate(heights)]


class SoleTests(unittest.TestCase):
    def test_rolling_at_seam(self):
        pairs = cycle([.01]*4 + [.15]*4 + [.01]*4)
        span, = supports(pairs, 1., (.5, 1.))
        self.assertEqual((span.start, span.steps), (8, 7))
        self.assertEqual(span.changes, 2)
        self.assertAlmostEqual(span.peak_mm, 0.)

    def test_peak_and_path(self):
        pairs = cycle([.001]*7 + [.1]*5, .002)
        for i in range(3, 6):
            pairs[i] = pairs[i]._replace(dx=pairs[i].dx-.004)
        span, = supports(pairs, 1., (.5, 1.))
        self.assertAlmostEqual(span.peak_mm, 6.)
        self.assertAlmostEqual(span.length_mm, 12.)

    def test_asymmetric_steps(self):
        pairs = cycle([.01]*6 + [.2]*2 + [.005]*8 + [.2]*2)
        self.assertEqual([span.steps for span in supports(pairs, 1., (.5, 1.))], [5, 7])
        self.assertEqual(supports(pairs, .1, (.5, 1.)), [])

    def test_invalid_period_and_vertex(self):
        pairs = cycle([0.]*5 + [.05]*5)
        with self.assertRaises(ValueError):
            supports(pairs, 0., (.5, 1.))
        with self.assertRaises(ValueError):
            supports(pairs, 1., (math.inf, 1.))
        pairs[3] = pairs[3]._replace(vertex=-1)
        with self.assertRaises(ValueError):
            supports(pairs, 1., (.5, 1.))

    def test_missing_frame(self):
        pairs = cycle([.01]*5 + [.06]*5)
        del pairs[4]
        with self.assertRaises(ValueError):
            supports(pairs, 1., (.5, 1.))
        with self.assertRaises(ValueError):
            list(summarize([dict(sample='1', limb='r', period=1, vx=1, vz=0, frame=1)]))

    def test_not_a_step(self):
        with self.assertRaises(ValueError):
            supports(cycle([0.] * 12), 1., (.5, 1.))
        self.assertEqual(supports(cycle([-.2]*7 + [.3]*5), 1., (.5, 1.)), [])
