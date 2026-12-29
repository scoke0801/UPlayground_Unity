import bpy, sys
from pathlib import Path

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=0.65)
face = bpy.context.object
face.name = "Face"
face.data.materials.append(bpy.data.materials.new("Skin"))
face.shape_key_add(name="Basis")
face.shape_key_add(name="Blink").data[0].co.z -= 0.01
group = face.vertex_groups.new(name="Bone")
group.add(list(range(len(face.data.vertices))), 1, "REPLACE")
bpy.ops.object.armature_add()
rig = bpy.context.object
mod = face.modifiers.new("Rig", "ARMATURE")
mod.object = rig
for name, pos, rad in [
    ("Lip", (0, -0.65, -0.18), 0.125),
    ("Hair", (0, 0.1, 0.56), 0.35),
]:
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=16, ring_count=8, radius=rad, location=pos
    )
    bpy.context.object.name = name
# 안와 부모의 비균일 배율과 자식 안구 회전이 함께 있을 때의 투영을 검사한다.
bpy.ops.object.empty_add(location=(0.2, -0.6, 0.1))
socket = bpy.context.object
socket.scale = (1.6, 0.7, 1)
eye = bpy.data.meshes.new("Eye")
eye.from_pydata([(0.08, 0, 0), (0, 0, 0.04), (0, 0, -0.04)], [], [(0, 1, 2)])
obj = bpy.data.objects.new("Eye", eye)
bpy.context.scene.collection.objects.link(obj)
obj.parent = socket
obj.rotation_euler.z = 0.6
bpy.ops.wm.save_as_mainfile(filepath=str(Path(sys.argv[-1]).resolve()))
