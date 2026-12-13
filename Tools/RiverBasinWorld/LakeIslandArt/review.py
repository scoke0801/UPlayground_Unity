"""제작 씬의 정면·측면·상단·접근 시점, 통로와 메시 속성을 기록한다."""
from pathlib import Path
import json
import math
import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def run(scene,root):
    old=bpy.context.window.scene
    bpy.context.window.scene=scene
    root=Path(root)
    dest=root/"Review"
    dest.mkdir(exist_ok=True)
    obs=[o for o in scene.objects if o.type=='MESH']
    cam=bpy.data.cameras.new("LakeReview")
    eye=bpy.data.objects.new("LakeReview",cam)
    scene.collection.objects.link(eye)
    scene.camera=eye
    try:
        scene.render.engine="CYCLES"
        scene.cycles.samples=3
        scene.cycles.use_denoising=True
        scene.render.resolution_x=520
        scene.render.resolution_y=390
        scene.render.resolution_percentage=100
        world=bpy.data.worlds.new("LakeReviewSky")
        scene.world=world
        world.use_nodes=True
        bg=next(n for n in world.node_tree.nodes if n.type=="BACKGROUND")
        bg.inputs[0].default_value=(.54,.63,.7,1)
        bg.inputs[1].default_value=.68
        sun=bpy.data.lights.new("LakeMorning","SUN")
        sun.energy=3.0
        sun.angle=math.radians(16)
        sunlight=bpy.data.objects.new("LakeMorning",sun)
        scene.collection.objects.link(sunlight)
        sunlight.rotation_euler=Vector((.65,.72,-1.2)).to_track_quat('-Z','Y').to_euler()
        report={}
        for ob in obs:
            bm=bmesh.new()
            bm.from_mesh(ob.data)
            bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
            bm.to_mesh(ob.data)
            ob.data.update()
            bm.free()
            ob.data.calc_loop_triangles()
            ob.data.calc_tangents()
            m=ob.data
            report[ob.name]=dict(tris=len(m.loop_triangles),size=list(ob.dimensions),uv=m.uv_layers.active.name,zero_area=sum(f.area<1.e-10 for f in m.polygons),materials=[slot.name for slot in m.materials])
        cave=next(o for o in obs if o.name=="CaveRidge")
        bvh=BVHTree.FromPolygons([v.co for v in cave.data.vertices],[list(p.vertices) for p in cave.data.polygons])
        rays=[(x*.10,z*.10) for x in range(-10,11) for z in range(1,23)]
        report["CaveClearance"]=dict(width=2,height=2.2,rays=len(rays),hits=sum(bvh.ray_cast(Vector((x,-5,z)),Vector((0,1,0)),10)[0] is not None for x,z in rays))
        for ob in [o for o in obs if not o.parent]:
            for other in obs: other.hide_render=bool(other!=ob and other.parent!=ob)
            bpy.ops.object.select_all(action='DESELECT')
            ob.select_set(True)
            bpy.context.view_layer.objects.active=ob
            for child in ob.children: child.select_set(True)
            bpy.ops.export_scene.fbx(filepath=str(root/"Export"/(ob.name+".fbx")),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=True,add_leaf_bones=False,path_mode='RELATIVE',bake_anim=False)
            cam.type='ORTHO'
            aim=Vector((0,0,ob.dimensions.z*.48))
            for label,direction,scale in [("Front",(.34,-1,.32),1.21),("Side",(1,-.15,.22),1.28),("High",(.12,-.72,1.11),1.24),("Detail",(-.18,-1,.12),.66)]:
                eye.location=aim+Vector(direction).normalized()*20
                eye.rotation_euler=(aim-eye.location).to_track_quat('-Z','Y').to_euler()
                cam.ortho_scale=max(ob.dimensions.x,ob.dimensions.y,ob.dimensions.z*1.3)*scale
                scene.render.filepath=str(dest/(ob.name+"_"+label+".png"))
                bpy.ops.render.render(write_still=True,scene=scene.name)
        (dest/"MeshAudit.json").write_text(json.dumps(report,indent=2),encoding='utf8')
        return report
    finally:
        for ob in obs: ob.hide_render=False
        bpy.context.window.scene=old
