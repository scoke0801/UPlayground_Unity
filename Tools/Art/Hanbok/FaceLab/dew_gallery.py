"""로컬 비교 페이지를 만들고 이미지 경로를 검사한다."""
from pathlib import Path
import json
from PIL import Image
out=Path('ArtSource/Hanbok/FaceLab/Dew')
poses=[["Smile0","미소"],["Blink0","눈 감기"],["Half0","반쯤 감기"],["Joy20","눈웃음"],["Sad0","슬픔"],["Angry0","분노"],["Surprise0","놀람"],["A0","아"],["I0","이"],["U0","우"],["E0","에"],["O0","오"],["A75","아 · 75°"],["O45","오 · 45°"],["Speech35","말하기"],["Blink75","눈 감기 · 75°"],["Blink45","눈 감기 · 45°"],["Smile60","미소 · 60°"],["Look35","시선 +9°"],["LookBack-35","시선 −9°"],["LookUp0","위 보기"],["LookDown0","아래 보기"],["BrowUp0","눈썹 올림"],["BrowDown0","눈썹 내림"],["Open0","입 벌리기"],["Blink_Left0","왼눈 감기"],["Blink_Right0","오른눈 감기"]]
unity_poses=[["Smile","미소"],["Half","반쯤 감기"],["Blink","눈 감기"],["Joy","눈웃음"],["Wink","윙크"],["Sad","슬픔"],["Angry","분노"],["Surprise","놀람"],["A","아"],["O","오 · 45°"],["VowelSide","아 · 75°"],["Speech","말하기"]] if (out/'Dew_Unity_Keys.txt').exists() else []
lighting=[["Sun","주광"],["Side","측광"],["Rim","역광"],["Dusk","푸른 조명"],["Turn","위에서 75°"],["Field","등 뒤 전신"]] if (out/'Dew_Lighting.txt').exists() else []
profiles={}
for name in ['Nenmir','Bokusei','Hichi','Pearl','Dew']:
    data=json.loads((out/(name+'.json')).read_text())
    profiles[name]=[round(row[0]*.194,3) if row[0] is not None else None for row in data['depth'][:660]]
versions=[v for v in ('Pearl','Dew') if (out/(v+'_Unity.txt')).exists()]
thumbs=out/'Preview'
thumbs.mkdir(exist_ok=True)
for src in out.glob('*.png'):
    if src.name.startswith('Silk_') or src.name in ('Dew_Hair.png','HairMip.png','Overview.png','Profile.png','Engine.png'):continue
    path=thumbs/(src.stem+'.webp')
    if path.exists() and path.stat().st_mtime>=src.stat().st_mtime:continue
    with Image.open(src) as im:
        im.thumbnail((720,720),Image.Resampling.LANCZOS)
        im.convert('RGB').save(path,quality=94,method=3)
html=Path(__file__).with_name('Dew.html').read_text(encoding='utf8')
html=html.replace('__POSES__',json.dumps(poses,ensure_ascii=False)).replace('__UNITY__',json.dumps(versions)).replace('__METRICS__',(out/'metrics.json').read_text())
html=html.replace('__PROFILES__',json.dumps(profiles)).replace('__EXPRESSION__',json.dumps(unity_poses,ensure_ascii=False))
html=html.replace('__LIGHTING__',json.dumps(lighting,ensure_ascii=False))
html=html.replace('__HAIR__','true' if (out/'HairMip.png').exists() else 'false')
(out/'Compare.html').write_text(html,encoding='utf8')
def check(name,n):
    p=out/(name+'.png')
    with p.open('rb') as f:
        b=f.read(24)
        assert b[12:16]==b'IHDR' and int.from_bytes(b[16:20],'big')==int.from_bytes(b[20:24],'big')==n,p
        f.seek(-8,2)
        assert f.read(4)==b'IEND',p
for name in ['Nenmir','Bokusei','Hichi','Pearl','Dew']:
    for mode in ['Clay','Face','Hair']:
        for a in [0,-30,30,-45,45,-60,60,-75,75,-90,90,'up','down']:
            check(f'{name}_{mode}{a}',1440)
for v in versions:
    for a in [0,45,75,90,-45,180,360]:check(f'{v}_Unity{a}',1200)
for k,_ in poses:check('Dew_'+k,1200)
for k in ['Portrait','Neck','Back','Full','Side','Braid','Right']:check(k,1920)
for k,_ in unity_poses:check('Dew_Unity_'+k,1200)
# Unity가 동일 에디터 프레임의 첫 스킨을 재사용했는지 화상 자체를 대조한다.
if unity_poses:
    import hashlib
    rows=[hashlib.sha256(Image.open(out/('Dew_Unity_'+k+'.png')).tobytes()).hexdigest() for k,_ in unity_poses]
    assert len(set(rows))==len(rows)
for k,_ in lighting:check('Dew_Light_'+k,1200)
print('검사한 사진',229+len(versions)*7+len(unity_poses)+len(lighting))
