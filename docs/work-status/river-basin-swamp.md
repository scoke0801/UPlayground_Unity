# RiverBasin4km 갈대물 늪 작업 상태

[설계 정본](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SWAMP_DESIGN.md) · [ImageGen 시안 원본](river-basin-swamp-evidence/swamp-concept.png)

## 현재 상태

북부 범람원에서 같은 갈래 고사목이 잇따라 보이던 강둑을 수정했다. 갈래 고사목은 26그루에서 6그루로 줄이고 같은 모델끼리 수평거리 175m 이상을 확보했다. 넓게 뒤틀린 고사목은 6그루, 큰 밑동은 7개를 남겼다. 비운 30자리 중 8곳에 낮은 자작나무 파편을 놓았다. Unity에서 같은 시점으로 [수정 전](river-basin-swamp-evidence/broken-bank-before.jpg)과 [수정 후](river-basin-swamp-evidence/broken-bank-after.jpg)를 확인했다. 실제 이동 중 인상은 사용자 테스트 대기다.

월드 재생성 시 아래 1차 배치 후 [고사목 간격 조정](../../Tools/RiverBasinWorld/SwampArt/space-dead-trees.cs.txt)을 실행한다.

### 1차 배치

북부 범람원의 못 가장자리와 본류 양안에서 버드나무를 89그루에서 17그루로 줄였다. 기존 자리 중 38곳에는 잎이 마른 나무 두 종류, 11곳에는 부러진 밑동, 7곳에는 쓰러진 줄기를 놓고 16곳은 비웠다. 쓰러진 줄기는 기존 배치와 합쳐 18개다. 월드 재생성 시 원래 식생 89그루를 배치한 뒤 [고사목 배치 스크립트](../../Tools/RiverBasinWorld/SwampArt/dress-dead-trees.cs.txt)를 실행한다.

Unity 편집 씬에서 배치 수량과 두 식생 그룹의 렌더러 재질 누락 0건을 확인했다. 같은 카메라의 [변경 전](river-basin-swamp-evidence/dry-bank-before.jpg)과 [변경 후](river-basin-swamp-evidence/dry-bank-after.jpg), [강둑 근접 화면](river-basin-swamp-evidence/dry-bank-detail.jpg)을 기록했다. 실제 TPS 이동 중 시야와 통행감은 사용자 테스트 대기다.

## 늪 이동속도 감소

범람원의 못과 샛물길에 발이 잠기면 「늪의 진흙」이 붙는다. 이동속도 -35%, 지속 3초이며 물 안에 있는 동안 0.25초마다 갱신한다. 수치는 [Effect 에셋](../../Assets/10.Datas/Ability/Environment/GE_Environment_SwampSlow.asset)에서 바꾼다. [설계 규칙](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SWAMP_DESIGN.md#늪의-이동-방해)

| 항목 | 내용 |
|---|---|
| 판정 | 씬의 `RiverBasin 북부 범람원` 루트에 둔 `WaterSurfaceEffectSource` 하나가 하위 활성 수면 12개(못 10, 샛물길 2)에 적용된다. 월드를 다시 만들면 [연결 스크립트](../../Tools/RiverBasinWorld/SwampArt/bind-swamp-slow.cs.txt)를 실행한다 |
| 이동 반영 | 플레이어의 걷기·달리기·전력질주·웅크리기·음용 중 이동·공격 중 이동 입력. 대시·회피·공중·수영과 몬스터·NPC는 느려지지 않는다 |
| 아이콘 | Codex CLI ImageGen 제작. 원본 `ArtSource/StatusIcons/SwampSlow/`, 적용본 `Assets/04.Images/UI/EffectIcon/Debuff_Icon_SwampSlow.png`. 두 경로 모두 Git 추적 밖 |
| 함께 고친 것 | 이동속도 속성을 읽는 이동 코드가 없어 새로 연결했다. HUD의 해로운 효과 기호는 글꼴에 없는 문자라 하이픈으로 바꿨다 |

2026-12-07 격리 새 게임(라온, 실행 `20261207_202208_819`, 순간이동과 가상 패드 사용)에서 못 01 안의 달리기 4.22m/s(기본 6.5×0.65), 이동 모션 시간 배율의 설정값 0.65(재생 클립 속도 측정은 아님), 효과 1중첩 유지를 확인했다. 물을 벗어난 뒤 약 3초 후 배율 1로 돌아왔다. HUD 아이콘 객체와 남은 시간 표시를 확인했다. 늪 밖 수면 33개에는 연결이 없다. 이 실행의 새 오류는 0건이다.

플레이어가 이동속도 속성을 처음 읽게 되어, 이후 추가하는 체급·장비·스킬트리·패시브의 이동속도 보정도 이제 실제 속도에 반영된다. 현재 데이터에는 플레이어용 보정이 없다. 이 실행 뒤 웅크림에서 일어서는 모션의 배율 복원을 추가했고, 일어서기는 아래 추가 확인에서 실행했다.

마지막 변경본의 컴파일 성공을 확인했다. 연결 스크립트를 저장 씬에 다시 실행해 Effect 에셋이 그대로이고 활성 수면 12개가 유지되는 것을 확인했다. 같은 씬에는 다른 작업의 [Sandworm 배치](sandworm.md#riverbasin4km-사막-배치)가 함께 저장되어 있어 씬 전체 diff에 섞여 보인다. 작업 전 씬 사본은 `output/RiverBasinSwamp/pre-slow/`에 있으며 Sandworm 배치 이전 상태이므로 통째로 되돌리지 않는다.

2026-12-07 추가 MCP Play 확인(실행 `20261207_222549_749`, 순간이동·가상 패드·키보드 입력 주입·캐릭터 해금 치트 사용, 진행 검증 근거 아님):

| 항목 | 결과 |
|---|---|
| 달리기 / 전력질주 | 4.22 / 6.49m/s (기본 6.5 / 10의 65%) |
| 웅크려 걷기 | 3.25m/s, 이동 중 모션 배율 0.65, 정지 중 1 |
| 파티 교체 | 늪에서 효과를 받고 마른 땅에서 라온→아린 교체. 물 밖에서 1중첩·배율 0.65 유지 |
| 본류 `Water_5_2` (수심 0.63m) | 약 5초 동안 효과 없음, 달리기 6.35m/s |
| HUD | 장화 아이콘, 빨간 테두리, 남은 시간, `-` 표시 확인. 남은 시간 숫자가 아이콘 아래 진흙을 가린다. [화면](river-basin-swamp-evidence/slow-hud.png) · [확대](river-basin-swamp-evidence/slow-hud-icon.png) |

공격 중 이동 입력(`Hwarin_Ultimate`, `DoubleAxe_Signature`에서 사용)과 음용 중 이동의 속도는 측정하지 않았다. 세션 오류 2건은 이전 검증의 대기 중이던 화면 저장 실패와, 확인 중 시도한 자동 보행의 NavMesh 경로 없음이다.

**웅크림 해제 불가(기존 결함, 수정):** 웅크린 뒤 C를 다시 눌러도 웅크림 상태에 남아 이동할 수 없었다. `PlayerCrouchingState`가 종료를 클립의 `OnEnd` 콜백에만 맡겼는데, MotionSet 재생기가 마지막 포즈에서 멈추면 이 콜백이 불리지 않는다. 상태가 재생기의 재생 여부를 직접 확인하도록 바꾸고, 모션이 없거나 끝나지 않으면 모션 길이+0.5초에 빠져나오게 했다. 컴파일 성공 후 격리 Play(실행 `20261207_224616_370`, 키보드 입력 주입)에서 마른 땅과 늪 각각 정지 일어서기는 Idle, W를 누른 채 일어서기는 GroundMove로 약 1.1초 뒤 전환했다(일어서기 모션 1.0초, 시간 상한 1.5초이므로 정상 종료 판정). 클립 `OnEnd`로 끝내는 다른 플레이어 상태(넉다운 기상, 잡힘, 특수 브레이크 공격, 상호작용, 대기 변형)는 같은 위험이 있는지 확인하지 않았다. 모션 없음·시간 상한 분기, 낮은 천장 아래, 게임패드(웅크리기 바인딩 없음)는 확인하지 않았다. 일어서는 동작의 체감은 **사용자 테스트 대기**다.

미수행: 자동 테스트. 느려지는 체감, 발 미끄러짐, 아이콘 가독성, 3초와 -35% 수치는 **사용자 테스트 대기**다.

## 동안 본류 물가 접합

사용자 화면과 가까운 낮은 각도에서 본류 물가의 삼각형 절단선을 재현했다. 인접한 09번 배후습지 수면을 잠시 가린 비교에서도 절단선이 남았다. 해당 본류 메시 외곽의 실측 129점 중 119점에서 외곽이 땅 위로 드러났으며, 가장 높은 차이는 2.18m였다.

Astra가 원래 지형 단면과 본류 메시의 높이에 맞춰 Terrain_4_5의 동안 둑을 국소 복원했다. 갈대 2군락은 다시 접지하고 부엽 2군락은 인접한 얕은 물로 옮겼다. 같은 구도와 더 낮은 물가 시점에서 삼각형 절단선이 사라졌다. 강둑 7단면에서 메시 외곽을 덮는 지형 여유는 0.52–0.68m였다. 저장 씬 재개방 후 서안 NavMesh 6/6, 누락 재질과 셰이더 오류 0건을 확인했다. 본류 렌더 수면 아래의 편집 모드 수영 높이 조회는 검사한 7곳에서 응답이 없었으며 실제 플레이 수영 전환은 미검증이다. [동일 구도 전](river-basin-swamp-evidence/east-shore-before.png) · [동일 구도 후](river-basin-swamp-evidence/east-shore-after.png) · [더 낮은 물가 시점](river-basin-swamp-evidence/east-shore-low.png) · [지형 복원 스크립트](../../Tools/RiverBasinWorld/SwampArt/restore-east-riverbank.cs.txt)

## 동안 배후습지 재조형

사용자가 지목한 동안 08–11에서 수위 차가 약 9m인 양쪽 연결 수로의 절개를 메웠다. 가운데 09–10은 수면이 퍼지는 만입과 물 위로 드러나는 낮은 퇴적지가 교차하는 넓은 습지로 합쳤다. 양 끝은 독립된 웅덩이로 두고 수면을 탁한 녹갈색으로 조정했다. 바뀐 물가에서 기존 수변 식생의 높이를 다시 맞췄다. [같은 구도 조감 전](river-basin-swamp-evidence/east-refine-before.png) · [조감 후](river-basin-swamp-evidence/east-refine-after.png) · [본류 방향 조감](river-basin-swamp-evidence/east-refine-along-river.png) · [물가 시점](river-basin-swamp-evidence/east-refine-bank.png)

본류 가장자리 지형과 북쪽 타일 접합선을 복원했다. 새 수면 3곳에서 높이 조회 191개 표본이 통과했다. 저장 씬을 다시 열어 서안 NavMesh 6/6, 누락 재질과 셰이더 오류 0건을 확인했다. 동안의 실제 TPS 횡단은 사용자 테스트 대기다. [저작 스크립트](../../Tools/RiverBasinWorld/SwampArt/reshape-east-backwaters.cs.txt)

## 샛물길과 식생 색

물길과 지형을 먼저 정하고 필요한 시설을 배치한 Crytek의 Dawson Delta 제작기, 기존 저점과 습지를 잇는 야키마강 복원 사례를 참고했다. 사용자가 지목한 서안 수문과 충돌체 3개를 씬에서 걷었다. 초소와 기존 보관함은 서안에서 이용할 수 있다. [Crytek 제작기](https://www.cryengine.com/news/view/cryengine-forge-making-hunt-showdown) · [야키마강 복원](https://www.fws.gov/project/floodplain-restoration-salmonid-habitat)

Astra가 샛물길 5개를 만들어 못 8곳을 세 물길로 이었다. 새 물길 중앙선 1,095개 표본 수심은 0.18–0.99m였고, 주변 식생 116개는 바뀐 지표에 다시 맞췄다. 본류와 도로 사이에 기존 접근 공간을 둔다. [조감 전](river-basin-swamp-evidence/connected-before-overview.jpg) · [샛물길 반영 조감](river-basin-swamp-evidence/channel-after-overview.jpg) · [저작 스크립트](../../Tools/RiverBasinWorld/SwampArt/connect-north-floodplain.cs.txt)

기존 버드나무 메시와 잎 텍스처를 써서 지역 전용 절단 재질로 수관을 짙은 녹색으로 조정했다. 버드나무 재질을 URP Lit으로 바꾸면서 해당 수관의 기존 셰이더 바람 변형은 빠졌다. 갈대 잎은 채도를 낮추고 수련은 기존 재질을 쓴다. 저장 씬을 다시 열어 최종 색, 누락 재질과 셰이더 오류 0건, 서안 순환 보행 경로 6/6과 보관함 참조 1개를 확인했다. 보행 경로 샘플에서 최대 수심은 0.56m였다. 실제 플레이 이동과 첫 방문 시간은 사용자 테스트 대기다. [동안 수로와 수관](river-basin-swamp-evidence/connected-final-east.jpg) · [수문을 걷은 서안](river-basin-swamp-evidence/connected-final-west.jpg) · [식생 저작 스크립트](../../Tools/RiverBasinWorld/SwampArt/tone-north-floodplain.cs.txt)

## 범람원 지면 연결

못 주변의 짙은 도색이 초록 둔치에서 끊겨 보이던 구역을 다시 칠했다. Astra가 B2 양안의 옛 물길을 따라 숲 흙과 젖은 호안 레이어를 넓히고, 외곽 초지로 갈수록 비중을 줄였다. 물길 중심 가까이에서는 경사진 못 둑에도 같은 퇴적토가 이어지도록 했다. [조감 전](river-basin-swamp-evidence/blend-before-overview.jpg) · [조감 후](river-basin-swamp-evidence/blend-after-overview.jpg) · [눈높이 전](river-basin-swamp-evidence/blend-before-bank.jpg) · [눈높이 후](river-basin-swamp-evidence/blend-after-bank.jpg)

Unity에서 terrain 6개 타일의 도색 변경 21,484셀을 확인했다. 원본과 비교한 높이·나무·잔디 디테일 및 비대상 레이어는 일치했다. 동일 카메라의 조감과 눈높이에서 타일 사이 지면 전이를 확인했다. 실제 조작 상태의 미술 검수는 사용자 테스트 대기다. [도색 스크립트](../../Tools/RiverBasinWorld/SwampArt/blend-north-floodplain.cs.txt)

## B2 범람원 이전

사용자가 표시한 세계수 마을·중앙 성채 북쪽의 하천과 양안 저지대를 새 후보로 확정했다. 남서 호안에 배치했던 늪 루트와 하위 배치, 지역 NavMesh를 씬에서 제거했다. 이전 저작 전 사본과 대조해 높이 패치 151×211 표본과 도색 패치 40×45 표본을 복원했다. 해당 영역에서 높이와 도색의 불일치는 0건이었다.

B2 교량 양안의 Terrain_3_5, Terrain_4_5, Terrain_5_5에 못 11개와 기존 버드나무 89그루, 갈대 697군락, 수련 224군락, 고사목 11개를 배치했다. 수문은 X2023/Z2749 물가에, 초소와 기존 보상 플래그를 쓰는 보관함은 X2008/Z2711에 놓았다. 서안 진입점은 X2050/Z2709다. [조감 전](river-basin-swamp-evidence/north-before-overview.jpg) · [조감 후](river-basin-swamp-evidence/north-after-overview.jpg) · [서안과 수문](river-basin-swamp-evidence/north-after-bank.jpg) · [남서 호안 복원](river-basin-swamp-evidence/southwest-restored.jpg)

못 11개 중심에서 물 높이 조회와 렌더 메시 높이 차 0m, 중심 수심 0.96–1.08m를 확인했다. 못 바깥 88개 지점에서 침수 오인은 0건이었다. 야외 수면 설정을 적용해 조감과 동안 두 지점에서 찻빛을 확인했다. 수문 앞 수심은 24cm다. Unity 저장 씬을 다시 열어 서안 NavMesh 표본과 순환 경로 각 6/6, 보관함 참조, 누락 재질과 셰이더 오류 0건을 확인했다. 조감 거리에서는 수관 LOD가 생략되고 일부 둑의 지형 윤곽이 각지게 보인다. 실제 조작과 첫 방문 10분 목표는 사용자 테스트 대기다. [동안 남쪽](river-basin-swamp-evidence/north-east-south-bank.jpg) · [동안 북쪽](river-basin-swamp-evidence/north-east-north-bank.jpg) · [범람원 저작](../../Tools/RiverBasinWorld/SwampArt/place-north-floodplain.cs.txt) · [랜드마크 배치](../../Tools/RiverBasinWorld/SwampArt/place-floodplain-landmarks.cs.txt) · [서안 보행 데이터 생성](../../Tools/RiverBasinWorld/SwampArt/bake-floodplain-walk.cs.txt)

아래 남서 호안의 화면과 검사는 이전 배치 기록이다.

## 버드나무 교체와 늪 수면

기존 Idyllic Fantasy Nature의 WillowTree_01_Green부터 WillowTree_05_Green까지 각 3그루를 사용했다. 생성한 버드나무 프리팹과 모델, Blender 원본과 생성 코드를 제거했다. 갈대와 고사목은 그대로 쓰며 고사목이 참조하는 나무껍질 재질은 보존했다. [교체 후 줄기와 수관](river-basin-swamp-evidence/surface-after-willow.jpg)

늪 안의 수면 메시를 여울 여섯 곳에서 측정했다. 수면은 Y 15.04m였고 바닥은 Y 14.27–14.76m였다. 미국 국립공원관리청이 설명한 탄닌의 찻빛과 잔잔한 물의 부평초 군락을 참고해, 수심과 보는 각도에 따라 바닥·찻빛·하늘 반사의 비중을 바꿨다. 낮은 카메라에서 수면이 일정한 줄무늬로 보이던 첫 시안은 미세한 잔물결로 조정했다. [조사 자료 — 물빛](https://www.nps.gov/greg/learn/index.htm) · [조사 자료 — 부평초](https://www.nps.gov/miss/learn/nature/duckweed.htm) · [늪 수면 프리팹](../../Assets/03.Prefabs/Environment/RiverBasinWorld/PF_ReedMarshSurface.prefab)

다시 연 저장 씬에서 버드나무 15그루, 순환 경로 NavMesh 연결 5/5, 추가 수면 콜라이더 0개, 수면 셰이더 오류와 누락 재질 0건을 확인했다. 낮 시간 Editor 캡처로 비교했으며, 야간·비·수중 전환과 실제 TPS 프레임 시간은 사용자 테스트 대기다. [물가 전](river-basin-swamp-evidence/surface-before-bank.jpg) · [물가 후](river-basin-swamp-evidence/surface-after-bank.jpg) · [징검돌 전](river-basin-swamp-evidence/surface-before-ford.jpg) · [징검돌 후](river-basin-swamp-evidence/surface-after-ford.jpg) · [전경](river-basin-swamp-evidence/surface-after-overview.jpg)

## 수변 식생 재작업

아래는 최초 식생 재작업 당시의 기록이다. 현재 버드나무와 수면은 위 교체 결과를 사용한다.

낮은 폴리곤 수의 기존 수목과 부들에서 모서리와 반복이 눈에 띈다는 사용자 피드백을 반영했다. Astra가 Blender에서 판근과 늘어진 가지가 있는 버드나무, 줄기마다 잎이 휘는 부들·갈대 군락, 옆으로 누운 고사목을 제작했다. 입구와 둔덕에 버드나무 15그루, 여울 가장자리에 갈대 군락 139개를 배치했다. 물가에는 고사목 4개와 수련 82군락을 놓고 웅덩이 세 곳에 낮은 물안개를 연결했다. 젖은 둑과 얕은 바닥에 숲 흙과 풀 지면을 섞었다. [이전 입구](river-basin-swamp-evidence/after-entry.jpg) · [같은 위치의 재작업 후](river-basin-swamp-evidence/wetland-entry.jpg) · [갈대와 수련 근접](river-basin-swamp-evidence/wetland-reeds.jpg) · [버드나무 근접](river-basin-swamp-evidence/wetland-willow.jpg) · [조감](river-basin-swamp-evidence/wetland-overview.jpg)

버드나무와 갈대는 근거리와 원거리 모델을 각각 제작해 LODGroup으로 전환한다. Blender FBX 재임포트 기준 버드나무는 64,088 / 13,396삼각형, 갈대 군락은 11,312 / 1,950삼각형이다. Unity에서 저장본의 보행 경로 5/5, 초소 진입 캡슐 13/13과 재질 참조를 확인했다. 실제 TPS에서의 잎 전환, 야간 시야와 GPU 프레임 시간은 사용자 테스트 대기다. [원본과 제작 스크립트](../../Tools/RiverBasinWorld/SwampArt/) · [Unity 적용 모델·재질·프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/Swamp/Vegetation/) · [검사 결과](river-basin-swamp-evidence/wetland-editor-check.txt)

## 배치 반영

RiverBasin4km 기본 프리뷰 씬의 남서 호수 서안에 늪지를 저장했다. 입구 (568, 1022), 수문 (591, 935), 관리초소 (553, 872), 복귀 둑 (529, 912)은 X/Z다. 기존 Y 15.04m 호수 수면 아래에 얕은 물바닥을 만들고, 목책길과 징검길 2개, 갈대섬, 마른 석축길과 복귀 둑을 이었다. [기본 프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [지형 타일](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_1_1.asset)

Astra가 Blender MCP로 수문 4,972삼각형, 초소 8,404삼각형의 모델을 제작했다. FBX를 다시 읽어 피벗, UV, 비다양체 모서리 0개를 확인했다. 석조·목재·기와 재질과 식생·목책 프리팹은 프로젝트의 기존 에셋을 사용했다. [Blender 원본과 스크립트](../../Tools/RiverBasinWorld/SwampArt/) · [Unity FBX·재질·NavMesh](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/Swamp/) · [수문 모델 렌더](../../Tools/RiverBasinWorld/SwampArt/SM_SwampSluice.png) · [초소 모델 렌더](../../Tools/RiverBasinWorld/SwampArt/SM_SwampWatchHut.png)

[조감 전](river-basin-swamp-evidence/before-overview.jpg) · [조감 후](river-basin-swamp-evidence/after-overview.jpg) · [입구 전](river-basin-swamp-evidence/before-entry.jpg) · [입구 후](river-basin-swamp-evidence/after-entry.jpg) · [수문](river-basin-swamp-evidence/after-sluice.jpg) · [초소 진입과 보관함](river-basin-swamp-evidence/after-hut.jpg)

| 확인 | 상태와 근거 |
|---|---|
| 저장 씬과 통행 | Unity 저장본의 입구·목책·수문·초소·복귀 둑 NavMesh 연결 5/5, 초소 정면 캡슐 장애물 0/13, 누락 재질·셰이더 0을 확인했다. 방앗간 마을까지 지형 표본 71점, 약 623m의 육지 경로가 나왔다. 마을까지의 실제 길 찾기는 사용자 테스트 대기다. [Editor 검사](river-basin-swamp-evidence/editor-check.txt) |
| 물과 보관함 | 기존 수면 높이 조회와 북쪽 타일 경계의 이음을 확인했다. 기존 보관함에 늪지 전용 개봉·지급 플래그를 연결했다. 저장·재진입과 보상 지급, 실제 수영 전환, 물소리·파문은 사용자 테스트 대기다. |
| 환경 연출 | 기존 월드 물·조명과 수면 물안개 세 곳을 사용한다. 전용 환경음은 미수행이다. |
| 시간과 미술 | 목표는 입구 갈림길부터 높은 둑 복귀까지 첫 방문 8–12분이다. 실제 소요 시간, 초견 가독성, 카메라 가림, 야간·비의 시야와 성능은 사용자 테스트 대기다. [SW-01~04](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SWAMP_DESIGN.md#제작-순서와-인수-조건) |
| 월드 재생성 | 저작 절차를 [지형·배치](../../Tools/RiverBasinWorld/SwampArt/place-swamp.cs.txt)와 [마감](../../Tools/RiverBasinWorld/SwampArt/finish-swamp.cs.txt)에 남겼다. 월드 재생성 이후의 복원 검증은 미수행이다. |

시안, Unity 캡처, Astra 제작 원본 및 메타 파일을 보존했다. 기존 미커밋 변경이 있던 씬과 카메라 규칙은 지형 사본과 함께 `output/RiverBasinSwamp/pre-placement/`에 보존했다.
