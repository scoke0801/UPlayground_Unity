"""Blender에서 현재 또는 지정한 자세의 옷 정점과 바로 아래 표면 사이 거리를 잰다."""

import argparse
import json
import sys

import bpy
from mathutils.bvhtree import BVHTree


def arguments():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--surface", required=True, help="몸체 또는 안쪽 옷 오브젝트")
    parser.add_argument("--garment", required=True, help="겉옷 오브젝트")
    parser.add_argument("--group", help="겉옷의 검사 영역 정점 그룹. 양수 가중치만 포함")
    parser.add_argument("--frames", type=int, nargs="+", help="생략하면 현재 자세만 측정")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    if args.surface == args.garment:
        parser.error("서로 다른 두 메시를 지정하세요.")
    return args


def mesh_object(name):
    obj = bpy.context.view_layer.objects.get(name)
    if obj is None or obj.type != "MESH":
        raise ValueError(f"현재 뷰 레이어에서 메시를 찾지 못했습니다. {name}")
    return obj


def surface_tree(obj):
    mesh = obj.data
    matrix = obj.matrix_world
    vertices = [matrix @ v.co for v in mesh.vertices]
    # 음수 배율로 반전된 축이 있어도 바깥쪽 법선을 유지한다.
    reverse = matrix.to_3x3().determinant() < 0
    faces = [tuple(reversed(p.vertices)) if reverse else tuple(p.vertices)
             for p in mesh.polygons]
    if not faces:
        raise ValueError(f"{obj.name}에 측정할 면이 없습니다.")
    return BVHTree.FromPolygons(vertices, faces)


def measure(tree, obj, group, scale):
    matrix = obj.matrix_world
    samples = []
    for v in obj.data.vertices:
        if group is not None and not any(g.group == group and g.weight > 0 for g in v.groups):
            continue
        point = matrix @ v.co
        near, normal, face, distance = tree.find_nearest(point)
        if face is None or normal.length_squared == 0:
            raise ValueError(f"{obj.name} 정점 {v.index}에 대응하는 유효한 면이 없습니다.")
        signed = -distance if (point - near).dot(normal) < 0 else distance
        samples.append((signed * scale, v.index, face))
    if not samples:
        raise ValueError("검사 영역에 포함되는 옷 정점이 없습니다.")
    low, high = min(samples), max(samples)
    return {
        "정점수": len(samples),
        "안쪽표본수": sum(s[0] < 0 for s in samples),
        "평균절대거리_mm": round(sum(abs(s[0]) for s in samples) / len(samples), 4),
        "최소_mm": round(low[0], 4), "최소_옷정점": low[1], "최소_기준면": low[2],
        "최대_mm": round(high[0], 4), "최대_옷정점": high[1], "최대_기준면": high[2],
    }


def main():
    args = arguments()
    surface = mesh_object(args.surface)
    garment = mesh_object(args.garment)
    group = None
    if args.group is not None:
        if args.group not in garment.vertex_groups:
            raise ValueError(f"{garment.name}에 정점 그룹 {args.group}이 없습니다.")
        group = garment.vertex_groups[args.group].index

    scene = bpy.context.scene
    original = (scene.frame_current, scene.frame_subframe)
    scale = scene.unit_settings.scale_length * 1000
    try:
        for frame in args.frames or [None]:
            if frame is not None:
                scene.frame_set(frame)
            graph = bpy.context.evaluated_depsgraph_get()
            tree = surface_tree(surface.evaluated_get(graph))
            stats = measure(tree, garment.evaluated_get(graph), group, scale)
            row = {"기준": surface.name, "옷": garment.name, "영역": args.group,
                   "프레임": scene.frame_current_final, **stats}
            print(json.dumps(row, ensure_ascii=False, allow_nan=False), flush=True)
    finally:
        if args.frames:
            scene.frame_set(original[0], subframe=original[1])


if __name__ == "__main__":
    main()
