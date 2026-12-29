import unittest, subprocess, sys, tempfile, os, shutil
from pathlib import Path
import numpy as np

BASE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BASE / "scripts"))
import run
from compare import load, write, align, shape, landmarks
from views import views, passes


class Validation(unittest.TestCase):
    def setUp(self):
        self.c = load(BASE / "templates/config.json")

    def test_camera(self):
        for level, count in (("quick", 7), ("standard", 13), ("full", 51)):
            self.c.update(level=level, unity={})
            shots = list(views(self.c))
            self.assertEqual(len(set(x["name"] for x in shots)), count)
        self.assertEqual(
            {
                v["yaw"] % 360
                for v in shots
                if v["pitch"] == 0 and v["name"].endswith("_+00")
            },
            set(range(0, 360, 15)),
        )
        self.assertEqual(len(passes(self.c)), 9)

    def test_points(self):
        _, tf = align([(0, 0), (1, 0)], [(1, 2), (1, 4)])
        self.assertAlmostEqual(tf([0, 1]), -1 + 2j)
        m, _, _ = landmarks(
            {"nose": [0, 0, 1], "chin": [0, 1, 0.4]},
            {"nose": [1, 3, 1], "chin": [0, 1, 1]},
            tf,
            10,
        )
        self.assertEqual(m["skipped"], ["chin"])
        self.assertAlmostEqual(m["nme"], 0.1)

    def test_silhouette(self):
        a = np.zeros((128, 128), bool)
        a[20:80, 20:80] = True
        b = a.copy()
        b[78:90, 45:55] = True
        m, _ = shape(a, b, 60)
        self.assertLess(m["iou"], 1)
        self.assertGreater(m["max"], 0.1)

    def test_review(self):
        c = self.c
        files = ["img"]
        r = run.review_form(c, files)
        self.assertEqual(run.evaluate(c, r, files)[0], "Pending")
        r.update(
            viewed=files,
            originals=["original"],
            status="Reviewed",
            reason="시험",
            decision="Accept",
        )
        for d, val in (
            ("scores", [4, "시험"]),
            ("gates", True),
            ("notes", "시험"),
            ("directions", 4),
        ):
            r[d] = dict.fromkeys(r[d], val)
        self.assertEqual(run.evaluate(c, r, files), ("Accept", 80))
        import copy

        prior = copy.deepcopy(r)
        r["directions"]["0"] = 5
        r["directions"]["90"] = 3
        self.assertEqual(run.evaluate(c, r, files, prior)[0], "Rework")
        r["gates"]["리그"] = False
        self.assertEqual(run.evaluate(c, r, files)[0], "Reject")

    def test_blender(self):
        exe = (
            os.environ.get("BLENDER")
            or shutil.which("blender")
            or "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe"
        )
        with tempfile.TemporaryDirectory() as t:
            root = Path(t)
            blend = root / "test.blend"
            subprocess.run(
                [
                    exe,
                    "-b",
                    "--factory-startup",
                    "--python-exit-code",
                    "1",
                    "-P",
                    BASE / "tests/fixture.py",
                    "--",
                    blend,
                ],
                check=True,
            )
            h = root / "job"

            def call(cmd, *args):
                subprocess.run(
                    [sys.executable, BASE / "scripts/run.py", cmd, h, *args], check=True
                )

            c = self.c
            c.update(center=[0, 0, 0], span=2, distance=3, gpu=True, samples=1)
            c["resolution"]["quick"] = 128
            eye_views = ["+000_+00", "+045_+00", "-090_+00"]
            # 부모 배율을 회전 뒤에 적용한 원본 정점과 촬영용 복제본을 대조한다.
            point = [0.2 + 1.6 * 0.08 * np.cos(0.6), -0.6 + 0.7 * 0.08 * np.sin(0.6), 0.1]
            c["landmarks"] = {
                "eye": dict(object="Eye", vertex=0, visible=eye_views, confidence=1),
                "expected": dict(world=point, visible=eye_views, confidence=1),
            }
            write(root / "c.json", c)
            call("init", "--file", blend, "--config", root / "c.json")
            b = h / "baseline"
            projections = load(b / "projected.json")
            for view in eye_views:
                np.testing.assert_allclose(
                    projections[view]["eye"], projections[view]["expected"], atol=1e-4
                )
            row = load(b / "scene.json")["objects"]["Face"]
            for k in ("keys", "materials", "uv", "groups", "modifiers"):
                self.assertTrue(row[k])
            self.assertTrue(load(b / "scene.json")["objects"]["Armature"]["bones"])
            call("review")
            self.assertEqual(load(h / "state.json")["status"], "Pending")
            write(
                root / "p.json",
                dict(
                    target="입",
                    hypothesis="깊이",
                    ops=[dict(object="Lip", group="Bone", delta=[0, -0.12, 0])],
                ),
            )
            plan = load(root / "p.json")
            plan["ops"][0].pop("group")
            plan["ops"][0].update(center=[0, 0, 0], radius=1)
            write(root / "p.json", plan)
            call("run", "--plan", root / "p.json")
            v = h / "0001"
            metrics = load(v / "metrics.json")
            self.assertEqual(metrics["+000_+00_clay"]["iou"], 1)
            for angle in ("+045", "-090"):
                self.assertLess(metrics[angle + "_+00_clay"]["iou"], 1)
            with np.load(v / "vertices.npz") as data:
                changed = dict(data)
            changed["Hair"][0, 2] += 0.08
            changed["Face"][1, 0] += 0.02
            bad = root / "bad"
            bad.mkdir()
            shutil.copyfile(v / "scene.json", bad / "scene.json")
            np.savez(bad / "vertices.npz", **changed)
            issues = run.diff(b, bad, 0.00001, {})
            for obj in ("Hair", "Face"):
                self.assertIn(obj + " 보호 영역", issues)
            write(
                root / "external.json",
                dict(target="눈", hypothesis="보호 검사", allow={}),
            )
            with self.assertRaises(subprocess.CalledProcessError):
                call(
                    "run", "--file", v / "scene.blend", "--plan", root / "external.json"
                )
            failed = next(h.glob("failed-*/failure.json"))
            self.assertIn("보호 영역", load(failed)["error"])
            self.assertEqual(load(h / "state.json")["current"], "baseline")
            (h / "0002").mkdir()
            call("restore", "--base", "baseline")
            call("resume")
            recovered = next(h.glob("recover-*"))
            self.assertEqual(
                run.sha(b / "scene.blend"), run.sha(recovered / "scene.blend")
            )
            self.assertTrue(all(load(recovered / "recovery.json").values()))
            self.assertEqual(load(h / "state.json")["current"], "baseline")
            self.assertTrue(list(h.glob("interrupted-*")))
            c.update(
                level="full", unity={}, expressions={"blink": {"Face": {"Blink": 1}}}
            )
            c["resolution"]["full"] = 64
            # 전체 카메라 배치와 표정은 한 패스로, 모든 셰이더는 빠른 시점으로 시험한다.
            for name, level, modes in [
                ("all", "quick", passes(c)),
                ("views", "full", ["clay"]),
            ]:
                dest = root / name
                dest.mkdir()
                c.update(level=level, passes=modes)
                write(dest / "config.json", c)
                write(dest / "changes.json", {})
                run.blender(dest, blend, 300)
                self.assertEqual(
                    len(list((dest / "renders").glob("*.png"))), len(run.expected(c))
                )
                for camera in load(dest / "cameras.json"):
                    self.assertAlmostEqual(
                        np.linalg.norm(
                            np.subtract(camera["position"], camera["center"])
                        ),
                        camera["distance"],
                        places=5,
                    )


if __name__ == "__main__":
    unittest.main()
