import json,re,struct,runpy
from pathlib import Path
from math import hypot,atan2,degrees
root=Path(__file__).resolve().parent
layout=json.loads((root.parent/'Layout'/'layout.json').read_text(encoding='utf-8-sig'))
rows=[r for r in layout['buildings'] if r['kind']!='Market']
src=root.parents[2]/'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt'
pref=(src/'RiverBasinSnowFortressCity.prefab').read_text(encoding='utf-8-sig')
key=r'WB_P04_Road_\uAC74\uBB3C\uBCC4 \uC11D\uCD95'
entry=pref.split(key)[1].split('--- !u!23')[0]
assert 'm_LocalPosition: {x: 0, y: 0, z: 0}' in entry
assert 'm_LocalScale: {x: 1, y: 1, z: 1}' in entry
assert 'm_LocalRotation: {x: -0, y: -0, z: -0, w: 1}' in entry
asset=src/'RiverBasinSnowFortressCitySurfaces.asset'
fid,guid=re.search(r'm_Mesh: {fileID: (-?\d+), guid: (\w+)',entry).groups()
assert guid in Path(str(asset)+'.meta').read_text()
data=asset.read_text(encoding='utf-8-sig').split('--- !u!43 &'+fid+'\n')[1].split('--- !u!')[0]
assert key in data
raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',data)[1])
verts=list(struct.iter_unpack('<8f',raw))
assert len(verts)==int(re.search(r'm_VertexCount: (\d+)',data)[1])
tops=[]
for i in range(0,len(verts),4):
    quad=verts[i:i+4]
    if not all(v[4]>.999 for v in quad):continue
    x,y,z=[sum(v[j] for v in quad)/4 for j in range(3)]
    a,b,c,d=quad
    w=hypot(c[0]-b[0],c[2]-b[2])
    depth=hypot(b[0]-a[0],b[2]-a[2])
    yaw=degrees(atan2(b[0]-a[0],b[2]-a[2]))
    tops.append((x,y,z,w,depth,yaw,i))
def match(r):
    o=r['old']
    return min(tops,key=lambda t:hypot(t[0]-o['x'],t[2]-o['z']))
from math import radians,cos,sin
def positions(r):
    x,y,z,w,d,yaw,i=match(r)
    old=r['old']
    pad=r['pad']
    delta=(abs(x-old['x']),abs(y-old['y']),abs(z-old['z']),abs(w-pad['width']),abs(d-pad['depth']),abs((yaw-pad['yaw']+180)%360-180))
    last=min([t[-1] for t in tops if t[-1]>i]+[len(verts)])
    wall=verts[i+4:last]
    heights=[]
    for a in verts[i:i+4]:
        hits=[p[1] for p in wall if hypot(a[0]-p[0],a[2]-p[2])<.001]
        heights.append(y-min(hits) if hits else -1)
    return delta,heights
metrics=[positions(r) for r in rows]
errors=[max(q) for q in zip(*(m[0] for m in metrics))]
heights=[v for m in metrics for v in m[1]]

import bpy
from mathutils import Vector
from math import sqrt
assert len(rows)==len(set(map(match,rows)))==56
assert max(errors[:5])<.001 and errors[5]<.005
assert min(heights)>.23
village=runpy.run_path(str(root/'build.py'))
g=village['bake'].__globals__
box=village['box']
loft=village['loft']
pivot=3247,181,3225
protrusions=[]

def trim():
    for r,(_,drops) in zip(rows,metrics):
        x,y,z,w,d,yaw,i=match(r)
        c,s=cos(radians(yaw)),sin(radians(yaw))
        start=len(g['vs'])
        # 눈이 얹힌 돌림띠 아래로 청색 줄과 금색 띠를 두른다.
        for f in (-1,1):
            for m,h,offset,t in [('Ivory',.098,.076,-.058),('Tile',.081,.048,-.147),('Gold',.031,.058,-.203)]:
                b=offset+.012
                box(m,0,f*(d/2+offset-b/2),t,w-.528,b,h)
                box(m,f*(w/2+offset-b/2),0,t,b,d-.528,h)
        # 각 코너를 같은 원본 사각형 순서로 돌며 경사면 높이를 사용한다.
        for j,(u,v) in enumerate([(-1,-1),(-1,1),(1,1),(1,-1)]):
            h=drops[j]
            def pillar(m,lo,hi,out,inside,cut):
                rings=[]
                for level in (lo,hi):
                    rings.append([(u*(w/2+a),v*(d/2+b),level) for a,b in [
                        (-inside,-inside),(out,-inside),(out,out-cut),
                        (out-cut,out),(-inside,out)]])
                loft(m,rings)
            pillar('Slate',-h,-.13,.064,.276,.055)
            pillar('Ivory',-.121,-.003,.087,.296,.071)
            pillar('Gold',-.151,-.121,.078,.288,.069)
            if h>.59:
                pillar('Tile',-h,-h+.173,.077,.289,.071)
                pillar('Tile',-.273,-.153,.071,.283,.062)
            if h>1.72:
                for k in range(1,int(h/1.3)+1):
                    t=-h*k/(int(h/1.3)+1)
                    pillar('Tile',t-.038,t+.038,.074,.285,.071)
        # 모델 로컬 XYZ는 블렌더 내보내기 전 X·깊이·높이 순이다.
        for n in range(start,len(g['vs'])):
            a,b,t=g['vs'][n]
            protrusions.append(hypot(max(0,abs(a)-w/2),max(0,abs(b)-d/2)))
            g['vs'][n]=(x-pivot[0]+a*c+b*s,z-pivot[2]-a*s+b*c,y-pivot[1]+t)
    assert max(protrusions)<.099

def render(scene):
    # 원본 석축을 렌더에서만 참조한다.
    mesh=bpy.data.meshes.new('TerraceReference')
    faces=[]
    for r in rows:
        i=match(r)[-1]
        last=min([t[-1] for t in tops if t[-1]>i]+[len(verts)])
        faces.extend([(n,n+1,n+2,n+3) for n in range(i,last,4)])
    mesh.from_pydata([(3247-a,3225-c,b-181) for a,b,c,*_ in verts],[],faces)
    mat=bpy.data.materials.new('TerracePreviewStone')
    mat.diffuse_color=(.18,.2,.22,1)
    mat.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=mat.diffuse_color
    mesh.materials.append(mat)
    ref=bpy.data.objects.new('TerraceReference',mesh)
    scene.collection.objects.link(ref)
    scene.world=bpy.data.worlds.new('TerraceSky')
    scene.world.color=(.52,.6,.75)
    sun=bpy.data.lights.new('TerraceSun','SUN')
    sun.energy=2.8
    ob=bpy.data.objects.new('TerraceSun',sun)
    scene.collection.objects.link(ob)
    ob.rotation_euler=Vector((6,4,7)).to_track_quat('Z','Y').to_euler()
    cam=bpy.data.objects.new('TerraceView',bpy.data.cameras.new('TerraceView'))
    scene.collection.objects.link(cam)
    scene.camera=cam
    scene.render.engine='CYCLES'
    scene.cycles.samples=3
    scene.cycles.max_bounces=1
    scene.render.resolution_percentage=100
    scene.render.resolution_x=940
    scene.render.resolution_y=640
    scene.render.image_settings.file_format='PNG'
    r=max(rows,key=lambda r:max(positions(r)[1]))
    a,b,c,w,d,yaw,i=match(r)
    corner=verts[i+positions(r)[1].index(max(heights))]
    at=Vector((3247-a,3225-c,b-181-max(heights)*.33))
    outward=Vector((a-corner[0],c-corner[2],0)).normalized()
    cam.location=at+outward*max(w,d)*1.65+Vector((0,0,4))
    cam.rotation_euler=(at-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=34
    scene.render.filepath=str(root/'Terraces.png')
    bpy.ops.render.render(write_still=True,scene=scene.name)

def run():
    win=bpy.context.window
    old=win.scene
    scene=bpy.data.scenes.new('TerraceReview')
    before=set(bpy.data.materials)
    try:
        win.scene=scene
        g['plans']['Terraces']=trim
        g['colors'].update(Slate='405878',Tile='5781A3',Gold='E9AE59')
        g['mats']={k:bpy.data.materials.get('Village_'+k) or village['material'](k) for k in ('Slate','Tile','Ivory','Gold')}
        ob=village['bake']('Terraces',scene)
        bpy.context.view_layer.update()
        village['export']('Terraces',ob)
        render(scene)
        return dict(errors=errors,maximum=max(protrusions),slots=[m.name for m in ob.data.materials],tris=len(ob.data.polygons))
    finally:
        win.scene=old
        sky=scene.world
        for ob in list(scene.objects):
            data=ob.data
            bpy.data.objects.remove(ob,do_unlink=True)
            if not data.users:bpy.data.batch_remove(ids=[data])
        bpy.data.scenes.remove(scene)
        if sky and not sky.users:bpy.data.worlds.remove(sky)
        for m in set(bpy.data.materials)-before:
            if not m.users:bpy.data.materials.remove(m)
if __name__=='__main__':
    report=run()
