import bpy, math, bmesh, os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin, cos, pi
root=Path('C:/UsingProject/UnityProject/UPlayground')
out=root/'Tools/RiverBasinWorld/Source/CitadelGuildHall'
ev=root/'docs/work-status/evidence/citadel-guild'
out.mkdir(parents=True,exist_ok=True)
ev.mkdir(parents=True,exist_ok=True)
scene=bpy.data.scenes.new('CitadelGuildHall')
prev=bpy.context.window.scene
bpy.context.window.scene=scene
scene.unit_settings.system='METRIC'
palette={'Timber':(.24,.092,.038),'Oak':(.46,.245,.105),'Plaster':(.89,.78,.56),'JadeTile':(.043,.206,.206),'Celadon':(.105,.34,.312),'Indigo':(.025,.10,.13),'Brass':(.70,.40,.105),'Stone':(.45,.415,.35),'Paper':(.99,.87,.59),'Ink':(.14,.155,.15),'Cinnabar':(.50,.105,.055),'Linen':(.83,.64,.38),'Light':(1,.63,.22)}
materials={}
for n,c in palette.items():
 m=bpy.data.materials.new('Guild_'+n);m.diffuse_color=(*c,1);m.use_nodes=True
 b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=.84
 if n=='Light': b.inputs['Emission Color'].default_value=(*c,1);b.inputs['Emission Strength'].default_value=.65
 materials[n]=m
geo={}
group='Shell'
def add(name,v,f):
 k=(group,name); verts,faces=geo.setdefault(k,([],[])); off=len(verts);verts.extend(v);faces.extend([tuple(off+j for j in p) for p in f])
cube=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
def box(n,x,y,z,w,d,h,col=False):
 v=[(x+i*w/2,y+j*d/2,z+k*h/2) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 add(n,v,cube)
 if col:add('COL',v,cube)
def rod(n,a,b,r,r2=None,N=8):
 A,B=Vector(a),Vector(b); t=(B-A).normalized();s=t.cross(Vector((1,0,0)) if abs(t.x)<.8 else Vector((0,1,0))).normalized();u=t.cross(s)
 v=[tuple(p+(s*cos(2*pi*i/N)+u*sin(2*pi*i/N))*rr) for p,rr in [(A,r),(B,r if r2 is None else r2)] for i in range(N)]
 add(n,v,[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,N+(i+1)%N,N+i) for i in range(N)])
def beam(n,a,b,r): rod(n,a,b,r,N=4)
def pillar(x,y,h=4.7):
 if (x,y) in pillar_sites:
  box('COL',x,y,h/2,.51,.51,h)
  return
 pillar_sites.add((x,y))
 box('Stone',x,y,.35,.72,.72,.38);rod('Timber',(x,y,.5),(x,y,h),.255,.225,12)
 box('Brass',x,y,.64,.46,.46,.07);box('Oak',x,y,h-.28,.63,.61,.18);box('Celadon',x,y,h-.12,.86,.68,.16)
 box('COL',x,y,h/2,.51,.51,h)
pillar_sites=set()
box('Stone',0,-.5,.03,20.6,13.7,.26,True)
for i in range(28):
 cuts=[-10.2]+[c+(i%3-1)*1.08 for c in [-7.3,-3.6,.1,3.8,7.5]]+[10.2]
 for a,b in zip(cuts,cuts[1:]):box('Oak',(a+b)/2,-7.24+i*.48,.17,b-a-.012,.472,.04)
# 진입 경사로
v=[(x,y,z) for y,top in [(-9.8,.005),(-7.35,.19)] for x,z in [(-3.2,-.05),(3.2,-.05),(3.2,top),(-3.2,top)]]
faces=[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
add('Stone',v,faces);add('COL',v,faces)
for side in [-1,1]:
 for i in range(2):
  x=side*(3+1.75+3.5*i)
  box('Plaster',x,-6,2.32,3.5,.29,4.3,True)
 for y in [-6,-3,0,3,6]:pillar(side*10,y)
 for j in range(4):
  y=-4.5+3*j
  box('Plaster',side*10,y,.87,.31,2.7,1.38)
  box('Plaster',side*10,y,4.08,.31,2.7,.73)
  box('COL',side*10,y,2.3,.32,3,4.5)
  for z in [1.59,3.66]:box('Oak',side*10,y,z,.43,2.8,.12)
  for k in range(7): box('Timber',side*10,y+(.32*(k-3)),2.62,.12,.054,1.98)
  for z in [1.95,3.29,3.48]:box('Timber',side*10,y,z,.13,2.7,.052)
 for x in [3,6.5,10]:
  pillar(side*x,-6);pillar(side*x,6)
 for x in [4.75,8.25]:
  box('Oak',side*x,-6.18,2.4,2.36,.10,1.74)
  box('Paper',side*x,-6.245,2.4,2.17,.05,1.54)
  for j in range(-3,4):box('Timber',side*x+j*.28,-6.29,2.4,.052,.07,1.57)
  for z in [1.91,2.86,3.04]:box('Timber',side*x,-6.30,z,2.18,.08,.048)
 for y in [-6,6]:
  box('Timber',side*6.5,y,1.01,7.0,.39,.17)
box('Plaster',0,6,2.32,20,.3,4.3,True)
for y in [-6,6]:
 box('Timber',0,y,4.49,20.8,.48,.42)
 box('Celadon',0,y,4.74,21,.55,.11)
for x in [-10,10]:
 box('Timber',x,0,4.5,.54,12.6,.41)
 for j in range(24):
  y=-5.75+.5*j
  t=(10-(11.5-7.45*.74))/(7.45*.74)
  height=4.95+3.3*(1-t)**1.62+.65*t*t-.15*(1-(y/(t*7.45))**2)*t-4.65
  height=min(height,4.95+3.3*(1-min(1,(abs(y)+.26)/7.45))**1.62-4.65)-.16
  box('Oak',x,y,4.65+height/2,.24,.501,height)
# 곡면 팔작 지붕. 지붕 면과 기왓골, 추녀, 용마루를 각각 형상화한다.
def roof(label,X,Y,W,D,H,R):
 global group
 group=label
 def pt(s,t,side):
  return (X+s*(W-(1-t)*D*.74),Y+side*t*D,H+R*(1-t)**1.62+.65*(abs(s)**5)*t**2)
 def slab(points):
  if (Vector(points[1])-Vector(points[0])).cross(Vector(points[2])-Vector(points[0])).z<0:points=list(reversed(points))
  count=len(points)
  sides=[(i,(i+1)%count,(i+1)%count+count,i+count) for i in range(count)]
  add('COL',[(x,y,z-.18) for x,y,z in points]+points,[tuple(reversed(range(count))),tuple(range(count,count*2))]+sides)
 for side in [-1,1]:
  for a,b in [(-1,-.78),(-.78,.78),(.78,1)]:
   for j in range(4):
    slab([pt(a,j/4,side),pt(b,j/4,side),pt(b,(j+1)/4,side),pt(a,(j+1)/4,side)])
  for i in range(20):
   a=-1+i*.1;b=a+.1
   for j in range(7):
    t=j/7;u=(j+1)/7
    p=[pt(a,t,side),pt(b,t,side),pt(b,u,side),pt(a,u,side)]
    face=(3,2,1,0) if side<0 else (0,1,2,3)
    add('JadeTile',p,[face])
    add('Linen',[(x,y,z-.13) for x,y,z in p],[tuple(reversed(face))])
  cnt=round(2*W/.31)
  for i in range(cnt+1):
   s=-1+i*2/cnt
   for j in range(7):
    a=pt(s,j/7,side);b=pt(s,(j+1)/7,side);rod('Celadon' if i%5==0 else 'JadeTile',a,b,.075,N=6)
   p=pt(s,1,side);rod('Celadon',(p[0],p[1]-.055,p[2]),(p[0],p[1]+.055,p[2]),.093,N=10)
  for i in range(16):rod('Indigo',pt(-1+i/8,1,side),pt(-1+(i+1)/8,1,side),.13)
 for end in [-1,1]:
  def ep(t,s):
   x,_,z=pt(end,t,1)
   return (x,Y+s*t*D,z-.15*(1-s*s)*t)
  for a,b in [(-1,0),(0,1)]:
   for j in range(4):
    p=[ep(j/4,a),ep((j+1)/4,a),ep((j+1)/4,b),ep(j/4,b)]
    slab(p[:3] if j==0 else p)
  for j in range(7):
   for k in range(12):
    t=j/7;u=(j+1)/7;s=-1+k/6;ss=s+1/6
    vv=[ep(t,s),ep(u,s),ep(u,ss),ep(t,ss)]
    if j==0:vv=vv[:3]
    face=tuple(range(len(vv))) if end>0 else tuple(reversed(range(len(vv))))
    add('JadeTile',vv,[face])
    add('Linen',[(x,y,z-.13) for x,y,z in vv],[tuple(reversed(face))])
  for k in range(1,round(2*D/.34)):
   s=-1+2*k/round(2*D/.34)
   for j in range(7):rod('JadeTile',ep(j/7,s),ep((j+1)/7,s),.06,N=6)
  for s in [-1,1]:
   for j in range(7):rod('Indigo',ep(j/7,s),ep((j+1)/7,s),.16,N=8)
   p=ep(1,s);rod('Brass',p,(p[0]+end*.15,p[1]+s*.16,p[2]+.27),.145,.045)
 rod('Indigo',pt(-1,0,1),pt(1,0,1),.24,N=10)
 for s in [-1,1]:
  p=pt(s,0,1);rod('Brass',p,(p[0]+s*.32,p[1],p[2]+.4),.21,.08)
roof('MainRoof',0,0,11.5,7.45,4.95,3.3)
roof('PorchRoof',0,-7.05,3.95,1.7,4.08,1.24)
group='Entry'
for x in [-3,3]:pillar(x,-7.75,4.08)
box('Indigo',0,-7.86,3.65,4.35,.25,.69)
for z in [3.34,3.96]:box('Brass',0,-8.01,z,4.21,.04,.048)
def star(x,y,z,r):
 for i in range(8):
  a=pi*i/4;rr=r if i%2==0 else r*.65
  vv=[(x,y,z),(x+sin(a-.33)*r*.28,y,z+cos(a-.33)*r*.28),(x+sin(a)*rr,y,z+cos(a)*rr),(x+sin(a+.33)*r*.28,y,z+cos(a+.33)*r*.28)]
  add('Brass',vv,[(3,2,1,0)])
star(-1.69,-8.04,3.65,.18)
# 실내 목구조
group='HallFrame'
for x in [-5.6,-2.8,0,2.8,5.6]:
 box('Oak',x,0,4.75,.23,12.3,.27)
 for s in [-1,1]:
  beam('Timber',(x,s*5.85,4.74),(x,0,7.49),.185)
  beam('Oak',(x,s*3.55,4.79),(x,s*2,6.49),.12)
 rod('Oak',(x,0,4.83),(x,0,7.47),.135)
for y in [-4,-2,0,2,4]:
 z=4.95+3.3*(1-abs(y)/7.45)**1.62-.17
 box('Timber',0,y,z,11.1+abs(y)*1.4,.18,.18)
group='Reception'
box('Timber',0,3.45,.81,6.3,.92,1.25,True)
box('Oak',0,3.45,1.48,6.55,1.12,.16)
for x in [-2.42,-1.21,0,1.21,2.42]:
 box('Oak',x,2.978,.83,1.02,.045,.83)
 box('Indigo' if x==0 else 'Timber',x,2.94,.83,.82,.034,.64)
 if x==0:star(x,2.918,.83,.26)
 elif abs(x)>2:
  for k in range(-2,3):box('Oak',x+.14*k,2.91,.83,.044,.04,.55)
for z in [.37,1.31]:box('Brass',0,2.94,z,6.24,.06,.055)
for x in [-6.65,6.65]:
 box('Timber',x,5.65,1.48,3.55,.5,2.6,True)
 for z in [.62,1.42,2.23]:
  box('Oak',x,5.21,z,3.49,.54,.13)
 for dx in [-1.69,1.69]:box('Timber',x+dx,5.28,1.45,.095,.42,2.43)
# 북벽 길드 문장 
box('Indigo',0,5.77,2.98,2.05,.08,2.7)
star(0,5.70,3.34,.78)
for x in [-.91,.91]:box('Brass',x,5.705,2.97,.043,.06,2.63)
for i in range(3):box('Brass',0,5.70,2.37-i*.13,1.17-i*.24,.035,.035)
group='NoticeBoard'
box('Timber',-7.05,-4.35,1.85,3.45,.26,1.81,True)
box('Oak',-7.05,-4.51,1.85,3.17,.075,1.52)
for x in [-8.53,-5.57]:box('Timber',x,-4.35,.85,.17,.28,1.34,True)
for i,(xx,zz) in enumerate([(-1,.27),(-.30,.18),(.49,.31),(1.09,.08),(-.69,-.38),(.22,-.34)]):
 x=-7.05+xx;z=1.85+zz
 box('Paper',x,-4.575,z,.46,.028,.55)
 for k in range(3):box('Ink',x,-4.596,z+.12-k*.08,.30-k*.034,.012,.018)
 box('Cinnabar',x+.10,-4.598,z-.165,.085,.014,.075)
group='Commons'
for x in [-6.4,6.4]:
 for y in [-1.0,2.2]:
  box('Oak',x,y,1.02,2.55,1.00,.14)
  for dx in [-.94,.94]:
   for dy in [-.32,.32]:box('Timber',x+dx,y+dy,.59,.16,.17,.8)
  box('COL',x,y,.65,2.53,.95,.93)
  for dy in [-.87,.87]:
   box('Oak',x,y+dy,.62,2.13,.36,.13)
   for dx in [-.74,.74]:box('Timber',x+dx,y+dy,.4,.17,.23,.43)
   box('COL',x,y+dy,.4,2.12,.35,.44)
  box('Linen',x+.23,y,1.105,.83,.62,.02)
  for i in range(2):
   rod('Paper',(x-.42+i*.62,y+.12,1.11),(x-.42+i*.62,y+.12,1.29),.085,.105,10)
# 접수 장부 및 잉크병
group='PorchNotices'
box('Oak',-6.35,-6.44,1.74,2.54,.145,1.52)
for xx in [-7.64,-5.06]:box('Timber',xx,-6.48,1.74,.11,.21,1.69)
for zz in [.94,2.54]:box('Timber',-6.35,-6.47,zz,2.72,.23,.13)
for i in range(4):
 x=-7.24+i*.58; z=1.78+.085*cos(i*2)
 box('Paper',x,-6.53,z,.44,.035,.72)
 for k in range(4):box('Ink',x,-6.553,z+.17-k*.09,.28-.02*k,.014,.018)
 box('Cinnabar',x+.08,-6.553,z-.22,.075,.014,.075)
# 남서쪽 보행자가 두 면에서 볼 수 있는 돌출형 길드기
box('Timber',-3.48,-7.42,3.76,.13,1.55,.13)
box('Indigo',-3.48,-7.55,3.07,.085,.95,1.18)
for zz in [2.55,3.58]:box('Brass',-3.48,-7.55,zz,.11,.90,.045)
for s in [-1,1]:
 for i in range(8):
  a=pi*i/4;r=.35 if i%2==0 else .22
  vv=[(-3.48+s*.056,-7.55,3.11),(-3.48+s*.056,-7.55+sin(a-.35)*.12,3.11+cos(a-.35)*.12),(-3.48+s*.056,-7.55+sin(a)*r,3.11+cos(a)*r),(-3.48+s*.056,-7.55+sin(a+.35)*.12,3.11+cos(a+.35)*.12)]
  add('Brass',vv,[(0,1,2,3)])
# 장식은 충돌 원형에서 분리하고 접합부와 기물의 단면을 직접 만든다.
def turned(n,x,y,z,profile,N=24):
 rings=[[(x+r*cos(i*2*pi/N),y+r*sin(i*2*pi/N),z+h) for i in range(N)] for h,r in profile]
 faces=[(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i) for j in range(len(rings)-1) for i in range(N)]
 add(n,sum(rings,[]),[tuple(reversed(range(N))),*faces,tuple(range((len(rings)-1)*N,len(rings)*N))])

def carved(x,y,z,size,axis,mat):
 # 양쪽 살미 끝이 봉오리로 감기는 공포 판재.
 outline=[(-1,.36),(-.97,.5),(-.85,.53),(-.74,.37),(-.61,.34),(-.58,.45),(-.48,.44),(-.42,.30),(-.29,.28),(-.2,.14),(.2,.14),(.29,.28),(.42,.30),(.48,.44),(.58,.45),(.61,.34),(.74,.37),(.85,.53),(.97,.50),(1,.36),(.87,.16),(.65,.11),(.48,-.02),(.28,-.04),(.21,-.14),(-.21,-.14),(-.28,-.04),(-.48,-.02),(-.65,.11),(-.87,.16)]
 verts=[(x+(a*size if axis==0 else d),y+(d if axis==0 else a*size),z+b*size) for d in [-.09,.09] for a,b in outline]
 count=len(outline)
 faces=[tuple(range(count)),tuple(reversed(range(count,2*count)))]+[(i,count+i,count+(i+1)%count,(i+1)%count) for i in range(count)]
 if axis==0:faces=[tuple(reversed(f)) for f in faces]
 add(mat,verts,faces)

atlas_uv={}
def fabric(part,region,cols,rows,surface):
 k=(group,'HeritageAtlas')
 start=len(geo.get(k,([],[]))[0])
 u0,v0,u1,v1=region
 vertices=[]
 for j in range(rows+1):
  for i in range(cols+1):
   u,v=i/cols,j/rows
   atlas_uv[(group,start+len(vertices))]=(u0+(u1-u0)*u,v0+(v1-v0)*v)
   vertices.append(surface(u,v))
 faces=[(j*(cols+1)+i,j*(cols+1)+i+1,(j+1)*(cols+1)+i+1,(j+1)*(cols+1)+i) for j in range(rows) for i in range(cols)]
 add('HeritageAtlas',vertices,faces)

tapestry=(.012,.512,.488,.988)
chart=(.512,.512,.988,.988)
book=(.012,.012,.488,.488)
frieze=(.512,.012,.988,.488)
group='Archive'
def ledger(cx,base,w,h,angle,y=5.015,depth=.34):
 a=math.radians(angle)
 def pt(x,d,z):
  return (cx+x*cos(a)+z*sin(a),y+d,base+abs(w*sin(a))/2+z*cos(a)-x*sin(a))
 def block(mat,x0,x1,y0,y1,z0,z1):
  add(mat,[pt(x,d,z) for z in (z0,z1) for x,d in [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]],cube)
 block('Paper',-w*.45,w*.45,.017,depth-.013,.01,h-.01)
 for i in range(1,6):
  along=w*(-.45+.9*i/6)
  block('Linen',along,along+.0018,.021,depth-.019,h-.009,h-.008)
 for side in [-1,1]:
  block('Cinnabar',side*w*.5-.006,side*w*.5+.006,0,depth,0,h)
  fabric('책 표지',book,1,1,lambda u,v:pt(side*(w*.5+.007),depth*(u if side>0 else 1-u),v*h))
 def spine(u,v):
  t=pi*u
  return pt(-w*.5*cos(t),-.058*sin(t),h*v)
 fabric('둥근 가죽 책등',(.002,.012,.038,.485),8,1,spine)
 for v in [.135,.78]:
  for k in range(6):
   u0,u1=k/6,(k+1)/6
   rod('Brass',spine(u0,v),spine(u1,v),.004,N=6)
def archive_jar(x,z,scale,carafe=False):
 if carafe:
  profile=[(0,.090),(.023,.11),(.055,.097),(.086,.105),(.13,.144),(.19,.16),(.24,.157),(.29,.130),(.33,.083),(.345,.067),(.37,.066),(.394,.086),(.44,.096),(.482,.081),(.51,.051),(.53,.036),(.595,.031),(.604,.049),(.619,.048),(.619,.031),(.58,.029)]
  turned('Celadon',x,5.17,z,[(h*scale,r*scale) for h,r in profile],48)
  for h,r in [(.031,.112),(.344,.069),(.37,.068),(.605,.05)]:
   turned('Brass',x,5.17,z+h*scale,[(0,r*scale),(.006,r*scale)],40)
  return
 profile=[(0,.105),(.028,.132),(.055,.125),(.11,.18),(.26,.218),(.33,.194),(.42,.105),(.455,.082),(.49,.083),(.50,.115),(.53,.118),(.535,.086),(.50,.077)]
 turned('Celadon',x,5.17,z,[(h*scale,r*scale) for h,r in profile],40)
 for h,r in [(.04,.129),(.30,.206),(.315,.202),(.498,.112)]:
  turned('Indigo',x,5.17,z+h*scale,[(0,r*scale),(.007,r*scale)],40)
 for i in range(10):
  t=i*2*pi/10
  def point(theta,h,r):return (x+scale*r*sin(theta),5.17+scale*r*cos(theta),z+scale*h)
  for k in range(8):
   a=k*pi/4;b=(k+1)*pi/4
   rod('Linen',point(t+.12*sin(a),.22+.035*cos(a),.217),point(t+.12*sin(b),.22+.035*cos(b),.217),.004,N=5)
 turned('JadeTile',x,5.17,z+.522*scale,[(0,.12*scale),(.014,.122*scale),(.028,.101*scale),(.042,.066*scale),(.05,.033*scale)])
 turned('Brass',x,5.17,z+.569*scale,[(0,.025),(.017,.029),(.03,.022),(.039,.011)])
def document_chest(x,z,width):
 box('Timber',x,5.18,z+.155,width,.38,.31)
 box('Oak',x,5.18,z+.325,width+.028,.397,.048)
 for d in [-.35,.35]:
  box('Brass',x+d*width,4.981,z+.17,.047,.019,.29)
  box('Brass',x+d*width,5.18,z+.354,.047,.39,.009)
 box('Brass',x,4.967,z+.245,.108,.025,.113)
 rod('Ink',(x,4.948,z+.24),(x,4.962,z+.24),.022,N=10)
def rolls(x,z):
 for k,(dx,dz) in enumerate([(-.10,.062),(.015,.061),(.123,.055),(-.047,.16),(.076,.148)]):
  start=(x+dx,4.966+.022*(k%2),z+dz)
  end=(x+dx+.025*(k%2),5.37,z+dz+.035)
  rod('Linen',start,end,.054,N=18)
  rod('Timber',(start[0],start[1]-.008,start[2]),start,.024,N=12)
  rod('Cinnabar',(x+dx,5.13,z+dz+.015),(x+dx,5.155,z+dz+.017),.056,N=12)
for x in [-6.65,6.65]:
 mirror=1 if x>0 else -1
 def xpos(offset):return x+mirror*offset
 for row,z in enumerate([.685,1.485,2.295]):
  if row==0:
   document_chest(xpos(-.86),z,1.03)
   for i in range(3 if x>0 else 4):ledger(xpos(.06+.032*i),z+i*.088,.088,.54-i*.035,90*mirror)
   rolls(xpos(1.13),z)
  elif row==1:
   for dx,w,h,tilt in [(-1.43,.14,.48,5),(-1.24,.16,.59,0),(-1.05,.12,.50,-5),(-.79,.13,.52,-17),(-.55,.10,.43,-33)]:
    ledger(xpos(dx),z,w,h,tilt*mirror)
   if x>0:archive_jar(xpos(.44),z,1.04)
   else:document_chest(xpos(.30),z,.67)
   rolls(xpos(1.15),z)
  else:
   archive_jar(xpos(-1.23),z,1.10,carafe=True)
   for i in range(3 if x>0 else 2):ledger(xpos(-.74+i*.028),z+i*.087,.087,.57-i*.035,90*mirror)
   for dx,w,h,tilt in [(.41,.12,.40,11),(.62,.15,.54,3),(.83,.13,.47,0),(1.15,.14,.53,-18)]:
    ledger(xpos(dx),z,w,h,tilt*mirror)
group='Joinery'
for x,y,h in {(x,y,4.7) for x in [-10,10] for y in [-6,-3,0,3,6]} | {(x,y,4.7) for x in [-6.5,-3,3,6.5] for y in [-6,6]} | {(x,-7.75,4.08) for x in [-3,3]}:
 turned('Stone',x,y,.18,[(0,.49),(.07,.50),(.12,.45),(.20,.43),(.28,.35),(.35,.32),(.39,.29)])
 for z,r in [(.63,.27),(h-.72,.25),(h-.61,.265)]:turned('Cinnabar',x,y,z,[(0,r),(.025,r+.012),(.06,r)])
 carved(x,y,h-.54,.68,1,'Cinnabar')
 carved(x,y,h-.36,.93,0,'Celadon')
 carved(x,y,h-.17,1.05,1,'Timber')
for x in [-8.25,-4.75,4.75,8.25]:
 for z in [1.68,3.13]:
  for i in range(6):
   cx=x-.90+i*.36
   for a,b in [((cx-.16,-6.36,z),(cx,-6.36,z+.13)),((cx,-6.36,z+.13),(cx+.16,-6.36,z))]:rod('Brass',a,b,.016,N=6)
for side in [-1,1]:
 for i in range(14):
  x=side*(3.25+i*.52)
  box('Stone',x,-7.35,.095,.503,.09,.125)
 for i in range(9):
  x=side*(3.35+i*.8)
  fabric('단청',frieze,1,1,lambda u,v:(x+.78*u,-6.257,4.33+.28*v))
group='Rafters'
for x in [i*.52 for i in range(-17,18)]:
 for side in [-1,1]:
  def underside(y):
   t=y/7.45
   return 4.95+3.3*(1-t)**1.62+.65*(abs(x)/(11.5-(1-t)*7.45*.74))**5*t*t-.19
  for a,b in [(4.7,6),(6,7.39)]:
   rod('Oak',(x,side*a,underside(a)),(x,side*b,underside(b)),.09,.103,12)
  p=(x,side*7.40,underside(7.40))
  rod('Linen',p,(x,side*7.44,p[2]),.095,N=16)
group='RoofCeramics'
for W,D,Y,H in [(11.5,7.45,0,4.95),(3.95,1.7,-7.05,4.08)]:
 group='UpperRoofCeramics' if W>5 else 'RoofCeramics'
 R=3.3 if W>5 else 1.24
 for side in [-1,1]:
  count=round(2*W/.31)
  courses=round(D/.53)
  for j in range(1,courses+1):
   t=j/(courses+1)
   for i in range(count):
    s0=-1+2*i/count
    def tile_corner(across,t,offset):
     s=s0+across*2/count
     return (s*(W-(1-t)*D*.74),Y+side*t*D,H+R*(1-t)**1.62+.65*abs(s)**5*t*t+offset)
    verts=[tile_corner(a,b,h) for b,h in [(t-.045/D,.012),(t,.055),(t,.016)] for a in [.10,.50,.90]]
    add('JadeTile',verts,[(0,1,4,3),(1,2,5,4),(3,4,7,6),(4,5,8,7)] if side==1 else [(3,4,1,0),(4,5,2,1),(6,7,4,3),(7,8,5,4)])
  for i in range(count+1):
   s=-1+2*i/count;x=W*s;y=Y+side*(D+.07);z=H+.65*abs(s)**5
   rod('Indigo',(x,y,z),(x,y+side*.045,z),.107,N=16)
   rod('Celadon',(x,y+side*.046,z),(x,y+side*.061,z),.082,N=16)
   for j in range(5):
    a=j*2*pi/5
    rod('JadeTile',(x+.041*cos(a),y+side*.059,z+.041*sin(a)),(x+.041*cos(a),y+side*.069,z+.041*sin(a)),.025,N=6)
 for sign in [-1,1]:
  ridge=W-D*.74
  path=[(0,-.02,.24),(.21,.14,.23),(.39,.34,.19),(.40,.57,.14),(.28,.74,.10),(.13,.77,.067),(.07,.68,.038)]
  R=3.3 if W>5 else 1.24
  for (a,h,r),(b,k,rr) in zip(path,path[1:]):
   rod('Indigo',(sign*(ridge+a),Y,H+R+h),(sign*(ridge+b),Y,H+R+k),r,rr,16)
group='Heritage'
for x in [-1.21,1.21]:
 fabric('접수대 조각판',frieze,1,1,lambda u,v:(x-.387+.774*u,2.917,.561+.537*v))
def hanging(x,y,bottom,w,h):
 rod('Oak',(x-w*.57,y,bottom+h+.04),(x+w*.57,y,bottom+h+.04),.052,N=16)
 for sign in [-1,1]:
  turned('Brass',x+sign*w*.48,y,bottom-.24,[(0,.036),(.12,.065),(.18,.036),(.24,.018)])
 fabric('직물',tapestry,20,14,lambda u,v:(x+(u-.5)*w,y-.035*cos(u*8*pi)-.035*sin(v*pi),bottom+h*v+.06*(1-v)*cos(2*pi*u)))
hanging(0,5.52,1.18,2.38,2.79)
for x in [-2.58,2.58]:hanging(x,-7.8,2.30,.62,1.18)
fabric('지도',chart,12,9,lambda u,v:(3.45+1.93*u,5.67-.035*sin(u*3*pi),2.62+1.38*v))
for x in [3.44,5.39]:rod('Oak',(x,5.66,2.56),(x,5.66,4.05),.045,N=16)
for i in [0,2]:
 x=-7.24+i*.58;z=1.78+.085*cos(i*2)
 fabric('공고 지도',chart,4,4,lambda u,v:(x-.214+u*.428,-6.566-.015*sin(v*pi),z-.34+.68*v))
 for dx in [-.17,.17]:rod('Brass',(x+dx,-6.57,z+.302),(x+dx,-6.578,z+.302),.018,N=10)
for x in [-1.82,-1.01]:
 box('Paper',x,3.28,1.613,.68,.49,.09)
 box('Cinnabar',x,3.28,1.568,.72,.52,.011)
 box('Cinnabar',x,3.529,1.616,.72,.026,.11)
 for dz in [.585,.605,.629,.645]:
  box('Linen',x,3.032,1+dz,.66,.008,.005)
 box('Cinnabar',x,3.28,1.666,.72,.52,.028)
 fabric('장부',book,1,1,lambda u,v:(x-.35+.7*u,3.025+.51*v,1.682))
for x,y in [(1.62,3.55),(-6.99,-1.1),(6.06,2.36)]:
 z=1.56 if x==1.62 else 1.09
 turned('Celadon',x,y,z,[(0,.12),(.025,.15),(.08,.18),(.18,.17),(.24,.10),(.29,.09),(.30,.108),(.33,.105)])
 rod('Ink',(x,y,z+.324),(x,y,z+.332),.086,N=20)
 for i in range(3):
  dx=(i-1)*.10
  rod('Oak',(x+.24*dx,y,z+.30),(x+dx,y+.025*i,z+.63+.045*i),.015,.012,10)
  rod('Ink',(x+dx,y+.025*i,z+.63+.045*i),(x+dx*1.13,y+.032*i,z+.71+.045*i),.020,.002,10)
for x,y in [(-6.4,2.2),(6.4,-1),(.02,3.42)]:
 z=1.563 if x==.02 else 1.124
 fabric('펼친 지도',chart,12,6,lambda u,v:(x-.64+1.28*u,y-.35+.70*v,z+.035*(abs(u-.5)*2)**6))
 for s in [-1,1]:rod('Linen',(x+s*.65,y-.37,z+.047),(x+s*.65,y+.37,z+.047),.051,N=16)
for x in [-6.4,6.4]:
 for y in [-1,2.2]:
  for sy in [-1,1]:
   carved(x-.57,y+sy*.34,.73,.50,0,'Timber')
   carved(x+.57,y+sy*.34,.73,.50,0,'Timber')
   box('Timber',x,y+sy*.87,.38,1.53,.072,.10)
group='Lanterns'
for x,y,ceiling in [(-3.68,-7.95,4.23),(3.68,-7.95,4.23),(-3.9,3.22,4.10),(3.9,3.22,4.10),(-3.4,3.52,9.36),(5.38,2.05,9.85)]:
 z=ceiling-1.47
 rod('Brass',(x,y,z+.96),(x,y,ceiling),.019,N=10)
 profile=[(.16,.10),(.21,.22),(.32,.30),(.48,.345),(.66,.34),(.82,.27),(.91,.17)]
 turned('Light',x,y,z,profile,32)
 for h,r in profile[1:-1]:turned('Cinnabar',x,y,z+h,[(0,r+.006),(.014,r+.006)])
 for i in range(12):
  a=i*2*pi/12
  for (h,r),(k,t) in zip(profile,profile[1:]):
   rod('Timber',(x+r*cos(a),y+r*sin(a),z+h),(x+t*cos(a),y+t*sin(a),z+k),.012,N=6)
 turned('Brass',x,y,z,[(0,.045),(.10,.055),(.15,.125),(.19,.14)])
 turned('Indigo',x,y,z+.89,[(0,.18),(.045,.21),(.082,.11),(.10,.07)])
 turned('Cinnabar',x,y,z-.21,[(0,.049),(.105,.036),(.17,.019),(.21,.025)])
# 중앙 현관 위에 솟은 맞배 합각은 큰 지붕의 넓은 경사면과 수직으로 만난다.
group='EntranceGable'
for s in [-1,1]:
 def gable(t,y):
  return (s*3.35*t,y,7.14-1.82*t+.34*t**3+.15*((-y-3)/4.6)**2)
 for i in range(12):
  a,b=i/12,(i+1)/12
  panel=[gable(a,-7.64),gable(b,-7.64),gable(b,-6.00),gable(a,-6.00)]
  add('JadeTile',panel,[(0,1,2,3) if s>0 else (3,2,1,0)])
  for j in range(6):
   y=-7.64+j*.30
   rod('JadeTile',gable(a,y),gable(b,y),.071,N=8)
  rod('Indigo',gable(a,-7.66),gable(b,-7.66),.135,N=14)
  p,q=gable(a,-7.53),gable(b,-7.53)
  wall=[(p[0],p[1],5.30),(q[0],q[1],5.30),q,p]
  add('Plaster',wall,[(0,1,2,3) if s>0 else (3,2,1,0)])
  rod('Oak',(p[0],-7.58,p[2]-.17),(q[0],-7.58,q[2]-.17),.09,N=10)
 for j in range(1,6):
  x=s*j*.47;top=gable(abs(x)/3.35,-7.57)[2]-.20
  box('Timber',x,-7.57,(5.32+top)/2,.073,.10,top-5.32)
box('Cinnabar',0,-7.56,5.37,6.63,.18,.15)
box('Oak',0,-7.55,5.22,6.65,.20,.13)
rod('Indigo',(0,-7.73,7.29),(0,-6.00,7.20),.15,N=16)
for x in [-2.9,2.9]:
 carved(x,-7.48,4.90,.68,0,'Cinnabar')
 carved(x,-7.43,5.03,.78,1,'Celadon')
for i in range(32):
 a=i*2*pi/32;b=(i+1)*2*pi/32
 rod('Brass',(.45*cos(a),-7.68,6.10+.45*sin(a)),(.45*cos(b),-7.68,6.10+.45*sin(b)),.033,N=8)
star(0,-7.69,6.10,.40)
# 2층 공용 회랑과 집무실. 기존 하층 집기 바깥을 따라 계단이 오른다.
floor_z=4.34
roof_lift=3.72
for (part,material),(vertices,faces_) in geo.items():
 if part in ['MainRoof','UpperRoofCeramics','Rafters','HallFrame']:
  vertices[:]=[(x,y,z+roof_lift) for x,y,z in vertices]
 if part in ['Joinery','Shell'] and material!='COL':
  vertices[:]=[(x,y,3.78+.315*(1-math.exp(-(z-3.78)/.35)) if y> -6.72 and z>3.78 else z) for x,y,z in vertices]

def surface_box(x0,x1,y0,y1,top,thickness):
 box('Timber',(x0+x1)/2,(y0+y1)/2,top-thickness/2,x1-x0,y1-y0,thickness,True)
 count=math.ceil((y1-y0)/.37)
 for j in range(count):
  a=y0+(y1-y0)*j/count;b=y0+(y1-y0)*(j+1)/count
  cuts=[x0]+[v+(j%3-1)*.56 for v in [-7,-3.8,-.6,2.6,5.8,9] if x0+.68<v<x1-.68]+[x1]
  for l,r in zip(cuts,cuts[1:]):box('Oak',(l+r)/2,(a+b)/2,top+.006,r-l-.007,b-a-.007,.012)

group='UpperFloor'
surface_box(-9.97,7.72,-5.99,5.99,floor_z,.23)
surface_box(7.72,9.98,-5.99,-4.8,floor_z,.23)
surface_box(7.72,9.98,3.60,5.99,floor_z,.23)
for x in [-8.8,-6.2,-3.3,0,3.3,6.2]:
 box('Timber',x,0,4.025,.20,11.98,.17)
# 사선 충돌은 중간참에서 단차 없이 이어진다.
def ramp_run(a,b,low,high,open_start=False):
 x0,x1=7.89,9.77
 section=[(a,low-.20),(b,high-.20),(b,high),(a,low)]
 v=[(x,y,z) for x in [x0,x1] for y,z in section]
 add('COL',v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
 for j in range(12):
  y=a+(b-a)*j/12;step=(b-a)/12;z=low+(high-low)*(j+1)/12
  box('Oak',8.83,y+step/2,z-.095,1.88,step+.005,.19)
  box('Timber',8.83,y-.005,z-.036,1.91,.044,.071)
 for x in [7.88,9.78]:
  rod('Timber',(x,a,low-.10),(x,b,high-.10),.13,N=8)
  rail_t=.17 if open_start and x<9 else 0
  rail_y=a+(b-a)*rail_t;rail_z=low+(high-low)*rail_t
  for j in range(4):
   t=rail_t+(1-rail_t)*j/3;y=a+(b-a)*t;z=low+(high-low)*t
   turned('Timber',x,y,z-.045,[(0,.069),(.12,.073),(.17,.055),(.70,.048),(.74,.064),(.89,.061),(.93,.072)],12)
  for h,r in [(.92,.062),(.45,.025)]:rod('Oak',(x,rail_y,rail_z+h),(x,b,high+h),r,N=12)
  sides=[(rail_y,rail_z+.02),(b,high+.02),(b,high+.92),(rail_y,rail_z+.92)]
  add('COL',[(xx,y,z) for xx in [x-.045,x+.045] for y,z in sides],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
group='StairFlights'
ramp_run(-3.70,-.62,.19,2.265,open_start=True)
ramp_run(.58,3.60,2.265,floor_z)
group='StairLanding'
surface_box(7.89,9.77,-.62,.58,2.265,.18)
for x in [7.93,9.72]:
 for y in [-.52,.48]:
  turned('Timber',x,y,.19,[(0,.107),(.10,.12),(.19,.083),(1.67,.081),(1.76,.124),(1.91,.13)],16)
def rail(x0,y0,x1,y1,z,collision=True):
 dist=math.hypot(x1-x0,y1-y0);n=math.ceil(dist/.93)
 for j in range(n+1):
  t=j/n;x=x0+(x1-x0)*t;y=y0+(y1-y0)*t
  turned('Timber',x,y,z,[(0,.067),(.08,.08),(.16,.053),(.77,.044),(.82,.064),(.94,.065)],12)
 for h,r in [(.93,.059),(.49,.026),(.18,.026)]:rod('Oak',(x0,y0,z+h),(x1,y1,z+h),r,N=12)
 if collision:box('COL',(x0+x1)/2,(y0+y1)/2,z+.47,abs(x1-x0)+.08,abs(y1-y0)+.08,.94)
for x in [7.88,9.78]:rail(x,-.59,x,.55,2.265)
group='GalleryRail'
rail(7.65,-4.76,7.65,3.56,floor_z)
rail(7.65,-4.77,9.86,-4.77,floor_z)

group='UpperShell'
soffit_vertices,soffit_faces=geo[('MainRoof','Linen')]
soffit=BVHTree.FromPolygons(soffit_vertices,soffit_faces)
def study_gable_cap():
 # 같은 지점의 실제 처마 밑면을 쏴서 양쪽 면의 높이를 따로 잡는다.
 # 3cm는 두께 13cm의 지붕 안으로 맞물리는 깊이다.
 verts=[];faces=[]
 for i in range(121):
  y=-6.0+i*.1
  for x in [-10.04,-9.80]:
   hit=soffit.ray_cast(Vector((x,y,18)),Vector((0,0,-1)))[0]
   if hit is None:raise RuntimeError(f'집무실 박공 지붕 면 누락 {x}, {y}')
   verts.extend([(x,y,8.40),(x,y,hit.z+.03)])
  if i:
   a=(i-1)*4;b=i*4
   faces.extend([(a,a+1,b+1,b),(a+2,b+2,b+3,a+3),(a+1,a+3,b+3,b+1),(a,b,b+2,a+2)])
 faces.extend([(0,2,3,1),(480,481,483,482)])
 add('Plaster',verts,faces)
for side in [-1,1]:
 for i in range(6):
  x=-8.25+i*3.30;y=side*5.93
  box('Plaster',x,y,4.99,3.30,.23,1.30)
  box('Plaster',x,y,7.98,3.30,.23,.84)
  box('Paper',x,y,6.58,3.19,.079,1.93)
  for yy in [y-.105,y+.105]:
   for h in [5.64,7.53]:box('Oak',x,yy,h,3.26,.085,.095)
   for n in range(-4,5):box('Timber',x+n*.35,yy,6.58,.045,.075,1.90)
   for h in [5.93,7.08,7.31]:box('Timber',x,yy,h,3.20,.075,.041)
  box('COL',x,y,6.37,3.30,.23,4.06)
 for x in [-9.9,-6.6,-3.3,0,3.3,6.6,9.9]:
  rod('Timber',(x,side*5.93,4.32),(x,side*5.93,8.44),.16,.14,24)
  carved(x,side*5.93,8.13,.67,0,'Celadon')
 for j in range(40):
  x=-9.75+j*.5;t=5.93/7.45
  h=4.95+3.3*(1-t)**1.62+.65*(abs(x)/(11.5-(1-t)*7.45*.74))**5*t*t+roof_lift-.13
  box('Plaster',x,side*5.93,(h+8.40)/2,.50,.21,h-8.40)
 for z,w,h in [(4.47,.36,.22),(5.56,.31,.11),(7.62,.31,.11),(8.38,.42,.28)]:
  box('Timber',0,side*5.93,z,20.09,w,h)
 for j in range(4):
  x=side*9.92;y=-4.46+j*2.975
  box('Plaster',x,y,5.03,.22,2.98,1.38)
  box('Plaster',x,y,7.97,.22,2.98,.89)
  box('Paper',x,y,6.63,.08,2.94,1.79)
  for xx in [x-.115,x+.115]:
   for k in range(-3,4):box('Oak',xx,y+k*.39,6.63,.065,.046,1.81)
   for z in [5.74,6.04,7.14,7.53]:box('Timber',xx,y,z,.084,2.97,.06)
  box('COL',x,y,6.37,.22,2.98,4.06)
 for y in [-5.92,-2.96,0,2.96,5.92]:
  rod('Timber',(side*9.92,y,4.30),(side*9.92,y,8.44),.155,.14,20)
 for z in [4.48,5.63,7.57,8.36]:box('Timber',side*9.92,0,z,.37,12.0,.19)
 if side<0:
  study_gable_cap()
  continue
 for j in range(24):
  y=-5.75+j*.5;t=(10-(11.5-7.45*.74))/(7.45*.74)
  top=min(4.95+3.3*(1-t)**1.62+.65*t*t-.15*(1-(y/(t*7.45))**2)*t,4.95+3.3*(1-min(1,(abs(y)+.26)/7.45))**1.62)+roof_lift-.15
  box('Plaster',side*9.92,y,(8.40+top)/2,.24,.50,top-8.40)
# 층 사이 팔작 처마. 현관 맞배에 가려지는 중앙은 덧씌우지 않는다.
group='BeltEaves'
for s in [-1,1]:
 for i in range(68):
  x0=-10.68+i*.314;x1=x0+.314
  if s<0 and abs((x0+x1)/2)<3.36:continue
  lift=.18*(abs(x0)/10.68)**8
  a=(x0,s*6.00,5.36);b=(x1,s*6.00,5.36);c=(x1,s*6.93,4.93+lift);d=(x0,s*6.93,4.93+lift)
  add('JadeTile',[a,b,c,d],[(0,1,2,3) if s>0 else (3,2,1,0)])
  rod('JadeTile',a,d,.061,N=10);rod('Indigo',d,c,.071,N=10)
 for j in range(41):
  y0=-6.91+j*.337;y1=y0+.337
  a=(s*9.99,y0,5.37);b=(s*9.99,y1,5.37);c=(s*10.69,y1,5.02);d=(s*10.69,y0,5.02)
  add('JadeTile',[a,b,c,d],[(0,1,2,3) if s<0 else (3,2,1,0)])
  rod('JadeTile',a,d,.057,N=10);rod('Indigo',c,d,.07,N=10)

group='OfficeWalls'
for ya,yb in [(-5.86,1.12),(3.28,5.86)]:
 box('Plaster',2.85,(ya+yb)/2,6.36,.21,yb-ya,4.04,True)
 for h in [4.63,5.38,7.73,8.32]:box('Timber',2.85,(ya+yb)/2,h,.28,yb-ya,.12)
 for y in [ya+.085,yb-.085]:box('Timber',2.85,y,6.36,.306,.15,4.05)
box('Timber',2.85,2.20,7.03,.31,2.35,.18,True)
box('Plaster',2.85,2.20,7.75,.21,2.17,1.27,True)
# 펼쳐진 문짝을 경첩 축에서 집무실 안쪽으로 열어 문폭을 비운다.
for y in [1.12,3.28]:
 box('Oak',1.96,y,5.62,1.75,.10,2.54,True)
 for side in [-1,1]:
  for h in [4.60,5.26,6.57]:box('Timber',1.96,y+side*.067,h,1.66,.045,.085)
  for x in [1.18,2.73]:box('Timber',x,y+side*.073,5.62,.08,.049,2.43)
  box('Paper',1.96,y+side*.063,5.97,1.38,.028,1.11)
  for k in range(5):box('Timber',1.96+(k-2)*.24,y+side*.087,5.97,.031,.026,1.12)
  for h in [5.58,6.34]:box('Timber',1.96,y+side*.087,h,1.39,.025,.035)
  box('Brass',1.24,y+side*.082,5.29,.072,.038,.20)
box('Indigo',3.017,2.20,7.40,.085,2.05,.42)
for h in [7.20,7.60]:box('Brass',3.067,2.20,h,.015,2.04,.023)

group='MasterStudy'
# 테두리가 짜인 남색 깔개는 집무석과 방문객 좌석을 하나로 묶는다.
box('Indigo',-4.21,2.05,4.359,6.90,4.29,.012)
for s in [-1,1]:
 for off,mat,w in [(0,'Cinnabar',.075),(.085,'Linen',.018),(.175,'Celadon',.052)]:
  box(mat,-4.21,2.05+s*(2.09-off),4.369,6.79-2*off,w,.007)
  box(mat,-4.21+s*(3.39-off),2.05,4.371,w,4.18-2*off,.007)
# 책상과 방문객 의자의 방향은 집무실 문 및 마스터 자리와 맞춘다.
box('Oak',-4.14,2.00,5.32,1.37,3.10,.14)
box('Timber',-4.14,2.00,4.95,1.14,2.83,.66,True)
for y in [.62,3.38]:
 for x in [-4.69,-3.59]:
  turned('Timber',x,y,4.35,[(0,.102),(.055,.115),(.13,.078),(.24,.067),(.69,.085),(.82,.11),(.91,.104)],16)
for y in [1.05,2,2.95]:
 box('Oak',-3.555,y,4.98,.06,.81,.46)
 box('Indigo',-3.516,y,4.98,.025,.67,.32)
 for h in [4.85,5.115]:box('Brass',-3.49,y,h,.022,.63,.022)
 if y!=2:fabric('책상 단청',frieze,1,1,lambda u,v:(-3.492,y+(u-.5)*.60,4.87+.23*v))
 else:
  for k in range(8):
   a=k*pi/4
   p=[(-3.489,y,4.98),(-3.489,y+.045*sin(a-.42),4.98+.045*cos(a-.42)),(-3.489,y+.12*sin(a),4.98+.12*cos(a)),(-3.489,y+.045*sin(a+.42),4.98+.045*cos(a+.42))]
   add('Brass',p,[(0,1,2,3)])
fabric('대장 지도',chart,8,6,lambda u,v:(-4.59+u*.91,1.50+v*1.12,5.397+.015*abs(u-.5)))
for k in range(3):
 box('Paper',-4.22,.89,5.422+k*.064,.57,.32,.047)
 box('Cinnabar',-4.22,.89,5.451+k*.064,.59,.34,.015)
fabric('결재 장부',book,1,1,lambda u,v:(-4.51+.58*u,.73+.32*v,5.589))
turned('Celadon',-4.15,3.08,5.39,[(0,.088),(.02,.115),(.16,.121),(.22,.081),(.24,.092)],28)
for i in [-1,0,1]:
 rod('Oak',(-4.15+i*.021,3.08,5.58),(-4.15+i*.063,3.08,5.95+i*.024),.012,N=8)
def chair(x,y,face,high):
 group_z=4.35
 box('Timber',x,y,4.83,.69,.71,.115)
 box('Indigo' if high else 'Cinnabar',x,y,4.905,.65,.67,.055)
 box('COL',x,y,4.66,.69,.71,.63)
 for dx in [-.25,.25]:
  for dy in [-.28,.28]:
   rod('Oak',(x+dx*1.17,y+dy*1.13,group_z),(x+dx,y+dy,4.80),.041,.06,12)
 for dy in [-.29,.29]:
  rod('Timber',(x-face*.27,y+dy,4.85),(x-face*.39,y+dy,5.79 if high else 5.54),.047,N=14)
  if high:rod('Oak',(x-face*.32,y+dy,5.18),(x+face*.23,y+dy,5.17),.042,N=12)
 box('Oak',x-face*.36,y,5.55 if high else 5.35,.08,.62,.35 if high else .19)
 if high:box('Indigo',x-face*.307,y,5.55,.04,.5,.26)
chair(-6.66,2.0,1,True)
for y in [.73,3.46]:chair(-1.56,y,-1,False)
# 지도 벽과 족자, 문서장. 사무용 의자 뒤에는 마스터의 이동 공간을 둔다.
for y in [-1.68,2.0,5.0]:
 fabric('집무실 족자',tapestry if y!=2.0 else chart,14,10,lambda u,v:(-9.54+.025*cos(u*6*pi),y+(u-.5)*(1.05 if y!=2.0 else 2.9),5.0+(2.34 if y!=2.0 else 2.28)*v))
 rod('Brass',(-9.54,y-(.6 if y!=2 else 1.5),7.36),(-9.54,y+(.6 if y!=2 else 1.5),7.36),.041,N=12)
 for dy in [-.39,.39]:rod('Oak',(-9.89,y+dy,7.39),(-9.54,y+dy,7.39),.035,N=10)
for x in [-6.9,-3.4]:
 box('Timber',x,-4.86,4.94,2.96,.74,1.19,True)
 box('Oak',x,-4.86,5.58,3.06,.83,.10)
 for dx in [-.99,0,.99]:
  box('Oak',x+dx,-4.47,4.95,.85,.061,.92)
  box('Brass',x+dx,-4.425,5.08,.13,.055,.055)
 for k in range(2):
  box('Paper',x-.48,-4.84,5.67+k*.071,.64,.4,.056)
  box('Cinnabar',x-.48,-4.84,5.706+k*.071,.68,.42,.017)
 turned('Celadon',x+.73,-4.84,5.63,[(0,.10),(.04,.14),(.17,.174),(.28,.135),(.34,.076),(.39,.079)],28)
group='UpperGallery'
# 현관 지붕 뒤의 수납 벽은 1층 현관의 기존 지붕 충돌까지 감싼다.
for x0,x1 in [(-4.0,2.85),(2.85,4.0)]:
 box('Plaster',(x0+x1)/2,-5.63,5.43,x1-x0,.85,2.18,True)
 box('Oak',(x0+x1)/2,-5.63,6.54,x1-x0+.02,.88,.072)
 for h in [4.56,5.02,6.30]:box('Timber',(x0+x1)/2,-5.193,h,x1-x0,.043,.08)
 for i in range(1,math.ceil((x1-x0)/1.25)):
  box('Timber',x0+i*1.25,-5.18,5.46,.065,.055,2.04)
box('Timber',5.48,-4.63,4.83,2.8,.67,.13)
for x in [4.31,6.65]:
 for y in [-4.84,-4.42]:rod('Oak',(x,y,4.35),(x,y,4.78),.055,.073,12)
box('COL',5.48,-4.63,4.62,2.8,.65,.56)
for y in [-3.60,-1.12]:
 fabric('회랑 깃발',tapestry,12,8,lambda u,v:(3.01+.024*cos(u*6*pi),y+(u-.5)*1.02,5.45+1.60*v))
 rod('Oak',(3.01,y-.60,7.07),(3.01,y+.60,7.07),.044,N=12)
# 목재 알베도는 긴 변을 따라 타일링한다.
atlas_material=bpy.data.materials.new('Guild_HeritageAtlas')
atlas_material.use_nodes=True
atlas_tex=atlas_material.node_tree.nodes.new('ShaderNodeTexImage')
atlas_tex.image=bpy.data.images.load(str(root/'Assets/08.Models/Environment/CitadelGuildHall/GuildHeritageAtlas.png'),check_existing=True)
atlas_tex.image.pack()
atlas_material.node_tree.links.new(atlas_tex.outputs['Color'],atlas_material.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
materials['HeritageAtlas']=atlas_material
for name,file,tint in [('JadeTile','Ceramic',(.14,.35,.37)),('Stone','Granite',(1,1,1)),('Plaster','Lime',(1,1,1)),('Brass','Bronze',(1,1,1))]:
 m=materials[name]
 nt=m.node_tree
 tex=nt.nodes.new('ShaderNodeTexImage')
 tex.image=bpy.data.images.load(str(root/f'Assets/08.Models/Environment/CitadelGuildHall/Guild{file}.png'),check_existing=True)
 tex.image.pack()
 output=tex.outputs['Color']
 if name=='JadeTile':
  mix=nt.nodes.new('ShaderNodeMixRGB')
  mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=(*tint,1)
  nt.links.new(output,mix.inputs[1]);output=mix.outputs[0]
 shader=nt.nodes.get('Principled BSDF')
 nt.links.new(output,shader.inputs['Base Color'])
 shader.inputs['Roughness'].default_value={'Brass':.49,'JadeTile':.54,'Stone':.87,'Plaster':.94}[name]
 if name=='Brass':shader.inputs['Metallic'].default_value=.48
img=bpy.data.images.load(str(root/'Assets/08.Models/Environment/CitadelGuildHall/GuildTimber.png'),check_existing=True)
for n in ['Timber','Oak']:
 m=materials[n];nt=m.node_tree; tex=nt.nodes.new('ShaderNodeTexImage');tex.image=img
 mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.72;mix.inputs[2].default_value=(*palette[n],1)
 nt.links.new(tex.outputs['Color'],mix.inputs[1]);nt.links.new(mix.outputs[0],nt.nodes.get('Principled BSDF').inputs['Base Color'])
img.pack()
objs=[]
for (part,mat),(v,f) in geo.items():
 nm=('COL_'+part if mat=='COL' else 'VIS_'+part+'_'+mat)
 mesh=bpy.data.meshes.new(nm);mesh.from_pydata(v,[],f);mesh.update()
 ob=bpy.data.objects.new(nm,mesh);scene.collection.objects.link(ob);objs.append(ob)
 if mat=='COL':
  ob.hide_render=True;ob.display_type='WIRE';continue
 if part in ['Reception','Commons','Shell','NoticeBoard','PorchNotices','MasterStudy'] and mat in ['Timber','Oak','Indigo','Celadon','Stone','Cinnabar']:
  bm=bmesh.new();bm.from_mesh(mesh);bm.normal_update()
  edges=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0)>.68 and e.calc_length()>.055]
  if edges:bmesh.ops.bevel(bm,geom=edges,offset=.016,segments=3,affect='EDGES',clamp_overlap=True)
  bm.to_mesh(mesh);bm.free();mesh.update()
 mesh.materials.append(materials[mat]);uv=mesh.uv_layers.new(name='SurfaceUV')
 for p in mesh.polygons:
  if part=='Archive' and mat in ['Celadon','JadeTile','Brass'] and len(p.vertices)==4 and abs(p.normal.z)<.92:
   p.use_smooth=True
  ax=max(range(3),key=lambda j:abs(p.normal[j]));axes=[j for j in range(3) if j!=ax]
  coords=[mesh.vertices[idx].co for idx in p.vertices]
  if mat in ['Oak','Timber'] and max(q[axes[0]] for q in coords)-min(q[axes[0]] for q in coords)>max(q[axes[1]] for q in coords)-min(q[axes[1]] for q in coords):axes.reverse()
  for li in p.loop_indices:
   idx=mesh.loops[li].vertex_index
   q=mesh.vertices[idx].co;uv.data[li].uv=atlas_uv[(part,idx)] if mat=='HeritageAtlas' else (q[axes[0]]/3,q[axes[1]]/3)
scene.world=bpy.data.worlds.new('Guild_Daylight');scene.world.color=(.55,.55,.55)
# 골목에서 정면으로 읽을 수 있는 명조 현판. 내보내기 전에 글리프를 삼각 메시로 고정한다.
font=bpy.data.fonts.load('C:/Windows/Fonts/NotoSerifKR-VF.ttf')
letters=bpy.data.curves.new('GuildSignLettering','FONT');letters.body='모험가 길드';letters.font=font
letters.align_x='CENTER';letters.align_y='CENTER';letters.size=.51;letters.extrude=.008;letters.bevel_depth=.002;letters.resolution_u=6
sign=bpy.data.objects.new('VIS_Entry_Inscription',letters);scene.collection.objects.link(sign)
sign.location=(.19,-8.045,3.65);sign.rotation_euler=(pi/2,0,0);letters.materials.append(materials['Paper'])
bpy.context.view_layer.objects.active=sign;sign.select_set(True)
bpy.ops.object.convert(target='MESH')
sign=bpy.context.view_layer.objects.active;objs.append(sign)
coords=[v.co.copy() for v in sign.data.vertices]
sign.scale=(2.78/(max(v.x for v in coords)-min(v.x for v in coords)),.42/(max(v.y for v in coords)-min(v.y for v in coords)),1)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
sign_uv=sign.data.uv_layers.active or sign.data.uv_layers.new(name='SurfaceUV')
for loop in sign.data.loops:
 q=sign.data.vertices[loop.vertex_index].co
 sign_uv.data[loop.index].uv=(q.x,q.y)
sign.select_set(False)
letters=bpy.data.curves.new('StudySignLettering','FONT');letters.body='길드마스터 집무실';letters.font=font
letters.align_x='CENTER';letters.align_y='CENTER';letters.size=.33;letters.extrude=.004;letters.bevel_depth=.001;letters.resolution_u=6
office_sign=bpy.data.objects.new('VIS_Office_Inscription',letters);scene.collection.objects.link(office_sign)
office_sign.location=(3.078,2.2,7.40);office_sign.rotation_euler=(pi/2,0,pi/2);letters.materials.append(materials['Paper'])
bpy.context.view_layer.objects.active=office_sign;office_sign.select_set(True);bpy.ops.object.convert(target='MESH')
office_sign=bpy.context.view_layer.objects.active;objs.append(office_sign)
points=[v.co.copy() for v in office_sign.data.vertices]
office_sign.scale=(1.82/(max(v.x for v in points)-min(v.x for v in points)),.245/(max(v.y for v in points)-min(v.y for v in points)),1)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
uv=office_sign.data.uv_layers.active or office_sign.data.uv_layers.new(name='SurfaceUV')
for loop in office_sign.data.loops:
 q=office_sign.data.vertices[loop.vertex_index].co;uv.data[loop.index].uv=(q.x,q.y)
def camera(n,eye,aim,lens):
 c=bpy.data.cameras.new(n);o=bpy.data.objects.new(n,c);scene.collection.objects.link(o);o.location=eye;o.rotation_euler=(Vector(aim)-o.location).to_track_quat('-Z','Y').to_euler();c.lens=lens;c.clip_start=.04;return o
ext=camera('Exterior',(-22,-35,15),(0,-.35,5.25),39)
inside=camera('Interior',(-1.8,-5.6,2.02),(.4,3.2,2.07),17)
scene.camera=ext;scene.render.engine='BLENDER_WORKBENCH'
sh=scene.display.shading;sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_shadows=True;sh.show_cavity=True;sh.cavity_type='WORLD';sh.cavity_ridge_factor=1.1;sh.cavity_valley_factor=1.05;sh.background_type='WORLD'
scene.render.resolution_percentage=100;scene.render.resolution_x=1200;scene.render.resolution_y=760
scene.render.engine='CYCLES';scene.cycles.samples=8;scene.cycles.use_denoising=True
scene.world.use_nodes=True
bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs['Color'].default_value=(.57,.66,.76,1);bg.inputs['Strength'].default_value=.65
def area(label,position,target,power,size,color):
 light=bpy.data.lights.new(label,'AREA');light.energy=power;light.shape='DISK';light.size=size;light.color=color
 ob=bpy.data.objects.new(label,light);scene.collection.objects.link(ob);ob.location=position
 ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
area('Sunlit Courtyard',(-11,-18,22),(0,0,2),30000,9,(1,.84,.65))
area('East Skylight',(11,-2,14),(0,0,3),15500,10,(.78,.88,1))
area('Hall Bounce',(-2,-3.4,4.25),(0,4,1.5),550,5,(1,.88,.73))
area('Clerestory',(5,3.7,3.85),(-2,3,1.8),260,3,(1,.83,.67))
area('Study Window',(-5,-3.8,7.71),(-4,2,5.25),750,4.5,(1,.9,.76))
area('Gallery Window',(6.8,-3.5,7.78),(7.6,2,5.12),630,4,(.86,.91,1))
area('Hall Stair Window',(8.7,.2,7.48),(8.6,-.7,2.05),220,2.3,(1,.86,.73))
for o in bpy.context.selected_objects:o.select_set(False)
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0]
bpy.ops.export_scene.fbx(filepath=str(out/'CitadelGuildHall.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False)
for o in objs:
 if o.name.startswith('COL_'):o.hide_set(True)
if bpy.app.background and not bpy.data.filepath and prev.name=='Scene':
 bpy.data.scenes.remove(prev);prev=scene
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(out/'CitadelGuildHall.blend'),compress=True)
else:
 bpy.data.libraries.write(str(out/'CitadelGuildHall.blend'),{scene},fake_user=True,compress=True)
for label,cam in [('Exterior',ext),('Reception',inside),('Stairs',camera('StairApproach',(6.37,-5.57,1.91),(8.72,-.01,2.83),19)),('Gallery',camera('UpperGallery',(7.13,4.93,6.05),(2.80,1.95,6.33),21)),('Study',camera('MasterStudy',(.79,-.21,6.05),(-4.61,2.10,5.40),21))]:
 scene.camera=cam;scene.render.filepath=str(ev/('BlenderTwoStorey'+label+'.png'));bpy.ops.render.render(write_still=True,scene=scene.name)
bpy.context.window.scene=prev
result={'objects':len(objs),'tris':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in objs if o.name.startswith('VIS_')),'files':[str(f) for f in out.iterdir()]}
