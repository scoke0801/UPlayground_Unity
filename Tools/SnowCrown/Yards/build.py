"""설산 생활 마당 5종. Blender 5.2에서 runpy.run_path로 실행한다."""
from pathlib import Path
import bpy,bmesh,random,runpy
from mathutils import Vector as V
from math import *
root=Path(__file__).resolve().parent
textures=root.parent/'Textures'
repo=root.parents[2]
trades=repo/'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/Trades'
wander=runpy.run_path(str(repo/'.claude/skills/organic-modeling-quality/templates/organic_lib.py'))['wander']
rng=random.Random(743)
B,G,K,W,I,R,L,T='Wood Gold Slate Ivory Ice Roof Light Tile'.split()
palette={B:'633e30',G:'cb9043',K:'41455b',W:'f7eee0',I:'70d9f4',R:'274564',L:'ffcc71',T:'979ab0'}
palette.update(Bark='633921',Endgrain='daa060',Stave='904829',Canvas='d6ba8c',Iron='394150')
def material(key):
 name='Village_'+key
 if name in bpy.data.materials:return bpy.data.materials[name]
 m=bpy.data.materials.new(name)
 m.use_nodes=True
 tree=m.node_tree
 bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
 h=palette[key]
 m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
 bs.inputs[0].default_value=m.diffuse_color
 bs.inputs['Roughness'].default_value=.33 if key in (I,G) else .57
 if key==G:bs.inputs['Metallic'].default_value=.65
 def tex(path,socket,x,y):
  a=tree.nodes.new('ShaderNodeTexImage');a.location=(x,y)
  a.image=bpy.data.images.load(str(path),check_existing=True)
  if path.parent.name=='Relief' or path.stem.endswith('Normal'):a.image.colorspace_settings.name='Non-Color'
  tree.links.new(a.outputs[0],socket)
  return a
 base=None
 if key in (W,I):base=tex(textures/(key+'.png'),bs.inputs[0],-670,310)
 if (trades/(key+'.png')).exists():
  base=tex(trades/(key+'.png'),bs.inputs[0],-670,310)
 if key=='Iron':
  bs.inputs['Metallic'].default_value=.72
  bs.inputs['Roughness'].default_value=.34
 if key==L:
  bs.inputs['Emission Color'].default_value=m.diffuse_color
  bs.inputs['Emission Strength'].default_value=2
 else:
  prefix=key if key in (B,I,G) else 'Wood' if key in ('Stave','Bark') else 'Gold' if key=='Iron' else 'Stone'
  normal=tree.nodes.new('ShaderNodeNormalMap');normal.location=(-510,-290)
  bump=tree.nodes.new('ShaderNodeBump');bump.location=(-240,-250)
  normal.inputs['Strength'].default_value=.48;bump.inputs['Strength'].default_value=.23;bump.inputs['Distance'].default_value=.012
  path=trades/(key+'Normal.png')
  tex(path if path.exists() else textures/'Relief'/(prefix+'Normal.png'),normal.inputs['Color'],-930,-270)
  tex(textures/'Relief'/(prefix+'Height.png'),bump.inputs['Height'],-930,-620)
  tree.links.new(normal.outputs[0],bump.inputs['Normal'])
  tree.links.new(bump.outputs[0],bs.inputs['Normal'])
 tree.nodes.active=base or bs
 return m

verts=[];faces=[];slots=[];labels={}
def loft(m,rows,axes=None,radial=None,log=None):
 if m==B:m='Stave'
 rows=list(rows);a=len(verts);n=len(rows[0])
 for i,row in enumerate(rows):
  verts.extend(row)
  if i:
   for j in range(n):
    p=a+(i-1)*n+j;q=a+(i-1)*n+(j+1)%n
    faces.append((p,q,q+n,p+n));slots.append(m)
 faces.extend((list(range(a,a+n))[::-1],list(range(len(verts)-n,len(verts)))))
 slots.extend([m,m])
 for j in range(a,len(verts)):labels[j]=(m,axes,radial,log)
def box(m,x,y,z,w,d,h,b=.009,dy=0):
 b=min(.28*min(w,d,h),b)
 loft(m,[[(x+u*(w/2-e),y+v*(d/2-e),z+t+v*dy) for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]] for e,t in ([(b,-h/2),(0,b-h/2),(0,h/2-b),(b,h/2)] if b else [(0,-h/2),(0,h/2)])],axes=max(range(3),key=lambda j:(w,d,h)[j]))
def turn(m,x,y,z,pr,n=12):
 n=max(n,20 if max(r for a,r in pr)<.2 else 32)
 loft(m,[[(x+r*cos(tau*(j+.5)/n),y+r*sin(tau*(j+.5)/n),z+a) for j in range(n)] for a,r in pr],radial=(x,y,z,max(r for a,r in pr),max(a for a,r in pr)))
def rod(m,a,b,r,n=8,r2=None):
 if n>5:n=max(n,12 if r<.065 else 18)
 t=(V(b)-V(a)).normalized()
 u=t.cross(V((0,0,1)) if abs(t.z)<.9 else V((1,0,0))).normalized();v=t.cross(u)
 loft(m,[[V(p)+s*(u*cos(tau*i/n)+v*sin(tau*i/n)) for i in range(n)] for p,s in [(a,r),(b,r2 or r)]],axes=max(range(3),key=lambda j:abs(t[j])))
def curve(m,path,r,n=6):
 for a,b in zip(path,path[1:]):rod(m,a,b,r,n)
def lantern(x,y,z):
 turn(K,x,y,z,[(0,.04),(.055,.152),(.097,.14)],8)
 turn(L,x,y,z,[(.081,.112),(.32,.143)],8)
 turn(G,x,y,z,[(.304,.155),(.344,.164),(.411,.048),(.445,.035)],8)
 for i in range(4):
  a=i*pi/2+pi/4
  rod(K,(x+.111*cos(a),y+.111*sin(a),z+.06),(x+.143*cos(a),y+.143*sin(a),z+.33),.016,5)
def barrel_parts(x,y,z,r,h,emit,cap,stud,snow=False):
 # 휜 통널은 중앙이 도톰하고 이음부마다 좁은 음각을 둔다.
 def radius(q):return r*(.851+.149*(1-(2*q-1)**2))
 def shell(key,profile,n,groove=False):
  rows=[]
  for level,rad in profile:
   rows.append([(x+rad*scale*cos(a),y+rad*scale*sin(a),level)
       for j in range(n)
       for a,scale in ([(tau*(j+t)/n,k) for t,k in ((0,.976),(.045,1),(.5,1),(.955,1))] if groove else [(tau*j/n,1)])])
  emit(key,rows)
 shell('Stave',[(z+q*h,radius(q)) for q in [0,.035,.18,.33,.5,.67,.82,.965,1]],16,True)
 for q in (.117,.474,.883):
  profile=[]
  for t,extra in [(-.036,.001),(-.029,.013),(.029,.013),(.036,.001)]:
   profile.append((z+h*(q+t),radius(q+t)+extra))
  shell('Iron',profile,40)
  for j in range(8):
   a=tau*(j+.125)/8
   p=lambda dr:(x+(radius(q)+dr)*cos(a),y+(radius(q)+dr)*sin(a),z+h*q)
   stud('Gold',p(.009),p(.023),.014,10,.012)
 shell('Iron',[(z+h-.024,.876*r),(z+h,.873*r),(z+h+.004,.86*r)],40)
 shell('Stave',[(z+h+.002,.804*r),(z+h+.014,.799*r)],40)
 if snow:
  cap('Ivory',x,y,z+h,[(.011,.849*r),(.03,.815*r),(.045,.745*r),(.049,.61*r)],40)
 else:
  cap('Stave',x+r*.38,y+r*.24,z+h+.014,[(0,.038),(.012,.039),(.016,.035)],20)
def barrel(x,y,z,r=.32,h=.83):
 def emit(key,rows):loft(key,rows,radial=(x,y,z,r,h))
 barrel_parts(x,y,z,r,h,emit,turn,rod)

def logs(x,y,z,count,layers,r):
 for j in range(layers):
  for i in range(count-j):
   a=x+2*r*(i-(count-j-1)/2)
   b=z+r+j*1.722*r
   d=rng.uniform(.365,.462)
   radius=r*rng.uniform(.979,1.012)
   phase=rng.uniform(0,tau)
   n=24
   # 묶음의 맞물림을 해치지 않는 범위에서 중심선을 휘고 절단 각도를 달리한다.
   spine=wander((a,y-d,b),(0,1,0),d+.38,3,.008,i*73+j+1)
   rows=[]
   for k,p in enumerate(spine):
    row=[]
    for q in range(n):
     t=tau*q/n
     rad=radius*(1+.019*sin(3*t+phase)+.011*cos(5*t+phase+k*.47)-.009*k)
     row.append((p.x+rad*cos(t),p.y+.009*sin(t+phase),p.z+rad*sin(t)))
    rows.append(row)
   loft('Bark',rows,log=(a,b,r,phase,y-d))
   slots[-2:]=['Endgrain','Endgrain']
def timber():
 for x in [-1.99,.88]:
  for y in [-.29,1.02]:
   h=2.14+.23*y
   box(B,x,y,h*.5,.159,.153,h,.019)
   box(K,x,y,.135,.217,.212,.27,.024)
   box(G,x,y,.27,.198,.193,.042)
   rod(B,(x,y,h-.63),(x+.49*(-1 if x>0 else 1),y,h-.09),.079,5)
  for z in [.29,.89,1.49]:
   box(B,x,.35,z,.086,1.33,.135)
 for y in [-.29,1.02]:
  box(B,-.55,y,2.06+.23*y,3.39,.198,.19,.02)
 for j in range(6):box(B,-.55,.983,.34+j*.303,2.84,.111,.26)
 box(B,-.55,.37,.135,2.87,1.12,.19)
 logs(-.55,.321,.23,10,6,.133)
 for j in range(10):
  x=-2.089+.341*j
  box(R,x,.336,2.268,.337,1.94,.129,.014,.223)
  box(W,x,.339,2.37,.341,1.953,rng.uniform(.09,.137),.023,.225)
  if j%3==0:rod(I,(x,-.612,2.01),(x-.008,-.615,1.81+rng.random()*.11),.037,6,.006)
 box(G,-.55,-.642,2.038,3.427,.058,.084)
 barrel(1.728,.669,0,.395,.995)
 barrel(1.523,-.155,0,.29,.67)
 lantern(1.728,.669,1.009)
def wash():
 for x in [-2.111,2.111]:
  turn(B,x,.84,0,[(0,.112),(2.51,.073)],10)
  turn(K,x,.84,0,[(0,.184),(.151,.169),(.32,.134)])
  turn(G,x,.84,0,[(2.266,.112),(2.39,.109)])
  turn(W,x,.84,0,[(2.48,.093),(2.57,.062)])
 def h(x):return 2.079+.27*(x/2.111)**2
 curve(B,[(i*.264,.84,h(i*.264)) for i in range(-8,9)],.021)
 for i,(x,w,d,m) in enumerate([(-1.57,.67,.88,R),(-.876,.53,.59,W),(-.122,.82,1.025,G),(.714,.644,.8,I),(1.544,.781,.955,R)]):
  def cloth(key,start,end,extra):
   rows=[]
   for j in range(13):
    u=j/12;a=x+(u-.5)*w
    v=.84+.039*sin(u*tau*2+.76*i)
    rows.append([(a,v+q+.167*f*f+extra,h(a)-f*(d+.043*sin(tau*u+.9*i))) for q,f in [(-.018,start),(.018,start),(.018,end),(-.018,end)]])
   loft(key,rows)
  cloth(m,0,1,0)
  for f in [.814,.912]:cloth(W if m!=W else R,f,f+.034,-.006)
  for k in [-1,1]:
   a=x+k*w*.368
   box(B,a,.833,h(a)-.013,.042,.127,.124)
 # 분할 석축 우물과 물동이
 for j in range(3):
  for i in range(12):
   a=(i+j*.5)*tau/12
   loft(T if (j+i)%4 else K,[[(-1.26+r*cos(t),-.1+r*sin(t),z) for t,r in [(a,.72),(a+.5,.72),(a+.5,.464),(a,.464)]] for z in [.245*j,.245*j+.24]])
 turn(I,-1.26,-.1,0,[(.44,.467),(.482,.467)],24)
 for x in [-1.856,-.664]:
  box(B,x,-.1,.988,.112,.152,.526)
 rod(B,(-1.995,-.1,1.147),(-.52,-.1,1.147),.091,12)
 for i in range(6):rod(G,(-1.4+i*.049,-.1,1.147),(-1.357+i*.049,-.1,1.147),.11,10)
 rod(G,(-1.26,-.208,1.147),(-1.26,-.208,.463),.017)
 for x,y,r in [(1.357,-.007,.502),(.615,-.316,.284)]:
  turn(B,x,y,0,[(0,r*.79),(.258,r),(.319,r)])
  turn(K,x,y,0,[(.197,r*.983),(.24,r*1.012)])
  turn(I,x,y,0,[(.318,.872*r),(.329,.872*r)])
  box(W,x+.117,y-.094,.37,r*.72,r*.73,.094,.024)
def sack(x,y,z,r,h):
 # 밑단과 주둥이에 주름을 모으고 매듭 아래는 납작하게 조인다.
 rows=[]
 seed=x*33+y*14
 for f,k,wr in [(0,.6,.013),(.042,.824,.021),(.11,.937,.021),(.24,.99,.015),(.42,1,.009),(.62,.945,.014),(.71,.876,.028),(.79,.716,.042),(.854,.467,.06),(.881,.294,.084),(.9,.23,.053),(.927,.229,.046),(.961,.377,.133),(.995,.402,.164),(1,.369,.166),(.986,.32,.155),(.955,.22,.103)]:
  row=[]
  for i in range(40):
   a=tau*i/40
   p=a+.19*f+seed
   rad=r*k*(1+wr*(sin(8*p)+.45*sin(5*p))+.026*cos(3*p))
   row.append((x+rad*cos(a)+f*f*.077,y+rad*sin(a)*.87,z+f*h+.014*sin(4*a+seed)*f**4))
  rows.append(row)
 loft('Canvas',rows,radial=(x,y,z,r,h))
 for j in range(3):
  turn('Stave',x+.063,y,z+.894*h+.014*j,[(0,.255*r),(.007,.278*r),(.015,.255*r)],24)
 for j in [-1,1]:
  a=x+.062
  curve('Stave',[(a,y-.092,z+.913*h),(a+j*.052,y-.137,z+.883*h),(a+j*.088,y-.202,z+.827*h),(a+j*.083,y-.24,z+.783*h)],.011,8)
def crate(x,y,z,w,d,h):
 box('Stave',x,y,z+h/2,w-.021,d-.022,h-.008,.021)
 for i in range(5):
  for s in [-1,1]:
   box('Stave',x+(i-2)*w/5,y+s*d*.5,z+h/2,w/5-.007,.033,h-.022,.006)
   box('Stave',x+s*w*.5,y+(i-2)*d/5,z+h/2,.031,d/5-.006,h-.022,.006)
  box('Stave',x+(i-2)*w/5,y,z+h-.013,w/5-.008,d-.018,.026,.004)
 for i in (-1,1):
  for j in (-1,1):
   box('Iron',x+i*(w*.5-.023),y+j*d*.5,z+h*.5,.077,.054,h)
   for q in [.069,h-.069]:
    rod(G,(x+i*(w*.5-.038),y+j*d*.5,z+q),(x+i*(w*.5-.038),y+j*(d*.5+.044),z+q),.018,12)
  box('Iron',x+i*w*.29,y,z+h/2,.047,d+.041,h+.015)
 for i in [0,1]:
  box('Stave',x,y-d*.5-.038,z+.08+i*(h-.16),w-.083,.073,.105)
 rod('Stave',(x-w*.37,y-d*.5-.043,z+.11),(x+w*.37,y-d*.5-.043,z+h-.11),.053,5)
def cart():
 for y in [-.345,.744]:
  # 썰매 날이 올라가는 구간에서는 접선에 수직으로 단면을 둬 끝단 납작해짐을 막는다.
  points=[(-1.63,.084,0)]+[(1.294+.694*sin(t),.084+.58*(1-cos(t)),t) for t in [i*pi/36 for i in range(19)]]
  def rail(key,width,base,top):
   loft(key,[[(x-v*sin(t),y+u,z+v*cos(t)) for u,v in [(-width,base),(width,base),(width,top),(-width,top)]] for x,z,t in points],axes=0)
  rail(B,.073,-.069,.084)
  rail('Iron',.074,-.084,-.065)
  for x in [-1.351,-.169,1.101]:
   box(B,x,y,.286,.17,.138,.367,.019)
   box(G,x,y,.274,.18,.151,.072)
  for x in [-1.59,1.33]:
   box(B,x,y,.773,.095,.084,.776)
   turn(G,x,y,0,[(1.119,.089),(1.177,.074)],8)
  box(B,-.13,y,.749,3.046,.099,.146)
 for j in range(7):box(B,-.117,.20+(j-3)*.192,.477,3.211,.181,.142,.015)
 crate(-.945,.224,.55,1.03,.851,.882)
 crate(-.96,.21,1.442,.832,.712,.434)
 crate(.095,.214,.55,.863,.876,.551)
 for x,y,z in [(1.023,.185,.55),(.107,.22,1.113),(-1.94,-.137,0),(-1.931,.633,0)]:
  sack(x,y,z,.368,.852)
 for y in [-.345,.744]:
  curve(G,[(-1.545,y,.53),(-1.393,y*.524,1.421),(-1.332,y*.519,1.89),(-.588,y*.519,1.89),(-.481,y*.524,1.418),(-.339,y,.57)],.023)
 rod(B,(1.99,-.363,.664),(1.99,.754,.664),.055)
def fence():
 for i,x in enumerate([-1.395,0,1.395]):
  h=1.129 if i!=2 else 1.679
  box(B,x,0,h*.5,.163,.163,h,.024)
  box(K,x,0,.126,.203,.214,.252,.017)
  box(G,x,0,h-.09,.193,.19,.065,.01)
  if i!=2:box(W,x,0,h+.016,.202,.218,.058,.015)
  else:
   box(B,1.11,0,1.561,.711,.137,.12)
   rod(B,(1.403,0,1.212),(1.103,0,1.564),.049)
   box(W,1.106,0,1.645,.728,.146,.056)
   lantern(.895,0,1.06)
 for z in [.373,.849]:
  box(B,0,0,z,2.801,.092,.137)
  box(W,0,0,z+.088,2.803,.106,.054)
 for x in [-.692,.692]:
  for d in [-1,1]:rod(B,(x-.63,d*.023,.378),(x+.63,d*.023,.847),.046,5)
  turn(K,x,0,0,[(.581,.068),(.643,.065)],8)
def rack():
 box(B,-.387,0,.084,1.48,.84,.168)
 for x in [-1.082,.298]:
  for y in [-.319,.319]:
   box(B,x,y,.478,.078,.087,.956)
   box(G,x,y,.874,.081,.09,.045)
 logs(-.39,.009,.166,5,4,.132)
 barrel(.767,0,0,.365,.846)
 box(W,.767,.012,.88,.384,.432,.068,.023)
plans={'YardTimber':timber,'YardWash':wash,'YardCart':cart,'Fence':fence,'Rack':rack}
def texture_uv(data,labels):
 uv=data.uv_layers.active
 if not uv:uv=data.uv_layers.new(name='Surface')
 for face in data.polygons:
  first=face.vertices[0]
  if first not in labels:continue
  key,axes,radial,log=labels[first]
  loops=list(face.loop_indices)
  def point(i):
   p=data.vertices[data.loops[i].vertex_index].co
   return (-p.x,-p.y,p.z)
  xyz=[point(i) for i in loops]
  normal=face.normal
  axis=max(range(3),key=lambda j:abs(normal[j]))
  if log:
   x,z,r,angle,front=log
   if abs(normal.y)>.93:
    # 단면마다 뚜렷한 중심이 보이고 균열 방향이 겹치지 않도록 회전한다.
    coords=[(.5+.452*((a-x)*cos(angle)-(c-z)*sin(angle))/r,.5+.452*((a-x)*sin(angle)+(c-z)*cos(angle))/r) for a,b,c in xyz]
   else:
    coords=[((atan2(c-z,a-x)/tau+.25)%1,(b-front)*1.25+angle/tau) for a,b,c in xyz]
    if max(u for u,v in coords)-min(u for u,v in coords)>.5:
     coords=[(u+1 if u<.5 else u,v) for u,v in coords]
  elif radial:
   x,y,z,r,h=radial
   if len(loops)>4 or max(c for a,b,c in xyz)-min(c for a,b,c in xyz)<.0001:
    coords=[((a-x)/(2*r)+.5,(b-y)/(2*r)+.5) for a,b,c in xyz]
   else:
    wraps=4 if key=='Canvas' else 2
    coords=[]
    for a,b,c in xyz:
     t=(c-z)/h
     dx=.077*t*t if key=='Canvas' else 0
     u=(atan2(b-y,a-x-dx)/tau-.25)%1
     coords.append((u,(c-z)*(2 if key=='Canvas' else 1)))
    shift=max(u for u,v in coords)-min(u for u,v in coords)>.5
    coords=[(wraps*(u+1 if shift and u<.5 else u)+x,v+y) for u,v in coords]
  else:
   u,v=[(1,2),(0,2),(0,1)][axis]
   if axes==u:u,v=v,u
   coords=[(p[u]/1.1,p[v]/1.1) for p in xyz]
  for i,coord in zip(loops,coords):uv.data[i].uv=coord
 data.update()
 if all(len(f.vertices)<=4 for f in data.polygons):
  data.calc_tangents()
  assert all(loop.tangent.length>.98 for loop in data.loops)
  data.free_tangents()

def preview_houses(scene):
 # 마당과 같은 통널·띠쇠 재질을 도입한 두 모델만 내보낸다.
 q=runpy.run_path(str(root.parent/'Village'/'Quarters.py'))
 g=q['g']
 g['plans']=q['plans']
 g['mats']={k:material(k) for k in palette}
 for name in ['HouseF','HouseG']:
  g['barrel_labels']={}
  ob=g['bake'](name,scene)
  texture_uv(ob.data,g['barrel_labels'])
  bpy.context.view_layer.update()
  g['export'](name,ob)
  stats[name]=[len(ob.data.loop_triangles),[m.name for m in ob.data.materials]]
  ob.hide_render=True
  ob.select_set(False)

def make(name,scene):
 plans[name]()
 data=bpy.data.meshes.new(name)
 # 마을 모델과 동일하게 Unity -Z를 정면으로 삼는다.
 data.from_pydata([(-x,-y,z) for x,y,z in verts],[],faces)
 order=list(dict.fromkeys(slots))
 for m in order:data.materials.append(material(m))
 for f,key in zip(data.polygons,slots):f.material_index=order.index(key)
 bm=bmesh.new();bm.from_mesh(data)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.normal_update()
 for f in bm.faces:f.smooth=True
 for e in bm.edges:e.smooth=e.calc_face_angle()<radians(56)
 assert all(e.is_manifold for e in bm.edges)
 assert min(f.calc_area() for f in bm.faces)>1e-9
 bm.to_mesh(data);bm.free();data.update()
 texture_uv(data,labels)
 ob=bpy.data.objects.new(name,data);scene.collection.objects.link(ob)
 ob.select_set(True);bpy.context.view_layer.objects.active=ob
 mod=ob.modifiers.new('WeightedNormals','WEIGHTED_NORMAL')
 mod.keep_sharp=True
 assert bpy.ops.object.modifier_apply(modifier=mod.name)=={'FINISHED'}
 tri=ob.modifiers.new('Triangulate','TRIANGULATE')
 if hasattr(tri,'keep_custom_normals'):tri.keep_custom_normals=True
 assert bpy.ops.object.modifier_apply(modifier=tri.name)=={'FINISHED'}
 bpy.context.view_layer.update()
 path=root/(name+'.fbx')
 # 다른 장면에 동명 모델이 있어도 내보내는 단일 오브젝트의 이름만 원래대로 기록한다.
 import io_scene_fbx.export_fbx_bin as exporter
 original=exporter.fbx_name_class
 try:
  exporter.fbx_name_class=lambda label,kind:original(name.encode() if kind in (b'Geometry',b'Model') and label in (ob.name.encode(),ob.data.name.encode()) else label,kind)
  assert bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,path_mode='STRIP')=={'FINISHED'}
 finally:exporter.fbx_name_class=original
 ob.select_set(False)
 assert bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)=={'FINISHED'}
 rb,=bpy.context.selected_objects
 assert rb.data.uv_layers and rb.data.has_custom_normals
 rb.data.calc_tangents()
 assert all(loop.tangent.length>.98 for loop in rb.data.loops)
 rb.data.free_tangents()
 assert max((rb.matrix_world@v.co-ob.data.vertices[i].co).length for i,v in enumerate(rb.data.vertices))<.002
 assert [m.name.split('.')[0] for m in rb.data.materials]==['Village_'+k for k in order]
 bm=bmesh.new();bm.from_mesh(rb.data)
 assert all(e.is_manifold for e in bm.edges)
 bm.free()
 me=rb.data
 bpy.data.objects.remove(rb,do_unlink=True);bpy.data.meshes.remove(me)
 bounds=[(round(min(p[i] for p in ob.bound_box),3),round(max(p[i] for p in ob.bound_box),3)) for i in range(3)]
 assert ob.dimensions.x<=5 and ob.dimensions.y<=3 and abs(bounds[2][0])<.002
 stats[name]=[len(ob.data.loop_triangles),str(bounds),order]
 verts.clear();faces.clear();slots.clear();labels.clear()
 return ob
def run():
 w=bpy.context.window;old=w.scene
 before={kind:set(getattr(bpy.data,kind)) for kind in ('materials','images','meshes','cameras')}
 scene=bpy.data.scenes.new('SnowYards');w.scene=scene
 try:
  objects=[make(name,scene) for name in plans]
  preview_houses(scene)
  scene.render.engine='BLENDER_WORKBENCH'
  sh=scene.display.shading
  sh.color_type='TEXTURE';sh.show_cavity=True;sh.cavity_type='BOTH'
  cam=bpy.data.objects.new('YardCam',bpy.data.cameras.new('YardCam'));scene.collection.objects.link(cam);scene.camera=cam
  scene.render.resolution_x=960;scene.render.resolution_y=680;scene.render.resolution_percentage=100
  scene.render.image_settings.file_format='PNG'
  for ob in objects:
   for other in objects:other.hide_render=other!=ob
   center=V((0,0,ob.dimensions.z*.5))
   cam.location=center+V((.37,1,.45))*max(ob.dimensions.x*.1,1)
   cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
   cam.data.type='ORTHO';cam.data.ortho_scale=ob.dimensions.x*1.19;cam.data.clip_start=.01
   cam.location=center+V((.37,1,.45))*9
   scene.render.filepath=str(root/(ob.name.split('.')[0]+'Trades.png'))
   bpy.ops.render.render(write_still=True,scene=scene.name)
  for ob in objects:ob.hide_render=True
  for name,target,angle in [('HouseG',(2.37,.12,.434),(6,3,4)),('HouseF',(-1.52,1.46,.86),(-3,6,3))]:
   ob=next(o for o in scene.objects if o.name.split('.')[0]==name)
   ob.hide_render=False
   cam.location=V(target)+V(angle)
   cam.rotation_euler=(-V(angle)).to_track_quat('-Z','Y').to_euler()
   cam.data.ortho_scale=2.85
   scene.render.filepath=str(root/(name+'Cooper.png'))
   bpy.ops.render.render(write_still=True,scene=scene.name)
   ob.hide_render=True
 finally:
  w.scene=old
  for obj in list(scene.objects):bpy.data.objects.remove(obj,do_unlink=True)
  bpy.data.scenes.remove(scene)
  for kind in ['meshes','cameras','materials','images']:
   pool=getattr(bpy.data,kind)
   for asset in set(pool)-before[kind]:
    if not asset.users:pool.remove(asset)
stats={}
if __name__=='__main__':run()

