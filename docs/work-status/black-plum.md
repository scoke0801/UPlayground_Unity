# 묵화(墨花) · 검은 매화 · 카타나 검객

## 현재 상태

2026-12-31 · [묵화 얼굴·신체 통합본](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab) · [정면·사선·전신](evidence/mukhwa-merged-31.png) · [강 유역 이동 후](evidence/mukhwa-merged-play-31.png) · 사용자 테스트 대기

묵화는 `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab` 하나에서 편집한다. 기존 GUID `dd73ccb6e339466588a4e2f3ea2fdc7f`와 주소 `Player/Model/Mukhwa`를 유지했다. 얼굴은 모델 폴더의 [face_r02](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Meshes/face_r02.asset)와 [Sway_Face](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Materials/Sway_Face.mat)를 쓴다. 눈이 포함돼 있어 별도 안구 두 개는 제거했다. 몸체는 [Mukhwa_Contour_Body25](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Refine/Mukhwa_Contour_Body25.asset)와 기존 공용 골격, 옷, 물리, 카타나 구성을 유지한다.

얼굴을 합친 출전 프리팹과 메타는 공통 정본 폴더에 두고 `Runtime/Player/Mukhwa/`에는 부품만 둔다. 이전 체형을 쓰는 [Under25 의상 검수본](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Under25/Mukhwa_Under25.prefab)은 부모 연결을 풀고 겉옷 표시 전환을 확인했다. [통합 전 원본과 메타](../../ArtSource/BlackPlum/Mukhwa_PreMerge_20261231.zip)는 Unity 밖에 보관한다. Sway25 재조립과 분리 안구 생성 도구는 출전 프리팹에 쓰지 않는다.

경로 이동 후 파일 해시와 GUID가 일치했다. Unity에서 출전 모델 23개를 모두 열었고 묵화 프리팹은 1개, 누락 스크립트는 0개였다. 묵화 손발·카타나 판정, 타격 접점·발사음, 방어 이동, 공용 무기 궤적 검사 4건이 통과했다. 전체 이동 워프 검사에서는 금휘의 프로필 오류가 보고됐다.

이동 전 통합본에서 얼굴 본 67개와 표정 키 28개의 중간·최대 변형 및 복귀를 확인했다. 카메라 근접 시 묵화의 렌더러 44개가 모두 숨고 복원됐다. 당시 EditMode 검사 17건 중 은설 화살촉과 청운 주무기에서 2건이 실패했다. 격리 Play에서 실제 메시와 재질을 확인하고 4.4m 이동 후 대기로 복귀했다. 오류는 없었고 그래픽 링 버퍼 경고가 한 번 발생했다.

## 통합 전 얼굴과 신체 작업 기록

2026-12-31 · [귀 밑과 턱 옆 피부톤 재수정 전후](evidence/mukhwa-jaw-31.jpg) · 사용자 테스트 대기

묵화 얼굴에서 귀 밑에 칠해진 어두운 색이 피부와 목의 그림자 계산에 다시 섞이지 않도록 보정하고 턱 아래에는 부드러운 그늘을 남겼다. 눈매와 안구는 변경하지 않았다. Unity 출전 프리팹의 좌우 사선·측면에서 확인했다. 아래 강 유역 사진은 이번 피부톤 재수정 전 촬영본이다.

2026-12-31 · [기본 대기 자세 전후](evidence/idle-neck-31.jpg) · [얼굴 음영 전후](evidence/mukhwa-face-31.jpg) · 사용자 테스트 대기

출전 프리팹의 맨손 대기 [Mukhwa_Idle](../../Assets/07.Animations/Player/Tripo/Mukhwa_Idle.anim)에서 목을 세우고 머리 회전 세 축을 보정했다. 6.4초 동안 60Hz로 비교한 385개 표본에서 양쪽 위팔 관절 중점보다 머리 본이 앞에 있는 거리는 평균 30.4mm에서 13.5mm로 줄었다. 머리 방향 차이는 최대 0.010° 이내였다. 공용 골격과 전투 대기는 유지했다.

[출전 얼굴 재질](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Refine/Mukhwa_Face18.mat)에서 눈 아래 앞머리 그림자를 감쇠하고 귀 밑과 턱 옆에 칠해진 그늘을 완화했다. 기존 얼굴 채색과 모발이 한 메시를 쓰며 안구는 별도 오브젝트다. 강 유역 격리 Play에서 이동 4.1m 후 기본 대기 복귀와 정면·양쪽 사선·측면을 확인했다.

### 이전 목 접합 보정

2026-12-30 [목과 머리카락의 색 경계 수정 전후](../reviews/MukhwaNeck.html) · 사용자 테스트 대기

현재 [출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab)은 [공용 골격](../../ArtSource/TripoRefine/CommonRig/README.md)을 쓰는 독립 프리팹이다. 제작용 모델 프리팹을 상속하던 기록은 이전 단계다. 턱 아래 그늘 강도를 0.7에서 0.23으로 내리고, ChestMotion_Body25의 목 주변 1,412개 정점에서 UV3의 피부 혼합과 그늘만 조정했다. 얼굴과 긴 모발이 나뉘는 기준 높이 1,385.4mm에서 정점 채색과 빛의 계산을 맞췄다. 혼합 폭은 양쪽 각각 48mm다.

상체 물리 메시를 다시 만들면 [묵화 목 마스크 도구](../../Tools/CharacterSkinRefinement/mukhwa_neck.py)를 저장소 루트에서 실행한다. 기본은 검사이며 `--apply`로 Mukhwa_AsterBody_Restored에서 목 마스크를 다시 계산하고 Skin_Mukhwa의 모발 접합 설정을 Sway_Hair에 반영한다. 두 로컬 에셋 `ChestMotion_Body25.asset`과 `Materials/Sway_Hair.mat`은 Git 추적 밖이다.

Unity 재임포트 후 정면·양쪽 사선·측면·후면과 카타나 대기·달리기·방어·공격·회피 각 한 장면을 확인했다. 같은 정면 확대 구도에서 목 중앙 경계 위아래의 RGB 차이는 (17, 24, 20)에서 (1, 1, 1)로 줄었다. 강 유역 격리 Play에서 기본 카메라로 후면과 방향 전환 후 정면을 확인했다. 3.8m 이동과 대기 복귀 구간에 오류·경고는 없었다.

2026-12-28 [출전 상체 물리](../../ArtSource/BodyLayers/PlayerSpring/README.md). MC2_Bust가 동작해도 피부와 상의에 가중치가 없던 문제를 수정했다. Body25와 outfit은 출전용 사본을 사용한다. 원래 체형과 치맛단 지지 본은 유지했다.

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Mukhwa.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 소매와 앞자락을 조정하고 발목이 올라올 때 해당 뒷자락을 펼치도록 연결했다. [달리기·구르기](../../ArtSource/BodyLayers/CombatFit/MukhwaStride.jpg)를 포함한 [124개 자세](../../ArtSource/BodyLayers/CombatFit/stride.csv)에서 두 신발과 치마의 교차는 0쌍이다. 팔을 모을 때 안쪽 접촉은 남는다.

**원형 몸체와 의상 착탈** · [대기 전](evidence/mukhwa-fit-oldIdle0.png) · [대기 후](evidence/mukhwa-fit-newIdle0.png) · [사선](evidence/mukhwa-fit-newangle.png) · [후면](evidence/mukhwa-fit-newback.png) · [전신](evidence/mukhwa-fit-newfull.png) · [격리 Play](evidence/mukhwa-fit-play.png)

[실제 플레이어 변형](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab)에서 Body25의 Mukhwa_AsterBody_Restored를 계속 표시한다. 아래의 착의용 목·손·다리 피부 전환과 어깨 보정 기록은 이전 단계다. 상속 원본과 제작 프리팹은 유지했다. 착의용 목과 손 렌더러를 끄고 BP21_visible에는 스타킹과 속바지만 연결했다. 저고리는 몸체의 자세 보정을 따르고 치맛단은 기존 지지 본을 쓴다. 신발은 앞코와 발등을 넓히고 밑창을 얇게 했다.

저장본에서 기준 자세와 카타나 대기·달리기·방어·첫 공격·전방 회피 각 4시점의 오브젝트·렌더러 착탈을 비교했다. 몸체 47,261점이 허용 오차 0.001mm 안에서 유지됐다. Blender에서 겹깃과 양쪽 신발은 21표본 모두 몸체와 삼각형 교차가 없었다. 저고리와 치마를 합친 outfit은 기준 자세에서 0쌍, 동작 중 124~1,164쌍이었다. 팔을 모을 때 소매 안쪽과 몸통, 일부 달리기·회피에서 하체와 옷이 겹친다. 이 수에는 옷 속 접촉도 포함된다. 격리 Play에서는 RiverBasin4km 대기 중 착탈과 개별 전환을 확인했다. 실시간 전투 중 천의 움직임과 최종 외형은 사용자 테스트 대기다.

재생성은 [묵화 의상 작업 폴더](../../ArtSource/BlackPlum/AsterFit/Outfit/)에서 보존한 원본 기준 자세 5개를 사용한다. 저장소 루트에서 NumPy와 SciPy로 fit.py를 실행한 뒤 Unity 편집 모드에서 install.csx, preview.csx 순으로 실행하고 Blender 백그라운드에서 contact.py로 확인한다. install.csx는 플레이어 변형과 전용 메시 5개를 갱신한다. 몸체나 골격이 변경되면 기준 자세부터 다시 추출한다. 이전 착의 손 생성기를 최종 단계로 실행하지 않는다.

**저고리 어깨선** · [공용 대기와 전용 대기 전후](evidence/mukhwa-shoulders.html) · [격리 플레이 정면](evidence/mukhwa-shoulders-play.png). 통합 전 Sway25 모델의 저고리에서 양쪽 위팔 슬롯만 소매 전용 본으로 연결했다. [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/Build.cs.txt)는 어깨 아래에 원래 스킨의 회전 중심을 보존하고, [JointPoseCorrective](../../Assets/02.Scripts/GameActor/Animation/JointPoseCorrective.cs)는 무기 파지가 끝난 뒤 그리기 직전에 소매를 그 위치에서 팔꿈치 쪽으로 돌린다. 편집 모드에서 클립을 직접 샘플링할 때는 저고리의 `RefreshPose()`를 호출한 다음 메시를 베이크한다. 머리, 의상 메시와 가중치, 구동 골격과 손·무기 소켓은 유지했다. 이 보정은 저고리에만 적용된다.

실제 플레이어 프리팹의 정면 평행 투영에서 공용 대기 0.5초의 머리 폭은 23.4cm, 양쪽 위팔 관절 평균 높이의 저고리 폭은 22.3→29.7cm였다. 묵화 전용 대기에서는 22.7→29.0cm였다. 조명과 클립 시각을 맞추고 물리를 끈 프리뷰다. RiverBasin4km 격리 Play에서는 물리 6종이 활성화된 상태로 대화 21, 대기 738, 이동 39, 공격 51, 가드 16프레임을 기록했다. 양쪽 어깨 기준점과 보조 본의 위치 차이는 기록 정밀도에서 0mm였다. 전체 동작의 의상 관통과 최종 외형은 사용자 테스트 대기다.

**자동 깜빡임과 앞머리** · 묵화의 `dialogueFace.blinkDuringLocomotion`을 켰다. 대기·지상 이동·정지·제자리 회전에서 같은 타이머를 쓰고 대화와 명시적 눈 표정의 기존 제어를 유지한다. 기본 프로필은 2.5~6초 간격, 0.16초 지속이다.

현재 얼굴은 29,357정점, 28키다. [후처리](../../ArtSource/BlackPlum/Modular/refine_fringe.py)는 [변경 전 얼굴](../../ArtSource/BlackPlum/Modular/face-before.asset.gz)을 풀어 복원한 상태에서 실행한다. 결과는 `output/mukhwa-look/face_r02.asset`에 생성된다. 앞머리 중앙이 눈꺼풀에 끌리는 현상을 줄이기 위해 깜빡임·좌우 윙크의 Z 변형 3,478개를 조절했다. UV3.y 양수는 홍채, 음수는 앞머리이며 Sway_Face의 _IrisFrame과 함께 사용한다. 독립 안구는 없다.

Unity 6000.3.21f1의 UPlayGround.Actor 컴파일 응답 파일로 C# 검사 통과. 저장 메시를 투영해 절반·최대 감김과 윙크를 확인했다. 다른 Play 세션 사용과 이후 MCP 연결 중단으로 새 셰이더의 반사광, 실제 이동 중 깜빡임과 대화 전환은 미확인이다. 외형은 사용자 테스트 대기다. 아래 자료는 변경 전 기록이다.

[묵화 표정 영상](evidence/mukhwa-facial.mp4) · Unity 편집 모드에서 플레이어 모델의 얼굴을 BakeMesh로 촬영했다. 11초, 30fps, 무음. 깜빡임과 양쪽 윙크, 아·이·우·에·오, 웃음과 기본 표정 복귀 순이다.

**묵화 표정** · [정면·사선에서 기본, 절반, 최대, 복귀](evidence/mukhwa-face-range.png) · [아·이·우·에 / 오·좌우 윙크·웃음](evidence/mukhwa-face-keys.png). Sway25의 face_r02에 목덜미 키 2개를 유지하고 눈 8개, 눈썹 8개, 입 모양 5개, 모음 5개를 추가했다. 생성기는 변경 전 27,725정점 메시를 입력으로 쓴다. PlayerModel_BlackPlum25의 dialogueFace에 기본 프로필과 머리 본, 얼굴 렌더러를 연결했다.

Unity 편집 모드에서 PlayerModel_Mukhwa로 26개 변형의 유한한 정점 이동을 확인했다. 깜빡임 최고 가중치는 자동 99.79, 윙크 중 0, 해제 후 99.79였다. 독립 안구 회전과 음성 자동 동기화는 포함하지 않는다. 실제 플레이 대기·대화와 표정 품질은 사용자 테스트 대기다.

**묵화 양쪽 엄지와 팔꿈치** · [기본 대기 양손 전후](evidence/mukhwa-relaxed-thumbs.png) · [양팔 전후](evidence/mukhwa-relaxed-arms.png). 엄지 끝이 짧고 사선으로 납작한 원형에 빈손을 오므리는 보정이 겹쳤다. 묵화 Body25의 RestLeft·Right 각 8개와 FreeLeft·Right에서 엄지의 끝마디 길이와 지문 쪽 두께를 조절했다. ElbowLeft45·Right45에서 팔 안쪽이 다시 튀어나오던 부분을 줄이고 팔꿈치 뒤와 아래팔로 이어지는 윤곽을 다듬었다. 기존 Tripo 혼합 웨이트, 기본 정점, 골격, 다른 키와 프리팹은 유지했다. [로컬 복원 자료](../../ArtSource/BlackPlum/AsterFit/TripoUnity/idle-arm-thumb.tsv.gz)에 변경 전후 해시와 키별 YAML 정점 레코드를 함께 보관했다.

Unity에서 저장본을 별도로 읽어 보정 키 20개의 변경 항목 29,111개를 대조했다. 위치·법선 오차는 0이다. 비교 사진은 Humanoid_Relaxed_Idle의 9/24 시점에서 저장한 본 행렬과 키 가중치를 두 메시에 적용한 Unity 무광 프리뷰다. [수정 전 기본 대기](evidence/mukhwa-idle-arms-0.png)와 [수정 전 카타나 대기](evidence/mukhwa-idle-arms-1.png)도 보관했다.

**프리팹 반영 확인** · [기본 대기 양손](evidence/mukhwa-applied-hands.png) · [양팔](evidence/mukhwa-applied-arms.png) · [무광 양손](evidence/mukhwa-applied-matte.png). 편집 모드에서 PlayerModel_Mukhwa의 Body25가 사용하는 Mukhwa_AsterBody를 다시 조회했다. 변경 항목 29,111개의 위치와 법선이 모두 일치했다. 프리팹을 독립 프리뷰에 불러와 Humanoid_Relaxed_Idle의 9/24 시점에서 두 보정 컴포넌트를 적용했다. BakeMesh 결과에서 변경 정점 14,242개의 예상 위치와 실제 위치 차이는 최대 0.00048mm다. 팔만 분리해 Mukhwa_AsterSkin과 검수용 무광 재질로 촬영했다.

기본·카타나 대기, 걷기, 달리기, 전력 질주, 연속 베기, 공격 각 24시점을 저장한 Unity 자세로 다시 계산했다. 팔꿈치와 엄지 검사 구역에서 이전 대비 면 법선이 90도 넘게 바뀐 경우는 0건이다. 카타나 대기와 두 공격에서 엄지 끝 구역의 위치 차이는 최대 0.02mm 미만이었다. 실제 TPS 동작 전환은 사용자 테스트 대기다. 아래는 이전 작업 기록이다.

**묵화 오른팔 윤곽 마무리** · [측면 전후](evidence/mukhwa-smooth-0.png) · [사선 전후](evidence/mukhwa-smooth-1.png). 사용자가 표시한 대기 때 아래팔 밑면, 연속 베기 때 윗면, 공격 때 팔꿈치 끝에서 아래팔로 이어지는 굴곡을 다듬었다. 오른팔 ElbowRight45·90·120·145의 해당 위치와 법선만 수정했다. 왼팔, 골격, 웨이트와 나머지 보정 키는 유지했다. [수정 전 백업](../../ArtSource/BlackPlum/AsterFit/TripoUnity/elbow-before-smooth.gz)은 YAML 8~11번째 프레임 정점 구간이다.

Unity 재임포트 후 19클립 × 24자세의 양팔 11,359정점과 사진 6장이 검수 후보와 일치했다. 기존 대비 면 법선 90도 초과 반전과 기준 거리 12mm 초과인 팔 안쪽 정점 쌍의 1.2mm 이내 접근은 0건이다. 주요 12자세에서 정점을 공유하지 않는 팔 안쪽 면의 내부 교차는 0건이다. 실제 TPS와 동작 전환은 사용자 테스트 대기다. 아래는 이전 기록이다.

**묵화 팔 안쪽 살집** · [라온·아린·묵화 전후 측면](evidence/mukhwa-volume-0.png) · [사선](evidence/mukhwa-volume-1.png). 묵화 전용 메시의 위팔 안쪽과 아래팔 윗면만 도톰하게 했다. 76도에서는 얕게 접히는 선을 따라 두께를 이어 주고 128·131도에서는 아래팔 윗면이 접히는 부분까지 차오르게 했다. 기존 13개 키의 위치·법선만 수정했다. 바깥쪽과 기존 웨이트·골격·프리팹은 유지했다. [직전 백업](../../ArtSource/BlackPlum/AsterFit/TripoUnity/elbow-contour-v3.gz)은 YAML 3~59번째 프레임 정점 구간이다. 수정 전 SHA-256은 c47dbbc7cddb0b43be0496669742e2eed37a02dfcf3ad1c649f0cbad0277a61a.

Unity 재임포트 후 19클립 × 24자세의 양팔 11,359정점에서 이전 대비 면 법선 90도 초과 반전 0건. 기준 거리 12mm 초과인 팔 안쪽 정점 쌍의 1.2mm 이내 접근 0건. 주요 12자세에서 정점을 공유하지 않는 팔 안쪽 면의 내부 교차 0건. 검사 영역은 팔꿈치 기준 팔 길이 방향 ±10.3cm다. 2mm 초과 모서리의 최소 길이 비율은 좌 32.7→26.4%, 우 22.8→17.0%로 일부 국소 압축이 늘었다. 실제 TPS·전환과 미술 인수는 사용자 테스트 대기다. 아래는 이전 비교 기록이다.

**묵화 팔꿈치 안쪽 접힘** · [라온·아린·묵화 전후 측면](evidence/mukhwa-crease-0.png) · [사선](evidence/mukhwa-crease-1.png). 위팔과 아래팔의 살이 앞뒤로 비껴 접히도록 묵화 전용 Mukhwa_AsterBody의 좌우 굽힘 10키와 ArmRight13·18·22의 위치·법선을 수정했다. 오른팔 131도 공격 측면에서 이전에 보이던 배경 틈이 닫힌다. 공통 무광 재질로 촬영했으며 기존 Tripo 혼합 웨이트·골격·프리팹과 라온·아린은 유지했다. [수정 전 키 백업](../../ArtSource/BlackPlum/AsterFit/TripoUnity/elbow-contour-v2.gz)은 YAML 3~59번째 프레임의 정점 구간이다. 수정 전 SHA-256은 4f437ec60517a7b4e7914b425c20cfe1184646c4fe5f38698b1362dd85733919.

Unity 재임포트 후 67본·129키 유지. 후보와 저장본의 위치·법선 69,736개 항목 오차 0. 19클립 × 24자세의 양팔 11,359정점과 오른팔 사진 6장 일치. 이전 대비 면 법선 90도 초과 반전 0건. 안쪽에서 기준 거리 12mm 초과 정점 쌍의 1.2mm 이내 접근, 팔 길이 방향으로 기준 간격 12mm 초과인 안쪽 삼각형 사이의 교차 모두 0건. 대기·공격·회피 등 12자세는 거리에 관계없이 정점을 공유하지 않는 팔 안쪽 면의 내부 교차도 검사해 0건이었다. 2mm 초과 모서리 최소 길이 비율은 좌 39.1→32.7%, 우 22.9→22.8%, 최대 신장은 좌 1.555→1.568배, 우 1.513→1.524배로 일부 국소 변형이 증가했다. 실제 TPS·동작 전환과 미술 품질은 사용자 테스트 대기다. 아래는 이전 비교 기록이다.

**묵화 팔꿈치 접힘과 아래팔 두께** · [라온·아린·묵화 전후 측면](evidence/mukhwa-joint-0.png) · [사선](evidence/mukhwa-joint-1.png). 묵화 전용 Mukhwa_AsterBody의 좌우 굽힘 키 10개에서 팔꿈치 끝을 납작하게 다듬고 아래팔 근육과 안쪽 살의 두께를 조정했다. ArmRight13·18에서 특정 회전 때 안쪽 부피 증가를 줄였다. 기존 Tripo 웨이트, 본과 프리팹은 유지했다. [직전 보정 백업](../../ArtSource/BlackPlum/AsterFit/TripoUnity/elbow-contour-v1.gz)은 YAML 3~55번째 프레임의 정점 구간이다. 수정 전 SHA-256은 9d147599f6273572d515977a6206479be6e7b4bb7c26652173072788eeb046ee.

Unity 재임포트 후 67본과 129키 유지. 후보와 저장본의 12개 키 위치·법선 64,933개 항목 오차 0, 오른팔 사진 6장 일치. 19클립 × 24자세에서 양쪽 팔꿈치 11,359정점을 검사했다. 기존 대비 90도 넘게 뒤집힌 면 0건. 팔 안쪽에서 기준 거리 12mm 초과인 정점 쌍이 1.2mm 이내로 접근한 표본 0건. 전체 삼각형 교차는 미검사다. 2mm 초과 모서리의 최소 길이 비율은 좌 43.9→39.1%, 우 25.7→22.9%, 최대 신장은 좌 1.472→1.555배, 우 1.497→1.513배로 국소 변형이 늘었다. 131도에서 안쪽 틈은 더 좁아졌으나 일부 남는다. 사진은 같은 재질의 Unity 복제본이다. 실제 TPS·전환과 미술 인수는 사용자 테스트 대기다. 아래 기록은 이전 버전이다.

**묵화 전용 팔꿈치 윤곽** · [측면 전후](evidence/mukhwa-flex-0.png) · [사선 전후](evidence/mukhwa-flex-1.png). Mukhwa_AsterBody의 좌우 Elbow 45·90·120·145·155도 위치·법선만 조정했다. 기존 Tripo 혼합 웨이트와 본은 유지했다. [기존 보정 키 백업](../../ArtSource/BlackPlum/AsterFit/TripoUnity/elbow-original.gz)은 YAML의 3~12번째 프레임 정점 구간이다. 수정 전 SHA-256은 519ca26e44d328d245ee5af332afd24a84bdf5d895c8606fdc7043d1363df41d.

Unity 저장본 19클립 × 24자세의 양팔 11,359정점이 후보와 일치했다. 팔꿈치 중심에서 팔 길이 방향 ±10.3cm 구간의 면 법선이 기존 대비 90도 넘게 바뀐 사례 0건. 2mm 초과 모서리의 최소 길이 비율은 좌 42.3→43.9%, 우 25.2→25.7%. 절반 미만 압축 비율은 좌 0.011→0.029%, 우 0.309→0.369%로 증가했다. 최대 신장도 좌 1.429→1.472배, 우 1.492→1.497배로 증가했다. 바깥쪽 윤곽을 우선한 결과다. 131도에서 안쪽 틈은 일부 남는다. 자기 교차·전환·실제 TPS는 사용자 테스트 대기. 아래 3종 비교와 912자세 수치는 윤곽 수정 전 기록이다.

**맨몸 팔꿈치 비교** · [측면](evidence/elbow-side.png) · [사선 52도](evidence/elbow-angle.png). 오른팔만 공통 무광 재질로 분리해 대기 9/24, 콤보 첫 타 6/24, S2 공격 4/24 시점을 촬영했다. 131도 측면에서 묵화는 안쪽 틈이 깊고 바깥 윤곽이 둥글다. 실제 PlayerModel 3종의 Unity 프리뷰 복제본에서 착의용 Shrink를 해제했다. 라온은 Bokusei의 PlusHead(11,554정점), 아린은 MB_Nenmir의 MaruBody_Sotai_Nenmirnew(11,036정점), 묵화는 Body25(47,261정점)다. 라온·아린은 기본 팔꿈치 축소가 100이다. 원본 프리팹은 그대로 뒀다.

같은 카타나 대기·방어·콤보 3개·공격과 달리기 각 24자세에서 BakeMesh(true)로 측정했다. 메시 기준 팔꿈치 반경 75mm 안에서 기준 길이 2mm 초과인 모서리가 절반 미만으로 줄어든 비율(좌·우)은 라온 1.37·1.94%, 아린 1.51·1.54%, 묵화 0.005·0.452%다. 묵화 오른쪽은 ElbowCorrective와 JointPoseCorrective를 함께 끄면 2.78%, 후자만 켜면 2.20%다. 두 보정 사용 시 S2 Attack01에서 1.67%, S1 Combo01_01에서 1.18%다. 메시 밀도와 리타게팅이 달라 이 비율로 화면 품질을 순위화할 수 없다. 접힘과 비틀림의 동시 발생, 표면 교차와 음영은 별도 확인이 필요하다.

**묵화 전용 팔꿈치 웨이트** · [Tripo Unity 이족 리그](../../ArtSource/BlackPlum/AsterFit/TripoUnity/MukhwaTripo.glb) 모델 `01a2a8c0-f75a-7326-bb33-d1371bd2e65b`. Body25에서 형상만 추출했다. 좌우는 정점 위치로 대응시켰다(최대 오차 0.068mm). 전량 이식은 기존 굽힘 보정과 함께 쓸 때 늘어남이 커서 제외했다. 팔꿈치 양쪽 9cm 이내에서 공간적으로 부드럽게 반영량을 조절했다(최대 26%). 오른쪽 최대 압착 부위는 기존 값을 유지했다. 10,611정점 변경. [기존](../../ArtSource/BlackPlum/AsterFit/TripoUnity/before.bin)·[적용](../../ArtSource/BlackPlum/AsterFit/TripoUnity/after.bin) 파일은 메시 순서대로 정점당 float32 웨이트 4개와 int32 본 번호 4개다. 원본 GLB와 비교 자료는 로컬 보관이다.

Unity 편집 모드에서 실제 변형 프리팹의 19클립 × 48자세를 BakeMesh(true)로 비교했다. 팔꿈치 중심에서 팔 길이 방향 ±9.5cm 구간의 2mm 초과 모서리 길이를 기준 자세와 비교했다. 최소 비율은 왼쪽 37.3→42.3%, 오른쪽 24.3→24.3%, 최대 비율은 왼쪽 1.456→1.429배, 오른쪽 1.512→1.492배다. 기존과 면 법선이 90도 이상 달라진 사례는 발견하지 못했다. 재임포트 후 67본·129개 블렌드셰이프 유지, 저장본과 후보의 표본 파일 SHA-256 일치. 자기 교차와 실시간 전환은 미검사. 방어·연속 베기에서 팔꿈치 안쪽 접힘과 바깥 윤곽은 사용자 테스트 대기.

**묵화 맨몸 교체 · 기본 대기 연결 재검수** · [실제 플레이어 변형](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab)의 Body25에 [AsterMotion Natural](../../Assets/08.Models/Characters/Production/Base/AsterMotion/AsterMotion_Natural.prefab) 기반 [전용 메시](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Meshes/Mukhwa_AsterBody.asset)와 [피부 재질](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Materials/Mukhwa_AsterSkin.mat)을 연결했다. 기존 얼굴·머리·카타나·Avatar와 67개 스킨 슬롯, 착의 기본값을 유지한다. `outfit`을 숨긴 동안에는 양쪽 신발도 함께 숨긴다. 기본 대기 `Raon_Common_Idle`에서 손이 허벅지 안에 들어가고 팔이 휘던 문제를 확인했다. 새 [몸체 보정](../../Assets/02.Scripts/GameActor/Animation/JointPoseCorrective.cs)은 피부 전용 자식 본으로 팔꿈치와 손목의 위치를 조절한다. Unity 저장본에서 19개 클립 각 48회, 총 912회 BakeMesh로 목 경계 20점의 최대 간격 0.002mm 미만, 표시 범위 이탈 0점을 확인했다. [Blender 작업본](../../ArtSource/BlackPlum/AsterFit/Mukhwa_Aster.blend) 재개봉 시 기준 자세 포함 913개 표본과 대조했다. 평시 대기·걷기·달리기·전력 질주 192개 표본과 기존 Play 대기 60프레임을 재적용한 몸체에서 비인접 삼각형 교차 0건. 전투와 이동 전환의 국소 겹침, 약한 법선, 수정 후 실시간 TPS를 검수 중이다. 미술 인수는 사용자 테스트 대기다.

**제작 스킬 반영** · [맨몸 → 속옷 → 의상 순서와 부위별 겹 구성](../../.claude/skills/uplayground-character-production/references/production.md#의상-구조와-겹-순서)을 저장소와 Codex 설치본에 반영했다. 묵화 검수본의 의상은 한 겹이다. 중간 겹 교체와 여러 옷이 겹치는 부위의 가림 검사는 다층 착장 제작 시 적용한다.

**속옷 시범 적용 · 사용자 테스트 대기** · [Unity 착용 비교와 시안](evidence/mukhwa-under25.html) · [의상 검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Under25/Mukhwa_Under25.prefab) · [Blender 사본](../../ArtSource/BlackPlum/Under25/Mukhwa_Under25.blend). Sway25 정본과 실제 플레이어는 유지했다. 검수본에서 `outfit` 렌더러를 끄면 속옷이 보인다. `InnerTop`과 `InnerShorts`도 끄면 기존 Body25가 남는다. 겉옷을 켜면 속옷을 그리지 않는다. Blender에서는 겉옷을 숨긴 상태로 열리며 속옷은 개별 눈 아이콘으로 전환한다.

[제작 자료](../../ArtSource/BlackPlum/Under25/)의 concept.png와 prompt.txt는 ImageGen 시안과 지시문이다. Tripo HD v3.5 표준 2K 단일 정면 입력, 모델 `01a29e41-5383-7b1d-b2be-be6c6c1ce6af`, 원본 source.glb. Sway25_Layers.blend에서 fit.py 실행 후 Cloth.png를 [Unity 폴더](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Under25/)에 복사한다. Apply.cs.txt와 Capture.cs.txt는 Unity MCP 편집 모드용이다. 상의 15,704삼각형과 하의 7,996삼각형을 기존 67본 배열에 연결했다. 프리팹·메시·재질·텍스처와 각 meta는 로컬 보관이다.

정본 변경 전후 정적 검사, Blender 재열기와 표시 상태, Unity 렌더러 전환 검사 통과. Unity 정면·사선·후면과 팔 들기·왼쪽 무릎 굽힘 정지 자세를 확인했다. 머리카락이 겹깃과 상의 매화 일부를 가린다. Blender 렌더, 공용 모션 연속 재생, 깊은 앉기와 TPS 전투 중 관통 및 미술 인수는 미검증이다.

**의상 레이어** · 당시 Sway25 모델의 공용 [ActorBodyLayer](../../Assets/02.Scripts/GameActor/Component/Common/ActorBodyLayer.cs)가 `outfit`을 숨길 때 기존 피부와 착의용 목(NeckMesh25), 겹깃, 매화 장식 6개를 끄고 [Body25](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/Humanoid/Body25.fbx)에서 만든 [보정 메시](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Meshes/PlayerModel_BlackPlum25_Body25.asset)를 표시한다. [7종 비교](adult-body-layers.md)에서 피부 보정을 확인할 수 있다. BlackPlum_rig25의 Contour 25=1과 BP21_Ankle을 사용했다. 발목 아래는 구두를 유지한다. [Blender 레이어 사본](../../ArtSource/BlackPlum/Modular/02_blender/sway25/Sway25_Layers.blend)은 outfit의 모니터·카메라 스위치로 전환한다. 반영이 늦으면 프레임을 이동한다.

활성화한 플레이어 변형 사본에서 Renderer, GameObject, Scene 눈 아이콘의 숨김·복귀와 본 67개 연결, 정적 검사 통과. Unity 프리뷰에서 착의·숨김 정면과 후면 사선, 왼팔을 든 BakeMesh를 확인했다. 이후 겉옷 오브젝트 삭제 시에도 몸체가 표시되도록 수정했다. 원본 BlackPlum_anatomy25와 리그 편집본의 Contour 25 정점 16,766개와 NeckTint 색 값 차이 0, 내장 피부와 Body25.png 해시 일치. 기존 팔다리용 음영이 정점색을 무시해 Body25.mat에 목과 같은 CharacterSilk 피부 음영을 적용했다. 생성 프로젝트에서 누락된 MonsterIntro 소스 두 개를 임시 포함해 Actor 컴파일 통과. Unity MCP 응답 지연으로 삭제와 피부색 경계 재검증은 대기 중이다. 깊은 앉기와 TPS 전투 연속 동작은 사용자 테스트 대기. 상위 프리팹을 Build.cs.txt로 재생성하면 레이어 연결을 다시 확인한다.

**통합 전 제작 기록 · [Sway25 Humanoid (Arin 체격)](#여성형-humanoid-기준)** · [월드와 아트 위키](../wiki/world-art.md)

2026-12-20 사용자 지정으로 Arin 체격과 모션 보정에 뒷머리 하단과 바로 위 연결부 수정까지 반영한 버전을 작업 정본으로 확정했다. 이후 공용 골격으로 이식했다. 후속 작업은 [현재 상태](#현재-상태)의 통합본에서 이어간다.

[캐릭터 제작·검수 스킬](../../.claude/skills/uplayground-character-production/SKILL.md)에서 대상별 시작점과 재현 절차를 확인한다. [단계별 아트 자료](../../.claude/skills/uplayground-character-production/references/resources.md)는 원화 분리, Tripo 원본, Blender 조립과 부위별 세분화, 게임 검수를 구분한다. [Lite25](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Lite25/BlackPlum25_Lite.prefab)는 조형 비교용이다.

### 재현 기준 확인

성인 캐릭터의 스킨은 [Adult형 직접 제작 절차](../../.claude/skills/uplayground-character-production/references/production.md#성인용-스킨과-의상-분리)를 따른다. 검은 매화는 기존 25번 체형과 피부를 재사용한다. 피팅복이 포함된 초도 Tripo 몸체는 제작 이력과 원본 대조용으로 보존한다. 이번 변경은 제작 지침에만 적용했다.

[리토폴로지와 최적화 지침](../../.claude/skills/uplayground-character-production/references/topology.md)에 국소 면 재구성, 속성 전사, 감량·LOD와 프로젝트 모션 회귀 검사를 분리했다. Codex가 [Lite25 집계표](../../ArtSource/BlackPlum/Modular/04_review/lite25/Budget.csv)의 렌더러 14개를 다시 합산해 원본과 경량본의 삼각형·정점 합계가 각각 기록과 일치함을 확인했다. 이번 지침 변경에서 메시를 수정하거나 Unity 성능을 새로 측정하지 않았다.

사용자가 지정한 [정면·사선 일러스트](../../.claude/skills/uplayground-character-production/assets/illustration.png)는 기존 r003 얼굴과 SHA-256이 같다. [전신 4면도](../../.claude/skills/uplayground-character-production/assets/sheet.png)와 [두 단계 원문](../../.claude/skills/uplayground-character-production/assets/prompts.txt)을 스킬에 함께 보존했다. [화풍 유지 절차](../../.claude/skills/uplayground-character-production/references/style.md)에 따라 정면·사선의 인상을 전신과 게임 화면에서 대조한다. 캐릭터 간에는 표현 방식을 공유하고 고유 디자인은 대상 원화를 따른다. 이번 변경으로 새 캐릭터를 제작하거나 실시간 화풍을 검증한 이력은 없다.

2026-12-20 [Humanoid 제작과 대상 모션 비교](../../.claude/skills/uplayground-character-production/references/review.md#humanoid-제작과-대상-모션-비교)를 공통 절차로 지정했다. Codex가 Arin02·Equal02의 대기·달리기·질주·방어·일반 공격·강공격 클립 경로에서 읽은 메타 GUID를 현재 Player/Katana MotionSet 6종의 motionClip과 대조해 양쪽 12건 일치를 확인했다. 이전 촬영 자료를 재검사한 결과이며 현행 정본의 Unity 재생·물리 검수는 남아 있다.

구버전 정적 GLB 22개(헤어 05~10, 착의 13~18·20, 피팅 18·20·21, 양말 20·21, 체형 21~24)와 18·19단계 임시 촬영 PNG 129개·미리보기 HTML 1개를 정리했다. 합계 582,660,008바이트다. 과거 GLB 링크는 정리 표시로 바꿨다. 재출력에는 해당 Blender 편집본과 제작 스크립트를 쓴다. 19번 GLB는 후속 스크립트 입력이라 유지했다. Tripo 원본, 승인본, 25번 계열과 Unity 에셋은 보존했다.

Codex가 `check.py --sources`로 초도 7종과 얼굴 r02의 입력 이미지 29장·원본 GLB 8개를 생성 기록과 대조했다. SHA-256이 모두 일치했다. 최종 얼굴과 윗머리에 사용한 별도 제공 흉상은 이 검사 범위에서 제외한다.

2026-12-20 Codex가 [정적 검사](../../.claude/skills/uplayground-character-production/scripts/check.py)로 로컬 제작 자료 일부, 정본의 Avatar·메시 참조와 물리 컴포넌트 수, [플레이어 변형](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab)의 부모·정의, 주소·성장·노드 ID, [얼굴](../../Assets/04.Images/UI/Portrait/Player_Mukhwa_SmallIcon.png)과 [전신](../../Assets/04.Images/UI/Portrait/Player_Mukhwa_Full.png) 연결을 확인했다. 임시 폴더에서 공유 Silk11로 뒷머리를 재생성해 저장본과 일치했고 기존 면 반전은 0개였다. 이번 스킬 정리에서는 Unity와 Blender를 다시 실행하지 않았다. 변경 후 TPS 물리와 해금·교대·저장 복원, UI와 미술 판정은 사용자 테스트 대기다.

## 인게임 액터 발급

Unity 편집 모드에서 이전 저장 이름 BlackPlum, Mukhwa, 숫자 14가 모두 묵화로 복원되고 이름·이명·두 초상화·의상 레이어가 연결된 것을 확인했다. 스킬 트리 검증 오류 0건. 저장 호환을 위해 기존 BlackPlum. 노드 ID 28개와 제작 원본 경로는 유지한다. 실제 저장 파일을 통한 교대·로드는 사용자 테스트 대기다.

묵화(墨花)는 플레이어 `Mukhwa`(14)이며 이명은 검은 매화다. [출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab)은 공용 Humanoid 골격을 사용하며 [전용 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Mukhwa.asset)를 연결한다. 주소는 `Player/Definition/Mukhwa`와 `Player/Model/Mukhwa`다. 아린의 카타나 기술과 성장 기준을 공유하며 성장 기록과 스킬 노드 ID는 분리했다. 사용자 제공 정면 원화를 ImageGen으로 편집한 [투명 초상화](../../Assets/04.Images/UI/Portrait/Player_Mukhwa_SmallIcon.png)를 파티 얼굴과 궁극기 얼굴에 연결했다. 사용자 제공 전신 원화의 정면을 ImageGen으로 편집한 [전신 스프라이트](../../Assets/04.Images/UI/Portrait/Player_Mukhwa_Full.png)(887×1774, 투명 PNG)를 파티에 연결했다. Unity에서 아린과 묵화의 전신·얼굴 참조가 각각 분리된 것을 확인했다. 게이지는 아린 자료를 임시 사용한다. 실제 UI 크기에서 얼굴 잘림과 가장자리는 사용자 검수 대기다. 기존 스폰과 새 게임 선택지는 그대로다.

Unity 정상 컴파일 후 카탈로그와 두 주소 연결, 유효한 Humanoid, MagicaCloth 5개, 스크립트 누락 0개, 스킬 트리 검증 오류 0건을 확인했다. 격리 프리뷰 인스턴스에서 ID 14, 정본 뒷머리 17,524정점, 성장·스킬 트리 각 1개 연결을 확인했다.

**사용자 테스트 대기** — Boot 씬에 미저장 변경이 있어 Play에 진입하지 않았다. 격리 저장에서 아린으로 시작해 개발 치트 `unlockCharacter`에 `Mukhwa`을 지정한다. 파티 편성 후 두 캐릭터를 교대로 조작하고 저장·로드 후 성장과 장비가 섞이지 않는지 확인한다. TPS 달리기·급정지·급회전·카타나 공격에서 머리 연결부 벌어짐, 떨림, 의상 관통과 접지를 확인한다. 최종 미술 판정은 별도다.


**Lite25 · 전신·헤어 비교 정본 (사용자 외형 조형 검수 통과)**. 이전 버전과 실제 스폰 설정은 보존한다. [이전 리그 요청 기록](../전달용/BlackPlum25_hair_next_prompt.md)

- [정본 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Lite25/BlackPlum25_Lite.prefab)의 표시 렌더러 14개 합계를 Unity에서 확인했다. 삼각형 214,763 → 71,567개(33.32% 유지), 정점 177,516 → 74,247개다. 헤어는 45,380 → 12,900개다. 이전 버전 Veil25와 Mist25, 숨긴 메시, 실제 스폰은 유지했다. 자동 LOD 전환은 추가하지 않았다.
- [전신](../../ArtSource/BlackPlum/Modular/04_review/lite25/Overview.jpg) · [정수리](../../ArtSource/BlackPlum/Modular/04_review/lite25/Crown.jpg) · [측면](../../ArtSource/BlackPlum/Modular/04_review/lite25/Side.jpg)은 왼쪽 Mist25, 오른쪽 Lite25다. [Unity 대기 회전 영상](../../ArtSource/BlackPlum/Modular/04_review/lite25/Idle360.mp4)은 Lite25 단독이다. 재감량 때 소매 경계와 신발 입구를 보호해 검은 얼룩과 돌출을 줄였다. 신발과 치마 윤곽, 가는 머리카락에는 미세한 차이가 남는다.
- [부위별 수치](../../ArtSource/BlackPlum/Modular/04_review/lite25/Budget.csv) · [Blender 표면 검사](../../ArtSource/BlackPlum/Modular/04_review/lite25/Surface.txt) · [재생성 절차](../../ArtSource/BlackPlum/Modular/02_blender/lite25/README.md). 감량 후 퇴화면 0개. 기본 자세에서 원본 정점과 감량 표면 간 거리의 95백분위는 얼굴 0.449 mm, 헤어 0.599 mm, 의상 1.094 mm다. 의상 최대 오차는 8.86 mm다. 프리뷰는 천 물리를 끈 상태다. 실플레이 변형, MagicaCloth, FPS는 미검증이며 사용자 테스트 대기다.

## 여성형 Humanoid 기준

**뒷머리 하단과 연결부까지 정본 반영 · 물리 동작 검수 대기**

[Unity 후면](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/RearJoin.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/RearJoinSide.png)의 왼쪽은 [하단 통과본](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/RearTips2.png), 오른쪽은 연결부 수정본이다. 굵은 옆머리를 위에서부터 안으로 모으고 가는 다발의 시작점을 좁혀 가로 단차를 줄였다. 메시 로컬 높이 1.110m 이하 정점의 위치·속성·스킨 데이터는 통과본과 동일하다. 물리 미구동 정지 프리뷰이며 아래 인게임 영상은 수정 전이다.

공유 Silk11에서 [정본 전용 메시](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Meshes/Silk11_Rear.asset)와 [메타](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Meshes/Silk11_Rear.asset.meta)를 분리했다. [재생성 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/rear_tips.py)가 후면 하단의 두꺼운 면을 안쪽으로 줄이고 248개 모발 다발을 추가한다. 기존 5열 40본으로 후면 하단과 새 모발의 웨이트를 보간했다. Unity에서 17,524정점(+4,960), 21,917삼각형(+4,464), 본 119개, 블렌드셰이프 6개, 서브메시 1개 확인. 정지 기준 기존 면 반전과 퇴화면 0개. 재생성 해시 일치. 앞머리, Tall과 이전 버전, 스폰 유지. 사선에서 가는 결의 계단 현상이 남아 있다. 실제 TPS에서 달리기와 급회전 후 물리 변형, 치마 관통, 깜빡임과 성능을 확인한다.

[통합 전 Sway25 모델 보관본](../../ArtSource/BlackPlum/Mukhwa_PreMerge_20261231.zip) · [기존 체격 사본](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/Humanoid/PlayerModel_BlackPlum25_Tall.prefab) · [Blender와 재현 절차](../../ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/README.md)

[인게임 비교 영상](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/Game.mp4) · [연속 촬영](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/Continuous.mp4) · [체격 변경 전후](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/BeforeAfter.mp4) · [비교 이미지](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/Game.jpg) · [310프레임 측정표](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/InGamePairs.csv)

- Sway25 전용 Humanoid에 Arin의 관절 중심과 축을 반영했다. 손가락 길이는 Sway25를 유지한다. Unity 매핑 51개 누락 0개, 표시 스킨 14개, MagicaCloth 5개. 검은 Arin의 오른손·가슴 제약과 같은 오프셋, 월드 배율 1이다. 루트 배율은 0.857156, 실효 humanScale은 Arin 0.8303174, Sway25 0.8303181이다. 프리팹은 비활성이고 검수 인스턴스에만 Arin 정의를 할당한다. 발소리·장비·글라이더 컴포넌트를 연결했으나 상호작용 장비와 전체 교체 기능은 검증하지 않았다.
- RiverBasin4km 격리 새 게임에서 실제 플레이어 모델만 교체했다. 가상 패드 입력, 공용 모션·IK와 물리, 별도 관찰 카메라를 사용했다. 플레이 중 조정한 값을 종료 후 프리팹에 반영하고 다시 읽었다. 최종 촬영 Equal02·03·Rear 총 1,619프레임에서 물리 5/5 실행. 세션 오류 1건이 기록됐다. 천 교차 판정이나 최종 TPS 카메라 검수는 별도다. 시간대·입력 지속 프레임이 다르며 연속 영상은 첫 공격을 맞췄다.
- 일반 공격 29, 방어 36, 강공격 39프레임에서 양손·검 소켓 위치 차이 중앙값은 각각 0.1mm 미만이다. 일반 공격 진입 구간을 포함하면 왼손 최대 14.88mm 차이가 있다. 두 모델 모두 전력 전진 시 카타나 달리기 8프레임 후 질주한다. 영상은 동작 진입을 맞추고 원속도를 유지했다. 달리기·질주 검 소켓 차이 중앙값은 26.6·33.9mm다. 후면 일반 달리기는 첫 정규화 시간이 0.097819와 0으로 달라 발이 어긋난다. [근접 시간 비교](../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/ArinRear_EqualRear.csv)에서도 62쌍의 발목 차이 중앙값은 humanScale 보정 후 좌 0.050·우 0.043이다. 완전 일치 미달.
- 평지 대기 첫 60프레임 밑창 중앙값은 이전 Sway01 좌우 −15.93/−16.19mm에서 Equal03 −0.04/−0.01mm로 개선됐다. Equal03 111 달리기 시작 왼쪽 −42.11mm, Equal02 309 강공격 오른쪽 −23.96mm, EqualRear 104 일반 달리기 왼쪽 −12.38mm는 남는다. Arin03 148도 왼발 끝이 기준점 아래 22.56mm다. 지면과 구두 검사로 양말·구두 사이 교차를 판정할 수 없다.
- **사용자 자세·미술 검수 대기.** 새 리그의 이동 위상과 동적 접지, 양말·무릎·치마·노리개 교차, 머리 끝과 흔들림, 얼굴·그림자·가슴 및 전신 메시 검수는 남았다. 이전 1,582프레임과 편집 모드 프리뷰는 이 리그의 통과 근거로 쓰지 않는다. Lite25, 이전 Sway와 실제 스폰은 유지한다.

## Sway25 검수 사본

[Sway25 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/BlackPlum25_Sway.prefab) · [메타데이터](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/BlackPlum25_Sway.prefab.meta) · [Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/sway25/Sway25.blend) · [재생성·검사 절차](../../ArtSource/BlackPlum/Modular/02_blender/sway25/README.md) · [전신](../../ArtSource/BlackPlum/Modular/04_review/sway25/Overview.jpg) · [원본과 비교](../../ArtSource/BlackPlum/Modular/04_review/sway25/BodyPair.jpg)

**이전 리그 기록.** [기존 42개 실패 프레임 재검사](../../ArtSource/BlackPlum/Modular/04_review/sway25/Recheck.csv)에서 교차가 사라졌으나 전용 모션의 자세가 공용 여성형과 달라 시험을 중단했다. Arin·Honoka의 다발을 참고해 머리끝 3,679점의 층과 폭을 조정했다. 왼발 안쪽 68점과 노리개 웨이트 66점을 수정했다. Lite25에서 파생한 Arc25와 감량 전 Mist25 원본을 이용했다. 정본, 이전 버전, 실제 스폰과 원본 애니메이션은 유지했다. Unity에서 표시 렌더러 14개를 다시 읽어 본·재질·스크립트 누락 0개와 Humanoid 아바타 연결을 확인했다.

| 표시 범위 | Lite25 | Sway25 | 증감 |
|---|---:|---:|---:|
| 전신 삼각형 | 71,567 | 86,370 | +14,803 |
| 전신 정점 | 74,247 | 85,353 | +11,106 |
| 긴 머리 Silk11 삼각형 | 12,900 | 17,453 | +4,553 |
| 긴 머리 Silk11 정점 | 9,245 | 12,564 | +3,319 |

### 머리와 그림자

[같은 조명과 자세의 얼굴·정수리·후면](../../ArtSource/BlackPlum/Modular/04_review/sway25/HeadPair.jpg) · [조명 방향별 비교](../../ArtSource/BlackPlum/Modular/04_review/sway25/FaceLight.jpg) · [그림자 단계 비교](../../ArtSource/BlackPlum/Modular/04_review/sway25/ShadowSteps.jpg)

- 뒷머리 5열 × 8본을 연결하고 양옆 2열 × 6본은 따로 흔들리게 했다. 52개 본에 MagicaCloth 2의 관성과 복원력, 회전 제한, 충돌체를 적용했다. [위팔 위치에 따른 보정](../../Assets/02.Scripts/Manager/Actor/ActorClothContactShapes.cs)으로 긴 머리 6개와 목덜미 2개의 셰이프를 구동한다. [접합부](../../ArtSource/BlackPlum/Modular/02_blender/sway25/join.py)는 감량 전 공통 경계 612지점의 바인드 포즈와 웨이트를 일치시켰다. 회전 중 가늘게 접히던 잔가닥의 정점 199개는 0.420 mm 이내에서 폭을 보정했다.
- [전용 셰이더](../../Assets/06.Shaders/CharacterSilkShadow.shader)가 머리의 전방과 우측을 기준으로 [얼굴 SDF 16장](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Textures/FaceSDF.png)을 보간한다. Blender에서 광선으로 계산한 [앞머리의 가림](../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/Textures/FringeOcclusion.png)은 수평 5방향과 고도 3개에 대응한다. 모발에는 다발 사이 가림과 빛 방향에 따른 명암을 적용했다. 정면과 양쪽 측광에서 효과별 픽셀 차이를 확인했다.

### 저고리와 치맛단

[가슴 부위 기본·단색 재질 비교](../../ArtSource/BlackPlum/Modular/04_review/sway25/Tailoring.jpg) · [단면 9방향](../../ArtSource/BlackPlum/Modular/04_review/sway25/Profile.csv) · [메시별 검사](../../ArtSource/BlackPlum/Modular/04_review/sway25/Topology.csv)

- 왼쪽 Lite25, 오른쪽 Sway25다. 카타나 대기 0.5초, 천 물리를 정지한 Unity 프리뷰다. 감량 전 몸판과 소매를 복원하고 동정과 허리띠를 유지하면서 [앞판](../../ArtSource/BlackPlum/Modular/02_blender/sway25/blouse.py)을 둥글게 다듬었다. 6 mm 구간의 윤곽 기울기 변화는 모든 방향에서 줄었으며 최댓값은 52.22°에서 14.43°가 됐다. 어깨와 팔꿈치도 펼쳐 몸판에 파고드는 소매를 정리했다.
- 오른쪽 자수 위의 구멍을 두 겹 모두 메웠다. [치맛단 지지 본 12개](../../Assets/02.Scripts/Manager/Actor/ActorClothHem.cs)가 올라오는 무릎을 따라 열리며 양쪽 물리 본의 움직임을 나눠 받는다. 고름과 노리개의 웨이트를 조정하고 구두와 장식의 중복 삼각형을 정리했다. 손과 무릎의 웨이트를 다듬고 양말과 구두에 같은 발목 회전 비율을 써서 뒤축이 접히거나 양말이 뚫고 나오는 현상을 줄였다.
- 재질별 퇴화·동일 위치 중복 삼각형과 인덱스 기준 세 면 이상 공유 변·방향 오류는 0개다. UV 절개와 독립된 겹단, 장식을 하나로 용접하면 의상과 신발에서 다중 공유 변과 방향 차이가 남는다. 위치 병합 결과는 별도 열에 기록했다.

### 대기와 방어 접지

[전용 컨트롤러](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/BlackPlum25_Sway_Katana.controller) · [대기](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/BlackPlum25_Sway_KatanaIdle.anim) · [방어](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/BlackPlum25_Sway_Guard.anim) · [동일 시점의 위치 비교](../../ArtSource/BlackPlum/Modular/04_review/sway25/Stance.csv)

- 원본의 근육 곡선과 양방향 0.18초 전환을 유지하고 복제한 두 클립의 발 IK 목표만 다시 계산했다. 프리팹 루트의 평면을 기준으로 하며 월드 지형을 추종하는 설정은 변경하지 않았다.
- Unity 프리뷰에서 각 프리팹에 같은 입력을 60fps로 560프레임씩 적용했다. 대기·방어·두 전환을 포함한 밑창의 최대 높이 오차는 Lite25 51.802 mm, Sway25 0.005 mm 미만이다. 방어 자세를 유지할 때 좌우 발목과 발끝의 수평 변위 상한은 7.825 mm에서 0.035 mm 미만으로 줄었다. 양손과 머리, 가슴 본의 위치는 모두 일치했다.

### 이전 리그의 발 IK 적용 직후 실패 기록

[1,102프레임의 검사 기록](../../ArtSource/BlackPlum/Modular/04_review/sway25/Retest.csv)에는 0부터 시작하는 프레임 번호와 부위별 교차 삼각형 쌍의 수를 담았다. 대기와 방어는 전용 클립이다. 달리기와 강공격은 임시 컨트롤러에서 보유 팩의 외부 클립을 방어 상태에 넣은 변형 시험이다. 모두 MagicaCloth 5개가 유효했고 긴 머리·목덜미와 상의 교차, 몸판·소매의 자가 교차, 모발 접합 오차가 없었다.

| 조건 | 프레임 | 판정 |
|---|---:|---|
| 고개 회전 30fps | 190 | 9개 항목 통과 |
| 급회전·순간이동 24fps | 192 | 9개 항목 통과 |
| 달리기·방어·강공격 30fps | 240 | 왼쪽 양말과 구두 3프레임, 무릎과 치마 7프레임에서 교차 |
| 고속 동작 60fps | 480 | 왼쪽 양말과 구두 6프레임, 무릎과 치마 14프레임, 치마와 노리개 17프레임에서 교차 |

- 세 항목 중 하나라도 겹친 프레임은 중복을 빼면 42개다. 치맛단 열림 한계를 높인 오프라인 실험에서는 30fps 강공격의 무릎 관통이 사라졌다. 이 값은 사본에 아직 반영하지 않았다. 노리개와의 간격, 구두 입구의 변형을 함께 다듬고 두 방향 회전까지 다시 확인해야 한다. 외부 달리기·강공격을 전용 발 IK에 그대로 넣으면 발높이 편차도 크다. 실제 전투용 모션으로 연결하지 않았다.
- 맵 초기화 때 `Terrain_1_4`의 나무 원본과 ID 표 불일치가 발생했다. 사본 생성 이후 새 오류는 0건이며 기존 CharacterSilk 재질 Enum 표시와 그래픽 링 버퍼 부족 경고가 각각 한 번 있었다.
- 기존 영상은 발 IK 적용 전이다. Sway25.blend와 ReviewMotion.npz는 이후 교차 보정본의 FinalN 240프레임으로 갱신했다. 새 Humanoid 골격은 별도 파일이다.

### Sway25 교차 재현 조건

RiverBasin4km 격리 저장 세션에서 검수용 인스턴스만 사용했다. 카타나 대기에서 시작해 루트 모션은 끄고 1초간 예열했다. 아래 두 시험은 각각 8초다. [전용 컨트롤러](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Sway25/BlackPlum25_Sway_Katana.controller)의 메모리상 오버라이드에서 `Guard` 상태의 클립만 [달리기](../../Assets/ExternalAssets/AnimationOnly/Anime%20Katana%20Combat%20Pack/Animations/In_Place/AS_Anime_KC_Run.fbx) → 전용 방어 → [강공격](../../Assets/ExternalAssets/AnimationOnly/Anime%20Katana%20Combat%20Pack/Animations/In_Place/AS_Anime_KC_Charge_Attack.fbx) 순서로 교체했다. 두 상태의 발 IK와 0.18초 전환은 유지했다. 프레임 번호는 0부터 시작하며 각 프레임을 기록한 뒤 아래 입력을 적용했다.

| 조건 | 시작 위치와 최대 속도 | 달리기 켬·끔 | 방어 교체·켬·끔 | 강공격 교체·켬·끔 |
|---|---|---|---|---|
| 동작 촬영 30fps | (2319.75, 36.01, 954.5), 3.8 m/s | 22·75 | 90·97·120 | 135·142·185 |
| 고속 동작 60fps | (2319.6, 36.08, 953), 5.6 m/s | 45·150 | 180·195·240 | 270·285·371 |

- 시간 `t`는 프레임 번호를 fps로 나눈 초다. `S(x) = Mathf.SmoothStep(0, 1, x)`로 두면 전방 속도는 최대 속도에 `S((t-0.75)/0.22) × S((2.65-t)/0.23)`을 곱한 값이다. 매 프레임 아래의 각도로 먼저 회전하고 전방 속도를 fps로 나눈 거리만큼 전진했다.
- 30fps의 Y축 회전각은 도 단위로 `50S((t-1.35)/0.58) − 80S((t-2)/0.57) + 30S((t-3.5)/0.6)`이다. 촬영용 인스턴스의 오른손 손가락은 23–95, 142–209프레임에 대기 그립을 유지했다. 남은 반대 회전과 넓은 회전은 각각 이 회전각의 −1배와 1.5배, 최고 속도 4.25와 4.8 m/s를 쓴다.
- 60fps는 `−70S((t-1.32)/0.51) + 115S((t-1.97)/0.47) − 45S((t-3.5)/0.5)`이다. 오른손 보정은 적용하지 않았다.
- [검사 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/sway25/verify_motion.py)의 순서대로 본 119개, 치맛단 본 12개, 표시 메시 6개의 베이크 정점은 프리팹 로컬 좌표로 기록했다. 셰이프 가중치 8개와 재질에 전달한 월드 공간 머리 전방·우측 벡터도 프레임마다 기록했다. [집계 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/sway25/metrics.py)는 여섯 동작의 기록과 개별 검사 결과를 모두 읽는다. 새 측정과 기존 실패 기록은 구분한다.
- 실패 당시 `liftLimit`은 1.45, `idleAngle`은 0.126이었다. 보정 후에는 1.57과 0.113이다. 임시 계산에서 두 값을 1.57과 0.113으로 바꾸면 30fps의 164–175프레임에서 무릎과 치마가 겹치지 않았다. 이후 노리개 웨이트도 함께 조정했다. 값은 라디안이며 [실시간 치맛단](../../Assets/02.Scripts/Manager/Actor/ActorClothHem.cs)과 [Blender 계산](../../ArtSource/BlackPlum/Modular/02_blender/sway25/hem.py)의 대응 변수는 각각 `limit`, `dead`다.

### 발 IK 적용 전 검수 자료

[고정 조명 360도](../../ArtSource/BlackPlum/Modular/04_review/sway25/Idle360.mp4) · [실시간 물리 8초](../../ArtSource/BlackPlum/Modular/04_review/sway25/SwayPlay.mp4) · [고개 회전 6.33초](../../ArtSource/BlackPlum/Modular/04_review/sway25/HeadTurn.mp4) · [앞 사선 원본](../../ArtSource/BlackPlum/Modular/04_review/sway25/PlayFront.jpg) · [뒤 원본](../../ArtSource/BlackPlum/Modular/04_review/sway25/PlayRear.jpg) · [동작별 수치](../../ArtSource/BlackPlum/Modular/04_review/sway25/Motion.csv) · [프레임별 수치](../../ArtSource/BlackPlum/Modular/04_review/sway25/Frames.csv)

아래 본문 수치와 영상은 접지 사본 연결 전의 검사다. Motion.csv와 Frames.csv는 이후 교차 보정본의 기록이다. RiverBasin4km 격리 저장 세션에서 검수용 인스턴스를 별도 카메라로 촬영했다. 대기와 방어는 기존 클립이다. 달리기와 강공격은 보유 카타나 팩의 클립을 임시 컨트롤러에서 재생했다. 촬영본은 오른손 손가락에 대기 그립을 유지했다. 고개 돌리기는 대기 클립의 메모리 사본에서 머리·목 근육만 변경했다. 실제 파티 조작, 공격 판정, 무기 모션 이식과 프레임 성능은 검증 범위에 포함하지 않았다.

- 30fps 동작 세 번과 고개 회전, 60fps 빠른 달리기, 24fps 급회전과 순간이동을 합쳐 1,582프레임이다. 누락 없이 다섯 MagicaCloth가 유효했다. 촬영본에서 상체에 고정한 위치 대비 뒷머리 끝의 최대 변위는 달리기 114.05 mm, 감속 79.54 mm, 강공격 84.41 mm다.
- Unity에서 직접 베이크한 정점으로 [교차 검사](../../ArtSource/BlackPlum/Modular/02_blender/sway25/verify_motion.py)를 실행했다. 긴 머리·목덜미와 상의, 치마 본판·자수와 다리, 치마와 노리개 가동부, 고름과 앞판, 소매까지 이어진 몸판 7,244면 내부의 교차가 모두 0건이다. 고정 매듭과 독립된 겹단은 제외한다. 헤어 접합 오차는 0 mm다. Blender에서 같은 240프레임을 재생하면 접합 오차는 0.001 mm 미만이며 Unity 스킨과의 최대 차이는 0.42 mm다.
- 첫 맵 진입 중 사본 생성 전에 Editor가 한 번 종료됐다. Unity 복구 사본과 기존 Boot 씬의 내용이 같음을 확인하고 보존했다. 이후 정상 세션에서 사본을 띄우기 전 발생한 `Terrain_1_4`의 나무 원본과 ID 표 불일치는 월드 쪽 미해결 건이다. 검수 사본 생성부터 촬영 종료까지 새 오류와 경고는 0건이었다. 세션 종료와 Boot 편집 모드 복귀를 확인했다.

사용자 검수에서는 회전할 때 모발의 반사광, 감속 후 잔진동, 눈가의 그림자, 옆에서 본 앞판의 부드러움을 확인한다. Player·Addressables 빌드는 실행하지 않았다.

## Arc25 헤어 검수 사본

[Arc25 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Arc25/BlackPlum25_Arc.prefab) · [Blender 편집용 메시](../../ArtSource/BlackPlum/Modular/02_blender/arc25/Arc25.blend) · [재생성](../../ArtSource/BlackPlum/Modular/02_blender/arc25/README.md) · [토폴로지 수치](../../ArtSource/BlackPlum/Modular/04_review/arc25/Audit.txt) · [와이어](../../ArtSource/BlackPlum/Modular/04_review/arc25/Wire.jpg)

Lite25가 전신·헤어 정본이다. Arc25는 미술 검수 대기로 스폰에 연결하지 않았다. 원래 위치와 UV·본 웨이트 조합의 누락은 두 메시 모두 0개다. Lite25의 감량 전 자료에서 접힌 부분의 이웃을 복원하고 정수리·옆머리·등 뒤 다발의 법선과 정점색을 완화했다. 두 메시의 삼각형 연결은 다시 구성했다. 프리팹은 이름과 두 메시 참조만 다르다. 기존 재질과 나머지 렌더러는 그대로 쓴다.

| Unity 표시 대상 | Lite25 삼각형 / 정점 | Arc25 삼각형 / 정점 |
|---|---:|---:|
| face_r02 (얼굴과 윗머리) | 24,120 / 23,350 | 29,100 / 27,283 |
| Silk11 (긴 머리와 잔가닥) | 12,900 / 9,245 | 16,300 / 11,490 |
| 전신 | 71,567 / 74,247 | 79,947 / 80,425 |

- 같은 위치를 합쳐 검사한 두 메시에서 중복 면 쌍 55 → 0, 세 면 이상이 공유하는 변 96 → 0, 퇴화면과 방향 오류 0. 열린 변은 각각 190개와 5,284개다. 가는 가닥과 절개가 포함되며 모든 열린 경계와 자기 교차를 판정한 결과는 아니다. 감량 전 Mist25 선택 영역 정점에서 각 메시 표면까지 로컬 거리 95백분위는 윗머리 1.954 → 1.550 mm, 뒷머리 0.608 → 0.435 mm다. 윗머리 최대 4.429 mm가 남는다.
- Unity에서 Arc25 메시 두 개, 기존 재질, 본 각 67개, 정점 수와 같은 탄젠트 수를 확인했다. 카타나 대기 0.5초, 왼쪽 Lite25, 오른쪽 Arc25다. [정면](../../ArtSource/BlackPlum/Modular/04_review/arc25/Front.jpg) · [사선 A](../../ArtSource/BlackPlum/Modular/04_review/arc25/Right.jpg) · [사선 B](../../ArtSource/BlackPlum/Modular/04_review/arc25/Left.jpg) · [측면 A](../../ArtSource/BlackPlum/Modular/04_review/arc25/SideA.jpg) · [측면 B](../../ArtSource/BlackPlum/Modular/04_review/arc25/SideB.jpg) · [정수리](../../ArtSource/BlackPlum/Modular/04_review/arc25/Crown.jpg) · [후면 근접](../../ArtSource/BlackPlum/Modular/04_review/arc25/Rear.jpg) · [후면](../../ArtSource/BlackPlum/Modular/04_review/arc25/Back.jpg)
- [대기 회전](../../ArtSource/BlackPlum/Modular/04_review/arc25/Idle360.mp4)은 천을 끈 Unity 프리뷰 30fps 95프레임이다. [스킨 표본](../../ArtSource/BlackPlum/Modular/04_review/arc25/Motion.jpg)은 대기·방어·달리기·차지 공격 순이다. 단독 클립 표본 일부에서 검과 손이 떨어져 보인다. 장착과 전투 연동은 변경하지 않았다.
- RiverBasin4km 격리 Play에서 촬영용 복제본과 별도 카메라로 확인한 [근접](../../ArtSource/BlackPlum/Modular/04_review/arc25/Game0.png) · [후면](../../ArtSource/BlackPlum/Modular/04_review/arc25/Game1.png) · [천 물리 16컷](../../ArtSource/BlackPlum/Modular/04_review/arc25/Cloth.jpg). 위부터 달리기·대기·방어·차지 공격이다. 클립 직접 전환 전후 Magica Cloth 5개가 활성·유효였다. 표본에서 큰 다발 이탈은 보이지 않았다. 복제본 생성 전 Terrain_1_4 나무 원본 ID 불일치 오류 1건이 발생했고 촬영 뒤 같은 오류 수를 확인했다. 실제 조작 중 연속 관통·끝단 떨림, 근접 하이라이트, 성능과 미술 품질은 사용자 테스트 대기다.

## 이전 버전과 당시 검증 기록

**Mist25 · 정수리와 가르마 보정 · 감량 전 원본**

[정수리 확대](../../ArtSource/BlackPlum/Modular/04_review/mist25/StudioCrown.jpg) · [측면과 사선](../../ArtSource/BlackPlum/Modular/04_review/mist25/StudioSide.jpg) · [정면과 후면](../../ArtSource/BlackPlum/Modular/04_review/mist25/StudioOverview.jpg) · [Blender 회전](../../ArtSource/BlackPlum/Modular/04_review/mist25/Studio360.mp4) · [편집본](../../ArtSource/BlackPlum/Modular/02_blender/mist25/Mist25.blend) · [생성기](../../ArtSource/BlackPlum/Modular/02_blender/mist25/mist.py) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Mist25/BlackPlum25_Mist.prefab) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Mist25/Mist25.fbx)

- 왼쪽 Fiber25, 오른쪽 Mist25. 정수리 겹친 면을 함께 낮추고 사선에서 솟은 가르마 모서리를 다듬었다. 가닥 38개의 정점색·법선을 바탕 모발과 섞었다. 고정 자세 회전은 30fps 180프레임이다. 후방 사선에서 가르마 사이의 짧은 틈과 평평한 끝이 일부 남는다.
- [FBX 대조](../../ArtSource/BlackPlum/Modular/04_review/mist25/FBX.txt)에서 Fiber25 대비 삼각형·UV·본 웨이트와 눈앞 위치·색 일치. face_r02는 88,161삼각형, Silk11은 45,380삼각형으로 유지했다. [Blender 21자세](../../ArtSource/BlackPlum/Modular/04_review/mist25/Poses.txt)에서 윗머리 자기 교차와 검사 대상 옷·꽃 관통 0건. 잔머리끼리의 교차는 제외했다. 정본과 스폰은 유지했다.
- 새 프리팹의 두 메시 GUID와 기존 재질·천 연결을 파일에서 대조했다. Unity 자동 임포트 후 face_r02와 Silk11이 Mist25.fbx를 사용하고 기존 재질·본 67개·탄젠트를 유지하는 것을 조회했다. 표시량은 214,763삼각형 유지, 정점은 177,515 → 177,516개다. 다른 Play 세션 사용으로 Mist25의 Unity 촬영과 실시간 천 검증은 대기 중이다.
**Fiber25 · 측두부 단면과 잔머리 개선 · 사용자 검수 대기**

[Unity 확대 비교](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Side.jpg) · [네 단계 비교](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Iterations.jpg) · [정면·정수리·후면](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Overview.jpg) · [대기 회전](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Idle360.mp4) · [RiverBasin4km](../../ArtSource/BlackPlum/Modular/04_review/fiber25/InGame.jpg) · [근접 원본](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Game90.png) · [후면 원본](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Game181.png)

[Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/fiber25/Fiber25.blend) · [생성기](../../ArtSource/BlackPlum/Modular/02_blender/fiber25/fiber.py) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Fiber25/BlackPlum25_Fiber.prefab) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Fiber25/Fiber25.fbx) · [FBX 대조](../../ArtSource/BlackPlum/Modular/04_review/fiber25/FBX.txt) · [21자세](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Poses.txt)

- 확대 비교 왼쪽은 Luster25, 오른쪽은 Fiber25다. 네 단계 비교는 Veil25, Luster25, Fiber25 초안, 최종 검수본 순서다. 카타나 대기 0.5초로 맞췄다. 꽃 반대편 다발에 굴곡을 만들고 잔머리 38개를 추가했다. 초안의 굵은 줄을 가늘게 다듬고 뒤로 뜨던 끝을 안쪽으로 감았다. 가까이서 보면 가르마 옆 모서리와 가는 선이 일부 남는다.
- Veil25 대비 기존 정점의 UV·본 웨이트와 눈앞 위치·색 일치. 뒤쪽 끝을 포함해 최대 이동 11.08 mm. Blender 21자세에서 윗머리 자기 교차와 검사 대상 의상·꽃 관통 0건. 바탕과 잔머리의 겹침 허용, 잔머리끼리는 제외. Unity 두 메시 모두 Fiber25.fbx, 기존 재질과 본 67개, 탄젠트 확인. 전체 212,103 → 214,763삼각형, 174,777 → 177,515정점. Silk11은 42,720 → 45,380삼각형, 27,179 → 29,915정점. 정본·실제 스폰 변경 없음.
- Unity 프리뷰는 천을 끈 대기 두 주기 30fps 190프레임과 [방어·정지·달리기·공격 표본](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Motion.jpg)이다. RiverBasin4km 격리 세션의 촬영용 복제본에서 Magica Cloth 5개 활성·유효 확인. [실시간 천 24컷](../../ArtSource/BlackPlum/Modular/04_review/fiber25/Cloth.jpg)은 위 두 줄이 75도, 아래 두 줄이 145도다. 각 각도에서 달리기 2장, 정지 4장, 방어 4장, 공격 2장 순이다. 클립 직접 재생으로 실제 조작과 연속 관통·떨림 판정은 사용자 테스트 대기. 복제본 생성 전 맵 로딩에서 Terrain_1_4 나무 원본 ID 불일치 오류 1건이 발생했다.

**Luster25 · 꽃 장식 반대편 옆머리 검수본 · 사용자 검수 대기**

[Blender 전후](../../ArtSource/BlackPlum/Modular/04_review/luster25/Studio.jpg) · [고정 조명 회전](../../ArtSource/BlackPlum/Modular/04_review/luster25/Studio360.mp4) · [무채색](../../ArtSource/BlackPlum/Modular/04_review/luster25/Clay.jpg) · [와이어](../../ArtSource/BlackPlum/Modular/04_review/luster25/Wire.jpg) · [Unity 1차 비교](../../ArtSource/BlackPlum/Modular/04_review/luster25/UnityFirstPass.jpg) · [편집본](../../ArtSource/BlackPlum/Modular/02_blender/luster25/Luster25.blend) · [생성기](../../ArtSource/BlackPlum/Modular/02_blender/luster25/luster.py) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Luster25/BlackPlum25_Luster.prefab) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Luster25/Luster25.fbx)

- 각 쌍의 왼쪽은 Veil25, 오른쪽은 Luster25다. 얼굴과 한 메시인 옆머리에서 면 단위 요철과 구운 흰 띠가 겹쳤다. 정점은 최대 1.15 mm 이완하고 법선과 정점색의 텍스처 혼합률을 조정했다. 앞쪽 가는 반사선과 다발 사이 골은 남겼다. 공용 셰이더·재질·스폰 변경 없음.
- [FBX 재수입 대조](../../ArtSource/BlackPlum/Modular/04_review/luster25/FBX.txt)에서 삼각형 인덱스·UV·웨이트 일치. 눈 앞쪽 위치·색과 Silk11 위치 변화 없음. [Blender 21자세](../../ArtSource/BlackPlum/Modular/04_review/luster25/Poses.txt)에서 윗머리 자기 교차와 윗머리·외곽 가닥의 검사 대상 옷·꽃 관통 0건. 외곽 가닥과 바탕의 겹침은 허용하며 가닥끼리의 교차는 미판정.
- Unity 1차 프리뷰는 카타나 대기 0.5초, 천 꺼짐. 두 메시 모두 Luster25.fbx와 기존 재질, 본 67개, 탄젠트 확인. 표시량은 212,103삼각형 유지, 174,777 → 174,780정점. Silk11은 42,720삼각형·27,179정점 유지. 윗머리 포함 face_r02는 88,161삼각형, 71,738 → 71,741정점. 이후 정수리 교차와 잔머리 투영을 보정했다. 최종 비교와 회전은 Blender 고정 자세다. 다른 작업의 Play 사용으로 최종 Unity 재임포트 수치·Idle 회전·RiverBasin4km 촬영·실시간 천과 방어·전환·이동·공격은 미검증.

**이전 헤어 정본 · Veil25**

Veil25는 이전 헤어 비교용으로 보존한다.

[후면 확대](../../ArtSource/BlackPlum/Modular/04_review/veil25/Rear.jpg) · [Unity 비교](../../ArtSource/BlackPlum/Modular/04_review/veil25/UnityCompare.jpg) · [대기 회전](../../ArtSource/BlackPlum/Modular/04_review/veil25/Idle360.mp4) · [Blender 검사](../../ArtSource/BlackPlum/Modular/04_review/veil25/Blender.txt) · [편집본](../../ArtSource/BlackPlum/Modular/02_blender/veil25/Veil25.blend) · [생성기](../../ArtSource/BlackPlum/Modular/02_blender/veil25/veil.py) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Veil25/BlackPlum25_Veil.prefab) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Veil25/Veil25.fbx)

- 왼쪽 Wisp25와 오른쪽 Veil25를 카타나 대기 0.5초에 비교했다. 측후면에 떠 있는 다발을 가늘게 다듬고 끝과 뿌리의 밝은 경계를 법선과 색으로 완화했다. 회전 시 겹치던 구간은 폭을 유지했다. 후면 오른쪽 윤곽에는 짧은 한 가닥이 남는다.
- 정면 정점 변위 0. 목선과 기존 스폰은 유지했다. Blender 21자세에서 바탕 메시 자기 교차와 검사 대상 의상·꽃 관통 0건. 외곽 가닥과 바탕 모발은 겹치며 가닥 사이 교차는 판정에서 제외했다.
- Unity에서 face_r02와 Silk11 모두 Veil25 FBX와 본 67개를 확인했다. Silk11은 43,656 → 42,720삼각형, 전체는 212,103삼각형과 174,777정점이다. 영상은 천 물리를 끈 Unity 프리뷰 30fps 190프레임이다. RiverBasin4km 실플레이와 Magica Cloth 이동·공격 변형은 미검증이다.

## 이전 헤어 작업 기록

**Wisp25 · 측후면 모발과 끝단 분리**
[Unity 후면 확대](../../ArtSource/BlackPlum/Modular/04_review/wisp25/Rear.jpg) · [Unity 여덟 각도](../../ArtSource/BlackPlum/Modular/04_review/wisp25/UnityCompare.jpg) · [Unity 대기 회전](../../ArtSource/BlackPlum/Modular/04_review/wisp25/Idle360.mp4) · [Blender 비교](../../ArtSource/BlackPlum/Modular/04_review/wisp25/Comparison.jpg) · [편집본](../../ArtSource/BlackPlum/Modular/02_blender/wisp25/Wisp25.blend) · [생성기](../../ArtSource/BlackPlum/Modular/02_blender/wisp25/wisp.py) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Wisp25/BlackPlum25_Wisp.prefab) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Wisp25/Wisp25.fbx)

- 왼쪽 Strand25, 오른쪽 Wisp25. 등 뒤 바탕 모발을 좁히고 끝을 짧게 거뒀다. 정수리에서 귀 뒤로 감기는 40개와 등 뒤에서 갈라지는 64개의 얇은 가닥을 더했다. 뿌리는 두상 안에 넣고 끝의 폭·방향·길이를 달리했다. 기본 다발과 외곽 가닥 사이에 겹침이 있으며 가까이에서 일부 굵은 다발 경계가 보인다.
- Unity에서 검수 프리팹의 Silk11만 Wisp25로 교체했다. face_r02는 Strand25를 그대로 참조하며 목, 의상, 꽃, 재질, 텍스처, 스폰은 유지했다. Silk11은 29,688 → 43,656삼각형, 16,086 → 27,660정점이다. 윗머리 추정치를 합치면 약 105,134삼각형이다. 표시 스킨 합계는 199,071 → 213,039삼각형, 163,684 → 175,258정점이다. 본과 바인드 포즈는 67개다.
- [Blender 검사 기록](../../ArtSource/BlackPlum/Modular/04_review/wisp25/Blender.txt)에서 바탕 메시 고개 21자세 자기 교차 0건, [별도 외곽 가닥 검사](../../ArtSource/BlackPlum/Modular/02_blender/wisp25/check.py)에서 같은 21자세의 저고리·겹깃·꽃 장식 교차 0건. 추가 후 UV 면적 0과 겹침 0건. Unity 프리뷰는 카타나 대기 0.5초 비교와 대기 2주기 회전 30fps 190프레임이다. 천 물리는 껐다. 실시간 Magica Cloth, 실제 TPS 거리의 가는 가닥 깜빡임과 달리기·공격 관통은 검증하지 않았다.

**Strand25 · 헤어만 경량화·명암 수정 · 사용자 검수 대기**
[Curve25 왼쪽과 Strand25 오른쪽 비교](../../ArtSource/BlackPlum/Modular/04_review/strand25/Comparison.jpg) · [정수리](../../ArtSource/BlackPlum/Modular/04_review/strand25/StudioStrand360.jpg) · [Blender 회전](../../ArtSource/BlackPlum/Modular/04_review/strand25/Hair360.mp4) · [편집본](../../ArtSource/BlackPlum/Modular/02_blender/strand25/Strand25.blend) · [생성기](../../ArtSource/BlackPlum/Modular/02_blender/strand25/strand.py) · [Unity 검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Strand25/BlackPlum25_Strand.prefab) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Strand25/Strand25.fbx)

- 기존 Curve25 제작 단계를 재현한 뒤 윗머리에서 짧은 모서리를 합치고 긴 머리의 완만한 단면을 줄였다. 정수리·측후면에 구워진 각진 명암은 모발 내부 정점색과 텍스처 혼합 비율을 조절해 완화했다. 일부 밝은 다발의 경계는 보인다. 원본 텍스처와 셰이더는 유지했다.
- Silk11은 47,882 → 29,688삼각형, 얼굴과 윗머리가 합쳐진 face_r02는 104,691 → 88,161삼각형이다. 헤어에서 총 34,724삼각형을 줄였다. 제작기의 면 분류 기준으로 윗머리 후보 61,478개를 합치면 약 91,166삼각형이다. 이는 피부가 섞인 경계가 있는 추정치다.
- [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/strand25/Blender.txt)에서 Blender 고개 21자세 교차 0건, UV 면적 0·겹침 0건, FBX 재임포트 본 67개. Curve25와 비교한 얼굴 통합 메시의 잔존 44,299정점은 위치와 본 웨이트가 일치했다. 목 4,448정점 위치와 턱선 4,788정점, 눈 주변 앞머리 색을 보존했다.
- 프리팹은 이름과 두 메시의 FBX 참조만 바꿨다. 실제 스폰 미변경. 비교와 영상은 Blender 고정 자세 촬영이며 30fps 6초, 천 물리 꺼짐. 다른 작업이 Unity 플레이 중이라 강제 임포트하지 않았다. Unity 로드 및 실시간 변형, 기존 이동·공격 관통 재검증은 미수행이다.

**Curve25 · 헤어 곡면 검수본 · 미술 사용자 검수 대기**
[RiverBasin4km 비교](../../ArtSource/BlackPlum/Modular/04_review/curve25/Comparison.jpg) · [정면](../../ArtSource/BlackPlum/Modular/04_review/curve25/Curve0.jpg) · [정수리](../../ArtSource/BlackPlum/Modular/04_review/curve25/Curve360.jpg) · [후면](../../ArtSource/BlackPlum/Modular/04_review/curve25/Curve181.jpg) · [인게임 대기 회전](../../ArtSource/BlackPlum/Modular/04_review/curve25/Idle360.mp4) · [Blender 비교](../../ArtSource/BlackPlum/Modular/04_review/curve25/Studio.jpg) · [Blender 회전](../../ArtSource/BlackPlum/Modular/04_review/curve25/Studio360.mp4) · [무채색](../../ArtSource/BlackPlum/Modular/04_review/curve25/Clay.jpg) · [와이어](../../ArtSource/BlackPlum/Modular/04_review/curve25/Wire.jpg)

- [편집본](../../ArtSource/BlackPlum/Modular/02_blender/curve25/Curve25.blend)과 [생성기](../../ArtSource/BlackPlum/Modular/02_blender/curve25/curve.py)는 Smooth25 제작 데이터를 사용한다. Blender 5.2에서 smooth25/BlackPlum_tripo25.blend를 배경으로 열고 생성기에 `-- verify export`를 전달하면 curve25의 편집본과 FBX만 다시 쓴다. [Unity 검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Curve25/BlackPlum25_Curve.prefab)에서 두 메시를 [Curve25.fbx](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Curve25/Curve25.fbx)로 교체했다. 원래 face_r02는 Smooth25, Silk11은 Flow25를 참조했다. 두 Flow25 재질, 공용 셰이더, 원본 텍스처, 스폰과 목 메시는 유지했다.
- 정면과 높이 1,480mm 이하의 face_r02 위치 차이는 0이다. 윗머리 7,195개 정점을 최대 1.45mm 이동하고 다발별 법선을 완화했다. 긴 머리의 굴곡에는 단면을 더 남기고 끝단 깊이와 폭을 조정했다. 무채색에서도 보이던 뒤통수의 거친 반사광이 완화됐다. 밝은 사선에서는 정수리의 구운 명암과 가닥 경계가 여전히 각져 보인다. 텍스처와 셰이더의 기여도는 분리 측정하지 않았다.
- 표시 합계는 233,023 → 233,795삼각형, 180,779 → 181,196정점이다. 긴 머리 전용 Silk11은 47,110 → 47,882삼각형, 24,919 → 25,333정점이다. 윗머리와 얼굴이 공유하는 face_r02는 104,691삼각형 유지, 80,000 → 80,003정점이다. 양쪽 모두 바인드 포즈 67개, UV0·정점색·탄젠트 수가 정점 수와 일치한다. 법선과 탄젠트 내적 절댓값 최대치는 Silk11 0.00025 이내, face_r02는 기존과 같은 0.976으로 일부 직교 오차가 남는다.
- [Blender 검사](../../ArtSource/BlackPlum/Modular/04_review/curve25/Blender.txt)에서 고개 21자세 교차 0건, UV 면적 0과 겹침 0건. [Unity 스킨 검사](../../ArtSource/BlackPlum/Modular/04_review/curve25/Unity.txt)는 천 물리와 셰이더 변위 제외. 대기 95·방어 89·회전 보간 전환 44프레임 교차 0건. 헤어 612점, 목 139점 이음 최대 오차는 전 검사에서 0.00074mm 미만이다. 별도 휴머노이드 Run과 Double Slash 클립에서 검사 대상 간 교차가 각각 9/15 → 8/15, 84/91 → 84/91프레임이다. 달리기에서는 다발 자기 교차와 옷깃, 베기에서는 긴 머리·머리·목과 의상 관통까지 남는다. 실전 공격 합격 보류.
- 비교 왼쪽은 Smooth25, 오른쪽은 Curve25다. RiverBasin4km 격리 플레이 중 촬영용 복제본에 카타나 대기 0.5초를 적용했다. 인게임 영상은 카메라 한 바퀴 동안 대기 2주기를 30fps로 표본화했다. Blender 영상은 같은 Unity 스킨 변위를 편집본에 대응시킨 고정 조명 검수용이며 의상은 근사 대응이다. 두 영상 모두 천 물리 꺼짐. 실제 TPS 조작과 미술 합격은 사용자 테스트 대기다.
- [각도별 전후 겹쳐 보기](../../ArtSource/BlackPlum/Modular/04_review/curve25/index.html)에서 같은 위치를 확대 비교할 수 있다. 동영상 2개 모두 디코딩 기준 190프레임, 6.33초다. 정면의 앞머리 가림과 목선은 유지됐다. 회전 표본에서 뒤통수의 큰 돌출은 보이지 않았고, 모든 프레임의 반사광 연속성이나 끝단 떨림까지 판정한 것은 아니다.
- Magica Cloth 2는 원본과 수정본 모두 활성 BoneCloth 5개다. MC2_Hair는 HairRoot, MC2_Locks는 LeftLock·RightLock, 각각 콜라이더 7개로 연결됐다. 실시간 물리 검사는 Editor 연결 중단으로 실행 기록을 얻지 못했고 다른 작업의 플레이 세션을 보존했다. 실시간 다발 벌어짐·끝단 떨림·어깨와 깃 관통 검증은 남았다.
- 검증 도중 Editor의 TextureStreamingManager 네이티브 충돌 후 연결이 복구됐다. 촬영 세션에서 Terrain_1_4의 나무 원본과 ID 표 불일치가 기록됐고 이후 씬 전환 중 Title 복구 오류도 발생했다. 헤어 변경과의 인과관계는 미확인이다. 원본과 검수 아트는 기존 Git 제외 경로에 있어 로컬 파일 보관이 필요하다.

**Smooth25 · 목 곡면과 피부 명암 검수본** · [Smooth25 인게임 6컷](../../ArtSource/BlackPlum/Modular/04_review/smooth25/InGame.png) · [Unity 비교 왼쪽 Neck25, 오른쪽 Smooth25](../../ArtSource/BlackPlum/Modular/04_review/smooth25/Comparison.png) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Smooth25/BlackPlum25_Smooth.prefab) · [Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/smooth25/C/BlackPlum_retopo25.blend)

- 턱선 정점을 고정하고 목 윗부분 4구간을 반분했다. 얼굴과 목의 접합부를 함께 계산해 법선을 부드럽게 하고, 목 옆의 급격한 명암 변화를 정점색으로 완화했다. 동정 안쪽 118개 정점은 최대 0.81mm 조정했다. 기존 헤어, 공용 셰이더, 원본 텍스처와 스폰 참조를 유지했다. Unity 표시량은 231,911 → 233,023삼각형, 180,219 → 180,779정점이다.
- [Blender 21자세·UV 검사](../../ArtSource/BlackPlum/Modular/04_review/smooth25/Blender.txt)와 [Unity 대기 95·방어 89·전환 44프레임](../../ArtSource/BlackPlum/Modular/04_review/smooth25/Unity.txt) 검사 범위에서 교차 0건. Unity 프리뷰에서 같은 조명과 대기 0.5초로 비교했다. RiverBasin4km 플레이 중 촬영용 복제본에 같은 자세를 적용해 전신·근접·후면을 촬영했다. 전신과 후면은 촬영 높이를 18mm 낮췄다. 가까이서 보면 동정 끝의 좁은 틈이 남는다. 천 물리와 오간자 셰이더 변위는 제외했다. 실제 TPS 이동·전투 및 미술 품질은 사용자 테스트 대기다.


**Neck25 · 목과 동정 수정본** · [왼쪽 Flow25, 오른쪽 Neck25](../../ArtSource/BlackPlum/Modular/04_review/neck25/Comparison.png) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Neck25/BlackPlum25_Neck.prefab) · [Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/neck25/C/BlackPlum_retopo25.blend)

- 옷을 숨긴 무채색 모델에서도 턱 밑 목선이 급격히 벌어졌다. 목 옆면의 폭을 높이에 따라 조정하고 안쪽 깃을 목에 가깝게 감았다. 턱선 정점, 헤어, 재질, 실제 스폰 참조는 유지했다. Unity 표시량은 231,911삼각형과 180,219정점으로 동일하다.
- [Blender 21자세](../../ArtSource/BlackPlum/Modular/04_review/neck25/Blender.txt)와 [Unity 대기 95·방어 89·전환 44프레임](../../ArtSource/BlackPlum/Modular/04_review/neck25/Unity.txt)에서 검사한 교차 0건. 접합 정점 간격 최대 0.000617mm. Unity 프리뷰에서 같은 조명과 대기 0.5초로 비교했다. RiverBasin4km 플레이 중 촬영용 복제본에 같은 자세를 적용해 전신·근접·후면을 촬영했다. 전신과 후면은 촬영 높이를 18mm 낮췄다. 깃 끝에 작은 여유가 남는다. 천 물리와 오간자 셰이더 변위는 검사에서 제외했다. 이동·전투와 미술 품질은 사용자 테스트 대기다.


**Flow25 · 목선과 측후면 헤어 검수 후보** · [전후 비교](../../ArtSource/BlackPlum/Modular/04_review/flow25/compare.html) · [회전 영상](../../ArtSource/BlackPlum/Modular/04_review/flow25/Idle360.mp4) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Flow25/BlackPlum25_Flow.prefab) · [Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/flow25/C/BlackPlum_retopo25.blend)

- 무채색에서도 목 양쪽의 삼각형이 보였다. 목과 동정 사이로 어두운 안쪽이 드러나며 밝은 동정과 대비된다. 몸판 교차와 큰 고개 회전을 고려해 깃 안쪽만 최대 2.35mm 좁히고 최대 1.65mm 높였다. 목과 깃이 붙지 않도록 여유를 남겼다.
- Silk25의 얼굴·앞머리 메시, 조형과 머리 원본 텍스처를 유지했다. 측후면의 긴 다발을 휘고 가는 다발과 끝단을 분리했다. 굴곡이 큰 구간은 단면을 더 남기고 결을 다시 베이크했다. 전용 재질의 측후면 모발 결 값은 0.84, 공용 CharacterSilk의 기본값은 0이다. 표시 메시 14개, 정점 179,324 → 180,219개, 삼각형 230,187 → 231,911개. 실제 스폰 참조는 유지했다.
- [Blender 21자세 및 UV](../../ArtSource/BlackPlum/Modular/04_review/flow25/Blender.txt) · [Unity 대기 95·방어 89·왕복 전환 44프레임](../../ArtSource/BlackPlum/Modular/04_review/flow25/Unity.txt). 검사 범위의 자기 교차와 저고리·겹깃·장식 교차 0건, 최대 경계 틈 0.000617mm. 오간자 셰이더의 정점 이동은 검사에서 제외했다. RiverBasin4km 비교 촬영과 스킨 검사는 복제본의 천 물리를 끈 상태다. 변경한 머리와 깃의 실시간 물리·전투 중 관통 및 미술 품질은 사용자 테스트 대기다.

**Silk25 · 피부와 오간자 검수 후보** · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Silk25/BlackPlum25_Silk.prefab) · [인게임 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/polish25/Silk/compare.html) · [회전 영상](../../ArtSource/BlackPlum/Modular/04_review/polish25/Silk/Idle360.mp4)

- Polish25에서 분리했다. 기존 스폰과 합격본 참조는 유지한다. CharacterSilk의 피부 반사광·볼 혈색 기본값은 0이다. 얼굴·목은 반사광 0.63, 혈색 0.68, 손과 팔은 반사광 0.48로 설정했다. 홍채·헤어와 장식은 밝기 보정에서 제외하도록 피부색을 판별한다.
- 원래 치마와 자수는 불투명하게 유지한다. OutfitLayers는 원래 의상 정점과 본을 공유하는 세 번째 서브메시다. 겉감은 최대 7mm 띄워 그리며 오간자 알파는 주름과 시선에 따라 달라진다. 텍스처 추가 없이 셰이더에서 결을 만든다. 표시 정점 179,324개, 표시 삼각형 226,924 → 230,187개(+1.44%). 추가 투명 패스 한 번과 의상 메시 사본 비용이 있다.
- RiverBasin4km에서 같은 자세로 6개 구도를 촬영했다. 대기 모션 190프레임은 임시 카메라와 물리를 끈 복제본을 사용했다. 빠른 이동 중 관통과 야간 조명 및 미술 검수는 사용자 테스트 대기다. 아래 228프레임 교차 결과는 Polish25 기준이다.
- [Silk25 리그와 Magica Cloth 2 실행 기록](../../ArtSource/BlackPlum/Modular/04_review/polish25/Silk/ClothLive.txt) — 휴머노이드 Avatar와 카타나 컨트롤러 유효, 스킨 메시 40개 본 참조·바인드 포즈 수 일치. 의상과 긴 머리의 보조 본 15개에 가중치 확인. BoneCloth 5개와 공유 캡슐 7개가 이미 연결돼 프리팹은 유지했다. RiverBasin4km 플레이에서 물리를 켠 임시 복제본으로 170프레임 동안 대기→방어→대기를 요청했고 측정 구간 131프레임 모두 5그룹이 활성 실행됐다. 기존 영상은 여전히 물리를 끈 촬영본이다.

[인게임 대기 모션 360도 영상](../../ArtSource/BlackPlum/Modular/04_review/polish25/Idle360.mp4) · [사선 사진](../../ArtSource/BlackPlum/Modular/04_review/polish25/Idle.jpg) — RiverBasin4km 플레이 중 임시 카메라로 Polish25의 카타나 대기 두 주기를 30fps, 190프레임으로 촬영했다. 천 물리와 HUD는 제외했다.

**Polish25 후보 · 사용자 미술 검수 대기** · [단계별 전후 비교와 Unity 8시점](../../ArtSource/BlackPlum/Modular/04_review/polish25/compare.html) · [회전 영상](../../ArtSource/BlackPlum/Modular/04_review/polish25/C/Turntable.mp4) · [Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/finish25/C/BlackPlum_retopo25.blend) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/Polish25/BlackPlum25_Portrait.prefab)

[제작 요청](../전달용/BlackPlum25_next_prompt.md)에 따라 [합격본 사본](../../ArtSource/BlackPlum/Modular/02_blender/finish25/approved/)을 분리했다. 원래 Unity 폴더의 기존 파일과 사본은 해시가 일치한다. 후보만 새 GUID를 사용하며 기존 게임 참조를 교체하지 않았다.

| Unity 표시 비용 | 합격본 | 후보 | 감소율 |
|---|---:|---:|---:|
| 삼각형 | 229,874 | 226,924 | 1.28% |
| 정점 | 180,871 | 179,324 | 0.86% |
| 긴 머리 삼각형 | 48,336 | 45,386 | 6.10% |
| 긴 머리 정점 | 25,571 | 24,024 | 6.05% |
| 표시 메시 | 14 | 14 | 0% |
| BC7 두 장의 Editor 메모리 합계 | 31,459,200 B | 31,459,200 B | 0% |

- 얼굴과 윗머리의 편집용 사각 면을 14,889개에서 16,992개로 늘렸다. 아래 얼굴의 3,836개와 게임용 분할·UV를 보존했다. 머리 104,691삼각형·80,000정점은 동일하다. 이음부의 UV 분리와 법선·정점색·가중치를 유지했다.
- 긴 머리의 인접 단면 중점 오차 한도 0.08/0.18/0.4mm에서 각각 920/2,950/14,940삼각형을 줄일 수 있었다. 끝단과 뿌리를 고정하고 0.18mm를 택했다. 0.4mm 시험본은 거리별 LOD 후보로만 비교했다. LOD 전환과 GPU 시간은 미검증이다.
- 피부의 저대비 얼룩을 완화하고 홍채·입술 색과 가는 경계의 대비를 소폭 조정했다. 긴 머리의 결 방향과 하이라이트, 광택을 조정했다. Unity BC7 13/12단계 밉맵 프리뷰에서 어두운 머리의 결이 약하고 속눈썹 가장자리에 계단이 남는다. 실제 이동 시 반짝임과 이음새, TPS 플레이·천 물리 및 새 미술 품질은 사용자 테스트 대기다.
- Blender 21자세에서 경계 최대 틈 0.000245mm, 자기 교차·의상 및 장식 교차 0건. 머리·목·긴 머리 UV 면적 0 및 겹침 0건. FBX 재수입 본 67개, Unity 스킨 메시 40개, 휴머노이드 Avatar 유효, 누락·셰이더 진단 0건.
- [Unity 변형 검사](../../ArtSource/BlackPlum/Modular/04_review/polish25/checks.json) · [표본 기록](../../ArtSource/BlackPlum/Modular/04_review/polish25/idle-guard.txt). 격리 프리뷰에서 대기 95·방어 89·왕복 전환 44프레임을 새로 구워 31쌍씩 검사했다. 머리·목·긴 머리 자기 교차와 저고리·깃·브로치 간섭 등 7,068건 중 교차 0건, 최대 틈 0.000617mm. 각 동작 첫 표본의 세 메시 퇴화 면 0건.

## 합격본 기준과 이전 검증

**25번 Adult형 · Tripo 원형 유지와 광대 아래 재토폴로지** · [전후 비교와 면 배치](../../ArtSource/BlackPlum/Modular/04_review/retopo25/compare.html) · [한 장으로 본 옆선](../../ArtSource/BlackPlum/Modular/04_review/retopo25/LowerFace.png) · [아래에서 본 턱선](../../ArtSource/BlackPlum/Modular/04_review/retopo25/Cheek-70.png) · [회전 영상](../../ArtSource/BlackPlum/Modular/04_review/retopo25/Turntable.mp4) · [Unity 정면](../../ArtSource/BlackPlum/Modular/04_review/retopo25/Unity0.png) · [Unity 사선](../../ArtSource/BlackPlum/Modular/04_review/retopo25/Unity40.png) · [Unity 측면](../../ArtSource/BlackPlum/Modular/04_review/retopo25/Unity94.png)

[사용자 제공 흉상](../전달용/anime%20girl%203d%20model.glb)의 얼굴, 앞머리와 정수리 표면을 직접 사용했다. 옆에서 광대 아래가 삼각형으로 패이고 귀밑에서 턱끝까지 주름처럼 보이던 구간을 원형에 다시 맞췄다. 입을 둘러싼 고리부터 양쪽 볼과 턱 아래까지 [사각 면 3,836개](../../ArtSource/BlackPlum/Modular/04_review/retopo25/Topology.png)를 배치했다. 윗머리는 같은 삼각 분할과 UV를 유지할 수 있는 곳을 [사각 면 11,053개](../../ArtSource/BlackPlum/Modular/04_review/retopo25/HairTopology.png)로 묶었다. 눈가와 가느다란 머리끝을 포함한 나머지는 삼각 면과 섞여 있다.

- [Blender 편집본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_retopo25.blend)은 얼굴을 선택한 상태로 열린다. 조각 모드에서 `face_r02`의 볼과 턱, 주변 피부, 머리카락을 면 세트로 구분했다. 원형의 눈·입·윗머리는 같은 메시이며 독립 표정이나 시선 제어용 리그는 없다. 흉상 아래의 목과 긴 머리 14다발은 저고리와 어깨에 맞춰 연결했다. `Silk11`도 다발별로 면 세트를 나눴다.
- Unity에서는 [Portrait 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Portrait.prefab)을 사용한다. [게임용 FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumPortrait25.fbx)는 기존 GUID `a47aa06c3891a524e83df13bd5221bd5`를 유지한다. 중복되는 옛 머리카락과 장식 렌더러 26개는 프리팹에서 껐다. FBX 단독으로 열면 이들이 함께 표시될 수 있다. 원형의 귀걸이와 머리핀, 기존 저고리의 꽃 장식을 사용한다.
- [CharacterSilk 셰이더](../../Assets/06.Shaders/CharacterSilk.shader)의 `BakedPortrait`를 머리, 목, 긴 머리 재질에 적용했다. [머리 텍스처](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumHead25.png)와 [연장부 텍스처](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumLengths25.png)가 만나는 곳은 정점색, 법선, 본 가중치를 공유한다. 목과 머리카락의 절단면에 누웠던 삼각형 5개는 경계 정점을 그대로 두고 옆면으로 이어지게 분할했다.

### 검증 범위

[측정값과 파일 해시](../../ArtSource/BlackPlum/Modular/04_review/retopo25/checks.json)에서 부위와 동작별 수치를 확인할 수 있다. 아래 거리는 원형 정점에서 Unity용 FBX를 다시 불러온 뒤 가장 가까운 삼각 면까지 잰 값이다. 단위는 mm다. 목과 어깨에 맞춘 부분에는 이 수치를 적용하지 않는다.

| 구간 | 표본 수 | 중앙값 | 95백분위 | 최댓값 |
|---|---:|---:|---:|---:|
| 광대 아래 중앙 | 19,454 | 0.017 | 0.053 | 0.110 |
| 턱 아래 | 7,041 | 0.014 | 0.049 | 0.126 |
| 얼굴 정면부 | 76,184 | 0.026 | 0.140 | 1.038 |
| 앞머리 주변 | 214,635 | 0.036 | 0.128 | 0.688 |

- Blender 5.2에서 재구성한 머리는 정점 52,564개, 삼각형 104,691개다. UV 분리 후 Unity 머리는 정점 80,000개다. 재수입한 FBX에서 비정상 모서리와 퇴화 면은 없었다. 머리·목·긴 머리의 편집본과 게임용 메시에서 UV 겹침 및 면적 0인 UV가 없었다. 고개를 돌리고 숙인 21자세에서 자기 교차와 의상·장식 8개와의 교차는 0건, 경계 751점의 최대 틈은 0.00025mm 이하다.
- Unity 프리뷰에서 휴머노이드 Avatar 유효, 본 67개, 스킨 메시 40개, 누락 스크립트·본과 셰이더 진단 0건을 확인했다. 표시 메시 14개의 삼각형 합계는 **229,874개**다. 전체 FBX는 238,934개로 이전의 144,791개보다 늘었다. LOD와 기기별 성능은 확인하지 않았다.
- Unity 프리뷰의 대기 95프레임과 방어 89프레임을 30fps로, 양방향 전환 44프레임을 60fps로 표본 추출했다. 각 프레임에 `BakeMesh`로 구한 정점을 사용했다. 인접 삼각형은 제외하고 머리·목·긴 머리의 자기 교차와 서로의 교차, 저고리·겹깃·브로치 각 부분과의 교차, 저고리와 겹깃의 교차를 검사했다. 31쌍 × 228프레임에서 교차 0건, 경계와 UV 분리점의 최대 간격 0.00062mm 이하다. 실시간 천 물리는 포함하지 않았다.
- 대기·방어 184프레임은 마지막 경계 수정 뒤 다시 추출했다. 수정 전후 FBX의 본 67개와 정점 155,017개의 위치·가중치가 같고, Unity의 대응 정점 좌표도 184프레임 모두 일치했다. 전환 44프레임은 수정 직전의 Unity 좌표에 최종 삼각 분할을 적용해 다시 검사했다. Unity 사진은 경계 5곳의 대각선 수정 전, Blender 사진과 회전 영상은 수정 후다.
- **사용자 테스트 대기** · 실제 TPS 카메라와 플레이, 실시간 천 물리. 새 텍스처의 미술 검수는 개선 후 별도로 진행한다. Player와 Addressables 빌드는 실행하지 않았다.

### 편집본과 재생성

[조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/retopo25/build.py)는 [이전 편집본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_tripo25.blend), [재구성한 표면과 UV](../../ArtSource/BlackPlum/Modular/02_blender/retopo25/shape.npz), 같은 폴더의 텍스처 2장을 입력으로 사용한다. `02_blender`에서 `blender -b BlackPlum_tripo25.blend --python-exit-code 1 -P retopo25/build.py -- verify`로 검사한다. `verify editable`은 편집본만, `verify export`는 편집본과 [내보낸 FBX](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlumRetopo25.fbx)를 다시 쓴다. Unity 경로에 자동으로 복사하지 않는다. 이전 [FBX, 프리팹과 재질](../../ArtSource/BlackPlum/Modular/02_blender/retopo25/Before/)은 별도 보관한다. 아트 파일과 검수 자료는 로컬 보관 대상이다.

## 이전 Tripo 참고 조형

**25번 Adult형 · Tripo 참고 조형** · [Unity 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/tripo25/compare.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/tripo25/After0.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/tripo25/After40.png) · [측면](../../ArtSource/BlackPlum/Modular/04_review/tripo25/After94.png) · [대기](../../ArtSource/BlackPlum/Modular/04_review/tripo25/Pose0.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/tripo25/Pose1.png)

[사용자 제공 흉상](../전달용/anime%20girl%203d%20model.glb)의 정점 투영과 제공 이미지를 참고해 눈의 세로 폭, 코끝, 입 폭, 턱 길이와 볼 윤곽을 조정했다. 가르마를 올리고 앞머리를 눈 사이로 갈라지게 만들었으며 옆머리의 외곽 폭을 줄였다. 기존 체형·의상·재질과 본을 유지했다.

[편집본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_tripo25.blend) · [이전 FBX 백업](../../ArtSource/BlackPlum/Modular/02_blender/BeforeTripoPortrait25.fbx) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Portrait.prefab). 아래 스크립트로 Blender 5.2에서 `-b BlackPlum_finish25.blend --python-exit-code 1 -P portrait25.py -- tripo verify export`를 실행하고 같은 폴더의 BlackPlumTripo25.fbx를 기존 BlackPlumPortrait25.fbx에 복사했다. 메타와 GUID는 유지했다. 아트 파일은 로컬 보관한다.

- Blender에서 목 경계 58점과 회전 21자세의 기존 5쌍 교차 검사를 통과했다. 기본 자세에서 꽃잎과 머리카락 교차 0건. 핀 고정축은 제외했다. FBX 재수입 결과 본 67개, 메시 40개, 삼각형 144,791개다.
- Unity에서 휴머노이드 Avatar 유효성, 렌더러 40개의 메시·본 수와 누락 본을 확인했다. 대기와 방어는 각 클립 중간 한 자세씩 BakeMesh로 확인했다. 측면에서는 가느다란 앞머리 끝에 계단 현상이 보인다. 이전 228장 연속 검사는 이번 조형에 재실행하지 않았다. 천 물리, 전환 중 관통, 실제 TPS 플레이와 미술 검수는 **사용자 테스트 대기**다.

## 이전 Portrait 기준과 검증 기록

**25번 Adult형 · 얼굴·헤어·저고리 개선본** · [기존 착의본·Arin과 비교](../../ArtSource/BlackPlum/Modular/04_review/portrait25/compare.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Front.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Turn.png) · [뒷머리](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Rear.png) · [필드 전신](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Field.png) · [필드 상체](../../ArtSource/BlackPlum/Modular/04_review/portrait25/FieldPortrait.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/portrait25/GuardDetail.png)

[기준 체형](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend)과 피부 원본, 21~24번 비교본은 유지했다. 25번의 [기존 착의본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_finish25.blend)을 바탕으로 [편집본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait25.blend)과 검사·내보내기 스크립트를 만들었다. 원본 메시 섬 순서를 사용한다. Blender 5.2에서 `-b BlackPlum_finish25.blend --python-exit-code 1 -P portrait25.py -- verify export`로 실행한다.

- 눈꺼풀과 속눈썹 뿌리를 함께 조정하고 홍채의 명암과 반사광을 분리했다. 코끝·입매·턱선과 목 경계 58개 정점의 위치와 가중치를 다듬었다.
- 이마와 눈썹이 보이도록 앞머리를 나누고, 옆머리는 방어할 때 소매를 피하도록 조정했다. 뒷머리는 넓은 다발을 엇갈리게 겹쳤다. 앞머리 아래의 그림자를 얼굴 정점색에 저장했다.
- 어깨선과 겹깃·고름의 위치를 맞추고 동정 옆에 두 줄의 실과 직조 무늬를 넣었다. 머리핀과 고름에 은매화 꽃잎·꽃술과 붉은 보석을 모델링하고 귀걸이 체인과 보석을 연결했다.

[Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Portrait.prefab)과 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Portrait.prefab.meta) · [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumPortrait25.fbx)와 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumPortrait25.fbx.meta) · [URP 셰이더](../../Assets/06.Shaders/CharacterSilk.shader)와 [메타](../../Assets/06.Shaders/CharacterSilk.shader.meta) · [외형 셰이딩](../../Assets/06.Shaders/CharacterPortrait.hlsl)과 [메타](../../Assets/06.Shaders/CharacterPortrait.hlsl.meta). 카타나 프리팹에서 파생했다. `Portrait_` 재질 12개만 `_SILK_PORTRAIT`를 사용한다. 아트 원본·사진·모델 폴더와 관련 메타는 Git 무시 대상이라 로컬에 보관한다.

| 확인 범위 | 결과 |
|---|---|
| Blender | 머리 좌우 최대 38도, 상하 최대 20도와 복합 회전을 포함한 21자세에서 머리카락과 얼굴·겹깃·의상, 겹깃과 얼굴·목의 교차 0건. 턱선 틈 0.001mm 미만. FBX 재수입 결과 본 67개, 메시 40개, 삼각형 141,695개. 기존 177,077개에서 약 20% 감소했다. |
| Unity 프리팹 | 휴머노이드 Avatar와 카타나 컨트롤러, 렌더러 40개의 메시·본 매핑 확인. 누락 스크립트와 해당 셰이더 진단 메시지 0건. Magica Cloth 2의 뒷머리·옆머리·치마·고름·노리개 5개 그룹과 공유 캡슐 7개 확인. 뒷머리 최종 조정 전 같은 리그에서 사전 데이터 생성 성공. |
| 대기→방어→대기 | Unity에서 초당 30장씩 대기 95장과 방어 89장, 실제 컨트롤러의 양방향 전환 구간은 초당 60장씩 44장을 추출했다. 228장의 변형 메시에서 13쌍씩 총 2,964회 검사해 교차 0건. 머리카락과 얼굴·의상·겹깃·목·꽃잎 다섯 묶음·보석, 겹깃과 의상·목, 목과 의상을 비교했다. 머리핀 고정축과 메시 내부의 자기 교차는 검사에서 제외했다. |
| 카타나 | 뒷머리 최종 조정 전 같은 리그의 방어 179회 표본에서 왼손 기준점과 LeftGrip 사이 최대 거리 약 0.0012mm, 축 오차 약 0.020도. 손가락별 표면 접촉은 별도다. |

사진은 천 물리를 끈 Unity 격리 프리뷰다. 필드는 RiverBasin4km의 지형과 주변 배경을 복제했다. Arin은 가독성 비교용으로만 같은 대기 클립과 조명에서 촬영하고 키에 따라 카메라를 조정했다. 개선본에 Arin의 메시·텍스처를 이식하지 않았다. 눈을 더 크게 뜨고 입꼬리가 약간 올라간 표정은 검수용 제안이다. 사용 중인 Play 세션과 스폰 설정은 유지했다. **사용자 테스트 대기** 항목은 실시간 천 물리와 이동·공격 시 관통, 손가락 접촉과 발 접지, 실제 TPS 거리의 가독성과 최종 미술 품질이다.

## 이전 외형 비교본

**25번 Adult형 외형 개선본** · [같은 조명의 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/finish25/compare.html) · [필드 전신](../../ArtSource/BlackPlum/Modular/04_review/finish25/Field.png) · [얼굴과 옷깃](../../ArtSource/BlackPlum/Modular/04_review/finish25/FieldPortrait.png) · [후면](../../ArtSource/BlackPlum/Modular/04_review/finish25/Back.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/finish25/Guard.png) · [양손](../../ArtSource/BlackPlum/Modular/04_review/finish25/Hands.png)

[편집용 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_finish25.blend) · 제작 스크립트 · [Unity 메시](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumFinish25.fbx)와 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumFinish25.fbx.meta) · [개선 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Finish.prefab)과 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Finish.prefab.meta) · [URP 셰이더](../../Assets/06.Shaders/CharacterSilk.shader). 모델 폴더의 프리팹과 Finish_ 재질 12개는 Git 무시 대상이라 로컬에 보관한다.

기준 체형과 피부 원본을 유지했다. 카타나 프리팹에서 파생해 소매·허리·치마의 주름과 고름 굴곡을 조정했다. 원래 UV와 별도로 기준 자세 좌표와 소재 구분을 저장했다. 머리카락 정점색과 결, 목과 턱의 음영, 눈동자 반사, 비단·은사·금속·보석·양말·구두의 광택을 분리했다. 기존 lilToon 프리팹은 비교용으로 보존한다.

Blender 기준 자세에서 의상과 몸·노출부·목·겹깃·머리카락 간 교차는 0건이다. 의상 자체의 겹침과 동작 중 관통은 이 수치에서 제외한다. FBX 재수입 시 본 67개, 메시 40개, 삼각형 177,077개를 확인했다. Unity에서 새 프리팹의 Magica Cloth 2 다섯 그룹 사전 데이터 생성 성공. 방어 179회 표본에서 왼손 기준점 최대 오차 약 0.0012mm, 축 약 0.020도. 손가락별 밀착은 별도 검수 대상이다.

필드 사진은 RiverBasin4km 지형과 주변 배경을 복제한 Unity 격리 프리뷰다. 사진에서는 천 물리를 껐다. 사용 중인 Play 세션과 실제 스폰 설정은 유지했다. 실시간 머리카락·치마·고름 움직임, 공격과 접지, 최종 미술 품질은 사용자 테스트 대기다.

## 카타나 리깅과 의상 물리

**검은 매화 25번 · Magica Cloth 2 설정 및 카타나 파지 적용** · [대기 전신](../../ArtSource/BlackPlum/Modular/04_review/cloth25/Idle.png) · [오른손](../../ArtSource/BlackPlum/Modular/04_review/cloth25/Hand.png) · [방어 전신](../../ArtSource/BlackPlum/Modular/04_review/cloth25/GuardFull.png) · [양손](../../ArtSource/BlackPlum/Modular/04_review/cloth25/Hands.png)

[카타나 변형 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Katana.prefab)과 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Katana.prefab.meta) · [전용 컨트롤러](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Katana.controller)와 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Katana.controller.meta) · [대기](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_KatanaIdle.anim)와 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_KatanaIdle.anim.meta) · [방어](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Guard.anim)와 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Guard.anim.meta). 기존 리깅 프리팹의 별도 변형이며 Git 무시 폴더에 로컬 보관한다.

뒷머리·옆머리·치마·고름·노리개에 BoneCloth 5개를 연결했다. 보조 본 15개와 끝점 7개를 사용하고 몸통·상완·허벅지 캡슐 7개를 공유한다. Unity 격리 프리뷰에서 Magica Cloth 2의 사전 빌드 데이터를 메모리에 생성해 다섯 그룹 모두 공용·개별 데이터 성공을 확인했다. 다른 Play 세션은 유지했다. 사진은 물리를 끈 파지 검수용이며 움직일 때의 치맛단 벌어짐과 헤어·장식 관통은 사용자 테스트 대기다.

프로젝트의 [카타나](../../Assets/03.Prefabs/Weapon/Katana/Weapon_Katana_01_Blade.prefab)를 오른손 KatanaGrip에 장착했다. 기존 Anime Katana Combat Pack의 AS_Anime_KC_Idle과 AS_Anime_KC_Block_01에서 전용 클립을 만들고 대기는 오른손, 방어는 양팔과 손가락을 보정했다. 두 손 기준점 간격 123mm. Animator의 Guard 불리언으로 대기→방어→대기 전환을 확인했다. 방어 클립을 초당 60회 간격으로 179회 측정한 왼손 기준점과 LeftGrip 간 최대 오차는 0.002mm 미만, 축 오차는 0.02도 이하다. 손가락 표면 전체의 접촉을 뜻하지 않는다. 공격·장비 교체·게임 입력 연결 및 실제 전투는 미검증이다.

## 기본 리깅본

**25번 겹깃 착의본 · 휴머노이드 리깅 및 Unity 격리 프리뷰 확인** · [일반 대기 보정본](../../ArtSource/BlackPlum/Modular/04_review/rig25/relaxed.png) · [카타나 대기](../../ArtSource/BlackPlum/Modular/04_review/rig25/katana.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/rig25/block.png)

[편집용 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_rig25.blend) · 제작 스크립트 · [Blender 변형](../../ArtSource/BlackPlum/Modular/04_review/rig25/pose.png) · [팔 벌림](../../ArtSource/BlackPlum/Modular/04_review/rig25/tpose.png) · [Unity FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumRig25.fbx)와 [임포트 설정](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumRig25.fbx.meta) · [리깅 프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumRig25.prefab)과 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlumRig25.prefab.meta) · [전용 대기](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Relaxed.anim)와 [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25_Relaxed.anim.meta). 기존 정적 프리팹과 별도이며 Git 무시 대상이라 로컬에 보관한다.

BlackPlum_lapel25 기반으로 Blender 원래 자세와 숨긴 25번 몸체를 유지하고 Unity에는 착의 메시만 T 자세로 내보냈다. 본 67개 중 휴머노이드 52개(손가락 30개 포함)와 머리카락·치마·고름·노리개 보조 본 15개다. FBX 재반입 시 메시 40개, 삼각형 177,077개. 내보내기 전 정점별 영향 본 1~4개, 가중치 합 1을 검사했다. 새로 임포트할 때 옆머리 LeftLock·RightLock을 눈에 연결하지 않는다. 목 메시는 NeckMesh25, 본은 Neck이다.

Unity에서 Avatar isHuman·isValid 참, 스킨 렌더러 40개에 누락 본·재질 없음. PlayableGraph로 Humanoid_Relaxed_Idle과 Anime Katana Combat Pack의 AS_Anime_KC_Idle, AS_Anime_KC_Block_01 자세를 확인했다. [공용 대기](../../ArtSource/BlackPlum/Modular/04_review/rig25/idle.png)에서는 손이 치마에 파고들어 양쪽 Arm Down-Up 곡선에 0.18을 더한 별도 클립을 만들었다. 전용 클립은 자동 연결하지 않았다. 방어 자세의 치맛단이 크게 벌어진다. 무기 파지·옷감과 머리카락 물리·동작 전 구간 관통·실제 플레이는 미검증이며 미술 검수는 사용자 테스트 대기다.

## 이전 정적 프리뷰

**25번 겹깃 착의본 Unity 정적 프리뷰 · 사용자 미술 검수 대기** · [전신](../../ArtSource/BlackPlum/Modular/04_review/unity25/Full.png) · [정면](../../ArtSource/BlackPlum/Modular/04_review/unity25/Portrait.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/unity25/Angle.png)

GLB 변환 스크립트로 아래 겹깃 수정본에서 [FBX](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25.fbx)와 텍스처 6장을 추출했다. [프리팹](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25.prefab) · [메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25.prefab.meta) · [FBX 메타](../../Assets/08.Models/Characters/Production/Player/Mukhwa/BlackPlum25.fbx.meta). 모델 폴더는 Git 무시 대상이므로 로컬 보관한다. 렌더러 40개에 MaehwaDew 재질에서 복제한 전용 lilToon 재질 12개를 연결했다. 얼굴은 경계선 완화를 위해 최대 4096, 무압축, 밉맵 해제로 설정했다. 헤어 색은 재질 색상으로 근사했다. 플레이 용도라면 텍스처 메모리와 원거리 표시를 재검토한다.

다른 작업의 Play 세션을 유지하면서 RiverBasin4km의 Terrain_4_1과 마을 주변 정적 메시를 Unity 격리 프리뷰 씬에서 사용했다. 위치 (2310.8, 36, 960.7) 부근, 촬영용 방향광 2개와 시야각 24도 카메라로 렌더했다. 실제 월드의 시간대별 조명과 후처리, 캐릭터 스폰, 리깅·동작은 미검증이다. 플레이어 교체와 맵 저장은 하지 않았다.

## 겹깃 제작 단계

**25번 겹깃·고름 수정본 · 사용자 미술 검수 대기** · [정면·사선 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/lapel25/index.html) · [전신](../../ArtSource/BlackPlum/Modular/04_review/lapel25/full.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_lapel25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_lapel25.glb) · [제작·검사](../../ArtSource/BlackPlum/Modular/02_blender/lapel25.py)

사용자 제공 원화와 직전 목둘레 수정본을 바탕으로 Blender에서 작업했다. 목 뒤부터 고름까지 이어지는 별도 메시 `Silk lapel 25`에 먹색 겹깃과 아이보리 동정을 재질로 구분하고 두께 0.85mm를 줬다. `outfit`의 `Tailoring 25` 키로 어깨 바깥선을 최대 10mm 높이고 고름 매듭과 매화 장식의 폭을 18% 줄였다. 몸체·피부·얼굴·헤어는 유지했다. 이전 상태 비교에는 아래 목둘레 수정본을 사용한다.

Blender 재개방 시 정지 자세에서 겹깃 자체 교차와 몸·목·얼굴·헤어·의상과의 교차는 0쌍이다. 기존 의상 내부 교차 7,846→7,799쌍, 신규 0쌍. GLB 재반입 시 메시 40개, 삼각형 177,077개, 재질 12개, 폭·깊이·높이 557×395×1,659mm. 겹깃 두 재질 유지, 겹깃 정점 오차 0mm, 의상 정점 오차 0.001mm 미만. 리깅 시 목 회전·팔 들기에서 겹깃과 고름의 밀착을 다시 확인한다. Unity 적용과 동작 검증은 미수행이다.

## 이전 목둘레 수정본

**25번 옷깃 수정본 · 사용자 미술 검수 대기** · [목둘레 전후와 전신](../../ArtSource/BlackPlum/Modular/04_review/collar25/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_collar25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_collar25.glb) · [제작·검사](../../ArtSource/BlackPlum/Modular/02_blender/collar25.py)

기존 착의본에서 몸체·헤어를 유지하고 깃을 최대 19mm 낮췄다. 동정과 겉깃을 안으로 당겨 사선에서 보이던 검은 틈을 좁혔다. `Outfit Fit 25`를 1로 유지하고 의상의 `Collar 25`를 0으로 두면 이전 착의본, 1이면 수정본이다. 목 옆 기준점 (±28, 0, 1382)mm에서 옷까지 거리는 각각 19.83→4.21mm, 23.50→3.83mm다. Blender 재개방 시 의상과 목·얼굴·몸체·노출부·헤어 교차 0쌍, 이전 착의본 대비 의상 내부 교차 추가 0쌍. 기존 내부 교차와 리깅 후 고개 회전·어깨 움직임은 별도 검수 대상이다. GLB 재반입 후 의상 정점 최근접 거리 최대 0.000032mm. Unity 미검증.

## 이전 착의본

**25번 착의본 · 정지 자세 피팅 반영, 사용자 미술 검수 대기** · [전후 및 전신](../../ArtSource/BlackPlum/Modular/04_review/fit25/index.html) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled25.glb) · [제작·검사](../../ArtSource/BlackPlum/Modular/02_blender/fit25.py)

25번 파일에 보관된 기존 의상의 저고리 앞판·겨드랑이·허리·치마 옆선·소매 끝과 고름을 조정하고 앞머리를 옷선에 맞췄다. `outfit`과 `Silk11`의 `Outfit Fit 25`를 함께 0으로 두면 기존 상태, 1이면 피팅 상태다. 착의 시 기존 목·노출부 메시를 표시하며 기준 몸체는 숨겨 보존한다. 기본 모델과 피부 재질은 수정하지 않았다.

Blender 재개방 후 기준 몸체 정점 일치. 정지 자세에서 전체 몸체와 의상 교차는 954→0쌍, 의상과 헤어·목·노출부 교차도 각각 0쌍이다. 원본 정점 위치를 0.01mm 단위로 묶어 접한 면을 제외한 의상 내부 교차는 7,855→7,846쌍이며 이 중 22쌍은 새로 발생했다. 리깅 시 내부 겹침과 팔을 들거나 몸을 비틀 때의 관통을 재검사한다. 화면에 표시한 메시 39개, 삼각형 171,417개, 재질 10개, 폭·깊이·높이 557×395×1,659mm. GLB 재반입 후 의상 정점 최근접 거리 최대 0.000032mm. 리깅과 Unity 적용·플레이 검증은 미수행이다.

## 기본 모델 채택 당시 기록

**2026-12-18 사용자 결정으로 전신 25번 Adult형의 조형과 피부 스킨을 검은 매화의 정식 기본 모델로 채택했다.** 이후 신체 수정·의상 피팅·리깅은 [25번 Blender 원본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend)의 `Contour 25` 값 1과 현재 피부 재질을 기준으로 한다. 22번의 크기를 유지한 형태다.

[채택한 피부 스킨 정면](../../ArtSource/BlackPlum/Modular/04_review/r25/25_skin_front.png) · [22·25 세 각도 비교](../../ArtSource/BlackPlum/Modular/04_review/r25/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.glb) · [제작 및 검사](../../ArtSource/BlackPlum/Modular/02_blender/volume25.py)

22번 몸체에 추가한 `Contour 25` 값 0은 22번, 1은 25번이다. 헤어와 모든 정점의 좌우 위치를 유지했다. 상체 앞면 최대 깊이는 두 모델 모두 131.35mm이며 고정 경계 안의 삼각형으로 계산한 체적 차이는 −0.031㎣다. 높이 1,170mm와 1,210mm의 ±2mm 구간에서 앞면 깊이가 각각 112.40→117.25mm, 129.62→127.08mm로 바뀌었다. Blender 재개방 후 정지 자세에서 몸체 자체 교차와 헤어 관통은 0건이다. GLB 재반입 시 메시 37개, 몸체 정점 최근접 거리 최댓값은 0mm다. 의상 피팅·리깅·Unity 검증은 미수행이다.

**24번 비교용 보존** · [세 각도 비교](../../ArtSource/BlackPlum/Modular/04_review/r24/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy24.blend) · 정적 GLB(구버전 출력물 정리) · [제작 및 검사](../../ArtSource/BlackPlum/Modular/02_blender/volume24.py)

[Proko의 인체 조형 강의](https://www.proko.com/course-lesson/how-to-draw-breasts-form-and-motion/)에서 대흉근과 겨드랑이로 이어지는 흐름을, [하부 주름 해부 연구](https://pubmed.ncbi.nlm.nih.gov/34998682/)에서 하부 경계의 구조를 참고했다. 23번에서 앞쪽 돌출이 두드러진다는 의견에 따라 22번의 상부 경사와 하부 곡률, 바깥쪽 폭을 각각 조절했다. 수치는 이 모델에서 정한 조형값이다.

22번의 기존 키는 유지하고 몸체 `Contour 24`와 헤어 `Contour Fit 24`를 함께 0으로 두면 22번, 1로 두면 24번이다. 몸체 정점 3,241개를 수정했다. 앞면 최대 깊이는 131.35→133.56mm다. 높이 1,170mm와 1,210mm의 ±2mm 구간에서 가장 앞선 정점 깊이는 각각 112.40→122.64mm, 129.62→128.54mm다. Blender 재개방 후 정지 자세의 몸체 자체 교차와 헤어 관통은 0건이다. GLB 재반입 시 메시 37개, 몸체 정점의 최근접 거리 최댓값은 0mm였다. 의상 피팅·리깅·Unity 검증은 미수행이다.

**23번 비교용 보존** · [22·23 비교](../../ArtSource/BlackPlum/Modular/04_review/r23/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy23.blend) · 정적 GLB(구버전 출력물 정리) · [제작 및 검사 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/volume23.py)

21번 기준 앞쪽 최대 19mm, 양옆 각각 최대 6mm 늘렸다. 몸체의 `Bust Volume 23`과 헤어의 `Bust Fit 23`을 함께 1로 설정했다. Blender 재개방 후 정지 자세의 몸체 자체 교차와 헤어 관통은 0건이다. GLB 재반입 시 메시 37개, 몸체 정점의 최근접 거리 최댓값은 0mm였다. 의상 피팅·리깅·Unity 적용은 미수행이다.

**22번 비교용 보존** · [정면·사선 비교](../../ArtSource/BlackPlum/Modular/04_review/r22/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy22.blend) · 정적 GLB(구버전 출력물 정리) · [제작 및 검사 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/volume22.py)

21번 Adult형의 몸체에 상대 셰이프 키 `Bust Volume 22`를 추가했다. 0은 기존 형태, 1은 수정본이다. 정점 2,589개를 앞쪽 최대 7mm, 좌우 바깥쪽 각각 최대 2.1mm 이동했다. Blender 재개방 시 목표 위치와 일치했고 정지 자세에서 몸체 자체 교차와 몸체·헤어 교차는 0건이다. GLB 재반입 시 메시 37개, 몸체 정점의 최근접 거리 최댓값은 0mm였다. 비교 화면만 무채색 재질을 썼다. 의상 피팅·리깅·Unity 적용은 미수행이다.

**21번 Adult형은 이전 기준으로 보존한다.** [21번 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy21.blend) · 21번 정적 GLB(구버전 출력물 정리). 피팅형과 니삭스형은 비교용으로, 20번 착의본은 의상 참조용으로 보존한다.

[월드와 아트 위키](../wiki/world-art.md) · [전신 21 검수 화면](../../ArtSource/BlackPlum/Modular/04_review/r21/index.html)

## 전신 21 · 스킨 연결과 배꼽 조형

[수정 전후와 전신 검수](../../ArtSource/BlackPlum/Modular/04_review/r21/index.html) · [배꼽 비교](../../ArtSource/BlackPlum/Modular/04_review/r21/navel.png) · [전신 비교](../../ArtSource/BlackPlum/Modular/04_review/r21/compare.png) · [피팅형 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting21.blend) · 피팅형 GLB(구버전 출력물 정리) · 니삭스 GLB(구버전 출력물 정리)

20번의 목둘레, 양팔, 허리, 허벅지 마감선을 제거했다. 내장 ImageGen으로 만든 [피부](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Skin20_Source.png)와 [원단](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Fit20_Source.png)을 한 재질로 연결해 [발목 양말](../../ArtSource/BlackPlum/Modular/02_blender/Textures21/BP21_Ankle.png)과 [니삭스](../../ArtSource/BlackPlum/Modular/02_blender/Textures21/BP21_Knee.png)용 색상 맵을 2,100×4,500으로 구웠다. 기존 마감선 중심과 5단위 안쪽의 RGB 채널별 평균 절대 차이가 부위별 27.14~29.11에서 0.89~0.94로 감소했다. 로퍼 자체에 검은 발목 부분이 포함되어 피팅형에는 짧은 양말을 남겼다.

기존 배꼽의 위치를 유지하고 세 가지 깊이를 정면과 사선으로 비교했다. 피팅형은 정점 126개를 앞뒤로 최대 2.79mm 조절했다. 앞뒤가 같은 UV를 쓰므로 배꼽 안쪽 음영은 앞면 정점색에 넣었다. 당시 채택한 [Adult형 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy21.blend)와 Adult형 GLB(구버전 출력물 정리)에는 가슴과 외음부의 외부 윤곽과 색을 간략하게 더했다. 피팅형과 [20번 착의본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled20.blend)은 해당 조형과 분리했다. Blender에서는 재질 미리보기로 확인한다. 셰이프 키가 형태를 제어하며 `NeckTint`가 음영과 혈색을 보관한다.

Blender 파일 2개를 다시 열고 GLB 3개를 새 씬에 재반입했다. GLB는 각각 메시 37개, 삼각형 161,454개다. 19번과 몸체의 UV와 인덱스가 같고, 나머지 메시 36개의 위치·노멀·UV·인덱스도 같다. 최종 형태와 GLB의 몸체·헤어 정점 위치가 일치했다. 턱·목 접점 58곳에서 최대 간격은 0.001mm 미만, 최대 색 차이는 sRGB 2.51/255 이내다. 몸체 자체 교차와 몸체·헤어 사이 교차는 0건이다. 기존 옷 내부와 헤어 가닥 사이의 교차는 이번 수정 범위에 포함하지 않았다. Chrome에서 수정 전·후·나란히 보기, 접힌 패널과 이미지 로딩을 넓은 화면과 좁은 화면에서 확인했다.

21번에서 채택한 Adult형을 바탕으로 25번에서 상체 조형을 확정했다.

[ImageGen 입력 원문](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/prompts.json) · [재질·조형·내보내기 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/skin21.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r21/audit.json)

## 전신 20 · 피부와 살구색 피팅복

[전신 비교](../../ArtSource/BlackPlum/Modular/04_review/r20/compare.png) · [모델과 검수 화면](../../ArtSource/BlackPlum/Modular/04_review/r20/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting20.blend) · 발목 양말 GLB(구버전 출력물 정리) · 니삭스 GLB(구버전 출력물 정리) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled20.blend) · 착의 GLB(구버전 출력물 정리)

내장 ImageGen으로 재질 12의 피부를 참조한 [피부](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Skin20_Source.png)와 [피팅복 원단](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Fit20_Source.png)을 제작했다. 기존 UV 배치에 맞춰 Blender에서 2,100×4,500 색상 맵 두 장을 구웠다. 턱·목의 58개 접점마다 같은 위치에서 갈라지는 모든 UV의 색 범위를 구해 목 정점색을 보정했다. 노출된 손과 팔꿈치, 무릎에 옅은 혈색을 더했다. 기존 얼굴, 헤어, 겉옷, 로퍼의 텍스처는 유지했다. 피팅복 재질은 `BP20_Fit_Ankle`과 `BP20_Fit_Knee`로 교체할 수 있다.

Blender 저장본 2개와 GLB 3개를 재반입했다. GLB의 정점 위치·노멀·UV·인덱스가 19번과 일치한다. 재반입 후 턱·목의 최대 색 차이는 sRGB 2.84/255 이내였다. **마감선 수정 요청 반영 전 시안**이다. 사용자 미술 검수 통과로 판정하지 않았다. 리깅·Unity 동작 미검증.

[생성 프롬프트](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/prompts.json) · [재질과 내보내기](../../ArtSource/BlackPlum/Modular/02_blender/skin20.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r20/audit.json)

## 전신 19 · 어깨와 흉곽, 소매와 옆머리 조정

[18·19 상체 비교](../../ArtSource/BlackPlum/Modular/04_review/r19/compare.png) · [피팅복과 착의 전신](../../ArtSource/BlackPlum/Modular/04_review/r19/full.png) · [어깨선 겹쳐 보기와 다각도 검수](../../ArtSource/BlackPlum/Modular/04_review/r19/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting19.blend) · [피팅복 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting19.glb) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled19.blend) · [착의 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled19.glb)

18번은 골반에 비해 어깨와 가슴 위쪽이 좁다는 피드백을 받았다. 라온·아린·화린·유라 FBX에서 팔 방향을 18번에 맞추고 어깨 높이를 기준으로 폭을 환산했다. 아린은 골반 폭이 18번과 가까웠다. 이번에는 넓은 골반과 어깨가 균형을 이루는 화린의 어깨 폭과 골반 폭의 비율 1.033을 참고했다. 18번 파일은 그대로 두고 19번을 분리했다.

| 피팅복 정면 단면 | 18번 | 19번 |
|---|---:|---:|
| 각 버전의 위팔 시작점 높이에서 잰 바깥 폭 | 256.8mm | 328.3mm |
| 같은 높이 1,294.2mm에서 잰 바깥 폭 | 256.8mm | 318.8mm |
| 높이 1,170mm에서 팔을 제외한 흉곽 폭 | 193.3mm | 224.0mm |
| 목 중간 폭 | 55.8mm | 55.8mm |
| 허리 폭 | 168.6mm | 168.6mm |
| 골반 최대 폭 | 318.8mm | 318.8mm |
| 위팔 시작점 높이의 바깥 폭 ÷ 골반 최대 폭 | 0.805 | 1.030 |

위팔 시작점을 좌우로 각각 37mm 옮기고 9mm 낮췄다. 쇄골에서 위팔로 이어지는 경사와 겨드랑이를 다듬었다. 팔 전체를 어깨에서 몸 쪽으로 3.25° 돌렸다. 팔꿈치와 손목의 상대 자세를 유지한 회전과 이동 기준으로 양팔 검사 정점 3,176개의 최대 오차는 0.00017mm 미만이다. 저고리와 소매도 맞췄다. 치마와 허리 아래 장식의 검사 정점 33,777개는 같은 좌표다.

얼굴과 헤어 11의 원본 및 재질 12를 보존했다. 19번의 넓은 어깨를 통과하던 가닥은 Blender에서 `Silk11`의 `ShoulderFit19` 셰이프 키로 앞뒤 위치만 조정했다. 값을 0으로 내리면 18번 모양으로 돌아간다. 정면 투영과 높이 1,400mm 이상 정점은 고정했다. 정적 GLB에는 보정한 위치를 반영했다. 두 GLB를 다시 불러온 뒤 피팅복과 머리카락, 겉옷과 머리카락의 면 교차는 각각 0건이다.

피팅복은 메시 37개와 삼각형 161,454개, 착의는 메시 39개와 삼각형 171,417개다. 두 Blender 저장본과 GLB를 다시 열어 형상·텍스처·정점 색과 발바닥 높이를 확인했다. 턱과 목의 경계 오차는 최대 0.001mm 미만이며 몸체 자체, 노출된 팔다리와 겉옷, 목과 깃, 발목과 신발의 교차는 0건이다. Blender에서 겉옷 내부의 비인접 면 교차 7,855쌍과 헤어 가닥 사이의 교차 9,028쌍이 남았다. 새로 생긴 교차는 각각 0쌍이다. **사용자 미술 검수 대기**. 두 모델 모두 정적 메시로 리깅과 Unity 동작은 미검증이다.

[참조 측정 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/measure19.py) · [네 모델 측정값](../../ArtSource/BlackPlum/Modular/04_review/r19/references.json) · [조립과 재반입 검사](../../ArtSource/BlackPlum/Modular/02_blender/assemble19.py) · [헤어 접점 조정](../../ArtSource/BlackPlum/Modular/02_blender/shoulder_hair19.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r19/audit.json)

## 전신 18 · 목과 쇄골 연결, 허리와 골반 윤곽 수정

[17·18 정면과 측면](../../ArtSource/BlackPlum/Modular/04_review/r18/compare.png) · [윤곽 겹쳐 보기와 확대 비교](../../ArtSource/BlackPlum/Modular/04_review/r18/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting18.blend) · 피팅복 GLB(구버전 출력물 정리) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled18.blend) · 착의 GLB(구버전 출력물 정리)

17번에서 목이 두껍고 허리와 골반의 구분이 약하다는 피드백을 반영했다. 아린·화린·라온·유라의 원본 FBX에서 어깨와 고관절을 기준으로 단면을 비교했다. 17번의 자세와 승인된 얼굴·헤어를 유지했다. 피팅복에서는 몸체의 목 부분을 위로 연장하고, 착의용 목도 같은 턱·뒷목 경계점 58개에 맞췄다. 목 쪽 정점에 얼굴 경계의 색과 노멀을 반영했다.

| 피팅복 표면에서 잰 길이 | 17번 | 18번 |
|---|---:|---:|
| 지면에서 1,370mm 높이의 목 폭 | 84.0mm | 55.8mm |
| 허리 최소 폭 | 183.0mm | 168.6mm |
| 골반 최대 폭 | 290.5mm | 318.8mm |
| 골반이 가장 넓은 지점의 높이 | 805mm | 855mm |

허리와 골반은 높이 5mm 간격으로 측정했다. 허리에서 골반과 허벅지로 이어지는 선과 옆에서 본 복부·엉덩이 곡선을 다듬고 피팅복의 허리선을 올렸다. 양팔 검사 정점 3,680개와 지면에서 620mm 이하인 기존 정점의 위치 변화는 0mm다. 겉옷은 17번 형상을 유지했다. 착의 GLB에는 옷에 가려진 몸통과 허벅지 윗부분이 없으므로 골반은 피팅복 파일에서 확인한다.

두 Blender 저장본을 다시 열고 GLB도 재반입해 목선·골반·옷깃을 같은 조명에서 렌더링했다. 피팅복은 메시 37개와 삼각형 152,786개, 착의는 메시 39개와 삼각형 171,417개다. 재반입 후 턱과 목의 정점 간격은 최대 0.001mm 미만이다. 몸체 자체 교차, 목과 깃의 교차, 착의용 노출 메시와 겉옷의 교차, 발목과 신발의 교차는 0건이다. 겉옷 자체의 비인접 면 교차는 17번과 같은 7,860쌍이다. **사용자 미술 검수 대기**. 두 모델 모두 정적 메시이며 리깅과 Unity 동작은 미검증이다.

[참조 단면 측정](../../ArtSource/BlackPlum/Modular/02_blender/measure18.py) · [4종 측정값](../../ArtSource/BlackPlum/Modular/04_review/r18/scans.json) · [조립과 재반입 검사](../../ArtSource/BlackPlum/Modular/02_blender/assemble18.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r18/audit.json)

## 전신 17 · 휴머노이드 본 회전과 팔다리 윤곽 수정

[16·17 비교와 관절 표시](../../ArtSource/BlackPlum/Modular/04_review/r17/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting17.blend) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled17.blend) · 착의 GLB(구버전 출력물 정리) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble17.py) · [네 모델 기준 자세](../../ArtSource/BlackPlum/Modular/04_review/r17/reference.json) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r17/audit.json)

16번에서 정점 높이에 따라 팔다리를 옮긴 변형을 제거했다. 라온·아린·화린·유라의 원본 FBX에서 좌우 어깨·팔꿈치·손목과 고관절·무릎·발목 위치를 측정했다. 아린의 원본 본을 회전해 대칭 자세를 잡고 1.13배로 균일하게 확대했다. 자세 전후 뼈 길이 차이는 확대 후 최대 0.00014mm다. 이 수치는 자세를 만들 때 사용한 본 기준이다. 피팅복의 겨드랑이와 허리, 골반, 무릎과 종아리 표면을 추가로 다듬었다.

피팅복은 몸체를 발목까지 보존한다. 착의용은 같은 몸체에서 옷에 가려지는 부분을 제외했다. 피팅복 몸체의 자체 교차, 착의용 노출 메시와 겉옷의 교차, 발목과 신발 교차는 0건이다. 목과 몸체 65쌍, 목과 깃 64쌍 및 겉옷 자체 교차 7,860쌍은 남아 있다. 두 Blender 저장본을 다시 열고 착의 GLB의 재반입 결과를 확인했다. 착의 GLB는 39개 메시, 168,185삼각형이다. **사용자 미술 검수 대기**. 결과물은 정적 메시이며 리깅과 Unity 동작은 미검증이다.

## 전신 16 · 목과 팔의 자세, 무릎과 발목 연결

[15·16 비교와 전신 4방향](../../ArtSource/BlackPlum/Modular/04_review/r16/index.html) · [피팅복 전신](../../ArtSource/BlackPlum/Modular/04_review/r16/body.png) · [겉옷 전신](../../ArtSource/BlackPlum/Modular/04_review/r16/front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled16.blend) · GLB(구버전 출력물 정리) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble16.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r16/audit.json)

머리와 헤어의 자체 형상을 보존하고 위치를 30mm 낮췄다. 팔을 내리고 팔꿈치와 손가락을 굽혔다. 골반을 옆으로 옮기고 한 발을 내밀었다. 허리와 소매는 자세에 맞췄다. 아린 기본 몸체를 발목까지 사용하고 스타킹은 다리 표면에 채색했다. Tripo 신발은 발목 부근에서 연결했다.

정지 자세에서 몸체 자체 교차와 몸체·겉옷, 발목·신발 교차는 0건이다. 목과 몸체 71쌍, 목과 깃 60쌍의 겹침은 남았다. 겉옷 복제본에서 같은 위치의 정점을 합친 뒤 측정한 겉옷 자체의 비인접 면 교차는 원본 7,865쌍, 수정본 7,885쌍이다. 리깅 전에 치맛단과 소매의 겹침을 재검토해야 한다. Blender 저장본과 GLB 재반입 검사에서 머리 형상, 주요 텍스처 해시와 메시별 삼각형 수를 확인했다. 39개 메시, 175,407삼각형이다. **사용자 미술 검수 대기**. 자세는 정적 메시로 저장했고 리깅과 Unity 동작 검증은 진행하지 않았다.

## 체형 15 · 라온과 아린의 체형 비교 및 기본 몸체 교체

[14·15 비교와 전신 4방향](../../ArtSource/BlackPlum/Modular/04_review/r15/index.html) · [피팅복 전신](../../ArtSource/BlackPlum/Modular/04_review/r15/body.png) · [겉옷 전신](../../ArtSource/BlackPlum/Modular/04_review/r15/front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled15.blend) · GLB(구버전 출력물 정리) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble15.py) · [기준 모델 측정](../../ArtSource/BlackPlum/Modular/04_review/r15/reference.json) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r15/audit.json)

[라온](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Raon.prefab)과 [아린](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Arin.prefab)의 메시 GUID에서 Bokusei의 PlusHead와 MB_Nenmir의 MaruBody_Sotai_Nenmirnew를 확인했다. 양쪽 기준 자세에서 관절 위치를 읽고 어깨 높이 1,300mm로 환산한 단면을 비교했다. 15번은 아린의 기본 몸체에서 팔과 손가락을 회전한 결과를 복사해 상체부터 무릎까지 사용했다. 라온은 비율 비교에만 사용했다. Tripo 스타킹과 신발은 굵기와 방향을 조정했다. 피팅복과 팔·다리의 피부색은 체형 검수용으로 새로 지정했다.

저장본에서 지면 600mm 높이의 양다리 바깥 폭은 14번 296mm에서 15번 249mm로, 1,100mm 높이의 허리 폭은 135mm에서 153mm로 바뀌었다. 아린 환산값은 각각 약 242mm, 172mm다. 승인된 겉옷과 간섭을 피하기 위해 허리는 더 좁게 유지했다.

정지 자세에서 몸통 자체 교차, 겉옷과 몸통, 스타킹과 다리 교차가 각각 0건이다. 목과 다리 절단부를 제외한 몸체의 비다양체 모서리도 0개다. 기존 목과 몸체, 목과 깃의 겹침은 유지했다. Blender 저장본과 GLB 재반입 검사에서 승인 형상과 주요 텍스처, 메시별 삼각형 수를 확인했다. 총 39개 메시, 179,503삼각형이다. **사용자 미술 검수 대기**. 원본 리그는 포함하지 않았다. Unity 적용과 동작 변형은 미검증이다.

## 몸통 14 · 체형과 손목 수정

[13·14 비교 및 전신 검수](../../ArtSource/BlackPlum/Modular/04_review/r14/index.html) · [피팅복 정면](../../ArtSource/BlackPlum/Modular/04_review/r14/fit.png) · [손목 확대](../../ArtSource/BlackPlum/Modular/04_review/r14/wrist_fit.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled14.blend) · GLB(구버전 출력물 정리) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble14.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r14/audit.json)

Tripo 원본에서 다시 시작해 어깨와 위팔의 볼륨을 늘리고 골반 위치를 높여 허리 길이와 허벅지 비율을 조정했다. 손과 팔의 끝을 잘라 양쪽 손목을 연결하고 경계에서 추출한 색을 보간했다. 소매를 숨기고 확대하면 손목에 옅은 색 경계가 보인다. 승인된 헤어 11과 재질 12, 겉옷 형상은 유지했다.

정지 자세에서 몸통의 비인접 면 교차, 몸통과 겉옷, 허벅지와 스타킹 교차가 각각 0건이다. 목 안쪽 중첩은 유지했다. Blender 저장본 좌표와 GLB 재반입 후 메시별 삼각형 수, 승인본의 주요 텍스처 해시를 확인했다. 39개 메시, 201,163삼각형이다.

**사용자 미술 검수 대기**. Tripo 원본에서도 확인된 열린 경계와 세 면이 공유하는 모서리가 남았다. 하단 절단부를 제외한 몸통 검사에서 각각 578개와 34개다. 리깅 전 상체와 손끝의 면 연결을 정리해야 한다. Unity 적용과 관절 변형, 동작 중 관통은 미검증이다.

## 전신 조립 13 · 몸통 결합

[전신 4방향과 접합부 확대](../../ArtSource/BlackPlum/Modular/04_review/r13/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled13.blend) · GLB(구버전 출력물 정리) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble13.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r13/audit.json)

헤어 11과 재질 12가 적용된 승인본에 Tripo 몸통·손·스타킹과 신발을 결합했다. 작업용 몸통의 어깨·겨드랑이·허리·허벅지를 의상에 맞추고 스타킹 안쪽에서 다리를 잘라 중복되는 하퇴와 맨발을 제거했다. 목과 손목은 깃과 소매 안에서 겹치는 별도 메시로 유지했다. 새로 추가한 신체 부위는 Tripo 원본 텍스처를 사용한다.

정지 자세에서 몸통과 겉옷, 양손과 소매, 양쪽 허벅지와 스타킹 사이의 교차는 각각 0건이다. 기존 목과 깃, 목과 몸통, 손목과 팔의 겹침은 남아 있다. Blender 저장본의 메시 좌표와 GLB 재반입 후 메시별 삼각형 수, 얼굴·목·의상·헤어의 텍스처 해시를 확인했다. 총 41개 메시, 201,540삼각형이며 양쪽 신발 밑면은 지면 높이와 일치한다. 전신 13은 **사용자 미술 검수 대기**다. 리깅과 Unity 적용은 진행하지 않았으며 동작 중 관통과 성능은 미검증이다.

## 재질 12 · 얼굴·피부·의상 사용자 미술 검수 통과

[11·12 비교](../../ArtSource/BlackPlum/Modular/04_review/r12/index.html) · [얼굴](../../ArtSource/BlackPlum/Modular/04_review/r12/detail.png) · [깃과 목](../../ArtSource/BlackPlum/Modular/04_review/r12/collar.png) · [의상 전체](../../ArtSource/BlackPlum/Modular/04_review/r12/outfit_front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait12.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait12.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/texture12.py) · [재반입 기록](../../ArtSource/BlackPlum/Modular/04_review/r12/audit.json)

승인된 헤어 11의 흉상에서 재질만 별도 제작했다. 내장 ImageGen으로 [기존 얼굴 정면](../../ArtSource/BlackPlum/Modular/04_review/mouth/front0.png)을 바탕으로 [얼굴 채색](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Face_Source.png)을 생성하고 [피부](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Skin_Source.png)와 [남색 매화 직물](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Silk_Source.png)을 새로 만들었다. 세 원본은 각각 1254×1254다. 얼굴 정면 투영과 피부 혼합, 목 원통형 UV 추가, 기존 깃·고름·치맛단 자수 영역을 유지한 원단 투영 후 [얼굴](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Face12.png)과 [의상](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Outfit12.png)을 기존 UV에 4096×4096으로 구웠다. 흰 깃의 검은 자국도 보정했다.

사용자가 재질 12의 얼굴·피부·의상 텍스처를 승인했다. 피부 승인 범위는 현재 흉상의 얼굴·귀·목이다. 후속 외형 작업은 헤어 11과 재질 12를 기준으로 한다. Unity 적용·성능·표정 변형은 미검증이다.

정면·사선·측면·뒤와 얼굴·목·의상 확대 비교. Blender 저장본의 표시 메시 36개 정점 좌표 해시 일치. GLB 재반입 시 메시별 삼각형 수와 재질별 내장 이미지·UV, 헤어 정점 색 연결과 첫 정점 색을 확인했다. 헤어 텍스처 해시는 기존 원본과 일치한다. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다.

## 헤어 11 · 사용자 미술 검수 통과

[09·10·11 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r11/index.html) · [측면](../../ArtSource/BlackPlum/Modular/04_review/r11/side.png) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r11/front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait11.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait11.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair11.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r11/audit.json)

10의 앞머리와 매화핀을 유지하고 뒤통수에서 목으로 이어지는 구간의 가닥을 더 촘촘히 나눠 앞뒤 방향의 급격한 변화를 줄였다. 09처럼 귀 앞에서 턱 아래로 길게 떨어지는 옆머리를 복원했다. 얼굴·카메라를 유지한 채 헤어만 조정했다. 저장본 월드 좌표 기준 09·10·11 헤어 최고점은 각각 1688.54·1708.08·1688.58mm, 높이 1450mm 초과 정점의 최대 폭은 260.39·270.27·259.46mm다.

사용자가 정적 흉상의 헤어 외형을 승인했다. 후속 작업의 헤어 기준본은 11이다. Unity 적용·성능과 긴 가닥의 동작 중 관통은 미검증이다.

정면 확대와 여섯 방향 정적 렌더 확인. 저장본 정점 대조와 GLB 재반입 통과. 36메시, 전체 139,353삼각형, 헤어 70,992삼각형. UV·내장 텍스처·정점 색 연결 및 첫 정점 색 확인. Blender 확장 캐시 경고가 있었으나 저장과 재반입은 성공했다.

## 헤어 10 · 원화의 가르마와 귀 주변

[기준 원화와 09·10 비교](../../ArtSource/BlackPlum/Modular/04_review/r10/index.html) · [정면 확대](../../ArtSource/BlackPlum/Modular/04_review/r10/detail.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait10.blend) · GLB(구버전 출력물 정리) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair10.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r10/audit.json)

첨부 원화에 맞춰 가르마 양쪽의 높이를 다르게 잡고 중앙 앞머리를 화면 왼쪽으로 휘게 했다. 한쪽 겉머리는 바깥으로 뻗고 반대편은 매화핀 뒤로 모이게 했다. 귀 앞 가닥을 짧게 줄여 귀걸이를 드러내고 기존 꽃잎에 홈을 내고 은가지와 봉오리를 추가했다. 08 머릿결과 기존 얼굴·의상 유지. 09 보존.

정면 확대와 여섯 방향 정적 렌더를 확인했다. 사선에서 바깥 잔머리와 볼 사이에 간격이 남는다. 저장본 헤어 정점 대조와 GLB 재반입 검사 통과. 36메시, 전체 129,705삼각형, 헤어 61,344삼각형. UV·내장 텍스처·정점 색 연결과 첫 정점 색 확인. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다. 사용자 미술 검수 대기. Unity 재질·성능·동작 중 관통 미검증.

## 헤어 09 · 측면 윤곽과 눈썹 위 앞머리

[08·09 앞머리와 07~09 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r09/index.html) · [확대](../../ArtSource/BlackPlum/Modular/04_review/r09/detail.png) · [측면](../../ArtSource/BlackPlum/Modular/04_review/r09/side.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait09.blend) · GLB(구버전 출력물 정리) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair09.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r09/audit.json)

07의 측면을 기준으로 08에서 솟은 앞쪽 뿌리를 낮췄다. 눈썹 위 가닥의 길이와 간격을 달리하고 속머리가 이마로 드러나지 않게 조정했다. 08의 ImageGen 머릿결을 유지했다. 07·08 원본 보존. 여섯 방향과 정면 확대에서 비교했으며 가르마의 가는 경계는 남아 있다.

저장본 헤어 정점 대조 및 GLB 재반입 검사 통과. 29메시, 전체 144,085삼각형, 헤어 76,424삼각형으로 08 대비 2,544개 늘었다. UV·내장 텍스처·정점 색 연결과 첫 정점 색을 확인했다. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다. 정적 흉상 사용자 미술 검수 대기. Unity 재질·성능·동작 중 관통 미검증.

## 헤어 08 · 가르마와 앞머리 뿌리

[07과 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r08/index.html) · [텍스처 전](../../ArtSource/BlackPlum/Modular/04_review/r08/plain.png) · [적용 후](../../ArtSource/BlackPlum/Modular/04_review/r08/detail.png) · [ImageGen 원본](../../ArtSource/BlackPlum/Modular/02_blender/Hair08_Fibers.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait08.blend) · GLB(구버전 출력물 정리) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair08.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r08/audit.json)

표시된 세 곳을 확대해 뿌리 구간의 면을 세분화하고 좌우 시작점과 겉가닥을 엇갈리게 배치했다. 앞머리 시작 높이와 매화핀 위치를 조정했다. 같은 형상에서 비교한 결과 ImageGen의 세로 결을 정점 색에 곱했을 때 가는 결이 더 잘 보여 채택했다. UV는 가닥마다 다른 폭과 시작 위치로 겹쳐 쓴다. Blender와 GLB에 텍스처를 내장했다.

여섯 방향과 정면 확대를 확인했다. 저장본 정점 대조와 GLB 재반입 통과. 내보내기에서 흰색으로 채워진 COLOR_0 대신 실제 머리색 채널을 연결하고 재반입 첫 정점 색과 내장 이미지 참조를 검사했다. 29메시, 전체 141,541삼각형, 헤어 73,880삼각형으로 07보다 15,424개 증가했다. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다. 가르마의 얇은 경계는 남는다. 사용자 미술 검수 대기. Unity 재질·성능·동작 관통 미검증.

## 헤어 07 · 정수리에서 뒷머리까지 이어지는 가닥

[06과 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r07/index.html) · [매화핀 쪽](../../ArtSource/BlackPlum/Modular/04_review/r07/side.png) · [반대쪽](../../ArtSource/BlackPlum/Modular/04_review/r07/profile.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait07.blend) · GLB(구버전 출력물 정리) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair07.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r07/audit.json)

사용자가 첨부한 06 양쪽 측면에서 정수리의 넓은 가닥 끝이 노출되고 귀 위에서 여러 면이 뭉쳐 보였다. 05 흉상 복제본에서 06 제작 방식을 수정해 가르마부터 뒤로 이어지는 곡면을 따라 가닥을 배치했다. 귀 주변 잔머리와 속머리를 조절하고 매화핀을 바깥으로 옮겼다. 네 차례 시험 렌더 후 900×900 여섯 방향을 확인했다. 측면의 사각 단차와 귀 위의 넓은 면 경계가 보이지 않는다. 뒷머리 아래쪽은 결이 비교적 일정하다.

Blender 저장본 재개봉 시 새 헤어 정점 일치. GLB 재반입 시 29메시, 전체 126,117삼각형, 헤어 58,456삼각형이며 메시별 삼각형 수·헤어 UV와 정점 색 존재·유한 좌표를 확인했다. Blender 확장 캐시 쓰기 경고가 있었으나 저장 및 재반입 검사는 통과했다. 06과 이전 원본은 보존했다. 정적 흉상 사용자 미술 검수 대기. Unity 재질·동작 중 관통·성능 미검증.

## 헤어 06 · Blender 가닥 재제작 시안

[05와 다섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r06/index.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r06/front.png) · [후면](../../ArtSource/BlackPlum/Modular/04_review/r06/back.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait06.blend) · GLB(구버전 출력물 정리) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair06.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r06/audit.json)

사용자가 05의 뭉친 질감을 지적했다. [헤어 원화](../../ArtSource/BlackPlum/Modular/00_reference/hair.png)의 가는 끝과 달리 05에는 둥근 다발이 남았다. [기존 생성](../../ArtSource/BlackPlum/Modular/01_tripo/generation.json)은 이미 4면 입력이었다. 눈썹 사이 틈·가닥 폭·광택을 직접 조절하기 위해 Blender에서 05의 헤어와 옆머리를 숨기고 납작한 양면 가닥을 겹쳤다. Tripo 재생성은 실행하지 않았다. 기존 얼굴과 의상은 유지했다.

저장본 정점 재확인, GLB 재반입 시 메시별 삼각형 수·헤어 정점 색·UV·유한 좌표 확인. 새 헤어 58,768삼각형, 전체 126,429삼각형으로 05보다 21,317개 늘었다. 정면·양쪽 사선·양쪽 측면·뒤에서 흉상 렌더를 확인했다. 뒤쪽 가닥 반복과 정수리 단차가 남아 있다. UV는 가닥별로 겹치며 색은 정점 색에 의존한다. 05의 교차 검사 결과는 승계하지 않는다. Unity 재질·동작 관통·성능 미검증, 사용자 미술 검수 대기.

## 헤어 05 · 앞머리와 보조 옆머리

[04와 다섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r05/index.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r05/front.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/r05/angle.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait05.blend) · GLB(구버전 출력물 정리) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair05.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r05/audit.json)

04의 얼굴·의상·재질을 유지하고 중앙 앞머리를 내렸다. 눈 위로 지나던 가닥은 바깥으로 옮기고 보조 옆머리 두 개의 뿌리와 굵기를 조정했다. Blender에서 hair와 두 Side lock의 Fringe_05를 0으로 내리고 보조 옆머리의 Soft curve를 끄면 이전 형태를 볼 수 있다. GLB에는 조정 결과를 고정했다.

저장본 재개봉 시 주 헤어의 기본 정점은 04와 동일하다. 최종 형태에서 0.01mm 초과 이동한 정점은 1,571개다. 주 헤어 29,771삼각형에서 새 자체 교차 쌍·얼굴과의 새 교차 쌍·면 뒤집힘은 각각 0건이다. 기존 교차는 남아 있고 보조 옆머리는 이 검사에서 제외했다. GLB 재반입 후 주 헤어 정점의 양방향 최근접 최대 거리는 0.00013mm 미만이다. 다섯 각도에서 정적 렌더 확인. 사선에서 눈꼬리와 가는 가닥이 가깝다. 사용자 미술 검수 대기. Unity와 동작 중 관통은 미검증이다.

## 조립 04 · 원본 보존 흉상

[세 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r04/index.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r04/front.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/r04/angle.png) · [측면](../../ArtSource/BlackPlum/Modular/04_review/r04/side.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait04.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait04.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/preserve04.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r04/audit.json)

Blender 5.2 독립 실행에서 Tripo 얼굴 r02·hair·outfit을 균일 배율과 회전·이동으로 맞췄다. 헤어를 5도 기울여 앞머리를 내리고 01의 안쪽 머리로 측면 두피 노출을 줄였다. 목·매화핀·귀걸이와 보조 옆머리도 01에서 가져왔다. 보조 옆머리의 뿌리와 끝만 직접 조정했다. 기본 얼굴은 원본이고 입매 01은 비교용으로 Blender에 숨겨 두었다. GLB에는 기본 얼굴만 담았다.

원본 3개 생성 해시 및 저장본 재개봉 시 반입 직후 대비 정점·면 인덱스·UV·내장 이미지 해시 일치. GLB 재반입 후 31메시, 99,352삼각형이며 세 부품의 면 수·UV 존재·좌표 유한성을 확인했다. 정면·사선·측면에서 원본·입매·무채색 렌더를 비교했다. 사선에서 가는 앞머리가 눈에 걸리고 옆머리 뿌리에 각이 남는다. 정적 외형 시안으로 사용자 미술 검수 대기. 전신 조립·리깅·동작 관통 검사·Unity 반입은 미수행이다. ArtSource는 Git 추적 밖이다.

## Tripo 형태 보존 작업 방식 조사

**조사 결과** — [모듈 7종 생성 기록](../../ArtSource/BlackPlum/Modular/01_tripo/generation.json)과 [얼굴 r02 기록](../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.json)에 현재 원본 GLB 8개의 SHA-256이 모두 남아 있다. 원본에서 다시 시작할 수 있다. [입매 전후](../../ArtSource/BlackPlum/Modular/04_review/mouth/index.html)의 두 GLB는 각각 23,634삼각형이다. 같은 면 수만으로 형태 보존을 보증할 수는 없다.

- [조립 02](../../ArtSource/BlackPlum/Modular/02_blender/combined02.py)는 01에서 헤어를 삭제하고 얼굴 정점을 병합한 뒤 최대 연결 덩어리 외의 일부 정점을 높이 기준으로 삭제한다. 몸과 손 등에는 감면을 적용한다. [조립 03](../../ArtSource/BlackPlum/Modular/02_blender/r03/main.py)은 빈 장면에서 시작해 [높이별 단면으로 두상을 생성](../../ArtSource/BlackPlum/Modular/02_blender/r03/head.py)한다. 두 스크립트 모두 백그라운드 실행용이다. MCP 연결 자체의 오류를 뒷받침하는 근거는 확인되지 않았다.
- [02 얼굴](../../ArtSource/BlackPlum/Modular/04_review/combined02/unity_face.png)과 [03 얼굴](../../ArtSource/BlackPlum/Modular/04_review/r03/unity_face.png)은 눈매와 앞머리 윤곽이 다르다. [03 포즈 기록](../../ArtSource/BlackPlum/Modular/04_review/r03/poses.txt)도 존재한다. 촬영 조건과 재질이 달라 외형 변화 중 형상 편집의 기여도는 미확정이다.

**후속 편집 기준** — 02·03은 비교용으로 유지한다. 편집은 대상 부위와 변경 종류를 명시한 복제본에서 한 번에 하나씩 시험한다. 지정 범위 밖의 정점 이동, UV·재질 변경, 실루엣 손실이 확인되면 해당 후보를 제외한다.

**웹 근거** — [Tripo Studio 공식 안내](https://www.tripo3d.ai/blog/tripo-studio-tutorial-english)는 선택 부품만 리토폴로지할 수 있다고 설명한다. [Blender 리메시 설명](https://docs.blender.org/manual/en/5.4/modeling/meshes/retopology.html)은 애니메이션용 면 흐름에 자동 재구성의 한계가 있음을 밝힌다. 눈꺼풀·입술처럼 실제 변형에 실패하는 곳만 별도 메시에서 면 흐름을 설계하고 [Shrinkwrap](https://docs.blender.org/UATEST/manual/en/dev/modeling/modifiers/deform/shrinkwrap.html)의 투영 방향·거리와 정점 그룹을 한정한다. [Data Transfer](https://docs.blender.org/manual/nb/latest/modeling/modifiers/modify/data_transfer.html)는 기존 가중치가 있는 경우 초기값 전사에 사용하고 눈 감기·입 벌리기에서 반대편으로 잘못 옮겨진 가중치를 확인한다.

## 조립 03 · 형태 재구성과 동작 적용 중

[승인 얼굴](../../ArtSource/BlackPlum/00_reference/r003/face.png) · [원화 전신](../../ArtSource/BlackPlum/00_reference/r003/front.png) · [03 정면](../../ArtSource/BlackPlum/Modular/04_review/r03/front.png) · [얼굴](../../ArtSource/BlackPlum/Modular/04_review/r03/face.png) · [손등](../../ArtSource/BlackPlum/Modular/04_review/r03/hand48.png) · [T 자세](../../ArtSource/BlackPlum/Modular/04_review/r03/rest.png) · [제작 원본](../../ArtSource/BlackPlum/Modular/02_blender/r03/main.py)

기존 Tripo 입력과 02 조립본을 보존했다. 03은 원화 비례에 맞춰 얼굴의 눈·입 개구부, 눈썹과 속눈썹, 머리 다발, 저고리와 주름치마, 다리와 손을 다시 구성한다. 손가락 30개 관절을 포함한 51본과 표정 키를 마련했다. 현재 도판은 Blender의 제작 중간 렌더다. UV와 재질, Unity 재입력과 동작, 게임 화면 검증 및 사용자 미술 검수는 남아 있다.

## 조립 02 · Unity 비교 기준

[전신](../../ArtSource/BlackPlum/Modular/04_review/combined02/unity_full.png) · [얼굴](../../ArtSource/BlackPlum/Modular/04_review/combined02/unity_face.png) · [카타나 7동작 기록](../../ArtSource/BlackPlum/Modular/04_review/combined02/poses.txt) · [대기](../../ArtSource/BlackPlum/Modular/04_review/combined02/Katana_Idle.png) · [달리기](../../ArtSource/BlackPlum/Modular/04_review/combined02/Katana_Run.png). Unity 편집기 PreviewRenderUtility에서 프리팹과 실제 모션 클립을 확인했다. 팔꿈치와 손 방향, 어깨와 소매의 접힘을 우선 수정한다. 구르기 프레임은 고정 카메라 범위를 벗어나 전신 판정을 유보했다.

[전후 비교와 4면도](../../ArtSource/BlackPlum/Modular/04_review/combined02/index.html) · [리깅 원본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined02.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined02.glb) · [FBX](../../ArtSource/BlackPlum/Modular/03_export/BlackPlum02.fbx) · [생성 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/combined02.py)

입매 01의 얼굴을 바탕으로 눈·피부 채색과 앞머리, 옆머리, 뒷머리, 치마 및 자수를 다시 만들었다. 양손과 소매 연결을 조정했다. Blender 기준 삼각형 134,554개, 21본, 22메시, 약 1.685m. FBX와 GLB 모두 다시 열어 22개 메시의 뼈대 연결과 높이를 확인했다. [31개 시험 자세](../../ArtSource/BlackPlum/Modular/04_review/combined02/sweep.json)에서 유한 좌표를 확인했다. 원래 길이가 2mm 미만인 변은 2mm로 나눠 증가율을 계산했다. 가중치 조정 후 최대 변 길이 비율은 안감 2.29→1.34, 저고리 2.23→1.52다. 동작 중 관통과 실제 플레이는 미검증이다.

[Unity 검수 프리팹](../../Assets/05.Models/Player/BlackPlum02/BP02_Review.prefab) · 모델 압축본. 목 메시 이름 충돌을 해결한 뒤 Unity Humanoid Avatar가 유효함을 확인했다. 최신 가중치 FBX와 Unity 사본의 해시가 같으며 프리팹이 CharacterToon 재질 22개를 참조한다. 기존 플레이어와 씬은 교체하지 않았다. 모델 경로와 ArtSource는 Git 추적 밖에 있다.

## 조립 01 · 이전 시안

[전신 4면과 얼굴](../../ArtSource/BlackPlum/Modular/04_review/combined/index.html) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined01.glb) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined01.blend). 입매 01에 헤어, 의상, 몸체 일부, 좌우 복제한 손과 신발을 배치하고 목, 옆머리, 매화핀, 귀걸이를 추가했다. 라텍스와 검은 제외했다. 두 파일을 다시 열어 메시 오브젝트 36개를 확인했다. 렌더에만 의상과 헤어의 최저 명도를 조정했다. 측면 치맛단과 머리의 검은 얼룩이 남았다. 정적 외형 확인용으로 전신 관통 검사, 리깅 및 Unity 적용은 미수행이다.

## 얼굴 r02 · 입매 01

[입매 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/mouth/index.html) · [Blender 작업본](../../ArtSource/BlackPlum/Modular/02_blender/face_r02_mouth01.blend) · [수정 GLB](../../ArtSource/BlackPlum/Modular/02_blender/face_r02_mouth01.glb). 원본 복사본에서 입 주변 정점과 법선을 조정했다. 눈과 코의 형태 및 원본 텍스처는 유지했다. Blender 재개봉과 GLB 재입력으로 좌표를 검증했고 삼각형 23,634개를 유지했다. 새 면 교차 및 뒤집힘은 검출되지 않았다. 원본의 기존 교차는 남아 있다. 표정 변형과 Unity 검증은 미수행이다.

## 얼굴 단독 재제작 · Tripo r02

기존 Tripo 얼굴은 원화와 인상 차이로 미채택했다. 내장 ImageGen으로 [첨부 원화와 머리카락 제거본 대조](../../ArtSource/BlackPlum/Modular/00_reference/face_r02/compare.html) 및 [승인한 4면도](../../ArtSource/BlackPlum/Modular/00_reference/face_r02/sheet.png)를 제작했다. [생성 지시문](../../ArtSource/BlackPlum/Modular/00_reference/face_r02/sheet_prompt.txt)을 보관했다. 사용자 확인 후 1536×1664 PNG 네 장으로 Smart Mesh P2 얼굴만 1회 생성했다.

[원화·이전 얼굴·새 얼굴 비교](../../ArtSource/BlackPlum/Modular/face_r02.html) · [새 GLB](../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.glb) · [생성 기록](../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.json). GLB 삼각형 23,634개, 메시 1개, UV와 2048×2048 텍스처를 확인했다. 미리보기에서 코의 세로선은 옅어졌으나 두꺼운 윗눈꺼풀과 도드라진 입술은 원화와 차이가 있다. 기존 7종과 ZIP은 그대로 보존했다. 차감액은 미표시이며 Blender 조립 및 Unity 검증은 미수행이다.

## 모듈형 Tripo 초도 생성 · 조립 전

[부품 7종 비교](../../ArtSource/BlackPlum/Modular/review.html) · [생성 기록](../../ArtSource/BlackPlum/Modular/01_tripo/generation.json) · [분리 지시문](../../ArtSource/BlackPlum/Modular/00_reference/submit/prompts.json) · [레이어 지시문](../../ArtSource/BlackPlum/Modular/00_reference/layers/prompts.json) · 전체 압축본

기존 전신 모델을 보존하고 내장 ImageGen으로 머리 없는 몸체와 손목, 피부 없는 니삭스·로퍼, 얼굴과 헤어 4면을 다시 분리했다. 라텍스와 한복 교복은 별도 원화다. 손은 손등 1장, 나머지는 4장씩 총 25개 PNG를 확인하고 Smart Mesh Nexus v2로 각 1회 생성했다. 7회 생성과 7개 GLB 추출 성공, 계정 크레딧 차감액은 미표시다. 각 GLB의 파일 길이·메시 1개·UV·2048×2048 내장 텍스처를 확인했다. 입력 해시와 작업 ID는 생성 기록에 있다.

몸체에는 피팅복이 포함된다. 손과 니삭스·로퍼는 한쪽만 제작했다. 얼굴의 코와 눈가, 가발 내부 공간, 의상 안쪽과 접합부는 실물 점검이 필요하다. Tripo 미리보기만 확인했으며 이 단계에서 Blender 조립과 관통 검사, 리깅, Unity 적용은 하지 않았다. 기존 배치용 Blender 파일은 이번 부품을 포함하지 않는다. 사용자 미술 검수 대기.

## r004 · 독립 두상 검수 대기

[흉상](../../ArtSource/BlackPlum/04_review/hero/face_portrait.png) · [원화와 r002·r004 비교](../../ArtSource/BlackPlum/head.html) · [Blender 파일](../../ArtSource/BlackPlum/02_blender/BlackPlum_head_r004.blend) · [왼쪽](../../ArtSource/BlackPlum/04_review/hero/face_left.png) · [오른쪽](../../ArtSource/BlackPlum/04_review/hero/face_right.png) · [측면](../../ArtSource/BlackPlum/04_review/hero/face_profile.png) · [무채색](../../ArtSource/BlackPlum/04_review/hero/face_front_clay.png)

사용자가 r002의 미술 품질 미달을 지적했다. 앞선 위치 대조만으로 얼굴 인상을 판정할 수 없었다. 원본과 전신 작업 컬렉션을 숨기고 [새 두상과 장식](../../ArtSource/BlackPlum/02_blender/hero_head.py), [독립 헤어](../../ArtSource/BlackPlum/02_blender/hero_hair.py)를 만들었다. 얼굴과 턱을 한 표면에서 조형하고 눈꺼풀, 코와 입술에 굴곡을 넣었다. 선택한 원화로 내장 ImageGen에서 [채색 자료](../../ArtSource/BlackPlum/00_reference/head/albedo.png)를 만들어 UV에 연결했다. [생성 지시문](../../ArtSource/BlackPlum/00_reference/head/prompt.txt)을 보관했다. 추가 Tripo 호출은 없다.

Blender 5.2.2 격리 실행에서 저장본을 다시 열어 [이미지 패킹과 메시](../../ArtSource/BlackPlum/04_review/hero/quality.json)를 검사했다. 각 배열은 오브젝트 수, 평가 후 삼각형 수, 재질 수, 극소 면 또는 세 면 이상 공유 모서리가 검출된 목록, 열린 경계 목록 순이다. 보이는 흉상 136개 오브젝트, 삼각형 244,860개, 재질 12종. 두상과 헤어에서 열린 경계가 검출되지 않았다. 장식 곡선에는 끝단 경계가 있다. r003에서 귀걸이와 동정 위치를 고치고 r004를 촬영했다.

눈동자와 입선은 고정 채색이다. 눈 깜박임·시선 이동·발화 변형은 지원하지 않는다. 사선에서 먼 쪽 눈 폭과 귀 형상, 정수리 실루엣 및 목깃 접합은 추가 검수 대상이다. 옷깃은 흉상 전용이며 기존 몸체에 연결하지 않았다. 전신 통합, 리깅, 게임용 최적화와 Unity 검증은 미수행이다.

## r002 · 미채택

[이전 비교](../../ArtSource/BlackPlum/head_r002.html) · [이전 작업본](../../ArtSource/BlackPlum/02_blender/head_pilot_r002.blend) · [검수 기록](../../ArtSource/BlackPlum/04_review/face_findings.md)

얼굴 인상 검수용 r002에서 앞머리를 올리고 잔머리 11가닥과 별도 얼굴 곡면, 눈·입을 구성했다. r001의 귀 색상 문제를 보정했다. 정면 840px에서 정수리와 턱을 맞춘 원화의 추정 홍채 중심은 (349,443), (490,443)이고 보정본은 약 (350,442), (490,442)이다. 입 중심은 양쪽 모두 약 (420,550)이다. 시각 비교치이며 표정이나 눈꺼풀 변형은 평가하지 않았다.

Blender에서 r002를 다시 열어 초도본과 비교했다. 원본 컬렉션 정점, 작업본 기본 메시의 높이 1.4m 아래 정점, 검수 카메라 위치·회전·배율 및 조명 위치·출력이 동일하다. 작업 메시 30개, 삼각형 527,426개, 재질 10종. 외부 이미지 누락 0개. 전용 qa_check.py가 없어 Blender에서 직접 검사했으며 면적 1e-13㎡ 미만인 면과 세 면 이상이 공유하는 모서리는 없었다. 눈과 입, 잔머리는 열린 경계를 가진 별도 표면이다.

정면 홍채 가림은 개선됐지만 사선 턱 경계와 관자놀이의 거친 가닥, 측면 중복 장식이 남아 이 방식은 중단했다.

## 원화와 초도 모델

[제작 명세](../전달용/Tripo_Blender_MCP_Character_Production_Spec.html) · [브리프와 방향별 파일](../../ArtSource/BlackPlum/00_reference/brief.md) · [월드와 아트](../wiki/world-art.md)

내장 ImageGen 얼굴 수정본과 전신 4면도 제작. 원본에서 정수리 약 13px, 턱 141px, 치마 끝 513px, 양말 상단 530px, 밑창 866px로 육안 대조했다. 왼쪽 매화핀과 노리개 위치가 일치한다. 4개 파일 모두 1024×1792 PNG, 20MiB 미만이다. 손가락 분리와 자수 세부 일치는 모델 검수 시 재확인이 필요하다.

[선택한 얼굴](../../ArtSource/BlackPlum/00_reference/r003/face.png)과 [전신 4면도](../../ArtSource/BlackPlum/00_reference/r003/sheet.png)를 기준으로 전신 4장만 Tripo HD 3.5에 제출했다. 상세 형상·4K 1회 생성과 [GLB](../../ArtSource/BlackPlum/01_tripo/source.glb) 수신에 성공했다. [생성 기록](../../ArtSource/BlackPlum/01_tripo/generation.json)에 해시와 작업 ID를 보존했다. 실제 크레딧은 응답에 없다.

[Blender 초도본](../../ArtSource/BlackPlum/02_blender/BlackPlum_r001.blend) · [반입 수치](../../ArtSource/BlackPlum/02_blender/BlackPlum_r001.json) · [원화와 모델 비교](../../ArtSource/BlackPlum/compare.html). Blender 5.2.2 격리 실행, 임시 신장 1.68m, 삼각형 491,264개, 재질 1개, 4K 컬러맵 1장. ArtSource는 Git 제외 로컬 자료다.

전신 의상과 비례는 초안으로 채택한다. 초도 [정면](../../ArtSource/BlackPlum/04_review/face/face_front.png)과 [무채색](../../ArtSource/BlackPlum/04_review/face/face_front_clay.png)에서 앞머리가 양쪽 눈을 가렸다. [왼쪽](../../ArtSource/BlackPlum/04_review/turnarounds/left.png)에서 매화핀과 노리개가 중복된다.
