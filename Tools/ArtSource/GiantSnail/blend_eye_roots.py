"""원본 스튜디오에서 양쪽 눈자루 아래의 국소 격자만 연결한다."""
import bpy
import bmesh
import math
import hashlib
from pathlib import Path
from mathutils import Vector

folder=Path(__file__).resolve().parent
evidence=folder.parents[2]/'docs/work-status/evidence/giant-snail'
scene=bpy.context.scene
body=bpy.data.objects['Continuous_muscular_foot']
stalks=[bpy.data.objects[n] for n in ('Eye_peduncle','Eye_peduncle.001')]
assert bpy.app.background and len(body.data.vertices)==5184
assert all(len(o.data.vertices)==500 for o in stalks)
assert not body.data.shape_keys
inputs=[folder/'GiantSnail.blend',folder/'GiantSnail.fbx']
digest=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
baseline=[digest(p) for p in inputs]

def closeup(label):
    cam=scene.camera
    cam.location=(-4.15,-4.00,2.99)
    center=Vector((-.54,-2.99,2.52))
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=2.4
    scene.render.resolution_x=820
    scene.render.resolution_y=690
    scene.render.resolution_percentage=100
    scene.cycles.samples=12
    scene.render.filepath=str(evidence/f'blender-eye-root-{label}.png')
    bpy.ops.render.render(write_still=True)

cam=scene.camera
studio=(cam.matrix_world.copy(),cam.data.type,cam.data.ortho_scale,scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage,scene.cycles.samples,scene.render.filepath)
closeup('before')
bm=bmesh.new()
bm.from_mesh(body.data)
deform=bm.verts.layers.deform.verify()
bm.verts.ensure_lookup_table()
base_vertices=list(bm.verts)
grid={v:i for i,v in enumerate(base_vertices)}
uv=bm.loops.layers.uv.active
original_normal={v:v.normal.copy() for v in bm.verts}
for stalk in stalks:
    me=stalk.data
    mapping={}
    for old in stalk.vertex_groups:
        group=body.vertex_groups.get(old.name) or body.vertex_groups.new(name=old.name)
        mapping[old.index]=group.index
    sign=1 if me.vertices[200].co.x>0 else -1
    center_col=7 if sign==1 else 25
    remove=[]
    for face in bm.faces:
        ids=[grid.get(v,-1) for v in face.verts]
        if not all(0<=i<5184 for i in ids):continue
        if max(i%64 for i in ids)-min(i%64 for i in ids)>1:continue
        row=sum(i//64 for i in ids)/len(ids)
        col=sum(i%64 for i in ids)/len(ids)
        cy=face.calc_center_median().y
        if ((cy+2.93)/.62)**2+((col-center_col)/7.3)**2<1 and 40<row<70:
            remove.append(face)
    removed=set(remove)
    boundary={e for f in remove for e in f.edges if any(g not in removed for g in e.link_faces)}
    adjacent={}
    for e in boundary:
        for v in e.verts:adjacent.setdefault(v,[]).append(e.other_vert(v))
    assert all(len(v)==2 for v in adjacent.values())
    border=[next(iter(adjacent))]
    prev=None
    while True:
        nxt=next(v for v in adjacent[border[-1]] if v!=prev)
        if nxt==border[0]:break
        prev=border[-1]
        border.append(nxt)
    assert len(border)==len(boundary)
    bmesh.ops.delete(bm,geom=remove,context='FACES')
    # 표면 반경의 각도와 진행 방향을 맞춰 꼬임 없는 전이 단면을 만든다.
    cut=9
    central=lambda ring:sum((me.vertices[ring*20+j].co for j in range(20)),Vector())/20
    center=central(cut)
    axis=(central(cut+1)-central(cut-1)).normalized()
    xaxis=(me.vertices[cut*20].co-center).normalized()
    yaxis=axis.cross(xaxis).normalized()
    if yaxis.dot(me.vertices[cut*20+1].co-center)<0:yaxis=-yaxis
    def angle(v):
        d=v.co-center
        return math.atan2(yaxis.dot(d),xaxis.dot(d))%(2*math.pi)
    def advance(a,b):return (angle(b)-angle(a)+math.pi)%(2*math.pi)-math.pi
    if sum(advance(a,b) for a,b in zip(border,border[1:]+border[:1]))<0:border.reverse()
    first=min(range(len(border)),key=lambda i:angle(border[i]))
    border=border[first:]+border[:first]
    count=len(border)
    # 경계의 격자 계단을 안쪽 중간 단면에서 원형으로 흡수한다.
    positions=[angle(border[0])]
    for a,b in zip(border,border[1:]):positions.append(positions[-1]+advance(a,b))
    # 정렬 중 작은 역행은 균일한 각 간격과 혼합해 방지한다.
    positions=[.40*p+.60*(positions[0]+2*math.pi*i/count) for i,p in enumerate(positions)]
    created={}
    for i in range(cut*20,len(me.vertices)):
        created[i]=bm.verts.new(me.vertices[i].co)
        for g in me.vertices[i].groups:
            created[i][deform][mapping[g.group]]=g.weight
    source_uv=me.uv_layers.active
    for f in me.polygons:
        if min(f.vertices)<cut*20:continue
        nf=bm.faces.new([created[i] for i in f.vertices])
        nf.smooth=f.use_smooth
        for loop,old in zip(nf.loops,f.loop_indices):loop[uv].uv=source_uv.data[old].uv
    def add_face(verts):
        f=bm.faces.new(verts)
        f.smooth=True
        for loop in f.loops:
            p=loop.vert.co
            loop[uv].uv=(.5+p.x*.21,.5+p.y*.11)
        return f
    previous=border
    blend_verts=[]
    for step in range(1,7):
        t=step/7
        current=[]
        for i,(v,a) in enumerate(zip(border,positions)):
            frac=(a/(2*math.pi)*20)%20
            k=int(frac)
            blend=frac-k
            p1=me.vertices[cut*20+k].co.lerp(me.vertices[cut*20+(k+1)%20].co,blend)
            p2=me.vertices[(cut+1)*20+k].co.lerp(me.vertices[(cut+1)*20+(k+1)%20].co,blend)
            p0=v.co
            diff=p1-p0
            normal=original_normal[v]
            tangent=(diff-normal*diff.dot(normal)).normalized()
            length=diff.length
            h0=tangent*.90*length
            h1=(p2-p1).normalized()*.92*length
            point=(2*t**3-3*t*t+1)*p0+(t**3-2*t*t+t)*h0+(-2*t**3+3*t*t)*p1+(t**3-t*t)*h1
            nv=bm.verts.new(point)
            weights={}
            for weight,src in [(1-t,v),(t*(1-blend),created[cut*20+k]),(t*blend,created[cut*20+(k+1)%20])]:
                for group,amount in src[deform].items():
                    weights[group]=weights.get(group,0)+weight*amount
            for group,amount in weights.items():
                nv[deform][group]=amount/sum(weights.values())
            current.append(nv)
            blend_verts.append(nv)
        for i in range(count):add_face([previous[i],previous[(i+1)%count],current[(i+1)%count],current[i]])
        previous=current
    # 서로 다른 둘레 정점 수를 마지막 한 줄에서만 삼각형으로 맞춘다.
    inner=[created[cut*20+k] for k in range(20)]
    k0=round(positions[0]/(2*math.pi)*20)
    i=k=0
    while i<count or k<20:
        outer_next=positions[(i+1)%count]+(2*math.pi if i+1>=count else 0)
        inner_next=(k0+k+1)*2*math.pi/20
        if k==20 or (i<count and outer_next<inner_next):
            add_face([previous[i%count],previous[(i+1)%count],inner[(k0+k)%20]])
            i+=1
        else:
            add_face([previous[i%count],inner[(k0+k+1)%20],inner[(k0+k)%20]])
            k+=1
    assert all(e.is_manifold for e in boundary)
    for _ in range(20):
        bmesh.ops.smooth_vert(bm,verts=blend_verts+border,factor=.45,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    print(stalk.name,len(remove),count)
    bpy.data.objects.remove(stalk,do_unlink=True)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
print("body boundary",sum(not e.is_manifold for e in bm.edges),"zero area",sum(f.calc_area()<1e-10 for f in bm.faces))
bm.to_mesh(body.data)
bm.free()
body.data.update()
closeup('after')
(cam.matrix_world,cam.data.type,cam.data.ortho_scale,scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage,scene.cycles.samples,scene.render.filepath)=studio
bpy.context.preferences.filepaths.save_version=0
assert baseline==[digest(p) for p in inputs]
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'GiantSnail.eye-roots.blend'),compress=True)
for track in bpy.data.objects['GiantSnail_Rig'].animation_data.nla_tracks:
    track.mute=False
bpy.ops.export_scene.fbx(filepath=str(folder/'GiantSnail.eye-roots.fbx'),object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP',add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0)

