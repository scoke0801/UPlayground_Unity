"""승인된 CurvedCanopy의 잎별 뿌리·방향과 위쪽 법선을 유지하는 경량 파생 데이터."""
from pathlib import Path
import struct
import zlib
import numpy as np

src = Path("Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow/SM_StarterMeadow_CurvedCanopy.fbx")
blob = src.read_bytes()
assert b"Kaydara FBX Binary" in blob[:24] and struct.unpack_from("<I", blob, 23)[0] == 7400

def vectors(name):
    # 해당 FBX 7.4의 연속 double 배열만 읽고 형식이 바뀌면 중단한다.
    start = blob.index(name) + len(name)
    size, compressed, length = struct.unpack_from("<III", blob, start)
    assert size == 720
    data = blob[start+12:start+12+length]
    v = np.frombuffer(zlib.decompress(data) if compressed else data, "<f8").reshape(-1, 3)
    return v * [-1, 1, 1]

vertices, normals = vectors(b"Verticesd"), vectors(b"Normalsd")
assert np.allclose(np.ptp(vertices,axis=0), [1.027275,.2407737,1.107011],atol=.00001)
roots = np.flatnonzero(vertices[:,1] == 0)[::2]
assert len(roots)==30
for name, breadth, bend in [('slim',1,1), ('arc',1.48,1.55), ('reed',1.68,1.85)]:
    rows=[]
    for k,blade in enumerate(np.split(vertices,roots[1:])):
        assert len(blade) in (7,9)
        base=blade[:2].mean(0)
        mid=blade[2:4].mean(0)*.72+blade[4:6].mean(0)*.28
        tip=blade[-1]
        # 한 쌍의 뿌리, 굽힘점 한 쌍과 끝점. 원본과 같은 순서로 왼손 좌표계에 맞춘다.
        for section,center,weight in [(0,base,0),(2,mid,.43),(4,tip,1)]:
            center=base+(center-base)*[bend,1,bend]
            if section==4:
                rows.append([*center,*normals[roots[k]],weight])
                continue
            delta=(blade[section+1]-blade[section])*.5*breadth
            for sign in (-1,1):
                rows.append([*(center+sign*delta),*normals[roots[k]],weight])
    np.savetxt(Path('output/basin-opt')/name,rows,fmt='%.8f')
