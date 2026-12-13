"""풍화된 암릉의 하나로 연결된 표면을 만든다. 검수 후 promote()로 입구 FBX만 바꾼다."""
from pathlib import Path
import json
import math
import os
import bpy
import bmesh
import numpy as np
import openvdb
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT=Path(__file__).resolve().parent


def smooth_union(a,b,r):
    h=np.maximum(r-np.abs(a-b),0)/r
    return np.minimum(a,b)-h*h*r*.25


def generate():
    spacing=.075
    origin=np.array([-9.,-6.,-.9])
    axes=[origin[i]+spacing*np.arange(n,dtype=np.float32) for i,n in enumerate((244,165,122))]
    x,y,z=np.meshgrid(*axes,indexing="ij",sparse=True)
    # 같은 편마암 층의 주향을 공유하는 세 암체가 사면 아래로 길게 잠긴다.
    def bedrock(cx,cy,cz,rx,ry,rz,dip,yaw,p):
        dx=x-cx
        dy=y-cy
        a=dx*math.cos(yaw)+dy*math.sin(yaw)
        b=-dx*math.sin(yaw)+dy*math.cos(yaw)
        c=z-cz-dip*a-.08*b
        return ((np.abs(a/rx)**p+np.abs(b/ry)**p+np.abs(c/rz)**p)**(1/p)-1)*min(rx,ry,rz)
    core=bedrock(-.48,.24,2.09,4.89,2.72,2.30,-.19,-.06,3.0)
    left=bedrock(-3.56,.19,1.64,3.93,2.53,2.28,.54,-.16,2.78)
    right=bedrock(3.74,-.22,1.03,3.92,2.57,1.64,-.48,.22,2.85)
    outer=smooth_union(smooth_union(core,left,.52),right,.44)
    # 높은 어깨는 한 장의 폭넓은 상부 암반이다. 끝단은 기울어져 지면으로 들어간다.
    crown=bedrock(-1.71,.72,3.65,3.74,2.38,1.64,-.22,-.18,3.32)
    outer=smooth_union(outer,crown,.29)
    apron=bedrock(-4.9,-.89,.32,2.82,2.59,.94,.27,.35,2.73)
    outer=smooth_union(outer,apron,.29)
    toe=bedrock(4.70,-1.0,.33,2.50,2.18,1.04,-.30,-.21,2.65)
    outer=smooth_union(outer,toe,.33)
    # 자연 절리. 층면마다 노출되는 범위·깊이·주향이 달라 연속된 수평 줄을 피한다.
    warped=z+.21*x+.09*y+.13*np.sin(.83*x+.43*y)+.07*np.cos(1.26*y)
    for level,cx,cy,spread,depth in [(1.43,-3.1,-1.4,3.2,.16),(2.06,2.65,-2.22,2.4,.18),
            (3.21,-.84,-1.52,3.4,.22),(4.25,-2.87,-.86,2.8,.15),(4.78,-1.37,1.45,2.1,.10)]:
        mask=np.exp(-((x-cx)/spread)**2-((y-cy)/2.8)**2)
        dist=warped-level
        outer+=depth*mask*np.exp(-(dist/.078)**2)
    for split,cx in [(-3.8,-3.2),(2.74,2.7)]:
        plane=x-.36*z+.42*y-split+.08*np.sin(1.3*z)
        outer+=.16*np.exp(-(plane/.11)**2)*np.exp(-((x-cx)/1.9)**2)*np.exp(-((y+1.6)/1.7)**2)
    # 작고 넓게 마모된 주름은 실루엣과 입구 모두에 끊김 없이 연결된다.
    wave=.062*np.sin(1.61*x+.92*y+.51*z)*np.cos(1.25*y-.71*z)
    wave+=.036*np.cos(2.9*x-.43*y+.88*z)*np.sin(1.72*z+.31*x)
    wave+=.018*np.sin(5.11*x+2.05*z)*np.cos(4.02*y+.73*z)
    outer+=wave
    center=.10*np.sin(.88*y)-.08+.14*np.maximum(z-1,0)
    width=1.94+.17*np.cos(.91*y)+.12*np.sin(1.37*z+.37*y)
    height=3.41+.12*np.sin(1.03*y)-.15*x+.09*np.cos(1.7*x+.48*y)
    opening=((np.abs((x-center)/width)**2.38+np.abs((z-.10)/height)**2.38)**(1/2.38)-1)*1.92
    opening+=.48*wave
    field=np.maximum(np.maximum(outer,-opening),-.19-z)
    grid=openvdb.FloatGrid(background=1.)
    grid.copyFromArray(np.ascontiguousarray(np.clip(field,-1,1),dtype=np.float32))
    vertices,triangles,quads=grid.convertToPolygons(0.,.095)
    vertices=vertices*spacing+origin
    mesh=bpy.data.meshes.new("WeatheredGneiss")
    mesh.from_pydata(vertices.tolist(),[],triangles.tolist()+quads.tolist())
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(mesh);bm.free()
    mesh.update()
    mesh.shade_smooth()
    mesh.set_sharp_from_angle(angle=math.radians(43))
    uv=mesh.uv_layers.new(name="SurfaceUV")
    # 넓은 암반에서 석리 무늬가 면마다 회전하지 않도록 동일 투영 축을 쓴다.
    for f in mesh.polygons:
        axis=max(range(3),key=lambda i:abs(f.normal[i]))
        for loop in f.loop_indices:
            a,b,c=mesh.vertices[mesh.loops[loop].vertex_index].co
            if axis==0: u,v=b,c+.12*b
            elif axis==1: u,v=a,c+.19*a
            else: u,v=a,b+.13*a
            uv.data[loop].uv=(u*.27,v*.27)
    return mesh


def run():
    old=bpy.context.window.scene
    sc=bpy.data.scenes.new("LakeWeatheredRidge")
    bpy.context.window.scene=sc
    try:
        ob=bpy.data.objects.new("WeatheredRidgeCandidate",generate())
        sc.collection.objects.link(ob)
        mat=bpy.data.materials.get("LakeLimestone")
        if mat is None:
            raise RuntimeError("LakeLimestone 원본 재질을 먼저 불러오세요.")
        ob.data.materials.append(mat)
        bpy.context.view_layer.objects.active=ob
        ob.select_set(True)
        normal=ob.modifiers.new("RockSurfaceNormals","WEIGHTED_NORMAL");normal.weight=22;normal.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=normal.name)
        me=ob.data;me.calc_loop_triangles();me.calc_tangents()
        bvh=BVHTree.FromPolygons([v.co for v in me.vertices],[list(f.vertices) for f in me.polygons])
        hits=0
        for x in range(-10,11):
            for z in range(1,23):
                hits+=int(bvh.ray_cast(Vector((x*.1,-5,z*.1)),Vector((0,1,0)),11)[0] is not None)
        bm=bmesh.new();bm.from_mesh(me)
        report=dict(tris=len(me.loop_triangles),dims=list(ob.dimensions),open_edges=sum(not e.is_manifold for e in bm.edges),clearance_hits=hits,clearance_rays=462,zero_area=sum(f.area<1e-10 for f in me.polygons))
        bm.free()
        if hits or report["open_edges"] or report["zero_area"]:
            raise ValueError(report)
        other=bpy.data.objects.get("CaveRidge")
        if other: other.name="PreviousLakeRidgeForComparison"
        try:
            ob.name="CaveRidge"
            bpy.ops.export_scene.fbx(filepath=str(ROOT/"Review"/"WeatheredRidgeCandidate.fbx"),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=True,path_mode='RELATIVE',bake_anim=False)
        finally:
            ob.name="WeatheredRidgeCandidate"
            if other: other.name="CaveRidge"
        (ROOT/"Review"/"WeatheredRidgeAudit.json").write_text(json.dumps(report,indent=2),encoding='utf8')
        return sc,ob,report
    finally:
        bpy.context.window.scene=old


def promote():
    os.replace(ROOT/"Review"/"WeatheredRidgeCandidate.fbx",ROOT/"Export"/"CaveRidge.fbx")
