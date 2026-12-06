"""근접 제작본의 현관과 실내, 가판과 염색대 제작 확인용 화면."""
from pathlib import Path
import bpy
from mathutils import Vector


def capture():
    scene=bpy.context.scene
    scene.render.engine="CYCLES"
    scene.cycles.samples=4
    scene.cycles.use_denoising=True
    scene.render.resolution_x=720
    scene.render.resolution_y=540
    scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new("ReviewSky")
    scene.world.use_nodes=True
    scene.world.node_tree.nodes.get("Background").inputs[0].default_value=(.64,.68,.73,1)
    bpy.ops.object.light_add(type="AREA",location=(-3.3,5.4,8))
    light=bpy.context.object
    light.rotation_euler=(Vector((0,0,2))-light.location).to_track_quat("-Z","Y").to_euler()
    light.data.energy=1350
    light.data.shape="DISK"
    light.data.size=5
    bpy.ops.object.camera_add()
    camera=bpy.context.object
    scene.camera=camera
    camera.data.lens=31
    for name,show,position,target in [
        ("entry",("Hall","Dwelling"),(2.85,8.1,2.12),(0,1.5,2.15)),
        ("side",("Hall","Dwelling"),(6.4,2.2,2.05),(2,-.22,2.1)),
        ("gable",("Hall",),(3.15,10.4,3.20),(0,3.65,5.30)),
        ("interior",("Hall","Dwelling"),(-.9,1.65,1.61),(.9,-2.35,1.68)),
        ("market",("Market",),(3.8,-5.3,2.15),(0,-.5,1.46)),
        ("dye",("Dye",),(3.15,-5,2.07),(.05,0,1.46))]:
        for obj in scene.objects:
            if obj.type=="MESH":
                obj.hide_render=obj.name not in ["SM_RBElf_"+k+"_LOD0" for k in show]
                if not obj.hide_render:
                    obj.location.x=0
        camera.location=position
        camera.rotation_euler=(Vector(target)-camera.location).to_track_quat("-Z","Y").to_euler()
        scene.render.filepath=str(Path(bpy.data.filepath).parent/("blender-"+name+".jpg"))
        scene.render.image_settings.file_format="JPEG"
        bpy.ops.render.render(write_still=True)
    return True
