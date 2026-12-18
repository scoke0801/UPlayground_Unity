"""같은 카메라로 찍은 원본 전체 프레임을 검수용 한 장에 정렬한다."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
out=Path('ArtSource/Hanbok/FaceLab/Dew')
edition='50차'
previous='Before26/Dew'
before='26차'
bold='C:/Windows/Fonts/malgunbd.ttf'
regular='C:/Windows/Fonts/malgun.ttf'
def font(size,weight=False):
    return ImageFont.truetype(bold if weight else regular,size)
def board(file,versions,shots,title):
    size=520
    gap=14
    x0=48
    width=x0*2+size*len(shots)+gap*(len(shots)-1)
    height=110+(size+75)*len(versions)+36
    sheet=Image.new('RGB',(width,height),'#19171c')
    d=ImageDraw.Draw(sheet)
    d.text((x0,22),title,font=font(40,True),fill='#ffe5d6')
    d.text((width-x0,48),'MAEHWA     /     DEW',font=font(24,True),fill='#eac3b2',anchor='rm')
    d.line((x0,96,width-x0,96),fill='#51454f',width=2)
    for i,(key,name) in enumerate(versions):
        top=110+(size+75)*i
        for j,(f,label) in enumerate(shots):
            x=x0+j*(size+gap)
            if j==0:d.text((x,top+28),name,font=font(29,True),fill='#ffc4ad' if key=='Dew' else '#eee8e7',anchor='lm')
            d.text((x+size,top+29),label,font=font(23),fill='#cfc5ca',anchor='rm')
            with Image.open(out/f'{key}_{f}.png') as src:
                sheet.paste(src.convert('RGB').resize((size,size),Image.Resampling.LANCZOS),(x,top+60))
    sheet.save(out/file)
if __name__=='__main__':
    revision=[(previous,'수정 전 · '+before),('Dew','수정 후 · '+edition)]
    board('Revision.png',revision,
          [('Hair0','정면'),('Hair45','45°'),('Hair75','75°'),('Hair90','90°')],'매화 · 눈매와 옆얼굴')
    board('UnityRevision.png',revision,
          [('Unity0','정면'),('Unity45','45°'),('Unity75','75°'),('Unity90','90°')],'Unity · 같은 카메라와 조명')
    board('Portraits.png',[('Dew','매화 · '+edition)],
          [('Card_Calm0','정면'),('Card_Petal22','미소'),('Card_Calm90','측면')],'매화 · 꽃비녀')
    board('Feelings.png',[('Dew','매화 · '+edition)],
          [('Card_Kind18','미소'),('Card_Joy20','눈웃음'),('Card_Sad-24','슬픔'),('Card_Frown30','분노')],'매화 · 표정')
    both=[('Pearl','Pearl'),('Dew','Dew')]
    board('Overview.png',both,[('Hair0','정면'),('Hair45','45°'),('Clay75','75° 클레이'),('Hair90','90°')],'매화의 눈매와 옆얼굴')
    board('Profile.png',[('Nenmir','아린 · Nenmir'),('Bokusei','라온 · Bokusei')]+both,
        [('Clay0','정면'),('Clay45','45°'),('Clay75','75°'),('Clay90','90°')],'얼굴 조형 비교')
    board('Engine.png',both,[('Unity0','정면'),('Unity45','45°'),('Unity90','90°'),('Unity180','뒷모습')],'Unity · lilToon')
