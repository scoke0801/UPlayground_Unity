"""Blender 5.2 텍스트 편집기에서 프로젝트의 이 파일을 열고 실행한다."""
from pathlib import Path
import bpy
base=Path(__file__).resolve().parents[4]
previous=bpy.context.window.scene
try:
    exec((base/'Tools/Art/Hanbok/FaceLab/lab.py').read_text(encoding='utf8'))
    trialA('Base',False)
    trialA()
    read('cage')
    read('features')
    cage('B')
    eyes()
    render('B')
    read('sculpt')
    sculpt('C')
    render('C')
    master=head
    for fn in ['refine','polish','look','last','balance','seat']:
        read(fn)
    transfer('C1')
    render('C1',False)
    polish()
    render('C2')
    facepaint()
    plates('Naked')
    combine()
    plates('Hair')
    archive('Portrait')
    plates('Combined',True)
    finish()
finally:
    bpy.context.window.scene=previous
