# 매화 · Dew

압축을 풀고 `Dew/Compare.html`을 열면 된다. 모델과 사진을 같은 폴더 구조로 유지한다. 헤어 결합, 얼굴 단독, 클레이를 선택하고 화살표 키로 각도를 바꾼다. 확대 버튼은 원본을 사용한다. 두 영상 아래의 각도 또는 표정 버튼을 누르면 해당 시점에서 멈춘다. −1·+1과 방향키로 한 프레임씩 이동하고 느린 재생은 ½·¼배속을 사용한다. 프레임은 0부터 센다. 정면은 0°, 양옆은 ±90°다. ‘옆얼굴 단면 겹쳐 보기’에서 높이를 움직이면 세 얼굴의 중심선 깊이를 같은 위치에서 비교할 수 있다. 한 장으로 볼 때는 `Dew/Overview.png`, `Dew/Profile.png`, `Dew/Engine.png`를 연다. 위와 아래는 각각 +24°와 −22° 높이에서 방위각 25°로 촬영했다.

## 모델 열기

- `Dew/Maehwa.blend`는 Blender 5.2.2의 편집용 전신이다. `Hanbok` 리그를 사용한다. 얼굴 표정은 `MH_Head`, 치마 보정은 `MH_Wear`에서 조절한다. Blender에서 쓰는 이미지는 내장되어 있다. FBX 옆에는 `Silk_Garment.png`, `Silk_Portrait.png`, `Dew_Hair.png`를 둔다. 기존 옷과 얼굴의 재질 식별자는 그대로다. 앞머리 가닥의 축소 텍스처에 피부색이 섞이지 않게 헤어의 두 번째 재질을 분리했다.
- `Dew/Maehwa.fbx`는 애니메이션 없이 내보낸 기본 자세다. 4개 스킨 메시와 63개 본을 유지한다. 얼굴 14개 키와 치마 2개 키는 사용자가 직접 재생할 수 있다. 실제 게임에서 자동으로 켜지는 로직이나 물리, LOD는 포함하지 않는다.
- `Dew/Unity` 안의 `MaehwaDew` 폴더와 동반 폴더 메타는 프로젝트 `Assets/08.Models/Characters/`용이다. 기존 프로젝트에 이미 같은 GUID가 있으면 중복 복사하지 않는다. Unity 6과 프로젝트의 lilToon 셰이더가 필요하다. 기존 프리팹과 다른 버전은 교체하지 않는다.
- `Dew/Orbit.mp4`는 210프레임 회전, `Dew/Expression.mp4`는 240프레임 표정·시선·고개 회전이다. 두 영상 모두 1080×1080, 30fps다. 머리카락은 기존 본 웨이트로 움직인다. 추가한 목덜미 가닥과 금띠 장식은 머리 본을 따른다. 뒤 리본과 술은 기본 자세의 머리카락 표면에 맞췄다.

## 재현

프로젝트 루트에서 실행한다. 비교용 구매 모델과 Pearl 원본은 기존 로컬 프로젝트에 있어야 한다. 구매 원본과 텍스처는 이 압축에 포함하지 않는다. `Tools/Art/Hanbok/FaceLab/`에 소스를 둔다. 아래 명령의 `blender`는 Blender 5.2.2 실행 경로를 뜻한다. C++17 빌드 스크립트는 Visual Studio 18 Community를 사용한다. Python 후처리에는 numpy, Pillow와 imageio-ffmpeg를 사용한다. 한 장 비교 이미지는 Windows의 맑은 고딕을 사용한다.

```powershell
$lab = 'Tools/Art/Hanbok/FaceLab'
& "$lab/dew_build.cmd"
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew.py" -- Dew
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_check.py"
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_compare.py"
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_contact.py" -- Dew
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_timeline.py"
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_studio.py" -- Nenmir Bokusei Hichi Pearl Dew
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_pose.py" -- Dew
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_motion.py" -- Orbit Expression
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_motion.py" -- Still
python "$lab/dew_video.py" Orbit Expression
python "$lab/dew_metrics.py"
python "$lab/dew_unity.py"
# 다음 세 명령은 Unity 적용과 프리뷰 촬영 후 실행한다.
python "$lab/dew_board.py"
python "$lab/dew_gallery.py"
python "$lab/dew_package.py"
```

`dew.py`는 Pearl의 정점 순서에 의존한다. `dew.cpp`와 `dew.py`에서 단면과 표정을 처리한다. `dew_hair.py`는 머리 묶음과 목덜미 가닥을 만들고 `dew_crown.py`는 금띠·작은 꽃·술·리본을 배치한다. `dew_surface.py`에서 아틀라스와 얼굴 노멀을 처리한다. 다른 모델에는 그대로 사용하지 않는다. 영상은 Blender 원본과 연출 스크립트 해시별로 프레임을 분리해 이어서 렌더링한다. 특정 구간만 다시 만들 때는 `-- Expression --redo=196-221`처럼 0부터 시작하는 구간을 명시한다. 회전과 표정은 기본 자세에서 차례로 계산한다. 정지 사진은 별도 프로세스에서 렌더링한다. `dew_unity.py`는 별도 Unity 묶음을 만든다. 대상 폴더가 없고 Editor가 유휴일 때만 `--apply`로 프로젝트에 복사한다. `dew_preview.cs.txt`는 Unity MCP execute_code에서 실행하는 격리 프리뷰 본문이다. 버전 이름에 Pearl 또는 Dew를 사용한다. `dew_expression.cs.txt`는 격리된 복제본에서 16개 키의 정점 변화와 12개 표정 사진을 기록한다. `dew_light.cs.txt`는 28° 화각의 얼굴과 49° 화각의 후면을 여섯 가지 조건으로 촬영한다. 사용 중인 Editor에서 다른 테스트가 끝나고 유휴 상태일 때 실행한다. `HairMip.png`는 14차 당시 같은 형상으로 헤어 재질만 나누기 전과 후를 비교한 참고 사진이다.

## 검사 범위

`audit.json`은 피부를 분리해 BVH로 비교한다. 표정별 25·50·75·100%와 눈웃음·발음, 눈을 92·100% 감고 감정과 섞는 상황 등 104개 표본을 검사한다. 눈가 양면 리본은 열린 모서리 192개가 있다. 얼굴 장식과 기존·추가 헤어의 개별 부품 자기 교차, 서로 다른 헤어 부품끼리의 중첩을 분리해 기록한다. 닫힌 헤어 부품의 부피 부호, 기본 자세에서 목덜미와 새 장식이 얼굴 메시와 교차하는지도 검사한다. 부품끼리의 모든 접촉과 물리 동작을 검사한 결과는 아니다. `timeline.json`은 표정 영상의 240프레임에서 본·키를 함께 적용하고 피부와 개별 얼굴 부품의 자기 교차, 헤어와 옷, 두피를 제외한 헤어와 몸의 교차를 기록한다. 각 필드에 문제가 발견된 프레임만 남긴다. `contact.json`은 머리와 목을 76 대 24로 회전한 39개 자세에서 옷과 몸의 교차를 검사한다. 두피와 목 내부의 중첩은 따로 집계한다. `roundtrip.json`은 FBX 재임포트, `compatibility.json`은 Pearl과 리그·UV·웨이트 및 좌우 단면 비교다. `metrics.json`은 두상 높이 194mm로 정규화한 값이다. 구매본은 정수리와 후두부가 일부 열린 구조이므로 수치만으로 미술 품질을 판정하지 않는다.

## 확인할 장면

1. 비교 페이지에서 정면과 좌우 45·60·75·90°로 돌린다. 클레이에서 광대가 갑자기 꺼지거나 턱선이 접히는지, 헤어 결합에서 반대쪽 홍채가 콧대 밖으로 보이는지 확인한다.
2. 표정 영상의 눈을 감는 구간과 미소·모음 전환을 천천히 본다. 16·42·96·219프레임에서 눈을 감았을 때의 눈꺼풀 틈, 입꼬리의 접힘, 치아가 입술 앞으로 새는 부분이 없어야 한다. 치아와 혀는 구강 면에 그린 색상이다.
3. Unity 격리 프리뷰의 얼굴·측면·후면을 대조한다. 테스트용 씬에서 적용할 때는 실제 TPS 거리의 회전, 달리기와 급정지, 역광과 낮은 조명에서도 눈매와 앞머리 경계를 확인한다. 문제가 보이면 각도, 표정 키와 값, 영상 시간 또는 화면을 함께 남긴다.

실제 프리팹 교체, 게임 내 자동 표정·치마 보정, 헤어 물리와 LOD 연결, 실기 성능은 이번 결과물의 검증 범위에 포함하지 않았다. 최종 미술과 플레이 검수는 사용자 테스트 대기다.
