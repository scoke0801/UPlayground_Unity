"""공중검 지휘 동작의 타이밍 원본. 손과 검의 목표 자세는 Unity의 실장 리그에서 구한다."""
import bpy
import json
from pathlib import Path

bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.fps=60
scene.frame_start=0
scene.frame_end=84
tracks=[]
# 팔은 먼저 들어 올리고, 손가락의 끝마디부터 말아 쥔다. 검을 뻗는 순간 팔꿈치가 늦게 펴진다.
poses={
    "Lift":[(0,0),(8,.07),(21,.8),(29,1),(38,.91),(45,.93),(84,.92)],
    "Curl":[(0,.36),(13,0),(24,.03),(30,.27),(37,1),(43,.93),(84,.94)],
    "Point":[(0,0),(12,.18),(22,.46),(33,.63),(41,.94),(46,1),(51,.99),(84,1)],
    "Draw":[(0,0),(9,.48),(19,1),(32,.86),(44,0),(52,-.04),(59,0),(84,0)],
    "Press":[(0,0),(14,-.12),(28,-.06),(38,.2),(45,1),(49,.83),(65,.18),(84,0)]
}
for name,keys in poses.items():
    obj=bpy.data.objects.new(name,None)
    scene.collection.objects.link(obj)
    for frame,value in keys:
        obj.location.z=value
        obj.keyframe_insert(data_path="location", index=2, frame=frame)
    action=obj.animation_data.action
    action.name="Duel_"+name
    action.use_fake_user=True
    curve=action.layers[0].strips[0].channelbags[0].fcurves[0]
    for key in curve.keyframe_points:
        key.handle_left_type=key.handle_right_type="AUTO_CLAMPED"
    curve.update()
    tracks.append(dict(key=name,values=[round(curve.evaluate(i),5) for i in range(85)]))
Path(__file__).with_suffix(".json").write_text(json.dumps(dict(channels=tracks),indent=1)+"\n",encoding="utf-8")
