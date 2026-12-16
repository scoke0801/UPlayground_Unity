# 고밀도 복셀 표면에 타원형 그랩, 팽창, 평활 브러시를 순차 적용한다.
import numpy as np
def sculpt(tag):
    global head
    cage(tag)
    bpy.context.view_layer.objects.active=head
    head.select_set(True)
    head.data.remesh_voxel_size=.00132
    head.data.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    m=head.data
    for f in m.polygons:f.use_smooth=True
    # 국소 그랩 중심과 반경은 원화 픽셀 단위
    def grab(center,radius,delta,sym=True):
        nonlocal pos
        for s in ([1,-1] if sym else [1]):
            mirror=np.array((s,1.,1.))
            dist=np.sum(((pos-center*mirror)/radius)**2,axis=1)
            fade=np.maximum(0,1-dist)
            pos+=(fade**3)[:,None]*delta*mirror
    def coords():
        data=np.empty(len(m.vertices)*3,dtype=np.float32)
        m.vertices.foreach_get('co',data)
        return data.reshape(-1,3)*[500,500,-500]+[0,0,860]
    def commit():
        m.vertices.foreach_set('co',np.ascontiguousarray(((pos-[0,0,860])/[500,500,-500]),dtype=np.float32).ravel())
        m.update()
    pos=coords()
    grab((25,-9,63),(23,39,34),(1.3,-.8,-1.4))
    grab((0,-35,64),(34,23,32),(0,-1.3,.2),False)
    grab((0,37,69),(42,32,42),(0,-2.1,1.1),False)
    grab((32,-13,106),(15,30,21),(-1.62,.12,.5))
    grab((20,-31,108),(16,14,9),(-.15,-1.46,.35))
    grab((24,-19,118),(18,29,14),(-2.1,-.77,.23))
    grab((0,-28,132),(17,22,10),(0,-.17,-1.48),False)
    grab((0,-44,106),(6,8,6),(0,.93,-.59),False)
    grab((0,-39,115),(13,12,7),(0,.35,.28),False)
    grab((0,4,116),(28,21,21),(0,-3.2,2.6),False)
    commit()
    # 복셀 표면의 단차와 입꼬리에 몰린 굴곡을 완화한다.
    bm=bmesh.new();bm.from_mesh(m)
    for i in range(4):
        bmesh.ops.smooth_vert(bm,verts=list(bm.verts),factor=.52,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    mouth=[v for v in bm.verts if abs(v.co.x)<.016 and v.co.y<-.068 and 1.474<v.co.z<1.492]
    for i in range(5):bmesh.ops.smooth_vert(bm,verts=mouth,factor=.39,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.to_mesh(m);bm.free();m.update()
    pos=coords()
    norm=np.empty(len(m.vertices)*3,dtype=np.float32);m.vertices.foreach_get('normal',norm)
    normals=norm.reshape(-1,3)*[1,1,-1]
    for anchor,radii,intensity in [((17,-36,105),(13,13,6),.45),((9,-32,125),(10,14,7),.68),((2,-40,110),(4,7,3),-.25),((18,-36,84),(17,11,6),.52)]:
        dist=np.sum(((np.abs(pos*[1,0,0])+pos*[0,1,1]-anchor)/radii)**2,axis=1)
        pos+=normals*(intensity*np.maximum(0,1-dist)**2)[:,None]
    commit()
    eyes()
    for o in sc.objects:
        if o.type!='MESH' or o==head:continue
        for v in o.data.vertices:
            x,d,y=pt(v.co)
            if o['part'] in ['Limbus','Iris','Pool','Pupil','Glint']:
                x=16.25*copysign(1,x)+(x-16.25*copysign(1,x))*1.09
                d-=.23
                y+=.36
            if o['part']=='Brow':d-=.49;y+=.61
            if o['part']=='Pinna' or o['part']=='Antihelix':x+=copysign(.74,x)
            v.co=world((x,d,y))
        o.data.update()
