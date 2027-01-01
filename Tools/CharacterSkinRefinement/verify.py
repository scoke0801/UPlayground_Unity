"""uv run --with pillow --with imageio-ffmpeg python Tools/CharacterSkinRefinement/verify.py
프레임을 정리하기 전에 비교 쌍과 영상의 실제 디코딩 및 수량을 대조한다."""
import json
import re
from pathlib import Path
from urllib.parse import unquote

from imageio_ffmpeg import count_frames_and_secs
from PIL import Image
from gallery import catalogue, OUT

cfg = json.loads(Path(__file__).with_name("shots.json").read_text(encoding="utf-8"))
data = catalogue()
assert (OUT/"before/measure.txt").read_bytes() == (OUT/"after/measure.txt").read_bytes()
for person, meta in data["people"].items():
    assert meta['ref'] and (OUT/unquote(meta['ref'])).is_file()
    for folder in ["before", "after", "debug"]:
        keys = cfg["debug" if folder=="debug" else "photos"]
        for name in keys:
            path = OUT/folder/(name.replace("ID_", person+"_")+".jpg")
            with Image.open(path) as im:
                assert im.size == ((960,1440) if folder=="debug" else (2560,3840)), (path, im.size)
                im.load()
    print(person, "사진과 원화 확인", flush=True)
expected = {key.rsplit('_', 2)[0] + '.mp4': n for rows in cfg["films"].values() for key,n in rows.items()}
for kind in ['live','hurt2']:
    expected[kind+'.mp4'] = len((OUT/kind/'frames.txt').read_text(encoding="utf-8").splitlines())
assert sorted(expected)==sorted(p.name for p in (OUT/'videos').glob('*.mp4'))
for file,n in expected.items():
    frames, duration = count_frames_and_secs(str(OUT/'videos'/file))
    assert frames==n and abs(duration-n/30)<.05, (file,frames,duration)
print("영상 수와 총 프레임",len(expected),sum(expected.values()))
slots = json.loads(Path('Tools/PlayerSkin/slots.json').read_text(encoding='utf-8'))
paths = {Path(s[1]).stem: Path(s[1]) for group in slots for s in group["slots"]}
def check_ref(source,target):
    guid = re.search(r"guid: (\w+)", Path(str(source)+".meta").read_text(encoding="utf-8"))[1]
    assert target.read_text(encoding="utf-8").count(guid)==1, source
for group in slots:
    for s in group["slots"]:
        check_ref(Path("Assets/10.Datas/Player/Skin")/("Skin_"+group["profile"]+".mat"),Path(s[1]))
for mask in Path("Assets/10.Datas/Player/Skin").glob('Zone_*.png'):
    mat = paths[mask.stem[5:]]
    check_ref(mask,mat)
    assert "_UseZones: 1" in mat.read_text(encoding="utf-8")
    meta = Path(str(mask)+'.meta').read_text(encoding="utf-8")
    assert 'sRGBTexture: 0' in meta and 'enableMipMap: 1' in meta
base = Path('Assets/08.Models/Characters/Runtime/Player')
models = Path('Assets/03.Prefabs/Actor/Player/Models')
for mesh in ('Proportion/Bom_11_StarMage_Adult_Worn.asset', 'Refine/Bom_Contour_SkinTorso.asset'):
    check_ref(base/'Bom'/mesh, models/'PlayerModel_Bom.prefab')
check_ref(base/'Mukhwa/Meshes/NeckMesh25_Joined.asset', models/'PlayerModel_Mukhwa.prefab')
print("부모 재질과 하위 재질, 마스크, 메시 참조 확인",len(paths))
