"""단독 Blender 배경 프로세스에서 동일한 직교 카메라로 비교용 프리뷰를 렌더링한다."""
import bpy,re,struct,math,tempfile,runpy
from mathutils import Vector
from pathlib import Path
folder=Path(__file__).parent
world=folder.parents[2]/'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34'
source=(world/'Production/RegionArt/RiverBasinArchitectureDetails.asset').read_text(encoding='utf8')
s=bpy.context.scene
for ob in s.objects: ob.hide_render=True
with tempfile.TemporaryDirectory() as path:
    runpy.run_path(str(folder/'build.py'))['build'](Path(path))
new=bpy.context.object
def extract(key):
    return bytes.fromhex(re.search(key+r': ([a-f0-9]+)',source)[1])
verts=[(-x,-z,y) for x,y,z in struct.iter_unpack('<fff44x',extract('_typelessdata'))]
faces=[(c,b,a) for a,b,c in struct.iter_unpack('<HHH',extract('m_IndexBuffer'))]
mesh=bpy.data.meshes.new('Old')
mesh.from_pydata(verts,[],faces)
mesh.update()
old=bpy.data.objects.new('Old',mesh)
s.collection.objects.link(old)
def material(name,tint,image=None,night=False):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    link=mat.node_tree.links.new
    bs=nodes.get('Principled BSDF')
    linear=[((v+.055)/1.055)**2.4 for v in tint]+[1]
    bs.inputs[0].default_value=linear
    if image:
        img=nodes.new('ShaderNodeTexImage')
        img.image=bpy.data.images.load(str(world/'Authoring'/image),check_existing=True)
        def product(color,socket):
            mix=nodes.new('ShaderNodeMixRGB')
            mix.blend_type='MULTIPLY'
            mix.inputs[0].default_value=1
            link(img.outputs[0],mix.inputs[1])
            mix.inputs[2].default_value=color
            link(mix.outputs[0],bs.inputs[socket])
        product(linear,0)
        if night:
            product([1.7,.72,.23,1],'Emission Color')
            bs.inputs['Emission Strength'].default_value=1
    return mat
mesh.materials.append(material('Metal',(.105,.071,.05)))
new.data.materials[0]=material('Bronze',(.64,.61,.56),'LabyrinthTower/SurfaceDetail/AgedBronze.png')
bpy.ops.mesh.primitive_cube_add(location=(0,0,-.02))
cube=bpy.context.object
cube.dimensions=(.294,.248,.385)
cube.data.materials.append(material('Glass',(.59,.38,.17)))
cam=s.camera
cam.location=(.83,-1.46,.49)
cam.rotation_euler=(Vector((0,0,.025))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=.79
s.render.engine='CYCLES'
s.cycles.samples=8
s.render.resolution_x=s.render.resolution_y=512
s.render.resolution_percentage=100
bg=s.world.node_tree.nodes.get('Background').inputs[0]
lights=[]
for pos,power in [((-1,-1,1.7),140),((.5,.8,.5),60)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    ob=bpy.context.object
    ob.rotation_euler=(-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    ob.data.energy=power
    lights.append(ob)
for i in range(3):
    old.hide_render=i!=0
    new.hide_render=i==0
    bg.default_value=(.4,.45,.48,1) if i<2 else (.016,.023,.049,1)
    if i:
        cube.data.materials[0]=material('Hanji',(.82,.76,.67),'RB_LanternHanji.png',i==2)
    if i==2:
        for light in lights: light.data.energy*=.08
    s.render.filepath=str(folder/f'view{i}.png')
    bpy.ops.render.render(write_still=True)
