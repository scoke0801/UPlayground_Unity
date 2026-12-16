use(toon)
sc.render.engine='CYCLES'
light=next(n for n in toon.node_tree.nodes if n.type=='VECT_MATH')
for nm,deg in [('Front',0),('Rear',180),('Left',90),('Right',-90),('Quarter',45),('Back45',135)]:
    light.inputs[1].default_value=(.47,.55,.69) if deg==180 else (-.45,-.56,.69)
    view(nm,deg,434,920,860,1560,16)
view('FaceFront',0,85,187,840,840)
view('FaceSide',90,88,213,840,840,22)
view('FaceMinus45',-45,88,213,840,840,16)
view('HairFront',0,94,220,840,840,10)
view('HairSide',-90,94,220,840,840,22)
view('HairTop',0,89,239,840,840,20,38)
view('Sleeve',12,257,224,640,780,0,offset=90)
view('Boots',-35,740,292,660,880,0)
view('Hand',-43,410,105,640,720,-10,offset=-166)
view('Skirt',-16,383,372,800,850)
view('Face45',45,88,213,840,840,16)
view('Jacket',-17,223,275,890,800)
view('Jewels',15,331,246,820,820)
light.inputs[1].default_value=(.47,.55,.69)
view('BackLight',0,85,187,640,640)
view('HairBack',180,94,219,840,840,28)
view('Hair',155,97,229,840,840,40)
view('TPS',167,413,930,1280,720,0,.13,True)
light.inputs[1].default_value=(.85,-.48,.2)
view('Relight',0,85,187,640,640)
light.inputs[1].default_value=(-.45,-.56,.69)
wire=bpy.data.materials.new('Topology')
wire.use_nodes=True
nt=wire.node_tree
w=nt.nodes.new('ShaderNodeWireframe');w.use_pixel_size=True;w.inputs[0].default_value=.68
mix=nt.nodes.new('ShaderNodeMixRGB')
mix.inputs[1].default_value=(.9,.79,.77,1);mix.inputs[2].default_value=(.02,.01,.03,1)
nt.links.new(w.outputs[0],mix.inputs[0])
em=nt.nodes.new('ShaderNodeEmission')
nt.links.new(mix.outputs[0],em.inputs[0]);nt.links.new(em.outputs[0],nt.nodes.get('Material Output').inputs[0])
use(wire)
view('Wire',-14,430,922,1152,2048)
view('WireFace',25,87,144,920,920)
sc.render.engine='BLENDER_WORKBENCH'
sh.color_type='SINGLE';sh.single_color=(.78,.7,.63)
view('FaceClay',0,85,187,750,750)
view('FaceClay45',45,88,213,750,750,16)
view('Clay',28,430,925,760,1300)
use(preview)
sh.color_type='TEXTURE'
preview.node_tree.nodes.active=next(n for n in preview.node_tree.nodes if n.type=='TEX_IMAGE')
for label in ['Smile','Sad','Angry','Surprise','A','I','U','E','O','Blink_Right','Blink_Left','BrowUp','BrowDown','Open']:
    for ob in obs:
        if ob.data.shape_keys:
            for k in list(ob.data.shape_keys.key_blocks)[1:]:k.value=float(k.name==label)
    view('Expression_'+label,0,88,153,360,360)
for ob in obs:
    if ob.data.shape_keys:
        for k in list(ob.data.shape_keys.key_blocks)[1:]:k.value=0
use(toon)
sc.render.engine='CYCLES'
