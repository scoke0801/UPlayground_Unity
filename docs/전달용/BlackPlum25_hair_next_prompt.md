# BlackPlum25 Sway25 이전 리그 요청 기록

> [인게임 액터 BlackPlum(14)](../work-status/black-plum.md#인게임-액터-발급)은 정본을 상속한다. 후속 검수는 전용 정의가 연결된 변형 프리팹으로 진행한다.

> 현재 작업 정본은 뒷머리 하단과 바로 위 연결부까지 수정한 [Sway25 Humanoid · Arin 체격](../work-status/black-plum.md#여성형-humanoid-기준)이다. 후속 헤어 작업은 정본 프리팹의 `Silk11_Rear.asset`에서 이어간다. 아래 수정 대상과 전용 컨트롤러, 실패 프레임은 이전 리그의 기록이다. 현행 모션과 모발 물리는 인게임에서 검수한다.

BlackPlum25 Adult형의 **Sway25 검수 사본에서 작업을 이어가 줘.** 먼저 달리기와 강공격에서 남은 의상 관통 세 곳을 재현하고 수정해 줘. 이어서 생머리 움직임, 얼굴과 헤어 그림자, 가슴 쪽 옷의 곡면까지 실제 동작에서 검수해 줘. 원인 분석과 계획에 그치지 말고 Blender 편집, Unity 적용, 재촬영과 재검사까지 진행해 줘.

## 시작점과 보존 범위

- 저장소 루트에서 `AGENTS.md`, [작업 위키](../wiki/README.md), [검은 매화 행](../wiki/world-art.md), [작업 상태의 Sway25 절](../work-status/black-plum.md#sway25-검수-사본), [재생성 절차](../../ArtSource/BlackPlum/Modular/02_blender/sway25/README.md)를 읽고 실제 에셋 참조와 기존 미커밋 변경을 대조해 줘. 액터 아트, 발 접지, Unity MCP 검증 지침을 적용해 줘.
- **전신·헤어 정본은 [Lite25](../../Assets/08.Models/Characters/BlackPlum25/Lite25/BlackPlum25_Lite.prefab)**야. Lite25와 Arc25, Mist25, Veil25, Luster25, Fiber25 등 이전 버전, 구매 원본, 공용 애니메이션과 실제 스폰 설정을 보존해 줘. Git 추적 밖의 파일과 `.meta`도 포함해 줘.
- **수정 대상은 [Sway25 프리팹](../../Assets/08.Models/Characters/BlackPlum25/Sway25/BlackPlum25_Sway.prefab)**과 그 전용 에셋이야. Unity에서 Sway25 전용 컨트롤러와 메시·재질 연결을 먼저 확인해 줘. 재생성 스크립트는 출력 경로를 확인하고 수정 전 상태를 복구할 수 있게 보존해 줘. `BuildSway.cs.txt`를 다시 실행하면 `BuildStance.cs.txt`로 전용 컨트롤러를 다시 연결해 줘.
- 최신 기준은 발 IK 적용 후의 [Retest.csv](../../ArtSource/BlackPlum/Modular/04_review/sway25/Retest.csv)와 [Stance.csv](../../ArtSource/BlackPlum/Modular/04_review/sway25/Stance.csv)야. 기존 `Sway25.blend`, `ReviewMotion.npz`, 영상과 1,582프레임 통과 기록은 발 IK 적용 전 자료야. 최신 사본의 결과와 구분해 줘.

## 먼저 재현할 문제

[격리 Play 재현 조건](../work-status/black-plum.md#sway25-교차-재현-조건)에 맞춰 검사해 줘. 아래 번호는 각 기록의 첫 프레임을 0으로 센 값이야. 1,102프레임 중 중복을 제외한 42프레임에서 교차가 있었어.

| 교차 부위 | 30fps 동작 촬영 | 60fps 고속 동작 |
|---|---|---|
| 왼쪽 양말과 구두 입구 | 34, 49, 64 | 68–69, 98–99, 128–129 |
| 무릎과 치마 앞판 | 167–173 | 334–347 |
| 치마와 노리개 가동부 | 발견되지 않음 | 343–359 |

1. 달리기와 강공격은 보유 카타나 팩의 외부 클립을 검수 인스턴스에 임시로 넣은 시험이야. 원래 시험 조건을 먼저 재현하고 발 IK 유무를 따로 비교해, 외부 모션의 발높이 문제와 의상 변형 문제를 구분해 줘. 실제 전투 모션과 스폰에는 연결하지 마.
2. [발목 웨이트](../../ArtSource/BlackPlum/Modular/02_blender/sway25/fitting.py)와 구두 안쪽 간격을 함께 살펴줘. 왼발이 크게 꺾일 때 양말이 구두 입구로 나오거나 뒤축이 접히지 않게 하고 반대쪽도 확인해 줘.
3. [치맛단 지지 본](../../Assets/02.Scripts/Manager/Actor/ActorClothHem.cs)과 [오프라인 계산](../../ArtSource/BlackPlum/Modular/02_blender/sway25/hem.py)을 맞춰 줘. `liftLimit 1.57`, `idleAngle 0.113`은 30fps 일부 자세에서만 효과를 본 미적용 후보야. 60fps에서 무릎과 노리개가 동시에 겹치는 343–347프레임을 특히 살펴줘. 평상시 치마가 과하게 벌어지거나 장식이 뜨지 않게 해 줘.
4. 메시를 숨기거나 물리를 끄거나 검사 대상을 줄여서 통과시키지 마. 실제 수정 후 같은 조건과 그 앞뒤 프레임에서 다시 검사하고, 문제가 남으면 원인을 좁혀 반복해 줘.

## 유지할 외형과 동작

- 흑자색 생머리의 길이, 가르마, 눈을 가리는 정도와 얼굴 인상을 유지해 줘. MagicaCloth 2의 뒷머리 5열과 옆머리 2열, 총 52개 본이 회전과 급정지 때 자연스럽게 늦게 따라오고 잔진동이 가라앉아야 해. 목덜미, 귀, 어깨, 옷깃의 관통과 접합부 612곳의 벌어짐을 확인해 줘.
- [얼굴 SDF와 앞머리 그림자](../../ArtSource/BlackPlum/Modular/04_review/sway25/ShadowSteps.jpg), 모발 다발의 음영을 유지해 줘. 고정 조명에서 고개와 카메라를 각각 돌려 눈이 묻히거나 얼굴 그림자와 모발 반사광이 갑자기 튀지 않는지 봐 줘.
- [가슴 쪽 저고리 앞판](../../ArtSource/BlackPlum/Modular/04_review/sway25/Tailoring.jpg)은 사선·측면과 단색 재질에서도 뾰족하거나 딱딱한 돌출 없이 이어져야 해. 기존 9방향 단면 검사에서 6mm 구간의 최대 기울기 변화가 52.22°에서 14.43°로 개선됐어. 이 곡면을 유지하고 소매·고름·자수와의 간격도 확인해 줘.

## 완료 기준과 결과물

- 열린 Unity Editor 하나에서 격리 저장과 검수용 인스턴스를 사용해 줘. 고개 회전 190프레임, 24fps 급회전·순간이동 192프레임, 30fps 기본·반대·넓은 회전 각 240프레임, 60fps 고속 동작 480프레임을 **수정본으로 새로 기록**해 줘. 총 1,582프레임에서 MagicaCloth 5개가 유효하고 [교차 검사](../../ArtSource/BlackPlum/Modular/02_blender/sway25/verify_motion.py) 9개 항목과 헤어 접합 검사를 모두 통과하는 게 목표야.
- [접지 비교](../../ArtSource/BlackPlum/Modular/02_blender/sway25/CheckStance.cs.txt)와 `stance.py`로 대기·방어·양방향 0.18초 전환을 60fps, 560프레임씩 다시 확인해 줘. 발 밀림, 밑창 높이와 상체·손 위치를 대조하고, 토폴로지·법선·웨이트와 전신·헤어별 삼각형 및 정점 증감도 보고해 줘.
- 검사를 통과한 새 기록으로 Blender 편집본과 전신 동작 영상을 갱신해 줘. 같은 조명과 자세에서 Lite25와 수정본의 앞판·정수리·후면을 비교하고 관통이 있었던 구간의 수정 전후 확대 화면을 보여줘. 물리를 끈 360도 프리뷰와 물리를 켠 RiverBasin4km 근접·TPS 후면 촬영을 구분해 줘.
- 수정 파일, 검사 결과, 남은 문제와 미수행 항목을 정리해 줘. 작업 상태 문서를 먼저 갱신하고 위키의 기존 행을 고쳐 줘. 미술 합격과 직접 조작은 사용자 테스트 대기로 남겨 줘. 정본 교체, 스폰 변경, 커밋, Player·Addressables 빌드는 하지 마.
