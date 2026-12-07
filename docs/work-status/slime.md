# 강변 슬라임 몬스터 시안

ImageGen 기본 도구로 강변 조우 구도, 대기 정면, 도약 직전 측면을 한 장에 제작했다. 청록색 몸체와 호박색 핵, 물결처럼 말린 윗선으로 형태를 잡았다. 무릎 높이는 시안용 가정이며 실제 크기와 등장 위치는 미정이다. [시안 원본](evidence/slime/concept.png) · [색감 참고 Unity 화면](evidence/river-basin-starter-cave-art/Unity-approach.png)

시안에서 세 구도의 몸체 형태와 색을 확인했다. [월드와 아트 위키](../wiki/world-art.md)

## 외형 제작

Astra 아티스트가 Blender MCP로 물결처럼 말린 윗선과 알갱이 모양의 눈을 모델링했다. ImageGen 청록 알베도를 몸체 UV에 배치하고 정면에 호박색 핵을 합성했다. Unity에서는 기존 `UPlayground/Character/CharacterToon` 셰이더의 윤곽광과 광택으로 젤리의 두께를 표현한다. [Blender 원본](../../Tools/ArtSource/Slime/Slime.blend) · [Unity FBX](../../Assets/08.Models/Characters/Slime/Slime.fbx) · [ImageGen 원본](../../Tools/ArtSource/Slime/Slime_Jade_ImageGen.png) · [Unity 몸체 알베도](../../Assets/08.Models/Characters/Slime/Textures/Slime_Body_Albedo.png)

Blender에서 몸체 자기 교차와 비다양체 모서리가 각각 0건임을 확인했다. Unity Editor의 독립 프리뷰에서 폭 0.748m, 높이 0.546m, 깊이 0.557m, 바닥 피벗, +Z 전방, 메시 3개와 총 7,700삼각형을 확인했다. 각 메시의 UV·노멀·탄젠트와 재질 2종이 로드됐고 몸체에는 sRGB 알베도(1024×1024)가 연결됐다. [Blender 사선](evidence/slime/blender-three-quarter.png) · [Blender 측면 근접](evidence/slime/blender-profile.png) · [Unity 사선](evidence/slime/unity-quarter.png) · [Unity 측면](evidence/slime/unity-side.png)

시안용 무릎 높이를 외형 크기에 반영했다. 월드 조명과 실제 TPS 거리에서 윗선·눈이 읽히는지, 청록색과 호박색이 초원에서 구분되는지는 사용자 테스트 대기다.

## 애니메이션

Astra 아티스트가 Blender MCP에서 몸체와 두 눈이 함께 변형되는 4본 리그와 30fps 클립 7개를 만들었다. `Hit`은 짧은 피격, `Hurt`는 무겁게 무너지는 피격으로 정의했다. 이동은 `Move_Hop`을 반복하며 루트는 제자리를 유지하므로 월드 전진은 이동 시스템에서 연결한다. [Blender 애니메이션 원본](../../Tools/ArtSource/Slime/Slime_Animation.blend) · [Unity Generic FBX](../../Assets/08.Models/Characters/Slime/Slime_Animation.fbx) · [Blender 대표 자세](evidence/slime/animation-contact.png) · [Unity 주요 자세](evidence/slime/animation-unity.png)

| 클립과 Unity 자세표 순서 | 길이 | 주요 동작 |
|---|---:|---|
| `Hit` | 0.43초 | 3프레임에 짧게 뒤로 튕기고 복귀 |
| `Hurt` | 1.00초 | 9–13프레임에 옆으로 무너지고 24프레임의 반동을 거쳐 복귀 |
| `Die` | 1.60초 | 바닥에 납작하게 주저앉아 39–49프레임에 최종 자세 유지 |
| `Attack_01_Bump` | 0.80초 | 낮게 몸을 밀어 10–12프레임에 앞쪽으로 몸통박치기 |
| `Attack_02_Leap` | 1.47초 | 움츠렸다 전방으로 크게 도약하고 27프레임에 착지 |
| `Attack_03_Slam` | 1.53초 | 위로 길게 늘어났다 27프레임에 내려찍고 29프레임에 최대 압축 |
| `Move_Hop` | 0.97초 | 낮게 뛰어 21프레임에 착지하고 반복 |

프레임 번호는 Blender의 시작 번호 1을 기준으로 한다. 공격의 접촉 프레임은 후속 MotionSet 저작용이며 게임 타격 판정은 미연결이다. Blender에서 241프레임의 몸체와 눈 접촉을 검사했고 눈이 떨어진 프레임은 0건이었다. Unity Editor에서 30fps 클립 7개, Generic Avatar, 스킨 메시 3개와 기존 재질 연결을 확인했다. 모든 프레임의 몸체 스킨 정점을 샘플링했으며 바닥 관통과 루트 이동이 없었다. 이동 점프의 지면 이탈 최고점은 0.122m이고 반복 경계의 몸체 자세와 정점 이동량이 일치했다. 게임 씬 배치와 이동·공격 연결은 미수행이다. 실제 플레이 거리에서의 감각은 사용자 테스트 대기다.

30fps 프리뷰 영상은 287프레임이며 마지막에 이동 점프를 두 번 연달아 보여준다. 출력 영상을 Blender에서 다시 열어 동작 전환과 두 점프를 확인했다. [연속 프리뷰 영상](evidence/slime/animation-preview.mp4)

## 젤 표면과 표정

위 영상과 수치는 표정 추가 전의 몸체 동작 기록이다. 현재 원본과 FBX에는 기존 리그에 좌우 눈 본을 하나씩 추가했다. Blender MCP 응답 지연으로 표정 저작·저장에는 같은 버전의 백그라운드 Blender를 사용했다. 약한 피격 때 짧게 찡그리고, 강한 피격 때는 한쪽 눈부터 감는다. 도약 때 눈이 커졌다가 착지 때 깜빡이며 사망 끝에서는 감은 자세를 유지한다. 기존 몸체와 비교한 241프레임에서 몸체 정점 변위와 눈이 분리된 프레임 수는 0이다. Unity에서 일곱 클립 모두 좌우 눈 본의 애니메이션 곡선을 확인했다. [표정 확대](evidence/slime/animation-expressions.png)

캐릭터 툰 셰이더에 젤 표면 강도를 추가하고 슬라임 몸체에 0.69를 적용했다. 시간에 따라 변하는 표면 반사, 얇은 가장자리의 역광, 호박빛 핵을 가로지르는 집광 띠로 두께와 흐름을 표현한다. Unity Editor에서 컴파일 메시지와 적용 화면을 확인했다. 실제 월드 조명과 전투 거리에서의 가독성은 사용자 확인 대기다. [Unity 사선](evidence/slime/gel-quarter.png) · [측면](evidence/slime/gel-side.png) · [표정과 몸체 동작](evidence/slime/gel-expressions-unity.png)

## 액터 ID 발급

몬스터 액터 ID `Slime`을 발급하고 표시 이름을 ‘강변 슬라임’으로 정했다. Unity Editor에서 액터 DB의 문자열 ID 조회가 새 정의를 반환함을 확인했다. [액터 정의](../../Assets/10.Datas/Actor/DataBase/Slime.asset) · [액터 DB](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset) · [전투 위키](../wiki/combat.md)

## 몬스터 3종 락온 연결

강변 슬라임·그루터기 트렌트·거대 달팽이의 정의에 스폰 프리팹과 프로젝트 기본값을 사용하는 능력치 프로필을 연결했다. 각 프리팹 루트의 `MonsterActor`는 해당 정의를 참조한다. `Enemy` 레이어에는 모델 실측 중심에 트리거 캡슐을 배치했다. Unity Editor에서 세 액터의 DB 조회, 정의 연결, 카메라 락온 레이어 마스크 포함 여부, 중심 소켓과 기본 체력 100을 확인했다. 실제 락온 입력과 카메라 구도는 사용자 테스트 대기다. [강변 슬라임 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_Slime.prefab) · [그루터기 트렌트 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_StumpTreant.prefab) · [거대 달팽이 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_GiantSnail.prefab)

## 초반 초지 전투 연결

**RB-OPEN-ACTORS-01 · S2.** RiverBasin4km 실플레이에서 “락온 카메라 고정은 되는데 락온 UI가 안보임. 그리고 안죽음” 제보를 받았다. 화면에서 강변 슬라임 체력은 `0/100`이었다. 행동이 없고, 크기가 작아 플레이어 공격이 잘 닿지 않는다는 제보도 포함됐다. 재현 빈도와 장비는 미확인이다.

세 스폰 프리팹에 기존 락온 표식, KCC 이동 컨트롤러, Animator 및 전투 AI를 연결했다. 강변 슬라임은 몸통박치기, 그루터기 트렌트는 뿌리팔 후려치기, 거대 달팽이는 머리 밀치기를 기본 공격으로 사용한다. 새끼거미의 기본 근접 공격 피해를 초기 기준으로 사용했고 종마다 기존 공격 클립의 접촉 시점에 타격을 연결했다. [공용 행동 규칙](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/EnemyBehavior_RiverBasinOpeningCreatures.json) · [슬라임 공격](../../Assets/10.Datas/Actor/Enemy/Slime/GA_Slime_Basic.asset) · [트렌트 공격](../../Assets/10.Datas/Actor/Enemy/StumpTreant/GA_StumpTreant_Basic.asset) · [달팽이 공격](../../Assets/10.Datas/Actor/Enemy/GiantSnail/GA_GiantSnail_Basic.asset)

슬라임 모델을 1.75배로 키웠다. 몸체 높이는 약 0.55m에서 0.96m가 됐다. 이동 캡슐과 피격 캡슐을 키우고 락온·체력 표시 위치와 박치기 판정을 맞췄다. [슬라임 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_Slime.prefab)

**격리 Play 확인 통과.** 새 라온 세션에서 세 액터를 한 종씩 생성하고 게임패드 입력으로 락온했다. 세 표식이 활성화됐고 거대 달팽이의 표식은 게임 화면에서도 확인했다. 확대 후 슬라임은 라온의 일반·강공격으로 HP 0과 사망 상태에 진입했다. 트렌트는 HP가 100에서 약 19.5로 줄고 후속 공격 뒤 사라졌다. 달팽이는 HP 0에서 사망 모션을 재생했다. 교전 중 새 오류는 없었으며, 세션 시작 시 기존 로케일 오류가 다시 기록됐다. [달팽이 락온 화면](evidence/giant-snail/runtime-lock-on.png)

**사용자 테스트 대기.** 북서 출구 실제 배치 지점에서 세 몬스터에 각각 락온하고 기본 공격으로 체력이 줄어드는지, HP가 0이 되면 표식과 체력 표시가 해제되고 사망 처리가 끝나는지 확인한다. 결과는 `RB-OPEN-ACTORS-01 / 통과·실패·미수행 / 몬스터와 실제 증상 / 화면 또는 로그`로 기록한다.

## 시안 생성 프롬프트

```text
Use case: stylized-concept. A polished landscape creature concept sheet for UPlayground, a stylized 3D third-person medieval-fantasy action RPG. One original common riverbank slime, about knee-high for exploratory scale. Use the attached actual Unity screenshot only to guide the muted grass, worn masonry and lighting palette. Main left two-thirds: full-body three-quarter low-overhead gameplay-like view of the slime at the edge of a pale gravel path with sparse grass and one old mossy stone in the far background. Keep the environment understated. Right third: two clean production studies of exactly the same individual on neutral warm slate, front idle at top and true side visibly compressed before a hop below. Give it a broad low resilient blue-green jade jelly mass, a slightly asymmetrical folded crest like water curling over a smooth pebble, a wide rounded grounded base, smooth satin surface, a little soft translucency at the thinnest rim only, and a single diffuse muted amber core visible through the body. Two small dark bead-like eyes set near the upper front make it mildly wary and curious. No visible mouth is needed. Render surfaces with controlled toon color bands, broad highlights and minimal microdetail, in the style of a polished stylized 3D game creature. Readable clean silhouette, cool jade distinct against the softer olive grass. Charming but still recognizable as an action-game monster, subtle expression, no mascot proportions, gore, teeth, bodily anatomy, dripping mucus, goo strings, horror, busy particles, neon, toy plastic, typography, or logos.
```

## 몸체 바탕색 생성 프롬프트

```text
Use case: stylized-concept. Generate a square seamless 2D sRGB BASE COLOR texture for the jelly skin of an original small 3D fantasy slime. The image is exclusively a flat full-bleed texture swatch. Fill the square uniformly across edge to edge with subtly mottled muted deep sea-jade and teal. Target the middle of the swatch near sRGB hex 477F72, with color variations about ten percent around that, richest blue-teal and desaturated celadon blending into soft broad watercolor-like cloudy swirls. Hand-painted game texture with low contrast, very quiet, smooth translucent jade material impression from pigment alone. Balanced distribution of color, no obvious large center patch. Seamless on all repeat edges. Albedo for further UV compositing, so no directional or baked illumination, shiny glints, bright highlights, silhouettes, rim, shadows, depth, veins, bubbles, dots, cracks, grit, pebble shapes, text, trim border, or perspective. Image reads as gentle soft pigment variation, not stone, leather, wood, or noisy fabric.
```
