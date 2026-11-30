"""저장한 FBX를 별도 씬에서 열고 가까운 석재와 원거리 기둥을 촬영한다."""
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector


def run(project):
    root=Path(project)
    output=root/"Tools/RiverBasinWorld/WaterkeeperPuzzle/Export"
    evidence=root/"docs/work-status/river-basin-puzzle-evidence"
    scene=bpy.data.scenes.new("Waterkeeper exported mesh review")
    window=bpy.context.window
    previous=window.scene
    window.scene=scene
    try:
        source=bpy.data.scenes["Waterkeeper stonework"]
        objects={}
        audit={}
        for path in sorted(output.glob("*.fbx")):
            bpy.ops.import_scene.fbx(filepath=str(path))
            obj=bpy.context.selected_objects[0]
            key=path.stem[3:]
            objects[key]=obj
            bm=bmesh.new()
            bm.from_mesh(obj.data)
            loose=sum(not e.is_manifold for e in bm.edges)
            bm.free()
            assert loose==0 and obj.data.uv_layers.active
            refs=[n.image.filepath for n in obj.data.materials[0].node_tree.nodes
                  if n.type=="TEX_IMAGE" and n.image]
            audit[key]={"tris":len(obj.data.polygons),"uv":len(obj.data.uv_layers),
                        "open_edges":loose,"fbx_images":refs}
            # Blender의 원본 노멀 강도와 거칠기를 똑같이 쓰는 조명 검수.
            obj.data.materials[0]=source.objects[path.stem].data.materials[0]
        objects["WaterBand"].location.z=1.47
        paths=[("SteleA",-3.5),("SteleB",-2.2),("SteleC",-.9),("Record",.85),
               ("Cover",3),("LowTablet",-2.65),("Refuge",-.5),("Rubble",1.3)]
        for key,x in paths:
            objects[key].location=(x,-3.0 if key in ("LowTablet","Refuge","Rubble") else 0,0)
        scene.render.engine="CYCLES"
        scene.cycles.samples=8
        scene.cycles.use_denoising=True
        scene.world=bpy.data.worlds.new("Waterkeeper review light")
        scene.world.use_nodes=True
        bg=next(n for n in scene.world.node_tree.nodes if n.type=="BACKGROUND")
        bg.inputs[0].default_value=(.30,.36,.42,1)
        bg.inputs[1].default_value=.38
        data=bpy.data.lights.new("Waterkeeper grazing sun","SUN")
        sun=bpy.data.objects.new(data.name,data)
        scene.collection.objects.link(sun)
        data.energy=3
        data.angle=.18
        sun.rotation_euler=Vector((.8,.45,-.80)).to_track_quat("-Z","Y").to_euler()
        camdat=bpy.data.cameras.new("Waterkeeper review camera")
        cam=bpy.data.objects.new(camdat.name,camdat)
        scene.collection.objects.link(cam)
        scene.camera=cam
        camdat.type="ORTHO"
        scene.render.resolution_percentage=100
        def shot(name,active,eye,target,scale,w,h):
            for key,obj in objects.items():
                obj.hide_render=key not in active
            cam.location=eye
            cam.rotation_euler=(Vector(target)-cam.location).to_track_quat("-Z","Y").to_euler()
            camdat.ortho_scale=scale
            scene.render.resolution_x=w
            scene.render.resolution_y=h
            scene.render.filepath=str(evidence/("waterkeeper-blender-"+name+".png"))
            bpy.ops.render.render(write_still=True,scene=scene.name)
        shot("pillar",{"Pillar","WaterBand"},(8,-20,10.3),(0,0,5.75),14.3,640,840)
        shot("stones",set(objects)-{"Pillar","WaterBand"},(1,-18,10),(0,-1.25,.61),9.2,1100,600)
        return audit
    finally:
        window.scene=previous
