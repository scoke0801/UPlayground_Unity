"""묵화의 상체 물리 메시를 재생성한 뒤 실행한다. 기본은 검사, --apply는 목 마스크와 모발 접합 설정을 반영한다."""
import argparse
from pathlib import Path
import re
import struct

ROOT = Path(__file__).resolve().parents[2]
MODEL = ROOT / "Assets/08.Models/Characters/Runtime/Player/Mukhwa"
SOURCE = MODEL / "Meshes/Mukhwa_AsterBody_Restored.asset"
BODY = MODEL / "ChestMotion_Body25.asset"
HAIR = MODEL / "Materials/Sway_Hair.mat"
SKIN = ROOT / "Assets/10.Datas/Player/Skin/Skin_Mukhwa.mat"


def vertex_data(raw):
    # 이 몸체의 위치·법선·탄젠트는 스트림 0, 색·UV0·UV3은 스트림 1이다.
    start = raw.index(b"m_VertexData:")
    end = raw.index(b"_typelessdata: ", start) + len(b"_typelessdata: ")
    header = raw[start:end]
    channels = re.findall(rb"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", header)
    if (b"m_VertexCount: 47261\n" not in header.replace(b"\r\n", b"\n")
            or channels[7] != (b"1", b"24", b"0", b"2")
            or b"m_DataSize: 4915152" not in header):
        raise ValueError("묵화 몸체의 정점 배치를 다시 확인하세요.")
    return end, bytearray.fromhex(raw[end:raw.index(b"\n", end)].decode("ascii"))


def smooth(t):
    t = max(0, min(1, t))
    return t*t*(3-2*t)


def bake(raw):
    start, data = vertex_data(raw)
    _, source = vertex_data(SOURCE.read_bytes())
    count = 47261
    stream = (count*40 + 15) & ~15
    if data[:stream] != source[:stream]:
        raise ValueError("상체 물리 사본과 원본의 정점이 다릅니다.")
    changed = 0
    for i in range(count):
        x, _, z = struct.unpack_from("<3f", source, i*40)
        x = abs(x)
        if z <= 1.28 or x >= .070:
            continue
        # 목 위쪽 둘레는 같은 농도로 잇고, 옆으로 갈수록 그늘의 길이를 줄인다.
        weight = smooth((z-1.28)/.050)*smooth((.070-x)/.034)
        depth = (1.3854-z)*(1+16*x)
        shade = .05+.95*smooth(1-depth/.037)
        offset = stream+i*32+24
        r, g = struct.unpack_from("<2f", source, offset)
        zone = struct.pack("<2f", r+(1-r)*weight, g+(shade-g)*weight)
        old = data[offset:offset+8]
        if old != source[offset:offset+8] and old != zone:
            raise ValueError(f"기존 목 마스크에 별도 수정이 있습니다. 정점 {i}")
        if zone != old:
            data[offset:offset+8] = zone
            changed += 1
    print(f"갱신할 목 마스크 정점 {changed}개")
    if changed:
        raw[start:start+len(data)*2] = data.hex().encode("ascii")
    return changed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    # 피부와 긴 모발은 셰이더가 서로 달라 같은 접합 설정을 각각 저장한다.
    join = re.search(rb"    - _HairJoin: [^\r\n]+", SKIN.read_bytes())[0]
    hair = HAIR.read_bytes()
    out = hair
    if join not in hair:
        if b"_HairJoin:" in hair or hair.count(b"    - _HairShade:") != 1:
            raise ValueError("모발 접합 설정을 확인하세요.")
        eol = b"\r\n" if b"\r\n" in hair else b"\n"
        out = hair.replace(b"    - _HairShade:", join+eol+b"    - _HairShade:")
    raw = bytearray(BODY.read_bytes())
    changed = bake(raw)
    if not args.apply and (changed or out != hair):
        raise SystemExit("목 또는 모발 접합 설정이 저장본과 다릅니다.")
    if changed:
        BODY.write_bytes(raw)
    if out != hair:
        HAIR.write_bytes(out)
    print("묵화 목 마스크와 모발 접합 설정 일치")


if __name__ == "__main__":
    main()
