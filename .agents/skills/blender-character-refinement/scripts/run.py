"""캐릭터별 검증 실행기. 저장된 파일만 읽고 각 실행은 새 폴더에 쓴다."""

import argparse, os, sys, subprocess, shutil, time, hashlib, uuid, platform
from pathlib import Path
import numpy as np
from PIL import Image
from compare import load, write, sha, compare, sheet
from views import views, passes, unity

HERE = Path(__file__).resolve().parent
TEMPLATES = HERE.parent / "templates"
GATES = (
    "정체성 사선 측면 안구 눈꺼풀 헤어 비대칭 승인디자인 리그 표정 재질 UV 메시".split()
)
OBS = "부위 각도 원화차이 기하원인 셰이딩원인 우선순위 다음수정 보호".split()


def version():
    return hashlib.sha256(
        "".join(sha(p) for p in sorted(HERE.glob("*.py"))).encode()
    ).hexdigest()


def blender(folder, file, seconds):
    exe = os.getenv("BLENDER") or shutil.which("blender")
    if not exe:
        exe = next(
            iter(
                sorted(
                    Path("C:/Program Files/Blender Foundation").glob(
                        "Blender */blender.exe"
                    ),
                    reverse=True,
                )
            ),
            None,
        )
    if not exe:
        raise RuntimeError("BLENDER 경로 필요")
    with (folder / "worker.log").open("wb") as log:
        subprocess.run(
            [
                exe,
                "-b",
                "--factory-startup",
                "--disable-autoexec",
                file,
                "--python-exit-code",
                "1",
                "-P",
                HERE / "worker.py",
                "--",
                folder,
            ],
            check=True,
            stdout=log,
            stderr=subprocess.STDOUT,
            timeout=seconds,
        )


def pixels_match(a, b):
    with Image.open(a) as x, Image.open(b) as y:
        return x.size == y.size and x.mode == y.mode and x.tobytes() == y.tobytes()


def diff(old, new, tolerance, allowed):
    before, after = [load(p / "scene.json")["objects"] for p in (old, new)]
    issues = []
    changes = {}
    if before.keys() != after.keys():
        issues.append("오브젝트 구성 변경")
    with np.load(old / "vertices.npz") as a, np.load(new / "vertices.npz") as b:
        for name in before.keys() & after.keys():
            x, y = before[name], after[name]
            for key in (
                "type",
                "parent",
                "modifiers",
                "bones",
                "materials",
                "groups",
                "weights",
                "uv",
                "slots",
                "colors",
                "custom",
                "collections",
                "hidden",
            ):
                if x.get(key) != y.get(key):
                    issues.append(name + " " + key)
            if not np.allclose(x["matrix"], y["matrix"], atol=1e-6, rtol=0):
                issues.append(name + " Transform")
            if name not in a:
                continue
            if x["topology"] != y.get("topology") or x["vertices"] != y["vertices"]:
                issues.append(name + " 토폴로지 변경, 인덱스 비교 중단")
                continue
            if x["keys"].keys() != y["keys"].keys() or any(
                not np.allclose(v, y["keys"][k], atol=0.00002)
                for k, v in x["keys"].items()
            ):
                issues.append(name + " Shape Key")
            if (
                y["zero"] > x["zero"]
                or y["nonmanifold"] > x["nonmanifold"]
                or (x["tangent"] and not y["tangent"])
            ):
                issues.append(name + " 메시")
            d = np.linalg.norm(a[name] - b[name], axis=1)
            outside = np.ones(len(d), bool)
            outside[allowed.get(name, [])] = False
            if len(d) and d.max() > 0:
                changes[name] = dict(
                    max=float(d.max()),
                    mean=float(d.mean()),
                    count=int(sum(d > 0)),
                    protectedMax=float(d[outside].max(initial=0)),
                )
                if (
                    not np.isfinite(d).all()
                    or changes[name]["protectedMax"] > tolerance
                ):
                    issues.append(name + " 보호 영역")
    write(new / "movement.json", changes)
    return issues


def expected(c):
    return [v["name"] + "_" + m + ".png" for v in views(c) for m in passes(c)]


def evidence(folder):
    return {
        str(p.relative_to(folder).as_posix()): sha(p)
        for sub in ["renders", "comparisons"]
        for p in (folder / sub).glob("*.png")
    }


def review_form(c, files):
    return dict(
        status="Pending",
        viewed=[],
        required=list(files),
        originals=[],
        notes={k: "" for k in OBS},
        gates={k: None for k in GATES},
        directions={str(a): None for a in (0, 30, -30, 45, -45, 60, -60, 90, -90)},
        scores={k: [None, ""] for k in c["weights"]},
        unity="",
        reason="",
        decision="Pending",
        best=False,
    )


def evaluate(c, r, files, prior=None):
    if r["status"] != "Reviewed" or not files or not r["originals"]:
        return "Pending", None
    if not set(files).intersection(r["viewed"]):
        return "Pending", None
    if (
        any(not str(r["notes"].get(k, "")).strip() for k in OBS)
        or not r["reason"].strip()
    ):
        return "Pending", None
    if r["decision"] in ("Reject", "Rework", "Partial Accept"):
        return r["decision"], None
    if set(files) != set(r["viewed"]):
        return "Pending", None
    if any(v is False for v in r["gates"].values()):
        return "Reject", None
    if any(r["gates"].get(k) is not True for k in GATES):
        return "Pending", None
    total = 0
    if any(type(w) not in (float, int) or w <= 0 for w in c["weights"].values()):
        raise ValueError("가중치 확인")
    for key, w in c["weights"].items():
        score, why = r["scores"][key]
        if type(score) != int or not 0 <= score <= 5 or not why.strip():
            return "Pending", None
        total += w * score
    score = round(20 * total / sum(c["weights"].values()))
    for angle in review_form(c, {})["directions"]:
        value = r["directions"].get(angle)
        if type(value) != int or not 0 <= value <= 5:
            return "Pending", None
        if value < 3 or (prior and value < (prior["directions"].get(angle) or 0)):
            return "Rework", score
    if prior and any(
        v[0] < (prior["scores"][k][0] or 0) for k, v in r["scores"].items()
    ):
        return "Rework", score
    return ("Accept" if r["decision"] == "Accept" else "Pending"), score


def verified(home, state, key):
    entry = state["versions"][key]
    folder = home / key
    if sha(folder / "scene.blend") != entry["sha"]:
        raise ValueError("스냅샷 변경 감지")
    for p, h in entry["checks"].items():
        if sha(folder / p) != h:
            raise ValueError("검사 결과 변경 " + p)
    return folder


def check_inputs(home, state):
    for name, h in state["inputs"].items():
        if sha(home / name) != h:
            raise ValueError(name + " 변경, 새 기준 필요")


def initialize(home, args):
    home.mkdir(parents=True, exist_ok=False)
    c = load(args.config or TEMPLATES / "config.json")
    c["unity"] = unity()
    write(home / "config.json", c)
    profile = load(args.profile or TEMPLATES / "profile.json")
    profile["name"] = profile["name"] or home.name
    inputs = ["config.json", "profile.json"]
    for i, r in enumerate(profile["references"]):
        for container, k in [
            (r, "file"),
            *((r["masks"], k) for k in r.get("masks", {})),
        ]:
            src = Path(container[k])
            dst = Path("references") / (str(len(inputs)) + src.suffix)
            (home / dst).parent.mkdir(exist_ok=True)
            shutil.copyfile(src, home / dst)
            inputs.append(dst.as_posix())
            container[k] = dst.as_posix()
    write(home / "profile.json", profile)
    file = args.file.resolve()
    shutil.copyfile(file, home / "original.blend")
    inputs.append("original.blend")
    state = dict(
        original=str(file),
        inputs={k: sha(home / k) for k in inputs},
        current=None,
        best=None,
        last=None,
        user=None,
        versions={},
        stall=0,
        seconds=0,
        renders=0,
        status="Pending",
    )
    write(home / "state.json", state)
    return state


def capture(home, state, args, restore=False):
    check_inputs(home, state)
    c = load(home / "config.json")
    budget = c["budget"]
    base = args.base or state["last"] or "baseline"
    prior = verified(home, state, base) if state["versions"] else None
    src = prior / "scene.blend" if prior else Path(state["original"])
    if restore and state["versions"][base]["decision"] not in ("Accept", "Baseline"):
        raise ValueError("채택본과 기준만 복원")
    if not prior and sha(src) != state["inputs"]["original.blend"]:
        raise ValueError("사용자 원본 변경")
    plan = load(args.plan) if args.plan else {}
    if set(plan) & {"inspect", "restore"}:
        raise ValueError("예약된 실행 옵션")
    if prior and not restore and state["versions"][base]["version"] != version():
        raise ValueError("실행기 변경, 새 기준 촬영 필요")
    if restore:
        plan = {"restore": True, "target": "복원 " + base}
    elif prior:
        if state["status"] in ("Needs New Approach", "Converged", "Reference Conflict"):
            raise ValueError("새 접근 또는 원화 확인 필요")
        if (
            sum(
                v["base"] == base and v["decision"] == "Candidate"
                for v in state["versions"].values()
            )
            >= budget["candidates"]
        ):
            raise ValueError("미판정 후보 한도")
        if not plan.get("target") or not plan.get("hypothesis"):
            raise ValueError("수정 부위와 가설 필요")
        if args.file:
            if plan.get("ops"):
                raise ValueError("외부 후보와 자동 편집은 분리")
            src = args.file.resolve()
        elif not plan.get("ops"):
            raise ValueError("수정 명령 또는 후보 파일 필요")
        if state["versions"][base]["decision"] not in (
            "Accept",
            "Baseline",
            "User Approved",
        ):
            raise ValueError("검증된 기준만 사용")
    elif plan:
        raise ValueError("기준 수정 금지")
    supported = {
        "geometric",
        "clay",
        "toon",
        "normal",
        "wire",
        "unlit",
        "depth",
        "silhouette",
        "id",
        *c["regions"],
    }
    if set(passes(c)) - supported or any("/" in p or "\\" in p for p in passes(c)):
        raise ValueError("패스 이름 확인")
    count = len(expected(c))
    iteration = sum(k.isdecimal() for k in state["versions"]) + 1
    if not restore and (
        state["seconds"] >= budget["seconds"]
        or state["renders"] + count > budget["renders"]
        or iteration > budget["iterations"]
    ):
        state["status"] = "Budget Reached"
        write(home / "state.json", state)
        raise ValueError(state["status"])
    key = (
        "recover-" + uuid.uuid4().hex[:8]
        if restore
        else f"{iteration:04d}"
        if prior
        else "baseline"
    )
    folder = home / key
    if folder.exists():
        raise ValueError("기존 폴더 보존 " + key)
    folder.mkdir()
    write(folder / "config.json", c)
    write(folder / "changes.json", plan)
    start = time.monotonic()
    try:
        if restore:
            shutil.copyfile(src, folder / "scene.blend")
            src = folder / "scene.blend"
        before = sha(src)
        blender(
            folder,
            src,
            budget["seconds"]
            if restore
            else max(1, budget["seconds"] - state["seconds"]),
        )
        if sha(src) != before:
            raise ValueError("실행 중 파일 변경")
        allowed = (
            load(folder / "changed.json")
            if (folder / "changed.json").exists()
            else plan.get("allow", {})
        )
        for obj, blocked in c.get("protected", {}).items():
            if blocked == "all":
                allowed.pop(obj, None)
            elif obj in allowed:
                allowed[obj] = sorted(set(allowed[obj]) - set(blocked))
        issues = (
            diff(prior, folder, 0 if restore else c["tolerance"], allowed)
            if prior
            else []
        )
        if issues:
            raise ValueError(str(issues))
        for f in expected(c):
            with Image.open(folder / "renders" / f) as im:
                im.verify()
        if prior and load(prior / "cameras.json") != load(folder / "cameras.json"):
            raise ValueError("카메라 불일치")
        if restore:
            write(
                folder / "recovery.json",
                {
                    f: pixels_match(folder / "renders" / f, prior / "renders" / f)
                    for f in expected(c)
                },
            )
            if not all(load(folder / "recovery.json").values()):
                raise ValueError("복원 이미지 차이")
        history = list(
            dict.fromkeys(
                [
                    home / k
                    for k in [base, state["current"], state["best"]]
                    if k in state["versions"]
                ]
            )
        )
        compare(home, folder, history)
        files = evidence(folder)
        write(folder / "review.json", review_form(c, files))
        entry = dict(
            base=base,
            sha=sha(folder / "scene.blend"),
            checks={
                p: sha(folder / p)
                for p in (
                    "scene.json",
                    "vertices.npz",
                    "config.json",
                    "cameras.json",
                    "changes.json",
                    "metrics.json",
                )
            },
            files=files,
            version=version(),
            decision="Baseline"
            if not prior
            else "Recovered"
            if restore
            else "Candidate",
            score=None,
        )
        state["versions"][key] = entry
        state["current"] = base if restore else key
        state["status"] = "Pending"
        print(key, entry["decision"])
    except BaseException as e:
        state["current"] = state["last"] or ("baseline" if prior else None)
        state["status"] = "Blocked"
        write(folder / "failure.json", dict(error=str(e), fallback=state["current"]))
        folder.rename(home / ("failed-" + uuid.uuid4().hex[:10]))
        raise
    finally:
        state["seconds"] += round(time.monotonic() - start, 2)
        state["renders"] += count
        write(home / "state.json", state)
    return key


def decide(home, state, args):
    check_inputs(home, state)
    key = args.base or state["current"]
    folder = verified(home, state, key)
    item = state["versions"][key]
    if item["decision"] not in ("Candidate", "Baseline", "Recovered"):
        raise ValueError("결정 이력 보존")
    c = load(home / "config.json")
    r = load(folder / "review.json")
    if evidence(folder) != item["files"]:
        raise ValueError("촬영 자료 변경")
    refs = load(home / "profile.json")["references"]
    history = [k for k in (state["last"], state["best"]) if k and k != key]
    decision, score = evaluate(c, r, item["files"])
    if decision == "Accept":
        if not any(ref["priority"] == "P0" for ref in refs) or any(
            ref["priority"] == "P0"
            and (
                ref["file"] not in r["originals"]
                or f"ref{i}" not in load(folder / "metrics.json")
            )
            for i, ref in enumerate(refs)
        ):
            decision = "Pending"
        if c.get("border"):
            decision = "Pending"
        modes = passes(c)
        if not {"clay", "toon", "silhouette"} <= set(modes) or not {
            int(a) for a in r["directions"]
        } <= {v["yaw"] for v in views(c)}:
            decision = "Pending"
        for k in history:
            prior = load(verified(home, state, k) / "decision.json")["review"]
            if evaluate(c, r, item["files"], prior)[0] != "Accept":
                decision = "Rework"
    if key == "baseline" and decision != "Accept":
        print("기준 유지", decision)
        return
    if item["decision"] == "Recovered":
        raise ValueError("복원 기록은 승격하지 않음")
    if decision == "Pending":
        print("Pending")
        return
    write(folder / "decision.json", dict(review=r, decision=decision, score=score))
    item["checks"]["decision.json"] = sha(folder / "decision.json")
    item.update(decision=decision, score=score)
    if decision == "Accept":
        state["current"] = state["last"] = key
        if r["best"]:
            state["best"] = key
        state["stall"] = 0
        stages = {
            "clay",
            "geometric",
            "toon",
            "silhouette",
            "normal",
            "depth",
            "wire",
            "unlit",
            "id",
        }
        final = c["level"] == "full" and c["expressions"] and stages <= set(passes(c))
        unity_ok = isinstance(r["unity"], dict) and all(
            Path(r["unity"].get(k, "")).is_file() for k in ("tps", "combat", "dialogue")
        )
        state["status"] = (
            "Completed"
            if final and unity_ok and score >= c.get("goal", 80)
            else "Pending"
        )
    else:
        state["current"] = state["last"] or "baseline"
        state["stall"] += 1
        state["status"] = (
            "Needs New Approach"
            if state["stall"] >= c["budget"]["stall"]
            else "Pending"
        )
    write(home / "state.json", state)
    if decision == "Reject" and key != "baseline":
        args.base = state["current"]
        status = state["status"]
        capture(home, state, args, True)
        state["status"] = status
        write(home / "state.json", state)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "command",
        choices=[
            "inspect",
            "init",
            "run",
            "restore",
            "report",
            "review",
            "status",
            "approve",
            "compare",
            "resume",
            "measure",
            "stop",
        ],
    )
    parser.add_argument("home", type=Path)
    for key in ("file", "profile", "config", "plan"):
        parser.add_argument("--" + key, type=Path)
    parser.add_argument("--base")
    parser.add_argument("--approval")
    a = parser.parse_args()
    h = a.home.resolve()
    if a.command == "inspect":
        h.mkdir(parents=True, exist_ok=False)
        write(h / "config.json", load(a.config or TEMPLATES / "config.json"))
        write(h / "changes.json", {"inspect": True})
        blender(h, a.file.resolve(), 300)
        print(h / "scene.json", sys.executable, platform.python_version())
        return
    state = initialize(h, a) if a.command == "init" else load(h / "state.json")
    if a.command == "stop":
        if a.approval not in (
            "Converged",
            "Needs New Approach",
            "Reference Conflict",
            "Blocked",
            "Budget Reached",
        ):
            raise ValueError("종료 상태 확인")
        state["status"] = a.approval
        state["current"] = state["best"] or state["last"] or "baseline"
        write(h / "state.json", state)
    if a.command == "measure":
        check_inputs(h, state)
        item = state["versions"][a.base]
        if "decision.json" in item["checks"] or not a.file:
            raise ValueError("미판정 자료와 points.json 필요")
        folder = verified(h, state, a.base)
        if evidence(folder) != item["files"]:
            raise ValueError("촬영 자료 변경")
        write(folder / "points.json", load(a.file))
        compare(h, folder, [h / item["base"]] if a.base != "baseline" else [])
        item["files"] = evidence(folder)
        for f in ("points.json", "metrics.json"):
            item["checks"][f] = sha(folder / f)
        write(
            folder / "review.json", review_form(load(h / "config.json"), item["files"])
        )
        write(h / "state.json", state)
    if a.command == "resume":
        check_inputs(h, state)
        for p in list(h.iterdir()):
            if (
                p.name.isdecimal()
                or p.name == "baseline"
                or p.name.startswith("recover-")
            ) and p.name not in state["versions"]:
                p.rename(h / ("interrupted-" + uuid.uuid4().hex[:8]))
        for key in (state["last"], state["current"]):
            if key:
                verified(h, state, key)
        if not state["versions"]:
            capture(h, state, a)
    if a.command in ("init", "run", "restore"):
        capture(h, state, a, a.command == "restore")
    if a.command == "review":
        decide(h, state, a)
    if a.command == "approve":
        verified(h, state, a.base)
        if not a.approval or state["versions"][a.base]["decision"] != "Accept":
            raise ValueError("사용자 승인 근거와 채택본 필요")
        state["versions"][a.base]["approval"] = a.approval
        state["user"] = a.base
        write(h / "state.json", state)
    if a.command == "compare":
        folders = [verified(h, state, k) for k in a.base.split(",")]
        for fn in expected(load(h / "config.json")):
            sheet(
                [(p.name, p / "renders" / fn) for p in folders],
                h / ("compare_" + fn),
                h.name + " · " + fn,
                4,
                512,
            )
    print(state["status"], state["current"], state["last"], state["best"])
    if (HERE / "report.py").exists():
        from report import report

        report(h, state)


if __name__ == "__main__":
    main()
