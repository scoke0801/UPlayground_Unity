obs=[o for o in sc.objects if o.type=='MESH']
arm=bpy.data.armatures.new('Hanbok')
rig=bpy.data.objects.new('Hanbok',arm)
sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,p,q,parent=None):
    b=arm.edit_bones.new(name)
    b.head=world(p);b.tail=world(q)
    if parent:b.parent=arm.edit_bones[parent]
chain=['Hips','Spine','Chest','UpperChest','Neck','Head']
for i,(a,b) in enumerate(zip([341,281,229,181,151,124],[281,229,181,151,124,40])):
    bone(chain[i],(0,0,a),(0,0,b),chain[i-1] if i else None)
fingers=['Thumb','Index','Middle','Ring','Little']
digits=['Proximal','Intermediate','Distal']
starts=[(151,-13,396),(159,-18,415),(163,-11,415),(167,-5,415),(170,1,415)]
ends=[(160,-24,431),(170,-23,446),(176,-12,453),(183,-3,450),(188,7,443)]
for s,lr in [(-1,'Right'),(1,'Left')]:
    for bones,points,parent in [
        (['Shoulder','UpperArm','LowerArm','Hand'],[(10,0,175),(52,0,178),(77,0,258),(149,-6,384),(164,-9,415)],'UpperChest'),
        (['UpperLeg','LowerLeg','Foot','Toes'],[(30,0,340),(26,-4,550),(21,0,785),(21,-34,835),(21,-61,835)],'Hips'),
        (['Eye'],[(8,-17,95.5),(8,-34,95.5)],'Head'),
        (['Skirt','Hem'],[(35,0,293),(54,0,369),(76,0,435)],'Hips')]:
        for n,p,q in zip(bones,points,points[1:]):
            bone(lr+n,(p[0]*s,*p[1:]),(q[0]*s,*q[1:]),parent)
            parent=lr+n
    for f,p,q in zip(fingers,starts,ends):
        parent=lr+'Hand'
        for i,dig in enumerate(digits):
            def at(t):return tuple((a+(b-a)*t)*(s if j==0 else 1) for j,(a,b) in enumerate(zip(p,q)))
            bone(lr+f+dig,at(i/3),at((i+1)/3),parent)
            parent=lr+f+dig
for name,parent,ps in [('Tail','Head',[(0,55,74),(0,65,171),(0,87,268),(0,98,372)]),('Pendant','Hips',[(32,-52,275),(32,-73,330),(32,-81,411)])]:
    for i,(a,b) in enumerate(zip(ps,ps[1:])):
        bone(name+str(i),a,b,parent);parent=name+str(i)
bpy.ops.object.mode_set(mode='OBJECT')
def pix(v):return (v.x*500,v.y*500,860-v.z*500)
def blend(y,names,bounds):
    for i,(a,w) in enumerate(bounds):
        if y<a-w:return {names[i]:1}
        if y<a+w:
            t=(y-a+w)/(2*w);t=t*t*(3-2*t)
            return {names[i]:1-t,names[i+1]:t}
    return {names[-1]:1}
def morph(ob,label):
    k=ob.shape_key_add(name=label,from_mix=False)
    k.value=0
    return k
for ob in obs:
    name=ob['part'];g=ob.users_collection[0].name.split('.')[0]
    center=sum((v.co for v in ob.data.vertices),Vector())/len(ob.data.vertices)
    x0,d0,y0=pix(center)
    lr='Left' if x0>0 else 'Right'
    def weights(x,d,y):
        if g=='04 Cascade':return blend(y,['Tail0','Tail1','Tail2'],[(171,39),(268,45)])
        if g.startswith('Eye') and name in ['Iris','Limbus','Light','Pupil','Catchlight']:return {lr+'Eye':1}
        if g not in ['body','costume']:return {'Head':1}
        if g=='body' and not name.startswith('Neck'):
            if (y0>437 and not name.startswith(("Finger","Thumb","Nail"))) or name.startswith(('Leg','Garter','Boot','Rivet')):
                return blend(y,[lr+b for b in ['UpperLeg','LowerLeg','Foot']],[(550,44),(785,22)])
            if name=='Palm' and 'digit_ranges' in ob and v.index>=ob['digit_ranges'][0]:
                i=sum(v.index>=idx for idx in ob['digit_ranges'])-1
                a=starts[i][2];h=(ends[i][2]-a)/3
                return blend(y,[lr+'Hand']+[lr+fingers[i]+k for k in digits],[(a+j*h,3) for j in range(3)])
            if name.startswith(('Finger','Nail','Thumb')):
                i=0 if name.startswith('Thumb') else min(range(1,5),key=lambda i:abs((ends[i] if name.startswith('Nail') else starts[i])[1]-d0))
                a=starts[i][2];h=(ends[i][2]-a)/3
                return blend(y,[lr+'Hand']+[lr+fingers[i]+k for k in digits],[(a+j*h,3) for j in range(3)])
            return blend(y,[lr+b for b in ['UpperArm','LowerArm','Hand']],[(258,30),(384,12)])
        if g=='costume' and y>282:
            left=min(1,max(0,(x+16)/32))
            t=min(1,max(0,(y-289)/72))
            t=t*t*(3-2*t)*.975
            basic=blend(y,['Hips',('Left' if x>0 else 'Right')+'Skirt',('Left' if x>0 else 'Right')+'Hem'],[(325,31),(369,17)])
            if name.startswith(('Norigae','Tassel','Jade')):basic=blend(y,['Pendant0','Pendant1'],[(330,18)])
            return {**{key:value*(1-t) for key,value in basic.items()},'LeftUpperLeg':t*left,'RightUpperLeg':t*(1-left)}
        return blend(y,chain[::-1],[(124,10),(151,11),(181,23),(229,20),(281,24)])
    groups={}
    for v in ob.data.vertices:
        for b,w in weights(*pix(v.co)).items():
            if b not in groups:groups[b]=ob.vertex_groups.new(name=b)
            groups[b].add([v.index],w,'REPLACE')
    if g=='costume' and y0>280:
        ob.shape_key_add(name='Basis')
        for sign,side in [(-1,'Right'),(1,'Left')]:
            key=morph(ob,'SkirtLift_'+side)
            for vert in key.data:
                x,d,y=pix(vert.co)
                sidefac=max(0,min(1,(sign*x+24)/47))
                front=max(0,min(1,(22-d)/65))
                t=max(0,min(1,(y-280)/80))*sidefac*front
                vert.co=world((x+sign*t*7,d-37*t,y-3*t))
    ob.parent=rig;ob.modifiers.new('Deform','ARMATURE').object=rig
    if g.startswith('Eye') and name!='Brow':
        ob.shape_key_add(name='Basis')
        key=morph(ob,'Blink_'+lr)
        for v in key.data:
            x,d,y=pix(v.co)
            ny=99-.1*(abs(x)-17)+(.34*(y-91) if name=="Upper lid" else .013*(y-96))
            v.co=world((x,face(x,ny)-(.95 if name in ['Upper lid','Wing','Lash'] else -.3),ny))
    if name=='Brow':
        ob.shape_key_add(name='Basis')
        for label,delta in [('BrowUp',-3),('BrowDown',2),('Angry',2),('Sad',-2),('Surprise',-4)]:
            key=morph(ob,label)
            for v in key.data:
                x,d,y=pix(v.co);ny=y+delta*((18-abs(x))/8 if label in ['Angry','Sad'] else 1)
                v.co=world((x,face(x,ny)-.7,ny))
    if g=='Lips' or name=='Face':
        ob.shape_key_add(name='Basis')
        for label,w,h,curve in [('Smile',1.45,0,-2),('Angry',1.2,.3,1),('Sad',1,0,1.55),('Surprise',.65,2.8,0),('Open',1,2,0),('A',1.18,2.7,0),('I',1.55,.6,-.4),('U',.52,.82,0),('E',1.35,1.36,0),('O',.7,2,0)]:
            key=morph(ob,label)
            for v in key.data:
                x,d,y=pix(v.co)
                if name=='Face':
                    if d<0:v.co.z-=.002*h*exp(-(x/10)**2-((y-125)/6)**2)
                    continue
                ny=y+curve*(x/4.5)**2
                if name=='Mouth':
                    ny+=h*(1+(y-118.6)/.26)
                    v.co=world((x*w,d+.021*x*x,ny))
                    continue
                if name=='Gloss':ny+=2*h
                v.co=world((x*w,face(x*w,ny)-(1.5 if name=='Mouth' else .7),ny))
