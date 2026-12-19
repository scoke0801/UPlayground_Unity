# 매화 얼굴과 두상 조형 실험

## 현재 상태
**홍매 검객** · [지정 원화](../../ArtSource/Hanbok/FaceLab/Concepts/RedPlum.png)의 그림체로 [전신 4면도](../../ArtSource/Hanbok/FaceLab/Concepts/RedPlumViews.png)를 만들었다. 원화 밖의 치마 길이와 장화는 제안이다. 조형 전에 칼집 각도와 댕기 곡선을 맞춘다. 3D 미반영.

### 이전 시안
[봄매화 반신](../../ArtSource/Hanbok/FaceLab/Concepts/Spring.png)을 바탕으로 [피규어 전신 4면도](../../ArtSource/Hanbok/FaceLab/Concepts/SpringViews.png)를 제작했다. 치마와 꽃신은 새로 제안한 디자인이다. 댕기 방향과 네 시점의 전신을 확인했으며 주름과 자수 위치는 조형 시 맞춰야 한다. 모델 반영 전이다.

**외형 재검토** · 정면 원화를 참조해 [반신 시안 5종](../../ArtSource/Hanbok/FaceLab/Concepts/Compare.html)을 내장 ImageGen으로 제작했다. [생성 프롬프트](../../ArtSource/Hanbok/FaceLab/Concepts/Prompts.md)와 [기존 눈 확대 시안](../../ArtSource/Hanbok/FaceLab/EyeStudy/Target.png)을 보관했다. 외형 선택 전이며 3D와 Unity에는 반영하지 않았다. 아래 검증은 기존 모델의 기술 검사다.

**매화 Dew 50차 · 2026-12-17**. 얼굴과 헤어를 다시 제작했다. Blender 렌더, FBX 왕복, Unity 격리 프리뷰, 압축 해제 후 브라우저 검사를 통과했다. 캐릭터 인상에 대한 최종 미술 인수와 실제 플레이는 **사용자 테스트 대기**다. 기존 게임 프리팹은 교체하지 않았다.

[비교 페이지](../../ArtSource/Hanbok/FaceLab/Dew/Compare.html) · [대표 사진](../../ArtSource/Hanbok/FaceLab/Dew/Portraits.png) · [표정 모음](../../ArtSource/Hanbok/FaceLab/Dew/Feelings.png) · [26차와 50차 비교](../../ArtSource/Hanbok/FaceLab/Dew/Revision.png) · [Unity 전후](../../ArtSource/Hanbok/FaceLab/Dew/UnityRevision.png)

[회전 7초](../../ArtSource/Hanbok/FaceLab/Dew/Orbit.mp4) · [표정과 발음 8초](../../ArtSource/Hanbok/FaceLab/Dew/Expression.mp4) · [Blender 원본](../../ArtSource/Hanbok/FaceLab/Dew/Maehwa.blend) · [FBX](../../ArtSource/Hanbok/FaceLab/Dew/Maehwa.fbx) · 전달 ZIP(2026-12-18 삭제, 내용은 [Dew 폴더](../../ArtSource/Hanbok/FaceLab/Dew/)에 보존) · [재현 절차](../../Tools/Art/Hanbok/FaceLab/Dew.md)

### 26차에서 달라진 인상

[정면 원화](../../ArtSource/Hanbok/References/front_reference.png)와 [측면 원화](../../ArtSource/Hanbok/References/profile_and_details.png)를 바탕으로 [보조 설정화](../../ArtSource/Hanbok/References/Maehwa_FaceGuide.png)를 만들었다. [Astra 6.3 두상 작업 사례](https://note.com/yuu17343294600/n/n91b02d770535)도 참고했다. 비교 사진과 영상은 이 프로젝트의 Pearl 리그를 기반으로 만든 3D 모델을 렌더한 결과다. 구매 캐릭터는 정사영 비교에 사용했다. 구매 원본과 텍스처는 배포 묶음에서 제외했다.

- [정면](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Card_Calm0.png)에서 하관의 바깥쪽과 귓밑 폭을 줄이고 광대 앞면의 볼륨을 남겼다. 눈꺼풀과 흰자·홍채·반사점을 함께 모으고 날카로웠던 눈꼬리와 눈썹 각도를 낮췄다. 보라색 홍채에 금빛 반사광을 넣었다.
- [사선](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Card_Petal22.png)과 [측면](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Card_Calm90.png)에서는 콧대에서 인중, 입술 아래, 턱으로 이어지는 굴곡을 정리했다. 75°에서 반대쪽 가닥이 입술에 닿아 보이지 않도록 옆머리를 귀 쪽으로 감았다. 귓바퀴 뒤의 빈 공간과 목덜미를 채우고 금띠, 꽃술, 뒤 리본을 입체로 다듬었다.
- [눈웃음](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Unity_Joy.png)에서 입 위에 점선이 생기던 외곽선과 눈을 감을 때 턱끝에서 선이 끊기는 현상을 수정했다. 얼굴 안쪽의 불필요한 복사면은 렌더에서 빼고 Unity에서는 FBX의 기본 노멀을 유지한다.

| 측정 위치 | 26차 | 50차 |
|---|---:|---:|
| 볼 앞쪽 폭 | 115.64 mm | 104.56 mm |
| 한쪽 흰자 메시 가로 × 세로 | 36.38 × 20.94 mm | 33.07 × 19.90 mm |
| 위 속눈썹 본체 폭 | 33.25 mm | 30.17 mm |
| 홍채 폭 | 18.36 mm | 17.34 mm |
| 비근에서 코끝까지 깊이 차 | 13.78 mm | 14.87 mm |
| 턱끝 위 8 mm 위치의 전방 거리 | 69.87 mm | 64.19 mm |

[기본 자세 치수](../../ArtSource/Hanbok/FaceLab/Dew/compatibility.json)는 로컬 좌표로 잰다. 볼은 번호 5898 미만의 피부 정점에서 Z 1513±2 mm, Y < −28 mm인 부분의 X 범위다. 눈 부품 크기는 화면에 보이는 면적과 구분한다. 마지막 두 행만 [두상 높이 194 mm 기준 단면](../../ArtSource/Hanbok/FaceLab/Dew/metrics.json)이며 턱의 전방 거리는 리그 원점의 영향을 받는다.

### 제작과 검증

- [조형](../../Tools/Art/Hanbok/FaceLab/dew_portrait.py) · [앞머리](../../Tools/Art/Hanbok/FaceLab/dew_fringe.py) · [쪽머리와 잔머리](../../Tools/Art/Hanbok/FaceLab/dew_hair.py) · [비녀](../../Tools/Art/Hanbok/FaceLab/dew_crown.py) · [채색](../../Tools/Art/Hanbok/FaceLab/dew_paint.py) · [외곽선](../../Tools/Art/Hanbok/FaceLab/dew_ink.py). Pearl의 본 기본 자세와 기존 정점 63,612개의 웨이트를 유지했다. 구강 UV 2,034개 면 코너와 헤어의 세로 UV 33,457개 면 코너를 조정했다. 몸·의상의 정점과 UV는 그대로다.
- [FBX 왕복](../../ArtSource/Hanbok/FaceLab/Dew/roundtrip.json)에서 스킨 4개, 본 63개, 얼굴 키 14개, 치마 키 2개를 확인했다. 전신 150,338삼각형 중 얼굴 29,436개, 헤어와 장식 68,170개다. 키를 포함한 최대 좌표 오차는 0.000985 mm 이내, 선 두께 마스크 오차는 0이었다. 좌우 단면 1,825쌍의 깊이 차는 평균 0.0235 mm, 95백분위 0.0992 mm였다.
- [변형 검사](../../ArtSource/Hanbok/FaceLab/Dew/audit.json)에서 표정 104표본의 피부와 얼굴 부품별 자기 교차, 기본 자세에서 헤어 개별 부품의 자기 교차와 면 뒤집힘, 목덜미에 추가한 가닥·장식과 얼굴 교차는 0건이다. 눈가 리본의 열린 모서리 192개와 다른 가닥·장식 사이의 겹침은 남아 있다. 부품 간 삼각형 중첩 74,483쌍을 개별 부품 자기 교차와 구분해 기록했다.
- [머리·목 39자세](../../ArtSource/Hanbok/FaceLab/Dew/contact.json)와 [표정 240프레임](../../ArtSource/Hanbok/FaceLab/Dew/timeline.json)에서 헤어와 옷, 두피를 제외한 헤어와 몸의 교차가 없었다. 표정 영상의 피부 및 얼굴 부품별 자기 교차도 0건이다. [감은 눈 정면](../../ArtSource/Hanbok/FaceLab/Dew/Dew_ClosedLeft0.png)과 [75°](../../ArtSource/Hanbok/FaceLab/Dew/Dew_ClosedRight75.png) 등 양쪽 시선 6장에서 홍채나 반사점이 새지 않았다.
- Unity 6000.3.21f1 [기본 7장](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Unity.txt) · [표정 12장](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Unity_Keys.txt) · [조명과 원근 6장](../../ArtSource/Hanbok/FaceLab/Dew/Dew_Lighting.txt). Humanoid 유효, 양쪽 눈 본, lilToon 재질 3개, 키 16개의 정점 변화를 확인했다. [전용 FBX](../../Assets/08.Models/Characters/MaehwaDew/Maehwa.fbx)와 [임포트 설정](../../Assets/08.Models/Characters/MaehwaDew/Maehwa.fbx.meta), 재질·텍스처 및 메타를 포함해 15개 파일이 전달본과 일치한다. 세 로그와 모델의 FBX SHA-256은 `ff3c82e2799704bdbf58a1d7be8c73205e77922f14bffe94db4760dc668afc21`이다.
- 45차 중간 영상에서 의상과 장식이 검게 나온 구간은 폐기했다. 50차는 [회전 210프레임](../../ArtSource/Hanbok/FaceLab/Dew/Orbit.json)과 [표정 240프레임](../../ArtSource/Hanbok/FaceLab/Dew/Expression.json)을 따로 렌더했다. 두 영상 모두 1080×1080, 30fps로 인코딩·디코딩했다. 전 프레임의 검사 영역에서 검은 픽셀 비율은 0이었고, 각 포스터는 실제 0프레임과 일치한다.
- 비교 사진·포스터 329장의 경로와 크기를 확인했다. Edge에서 원본과 압축 해제본을 각각 열어 화면 너비 390·940·1280·1380 px, 사진 모음 6종, 비교 모델 4종 × 표시 방식 3종 × 각도 13개, 확대와 단면, 영상 이동 21개와 이전 프레임 순환을 검사했다. 50차 ZIP 안의 파일 767개는 압축 해제 후에도 해시가 일치했다. 하네스 자체 검사 44개도 통과했다.

### 보존과 인계

- 50차 ZIP은 544,422,055바이트다. SHA-256은 `1bf39f472b752b2d6f238f2bac21f6bc76e6d2b8d1005ed83e29a81560701bc3`이다. [26차 ZIP](../../ArtSource/Hanbok/Maehwa_FaceLab_Dew26.zip) 416,289,580바이트와 [26차 사진·단면](../../ArtSource/Hanbok/FaceLab/Dew/Before26/Dew_Hair0.png)도 보존했다. 아트 원본과 모델은 Git 무시 대상이다.
- 이번 시험용 PNG 321장과 영상용 중간 PNG 1,350장, 합계 1,829,425,769바이트를 정리했다. 자동 승인 검토에서 백업·로그가 섞인 임시 폴더 전체 삭제가 거절돼 그 폴더 828,655,039바이트와 시험 모델·검사 JSON 135,012,603바이트는 남겼다. 이전 작업의 임시 자료와 구매 원본은 정리 대상에서 제외했다.

### 사용자 테스트 대기

1. 정면의 볼과 눈 비율, 좌우 45~90°에서의 코와 입술, 턱선, 표정 인상을 검수한다. 영상에서 눈이 닫히는 프레임은 0부터 세어 16·42·96·167·219다.
2. [얼굴](../../Assets/08.Models/Characters/MaehwaDew/Silk_Portrait.mat)과 [헤어](../../Assets/08.Models/Characters/MaehwaDew/Dew_Hair.mat)는 깊이 프라이밍 환경에서 선이 보이도록 불투명 블렌딩과 깊이 쓰기를 유지한 채 렌더 큐 2501을 사용한다. 실제 게임 카메라에서 깊이 기반 효과와 겹침 순서, TPS 거리와 역광에서의 가독성을 확인한다.
3. 달리기·회전·급정지 시 머리와 옷의 접촉, 치마 변형의 음영, 자동 표정·헤어 물리·LOD와 성능은 미검증이다. Player·Addressables 빌드는 실행하지 않았다.

### 이전 Dew 작업

[C++17 단면](../../Tools/Art/Hanbok/FaceLab/dew.cpp) · [Blender 제작](../../Tools/Art/Hanbok/FaceLab/dew.py) · [머리카락](../../Tools/Art/Hanbok/FaceLab/dew_hair.py) · [재질과 노멀](../../Tools/Art/Hanbok/FaceLab/dew_surface.py). Pearl의 본과 키 이름, 기존 정점 웨이트를 유지하고 입 안쪽 벽과 색면만 전용 UV 영역으로 옮겼다. 1차 턱 주름, 2차 발음 시 아랫입술 접힘, 3차 눈 감기 교차, 4차 홍채 우측의 흰 줄, 5~9차 옆머리 빈틈과 눈매, 10차 눈 감기와 미소 조합, 11~13차 감정별 눈꺼풀을 수정했다. 14차에 [앞머리 점선](../../ArtSource/Hanbok/FaceLab/Dew/HairMip.png)을 줄이기 위해 같은 UV와 헤어 슬롯에서 머리카락 색상을 분리했다. 15차에 이마와 눈썹, 홍채와 반사점의 간격을 줄였다. 16~19차에는 어깨와 치마를 뚫던 가닥을 재배치했다. 20차에 관자놀이에서 꺾이던 두 가닥의 폭과 곡률을 조정했고 21차에 눈을 감아도 윗주름의 두께가 남도록 했다.

22차에 [금띠와 뒤꽂이](../../Tools/Art/Hanbok/FaceLab/dew_crown.py)를 손봤다. 여섯 가지 시안에서 금띠를 쪽머리 앞의 작은 매화와 양쪽 비녀까지 잇고 귀 뒤와 목덜미를 따라 머리를 올렸다. 뒤 리본의 금실이 천을 뚫고 가려지던 곳과 자락이 긴 머리에 묻히던 곳을 [후면](../../ArtSource/Hanbok/FaceLab/Dew/Back.png)에서 확인했다. 23차에는 표정 영상 16·42·96·219프레임에서 아랫속눈썹이 접히고 96프레임에서 눈꺼풀 피부가 겹치는 것을 발견했다. 감정에 따라 기울어지는 눈매가 눈을 감을 때도 같은 단면 안에서 함께 움직이도록 하고 아랫속눈썹 끝의 두께를 남겼다.

23차에서 26차로 넘어가며 눈꺼풀·흰자·홍채·반사점과 볼 폭을 줄이고 턱의 돌출, 인중과 코끝을 조정했다. 26차는 위의 별도 ZIP에서 다시 열 수 있다.

## 이전 Pearl

[Pearl 측면 비교](../../ArtSource/Hanbok/FaceLab/Pearl/Compare.html) · [Blender](../../ArtSource/Hanbok/FaceLab/Pearl/Maehwa.blend) · [Unity 모델](../../Assets/08.Models/Characters/MaehwaPearl/Maehwa.fbx) · [전달 ZIP](../../ArtSource/Hanbok/Maehwa_FaceLab_Pearl.zip)

Silk를 보존하고 측면 원화와 기존 레퍼런스 촬영본을 기준으로 코끝과 인중, 입술 아래와 턱의 곡선을 수정했다. 관자놀이의 머리카락을 뒤로 보내 양쪽 측면에서 눈이 드러난다. 입을 벌릴 때 떠 있던 입술 빛점과 입 안쪽 색면의 깊이도 보정했다. Blender에서 동일한 정사영 카메라로 7개 각도와 3개 표시 방식을 비교하고 표정 사진 6장을 남겼다.

저장소 루트에서 [C++ 조형 도구](../../Tools/Art/Hanbok/FaceLab/pearl.cpp)를 C++17로 output/pearl.exe에 빌드한다. Blender 5.2 백그라운드로 [제작 스크립트](../../Tools/Art/Hanbok/FaceLab/pearl.py)를 먼저 인수 없이 실행한 뒤 `-- Silk`로 이전 사진을 만든다. [FBX 재임포트 검사](../../Tools/Art/Hanbok/FaceLab/silk_check.py)는 `-- --pearl`을 준다.

기본 얼굴 피부의 열린 경계와 자기 교차는 0건이다. FBX 재임포트에서 메시 4개, 본 63개, 얼굴 표정 14개와 치마 보정 2개를 확인했다. 머리는 29,436삼각형으로 Silk보다 1,314개 늘었다. UV 누락과 웨이트 합 오류, 퇴화면, 인접 면 방향 오류는 0건이다. 눈가 리본의 열린 모서리 192개는 유지했다.

Unity에 별도 임포트했다. 기존 프리팹은 변경하지 않았다. 당시 보류한 Humanoid 유효성, 재질과 프리뷰는 Dew 제작 중에 [Unity 기록](../../ArtSource/Hanbok/FaceLab/Dew/Pearl_Unity.txt)과 [사진](../../ArtSource/Hanbok/FaceLab/Dew/Pearl_Unity45.png)으로 확인했다. Pearl의 실제 플레이 및 최종 미술 인수는 사용자 테스트 대기다.

## 이전 Silk

[Silk 비교와 표정](../../ArtSource/Hanbok/FaceLab/Silk/Compare.html) · [표정 영상](../../ArtSource/Hanbok/FaceLab/Silk/Portrait.mp4) · [전신 Blender](../../ArtSource/Hanbok/FaceLab/Silk/Maehwa.blend) · [Unity 모델](../../Assets/08.Models/Characters/MaehwaSilk/Maehwa.fbx) · [전달 ZIP](../../ArtSource/Hanbok/Maehwa_FaceLab_Silk.zip)

기존 Arc와 전신을 별도로 보존했다. Silk에서 앞머리를 비대칭 곡선으로 교체하고, 얼굴·눈·헤어의 색상과 음영을 2048² 텍스처에 통합했다. 목 아래의 그늘은 2496² 의상 텍스처에 구웠다. 얼굴과 몸통은 별도 스킨 메시로 겹쳐 연결했다. 눈 회전축을 새 얼굴에 맞추고 홍채에 눈과 머리 본 웨이트를 분배했다. 최초 회전 검수에서 사라졌던 한쪽 홍채를 수정하고 좌우 9도와 상하 7도, 고개 회전에서 다시 확인했다.

Blender 5.2.2에서 저장소 루트 기준으로 [제작](../../Tools/Art/Hanbok/FaceLab/silk.py), [재임포트](../../Tools/Art/Hanbok/FaceLab/silk_check.py), [영상](../../Tools/Art/Hanbok/FaceLab/silk_motion.py)을 각각 백그라운드 `-b -P`로 실행한다. Arc/WithHair.blend와 원래 전신 Maehwa.blend가 필요하다. 비교 페이지는 [Silk.html](../../Tools/Art/Hanbok/FaceLab/Silk.html)을 Compare.html로 복사하고 Arc/WithHair_*.png를 Arc_*.png로 복사한다. Unity 캡처는 별도다.

[메시·치마 검사](../../ArtSource/Hanbok/FaceLab/Silk/audit.json)와 [FBX 재임포트](../../ArtSource/Hanbok/FaceLab/Silk/roundtrip.json)에서 본 63개, 메시 4개, 재질 2개, 삼각형 122,778개, 얼굴 키 14개, 치마 키 2개를 확인했다. UV 누락, 웨이트 합 오류, 퇴화면과 인접 면의 방향 불일치는 0건이다. 눈가 리본의 열린 모서리 192개는 양면 재질을 쓴다. Blender 영상 4초 30fps의 120프레임을 확인하고 그중 8프레임을 추출해 검수했다. Unity Editor에서 Humanoid Avatar의 isHuman과 isValid가 모두 참이고 두 lilToon 재질이 매핑됐다. [정면](../../ArtSource/Hanbok/FaceLab/Silk/Unity0.png) · [사선](../../ArtSource/Hanbok/FaceLab/Silk/Unity45.png) · [후면](../../ArtSource/Hanbok/FaceLab/Silk/Unity180.png)은 PreviewRenderUtility 결과다.

치마 앞뒤의 중앙 주름에 보정 키를 다시 저작했다. Blender에서 기본 자세와 좌우 각 7개 다리 들기, 달리기 자세까지 16개 표본의 다리와 Chima·Facing·Apron 사이 BVH 교차 후보가 0건이었다. 다리 들기에서는 전방 허벅지 회전 20~74도 구간에 해당 방향 SkirtLift 키를 0에서 1까지 선형 적용했고 달리기 표본은 왼쪽에 1을 적용했다. Unity에서 표정과 치마 키를 자동 구동하는 로직은 연결하지 않았다. 기존 플레이어·NPC 프리팹을 교체하지 않았다. 연속 게임 동작과 물리, 실제 TPS 카메라, LOD와 성능은 미검증이다. 최종 미술·플레이 인수는 사용자 테스트 대기다.

Unity 정면과 사선에서 앞머리 가는 결에 밝은 점선이 일부 보인다. 다른 Play 세션과 컴파일이 진행 중이어서 추가 텍스처 필터 재임포트와 실시간 검증을 보류했다. 페이지 이미지 43개 경로, Unity 폴더와 외부 FBX·텍스처 일치, ZIP 68개 파일의 해시를 확인했다. 페이지의 브라우저 배치는 미검증이다.

## 이전 Arc

[Arc 전후 비교](../../ArtSource/Hanbok/FaceLab/Arc/Compare.html) · [헤어 결합](../../ArtSource/Hanbok/FaceLab/Arc/WithHair.blend) · [얼굴 단독](../../ArtSource/Hanbok/FaceLab/Arc/FaceOnly.blend) · [ZIP](../../ArtSource/Hanbok/Maehwa_FaceLab_Arc.zip)

사용자가 지적한 Petal 정면과 양쪽 사선의 찌그러짐을 다시 확인했다. Nenmir와 Bokusei의 얼굴 단면을 두상 높이에 맞춰 측정하고, 매화의 눈 아래와 볼이 과하게 앞으로 나온 부분을 줄였다. 위아래 눈꺼풀 띠의 중앙 단면 정점 9개씩을 평균했다. 아래쪽이 위보다 5.0mm 앞에 있던 상태에서 1.5mm 뒤로 이동한 상태로 바뀌었다. 이마와 턱 외곽을 부분 평활하고 사선에서 홍채를 가리던 앞머리를 올렸다. 옆머리와 눈꼬리가 겹쳐 보이는 각도는 남아 있다.

저장소 루트에서 [C++17 소스](../../Tools/Art/Hanbok/FaceLab/arc.cpp)를 output/arc.exe로 컴파일하고 Blender 5.2.2에서 `-b -P Tools/Art/Hanbok/FaceLab/arc.py`로 [보정 스크립트](../../Tools/Art/Hanbok/FaceLab/arc.py)를 실행한다. Petal 원본 2개가 필요하다. [페이지](../../Tools/Art/Hanbok/FaceLab/Arc.html)는 Arc/Compare.html로 복사한다. Petal의 참조 이미지 16장은 그대로, 기존 얼굴 단독·헤어 결합 8장은 Petal_ 접두어로 복사한다.

에이전트가 결합본 정면·좌우 30°·45°·60°와 측면을 확인했다. 두 파일을 다시 열어 내장 이미지 5개와 헤어 표시를 확인했다. 장면별 오브젝트 256개, 재질 9개다. [두상 검사](../../ArtSource/Hanbok/FaceLab/Arc/audit.json)에서 두상 약 158 × 176 × 195mm, 편집용 16,014삼각형과 세분화 후 64,764삼각형 모두 비다양체·면 방향 오류·퇴화면·자기 교차 후보 0건이다. 페이지 주요 이미지 36개 경로와 ZIP 47개 항목 해시를 확인했다. 브라우저 레이아웃, 부품 간 전체 교차, 표정 변형, 전신·Unity 적용은 미확인이다. 외형은 사용자 검수 대기다.

## 이전 Petal

[Petal 비교 페이지](../../ArtSource/Hanbok/FaceLab/Petal/Compare.html) · [헤어 결합](../../ArtSource/Hanbok/FaceLab/Petal/WithHair.blend) · [얼굴 단독](../../ArtSource/Hanbok/FaceLab/Petal/FaceOnly.blend) · [전달 ZIP](../../ArtSource/Hanbok/Maehwa_FaceLab_Petal.zip)

Blender 5.2.2에서 [아린](../../ArtSource/Hanbok/FaceLab/Petal/Nenmir_WithHair_front.png)과 [라온](../../ArtSource/Hanbok/FaceLab/Petal/Bokusei_WithHair_front.png)의 실제 FBX에 기본 얼굴·헤어 색상과 투명도 맵을 연결해 16장을 촬영했다. 정사영 범위는 각 두상 높이의 1.2배이며 턱끝을 화면 높이 90%에 맞췄다. 구매 모델은 정수리와 뒤통수 일부가 열린 구조다. 원본 메시와 텍스처는 전달본에 포함하지 않았다. Unity의 lilToon 조명과 투명도 표현은 재현하지 않았다.

기존 Bloom C++에서 출발해 A~F 여섯 차례 시안을 촬영한 뒤 전체 구도와 측면을 추가 수정했다. 눈을 위와 바깥으로 옮기고 이마·볼·턱과 코의 깊이를 조정했다. 동공을 줄이고 홍채에 방사형 결을 넣었다. 앞면에 혈색을 칠하고 아래 속눈썹과 옆머리를 추가했다. 사선에서 관자놀이 가닥이 피부로 들어가던 부분과 측면에서 귀 뒤로 피부가 보이던 부분을 보완했다. [기존 정면](../../ArtSource/Hanbok/FaceLab/Petal/BloomCpp_FaceOnly_front.png)과 [수정 정면](../../ArtSource/Hanbok/FaceLab/Petal/FaceOnly_front.png)을 비교하면 눈높이와 홍채 폭이 두 참조에 가까워졌다. 매화의 눈꼬리가 더 뾰족하고 앞머리 덩어리가 굵다. 머리 장식과 묶은 머리는 매화 디자인을 유지했다.

저장소 루트에서 [촬영 스크립트](../../Tools/Art/Hanbok/FaceLab/petal_reference.py)를 Blender 백그라운드로 실행한다. [C++17 소스](../../Tools/Art/Hanbok/FaceLab/petal.cpp)를 MSVC로 output/petal.exe에 빌드한다. [제작 스크립트](../../Tools/Art/Hanbok/FaceLab/petal.py)를 Blender의 `-b -P`로 실행할 때 기존 구도 촬영에는 뒤에 `-- BloomCpp_`를 붙이고 최종본은 추가 인자 없이 실행한다. [전체 구도](../../Tools/Art/Hanbok/FaceLab/petal_portrait.py)를 실행한 뒤 [비교 페이지](../../Tools/Art/Hanbok/FaceLab/Petal.html)를 Petal/Compare.html로 복사한다.

두 파일을 다시 열어 헤어 표시와 내장 이미지 5개를 확인했다. 각 장면에 오브젝트 256개와 재질 9개가 있다. [두상 검사](../../ArtSource/Hanbok/FaceLab/Petal/audit.json)에서 약 164 × 176 × 197mm인 두상의 편집용 16,014삼각형과 세분화 후 64,764삼각형 모두 비다양체·면 방향 오류·퇴화면·자기 교차 후보 0건이다. 에이전트가 4방향 렌더를 확인했다. 페이지 스크립트의 이미지 경로 36개와 ZIP 45개 항목의 해시 일치를 확인했다. 브라우저 레이아웃과 부품 간 교차 전수 검사, 표정 리그·전신 접합·Unity 적용은 미수행이다. 정지 조형의 외형 유사도는 사용자 미술 검수 대기다.

## 이전 Bloom C++

[Bloom C++ 비교](../../ArtSource/Hanbok/FaceLab/BloomCpp/Compare.html) · [헤어 결합](../../ArtSource/Hanbok/FaceLab/BloomCpp/WithHair.blend) · [얼굴 단독](../../ArtSource/Hanbok/FaceLab/BloomCpp/FaceOnly.blend) · [소스 포함 ZIP](../../ArtSource/Hanbok/Maehwa_FaceLab_BloomCpp.zip)

기존 Bloom을 보존한 별도 정지 조형안이다. Blender에서 MB_Nenmir.fbx와 Bokusei.fbx의 Body 기본 자세를 읽고 턱끝에서 두상 높이의 2~35%까지 3% 간격으로 수평 단면을 측정했다. 월드 Y가 두상 높이의 −12%보다 작은 교차점에서 최대 절대 X를 구했다. 높이 14%에서 반폭은 두상 높이 대비 Bloom 21.91%, Nenmir 26.74%, Bokusei 23.91%, 보정본 23.92%다. 원본 얼굴 색상 텍스처의 눈 밑 혈색과 홍채 명암을 참고했다. 구매 메시와 텍스처는 복사하지 않았다.

[C++ 소스](../../Tools/Art/Hanbok/FaceLab/bloom_fit.cpp)는 단면 차이를 완만하게 보간하고 눈매·볼·입꼬리·턱끝을 주변 부품과 함께 이동한다. 저장소 루트에서 MSVC C++17로 output/bloom_fit.exe를 만든 뒤 Blender 5.2.2에서 `-b -P Tools/Art/Hanbok/FaceLab/bloom_cpp.py`로 실행한다. [Blender 스크립트](../../Tools/Art/Hanbok/FaceLab/bloom_cpp.py)가 정점색과 흰자 끝, 입술 반사를 조정하고 기존 Bloom 파일과 렌더를 이용해 [비교 페이지](../../Tools/Art/Hanbok/FaceLab/BloomCpp.html)를 구성한다.

두 파일을 다시 열어 헤어 표시와 내장 이미지 2개를 확인했다. 각 장면에 오브젝트 220개, 재질 4개가 있다. 두상은 약 144 × 174 × 197mm다. [두상 검사](../../ArtSource/Hanbok/FaceLab/BloomCpp/audit.json)에서 편집용 16,014삼각형과 세분화 후 64,764삼각형 모두 비다양체·면 방향 오류·퇴화면·자기 교차 후보 0건이다. 에이전트가 4방향 렌더 8장을 검토하고 페이지의 이미지 경로 16개 및 ZIP 파일 23개의 해시 일치를 확인했다. 측면 눈꼬리의 가는 밝은 경계와 표정은 사용자 미술 검수 대기다. 부품 간 교차 전수 검사, 표정 변형, 전신 접합과 Unity 적용은 미수행이다.

## 이전 Bloom

[Bloom 전후 비교](../../ArtSource/Hanbok/FaceLab/Bloom/Compare.html) · [얼굴](../../ArtSource/Hanbok/FaceLab/Bloom/FaceOnly.blend) · [헤어 결합](../../ArtSource/Hanbok/FaceLab/Bloom/WithHair.blend) · [전달 압축본](../../ArtSource/Hanbok/Maehwa_FaceLab_Bloom.zip)

기존 선정안에서 분리한 Blender 정지 조형 개선본이다. 정면과 양쪽 45도에서 시선과 표정, 측면에서 입술과 턱선을 사용자 검수 대기 중이다. 전신·목 접합, 표정 리그, 신규 UV, Unity 적용 및 플레이는 미수행이다. 아래 기존 선정안의 기록은 원본 기준이다.

### Bloom 제작과 확인

아린과 라온의 PlayerModel 프리팹 메시 GUID로 Nenmir와 Bokusei를 확인했다. 프로젝트 초상과 각 원본의 얼굴 색상 텍스처에서 홍채 상하 명도, 눈 주변과 볼의 혈색 분포를 비교했다. 참조 캐릭터의 메시·텍스처는 가져오지 않았다. 매화의 기존 WithHair에서 턱 아래 경사와 입술 깊이를 조정하고, 눈동자 안쪽에 자주색에서 살구색으로 이어지는 결을 넣었다. 앞머리 그림자는 고정 자세에서 피부 정점에 기록하므로 헤어를 바꾸면 다시 계산해야 한다.

Blender 5.2.2 백그라운드에서 기존 WithHair.blend를 열고 [bloom.py](../../Tools/Art/Hanbok/FaceLab/bloom.py)를 `-P`로 실행하면 [비교 페이지](../../Tools/Art/Hanbok/FaceLab/Bloom.html)와 4방향 렌더를 Bloom 폴더에 생성한다. 기존 Beauty·Matched 이미지가 필요하다. 두 파일을 다시 열어 헤어 표시와 내장 이미지 2개를 확인했다. 에이전트가 정면·좌우 사선·측면을 검토했다. 편집 두상 8,009정점과 세분화 후 32,384정점 모두 비다양체·면 방향 오류·퇴화면·공유 정점 없는 면의 교차 후보 0건이다. [세분화 검사](../../ArtSource/Hanbok/FaceLab/Bloom/audit.json)는 두상만 대상으로 한다. 눈과 피부 등 부품 사이의 교차는 전수 검사하지 않았다.

## 기존 선정안

[같은 각도에서 비교](../../ArtSource/Hanbok/FaceLab/Compare.html) · [선정 얼굴 단독](../../ArtSource/Hanbok/FaceLab/FaceOnly.blend) · [헤어 결합](../../ArtSource/Hanbok/FaceLab/WithHair.blend) · [기존 모델 기록](maehwa.md)

## 결정

세 안 중 C의 볼과 턱, 입술을 선택했다. C는 고밀도 복셀 표면이라 그대로 표정 작업에 사용하기 어렵다. B의 눈과 입 주위 쿼드 구조에 C의 형태를 투영하고 눈꺼풀, 코끝과 입꼬리를 다시 다듬었다. 정면의 차분한 눈매와 45도에서 볼이 턱으로 이어지는 모양을 가장 중요하게 보았다. 실험본은 기존 전신 파일과 별개다.

## 원화와 기존 메시

R01에서 눈 높이 약 95px, 코끝 106px, 입술 118~119px, 턱끝 134px를 기준으로 삼았다. R02에서 윗눈꺼풀 중앙의 낮은 호와 눈꼬리 쪽에 모인 속눈썹, 아래가 밝은 홍채, 눈썹과 눈 사이의 간격을 봤다. R03·R05에서 이마가 눈썹 위로 완만하게 돌아가고 비근에서 코끝까지 짧게 솟은 뒤 윗입술·아랫입술·턱끝이 뒤로 물러나는 흐름을 봤다. 광대와 볼의 앞뒤 깊이, 두상 윗면과 45도 윤곽은 원화에 직접 제시되지 않아 추정했다.

Blender 5.2.2에서 기존 Maehwa.blend의 Face를 읽고 [생성 코드](../../Tools/Art/Hanbok/face.py)와 대조했다. 높이별 반폭과 앞뒤 깊이를 보간하고 72개 점으로 수평 단면을 만든다. 얼굴 앞면에는 가우스 함수로 코·볼·눈확·입술의 깊이를 더한다. 눈과 입 주변을 직사각형으로 덜어내고 타원으로 수렴하는 고리 아홉 개로 채운다. 눈 안쪽은 56각형 두 개, 입 안쪽은 36각형 하나, 양극은 72각형 두 개로 막힌다. 안쪽으로 접히는 눈꺼풀 두께와 눈확을 표현하기 어렵고 흰자와 아랫눈꺼풀의 윤곽이 서로 달랐다. 기존 얼굴 5,139정점 중 연결 모서리 수가 4개가 아닌 정점은 304개다. 이 수치는 오류 개수가 아니다.

## 실제 제작안

| 안 | 두상 정점 | 직접 수행한 작업과 판정 |
|---|---:|---|
| [A](../../ArtSource/Hanbok/FaceLab/A.blend) | 5,139 | 원본의 중립 좌표와 면 연결을 복사하고 코 깊이, 광대, 턱, 눈꼬리 위치를 국소 조정했다. 측면 정수리의 평탄함과 눈 아래의 분리가 남았다. |
| [B](../../ArtSource/Hanbok/FaceLab/B.blend) | 8,009 | 96점 가변 단면으로 두상을 다시 만들었다. 눈꺼풀과 입술을 안쪽으로 접어 흰자와 입이 들어갈 공간을 만들었다. 귀와 눈 부품도 다시 제작했다. 단색 45도에서 입가의 돌출과 코끝의 각이 강했다. |
| [C](../../ArtSource/Hanbok/FaceLab/C.blend) | 81,504 | B 두상을 1.32mm로 복셀 리메시하고 Blender Python에서 그랩·법선 방향 팽창·평활을 순차 적용했다. 손으로 브러시를 움직인 작업은 아니다. 독립 검수도 C를 선정했다. 아래턱의 굴곡과 눈 돌출이 남았다. |
| [선정 후 수정](../../ArtSource/Hanbok/FaceLab/Selected.blend) | 8,009 | C의 표면 변위를 좌우 대칭으로 평균한 뒤 B의 면 흐름에 옮겼다. 눈과 입의 경계는 보호했다. C1에서 올라간 입꼬리, C2에서 눈꼬리 틈, C3에서 눈썹 경사와 코끝을 재검사했다. 최종안에서 눈꼬리를 낮추고 볼의 하단을 채웠다. |

## 검수 범위

각 폴더의 이미지 접두어 Base, A, B, C, Selected는 정사영 0.236m 범위에서 같은 Workbench 조명을 썼다. front, left, right, side는 0°, −45°, +45°, 90°다. clay는 28°, clayFront와 claySide는 정면과 측면이다. wire와 loops는 실제 메시 모서리와 확대도다. 고밀도 C만 Wireframe 모디파이어로 표시했다. Beauty와 Matched는 Cycles의 법선 기반 툰 재질로 렌더했다. Matched는 기존 헤어 및 부착물 168개의 메시 데이터를 그대로 연결했다. Opposite는 반대편 광원 확인용이다. 생성 이미지나 후처리 보정은 없다.

[검사 결과](../../ArtSource/Hanbok/FaceLab/audit.json)에서 선정 두상은 삼각형 환산 16,014개다. 비다양체 모서리, 이웃 면의 방향 불일치, 면적 0에 가까운 면, 공통 정점이 없는 두상 면 사이의 BVH 교차 후보는 각각 0건이다. 눈과 피부 등 별도 부품 사이의 교차까지 전수 검증한 결과는 아니다.

얼굴과 두상의 정지 조형 실험이다. 안구는 스타일에 맞춘 곡면이며 완전한 구형이 아니다. 측면 눈꼬리 접촉, 표정 변형 시 입술·눈꺼풀의 밀착, 목 연결, 신규 UV와 기존 리그·표정 키 이전은 상용 적용 전 추가 작업이 필요하다. 원화와의 최종 미술 일치는 사용자 검수 대기다. Unity 에셋, 의상, 장신구, 기존 헤어는 변경하지 않았다.

## 사용

Blender에서 FaceOnly.blend 또는 WithHair.blend를 열고 F12로 렌더한다. 후자는 Original Hair 컬렉션을 숨기면 두상만 남는다. [실험 실행 파일](../../Tools/Art/Hanbok/FaceLab/build.py)은 기존 프로젝트의 Blender 텍스트 편집기에서 파일로 열어 실행한다. 기존 Maehwa.blend와 base.py, camera.py가 필요하며 동일 경로의 실험 산출물을 갱신한다. ArtSource는 Git 무시 대상이므로 전달 압축본을 함께 보관한다.
