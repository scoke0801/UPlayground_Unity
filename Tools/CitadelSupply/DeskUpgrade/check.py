# 빈 start.blend에서 실행한다. 원본의 월드 변환 및 크기, 추가 재질과 UV를 FBX에서 확인한다.
import bpy, json
from pathlib import Path
from mathutils import Vector as V

src=Path(__file__).resolve().parent
art=src.parents[2]/'Assets/Art'
out=art/'CitadelDeskUpgrade'
s=bpy.context.scene
assert not s.objects
report={}
for name in ('WatchGarden','MarketArcade'):
    bpy.ops.import_scene.fbx(filepath=str(out/(name+'.fbx')),use_image_search=False)
    for level in (0,1):
        label=f'VIS_{name}_LOD{level}'
        ob=s.objects[label]
        mesh=ob.data
        uv=mesh.uv_layers.active.data
        assert [m.name.split('.')[0] for m in mesh.materials]==['Supply','Desk']
        flat=0
        for t in mesh.loop_triangles:
            a,b,c=[V(uv[i].uv) for i in t.loops]
            flat+=abs((b-a).cross(c-a))<1e-10
        report[label]=dict(flat=flat,new=len(mesh.loop_triangles))
        assert flat==0,(label,flat)
        for mat,tex in zip(mesh.materials,(src.parent/'export/Supply.png',out/'Desk.png')):
            ns=mat.node_tree
            node=ns.nodes.new('ShaderNodeTexImage')
            node.image=bpy.data.images.load(str(tex),check_existing=True)
            shader=ns.nodes.get('Principled BSDF')
            ns.links.new(node.outputs[0],shader.inputs['Base Color'])
            shader.inputs['Roughness'].default_value=.75
            mat.use_backface_culling=True
    bpy.ops.import_scene.fbx(filepath=str(art/'CitadelDistricts'/(name+'.fbx')),use_image_search=False)
    for level in (0,1):
        label=f'VIS_{name}_LOD{level}'
        new,old=s.objects[label],s.objects[label+'.001']
        report[label]['old']=len(old.data.loop_triangles)
        assert (old.dimensions-new.dimensions).length<.001
        assert old.matrix_world==new.matrix_world
        # 야전도 및 포목상 진열 구역 바깥의 정점 집합은 원본 그대로여야 한다.
        def outer(ob):
            pts=[]
            for vert in ob.data.vertices:
                x,y,z=ob.matrix_world@vert.co
                if name=='WatchGarden':
                    if -2.115<x<-.775 and -.8<y<.28 and 1.0549<z<1.27: continue
                else:
                    # 교체 전 208mm 띠가 상판보다 6mm 낮게 들어가 있었다.
                    if 1.1<x<3.05 and -.82<y<-.07 and 1.0359<z<2.2: continue
                pts.append((round(x,4),round(y,4),round(z,4)))
            return set(pts)
        diff=outer(new)^outer(old)
        assert not diff,(label,len(diff),list(diff)[:5])
print(report,flush=True)
s.render.engine='CYCLES'
s.cycles.samples=4
s.cycles.use_denoising=True
s.render.resolution_percentage=100
s.render.resolution_x=800
s.render.resolution_y=560
s.render.image_settings.file_format='JPEG'
s.render.image_settings.quality=91
s.world=bpy.data.worlds.new('환경광')
s.world.color=(.62,.62,.62)
s.camera=cam=bpy.data.objects.new('검토',bpy.data.cameras.new('검토'))
s.collection.objects.link(cam)
light=bpy.data.objects.new('측광',bpy.data.lights.new('측광','AREA'))
s.collection.objects.link(light)
light.data.shape='DISK'
light.data.size=1.5
light.data.energy=52
for name,focus,eyes in [
    ('WatchGarden',(-1.436,-.267,1.09),[(.4,-1.1,1.12),(.97,.56,.56)]),
    ('MarketArcade',(2.072,-.455,1.6),[(.64,-1.62,.55),(-1.46,-1.13,.45)])]:
    for ob in s.objects:
        if ob.type=='MESH':ob.hide_render=ob.name!=f'VIS_{name}_LOD0'
    for i,eye in enumerate(eyes):
        for ob,delta in ((cam,eye),(light,(.52,-1.01,.96))):
            ob.location=V(focus)+V(delta)
            ob.rotation_euler=(-V(delta)).to_track_quat('-Z','Y').to_euler()
        cam.data.lens=36 if name=='WatchGarden' else 27
        s.render.filepath=str(src/(name+str(i)+'.jpg'))
        bpy.ops.render.render(write_still=True)
