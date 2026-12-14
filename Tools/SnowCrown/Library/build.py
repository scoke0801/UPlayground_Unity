"""설산 도서관과 내성 문루. 원본 FBX는 별도 Blender 장면에서 읽고 파생 모델만 저장한다."""
from pathlib import Path
import bpy,bmesh
from math import *
from mathutils import Vector as V
root=Path(__file__).resolve().parent
assets=root.parents[2]/'Assets'
palace=root.parent/'Palace'
v=[];faces=[];slots=[]
arc_uv={}
def loft(m,rows):
 rows=list(rows)
 start=len(v);n=len(rows[0])
 for row in rows:v.extend(row)
 end=len(v)-n
 faces.extend((list(range(start,start+n))[::-1],list(range(end,end+n))))
 slots.extend([m,m])
 for a in range(start,end,n):
  for j in range(n):
   b=a+j;c=a+(j+1)%n
   faces.append([b,c,c+n,b+n]);slots.append(m)

def box(m,x,y,z,w,d,h):
 loft(m,[[(x+a*w/2,y+b*d/2,z+k*h/2) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]] for k in [-1,1]])

def turn(m,x,y,pr,n=12):
 loft(m,[[(x+r*cos(i*tau/n),y+r*sin(i*tau/n),z) for i in range(n)] for z,r in pr])

def make(name,source,keep=False):
 mesh=bpy.data.meshes.new(name)
 mesh.from_pydata(v,[],faces)
 for m in source.data.materials:mesh.materials.append(m)
 for f,k in zip(mesh.polygons,slots):f.material_index=k
 bm=bmesh.new();bm.from_mesh(mesh)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 bm.normal_update()
 for f in bm.faces:f.smooth=True
 for e in bm.edges:e.smooth=e.calc_face_angle()<radians(54)
 assert all(e.is_manifold for e in bm.edges)
 assert min(f.calc_area() for f in bm.faces)>1e-10
 bm.to_mesh(mesh);bm.free();mesh.update()
 uv=mesh.uv_layers.new(name='Surface')
 for f in mesh.polygons:
  n=f.normal
  a=max(range(3),key=lambda i:abs(n[i]))
  b,c=[(1,2),(2,0),(0,1)][a]
  for i in f.loop_indices:
   idx=mesh.loops[i].vertex_index
   p=mesh.vertices[idx].co
   u,t=p[b]*copysign(1,n[a]),p[c]
   if name=='LibraryBooks':
    # 종이 위아래와 앞단에서 V는 항상 쪽이 쌓이는 방향이다.
    if f.material_index==0:
     if a==0:u,t=-p.z*copysign(1,n.x),p.y
     elif a==2:u,t=p.x*copysign(1,n.z),p.y
     u,t=u/.15,t/.15
    else:
     # 책등 둘레를 따라 가죽과 금박을 펼친다. 양 끝의 안쪽 면은 평면 투영한다.
     if idx in arc_uv and n.x>.01 and a!=2:u,t=arc_uv[idx],p.z
     u,t=u/.35,t/.35
    u,t=u+45,t+20
   uv.data[i].uv=(u,t)
 if keep:
  # 보존하는 구매 원본 부분은 UV, 면 정점과 슬롯을 그대로 이어 붙인다.
  original=source.data.copy();original.transform(source.matrix_world)
  base=bmesh.new();base.from_mesh(original)
  bmesh.ops.delete(base,geom=[f for f in base.faces if f.material_index==2],context='FACES')
  base.to_mesh(original);base.free()
  original.uv_layers.active.name='Surface'
  bm=bmesh.new();bm.from_mesh(original);bm.from_mesh(mesh);bm.to_mesh(mesh);bm.free()
  bpy.data.meshes.remove(original);mesh.update()
 obj=bpy.data.objects.new(name,mesh)
 bpy.context.scene.collection.objects.link(obj)
 v.clear();faces.clear();slots.clear();arc_uv.clear()
 return obj

def gate(src):
 # 7개 세로봉을 기존 아치 안쪽으로 걸고 가로대와 겹치는 곳마다 쐐기와 장식띠를 끼운다.
 for i,h in enumerate([3.764,4.155,4.343,4.4,4.343,4.155,3.764]):
  x=(i-3)*.42;y=-.55
  turn(2,x,y,[(1.82,.013),(1.974,.079),(2.021,.073),(2.061,.049),(h+.34,.049)],12)
  turn(2,x,y,[(2.035,.052),(2.067,.085),(2.132,.085),(2.163,.058)],12)
  turn(2,x,y,[(h-.132,.054),(h-.072,.085),(h+.198,.083)],12)
  for z in [2.45,3.25,4.0]:
   if z>h:continue
   box(2,x,y,z,.132,.137,.132)
   for k in [-1,1]:
    loft(2,[[(x+u*r,y+k*q,z+w*r) for u,w in [(0,1),(1,0),(0,-1),(-1,0)]] for r,q in [(.077,.064),(.064,.081),(.018,.112)]])
 # 아치 내면에 물리는 원호 프레임과 좌우 석재에 묻히는 고정쇠
 def archpoint(a,r,y):
  return (r*cos(a),y,2.8+r*sin(a))
 loft(2,[[archpoint(pi*j/48,r,y) for r,y in [(1.471,-.659),(1.512,-.701),(1.735,-.701),(1.735,-.399),(1.512,-.399),(1.471,-.441)]] for j in range(49)])
 for sign in [-1,1]:
  box(2,sign*1.603,-.55,2.552,.262,.302,.571)
  box(2,sign*1.638,-.55,2.435,.382,.382,.22)
  for i in [-1,1]:
   for a in [0,.306,.594,.982,1.279,pi/2]:
    if sign==1 and a==pi/2:continue
    x=sign*1.556*cos(a);z=2.8+1.556*sin(a)
    loft(2,[[(x+r*cos(j*pi/4),-.55+i*q,z+r*sin(j*pi/4)) for j in range(8)] for q,r in [(.113,.05),(.166,.044),(.184,.018)]])
   box(2,sign*1.525,-.55+i*.193,2.435,.098,.071,.101)
 for z,r in [(2.45,1.88),(3.25,1.871),(4,1.401)]:
  loft(2,[[(x,-.55+.054*cos(i*tau/12),z+.058*sin(i*tau/12)) for i in range(12)] for x in [-r,r]])
 for i in range(-3,3):
  x=(i+.5)*.42
  for sign in [-1,1]:
   loft(2,[[(x+sign*a+q,-.55+b,z) for q,b in [(-.018,-.02),(.018,-.02),(.018,.02),(-.018,.02)]] for a,z in [(0,2.45),(.051,2.623),(.182,2.855),(.057,3.08),(0,3.25)]])
 return make('CourtGatehouse',src,True)

def export(obj):
 path=(palace if obj.name=='CourtGatehouse' else root)/(obj.name+'.fbx')
 bpy.ops.object.select_all(action='DESELECT')
 obj.select_set(True);bpy.context.view_layer.objects.active=obj;bpy.context.view_layer.update()
 assert bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,path_mode='STRIP')=={'FINISHED'}
 bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
 rb,=bpy.context.selected_objects
 assert rb.data.uv_layers and rb.data.has_custom_normals
 assert max((rb.matrix_world@q.co-obj.data.vertices[i].co).length for i,q in enumerate(rb.data.vertices))<.002
 rb.hide_render=True
 bm=bmesh.new();bm.from_mesh(rb.data)
 r=[len(rb.data.loop_triangles),[m.name.split('.')[0] for m in rb.data.materials],sum(not e.is_manifold for e in bm.edges),[round(t,3) for t in obj.dimensions]]
 bm.free()
 return r

def run(kind):
 w=bpy.context.window;old=w.scene;scene=bpy.data.scenes.new('AstraLibrary')
 try:
  w.scene=scene
  if kind=='gate':
   path=assets/'08.Models'/'Dungeon'/'Dng_Gatehouse.fbx'
  else:path=next((assets/'WorldBuilder'/'Worlds').glob('6eff*/Authoring/SnowFortressCitadel/SnowboundCrownKeep_Interior.fbx'))
  bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
  sources={o.name.split('.')[0]:o for o in scene.objects}
  for o in scene.objects:o.hide_render=True
  if kind=='gate':objects=[gate(sources['Dng_Gatehouse'])]
  else:objects=library(sources,kind=='books')
  return {o.name:export(o) for o in objects}
 finally:w.scene=old

def sections(o):
 bm=bmesh.new();bm.from_mesh(o.data)
 seen=set()
 for v in bm.verts:
  if v.index in seen:continue
  stack=[v];ps=[]
  while stack:
   q=stack.pop()
   if q.index in seen:continue
   seen.add(q.index);ps.append(o.matrix_world@q.co)
   stack.extend(e.other_vert(q) for e in q.link_edges)
  yield (o.data.materials[v.link_faces[0].material_index].name.split('.')[0],*(round(f(a),4) for a in zip(*ps) for f in [min,max]))
 bm.free()
def library(sources,books_only=False):
 src=sources['Interior_LibraryCasework']
 raw=list(sections(src))
 # 선반 위치는 원본에서 추출한다. 앞쪽은 +X이다.
 for m,a,b,c,d,e,f in raw:
  if m=='Interior_Bronze':continue
  w=b-a;t=d-c
  k=min(.017,w*.19,t*.19,(f-e)*.17)
  loft(0,[[(a+u,q,z) for u,q in [(h,c+h),(w-h,c+h),(w-h,d-h),(h,d-h)]] for z,h in [(e,k),(e+k,0),(f-k,0),(f,k)]])
  mid=(c+d)/2
  if e==0:
   box(1,b,mid,.153,.02,t-.039,.029)
   box(1,b,mid,2.672,.043,t-.043,.035)
   for j in range(-6,7):
    yy=mid+j*.195
    loft(1,[[(b+x,yy+y*r,2.587+z*r) for y,z in [(0,1),(1,0),(0,-1),(-1,0)]] for x,r in [(-.026,.058),(.027,.049),(.04,.017)]])
   for k in [-1,1]:
    y=mid+k*1.34
    turn(0,b-.011,y,[(.18,.074),(.38,.086),(.45,.062),(2.37,.062),(2.47,.086),(2.632,.083)],12)
    for z in [.289,.391,1.398,2.401,2.505]:
     turn(1,b-.011,y,[(z-.026,.085),(z+.016,.091),(z+.031,.072)],12)
    for j in [-1,1]:box(1,b+.042,y+j*.029,1.396,.015,.016,1.974)
  if .051<w<.059 and t>2:
   box(1,b,mid,f-.022,.015,t-.046,.011)
   for i in [-1,1]:box(1,b,mid+i*1.19,f-.049,.013,.098,.031)
 if books_only:v.clear();faces.clear();slots.clear()
 else:cases=make('LibraryCasework',src)
 src=sources['Interior_LibraryBooks']
 raw=list(sections(src))
 indices={m.name.split('.')[0]:i for i,m in enumerate(src.data.materials)}
 count=0
 for i,(m,a,b,c,d,e,f) in enumerate(raw):
  if m!='Interior_Paper':continue
  leather=indices[raw[i+1][0]]
  # 종이와 가죽 표지, 둥근 책등을 분리한다.
  box(0,(a+b)/2+.004,(c+d)/2,(e+f)/2,b-a+.008,d-c,f-e)
  for y in [c-.006,d+.006]:box(leather,(a+b)/2-.001,y,(e+f)/2,b-a+.012,.015,f-e+.016)
  u=(c+d)/2;r=(d-c)/2+.013
  def band(k,x,lo,hi):
   # 띠의 끝이 둥근 책등에 묻히지 않도록 반경도 함께 늘린다.
   path=[(b+.004+(.032+x)*cos(q),u+(r+x-.003)*sin(q)) for q in [pi*(j/10-.5) for j in range(11)]]
   length=0
   for j,p in enumerate(path):
    if j:length+=dist(p,path[j-1])
    for off in (0,len(path)):arc_uv[len(v)+off+j]=u+length
   loft(k,[[(xx,yy,z) for xx,yy in path] for z in [lo,hi]])
  band(leather,.004,e-.009,f+.009)
  # 금박과 책등 양각을 아홉 가지로 조합하고 드문드문 갈피를 꽂는다.
  variant=(count*11+int(a*1000)+int(c*871))%9
  h=f-e
  w=min(.031,r*.41)
  z=e+h*(.475+.019*(variant%4))
  for t in ([.139,.821] if variant%3 else [.106,.234,.877]):
   k=e+h*t
   band(2,.011,k-.006,k+.006)
  if variant in [2,5,7]:
   band(leather,.012,e+h*.71,e+h*.756)
  def foil(dy,dz,wid,tall,points=4):
   loft(2,[[(b+x,u+dy+wid*q*cos(j*tau/points),z+dz+tall*q*sin(j*tau/points)) for j in range(points)] for x,q in [(.026,1),(.048,.9)]])
  if variant==0:
   foil(0,0,w,w*1.37)
  elif variant==1:
   for k in [-1,0,1]:foil(0,k*.033,w*.36,.014)
  elif variant in [2,6]:
   for k in [-1,1]:
    box(2,b+.038,u+k*w,z,.017,.007,.072)
    box(2,b+.038,u,z+k*.034,.019,w*2,.007)
   if variant==2:foil(0,0,w*.42,.014)
  elif variant in [3,7]:
   foil(0,0,w*.8,w*.8,8)
   for k in [-1,1]:foil(0,k*.034,w*.36,.012)
  elif variant==4:
   for j in [-1,1]:foil(j*w*.46,0,w*.33,.021)
  elif variant==8:
   for t in [-1,0,1]:box(2,b+.039,u,z+t*.019,.015,w*(1.42 if t else 2),.007)
  if count%7==2:
   pigment=1 if leather==3 else 3
   box(pigment,b-.033,u,f+.01,.158,.022,.011)
   loft(pigment,[[(x+q,u+a,y) for q,a in [(-.004,-.011),(.004,-.011),(.004,.011),(-.004,.011)]] for x,y in [(b+.043,f+.012),(b+.057,f-.017),(b+.057,f-h*.304)]])
  count+=1
 assert count==304
 books=make('LibraryBooks',src)
 return [books] if books_only else [cases,books]

if __name__=='__main__':
 report=[run('library'),run('gate')]
