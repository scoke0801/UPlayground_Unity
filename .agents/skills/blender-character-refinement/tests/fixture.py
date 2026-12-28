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
bpy.ops.wm.save_as_mainfile(filepath=str(Path(sys.argv[-1]).resolve()))
