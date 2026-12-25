"""기존 마루와 무기점 걸이의 중심과 스케일을 유지하는 교체용 메시."""
import bpy
from pathlib import Path
src=Path(bpy.data.filepath).resolve().parent
exec((src/'build.py').read_text(encoding='utf8').split('for level in range(3):')[0])
level=0
def finish(name):
    lo=V([min(p[i] for p in v) for i in range(3)])
    hi=V([max(p[i] for p in v) for i in range(3)])
    size=hi-lo
    center=(lo+hi)*.5
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([[(p[i]-center[i])/size[i] for i in range(3)] for p in v],[],f)
    assert not mesh.validate()
    mesh.materials.append(m)
    layer=mesh.uv_layers.new()
    for p,coords,smooth in zip(mesh.polygons,uv,shading):
        p.use_smooth=smooth
        for i,coord in zip(p.loop_indices,coords):layer.data[i].uv=coord
    ob=bpy.data.objects.new(mesh.name,mesh)
    s.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.update()
    print(name,len(mesh.loop_triangles),list(size),list(ob.dimensions))
    return ob

v,f,uv,shading=[],[],[],[]
for x in (-1.94,-.68,.68,1.94):
    beam((x,-1.049,.075),(x,1.049,.075),.176,.15)
for y in (-.958,0,.958):
    beam((-2.05,y,.218),(2.05,y,.218),.179,.136)
for i in range(12):
    y=(i-5.5)*2.30/12
    first=len(uv)
    seam=[-.68,.68,-.68,None][i%4]
    for left,right in ([(-2.1,seam-.002),(seam+.002,2.1)] if seam else [(-2.1,2.1)]):
        beam((left,y,.326),(right,y,.326),2.30/12-.003,.08)
        for x in (left+.07,right-.07):
            beam((x,y,.365),(x,y,.37),.022,None,1,8)
    for j in range(first,len(uv)):
        if not i%2:uv[j]=[(.5-u,w) if w>.5 and u<.5 else (u,w) for u,w in uv[j]]
deck=finish('PlankDeck')
v,f,uv,shading=[],[],[],[]
beam((-.06,.068,0),(.06,.068,0),.014,.045,1)
for x in (-.042,.042):
    beam((x,.063,0),(x,.055,0),.014,None,2,10)
beam((0,.063,-.008),(0,-.064,-.008),.036,.025,1)
beam((0,-.054,-.006),(0,-.066,.017),.036,.016,1)
beam((-.046,-.066,.014),(.046,-.066,.014),.018,None,1,10)
for x in (-.043,.043):
    beam((x-.004,-.066,.014),(x+.004,-.066,.014),.02,None,2,10)
beam((0,.051,-.008),(0,.042,-.008),.039,.026,2)
peg=finish('WeaponPeg')
bpy.ops.export_scene.fbx(filepath=str(out/'Fittings.fbx'),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
s.render.engine='CYCLES'
s.cycles.samples=5
s.render.resolution_percentage=100
s.render.resolution_x=760
s.render.resolution_y=510
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.8,.82,.86)
bpy.ops.object.light_add(type='SUN')
light=bpy.context.object
light.rotation_euler=(.32,-.5,.35)
light.data.energy=2
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
for obj,scale,p in [(deck,(4.2,2.3,.37),(3.6,-6.5,3.8)),(peg,(.12,.15,.045),(.2,-.25,.14))]:
    deck.hide_render=obj!=deck
    peg.hide_render=obj!=peg
    obj.scale=scale
    cam.location=p
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(proof/(obj.name+'.png'))
    bpy.ops.render.render(write_still=True)
