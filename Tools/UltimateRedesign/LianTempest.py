import bpy, math, os
from mathutils import Vector as V, Quaternion as Q
from math import radians as r, sin, cos, sqrt
# 프로젝트 루트에서 Blender 백그라운드로 실행한다. 바인드 자세만 가져온다.
base=globals().get('base',os.getcwd().replace('\\','/')+'/')
bpy.ops.scene.new(type='NEW')
s=bpy.context.scene
s.name='LianArc'
s.render.fps=30
bpy.ops.import_scene.fbx(filepath=base+'Assets/07.Animations/Player/UltimateRedesign/Lian_RestBind.fbx',use_anim=False)
a=next(o for o in s.objects if o.type=='ARMATURE')
s.frame_start=0
s.frame_end=126
s.render.fps=30
a.animation_data_clear()
from mathutils import Matrix
for p in a.pose.bones:p.matrix_basis=Matrix.Identity(4)
M=a.matrix_world
B=a.data.bones
P={b.name:M@b.head_local for b in B}
R={b.name:(M@b.matrix_local).to_quaternion() for b in B}
Z=lambda d: Q((0,0,1),r(d))
X=lambda d: Q((1,0,0),r(d))
Y=lambda d: Q((0,1,0),r(d))
# 프레임, 골반 회전, 흉곽 회전, 숙임, 높이, 체중, 오른팔 방위와 고도, 팔꿈치, 왼팔 방위와 고도
keys=[
(0,-12,-22,6,.9,0,-65,-48,29,36,-32),
(7,-39,-79,-9,.83,-.11,-159,24,49,3,8),
(12,-5,-38,-3,.87,-.04,-126,50,29,31,11),
(17,27,38,17,.78,.09,-27,9,11,117,6),
(21,36,70,28,.72,.13,20,-24,21,150,15),
(28,19,45,16,.81,.08,33,-32,59,110,-6),
(34,-22,-38,6,.88,-.06,-58,-4,78,13,21),
(39,-52,-93,29,.69,-.1,-167,-25,42,-18,5),
(45,28,-12,24,.76,.05,-104,-17,25,75,14),
(51,169,131,9,.92,.02,22,9,14,219,6),
(57,302,265,22,.83,-.06,168,19,9,348,-6),
(62,380,372,15,.78,.06,298,4,10,472,-8),
(67,403,431,24,.72,.11,385,-12,24,516,21),
(74,385,406,15,.8,.07,398,-21,70,475,-8),
(82,344,326,-7,.87,-.04,300,29,91,352,16),
(90,316,279,-18,.92,-.12,221,58,66,339,28),
(96,325,296,-14,.89,-.11,231,72,54,356,14),
(101,366,351,7,.86,.01,313,48,20,441,-9),
(105,386,390,25,.74,.12,351,0,6,496,17),
(109,397,414,32,.7,.13,375,-29,19,512,29),
(115,387,402,22,.77,.1,367,-38,43,482,6),
(126,348,338,6,.9,0,295,-48,29,396,-32)]
def sample(t):
 i=next(j for j in range(len(keys)-1) if t<=keys[j+1][0])
 a,b,c,d=keys[max(0,i-1)],keys[i],keys[i+1],keys[min(i+2,len(keys)-1)]
 h=c[0]-b[0];u=(t-b[0])/h
 return [b[j]+(c[j]-b[j])*u*u*(3-2*u)+h*u*(1-u)*((1-u)*(c[j]-a[j])/(c[0]-a[0])-u*(d[j]-b[j])/(d[0]-b[0])) for j in range(1,len(b))]
prev={}
for f in range(127):
 hip,ch,lean,height,x,az,el,bend,laz,lel=sample(f)
 D={}
 def pose(n,q):
  b=B[n];p=a.pose.bones[n];D[n]=q
  v=R[n].inverted()@D.get(b.parent.name,Q()).inverted()@q@R[n]
  if n in prev:v.make_compatible(prev[n])
  prev[n]=v.copy();p.rotation_mode='QUATERNION';p.rotation_quaternion=v;p.keyframe_insert('rotation_quaternion',frame=f)
 loc=V((x,-x*.59,height))
 p=a.pose.bones['pelvis'];p.location=R['pelvis'].inverted()@(loc-P['pelvis'])*100;p.keyframe_insert('location',frame=f)
 pose('pelvis',Z(hip))
 for j,k in enumerate([.34,.69,1.]):pose('spine_0'+str(j+1),Z(hip+(ch-hip)*k)@X(lean*k)@Y(-x*70*k))
 for n,k in [('neck_01',.53),('head',.8)]:
  if n in B:pose(n,Z(ch-k*max(-74,min(74,ch-360*min(1,max(0,(f-42)/18)))))@X(lean*(1-k)))
 for side,sg in [('r',-1),('l',1)]:
  th,ca,ft,cl,up,lo,ha=[n+'_'+side for n in ['thigh','calf','foot','clavicle','upperarm','lowerarm','hand']]
  start=loc+Z(hip)@(P[th]-P['pelvis'])
  u=max(0,min(1,(f-(42 if sg<0 else 46))/(21 if sg<0 else 16)))
  yaw=360*u*u*(3-2*u)
  end=Z(yaw)@V((sg*.256,.07-sg*.195,.122+.19*sin(math.pi*u)**2))
  axis=end-start;h=axis.length;axis.normalize()
  pole=Z(hip+sg*19)@V((0,-1,0));pole=(pole-axis*axis.dot(pole)).normalized()
  L=(P[ca]-P[th]).length;l=(P[ft]-P[ca]).length;t=(L*L-l*l+h*h)/(2*h)
  mid=start+axis*t+pole*sqrt(max(0,L*L-t*t))
  pose(th,(P[ca]-P[th]).rotation_difference(mid-start));pose(ca,(P[ft]-P[ca]).rotation_difference(end-mid));pose(ft,Z(yaw+sg*14)@X(24*sin(math.pi*u)**2))
  angle,e,b=(az,el,bend) if sg<0 else (laz,lel,34+15*cos(f*.21))
  pose(cl,D['spine_03']@Y(-sg*max(0,e)*.22))
  def aim(ang,e):return Z(ang)@X(-e)@V((0,-1,0))
  v=aim(angle+sg*b*.34,e-b*.38);w=aim(angle-sg*b*.52,e+b*.48)
  q=Z(angle-sg*78)
  pose(up,(q@(P[lo]-P[up])).rotation_difference(v)@q)
  fore=(q@(P[ha]-P[lo])).rotation_difference(w)@q
  pose(lo,fore);pose(ha,fore@Z(-sg*13))
  for finger in ['index','middle','ring','pinky']:
   for j in range(1,4):
    n=finger+'_0'+str(j)+'_'+side
    pose(n,D[B[n].parent.name]@Y(-sg*(52 if sg<0 else 13)))
a.animation_data.action.name='Lian_Tempest'
bpy.ops.object.select_all(action='DESELECT');a.select_set(True);bpy.context.view_layer.objects.active=a
bpy.ops.export_scene.fbx(filepath=base+'Assets/07.Animations/Player/UltimateRedesign/Lian_Tempest.fbx',use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
result=dict(action=a.animation_data.action.name,frames=list(a.animation_data.action.frame_range))

