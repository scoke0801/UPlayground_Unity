"""Blender 5.2 백그라운드에서 FaceLab/WithHair.blend를 열고 -P로 실행한다."""
import bpy, bmesh, json
from math import exp, sin, cos, atan2, radians
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path

source = Path(bpy.data.filepath)
if source.name != 'WithHair.blend' or not bpy.app.background:
    raise RuntimeError('원본 WithHair.blend를 백그라운드에서 열어야 합니다.')
out = source.parent / 'Bloom'
out.mkdir(exist_ok=True)
sc = bpy.context.scene
cam = sc.camera
hair = next(c for c in sc.collection.children if c.name.startswith('Original Hair'))
head = next(o for o in sc.objects if o.get('part') == 'Face')
sc.name = 'Maehwa Bloom'
bpy.context.preferences.filepaths.save_version = 0

def rgb(code):
    return Vector([(int(code[i:i+2],16)/255)**2.2 for i in (0,2,4)])

def sat(t):
    return min(1,max(0,t))

def smooth(t):
    t = sat(t)
    return t*t*(3-2*t)

def paint(with_hair):
    # 앞머리 메시를 향해 여러 방향으로 투사해 눈가까지 번지는 그림자 폭을 제한한다.
    bm = bmesh.new()
    for o in hair.objects:
        if o.name.startswith(('Tress','Crown')):
            temp = o.data.copy()
            temp.transform(o.matrix_world)
            bm.from_mesh(temp)
            bpy.data.meshes.remove(temp)
    tree = BVHTree.FromBMesh(bm)
    bm.free()
    rays = [Vector((i*.22-.18,-1,.69+j*.21)).normalized()
            for i in range(-2,3) for j in range(-2,3)]
    for v in head.data.vertices:
        y = 860-v.co.z*500
        if with_hair and y < 101 and v.co.y < -.018:
            coverage = sum(tree.ray_cast(v.co,r,.064)[0] is not None for r in rays)/len(rays)
            a = head.data.color_attributes['Blush'].data[v.index]
            c = Vector(a.color[:3])
            a.color = (*c.lerp(c*rgb('e3b8be'),coverage*.67*smooth((101-y)/11)),a.color[3])

for ob in sc.objects:
    part = ob.get('part')
    if not part:
        continue
    mesh = ob.data
    blush = mesh.color_attributes['Blush']
    for v in mesh.vertices:
        x,d,y = abs(v.co.x)*500,v.co.y*500,860-v.co.z*500
        a = blush.data[v.index]
        c,power = Vector(a.color[:3]),a.color[3]
        def fall(u,h,w,r):
            return exp(-((x-u)/w)**2-((y-h)/r)**2)
        if part == 'Face':
            # 아래턱 아래를 들어 올리되 턱끝의 둥근 접선과 입 주변 고리 간격을 유지한다.
            v.co.z += .002*3.55*smooth((d+34)/26)*smooth((y-107)/23)
            v.co.x *= 1-.042*fall(17,119,12,9)
            if d < -16:
                v.co.y += .002*(.57*fall(0,119,7,4)-.56*fall(0,128,7,4))
                c = c.lerp(rgb('ff9591'),.22*fall(20,103,8,3.6))
                c = c.lerp(rgb('c46468'),.39*fall(21,91,7,3))
                c = c.lerp(rgb('f69c8f'),.36*fall(0,108,2.3,1.4))
                c = c.lerp(rgb('fffaf1'),.95*fall(0,105,1.27,1.08))
                c = c.lerp(rgb('d45c67'),.54*fall(0,118.5,5,.85))
                power *= 1-.56*fall(0,118,9,4)
        elif part in ('Oral fissure','Gloss','Cupid'):
            v.co.y += .002*.57*fall(0,119,7,4)
            v.co.z += .00054*smooth(x/5)
            if part == 'Oral fissure':
                c = rgb('73303f').lerp(rgb('ac525b'),.54*fall(0,118,3,2))
        elif part in ('Iris','Pool','Pupil','Limbus'):
            t = sat((y-90.6)/9.4)
            angle = atan2(y-95.3,x-16.25)
            if part == 'Limbus':
                c = rgb('221529').lerp(rgb('87394f'),t**3)
            if part == 'Pupil':
                c = rgb('180f23').lerp(rgb('642546'),t**3)
            if part in ('Iris','Pool'):
                c = rgb('291932').lerp(rgb('a53e68'),smooth((t-.25)*1.8))
                c = c.lerp(rgb('ffbb83'),smooth((t-.56)*2.4))
                c *= 1+(.18*sin(21*angle)+.09*cos(13*angle))*smooth((t-.48)*3)
                c = c.lerp(rgb('776999'),.52*fall(16,92.9,4.7,1))
        elif part == 'Sclera':
            c = c.lerp(rgb('ad8192'),.55*smooth((96-y)/4))
        elif part in ('Outer','Tip','Wing','Lid','Outer lid'):
            c = rgb('231325').lerp(rgb('793544'),.76*smooth((x-21)/8))
        elif part == 'Brow':
            c = rgb('432638').lerp(rgb('995455'),.66*smooth((13-x)/7))
        a.color = (*c,power)
    mesh.update()

# 편집용 고리는 유지하고 렌더에서만 보이던 턱의 단차를 줄인다.
sub = head.modifiers.new('볼과 턱선', 'SUBSURF')
sub.levels = sub.render_levels = 1
skin = head.active_material.copy()
skin.name = 'Maehwa • Petal'
head.active_material = skin
nodes = skin.node_tree.nodes
link = skin.node_tree.links.new
emission = next(n for n in nodes if n.type == 'EMISSION')
edge = nodes.new('ShaderNodeLayerWeight')
ink = nodes.new('ShaderNodeValToRGB')
mul = nodes.new('ShaderNodeMixRGB')
edge.location, ink.location, mul.location = (-600,-450),(-370,-450),(0,-260)
edge.inputs[0].default_value = .5
ink.color_ramp.elements[0].position = .72
ink.color_ramp.elements[0].color = (1,1,1,1)
ink.color_ramp.elements[1].position = .94
ink.color_ramp.elements[1].color = (*rgb('b36b79'),1)
mul.blend_type = 'MULTIPLY'
mul.inputs[0].default_value = 1
link(edge.outputs['Facing'],ink.inputs[0])
link(ink.outputs[0],mul.inputs[2])
link(emission.inputs[0].links[0].from_socket,mul.inputs[1])
link(mul.outputs[0],emission.inputs[0])

# 머리 가닥의 표면 방향으로 얇은 반사띠를 만든다.
mat = next(o.active_material for o in hair.objects if o.name.startswith('Tress')).copy()
mat.name = 'Maehwa • Silk'
for o in hair.objects:
    if o.name.startswith(('Tress','Crown','Bun')):
        o.data.materials[0] = mat
nt = mat.node_tree
em = next(n for n in nt.nodes if n.type == 'EMISSION')
prev = em.inputs[0].links[0].from_socket
geo = nt.nodes.new('ShaderNodeNewGeometry')
sep = nt.nodes.new('ShaderNodeSeparateXYZ')
ramp = nt.nodes.new('ShaderNodeValToRGB')
mix = nt.nodes.new('ShaderNodeMixRGB')
geo.location,sep.location,ramp.location,mix.location = (-620,-680),(-410,-680),(-210,-680),(100,-490)
mix.blend_type = 'ADD'
mix.inputs[2].default_value = (*rgb('95677c'),1)
cr = ramp.color_ramp
cr.elements[0].color = (0,0,0,1)
cr.elements[1].color = (0,0,0,1)
for p,f in [(.14,0),(.25,.13),(.32,.31),(.36,.12),(.44,.05),(.49,.12),(.56,0)]:
    cr.elements.new(p).color = (f,f,f,1)
link = nt.links.new
link(geo.outputs['Normal'],sep.inputs[0])
link(sep.outputs['Z'],ramp.inputs[0])
link(ramp.outputs[0],mix.inputs[0])
link(prev,mix.inputs[1])
link(mix.outputs[0],em.inputs[0])

bm = bmesh.new()
bm.from_object(head,bpy.context.evaluated_depsgraph_get())
bm.faces.ensure_lookup_table()
tree = BVHTree.FromBMesh(bm)
check = dict(vertices=len(bm.verts),nonmanifold=sum(not e.is_manifold for e in bm.edges),
             winding=sum(not e.is_contiguous for e in bm.edges),
             degenerate=sum(f.calc_area()<1e-13 for f in bm.faces),
             intersections=sum(i<j and not set(bm.faces[i].verts).intersection(bm.faces[j].verts)
                               for i,j in tree.overlap(tree)))
bm.free()
print(check,flush=True)
(out/'audit.json').write_text(json.dumps(check,indent=2))
sc.cycles.samples = 24
sc.render.image_settings.color_depth = '8'
sc.cycles.use_denoising = False
def plate(name,angle,combined):
    a = radians(angle)
    target = Vector((0,.028,1.556) if combined else (0,-.004,1.548))
    cam.location = target+Vector((sin(a),-cos(a),0))*4
    cam.rotation_euler = (target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale = .384 if combined else .236
    sc.render.resolution_x = sc.render.resolution_y = 960
    sc.render.filepath = str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True,scene=sc.name)

def save(name):
    sc.render.filepath = '//'+name+'_front.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),copy=True,compress=True)

hair.hide_render = hair.hide_viewport = True
for key,deg in [('left',-45),('right',45),('side',90)]:
    plate('FaceOnly_'+key,deg,False)
plate('FaceOnly_front',0,False)
save('FaceOnly')
hair.hide_render = hair.hide_viewport = False
paint(True)
plate('WithHair_front',0,True)
save('WithHair')
for key,deg in [('left',-45),('right',45),('side',90)]:
    plate('WithHair_'+key,deg,True)

from shutil import copyfile
copyfile(Path(__file__).with_name('Bloom.html'),out/'Compare.html')
for prefix in ('Matched','Beauty'):
    for key in ('front','left','right','side'):
        name = prefix+'_'+key+'.png'
        copyfile(source.parent/name,out/name)
