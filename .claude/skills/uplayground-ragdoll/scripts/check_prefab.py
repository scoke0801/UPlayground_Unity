"""Unity 텍스트 프리팹의 직접 직렬화된 렉돌 연결을 읽기 전용으로 검사한다."""
import argparse
from pathlib import Path
import re
import sys


def field(text, key):
    match = re.search(rf"^ *{re.escape(key)}: *(.+)$", text, re.M)
    if not match:
        raise ValueError(f"{key} 필드 없음")
    return match[1].strip()


def ref(text, key):
    match = re.fullmatch(r"\{fileID: (-?\d+)\}", field(text, key))
    if not match:
        raise ValueError(f"{key} 로컬 참조를 확인할 수 없음")
    return match[1]


def check(text, script_guid):
    docs = {m[1]: m[2] for m in re.finditer(
        r"^--- !u!\d+ &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)", text, re.M | re.S)}
    actors = [doc for doc in docs.values() if re.search(
        rf"^  m_Script: .*guid: {re.escape(script_guid)},", doc, re.M)]
    if len(actors) != 1:
        raise ValueError(f"직접 기록된 ActorRagdoll {len(actors)}개. 미배치 또는 상속 여부를 Unity에서 확인")
    actor = actors[0]

    def resolve(file_id, kind):
        doc = docs.get(file_id, "")
        if not doc.startswith(kind + ":"):
            raise ValueError(f"{kind} 참조 오류(fileID {file_id})")
        return doc

    proxy_id = ref(actor, "_proxyRoot")
    proxy = resolve(proxy_id, "Transform")
    proxy_go = resolve(ref(proxy, "m_GameObject"), "GameObject")
    parent = resolve(ref(proxy, "m_Father"), "Transform")
    if field(proxy_go, "m_Name") != "RagdollProxy" or ref(parent, "m_GameObject") != ref(actor, "m_GameObject"):
        raise ValueError("프록시 이름 또는 액터 루트 연결 오류")

    children = set()
    colliders = set()
    for doc in docs.values():
        if doc.startswith("Transform:") and "  m_Father:" in doc and ref(doc, "m_Father") == proxy_id:
            children.add(ref(doc, "m_GameObject"))
        if doc.startswith(("CapsuleCollider:", "SphereCollider:")) and "  m_GameObject:" in doc:
            colliders.add(ref(doc, "m_GameObject"))

    parts = re.split(r"^  - id: ", actor.partition("  _bones:\n")[2], flags=re.M)[1:]
    if len(parts) < 3:
        raise ValueError("빌더 최소 본 수 미달 또는 지원하지 않는 직렬화 형식")
    bodies, sources = [], set()
    for i, part in enumerate(parts):
        name = part.splitlines()[0]
        source, body, joint = (ref(part, key) for key in ("source", "body", "joint"))
        index = int(field(part, "parentIndex"))
        resolve(source, "Transform")
        rb = resolve(body, "Rigidbody")
        go = ref(rb, "m_GameObject")
        resolve(go, "GameObject")
        if source in sources or body in bodies or go not in children:
            raise ValueError(f"{name} 중복 참조 또는 프록시 계층 밖의 물리 본")
        if go not in colliders or field(rb, "m_IsKinematic") != "1":
            raise ValueError(f"{name} 콜라이더 누락 또는 초기 키네마틱 설정 오류")
        if i == 0:
            if index != -1 or joint != "0":
                raise ValueError(f"{name} 루트 부모 또는 조인트 오류")
        else:
            link = resolve(joint, "ConfigurableJoint")
            if not 0 <= index < i or ref(link, "m_GameObject") != go or ref(link, "m_ConnectedBody") != bodies[index]:
                raise ValueError(f"{name} 부모 인덱스 또는 조인트 연결 오류")
        children.remove(go)
        bodies.append(body)
        sources.add(source)
    if children:
        raise ValueError("본 목록에 없는 프록시 자식이 있음")
    return len(bodies)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("prefab", type=Path)
    parser.add_argument("--actor-id", help="액터 DB의 prefab GUID까지 대조")
    args = parser.parse_args()
    assets = Path("Assets")

    def read(path):
        return path.read_text(encoding="utf-8-sig")

    if args.actor_id:
        matches = []
        for path in (assets / "10.Datas/Actor/DataBase").glob("*.asset"):
            data = read(path)
            if re.search(rf"^  actorId: {re.escape(args.actor_id)}$", data, re.M):
                matches.append(data)
        if len(matches) != 1:
            raise ValueError(f"actorId {args.actor_id} 일치 {len(matches)}건")
        guid = field(read(Path(str(args.prefab) + ".meta")), "guid")
        if f"guid: {guid}," not in field(matches[0], "prefab"):
            raise ValueError("액터 DB와 대상 프리팹 GUID 불일치")
    script = assets / "02.Scripts/GameActor/Component/Common/Ragdoll/ActorRagdoll.cs.meta"
    count = check(read(args.prefab), field(read(script), "guid"))
    print(f"{args.prefab} — 정적 연결 통과, 본 {count}개, 조인트 {count - 1}개")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError) as error:
        sys.exit(f"검사 미통과: {error}")
