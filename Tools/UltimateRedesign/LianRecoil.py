import bpy, math, os
from mathutils import Vector as V, Quaternion as Q
from math import radians as r, sin, cos, sqrt
# 프로젝트 루트에서 Blender 백그라운드로 실행한다. 바인드 자세만 가져온다.
base=globals().get('base',os.getcwd().replace('\\','/')+'/')
bpy.ops.scene.new(type='NEW')
s=bpy.context.scene
s.name='LianRecoil'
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
(24,36,65,26,.67,.14,39,-22,45,149,12),
(27,9,24,12,.79,.04,4,9,68,110,4),
(30,-19,-27,20,.69,-.09,-62,29,64,36,-7),
(33,-24,-46,29,.57,-.14,-99,18,43,12,1),
(36,-15,-12,4,.78,-.05,-79,33,58,68,-18),
(39,0,12,-14,.87,-.015,-55,12,94,102,-42),
(43,3,5,-18,.90,.005,-44,-3,114,111,-57),
(47,1,0,-14,.90,.01,-67,-34,66,122,-62),
(50,-4,-13,-8,.90,.015,-88,-54,26,125,-66),
(53,-8,-24,1,.9,.02,-108,-66,15,113,-71),
(56,-11,-16,7,.88,.035,-133,-55,21,82,-49),
(59,6,18,27,.78,.09,-77,-22,32,107,2),
(62,34,64,48,.52,.16,15,-23,14,161,25),
(65,39,72,42,.54,.16,59,-23,34,150,27),
(69,14,27,36,.58,.07,12,-26,43,125,-6),
(72,12,8,44,.52,.06,-34,-38,71,90,-16),
(75,3,-18,37,.65,-.02,-76,-23,75,126,-39),
(78,-9,-36,27,.79,-.06,-103,-19,58,145,-24),
(81,-15,-43,34,.80,-.09,-137,-12,34,114,-31),
(84,-18,-34,31,.77,-.14,-148,-18,23,82,-23),
(87,-28,-52,26,.72,-.15,-131,-19,29,45,-10),
(90,-31,-74,39,.62,-.17,-132,-13,43,13,-19),
(92,-39,-78,49,.49,-.19,-154,-4,37,1,-24),
(94,-40,-77,42,.51,-.17,-158,3,26,-5,-9),
(96,-29,-59,17,.69,-.11,-141,31,29,6,5),
(99,-18,-41,-9,.83,-.05,-112,64,26,26,-11),
(102,7,-12,-5,.84,.02,-57,77,16,69,-16),
(104,36,39,22,.71,.12,-14,31,7,117,4),
(105,48,61,44,.57,.17,8,-17,10,149,14),
(108,45,72,48,.54,.18,30,-37,23,160,17),
(112,25,40,25,.68,.11,19,-41,46,119,8),
(116,5,12,9,.81,.06,-39,-47,36,95,-4),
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
 # 가슴을 열고 뒤로 뜬 뒤 머리부터 기울여 진행한다. 장축 회전과 하체의 지연을 따로 조절한다.
 def step(t):return max(0,min(1,t))**2*(3-2*max(0,min(1,t)))
 def band(a,b,c,d):return step((f-a)/(b-a))-step((f-c)/(d-c))
 floatPose=band(33,41,54,62)
 glide=band(38,53,55,62)
 turn=165*step((f-31)/10)+26*step((f-40)/10)+169*step((f-49)/13)
 v=max(0,min(1,(f-72)/20))
 # 복귀 초반에 빠르게 돌고, 끝에서는 회전을 풀어 채찍을 뒤에 남긴다.
 unwind=220*step((f-70)/12)+140*step((f-78)/14)
 sweep=band(72,80,83,93)
 pitch=23*floatPose+47*glide
 spin=Z(11*glide)@X(pitch)@Z(turn-unwind)@Y(-9*floatPose+22*sweep)
 liftZ=.44*band(33,44,49,62)+.16*4*v*(1-v)
 D={}
 def pose(n,q):
  b=B[n];p=a.pose.bones[n];D[n]=q
  v=R[n].inverted()@D.get(b.parent.name,Q()).inverted()@q@R[n]
  if n=='pelvis':v=R[n].inverted()@spin@q@R[n]
  if n in prev:v.make_compatible(prev[n])
  prev[n]=v.copy();p.rotation_mode='QUATERNION';p.rotation_quaternion=v;p.keyframe_insert('rotation_quaternion',frame=f)
 advance=step((f-7)/8)-step((f-26)/11)+step((f-39)/19)-step((f-60)/6)+step((f-64)/7)-step((f-78)/7)+step((f-97)/8)-step((f-111)/13)
 loc=V((x,-x*.69-.10*advance,height))
 p=a.pose.bones['pelvis'];p.location=R['pelvis'].inverted()@(Z(turn-unwind)@loc+V((0,-.08*glide,liftZ))-P['pelvis'])*100;p.keyframe_insert('location',frame=f)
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
  # 단거리 돌진 때 뒷발을 끌어올리고, 뒤로 튕겨 나올 때 양 무릎을 엇갈리게 접는다.
  dash=band(32,38,40,46)
  back=sin(math.pi*step((f-72)/20))
  end.z=.122+(.12*lift if f<38 or f>105 else 0)+dash*(.20 if sg>0 else .035)+back*(.19 if sg>0 else .12)
  end.y+=dash*(.35 if sg<0 else -.15)+back*(.08 if sg>0 else .14)
  # 두 발을 좁혀 뻗고 한쪽 발끝만 반 박자 늦게 끌어 올린다.
  foil=band(35,42,55,62)
  end=end.lerp(V((sg*.108,.025+sg*(.10-.17*step((f-43)/9)),.107+(.082 if sg>0 else .013)*band(37,44,48,58))),foil)
  # 두 다리를 번갈아 높이 차지 않고 한 발로 바닥을 짚은 뒤 다른 발로 제동한다.
  trail=band(72,79,85,93)
  end=end.lerp(V((sg*.14,.14+sg*.13,.16+(.10 if sg<0 else 0))),trail)
  axis=end-start;h=axis.length;axis.normalize()
  pole=Z(hip+sg*19)@V((0,-1,0));pole=(pole-axis*axis.dot(pole)).normalized()
  L=(P[ca]-P[th]).length;l=(P[ft]-P[ca]).length;t=(L*L-l*l+h*h)/(2*h)
  mid=start+axis*t+pole*sqrt(max(0,L*L-t*t))
  pose(th,(P[ca]-P[th]).rotation_difference(mid-start));pose(ca,(P[ft]-P[ca]).rotation_difference(end-mid));pose(ft,Z(yaw+sg*14)@X(18*lift*(1-trail)+dash*(36 if sg<0 else 12)+back*31+foil*43))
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
a.animation_data.action.name='Lian_Recoil'
bpy.ops.object.select_all(action='DESELECT');a.select_set(True);bpy.context.view_layer.objects.active=a
original=a.name
prior=bpy.data.objects.get('Armature')
if prior and prior!=a:prior.name='BindDuringRecoilExport'
a.name='Armature'
try:
 bpy.ops.export_scene.fbx(filepath=base+'Assets/07.Animations/Player/UltimateRedesign/Lian_Recoil.fbx',use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
finally:
 a.name=original
 if prior and prior!=a:prior.name='Armature'
result=dict(action=a.animation_data.action.name,frames=list(a.animation_data.action.frame_range))

