from math import exp, sin
from pathlib import Path
from random import Random

import bpy


def build(directory):
    name = "CultivatedBed"
    scene = bpy.data.scenes.new(name)
    rng = Random(745)
    vertices = []
    faces = []
    nx, ny = 32, 46
    for j in range(ny + 1):
        for i in range(nx + 1):
            u, v = 2 * i / nx - 1, 2 * j / ny - 1
            x = u * (1.85 - .2 * abs(v)**9 + .045 * sin(v*8+u) + .04 * sin(v*16+u*4)) + rng.uniform(-.026,.026)
            y = v * (2.59 - .19 * abs(u)**8 + .057 * sin(u*9+v) + .027 * sin(u*23+v)) + rng.uniform(-.028,.028)
            edge = min((1-abs(u))*1.85, (1-abs(v))*2.59)
            height = .015 + .003 * sin(x*6+y*4)
            for k, center in enumerate((-1.05, 0, 1.05)):
                center += .034 * sin(y*2.4+k*3) + .015 * sin(y*6+k)
                width = .32 + .04 * sin(y*3+k*2)
                tip = max(0, min(1, (2.38 + .067 * sin(k*4+y) - abs(y))/.30))
                height += tip * (.065 + .008*sin(y*5+k) + .004*sin(y*9-x*5)) * exp(-((x-center)/width)**4)
            height += .003 * sin(y*10+3*x) * sin(x*12-y)
            height = height * min(1, edge/.145) - .024 * max(0, 1-edge/.145)
            vertices.append((x, y, height))
            if i and j:
                a = j*(nx+1)+i
                faces.append((a-nx-2, a-nx-1, a, a-1))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    uv = mesh.uv_layers.new(name="SoilUV")
    for loop in mesh.loops:
        x, y, _ = vertices[loop.vertex_index]
        uv.data[loop.index].uv = (x/2+.95, y/2+1.3)
    for face in mesh.polygons:
        face.use_smooth = True
    mat = bpy.data.materials.new("CultivatedSoil")
    mat.diffuse_color = (.19, .095, .043, 1)
    mesh.materials.append(mat)
    with bpy.context.temp_override(scene=scene, view_layer=scene.view_layers[0]):
        bpy.ops.export_scene.fbx(filepath=str(directory / (name+".fbx")), object_types={"MESH"},
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 bake_anim=False, apply_scale_options="FBX_SCALE_UNITS")
    return obj


if __name__ == "__main__":
    build(Path(__file__).resolve().parent)
