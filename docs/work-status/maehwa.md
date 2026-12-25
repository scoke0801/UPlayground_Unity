# 매화 · 한국풍 여성 캐릭터 조형 검수

[Dew 23차 인계와 검증 범위](maehwa-face.md) · [23차 전신](../../ArtSource/Hanbok/FaceLab/Dew/Full.png) · [23차 회전](../../ArtSource/Hanbok/FaceLab/Dew/Orbit.mp4) · [이전 Silk 전신](../../ArtSource/Hanbok/FaceLab/Silk/Compare.html). Dew의 비교 페이지와 Unity 사진은 갱신 대기 중이며 기존 ZIP은 21차다. 아래는 별도 보존한 기존 전신의 기록이다. 기존 LOD1은 새 얼굴과 호환 검증하지 않았다.

매화는 파일 식별용 가칭이다. [전달 지침](../전달용/Blender_Character_Quality_Upgrade_Handoff.html)과 [액터 작업 규칙](../../.claude/skills/uplayground-actor-art/SKILL.md)을 적용했다. 상용 인수 보류. [변경 전후와 원화 비교](../../ArtSource/Hanbok/Compare.html)에서 각 이미지를 누르면 원본 크기로 열린다.

## 파일과 복구

프로젝트 루트의 `ArtSource/Hanbok/`을 기준으로 한다. 이 폴더와 Unity 모델 폴더는 Git 무시 대상이므로 작업 공간 또는 별도 전달 압축본을 함께 보관한다.

| 파일 | 사용 방법 |
|---|---|
| [Maehwa.blend](../../ArtSource/Hanbok/Maehwa.blend) | Blender 5.2.2 LTS에서 열고 F12로 정사영 렌더. 584개 파츠를 컬렉션별로 편집한다. 63개 본은 Hanbok 아마추어에 있다. 파츠별 같은 이름의 표정 키는 함께 조절한다. |
| [Maehwa.fbx](../../ArtSource/Hanbok/Maehwa.fbx) · [Maehwa_LOD1.fbx](../../ArtSource/Hanbok/Maehwa_LOD1.fbx) | Unity에서 별도 폴더로 텍스처와 함께 임포트. Rig에서 Humanoid와 Create From This Model을 선택하고 Avatar와 눈 본 매핑을 확인한다. Materials에서 lilToon 재질의 메인 텍스처에 Albedo를 연결한다. LOD1은 얼굴 키 유지, 의상 키 제외. LODGroup 미연결. |
| [Maehwa.glb](../../ArtSource/Hanbok/Maehwa.glb) · [회전 영상](../../ArtSource/Hanbok/Turntable.mp4) | GLB는 기본 재질과 스킨 미리보기. 영상은 Workbench 600×960, 24fps, 144프레임이다. Blender Cycles의 툰 노드는 FBX와 GLB로 이식되지 않는다. |
| [G0 원본](../../ArtSource/Hanbok/G0/Maehwa.blend) · [목록](../../ArtSource/Hanbok/G0/Inventory.json) | 최초 개선 요청 직전 파일과 스크립트, 기준 렌더를 G0에 복사했다. Study.blend는 그보다 이른 조립본이다. G1.blend는 실패한 첫 얼굴 수정, G1b.blend는 루프 수정, G2.blend는 헤어, G4.blend는 손과 의상 통합본이다. |
| [제작 스크립트](../../Tools/Art/Hanbok/build.py) | 프로젝트 복제본의 Blender 텍스트 편집기에서 파일을 열고 실행한다. 새 장면을 만들고 같은 이름의 제작 산출물을 갱신한다. 세션 내 번호 접미사는 달라질 수 있다. [검수 페이지 생성](../../Tools/Art/Hanbok/gallery.py)은 Python 3에서 실행한다. 기존 G0 및 References가 필요하다. |

## 근거와 치수

Windows의 `C:/Program Files/Blender Foundation/Blender 5.2/blender.exe`에 Blender MCP로 연결해 메시를 직접 생성하고 편집했다. 실행 모델의 Astra 명칭은 확인하지 못했다. 외부 3D 생성, 기존 완성 캐릭터, 이미지 생성 및 렌더 보정은 사용하지 않았다. 신규 텍스처는 Blender Python에서 계산했다. 외부 베이스 메시·텍스처 라이선스 의존성은 없다. 원화의 상업 이용 권리는 별도 확인 대상이다. G0 Unity 시험에서 프로젝트 소유 Anime Katana Combat Pack과 Kevin Iglesias의 걷기·전력 질주 클립을 표본으로만 사용했다. 클립을 모델에 포함하지 않았다.

내장 R00~R05 여섯 파일을 References에 그대로 추출하고 SHA-256 일치와 화면을 확인했다. R00은 뷰포트 참고이며 동일 조건 비교는 G0에서 한다. R01의 정면 화면 오른쪽이 캐릭터 왼쪽이다. 왼쪽 어깨 자수·앞 노리개와 오른쪽 허벅지 띠·높은 부츠를 채택했다. R02의 양쪽 같은 부츠 높이는 적용하지 않았다. R03의 귀와 코, R04의 쪽머리와 뒤 매듭, R05의 밑창과 겹침을 보조로 보았다.

정면 중심 x=328, 위에서 아래로 y=7~860, 1픽셀을 2mm로 가정했다. 장식 포함 목표 1.706m, Blender 정면 −Y, 높이 Z, 바닥과 피벗 0. 전신 카메라 높이 0.852m, 정사영 폭 기준 설정값 1.84m, 얼굴 정면 중심 높이 1.55m, 설정값 0.374m. 정면과 측면에서 추정한 랜드마크로 리그를 배치했다.

| 기준 | R01 좌표 또는 추정 | 전체 높이 대비 |
|---|---|---|
| 두상과 턱 | y 30~134 | 12.2% |
| 어깨 관절 폭 | 104px | 12.2% |
| 허리 시작·골반 관절 | y 232·340 | 위에서 26.4%·39.0% |
| 무릎·발목 | y 550·785 | 위에서 63.7%·91.2% |

눈머리·동공·눈꼬리는 중심에서 좌우 약 7·17·27px, y 96·95·91. 귀 중심은 좌우 34px, y 99. 입꼬리는 좌우 약 4px, y 119. 측면의 이마·비근·코끝·인중·입술·턱끝은 각각 y 75·96·106·114·118·134 부근이다. 측면 깊이와 양쪽 45도는 정면과 측면에서 재구성했다.

## 반복 검수

| 단계 | 판정 | 관찰과 남은 작업 |
|---|---|---|
| G0 | PASS | 백업을 직접 로드해 메시 553개, 98,884삼각형, UV와 본·표정 구조를 확인했다. G0의 Front, Rear, Left, Right, FaceFront, FaceSide, Face45, Clay, Wire가 비교 기준이다. |
| G1 | FAIL | 턱·볼 단면을 다시 잇고 눈과 입 둘레에 고리형 쿼드를 배치했다. G1.png의 사각 경계를 고친 뒤 G1Clay, FaceClay45, FaceMinus45, FaceSide, FaceFront에서 재검사했다. 홍채가 흰자에 묻히던 문제는 회전 중심과 깊이를 고쳐 좌우 5도에서 확인했다. 더 큰 회전과 연속 발음에서의 눈꺼풀·입술 접촉은 미검증이다. 입은 독립 메시이며 구강 내부가 없다. 원화 수준의 인상 일치는 미확정이다. |
| G2 | FAIL | 가변 렌즈 단면, 비틀림, 길이가 다른 앞·옆머리, 감는 방향을 달리한 묶음과 뒤쪽 S자 다발을 만들었다. 꽃 위치와 구슬 줄을 재조정했다. 독립 검수에서 앞머리 분리와 방향 개선을 확인했으나 HairBack에서 쪽머리 두 덩이의 둥근 외곽과 단순한 금속 매듭이 남는다. |
| G3 | FAIL | 손바닥과 다섯 손가락을 연결하고 손톱을 끝마디에 맞췄다. 무릎과 종아리, 부츠 비대칭·앞코·밑창을 수정했다. Hand에서 관절 굵기 변화가 약하다. 실제 파지 미확인. |
| G4 | FAIL | 동정을 연결하고 치마 주름 폭과 깊이, 소매 단면과 팔꿈치 압축을 수정했다. Sleeve에서 손목 쪽 압축이 약하고 Skirt 중앙 패널이 평평하다. |
| G5 | FAIL | FaceFront, Relight, BackLight의 세 방향과 Clay·WireFace를 대조했다. 얼굴 노멀을 완화하고 볼 발색을 낮췄다. 금속과 옥 광택 차이 및 UV 밀도 개선 필요. [메시 검사](../../ArtSource/Hanbok/MeshAudit.json)와 [보조 검사](../../ArtSource/Hanbok/Topology.json)에서 열린 모서리, 퇴화면, UV 누락·범위 이탈, 웨이트 합 오류, 메시 내부 0.1μm 이내 중복 정점, 이웃 면 방향 불일치가 검출되지 않았다. 파츠 간 교차와 내부면, 모든 UV 중첩을 보증하지 않는다. |
| G6 | FAIL | [FBX 재임포트](../../ArtSource/Hanbok/RoundTrip.json)에서 4개 스킨 메시, 각 UV 1개·재질 1개, 본 63개, 얼굴 14개·의상 2개 키 확인. LOD0 98,244삼각형, LOD1 52,282삼각형. Blender_Knee와 Blender_Corrected, Blender_Sprint에서 치마와 허벅지의 겹침과 노리개 들림이 남았다. SkirtLift 좌우 키가 자동으로 구동되지는 않는다. |

## 텍스처와 실제 적용 범위

| 파일 | 색공간·크기 | 채널 및 연결 |
|---|---|---|
| Albedo.png | sRGB 2496² | RGB 기본색, 홍채 결, 볼 홍조와 천 결. 각 파츠의 타일을 구분하고 얼굴에 가로·세로 3배 영역을 할당했다. |
| Control.png | 선형 2496² | R 금속 보정, G 모발 광택, B 얼굴 명암 완화. Blender InkLight 전용 조합이다. Unity lilToon에 같은 방식으로 바로 연결되지 않는다. |

스윕 끝과 안쪽 면에 같은 색 영역을 공유한다. UV0는 부위별 고유 문양을 전부 그릴 수 있는 무중첩 아틀라스로 검증하지 않았다. Face SDF, 별도 노멀맵, 물리, 최종 아웃라인은 없다. 역광은 노드의 광원 방향을 뒤집은 시험이다. 고정 카메라에서 노출을 유지했다.

Blender_ 접두어는 본을 수동 회전한 단일 포즈다. Explore·Combat은 원근 TPS 구도 예시다. G0의 Unity.png, UnityLOD1.png와 Pose_ 10장은 초안의 기록이다. Unity 6000.3.21f1 Editor가 유휴로 돌아온 뒤 `Assets/08.Models/Characters/Production/Player/Maehwa/Maehwa/`에 개선본을 반영했다. LOD0의 기존 본 매핑 불일치를 같은 리그인 LOD1의 HumanDescription으로 수정했다. 두 파일의 Avatar.isHuman과 isValid가 모두 참이다. [LOD0 프리뷰](../../ArtSource/Hanbok/UnityFinal.png)와 [LOD1 프리뷰](../../ArtSource/Hanbok/UnityLOD1Final.png)에서 Silk.mat과 lilToon 기본색 연결을 확인했다.

개선본 Pose_ 10장은 Unity PreviewRenderUtility로 캡처했다. Idle, Walk, Run, Sprint, Jump, Dodge_V1, Charge_Attack은 프로젝트 클립과 PlayableGraph의 단일 시점 표본이다. 공격은 길이의 64%, 나머지는 33% 지점이다. Twist, ArmsUp, Knee는 본을 직접 회전했다. [전력 질주](../../ArtSource/Hanbok/Pose_Sprint.png)와 [공격](../../ArtSource/Hanbok/Pose_Charge_Attack.png)에서 겹침이 남는다. Animancer v8 연속 구동, 실제 TPS 플레이·물리·성능은 NOT VERIFIED. 상용 인수 전 의상 보정과 변형 검증이 먼저다. 사용자 미술 검수 및 플레이 테스트 대기. Player·Addressables 빌드와 커밋은 수행하지 않았다.
