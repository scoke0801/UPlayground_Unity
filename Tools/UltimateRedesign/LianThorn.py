import bpy, math, os
from mathutils import Vector as V, Quaternion as Q
from math import radians as r, sin, cos, sqrt
# 프로젝트 루트에서 Blender 백그라운드로 실행한다. 바인드 자세만 가져온다.
base=globals().get('base',os.getcwd().replace('\\','/')+'/')
bpy.ops.scene.new(type='NEW')
s=bpy.context.scene
s.name='LianThorn'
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
(0,-9,-26,12,.84,-.03,-77,-31,42,47,-32),
(5,-37,-72,1,.76,-.13,-144,14,66,0,4),
(9,-32,-82,-13,.69,-.16,-173,30,52,-8,6),
(12,8,-46,-7,.76,-.015,-152,53,41,45,14),
(15,35,26,20,.78,.12,-58,11,9,107,3),
(17,44,68,36,.66,.18,20,-17,7,156,17),
(20,46,85,43,.60,.19,52,-34,27,166,26),
(25,38,71,31,.65,.16,41,-35,55,148,15),
(30,22,43,18,.77,.1,35,-22,81,91,-8),
(34,4,15,30,.7,.05,9,-12,94,45,-24),
(39,-19,-27,44,.56,-.08,-44,-25,83,11,-26),
(42,-26,-52,49,.55,-.12,-83,-31,60,3,-17),
(46,4,-21,33,.67,.015,-122,-11,23,46,8),
(50,32,36,24,.71,.14,-9,16,10,129,9),
(54,42,81,22,.65,.19,41,11,24,155,35),
(59,34,69,31,.68,.15,54,-11,42,144,15),
(65,16,32,28,.76,.04,31,-38,65,83,-18),
(71,-5,3,33,.68,-.04,-16,-46,58,31,-32),
(76,-25,-36,42,.59,-.15,-89,-27,28,12,-12),
(79,-32,-52,36,.62,-.17,-129,-7,19,5,7),
(84,-38,-76,13,.75,-.14,-151,35,42,-18,20),
(88,-15,-59,-4,.71,-.08,-135,46,65,-29,10),
(91,16,-19,7,.79,.04,-91,34,31,-21,3),
(94,36,38,26,.71,.15,-16,3,7,29,0),
(97,46,71,32,.64,.18,37,-21,18,115,6),
(100,32,49,20,.72,.14,19,-38,39,134,3),
(104,8,6,7,.83,.065,-42,-52,22,97,2),
(108,0,-6,3,.86,.035,-69,-56,14,85,-1),
(114,-3,-9,6,.84,.02,-71,-54,14,87,-3),
(119,-7,-12,8,.82,0,-75,-52,23,79,-12),
(126,-9,-26,12,.84,-.03,-77,-31,42,47,-32)]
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
 def step(t):return max(0,min(1,t))**2*(3-2*max(0,min(1,t)))
 advance=step((f-7)/8)-step((f-26)/11)+step((f-40)/10)-step((f-58)/11)+step((f-87)/7)-step((f-111)/13)
 loc=V((x,-x*.69-.10*advance,height))
 p=a.pose.bones['pelvis'];p.location=R['pelvis'].inverted()@(loc-P['pelvis'])*100;p.keyframe_insert('location',frame=f)
 pose('pelvis',Z(hip))
 for j,k in enumerate([.34,.69,1.]):pose('spine_0'+str(j+1),Z(hip+(ch-hip)*k)@X(lean*k)@Y(-x*70*k))
 for n,k in [('neck_01',.53),('head',.8)]:
  if n in B:pose(n,Z(ch-k*max(-74,min(74,ch)))@X(lean*(1-k)))
 for side,sg in [('r',-1),('l',1)]:
  th,ca,ft,cl,up,lo,ha=[n+'_'+side for n in ['thigh','calf','foot','clavicle','upperarm','lowerarm','hand']]
  start=loc+Z(hip)@(P[th]-P['pelvis'])
  lift=sum(sin(math.pi*step((f-startF)/span))**2 for startF,span in [(6,9),(26,11),(39,10),(58,11),(86,8),(111,13)]) if sg>0 else 0
  yaw=sg*6+hip*.32
  end=V((sg*(.21+.09*advance),.06-sg*.13-(.24*advance if sg>0 else 0),.122+.12*lift))
  axis=end-start;h=axis.length;axis.normalize()
  pole=Z(hip+sg*19)@V((0,-1,0));pole=(pole-axis*axis.dot(pole)).normalized()
  L=(P[ca]-P[th]).length;l=(P[ft]-P[ca]).length;t=(L*L-l*l+h*h)/(2*h)
  mid=start+axis*t+pole*sqrt(max(0,L*L-t*t))
  pose(th,(P[ca]-P[th]).rotation_difference(mid-start));pose(ca,(P[ft]-P[ca]).rotation_difference(end-mid));pose(ft,Z(yaw+sg*14)@X(18*lift))
  angle,e,b=(az,el,bend) if sg<0 else (laz,lel,(36+21*cos(f*.21))*(1-.85*step((f-90)/8)))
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
a.animation_data.action.name='Lian_Thorn'
bpy.ops.object.select_all(action='DESELECT');a.select_set(True);bpy.context.view_layer.objects.active=a
bpy.ops.export_scene.fbx(filepath=base+'Assets/07.Animations/Player/UltimateRedesign/Lian_Thorn.fbx',use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
result=dict(action=a.animation_data.action.name,frames=list(a.animation_data.action.frame_range))

