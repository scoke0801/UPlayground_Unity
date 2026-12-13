# Unity 휴머노이드 기준 관절을 Blender 좌표로 옮기고 양팔의 접촉 궤적을 푼다.
import bpy, math
from pathlib import Path
from mathutils import Matrix, Vector, Quaternion
D=Path(__file__).parent
V=Vector
old=bpy.context.scene
scene=bpy.data.scenes.new('Raon_Cloudspire')
bpy.context.window.scene=scene
scene.render.fps=30
data=bpy.data.armatures.new('Raon_Human')
rig=bpy.data.objects.new('Raon_Human',data)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
P={}; parent={}
for line in (D/'RaonIdle.txt').read_text().splitlines():
    n,p,x,y,z,*_=line.split()
    P[n]=V((float(x),float(z),float(y)))
    parent[n]=p
bpy.ops.object.mode_set(mode='EDIT')
for n,p in P.items():
    b=data.edit_bones.new(n)
    b.head=p
    b.tail=next((P[j] for j in P if parent[j]==n and (not n.endswith('Hand') or 'Middle' in j) and (n!='Hips' or j=='Spine') and (n!='UpperChest' or j=='Neck')),p+V((0,0,.026)))
for n,p in parent.items():
    if p!='Root': data.edit_bones[n].parent=data.edit_bones[p]
bpy.ops.object.mode_set(mode='POSE')
B=rig.pose.bones
order=[b.name for b in B]
rest={n:data.bones[n].matrix_local.copy() for n in P}
def phase(x):
    u=max(0,min(x,1))
    return u*u*(3-2*u)
def rot(axis,deg):return Quaternion(axis,math.radians(deg))
X=(1,0,0); Z=(0,0,1)
rig.animation_data_create()
records=[]
actions=set()
for name,end,hit,hold in [('WheelLow',67,10,58),('Wheel',67,10,58),('WheelHigh',67,10,58),('Lift',54,10,45),('Seal',28,11,17),('Sight',37,13,24),('Chest',36,15,23)]:
    kind='Wheel' if name.startswith('Wheel') else name
    act=bpy.data.actions.new('Cloudspire_'+name)
    act.use_fake_user=True
    actions.add(act)
    rig.animation_data.action=act
    prev={}
    for f in range(end+1):
        w=phase(f/hit)*phase((end-f)/(end-hold))
        t=phase((f-hit)/(hold-hit))
        bend={'Wheel':13,'Lift':11,'Seal':14,'Sight':17,'Chest':47-12*t}[kind]*w
        turn={'Wheel':-6+12*t,'Lift':-9+13*t,'Seal':8,'Sight':-5,'Chest':4}[kind]*w
        # 당김 사이에는 축을 고정하고 한 손씩 힘을 풀어 다시 잡는다.
        strokes={'Wheel':[(11,21),(29,39),(47,57)],'Lift':[(11,23),(32,44)]}.get(kind,[])
        drive=sum(phase((f-a)/(b-a)) for a,b in strokes)/max(1,len(strokes))
        def release(a,b):
            return math.sin(math.pi*max(0,min(1,(f-a)/(b-a))))**2
        right=release(strokes[0][1],strokes[1][0]) if strokes else 0
        left=release(39,47) if kind=='Wheel' else 0
        grip=phase((f-hit+5)/5)*phase((hold+5-f)/5)
        force=sum(release(a,b) for a,b in strokes)
        bend+=3*force-2*(left+right)
        turn+=3*force-3*(left+right)
        Q={n:Quaternion() for n in P}
        A=dict(P)
        for n,part in [('Spine',.32),('Chest',.69),('UpperChest',1),('Neck',.76),('Head',.72)]:
            Q[n]=rot(Z,turn*part)@rot(X,-bend*part+(5*w if kind=='Sight' and n=='Head' else 0))
            p=parent[n]; A[n]=A[p]+Q[p]@(P[n]-P[p])
        for side,s in [('Right',1),('Left',-1)]:
            c,u,l,h=[side+k for k in ('Shoulder','UpperArm','LowerArm','Hand')]
            Q[c]=Q['UpperChest']@rot(Z,s*12*w)
            for n in (c,u):
                p=parent[n];A[n]=A[p]+Q[p]@(P[n]-P[p])
            a=A[u]
            idle=V((s*.198,.054, .822))
            # 네 개의 살이 120도씩 회전한다. 접촉 후 장치가 움직일 때까지 한 프레임 여유를 둔다.
            angle=math.radians({'WheelLow':-90,'Wheel':-60,'WheelHigh':-30}.get(name,0)+120*drive)
            loosen=right if s>0 else left
            radius=.236+.065*loosen
            if kind=='Wheel': goal=V((s*radius*math.cos(angle)+s*.016,.324-.105*loosen,1.265+s*radius*math.sin(angle)))
            elif kind=='Lift':
                pull=math.radians(90-65*drive)
                goal=V(((.30+.05*right)*math.cos(pull),.347-.105*right,1.027+.30*math.sin(pull))) if s>0 else V((-.21,.135,.87))
            elif kind=='Chest':goal=V((s*.19,.47,.718+.145*t))
            elif kind=='Sight':goal=V((s*.17,.324,1.32)) if s>0 else V((-.19,.28,1.13))
            else:goal=V((.044,.407,1.155+.05*t)) if s>0 else V((-.21,.09,.875))
            dst=idle.lerp(goal,w)
            dst.y+=.065*math.sin(math.pi*w)
            d=dst-a
            e=d.normalized()
            pole=V((s*.56,-.72,-.76))
            pole=(pole-e*e.dot(pole)).normalized()
            r=(P[l]-P[u]).length; k=(P[h]-P[l]).length
            length=min(d.length,r+k-.002)
            along=(r*r+length*length-k*k)/(2*length)
            elbow=a+along*e+pole*math.sqrt(max(0,r*r-along*along))
            wrist=a+length*e
            # 팔꿈치 굽힘 축을 유지해 팔 비틀림을 줄인다.
            normal=(elbow-a).cross(wrist-elbow).normalized()
            def basis(v,axis):
                x=v.normalized()
                y=axis.cross(x).normalized()
                return Matrix((x,y,x.cross(y))).transposed().to_quaternion()
            for n,child,v in [(u,l,elbow-a),(l,h,wrist-elbow)]:
                Q[n]=basis(v,normal)@basis(P[child]-P[n],V((0,0,s))).inverted()
            Q[h]=Q[l]@rot((0,1,0),s*8*w)
            for n in P:
                if n.startswith(side) and any(finger in n for finger in ('Thumb','Index','Middle','Ring','Little')):
                    Q[n]=Q[h]
        for n in order:
            p=parent[n]
            if p!='Root':A[n]=A[p]+Q[p]@(P[n]-P[p])
            mat=Q[n].to_matrix().to_4x4()@rest[n]
            mat.translation=A[n]
            local=rest[n].inverted()@mat if p=='Root' else rest[n].inverted()@rest[p]@mats[p].inverted()@mat
            if p=='Root':mats={}
            mats[n]=mat
            q=local.to_quaternion()
            if n in prev and q.dot(prev[n])<0:q.negate()
            prev[n]=q.copy()
            B[n].rotation_quaternion=q
            B[n].keyframe_insert('rotation_quaternion',frame=f+1)
        scene.frame_set(f+1)
        for n in order:
            if n not in ('Spine','Chest','UpperChest','Head','Neck') and not n.endswith(('Shoulder','Arm','Hand')):continue
            q=(B[n].matrix@rest[n].inverted()).to_quaternion()
            records.append(f'{name} {f} {n} {-q.x} {-q.z} {-q.y} {q.w} {w} {drive} {grip*(1-right)} {grip*(1-left)}')
    print(name,act.frame_range[:])
bpy.ops.object.mode_set(mode='OBJECT')
scene.frame_start=1
scene.frame_end=68
scene.frame_set(1)
bpy.data.libraries.write(str(D/'Cloudspire.blend'),{scene,*actions},fake_user=True,compress=True)
(D/'poses.txt').write_text('\n'.join(records))
bpy.context.window.scene=old
