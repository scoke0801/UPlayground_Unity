"""Unity StridePlaybackValidation 평지 프리뷰를 집계한다.

python -B Tools/Locomotion/validation.py --input output/stride/full.tsv --out output/stride/validation
같은 추출본의 --catalog output/stride/catalog.tsv를 주면 셋 이름과 상한도 대조한다.
종료 코드 0은 집계 완료, 1은 누락·미측정·변위 증가 등 검토 필요, 2는 입력·출력 오류다.
"""
import argparse
import csv
import hashlib
import json
import math
import re
import sys
from collections import Counter, defaultdict
from itertools import product
from pathlib import Path


FPS = (30, 60, 120)
JOB = ("guid", "slot", "shape", "prefab")
BASE_METRICS = ("before_mm", "after_mm", "offset_mm", "length_mm", "angle_delta")
HEEL = ("ankle_delta", "height_mm", "heel_mm")
METRICS = BASE_METRICS + HEEL
SPANS = tuple(k + "_span" for k in METRICS)
HEADER = JOB + ("mode", "fps", "rate", "foot", "speed", "windows", "steps") + BASE_METRICS
SKIPS = {
    "속도": "지지 길이 0 또는 발 고정 비활성",
    "본 누락": "한쪽 이상 발 본 연결 실패",
    "누락": "Animator·첫 클립·재생 길이 중 누락",
}


def group_by(rows, keys):
    groups = defaultdict(list)
    for row in rows:
        groups[tuple(row[k] for k in keys)].append(row)
    return groups


def number(text, label, integer=False):
    try:
        value = int(text) if integer else float(text)
    except ValueError:
        raise ValueError(f"{label} 숫자 형식 오류 {text!r}") from None
    if value < 0 or not math.isfinite(value):
        raise ValueError(f"{label} 음수 또는 비유한 값 {text!r}")
    return value


def read_catalog(path):
    sets = {}
    with path.open(encoding="utf-8-sig") as stream:
        rows = csv.reader(stream, delimiter="\t")
        if next(rows, []) != ["GUID", "경로", "유형", "폴백", "보폭설정", "상한"]:
            raise ValueError("catalog.tsv 헤더 불일치")
        for i, cols in enumerate(rows, 2):
            if len(cols) == 3 and cols[2] == "무기표":
                continue
            if len(cols) != 6 or cols[2] != "일반" or cols[0] in sets:
                raise ValueError(f"catalog.tsv {i}행 형식 오류 또는 중복")
            sets[cols[0]] = (Path(cols[1]).stem, number(cols[-1], "상한"))
    return sets


def parse_row(cols, line, header=HEADER):
    if len(cols) < 5 or any(not c.strip() for c in cols[:5]):
        raise ValueError("조합 식별자 또는 모드 누락")
    if not all(re.fullmatch("[0-9a-fA-F]{32}", c) for c in (cols[0], cols[2])):
        raise ValueError("셋 GUID 또는 체형 해시 오류")
    row = dict(zip(header, cols), line=line)
    mode = row["mode"]
    if mode in SKIPS and len(cols) == 5:
        return dict(row, reason=SKIPS[mode])
    if mode not in ("발끝", "IK 목표") or len(cols) != len(header):
        raise ValueError(f"모드 또는 열 수 오류 ({mode}, {len(cols)}열)")

    for key in HEEL:
        row.setdefault(key, None)
    for key in header[5:]:
        row[key] = number(row[key], key, key in ("fps", "foot", "windows", "steps"))
    if row["fps"] not in FPS or row["foot"] not in (0, 1):
        raise ValueError("FPS 또는 발 번호 오류")
    if not row["speed"] or not row["rate"] or not math.isfinite(row["speed"] * row["rate"]):
        raise ValueError("기준 속도 또는 재생 배율 오류")
    if row["angle_delta"] > 180:
        raise ValueError("무릎 내각 변화가 180도 초과")
    if (row["ankle_delta"] or 0) > 180:
        raise ValueError("발목 방향 변화가 180도 초과")
    if mode == "IK 목표":
        if row["length_mm"] or row["angle_delta"] or any(row[k] for k in HEEL):
            raise ValueError("IK 목표에 계산하지 않는 관절 값이 기록됨")
        row["length_mm"] = row["angle_delta"] = None
        for key in HEEL:
            row[key] = None

    row["travel_mps"] = round(row["speed"] * row["rate"], 8)
    row["rate_mode"] = "원속" if row["rate"] == 1 else "상한"
    # 보정량과 관절 변화는 지지 판정 전 매 Tick에서 측정한다. 수평 변위만 steps가 필요하다.
    if not row["steps"]:
        if row["before_mm"] or row["after_mm"]:
            raise ValueError("비교 표본 없이 수평 이동이 기록됨")
        row["before_mm"] = row["after_mm"] = None
        row["change"] = "미측정"
        row["reason"] = "지지 후속 표본 없음" if row["windows"] else "지지 구간 미관측"
    else:
        if not row["windows"]:
            raise ValueError("지지 구간 없이 비교 표본이 기록됨")
        delta = row["delta_mm"] = round(row["after_mm"] - row["before_mm"], 3)
        row["change"] = "증가" if delta > 0 else "감소" if delta < 0 else "동일"
        if delta > 0:
            row["reason"] = "보정 후 지지 중 최대 수평 이동 증가"
    return row


def validate_job(rows):
    if len({r["mode"] for r in rows}) != 1:
        raise ValueError("한 조합의 모드가 일치하지 않음")
    if rows[0]["mode"] in SKIPS:
        if len(rows) != 1:
            raise ValueError("검사 제외 행 중복")
        return None
    if len({r["speed"] for r in rows}) != 1:
        raise ValueError("한 조합의 기준 속도가 달라짐")
    samples = Counter((r["fps"], r["rate"], r["foot"]) for r in rows)
    for key, count in samples.items():
        if count > 1:
            raise ValueError(f"FPS·배율·발 중복 {key}")
    rates = {r["rate"] for r in rows}
    if len(rates) != 2 or 1 not in rates:
        raise ValueError(f"원속·상한 배율 누락 또는 불일치 {sorted(rates)}")
    missing = set(product(FPS, rates, (0, 1))) - samples.keys()
    if missing:
        raise ValueError(f"FPS·배율·발 누락 {sorted(missing)}")
    return (rates - {1}).pop()


def read_playback(data, catalog=None):
    lines = data.decode("utf-8-sig").splitlines()
    header = tuple(lines[0].split("\t")) if lines else ()
    if header not in (HEADER, HEADER + HEEL):
        raise ValueError("보행 TSV 헤더 불일치")
    footer = re.fullmatch(r"# 완료\t([0-9]+)", lines[-1])
    if not footer:
        raise ValueError("불완전 파일. 마지막 행에 완료 표시와 검토 건수 필요")
    reviewed = int(footer[1])
    rows = []
    for line, text in enumerate(lines[1:-1], 2):
        try:
            row = parse_row(text.split("\t"), line, header)
            if catalog is not None:
                if row["guid"] not in catalog or not catalog[row["guid"]][1]:
                    raise ValueError("카탈로그에 상한이 설정된 일반 셋 없음")
                row["set"] = catalog[row["guid"]][0]
            rows.append(row)
        except ValueError as error:
            raise ValueError(f"{line}행 {error}") from None

    jobs = group_by(rows, JOB)
    limits = {}
    for (guid, slot, _, _), batch in jobs.items():
        try:
            limit = validate_job(batch)
            if limit is None:
                continue
            if limit != limits.setdefault(guid, limit):
                raise ValueError("같은 셋에 서로 다른 상한 배율")
            if catalog is not None and limit != catalog[guid][1]:
                raise ValueError(f"상한 {limit}배와 카탈로그 {catalog[guid][1]}배 불일치")
        except ValueError as error:
            raise ValueError(f"{batch[0]['line']}행부터 {guid} {slot} {error}") from None
    # Unity는 키나 보폭이 없는 슬롯도 done에 포함하지만 결과 행을 쓰지 않는다.
    if not jobs or len(jobs) > reviewed:
        raise ValueError(f"검토 {reviewed}건과 기록 {len(jobs)}건 불일치 또는 빈 파일")
    return rows, reviewed, len(jobs)


def compare_fps(rows):
    """배율과 발까지 같은 세 FPS만 대조한다. 최초 지지 관측 시각도 FPS에 따라 달라진다."""
    keys = JOB + ("mode", "rate", "foot")
    comparisons = []
    for key, group in group_by(rows, keys).items():
        by_fps = {r["fps"]: r for r in group}
        result = dict(zip(keys, key), set=group[0].get("set"))
        for fps in FPS:
            for field in ("line", "steps", *METRICS):
                result[f"{field}_{fps}"] = by_fps[fps][field]
        result["measured_fps"] = sum(r["steps"] > 0 for r in group)
        for field in METRICS:
            values = [r[field] for r in group]
            result[field + "_span"] = None if None in values else round(max(values) - min(values), 4)
        comparisons.append(result)
    return comparisons


def compare_rates(rows):
    """같은 FPS·같은 발의 원속 행을 찾고, 상한 행에서만 보정 후 차이를 기록한다."""
    for pair in group_by(rows, JOB + ("fps", "foot")).values():
        base, limit = sorted(pair, key=lambda r: r["rate"] != 1)
        limit["base_line"] = base["line"]
        if base["steps"] and limit["steps"]:
            limit["limit_minus_base_mm"] = round(limit["after_mm"] - base["after_mm"], 3)


def add_peaks(result, rows, fields, reference):
    for field in fields:
        values = sorted((r[field], r[reference]) for r in rows if r.get(field) is not None)
        if not values:
            continue
        # TSV의 각 수치는 한 조건의 최댓값이다. p95도 프레임이 아닌 조건 수 기준이다.
        result[field + "_p95"] = values[math.ceil(len(values) * .95) - 1][0]
        result[field + "_max"], result[field + "_line"] = values[-1]


def summarize(rows, comparisons=None):
    if rows[0]["mode"] in SKIPS:
        return dict(jobs=len(rows), rows=len(rows), skipped=len(rows))
    changes = Counter(r.get("change") for r in rows)
    result = dict(jobs=len(group_by(rows, JOB)), rows=len(rows),
                  measured=sum(bool(r.get("steps")) for r in rows),
                  unmeasured=changes["미측정"], decreased=changes["감소"],
                  unchanged=changes["동일"], increased=changes["증가"])
    result["rate_max"] = max(r["rate"] for r in rows)
    result["travel_mps_max"] = max(r["travel_mps"] for r in rows)
    paired = [r["limit_minus_base_mm"] for r in rows if "limit_minus_base_mm" in r]
    result["rate_pairs"] = len(paired)
    result["higher_at_limit"] = sum(d > 0 for d in paired)
    add_peaks(result, rows, (*METRICS, "limit_minus_base_mm"), "line")
    if comparisons is not None:
        result["fps_groups"] = len(comparisons)
        result["fps_complete"] = sum(c["measured_fps"] == len(FPS) for c in comparisons)
        # line_30는 세 행을 찾는 대표 번호다. 특정 FPS에서 차이가 발생했다는 뜻은 아니다.
        add_peaks(result, comparisons, SPANS, "line_30")
    return result


def summarize_groups(rows, comparisons, keys):
    grouped = group_by(comparisons, keys) if comparisons is not None else None
    results = []
    for key, group in group_by(rows, keys).items():
        result = dict(zip(keys, key))
        if "guid" in keys:
            result["set"] = group[0].get("set")
        result.update(summarize(group, grouped[key] if grouped is not None else None))
        results.append(result)
    return results


def findings(rows, sets):
    # 극값의 절대 합격선은 없다. 각 셋에서 직접 확인할 조건을 별도 표시한다.
    peaks = defaultdict(dict)
    for entry in sets:
        for field, label in (("after_mm", "보정 후 수평 이동"), ("offset_mm", "보정량"),
                             ("length_mm", "대퇴·하퇴 중 최대 길이 변화"), ("angle_delta", "무릎 내각 변화"),
                             ("ankle_delta", "발목 방향 변화"), ("height_mm", "발끝 높이 변화"),
                             ("heel_mm", "발목 상승량"), ("after_mm_span", "FPS 간 수평 이동 차이"),
                             ("limit_minus_base_mm", "상한에서 수평 이동 증가")):
            if field == "limit_minus_base_mm" and not entry.get("higher_at_limit"):
                continue
            if entry.get(field + "_max"):
                peaks[entry[field + "_line"]][label] = entry[field + "_max"]
    for row in rows:
        if "reason" in row:
            kind = "속도만 설정" if row["mode"] == "속도" else "검토 필요"
            yield dict(kind=kind, **row)
        if row.get("rate", 1) < 1:
            yield dict(row, kind="검토 필요", reason="셋의 상한 배율이 원속보다 낮음")
        if row["line"] in peaks:
            labels = [f"{k} {v}" for k, v in peaks[row["line"]].items()]
            yield dict(row, kind="셋·모드별 최대 참고", reason=" / ".join(labels))


def analyze(data, catalog=None):
    rows, reviewed, recorded = read_playback(data, catalog)
    samples = [r for r in rows if "fps" in r]
    compare_rates(samples)
    comparisons = compare_fps(samples)
    sets = summarize_groups(rows, comparisons, ("guid", "mode"))
    issues = list(findings(rows, sets))
    reasons = Counter(row["reason"] for row in issues if row["kind"] == "검토 필요")
    if not samples:
        reasons["재생 측정 행 없음"] += 1
    summary = dict(
        status="검토 필요" if reasons else "집계 완료",
        sha256=hashlib.sha256(data).hexdigest(),
        reviewed=reviewed, recorded=recorded, unreported=reviewed - recorded,
        sets=len({r["guid"] for r in rows}), samples=len(samples),
        catalog_checked=catalog is not None, review_reasons=reasons,
        by_mode=summarize_groups(rows, comparisons, ("mode",)),
        by_fps_rate=summarize_groups(samples, None, ("mode", "fps", "rate_mode")),
        notes=[
            "검토 건수에는 키·보폭 등의 사유로 결과 행이 없는 조합이 포함된다. 미기록 사유는 원본만으로 구별할 수 없다.",
            "평지 프리뷰 수치다. IK 목표는 발목 목표점만 측정한다. 실제 발끝과 관절, 지면 관통, 실전 체감은 별도 확인한다.",
            "steps가 0이면 수평 이동은 미측정이다. 길이와 무릎 각도 변화는 발끝 모드 전체 재생에서만 집계한다.",
            "변화량은 보정 후에서 보정 전을 뺀 값이다. 백분위는 조건별 최대치의 올림 순위다. 관절 극값은 품질 판정선이 아니다.",
            "FPS 차이는 같은 발·배율에서 세 최댓값의 범위다. 최초 지지 관측 시각도 달라진다. 차이의 행 번호는 30fps 행이다.",
            "상한은 TSV에 기록된 두 번째 배율이다. 이동 속도는 반올림된 기준 속도와 배율의 곱이다.",
            "limit_minus_base_mm는 같은 FPS와 발에서 상한과 원속의 보정 후 수평 이동 차이다. 두 측정이 모두 있을 때만 계산한다.",
        ],
    )
    return summary, {"detail.csv": rows, "fps.csv": comparisons, "sets.csv": sets, "findings.csv": issues}


def write_reports(out, summary, tables):
    out.mkdir(parents=True, exist_ok=True)
    detail = HEADER + HEEL + ("line", "set", "rate_mode", "travel_mps", "delta_mm", "change",
                       "base_line", "limit_minus_base_mm", "reason")
    # 첫 행이 검사 제외이거나 전체가 미측정이어도 원본 열과 계산 열의 순서를 유지한다.
    columns = {
        "detail.csv": detail,
        "findings.csv": ("kind",) + detail,
        "fps.csv": JOB + ("mode", "rate", "foot", "set", "measured_fps")
                   + tuple(f"{k}_{fps}" for fps in FPS for k in ("line", "steps", *METRICS))
                   + SPANS,
        "sets.csv": ("guid", "mode", "set", "jobs", "rows", "skipped", "measured", "unmeasured",
                     "decreased", "unchanged", "increased", "rate_max", "travel_mps_max",
                     "rate_pairs", "higher_at_limit", "fps_groups", "fps_complete")
                    + tuple(k + suffix for k in (*METRICS, "limit_minus_base_mm", *SPANS)
                            for suffix in ("_p95", "_max", "_line")),
    }
    for name, rows in tables.items():
        with (out / name).open("w", encoding="utf-8-sig", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=columns[name])
            writer.writeheader()
            writer.writerows(rows)
    (out / "summary.json").write_text(
        json.dumps(summary, ensure_ascii=False, indent=2, allow_nan=False) + "\n", encoding="utf-8")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--out", required=True, type=Path)
    parser.add_argument("--catalog", type=Path)
    args = parser.parse_args(argv)
    try:
        catalog = read_catalog(args.catalog) if args.catalog else None
        summary, tables = analyze(args.input.read_bytes(), catalog)
        sources = {p.resolve() for p in (args.input, args.catalog) if p}
        if any((args.out / name).resolve() in sources for name in [*tables, "summary.json"]):
            raise ValueError("입력과 출력 경로가 겹칩니다")
        write_reports(args.out, summary, tables)
    except (ValueError, OSError, OverflowError, csv.Error) as error:
        print(f"보행 집계 실패. {error}", file=sys.stderr)
        return 2
    print("{status} · {sets}셋 · 검토 {reviewed}건 · 기록 {recorded}건 · 미기록 {unreported}건".format(**summary))
    for mode in summary["by_mode"]:
        if mode["mode"] in SKIPS:
            print("{mode} {jobs}조합 · 재생 검사 제외".format(**mode))
        else:
            print("{mode} {jobs}조합 · 변위 측정 {measured}행 · 미측정 {unmeasured}행 · 증가 {increased}행".format(**mode))
    for reason, count in summary["review_reasons"].items():
        print(f"{reason} {count}건")
    return int(bool(summary["review_reasons"]))


if __name__ == "__main__":
    sys.exit(main())
