"""Sample.csx가 내보낸 Unity 메시, 본, 동작을 읽는다."""
from pathlib import Path
from types import SimpleNamespace as Record
import numpy as np
import struct

ROOT = Path("output/skin-hands")
MODELS = [line.split('|')[0] for line in Path('ArtSource/BodyLayers/CombatFit/models.txt').read_text(encoding='utf-8-sig').splitlines()]
DIGITS = ['Thumb', 'Index', 'Middle', 'Ring', 'Little']
SIDES = ['Left', 'Right']
JOINTS = ['Proximal', 'Intermediate', 'Distal']
FINGERS = [s+d+j for s in SIDES for d in DIGITS for j in JOINTS]


def load(actor, stage='base'):
    with (ROOT / stage / (actor+'.bin')).open('rb') as f:
        def num():
            return struct.unpack('<i', f.read(4))[0]

        def floats(*dims):
            return np.fromfile(f, '<f4', int(np.prod(dims))).reshape(dims)

        def string():
            size = shift = 0
            while True:
                b = f.read(1)[0]
                size += (b & 127) << shift
                if b < 128:
                    return f.read(size).decode('utf8')
                shift += 7

        points = {string(): floats(3) for _ in range(num())}
        meshes = []
        for _ in range(num()):
            name, path, asset = string(), string(), string()
            active = f.read(1) == b'\1'
            bones = [string() for _ in range(num())]
            n = num()
            pos = floats(n,9)
            bind = floats(num(),3,4)
            d = floats(n,12)
            slots = []
            for _ in range(num()):
                mat, mode, layout, tex = string(), num(), num(), string()
                strength = float(floats(1)[0])
                t = np.fromfile(f,'<i4',num()).reshape(-1,3)
                slots.append(Record(name=mat, mode=mode, layout=layout, tex=tex, strength=strength, t=t))
            meshes.append(Record(name=name, actor=actor, path=path, asset=asset, active=active,
                bones=bones, bind=bind, n=n, pos=pos[:,:3], normal=pos[:,3:6], uv1=pos[:,6:9],
                idx=d[:,:4].view('i'), w=d[:,4:8], uv=d[:,8:10], uv3=d[:,10:], slots=slots, q=[], B=[]))
        keys = []
        while (k:=string()) != 'end':
            keys.append(k)
            for m in meshes:
                m.B.append(floats(len(m.bind),3,4))
                m.q.append(floats(m.n,3))
        assert not f.read() and len(keys)==31
        for m in meshes:
            m.q, m.B = np.array(m.q), np.array(m.B)
            m.t = np.vstack([s.t for s in m.slots if s.mode>=0])
        return points, meshes, keys


if __name__ == "__main__":
    import sys
    for actor in sys.argv[1:] or MODELS:
        if not (ROOT/'base'/(actor+'.bin')).is_file():
            continue
        pts, ms, keys = load(actor)
        print(actor)
        for m in ms:
            fi=(np.isin(m.idx,[j for j,b in enumerate(m.bones) if b in FINGERS])*m.w).sum(1)
            if fi.max()<.15 and m.q[0,:,1].max()<1.06:continue
            err=0
            if len(m.bind):
                v=np.column_stack((m.pos,np.ones(m.n)))
                for q,b in zip(m.q[::6],m.B[::6]):
                    err=max(err,np.linalg.norm(q-np.einsum('nkij,nj,nk->ni',b[m.idx],v,m.w,optimize=True),axis=1).max())
            print('+' if m.active else '-',m.name,m.path.split('/')[-1],m.n,'fingers',int((fi>.15).sum()),'mm',round(float(err*1000),3),'uv3',np.max(abs(m.uv3)),[(s.name,s.mode) for s in m.slots])
