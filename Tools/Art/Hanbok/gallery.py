from pathlib import Path
root=Path(__file__).resolve().parents[3]/'ArtSource/Hanbok'
page=['''<!doctype html><html lang="ko"><meta charset="utf-8"><title>매화 · 조형 검수</title>
<style>body{background:#211c26;color:#f4e0ce;margin:4vw;font:16px/1.65 system-ui}h1{font:42px serif}h2{margin-top:3em}section{display:grid;grid-template-columns:repeat(3,1fr);gap:1em}figure{margin:0}img,video{width:100%;height:42vw;max-height:780px;object-fit:contain;background:#322b37}a{color:#eabe9b}figcaption{padding:.5em 0}.face img{height:29vw} @media(max-width:700px){section{grid-template-columns:1fr}img,.face img{height:auto}}</style>
<h1>매화 · 한국풍 복식 캐릭터</h1><p>Blender 5.2.2 · Cycles / Workbench · 이미지를 누르면 원본 크기로 열립니다. 원화는 카메라와 자세가 다른 참고 자료입니다.</p>
<a href="Maehwa.blend">편집 원본</a>　<a href="Maehwa.fbx">FBX</a>　<a href="Maehwa.glb">GLB</a>　<a href="Maehwa_LOD1.fbx">LOD1</a>''']
def panel(title,items,face=False):
    page.append('<h2>'+title+'</h2><section class="'+('face' if face else '')+'">')
    for label,path in items:
        if not (root/path).exists():raise FileNotFoundError(path)
        page.append(f'<figure><a href="{path}"><img loading="lazy" src="{path}" alt="{label}"></a><figcaption>{label}</figcaption></figure>')
    page.append('</section>')
for name,title,ref in [('FaceFront','얼굴 정면','front_reference'),('Face45','얼굴 45도','profile_and_details'),('FaceSide','얼굴 측면','profile_and_details'),('Hair','비녀와 묶음머리','back_and_details'),('Front','전신 정면','front_reference'),('Rear','후면','back_and_details'),('Left','옆선','part_breakdown'),('Right','반대편 옆선','profile_and_details'),('Quarter','전신 45도','master_turnaround'),('Clay','단색 조형','front_reference'),('Wire','와이어프레임','front_reference')]:
    panel(title,[('참고 원화','References/'+ref+'.png'),('변경 전','G0/'+name+'.png'),('변경 후',name+'.png')],name.startswith('Face') or name=='Hair')
def plates(title,names):panel(title,[(n,n+'.png') for n in names.split()])
plates('두상과 세부 조형','FaceMinus45 FaceClay FaceClay45 HairFront HairTop HairBack HairSide WireFace Back45')
plates('의상과 손','Jacket Sleeve Hand Skirt Jewels Boots')
plates('정면광 · 측면광 · 역광','FaceFront Relight BackLight')
plates('표정과 시선',' '.join('Expression_'+n for n in 'Smile Angry Sad Surprise BrowUp BrowDown Blink_Left Blink_Right Open A I U E O'.split())+' Gaze')
plates('Blender 수동 자세와 치마 보정 시험',' '.join('Blender_'+n for n in 'Idle Run Sprint Jump Dodge Strike Twist Reach Knee Corrected Explore Combat'.split()))
if (root/'UnityFinal.png').exists():
    plates('Unity Editor · 정지 프리뷰와 동작 표본','UnityFinal UnityLOD1Final '+' '.join('Pose_'+n for n in 'Idle Walk Run Sprint Jump Dodge_V1 Twist ArmsUp Knee Charge_Attack'.split()))
page.append('<h2>회전 프리뷰</h2><video controls loop muted src="Turntable.mp4"></video></html>')
(root/'Compare.html').write_text(''.join(page),encoding='utf8')
