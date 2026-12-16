import numpy as np
N=26
T=96
albedo=np.ones((T*N,T*N,4),dtype='f')
mask=np.zeros_like(albedo);mask[:,:,3]=1
uvy,uvx=np.mgrid[0:T,0:T]/T
for i,ob in enumerate(obs):
    row,col=divmod(i+N*3,N)
    width=T
    if ob["part"]=="Face":row,col,width=0,0,T*3
    me=ob.data
    tile=albedo[row*T:row*T+width,col*T:col*T+width,:3]
    ids=mask[row*T:row*T+width,col*T:col*T+width,:3]
    c=me.materials[0]
    tile[:]=np.array(c.diffuse_color[:3])**(1/2.2)
    ids[:,:,0]=c.metallic
    name=ob['part']
    if name in ['Tress','Crown'] and c.name[3:9] not in [wine,ivory]:
        band=np.exp(-((uvy-.375-.017*np.cos(uvx*37)-.023*np.sin(uvx*12))/.056)**2)*(.55+.45*np.sin(pi*uvx))
        ids[:,:,1]=band
        tile[:]+=np.expand_dims(.014*np.sin(uvx*75)+.018*np.sin(uvx*34)+.026*uvy,2)
    elif name=='Face':
        ids[:,:,2]=.79-.32*np.exp(-((np.mgrid[0:width,0:width][1]/width-.5)/.018)**2-((np.mgrid[0:width,0:width][0]/width-.69)/.035)**2)
        fy,fx=np.mgrid[0:width,0:width]/width
        for u in [.414,.586]:
            tile[:]-=np.exp(-((fx-u)/.057)**2-((fy-.697)/.069)**2)[:,:,None]*np.array([0,.075,.048])
    elif name in ['Iris','Light']:
        tile[:,:,2]+=.045
        tile[:]+=np.expand_dims(.052*np.sin(uvx*106),2)
    elif name in ['Silk_Sleeve','Boot_Shaft'] or c.name[3:9]==wine:
        tile[:]+=(.009*np.cos(uvx*149)*np.sin(uvy*111))[:,:,None]
    for loop in me.uv_layers.active.data:
        u,v=loop.uv
        loop.uv=((col+width/T*(.045+.91*max(0,min(1,u))))/N,(row+width/T*(.045+.91*max(0,min(1,v))))/N)
def tex(name,ar):
    im=bpy.data.images.new(name,width=N*T,height=N*T,alpha=False)
    if name=='Control':im.colorspace_settings.name='Non-Color'
    im.pixels.foreach_set(np.clip(ar,0,1).ravel())
    im.filepath_raw=str(out/(name+'.png'));im.file_format='PNG'
    im.save();im.pack()
    return im
alb=tex('Albedo',albedo);ctl=tex('Control',mask)
def surface(toon):
    ma=bpy.data.materials.new('InkLight' if toon else 'Preview')
    ma.use_nodes=True
    nt=ma.node_tree
    nt.nodes.clear()
    def node(t,x,y):
        a=nt.nodes.new('ShaderNode'+t);a.location=(x,y);return a
    link=nt.links.new
    output=node('OutputMaterial',880,0)
    tex=node('TexImage',-920,500);tex.image=alb
    if not toon:
        bs=node('BsdfPrincipled',320,0)
        link(tex.outputs[0],bs.inputs[0]);link(bs.outputs[0],output.inputs[0])
        return ma
    ctrl=node('TexImage',-920,-420);ctrl.image=ctl
    split=node('SeparateColor',-610,-420);link(ctrl.outputs[0],split.inputs[0])
    geo=node('NewGeometry',-930,50)
    dot=node('VectorMath',-690,50);dot.operation='DOT_PRODUCT'
    link(geo.outputs['Normal'],dot.inputs[0]);dot.inputs[1].default_value=(-.45,-.56,.69)
    ramp=node('ValToRGB',-450,50)
    cr=ramp.color_ramp
    cr.elements[0].color=(.54,.43,.52,1)
    cr.elements[1].color=(1.08,1.04,1.02,1)
    for p,v in [(.09,(.63,.51,.63,1)),(.15,(.9,.84,.85,1)),(.65,(1,1,1,1))]:
        cr.elements.new(p).color=v
    link(dot.outputs['Value'],ramp.inputs[0])
    def mix(mode,a,b,f,x):
        m=node('MixRGB',x,120);m.blend_type=mode
        for j,val in enumerate([f,a,b]):
            if isinstance(val,(float,tuple)):m.inputs[j].default_value=val
            else:link(val,m.inputs[j])
        return m.outputs[0]
    shade=mix('MIX',ramp.outputs[0],(1,1,1,1),split.outputs[2],-120)
    color=mix('MULTIPLY',tex.outputs[0],shade,1.,80)
    color=mix('ADD',color,(.067,.044,.054,1),split.outputs[1],280)
    color=mix('ADD',color,(.19,.125,.07,1),split.outputs[0],480)
    em=node('Emission',680,0)
    link(color,em.inputs[0]);link(em.outputs[0],output.inputs[0])
    return ma
preview=surface(False);toon=surface(True)
def use(ma):
    for o in obs:o.data.materials[0]=ma
# 법선은 뺨 곡률을 기준으로 완화하되 턱 윤곽은 남긴다.
normals=[]
for v in head.data.vertices:
    x,d,y=pix(v.co)
    normal=v.normal.copy()
    if d< -25 and 80<y<129:
        normal=normal.lerp(Vector((x/42,-1,(95-y)/62)).normalized(),.51*min(1,(-25-d)/8)*(1-.83*exp(-(x/5)**2-((y-105)/5)**2))).normalized()
    normals.append(normal)
head.data.normals_split_custom_set_from_vertices(normals)
use(toon)
sc.render.engine='CYCLES'
sc.cycles.samples=6
sc.cycles.use_denoising=False
sc.world.use_nodes=True
sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.39,.35,.39,1)
