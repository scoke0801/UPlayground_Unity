import bpy, math,struct,bmesh
from pathlib import Path
# 프로젝트 루트에서 Blender MCP로 실행한다. 기존에 같은 이름의 오브젝트가 있으면 중단한다.
root=Path('C:/UsingProject/UnityProject/UPlayground')
assert not any(bpy.data.objects.get(name) for name in ('Eye_L','Eye_R'))
(root/'output/mukeyes').mkdir(exist_ok=True,parents=True)
folder=root/'Tools/ActorArt/MukhwaEyes'
folder.mkdir(exist_ok=True,parents=True)
scene=bpy.data.scenes.new('MukhwaEyes')
mat=bpy.data.materials.new('MukhwaCornea')
mat.diffuse_color=(.26,.015,.035,1)
for sign,name in [(-1,'Eye_L'),(1,'Eye_R')]:
    center=(sign*39,-67.15,1515)
    pts=[];faces=[]
    for j in range(21):
        a=math.pi*j/20
        for i in range(1 if j in (0,20) else 40):
            t=i*math.pi/20
            x=30*math.sin(a)*math.cos(t)
            z=23*math.sin(a)*math.sin(t)
            x-=sign*2.6*(max(0,sign*x)/30)**4
            y=-16*math.cos(a)+.31*sign*x+1.6*(max(0,sign*x)/27.4)**3
            if j<10:
                r=((x+sign*1.4)/11.2)**2+(z/12.4)**2
                y-=.48*max(0,1-r)**2
            pts.append((x,y,z))
    for i in range(40):
        k=(i+1)%40
        faces.append((0,1+i,1+k))
        for j in range(18):
            u=1+j*40+i;w=1+j*40+k
            faces.extend([(u,u+40,w+40),(u,w+40,w)])
        faces.append((761,721+k,721+i))
    me=bpy.data.meshes.new(name)
    me.from_pydata([[x*.001 for x in p] for p in pts],[],faces)
    me.update()
    bm=bmesh.new();bm.from_mesh(me)
    assert all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True)>0
    bm.free()
    ob=bpy.data.objects.new(name,me);scene.collection.objects.link(ob)
    ob.location=[x*.001 for x in center];me.materials.append(mat)
    for poly in me.polygons:poly.use_smooth=True
    with (root/'output/mukeyes'/(name+'.bin')).open('wb') as file:
        file.write(struct.pack('<ii3f',len(pts),len(faces),*center))
        for p in pts:file.write(struct.pack('<3f',*p))
        for tri in faces:file.write(struct.pack('<3i',*tri))
    print(name,len(faces),list(ob.dimensions))
with bpy.context.temp_override(window=bpy.context.window):
    old=bpy.context.window.scene
    try:
        bpy.context.window.scene=scene
        bpy.ops.wm.save_as_mainfile(filepath=str(folder/'MukhwaEyes.blend'),copy=True)
    finally:
        bpy.context.window.scene=old
bpy.data.scenes.remove(scene)
for name in ['Eye_L','Eye_R']:
    ob=bpy.data.objects[name];me=ob.data;bpy.data.objects.remove(ob);bpy.data.meshes.remove(me)
bpy.data.materials.remove(mat)
