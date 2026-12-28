"""Unity 6 텍스트 재질을 같은 GUID의 피부 Material Variant로 이관한다."""
from pathlib import Path
import argparse
import json
import re
import shutil

ROOT = Path(__file__).resolve().parents[2]
SHADER = ROOT / "Assets/06.Shaders/PlayerSkin.shader"
BACKUP = ROOT / "output/PlayerSkin/Originals"


def guid(path):
    return re.search(r"^guid: (\w+)", Path(str(path)+".meta").read_text(), re.M)[1]


def fields(raw):
    return dict(re.findall(r"^    - (_\w+): ([^\n]+)", raw, re.M))


def migrate(path, profile, rgb, layout, face):
    raw = path.read_text(encoding="utf-8-sig")
    if f"m_Parent: {{fileID: 2100000, guid: {guid(profile)}" in raw:
        return None
    if "  m_Parent: {fileID: 0}" not in raw or raw.count("--- !u!21") != 1:
        raise ValueError(f"독립 재질이 아님 {path}")
    data = fields(raw)
    textures = dict(re.findall(r"^    - (_\w+):\n(        m_Texture: .*\n        m_Scale: .*\n        m_Offset: .*)", raw, re.M))
    textures = {k: v for k, v in textures.items() if "guid:" in v}
    props = {"_SourceTone": "{r: %.6f, g: %.6f, b: %.6f, a: 1}" % tuple(v/255 for v in rgb),
             "_Layout": layout, "_Face": face, "_Cull": data["_Cull"]}
    maps = {}

    def copy(keys):
        for key in keys.split():
            if key in data:
                props[key] = data[key]
            if key in textures:
                maps[key] = textures[key]

    base = textures.get("_MainTex") or textures.get("_BaseMap")
    if base:
        maps["_BaseMap"] = base
    if layout in (1, 2):
        copy("_Part _FaceFrame _Cheek _Nose _Chin _ProfileEye _Lip _LineColor _LineWidth _Fringe _Jaw _Lips _LipColor _Gloss")
    if layout == 3:
        copy("_FaceSDF _Lining _Fabric")
        window = [float(v)*1000 for v in re.findall(r": ([-.\d]+)", data["_Window"])]
        props["_FaceWindow"] = "{r: %g, g: %g, b: %g, a: %g}" % tuple(window)
    if layout == 4:
        copy("_FaceSDF _FaceWindow _FringeOcclusion _InkLighting _IrisAmber _IrisFrame _IrisGlint _LipFrame _LipInk _JawBand")
        props["_Features"] = "{r: 45, g: -21, b: -25, a: -51}"
        if "_JawBand" not in props:
            props["_JawBand"] = "{r: 1376, g: 0.82, b: 2, a: 4}"
    if data.get("_UseMain2ndTex") == "1" and "_Main2ndTex" in textures:
        maps["_DetailMap"] = textures["_Main2ndTex"]
        props["_DetailUV"] = {"0": 1, "1": 2, "3": 3}[data["_Main2ndTex_UVMode"]]
        if "4929ae2afa97ae546a26bc729f56bcc4" in textures["_Main2ndTex"]:
            props["_JawMap"] = 1
        props["_Multiply"] = int(data["_Main2ndTexBlendMode"] == "3")
        props["_DetailColor"] = data["_Color2nd"]
    if "_ShadowStrengthMask" in textures:
        maps["_OcclusionMap"] = textures["_ShadowStrengthMask"]
        props["_UseOcclusion"] = 1
    if data.get("_UseInk") == "1":
        copy("_InkMask _InkWidth _InkTint")
    if "efa77a80ca0344749b4f19fdd5891cbe" in raw:
        props["_InkWidth"] = 1.2
        props["_InkTint"] = data["_OutlineColor"]
    if (layout == 3 and face) or layout == 4:
        if "_FaceSDF" not in maps:
            raise ValueError(f"거리장 누락 {path}")
    # 부모와 같은 헤더를 쓰고 부위별 입력만 재정의한다.
    header = profile.read_text(encoding="utf-8").split("    m_TexEnvs:")[0]
    header = re.sub("  m_Name: .*", re.search("  m_Name: .*", raw)[0], header)
    header = header.replace("m_Parent: {fileID: 0}", "m_Parent: {fileID: 2100000, guid: "+guid(profile)+", type: 2}")
    out = [header.rstrip(), "    m_TexEnvs:" + ("" if maps else " []")]
    out.extend(f"    - {k}:\n{v}" for k, v in maps.items())
    out.append("    m_Ints: []")
    for kind in ("Floats", "Colors"):
        out.append(f"    m_{kind}:")
        out.extend(f"    - {k}: {v}" for k, v in props.items() if str(v).startswith("{") == (kind == "Colors"))
    return "\n".join(out)+"\n  m_BuildTextureStacks: []\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("profiles", nargs="*")
    parser.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    plans = []
    slots = json.loads(Path(__file__).with_name("slots.json").read_text(encoding="utf-8"))
    if set(args.profiles) - {p["profile"] for p in slots}:
        parser.error("알 수 없는 프로필")
    for group in slots:
        name = group["profile"]
        if args.profiles and name not in args.profiles:
            continue
        profile = ROOT / f"Assets/10.Datas/Player/Skin/Skin_{name}.mat"
        if guid(SHADER) not in profile.read_text(encoding="utf-8"):
            raise ValueError(profile)
        for expected, path, r, g, b, layout, face in group["slots"]:
            source = ROOT / path
            if guid(source) != expected:
                raise ValueError(f"GUID 불일치 {path}")
            content = migrate(source, profile, (r,g,b), layout, face)
            if content:
                backup = BACKUP / (expected+".mat")
                if backup.exists() and backup.read_bytes() != source.read_bytes():
                    raise ValueError(f"원본 변경 {path}")
                plans.append((source, backup, content))
    print("변환 대상", len(plans))
    if not args.apply:
        return
    BACKUP.mkdir(parents=True, exist_ok=True)
    for source, backup, _ in plans:
        if not backup.exists():
            shutil.copyfile(source, backup)
    written = []
    try:
        for source, backup, content in plans:
            written.append((source, backup))
            source.write_text(content, encoding="utf-8", newline="\n")
    except Exception:
        for source, backup in written:
            shutil.copyfile(backup, source)
        raise


if __name__ == "__main__":
    main()
