"""네 회랑 끝 이음부, 하늘과 실내 양방향, 필드 진입선 및 지붕 외곽 단면 검사."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).parent
scene=bpy.data.scenes[sorted(s.name for s in bpy.data.scenes if s.name.startswith('SealVaults_Assembly'))[-1]]
offsets={'Library':(0,-36,0),'Vestibule':(40,0,0),'Crypt':(0,28,0),'Gallery':(-32,0,0)}
trees={}
for o in scene.objects:
    name=o.name.split('.')[0].removeprefix('Vault_')
    offset=Vector(offsets.get(name.split('_')[-1],(0,0,0)))
    trees[name]=BVHTree.FromPolygons([v.co+offset for v in o.data.vertices],[p.vertices[:] for p in o.data.polygons],all_triangles=True)
jobs={'North':((0,1),'Library',60,-7,13,33,51),'West':((-1,0),'Vestibule',64,-14,7,33,55),'East':((1,0),'Gallery',56,-7,7,32,48),'South':((0,-1),'Crypt',52,-6.5,6.5,31,45)}
def point(a,b,c):
    return (-a*abs(ez)-b*ex,-a*abs(ex)-b*ez,c)
checks={}
def check_roof(name,umin,umax,vmin,vmax):
    floor=trees['Floor_'+name]
    roof=trees['Roof_'+name]
    n=0
    walls=trees['Wall_'+name]
    sealed_by_lintel=[]
    unsealed=[]
    misses=[]
    wrong=[]
    minY=999
    for i in range(int(umin*4),int(umax*4)):
        for j in range(int(vmin*4),int(vmax*4)):
            x,z=(i+.345)*.25,(j+.789)*.25
            if floor.ray_cast((x,z,2),(0,0,-1),4)[0] is None:continue
            n+=1
            top=roof.ray_cast((x,z,40),(0,0,-1),40)
            bottom=roof.ray_cast((x,z,1.8),(0,0,1),40)
            if not top[0] or not bottom[0]:
                misses.append([x,z])
                lintel=walls.ray_cast((x,z,40),(0,0,-1),40)
                if lintel[0] and lintel[0][2]>=6 and lintel[1][2]>0:sealed_by_lintel.append([x,z])
                else:unsealed.append([x,z])
            elif top[1][2]<0 or bottom[1][2]>0:wrong.append([x,z])
            if bottom[0]:minY=min(minY,bottom[0][2])
    return dict(samples=n,roof_only_miss=len(misses),sealed_by_lintel=len(sealed_by_lintel),unsealed=len(unsealed),reversed=len(wrong),examples=(unsealed+wrong)[:4],lowest=round(minY,3))
for corridor,((ex,ez),sat,end,low,high,start,finish) in jobs.items():
    blockers=[tree for k,tree in trees.items() if k.startswith(('Wall_','Roof_','Decor_')) and k.split('_')[-1] in (sat,'Sanctum',corridor)]
    floor_hits=[]
    blocked=[]
    for x in (-2.95,-2,0,2,2.95):
        for h in (.16,1.8,5.97):
            if any(tree.ray_cast(point(x,18,h),point(0,1,0),end+24+1-18)[0] for tree in blockers):
                blocked.append((x,h))
        for d in [23.99,24.01,end-.01,end+.01]:
            rr=[tree.ray_cast(point(x,d,1),(0,0,-1),2) for key,tree in trees.items() if key.startswith('Floor_')]
            if not any(hit[0] and abs(hit[0][2])<.0001 for hit in rr):floor_hits.append((x,d))
    ab=point(-21,23,0)
    cd=point(21,end+1,0)
    vv=check_roof(corridor,min(ab[0],cd[0]),max(ab[0],cd[0]),min(ab[1],cd[1]),max(ab[1],cd[1]))
    vv['blocked']=blocked
    vv['floor_hits']=floor_hits
    checks[corridor]=vv
    ab=point(-31,end,0)
    cd=point(31,end+25,0)
    checks[sat]=check_roof(sat,min(ab[0],cd[0]),max(ab[0],cd[0]),min(ab[1],cd[1]),max(ab[1],cd[1]))
checks['Sanctum']=check_roof('Sanctum',-24,24,-24,24)
(ROOT/'Audit.json').write_text(json.dumps(checks,indent=2),encoding='utf-8')
result=checks
