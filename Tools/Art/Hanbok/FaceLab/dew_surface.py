"""Dew의 아틀라스와 얼굴 노멀. Pearl의 UV와 재질 슬롯을 유지한다."""
import bpy
import numpy as np
from dew_paint import color as rgb, tint as blend, ramp

def collar(dst):
    # 몸과 장신구가 쓰는 아틀라스 중 목 전용 칸이다. 귀에서 목으로 이어지는 그늘의 경계를 그린다.
    src=bpy.data.images['Albedo.006']
    assert tuple(src.size)==(2496,2496)
    pixels=np.empty(2496*2496*4,'f')
    src.pixels.foreach_get(pixels)
    band=pixels.reshape(2496,2496,4)[1056:1152,192:288,:3]
    u=(np.arange(96,dtype='f')[None,:]-48)/44
    v=np.arange(96,dtype='f')[:,None]
    band[:]=rgb('ffebe3')
    edge=53-32*ramp(np.abs(u)*2.)
    shade=1-ramp((v-edge+3)/7)
    blend(band,'f1bcb3',.45*np.exp(-((v-edge)/20)**2)+.09*abs(u))
    blend(band,'e79e98',.64*shade)
    blend(band,'ae525b',.48*shade*np.exp(-((v-23)/20)**2))
    # 내장 원본과 게임용 PNG에 같은 색을 쓴다. Pearl 파일에는 저장하지 않는다.
    im=bpy.data.images.new('Dew_Collar',2496,2496,alpha=False)
    im.colorspace_settings.name='sRGB'
    im.pixels.foreach_set(pixels)
    im.filepath_raw=str(dst/'Silk_Garment.png')
    im.file_format='PNG';im.save();im.pack()
    src.user_remap(im)
    bpy.data.images.remove(src)
def atlas(dst):
    src=bpy.data.images['Silk_Portrait']
    pixels=np.empty(2048*2048*4,'f')
    src.pixels.foreach_get(pixels)
    p=pixels.reshape(2048,2048,4)
    a=p[:,:,:3]
    def grid(u,v,n,m):return np.meshgrid(np.linspace(*u,n,dtype='f'),np.linspace(*v,m,dtype='f'))
    def spot(u,v,w,h):return np.exp(-((x-u)/w)**2-((y-v)/h)**2)
    import dew_paint
    dew_paint.skin(a)
    dew_paint.iris(a)
    dew_paint.accents(a)
    dew_paint.strands(a)
    # 작은 칸 사이의 흰 빈틈이 밉맵으로 섞이지 않게 가장자리 색을 확장한다.
    for j in range(5):
        for i in range(5):
            l=1576+91*i;b=16+108*j
            tile=a[b:b+80,l:l+64].copy()
            if tile.mean()>.998:continue
            for k in range(-13,94):
                left=max(l-13,1590);right=l+77
                a[b+k,left:right]=tile[min(79,max(k,0)),np.clip(np.arange(left,right)-l,0,63)]
    # 입술 안쪽의 벽·치열과 혀는 작은 별도 칸을 쓴다.
    x,y=grid((-1,1),(-1,1),480,64)
    mouth=a[565:629,1060:1540]
    mouth[:]=rgb('57263b')
    blend(mouth,'a44658',.72*spot(0,-.27,.85,.61))
    blend(mouth,'f08080',.85*spot(0,-.73,.73,.37))
    blend(mouth,'ffc0ac',.36*spot(0,-.55,.49,.12))
    blend(mouth,'fce2d9',np.clip((y-.52-.31*x*x)*58,0,1)*np.clip((.93-abs(x))*8,0,1))
    a[550:640,1040:1560]=np.pad(mouth,((15,11),(20,20),(0,0)),mode='edge')
    im=bpy.data.images.new('Dew_Portrait',2048,2048,alpha=False)
    im.colorspace_settings.name='sRGB'
    im.pixels.foreach_set(pixels)
    im.filepath_raw=str(dst/'Silk_Portrait.png')
    im.file_format='PNG';im.save();im.pack()
    nt=bpy.data.materials['Silk_Portrait'].node_tree
    tx=next(n for n in nt.nodes if n.type=='TEX_IMAGE')
    tx.image=im
    # 정지 미리보기는 확산광을 약하게 섞고 진단용 클레이는 이 셰이더를 쓰지 않는다.
    normal=nt.nodes.new('ShaderNodeNewGeometry')
    dot=nt.nodes.new('ShaderNodeVectorMath');dot.operation='DOT_PRODUCT'
    dot.inputs[1].default_value=(.36,-.68,.64)
    nt.links.new(normal.outputs['Normal'],dot.inputs[0])
    ramp=nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color=(.78,.685,.72,1)
    ramp.color_ramp.elements[1].color=(1.03,1.018,1.016,1)
    ramp.color_ramp.elements[1].position=.62
    ramp.color_ramp.interpolation='EASE'
    nt.links.new(dot.outputs['Value'],ramp.inputs[0])
    mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.085
    nt.links.new(tx.outputs[0],mix.inputs[1]);nt.links.new(ramp.outputs[0],mix.inputs[2])
    nt.links.new(mix.outputs[0],next(n for n in nt.nodes if n.type=='EMISSION').inputs[0])
    normal.location=(-1050,-330);dot.location=(-820,-330);ramp.location=(-600,-330)
    tx.location=(-620,110);mix.location=(-310,10)
    next(n for n in nt.nodes if n.type=='EMISSION').location=(-72,10)
    next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL').location=(145,10)
def split_hair(hair,dst):
    # 가닥이 옆을 향하면 축소 단계에서 이웃 피부색까지 샘플링한다.
    # 같은 정점과 UV, 두 번째 슬롯 그대로 헤어 전용 이미지에 여백을 채운다.
    m=hair.data
    assert [mat.name for mat in m.materials]==['Silk_Garment','Silk_Portrait']
    uv=m.uv_layers.active.data
    q=np.array([uv[i].uv for f in m.polygons if f.material_index==1 for i in f.loop_indices])
    assert np.all(q.min(0)>=[.5,640/2048]) and q.max()<=1
    data=np.empty(2048*2048*4,'f')
    bpy.data.images['Dew_Portrait'].pixels.foreach_get(data)
    p=data.reshape(2048,2048,4)
    p[:]=np.pad(p[640:,1024:],((640,0),(1024,0),(0,0)),mode='edge')
    im=bpy.data.images.new('Dew_Hair',2048,2048,alpha=False)
    im.colorspace_settings.name='sRGB'
    im.pixels.foreach_set(data)
    im.filepath_raw=str(dst/'Dew_Hair.png')
    im.file_format='PNG';im.save();im.pack()
    mat=m.materials[1].copy()
    mat.name='Dew_Hair'
    next(n for n in mat.node_tree.nodes if n.type=='MIX_RGB' and n.blend_type=='MULTIPLY').inputs[0].default_value=.89
    next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE').image=im
    m.materials[1]=mat
    # 머리의 모서리에 얇은 자줏빛 반사광을 두어 안쪽 묶음과 겉가닥을 구분한다.
    nt=mat.node_tree
    facing=nt.nodes.new('ShaderNodeLayerWeight')
    facing.location=(-570,-574)
    edge=nt.nodes.new('ShaderNodeValToRGB');edge.location=(-305,-575)
    edge.color_ramp.elements[0].position=.79
    edge.color_ramp.elements[1].position=.92
    edge.color_ramp.interpolation='EASE'
    nt.links.new(facing.outputs['Facing'],edge.inputs[0])
    shine=nt.nodes.new('ShaderNodeMixRGB');shine.blend_type='ADD'
    shine.inputs[2].default_value=(.084,.038,.047,1)
    nt.links.new(edge.outputs[0],shine.inputs[0])
    nt.links.new(next(n for n in nt.nodes if n.type=='MIX_RGB' and n.blend_type=='MULTIPLY').outputs[0],shine.inputs[1])
    nt.links.new(shine.outputs[0],next(n for n in nt.nodes if n.type=='EMISSION').inputs[0])
    shine.location=(-54,12)
    next(n for n in nt.nodes if n.type=='EMISSION').location=(182,12)
    next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL').location=(406,12)
def normals(mesh):
    # 눈 옆과 입꼬리의 작은 삼각형에 조명이 몰리지 않도록 타원체 방향을 섞는다.
    v=np.array([p.co for p in mesh.vertices])
    n=np.array([p.normal for p in mesh.vertices])
    u=v-[0,.017,1.552]
    u*=np.array([1.03,1,.72])
    u/=np.linalg.norm(u,axis=1)[:,None].clip(.0001)
    mask=np.clip((-v[:,1]-.018)/.032,0,1)*np.clip((1.6-v[:,2])/.053,0,1)
    mask[8009:14245]=0
    mask*=.995
    a=n+(u-n)*mask[:,None]
    a/=np.linalg.norm(a,axis=1)[:,None].clip(.0001)
    mesh.normals_split_custom_set_from_vertices(a.tolist())
