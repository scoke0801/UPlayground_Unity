"""순례단 기사·별읽이·궁수의 독립 석조 조각. 정면 +Y, 주춧돌 중심이 원점."""
from math import sin, cos, pi, sqrt, exp
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import bpy
import bmesh


STONE, GOLD, PATINA, LIGHT = range(4)
TAU = pi*2


class Sculpt:
    def __init__(self):
        self.v, self.f, self.m, self.s = [], [], [], []

    def loft(self, rows, material=STONE, smooth=True):
        start=len(self.v)
        n=len(rows[0])
        for row in rows:self.v.extend(row)
        faces=[]
        for a in range(len(rows)-1):
            k=start+a*n
            for j in range(n):
                p,q=k+j,k+(j+1)%n
                faces.append((p,q,q+n,p+n))
        faces.extend((tuple(start+j for j in reversed(range(n))),
                      tuple(start+n*(len(rows)-1)+j for j in range(n))))
        self.f.extend(faces);self.m.extend([material]*len(faces));self.s.extend([smooth]*(len(faces)-2)+[False,False])

    def form(self, levels, material=STONE, n=32, folds=0, drift=0):
        rows=[]
        for x,y,z,rx,ry,depth in levels:
            row=[]
            for j in range(n):
                a=TAU*j/n
                wave=depth*(.63*cos(folds*a+.8*sin(z*1.73)+drift)+.37*cos((folds-3)*a-z*1.06))
                row.append((x+(rx+wave)*cos(a),y+(ry+wave)*sin(a),z))
            rows.append(row)
        self.loft(rows,material)

    def oval(self,c,dim,material=STONE,n=24,k=12):
        levels=[]
        for j in range(k+1):
            a=-pi/2+.023+(pi-.046)*j/k
            levels.append((c[0],c[1],c[2]+sin(a)*dim[2],max(.0002,dim[0]*cos(a)),
                           max(.0002,dim[1]*cos(a)),0))
        self.form(levels,material,n)

    def tube(self,points,radii,material=STONE,n=12,curve=False):
        points=[Vector(p) for p in points]
        rad=[(r,r) if isinstance(r,(int,float)) else r for r in radii]
        if curve:
            path=[];rs=[]
            for i in range(len(points)-1):
                a,b=points[i],points[i+1]
                e=points[max(0,i-1)];f=points[min(i+2,len(points)-1)]
                for j in range(4):
                    t=j/4
                    path.append(.5*(2*a+(-e+b)*t+(2*e-5*a+4*b-f)*t*t+(-e+3*a-3*b+f)*t*t*t))
                    rs.append(tuple(u+(v-u)*t for u,v in zip(rad[i],rad[i+1])))
            points=path+[points[-1]];rad=rs+[rad[-1]]
        axis=min([Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))],
                 key=lambda d:abs(d.dot((points[1]-points[0]).normalized())))
        rows=[]
        for i,p in enumerate(points):
            tan=(points[min(len(points)-1,i+1)]-points[max(0,i-1)]).normalized()
            axis=(axis-axis.dot(tan)*tan).normalized();side=tan.cross(axis)
            rows.append([tuple(p+axis*(rad[i][0]*cos(TAU*j/n))+side*(rad[i][1]*sin(TAU*j/n))) for j in range(n)])
        self.loft(rows,material)

    def cord(self,points,r,mat=GOLD,n=8):
        self.tube(points,[r]*len(points),mat,n,True)

    def panel(self,outline,back,mat=STONE):
        d=Vector(back)
        self.loft([outline,[tuple(Vector(p)+d) for p in outline]],mat,False)

    def shape(self,profile,y,thick,mat):
        self.panel([(x,y,z) for x,z in profile],(0,-thick,0),mat)

    def plinth(self):
        for z,h,r,d,material in [(0,.12,.78,.66,STONE),(.11,.072,.746,.626,PATINA),
                                (.174,.045,.712,.60,GOLD),(.211,.176,.685,.566,STONE),
                                (.376,.066,.711,.603,PATINA),(.43,.075,.73,.623,STONE)]:
            def level(w,l,zz):
                c=.17
                return [(a,b,zz) for a,b in [(w-c,l),(-w+c,l),(-w,l-c),(-w,-l+c),
                                            (-w+c,-l),(w-c,-l),(w,-l+c),(w,l-c)]]
            self.loft([level(r-.012,d-.012,z),level(r,d,z+.012),level(r,d,z+h-.012),level(r-.012,d-.012,z+h)],material,False)
        for x in (-.44,-.22,0,.22,.44):
            self.shape([(x-.048,.287),(x,.334),(x+.048,.287),(x,.246)],.569,.012,GOLD)

    def bootleg(self,hip,knee,heel,armour=False):
        h,k,a=map(Vector,(hip,knee,heel))
        t=h.lerp(k,.52);c=k.lerp(a,.37)
        self.tube([h,t,k,c,a],[(.177,.156),(.172,.143),(.126,.117),(.14,.128),(.085,.092)],STONE,24,True)
        x,y,z=a
        self.form([(x,y+.10,.502,.137,.223,0),(x,y+.10,.542,.151,.243,0),
                   (x,y+.09,.60,.14,.236,0),(x,y+.074,.67,.117,.178,0),
                   (x,y+.025,.75,.097,.118,0),(x,y,.81,.089,.10,0)],PATINA,32)
        for li in (.72,.84):
            q=k.lerp(a,li)
            self.oval(q,(.122,.121,.036),GOLD,20,8)
        if armour:
            self.oval((k.x,k.y+.081,k.z+.012),(.167,.105,.18),PATINA,32,16)
            self.shape([(k.x-.102,k.z+.089),(k.x,k.z+.167),(k.x+.102,k.z+.089),
                        (k.x,k.z-.117)],k.y+.17,.035,STONE)
            self.cord([(k.x,k.y+.14,k.z-.19),(c.x,c.y+.15,c.z),(a.x,a.y+.106,a.z+.09)],.013,GOLD)

    def arm(self,shoulder,elbow,wrist,armour=False):
        s,e,w=map(Vector,(shoulder,elbow,wrist))
        self.tube([s,s.lerp(e,.42),e,e.lerp(w,.31),w],
                  [(.164,.17),(.146,.15),(.121,.117),(.131,.126),(.083,.09)],STONE,26,True)
        self.tube([e.lerp(w,.38),e.lerp(w,.47),e.lerp(w,.86),w],
                  [.139,.151,.110,.104],PATINA if armour else STONE,22)
        self.tube([e.lerp(w,.84),e.lerp(w,.90)],[.117,.115],GOLD,20)

    def finger(self,points,width):
        # 첫 마디에서 넓고 끝으로 갈수록 납작해지는 손끝. 관절에만 부피를 조금 준다.
        self.hand_paths.append([Vector(p) for p in points])

    def pose_hand(self,wrist,dorsal,thickness=1.95):
        """손가락 마디 사이의 원래 피부 가중치로 소품마다 다른 손자세를 굽힌다."""
        vertices,faces,weights,bones=self.face_reference[2]
        source={k:Vector(p) for k,p in bones.items()}
        wrist=Vector(wrist);dorsal=Vector(dorsal)
        names=("index","middle","ring","pinky","thumb")
        paths=dict(zip(names,self.hand_paths))
        src_width=source["pinky_01_l"]-source["index_01_l"]
        dst_width=paths["pinky"][0]-paths["index"][0]
        sb=source["hand_l"];sc=source["middle_01_l"]
        tc=paths["middle"][0]
        def frame(a,b,across):
            f=(b-a).normalized();l=(across-f*across.dot(f)).normalized()
            return f,l,f.cross(l)
        sf,sl,sn=frame(sb,sc,src_width);df,dl,dn=frame(wrist,tc,dst_width)
        flip=1 if dn.dot(dorsal)>0 else -1
        def matrix(a,b,c,d):
            f,l,n=frame(a,b,src_width);u,v,w=frame(c,d,dst_width)
            return (a,c,f,l,n,u*((d-c).length/(b-a).length),v*thickness,w*(thickness*.98*flip))
        transforms={"hand_l":matrix(sb,sc,wrist,tc)}
        for key,points in paths.items():
            ref=[source[key+"_"+i+"_l"] for i in ("01","02","03")]
            direction=(ref[-1]-ref[-2]).normalized()
            tip_length=max((Vector(pos)-ref[-1]).dot(direction) for pos,mix in zip(vertices,weights)
                           if any(b==key+"_03_l" and w>.65 for b,w in mix))
            ref.append(ref[-1]+direction*tip_length)
            tar=[points[i] for i in (0,1,2,4)]
            for i,num in enumerate(("01","02","03")):
                transforms[key+"_"+num+"_l"]=matrix(ref[i],ref[i+1],tar[i],tar[i+1])
            if key!="thumb":
                meta=source[key+"_metacarpal_l"];rel=meta-sb
                dst=wrist+df*(rel.dot(sf)*(tc-wrist).length/(sc-sb).length)+dl*(rel.dot(sl)*1.63)+dn*(rel.dot(sn)*1.59*flip)
                transforms[key+"_metacarpal_l"]=matrix(meta,ref[0],dst,tar[0])
        start=len(self.v)
        for pos,mix in zip(vertices,weights):
            point=Vector(pos);res=Vector((0,0,0))
            for key,weight in mix:
                a,c,f,l,n,u,v,w=transforms.get(key,transforms["hand_l"]);rel=point-a
                res+=weight*(c+u*rel.dot(f)+v*rel.dot(l)+w*rel.dot(n))
            self.v.append(tuple(res))
        for face in faces:
            self.f.append(tuple(start+i for i in face));self.m.append(STONE);self.s.append(True)

    def grip(self,wrist,axis,radius,left):
        wrist=Vector(wrist);axis=Vector(axis)
        up=Vector((0,0,1));out=wrist-axis;out.z=0;out.normalize()
        across=Vector((-out.y,out.x,0))
        if left: across=-across
        def p(r,t,z):
            return axis+r*(out*cos(t)+across*sin(t))+up*z
        palm=axis+(radius+.041)*out
        self.hand_paths=[]
        for i,(offset,length,width) in enumerate([(.056,2.64,.021),(.019,2.76,.022),
                                                   (-.021,2.67,.021),(-.057,2.47,.017)]):
            self.finger([p(radius+.031,.48,offset),p(radius+.021,1.14,offset+.002),
                         p(radius+.018,1.86,offset-.003),p(radius+.014,length,offset-.012),
                         p(radius+.011,length+.15,offset-.018)],width)
        self.finger([p(radius+.03,-.33,.014),p(radius+.031,-.77,.051),
                     p(radius+.023,-1.37,.080),p(radius+.014,-2.04,.076),
                     p(radius+.010,-2.24,.073)],.030)
        self.pose_hand(wrist,out)

    def support_book(self):
        self.hand_paths=[]
        for i in range(4):
            x=.245+i*.039
            reach=[.102,.120,.114,.088][i]
            points=[]
            for u,dip in [(0,.035),(.29,.020),(.64,.011),(.91,.008),(1,.006)]:
                xx=x+(i-1.5)*.012*u;y=.437+reach*u
                z=2.596+abs(xx-.29)*.367+(y-.38)*.366-.058-dip
                points.append((xx,y,z))
            self.finger(points,.021 if i!=3 else .017)
        self.finger([(.366,.393,2.554),(.399,.365,2.59),(.411,.364,2.626),
                     (.389,.382,2.643),(.378,.392,2.641)],.027)
        self.pose_hand((.383,.295,2.52),(0,0,-1))

    def draw_string(self):
        self.hand_paths=[]
        for z,tip,length in [(3.147,.254,.102),(3.113,.288,.095),
                             (3.081,.268,.089),(3.052,.291,.068)]:
            self.finger([(tip+length,.338,z),(tip+.040,.345,z+.003),
                         (tip+.004,.33,z-.001),(tip-.005,.304,z-.003),
                         (tip+.005,.291,z-.006)],.019)
        self.finger([(.395,.30,3.144),(.374,.316,3.173),(.346,.329,3.182),
                     (.329,.334,3.171),(.321,.333,3.165)],.025)
        self.pose_hand((.439,.233,3.122),(0,1,0),1.75)

    def cape(self,hems,offset=0):
        # 전개 각도를 뒤쪽에서 양쪽 어깨로 감아 바람에 쓸린 한 장의 천처럼 만든다.
        layers=[]
        for x,y,z,rx,ry,span,tilt in hems:
            front=[];back=[]
            for j in range(49):
                u=j/48
                a=-pi/2+span*(2*u-1)
                fold=.036*cos(12*a+z*.63+offset)+.016*cos(19*a-z)
                zz=z+tilt*(u-.5)+.044*cos(8*a+offset)*(1 if z<1.4 else .32)
                fx=x+(rx+fold)*cos(a);fy=y+(ry+fold)*sin(a)
                front.append((fx,fy,zz));back.append((fx-.027*cos(a),fy-.027*sin(a),zz+.012))
            layers.append(front+list(reversed(back)))
        self.loft(layers,STONE)
        for col in (0,48):
            self.cord([row[col] for row in layers],.013,GOLD)

    def slash(self,shape):
        self.shape(shape,.214,.032,PATINA)

    def export(self,scene,mats,target,name):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update()
        for p,m,s in zip(mesh.polygons,self.m,self.s):p.material_index=m;p.use_smooth=s
        bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
        mesh.set_sharp_from_angle(angle=.80)
        for m in mats:mesh.materials.append(m)
        uv=mesh.uv_layers.new(name="OrderStone")
        for poly in mesh.polygons:
            axis=max(range(3),key=lambda i:abs(poly.normal[i]))
            span=.39 if poly.center.z>3.05 and abs(poly.center.x)<.34 else .97
            for i in poly.loop_indices:
                x,y,z=mesh.vertices[mesh.loops[i].vertex_index].co
                u,v=((y,z),(x,z),(x,y))[axis]
                uv.data[i].uv=(u/span+4*axis+(2 if poly.normal[axis]<0 else 0),v/span)
            if poly.area<.00000004:
                # 절단면의 극소 삼각형에는 독립 좌표를 주어 탄젠트 정규화 오차를 막는다.
                poly.use_smooth=False
                for i,coords in zip(poly.loop_indices,((0,0),(.005,0),(0,.005))):
                    uv.data[i].uv=coords
        ob=bpy.data.objects.new(name,mesh);scene.collection.objects.link(ob)
        for other in scene.objects:other.select_set(False)
        ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.context.view_layer.update()
        bpy.ops.export_scene.fbx(filepath=str(target/(name+".fbx")),use_selection=True,object_types={"MESH"},
             axis_forward="-Z",axis_up="Y",bake_space_transform=True,apply_scale_options="FBX_SCALE_ALL",
             use_tspace=True,use_triangles=True,mesh_smooth_type="FACE",bake_anim=False,add_leaf_bones=False,path_mode="STRIP")
        print(name,len(mesh.polygons),ob.dimensions[:])


def torso(g, material,lean=0, neck=True):
    g.form([(lean,0,1.99,.287,.177,0),(lean,-.01,2.075,.328,.207,0),(lean,0,2.20,.30,.194,0),
            (lean+.015,0,2.39,.282,.181,0),(lean+.018,.012,2.60,.336,.201,0),
            (lean+.026,.012,2.77,.409,.233,0),(lean+.028,0,2.91,.439,.216,0),
            (lean+.016,-.015,3.005,.348,.171,0),(lean,0,3.068,.155,.132,0)],material,44)
    if neck:g.tube([(lean,0,2.98),(lean,0,3.22)],[.145,.125],PATINA,24)


def read_face_reference(project):
    """보유 모델의 머리·안구 표면만 읽는다. 절단면은 목 뒤에서 막는다."""
    source=Path(project)/"Assets/ExternalAssets/Character/ElfSelena/BaseMesh/Separate"
    result=[]
    for name in ("SK_body","SK_eyes"):
        before=set(bpy.data.objects)
        try:
            bpy.ops.import_scene.fbx(filepath=str(source/(name+".fbx")),use_anim=False)
            obj=next(o for o in bpy.context.selected_objects if o.type=="MESH")
            if name=="SK_body":
                rig=next(o for o in bpy.context.selected_objects if o.type=="ARMATURE")
                bones={b.name:tuple(rig.matrix_world@b.head_local) for b in rig.data.bones if b.name.endswith("_l")}
                hand=bmesh.new();hand.from_mesh(obj.data);hand.transform(obj.matrix_world)
                bmesh.ops.delete(hand,geom=[v for v in hand.verts if v.co.x<.415],context="VERTS")
                bmesh.ops.remove_doubles(hand,verts=list(hand.verts),dist=.000015)
                bmesh.ops.bisect_plane(hand,geom=list(hand.verts)+list(hand.edges)+list(hand.faces),
                    plane_co=(0,0,1.052),plane_no=(0,0,1),clear_outer=True,dist=.000001)
                # 손목 단면의 점들을 중심으로 연결하여 가중치 변형 뒤에도 단면을 닫아 둔다.
                edges=[e for e in hand.edges if e.is_boundary]
                cap=bmesh.ops.holes_fill(hand,edges=edges)["faces"]
                for face in cap:
                    if len(face.verts)>3:bmesh.ops.poke(hand,faces=[face])
                bmesh.ops.triangulate(hand,faces=list(hand.faces))
                hand.verts.index_update();dw=hand.verts.layers.deform.active
                mixes=[]
                for v in hand.verts:
                    mix=[(obj.vertex_groups[k].name,weight) for k,weight in v[dw].items() if weight>.0005]
                    total=sum(w for _,w in mix)
                    mixes.append([(k,w/total) for k,w in mix] if total else [("hand_l",1.)])
                hand_data=([tuple(v.co) for v in hand.verts],[tuple(v.index for v in f.verts) for f in hand.faces],mixes,bones)
                hand.free()
            bm=bmesh.new();bm.from_mesh(obj.data);bm.transform(obj.matrix_world)
            bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000015)
            if name=="SK_body":
                bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
                    plane_co=(0,0,1.452),plane_no=(0,0,1),clear_inner=True,dist=.000001)
                neck=[e for e in bm.edges if e.is_boundary and all(abs(v.co.z-1.452)<.00002 for v in e.verts)]
                lid=bmesh.ops.holes_fill(bm,edges=neck)["faces"]
                for f in lid:
                    if len(f.verts)>3:bmesh.ops.poke(bm,faces=[f])
            # 눈구멍은 안구 뒤쪽으로 물려 닫고, 입의 얇은 틈도 닫힌 내부면으로 보존한다.
            rims=[e for e in bm.edges if e.is_boundary]
            if rims:
                extr=bmesh.ops.extrude_edge_only(bm,edges=rims)
                for v in extr["geom"]:
                    if isinstance(v,bmesh.types.BMVert):
                        v.co.y+=.025
                bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary])
            bmesh.ops.triangulate(bm,faces=list(bm.faces))
            bm.verts.index_update()
            result.append(([tuple(v.co) for v in bm.verts],
                           [tuple(v.index for v in f.verts) for f in bm.faces]))
            bm.free()
        finally:
            for o in set(bpy.data.objects)-before:
                bpy.data.objects.remove(o,do_unlink=True)
    return result+[hand_data]


def human_face(g,role):
    # 원형의 이목구비를 기준으로 각 인물의 턱·비근·광대와 얼굴 회전을 달리한다.
    cx,cy,chin,scale,yaw,jaw,nose={
        "knight":(0,-.018,3.143,1.91,.08,.035,.026),
        "mage":(-.044,.036,3.151,1.79,-.12,-.075,.015),
        "archer":(-.049,-.005,3.133,1.93,.98,-.15,.019),
    }[role]
    def place(x,y,z):
        a=abs(x)
        jaw_weight=exp(-((z-1.515)/.048)**2)
        x*=1+jaw*jaw_weight-.065*exp(-((z-1.552)/.045)**2)
        # 엘프 귀의 뾰족한 끝은 관자놀이 둘레 안에서 인간 귓바퀴 길이로 줄인다.
        if abs(x)>.092:
            x=(.092+(abs(x)-.092)*.20)*(1 if x>0 else -1)
        front=min(1,max(0,(-y-.01)/.055))
        y-=front*(nose*exp(-(x/.032)**2-((z-1.568)/.054)**2)
                   +.006*exp(-((a-.057)/.026)**2-((z-1.577)/.035)**2))
        if role=="knight":
            y-=front*(.013*exp(-((z-1.621)/.019)**2)+.013*exp(-((z-1.495)/.022)**2))
            z-=.013*exp(-((z-1.497)/.030)**2)
        if role=="archer":
            z-=.008*exp(-((z-1.499)/.032)**2)
            if z<1.481:
                t=max(0,min(1,(1.481-z)/.029))
                z-=.055*t*t
                x*=1+.21*t*t
                y*=1+.16*t*t
        if role=="mage":
            z+=.0025*exp(-((a-.038)/.015)**2-((z-1.535)/.014)**2)
        x=-x*scale;y=-y*scale
        return (cx+x*cos(yaw)-y*sin(yaw),cy+x*sin(yaw)+y*cos(yaw),chin+(z-1.49)*scale)
    vs,fs=g.face_reference[0]
    surface=BVHTree.FromPolygons([Vector(p) for p in vs],fs,all_triangles=True)
    def skin_y(x,z):
        hit=surface.ray_cast(Vector((x,-.5,z)),Vector((0,1,0)))[0]
        return hit.y if hit is not None else -.065
    start=len(g.v)
    g.v.extend(place(*p) for p in vs)
    for face in fs:
        g.f.append(tuple(start+i for i in face));g.s.append(True);g.m.append(STONE)
    for side in (-1,1):
        subset=[p for p in g.face_reference[1][0] if p[0]*side>0]
        mid=[(min(p[k] for p in subset)+max(p[k] for p in subset))*.5 for k in range(3)]
        rx,ry,rz=[(max(p[k] for p in subset)-min(p[k] for p in subset))*.5 for k in range(3)]
        # 눈동자에 덧붙인 보석을 없애고 하나의 돌 안구에 얕은 홍채 홈과 동공을 새긴다.
        rows=[]
        for a in [.008,.076,.110,.125,.139,.175,.22,.277,.299,.327,.356,.39,.48,.60,.78,1.0,1.24,1.55,1.9,2.24,2.57,2.86,3.13]:
            row=[]
            for i in range(40):
                t=TAU*i/40;r=sin(a)
                dx=rx*r*cos(t);dz=rz*r*sin(t)
                dent=(.0045/(1+exp(min(60,(a-.122)/.008)))+.0014*exp(-((a-.322)/.025)**2))
                row.append(place(mid[0]+dx,mid[1]-ry*cos(a)+dent,mid[2]+dz))
            rows.append(row)
        g.loft(rows,STONE)
        # 眉弓을 눈 위 실제 표면에서 떠 올리고 이마에 섞이도록 끝을 가늘게 닫는다.
        pts=[]
        for u in (0,.18,.42,.68,.86,1):
            x=side*(.018+.051*u)
            z=1.621+.010*sin(pi*u)+(.004*u if role=="archer" else 0)-(.003*(1-u) if role=="knight" else 0)
            pts.append(place(x,skin_y(x,z)-.0018,z))
        g.tube(pts,[(.002,.002),(.008,.005),(.009,.0055),(.008,.005),(.005,.004),(.001,.001)],STONE,12,True)
        # 눈꺼풀의 곡선을 둥근 돌 안구에 얹는다.
        upper=[]
        for u in (0,.20,.42,.62,.83,1):
            x=mid[0]+side*(u-.5)*.043
            z=mid[2]+.0015+.0086*sin(pi*u)+.002*(u-.5)
            q=max(.015,1-((x-mid[0])/rx)**2-((z-mid[2])/rz)**2)
            y=mid[1]-ry*sqrt(q)
            upper.append(place(x,y-.0006,z))
        g.tube(upper,[.001,.0035,.004,.0038,.0025,.0009],STONE,10,True)
    # 머리카락의 굵은 결은 이마를 따라 흐르고 끝은 관자놀이에서 말린다.
    for side in (-1,1):
        for j in range(5 if role=="archer" else 4):
            track=[]
            for u in (0,.18,.38,.58,.77,.91,1):
                x=side*(.022+.010*j+(.061-.008*j)*u)
                z=1.708-.031*u-.035*u*u-.007*j+( .009 if role=="archer" else 0 )
                y=skin_y(x,z)
                width=(.002+.011*sin(pi*u)**.72)*(1-.11*j)
                track.append([place(x-width,y-.001,z+.0015),
                              place(x-.2*width,y-.0038,z),
                              place(x+width,y-.0006,z-.001),
                              place(x,y+.002,z)])
            g.loft(track,STONE)
    # 목깃 위의 턱 아래와 양쪽 목빗근을 닫는다.
    if role!="archer":g.tube([(cx,cy-.060,3.00),(cx,cy-.044,3.115),(cx,cy-.039,3.20)],
           [(.12,.117),(.117,.11),(.113,.107)],STONE,28)


def knight(g):
    g.plinth()
    g.bootleg((-.13,-.04,2.14),(-.245,.085,1.44),(-.323,.147,.74),True)
    g.bootleg((.16,-.055,2.12),(.247,-.11,1.46),(.316,-.18,.74),True)
    torso(g,STONE)
    g.cape([(-.12,-.12,.70,.52,.29,1.17,.29),(-.03,-.11,1.42,.49,.30,1.22,.17),
            (0,-.07,2.18,.417,.26,1.44,.08),(0,-.03,2.79,.485,.25,1.58,0),(0,0,3.025,.224,.163,1.72,0)],.55)
    for i in range(4):
        z=1.99+.103*i
        g.form([(0,0,z,.362-i*.018,.238-i*.009,0),(0,0,z+.026,.373-i*.019,.242-i*.009,0),
                (0,0,z+.131,.336-i*.014,.216-i*.007,0)],PATINA if i%2==0 else STONE,32)
    # 흉갑의 중앙 능선, 골짜기를 따라 갈라지는 황동 장식.
    chest=[(-.345,.122,2.86),(-.143,.167,3.01),(0,.191,3.01),(.143,.167,3.01),
           (.345,.122,2.86),(.30,.145,2.58),(.129,.201,2.37),(0,.233,2.31),(-.129,.201,2.37),(-.30,.145,2.58)]
    for i,p in enumerate(chest):
        g.panel([p,chest[(i+1)%len(chest)],(0,.335,2.737)],(0,-.014,0),STONE)
    for side in (-1,1):
        for j in range(3):
            g.cord([(0,.331,2.727-j*.052),(side*.16,.246,2.78-j*.04),(side*(.30-j*.023),.161,2.86-j*.026)],.009,GOLD)
        for j in range(3):
            sx=side*(.398+j*.029)
            g.form([(sx,-.009,2.826-j*.072,.19,.167,0),(sx,-.012,2.848-j*.072,.214,.19,0),
                    (sx,-.014,2.92-j*.072,.192,.173,0),(sx,-.025,3.035-j*.072,.086,.109,0)],
                   STONE if j!=1 else PATINA,26)
    g.arm((-.37,0,2.89),(-.485,.115,2.51),(-.39,.31,2.31),True)
    g.arm((.39,-.018,2.87),(.504,.002,2.50),(.513,.159,2.28),True)
    g.grip((-.39,.31,2.31),(-.30,.415,2.216),.040,True)
    g.grip((.513,.159,2.28),(.49,.187,2.194),.032,False)
    g.tube([(.49,.187,2.065),(.49,.187,2.314)],[.032,.032],PATINA,16)
    for z in (2.065,2.314):
        g.tube([(.49,.181,z),(.49,.347,z)],[.030,.030],GOLD,16)
    human_face(g,"knight")
    # 앞면을 들어 올린 투구. 턱과 눈선은 열린 상태로 귀 뒤에만 볼가리개가 내려간다.
    g.form([(0,-.002,3.531,.211,.243,0),(0,-.006,3.550,.214,.244,0),
            (0,-.016,3.604,.194,.206,0),(0,-.044,3.678,.126,.139,0),
            (0,-.070,3.735,.012,.021,0)],PATINA,40)
    for side in (-1,1):
        g.panel([(side*.141,-.147,3.567),(side*.187,-.079,3.56),(side*.181,.017,3.533),
                 (side*.170,.026,3.441),(side*.175,-.030,3.278),(side*.144,-.121,3.30)],
                (-side*.023,0,0),PATINA)
        g.cord([(side*.175,-.025,3.29),(side*.183,.025,3.43),(side*.185,.022,3.532)],.009,GOLD)
    g.cord([(0,.240,3.535),(0,.204,3.592),(0,.121,3.658),(0,-.070,3.735)],.012,GOLD)
    g.form([(0,-.003,3.533,.212,.244,0),(0,-.004,3.545,.216,.246,0)],GOLD,48)
    # 앞으로 떨어진 장검과 몸 밖에 세운 연모양 방패.
    x,y=-.30,.415
    g.loft([[(x-w,y,z),(x,y+d,z),(x+w,y,z),(x,y-d,z)] for z,w,d in
            [(.507,.006,.005),(.681,.044,.017),(1.83,.072,.022),(1.98,.084,.025),(2.03,.07,.022)]],STONE,False)
    g.tube([(x,y,2.00),(x,y,2.35)],[.041,.036],PATINA,16)
    g.cord([(x-.203,y,1.986),(x-.128,y,2.044),(x,y,2.06),(x+.128,y,2.044),(x+.203,y,1.986)],.028,GOLD,12)
    g.oval((x,y,2.38),(.062,.051,.066),GOLD)
    edge=[(.328,2.415),(.572,2.512),(.812,2.418),(.847,2.121),(.807,1.68),(.706,1.33),(.525,1.093),(.405,1.345),(.306,1.785),(.285,2.125)]
    shape=[(x,.279+.038*(1-abs(x-.55)/.3),z) for x,z in edge]
    for i,p in enumerate(shape):
        g.panel([p,shape[(i+1)%len(shape)],(.552,.424,1.992)],(0,-.04,0),PATINA)
    g.cord(shape+[shape[0]],.022,GOLD,10)
    g.cord([(.54,.335,2.416),(.553,.432,1.998),(.527,.32,1.16)],.018,GOLD)
    g.shape([(.552,2.256),(.58,2.067),(.678,2.006),(.58,1.98),(.55,1.769),(.524,1.98),(.426,2.006),(.52,2.065)],.427,.019,GOLD)
    g.oval((.552,.454,2.007),(.030,.011,.039),LIGHT,16,10)
    # 장검 뒤의 뾰족한 타바드와 무릎을 지나 이어지는 판금 정강이받이.
    rows=[]
    for z,w,y in [(1.41,.078,.20),(1.48,.161,.22),(1.85,.181,.224),(2.16,.167,.244)]:
        rows.append([(-w-.02,y-.022,z),(w-.02,y-.022,z),(w-.02,y,z),(-.02,y+.05,z-.034),(-w-.02,y,z)])
    g.loft(rows,STONE)
    for side in (-1,1):
        x=.299*side;yy=.112 if side<0 else -.155
        g.panel([(x-.091,yy+.092,.78),(x-.11,yy+.107,1.12),(x-.104,yy+.115,1.31),
                 (x,yy+.145,1.393),(x+.109,yy+.11,1.30),(x+.103,yy+.097,1.08),
                 (x+.077,yy+.103,.78),(x,yy+.156,.73)],(0,-.035,0),STONE)
        for j in (-1,0,1):
            g.cord([(x+j*.044,yy+.138,.808),(x+j*.061,yy+.154,1.085),
                    (x+j*.064,yy+.142,1.282)],.007,GOLD)
        for j in range(3):
            # 방패 중앙의 별에서 뻗는 월계수 두 가지.
            x=.552+side*(.061+.034*j);y=.411-.014*j;z=2.079+.068*j
            g.panel([(x,y,z),(x+side*.047,y-.011,z+.024),(x+side*.075,y-.023,z+.096),
                     (x+side*.021,y-.008,z+.062)],(0,-.009,0),GOLD)
        g.cord([(.552,.436,2.014),(.552+side*.09,.403,2.11),(.552+side*.168,.358,2.29)],.007,GOLD)


def mage(g):
    g.plinth()
    # 한쪽 발을 내민 체중 이동과 뒤로 길게 흐르는 겉옷.
    g.bootleg((-.13,0,2.1),(-.19,.03,1.43),(-.23,.09,.74))
    g.bootleg((.16,0,2.1),(.24,-.10,1.47),(.29,-.14,.74))
    g.form([(.04,-.06,.53,.518,.35,.062),(.046,-.06,.61,.533,.36,.059),
            (.05,-.055,.92,.45,.294,.06),(.068,-.04,1.36,.355,.236,.054),
            (.065,-.015,1.75,.312,.23,.04),(.049,0,2.07,.272,.214,.025),
            (.018,.022,2.32,.261,.195,.024),(-.015,.015,2.65,.32,.20,.021),
            (-.024,0,2.876,.37,.213,.022),(-.012,-.015,2.991,.25,.15,.012)],STONE,96,15)
    g.cape([(.16,-.10,.538,.62,.384,1.78,.088),(.162,-.099,.91,.544,.36,1.76,.143),
            (.124,-.091,1.51,.423,.311,1.78,.16),(.078,-.07,2.09,.35,.269,1.80,.155),
            (.027,-.05,2.51,.34,.255,1.91,.132),(0,-.035,2.82,.42,.241,1.91,.108),
            (-.01,0,3.025,.217,.185,1.85,.04)],.91)
    # 옷깃 가장자리와 비스듬한 성좌 띠.
    for side in (-1,1):
        p=[(side*.193,.129,2.976),(side*.192,.222,2.75),(side*.145,.22,2.40),
           (side*.121+.045,.237,2.10),(side*.15+.061,.241,1.82),(side*.18+.063,.249,1.52),
           (side*.22+.053,.255,1.17),(side*.255+.048,.256,.87)]
        for dx in (-.032,.032):g.cord([(x+dx,y,z) for x,y,z in p],.008,GOLD)
        g.loft([[(x-.039,y-.012,z),(x+.039,y-.012,z),(x+.039,y+.002,z),(x-.039,y+.002,z)] for x,y,z in p],PATINA)
    for i in range(2):
        g.form([(.045,0,2.079+i*.032,.294,.229,0),(.045,0,2.101+i*.032,.294,.231,0)],GOLD,40)
    # 팔꿈치부터 손목과 손등까지 축을 맞추고 커프는 손목 주름에서 끝낸다.
    wrist=Vector((-.535,.115,2.668))
    elbow=Vector((-.407,-.026,2.585))
    cuff=elbow.lerp(wrist,.67)
    sleeve_start=len(g.m)
    g.tube([(-.283,-.043,2.88),(-.354,-.056,2.812),(-.391,-.053,2.677),
            elbow,elbow.lerp(wrist,.28),elbow.lerp(wrist,.52),elbow.lerp(wrist,.55),cuff,elbow.lerp(wrist,.70)],
           [.126,.153,.145,.134,.117,.098,.102,.094,.091],PATINA,32,True)
    for i in range(sleeve_start+5*4*32,len(g.m)-2):g.m[i]=GOLD
    g.m[-1]=GOLD
    g.arm((.33,0,2.85),(.467,.019,2.47),(.383,.295,2.52))
    start=len(g.v)
    g.grip(wrist,(-.636,.218,2.695),.046,True)
    # 실제 손목 절단면만 소매 안으로 연장하여 손등에서 커프까지 같은 피부 표면을 유지한다.
    for i,src in enumerate(g.face_reference[2][0]):
        t=max(0,min(1,(src[2]-1.012)/.040))
        v=Vector(g.v[start+i]);g.v[start+i]=tuple(v+(cuff-wrist)*1.52*t*t)
    g.support_book()
    e=Vector((.465,.03,2.5));w=Vector((.38,.294,2.532))
    g.tube([e,e.lerp(w,.34),e.lerp(w,.64),w],[.138,.163,.174,.151],PATINA,32,True)
    g.tube([e.lerp(w,.91),w],[.161,.153],GOLD,24)
    # 면이 어둡게 물린 점두형 후드. 깊숙한 안쪽에는 금동 점성술 가면이 있다.
    def hood(r,h,y,bottom,tip):
        row=[]
        for i in range(72):
            a=TAU*i/72;s=sin(a);v=cos(a)
            row.append((-.047+r*v*(1-.23*s),y+.032*s+.017*v,3.36+h*s+tip*max(0,s)**8-bottom*max(0,-s)**4))
        return row
    hoodrows=[hood(*v) for v in [(.037,.045,-.31,0,.02),(.219,.252,-.22,.065,.085),
             (.302,.287,-.087,.112,.083),(.294,.297,.033,.119,.078),(.264,.263,.156,.141,.051),
             (.234,.223,.238,.171,.029),(.222,.211,.207,.161,.025),(.194,.188,.065,.13,0)]]
    g.loft(hoodrows,STONE)
    g.cord(hoodrows[-3]+[hoodrows[-3][0]],.009,GOLD)
    human_face(g,"mage")
    # 지팡이와 책을 오가는 별자리 사슬.
    stars=[(-.172,.225,2.861),(-.091,.264,2.801),(.011,.278,2.836),(.098,.257,2.777),(.167,.242,2.806)]
    g.cord(stars,.006,GOLD)
    for j,p in enumerate(stars):
        g.oval(p,(.016,.009,.017),GOLD if j!=2 else LIGHT,16,10)
    # 사선으로 벌린 책은 양쪽 책장 단면과 접힌 모서리, 책등까지 마감한다.
    spine=Vector((.29,.38,2.596));forward=Vector((-.005,.287,.105))
    for side in (-1,1):
        wing=Vector((side*.21,-.013,.077))
        for dz,t,mat in [(-.035,.023,PATINA),(-.003,.036,STONE),(.011,.006,STONE)]:
            a=spine+Vector((0,0,dz))
            quad=[tuple(a),tuple(a+wing),tuple(a+wing+forward),tuple(a+forward)]
            g.panel(quad,(0,0,-t),mat)
        for j in range(3):
            a=spine+wing+forward*.03+Vector((0,0,-.011*j))
            g.cord([tuple(a),tuple(a+forward*.94)],.0035,GOLD,6)
    g.cord([tuple(spine+Vector((0,0,-.029))),tuple(spine+forward+Vector((0,0,-.029)))],.019,GOLD)
    # 지팡이 끝의 열린 초승 형태와 기울어진 황도 고리.
    def staffx(z):return -.582-.025*(z-.54)
    staffy=.218
    g.tube([(staffx(z),staffy,z) for z in [.53,.61,1.10,2.64,3.22,3.34]],
           [.026,.046,.035,.046,.042,.068],PATINA,16)
    for z in [.59,2.62,2.74,3.19,3.265]:
        g.tube([(staffx(z),staffy,z),(staffx(z+.028),staffy,z+.028)],[.054,.055],GOLD,18)
    cx=staffx(3.57)
    for side in (-1,1):
        pts=[(cx,staffy,3.31),(cx+side*.119,staffy,3.415),(cx+side*.177,staffy,3.548),
             (cx+side*.15,staffy,3.70),(cx+side*.074,staffy,3.802)]
        g.tube(pts,[.056,.049,.040,.026,.004],GOLD,13,True)
    orb=Vector((cx,staffy,3.58))
    g.oval(orb,(.093,.093,.093),LIGHT,32,18)
    ring=[tuple(orb+Vector((.135*cos(TAU*i/48),.069*sin(TAU*i/48),.121*sin(TAU*i/48)))) for i in range(49)]
    g.tube(ring,[.010]*49,GOLD,9)
    for k in range(3):
        a=k*TAU/3+.24
        g.oval(tuple(orb+Vector((.136*cos(a),.070*sin(a),.123*sin(a)))),(.018,.018,.018),LIGHT,16,8)


def archer_boot(g,hip,knee,heel):
    """장화와 정강이 갑피를 같은 단면으로 조형하고 장식 띠는 면에 직접 새긴다."""
    h,k,a=map(Vector,(hip,knee,heel))
    start=len(g.v)
    g.tube([h,h.lerp(k,.47),h.lerp(k,.78),k,k.lerp(a,.16)],
           [(.163,.143),(.154,.137),(.144,.13),(.119,.113),(.105,.108)],STONE,32,True)
    for i in range(start,len(g.v)):
        x,y,z=g.v[i];t=max(0,min(1,(z-1.52)/.13));size=1-.46*t*t*(3-2*t)
        center=k.lerp(h,max(0,min(1,(z-k.z)/(h.z-k.z))))
        g.v[i]=(center.x+(x-center.x)*size,center.y+(y-center.y)*size,z)
    rows=[];indices=[]
    for z,rx,ry,toe,crest,material in [
            (.503,.140,.221,.093,0,PATINA),(.514,.150,.237,.096,0,GOLD),
            (.526,.151,.238,.096,0,PATINA),(.559,.148,.233,.095,0,PATINA),
            (.600,.141,.217,.091,0,PATINA),(.639,.128,.190,.079,0,PATINA),
            (.684,.113,.157,.062,0,PATINA),(.726,.105,.126,.037,0,PATINA),
            (.767,.104,.115,.020,0,PATINA),(.786,.110,.122,.013,.003,GOLD),
            (.796,.112,.124,.011,.003,PATINA),(.820,.108,.12,.007,.005,PATINA),
            (.875,.108,.120,0,.009,PATINA),(.941,.117,.132,0,.011,PATINA),
            (1.017,.131,.143,0,.012,PATINA),(1.095,.141,.147,0,.013,PATINA),
            (1.175,.142,.146,0,.013,PATINA),(1.220,.137,.142,0,.016,PATINA),
            (1.249,.143,.147,0,.019,GOLD),(1.259,.143,.147,0,.021,PATINA),
            (1.278,.139,.143,0,.026,PATINA),(1.308,.134,.139,0,.045,PATINA),
            (1.335,.139,.143,0,.069,GOLD),(1.347,.139,.143,0,.071,PATINA),
            (1.356,.135,.139,0,.072,PATINA)]:
        center=a.lerp(k,max(0,min(1,(z-a.z)/(k.z-a.z))))
        ring=[]
        for j in range(48):
            u=TAU*j/48;front=max(0,sin(u))
            shin=max(0,min(1,(z-.79)/.20,(1.38-z)/.10))
            ridge=crest*front**9+.016*shin*front**16
            ring.append((center.x+rx*cos(u),center.y+toe+(ry+ridge*.43)*sin(u),
                         z+crest*front**3))
        rows.append(ring);indices.append(material)
    start=len(g.m);g.loft(rows,PATINA)
    for i,material in enumerate(indices[1:]):
        g.m[start+48*i:start+48*(i+1)]=[material]*48
    surface=BVHTree.FromPolygons(g.v,g.f[start:])
    for side in (-1,1):
        trace=[]
        for i in range(21):
            t=i/20;z=.87+.40*t;center=a.lerp(k,(z-a.z)/(k.z-a.z))
            x=center.x+side*(.005+.084*t**.8)
            hit,normal,_,_=surface.ray_cast(Vector((x,1,z)),Vector((0,-1,0)))
            trace.append(tuple(hit+normal*.001))
        g.tube(trace,[.0017+.0024*sin(pi*i/20) for i in range(21)],GOLD,8)


def archer_skirt(g):
    """양 허벅지를 넉넉히 덮는 세 단의 판과 허리띠를 이어서 빚는다."""
    rows=[];mats=[]
    for z,rx,ry,overhang,wave,mat in [
            (1.657,.448,.304,.009,1,GOLD),(1.666,.448,.304,.013,1,GOLD),
            (1.679,.446,.301,.012,.98,PATINA),(1.730,.431,.293,.008,.85,PATINA),
            (1.803,.415,.281,.005,.66,PATINA),(1.837,.409,.275,.003,.58,PATINA),
            (1.842,.421,.287,.008,.57,GOLD),(1.854,.423,.287,.008,.55,GOLD),
            (1.873,.421,.285,.007,.51,PATINA),(1.950,.397,.272,.003,.33,PATINA),
            (1.981,.386,.265,.002,.23,PATINA),(1.986,.397,.276,.005,.22,GOLD),
            (1.995,.398,.276,.006,.21,GOLD),(2.019,.391,.270,.005,.16,PATINA),
            (2.074,.373,.256,.003,.07,PATINA),(2.097,.363,.249,.001,0,PATINA),
            (2.102,.371,.254,.001,0,GOLD),(2.113,.372,.255,0,0,GOLD),
            (2.126,.369,.254,0,0,PATINA),(2.170,.354,.246,0,0,PATINA),
            (2.18,.352,.245,0,0,GOLD),(2.191,.349,.243,0,0,GOLD),
            (2.196,.344,.238,0,0,PATINA)]:
        row=[]
        for i in range(112):
            a=TAU*i/112;flute=(.5+.5*cos(12*a+.42))**2
            depth=overhang*flute
            row.append((.022+(rx+depth+.027*wave)*cos(a),-.012+(ry+depth+.022*wave)*sin(a),
                        z+wave*(.046*cos(a)-.028*sin(a)-.042*flute)+.015*cos(a)))
        rows.append(row);mats.append(mat)
    start=len(g.m);g.loft(rows,PATINA)
    for i,mat in enumerate(mats[1:]):g.m[start+112*i:start+112*(i+1)]=[mat]*112
    surface=BVHTree.FromPolygons(g.v,g.f[start:])
    for z,width in [(1.935,.298),(1.789,.314)]:
        for k in (-2,-1,0,1,2):
            x=.022+k*width*.5
            hit,normal,_,_=surface.ray_cast(Vector((x,1,z+.027*k/2)),Vector((0,-1,0)))
            if hit is not None:
                center=hit+normal*.004
                g.oval(center,(.009,.009,.009),GOLD,16,8)


def archer(g):
    g.plinth()
    archer_boot(g,(-.09,.02,2.09),(-.285,.091,1.42),(-.435,.169,.74))
    archer_boot(g,(.17,-.054,2.13),(.306,-.141,1.465),(.41,-.20,.74))
    chest_start=len(g.f)
    torso(g,STONE,.028,neck=False)
    # 인체 원형의 실제 목을 옷 안까지 연장하고 몸통의 상단은 깃 아래로 낮춘다.
    for i in set(v for face in g.f[chest_start:] for v in face):
        x,y,z=g.v[i];t=max(0,min(1,(z-2.98)/.088))
        g.v[i]=(x*(1-.32*t),y*(1-.32*t),z-.071*t)
    neck_start=len(g.f)
    human_face(g,"archer")
    neck_skin=BVHTree.FromPolygons(g.v,g.f[neck_start:])
    # 한쪽만 내려오는 바람막이와 비대칭 허리 갑주.
    g.cape([(.24,-.234,.83,.353,.235,.98,.34),(.203,-.225,1.28,.326,.245,1.06,.39),
            (.149,-.124,1.79,.308,.235,1.14,.27),(.106,-.083,2.27,.307,.213,1.36,.19),
            (.077,-.049,2.68,.342,.232,1.57,.10),(.04,-.043,2.91,.417,.220,1.74,.08),
            (.018,0,2.978,.15,.153,1.72,.04)],1.4)
    # 머리 원형의 비대칭 쇄골과 망토까지 드리운 표면에 목가리개를 입힌다.
    skin=BVHTree.FromPolygons(g.v,g.f[chest_start:])
    folded=[]
    for t in [0,.025,.09,.18,.28,.38,.48,.58,.68,.78,.88,.945,.982,1]:
        row=[]
        for i in range(96):
            a=TAU*i/96
            z=2.969+.143*t-.068*sin(a)-.016*cos(a)+.008*sin(2*a)
            rx=.41*(1-t)+.15*t;ry=.248*(1-t)+.123*t
            direction=Vector((rx*cos(a),ry*sin(a),0));radius=direction.length
            direction.normalize();center=Vector((-.014,.003,z))
            hit=skin.ray_cast(center+direction,-direction)[0]
            if hit is not None:radius=max(radius,(hit-center).dot(direction)+.030)
            if t>.68:
                throat=neck_skin.ray_cast(center+direction,-direction)[0]
                if throat is not None:
                    blend=(t-.68)/.32
                    radius=radius*(1-blend)+((throat-center).dot(direction)+.006)*blend
            row.append(tuple(center+direction*radius))
        folded.append(row)
    # 속면도 목 둘레를 따라서 감아 목구멍을 가로지르는 평평한 마개가 보이지 않게 한다.
    outer=len(folded);start=len(g.m)
    for row in reversed(folded[:]):
        folded.append([(x*.90,y*.88,z-.006) for x,y,z in row])
    g.loft(folded,PATINA)
    for ring in [0,outer-3,outer-2,outer-1]:
        g.m[start+ring*96:start+(ring+1)*96]=[GOLD]*96
    archer_skirt(g)
    # 어깨에서 골반으로 가로지르는 가죽 띠 위에 작은 청동 화살깃을 박는다.
    # 삼각근 위에 포개지는 가죽 반소매의 폭은 팔을 당긴 쪽과 뻗은 쪽이 서로 다르다.
    for points,radii in [
            ([(-.214,-.024,2.882),(-.324,-.017,2.881),(-.415,.004,2.867),(-.462,.015,2.860),
              (-.468,.017,2.859),(-.482,.022,2.857),(-.487,.024,2.856)],[.151,.155,.139,.127,.130,.125,.120]),
            ([(.228,-.035,2.879),(.345,-.047,2.917),(.427,-.060,2.951),(.475,-.072,2.972),
              (.480,-.074,2.974),(.497,-.078,2.982),(.503,-.079,2.984)],[.158,.163,.150,.135,.138,.135,.129])]:
        seam=len(g.m)
        g.tube(points,radii,PATINA,40,True)
        for i in range(seam+3*4*40,len(g.m)-2):g.m[i]=GOLD
        g.m[-1]=GOLD
    chest=BVHTree.FromPolygons(g.v,g.f[chest_start:])
    rows=[];edges=[[],[]]
    for i in range(61):
        t=max(0,(i-18)/42);x=.298-.462*t;z=2.915-.760*t
        row=[]
        for offset,lift in [(-.034,-.004),(.034,-.004),(.034,.007),(.029,.011),(0,.012),(-.029,.011),(-.034,.007)]:
            a=max(0,(18-i)/18)*pi*.88
            px=x+.83*offset;pz=z-.55*offset*cos(a)
            direction=Vector((0,cos(a),sin(a)));center=Vector((px,-.025,pz))
            hit,normal,_,_=chest.ray_cast(center+direction,-direction)
            row.append(tuple(hit+normal*lift))
        rows.append(row)
        for j,k in enumerate([3,5]):edges[j].append(row[k])
        if i in [24,38,52]:
            px,py,pz=row[4];g.oval((px,py+.002,pz),(.012,.009,.012),GOLD,18,10)
    g.loft(rows,PATINA)
    for edge in edges:g.tube(edge[:-1],[.003]*(len(edge)-1),GOLD,8)
    # 허리 고리에 걸리는 띠의 둥근 끝과 체결못을 허리 표면으로 투영한다.
    outline=[(-.210,2.139),(-.19,2.119),(-.158,2.124),(-.133,2.154),
             (-.137,2.178),(-.157,2.192),(-.18,2.185),(-.204,2.161)]
    profile=[]
    for x,z in outline:
        hit=chest.ray_cast(Vector((x,1,z)),Vector((0,-1,0)))[0]
        profile.append((x,hit.y+.021,z))
    g.panel(profile,(0,-.024,0),GOLD)
    hit=chest.ray_cast(Vector((-.173,1,2.156)),Vector((0,-1,0)))[0]
    g.oval((-.173,hit.y+.024,2.156),(.017,.008,.020),PATINA,20,10)
    # 활을 든 팔은 뻗고 시위를 잡은 팔꿈치는 반대로 젖힌다.
    g.tube([(-.21,-.026,2.882),(-.34,-.012,2.879),(-.424,.003,2.866),
            (-.509,.038,2.849),(-.59,.073,2.843),(-.64,.099,2.85),
            (-.691,.110,2.869),(-.755,.143,2.885),(-.836,.175,2.907),(-.899,.216,2.929)],
           [(.112,.100),(.136,.139),(.119,.123),(.094,.112),(.086,.086),
            (.071,.074),(.080,.083),(.073,.079),(.059,.058),(.051,.051)],STONE,32,True)
    g.tube([(.233,-.032,2.87),(.355,-.048,2.916),(.443,-.061,2.955),
            (.523,-.084,2.995),(.616,-.106,3.047),(.68,-.099,3.082),
            (.7054,-.055,3.091),(.656,.011,3.103),(.58,.084,3.11),
            (.497,.166,3.121),(.427,.246,3.125)],
           [.12,.145,.134,.114,.092,.087,.088,.094,.091,.067,.054],STONE,36,True)
    g.grip((-.89,.213,2.927),(-.969,.239,2.947),.044,False)
    g.draw_string()
    # 활시위에 닿는 안쪽 팔뚝에는 가는 테를 두른 가죽 보호대를 댄다.
    for a,b,radii in [((-.684,.109,2.866),(-.842,.179,2.91),[.095,.097,.082,.067]),
                      ((.625,.042,3.106),(.488,.179,3.12),[.100,.100,.083,.068])]:
        a,b=Vector(a),Vector(b)
        g.tube([a,a.lerp(b,.10),a.lerp(b,.68),b],radii,PATINA,36)
        g.tube([a,a.lerp(b,.06)],[radii[0]+.003,radii[1]+.001],GOLD,36)
        g.tube([a.lerp(b,.94),b],[radii[-1]+.005,radii[-1]+.003],GOLD,36)
    # 정찰모의 챙은 이마 위에, 매의 깃은 귀 뒤에 두어 당겨진 시위와 눈선을 읽게 한다.
    g.form([(-.093,.013,3.532,.218,.196,0),(-.092,.010,3.549,.219,.197,0),
            (-.081,-.002,3.619,.194,.172,0),(-.063,-.031,3.684,.124,.121,0),
            (-.051,-.054,3.709,.025,.032,0)],PATINA,36)
    for j in range(4):
        x=.045+j*.016;z=3.50-j*.038
        g.panel([(x,-.099,z),(x+.085,-.071,z+.039),(x+.145,-.16,z+.089),
                 (x+.10,-.197,z-.033),(x+.034,-.145,z-.057)],(0,-.016,0),STONE)
    for dx,yy,z in [(-.02,-.006,3.56),(.023,-.034,3.51)]:
        g.tube([(dx,yy,z),(dx+.065,yy-.076,z+.133),(dx+.139,yy-.156,z+.218),(dx+.196,yy-.258,z+.255)],
               [(.030,.022),(.050,.025),(.035,.021),(.003,.003)],STONE,12,True)
    # 등 뒤 화살통의 사선과 서로 다른 높이의 화살깃.
    qa=Vector((.005,-.37,1.87));qb=Vector((.499,-.32,3.135));qd=(qb-qa).normalized()
    g.tube([qa,qa.lerp(qb,.15),qa.lerp(qb,.94),qb],[.072,.127,.139,.145],PATINA,26)
    g.tube([qa.lerp(qb,.927),qb],[.147,.153],GOLD,26)
    for j in range(5):
        a=TAU*j/5
        end=qb+qd*(.43+.066*cos(a))+Vector((.083*cos(a),.081*sin(a),0))
        g.tube([tuple(end-qd*.54),tuple(end)],[.010,.009],GOLD,8)
        for side in (-1,1):
            wing=Vector((.046*side,0,.016))
            g.panel([tuple(end),tuple(end-qd*.14+wing),tuple(end-qd*.22+wing),tuple(end-qd*.18)],
                    (0,.008,0),STONE)
    # 이중 만곡을 가진 장궁과 한 개의 시위, 옆으로 뻗은 화살의 날.
    cx,cy,cz=-.969,.239,2.956
    tips=[]
    for side in (-1,1):
        pts=[(cx,cy,cz),(cx-.037,cy,cz+.19*side),(cx-.014,cy,cz+.42*side),
             (cx+.043,cy,cz+.652*side),(cx+.157,cy,cz+.841*side),(cx+.241,cy,cz+.919*side),
             (cx+.237,cy,cz+.986*side)]
        g.tube(pts,[(.035,.031),(.041,.033),(.046,.032),(.042,.026),(.030,.021),(.018,.016),(.009,.008)],GOLD,14,True)
        tips.append(pts[-1])
    g.tube([(cx,cy,cz-.098),(cx,cy,cz+.098)],[.044,.044],PATINA,18)
    nock=(.291,.315,3.108)
    g.tube([tips[0],nock,tips[1]],[.0085,.010,.0085],PATINA,8)
    arrowtip=Vector((-1.365,.25,2.918))
    g.tube([nock,tuple(arrowtip)],[.011,.012],STONE,10)
    g.panel([tuple(arrowtip+Vector((.018,0,.043))),tuple(arrowtip-Vector((.116,0,.006))),
             tuple(arrowtip-Vector((-.018,0,.042))),tuple(arrowtip+Vector((.042,0,0)))],(0,.014,0),LIGHT)


def build(project,only=None):
    project=Path(project);target=project/"Assets/08.Models/Environment/PilgrimVaultHQ/Order"
    win=bpy.context.window;previous=win.scene;scene=bpy.data.scenes.new("순례단 삼인의 서약");win.scene=scene
    try:
        mats=[]
        for name,color,metal,rough in [("OrderLimestone",(.41,.38,.31,1),0,.81),
                ("OrderBronze",(.35,.171,.068,1),.70,.39),("OrderVerdigris",(.059,.103,.096,1),.46,.56),
                ("OrderRadiance",(.12,.41,.43,1),.13,.29)]:
            mat=bpy.data.materials.get(name)
            if mat:
                mats.append(mat)
                continue
            mat=bpy.data.materials.new(name);mat.use_nodes=True
            bs=next(n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
            bs.inputs["Base Color"].default_value=color;bs.inputs["Metallic"].default_value=metal;bs.inputs["Roughness"].default_value=rough
            if name=="OrderLimestone":
                for kind in ("Albedo","Normal"):
                    tex=mat.node_tree.nodes.new("ShaderNodeTexImage")
                    tex.image=bpy.data.images.load(str(target.parent/("PilgrimLimestone_"+kind+".png")),check_existing=True)
                    if kind=="Albedo":mat.node_tree.links.new(tex.outputs["Color"],bs.inputs["Base Color"])
                    else:
                        tex.image.colorspace_settings.name="Non-Color";norm=mat.node_tree.nodes.new("ShaderNodeNormalMap")
                        norm.inputs["Strength"].default_value=.42;mat.node_tree.links.new(tex.outputs["Color"],norm.inputs["Color"])
                        mat.node_tree.links.new(norm.outputs["Normal"],bs.inputs["Normal"])
            if name=="OrderRadiance":bs.inputs["Emission Color"].default_value=(.31,.88,.9,1);bs.inputs["Emission Strength"].default_value=1.5
            mats.append(mat)
        reference=read_face_reference(project)
        for builder,name in [(knight,"OrderKnight"),(mage,"OrderMage"),(archer,"OrderArcher")]:
            if only is not None and name not in only:continue
            g=Sculpt();g.face_reference=reference;builder(g);g.export(scene,mats,target,name)
    finally:win.scene=previous
    return scene
