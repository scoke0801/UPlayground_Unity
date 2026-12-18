"""얼굴과 머리카락의 펜 선. 게임은 lilToon, 작업 원본은 렌더 시에만 같은 정점 마스크로 외곽선을 만든다."""
import bpy
import numpy as np
from dew_portrait import smooth

def pen(ob,width,tone,lines=None):
    mesh=ob.data
    x,y,z=np.array([p.co for p in mesh.vertices]).T*1000
    z-=1458
    u=abs(x)
    if ob.name=='MH_Head':
        # 피부의 촘촘한 눈·입 고리는 미소에서 뒤집힌 선이 새기 쉽다. 바깥 윤곽과 코끝에만 남긴다.
        front=smooth((-y-9)/22)
        eye=smooth((z-39)/10)*smooth((126-z)/18)
        lip=smooth((39-u)/13)*smooth((z-10)/8)*smooth((58-z)/10)
        nose=.81*smooth((13-u)/7)*smooth((106-z)/14)
        mask=1-front*np.maximum(eye,lip)*(1-nose)
        mask[mask<.15]=0
        mask[5898:14245]=0
        mask[7304:7682]=nose[7304:7682]
        mask[7682:7736]=.57*nose[7682:7736]
        # 두피와 턱끝의 마지막 고리를 막는 두 정점은 피부의 일부다.
        mask[8007:8009]=1
        for i in (10339,13077):mask[i:i+408]=.77
    else:
        mask=np.ones(len(x))
        for f in mesh.polygons:
            if f.material_index!=1:mask[list(f.vertices)]=0
        # 잔가닥은 끝이 한 점으로 가늘어지게 한다.
        for i,n in [(20128,21),(20338,21),(20548,21),(20758,21),(20968,16),(21128,21)]:
            mask[i:i+n*10]=np.repeat(np.linspace(.74,.24,n),10)
        for i,amount in lines.items():
            mask[i]=amount
    colors=np.ones((len(x),4),dtype='f');colors[:,3]=mask
    attr=mesh.color_attributes.new(name='Stroke',type='BYTE_COLOR',domain='POINT')
    attr.data.foreach_set('color',colors.ravel())
    mesh.color_attributes.active_color=attr
    # 셸은 저장한 FBX의 메시 수나 편집 중의 토폴로지를 바꾸지 않는다.
    ink=bpy.data.materials.new('Dew_Ink_'+ob.name)
    ink.use_nodes=True
    nt=ink.node_tree;nt.nodes.clear()
    def node(kind,x,y):
        n=nt.nodes.new('ShaderNode'+kind);n.location=(x,y);return n
    geometry=node('NewGeometry',-570,350)
    clear=node('BsdfTransparent',-300,0)
    color=node('Emission',-300,-145)
    color.inputs[0].default_value=(*tone,1)
    mix=node('MixShader',-55,30)
    nt.links.new(geometry.outputs['Backfacing'],mix.inputs[0])
    nt.links.new(clear.outputs[0],mix.inputs[1])
    nt.links.new(color.outputs[0],mix.inputs[2])
    nt.links.new(mix.outputs[0],node('OutputMaterial',170,30).inputs[0])
    g=bpy.data.node_groups.new('Dew_Line_'+ob.name,'GeometryNodeTree')
    g.interface.new_socket(name='Geometry',in_out='INPUT',socket_type='NodeSocketGeometry')
    g.interface.new_socket(name='Geometry',in_out='OUTPUT',socket_type='NodeSocketGeometry')
    def gn(kind,x,y):
        n=g.nodes.new(kind);n.location=(x,y);return n
    src=gn('NodeGroupInput',-640,350)
    attr=gn('GeometryNodeInputNamedAttribute',-870,0)
    attr.data_type='FLOAT_COLOR';attr.inputs['Name'].default_value='Stroke'
    sep=gn('FunctionNodeSeparateColor',-650,0)
    g.links.new(attr.outputs['Attribute'],sep.inputs[0])
    scale=gn('ShaderNodeMath',-430,0);scale.operation='MULTIPLY'
    g.links.new(sep.outputs['Alpha'],scale.inputs[0])
    scale.inputs[1].default_value=width*.001
    move=gn('ShaderNodeVectorMath',-210,100);move.operation='SCALE'
    g.links.new(gn('GeometryNodeInputNormal',-430,150).outputs[0],move.inputs[0])
    g.links.new(scale.outputs[0],move.inputs['Scale'])
    setpos=gn('GeometryNodeSetPosition',0,200)
    g.links.new(src.outputs[0],setpos.inputs[0])
    g.links.new(move.outputs[0],setpos.inputs['Offset'])
    # 두께가 0인 투명 복사면이 원본과 한 평면에 겹치면 Cycles에서 볼과 눈 밑에 점선이 남는다.
    skip=gn('ShaderNodeMath',0,-170);skip.operation='LESS_THAN'
    skip.inputs[1].default_value=.001
    g.links.new(sep.outputs['Alpha'],skip.inputs[0])
    cut=gn('GeometryNodeDeleteGeometry',230,200)
    cut.domain='POINT';cut.mode='ALL'
    g.links.new(setpos.outputs[0],cut.inputs[0])
    g.links.new(skip.outputs[0],cut.inputs['Selection'])
    assign=gn('GeometryNodeSetMaterial',440,200)
    g.links.new(cut.outputs[0],assign.inputs[0])
    assign.inputs['Material'].default_value=ink
    join=gn('GeometryNodeJoinGeometry',650,330)
    g.links.new(src.outputs[0],join.inputs[0])
    g.links.new(assign.outputs[0],join.inputs[0])
    g.links.new(join.outputs[0],gn('NodeGroupOutput',875,330).inputs[0])
    mod=ob.modifiers.new('Dew Line','NODES')
    mod.node_group=g
    mod.show_viewport=False

def install(head,hair,lines):
    pen(head,.68,(.135,.034,.038))
    pen(hair,.43,(.012,.005,.015),lines)
