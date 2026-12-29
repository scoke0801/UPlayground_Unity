"""손목 좌표계와 촬영 배율을 수정 전으로 고정해 양손의 모양을 비교한다."""
import struct
import numpy as np
from scipy.spatial.transform import Rotation
from records import ROOT, MODELS, SIDES, load


def hands(actor):
    points, before, _ = load(actor)
    _, after, _ = load(actor, 'after')
    body = next(m for m in before if m.active and m.name in (
        'SkinHand', 'Body25', 'body', 'Astera_Upper', 'AsterBody', 'GH_Astera', 'SkinTorso')
        and not (m.name == 'SkinTorso' and actor == 'Danhong'))
    with (ROOT/(actor+'.pair')).open('wb') as f:
        def integer(j):
            f.write(struct.pack('<i', j))

        for frame in [3, 11 if actor == 'Cheongun' else 18]:
            for target in [before, after]:
                for side, sign in zip(SIDES, [-1, 1]):
                    wrist = points[side+'Hand']
                    length = np.linalg.norm(points[side+'MiddleDistal']-wrist)*1.22
                    middle = (points[side+'MiddleProximal']+points[side+'RingProximal'])*.5
                    up = wrist-middle
                    up /= np.linalg.norm(up)
                    horiz = (points[side+'LittleProximal']-points[side+'IndexProximal'])*sign
                    axis = np.cross(horiz, up)
                    axis /= np.linalg.norm(axis)
                    basis = np.array([np.cross(up, axis), up, axis]).T
                    w = (body.w*(body.idx == body.bones.index(side+'Hand'))).sum(1)
                    keep = w > (.70 if (w>.70).sum() >= 15 else .32)
                    x0, x1 = body.q[0, keep], body.q[frame, keep]
                    u, _, vt = np.linalg.svd((x1-x1.mean(0)).T@(x0-x0.mean(0)))
                    mat = u@np.diag([1,1,np.linalg.det(u@vt)])@vt
                    turn = Rotation.from_euler('yx',[sign*23,-18],degrees=True).as_matrix()
                    faces = []
                    for m in target:
                        if not m.active:
                            continue
                        vert = m.q[0]-wrist
                        z = ((vert@up)<length*.14) & (np.linalg.norm(vert,axis=1)<length*1.32)
                        ts = [s.t[z[s.t].all(1)] if s.mode>=0 else np.empty((0,3),'i') for s in m.slots]
                        if sum(map(len, ts))<10:
                            continue
                        pos = ((m.q[frame]-x1.mean(0))@mat@basis+(x0.mean(0)-wrist)@basis)@turn
                        faces.append((m,pos,ts))
                    integer(len(faces))
                    vv = np.vstack([pos[np.unique(np.vstack(t))] for m,pos,t in faces])
                    mid = (vv.max(0)+vv.min(0))*.5
                    for m,pos,ts in faces:
                        name = m.name.encode('utf8')
                        assert len(name)<128
                        f.write(bytes([len(name)]))
                        f.write(name)
                        scaled = (pos-mid)/length
                        scaled[:,0] += sign*.625
                        integer(m.n)
                        scaled.astype('<f4').tofile(f)
                        integer(len(ts))
                        for tri in ts:
                            integer(tri.size)
                            tri.astype('<i4').tofile(f)


if __name__ == '__main__':
    for actor in MODELS:
        hands(actor)
