"""비녀와 뒤꽂이 사이의 금띠를 새 머리 단면에 맞추고 중앙 매듭에 작은 매화꽃을 단다."""
import bmesh,numpy as np
from math import sin,cos,pi
from mathutils import Vector

# 좌우 금띠의 단면 중심을 뒤쪽 옥 장식부터 머리 위까지 기록한다. 단위는 mm다.
route=np.array([(0,166,1550),(31.2,144.7,1559),(54.25,120,1573),(64.6,94,1586),
    (77.5,68,1598),(88.2,39,1607),(78,18,1629),(63,3,1645.8),
    (45,-8,1657.85),(25,-12.5,1663.8),(0,-11,1662.7)],float)
def place(hair):
    mesh=hair.data
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    layer=bm.verts.layers.deform.verify()
    head=hair.vertex_groups['Head'].index
    uv=bm.loops.layers.uv.active
    for start,sign in [(11146,-1),(12863,1)]:
        rings=[[bm.verts[start+8*j+i] for i in range(8)] for j in range(11)]
        before=np.array([[v.co[:] for v in ring] for ring in rings])*1000
        centers=before.mean(1)
        path=route*[sign,1,1]
        for j,ring in enumerate(rings):
            u,w=max(j-1,0),min(j+1,len(rings)-1)
            rotation=Vector(centers[w]-centers[u]).rotation_difference(Vector(path[w]-path[u]))
            for p,v in zip(before[j],ring):
                v.co=(Vector(path[j])+rotation@Vector(p-centers[j])*.53)*.001

    # 뒤 리본 양쪽의 금실을 겉감 위로 옮기고 늘어진 자락은 긴 머리의 외곽선을 따른다.
    for offset,side in [(0,-1),(1717,1)]:
        # 리본의 바깥 겹과 안쪽 겹을 같은 접선 위에 놓는다. 양쪽의 기존 고리 순서는 반대다.
        def trim(j,h):
            x,y,z,w,d=panel[j]
            return (side*x,y+d*(1-h*h)**.5+1.25,z+w*h)
        for k in (0,1):
            panel=[(0,164,1546,5,3),(17,166.5,1540,11,6),(35,168,1533,16.5,7),
                   (51,165.8,1530,20,5.5),(65,160,1529,23.5,4.5)] if not k else [
                   (0,169,1546,4,2),(16,173,1540.7,9.7,3.5),(32.5,175,1533.5,14,3.6),
                   (46,173,1530,18,3.2),(59,168,1529,20.5,2.6)]
            for j,(x,y,z,w,d) in enumerate(panel):
                for i in range(10):
                    v=bm.verts[10936+offset+50*k+10*j+i]
                    phi=2*pi*i/10
                    v.co=Vector((x*side,y-side*d*sin(phi),z-w*cos(phi)))*.001
        edge=[trim(j,.82) for j in range(5)]
        edge.extend(trim(4,t) for t in [.45,0,-.45])
        edge.extend(trim(j,-.82) for j in range(4,-1,-1))
        for j,dest in enumerate(edge):
            ring=[bm.verts[11081+offset+5*j+i] for i in range(5)]
            center=sum((v.co for v in ring),Vector())/5
            for v in ring:v.co=Vector(dest)*.001+(v.co-center)*1.04
        for j in range(5):
            for i in range(9):
                v=bm.verts[11036+offset+9*j+i]
                v.co.y+=[0,0,4,19,36][j]*.001
                v.co.x+=side*[0,1,6,13,18][j]*.001
                if j==4:
                    v.co.z+=(side*v.co.x-.036)*.82+(.015 if side<0 else 0)
        for i in range(9):
            v=bm.verts[10891+offset+36+i]
            v.co.z+=.0022*cos(2*pi*i/9)*side
            v.co.x+=(v.co.x-.088*side)*.17
    for i in range(12951,13668):
        v=bm.verts[i]
        t=max(0,min(1,(1.53-v.co.z)/.131))
        v.co.y+=.017*t*t
        if i<12959:v.co.z-=.007
        if i>=13659:v.co.z+=v.co.x*.27
    # 작은 금속과 자개 면은 기존 의상 아틀라스에서 같은 재질의 색면을 사용한다.
    gold=(.98077,.32692)
    pearl=(.40385,.32692)
    jade=(.86538,.40385)
    made=[]
    def bud(center,along,broad,thick,tile,pointed=False):
        ring=[]
        tc={}
        count=7
        for j,(t,r) in enumerate([(-.925,.18),(-.48,.70),(.15,1.),(.71,.64),(.94,.12)]):
            row=[]
            for i in range(count):
                a=2*pi*i/count
                width=r*(1-.4*t if pointed else 1)
                p=Vector(center)+Vector(along)*t+Vector(broad)*(cos(a)*width)+Vector(thick)*(sin(a)*r)
                v=bm.verts.new(p*.001)
                v[layer][head]=1.
                row.append(v)
                tc[v]=(tile[0]+.012*cos(a)*r,tile[1]+.012*t)
            if j:
                for i in range(count):
                    made.append(bm.faces.new((ring[-1][i-1],ring[-1][i],row[i],row[i-1])))
            ring.append(row)
        made.append(bm.faces.new(tuple(reversed(ring[0]))))
        made.append(bm.faces.new(ring[-1]))
        for face in made[-(count*4+2):]:
            face.material_index=0
            face.smooth=True
            for loop in face.loops:loop[uv].uv=tc[loop.vert]

    for i in range(5):
        a=i*2*pi/5
        bud((sin(a)*5.3,-12,1664.5+cos(a)*5.3),(sin(a)*4.7,0,cos(a)*4.7),
            (cos(a)*3.4,0,-sin(a)*3.4),(0,2.8,0),gold)
    bud((0,-14.5,1664.5),(0,0,3.9),(3.9,0,0),(0,3.65,0),pearl)
    for s in [-1,1]:
        bud((88*s,60.2,1470.1),(0,0,3.2),(3.7,0,0),(0,3.55,0),gold)
        bud((14*s,-12.25,1664.35),(s*6.4,.55,1.8),(-s*.60,0,2.24),(0,2.25,0),gold,True)
        bud((23*s,-12.6,1664),(s*2.45,0,0),(0,0,2.45),(0,2.45,0),jade)
    bmesh.ops.recalc_face_normals(bm,faces=made)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
