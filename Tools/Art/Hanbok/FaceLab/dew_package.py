"""Dew 검수 자료와 도구를 한 묶음으로 담아 원본과 압축 항목을 대조한다."""
from pathlib import Path
import json,hashlib,zipfile
root=Path('ArtSource/Hanbok')
out=root/'FaceLab/Dew'
lab=Path(__file__).resolve().parent
zip_path=root/'Maehwa_FaceLab_Dew.zip'
for name in ['Revision','UnityRevision','Portraits','Feelings','Overview','Profile','Engine']:
    assert (out/(name+'.png')).stat().st_mtime>=(out/'Maehwa.blend').stat().st_mtime,name
assert all((out/file).is_file() for file in ('Maehwa.blend','Maehwa.fbx','Compare.html','Orbit.mp4','Expression.mp4','audit.json','compatibility.json','roundtrip.json','metrics.json','contact.json','Dew_Unity_Keys.txt','Pearl_Unity.txt','Dew_Unity.txt','Overview.png','Profile.png','Engine.png'))
for name in ('Orbit','Expression'):
    data=json.loads((out/(name+'.json')).read_text())
    assert hashlib.sha256((out/(name+'Start.png')).read_bytes()).hexdigest()==data['frame0_sha256']
    assert hashlib.sha256((out/(name+'.mp4')).read_bytes()).hexdigest()==data['mp4_sha256']
    assert data['frames']==(210 if name=='Orbit' else 240) and data['fps']==30
    assert data['max_dark']<.10 and data['max_change']<13 and data['max_codec_error']<5
    assert (out/(name+'.mp4')).stat().st_mtime>=(out/'Maehwa.blend').stat().st_mtime
for name in ('Dew_Unity.txt','Dew_Unity_Keys.txt','Dew_Lighting.txt','Pearl_Unity.txt'):
    log=(out/name).read_text(encoding='utf-8-sig')
    assert 'isHuman=True isValid=True skins=4' in log and log.count(' bones=63 ')==4
    if name.startswith('Dew'):
        assert 'SHA256='+hashlib.sha256((out/'Maehwa.fbx').read_bytes()).hexdigest() in log
        for mat in ('Dew_Hair','Silk_Garment','Silk_Portrait'):
            shader='lilToon' if mat=='Silk_Garment' else 'Hidden/lilToonOutline'
            assert '/MaehwaDew/'+mat+'.mat '+shader+' ' in log,(name,mat)
        if name=='Dew_Unity.txt':
            assert 'normals=Import blendShapeNormals=None' in log
            assert all(k+' vertexColor=True' in log for k in ('MH_Hair','MH_Head'))
            assert all(p+' mask=1 supported=True queue=2501 zwrite=1' in log for p in ('Dew_Hair pen=0.043','Silk_Portrait pen=0.068'))
    if name.endswith('_Keys.txt'):assert log.count('max local delta=')==16
fbx=json.loads((out/'roundtrip.json').read_text())
for k in ('MH_Hair','MH_Head'):assert fbx[k]['stroke_alpha_max_error']<=1/255+1e-6
audit=json.loads((out/'audit.json').read_text())
assert not any(audit['skin_intersections'].values()) and not any(audit['head_part_self_intersections'].values())
assert not audit['hair_part_self_intersections'] and not audit['skin_boundary_errors']
assert not audit['hair_inside_out'] and audit['nape_head_intersections']==0
timeline=json.loads((out/'timeline.json').read_text())
assert timeline['frames']==240 and len(audit['skin_intersections'])==104
for field in ['skin_self','component_self','hair_wear','hair_body_excluding_scalp']:
    assert not timeline[field],(field,timeline[field])
assert timeline['blend_sha256']==hashlib.sha256((out/'Maehwa.blend').read_bytes()).hexdigest()
assert timeline['motion_sha256']==hashlib.sha256((lab/'dew_motion.py').read_bytes()).hexdigest()
contact=json.loads((out/'contact.json').read_text())
assert len(contact['poses'])==39 and not any(contact['eyes']['far_glint_vertices_75'])
for state in contact['poses'].values():
    assert state['Wear']['total']==0 and state['Body']['total']==state['Body']['scalp']
for p in (out/'Unity').rglob('*'):
    if p.is_file():
        local=Path('Assets/08.Models/Characters/Production/Player/Maehwa')/p.relative_to(out/'Unity')
        assert local.read_bytes()==p.read_bytes(),local
items={'References/Maehwa_FaceGuide.png':root/'References/Maehwa_FaceGuide.png'}
for p in out.rglob('*'):
    if not p.is_file() or p.name.startswith('trial') or p.suffix not in ('.blend','.fbx','.html','.png','.webp','.json','.mp4','.txt','.mat','.meta'):continue
    items['Dew/'+p.relative_to(out).as_posix()]=p
for p in lab.iterdir():
    if p.is_file() and p.name.startswith(('dew.','dew_','Dew.')) and p.suffix in ('.cpp','.py','.cmd','.html','.txt','.md'):
        items['Tools/Art/Hanbok/FaceLab/'+p.name]=p
items['README.md']=lab/'Dew.md'
for p in (out/'Unity/MaehwaDew').iterdir():
    if p.suffix in ('.png','.fbx'):assert p.read_bytes()==(out/p.name).read_bytes()
def digest(data):return hashlib.sha256(data).hexdigest()
hashes={key:digest(p.read_bytes()) for key,p in sorted(items.items())}
# 읽기 검사가 끝난 결과만 기존 배포 파일과 교체한다.
pending=zip_path.with_suffix('.zip.tmp')
with zipfile.ZipFile(pending,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=3) as z:
    for key,p in items.items():
        z.write(p,key,compress_type=zipfile.ZIP_STORED if p.suffix in ('.mp4','.webp','.png','.blend') else zipfile.ZIP_DEFLATED)
    z.writestr('SHA256.txt',''.join(f'{v}  {k}\n' for k,v in hashes.items()))
with zipfile.ZipFile(pending) as z:
    assert len(z.namelist())==len(hashes)+1
    for k,v in hashes.items():assert v==digest(z.read(k)),k
pending.replace(zip_path)
print('파일',len(hashes),'바이트',zip_path.stat().st_size)
