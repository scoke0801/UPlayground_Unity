"""제작 전용으로 제외한 모션 셋이 실제 게임에 연결되면 다시 확인한다."""
import unittest

import report


class OverrideTests(unittest.TestCase):
    def check_record(self, **changes):
        record = dict(GUID="sample", 등록경로="0", 프리팹표본=1, 설정="", 판정=report.HOLD)
        record.update(changes)
        overrides = {("셋", "sample"): dict(조건="미등록/1", 근거="실험용", 증거=__file__, 판정=report.NA)}
        report.override([record], "GUID", "셋", overrides)
        return record["판정"]

    def test_dormant_prefab(self):
        self.assertEqual(self.check_record(), report.NA)

    def test_registration_change(self):
        with self.assertRaises(ValueError):
            self.check_record(등록경로="1")

    def test_shape_count_change(self):
        with self.assertRaises(ValueError):
            self.check_record(프리팹표본=2)

    def test_calibration_change(self):
        with self.assertRaises(ValueError):
            self.check_record(설정="Run=2.2")


if __name__ == "__main__":
    unittest.main()
