"""검량소 기둥에 매다는 팔각등. 원점은 기둥 표면의 철물 윗부분."""
import bpy
from pathlib import Path
src = Path(bpy.data.filepath).resolve().parent
exec((src/'build.py').read_text(encoding='utf8').split('for level in range(3):')[0])
paper=m.copy()
paper.name='Paper'
pbs=paper.node_tree.nodes.get('Principled BSDF')
pbs.inputs['Emission Color'].default_value=(1,.48,.14,1)
pbs.inputs['Emission Strength'].default_value=1.4
y=-.25
for level in range(3):
    v,f,uv,shading=[],[],[],[]
    beam((0,-.01,-.199),(0,-.01,-.002),.07,.023,1)
    beam((0,-.008,-.023),(0,-.292,-.023),.034,.034,1)
    beam((0,-.018,-.153),(0,-.175,-.033),.021,.022,1)
    if level==0:
        for z in (-.061,-.176):
            beam((0,-.019,z),(0,-.029,z),.019,None,2,10)
        for offset in (-.21,-.278):
            beam((0,offset,-.023),(0,offset-.008,-.023),.042,.042,2)
    turn(0,y,[(-.142,.021),(-.117,.021),(-.099,.012),(-.035,.009)],2,8)
    turn(0,y,[(-.18,.148),(-.161,.148),(-.147,.091),(-.12,.045),(-.11,.021)],1,8)
    turn(0,y,[(-.458,.066),(-.443,.133),(-.421,.133)],0,8)
    if level<2:
        for z,r in [(-.181,.151),(-.438,.136),(-.208,.12),(-.398,.12)]:
            turn(0,y,[(z,r),(z+.006,r)],2,8)
        for i in range(8):
            a=tau*i/8
            x,dy=.117*cos(a),.117*sin(a)
            beam((x,y+dy,-.433),(x,y+dy,-.175),.012,.012,0)
            if not level:
                beam((.145*cos(a),y+.145*sin(a),-.162),(.044*cos(a),y+.044*sin(a),-.119),.008,None,2,6)
    turn(0,y,[(-.52,.008),(-.497,.019),(-.477,.011),(-.46,.035),(-.451,.035)],2,8)
    first=len(f)
    turn(0,y,[(-.425,.115),(-.179,.115)],3,8)
    mesh=bpy.data.meshes.new('Lantern_LOD'+str(level))
    mesh.from_pydata(v,[],f)
    assert not mesh.validate()
    mesh.materials.append(m)
    mesh.materials.append(paper)
    layer=mesh.uv_layers.new()
    for p,coords,smooth in zip(mesh.polygons,uv,shading):
        p.use_smooth=smooth
        p.material_index=int(p.index>=first)
        for i,coord in zip(p.loop_indices,coords):layer.data[i].uv=coord
    ob=bpy.data.objects.new(mesh.name,mesh)
    s.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.update()
    print(ob.name,len(mesh.loop_triangles),list(ob.dimensions))
bpy.ops.export_scene.fbx(filepath=str(out/'Lantern.fbx'),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
for o in s.objects:o.hide_render=not o.name.endswith('0')
s.render.engine='CYCLES'
s.cycles.samples=4
s.render.resolution_percentage=100
s.render.resolution_x=560
s.render.resolution_y=720
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.7,.75,.85)
bpy.ops.object.light_add(type='AREA',location=(.45,-.8,.35))
light=bpy.context.object
light.data.energy=14
light.data.size=.65
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
cam.location=(.73,-.86,.025)
cam.rotation_euler=(V((0,y+.04,-.25))-cam.location).to_track_quat('-Z','Y').to_euler()
s.render.filepath=str(proof/'lantern.png')
bpy.ops.render.render(write_still=True)
