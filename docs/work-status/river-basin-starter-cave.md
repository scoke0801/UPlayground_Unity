# River Basin 시작의 마을 동굴 작업 상태

[설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_CAVE.md)

## 배치

- RiverBasin4km 씬의 루트에 `RiverBasinStarterCave` 프리팹 인스턴스가 있다. 편집 모드에서 직접 볼 수 있다. 피드백을 반영한 입구 좌표는 `(2144, 42.01992, 1133)`, Y 회전은 290도, 입구에서 구조실까지 직선 깊이는 53m다. [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [동굴 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterCave.prefab)
- 길가에 있던 릴리 구조 프리팹 한 건의 좌표만 구조실로 이동했다. 시작 의뢰의 길가 몬스터와 진행 조건은 기존 배치를 쓴다. 동굴 초입 몬스터 3마리와 샛길 미믹 1마리는 별도 배치다.
- 상자 개봉과 샛길 미믹 처치는 전역 플래그에 저장한다. 보상은 기존 회복 물약 3개다. 가방이 가득 차면 철창 조건을 먼저 기록하고 나중에 상자에서 다시 받을 수 있다. 철창의 차단 콜라이더와 NavMesh 장애물은 철창이 올라간 뒤 함께 해제한다. 실내 바닥의 NavMesh는 동굴 배치가 활성화될 때 준비한다.
- 실내는 기존 던전 바닥, 철창과 등불을 사용한다. 아래 재작업에서 외관과 열린 상자를 교체했다. [재작업 전 입구](evidence/river-basin-starter-cave/Approach.png) · [잠긴 철창](evidence/river-basin-starter-cave/Portcullis.png) · [열린 철창](evidence/river-basin-starter-cave/PortcullisOpen.png)

## 검증

- 경사로 보정 전 EditMode 검사 2개 통과. 작업 ID는 `dea5be28186045e6957de13a9e24aa1e`다. 최종 저장 파일의 Unity 내부 참조, 경사로와 바닥의 0.23m 겹침, 두 문양의 위치, 최신 월드의 배치 참조를 정적으로 검사했다. 최종 테스트 코드도 Unity C# 컴파일러로 컴파일했다. 격리 세션 종료 요청 후 Unity MCP 연결이 끊겨 최종 EditMode 재실행 결과는 확보하지 못했다.
- 격리된 라온 새 게임 `20261202_232154_650`에서 실제 RiverBasin4km 배치 로드를 확인했다. 상자 상호작용을 두 번 호출해 회복 물약이 3개만 들어오고 철창이 잠긴 상태를 확인했다. 샛길 미믹에 라온 공격으로 피해를 주입해 처치 플래그가 기록되는 것을 확인했다.
- 철창 닫힘 상태에서 충돌 레이가 막히고 구조실까지의 NavMesh가 부분 경로였다. 두 조건을 충족한 뒤 전체 경로가 열렸다. 샛길 미믹 처치만 기록된 상태 및 두 조건이 모두 기록된 상태를 메모리 저장으로 복원해 문양·충돌·장애물 상태를 확인했다.
- 경사로 끝의 틈을 고쳐 바닥 접합부 8곳의 지면 히트와 NavMesh 연결을 확인했다. 게임패드 보조 이동 `233038_237`에서 경사로부터 초입까지 12.7m 이동 후 접지했다. 양쪽 샛길의 NavMesh도 확인했다.
- 구조실에 접근한 뒤 포획 상호작용, 방출, 구조 미믹 생성, 강제 처치 후 회복을 확인했다. 가상 게임패드로 대화를 마친 뒤 라온·릴리 로스터와 합류 플래그를 확인했다.
- 실제 공격 입력으로 두 미믹을 쓰러뜨리는 과정, 디스크 저장 후 재접속, 플레이 시점의 미술과 카메라 품질은 사용자 테스트 대기다.

## 외관과 보물상자 재작업

- **외관 구현 반영.** Astra 아티스트가 환경 제작 스킬의 건물 지침으로 외벽 53구간과 지붕 16구간을 저작했다. Blender MCP에서 두 겹 아치, 비대칭 문루, 석판 박공지붕과 기단을 제작하고 ImageGen 석재 알베도를 연결했다. 최종 메시 17개, 191,688삼각형이며 전 메시 UV0, 비다양체 에지 0개, 면적 0인 면 0개를 확인했다. [Blender 원본](../../output/StarterDungeonFacade/StarterDungeonFacade.blend) · [제작 소스](../../output/StarterDungeonFacade/author.py) · [Unity 모델과 텍스처](../../Assets/08.Models/Environment/StarterDungeonFacade)
- 기존 프리팹의 GUID와 배치 각도를 유지했다. 외벽 충돌을 바깥쪽으로 0.6m 연장하고 입구 양옆과 외부 지붕의 충돌을 붙였다. 기존 벽의 실내 면, 바닥 경사와 안쪽 천장, 문턱·철창의 진행 연동은 유지했다. [프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterCave.prefab) · [카메라 가림 규칙](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)
- **보상 연출 구현 반영.** 기존 프로젝트의 열린 상자에서 금화와 바닥에 흩어진 조각을 제거했다. 같은 상자와 회복약 월드 모델을 바탕으로 천 받침과 경첩을 배치했다. 보상 지급에 성공하면 약병 세 개를 1.25초 동안 보여 준다. 가방이 가득 차면 약병이 남고 상호작용을 다시 시도할 수 있다. 재방문이나 불러오기 뒤의 전시는 현재 보상 수령 플래그를 읽는다. [상자 Blender 원본](../../output/StarterCaveChest/StarterCaveChest.blend) · [Unity 모델](../../Assets/08.Models/Environment/StarterCaveChest) · [상자 상태와 지급 코드](../../Assets/02.Scripts/Gameplay/Encounter/Recruitment/DungeonTreasureChest.cs)
- 새 환경 모델, 재질, 텍스처와 각 `.meta`는 프로젝트의 기존 Git 제외 규칙에 따라 로컬에 보존했다. Blender 원본 두 개는 각각 약 7.6MB와 25MB다.
- **EditMode 12건 통과.** 시작 동굴 4건과 카메라 가림 규칙 8건을 확인했다. 기존 프리팹 로컬 ID와 보상 값 유지도 파일 단위로 확인했다. [Test Runner 결과](evidence/river-basin-starter-cave-art/editmode.json)
- **Unity 저장본 화면 확인.** 격리된 Editor 프리뷰에 월드 배치 좌표와 RiverBasin4km 지형 타일을 사용했다. 아치 방향, 지붕 충돌 메시 연결, 경사로와 바닥의 0.234m 겹침, 재질 누락 0건, 스크립트 누락 0건을 확인했다. 보상 화면은 저장본에서 표시 상태를 바꿔 촬영했다. [입구](evidence/river-basin-starter-cave-art/Unity-approach.png) · [전경](evidence/river-basin-starter-cave-art/Unity-exterior.png) · [물약이 보이는 상자](evidence/river-basin-starter-cave-art/Unity-chest-reveal.png) · [빈 상자](evidence/river-basin-starter-cave-art/Unity-chest-empty.png) · [검사 원본](evidence/river-basin-starter-cave-art/unity-checks.json)
- **사용자 테스트 대기.** 시작의 마을 북서쪽 큰길을 따라 접근해 바깥에서 입구를 찾고 경사로를 오간다. 문루 가까이에서 카메라 가림과 접지를 본다. 샛길 상자를 열어 약병을 확인하고, 가득 찬 가방으로 열었다면 한 칸을 비운 뒤 다시 받는다. 지급 전후 저장과 불러오기에서 상자 내용물과 철창 진행을 확인한다.

## 입구 경사로 접지 보정

- 이전 경사로는 두께 0.4m의 판으로 놓여 측면에서 지면과의 빈 공간이 드러났다. 시작 동굴의 기단 재질과 기존 Unity 큐브를 재사용해 판 아래에 석조 기단을 만들고, 경사판 아래로 2cm 겹치게 연결했다. 기단 양옆은 경사판보다 각각 5cm 안쪽이다. 던전 배치 좌표와 경사판, 보행용 충돌체, NavMesh 바닥 17개의 참조를 유지했다.
- 저장 프리팹과 실제 지형 타일을 격리 Editor에서 확인했다. 경사로 폭에 걸쳐 153곳을 검사했고, 지형 위에 드러나는 아래쪽 표본 126곳에서 공극 0건, 보행면 돌출 0건을 확인했다. [보정 전](evidence/river-basin-starter-cave-art/Ramp-side-before.png) · [보정 후](evidence/river-basin-starter-cave-art/Ramp-side-after.png) · [반대편](evidence/river-basin-starter-cave-art/Ramp-opposite-after.png) · [검사 원본](evidence/river-basin-starter-cave-art/ramp-checks.json)
- **사용자 테스트 대기.** 경사로를 오르내리면서 양옆에서 지면 접합과 카메라 움직임을 확인한다.
- 시작 동굴과 카메라 가림의 EditMode 검사를 다시 실행해 12건 모두 통과했다. [Test Runner 결과](evidence/river-basin-starter-cave-art/ramp-editmode.json)

## 씬 직접 배치

- `Opening Road Encounter`에서 동굴 생성 레코드 한 건을 씬 인스턴스로 옮겼다. 기존 배치 GUID와 씬 엔티티 GUID를 인스턴스에 이어 붙였고, 남은 레코드의 근접 스폰 구역 인덱스를 다시 맞췄다. 미믹·릴리 구조·초입 몬스터에는 기존 배치 데이터를 사용한다. [배치 데이터](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset)
- 씬 배치 1건, 좌표와 식별자, 중복 생성 방지와 근접 스폰 인덱스, 상자와 철창, 기존 경사로를 포함한 EditMode 검사 5건을 통과했다. [Test Runner 결과](evidence/river-basin-starter-cave-art/scene-placement-editmode.json)
- **사용자 테스트 대기.** RiverBasin4km를 플레이해 입구에서 상자를 열고 미믹을 처치한 다음 철창과 릴리 구조 진행을 확인한다.

## 시작 땅굴과 북동쪽 석조 미궁

- 기존 동굴은 사용자 이미지에서 표시한 숲 가장자리의 남동측에 옮겼다. 지형 표본을 바탕으로 Astra 아티스트와 언덕 외피와 암반 입구를 다시 만들었다. 기존 Forest 바닥 알베도를 월드 좌표로 붙이고, 실제 씬에서 밝은 황색을 낮춰 인접 풀밭과 맞췄다. 기존 석판 대신 입구에 완만한 흙길과 지형에 묻히는 양쪽 흙 어깨를 연결했다. [Blender 원본](../../output/StarterCaveBurialR2/StarterCaveBurialR2.blend) · [적용 모델과 재질](../../Assets/08.Models/Environment/StarterCaveBurialR2)
- 초입 몬스터 세 마리, 샛길 미믹과 릴리 구조 지점은 동굴과 같은 오프셋으로 옮겼다. 동굴과 조우의 기존 식별자 및 진행 플래그를 보존했다. [조우 배치](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset)
- 언덕 아래에 깔려 동굴 안쪽으로 잎이 드러나던 기존 수목 10그루는 식별자와 평면 위치를 유지하고 뿌리 높이를 새 사면에 맞췄다. [새 위치의 입구](evidence/river-basin-starter-cave-expansion/Burial-Approach.png) · [측면](evidence/river-basin-starter-cave-expansion/Burial-Side.png)
- 평평한 내부는 Astra와 Blender MCP에서 석회암 벽과 높낮이가 있는 천장, 잔자갈 흙바닥으로 다시 저작했다. 암반 천장에 충돌 메시 4개를 연결하고 기존 보행 바닥과 벽의 충돌은 유지했다. 등잔 11개는 새 암반 표면으로 옮겼다. Blender에서 초입 눈높이 통로 폭 3.57m와 보물 샛길 폭 4.18m를 확인했다. [Blender 원본](../../output/StarterCaveInteriorR2/StarterCaveInteriorR2.blend) · [Unity 내부](evidence/river-basin-starter-cave-expansion/Interior-After.png) · [상자 구역](evidence/river-basin-starter-cave-expansion/Interior-Treasure.png) · [Blender 검사](evidence/river-basin-starter-cave-expansion/blender-interior-checks.json)
- 새 미궁은 `(2350, 39.15, 1145)`에 씬 인스턴스로 배치했다. 기존 동굴의 석조 문루를 사용하고 5m 격자 45칸을 49개의 회랑으로 이었다. 동서 회랑은 중앙 제단으로 합류하고, 안쪽 우회로는 공통 보물실에 연결된다. 상자 개봉과 수령 플래그는 시작 동굴과 독립적이다. [미궁 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStoneMaze.prefab) · [미궁 외관](evidence/river-basin-starter-cave-expansion/Maze-Exterior.png) · [보물실](evidence/river-basin-starter-cave-expansion/Maze-Treasury.png)
- **저장본 검증.** 땅굴 입구 123곳과 미궁 통행선 552곳에 캡슐을 대어 막힘이 없는 것을 확인했다. 미궁 통행선 바닥 누락은 0건이다. EditMode 14건을 통과했다. 깊은 벽 홈은 시각 표현이며 벽 충돌은 기존 보행 경계를 따른다. [Unity 지형·충돌 검사](evidence/river-basin-starter-cave-expansion/geometry-checks.json) · [Test Runner 결과](evidence/river-basin-starter-cave-expansion/editmode-final.json)
- **사용자 테스트 대기.** 옮긴 입구에서 경사로를 양방향으로 통과한다. 동굴 조우와 철창, 릴리 구조를 확인한다. 미궁에서는 서로 다른 회랑으로 보물실에 도달한 뒤 상자를 열고 시작 동굴 상자와 별도로 저장되는지 확인한다.

## 입구와 실내 양쪽 벽 재작업

- Astra와 입구 라이닝과 실내 벽 네 구역을 만들었다. 반복된 가로 돌출을 불규칙한 절리, 비스듬한 표면과 깊이가 다른 홈으로 바꾸고 철창 양쪽의 암반 윤곽을 다르게 잡았다. ImageGen으로 만든 절리 석회암 알베도를 벽에 연결했고 입구 천장 부분에는 승인된 기존 재질을 사용했다. 등잔 11개의 접점을 새 벽에 맞췄다. [Blender 원본](../../output/StarterCaveWallsR3/StarterCaveWallsR3.blend) · [Unity FBX·재질·텍스처](../../Assets/08.Models/Environment/StarterCaveWallsR3)
- 입구 라이닝 끝에는 실내 벽과 겹치는 구간을 뒀다. Blender의 벽 접합 52곳에서 틈 0m, 입구 양옆 2,700개 레이에서 벽 통과 0건을 확인했다. 벽 최대 돌출은 기존 충돌면 기준 4.6cm이며, 깊은 암반 홈은 시각 표현이다. [Blender 검사](evidence/river-basin-starter-cave-walls/blender-checks.json)
- 저장 씬을 별도 Editor 프리뷰에서 다시 열어 새 벽 5개와 기존 천장·바닥 각 4개의 표시를 확인했다. 충돌체 103개, 입구와 철창·상자 좌표의 변경은 없었고 입구 이동 표본 123곳에서 막힘이 없었다. [입구 전](evidence/river-basin-starter-cave-walls/Entrance-Before.png) · [입구 후](evidence/river-basin-starter-cave-walls/Entrance-After.png) · [큰 방 전](evidence/river-basin-starter-cave-walls/Chamber-Before.png) · [큰 방 후](evidence/river-basin-starter-cave-walls/Chamber-After.png) · [Unity 검사](evidence/river-basin-starter-cave-walls/unity-checks.json)
- **사용자 테스트 대기.** 입구 양쪽 벽을 가까이 보며 들어가고, 큰 방에서 철창과 곁길을 오가며 실제 TPS 시점의 실루엣과 벽 가까이의 움직임을 확인한다.
- 상자·철창 EditMode 검사 재실행은 Unity MCP 호출 시간 초과로 결과를 확인하지 못했다.
