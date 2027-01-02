"""저장소 루트에서 실행한다. --replay는 임시 사본으로만 뒷머리를 재생성한다."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--replay", action="store_true")
parser.add_argument("--sources", action="store_true", help="Tripo 입력과 원본만 생성 기록에 대조")
args = parser.parse_args()
src = Path("ArtSource/BlackPlum/Modular")
tools = src / "02_blender/sway25/Humanoid"
models = Path("Assets/08.Models/Characters/Production/Player/Mukhwa")
h = Path("Assets/08.Models/Characters/Runtime/Player/Mukhwa")
rear = h / "Meshes/Silk11_Rear.asset"
shared = models / "Sway25/Silk11.asset"
prefabs = Path("Assets/03.Prefabs/Actor/Player/Models")
player = prefabs / "PlayerModel_Mukhwa.prefab"
party = Path("Assets/10.Datas/Party")
definition = party / "PlayerCharacters/PlayerCharacterDefinition_Mukhwa.asset"
icons = Path("Assets/04.Images/UI/Portrait")
groups = Path("Assets/AddressableAssetsData/AssetGroups")
errors = []


def check(ok, label):
    if not ok:
        errors.append(str(label))


def read(path):
    if not path.is_file():
        check(False, f"누락 {path}")
        return ""
    return path.read_text(encoding="utf-8-sig")


if args.sources:
    folder = src / "01_tripo"
    parts = json.loads(read(folder / "generation.json"))["parts"]
    parts.append(json.loads(read(folder / "face_r02.json")))
    expected = {"body", "hand", "footwear", "latex", "outfit", "hair", "face", "face_r02"}
    check(len(parts) == 8 and {p["source"]["file"] for p in parts} ==
          {name + ".glb" for name in expected}, "원본 8종")
    count = 0
    for part in parts:
        original = part["source"]
        check(len(part["inputs"]) == (1 if original["file"] == "hand.glb" else 4),
              original["file"] + " 입력 수")
        for item in [*part["inputs"], original]:
            path = folder / (item["file"] if item is original else item["path"])
            check(path.is_file() and hashlib.sha256(path.read_bytes()).hexdigest()
                  == item["sha256"].lower(), path)
        count += len(part["inputs"])
    if errors:
        sys.exit("Tripo 자료 불일치\n" + "\n".join(errors))
    print(f"Tripo 입력 {count}개와 GLB {len(parts)}개 해시 일치")
    sys.exit(0)


def guid(path):
    check(path.is_file(), path)
    match = re.search(r"^guid: ([a-f0-9]{32})$", read(Path(str(path) + ".meta")), re.M)
    check(match, f"GUID {path}")
    return match[1] if match else "MISSING"


def field(data, name, value):
    check(re.search(r"^ +"+name+r": .*guid: "+value+r"\b", data, re.M), name)


for path in [tools / "Sway25_Humanoid.blend", tools / "Build.cs.txt", tools / "rear_tips.py",
             src / "02_blender/BlackPlum_anatomy25.blend", src / "02_blender/lite25/Mist25.zip",
             src / "04_review/lite25/Overview.jpg", src / "04_review/sway25/Humanoid/RearJoin.png"]:
    check(path.is_file(), path)
guid(models / "Lite25/BlackPlum25_Lite.prefab")
for path in h.parent.rglob("*"):
    check(not path.name.lower().endswith((".prefab", ".prefab.meta")), f"부품 폴더에 프리팹이 남음 {path}")
entries = re.findall(r"m_GUID: (\w+)\n    m_Address: Player/Model/(\S+)",
                     read(groups / "Player Models.asset"))
check(entries and len({name for _, name in entries}) == len(entries), "플레이어 모델 주소 누락 또는 중복")
for key, name in entries:
    check(guid(prefabs / f"PlayerModel_{name}.prefab") == key, f"{name} 정본 경로와 등록 GUID 불일치")
model = read(player)
# 의상 검수본에는 기존 체형과 Sway25 골격을 보존한다.
under = read(models / "Under25/Mukhwa_Under25.prefab")
field(under, "m_Avatar", guid(h / "Sway25_Humanoid.fbx"))
check("m_SourcePrefab:" not in under and all(f"  m_Name: {part}\n" in under for part in ("InnerTop", "InnerShorts")),
      "묵화 Under25 검수본과 의상")
field(read(models / "Sway25/Humanoid/PlayerModel_BlackPlum25_Tall.prefab"), "m_Mesh", guid(shared))
# 물리 구성과 저고리 보정의 실제 참조를 검사한다. 본 이름만 남은 경우도 검출한다.
blocks = dict(re.findall(r"^--- !u!\d+ &(-?\d+)\n(.*?)(?=^--- !u!|\Z)", model, re.M | re.S))


def ref(block, key):
    match = re.search(rf"\b{key}: \{{fileID: (-?\d+)\}}", block)
    return match[1] if match else ""


def object_name(block):
    name = re.search(r"^  m_Name: (.+)$", blocks.get(ref(block, "m_GameObject"), ""), re.M)
    return name[1] if name else ""


cloth = [object_name(b) for b in blocks.values() if "::MagicaCloth2.MagicaCloth\n" in b]
check(sorted(cloth) == ["MC2_Bust", "MC2_Hair", "MC2_Locks", "MC2_Pendant", "MC2_Ribbon", "MC2_Skirt"],
      "묵화 물리 6종")
coat_id = next((i for i, b in blocks.items() if b.startswith("SkinnedMeshRenderer:") and object_name(b) == "outfit"), "")
coat = blocks.get(coat_id, "")
entries = [entry for b in blocks.values() if "::UPlayGround.Animation.JointPoseCorrective\n" in b
           and ref(b, "_body") == coat_id
           for entry in re.findall(r"^  - helper: .+\n    anchor: .+\n    end: .+$", b, re.M)]
check(coat_id and len(entries) == 2, "저고리 어깨 보정 2개")
for side in ("Left", "Right"):
    entry = next((e for e in entries if object_name(blocks.get(ref(e, "helper"), "")) == "Sleeve_" + side), "")
    helper = ref(entry, "helper")
    check(helper and f"  - {{fileID: {helper}}}\n" in coat
          and object_name(blocks.get(ref(entry, "anchor"), "")) == "SleevePivot_" + side
          and object_name(blocks.get(ref(entry, "end"), "")) == "Bind_" + side + "LowerArm", side + " 소매 연결")
mesh = read(rear)
flow = read(h / "Mukhwa_Drape.asset")
check("m_VertexCount: 17524\n" in flow, "출전 헤어 정점")
check(re.findall(r"^ +indexCount: (\d+)", flow, re.M) == ["65751"], "출전 헤어 인덱스")
check(re.findall(r"^  m_IndexBuffer: (.+)$", flow, re.M) ==
      re.findall(r"^  m_IndexBuffer: (.+)$", mesh, re.M), "출전 헤어 삼각형 유지")
check(re.findall(r"^ +indexCount: (\d+)", mesh, re.M) == ["65751"], "뒷머리 인덱스")
check("m_VertexCount: 17524\n" in mesh, "뒷머리 정점")
check(hashlib.sha256(mesh.encode()).hexdigest() ==
      "83427e7f7a2ab86a82489a2185a5b39d40d5abad4eeee86b67d7c457e51419b0", "뒷머리 기준 해시")
# 얼굴과 신체, 대화 표정 구동이 모두 같은 출전 프리팹에 있어야 한다.
roots = [ref(b, "m_GameObject") for b in blocks.values()
         if b.startswith("Transform:") and ref(b, "m_Father") == "0"]
check(len(roots) == 1 and "\n  m_Name: PlayerModel_Mukhwa\n" in blocks.get(roots[0], ""), "묵화 프리팹 이름")
root_components = "\n".join(b for b in blocks.values() if ref(b, "m_GameObject") in roots)
field(root_components, "m_Avatar", guid(Path("Assets/08.Models/Characters/Production/Base/AsterMotion/AsterMotion.fbx")))
field(root_components, "_definition", guid(definition))
check(not re.search(r"^  m_Name: Eye_[LR]$", model, re.M), "얼굴에 포함된 안구와 분리 안구 중복")
for part, mesh_path, material_path in [
        ("face_r02", "Meshes/face_r02.asset", "Materials/Sway_Face.mat"),
        ("Body25", "Refine/Mukhwa_Contour_Body25.asset", "Materials/Mukhwa_AsterSkin.mat"),
        ("Silk11", "Mukhwa_Drape.asset", "Materials/Sway_Hair.mat")]:
    renderers = [i for i, b in blocks.items() if b.startswith("SkinnedMeshRenderer:") and object_name(b) == part]
    check(len(renderers) == 1 and "\n  m_Enabled: 1\n" in blocks[renderers[0]], f"{part} 출전 렌더러")
    if len(renderers) == 1:
        renderer = blocks[renderers[0]]
        check(f"m_Mesh: {{fileID: 4300000, guid: {guid(h / mesh_path)}," in renderer, f"{part} 메시")
        check(f"fileID: 2100000, guid: {guid(h / material_path)}" in renderer, f"{part} 재질")
        if part == "face_r02":
            check(ref(root_components, "eyelids") == ref(root_components, "face") == renderers[0],
                  "표정과 머리 방향의 얼굴 참조")
for group, path, address in [("Player Models", player, "Model"),
                             ("Player Character Definitions", definition, "Definition")]:
    check(f"m_GUID: {guid(path)}\n    m_Address: Player/{address}/Mukhwa\n"
          in read(groups / (group + ".asset")), group)
check(read(party / "PlayerCharacterCatalog.asset").count(
    "characterType: 14\n    definitionAddress: Player/Definition/Mukhwa\n") == 1, "카탈로그")
d = read(definition)
check("modelAddress: Player/Model/Mukhwa\n" in d, "모델 주소")
tree = party / "SkillTree/CharacterSkillTree_Mukhwa.asset"
for path in [definition, party / "Growth/PartyMemberGrowth_Mukhwa.asset", tree]:
    guid(path)
    check("characterType: 14\n" in read(path), path)
nodes = re.findall(r"- nodeId: (.+)", read(tree), re.M)
check(nodes and len(set(nodes)) == len(nodes) and all(n.startswith("BlackPlum.") for n in nodes),
      "전용 노드 ID")
head = guid(icons / "Player_Mukhwa_SmallIcon.png")
field(d, "ultimateFaceSprite", guid(Path("Assets/04.Images/SkillCutIn/CutIn_Mukhwa.png")))
rows = re.findall(r"^  - type: 14\n(.*?)(?=^  - type: |\Z)", read(party / "PartyMemberData.asset"), re.M | re.S)
check(len(rows) == 1, "파티 14")
row = "".join(rows)
check('name: 묵화' in row and 'epithet: 검은 매화' in row, "묵화 이름과 이명")
field(row, "headSprite", head)
field(row, "fullBodySprite", guid(icons / "Player_Mukhwa_Full.png"))
if args.replay and not errors:
    with tempfile.TemporaryDirectory() as tmp:
        dst = Path(tmp) / shared
        dst.parent.mkdir(parents=True)
        (Path(tmp) / rear).parent.mkdir(parents=True)
        dst.write_bytes(shared.read_bytes())
        subprocess.run([sys.executable, str((tools / "rear_tips.py").resolve())], cwd=tmp, check=True)
        check(read(Path(tmp) / rear) == mesh, "뒷머리 재생성 결과")
if errors:
    sys.exit("기준과 다름\n" + "\n".join(errors))
print("묵화 정적 검사 통과" + (" / 뒷머리 재생성 일치" if args.replay else ""))
