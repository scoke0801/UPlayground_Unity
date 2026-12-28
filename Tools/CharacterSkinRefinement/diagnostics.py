"""진단 촬영 직전에 on, 정상 촬영과 성능 측정 전에 off. 공용 셰이더만 다시 임포트한다."""
import sys
from pathlib import Path
path=Path("Assets/06.Shaders/PlayerSkinLighting.hlsl")
block=Path(__file__).with_name("Diagnostics.txt").read_text().rstrip()+"\n"
declare="float _SkinReview;\n"
src=path.read_text()
if sys.argv[1]=='on':
    assert declare not in src and src.count('    return half4(MixFog')==1
    src=declare+src.replace('    return half4(MixFog',block+'    return half4(MixFog')
else:
    assert sys.argv[1]=='off' and src.startswith(declare) and src.count(block)==1
    src=src[len(declare):].replace(block,"")
path.write_bytes(src.encode())
