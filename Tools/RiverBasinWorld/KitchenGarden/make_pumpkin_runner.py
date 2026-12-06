from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector


def build(directory):
    scene = bpy.data.scenes.new("PumpkinRunner")
    vertices, faces, slots = [], [], []

    def vertex(point):
        vertices.append(tuple(point))
        return len(vertices)-1

    def face(indices, slot):
        faces.append(indices)
        slots.append(slot)

    def tube(path, radius):
        rings = []
        for i, p in enumerate(path):
            tangent = (path[min(i+1,len(path)-1)] - path[max(i-1,0)]).normalized()
            a = tangent.cross(Vector((0,0,1))).normalized()
            b = tangent.cross(a)
            r = radius * (1 - .42*i/(len(path)-1))
            rings.append([vertex(p+r*(a*cos(t*pi/3)+b*sin(t*pi/3))) for t in range(6)])
        for first, last in zip(rings,rings[1:]):
            for k in range(6):
                n = (k+1)%6
                face((first[k],first[n],last[n],last[k]),1)
        face(tuple(reversed(rings[0])),1)
        face(tuple(rings[-1]),1)

    def leaf(base, angle, length):
        forward = Vector((cos(angle),sin(angle),0))
        side = Vector((-sin(angle),cos(angle),0))
        outline = [(0,0),(-.09,-.30),(.10,-.52),(.22,-.45),(.33,-.64),
                   (.48,-.56),(.54,-.33),(.70,-.42),(.76,-.24),(1,0),
                   (.78,.22),(.71,.39),(.58,.32),(.46,.57),(.33,.61),
                   (.19,.44),(.05,.48),(-.08,.28)]
        def point(x, y, height):
            return vertex(base+length*(forward*x+side*y)+Vector((0,0,height)))

        stations = (0, .035, .095, .18, .27, .39, .49, .59, .74, 1)
        midrib = []
        for x in stations:
            arch = .021*sin(pi*x)-.037*x*x
            midrib.append(point(x, 0, arch+.008*sin(pi*x)))
        for sign in (-1, 1):
            rows = []
            for j in range(1, 9):
                x = stations[j]
                ex, ey = outline[j if sign < 0 else -j]
                row = [midrib[j]]
                for t in (.12, .49, .78, 1):
                    xx = x+(ex-x)*t
                    yy = ey*t
                    arch = .021*sin(pi*xx)-.037*xx*xx-.022*abs(yy)
                    relief = .013 if j in (2,4,7) else -.003
                    lift = relief*sin(pi*t)*sin(pi*x)**.5
                    row.append(point(xx, yy, arch+lift))
                rows.append(row)
            def panel(indices):
                face(tuple(indices if sign>0 else reversed(indices)),0)
            for k in range(4):
                panel((midrib[0],rows[0][k],rows[0][k+1]))
                panel((rows[-1][k],midrib[-1],rows[-1][k+1]))
            for first, last in zip(rows,rows[1:]):
                for k in range(4):
                    panel((first[k],last[k],last[k+1],first[k+1]))

    for branch,(angle,length,bend) in enumerate(((.17,.59,.075),(2.92,.55,-.065),(-1.37,.31,.054))):
        direction = Vector((cos(angle),sin(angle),0))
        side = Vector((-sin(angle),cos(angle),0))
        path = [direction*(length*i/12)+side*bend*sin(pi*i/12)+Vector((0,0,.018+.012*sin(i*.6+branch))) for i in range(13)]
        tube(path,.010)
        for index,node in enumerate((3,7,10) if branch<2 else (4,9)):
            sign = 1 if (index+branch)%2 else -1
            a = angle+sign*(1.07+.14*index)
            base = path[node]
            lift = .13+.045*((node+branch)%3)
            stem = Vector((cos(a)*.075,sin(a)*.075,lift))
            tip = base+stem
            tube([base,base+stem*.48+Vector((0,0,.014)),tip],.006)
            leaf(tip,a,.19+.026*((index+branch)%3))
    root = Vector((-.16,.07,.03))
    tip = root+Vector((-.036,.019,.122))
    tube([root,tip],.005)
    center = vertex(tip)
    inner, rim = [], []
    for i in range(15):
        a = i*2*pi/15
        raised = i%3==1
        r = .044 if raised else .032
        inner.append(vertex(tip+Vector((.015*cos(a),.015*sin(a),.014))))
        rim.append(vertex(tip+Vector((r*cos(a),r*sin(a),.044 if raised else .035))))
    for i in range(15):
        n = (i+1)%15
        face((center,inner[i],inner[n]),2)
        face((inner[i],rim[i],rim[n],inner[n]),2)
    mesh = bpy.data.meshes.new("PumpkinRunner")
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    obj = bpy.data.objects.new("PumpkinRunner",mesh)
    scene.collection.objects.link(obj)
    for name,color in (("PumpkinLeaf",(.105,.245,.065)),("PumpkinStem",(.238,.38,.104)),("PumpkinFlower",(.96,.52,.044))):
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*color,1)
        material.roughness = .87
        material.use_nodes = True
        shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
        shader.inputs["Base Color"].default_value = (*color,1)
        shader.inputs["Roughness"].default_value = .87
        mesh.materials.append(material)
    uv = mesh.uv_layers.new(name="PlantUV")
    for polygon,slot in zip(mesh.polygons,slots):
        polygon.material_index = slot
        polygon.use_smooth = slot in (0,1)
        normal = polygon.normal
        omit = max(range(3),key=lambda k:abs(normal[k]))
        for index in polygon.loop_indices:
            point = vertices[mesh.loops[index].vertex_index]
            uv.data[index].uv = tuple(point[k]+.65 for k in range(3) if k!=omit)
    with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
        bpy.ops.export_scene.fbx(filepath=str(directory/"PumpkinRunner.fbx"),object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,bake_anim=False,apply_scale_options="FBX_SCALE_UNITS")


if __name__ == "__main__":
    build(Path(__file__).resolve().parent)
