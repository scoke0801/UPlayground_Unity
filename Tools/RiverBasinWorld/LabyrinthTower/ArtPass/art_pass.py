import bpy, bmesh, math, json, random
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,radians,atan2,sqrt
D=Path(__file__).resolve().parent
import atexit, os
lock=D/'.art_render.lock'
with lock.open('x') as handle:handle.write(str(os.getpid()))
atexit.register(lock.unlink,missing_ok=True)
s=bpy.context.scene
s.name='Observatory of the High Waters'
random.seed(29)
up=Vector((0,0,1))
def coll(name):
 c=bpy.data.collections.new(name);s.collection.children.link(c);return c
architecture=coll('06 Cut stone arcades');rooms=coll('07 Water observatory');accents=coll('08 Instruments and bronze');proof=coll('09 Art views')
def mat(name,color,metal=0,rough=.8):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;n=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 n.inputs['Base Color'].default_value=(*color,1);n.inputs['Metallic'].default_value=metal;n.inputs['Roughness'].default_value=rough
 return m
stone=mat('Pale bedded limestone',(.68,.59,.46));slate=mat('Basalt and silt',(.085,.125,.13));trim=mat('Honed limestone',(.55,.46,.31));bronze=mat('Worn bronze',(.34,.17,.052),.68,.32);patina=mat('Verdigris in channels',(.045,.23,.19),.48,.57);black=mat('Shadow in drain',(.022,.035,.032));ochre=mat('Weathered ochre gauge',(.62,.29,.08));paving=mat('Limestone flags',(.45,.41,.34))
im=bpy.data.images.load(str(D/'Limestone_Albedo.png'));im.pack();im.filepath='//Limestone_Albedo.png'
for m,tint in [(stone,(.76,.82,.80,1)),(paving,(.57,.61,.62,1))]:
 nt=m.node_tree;n=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');imn=nt.nodes.new('ShaderNodeTexImage');imn.image=im
 mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.86;mix.inputs[2].default_value=tint
 nt.links.new(imn.outputs['Color'],mix.inputs[1]);nt.links.new(mix.outputs[0],n.inputs['Base Color'])
def uv(o):
 me=o.data;uv=me.uv_layers.new(name='Masonry meters')
 for f in me.polygons:
  no=f.normal;axis=max(range(3),key=lambda k:abs(no[k]))
  for j in f.loop_indices:
   p=me.vertices[me.loops[j].vertex_index].co
   uv.data[j].uv=((p.y if axis==0 else p.x)/3.1,(p.y if axis==2 else p.z)/3.1)
for m,colors,scale in [(bronze,((.105,.071,.035,1),(.49,.244,.087,1)),3.8),(patina,((.055,.075,.057,1),(.098,.255,.19,1)),5.2),(trim,((.30,.252,.176,1),(.66,.588,.46,1)),2.4),(slate,((.059,.070,.064,1),(.19,.218,.204,1)),3.4)]:
 nt=m.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
 tc=nt.nodes.new('ShaderNodeTexCoord');noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=scale;noise.inputs['Detail'].default_value=3.2
 nt.links.new(tc.outputs['Object'],noise.inputs['Vector'])
 ramp=nt.nodes.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].color=colors[0];ramp.color_ramp.elements[1].color=colors[1]
 nt.links.new(noise.outputs['Fac'],ramp.inputs[0]);nt.links.new(ramp.outputs[0],bs.inputs['Base Color'])
def assign(o,m):
 o.data.materials.clear();o.data.materials.append(m);o.color=m.diffuse_color
 if m in [stone,paving]:uv(o)
floor_names=['Entry','Outer ring','Crossing','Inner ring','Lower ascent','First bridge','Middle west','Second bridge','Middle east','Third bridge','Upper circuit','Crown approach','Lookout']
paths={}
for name in floor_names:
 o=s.objects[name];v=o.data.vertices;paths[name]=[(v[i].co.copy(),v[i+1].co.copy()) for i in range(0,len(v),4)]
P=[(a+b)/2 for j,(name,rows) in enumerate(paths.items()) for a,b in (rows if j==0 else rows[1:])]
branches=[]
for name in ['Outer ring','Inner ring','Middle west']:
 o=s.objects[name+' belvedere'];v=o.data.vertices
 a=(v[0].co+v[1].co)/2;b=(v[-4].co+v[-3].co)/2
 n=(b-a).normalized();t=Vector((n.y,-n.x,0));branches.append((a,n,t))
for o in list(s.objects):
 if o.type!='MESH':continue
 if any(x in o.name for x in ['Outer gallery pilaster','Upper arcade pier','Lower outer buttress','Courtyard buttress','Crown arch foundation','Scale','scale figure','Outer enclosure']):bpy.data.objects.remove(o,do_unlink=True);continue
 if 'belvedere' in o.name or any(o.name.startswith(n) and ('end parapet' in o.name or 'side parapet' in o.name) for n in ['Outer ring','Inner ring','Middle west']):bpy.data.objects.remove(o,do_unlink=True);continue
 assign(o,paving if o.name in floor_names or 'belvedere' in o.name else stone)
def batch(name,c):
 global V,F,M,group,groupname
 V=[];F=[];M=[];group=c;groupname=name
materials=[stone,slate,trim,bronze,patina,black,ochre,paving]
def shape(v,f,m):
 j=len(V);V.extend(v);F.extend([[j+i for i in face] for face in f]);M.extend([materials.index(m)]*len(f))
def finish():
 me=bpy.data.meshes.new(groupname);me.from_pydata(V,[],F);me.update()
 for m in materials:me.materials.append(m)
 for f,idx in zip(me.polygons,M):f.material_index=idx
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free()
 o=bpy.data.objects.new(groupname,me);group.objects.link(o);uv(o);return o
def solid(rows,m):
 n=len(rows[0]);vs=[v for row in rows for v in row];fs=[tuple(range(n)),tuple(range(len(vs)-n,len(vs)))]
 for i in range(len(rows)-1):
  for j in range(n):fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 shape(vs,fs,m)
def block(p,u,v,w,d,h,m):
 solid([[p+u*(i*w/2)+v*(j*d/2)+up*z for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for z in [0,h]],m)
def beam(a,b,r,m,segments=8,r2=None):
 d=(b-a).normalized();u=d.cross(up if abs(d.z)<.9 else Vector((1,0,0))).normalized();v=d.cross(u);r2=r if r2 is None else r2
 solid([[p+(u*cos(i*2*pi/segments)+v*sin(i*2*pi/segments))*rr for i in range(segments)] for p,rr in [(a,r),(b,r2)]],m)
def pol(r,a,z):return Vector((r*cos(a),r*sin(a),z))
def ringband(r,th,a,b,z,h,m,count=0):
 steps=count or max(1,math.ceil((b-a)*r/1.7))
 solid([[pol(rad,q,zz) for rad,zz in [(r-th/2,z),(r+th/2,z),(r+th/2,z+h),(r-th/2,z+h)]] for q in [a+(b-a)*k/steps for k in range(steps+1)]],m)
def archseg(p,u,v,r,h,th,depth,a,b,m):
 solid([[p+u*(rr*cos(q))+up*(hh*sin(q))+v*(d*depth/2) for rr,hh,d in [(r,h,-1),(r+th,h+th,-1),(r+th,h+th,1),(r,h,1)]] for q in [a,(a+b)/2,b]],m)
def arch(p,u,v,r,h,th,depth,m,n=15,stop=pi):
 for i in range(n):
  a=stop*i/n+.004;b=stop*(i+1)/n-.004;archseg(p,u,v,r,h,th,depth,a,b,trim if i%5==2 and m==stone else m)
def hoop(p,u,v,r,th,m,ratio=1,count=36):
 normal=u.cross(v).normalized();rows=[]
 for i in range(count+1):
  a=i*2*pi/count;center=p+u*r*cos(a)+v*r*ratio*sin(a)
  radial=((u*-sin(a)+v*ratio*cos(a)).cross(normal)).normalized()
  rows.append([center+radial*th*cos(j*pi/5)+normal*th*sin(j*pi/5) for j in range(10)])
 solid(rows,m)
def jagged_facade(r,z,h,count,skip,layer):
 batch(layer,architecture)
 period=2*pi/count
 for j in range(count):
  if j in skip:continue
  a=period*j;b=a+period;mid=(a+b)/2;u=pol(1,mid+pi/2,0);v=pol(1,mid,0);span=2*r*sin(period/2);pw=1.8 if r>30 else 1.45
  for side in ([a,b] if (j+1)%count in skip else [a]):
   p=pol(r,side,z);sideu=pol(1,side+pi/2,0);sidev=pol(1,side,0)
   block(p,sideu,sidev,pw,2.3,h*.56,stone)
   for dz,ww,hh in [(0,.75,.48),(.5,.4,.35),(h*.55-.36,.50,.38)]:
    block(p+up*dz,sideu,sidev,pw+ww,2.3+ww,hh,trim)
  spring=z+h*.55;vault=h*.31;rr=(span-pw)*.5
  arch(pol(r*cos(period/2),mid,spring),u,v,rr,vault,.75,2.25,stone,13)
  # 스팬드럴은 실제 개구부 윗곡선을 따라 코니스까지 채운다.
  rows=[]
  for k in range(19):
   t=k/18;x=(t-.5)*span;bottom=spring+(vault+.65)*sqrt(max(0,1-(x/(rr+.75))**2))
   rows.append([pol(r*cos(period/2),mid,zz)+u*x+v*y for zz,y in [(bottom,-.85),(bottom,.85),(z+h,.85),(z+h,-.85)]])
  solid(rows,stone)
  for dz,th,hh,m in [(h-.7,2.6,.40,slate),(h-.3,2.9,.3,trim)]:ringband(r,th,a,b,z+dz,hh,m)
 finish()
# 기단 석축의 수평 코스와 2단 버팀벽
ang=atan2(branches[0][0].y,branches[0][0].x)
batch('Terraced hydraulic retaining walls',architecture)
for a,b in [(-pi/2+.092,ang-.078),(ang+.078,3*pi/2-.092)]:
 ringband(61.7,1.7,a,b,-.28,7.3,stone)
 for z,th,h,m in [(-6.95,3.1,.7,slate),(-4.1,2.3,.42,trim),(-1.2,2.6,.55,slate),(6.7,2.15,.45,trim)]:
  ringband(62,th,a,b,z,h,m)
for i in range(36):
 a=i*2*pi/36
 if abs(math.atan2(sin(a-ang),cos(a-ang)))<.12 or abs(a-3*pi/2)<.13:continue
 p=pol(62.2,a,-7);u=pol(1,a+pi/2,0);v=pol(1,a,0)
 block(p,u,v,2.7,3,7,stone);block(p+up*6.9,u,v,3.1,3.6,.54,trim)
finish()
# 각 높이마다 베이의 수와 붕괴 범위를 달리한다.
for args in [(45,0,16,18,set(),'Lower flood arcade'),(41.4,16,24,16,set(),'Intake clerestory'),(39.8,40,25,16,set(),'First crossing arcade'),(38,65,27,14,{8},'Survey gallery I'),(36.8,92,28,14,{8},'Survey gallery II'),(34.7,120,23,14,{7,8},'Wind gallery'),(32.4,143,22,14,{7,8},'Upper wind gallery'),(28.9,165,18,14,{3,7,8},'Crown belvedere')]:
 if args[-1]=='Crown belvedere':args=(30.2,*args[1:])
 jagged_facade(*args)
batch('Corbelled ring foundations',architecture)
for r0,r1,z,cut in [(45,41.4,16,False),(41.4,39.8,40,False),(39.8,38,65,False),(38,36.8,92,True),(36.8,34.7,120,True),(34.7,32.4,143,True),(32.4,28.9,165,True)]:
 for k in range(4):
  if z==165:r1=30.2
  edge=r1+(r0-r1)*k/4;wid=r0-edge+2.0
  for a,b in ([(0,pi),(9*pi/7,2*pi)] if cut else [(0,2*pi)]):
   ringband((r0+edge)/2,wid,a,b,z-.38*(k+1),.39,trim if k==3 else stone)
for ab in [62,102,218,267]:
 q=radians(ab);p=pol(15,q,-.2);u=pol(1,q+pi/2,0);v=pol(1,q,0)
 block(p,u,v,2.4,2.0,183,stone)
 for z in [18,40,65,92,120,143,165,182]:
  block(p+up*z,u,v,3.0,2.8,.45,trim)
ringband(15,2.8,0,2*pi,181.6,1.4,stone)
finish()
# 정문의 깊은 석조 아치와 닳은 청동 물높이 문장
batch('Gate dressed archivolts',architecture);X=Vector((1,0,0));Y=Vector((0,1,0))
# 부지의 남동 접근 고도에 맞춰 문턱에서 완만하게 낮아지는 진입 석축.
solid([[Vector((x,y,z)) for x,z in [(-w,h),(w,h),(w,-7.28),(-w,-7.28)]] for y,w,h in [(-62.45,5.62,-.015),(-67.5,6.0,-.13),(-74.8,7.9,-.30)]],paving)
for sg in [-1,1]:
 for y,x,h in [(-63.4,5.6,0),(-67.5,6,-.13),(-73,7.45,-.26)]:
  p=Vector((sg*x,y,h));block(p,X,Y,.88,1.15,.64,stone);block(p+up*.64,X,Y,1.0,1.27,.13,trim)
for y,rr,th,depth in [(-62.65,5.38,.79,.5),(-63,6.12,.38,.52),(-63.15,6.44,.24,.32)]:
 arch(Vector((0,y,8)),X,Y,rr,rr,th,depth,stone,23)
 for sg in [-1,1]:
  p=Vector((sg*(rr+th/2),y,0));block(p,X,Y,th,depth,8,stone)
  for z in [.12,1.1,7.6]:block(p+up*z,X,Y,th+.32,depth+.35,.32,trim)
finish()
# 교량 아래로 양쪽 교대가 받치는 낮은 분절 아치
for name in ['First bridge','Second bridge','Third bridge']:
 rs=paths[name];a=(rs[0][0]+rs[0][1])/2;b=(rs[-1][0]+rs[-1][1])/2
 u=(b-a).normalized();v=u.cross(up).normalized();mid=(a+b)/2;half=(a-b).length/2
 batch(name+' radial stone vault',architecture)
 arch(mid-up*9,u,v,half,7.8,.74,5.65,stone,35)
 for j in range(1,16):
  t=j/16;x=(2*t-1)*half;z=7.8*sqrt(max(0,1-(x/half)**2))
  if z<7.7:block(mid+u*x+up*(z-8.45),u,v,.65,5.5,7.7-z,stone)
 finish()
# 난간 모서리의 덮개와 계측용 청동 띠
batch('Parapet coping and witness rings',architecture)
for o in list(s.objects):
 if not o.name.startswith('Continuous parapet'):continue
 vs=o.data.vertices;rows=[]
 for i in range(0,len(vs),4):
  a=vs[i].co.copy();b=vs[i+1].co.copy();n=(b-a).normalized()*.075
  rows.append([a-n,b+n,b+n+up*.13,a-n+up*.13])
 solid(rows,trim)
finish()
def cam(name,eye,target,lens=28):
 data=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,data);proof.objects.link(o);o.location=eye;o.rotation_euler=(target-eye).to_track_quat('-Z','Y').to_euler();data.lens=lens;data.clip_end=1500;return o
shots=[];keypoints=[];branchwalk=[]
for j,(a,n,t) in enumerate(branches):
 batch(['01 Tide well and limnimeter','02 Lost float winch','03 Transit survey room'][j],rooms)
 length=[8.6,8.1,8.4][j];w=[7.6,8.2,9.2][j]
 def shift(f,x=0,z=0):return a+n*f+t*x+up*z
 # 세 갈림길 바닥에는 같은 세 줄의 낡은 청동 눈금이 관측실 안쪽으로 이어진다.
 for i in range(3):
  for k in range(3):
   block(shift(-1.7+i*1.45,.72+k*.21,.021),t,n,.065,.22+k*.12,.025,bronze)
 block(shift(length/2,-.0,-.64),t,n,w,length,.655,paving)
 for sg in [-1,1]:
  block(shift(length/2,sg*w/2),t,n,.45,length,1.22,stone)
  block(shift(length/2,sg*w/2,1.22),t,n,.59,length,.18,trim)
 block(shift(length),t,n,w,.43,1.2,stone)
 block(shift(length,0,1.2),t,n,w+.25,.55,.16,trim)
 for f in [.6,length-.5]:
  for sg in [-1,1]:
   q=shift(f,sg*(w/2-.25));block(q,t,n,.77,.79,[4.6,3,4.2][j],stone)
   block(q,t,n,1.1,1.15,.40,trim)
   block(q+up*([4.6,3,4.2][j]-.28),t,n,1.1,1.15,.36,trim)
 if j==0:
  # 보행자가 바깥 벽의 단절을 지나 작은 수위실에 들어간다.
  block(shift(length+.4,0,-6.8),t,n,w+1.6,3,6.8,stone)
  for sg in [-1,1]:block(shift(length-.05,sg*2.55),t,n,2.55,1.1,6.3,stone)
  arch(shift(length-.15,0,2.0),t,n,1.40,1.65,.52,1.0,stone)
  block(shift(length+.42,0,.15),t,n,3.5,.2,3.8,black)
  for k in range(-3,4):
   x=k*.34;beam(shift(length-.49,x,.29),shift(length-.49,x,1.9+1.5*sqrt(max(0,1-(x/1.42)**2))),.055,patina)
  block(shift(length-.65,-2.25,.5),t,n,.85,.12,4.5,slate)
  for k in range(18):block(shift(length-.74,-2.17-(k%3==0)*.085,.69+k*.24),t,n,.23+(k%3==0)*.26,.06,.065,ochre)
  # 유입구 앞의 퇴적받이와 빗물에 씻긴 수평 자국.
  block(shift(length-1.05,0,.028),t,n,3.05,1.05,.08,slate)
  for sg in [-1,1]:block(shift(length-1.03,sg*1.53,.03),t,n,.17,1.15,.22,trim)
  for k in range(7):block(shift(length-1.1,-1.17+k*.39,.103),t,n,.09,.66,.045,patina)
  for f in [1.4,3.5,5.5]:block(shift(f,2.7,.02),t,n,.48,1.5,.04,slate)
  target=shift(length-.55,-.4,2.5)
 elif j==1:
  for x in [-2.1,2.1]:
   block(shift(6.5,x),t,n,.86,1.75,1.5,stone);block(shift(6.5,x,1.4),t,n,1.0,1.85,.26,trim)
   block(shift(6.5,x,1.65),t,n,.60,.72,.36,patina)
   hoop(shift(6.5,x,1.96),n,up,.25,.09,bronze,count=18)
  beam(shift(6.5,-2.45,1.96),shift(6.5,2.45,1.96),.16,bronze)
  for x in [-1.5,1.5]:
   hoop(shift(6.5,x,1.96),n,up,.83,.085,bronze)
   for k in range(6):
    end=shift(6.5,x,1.96)+(n*cos(k*pi/3)+up*sin(k*pi/3))*.80
    beam(shift(6.5,x,1.96),end,.046,patina)
  for k in range(11):hoop(shift(6.5,-.59+k*.115,1.96),n,up,.48,.057,patina,count=18)
  center=shift(4.5,-2.2,.93)
  for k in range(10):
   e=t*cos(k*pi/5)+n*sin(k*pi/5)
   solid([[center+up*(.86*sin(q))+e*(.76*cos(q))+v*.047 for v in [t,n,-t,-n]] for q in [-pi/2+i*pi/12 for i in range(13)]],bronze)
  for z in [-.43,0,.43]:hoop(center+up*z,t,n,.76*sqrt(1-(z/.86)**2),.065,patina)
  for k in range(6):hoop(shift(4.9+k*.18,-1.8+k*.1,.13),n if k%2 else t,up,.14,.037,bronze,ratio=.65,count=12)
  target=shift(5.2,-.3,1.43)
 else:
  for f in [.6,7.9]:
   arch(shift(f,0,4.2),t,n,4.0,2.2,.51,.9,stone)
  block(shift(4.2,-4,3.75),t,n,1.0,8.9,.48,trim)
  block(shift(6.6,0),t,n,2.6,2,1.25,slate)
  block(shift(6.6,0,1.25),t,n,2.87,2.15,.22,trim)
  center=shift(6.6,0,2.5)
  block(shift(6.6,0,.018),t,n,2.95,2.32,.22,stone)
  block(shift(6.6,0,.24),t,n,2.78,2.15,.13,trim)
  block(shift(6.6,0,1.47),t,n,1.55,.85,.20,bronze)
  for x in [-.83,.83]:
   beam(shift(6.6,x*.77,1.59),center+t*x,.068,bronze)
   beam(center+t*x,center+t*x*.45,.047,patina)
  beam(center-up*.9,center,.05,bronze)
  beam(center-t*.9,center+t*.9,.04,bronze)
  hoop(center,t,up,1.05,.105,bronze);hoop(center,t*.75+n*.66,up,.93,.058,patina)
  for k in range(24):
   v=t*cos(k*pi/12)+up*sin(k*pi/12);beam(center+v*.88,center+v*(1.05 if k%3==0 else .96),.025,bronze)
  beam(center-n*.7,center+n*1.25,.15,patina);beam(center+n*1.13,center+n*1.36,.21,bronze)
  target=center
 finish();keypoints.append(target)
 branchwalk.append([shift(i*length/20) for i in range(1,13)])
 shots.append(cam(['Tide gauge','Broken float','Transit chamber'][j],shift(-1.7,-.85,1.75),target,23))
# 왕복로 안쪽에 조망틀을 세운다. 중층 계측기의 실제 위치를 향하는 시준 방향을 저장한다.
def buildtree(objs):
 bm=bmesh.new()
 for o in objs:
  if o.type=='MESH':
   temp=bmesh.new();temp.from_mesh(o.data);temp.transform(o.matrix_world)
   me=bpy.data.meshes.new('ray scratch');temp.to_mesh(me);bm.from_mesh(me);bpy.data.meshes.remove(me);temp.free()
 tree=BVHTree.FromBMesh(bm);bm.free();return tree
tree=buildtree(s.objects)
target=keypoints[2]
choices=[]
for a,b in paths['Lookout'][3:-3]:
 p=(a+b)/2;n=Vector((-p.x,-p.y,0)).normalized()
 for ext in [7.5,9.5,11.5,13.5,15.5]:
  eye=p+n*ext+up*1.92;vec=target-eye
  hit=tree.ray_cast(eye,vec.normalized(),vec.length-.9)[3]
  choices.append((hit is None,hit if hit is not None else vec.length,eye,n,ext,p))
visible,visible_depth,eye,n,extent,deck=max(choices,key=lambda c:(c[0],-c[4] if c[0] else c[1]))
u=Vector((n.y,-n.x,0));axis=(target-eye).normalized();side=axis.cross(up).normalized();vertical=side.cross(axis).normalized()
batch('Summit descending sight vane',accents)
if extent>3.65:
 # 정상 안쪽 난간에 통로를 열고 시준기까지 난간 달린 정비 보행판을 잇는다.
 for ob in list(s.objects):
  if not (ob.name.startswith('Continuous parapet') or ob.name.startswith('Parapet coping')):continue
  bm=bmesh.new();bm.from_mesh(ob.data)
  opening=[f for f in bm.faces if (lambda v: abs(v.dot(u))<1.45 and 2.9<v.dot(n)<4.25 and -.1<v.z<1.5)(f.calc_center_median()-deck)]
  if opening:bmesh.ops.delete(bm,geom=opening,context='FACES');bm.to_mesh(ob.data)
  bm.free()
 length=extent-3.3-.85
 block(deck+n*(3.3+length/2)-up*.41,u,n,3.15,length,.42,paving)
 for sg in [-1,1]:
  p=deck+n*(3.5+length/2)+u*sg*1.48
  block(p,u,n,.19,length-.4,1.16,stone);block(p+up*1.16,u,n,.26,length-.4,.09,trim)
 block(deck+n*(extent-.85),u,n,3.15,.18,1.2,stone)
for x in [-.66,.66]:
 p=eye+side*x-up*1.92-n*1.05
 block(p,u,n,.38,.55,1.0,slate);beam(p+up*.92,eye+side*x,.085,bronze)
hoop(eye,side,vertical,.69,.093,patina);hoop(eye+axis*.22,side,vertical,.53,.047,bronze)
for sg in [-1,1]:
 beam(eye+side*(sg*.67),eye+side*(sg*.40),.039,bronze)
beam(eye+axis*.18-vertical*.49,eye+axis*.18-vertical*.32,.034,bronze)
finish()
shots.append(cam('Summit sight',eye-axis*1.2+up*.18,eye+axis*1.8,24))
shots.append(cam('Gate detail',Vector((4,-81,3.1)),Vector((0,-59,6)),27))
shots.append(cam('Crossing',pol(11,radians(665),66.7),pol(35,radians(845),81),23))
hero=cam('High water observatory',Vector((200,-330,173)),Vector((0,0,97)),56)
hero.data.type='ORTHO';hero.data.ortho_scale=251;shots.insert(0,hero)
# 맑은 오후의 부드러운 직사광과 하늘 반사광.
world=s.world;world.use_nodes=True;nt=world.node_tree;bg=next(n for n in nt.nodes if n.type=='BACKGROUND')
tex=nt.nodes.new('ShaderNodeTexSky');tex.sky_type='NISHITA' if 'NISHITA' in [i.identifier for i in tex.bl_rna.properties['sky_type'].enum_items] else 'MULTIPLE_SCATTERING'
tex.sun_elevation=radians(36);tex.sun_rotation=radians(-49);tex.sun_disc=False;nt.links.new(tex.outputs[0],bg.inputs[0]);bg.inputs[1].default_value=.24
ld=bpy.data.lights.new('Late afternoon sun','SUN');ld.energy=3.1;ld.angle=radians(12);lo=bpy.data.objects.new(ld.name,ld);proof.objects.link(lo);lo.rotation_euler=(radians(31),radians(-29),radians(-33))
s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.use_denoising=True;s.render.resolution_x=900;s.render.resolution_y=900;s.render.resolution_percentage=100
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':a.spaces.active.region_3d.view_perspective='CAMERA';a.spaces.active.shading.color_type='MATERIAL'
s.camera=hero;bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(D/'LabyrinthTower_Observatory.blend'),copy=True,compress=True)
tree=buildtree(s.objects);fail=[];count=0;head=999
for name,rows in paths.items():
 for i,((l,r),(l2,r2)) in enumerate(zip(rows,rows[1:])):
  p=(l+r)/2;q=(l2+r2)/2;steps=math.ceil((q-p).xy.length/.45)
  for k in range(steps):
   t=(k+.5)/steps;cen=p.lerp(q,t);normal=(l-r).lerp(l2-r2,t).normalized()
   for w in [-2.25,0,2.25]:
    v=cen+normal*w;hit=tree.ray_cast(v+up*.12,up,45)[0];floor=tree.ray_cast(v+up*.65,-up,1.3)[0]
    count+=1
    if hit:head=min(head,hit.z-v.z)
    if floor is None or hit is not None and hit.z-v.z<4:fail.append([name,i,w,list(v)])
branchfail=0
for lane in branchwalk:
 for v in lane:
  hit=tree.ray_cast(v+up*.1,up,4)[0];floor=tree.ray_cast(v+up*.6,-up,1.0)[0]
  if hit or floor is None:branchfail+=1
summit_checks=0;summit_fail=0
for k in range(25):
 for side_offset in [-.75,0,.75]:
  v=deck+n*(1.9+(extent-3.1)*k/24)+u*side_offset
  floor=tree.ray_cast(v+up*.65,-up,1.2)[0]
  above=tree.ray_cast(v+up*.18,up,1.85)[0]
  summit_checks+=1
  if floor is None or above is not None:summit_fail+=1
v=target-eye
sight_hit=tree.ray_cast(eye+v.normalized()*.3,v.normalized(),v.length-1.2)[0]
report={'samples':count,'failed':len(fail),'sample_failures':fail[:15],'branch_samples':sum(map(len,branchwalk)),'branch_failed':branchfail,'headroom_m':head,'summit_to_transit_visible':visible,'summit_sight_clear_m':visible_depth,'triangle_count':sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in s.objects if o.type=='MESH'),'uv_meshes':sum(bool(o.data.uv_layers) for o in s.objects if o.type=='MESH'),'packed_texture':im.packed_file is not None}
report.update(summit_to_transit_visible=sight_hit is None,sight_origin=list(eye),sight_target=list(target),sight_deck_extension_m=extent)
report.update(summit_approach_samples=summit_checks,summit_approach_failed=summit_fail)
(D/'art_validation.json').write_text(json.dumps(report,indent=2),encoding='utf8')
for camera in ([] if os.environ.get('TOWER_GEOMETRY_ONLY') else shots):
 s.camera=camera;s.render.filepath=str(D/(camera.name.replace(' ','_')+'.jpg'));s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=92
 bpy.ops.render.render(write_still=True,scene=s.name)
