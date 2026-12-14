# Blender MCP에서 전용 장면을 만들고 미터 단위 FBX를 내보낸다.
import bpy,bmesh,random
from math import *
from mathutils import Vector as V
from pathlib import Path
out=Path(__file__).parent
window=bpy.context.window
old=window.scene
s=bpy.data.scenes.new("Astra_Crown")
window.scene=s
I,W,G,S,L,T='Ice Ivory Gold Slate Light Tile'.split()
palette={I:(.09,.55,.92),W:(.91,.91,.84),G:(.83,.44,.12),S:(.095,.145,.23),L:(1,.62,.15),T:(.27,.43,.61),'Glow':(.057,.82,1)}
materials={}
for name,color in palette.items():
 if name in bpy.data.materials and bpy.data.materials[name].get('astra_palace'):
  materials[name]=bpy.data.materials[name];continue
 m=bpy.data.materials.new(name)
 m['astra_palace']=True
 m.diffuse_color=(*color,1)
 m.use_nodes=True
 tree=m.node_tree
 bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
 bs.inputs['Base Color'].default_value=m.diffuse_color
 bs.inputs['Roughness'].default_value=.24 if name in (I,T,G) else .46
 bs.inputs['Metallic'].default_value=.76 if name==G else .08
 tex=out.parent/'Textures'/(name+'.png')
 if tex.exists():
  img=tree.nodes.new('ShaderNodeTexImage')
  img.location=(-550,300)
  img.image=bpy.data.images.load(str(tex),check_existing=True)
  tree.links.new(img.outputs[0],bs.inputs['Base Color'])
 if name in (L,'Glow'):
  bs.inputs['Emission Color'].default_value=m.diffuse_color
  bs.inputs['Emission Strength'].default_value=3
 materials[name]=m
for name,m in materials.items():
 if name in (L,'Glow'):continue
 prefix='Stone' if name in (W,S,T) else name
 tree=m.node_tree
 bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
 if bs.inputs['Normal'].is_linked:continue
 normal=tree.nodes.new('ShaderNodeNormalMap')
 normal.location=(-510,-280);normal.inputs['Strength'].default_value=.55
 bump=tree.nodes.new('ShaderNodeBump')
 bump.location=(-220,-260);bump.inputs['Strength'].default_value=.23
 bump.inputs['Distance'].default_value=.019
 for kind,target in [('Height',bump.inputs['Height']),('Normal',normal.inputs['Color'])]:
  a=tree.nodes.new('ShaderNodeTexImage')
  a.location=(-920,-630 if kind=='Height' else -260)
  a.image=bpy.data.images.load(str(out.parent/'Textures'/'Relief'/(prefix+kind+'.png')),check_existing=True)
  a.image.colorspace_settings.name='Non-Color'
  tree.links.new(a.outputs[0],target)
 tree.links.new(normal.outputs[0],bump.inputs['Normal'])
 tree.links.new(bump.outputs[0],bs.inputs['Normal'])
verts=[]; polys=[]; slots=[]; stats={}
# 곡선의 단면과 길이를 따라 UV를 연속 배치하고 결정과 마개만 평면 처리한다.
strip={}
def loft(mat,rows,flow=False,closed=False):
 rows=list(rows)
 n=len(rows[0]); first=len(verts)
 for row in rows: verts.extend(row)
 end=len(verts)-n
 if closed:
  verts[-n:]=[]
  end-=n
  for j in range(n):
   k=(j+1)%n
   polys.append((end+j,end+k,first+k,first+j));slots.append(mat)
 else:
  polys.extend([list(range(first,first+n))[::-1],list(range(end,end+n))])
  slots.extend([mat]*2)
 if flow:
  path=0
  for i in range(len(rows)-1-int(closed)):
   p,q=rows[i:i+2]
   dy=sum((V(a)-V(b)).length for a,b in zip(p,q))/n
   u=0
   for j in range(n):
    k=(j+1)%n
    dx=((V(p[k])-V(p[j])).length+(V(q[k])-V(q[j])).length)*.5
    idx=first+n*i
    strip[len(polys)+i*n+j]={idx+j:(u,path),idx+k:(u+dx,path),idx+n+k:(u+dx,path+dy),idx+n+j:(u,path+dy)}
    u+=dx
   path+=dy
 for a in range(first,end,n):
  for j in range(n):
   b=a+j; c=a+(j+1)%n
   polys.append((b,c,c+n,b+n))
   slots.append(mat)
def turn(m,x,y,profile,n=8,ratio=1):
 if n==8 and m in (W,G) and max(r for z,r in profile)>=.25:n=16
 loft(m,[[(x+r*cos(tau*(i+.5)/n),y+ratio*r*sin(tau*(i+.5)/n),z) for i in range(n)] for z,r in profile],m!=I)
def box(m,x,y,z,w,d,h,b=.0):
 b=min(b,min(w,d,h)*.32)
 def course(a,q):
  u,v=w/2-q,d/2-q
  p=[(-u,-v),(u,-v),(u,v),(-u,v)]
  if b:
   k=b-q*.57
   p=[(-u+k,-v),(u-k,-v),(u,-v+k),(u,v-k),(u-k,v),(-u+k,v),(-u,v-k),(-u,-v+k)]
  return [(x+i,y+j,z+a) for i,j in p]
 loft(m,[course(a,q) for a,q in ([(-h/2,b),(-h/2+b,0),(h/2-b,0),(h/2,b)] if b else [(-h/2,0),(h/2,0)])])
def beam(m,points,r,n=6,axis=(0,1,0),ratio=1,fillets=()):
 points=list(map(V,points)); rows=[]
 if 5<=len(points)<=13 and m in (W,G):
  samples=5 if n==12 else 4 if n==10 else (1 if n==5 and len(points)==6 else 2 if len(points)>6 else 3)
  radii=[r]*len(points) if isinstance(r,(int,float)) else r
  # 3차 Hermite 곡선에서 위치와 반지름을 함께 보간한다.
  def spline(v,i,t):
   a,b=v[i],v[i+1]
   u=(b-v[max(i-1,0)])*.5
   w=(v[min(i+2,len(v)-1)]-a)*.5
   return a+(b-a)*t*t*(3-2*t)+t*(1-t)*(u*(1-t)-w*t)
  def interpolate(seq):
   return [spline(seq,i,j/samples) for i in range(len(seq)-1) for j in range(samples)]+[seq[-1]]
  points=interpolate(points)
  r=interpolate(radii)
 if m==W and n>=6:n=20 if n==10 else 9 if n==6 else 12
 elif m==G and n==6 and len(points)>4:n=5
 for i,p in enumerate(points):
  t=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
  u=t.cross(V(axis)).normalized()
  v=t.cross(u)
  a=r if isinstance(r,(int,float)) else r[i]
  rows.append([p+a*(u*cos(tau*(j+.5)/n)+ratio*v*sin(tau*(j+.5)/n)) for j in range(n)])
 loft(m,rows,True)
 # 금선을 부벽 단면의 두 인접 꼭짓점 사이에 고정한다.
 for idx in fillets:
  path=[(row[idx-1]+row[idx])*.5 for row in rows]
  beam(G,path,[max(.021,.064*q) for q in r],6)
def gem(x,y,z,r,h):
 turn(I,x,y,[(z-h,.02*r),(z-.24*h,r*.91),(z+h*.25,r),(z+h,.024*r)],6,.72)
def annulus(x,y,z,r,w,m,n=32):
 # 장미창 금테의 양각 단면
 rings=[(x+sin(a)*r,y,z+cos(a)*r) for a in [i*tau/n for i in range(n)]]
 loft(m,[[(u+sin(tau*i/n)*w*cos(tau*j/6),y+w*sin(tau*j/6),v+cos(tau*i/n)*w*cos(tau*j/6)) for j in range(6)] for i,(u,_,v) in enumerate(rings+[rings[0]])],True,True)
def star(x,y,z,r):
 d=1 if 0<y<9 else -1
 # 내성 문루 뒤쪽 문장은 기존 지붕 끝선 안에 둔다.
 if d==1:y-=.221*r
 annulus(x,y,z,.58*r,.026*r,G)
 annulus(x,y,z,.52*r,.018*r,W)
 for j in range(8):
  t=j*pi/4
  for m,k,dy in [(G,1,0),(L,.78,.105*r)]:
   a=r*k*(1 if j%2==0 else .71)
   pts=[(.04,0),(.31,.135),(1,0),(.31,-.135)]
   loft(m,[[(x+a*(u*sin(t)+v*b*cos(t)),y+d*(dy+q*r),z+a*(u*cos(t)-v*b*sin(t))) for u,v in pts] for q,b in [(-.06,.94),(.054,1),(.093,.44)]])
  t+=pi/8
  a,b=sin(t),cos(t)
  loft(G,[[(x+r*(a*u+b*v),y+d*r*q,z+r*(b*u-a*v)) for u,v in [(.18,0),(.44,.046),(.66,0),(.44,-.046)]] for q in [.01,.049]])
  gem(x+a*r*.58,y+d*r*.054,z+b*r*.58,r*.035,r*.05)
 annulus(x,y+d*.193*r,z,.164*r,.038*r,G,24)
 loft(I,[[(x+r*k*sin(tau*i/10),y+d*r*q,z+r*k*cos(tau*i/10)) for i in range(10)] for k,q in [(.14,.148),(.157,.209),(.103,.262),(.019,.301)]])
def arch(x,y,z,w,h,r,m=W):
 for sign in [-1,1]:
  p=[(x+sign*w*(1-q*q),y,z+h*(1.35*q-.35*q*q)) for q in [i/12 for i in range(13)]]
  beam(m,p,r,8,ratio=1.4)
  beam(G,[(a,b-r*1.25,c) for a,b,c in p],r*.16)
def finish(name):
 mesh=bpy.data.meshes.new(name)
 # 이전 모델의 피벗과 최대 외곽을 유지한다.
 bounds={
 'PalaceCrown':((-21.71679,-18.54861,-11),(21.71679,15.4108,53.24544)),
 'PalaceHall':((-9.8428,-12.17281,0),(9.8428,12.45737,25.48)),
 'WatchCap':((-5.50243,-5.50243,-5.8),(5.50243,5.50243,21.31)),
 'BastionFoot':((-4.59523,-4.59523,-18),(4.59523,4.59523,-5.7)),
 'BastionCap':((-4.59523,-4.59523,-5.8),(4.59523,4.59523,17.75)),
 'WallTrim':((-4.03274,-1.1,6.13),(4.03274,1.1,8.69177)),
 'GateCrest':((-6.10977,-5.22814,-2.505),(6.10977,4.6932,18.45)),
 'CourtCrest':((-6.4597,-3.98814,-2.5),(6.4597,3.4532,18.29))}[name]
 scale=[(lo,hi,min(a),max(a)) for lo,hi,a in zip(*bounds,zip(*verts))]
 def fit(q,i):
  lo,hi,a,b=scale[i]
  if name=='PalaceCrown' and i==2 and q>=-.37:
   lo,a=-.37386,-.37
  return lo+(q-a)*(hi-lo)/(b-a)
 mesh.from_pydata([tuple(fit(q,i) for i,q in enumerate(p)) for p in verts],[],polys)
 order=list(dict.fromkeys(slots))
 if 'Glow' in order:order.remove('Glow');order.append('Glow')
 for m in order: mesh.materials.append(materials[m])
 for f,mat in zip(mesh.polygons,slots): f.material_index=order.index(mat)
 bm=bmesh.new(); bm.from_mesh(mesh)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 assert not any(not e.is_manifold for e in bm.edges)
 assert min(f.calc_area() for f in bm.faces)>1e-9
 bm.normal_update()
 for face in bm.faces:face.smooth=order[face.material_index]!=I
 for edge in bm.edges:edge.smooth=edge.calc_face_angle()<radians(53 if order[edge.link_faces[0].material_index]==W else 76)
 bm.to_mesh(mesh);bm.free()
 mesh.update()
 uv=mesh.uv_layers.new(name='Surface')
 for f in mesh.polygons:
  n=f.normal
  u=V((0,0,1)).cross(n).normalized() if abs(n.z)<.85 else V((1,0,0)).cross(n).normalized()
  v=n.cross(u)
  size={I:4,W:3,G:1,S:2,L:1,T:2,'Glow':1}[order[f.material_index]]
  for i in f.loop_indices:
   p=mesh.vertices[mesh.loops[i].vertex_index].co
   a,b=strip[f.index][mesh.loops[i].vertex_index] if f.index in strip else (p.dot(u),p.dot(v))
   uv.data[i].uv=(a/size,b/size)
 obj=bpy.data.objects.new(name,mesh); s.collection.objects.link(obj)
 obj.select_set(True);bpy.context.view_layer.objects.active=obj
 bpy.context.view_layer.update()
 # 모따기 면은 넓은 인접 면의 영향을 반영하고 재질 경계의 각은 유지한다.
 mod=obj.modifiers.new('WeightedNormal','WEIGHTED_NORMAL')
 mod.keep_sharp=True;mod.mode='FACE_AREA_WITH_ANGLE';mod.weight=25
 assert bpy.ops.object.modifier_apply(modifier=mod.name)=={'FINISHED'}
 path=out/(name+'.fbx')
 assert bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,path_mode='STRIP')=={'FINISHED'}
 obj.select_set(False)
 stats[name]=[len(mesh.loop_triangles),[round(i,2) for i in obj.dimensions],order,path.stat().st_size]
 verts.clear();polys.clear();slots.clear();strip.clear()
 return obj
# 본성의 빙하와 부벽
def glacier(x,y,z,r,h,lean,seed):
 rng=random.Random(seed)
 rows=[]
 for a,b in [(0,.6),(.25,.94),(.49,1),(.72,.68),(.91,.28),(1,.018)]:
  row=[]
  for i in range(9):
   t=tau*i/9+a*.65
   k=b*r*rng.uniform(.87,1.13)
   row.append((x+lean*a*a+k*cos(t),y+k*sin(t)*.69,z+h*(a+rng.uniform(-.065,.065)*b)))
  rows.append(row)
 loft(I,rows)
glacier(0,-14.55,14.2,5.7,39,2.25,13)
glacier(0,-3,26.45,6.1,21,-2.3,9)
for side in [-1,1]:
 x=side*7
 glacier(side*3.5,-14.8,17,2.5,21,side*2,side+5)
 for y,scale in [(-15.8,1),(-7,.87)]:
  profile=[(0,8.35,2.65),(5,7.6,2.4),(11,5.95,1.95),(15,5.6,1.89),(19,6.05,2.2),(24,7.5,2.58),(28,8.6,2.64),(31,8.77,2.52),(35,8.08,2.05),(39,6.78,1.37),(42,5.32,.75),(44,4.2,.075)]
  if y==-7: profile=profile[5:]
  p=[(side*a,y,z*scale) for z,a,b in profile]
  beam(W,p,[b for z,a,b in profile],10,ratio=1.02,fillets=(3,7))
  for z,a,b in [profile[7 if y==-15.8 else 2]]:
   turn(G,side*a,y,[(z*scale-.3,b*1.07),(z*scale+.17,b*1.07)],10)
 turn(S,side*8.45,-15.45,[(-.25,3.21),(3.6,3.14),(4.2,2.86)])
 turn(G,side*8.45,-15.45,[(3.85,3.22),(4.11,3.22)])
 turn(W,side*8.45,-15.45,[(4.08,3.16),(4.38,3.13)])
 for y in [-14.9,-7,0,7,13.6]:
  # 기존 팔각 기둥의 최대 반경을 지키며 아래로 석축을 잇는다.
  k=cos(pi/8)/cos(pi/24)
  base=[(-11,1.75),(-10.48,1.75),(-10.26,1.65)]
  for h in [-8.75,-6.15,-3.55,-.95]:
   base.extend([(h-.17,1.65),(h-.09,1.74),(h+.09,1.74),(h+.17,1.65)])
  base.extend([(-.37,1.75),(1.4,1.71),(2.2,1.33),(7.32,1.19),(7.73,1.41)])
  turn(S,side*20.1,y,[(a,b*k) for a,b in base],24,1.12)
  turn(G,side*20.1,y,[(-1.015,1.631),(-.889,1.631)],24,1.12)
  turn(G,side*20.1,y,[(7.63,1.46),(7.85,1.46)],24,1.12)
  turn(W,side*20.1,y,[(7.84,1.43),(8.12,1.29)],24,1.12)
  points=[(side*a,y,b) for a,b in [(20.1,7.35),(19.9,13),(18,16),(15,18),(11.5,20),(9.6,22),(8,25),(7.1,29)]]
  beam(W,points,[.98,.83,.67,.58,.58,.7,.88,1],8,fillets=(3,))
 for y in [-10.45,-3.5,3.5,10.3]:
  x=side*19.19
  box(S,x,y,5.8,.45,6.94,11.96)
  for j in [-1,0,1]:
   a=y+j*1.57
   box(I,x+side*.3,a,6.5,.19,1.49,8.35)
   box(G,x+side*.45,a,6.5,.065,.059,8.31)
   box(W,x+side*.45,a+.75,6.5,.19,.18,8.58)
  for z in [2.42,10.61,11.83]:
   box(W,x,y,z,1.58,6.94,.27,.075)
 for j in range(3):
  a=side*(10.3+3*j); top=15.9-j*1.5
  box(S,a,-14.42,top/2,3.05,.58,top)
  box(L,a,-14.76,top*.56,1.8,.16,top*.49,.06)
  for k in [-1,0,1]:
   box(G,a+k*.76,-14.87,top*.557,.11,.14,top*.53)
  for k in [.42,.56,.7]:
   box(G,a,-14.87,top*k,1.85,.13,.09)
  arch(a,-14.95,top*.72,1.06,top*.13,.2)
  box(W,a+side*1.44,-14.97,top/2,.51,.72,top+.42,.11)
  gem(a+side*1.44,-14.95,top+.85,.33,1.4)
  box(G,a,-14.76,top-.12,3.12,.78,.22)
 for a in [4.31,4.84]:
  turn(W,side*a,-14.97,[(0,.42),(1,.34),(6.6,.28)],8)
  turn(G,side*a,-14.97,[(5.88,.4),(6.23,.41)])
arch(0,-15,5.9,4.52,7.45,.54)
arch(0,-15.42,7,5.1,8.9,.38)
box(G,0,-16.27,14.73,.5,2.49,.51)
star(0,-17.52,14.83,3.28)
crown=finish('PalaceCrown')
# 중앙 홀의 장미 상감, 측면 벤치와 등, 천장 볼트
for i in range(-5,5):
 for j in range(-12,12):
  box(T if (i+j)%2 else S,i+.5,j+.5,.009,.985,.985,.018)
for x in [-4.06,-3.92,3.92,4.06]: box(G,x,0,.021,.049,23.94,.009)
for r,z,m in [(3.99,.026,G),(3.92,.03,W),(3.73,.034,S),(3.65,.038,T)]:
 turn(m,0,-3,[(z-.008,r),(z,r)],64)
for j in range(16):
 t=pi*j/8
 for m,k,z in [(G,1,.044),(I if j%2 else W,.905,.049)]:
  a=k*(3.79 if j%2==0 else 2.93)
  loft(m,[[(a*(u*sin(t)+v*cos(t)),-3+a*(u*cos(t)-v*sin(t)),q) for u,v in [(.04,0),(.46,.086),(1,0),(.46,-.086)]] for q in [z-.007,z]])
for side in [-1,1]:
 x=side*4.53
 for y in [-3.6,5.55]:
  box(I,x,y,.48,.72,3.08,.19,.068)
  for i in [-1,0,1]:
   a=y+i*1.01
   box(I,x+side*.28,a,.76,.19,.99,.54,.057)
   box(G,x+side*.28,a,.986,.196,.96,.033)
   box(I,x,a,.26,.55,.19,.47,.05)
   box(G,x,a,.066,.62,.23,.073,.014)
  box(G,x-side*.35,y,.43,.046,3,.045)
  for k in [-1,1]:
   a=y+1.4*k
   beam(G,[(x+side*b,a,h) for b,h in [(-.29,.54),(-.27,.66),(-.2,.72),(-.06,.74),(.15,.76),(.24,.86)]],.043)
   turn(G,x-side*.29,a,[(.5,.078),(.58,.078),(.62,.046)])
  for i in [-1,0,1]:
   a=y+1.01*i
   loft(G,[[(x+side*q,a+u,.79+v) for u,v in [(0,.15),(.18,0),(0,-.15),(-.18,0)]] for q in [.16,.19]])
   gem(x+side*.155,a,.79,.062,.116)
 for y in [-8,1,10]:
  x=4.6*side
  # 단차를 둔 받침, 수정에 맞물리는 꽃받침과 천장 방향으로 여미는 금선
  turn(S,x,y,[(0,.44),(.086,.44),(.29,.375),(.36,.368),(.443,.256)],24)
  turn(G,x,y,[(.332,.389),(.377,.403),(.405,.382),(.468,.27),(.558,.159),(.66,.121),(1.16,.104),(1.26,.134),(1.33,.112),(1.478,.246),(1.54,.272)],24)
  for sign in [-1,1]:
   p=[(x+sign*a,y,b) for a,b in [(0,1.19),(.245,1.403),(.409,1.68),(.428,1.89),(.365,2.146),(.213,2.406),(.0,2.644)]]
   beam(G,p,[.083,.071,.057,.052,.044,.038,.024],12)
   beam(G,[(x+sign*a,y,b) for a,b in [(.05,1.32),(.26,1.458),(.287,1.608),(.321,1.716),(.421,1.81)]],[.026,.033,.027,.02,.021])
  turn(G,x,y,[(.062,.44),(.096,.451),(.116,.438)],24)
  turn(G,x,y,[(.64,.125),(.69,.155),(.72,.128),(.764,.121)],16)
  turn(G,x,y,[(1.14,.113),(1.17,.149),(1.202,.135)],16)
  turn('Glow',x,y,[(1.49,.081),(1.563,.162),(1.641,.224),(1.742,.272),(1.827,.288),(1.912,.281),(2.005,.254),(2.106,.206),(2.209,.144),(2.314,.073),(2.432,.009)],24)
  turn(L,x,y,[(1.51,.255),(1.577,.258),(1.614,.213)],24)
  for i in range(6):
   t=tau*i/6
   loft(G,[[(x+r*cos(t+q),y+r*sin(t+q),z) for r,q in [(a-.032,-w),(a,-w),(a,w),(a-.032,w)]] for z,a,w in [(1.486,.23,.42),(1.612,.28,.32),(1.793,.256,.025)]])
  turn(G,x,y,[(2.591,.048),(2.652,.061),(2.698,.029)],12)
  gem(x,y,2.717,.057,.111)
 for y in [-11.6,-6,0,6,11.6]:
  x=9.27*side
  turn(W,x,y,[(0,.47),(1,.35),(11.35,.36),(12,.62)])
  turn(G,x,y,[(11.24,.48),(11.35,.58),(11.53,.58)])
  for d in ([1] if y<-11 else [-1] if y>11 else [-1,1]):
   p=[(side*a,y+(round(y/6)*6+d*3-y)*i/8,b) for i,(a,b) in enumerate([(9.27,11.5),(9.01,13.25),(8.5,14.94),(7.76,16.26),(6.74,17.52),(5.38,18.83),(3.68,20.41),(1.84,21.99),(-.03,23.38)])]
   beam(W,p,[.49,.4,.37,.35,.34,.33,.32,.31,.29],8)
   beam(G,[(a,b,c-.3) for a,b,c in p],.063)
 for i in range(4):
  y=-12+6*i
  loft(I,[[(side*a,b,c) for b,c in [(y,h),(y+3,h-1.1),(y+6,h),(y+6,h+.2),(y+3,h-.9),(y,h+.2)]] for a,h in [(0,25.28),(3,22.6),(6,19.85),(9.65,16.55)]])
 for j in range(16):
  y=-5.99+j*.875
  z=.31+j*.375
  turn(G,5.13*side,y,[(z-.17,.082),(z+.91,.063)],6)
  if j<15: loft(I,[[(x,y+a,z+b) for a,b in [(0,.29),(.875,.665),(.875,1.245),(0,.87)]] for x in [5.08*side,5.18*side]])
 beam(G,[(5.13*side,-6,1.22),(5.13*side,8,7.22)],.089,8,(1,0,0))
beam(W,[(0,-12,23.41),(0,12,23.41)],.32,8,(1,0,0))
for y in [-9,-3,3,9]:
 turn(G,0,y,[(22.99,.27),(23.28,.61),(23.58,.43)])
 gem(0,y,22.67,.33,.64)
for side in [-1,1]:
 x=side*6.27
 turn(W,x,11.94,[(6,.51),(6.72,.43),(9.6,.4)])
 turn(G,x,11.94,[(9.24,.54),(9.54,.54)])
for j in range(-4,5):
 x=j*1.34; h=11.56-4.78*(abs(j)/4)**1.76
 box(I,x,12.18,6+h/2,1.325,.19,h)
 box(G,x,12.014,6+h/2,.072,.13,h)
 if j:
  arch(x,11.79,9.97,.609,1.36,.085)
  for sign in [-1,1]:
   turn(W,x+sign*.61,11.79,[(6,.126),(6.4,.087),(9.98,.087)],8)
   turn(G,x+sign*.61,11.79,[(9.78,.127),(9.92,.128)],8)
  gem(x,11.79,10.39,.166,.401)
 if j%2==0:
  box(L,x,12.045,8.89,.57,.076,4.11)
for z,w in [(10.7,12.7),(13.13,11.8),(15.36,8.78)]:
 box(G,0,12,z,w,.18,.088)
annulus(0,11.69,13.88,3.46,.128,W,64)
annulus(0,11.59,13.88,3.67,.059,G,64)
for j in range(12):
 t=tau*j/12
 x,z=sin(t),cos(t)
 for b in [-1,1]:
  beam(G,[(x*u+b*z*v,11.57,13.88+z*u-b*x*v) for u,v in [(1.86,0),(2.42,.44),(2.82,.44),(3.23,.26),(3.51,0)]],.054,5)
 gem(x*3.53,11.45,13.88+z*3.53,.155,.235)
for k in [-1,1]:
 beam(W,[(k*a,11.65,b) for a,b in [(5.51,9.53),(5.14,11.2),(4.46,12.52),(3.51,13.11)]],.115,8)
box(G,0,11.71,13.88,.5,1.22,.51)
arch(0,11.94,9.6,6.27,9.05,.4)
arch(0,11.74,9.6,5.87,8.55,.14,G)
star(0,11.22,13.88,3.33)
hall=finish('PalaceHall')
# 팔각 망루와 유리 난간
for name,r,z in [('BastionCap',3.23,11.6),('WatchCap',4.19,15.16)]:
 for m,prof in [(S,[(-2,.97),(-1,.99),(-.76,1.11),(-.55,1.12)]),(G,[(-.58,1.135),(-.36,1.13)]),(I,[(-.4,1.055),(1.67,1.055)]),(G,[(1.53,1.155),(1.83,1.155)]),(S,[(1.82,1.18),(2.12,1.18),(3.86,.21)]),(W,[(2.14,1.22),(2.35,1.21),(4.03,.22)]),(G,[(3.97,.23),(4.19,.17)])]:
  if prof[0][0]>=1.82:
   if m==W:prof=[(2.14,1.22),(2.22,1.22),(2.35,1.185),(2.65,.944),(3.12,.658),(3.64,.393),(4.03,.22)]
   if m==S:prof=[(1.82,1.18),(2.12,1.18),(2.39,.935),(2.98,.6),(3.86,.21)]
   turn(m,0,0,[(z+q,r*k) for q,k in prof],40)
  else:turn(m,0,0,[(z+q,r*k) for q,k in prof],8)
 turn(G,0,0,[(z-2.13,r*.991),(z-1.9,r*.99)],24)
 if name=='BastionCap':
  turn(S,0,0,[(-5.8,3.18),(-5.3,3.18),(-5.11,3.144),(-.27,3.144)],24)
  for h in [-4.86,-3.12,-1.38,-.38]:
   turn(S,0,0,[(h-.14,3.12),(h-.09,3.213),(h+.07,3.213),(h+.14,3.12)],16)
 if name=='WatchCap':
  turn(S,0,0,[(-5.8,2.95),(-5.34,2.95),(-5.11,2.88),(-.28,2.88)],24)
  for h in [-4.86,-3.12,-1.38,-.38]:
   turn(S,0,0,[(h-.14,2.87),(h-.09,2.965),(h+.07,2.965),(h+.14,2.87)],24)
  turn(G,0,0,[(-.43,2.97),(-.35,2.97)],24)
 turn(S,0,0,[(-.31,2.88),(8.60,2.89),(8.91,3.33),(9.47,3.85),(13.33,3.97)] if name=='WatchCap' else [(-.31,r*.973),(z-8.15,r*.958),(z-7.96,r*.914),(z-1.88,r*.947)],24)
 turn(G,0,0,[(z+2.03,r*1.185),(z+2.13,r*1.189)],32)
 for i in range(8):
  t=tau*i/8
  beam(G,[(r*b*cos(t),r*b*sin(t),z+a) for a,b in [(2.17,1.21),(2.36,1.17),(2.67,.938),(3.14,.655),(3.66,.391),(4.03,.22)]],.042,5,(sin(t),-cos(t),0))
 gem(0,0,z+4.72,.59,1.43)
 for j in range(8):
  t=pi*(j+.5)/4; x=r*cos(t);y=r*sin(t)
  turn(W,x*1.055,y*1.055,[(z-.54,.32),(z+1.58,.27),(z+1.81,.47)],5)
  turn(G,x*1.055,y*1.055,[(z+1.41,.34),(z+1.63,.45)],5)
  t=pi*j/4;u=cos(t);v=sin(t)
  for k in [-1,1]: beam(G,[(u*r*.982+k*.32*v,v*r*.982-k*.32*u,z+q) for q in [-.4,1.55]],.061,4,(1,0,0) if abs(u)<.1 else (0,1,0))
  if j%2:
   # 창형 금속 장식과 얼음 상감
   loft(I,[[(u*a-v*b,v*a+u*b,z+h) for b,h in [(0,-2.21),(.45,-3.07),(.45,-6.45),(0,-6.92),(-.45,-6.45),(-.45,-3.07)]] for a in [.898*r,.965*r]])
   for k in [-1,1]:
    beam(G,[(u*.965*r-v*k*b,v*.965*r+u*k*b,z+h) for b,h in [(0,-2.21),(.45,-3.07),(.45,-6.45),(0,-6.92)]],.086,6,(u,v,0))
   continue
  a=.945*r
  box(S,u*a,v*a,z-4.61,2.22,2.22,7.56,.12)
  if name in ('BastionCap','WatchCap'):
   # 8각 몸체의 외곽 안에서 기초와 지지대 머리를 마감한다.
   turn(S,u*a,v*a,[(-5.8,1.67),(-5.4,1.67),(-5.23,1.59),(-.46,1.59),(-.32,1.67)],8)
   for h in [-5.2,-3.91,-2.62,-1.33,-.51]:
    turn(S,u*a,v*a,[(h-.14,1.58),(h-.08,1.67),(h+.082,1.67),(h+.14,1.58)],8)
   turn(G,u*a,v*a,[(-.54,1.54),(-.45,1.54)],16)
  if name=='WatchCap':
   for k in [-1,1]:
    x,y=u*(a+.94)+k*v*.98,v*(a+.94)-k*u*.98
    turn(W,x,y,[(z-.92,.27),(z-.75,.32),(z-.61,.419),(z-.48,.423)],16)
    turn(G,x,y,[(z-.73,.355),(z-.66,.41),(z-.55,.43)],16)
    turn(G,x,y,[(z-.96,.293),(z-.89,.29)],16)
   box(S,u*(a+.82),v*(a+.82),z-.42,.9 if abs(u)>.5 else 2.85,2.85 if abs(u)>.5 else .9,.29,.067)
  turn(S,u*a,v*a,[(-.34,1.67),(z-8.27,1.64),(z-7.72,1.41)])
  turn(G,u*a,v*a,[(z-7.82,1.43),(z-7.63,1.43)],8)
  turn(I,u*(a+1.01),v*(a+1.01),[(z-7.65,.52),(z-4.04,.24),(z-.69,.53)],6)
  for k in [-1,1]:
   beam(W,[(u*(a+d)+k*v*b,v*(a+d)-k*u*b,z+h) for b,d,h in [(1,1,-7.68),(.87,1.09,-6.5),(.49,1.12,-5.32),(.34,1.13,-4.12),(.43,1.13,-3),(.81,1.08,-1.72),(.98,.94,-.5)]],[.32,.28,.23,.22,.21,.25,.27],6,(u,v,0))
 finish(name)
# 고지대 외성 전용 연장 기초. 상부 기단과 10cm 겹친다.
turn(S,0,0,[(-18,3.21),(-17,3.21),(-16.79,3.14),(-5.7,3.14)],24)
for h in [-15.92,-12.68,-9.44,-6.2]:
 turn(S,0,0,[(h-.17,3.125),(h-.09,3.224),(h+.09,3.224),(h+.17,3.125)],24)
for x,y in [(3.05235,0),(-3.05235,0),(0,3.05235),(0,-3.05235)]:
 profile=[(-18,1.67),(-17.36,1.67),(-17.19,1.59)]
 for i in range(7):
  h=-16.1+i*1.62
  profile.extend([(h-.145,1.59),(h-.09,1.67),(h+.09,1.67),(h+.145,1.59)])
 turn(S,x,y,profile+[(-5.7,1.59)],8)
finish('BastionFoot')
for k in [-1,1]:
 for m,z,h,d in [(G,6.39,.19,.36),(I,7.15,1.45,.22)]:
  box(m,0,k*.92,z,7.98,d,h)
 points=[(i,k*.92,7.92+.59*(i/4)**2) for i in range(-4,5)]
 loft(I,[[(x,y+b,c) for b,c in [(-.11,7.81),(.11,7.81),(.11,z),(-.11,z)]] for x,y,z in points])
 beam(G,points,.131,5)
 beam(W,[(a,b,c+.105) for a,b,c in points],.098,5)
 for i in [-3.83,-2,0,2,3.83]:
  turn(G,i,k*.92,[(6.13,.14),(8+.59*(i/4)**2,.11)],4)
finish('WallTrim')
for name,y,w,h in [('GateCrest',3.79,5.03,10.86),('CourtCrest',2.55,5.38,10.7)]:
 # 문루 상층의 좌우 창과 빙정 박공
 box(S,0,0,h-1.05,9.53,2*y-.38,3.7,.17)
 span=[(j*.4,h+1.12+2.47*(1-(j/13)**2)) for j in range(-13,14)]
 loft(I,[[(x,v,q) for v,q in [(-y-.24,z),(y+.24,z),(y+.24,z+.32),(-y-.24,z+.32)]] for x,z in span])
 for d in [-1,1]:
  beam(G,[(x,d*(y+.28),z+.08) for x,z in span],.135)
  beam(W,[(x,d*(y+.28),z+.25) for x,z in span],.096)
  loft(I,[[(x,v,q) for v,q in [(d*(y-.34),h+.94),(d*y,h+.94),(d*y,z+.04),(d*(y-.34),z+.04)]] for x,z in span])
  for j in [-8,-5,-3,0,3,5,8]:
   x,z=span[13+j]
   beam(G,[(x,d*y,h+.84),(x,d*y,z)],.079)
  for k in [-1,1]:
   box(S,k*w,d*(y-.59),h-2.7,1.24,1.74,7.82,.16)
   box(G,k*w,d*(y-.59),h+.97,1.51,1.92,.22,.068)
 box(W,0,0,h+.88,9.92,2*y-.22,.32,.09)
 for d in [-1,1]:
  box(I,0,d*(y-.17),h-.61,8.94,.24,3.04)
  for j in range(-5,6):
   box(G,j*.84,d*y,h-.59,.067,.15,3.13)
   if j%2==0:
    box(L,j*.84,d*(y-.062),h-1.12,.42,.084,1.82)
  for z in [h-2.14,h+.83]:
   box(G,0,d*y,z,9.35,.33,.13)
  for k in [-1,1]:
   x=k*w
   turn(W,x,d*y,[(-2.5,.81),(-.04,.76),(.18,.69),(1.2,.61),(h-4.5,.5),(h-3.52,.61)])
   turn(G,x,d*y,[(h-4.27,.65),(h-3.94,.68)])
   for z in [1.39,1.65]:turn(G,x,d*y,[(z,.65),(z+.14,.64)])
   turn(S,x,d*y,[(h-3.68,.52),(h-.32,.49)])
   turn(G,x,d*y,[(h-1.55,.64),(h-1.35,.65)])
   gem(x,d*y,h-.38,.65,1.95)
  arch(0,d*y,h-4,w,5.62,.56)
  if name=='GateCrest':
   arch(0,d*(y-.67),3.22,2.37,2.72,.32)
   for k in [-1,1]:
    turn(W,k*2.37,d*(y-.67),[(-2.5,.44),(.0,.44),(.73,.39),(3.22,.32)])
    turn(G,k*2.37,d*(y-.67),[(2.97,.39),(3.25,.39)])
    box(S,k*2.61,d*(y-1.02),1.505,.59,.89,8.02,.11)
  arch(0,d*y,h-3.2,w+.72,6.58,.39)
  box(G,0,d*(y+.38),h+.48,.4,.87,.45)
  star(0,d*(y+.72),h+.48,2.29)
  gem(0,d*y,h+3.86,.96,3.73)
  for side in [-1,1]:
   beam(G,[(0,d*y,h+1.61),(side*.99,d*y,h+4.42),(0,d*y,h+7.51)],.116)
 finish(name)
window.scene=old
