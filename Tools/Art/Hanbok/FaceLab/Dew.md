# 매화 · Dew

압축을 푼 뒤 `Dew/Compare.html`을 연다. 50차 첫 화면에서 정면, 웃는 얼굴, 옆모습을 확인할 수 있다. 사진을 누르면 렌더 원본이 열린다. `Dew/Portraits.png`와 `Dew/Feelings.png`에는 대표 장면을 모았다. `References/Maehwa_FaceGuide.png`는 형태와 색을 잡을 때 참고한 2D 설정화다. 비교 사진과 영상은 3D 모델을 직접 렌더했다.

- **수정 전후**에서 왼쪽이 26차, 오른쪽이 50차다. 헤어 결합, 얼굴 단독, 클레이를 바꾸고 ← → 키로 회전한다. 정면에서 볼과 눈의 비율, 45°에서 광대의 깊이, 75°와 90°에서 콧대·입술·턱끝의 연결을 본다. ‘위에서’와 ‘아래에서’는 방위각 25°에서 각각 24° 내려다보거나 22° 올려다본 사진이다.
- ‘눈과 입 확대’는 1440px 원본을 사용한다. ‘옆얼굴 단면 겹쳐 보기’에서는 같은 높이에서 각 얼굴 중심의 깊이를 비교한다. 구매본을 선택하면 Pearl도 함께 보인다. 한 장 비교는 Blender의 `Dew/Revision.png`와 Unity의 `Dew/UnityRevision.png`를 연다.
- **회전과 표정**의 각도와 감정 버튼은 해당 프레임에서 멈춘다. −1·+1과 방향키로 한 장씩 이동한다. ½·¼배속으로 재생할 수 있다. 두 영상의 포스터는 각 영상의 0프레임이다.

## 모델 열기

- `Dew/Maehwa.blend`는 Blender 5.2.2의 편집용 전신이다. `Hanbok` 리그를 사용한다. 얼굴 표정은 `MH_Head`, 치마 보정은 `MH_Wear`에서 조절한다. Blender에서 쓰는 이미지는 내장되어 있다. FBX 옆에는 `Silk_Garment.png`, `Silk_Portrait.png`, `Dew_Hair.png`를 둔다. 기존 옷과 얼굴의 재질 식별자는 그대로다. 앞머리 가닥의 축소 텍스처에 피부색이 섞이지 않게 헤어의 두 번째 재질을 분리했다.
- `Dew/Maehwa.fbx`는 애니메이션 없이 내보낸 기본 자세다. 4개 스킨 메시와 63개 본을 유지한다. 얼굴 14개 키와 치마 2개 키는 사용자가 직접 재생할 수 있다. 실제 게임에서 자동으로 켜지는 로직이나 물리, LOD는 포함하지 않는다.
- `Dew/Unity` 안의 `MaehwaDew` 폴더와 동반 폴더 메타는 프로젝트 `Assets/08.Models/Characters/`용이다. 기존 프로젝트에 이미 같은 GUID가 있으면 중복 복사하지 않는다. Unity 6과 프로젝트의 lilToon 셰이더가 필요하다. 기존 프리팹과 다른 버전은 교체하지 않는다. 얼굴과 헤어는 lilToon의 외곽선 재질을 쓴다. 해당 프로젝트의 깊이 프라이밍 환경에서 외곽선이 보이도록 두 재질의 렌더 큐를 2501로 맞췄다. 불투명 블렌딩과 깊이 쓰기는 유지한다. 게임 카메라의 깊이 기반 효과와 정렬은 별도 확인이 필요하다. Unity는 FBX의 노멀을 가져오고 블렌드셰이프 노멀 계산은 끈다. 눈 감기나 입 벌리기에서 턱선이 끊어지지 않도록 한 설정이며 치마 키에도 적용된다.
- `Dew/Orbit.mp4`는 210프레임 회전, `Dew/Expression.mp4`는 240프레임 표정·시선·고개 회전이다. 두 영상 모두 1080×1080, 30fps다. 머리카락은 기존 본 웨이트로 움직인다. 추가한 목덜미 가닥과 금띠 장식은 머리 본을 따른다. 뒤 리본과 술은 기본 자세의 머리카락 표면에 맞췄다.
 기존 26차 자료는 `ArtSource/Hanbok/FaceLab/Dew/Before26`에 둔다. 압축본의 `Dew/Before26`에 같은 비교 사진과 단면 데이터가 있다. GPU를 사용하려면 지원되는 환경에서 렌더 명령을 실행할 때만 `$env:DEW_DEVICE='OPTIX'`를 설정한다. 기본은 CPU다.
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
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_portraits.py" -- Dew
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_motion.py" -- Orbit
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_motion.py" -- Expression
blender -b --factory-startup --python-exit-code 1 -P "$lab/dew_motion.py" -- Still
python "$lab/dew_video.py" Orbit Expression
python "$lab/dew_metrics.py"
python "$lab/dew_unity.py"
# 다음 세 명령은 Unity 적용과 프리뷰 촬영 후 실행한다.
python "$lab/dew_board.py"
python "$lab/dew_gallery.py"
python "$lab/dew_package.py"
```

- `dew.cpp`, `dew.py`, `dew_portrait.py`는 Pearl의 정점 순서에 맞춰 두상 단면과 눈·입·눈썹의 표정을 만든다. `dew_compare.py`의 `proportions_mm`에 26차와 같은 위치에서 측정한 볼·눈 치수를 남긴다.
- `dew_hair.py`와 `dew_fringe.py`는 옆머리와 앞머리, 목덜미 가닥을 구성한다. `dew_crown.py`는 꽃과 비녀, 금띠, 술과 리본을 배치한다. 기존 정점의 웨이트는 그대로 둔다. 구강 안쪽의 UV와 헤어 재질 중 앞머리·올림머리의 세로 UV를 조정한다.
- `dew_surface.py`와 `dew_paint.py`는 얼굴 노멀과 피부·눈·머리카락 아틀라스를 만든다. `dew_ink.py`는 Blender 렌더에서만 외곽선용 면을 덧붙인다. `dew_export.py`는 편집본을 저장한 뒤 메모리에서만 정점색을 바꾼다. Unity는 첫 정점색의 R 채널로 선 굵기를 읽는다.
- 영상은 Blender 원본과 연출 소스의 해시별로 프레임을 구분한다. 장시간 렌더 시 의상 재질이 검게 변한 사례가 있어 회전·표정·정지 사진은 각각 새 백그라운드 프로세스에서 렌더한다. `dew_video.py`로 검은 영역과 불연속을 검사하고, 실패한 구간은 `-- Expression --redo=196-221`처럼 0부터 센 양 끝 프레임을 지정해 다시 렌더한다.
- `dew_unity.py`는 별도 Unity 묶음을 만든다. 대상 폴더가 없고 Editor가 유휴일 때만 `--apply`로 프로젝트에 복사한다. `dew_preview.cs.txt`는 Unity MCP execute_code에서 실행하는 격리 프리뷰 본문이다. 버전 이름에 Pearl 또는 Dew를 사용한다. `dew_expression.cs.txt`는 격리된 복제본에서 16개 키의 정점 변화와 12개 표정 사진을 기록한다. `dew_light.cs.txt`는 28° 화각의 얼굴과 49° 화각의 후면을 여섯 가지 조건으로 촬영한다. 사용 중인 Editor에서 다른 테스트가 끝나고 유휴 상태일 때 실행한다. `HairMip.png`는 14차 당시 같은 형상으로 헤어 재질만 나누기 전과 후를 비교한 참고 사진이다.

## 검사 범위

`audit.json`은 피부를 분리해 BVH로 비교한다. 표정별 25·50·75·100%와 눈웃음·발음, 눈을 92·100% 감고 감정과 섞는 상황 등 104개 표본을 검사한다. 눈가 양면 리본은 열린 모서리 192개가 있다. 얼굴 장식과 기존·추가 헤어의 개별 부품 자기 교차, 서로 다른 헤어 부품끼리의 중첩을 분리해 기록한다. 닫힌 헤어 부품의 부피 부호, 기본 자세에서 목덜미와 새 장식이 얼굴 메시와 교차하는지도 검사한다. 부품끼리의 모든 접촉과 물리 동작을 검사한 결과는 아니다. `timeline.json`은 표정 영상의 240프레임에서 본·키를 함께 적용하고 피부와 개별 얼굴 부품의 자기 교차, 헤어와 옷, 두피를 제외한 헤어와 몸의 교차를 기록한다. 각 필드에 문제가 발견된 프레임만 남긴다. `contact.json`은 머리와 목을 76 대 24로 회전한 39개 자세에서 옷과 몸의 교차를 검사한다. 두피와 목 내부의 중첩은 따로 집계한다. `roundtrip.json`은 FBX 재임포트, `compatibility.json`은 Pearl과 리그·UV·웨이트 및 좌우 단면 비교다. `metrics.json`은 두상 높이 194mm로 정규화한 값이다. 구매본은 정수리와 후두부가 일부 열린 구조이므로 수치만으로 미술 품질을 판정하지 않는다.

## 확인할 장면

1. 비교 페이지에서 정면과 좌우 45·60·75·90°로 돌린다. 클레이에서 광대가 갑자기 꺼지거나 턱선이 접히는지, 헤어 결합에서 반대쪽 홍채가 콧대 밖으로 보이는지 확인한다.
2. 표정 영상의 눈을 감는 구간과 미소·모음 전환을 천천히 본다. 16·42·96·167·219프레임에서 눈을 감았을 때의 눈꺼풀 틈, 입꼬리의 접힘, 치아가 입술 앞으로 새는 부분이 없어야 한다. 치아와 혀는 구강 면에 그린 색상이다.
3. Unity 격리 프리뷰의 얼굴·측면·후면을 대조한다. 테스트용 씬에서 적용할 때는 실제 TPS 거리의 회전, 달리기와 급정지, 역광과 낮은 조명에서도 눈매와 앞머리 경계를 확인한다. 문제가 보이면 각도, 표정 키와 값, 영상 시간 또는 화면을 함께 남긴다.

실제 프리팹 교체, 게임 내 자동 표정·치마 보정, 헤어 물리와 LOD 연결, 실기 성능은 이번 결과물의 검증 범위에 포함하지 않았다. 최종 미술과 플레이 검수는 사용자 테스트 대기다.
