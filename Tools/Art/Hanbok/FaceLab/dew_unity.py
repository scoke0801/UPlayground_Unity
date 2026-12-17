"""Pearl의 매핑을 유지하고 Dew 전용 GUID로 Unity 임포트 묶음을 만든다."""
from pathlib import Path
import sys,uuid,shutil,re,hashlib
out=Path('ArtSource/Hanbok/FaceLab/Dew')
models=Path('Assets/08.Models/Characters')
src=models/'MaehwaPearl'
stage=out/'Unity'/'MaehwaDew'
stage.mkdir(parents=True,exist_ok=True)
dest=models/stage.name
def guid(file):
    return re.search(r'^guid: (\w+)',file.read_text(encoding='utf8'),re.M)[1]
def unique(k):
    return uuid.uuid5(uuid.NAMESPACE_URL,'UPlayground/MaehwaDew/'+k).hex
def write(path,s):
    path.write_text(s,encoding='utf8',newline='\n')
if '--apply' not in sys.argv:
    ids={guid(p):unique(p.name) for p in src.glob('*.meta')}
    assert len(ids)==5
    for p in src.iterdir():
        dst=stage/p.name
        if p.suffix in ('.fbx','.png'):
            shutil.copyfile(out/p.name,dst)
            continue
        s=p.read_text(encoding='utf8')
        for old,new in ids.items():s=s.replace(old,new)
        if p.name=='Silk_Portrait.png.meta':
            for a,b in [('aniso: 1','aniso: 8'),('filterMode: 1','filterMode: 2'),('textureCompression: 1','textureCompression: 0'),('wrapU: 0','wrapU: 1'),('wrapV: 0','wrapV: 1')]:s=s.replace(a,b)
        if p.name=='Silk_Portrait.mat':
            s=s.replace('_ShadowStrength: 0.1\n','_ShadowStrength: 0.14\n')
        write(dst,s)
    write(stage.with_suffix('.meta'),src.with_suffix('.meta').read_text().replace(guid(src.with_suffix('.meta')),unique('folder')))
    # 두 번째 헤어 슬롯은 다른 메시에 영향을 주지 않는 색상만 참조한다.
    shutil.copyfile(out/'Dew_Hair.png',stage/'Dew_Hair.png')
    portrait=guid(stage/'Silk_Portrait.png.meta')
    for ext in ['.mat.meta','.png.meta']:
        path=stage/('Silk_Portrait'+ext)
        s=path.read_text().replace(guid(path),unique('Dew_Hair'+ext))
        if ext=='.png.meta':s=s.replace('maxTextureSize: 2048','maxTextureSize: 1024')
        write(stage/('Dew_Hair'+ext),s)
    hair_mat=guid(stage/'Dew_Hair.mat.meta')
    hair_tex=guid(stage/'Dew_Hair.png.meta')
    s=(stage/'Silk_Portrait.mat').read_text().replace('Silk_Portrait','Dew_Hair').replace(portrait,hair_tex)
    write(stage/'Dew_Hair.mat',s)
    path=stage/'Maehwa.fbx.meta'
    s=path.read_text()
    a=s.index('  - first:')
    b=s.index('  - first:',a+1)
    c=s.index('  materials:',b)
    slot=s[b:c].replace('Silk_Portrait','Dew_Hair').replace(guid(stage/'Silk_Portrait.mat.meta'),hair_mat)
    assert hair_mat in slot and 'Dew_Hair' in slot
    write(path,s[:c]+slot+s[c:])
    assert len(set(guid(p) for p in stage.glob('*.meta')))==7
    assert all(guid(p) not in ids for p in stage.glob('*.meta'))
else:
    # 실행 중인 테스트와 에셋 갱신이 없는 시점에만 복사한다.
    targets=[stage.with_suffix('.meta')]+sorted(stage.glob('*'),key=lambda p:(p.suffix!='.meta',p.suffix=='.fbx'))
    for p in targets:
        target=models/p.relative_to(stage.parent)
        if target.exists() and target.read_bytes()!=p.read_bytes():raise RuntimeError('기존 파일 보존: '+str(target))
    for p in targets:
        target=models/p.relative_to(stage.parent)
        target.parent.mkdir(exist_ok=True)
        if not target.exists():shutil.copyfile(p,target)
        assert hashlib.sha256(target.read_bytes()).digest()==hashlib.sha256(p.read_bytes()).digest()
    print('Unity',len(targets))
