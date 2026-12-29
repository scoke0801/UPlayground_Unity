import bpy
import numpy as np
import sys, json, hashlib, math, platform
from pathlib import Path
from mathutils import Vector, Matrix
from bpy_extras.object_utils import world_to_camera_view

sys.path.insert(0, str(Path(__file__).parent))
from views import views, passes

root = Path(sys.argv[-1]).resolve()


def read(name):
    return json.loads((root / name).read_text(encoding="utf-8-sig"))


def save(name, data):
    (root / name).write_text(
        json.dumps(data, ensure_ascii=False, indent=2, allow_nan=False), encoding="utf8"
    )


def digest(data):
    return hashlib.sha256(data).hexdigest()


def array(collection, key, size, dtype=np.float32):
    a = np.empty(len(collection) * size, dtype)
    collection.foreach_get(key, a)
    return a.reshape((-1, size))


scene = bpy.context.scene
source = Path(bpy.data.filepath)
objects = scene.objects
c = read("config.json")
plan = read("changes.json")
gpu = []
prefs = bpy.context.preferences.addons.get("cycles")
if prefs:
    p = prefs.preferences
    for api in ("OPTIX", "CUDA", "HIP", "METAL", "ONEAPI"):
        try:
            p.compute_device_type = api
            p.refresh_devices()
            gpu = [d.name for d in p.devices if d.type == api]
            if gpu:
                for d in p.devices:
                    d.use = d.type == api
                break
        except (TypeError, ValueError, RuntimeError):
            continue


def edit(op):
    o = objects[op["object"]]
    if c.get("protected", {}).get(o.name) == "all":
        raise ValueError("보호 오브젝트 " + o.name)
    if o.data.users != 1 or o.library or o.data.library:
        raise ValueError("공유 또는 링크 메시")
    mesh = o.data
    pos = array(mesh.vertices, "co", 3)
    weights = np.ones(len(pos))

    def group(name):
        i = o.vertex_groups[name].index
        return np.array(
            [
                next((g.weight for g in v.groups if g.group == i), 0.0)
                for v in mesh.vertices
            ]
        )

    if "group" in op:
        weights *= group(op["group"])
    if "indices" in op:
        weights *= np.isin(np.arange(len(pos)), op["indices"])
    if not any(k in op for k in ("center", "group", "indices")):
        raise ValueError("국소 범위 필요")
    delta = np.zeros_like(pos)
    for sign in [1, -1] if op.get("mirror") else [1]:
        w = weights.copy()
        axis = np.array([sign, 1, 1])
        if "center" in op:
            dist = np.linalg.norm(
                (pos - axis * op["center"]) / np.asarray(op["radius"]), axis=1
            )
            fade = np.clip(1 - dist, 0, 1)
            w *= fade**2 * (3 - 2 * fade)
        change = w[:, None] * axis * op["delta"]
        strongest = np.linalg.norm(change, axis=1) > np.linalg.norm(delta, axis=1)
        delta[strongest] = change[strongest]
    for name in op.get("protect", []):
        delta[group(name) > 0] = 0
    delta[op.get("locked", [])] = 0
    delta[c.get("protected", {}).get(o.name, [])] = 0
    if not np.isfinite(delta).all() or not np.any(delta):
        raise ValueError("유효한 이동 없음")
    mesh.vertices.foreach_set("co", (pos + delta).ravel())
    if mesh.shape_keys:
        for k in mesh.shape_keys.key_blocks:
            k.data.foreach_set("co", (array(k.data, "co", 3) + delta).ravel())
    mesh.update()
    return np.flatnonzero(np.linalg.norm(delta, axis=1)).tolist()


def inspect():
    info = dict(
        blender=bpy.app.version_string,
        binary=bpy.app.binary_path,
        python=platform.python_version(),
        mcp=c["mcp"],
        file=str(source),
        backups=[str(f) for f in source.parent.glob("*.blend*")],
        scene=scene.name,
        engine=scene.render.engine,
        frame=scene.frame_current,
        gpu=gpu,
        unit=scene.unit_settings.system,
        scale=scene.unit_settings.scale_length,
        up="+Z",
        front=c["front"],
        camera=getattr(scene.camera, "name", None),
        collections={g.name: list(g.children.keys()) for g in bpy.data.collections},
        images={
            i.name: [i.filepath, bool(i.packed_file), list(i.size)]
            for i in bpy.data.images
        },
        dependencies=list(bpy.utils.blend_paths(absolute=True, packed=False)),
        objects={},
    )
    coords = {}
    for o in objects:
        m = o.data
        row = info["objects"][o.name] = dict(
            type=o.type,
            dimensions=list(o.dimensions),
            hidden=o.hide_render,
            matrix=[list(v) for v in o.matrix_world],
            parent=getattr(o.parent, "name", None),
            collections=[g.name for g in o.users_collection],
            modifiers=[
                (x.name, x.type, getattr(getattr(x, "object", None), "name", None))
                for x in o.modifiers
            ],
        )
        if o.type == "LIGHT":
            row.update(energy=m.energy, color=list(m.color), kind=m.type)
        if o.type == "CAMERA":
            row.update(
                lens=m.lens, sensor=m.sensor_width, fit=m.sensor_fit, kind=m.type
            )
        if o.type == "ARMATURE":
            row["bones"] = {
                b.name: [
                    getattr(b.parent, "name", None),
                    *b.head_local,
                    *b.tail_local,
                    b.use_deform,
                ]
                for b in m.bones
            }
        if o.type != "MESH":
            continue
        pos = array(m.vertices, "co", 3)
        if not np.isfinite(pos).all() or np.any(abs(pos) > 1e7):
            raise ValueError(o.name + " 좌표 손상")
        coords[o.name] = pos
        edges = array(m.edges, "vertices", 2, np.int32)
        loops = array(m.loops, "vertex_index", 1, np.int32)
        topo = digest(
            edges.tobytes()
            + loops.tobytes()
            + array(m.polygons, "loop_start", 1, np.int32).tobytes()
        )
        count = np.bincount(
            array(m.loops, "edge_index", 1, np.int32).ravel(), minlength=len(edges)
        )
        normal = array(m.vertices, "normal", 3)
        bend = np.linalg.norm(normal[edges[:, 0]] - normal[edges[:, 1]], axis=1)
        weights = hashlib.sha256()
        empty = over = 0
        for v in m.vertices:
            groups = [(g.group, g.weight) for g in v.groups if g.weight > 0]
            empty += not groups
            over += len(groups) > 4
            weights.update(str(groups).encode())
        keys = {}
        if m.shape_keys:
            for k in m.shape_keys.key_blocks:
                diff = array(k.data, "co", 3) - pos
                if not np.isfinite(diff).all():
                    raise ValueError(k.name)
                keys[k.name] = [
                    len(diff),
                    k.value,
                    round(float(np.linalg.norm(diff)), 5),
                ]
        tangent = None
        if m.uv_layers and len(m.polygons):
            try:
                m.calc_tangents()
                tangent = bool(np.isfinite(array(m.loops, "tangent", 3)).all())
                m.free_tangents()
            except RuntimeError:
                tangent = False
        row.update(
            vertices=len(pos),
            faces=len(m.polygons),
            triangles=len(m.loop_triangles),
            topology=topo,
            boundary=int(sum(count == 1)),
            nonmanifold=int(sum(count > 2)),
            loose=int(sum(count == 0)),
            zero=int(sum(array(m.polygons, "area", 1).ravel() < 1e-14)),
            bend=np.percentile(bend, [50, 95, 100]).tolist() if len(bend) else [],
            uv={u.name: digest(array(u.data, "uv", 2)) for u in m.uv_layers},
            tangent=tangent,
            materials=[s.name for s in o.material_slots],
            slots=digest(array(m.polygons, "material_index", 1, np.int32)),
            colors=list(m.color_attributes.keys()),
            custom=m.has_custom_normals,
            keys=keys,
            groups=list(o.vertex_groups.keys()),
            weights=weights.hexdigest(),
            unweighted=empty,
            over4=over,
        )
    np.savez_compressed(root / "vertices.npz", **coords)
    save("scene.json", info)


def snapshot():
    if bpy.data.libraries:
        raise ValueError("외부 라이브러리 포함, 먼저 독립 사본으로 수집")
    bpy.ops.file.pack_all()
    missing = [
        i.name
        for i in bpy.data.images
        if i.source in ("FILE", "TILED", "MOVIE", "SEQUENCE")
        and i.filepath
        and not i.packed_file
        and i.users
    ]
    external = [
        str(p)
        for p in bpy.utils.blend_paths(absolute=True, packed=False)
        if Path(p).is_file() and Path(p).resolve() != source.resolve()
    ]
    if external:
        raise ValueError("별도 보존 필요 " + str(external[:5]))
    if missing:
        raise ValueError("미보존 이미지 " + str(missing))
    dest = root / "scene.blend"
    if dest.exists() or bpy.ops.wm.save_as_mainfile(
        filepath=str(dest), copy=True, relative_remap=True
    ) != {"FINISHED"}:
        raise RuntimeError("저장 실패")


def shader(mode, original, region, dist):
    mat = (
        original.copy()
        if original and mode in ("unlit", "toon")
        else bpy.data.materials.new(mode)
    )
    mat.use_nodes = True
    tree = mat.node_tree

    def node(kind):
        return tree.nodes.new("ShaderNode" + kind)

    def put(socket, value):
        if isinstance(value, bpy.types.NodeSocket):
            tree.links.new(value, socket)
        else:
            socket.default_value = value

    def op(action, a, b):
        n = node("Math")
        n.operation = action
        put(n.inputs[0], a)
        put(n.inputs[1], b)
        return n.outputs[0]

    bsdf = next((n for n in tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    base = original.diffuse_color[:] if original else (0.65, 0.65, 0.65, 1)
    active = next(
        (n for n in tree.nodes if n.type == "OUTPUT_MATERIAL" and n.is_active_output),
        None,
    )
    if active and active.inputs[0].links:
        direct = active.inputs[0].links[0].from_node
        if direct.type in ("BSDF_DIFFUSE", "EMISSION", "BSDF_PRINCIPLED"):
            bsdf = direct
    if (
        bsdf
        and original
        and original.use_nodes
        and ("Base Color" in bsdf.inputs or "Color" in bsdf.inputs)
    ):
        socket = bsdf.inputs.get("Base Color") or bsdf.inputs["Color"]
        base = socket.links[0].from_socket if socket.links else socket.default_value[:]
    geom = node("NewGeometry")
    color = (1, 1, 1, 1)
    if mode == "id":
        color = palette.get(region, (0, 0, 0, 1))
    elif mode in c["regions"]:
        color = (1, 1, 1, 1) if region == mode else (0, 0, 0, 1)
    elif mode == "depth":
        color = op(
            "ADD",
            0.5,
            op(
                "DIVIDE",
                op("SUBTRACT", node("CameraData").outputs["View Z Depth"], dist),
                c["span"],
            ),
        )
    elif mode == "wire":
        n = node("Wireframe")
        n.use_pixel_size = True
        n.inputs[0].default_value = 0.8
        color = op("SUBTRACT", 1, n.outputs[0])
    elif mode == "unlit":
        color = base
    else:
        normal = geom.outputs["Normal"]
        if mode == "normal":
            n = node("VectorMath")
            n.operation = "MULTIPLY_ADD"
            put(n.inputs[0], normal)
            for i in (1, 2):
                put(n.inputs[i], (0.5,) * 3)
            color = n.outputs[0]
        else:
            n = node("VectorMath")
            n.operation = "DOT_PRODUCT"
            put(n.inputs[0], normal)
            put(n.inputs[1], Vector(c.get("light", [-0.45, -0.65, 0.62])).normalized())
            light = op("MAXIMUM", 0, n.outputs["Value"])
            color = op("ADD", 0.12, op("MULTIPLY", light, 0.74))
            if mode == "toon":
                ramp = op(
                    "ADD", 0.55, op("MULTIPLY", 0.45, op("GREATER_THAN", light, 0.28))
                )
                mix = node("MixRGB")
                mix.blend_type = "MULTIPLY"
                for i, x in enumerate([1, base, ramp]):
                    put(mix.inputs[i], x)
                color = mix.outputs[0]
    emit = node("Emission")
    put(emit.inputs[0], color)
    out = node("OutputMaterial")
    out.is_active_output = True
    put(out.inputs["Surface"], emit.outputs[0])
    return mat


palette = {
    name: [*[(i * j % 251) / 250 for j in (71, 127, 193)], 1]
    for i, name in enumerate(c["regions"], 1)
}


def render():
    s = bpy.data.scenes.new("Validation")
    s.render.engine = "CYCLES"
    s.render.use_persistent_data = True
    s.cycles.samples = c["samples"]
    s.cycles.use_denoising = False
    s.cycles.device = "GPU" if gpu and c["gpu"] else "CPU"
    s.render.film_transparent = True
    s.render.image_settings.file_format = "PNG"
    s.render.image_settings.color_mode = "RGBA"
    s.render.resolution_percentage = 100
    s.view_settings.view_transform = "Standard"
    cam = bpy.data.objects.new("Orbit", bpy.data.cameras.new("Orbit"))
    s.collection.objects.link(cam)
    s.camera = cam
    space = bpy.data.objects.new("ReviewSpace", None)
    s.collection.objects.link(space)
    cam.data.clip_start = 0.001
    front = Vector(c["front"]).normalized()
    if abs(front.z) > 0.0001 or front.length < 0.9:
        raise ValueError("수평 정면 축 필요")
    shots = list(views(c))
    path = root / "renders"
    path.mkdir(exist_ok=True)
    save("cameras.json", shots)
    save("palette.json", palette)
    marks = {}
    for expr in [None, *c["expressions"]]:
        subset = [v for v in shots if v["expression"] == expr]
        if not subset:
            continue
        changes = []
        for obj, keys in c["expressions"].get(expr, {}).items():
            for k, value in keys.items():
                block = objects[obj].data.shape_keys.key_blocks[k]
                changes.append((block, block.value))
                block.value = value
        bpy.context.view_layer.update()
        graph = bpy.context.evaluated_depsgraph_get()
        copies = {}
        for o in objects:
            if o.type not in {"MESH", "CURVE", "SURFACE", "FONT"} or (
                o.name not in c["objects"] if c["objects"] else o.hide_render
            ):
                continue
            ev = o.evaluated_get(graph)
            mesh = bpy.data.meshes.new_from_object(ev, depsgraph=graph)
            clone = bpy.data.objects.new("Review", mesh)
            # 안와의 비균일 배율과 안구 회전이 만드는 전단을 보존한다.
            # 항등 부모의 역행렬 슬롯에 평가 행렬을 넣으면 위치·회전·배율로 재분해되지 않는다.
            clone.parent = space
            clone.matrix_parent_inverse = ev.matrix_world
            s.collection.objects.link(clone)
            if not len(mesh.materials):
                mesh.materials.append(None)
            copies[o.name] = (
                clone,
                [slot.material for slot in ev.material_slots] or [None],
            )
        if not copies or set(c["objects"]) - copies.keys():
            raise ValueError("촬영 대상 확인")
        s.view_layers[0].update()
        if c.get("scalp") and expr is None:
            from mathutils.bvhtree import BVHTree

            def world(obj):
                return [obj.matrix_world @ p.co for p in obj.data.vertices]

            scalp = copies[c["scalp"]][0]
            tree = BVHTree.FromPolygons(
                world(scalp), [p.vertices[:] for p in scalp.data.polygons]
            )
            save(
                "hair.json",
                {
                    n: np.percentile(
                        [tree.find_nearest(v)[3] for v in world(copies[n][0])],
                        [5, 50, 95],
                    ).tolist()
                    for n in c["hair"]
                },
            )
        for mode in sorted(passes(c), key=lambda x: x == "geometric"):
            last = None
            for v in subset:
                dest = path / (v["name"] + "_" + mode + ".png")
                d = v["distance"]
                if last is None or (mode == "depth" and last != d):
                    for name, (obj, mats) in copies.items():
                        mesh = obj.data
                        if mode == "geometric":
                            if "custom_normal" in mesh.attributes:
                                mesh.attributes.remove(mesh.attributes["custom_normal"])
                            mesh.polygons.foreach_set(
                                "use_smooth", np.zeros(len(mesh.polygons), bool)
                            )
                        for i, original in enumerate(mats):
                            region = next(
                                (
                                    k
                                    for k, items in c["regions"].items()
                                    if name in items
                                    or (original and "mat:" + original.name in items)
                                ),
                                None,
                            )
                            mesh.materials[i] = shader(mode, original, region, d)
                    last = d
                t = Vector(v["center"])
                a, e = map(math.radians, [v["yaw"], v["pitch"]])
                cam.location = t + d * (
                    (Matrix.Rotation(a, 3, "Z") @ front) * math.cos(e)
                    + Vector((0, 0, math.sin(e)))
                )
                cam.rotation_euler = (
                    (t - cam.location).to_track_quat("-Z", "Y").to_euler()
                )
                cam.data.type = v["projection"]
                cam.data.sensor_fit = v["fit"]
                cam.data.sensor_height = v["sensor"]
                cam.data.lens = v["lens"] = v["sensor"] / (
                    2 * math.tan(math.radians(v["fov"]) / 2)
                )
                cam.data.ortho_scale = v["span"]
                s.render.resolution_x = v["width"]
                s.render.resolution_y = v["height"]
                s.view_layers[0].update()
                v["position"] = list(cam.location)
                points = marks.setdefault(v["name"], {})
                for key, spec in c["landmarks"].items():
                    if v["name"] not in spec["visible"]:
                        continue
                    if "world" in spec:
                        xyz = Vector(spec["world"])
                    else:
                        obj = copies[spec["object"]][0]
                        if "group" in spec:
                            idx = (
                                objects[spec["object"]]
                                .vertex_groups[spec["group"]]
                                .index
                            )
                            verts = [
                                p.co
                                for p in obj.data.vertices
                                if any(
                                    g.group == idx and g.weight > 0 for g in p.groups
                                )
                            ]
                            xyz = obj.matrix_world @ (sum(verts, Vector()) / len(verts))
                        else:
                            xyz = (
                                obj.matrix_world @ obj.data.vertices[spec["vertex"]].co
                            )
                    x, y, z = world_to_camera_view(s, cam, xyz)
                    if z > 0 and 0 <= x <= 1 and 0 <= y <= 1:
                        points[key] = [
                            x * v["width"],
                            (1 - y) * v["height"],
                            spec["confidence"],
                        ]
                if dest.exists():
                    continue
                s.view_settings.view_transform = (
                    "Raw" if mode in ("id", "depth", "normal") else "Standard"
                )
                s.render.image_settings.color_depth = "16" if mode == "depth" else "8"
                if c.get("border"):
                    # 캔버스 크기와 투영을 그대로 유지한 채 국소 영역만 촬영한다.
                    s.render.use_border = True
                    s.render.use_crop_to_border = False
                    (
                        s.render.border_min_x,
                        s.render.border_min_y,
                        s.render.border_max_x,
                        s.render.border_max_y,
                    ) = c["border"]
                s.render.filepath = str(dest)
                for retry in range(2):
                    try:
                        if bpy.ops.render.render(scene=s.name, write_still=True) == {
                            "FINISHED"
                        }:
                            break
                    except RuntimeError:
                        if retry:
                            raise
                        s.cycles.device = "CPU"
                if not dest.exists():
                    raise RuntimeError(str(dest))
        for obj, _ in copies.values():
            bpy.data.objects.remove(obj, do_unlink=True)
        for block, value in changes:
            block.value = value
    save("cameras.json", shots)
    save("projected.json", marks)


if plan.get("ops"):
    changed = {}
    for op in plan["ops"]:
        changed.setdefault(op["object"], []).extend(edit(op))
    bpy.context.view_layer.update()
    save("changed.json", changed)
inspect()
if plan.get("inspect"):
    sys.exit(0)
if not plan.get("restore"):
    snapshot()
render()
