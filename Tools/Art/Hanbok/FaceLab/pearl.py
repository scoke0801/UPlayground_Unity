"""Blender 5.2 백그라운드에서 Silk를 읽고 별도 조형본을 만든다."""
from pathlib import Path
from math import radians,sin,cos
from mathutils import Vector
import bpy,sys,subprocess,json,bmesh
from mathutils.bvhtree import BVHTree
import numpy as np
if not bpy.app.background:raise RuntimeError('백그라운드 전용')
out=Path('ArtSource/Hanbok/FaceLab/Pearl').resolve()
out.mkdir(exist_ok=True)
src=out.parent/'Silk'
bpy.ops.wm.open_mainfile(filepath=str(src/'Maehwa.blend'))
sc=bpy.context.scene
h=sc.objects['MH_Head']
mesh=h.data
keys=mesh.shape_keys.key_blocks
cam=sc.camera
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
tag=args[0] if args else 'Pearl'
quick=tag not in ('Pearl','Silk')
bpy.context.preferences.filepaths.save_version=0
def shot(label,deg,scale=.237,z=1.54925,tilt=0):
    a=radians(deg)
    target=Vector((0,0,z))
    cam.location=target+Vector((sin(a),-cos(a),tilt))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=scale
    sc.render.filepath=str(out/(label+'.png'))
    bpy.ops.render.render(write_still=True,scene=sc.name)
def clay():
    m=bpy.data.materials.new('점토')
    m.use_nodes=True
    nt=m.node_tree
    nt.nodes.clear()
    node=lambda t:nt.nodes.new('ShaderNode'+t)
    normal=node('NewGeometry')
    dot=node('VectorMath');dot.operation='DOT_PRODUCT'
    dot.inputs[1].default_value=(.56,-.55,.62)
    ramp=node('ValToRGB')
    ramp.color_ramp.elements[0].color=(.19,.155,.165,1)
    ramp.color_ramp.elements[1].color=(.94,.863,.784,1)
    emit=node('Emission')
    link=nt.links.new
    link(normal.outputs[1],dot.inputs[0])
    link(dot.outputs[1],ramp.inputs[0])
    link(ramp.outputs[0],emit.inputs[0])
    link(emit.outputs[0],node('OutputMaterial').inputs[0])
    return m
def audit():
    bm=bmesh.new();bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm,geom=list(bm.verts)[8009:14245],context='VERTS')
    bm.faces.ensure_lookup_table()
    tree=BVHTree.FromBMesh(bm)
    hits=[(a,b) for a,b in tree.overlap(tree) if a<b and not set(bm.faces[a].verts).intersection(bm.faces[b].verts)]
    print('cross',len(hits),'open',sum(e.is_boundary for e in bm.edges),flush=True)
    bm.free()
    for k in keys[1:]:
        print(k.name,round(max((a.co-b.co).length for a,b in zip(keys[0].data,k.data)),5))
    return len(hits)
def refine():
    # 원래 두상에만 단면 고리를 추가한다. 눈과 입 부품의 정점 번호는 원본에서 검증한다.
    assert len(mesh.vertices)==14245 and len(keys)==15
    bm=bmesh.new()
    bm.from_mesh(mesh)
    edges=[]
    for e in bm.edges:
        c=(e.verts[0].co+e.verts[1].co)/2
        if max(v.index for v in e.verts)<8009 and abs(c.x)<.022 and c.y<-.062 and 94<860-500*c.z<113:
            edges.append(e)
    bmesh.ops.subdivide_edges(bm,edges=edges,cuts=1,use_grid_fill=True)
    bm.to_mesh(mesh);bm.free()
    mesh.update()
    hair=sc.objects['MH_Hair'].data
    def coords(points):
        p=np.empty(len(points)*3,'f')
        points.foreach_get('co',p)
        return p.reshape(-1,3)
    base=coords(keys[0].data)
    assert np.max(np.abs(base-coords(mesh.vertices)))<1e-5
    raw=''.join(f'{x} {d} {z} {int(8009<=i<14245)}\n' for i,(x,d,z) in enumerate(base))
    raw+=''.join(f'{x} {d} {z} 2\n' for x,d,z in coords(hair.vertices))
    result=subprocess.run([str(Path('output/pearl.exe').resolve())],input=raw,text=True,capture_output=True,check=True)
    p=np.fromstring(result.stdout,sep=' ',dtype='f').reshape(-1,3)
    delta=p[:len(base)]-base
    for key in keys:
        key.data.foreach_set('co',(coords(key.data)+delta).ravel())
    # 입이 열릴 때 입 안쪽 색면과 입술의 빛점이 턱보다 앞으로 나오는 현상을 보정한다.
    for k in keys[1:]:
        opening=max(0.,(keys[0].data[13705].co.z-k.data[13705].co.z)*500)
        weight=min(1.,opening/3.74)
        for i in range(13485,13745):
            y=860-500*k.data[i].co.z
            k.data[i].co.y+=weight*(.00415 if i>=13705 else .00091+.00029*(y-118))
        for v in k.data[:8009]:
            x,d,z=v.co
            if d<-.064 and abs(x)<.018:
                v.co.y-=weight*.00155*np.exp(-((860-500*z-120.75)/1.35)**2-(x/.011)**2)
    mesh.vertices.foreach_set('co',p[:len(base)].ravel())
    hair.vertices.foreach_set('co',p[len(base):].ravel())
    mesh.update();hair.update()
    bpy.context.view_layer.update()
    print('mesh',len(mesh.vertices),len(mesh.loop_triangles),len(keys))
if tag!='Silk':refine()
hits=audit()
if tag=='Pearl':
    import shutil
    assert hits==0
    sc.name='Maehwa Pearl'
    sc.render.filepath='//Pearl_Hair90.png'
    rig=next(o for o in sc.objects if o.type=='ARMATURE')
    packed=[o for o in sc.objects if o.type=='MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for ob in packed+[rig]:ob.select_set(True)
    bpy.context.view_layer.objects.active=rig
    for path in src.glob('Silk_*.png'):shutil.copyfile(path,out/path.name)
    for im in bpy.data.images:
        if (out/Path(im.filepath).name).is_file():im.filepath=str(out/Path(im.filepath).name)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Maehwa.blend'),compress=True)

sc.render.resolution_x=sc.render.resolution_y=660 if quick else 1000
sc.cycles.samples=4 if quick else 12
hair=sc.objects['MH_Hair']
hair.hide_render=True
orig=h.active_material
h.active_material=clay()
for deg in ([42,90] if quick else [0,45,90,-90,75,60,-45]):
    shot(tag+'_Clay'+str(deg),deg)
h.active_material=orig
for deg in ([0,45,90,75] if quick else [0,45,-45,90,60,75,-90]):
    shot(tag+'_Face'+str(deg),deg)
hair.hide_render=False
for deg in ([0,45,90,75] if quick else [0,45,-45,90,60,75,-90]):
    shot(tag+'_Hair'+str(deg),deg)
if tag!='Silk':
    for name,expr,ang in [('Blink',['Blink_Left','Blink_Right'],75),('Smile',['Smile'],45),('Open',['A'],90),('Talk',['A'],0),('Speech',['A'],75),('Vowel',['O'],45)]:
        for k in keys[1:]:k.value=float(k.name in expr)
        shot(tag+'_'+name,ang)
def report(ob):
    mesh=ob.data
    return dict(vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),
        uv=len(mesh.uv_layers),materials=[m.name for m in mesh.materials],
        weights=sum(abs(sum(g.weight for g in v.groups)-1)>.001 for v in mesh.vertices),
        keys=[k.name for k in mesh.shape_keys.key_blocks] if mesh.shape_keys else [])
if tag=='Pearl':
    stats={o.name:report(o) for o in packed}
    assert len(stats)==4 and all(r['uv']==1 and not r['weights'] for r in stats.values())
    bpy.ops.wm.open_mainfile(filepath=str(out/'Maehwa.blend'))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    for name in ['Silk_Garment','Silk_Portrait']:
        m=bpy.data.materials[name]
        image=bpy.data.images.load(str(out/(name+'.png')),check_existing=False)
        nt=m.node_tree
        nt.nodes.clear()
        tx=nt.nodes.new('ShaderNodeTexImage');tx.image=image
        bs=nt.nodes.new('ShaderNodeBsdfPrincipled')
        bs.inputs['Roughness'].default_value=.78
        nt.links.new(tx.outputs[0],bs.inputs['Base Color'])
        nt.links.new(bs.outputs[0],nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    bpy.ops.export_scene.fbx(filepath=str(out/'Maehwa.fbx'),use_selection=True,
        axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,
        use_mesh_modifiers=False,path_mode='RELATIVE',apply_scale_options='FBX_SCALE_UNITS')
    (out/'audit.json').write_text(json.dumps(dict(bones=len(rig.data.bones),meshes=stats,skin_intersections=hits),indent=2))

    shutil.copyfile(Path(__file__).with_name('Pearl.html'),out/'Compare.html')
