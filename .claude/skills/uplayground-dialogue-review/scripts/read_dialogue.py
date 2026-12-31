"""Unity 대화 그래프를 수정하지 않고 연결 순서와 공유 문안을 확인한다."""
import argparse
import re
import subprocess
import sys
from pathlib import Path

import yaml


def objects(source):
    # Unity의 문서별 클래스 태그와 로컬 fileID를 나눠 음수 ID도 그대로 쓴다.
    parts = re.split(r"(?m)^--- !u!\d+ &(-?\d+)\s*$", source)
    result = {}
    for key, body in zip(parts[1::2], parts[2::2]):
        if int(key) in result:
            raise ValueError(f"중복 fileID {key}")
        result[int(key)] = yaml.safe_load(body).get("MonoBehaviour", {})
    return result


def head(path):
    name = path.resolve().relative_to(Path.cwd().resolve()).as_posix()
    return subprocess.check_output(["git", "show", f"HEAD:./{name}"]).decode("utf-8-sig")


def check_text(path, source):
    def without_lines(data):
        for obj in data.values():
            if "nodeId" not in obj:
                continue
            for item, field in [(obj, "dialogueText")] + [
                (c, "choiceText") for c in obj.get("choices") or []
            ]:
                if field not in item:
                    continue
                value = item[field]
                if value is not None and not isinstance(value, str):
                    raise ValueError(f"{path} {obj['nodeId']} 문자열 형식 확인")
                item[field] = bool(value and value.strip())
        return data

    meta = Path(str(path) + ".meta")
    if (head(meta).splitlines() != meta.read_text("utf-8-sig").splitlines()
            or without_lines(objects(head(path))) != without_lines(objects(source))):
        raise ValueError(f"{path} 문안 외 변경 또는 빈 대사 전환. git diff와 비교할 것")


def links(node):
    for label, field in (("", "nextNodeId"), ("참 ", "trueNextNodeId"), ("거짓 ", "falseNextNodeId")):
        if node.get(field):
            yield label, node[field]
    for choice in node.get("choices") or []:
        yield f"선택 [{choice.get('choiceText')}] ", choice.get("nextNodeId")


def show(graph, guid, assets, blind):
    nodes = {}
    for ref in graph["nodes"]:
        owner = ref.get("guid", guid)
        key = ref["fileID"]
        item = assets.get(owner, {}).get(key)
        if not item or not item.get("nodeId"):
            raise ValueError(f"{graph['graphId']} 노드를 찾을 수 없음. {owner} / {key} 원본 에셋 확인")
        name = item["nodeId"]
        if name in nodes:
            raise ValueError(f"{graph['graphId']} 중복 노드 {name}")
        nodes[name] = item, owner != guid

    def tag(name):
        return str(index.get(name, "?")) if blind else name

    index = {name: i for i, name in enumerate(nodes, 1)}
    pending = [graph["startNodeId"]]
    visited = set()
    while pending:
        name = pending.pop()
        if name in visited:
            continue
        if name not in nodes:
            raise ValueError(f"{graph['graphId']} 시작 노드 오류 {name}")
        visited.add(name)
        node, shared = nodes[name]
        line = node.get("dialogueText") or ""
        speaker = "" if blind else node.get("speakerId") or ""
        targets = []
        following = []
        for label, dest in links(node):
            if dest and dest not in nodes:
                raise ValueError(f"{graph['graphId']} 잘못된 연결 {name} → {dest}")
            targets.append(label + (tag(dest) if dest else "종료"))
            if dest:
                following.append(dest)
        # 갈림길 다음 대답이 다른 분기 사이에 흩어지지 않게 한 경로씩 읽는다.
        pending.extend(reversed(following))
        mark = " (공유)" if shared and not blind else ""
        print(f"  {tag(name)}{mark} {speaker} {line} → {' / '.join(targets) or '종료'}")
    for name in nodes.keys() - visited:
        print(f"  시작점에서 연결되지 않은 노드 {tag(name)}")
    return len(visited), len(nodes)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paths", nargs="+", type=Path)
    parser.add_argument("--blind", action="store_true", help="화자와 노드 이름 숨김")
    parser.add_argument("--text-only", action="store_true", help="저장소 루트에서 HEAD와 비교")
    args = parser.parse_args()
    files = {p for path in args.paths for p in
             (path.rglob("*.asset") if path.is_dir() else [path])}
    assets = {}
    graphs = []
    for path in sorted(files):
        source = path.read_text("utf-8-sig")
        guid = yaml.safe_load(Path(str(path) + ".meta").read_text("utf-8-sig"))["guid"]
        if guid in assets:
            raise ValueError(f"중복 GUID {path}")
        data = objects(source)
        assets[guid] = data
        graphs.extend((guid, o) for o in data.values() if "startNodeId" in o and "nodes" in o)
        if args.text_only:
            check_text(path, source)
    if not graphs:
        raise ValueError("선택한 경로에 대화 그래프가 없습니다.")
    reached = total = 0
    for i, (guid, graph) in enumerate(graphs, 1):
        print(f"\n대화 {i}" if args.blind else f"\n{graph['graphId']}")
        count, size = show(graph, guid, assets, args.blind)
        reached += count
        total += size
    print(f"\n그래프 {len(graphs)}개, 시작점에서 연결된 노드 {reached}/{total}개 (그래프별 집계)")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError, yaml.YAMLError, subprocess.CalledProcessError) as error:
        sys.exit(f"조회 실패. {error}")
