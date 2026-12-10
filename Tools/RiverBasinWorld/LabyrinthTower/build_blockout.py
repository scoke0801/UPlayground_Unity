import bpy, math, bmesh, json
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi,radians,ceil
out=Path(__file__).resolve().parent
s=bpy.data.scenes.new('LabyrinthTower_Blockout')
s.unit_settings.system='METRIC'
def col(name):
 c=bpy.data.collections.new(name);s.collection.children.link(c);return c
base=col('01 Foundation');low=col('02 Lower labyrinth');rise=col('03 Ascent and bridges');crown=col('04 Summit');ref=col('05 Scale and cameras')
def mesh(name,v,f,c,color):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);c.objects.link(o);o.color=(*color,1);return o
stone=(.31,.36,.38);walk=(.70,.53,.31);rail=(.44,.51,.51);gold=(.71,.38,.17)
def strip(name,left,right,down,c,color):
 v=[];f=[]
 for a,b in zip(left,right):
  v.extend([a,b,b-Vector((0,0,down)),a-Vector((0,0,down))])
 for i in range(len(left)-1):
  j=4*i
  for k in range(4):f.append((j+k,j+(k+1)%4,j+4+(k+1)%4,j+4+k))
 f.extend([(0,1,2,3),tuple(range(len(v)-4,len(v)))])
 return mesh(name,v,f,c,color)
def polar(r,a,z):return Vector((r*cos(radians(a)),r*sin(radians(a)),z))
def band(name,r1,r2,a,b,top,depth,c,color):
 n=max(1,ceil(abs(b-a)/3))
 return strip(name,[polar(r1,a+(b-a)*i/n,top) for i in range(n+1)],[polar(r2,a+(b-a)*i/n,top) for i in range(n+1)],depth,c,color)
def box(name,x,y,z,w,d,h,c,color):
 return strip(name,[Vector((x-w/2,y-d/2,z+h)),Vector((x-w/2,y+d/2,z+h))],[Vector((x+w/2,y-d/2,z+h)),Vector((x+w/2,y+d/2,z+h))],h,c,color)
band('Retaining plinth',11.9,62.5,-90,270,-.28,7,base,stone)
band('Outer enclosure',60.8,62.5,-85,265,7,7.3,low,stone)
band('Labyrinth partition west',47,49,-80,80,8,8.3,low,stone)
band('Labyrinth partition east',47,49,100,260,8,8.3,low,stone)
P=[]; labels=[]
def add(pt,label):
 if not P or (P[-1]-pt).length>.001:P.append(pt);labels.append(label)
def line(r,a,z,label):add(polar(r,a,z),label)
def arc(r0,r1,a,b,z0,z1,label):
 n=ceil(abs(b-a)/2)
 for i in range(n+1):
  t=i/n
  margin=8/(radians(abs(b-a))*min(r0,r1))
  climb=max(0,min(1,(t-margin)/(1-2*margin)))
  line(r0+(r1-r0)*t,a+(b-a)*t,z0+(z1-z0)*climb,label)
line(62.5,-90,0,'Entry');line(55,-90,0,'Entry')
arc(55,55,-90,90,0,0,'Outer ring');line(40,90,0,'Crossing')
arc(40,36,90,335,0,18,'Inner ring')
arc(36,32,335,665,18,65,'Lower ascent')
def bridge(r,a,z,name):
 line(r,a+180,z,name)
bridge(32,665,65,'First bridge')
arc(32,31,845,1045,65,91,'Middle west');bridge(31,1045,91,'Second bridge')
arc(31,30,1225,1440,91,120,'Middle east');bridge(30,1440,120,'Third bridge')
arc(30,25,1620,2020,120,165,'Upper circuit')
arc(25,22,2020,2210,165,183,'Crown approach')
arc(22,22,2210,2450,183,183,'Lookout')
# 급회전부 양옆에 평탄한 곡선 참을 둔다.
lengths=[0.]
for p,q in zip(P,P[1:]):lengths.append(lengths[-1]+(q-p).length)
from bisect import bisect_right
def along(d):
 j=min(len(P)-2,max(0,bisect_right(lengths,d)-1))
 return P[j].lerp(P[j+1],(d-lengths[j])/(lengths[j+1]-lengths[j]))
turns=[]
for i in range(1,len(P)-1):
 if (P[i]-P[i-1]).normalized().dot((P[i+1]-P[i]).normalized())<.65:turns.append(i)
newp=[];newlabels=[];cursor=0
for i in turns:
 d=lengths[i];trim=6.0;a=along(d-trim);b=along(d+trim)
 while cursor<len(P) and lengths[cursor]<d-trim:
  newp.append(P[cursor]);newlabels.append(labels[cursor]);cursor+=1
 for k in range(13):
  t=k/12;newp.append(a*(1-t)**2+P[i]*(2*t*(1-t))+b*t*t);newlabels.append(labels[i] if t<=.5 else labels[i+1])
 while cursor<len(P) and lengths[cursor]<=d+trim:cursor+=1
P=newp+P[cursor:];labels=newlabels+labels[cursor:]
for branch,portion in [('Inner ring',.45),('Middle west',.48)]:
 ids=[i for i,x in enumerate(labels) if x==branch];center=ids[int(len(ids)*portion)]
 # 가지의 접합부는 평탄하게 펴고 양옆 경사에 여유 길이를 둔다.
 run=[0.]
 for a,b in zip(ids,ids[1:]):run.append(run[-1]+(P[a].xy-P[b].xy).length)
 mid=run[ids.index(center)];lo=P[ids[0]].z;hi=P[ids[-1]].z
 usable=run[-1]-19.2
 for i,d in zip(ids,run):
  left=max(0,min(d-6,mid-3.6-6));right=max(0,min(d-mid-3.6,run[-1]-6-mid-3.6))
  P[i].z=lo+(hi-lo)*(left+right)/usable
def offsets(points):
 ns=[]
 for a,b in zip(points,points[1:]):
  t=b-a;ns.append(Vector((-t.y,t.x,0)).normalized())
 return [ns[0]]+[(a+b).normalized()/max(.2,(a+b).normalized().dot(a)) for a,b in zip(ns,ns[1:])]+[ns[-1]]
N=offsets(P);W=[4.4 if i<2 else 3.65 for i in range(len(P))]
def side(i,v,h):return P[i]+N[i]*v+Vector((0,0,h))
# 구간 경계에서 바닥 끝 단면을 공유한다.
for label in dict.fromkeys(labels):
 ix=[i for i,x in enumerate(labels) if x==label];idx=list(range(max(0,ix[0]-1),ix[-1]+1))
 if len(idx)>1:strip(label,[side(i,W[i],0) for i in idx],[side(i,-W[i],0) for i in idx],.26 if label in ('Entry','Outer ring','Crossing') else .8,low if idx[-1]<220 else rise,walk)
# 전망 가지가 만나는 난간에만 출입구를 연다.
gaps={}
for label,frac,sign in [('Outer ring',.48,-1),('Inner ring',.45,1),('Middle west',.48,1)]:
 ix=[i for i,x in enumerate(labels) if x==label];k=ix[int(len(ix)*frac)];n=N[k].normalized()*sign;t=Vector((n.y,-n.x,0))
 p=P[k]+n*3.5;end=P[k]+n*(5.4 if label=='Outer ring' else 11)
 strip(label+' belvedere',[p+t*3,end+t*3],[p-t*3,end-t*3],.45,low if label!='Middle west' else rise,walk)
 strip(label+' end parapet',[end+t*3+Vector((0,0,1.2)),end-t*3+Vector((0,0,1.2))],[end+t*3-n*.25+Vector((0,0,1.2)),end-t*3-n*.25+Vector((0,0,1.2))],1.2,rise,rail)
 for sg in (-1,1):
  start=p+t*(sg*3)+Vector((0,0,1.2));stop=end+t*(sg*3)+Vector((0,0,1.2))
  strip(label+' side parapet',[start,stop],[start-t*(sg*.25),stop-t*(sg*.25)],1.2,rise,rail)
 gaps[sign,k]=[i for i in range(len(P)-1) if min((P[i]-P[k]).length,(P[i+1]-P[k]).length)<3.2]
for sign in (-1,1):
 starts=[];skip=set(i for (sg,k),ii in gaps.items() if sg==sign for i in ii)
 for i in range(len(P)-1):
  if i in skip:continue
  if not starts or starts[-1][-1]!=i:starts.append([i])
  starts[-1].append(i+1)
 for seq in starts:
  strip('Continuous parapet',[side(i,sign*W[i],1.2) for i in seq],[side(i,sign*(W[i]-.26),1.2) for i in seq],1.2,rise,rail)
def arch(name,x,y,z,r,thick,spring,depth,c,angle=0,start=0,end=180):
 u=Vector((cos(angle),sin(angle),0));v=Vector((-sin(angle),cos(angle),0));o=Vector((x,y,z))
 for sg in [-1,1]:
  p=o+u*sg*(r+thick/2)
  strip(name+' pier',[p-u*thick/2-v*depth/2+Vector((0,0,spring)),p-u*thick/2+v*depth/2+Vector((0,0,spring))],[p+u*thick/2-v*depth/2+Vector((0,0,spring)),p+u*thick/2+v*depth/2+Vector((0,0,spring))],spring,c,stone)
 n=ceil((end-start)/7);vs=[];fs=[]
 for i in range(n+1):
  a=radians(start+(end-start)*i/n)
  for rr,dd in [(r,-1),(r+thick,-1),(r+thick,1),(r,1)]:
   vs.append(o+u*rr*cos(a)+v*dd*depth/2+Vector((0,0,spring+rr*sin(a))))
 for i in range(n):
  for j in range(4):fs.append((4*i+j,4*i+(j+1)%4,4*i+4+(j+1)%4,4*i+4+j))
 fs.extend([(0,1,2,3),tuple(range(len(vs)-4,len(vs)))])
 mesh(name+' voussoir mass',vs,fs,c,gold)
arch('Processional gate',0,-61.4,0,5.4,1.8,8,2.0,low)
arch('Broken crown',0,0,183,14,2,11,3,crown,0,0,124)
tip=(P[-1]-P[-2]).normalized()*.28
strip('Overlook end parapet',[side(-1,3.65,1.2),side(-1,-3.65,1.2)],[side(-1,3.65,1.2)+tip,side(-1,-3.65,1.2)+tip],1.2,crown,rail)
# 접근로와 겹치지 않도록 중정 가장자리의 기둥을 분리한다.
for i in range(10):
 a=i*36+9;h=[179,150,116,168,95][i%5]
 if all(abs((a+4-q+180)%360-180)>22 for q in [665,845,1045,1225,1440,1620]):band('Courtyard buttress',12.2,15.2,a,a+8,h,h,rise,stone)
for i in range(12):
 a=i*30+4;h=[45,32,53,36][i%4]
 band('Lower outer buttress',44.6,46,a,a+9,h,h,low,stone)
box('1.75 m scale figure',-2,-60,0,.44,.30,1.45,ref,gold)
box('Scale head',-2,-60,1.45,.26,.26,.30,ref,gold)
def camera(name,eye,target,ortho=0):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);ref.objects.link(o);o.location=eye;o.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
 d.clip_end=1200;d.lens=23
 if ortho:d.type='ORTHO';d.ortho_scale=ortho
 return o
cams=[camera('Elevation',(220,-290,215),(0,0,90),245),camera('Plan',(0,0,350),(0,0,0),144),camera('Section',(0,-310,100),(0,0,100),232),camera('Gate eye',(0,-80,1.75),(0,-55,7)),camera('Courtyard eye',P[labels.index('First bridge')]+Vector((0,0,1.75)),(0,0,99)),camera('Lookout eye',P[-1]+Vector((0,0,1.75)),(0,0,172))]
cams[2].data.clip_start=310
cams[4].location=polar(11,665,66.75)
cams[4].rotation_euler=(polar(33,845,70)-cams[4].location).to_track_quat('-Z','Y').to_euler()
cams[5].location=polar(23,2360,184.75)
cams[5].rotation_euler=(polar(18,2390,188)-cams[5].location).to_track_quat('-Z','Y').to_euler()
s.camera=cams[0];s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading;sh.color_type='OBJECT';sh.light='STUDIO';sh.show_shadows=True;sh.show_cavity=True;sh.cavity_type='WORLD';sh.background_type='WORLD'
s.world=bpy.data.worlds.new('Proof backdrop');s.world.color=(.13,.16,.19)
s.render.resolution_x=880;s.render.resolution_y=880;s.render.resolution_percentage=100

# 수직 지지체에 각 층의 보행 공간을 비운다.
def pier(name,r,a,width,height):
 x,y,_=polar(r,a,0); pos=Vector((x,y))
 holes=[]
 for p,q in zip(P,P[1:]):
  u=q.xy-p.xy
  t=max(0,min(1,(pos-p.xy).dot(u)/u.length_squared))
  if (p.xy+t*u-pos).length<width*.71+4.8:
   z=p.z+t*(q.z-p.z)
   if z-1.2<height:holes.append((max(0,z-1.2),min(height,z+6.5)))
 bottom=0
 for lo,hi in sorted(holes)+[(height,height)]:
  if lo>bottom+.15:box(name,x,y,bottom,width,width,lo-bottom,rise,stone)
  bottom=max(bottom,hi)
for i in range(16):
 a=i*22.5+8
 pier('Outer gallery pilaster',32,a,3.4,[130,101,148,112][i%4])
for i in range(12):
 a=i*30+13
 pier('Upper arcade pier',23,a,2.6,[174,181,162][i%3])
for a in [0,180]:pier('Crown arch foundation',15,a,2.5,183)
# 층별 분절 띠는 경사로 측면에 붙이고 보행 높이를 침범하지 않는다.
for label in ['Lower ascent','Middle west','Middle east','Upper circuit','Crown approach','Lookout']:
 ids=[i for i,x in enumerate(labels) if x==label]
 strip(label+' outer spandrel',[side(i,-W[i],-.82) for i in ids],[side(i,-W[i]+.52,-.82) for i in ids],2.7,rise,stone)
s.camera=cams[0]
bpy.context.window.scene=s
if bpy.app.background:
 for other in list(bpy.data.scenes):
  if other!=s:bpy.data.scenes.remove(other)
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA'
  area.spaces.active.shading.color_type='OBJECT'
  area.spaces.active.overlay.show_overlays=False
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'LabyrinthTower_Blockout.blend'),copy=True)
from mathutils.bvhtree import BVHTree
bm=bmesh.new();owners=[]
for o in s.objects:
 if o.type=='MESH' and o.users_collection[0]!=ref:
  bm.from_mesh(o.data);owners.extend([o.name]*len(o.data.polygons))
tree=BVHTree.FromBMesh(bm);bm.free()
failed=[];distance=0;worst=0;count=0;head=999
for i,(p,q) in enumerate(zip(P,P[1:])):
 delta=q-p;distance+=delta.xy.length;worst=max(worst,math.degrees(math.atan2(delta.z,delta.xy.length)))
 for k in range(ceil(delta.xy.length/.45)):
  t=(k+.5)/ceil(delta.xy.length/.45)
  for w in [-2.25,0,2.25]:
   v=p.lerp(q,t)+N[i].lerp(N[i+1],t)*w
   foot=tree.ray_cast(v+Vector((0,0,.65)),(0,0,-1),1.3)[0]
   hit,_,face,_=tree.ray_cast(v+Vector((0,0,.12)),(0,0,1),45)
   if hit:head=min(head,hit.z-v.z)
   if foot is None or (hit is not None and hit.z-v.z<4):failed.append([labels[i+1],i,round(w,2),owners[face] if hit else 'floor',round(t,2)])
   count+=1
report=dict(horizontal_m=round(distance,2),rise_m=P[-1].z,maximum_centerline_grade_deg=round(worst,2),clear_route_width_m=6.78,gate_deck_clear_width_m=8.28,parapet_height_m=1.2,minimum_sampled_headroom_m=round(head,2),samples=count,failed_samples=len(failed),failures=failed[:30],mesh_objects=sum(o.type=='MESH' for o in s.objects),triangles=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in s.objects if o.type=='MESH'))
(out/'dimensions.json').write_text(json.dumps(report,indent=2),encoding='utf8')
for cam in cams:
 s.camera=cam;s.render.filepath=str(out/(cam.name.replace(' ','_')+'.png'))
 bpy.ops.render.render(write_still=True,scene=s.name)
