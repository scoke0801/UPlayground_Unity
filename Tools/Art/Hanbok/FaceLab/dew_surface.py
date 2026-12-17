"""Dew의 아틀라스와 얼굴 노멀. Pearl의 UV와 재질 슬롯을 유지한다."""
import bpy
import numpy as np
def rgb(code):return np.array(list(bytes.fromhex(code)),dtype='f')/255
def blend(a,col,w):
    a+=(rgb(col)-a)*np.clip(w,0,1)[...,None]
def atlas(dst):
    src=bpy.data.images['Silk_Portrait']
    pixels=np.empty(2048*2048*4,'f')
    src.pixels.foreach_get(pixels)
    p=pixels.reshape(2048,2048,4)
    a=p[:,:,:3]
    def grid(u,v,n,m):return np.meshgrid(np.linspace(*u,n,dtype='f'),np.linspace(*v,m,dtype='f'))
    def spot(u,v,w,h):return np.exp(-((x-u)/w)**2-((y-v)/h)**2)
    # 눈가 혈색은 가로로 풀고 코 하단에만 옅은 반사광을 둔다.
    x,y=grid((0,42),(136,32),1008,2032)
    face=a[8:2040,8:1016]
    blend(face,'ffebe2',.25*spot(19,98,12,11)+.19*spot(2,104,3,3))
    blend(face,'e68d88',.22*spot(25,98.5,7.9,4.4)+.11*spot(14,97.7,5,1.5))
    blend(face,'ac5662',.20*spot(22,84,9,2.55)+.14*spot(30.3,89,4.7,3.8))
    blend(face,'d07b77',.04*spot(4,90,2,5)+.13*spot(13,78,14,3.2))
    blend(face,'f08e91',.24*spot(1,117.4,5,1.33))
    blend(face,'fff6ed',.6*spot(0,103,1,.67))
    blend(face,'ce766f',.19*spot(0,105.2,.65,.75))
    blend(face,'fffbef',.7*spot(24.6,99.2,.29,.145)+.8*spot(23.9,99.39,.115,.086))
    a[:,:1024]=np.pad(face,((8,8),(8,8),(0,0)),mode='edge')
    # 홍채는 포도색 테두리와 아래쪽의 살구빛 반사층으로 분리한다.
    x,y=grid((-1,1),(1,-1),512,512)
    r=np.hypot(x,y);theta=np.arctan2(y,x)
    iris=a[8:520,1040:1552]
    blend(iris,'37213f',.45*spot(0,-.52,.96,.68))
    blend(iris,'b9728a',.52*spot(0,.38,.72,.51))
    blend(iris,'ffce9e',.59*spot(0,.68,.6,.19))
    blend(iris,'ffedf0',.26*np.exp(-((r-.70)/.035)**2)*np.maximum(y,0))
    ray=(.5+.5*np.cos(49*theta+np.sin(11*theta)+3*r))**8
    blend(iris,'ffd6b0',ray*.4*np.exp(-((r-.59)/.19)**2)*np.maximum(y,0))
    pupil=np.hypot(x/.283,(y+.04)/.332)
    blend(iris,'2a172e',np.clip((1.07-pupil)*15,0,1))
    blend(iris,'63314d',.85*spot(0,.19,.205,.144))
    blend(iris,'b797de',.52*spot(.41,-.31,.28,.064)+.3*spot(-.44,-.42,.15,.059))
    blend(iris,'ffe9b7',.95*spot(-.3,.48,.047,.066)+.83*spot(.32,.55,.056,.044))
    blend(iris,'271932',.83*np.clip((r-.82)*7,0,1))
    # Pearl에서 홍채의 바깥쪽 UV가 오른쪽 여백을 16픽셀 넘었다.
    a[:560,1024:1590]=np.pad(iris,((8,40),(16,38),(0,0)),mode='edge')
    # 정면 광택은 흐름을 따라 굵기와 높이가 달라지는 여러 띠로 둔다.
    x,y=grid((0,1),(151,27),992,1360)
    u=x+.014*np.sin(y*.108+4*x)
    comb=.51+.24*np.cos(6.283*(u-.49))+.09*np.cos(19*u)+.072*np.sin(31*u+1.2)
    c=a[680:2040,1040:2032];c[:]=rgb('1a1626')
    blend(c,'463040',comb)
    blend(c,'241e32',.53*spot(.49,82,.89,9)+.42*spot(.6,39,1,9))
    t=60.9+2.9*np.cos(6*u)+1.18*np.sin(32*u)+.49*np.sin(71*u)
    blend(c,'91687b',(.35+.07*np.cos(u*21))*np.exp(-((y-t)/10.9)**2))
    blend(c,'e0abb1',(.18+.09*np.cos(22*u)+.051*np.sin(51*u))*np.exp(-((y-t)/2.1)**2))
    blend(c,'ab768e',.18*np.exp(-((y-t-4.35)/1.1)**2))
    blend(c,'674259',.48*spot(.45,111,.89,16))
    c+=(.008*np.sin(43*u)+.009*np.cos(65*u)+.015*np.maximum(0,np.cos(83*u))**8)[:,:,None]
    a[640:,1024:]=np.pad(c,((40,8),(16,16),(0,0)),mode='edge')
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
    mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.78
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
    next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE').image=im
    m.materials[1]=mat
def normals(mesh):
    # 눈 옆과 입꼬리의 작은 삼각형에 조명이 몰리지 않도록 타원체 방향을 섞는다.
    v=np.array([p.co for p in mesh.vertices])
    n=np.array([p.normal for p in mesh.vertices])
    u=v-[0,.017,1.552]
    u*=np.array([1.03,1,.72])
    u/=np.linalg.norm(u,axis=1)[:,None].clip(.0001)
    mask=np.clip((-v[:,1]-.018)/.032,0,1)*np.clip((1.6-v[:,2])/.053,0,1)
    mask[8009:14245]=0
    mask*=.64-.32*np.exp(-(v[:,0]/.012)**2-((v[:,2]-1.511)/.013)**2)
    a=n+(u-n)*mask[:,None]
    a/=np.linalg.norm(a,axis=1)[:,None].clip(.0001)
    mesh.normals_split_custom_set_from_vertices(a.tolist())
