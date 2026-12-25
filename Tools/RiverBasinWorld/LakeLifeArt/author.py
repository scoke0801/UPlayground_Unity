"""Blender에서 별도 장면으로 어가 건어대를 만들고 검사한다."""
from pathlib import Path
from math import sin,cos,tau
from mathutils import Vector as V
import bpy,bmesh,json
base=Path(__file__).parent
out=base.parents[2]/'output'/'LakeLifeArt'
out.mkdir(exist_ok=True,parents=True)
sc=bpy.data.scenes.new('Catch Review')
sc.unit_settings.system='METRIC'
mat=bpy.data.materials.new('CatchAtlas')
mat.use_nodes=True
nodes=mat.node_tree.nodes
tex=nodes.new('ShaderNodeTexImage')
tex.image=bpy.data.images.load(str(base/'CatchAtlas.png'))
bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
bs.inputs['Roughness'].default_value=.77
mat.node_tree.links.new(tex.outputs[0],bs.inputs['Base Color'])
# 단면의 둘레를 따라 UV를 펴고, 비늘은 등에서 배 방향으로 색을 맞춘다.
def loft(a,b,profile,n,tile='wood',flat=1,angle=0):
    a,b=V(a),V(b)
    axis=(b-a).normalized()
    u=V((1,0,0)) if abs(axis.z)>.9 else V((0,1,0))
    v=axis.cross(u).normalized()
    u=v.cross(axis)
    first=len(verts)
    def uv(t,i):
        h=i/n
        return {'wood':(.02+.46*t,.54+.18*h+.21*((first%17)/17)),
          'cord':(.53+.43*t,.58+.08*h),'red':(.57+.33*t,.07+.27*h),
          'blue':(.02+.37*t,.425+.04*h),'eye':(.08+.01*t,.734+.01*h),
          'fish':(.025+.45*t,.24-.218*cos(tau*h)),
          'silver':(.09+.22*t,.022+.04*h)}[tile]
    def face(ids,coords):
        faces.append(ids)
        coords_all.extend(coords)
    for j,(t,r) in enumerate(profile):
        k=len(verts)
        for i in range(n):
            th=tau*i/n
            x,y=r*cos(th),r*flat*sin(th)
            verts.append(a.lerp(b,t)+u*(x*cos(angle)-y*sin(angle))+v*(y*cos(angle)+x*sin(angle)))
            if j:
                p=profile[j-1][0]
                q=(i+1)%n
                face((k+i-n,k+q-n,k+q,k+i),(uv(p,i),uv(p,i+1),uv(t,i+1),uv(t,i)))
    for k,seq in [(first,reversed(range(n))),(len(verts)-n,range(n))]:
        seq=list(seq)
        face([k+i for i in seq],[uv(.5+.15*cos(tau*i/n),n*(.25+.2*sin(tau*i/n))) for i in seq])
def rod(a,b,r,tile='cord',n=None,r2=None):
    prof=[(0,r),(1,r2 or r)]
    if tile=='wood' and lod==0: prof=[(0,r*.83),(.013,r),(.985,r*.94),(1,r*.77)]
    loft(a,b,prof,n or (6,4,3)[lod],tile)
def make():
    rod((-1.15,0,1.39),(1.15,0,1.39),.072,'wood',(10,7,5)[lod])
    for side in [-1,1]:
        x=.91*side
        for d in [-1,1]:
            a=V((side*.99,d*.345,.018))
            b=V((x,d*.025,1.535))
            start=len(verts)
            count=(9,6,5)[lod]
            rod(a,b,.076,'wood',count)
            for foot in verts[start:start+count]: foot.z=0
            if lod<2:
                for t in ([.337,.358,.817,.838] if not lod else [.34,.82]):
                    rod(a.lerp(b,t),a.lerp(b,t+.019+lod*.015),.081,n=9-lod*3)
        if lod<2:
            rod((side*.962,-.27,.55),(side*.962,.27,.55),.042,'wood')
            for d in [-1,1]:
                for sign in [-1,1]:
                    rod((x-.072,d*.102,1.39-sign*.081),(x+.072,d*.102,1.39+sign*.081),.018)
                    for e in [-1,1]:
                        rod((x+e*.072,d*.102,1.39+e*sign*.081),(x+e*.047,d*.042,1.39+e*sign*.085),.018)
    rod((-.81,0,1.39),(-.724,0,1.39),.084,'blue',9)
    if lod<2:
        rod((-.77,-.055,1.37),(-.805,-.089,1.125),.034,'blue',5,.021)
    for i,top in enumerate([1.12,1.006,1.07,.87,.959,1.042,1.13]):
        x=(i-3)*.212
        size=[1,.84,.95,1.06,.89,1.02,.93][i]
        twist=[.18,-.31,.11,-.22,.53,-.14,.31][i]
        def pt(dx,h,y=0):
            return (x+size*(dx*cos(twist)-y*sin(twist)),size*(dx*sin(twist)+y*cos(twist)),top+size*h)
        rod((x,0,1.36),(x,0,top),.012)
        if lod<2:
            rod((x-.016,0,1.39),(x+.016,0,1.39),.083,n=9-lod*3)
            rod(pt(0,-.024),pt(0,.021),.036,n=7)
        prof=[(0,.013),(.12,.054),(.27,.083),(.47,.087),(.73,.062),(.94,.024),(1,.019)]
        if lod==1: prof=prof[0:3]+prof[4:5]+prof[-1:]
        if lod==2: prof=[prof[j] for j in (0,2,4,6)]
        loft(pt(0,-.51),pt(0,.009),[(t,r*size) for t,r in prof],(10,7,4)[lod],'fish',.56,twist)
        for d in [-1,1]:
            rod(pt(0,0),pt(d*.072,.121),.026*size,'red',5-lod,.007)
            if lod<2:
                rod(pt(d*.062,-.344),pt(d*.106,-.215),.024*size,'red',4,.004)
            if lod==0:
                rod(pt(-.012,-.435,d*.021),pt(-.012,-.435,d*.039),.021*size,'silver',8,.018*size)
                rod(pt(-.012,-.435,d*.038),pt(-.012,-.435,d*.043),.014*size,'eye',8,.011*size)

objects=[]
audit={}
def run():
    global verts,faces,coords_all,lod
    for lod in range(4):
        verts,faces,coords_all=[],[],[]
        if lod<3:
            make()
            name=f'CatchRack_LOD{lod}'
        else:
            name='UCX_CatchRack'
            loft((0,0,0),(0,0,1.52),[(0,1.46),(1,1.46)],4,'wood',1,tau/8)
            verts=[(x,y*.383,z) for x,y,z in verts]
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces)
        assert not mesh.validate()
        uv=mesh.uv_layers.new()
        for loop,coord in zip(uv.data,coords_all): loop.uv=coord
        bm=bmesh.new()
        bm.from_mesh(mesh)
        assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
        assert bm.calc_volume(signed=True)>0
        bm.free()
        ob=bpy.data.objects.new(name,mesh)
        sc.collection.objects.link(ob)
        if lod<3: mesh.materials.append(mat)
        objects.append(ob)
        bpy.context.view_layer.update()
        audit[name]=dict(tris=len(mesh.loop_triangles),size=list(ob.dimensions),zmin=min(v.co.z for v in mesh.vertices),slots=len(mesh.materials))
        ob.select_set(True)
    assert bpy.ops.export_scene.fbx(filepath=str(base/'CatchRack.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='RELATIVE')=={'FINISHED'}
    (out/'audit.json').write_text(json.dumps(audit,indent=2))
    sc.render.engine='CYCLES'
    sc.cycles.samples=3
    sc.cycles.use_denoising=True
    sc.render.resolution_x=800
    sc.render.resolution_y=560
    sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('Catch sky')
    sc.world.color=(.45,.49,.54)
    def link(data,p):
        ob=bpy.data.objects.new(data.name,data)
        sc.collection.objects.link(ob)
        ob.location=p
        return ob
    cam=link(bpy.data.cameras.new('Catch Camera'),(0,-5,1))
    sc.camera=cam
    light=link(bpy.data.lights.new('Catch Key','AREA'),(-2,-3,4))
    light.data.energy=360
    light.data.size=3
    light.rotation_euler=(V((0,0,.85))-light.location).to_track_quat('-Z','Y').to_euler()
    for label,p,z,lvl in [('front',(1.75,-4.25,1.92),.79,0),('back',(-3,3.5,1.53),.79,0),('detail',(.24,-1.21,1.1),.92,0),('mid',(1.75,-4.25,1.92),.79,1),('far',(1.75,-4.25,1.92),.79,2)]:
        for i,o in enumerate(objects): o.hide_render=i!=lvl
        cam.location=p
        cam.rotation_euler=(V((0,0,z))-cam.location).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(out/(label+'.png'))
        bpy.ops.render.render(write_still=True,scene=sc.name)
old=bpy.context.window.scene
try:
    bpy.context.window.scene=sc
    run()
finally:
    bpy.context.window.scene=old
    # 임시 검수 씬에 새로 만든 데이터만 제거한다.
    owned=[x.data for x in sc.objects]
    for o in list(sc.objects): bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.batch_remove(ids=[sc.world,sc,*owned,tex.image,mat])
