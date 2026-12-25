"""실제 메시의 연결 성분별 범위를 기록해 침구와 그릇의 지지면을 대조한다."""
from pathlib import Path
import bpy,json
src=Path(__file__).resolve().parent
world=src.parents[2]/'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring'
report={}
for path in [*(world/'StonegateTown/SpacePass').glob('*.fbx'),*(world/'CentralDistricts').glob('CentralDistricts*.fbx')]:
    scene=bpy.data.scenes.new(path.stem)
    bpy.context.window.scene=scene
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    for ob in scene.objects:
        if ob.type!='MESH' or 'Roof' in ob.name:continue
        if 'Clay' in ob.name or 'Linen' in ob.name: print(ob.name,ob.data.name,*(tuple(row) for row in ob.matrix_world))
        pts=[ob.matrix_world@p.co for p in ob.data.vertices]
        adj=[set() for _ in pts]
        unique={}
        for i,p in enumerate(pts):
            j=unique.setdefault(tuple(round(t,5) for t in p),i)
            adj[i].add(j)
            adj[j].add(i)
        for e in ob.data.edges:
            i,j=e.vertices
            adj[i].add(j)
            adj[j].add(i)
        groups=[]
        seen=set()
        for i in range(len(pts)):
            if i in seen:continue
            todo=[i]
            group=[]
            while todo:
                j=todo.pop()
                if j in seen:continue
                seen.add(j)
                group.append(pts[j])
                todo.extend(adj[j]-seen)
            lo=[min(pt[j] for pt in group) for j in range(3)]
            hi=[max(pt[j] for pt in group) for j in range(3)]
            groups.append([round((a+b)*.5,4) for a,b in zip(lo,hi)]+[round(b-a,4) for a,b in zip(lo,hi)])
        report[ob.name]=groups
(src/'parts.json').write_text(json.dumps(report))
print(list(report))
