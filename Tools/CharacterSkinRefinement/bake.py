"""Mesh.csx 실행 후 uv run --with numpy --with scipy --with pillow python Tools/CharacterSkinRefinement/bake.py
색상 그림이 아닌 선형 RGBA 가중치를 삼각형 내부에서 계산한다."""
from pathlib import Path
import uuid, re, json
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt
import mesh

root = Path("Assets/10.Datas/Player/Skin")
paths = {Path(slot[1]).stem: Path(slot[1]) for group in json.loads(Path("Tools/PlayerSkin/slots.json").read_text()) for slot in group["slots"]}
# 대기 0.5초 Head 기준 mm. 턱끝 높이, 옆목 깊이 보정, 눈·코·입 중심 높이, 정중선
points = dict(Bom=(-12,0,0,0,0,0), Danhong=(-8,-14,71,47,25,-1),
              Seolhwa=(-33,10,51,24,-4,3), Woryeong=(-29,4,47,20,-5,2),
              Mukhwa=(-33,4,0,0,0,0), Eunseol=(-28,6,0,0,0,0))
# 피부색과 홍조는 Inspector에서 부모 재질에 지정하고 공간 가중치만 다시 굽는다.
def fade(x):
    t = np.clip(x,0,1)
    return t*t*(3-2*t)

def field(id, face, pos):
    chin,depth,eye,nose,lip,cx = points[id]
    u,y,z=pos.T
    x=abs(u-cx)
    # 턱의 안쪽만 선택. 옆목에서 위로 감싸고 쇄골로 갈수록 감쇠한다.
    level=y-chin-.37*x
    fall=fade((y+111)/49)*fade((67-x)/26)
    neck=fall*fade((48+depth-z)/17)*fade((36-level)/25)
    if not face:
        neck=fall*fade((57-level)/31)
    cover=fade((level+60)/52)*(.78+.22*fade((z+26)/39))
    blush=shine=np.zeros_like(x)
    if face:
        def spot(a,b,w,h):
            return np.exp2(-((x-a)/w)**2-((y-b)/h)**2)
        front=fade((z-22)/24)
        blush=front*(spot(38,eye-21,19,12)+.37*spot(29,eye-12,14,6)+
                     .36*spot(31,eye+10,18,5)+.71*spot(0,nose-2,8,8)+1.55*spot(0,lip,12,4))
        blush+=.45*fade((x-49)/15)*fade((eye+6-y)/30)*fade((y-chin)/25)
        shine=front*(.48*spot(0,nose+1,2,3)+np.exp2(-((u-cx+2.6)/3.1)**2-((y-lip+3)/1.2)**2))
    return np.stack([neck,cover*neck,blush,shine],axis=1).clip(0,1)

def bake(id, slots):
    size=1024 if slots[0].mat=="IB_Skin" else (512 if slots[0].face else 256)
    buf=np.zeros((size,size,4),np.float32)
    valid=np.zeros((size,size),bool)
    for s in slots:
        # UV0 1텍셀 중앙. UV 섬 밖으로 큰 삼각형을 연결하지 않는다.
        uv=s.uv[:,0,:2]*size-.5
        for tri in s.tris:
            a,b,c=uv[tri]
            u,v=b-a,c-a
            det=u[0]*v[1]-u[1]*v[0]
            if abs(det)<.00001: continue
            lo=np.ceil(uv[tri].min(0)).astype(int).clip(0,size)
            hi=np.floor(uv[tri].max(0)).astype(int).clip(-1,size-1)
            if (hi<lo).any():continue
            y,x=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1]
            dx=x-a[0];dy=y-a[1]
            r=(dx*v[1]-dy*v[0])/det
            t=(dy*u[0]-dx*u[1])/det
            ok=(r>=0)&(t>=0)&(r+t<=1)
            xx=x[ok];yy=y[ok]
            if not len(xx):continue
            buf[yy,xx,:3]=np.stack([1-r[ok]-t[ok],r[ok],t[ok]],1)@s.p[tri]
            valid[yy,xx]=True
    buf[valid]=field(id,slots[0].face,buf[valid,:3])
    dist,ij=distance_transform_edt(~valid,return_indices=True)
    out=buf[tuple(ij)]
    out[dist>(3 if size==1024 else 5)]=0
    return np.rint(out[::-1]*255).astype(np.uint8)

def vertex_zones(id,slots):
    # 기존 런타임 메시의 UV3만 바꾼 파생본이다. 두 번째 스트림 외에는 바이트 단위로 복제한다.
    folder=paths["Bom_NeckShade"].parents[1]
    model=Path("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab")
    prefab=model.read_bytes()
    # 이전 메시용 베이크로 이후에 교체한 체형을 덮어쓰지 않는다.
    for suffix in ("Worn","Torso"):
        keys=[re.search(rb'guid: (\w+)',p.read_bytes())[1] for p in
              (folder/"Meshes"/f"Bom_{part}{suffix}.asset.meta" for part in ("NeckShade","JawWeights")) if p.exists()]
        if sum(prefab.count(key) for key in keys)!=1:
            raise ValueError(f"봄 정본의 {suffix} 메시가 달라 이전 턱 가중치 적용을 중단합니다.")
    for slot,suffix in zip(slots,["Worn","Torso"],strict=True):
        src=folder/"Meshes"/f"Bom_NeckShade{suffix}.asset"
        dst=folder/"Meshes"/f"Bom_JawWeights{suffix}.asset"
        raw=src.read_bytes()
        n=int(re.search(rb"m_VertexCount: (\d+)",raw)[1])
        assert n=={"Worn":11678,"Torso":33429}[suffix]
        channels=re.findall(rb"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)",raw)
        assert channels[7]==(b'1',b'8',b'0',b'2') and channels[4]==(b'1',b'0',b'0',b'2')
        buf=re.search(rb"_typelessdata: ([0-9a-f]+)",raw)[1]
        vertices=bytearray.fromhex(buf.decode())
        assert len(vertices)==((40*n+15)//16*16)+48*n
        uv=np.frombuffer(vertices,dtype="<f4",count=n*4,offset=(40*n+15)//16*16).reshape(n,4)
        assert np.allclose(uv[slot.ids,:2],slot.uv[:,0,:2])
        uv[:,2:]=0
        uv[slot.ids,2:]=field(id,False,slot.p)[:,:2]
        out=raw.replace(buf,vertices.hex().encode()).replace(src.stem.encode(),dst.stem.encode())
        dst.write_bytes(out)
        meta=Path(str(src)+'.meta').read_bytes()
        old=re.search(rb'guid: (\w+)',meta)[1]
        key=Path(str(dst)+'.meta')
        if not key.exists(): key.write_bytes(meta.replace(old,uuid.uuid4().hex.encode()))
        guid=re.search(rb'guid: (\w+)',key.read_bytes())[1]
        assert prefab.count(old)+prefab.count(guid)==1
        prefab=prefab.replace(old,guid)
    if model.read_bytes()!=prefab:
        model.write_bytes(prefab)
    for name in ("Bom_Head","Bom_Portrait","Bom_NeckShade"):
        mat=paths[name]
        src=mat.read_text(encoding="utf-8")
        if name=="Bom_NeckShade":
            dst=src
            for prop,value in [("_UseZones",2),("_JawMap",0),("_DetailUV",0)]:
                if prop+":" in dst:
                    dst=re.sub(prop+r": [0-9.]+",f"{prop}: {value}",dst)
                else:
                    dst=dst.replace("    m_Floats:",f"    m_Floats:\n    - {prop}: {value}")
        else:
            assert re.search(r"_Chin: \{r: -(136\.6|147),",src),name
            dst=src.replace("_Chin: {r: -136.6,", "_Chin: {r: -147,")
        if dst!=src:
            mat.write_bytes(dst.encode())

def connect(mat, data):
    mask=root/("Zone_"+mat+".png")
    Image.fromarray(data).save(mask)
    meta=Path(str(mask)+".meta")
    if not meta.exists():
        guid=uuid.uuid4().hex
        meta.write_text(f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 1
    sRGBTexture: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    wrapU: 1
    wrapV: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {max(512,len(data))}
    textureFormat: -1
    textureCompression: 0
    overridden: 0
""")
    guid=re.search('guid: (.+)',meta.read_text())[1]
    path=paths[mat]
    s=path.read_text()
    if "_ZoneMap:" in s:
        assert guid in s and "_UseZones: 1" in s,mat
    else:
        s=s.replace("    m_Ints:",f"""    - _ZoneMap:
        m_Texture: {{fileID: 2800000, guid: {guid}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints:""").replace("    m_Floats:","    m_Floats:\n    - _UseZones: 1")
        path.write_bytes(s.encode())
    print(mat,guid,flush=True)

for id,slots in mesh.load().items():
    if id not in points:continue
    for mat in sorted({s.mat for s in slots if not s.layout}):
        same=[s for s in slots if s.mat==mat]
        if mat=='Bom_NeckShade':
            vertex_zones(id,same)
        elif re.search(r"^    - _UseZones: 2\s*$",paths[mat].read_text(encoding='utf-8'),re.M):
            # 정점에 저장한 목 가림을 공용 UV0 마스크로 되돌리지 않는다.
            continue
        else:
            connect(mat,bake(id,same))
