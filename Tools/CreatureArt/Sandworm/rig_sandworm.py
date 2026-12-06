"""Sandworm.blend에서 리그 및 전투 클립 파생본을 재생성한다."""
import bpy
import math
from pathlib import Path
from mathutils import Vector

out = Path(bpy.data.filepath).parent
assert Path(bpy.data.filepath).name == "Sandworm.blend"
scene = bpy.context.scene
scene.render.fps = 30
meshes = [o for o in scene.objects if o.type == 'MESH']
arm = bpy.data.armatures.new("Sandworm_Skeleton")
rig = bpy.data.objects.new("Sandworm_Rig", arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
root = arm.edit_bones.new("Root")
root.head, root.tail = (0, 0, 0), (0, .3, 0)
names = ["TailTip", "Tail", "HindBody", "MidBody", "FrontBody", "NeckBase", "Neck", "Head"]
ys = [-6, -4.4, -2.8, -1, .8, 2.1, 3.15, 4.35, 5.8]

def center(y):
    t = max(0, min(1, (y+6)/10.55))
    r = .023+1.43*(math.sin(t*math.pi*.64)**1.23)*(.74+.26*t)
    return (1.24*math.sin(2.2*math.pi*t)*(1-t), y, .86*r+.07) if y<4.35 else (0,y,1.42)

parent = root
for i, name in enumerate(names):
    bone = arm.edit_bones.new(name)
    bone.head, bone.tail = center(ys[i]), center(ys[i+1])
    bone.parent = parent
    bone.use_connect = i > 0
    parent = bone
for extra in ("HeadPlates", "Pharynx"):
    bone = arm.edit_bones.new(extra)
    bone.head, bone.tail = (0,4.35,1.42),(0,5.8,1.42)
    if extra=="Pharynx":
        bone.head, bone.tail = (0,5.72,1.42),(0,6.72,1.42)
    bone.parent = parent
bpy.ops.object.mode_set(mode='OBJECT')
mids = [(l+r)/2 for l,r in zip(ys,ys[1:])]

def throat_weight(y):
    # 입술과 치근은 솟은 형태를 유지하고 깊은 인두만 지표 바로 위로 접는다.
    depth = max(0, 5.72-y)
    return min(1, (1-1/(1+1.2*depth))/.72)

for o in meshes:
    matrix = o.matrix_world.copy()
    o.parent = rig
    o.matrix_world = matrix
    groups = [o.vertex_groups.new(name=n) for n in names]
    vertices = o.data.vertices
    if o.name.startswith("Sandworm_Body"):
        throat = o.vertex_groups.new(name="Pharynx")
        inside = {i for poly in o.data.polygons if "Throat" in o.material_slots[poly.material_index].name for i in poly.vertices}
        for v in vertices:
            y = (matrix @ v.co).y
            if v.index in inside or y>4.35:
                weight=throat_weight(y) if v.index in inside else 0
                groups[-1].add([v.index],1-weight,'REPLACE')
                throat.add([v.index],weight,'REPLACE')
                continue
            centers = mids[:-1]+[4.35]
            i = next((i for i in range(7) if y<centers[i+1]),6)
            t = max(0,min(1,(y-centers[i])/(centers[i+1]-centers[i])))
            groups[i].add([v.index],1-t,'REPLACE')
            if t: groups[i+1].add([v.index],t,'REPLACE')
    else:
        y = sum((matrix@v.co).y for v in vertices)/len(vertices)
        i = min(range(8),key=lambda j:abs(y-mids[j])) if o.name.startswith("Scute_") else 7
        group=o.vertex_groups.new(name="HeadPlates") if o.name.startswith("Head_Scute") else groups[i]
        if o.name.startswith(("Dentition_", "Alveolar_")):
            throat=o.vertex_groups.new(name="Pharynx")
            for v in vertices:
                weight=throat_weight((matrix @ v.co).y)
                groups[-1].add([v.index],1-weight,'REPLACE')
                throat.add([v.index],weight,'REPLACE')
        else:
            group.add(list(range(len(vertices))),1,'REPLACE')
    mod = o.modifiers.new("Sandworm skin", 'ARMATURE')
    mod.object = rig

# 각 자세는 지하 깊이, 체절의 굽힘각, 목의 수평 회전을 지정한다.
def pose(depth, angles, side=0):
    return [depth,*angles,side]
hidden = pose(-3.65,[0]*8)
peek = pose(-3.65,[0,0,0,0,4,14,33,37])
coil = pose(-3.65,[0,0,0,-2,3,15,35,38])
contact = pose(-2.5,[0,0,0,2,4,8,11,5])
peak = pose(-2.08,[0,0,1,4,7,12,12,8],-3)
expose = pose(-1.45,[0,0,0,1,6,7,-8,-14],8)
settle = pose(-1.5,[0,0,0,1,5,6,-8,-12],8)
keys = {
"Breach_Tell":[(0,hidden),(6,peek),(13,peek),(18,peek),(23,coil),(27,coil)],
"Breach_Strike":[(0,coil),(3,pose(-2.8,[0,0,0,0,3,14,28,23])),(8,contact),(11,peak),(18,expose)],
"Breach_Recovery":[(0,expose),(7,pose(-1.48,[0,0,0,0,4,8,-9,-14],10)),(18,settle),(28,pose(-1.5,[0,0,0,1,5,6.3,-8,-12],8.4)),(48,settle)],
"Burrow_Dive":[(0,settle),(5,pose(-1.5,[0,0,0,1,5,1,-15,-24],7)),(12,pose(-1.75,[0,1,1,-2,-9,-10,-7,-8],3)),(21,hidden)],
"Hit_Exposed":[(0,settle),(2,pose(-1.5,[0,0,0,1,5,6,-12,-8],16)),(7,settle)],
"Stagger_Exposed":[(0,settle),(5,pose(-1.48,[0,0,0,2,7,10,-18,-17],26)),(12,pose(-1.57,[0,0,0,0,4,7,-10,-14],14)),(20,settle)],
"Death_Exposed":[(0,settle),(8,pose(-1.55,[0,0,0,0,3,2,-11,-17],18)),(18,pose(-1.48,[0,3,-4,1,1,-2,-7,-8],23)),(28,pose(-1.5,[0,0,0,0,1,-2,-7,-8],23)),(33,pose(-1.5,[0,0,0,0,1,-2,-7,-8],23))]}
cycle=[]
for name,start in zip(("Breach_Tell","Breach_Strike","Breach_Recovery","Burrow_Dive"),(0,27,45,93)):
    cycle.extend((start+f,p) for f,p in keys[name] if not cycle or f)
keys["Breach_Cycle"]=cycle
keys["Burrow_Travel"]=[(f,pose(-3.65,[1.2*math.sin(2*math.pi*f/24+i*.83) for i in range(8)])) for f in range(25)]
ad=rig.animation_data_create()
for name,points in keys.items():
    action=bpy.data.actions.new(name)
    ad.action=action
    for f,p in points:
        scene.frame_set(f)
        base=rig.pose.bones["TailTip"]
        base.location=arm.bones["TailTip"].matrix_local.to_3x3().inverted() @ Vector((0,0,p[0]))
        for i,bn in enumerate(names):
            b=rig.pose.bones[bn]
            b.rotation_mode='XYZ'
            b.rotation_euler=(math.radians(p[i+1]),0,math.radians(p[-1])*(.65 if i==6 else .35 if i==7 else 0))
            b.keyframe_insert(data_path="rotation_euler",frame=f)
        phase = f if name in ("Breach_Tell","Breach_Cycle") else f+27 if name=="Breach_Strike" else -1
        strength = 1 if 6 <= phase <= 27 else .55 if phase==30 else 0
        head = rig.pose.bones["Head"]
        head.scale=(1,1-.16*strength,1)
        head.keyframe_insert(data_path="scale",frame=f)
        pulse={6:-.035,13:.035,18:.015,23:-.025,27:-.045,30:-.015}.get(phase,0)
        throat=rig.pose.bones["Pharynx"]
        aperture=1-.16*strength+pulse
        throat.scale=(aperture,1-.72*strength,aperture)
        throat.keyframe_insert(data_path="scale",frame=f)
        for part, shift in (("HeadPlates",-1.85),):
            pb = rig.pose.bones[part]
            pb.location=(0,shift*strength,0)
            pb.keyframe_insert(data_path="location",frame=f)
        if strength:
            bpy.context.view_layer.update()
            mouth = head.matrix @ Vector((0,1.37,0))
            target_z = .57+pulse*.4
            delta = Vector((-mouth.x,5.05-mouth.y,target_z-mouth.z))
            base.location += arm.bones["TailTip"].matrix_local.to_3x3().inverted() @ (delta*strength)
        base.keyframe_insert(data_path="location",frame=f)
    track=ad.nla_tracks.new()
    track.name=name
    strip=track.strips.new(name,0,action)
    strip.name=name
    track.mute=True
ad.action=None
for b in rig.pose.bones: b.matrix_basis.identity()
scene.frame_start, scene.frame_end=0,114
bpy.context.view_layer.update()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/"Sandworm_Rigged.blend"))
for track in ad.nla_tracks: track.mute=False
bpy.ops.export_scene.fbx(filepath=str(out/"Sandworm_Rigged.fbx"),object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP')
