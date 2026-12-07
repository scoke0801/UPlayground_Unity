import bpy, math, random, pathlib
from mathutils import Vector
base=pathlib.Path(__file__).resolve().parents[3]
art=base/"Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow/"
name="SM_StarterSlope_SweptLeaves"
target=base/"Tools/RiverBasinWorld/StarterMeadow"/(name+".blend")
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
rng=random.Random(81443)
verts=[];faces=[];uvs=[];levels=[]
for i in range(36):
    angle=i*2.39996
    r=.60*math.sqrt((i+.5)/36)
    x=r*math.cos(angle)+rng.uniform(-.04,.04); y=r*math.sin(angle)+rng.uniform(-.04,.04)
    sweep=angle+.53+rng.uniform(-.7,.7); dx,dy=math.cos(sweep),math.sin(sweep)
    length=rng.uniform(.30,.53); height=rng.uniform(.16,.32); width=rng.uniform(.027,.052)
    if i%5==0: height*=1.27;length*=.69;width*=.75
    first=len(verts)
    for t,edge,zt,w in [(0,-1,0,.40),(0,1,0,.40),(.45,-1,.76,1),(.45,1,.76,1),(1,0,1,0)]:
        bend=.10*t*t
        verts.append((x+dx*length*t-dy*(width*edge*w+bend),y+dy*length*t+dx*(width*edge*w+bend),height*zt-.012))
        uvs.append(((edge+1)/2,t));levels.append(t)
    faces.extend(tuple(first+j for j in f) for f in [(0,2,1),(1,2,3),(2,4,3)])
mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
uv=mesh.uv_layers.new(name="UVMap");col=mesh.color_attributes.new(name="Color",type='FLOAT_COLOR',domain='POINT')
for i,t in enumerate(levels): col.data[i].color=(t,t,t,1)
for lp in mesh.loops:uv.data[lp.index].uv=uvs[lp.vertex_index]
for poly in mesh.polygons:poly.use_smooth=True
mesh.normals_split_custom_set_from_vertices([(0,0,1)]*len(verts))
mat=bpy.data.materials.new("SlopedMeadowLeaf");mat.diffuse_color=(.36,.57,.15,1)
mesh.materials.append(mat)
obj=bpy.data.objects.new(name,mesh)
scene=bpy.context.scene;scene.name="StarterSlope";scene.collection.objects.link(obj)
scene.view_layers[0].objects.active=obj
obj.select_set(True)
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(target))
with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
    obj.select_set(True,view_layer=scene.view_layers[0]);scene.view_layers[0].objects.active=obj
    result=bpy.ops.export_scene.fbx(filepath=str(art/(name+".fbx")),use_selection=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,mesh_smooth_type='FACE',colors_type='LINEAR')
print(result,len(mesh.polygons),tuple(round(v,3) for v in obj.dimensions),len(uv.data))
