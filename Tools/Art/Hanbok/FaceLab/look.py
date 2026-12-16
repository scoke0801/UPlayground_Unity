def rgb(s):
    return Vector(tuple((int(s[j:j+2],16)/255)**2.2 for j in (0,2,4)))
def facepaint():
    # 동일한 조명에서 눈꺼풀의 안쪽, 입술의 붉은 기와 홍채 층을 구분한다.
    shader=bpy.data.materials.new('Portrait • Silk')
    shader.use_nodes=True
    nt=shader.node_tree;nt.nodes.clear()
    def node(t,x,y):
        a=nt.nodes.new('ShaderNode'+t);a.location=x,y;return a
    vertex=node('VertexColor',-480,340);vertex.layer_name='Blush'
    link=nt.links.new
    geo=node('NewGeometry',-920,-80)
    dot=node('VectorMath',-670,-70);dot.operation='DOT_PRODUCT'
    link(geo.outputs['Normal'],dot.inputs[0]);dot.inputs[1].default_value=(-.42,-.64,.64)
    ramp=node('ValToRGB',-394,-95)
    cr=ramp.color_ramp
    cr.elements[0].color=(.72,.565,.602,1)
    cr.elements[1].color=(1.024,1.02,1.02,1)
    for p,v in [(.16,(.841,.727,.73,1)),(.27,(.953,.904,.912,1)),(.61,(.998,.985,.987,1))]:cr.elements.new(p).color=v
    link(dot.outputs['Value'],ramp.inputs[0])
    mix=node('MixRGB',-76,230);mix.blend_type='MULTIPLY'
    link(vertex.outputs[1],mix.inputs[0]);link(vertex.outputs[0],mix.inputs[1]);link(ramp.outputs[0],mix.inputs[2])
    em=node('Emission',157,180);link(mix.outputs[0],em.inputs[0])
    link(em.outputs[0],node('OutputMaterial',392,180).inputs[0])
    for o in list(sc.objects):
        if o.type!='MESH':continue
        m=o.data
        name=o['part']
        attribute=m.color_attributes.new(name='Blush',type='FLOAT_COLOR',domain='POINT')
        for v in m.vertices:
            x,d,y=pt(v.co)
            c=Vector(m.materials[0].diffuse_color[:3]);power=.55
            if name=='Face':
                c=rgb('ffe8e0');power=.93
                if d< -10:
                    def tint(col,f):return c.lerp(rgb(col),min(1,f*max(0,min(1,(-d-10)/14))))
                    c=tint('ffa9aa',.354*q(x,y,20,104,8.4,5.3))
                    c=tint('dc8885',.58*q(x,y,17,91.7,11.3,3.8))
                    c=tint('e2979c',.72*q(x,y,24,95,4.3,3.9))
                    c=tint('e7aaa0',.42*q(x,y,19,99,8,2))
                    c=tint('ffa097',.32*q(x,y,0,106.7,3,2.3))
                    c=tint('fff9f5',.78*q(x,y,0,105.22,1.14,.93))
                    c=tint('ef7878',.62*q(x,y,0,118.45,4.38,1.2))
                    c=tint('ffadae',.61*q(x,y,0,119.72,3.52,1.28))
                    power-=.74*q(x,y,0,106,6.9,6.8)+.27*q(x,y,18,106,14,12)
            if name=='Sclera':
                power=.22
                c=rgb('fffaf8').lerp(rgb('a58795'),max(0,min(1,(95.8-y-.12*(abs(x)-17))/4.8))**1.3)
            if name in ['Iris','Limbus','Pool','Pupil']:
                power=.1
                a=atan2(y-95.52,abs(x)-16.12)
                t=max(0,min(1,(y-91.1)/8.6))
                if name=='Iris':c=rgb('291e37').lerp(rgb('b481a2'),t*t)
                if name=='Limbus':c=rgb('261528').lerp(rgb('995972'),t*t)
                if name=='Pool':c=rgb('6b4773').lerp(rgb('f1b7bb'),t**3.45)
                if name=='Pupil':c=rgb('201727').lerp(rgb('583654'),t*t)
                if name in ['Iris','Pool']:c*=1+.08*cos(a*23)+.06*sin(a*11)
            if name=='Glint':c=rgb('fffdf6')*1.25;power=0
            if name in ['Pinna','Antihelix','Tragus']:
                c=rgb('ffd9cb').lerp(rgb('cb7e7d'),.76*q(x,y,35,99,2.86,5.64))
            if name=='Brow':c=rgb('492f35')
            if name=='Waterline':
                c=rgb('974c50').lerp(rgb('f9cfc6'),.82*q(x,y,13,100,6,3))
            attribute.data[v.index].color=(*c,power)
        m.materials.clear()
        m.materials.append(shader)
        for f in m.polygons:f.material_index=0
    sc.world.use_nodes=True
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.35,.32,.365,1)
    sc.render.engine='CYCLES';sc.cycles.samples=9;sc.cycles.use_denoising=False
def combine():
    global haircol
    haircol=bpy.data.collections.new('Original Hair • toggle')
    sc.collection.children.link(haircol)
    for o in ref.objects:
        if o.type!='MESH' or o.users_collection[0].name.split('.')[0] not in ['02 Silk','03 Chignon','04 Cascade','05 Plum']:continue
        z=bpy.data.objects.new(o.name+' original',o.data)
        haircol.objects.link(z)
        z.matrix_world=o.matrix_world.copy()
def plates(label,hair=False):
    for name,angle in [('side',90),('left',-45),('right',45),('front',0)]:
        if hair:view(label+'_'+name,angle,82,192,960,960,14)
        else:view(label+'_'+name,angle,86,118,960,960,-2)
