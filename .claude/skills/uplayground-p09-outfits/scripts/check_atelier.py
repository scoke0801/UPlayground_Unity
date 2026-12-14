"""저장소 루트에서 P09Atelier의 Unity 직렬화 결과와 물리 검사를 대조한다."""
from pathlib import Path
import json
import re
import hashlib

source = Path("ArtSource/P09Atelier")
art = Path("Assets/08.Models/Equipment/P09Atelier")
models = Path("Assets/03.Prefabs/Characters/ExternalModels/P09Atelier")
data = Path("Assets/10.Datas/Actor/P09Atelier")
cloth = Path("Assets/ExternalAssets/Etc/MagicaCloth2/Scripts/Core/Cloth/MagicaCloth.cs")


def read(path):
    return path.read_text(encoding="utf-8-sig")


def guid(path):
    return re.search(r"^guid: (\w+)", read(Path(str(path) + ".meta")), re.M)[1]


def require(value, label):
    if not value:
        raise ValueError(label)


def check():
    for name in ["Atelier.fbx", "Headwear.fbx"]:
        require(hashlib.sha256((art / name).read_bytes()).digest() ==
                hashlib.sha256((source / name).read_bytes()).digest(), name)
    outfits = json.loads(read(source / "roundtrip.json"))["meshes"]
    hats = json.loads(read(source / "Headwear.json"))
    require(len(outfits) == 12 and len(hats) == 2, "착장 수")
    master = read(models / "P09_Atelier.prefab")
    checks = read(source / "physics_check.log")
    signatures = {}
    for name, info in {**outfits, **hats}.items():
        mesh = read(art / (name + ".asset"))
        require(int(re.search(r"indexCount: (\d+)", mesh)[1]) == info["tris"] * 3, name)
        if name in hats:
            continue
        path = models / (name + ".prefab")
        variant = read(path)
        preset = read(data / ("P09_BuildPreset_" + name + ".asset"))
        require("m_IsReadable: 1" in mesh, name + " 메시 읽기")
        require("UseMagicaCloth: 1" in preset and
                re.search("ExternalModelPrefab: .*" + guid(path), preset), name + " 프리셋")
        require(variant.count("guid: " + guid(cloth)) == 1, name + " 컴포넌트 수")
        require(re.search(r"sourceRenderers:\s+- \{fileID: -?[1-9]\d*\}", variant), name + " 렌더러")
        ren = re.search(r"sourceRenderers:\s+- \{fileID: (-?\d+)", variant)[1]
        base = re.search(r"--- !u!137 &" + ren + r" stripped\s+SkinnedMeshRenderer:\s+m_CorrespondingSourceObject: \{fileID: (-?\d+)", variant)[1]
        block = master.split("--- !u!137 &" + base + "\n", 1)[1].split("\n--- !u!", 1)[0]
        require("guid: " + guid(art / (name + ".asset")) in block, name + " 대상 메시")
        signature = " ".join(hashlib.sha256(p.read_bytes()).hexdigest()
                             for p in (path, art / (name + ".asset")))
        signatures[name] = signature
    print("메시 14개, 프리셋과 물리 컴포넌트 12개 연결 확인")
    require("FAIL" not in checks and len(checks.splitlines()) == len(outfits), "검사 건수")
    for name, signature in signatures.items():
        require(any(line.startswith(name+" ") and " loose=0 " in line and line.endswith(signature)
                    for line in checks.splitlines()), name+" 검사 이후 변경됨")
        require(re.search(r"^" + name + r" OK move=[1-9]\d* fixed=[1-9]\d*", checks, re.M), name + " 가동부")
    print("FBX 2개, 메시 14개, 프리셋 12개, MagicaCloth 12개 정적 대조 통과")


if __name__ == "__main__":
    check()

