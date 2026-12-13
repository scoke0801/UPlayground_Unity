"""기존 도르래와 수조 바퀴의 살에 손을 바꿔 잡을 수 있는 황동 손잡이를 돌출시킨다."""
from pathlib import Path
import bpy, bmesh
from math import sin, cos, tau
from mathutils import Vector
folder=Path(__file__).parent
scene=bpy.data.scenes.new("CloudspireGripWorkshop")
# 승강기 원본과 같은 단면·UV 생성 함수를 공유한다.
source=(folder.parent/"LowerWorks"/"build_lower_works.py").read_text(encoding="utf-8")
materials=[bpy.data.materials.get("TowerBronze") or bpy.data.materials.new("TowerBronze")]
bronze=0
verts,faces,slots=[],[],[]
exec(source[source.index("def sweep("):source.index("    return obj\n",source.index("def finish("))+len("    return obj\n")])
for lift in (False,True):
    hub=(0,0,0)
    profile=[(.31,-.06),(.41,-.06),(.44,-.025),(.44,.035),(.39,.075),(.31,.075)] if lift else [(.48+.058*cos(tau*i/10),.058*sin(tau*i/10)) for i in range(10)]
    annulus(hub,(0,1,0),profile,bronze,36 if lift else 32)
    beam((0,-.10 if lift else -.12,0),(0,.10,0),.12 if lift else .15,bronze,20)
    for i in range(4):
        a=tau*i/4
        r=.265 if lift else .215
        length=.36 if lift else .48
        beam(hub,(length*cos(a),0,length*sin(a)),.052 if lift else .04,bronze)
        # 손잡이 양쪽에 낮은 턱을 두고 끝단을 둥글게 깎는다.
        points=[(0,.042),(.042,.048),(.061,.048),(.071,.034),(.11,.029),(.195,.03),(.201,.038),(.215,.038),(.223,.031),(.227,.023)]
        sweep([[(r*cos(a)+w*cos(tau*j/12),-h,r*sin(a)+w*sin(tau*j/12)) for j in range(12)] for h,w in points],bronze)
    obj=finish("LiftGrip" if lift else "ValveGrip")
    print(obj.name,len(obj.data.vertices),len(obj.data.polygons),len(obj.data.uv_layers))
with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
    bpy.ops.export_scene.fbx(filepath=str(folder.parents[3]/"Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower"/"CloudspireGrips.fbx"),use_selection=False,object_types={"MESH"},use_mesh_modifiers=False,add_leaf_bones=False,axis_forward="-Z",axis_up="Y",bake_anim=False)
bpy.data.libraries.write(str(folder/"CloudspireGrips.blend"),{scene},fake_user=True,compress=True)
