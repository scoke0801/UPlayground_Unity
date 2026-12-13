"""회랑과 전투실의 박공·용마루·처마를 한 개의 인스턴싱 메시로 작성한다."""
from math import ceil
from pathlib import Path
import bpy
import bmesh


def build(project):
    project = Path(project)
    dest = project / "Assets/08.Models/Environment/PilgrimVaultHQ"
    textures = project / "Assets/08.Models/Dungeon/Textures"
    win = bpy.context.window
    previous = win.scene
    scene = bpy.data.scenes.new("순례 미궁 슬레이트 지붕")
    win.scene = scene
    try:
        materials = []
        for name, filename in (("PilgrimRoofSlate", "roof_slate.png"), ("PilgrimRoofTimber", "wood_plank.png")):
            m = bpy.data.materials.new(name)
            m.use_nodes = True
            bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            tex = m.node_tree.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(str(textures / filename), check_existing=True)
            m.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
            bsdf.inputs["Roughness"].default_value = .79
            materials.append(m)
        for name, half, peak in (("PilgrimSlatePassage",4.,2.),("PilgrimSlateHall",20.,5.)):
            verts, faces, slots = [], [], []
            def strip(points, y0, y1, slot):
                start = len(verts)
                count = len(points)
                for y in (y0,y1):
                    verts.extend((x,y,z) for x,z in points)
                # 비볼록 단면의 뚜껑은 FBX 내보내기 시 삼각 분할한다.
                newfaces=[tuple(range(start,start+count)),tuple(reversed(range(start+count,start+2*count)))]
                for j in range(count):
                    a, b = start+j, start+(j+1)%count
                    newfaces.append((b,a,a+count,b+count))
                faces.extend(newfaces)
                slots.extend([slot]*len(newfaces))

            def height(d):
                return .24 + (half-d)/half*(peak-.42)
            # 슬레이트 한 켜의 돌출 모서리는 박공 실루엣과 마찬가지로 실제 형상이다.
            courses = ceil(half/.44)
            for sign in (-1,1):
                strip([(sign*half,.13),(0,peak-.28),(0,height(0)-.048),(sign*half,height(half)-.048)],-4,4,0)
                for i in range(courses):
                    d0=half*i/courses
                    d1=half*(i+1)/courses
                    strip([(sign*d0,height(d0)-.052),(sign*d1,height(d1)-.052),
                           (sign*d1,height(d1)),(sign*d0,height(d0)-.043)],-4,4,0)
                # 처마의 이중 덧널과 서까래 단부.
                strip([(sign*half,.03),(sign*(half-.13),.03),(sign*(half-.13),.19),(sign*half,.19)],-4,4,1)
                strip([(sign*(half-.14),.056),(sign*(half-.42),.056),(sign*(half-.42),.12),(sign*(half-.14),.12)],-4,4,1)
                for j in range(10):
                    y=-3.64+j*.80
                    strip([(sign*(half-.035),.004),(sign*(half-.48),.095),(sign*(half-.48),.17),(sign*(half-.035),.11)],y-.06,y+.06,1)
            # 박공판과 기울어진 박공 덧보. 큰 방의 끝면에는 짧은 사선 버팀목을 추가한다.
            for end in (-1,1):
                y0,y1=sorted((end*3.80,end*3.90))
                far=half-.20
                strip([(-far,.04),(far,.04),(0,peak-.29)],y0,y1,1)
                y0,y1=sorted((end*3.89,end*3.98))
                strip([(-far,0),(far,0),(far,.14),(-far,.14)],y0,y1,1)
                for sign in (-1,1):
                    strip([(sign*far,.025),(0,peak-.42),(0,peak-.29),(sign*far,.12)],y0,y1,1)
                    for d in ([half*.46,half*.75] if half>5 else [half*.44]):
                        top=height(d)-.27
                        w=.12
                        strip([(sign*(d-w),.11),(sign*(d+w),.11),(sign*(d+w),top),(sign*(d-w),top)],y0,y1,1)
                strip([(-.13,.12),(.13,.12),(.13,peak-.26),(-.13,peak-.26)],y0,y1,1)
            # 용마루 기와의 모서리를 여러 평면으로 나눠 역광에서도 둥근 윤곽이 남게 한다.
            cap=[(-.23,peak-.245),(-.23,peak-.155),(-.15,peak-.07),(-.065,peak-.014),
                 (0,peak),(.065,peak-.014),(.15,peak-.07),(.23,peak-.155),(.23,peak-.245),(0,peak-.135)]
            for i in range(10):
                strip(cap,-4+.8*i,-4+.8*(i+1)-.012,0)
            mesh=bpy.data.meshes.new(name)
            mesh.from_pydata(verts,[],faces)
            mesh.update()
            for poly,slot in zip(mesh.polygons,slots):
                poly.material_index=slot
            bm=bmesh.new()
            bm.from_mesh(mesh)
            bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
            bmesh.ops.triangulate(bm,faces=list(bm.faces))
            bm.to_mesh(mesh)
            bm.free()
            for m in materials:
                mesh.materials.append(m)
            uv=mesh.uv_layers.new(name="SlateCourses")
            for poly in mesh.polygons:
                n=poly.normal
                for li in poly.loop_indices:
                    x,y,z=mesh.vertices[mesh.loops[li].vertex_index].co
                    if abs(n.y)>.85:
                        uv.data[li].uv=(x/2.8,z/2.8)
                    elif poly.material_index==0 and abs(n.z)>.35:
                        uv.data[li].uv=(y/3.4,(half-abs(x))/half*courses/9.0+.020)
                    else:
                        uv.data[li].uv=(y/2.9,(x if abs(n.z)>.85 else z)/2.9)
            obj=bpy.data.objects.new(name,mesh)
            scene.collection.objects.link(obj)
            for ob in scene.objects:
                ob.select_set(False)
            obj.select_set(True)
            bpy.context.view_layer.objects.active=obj
            bpy.context.view_layer.update()
            mesh.calc_loop_triangles()
            print(name,len(mesh.loop_triangles),obj.dimensions[:])
            bpy.ops.export_scene.fbx(filepath=str(dest/(name+".fbx")),use_selection=True,
                object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
                apply_scale_options="FBX_SCALE_ALL",mesh_smooth_type="FACE",use_tspace=True,
                use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode="STRIP")
        return scene
    finally:
        win.scene=previous
