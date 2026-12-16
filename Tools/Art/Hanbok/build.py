"""Blender 텍스트 편집기에서 이 파일을 열어 실행한다. 저장된 기준본은 G0에 보존한다."""
from pathlib import Path
base=Path(__file__).resolve().parents[3]
exec((base/'Tools/Art/Hanbok/base.py').read_text(encoding='utf8'))
for unit in 'face hair body costume camera shells rig iris finish export'.split():
    part(unit)
    run(unit)
sh.studio_light='paint.sl'
view('Front',0,434,920,860,1560,16)
quality()
save()
export()
for unit in ['roundtrip','audit','plates','movie','poses']:
    run(unit)
