"""저장소 루트에서 uv run --offline --no-project python -X utf8 -B Tools/Locomotion/analyze.py

Unity 전체 검사 직후 실행한다. --surface는 같은 검사에서 표면 추출까지 마친 경우만 쓴다.
작업 목록과 진행표는 output/stride/catalog, 권장값과 계획은 output/stride에 저장한다.
최종 계획은 모든 검사를 마친 뒤 교체하며 기존 설정·에셋·문서를 쓰지 않는다.
"""
import argparse
import hashlib
import json
import math
import re
import shutil
import sys
from collections import defaultdict
from contextlib import ExitStack
from functools import partial
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch

import curves
import inventory
import links
import loopcheck
import plan
import report
import special

INPUT = ("catalog.tsv", "slots.tsv", "bindings.tsv", "bones.tsv", "samples.tsv", "survey.txt")
SURFACE = ("surface.txt", "surface.tsv", "surface-markers.tsv")


def stamp(path):
    stat = path.stat()
    return stat.st_size, stat.st_mtime_ns


def check_survey(folder):
    """전체 표본 수와 본별 두 바퀴를 확인한다. 접점이 없는 액터의 표본 번호는 0이다."""
    text = (folder/"survey.txt").read_text(encoding="utf-8-sig").strip()
    count = re.fullmatch(r"프리팹 (\d+), 모션셋 연결 (\d+), 리그·클립 조합 (\d+)", text)
    if not count or min(map(int, count.groups())) <= 0:
        raise ValueError("Unity 전체 검사가 완료되지 않았습니다.")
    if stamp(folder/"catalog.tsv")[1] > stamp(folder/"survey.txt")[1]:
        raise ValueError("목록이 측정보다 새롭습니다. Unity 전체 검사를 다시 실행하세요.")
    catalog = report.index(report.rows(folder/"catalog.tsv"), "GUID")
    slots = report.rows(folder/"slots.tsv")
    bindings = report.rows(folder/"bindings.tsv")
    if not catalog or not slots or not bindings or "pace" not in bindings[0] or "모션GUID" not in slots[0]:
        raise ValueError("최신 Unity 전체 검사 형식이 필요합니다.")
    assets = {(r["GUID"], r["슬롯"], r["모션GUID"], r["클립GUID"], r["파일ID"]) for r in slots}
    markers, prefabs = defaultdict(set), set()
    for b in report.rows(folder/"bones.tsv"):
        prefabs.add(b["prefab"])
        if b["path"]:
            markers[b["shape"]].add(int(b["index"]))
    if len(prefabs) != int(count[1]):
        raise ValueError("프리팹 수 불일치")
    expected = {}
    for b in bindings:
        identity = b["owner"], b["slot"], b["asset"], b["clip"], b["fileId"]
        if identity not in assets or b["prefab"] not in prefabs or any(
                b[key] not in catalog for key in ("set", "owner", "pace")):
            raise ValueError("목록과 재생 경로 불일치 " + str(identity))
        sample = int(b["sample"])
        if not sample:
            continue
        key = b["shape"], b["clip"], b["fileId"], b["start"], b["end"]
        if expected.setdefault(sample, key) != key or not markers[b["shape"]]:
            raise ValueError(f"표본 식별자 또는 본 불일치 {sample}")
    if sorted(expected) != list(range(1, int(count[3])+1)):
        raise ValueError("표본 번호 누락")
    frames = defaultdict(int)
    for p in curves.read("samples", folder):
        if None in p.values() or None in p:
            raise ValueError("프레임 열 수 오류")
        key = int(p["sample"]), int(p["index"])
        if int(p["frame"]) != frames[key] or not all(
                math.isfinite(float(p[k])) for k in ("x", "y", "z", "ax", "ay", "az")):
            raise ValueError(f"프레임 누락 또는 좌표 오류 {key}")
        frames[key] += 1
    if set(frames) != {(n, i) for n, (shape, *_) in expected.items() for i in markers[shape]}:
        raise ValueError("본별 표본 목록 불일치")
    for (n, i), total in frames.items():
        _, _, _, start, end = expected[n]
        # float 직렬화 오차로 1.5초 경계 양쪽이 될 수 있다.
        unit = (float(end)-float(start))/1.5
        if total not in {192*max(1, math.ceil(unit+d)) for d in (-1e-6, 1e-6)}:
            raise ValueError(f"두 바퀴 표본 수 불일치 {n}/{i} ({total})")
    print(text, flush=True)
    return catalog, bindings


def check_disk(folder, catalog, bindings):
    disk = report.index(report.rows(folder/"inventory.csv"), "guid")
    if disk.keys() != catalog.keys():
        raise ValueError("디스크와 AssetDatabase의 모션 셋 불일치 " + str(disk.keys() ^ catalog.keys()))
    for g, info in disk.items():
        r = catalog[g]
        if (info["path"], info["type"], info["fallback"]) != (r["경로"], r["유형"], r["폴백"] or ""):
            raise ValueError("경로·유형·폴백 불일치 " + info["path"])
        if info["type"] == "일반" and not math.isclose(float(info["maxStrideRate"] or 0),
                                                       float(r["상한"]), abs_tol=1e-5):
            raise ValueError("측정 후 재생 배율 변경 " + info["path"])
    clips = {(r["setGuid"], r["slot"], r["motionGuid"], r["clipGuid"], r["fileId"]): r
             for r in report.rows(folder/"inventory-clips.csv")}
    for b in bindings:
        key = b["owner"], b["slot"].removeprefix("Motion.Locomotion."), b["asset"], b["clip"], b["fileId"]
        clip = clips.get(key)
        if not clip or not math.isclose(float(clip["playbackSpeed"] or 1), float(b["rate"]), abs_tol=1e-5):
            raise ValueError("디스크와 Unity 재생 클립 불일치 " + str(key))


def protect(path, catalog):
    data = json.loads(path.read_text(encoding="utf-8"))
    entries = report.index(data["entries"], "guid")
    if data["version"] != 1 or entries.keys() != {g for g, r in catalog.items() if r["유형"] == "일반"}:
        raise ValueError("계획 버전 또는 항목 누락")
    for g, e in entries.items():
        r = catalog[g]
        if e["path"] != r["경로"] or hashlib.sha256(Path(e["path"]).read_bytes()).hexdigest() != e["sha256"]:
            raise ValueError("분석 중 변경 " + e["path"])
        if e["enabled"] and r["보폭설정"] != "False":
            e.update(enabled=False, reason="기존 보정 보호")
        if e["enabled"] and not e["slots"]:
            raise ValueError("빈 적용 후보 " + e["path"])
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2, allow_nan=False), encoding="utf-8")
    return sum(e["enabled"] for e in entries.values())


def generate(stage, surface):
    catalog, bindings = check_survey(stage)
    directory = stage/"catalog"
    # 모듈의 기본 폴더는 문서 경로다. 이 실행에서만 임시 디렉터리로 제한한다.
    with ExitStack() as stack:
        for module in (inventory, links):
            stack.enter_context(patch.object(module, "OUT", directory))
        for module in (curves, plan):
            stack.enter_context(patch.multiple(module, BASE=stage, DATA=directory,
                read=partial(curves.read, folder=stage), save=partial(curves.save, folder=stage)))
        inventory.main()
        check_disk(directory, catalog, bindings)
        links.main()
        curves.analyse()
        with patch.object(sys, "argv", ["special", "--survey", str(stage), "--out", str(stage/"special.csv")]):
            special.main()
        loopcheck.export(stage, stage/"loops.csv")
        if surface:
            import surface_compare
            summary, feet = surface_compare.analyse(stage)
            report.save(stage/"surface-summary.csv", summary)
            report.save(stage/"surface-feet.csv", feet)
            import markers
            rigs, points = markers.analyse(stage)
            marker_dir = stage/"markers-study"
            marker_dir.mkdir(exist_ok=True)
            markers.save(rigs, "rigs", marker_dir)
            markers.save(points, "points", marker_dir)
        plan.plan()
        enabled = protect(stage/"plan.json", catalog)
        with patch.object(sys, "argv", ["report", "--catalog", str(directory), "--survey", str(stage),
                                        "--out", str(directory)]):
            report.main()
    return enabled


def run(folder, surface=False):
    inputs = INPUT + (SURFACE if surface else ())
    original = {key: stamp(folder/key) for key in inputs}
    target = folder/"plan.json"
    previous = target.read_bytes() if target.is_file() else None
    with TemporaryDirectory(prefix="analysis-", dir=folder) as tmp:
        stage = Path(tmp)
        for key in inputs:
            shutil.copy2(folder/key, stage/key)
        enabled = generate(stage, surface)
        if original != {key: stamp(folder/key) for key in inputs} or previous != (
                target.read_bytes() if target.is_file() else None):
            raise ValueError("분석 중 원본 또는 기존 계획 변경")
        # 기존 계획을 건드리지 않고 부속 표부터 갱신한다. 마지막 단일 파일 교체만 계획을 활성화한다.
        (folder/"catalog").mkdir(exist_ok=True)
        for path in stage.rglob("*"):
            if path.is_file() and path.name not in (*inputs, "plan.json"):
                destination = folder/path.relative_to(stage)
                destination.parent.mkdir(parents=True, exist_ok=True)
                if not destination.exists() or path.read_bytes() != destination.read_bytes():
                    path.replace(destination)
                elif stamp(destination)[1] < original["survey.txt"][1]:
                    # 새 Unity 추출과 내용이 같아도 이후 단계에서 이전 표본으로 오인하지 않는다.
                    destination.touch()
        new = stage/"plan.json"
        if previous != new.read_bytes():
            if previous is not None:
                backup = stage/"plan.previous.json"
                backup.write_bytes(previous)
                backup.replace(folder/backup.name)
            new.replace(target)
        elif stamp(target)[1] < original["survey.txt"][1]:
            target.touch()
    print(f"분석 완료 · 선택 가능 {enabled}셋 · {target}", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--surface", action="store_true", help="동일 시점의 표면 표본까지 검사")
    args = parser.parse_args()
    run(Path("output/stride"), args.surface)
