"""uv run --no-project python Tools/CharacterSkinRefinement/gallery.py

촬영한 파일을 그대로 참조한다. 로컬 HTML에서 별도 서버와 외부 라이브러리는 필요 없다.
"""

import json
from pathlib import Path
from urllib.parse import quote


ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output/CharacterSkinRefinement"
# 원화의 정면 얼굴 중심과 가로 확대율, 게임 정면 사진의 볼 높이. 모두 표시용 좌표다.
PEOPLE = {
    "Bom": ("봄", "ArtSource/StarMage/00_reference/r002/face.png", 26, 41, 270, .50),
    "Danhong": ("단홍", "ArtSource/RedLancer/00_reference/approved.png", 53, 12, 390, .50),
    "Eunseol": ("은설", "ArtSource/ArcherConcepts/00_reference/r001/colors/silver.png", 26, 41, 330, .57),
    "Cheongun": ("청운", "ArtSource/Cheongun/00_reference/source.png", 26, 56, 210, .49),
    "Geumhwi": ("금휘", "ArtSource/Geumhwi/00_reference/portrait.png", 27, 44, 265, .60),
    "Mukhwa": ("묵화", ".claude/skills/uplayground-character-production/assets/illustration.png", 27, 42, 270, .58),
    "Woryeong": ("월령", "ArtSource/Woryeong/00_reference/portrait.png", 26, 39, 270, .58),
    "Seolhwa": ("설화", "ArtSource/Seolhwa/00_reference/source_face.png", 13.5, 41, 510, .58),
}
SCENES = {
    "0500": "05:00 새벽", "0800": "08:00 아침", "1230": "12:30 한낮",
    "1240": "12:40 민가 실내", "1810": "18:10 노을", "1930": "19:30 초저녁",
    "2250": "22:50 밤", "0000": "00:00 자정", "0300": "03:00 새벽",
    "indoor": "야간 실내", "shade": "건물 그늘", "tree": "나무 아래", "lamp": "등불 재현",
    "back": "강한 역광", "below": "아래에서 비춘 빛", "side": "측면광", "fx": "전투광 재현",
}
VIEWS = {
    "face": "정면", "neck": "턱과 목", "jaw": "턱선 사선 확대", "ear": "귀 뒤와 옆목",
    "eye": "눈과 볼", "lip": "코와 입술", "collar": "쇄골과 어깨", "upper": "상반신",
    "full": "전신", "a-30": "왼쪽 30°", "a30": "오른쪽 30°", "left": "왼쪽 45°",
    "right": "오른쪽 45°", "a-70": "왼쪽 70°", "a70": "오른쪽 70°",
    "profile": "왼쪽 측면", "side": "오른쪽 측면", "low": "올려다보기", "high": "내려다보기",
}
PASSES = [
    "기본 텍스처 UV0", "보정 알베도", "월드 노멀", "정점색", "피부", "얼굴", "홍조", "목 연결 R · 턱 가림 G", "얼굴 SDF",
    "주광", "간접광 SH", "그림자", "추가광", "림라이트 ×10", "저조도", "혈색", "반사광 ×10", "접촉 음영", "최종 색",
]
VIDEOS = {
    "turn": "얼굴 한 바퀴", "arc": "턱과 목 한 바퀴", "pose": "고개 움직임", "light": "광원 한 바퀴",
    "idle": "대기와 호흡", "hurt2": "적의 공격과 피격색", "time": "낮부터 밤까지", "talk": "표정과 입 모양", "zoom": "카메라 접근", "live": "이동과 공격, 회피",
}


def catalogue():
    people = {}
    for key, (name, ref, x, y, scale, cheek) in PEOPLE.items():
        src = "../../" + quote(ref) if (ROOT / ref).is_file() else ""
        people[key] = dict(name=name, ref=src, x=x, y=y, scale=scale, cheek=cheek)
    photos, debug, videos = {}, {}, {}
    for folder in ("before", "after", "debug"):
        for path in sorted((OUT / folder).glob("*")):
            if path.suffix.lower() not in (".jpg", ".jpeg", ".png") or not path.stat().st_size:
                continue
            parts = path.stem.split("_", 2)
            if len(parts) != 3 or parts[0] not in PEOPLE:
                print("분류할 수 없는 사진", path.name)
                continue
            who, scene, view = parts
            src = quote(path.relative_to(OUT).as_posix())
            if folder == "debug":
                debug.setdefault(who, {}).setdefault(scene, {})[view] = src
            else:
                row = photos.setdefault(who, {}).setdefault(scene, {}).setdefault(view, {})
                row[folder] = src
    for path in sorted((OUT / "videos").glob("*.mp4")):
        if not path.stat().st_size:
            continue
        who, _, key = path.stem.partition("_")
        if who not in PEOPLE:
            who, key = "common", path.stem
        videos.setdefault(who, {})[key] = quote(path.relative_to(OUT).as_posix())
    report = "report.html" if (OUT/"report.html").is_file() else "report.md"
    docs = {report: "작업 보고서", "metrics.html": "측정 결과", "mesh.md": "메시 진단"}
    return dict(people=people, photos=photos, debug=debug, videos=videos,
                docs={k: v for k, v in docs.items() if (OUT / k).is_file()},
                scenes=list(SCENES.items()), views=list(VIEWS.items()), films=list(VIDEOS.items()),
                passes=[(f"dbg{n}", label) for n, label in enumerate(PASSES, 1)])


if __name__ == "__main__":
    data = catalogue()
    template = Path(__file__).with_name("gallery.html").read_text(encoding="utf-8")
    payload = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", r"\u003c")
    OUT.mkdir(exist_ok=True, parents=True)
    (OUT / "index.html").write_text(template.replace("__CATALOGUE__", payload), encoding="utf-8")
    rows = [r for person in data["photos"].values() for scene in person.values() for r in scene.values()]
    layers = sum(len(s) for p in data["debug"].values() for s in p.values())
    print(f'인물 {len(data["photos"])}명, 사진 {sum(map(len, rows))}장 중 {sum(len(r)==2 for r in rows)}쌍, '
          f'디버그 {layers}장, 영상 {sum(map(len, data["videos"].values()))}편')
