cam=bpy.data.objects.new("Portrait camera",bpy.data.cameras.new("Orthographic"))
sc.collection.objects.link(cam)
sc.camera=cam
sc.render.engine='BLENDER_WORKBENCH'
sh=sc.display.shading
sh.light='STUDIO'
sh.color_type='MATERIAL'
sh.show_specular_highlight=False
sh.show_object_outline=True
sh.object_outline_color=(.025,.012,.021)
sc.display.render_aa='8'
sc.view_settings.view_transform='Standard'
sc.world=bpy.data.worlds.new('Lilac')
sc.world.color=(.34,.31,.35)
sc.render.resolution_percentage=100
def view(name,deg=0,y=85,size=184,w=640,h=640,depth=0,elev=0,persp=False,offset=0):
    a=radians(deg)
    target=world((offset,depth,y))
    cam.location=target+Vector((sin(a),-cos(a),elev))*(4.75 if persp else 4)
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='PERSP' if persp else 'ORTHO'
    cam.data.lens=47
    cam.data.ortho_scale=size*.002
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True,scene=sc.name)
