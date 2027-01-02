"""Unity 얼굴 기본 색상 텍스처의 밉맵 설정을 읽기 전용으로 검사한다."""

import argparse
import re
from pathlib import Path


ROOT = Path("Assets/08.Models/Characters")
FACE_MAPS = (
    "Production/Base/AsterBase/AsterColor.png",
    "Runtime/Player/Mukhwa/Textures/Natural.png",
    "Production/Base/AsterMotion/Ivory.png",
    "Production/Base/AsterMotion/Umber.png",
    "Production/Base/AsterMotion/Porcelain.png",
    "Production/Base/AsterMotion/AthleticNatural.png",
    "Production/Base/AsterMotion/AthleticIvory.png",
    "Production/Base/AsterMotion/AthleticUmber.png",
    "Production/Base/AsterMotion/AthleticPorcelain.png",
    "Runtime/Player/Cheongun/HD/face.png",
    "Runtime/Player/Geumhwi/Textures/Face.png",
    "Runtime/Player/Yawol/Textures/YW_Face.png",
    "Runtime/Player/YeonHoa/Textures/Face.png",
    "Runtime/Player/Woryeong/Face.png",
    "Runtime/Player/Danhong/RL_head0.png",
    "Runtime/Player/Yeohwa/Base/MO_16_0.png",
    "Runtime/Player/Bom/Textures/9037a37e2e1a.jpg",
    "Runtime/Player/Eunseol/T1.png",
    "Runtime/Player/Mukhwa/Textures/BlackPlumHead25.png",
    "Runtime/Player/Mukhwa/Refine/Portrait_Sway_Face_21_0.png",
    "Runtime/Player/Geumhwi/Refine/Portrait_GH_Face_5_0.png",
    "Runtime/Player/Danhong/Refine/Portrait_RL_head0_5_0.png",
    "Runtime/Player/Bom/Refine/Portrait_Bom_Skin4K_4_0.png",
    "Runtime/Player/Seolhwa/Refine/Portrait_Snow_face_6_1.png",
)


def check(image):
    if not image.is_file():
        return "이미지 누락"
    meta = Path(str(image) + ".meta")
    if not meta.is_file():
        return "메타 파일 누락"
    data = meta.read_text(encoding="utf-8-sig")
    values = re.findall(r"(?m)^[ \t]*enableMipMap:[ \t]*(.*)$", data)
    if [v.strip() for v in values] != ["0"]:
        return f"enableMipMap 값이 0이어야 함 (확인값 {values})"
    return None


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("images", nargs="*", type=Path, help="검사할 얼굴 이미지 경로")
    images = parser.parse_args().images or [ROOT / name for name in FACE_MAPS]
    failed = 0
    for image in images:
        error = check(image)
        if error:
            failed += 1
            print(f"실패 {image} — {error}")
    print(f"얼굴 밉맵 검사 {len(images) - failed}/{len(images)} 통과")
    raise SystemExit(1 if failed else 0)
