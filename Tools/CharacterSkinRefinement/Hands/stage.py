"""원본과 동일한 정점 순서인 Unity 메시만 수정한다. 기본 실행은 후보만 생성한다."""
from pathlib import Path
import re
import sys
import tarfile
import numpy as np
from scipy.ndimage import map_coordinates
from PIL import Image
from records import ROOT, load, MODELS
from fit import ramp

runtime=Path('Assets/08.Models/Characters/Runtime/Player')
production=Path('Assets/08.Models/Characters/Production/Player')
zone_mats=['Mukhwa_AsterSkin','Snow_Skin','Danhong_SkinDetail','IB_Skin','Eunseol_Aster']
copies={
    'Mukhwa':'Meshes/Mukhwa_AsterBody_Restored.asset',
    'Danhong':'Danhong_SkinTorso.asset',
    'Bom':'Meshes/Bom_JawWeightsTorso.asset',
    'Eunseol':'Model/Eunseol_Aster_SkinTorso.asset',
}
manifest=ROOT/'paths.txt'
original=ROOT/'original'
candidate=ROOT/'candidate'

def put(path,raw):
    src=original/path
    dst=candidate/path
    if not src.exists():
        src.parent.mkdir(parents=True,exist_ok=True)
        src.write_bytes(path.read_bytes())
    assert path.read_bytes()==src.read_bytes(), path
    dst.parent.mkdir(parents=True,exist_ok=True)
    dst.write_bytes(raw)

def align(x):
    return (x+15)//16*16

def zone(m,head):
    # 기존 목의 홍조와 가림 농도를 유지하고 얼굴 영역 외부에 같은 UV를 쓰는 정점을 제외한다.
    slot=next(s for s in m.slots if s.name in zone_mats)
    tex=np.asarray(Image.open(slot.tex).convert('RGBA'),float)/255
    uv=m.uv
    xy=[(1-uv[:,1])*tex.shape[0]-.5,uv[:,0]*tex.shape[1]-.5]
    a=np.stack([map_coordinates(tex[:,:,j],xy,order=1,mode='nearest') for j in range(2)],axis=1)
    d=m.q[0]-head
    f=ramp((.096-abs(d[:,0]))/.03)*ramp((.163-np.linalg.norm(d,axis=1))/.046)
    a*=f[:,None]
    # UV 절개부의 동일 위치에서 서로 다른 그늘이 생기지 않도록 한다.
    _,g=np.unique(m.pos.round(6),axis=0,return_inverse=True)
    g=g.ravel()
    w=np.stack([np.bincount(g,weights=z)/np.bincount(g) for z in a.T],axis=1)
    assert w[:,1].max()>.35 and np.count_nonzero(w[:,1]>.1)>25
    return w[g].astype('<f4')

def patch_mesh(path,m,weights,mask,offset):
    raw=path.read_bytes()
    attrs=list(re.finditer(rb'stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)',raw))
    ch=[tuple(map(int,i.groups())) for i in attrs]
    n=int(re.search(rb'm_VertexCount: (\d+)',raw)[1])
    assert n==m.n and len(ch)==14 and ch[12:]==[(2,0,0,4),(2,16,10,4)]
    block=re.search(rb'_typelessdata: ([0-9a-f]+)',raw)
    data=bytearray.fromhex(block[1].decode())
    oldsize=len(data)
    stride=max(o+(1 if fmt==2 else 4)*d for stream,o,fmt,d in ch if stream==1)
    start=align(n*40)
    assert oldsize==start+align(stride*n)+32*n
    v=np.frombuffer(data,'<f4',10*n).reshape(n,10)[:,:3]
    assert np.allclose(v,m.pos,atol=1e-6),path
    if offset is not None:
        v+=offset
    if weights is not None:
        target=np.frombuffer(data,'<f4',n*8,oldsize-32*n).reshape(n,8)
        w=weights['w']
        ids=weights['idx']
        pick=(np.abs(m.w-w).max(1)>1.e-6)|((ids!=m.idx)&(w>1.e-6)).any(1)
        assert np.allclose(target[pick,:4],m.w[pick],atol=1.e-5),path
        assert not ((target[pick,4:].view('i')!=m.idx[pick])&(m.w[pick]>1.e-6)).any(),path
        assert ids[pick].max()<raw.count(b'e00: ')
        target[pick,:4]=w[pick]
        target[:,4:].view('<i4')[pick]=ids[pick]
    if mask is not None:
        assert ch[7][3]==0 and ch[4][2:]==(0,2)
        source=np.frombuffer(data,'u1',n*stride,start).reshape(n,stride)
        uv=source[:,ch[4][1]:ch[4][1]+8].view('<f4')
        assert np.allclose(uv,m.uv,atol=1.e-6)
        full=np.column_stack([source,mask.view('u1')])
        payload=full.tobytes()
        data=data[:start]+payload+bytes(align(len(payload))-len(payload))+data[-32*n:]
        values=attrs[7]
        for j,x in [(4,2),(2,stride),(1,1)]:
            raw=raw[:values.start(j)]+str(x).encode()+raw[values.end(j):]
        raw=raw.replace(b'm_DataSize: '+str(oldsize).encode(),b'm_DataSize: '+str(len(data)).encode(),1)
    block=re.search(rb'_typelessdata: ([0-9a-f]+)',raw)
    put(path,raw[:block.start(1)]+data.hex().encode()+raw[block.end(1):])

def material_files():
    mats={p.stem:p for p in [*production.rglob('*.mat'),*runtime.rglob('*.mat')]}
    for name in zone_mats:
        path=mats[name]
        raw=path.read_bytes()
        assert raw.count(b'_UseZones: 1')==1
        put(path,raw.replace(b'_UseZones: 1',b'_UseZones: 2'))
    # 안감 폭은 하체 바깥 0.173m와 팔 안쪽 0.201m 사이에서 자른다.
    path=mats['GH_Astera']
    raw=path.read_bytes()
    assert b'_Hem:' not in raw
    put(path,raw.replace(b'    m_Colors:',b'    m_Colors:\n    - _Hem: {r: 1.158, g: 0.773, b: 0.185, a: 0.011}'))
    # 손톱과 관절 원본의 과도한 붉은 채색만 완화한다.
    path=mats['DanhongSkin1']
    raw=path.read_bytes()
    assert b'_DetailUV:' not in raw
    put(path,raw.replace(b'    m_Floats:',b'    m_Floats:\n    - _DetailUV: 1').replace(
        b'    m_Colors:',b'    m_Colors:\n    - _DetailColor: {r: 0.952941, g: 0.729412, b: 0.662745, a: 0.63}'))
    # 현재 손목 보호대의 셰이더와 이관 전 반장갑의 원래 가죽색을 함께 쓴다.
    raw=mats['RL_glove0'].read_bytes()
    old=Path('ArtSource/RedLancer/Modular/04_review/toon20/base/RL_Palm0.mat.txt').read_bytes()
    color=re.search(rb'- _Color: \{[^}]+\}',old)[0]
    raw=re.sub(rb'- _Color: \{[^}]+\}',color,raw)
    raw,k=re.subn(rb'\{fileID: 2800000, guid: [0-9a-f]{32}, type: 3\}',b'{fileID: 0}',raw)
    assert k==1
    put(mats['RL_Palm0'],raw.replace(b'm_Name: RL_glove0',b'm_Name: RL_Palm0'))

def prefab(actor):
    folder=runtime/actor
    path=next(folder.rglob('PlayerModel_'+actor+'.prefab'))
    raw=path.read_bytes()
    key=(folder/(actor+'_BodyFit.asset.meta')).read_bytes().splitlines()[1].split()[-1]
    ref=b'{fileID: 4300000, guid: '+key+b', type: 2}'
    if actor=='Seolhwa':
        src=b'{fileID: -8541366017045045840, guid: 7d16a3c092d74fa3af61b96abbe2dab9, type: 3}'
        assert raw.count(b'm_Mesh: '+src)==1
        raw=raw.replace(b'm_Mesh: '+src,b'm_Mesh: '+ref)
        # 대검 프리팹의 예전 몸체 오버라이드를 없애 공통 몸체를 상속한다.
        variant=production/'Seolhwa/Greatsword/Seolhwa_Greatsword.prefab'
        data=variant.read_bytes()
        override=(b'    - target: {fileID: 7186116666337378870, guid: 73fb495b19462574fa8482c58c0b253c, type: 3}\n'
                  b'      propertyPath: m_Mesh\n      value: \n      objectReference: '+src+b'\n')
        assert data.count(override)==1
        put(variant,data.replace(override,b''))
    else:
        marker=b'    - target: {fileID: -3187648741791818697, guid: 16ee8022aeb4050418c3320ae1c9a940, type: 3}'
        assert marker in raw and marker+b'\n      propertyPath: m_Mesh' not in raw
        raw=raw.replace(marker,marker+b'\n      propertyPath: m_Mesh\n      value: \n      objectReference: '+ref+b'\n'+marker,1)
    put(path,raw)

def stage():
    for actor in MODELS:
        head,ms,_=load(actor)
        for m in ms:
            path=Path(m.path)
            if not m.active and m.name not in ('IB_Skin_Aster_worn','WornHands'):continue
            file=ROOT/'fit'/(actor+'_'+m.name+'.npz')
            weights=np.load(file) if file.exists() else None
            mask=None
            if any(s.name in zone_mats for s in m.slots):
                # Unity는 빠진 TEXCOORD3을 다른 채널로 채울 수 있다. 분리된 팔다리도 0을 명시한다.
                neck=np.linalg.norm(m.q[0]-head['Head'],axis=1).min()<.17
                mask=zone(m,head['Head']) if neck else np.zeros((m.n,2),'<f4')
            if weights is None and mask is None:continue
            if path.suffix=='.fbx':
                path=runtime/actor/(actor+'_BodyFit.asset')
                prefab(actor)
            offset=None
            if m.name=='Palm':
                offset=np.load(ROOT/'pair.npz')['delta']*.00155
            patch_mesh(path,m,weights,mask,offset)
            if actor in copies and m.name in ('SkinTorso','Body25'):
                patch_mesh(runtime/actor/copies[actor],m,weights,mask,offset)
                if actor=='Bom':
                    # bake.py가 다음 목 가림 재생성에 쓰는 동일 토폴로지 원본도 맞춘다.
                    patch_mesh(runtime/actor/'Meshes/Bom_NeckShadeTorso.asset',m,weights,mask,offset)
    material_files()
    paths=sorted(x.relative_to(candidate).as_posix() for x in candidate.rglob('*') if x.is_file())
    manifest.write_text('\n'.join(paths),encoding='utf8')
    print('\n'.join(paths))

def preserve_originals(save, files):
    sources={}
    for path in files:
        sources[path.as_posix()]=original/path
        sources[path.as_posix()+'.meta']=Path(str(path)+'.meta')
    save.parent.mkdir(parents=True,exist_ok=True)
    if not save.exists():
        with tarfile.open(save,'x:xz',preset=3) as archive:
            for name,source in sources.items():
                archive.add(source,arcname=name,recursive=False)
    # 원본과 메타를 한 번에 순서대로 대조해 큰 메시를 반복해서 압축 해제하지 않는다.
    with tarfile.open(save,'r|xz') as archive:
        for entry in archive:
            if entry.name not in sources:
                continue
            path=sources.pop(entry.name)
            if not entry.isfile() or entry.size!=path.stat().st_size:
                raise ValueError(path)
            with archive.extractfile(entry) as saved, path.open('rb') as current:
                for chunk in iter(lambda: saved.read(1024*1024),b''):
                    if chunk!=current.read(len(chunk)):
                        raise ValueError(path)
    if sources:
        raise ValueError('백업에 없는 파일',list(sources))

def install():
    files=[Path(p) for p in manifest.read_text(encoding='utf8').splitlines()]
    assert files and all('..' not in p.parts and (p.is_relative_to(runtime) or p.is_relative_to(production)) for p in files)
    for path in files:
        assert path.read_bytes()==(original/path).read_bytes(),path
    preserve_originals(Path('ArtSource/BodyLayers/HandFit/Before.tar.xz'),files)
    done=[]
    try:
        for path in files:
            if path.read_bytes()!=(original/path).read_bytes():
                raise ValueError(path)
            done.append(path)
            path.write_bytes((candidate/path).read_bytes())
    except Exception:
        for path in done:
            path.write_bytes((original/path).read_bytes())
        raise
    print(len(done),'적용')

if __name__=='__main__':
    if sys.argv[1:]==['apply']:install()
    elif not sys.argv[1:]:stage()
    else:raise ValueError(sys.argv)

