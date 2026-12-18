"""매화와 구매 얼굴의 정사영 스튜디오. 백그라운드 프로세스에서만 사용한다."""
import bpy,sys,json,os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import radians,sin,cos
from pathlib import Path
import numpy as np
assert bpy.app.background
out=Path('ArtSource/Hanbok/FaceLab/Dew').resolve()
out.mkdir(exist_ok=True)
refs={'Nenmir':'Nenmir/FBX/MB_Nenmir.fbx','Bokusei':'ROKO SHOP/Bokusei/00_FBX/Bokusei.fbx','Hichi':'Hichi/FBX/Hichi.fbx'}
angles=[0,45,75,90,60,-90,-75,-60,-45,30,-30,'up','down']
def configure(sc):
    sc.render.engine='CYCLES'
    sc.cycles.transparent_max_bounces=64
    sc.cycles.use_adaptive_sampling=False
    sc.cycles.use_denoising=False
    backend=os.environ.get('DEW_DEVICE')
    if not backend:return
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type=backend
    prefs.refresh_devices()
    assert any(d.type==backend for d in prefs.devices),backend
    for d in prefs.devices:d.use=d.type==backend
    sc.cycles.device='GPU'
def camera(cam,low,H,deg):
    az,elev=(25,24) if deg=='up' else ((25,-22) if deg=='down' else (deg,0))
    a,b=radians(az),radians(elev)
    target=Vector((0,-H*.02,low+H*.48))
    cam.location=target+Vector((sin(a)*cos(b),-cos(a)*cos(b),sin(b)))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=H*1.24
def material(name,source=None,mask=None,clay=False):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nt=m.node_tree
    nt.nodes.clear()
    link=nt.links.new
    def node(t):return nt.nodes.new('ShaderNode'+t)
    def texture(path):
        n=node('TexImage')
        n.image=bpy.data.images.load(str(path),check_existing=True)
        return n
    em=node('Emission')
    if clay:
        geom=node('NewGeometry')
        dot=node('VectorMath');dot.operation='DOT_PRODUCT'
        dot.inputs[1].default_value=(.48,-.62,.62)
        link(geom.outputs['Normal'],dot.inputs[0])
        ramp=node('ValToRGB')
        for v,c in [(0,.32),(1,.88)]:
            ramp.color_ramp.elements[v].color=(c,c,c,1)
        link(dot.outputs['Value'],ramp.inputs[0])
        ao=node('AmbientOcclusion');ao.samples=4;ao.inputs['Distance'].default_value=.012
        link(ramp.outputs[0],ao.inputs[0])
        link(ao.outputs[0],em.inputs[0])
    else:link(texture(source).outputs[0],em.inputs[0])
    color=em.outputs[0]
    if mask:
        mix=node('MixShader')
        link(texture(source).outputs[1] if mask==True else texture(mask).outputs[0],mix.inputs[0])
        link(node('BsdfTransparent').outputs[0],mix.inputs[1]);link(color,mix.inputs[2])
        color=mix.outputs[0]
    link(color,node('OutputMaterial').inputs[0])
    return m
def load(name):
    if name in refs:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path=Path('Assets/ExternalAssets/Character',refs[name]).resolve()
        root=path.parent.parent
        assert 'FINISHED' in bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
        sc=bpy.context.scene
        h=sc.objects['hichi_face' if name=='Hichi' else 'Body']
        hair=[o for o in sc.objects if o.type=='MESH' and 'hair' in o.name.lower()]
        for o in sc.objects:
            if o.type=='MESH':o.hide_render=o!=h
        bpy.ops.object.camera_add()
        sc.camera=bpy.context.object
        info=[]
        for o in [h]+hair:
            for slot in o.material_slots:
                old=slot.material.name
                if name=='Hichi':
                    src=next(root.rglob('face_BaseColor.png' if o==h else 'HICHI_hair_BaseColor.png'))
                    mask=old.endswith('_op') or old.endswith('_FS')
                else:
                    typ='Hair' if o!=h else 'FaceParts' if 'Parts' in old else 'Face'
                    def find(t):return next(p for p in root.rglob('Tx_'+name+'_'+t+'.*') if p.suffix in ('.png','.tga'))
                    src=find(typ)
                    mask=find(typ+'_Opacity') if typ!='Face' else None
                slot.material=material(old,src,mask)
                if o==h:info.append((src,mask))
    else:
        file=out.parent/name/'Maehwa.blend' if name in ('Pearl','Dew') else Path('output/dew',name+'.blend').resolve()
        assert 'FINISHED' in bpy.ops.wm.open_mainfile(filepath=str(file))
        sc=bpy.context.scene
        h=sc.objects['MH_Head'];hair=[sc.objects['MH_Hair']]
        info=[(None,None)]
        for o in sc.objects:
            if o.type=='MESH' and o!=h:o.hide_render=True
    bpy.context.view_layer.update()
    vs=np.array([h.matrix_world@v.co for v in h.data.vertices])
    low=vs[:,2].min();H=vs[:,2].max()-low
    sc.world=bpy.data.worlds.new('Studio');sc.world.color=(.137,.144,.17)
    configure(sc)
    sc.view_settings.view_transform='Standard'
    sc.render.resolution_percentage=100
    sc.render.film_transparent=False
    sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGB'
    sc.render.use_persistent_data=True
    return sc,h,hair,info,vs,low,H
def sections(name,h,vs,low,H):
    pts=(vs-[0,0,low])*1000/H
    faces=[list(f.vertices) for f in h.data.polygons if (f.material_index==0 or (name=="Hichi" and f.material_index==1)) and (name in refs or min(f.vertices)<8009 or min(f.vertices)>=14245)]
    tree=BVHTree.FromPolygons(pts,faces)
    rows=[]
    for z in range(1,791):
        row=[]
        for x in (0,25,50,75,100,150,200,250,300,350,375,400):
            p=tree.ray_cast((x,-1000,z),(0,1,0))[0]
            row.append(round(-p.y,3) if p else None)
        rows.append(row)
    result=dict(height_mm=round(H*1000,3),chin_mm=round(low*1000,3),x=[0,25,50,75,100,150,200,250,300,350,375,400],z0=1,depth=rows)
    destination=Path('output/dew') if name.startswith('trial') else out
    (destination/(name+'.json')).write_text(json.dumps(result,default=float))
def render(name,size=1440,test=False):
    sc,h,hair,info,vs,low,H=load(name)
    sections(name,h,vs,low,H)
    orig=[s.material for s in h.material_slots]
    sc.render.resolution_x=sc.render.resolution_y=size
    dst=Path('output/dew').resolve() if test else out
    for style in ['Clay','Face','Hair']:
        if 'Dew Line' in h.modifiers:h.modifiers['Dew Line'].show_render=style!='Clay'
        if style=='Clay':
            # 클레이에서는 사용자가 지정한 노멀을 제거하고 실제 면의 평활 노멀을 사용한다.
            backup=h.data
            h.data=backup.copy()
            if h.data.has_custom_normals:
                bpy.context.view_layer.objects.active=h
                bpy.ops.mesh.customdata_custom_splitnormals_clear()
            for slot,(src,mask) in zip(h.material_slots,info):slot.material=material('Clay',src,mask,True)
        else:
            h.data=backup
            for slot,m in zip(h.material_slots,orig):slot.material=m
        for o in hair:o.hide_render=style!='Hair'
        sc.cycles.samples=4 if test else (16 if style=='Clay' else 24)
        for angle in ([0,45,75,90] if test else angles):
            file=dst/f'{name}_{style}{angle}.png'
            if file.exists() and name in refs.keys()|{'Pearl'}:continue
            camera(sc.camera,low,H,angle)
            sc.render.filepath=str(file)
            assert 'FINISHED' in bpy.ops.render.render(write_still=True,scene=sc.name)
if __name__=='__main__':
    for label in sys.argv[sys.argv.index('--')+1:]:
        render(label,680 if label.startswith('trial') else 1440,label.startswith('trial'))
