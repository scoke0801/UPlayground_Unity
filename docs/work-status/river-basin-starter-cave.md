# River Basin 시작의 마을 동굴 작업 상태

[설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_CAVE.md)

## 현재 상태

### 석조 미궁 · 네 수호문

#### 석조 미궁 벽등

- 서문 경비대 보급함 양옆의 청록색 벽등을 포함해 회랑 30개와 외곽 홀 32개를 교체했다. 유리를 좁히고 어두운 금속 살과 깃발의 마름모 문양을 넣었다. 받침 위치와 퍼즐이 공유하는 발광 재질은 유지했다.
- [제작 스크립트](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/vaults.py)에서 [깃발과 장식](../../Assets/WorldBuilder/SealHallsArt/SealVaultBannerDecor.fbx) 및 [회랑](../../Assets/WorldBuilder/SealHallsArt/SealVaultPassages.fbx)을 다시 내보냈다. Blender 5.2.2 배경 실행으로 비교한 43개 메시의 이름·변환·재질 슬롯 순서가 같고 등 높이의 철물·금장·유리를 제외한 면의 정점 위치가 일치했다. 두 FBX의 meta 해시를 유지했다. [Blender 기존](evidence/river-basin-seal-halls/WallLamp-original.png) · [교체](evidence/river-basin-seal-halls/WallLamp-compact.png)
- Unity에서 프리팹의 메시와 재질을 별도 프리뷰 씬에 옮겨 같은 카메라와 시험용 점광으로 촬영했다. [서문 기존](evidence/river-basin-seal-halls/WallLamp-pvBefore0.jpg) · [서문 교체](evidence/river-basin-seal-halls/WallLamp-pvAfter0.jpg) · [근접](evidence/river-basin-seal-halls/WallLamp-pvAfter4.jpg) · [동쪽 회랑](evidence/river-basin-seal-halls/WallLamp-pvAfter3.jpg)
- **사용자 테스트 대기.** 실제 플레이에서 보급함으로 접근하며 청록빛의 밝기와 가는 살의 깜빡임을 확인한다. 등 하나당 944삼각형이 늘었고 프레임 비용은 측정하지 않았다.

#### 바닥 석재 상감

- FEEL-SEAL-FLOOR-01 · “River Basin 4KM 맵, 미궁 던전 속 바닥 면 장식물 어색한 문제 개선 요청”. 열린 RiverBasin4km의 북동쪽 석조 미궁으로 해석했다. 북·서 회랑과 대홀의 눈높이 화면에서 바닥의 금속 반사와 발광 중심이 두드러졌고, 서쪽은 가로선이 두 문양 사이를 가로질렀다.
- 회랑 네 곳과 홀 다섯 곳의 장식을 기존 짙은 석판과 밝은 석재의 상감으로 정리했다. 북·동 회랑은 문양 하나, 서쪽은 팔각 문양 두 개, 남쪽은 가장자리 띠만 두었다. 대홀은 외곽 띠와 중앙 나침반 사이를 비웠고, 석관실의 장식 띠는 물길 가장자리에서 40cm 물렸다.
- [제작 스크립트](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/vaults.py)에서 `UPLAY_SEAL_VAULT_EXPORT`로 본체 두 파일, `UPLAY_SEAL_BANNER_EXPORT`로 직조 깃발을 포함한 장식 파일을 별도 폴더에 내보낸 뒤 Unity의 기존 [홀](../../Assets/WorldBuilder/SealHallsArt/SealVaultHalls.fbx)·[회랑](../../Assets/WorldBuilder/SealHallsArt/SealVaultPassages.fbx)·[깃발 포함 장식](../../Assets/WorldBuilder/SealHallsArt/SealVaultBannerDecor.fbx) FBX에 반영했다. 세 FBX의 기존 meta 해시가 일치한다.
- Blender 5.2에서 FBX 세 개의 메시 43개를 다시 읽어 기존 오브젝트 이름, 재질 슬롯, 장식 외 형상과 UV를 대조했다. 9개 구역의 상감 삼각형 1,036개는 위를 향하며 정점과 중심 4,144개 표본 아래에서 판석 보행면을 확인했다. 바닥 메시와 충돌에 쓰는 형상을 유지했다.
- [Unity 수정 전 북쪽 회랑](evidence/river-basin-seal-halls/FloorNorthBefore.jpg) · [서쪽 회랑](evidence/river-basin-seal-halls/FloorWestBefore.jpg). 동일 시점 [Blender 수정 전](evidence/river-basin-seal-halls/FloorBlenderNorthBefore.jpg) · [수정 후](evidence/river-basin-seal-halls/FloorBlenderNorthAfter.jpg)에서 문양 형태와 면 방향을 확인했다.
- 연결 복구 후 Unity에서 저장 프리팹을 읽어 장식 렌더러 9개 모두 메시와 재질 슬롯 수가 일치하고 재질 누락과 장식 콜라이더가 없음을 확인했다. 이미 진행 중인 플레이 세션을 보존해 수정 후 Unity 캡처와 `SealHallTests` 재실행은 미수행이다. 하네스 자체 검사 44개는 통과했다.
- 미추적 FBX의 작업 전 백업 3개와 meta(약 31MiB)를 임시 작업 폴더의 `before` 하위에 보존했다. Blender 원본 파일은 기존 작업본을 보존하고 위 제작 스크립트와 FBX에 변경을 반영했다.
- **사용자 테스트 대기.** RiverBasin4km의 북동쪽 석조 미궁에서 사용하던 입력 장치로 북·서 회랑의 문양을 가로질러 이동하며 카메라를 낮추고 돌려 본다(`FLOOR-01`). 가장자리가 뜨거나 떨리지 않고 등잔과 철창이 쉽게 읽혀야 한다. 대홀에 들어가 중앙 문양 위로 이동하고 교차 공격 예고가 바닥 장식과 구별되는지 확인한다(`FLOOR-02`). 결과는 항목 ID, 통과·실패·미수행, 실제 증상 순서로 기록한다. 실패 시 회랑 방향, 시점과 스크린샷을 함께 남긴다.

[퍼즐 안내 HTML](../stone-maze-puzzles.html)에서 세 시험의 단서·조작·성공 조건, 두 빛의 전달과 대홀 보상을 확인할 수 있다. 문서에서 주문·방패·고리 조작을 연습할 수 있다.

#### 벽걸이 깃발 천 재질

- RiverBasin4km의 회랑과 외곽 홀에 달린 깃발 44장에 무광 남색 직조, 세로 주름과 접은 가장자리를 적용했다. 금색·청록색 마름모를 알베도에 자수로 표현했다. 등잔과 채광창에는 기존 발광 재질을 쓴다. 깃발 주름은 메시 형상으로 고정되어 있다.
- [Blender 제작 스크립트](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/vaults.py)와 [직조·자수 텍스처 제작](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/banner_texture.py). `UPLAY_SEAL_BANNER_EXPORT`에 내보낼 폴더를 지정해 장식 메시를 별도로 발행했다. [FBX](../../Assets/WorldBuilder/SealHallsArt/SealVaultBannerDecor.fbx) · [FBX meta](../../Assets/WorldBuilder/SealHallsArt/SealVaultBannerDecor.fbx.meta) · [재질](../../Assets/WorldBuilder/SealHallsArt/SH_BannerCloth.mat) · [재질 meta](../../Assets/WorldBuilder/SealHallsArt/SH_BannerCloth.mat.meta) · [직조 텍스처](../../Assets/WorldBuilder/SealHallsArt/SH_BannerCloth_Color.png) · [텍스처 meta](../../Assets/WorldBuilder/SealHallsArt/SH_BannerCloth_Color.png.meta).
- 열린 RiverBasin4km의 장식 렌더러 7개에서 재질 슬롯, UV, 노멀과 탄젠트를 확인했다. 재조립 미리보기에서 회랑 천장 양면 816점 확인, 기존 `SealHallTests` EditMode 13건 통과(실패·건너뜀 0건). Unity 비교 화면 [수정 전](evidence/river-basin-seal-halls/BannerClothBefore.jpg) · [수정 후](evidence/river-basin-seal-halls/BannerClothAfter.jpg). 실제 TPS 카메라로 이동하며 천의 질감과 문양 가독성을 보는 사용자 테스트는 대기 중이다.

#### 서·북 회랑 채광창 정렬

- BUG-SEAL-ROOF-01 · S4 · “천장 삐뚤뺴뚤 한거 고쳐줘.” RiverBasin4km 조감에서 서쪽 채광창 띠가 지그재그로 꺾였고, 북쪽 회랑에서도 같은 원인을 재현했다. 회귀 시점은 미확인이다.
- 채광창과 창살, 중앙 장식을 출입구 중심축에 맞췄다. 채광창 폭은 일정하게 유지하고 외곽 처마는 기존 벽에 맞춰 연결했다. [Blender 원본](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/SealVaults.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/vaults.py) · [Unity FBX](../../Assets/WorldBuilder/SealHallsArt/SealVaultPassages.fbx) · [meta](../../Assets/WorldBuilder/SealHallsArt/SealVaultPassages.fbx.meta)
- FBX를 다시 읽어 서·북 지붕만 바뀌었으며 정점·삼각형 수와 재질 슬롯은 동일함을 확인했다. Blender에서 두 회랑 바닥 위 25,778점을 양방향으로 검사해 천장 누락과 방향 오류가 없었다. Unity에서 두 지붕의 재질과 콜라이더 메시 연결 및 중앙점의 상하 충돌을 확인했다.
- Unity 동일 시점 비교 · 서쪽 [수정 전](evidence/river-basin-seal-halls/SkylightWestBefore.jpg) / [수정 후](evidence/river-basin-seal-halls/SkylightWestAfter.jpg) · 북쪽 [수정 전](evidence/river-basin-seal-halls/SkylightNorthBefore.jpg) / [수정 후](evidence/river-basin-seal-halls/SkylightNorthAfter.jpg). 실제 플레이에서의 실내 시야는 사용자 테스트 대기.

[세 수호자의 빛](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_CAVE.md#세-수호자의-빛)의 공간과 진행을 [본편 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStoneMaze.prefab)에 반영했다. 중심은 RiverBasin4km 월드 좌표 (2716, 57.70, 1532)다. 서문·기록실·석관실·활의 회랑에서 필드와 직접 왕복한다. 중앙 홀에 이르는 철창 네 개는 세 시험을 마치면 함께 열린다. 실내 전이 5쌍 중 3쌍은 양방향이고 2쌍은 기믹의 빛을 전달하는 단방향이다.

- [Blender 원본](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/SealVaults.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/vaults.py) · [조감](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/Aerial.png) · [검사](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/Audit.json) · [메시 통계](../../Tools/RiverBasinWorld/SealHallsArt/Vaults/Meshes.json). Astra가 Blender MCP로 네 회랑의 곡면 천장과 창살, 외곽 홀의 원형 보강벽과 둥근 모서리, 중앙 돔을 제작했다. 지붕과 벽체를 함께 검사한 140,303점 중 상부가 열린 곳은 없었다. 이 중 41,455점이 네 회랑이다. 대홀 지붕 바깥 547점은 문 위 인방이 막는다. 통행 광선 60개와 바닥 이음 80점도 통과했다.
- [본체](../../Assets/WorldBuilder/SealHallsArt/SealVaultHalls.fbx) 20메시 300,676삼각형, [회랑](../../Assets/WorldBuilder/SealHallsArt/SealVaultPassages.fbx) 16메시 83,840삼각형이다. 기존 [ImageGen 석재](../../Tools/RiverBasinWorld/SealHallsArt/Export/Ashlar_Color.png)와 노멀·높이·가림 맵을 유지하고 [채광창](../../Assets/WorldBuilder/SealHallsArt/SH_Skylight.mat)의 발광을 등불과 분리했다. [Unity 적용](../../Assets/02.Scripts/Editor/SealHallVaults.cs)에서 Ground 레이어에 안팎 양면을 갖춘 지붕 메시 충돌을 연결했다. 카메라는 기존 StoneMazeRoof_ 지붕 판정을 쓴다. 북·서 회랑 전장 위쪽 경계를 바닥에서 5.5m로 낮춰 옥상 착지 시 전투가 시작되지 않게 했다. 기존 159,600삼각형보다 무거워진 모델이며 거리별 상세도와 실제 프레임 비용은 미검증이다.
- Unity에서 건물과 회랑 메시 36개, 지붕 9개, 조명 4개를 확인했다. 메시·재질·노멀·탄젠트·첫 UV·콜라이더 연결 오류 0건이다. 프리팹 저장 전후 파괴물 24개의 인스턴스와 식별자가 전부 일치했다. 적 ID와 전투·보상 플래그 60개가 동일하다.
- 플레이 모드에서 네 회랑과 다섯 건물의 바닥을 0.4m 간격으로 검사했다. 높은 벽체가 있는 곳을 제외한 48,324점에서 상하 양방향으로 천장을 검출했다. 회랑당 7개 도착점을 향해 높이 42m에서 플레이어 크기(반경 0.35m, 높이 1.52m)의 캡슐을 투사했다. 하강각 15~85도는 5도 간격으로 방위각 36개씩, 수직은 한 번씩 검사해 총 15,148건 모두 바닥에 닿기 전에 차단됨을 확인했다. 실제 활공 조작과 구분한다.
- 서쪽 40m, 북쪽 36m, 동쪽 32m, 남쪽 28m 회랑에 나무통 12개, 항아리 12개, 보급함 4개를 뒀다. [설정](../../Assets/10.Datas/Environment/SealHalls.asset)에서 북·서 안뜰에 경비를 둘씩 배정했다. [진행과 저장](../../Assets/02.Scripts/Gameplay/World/SealHallTrial.cs)에서 해당 마당 처치만 그곳 보급함 조건으로 쓴다. 방 세 곳의 기존 전투 9명, [대홀 교차 공격](../../Assets/02.Scripts/Gameplay/World/SealHallCrossing.cs), 보스와 두 상자의 저장 키는 유지한다.
- 같은 카메라로 찍은 Unity 편집 화면. [조감 수정 전](evidence/river-basin-seal-halls/VaultOldHero.jpg) · [수정 후](evidence/river-basin-seal-halls/VaultNewHero.jpg) · [서문 전](evidence/river-basin-seal-halls/VaultOldWest.jpg) · [서문 후](evidence/river-basin-seal-halls/VaultNewWest.jpg) · [북쪽 회랑 전](evidence/river-basin-seal-halls/VaultOldNorth.jpg) · [북쪽 회랑 후](evidence/river-basin-seal-halls/VaultNewNorth.jpg).
- [탑뷰](evidence/river-basin-seal-halls/VaultNewTop.jpg) · [서쪽 경비대](evidence/river-basin-seal-halls/VaultNewArches.jpg) · [남쪽 연결부](evidence/river-basin-seal-halls/VaultNewSouth.jpg) · [동쪽 보급함](evidence/river-basin-seal-halls/VaultNewSupply.jpg). [지붕 추가 전 실내 단면](evidence/river-basin-seal-halls/PassageCutaway.jpg)은 바닥과 전이문 위치 참고용이다.
- [지형 이전](evidence/river-basin-seal-halls/PassageBefore.jpg) · [지형 보정 후](evidence/river-basin-seal-halls/PassageValley.jpg). 지붕을 추가하기 전 옛 미궁 283칸과 새 건물·진입로 주변의 본편 MarkedFields 지형 4장을 한 격자에서 보정했다. 수정 범위의 타일 경계 높이 차는 0m였다. 나무 10그루를 외곽으로 옮기고 10그루의 높이를 맞췄다. 프랍 24개 모두 고유 ID를 확인했다.
- 편집 모드에서 반경 0.37m 캡슐을 각 방향 중앙과 좌우 1.25m에 투사했다. 잠금 12열은 철창만 검출하고 개방 12열은 통과했다. 네 방향 1m 간격의 바닥 414곳에서 누락이나 단차 오류가 없었다. 이 검사에서 미궁의 메시 렌더러 423개를 확인했고 메시·재질·스크립트 누락은 0건이었다.
- [Unity EditMode 검사](../../Assets/Tests/EditMode/Content/SealHallTests.cs) 13건 통과, 실패·건너뜀 0건. 회랑 중앙과 양단의 양면 충돌, 지붕과 전투 감지 범위 분리, 전이문 연결과 상자별 저장 키, 부분 처치와 시험·구 보상 복원을 확인했다. 실제 조작으로 활공·파괴·보상·세 시험·보스전을 연속 공략하거나 디스크 저장 파일을 다시 불러오는 검사는 수행하지 않았다.

#### 사용자 테스트 대기

기존 저장을 덮어쓰지 않는 빈 슬롯과 키보드 또는 패드로 RiverBasin4km에서 확인한다. 문제가 있으면 번호, 처음 진입한 문, 남은 문양, 입력 장치와 화면을 기록한다.

1. 서쪽 (2628, 1532), 북쪽 (2716, 1616), 남쪽 (2716, 1456), 동쪽 (2796, 1532) 외문을 경사로로 지나며 문턱과 카메라 간섭을 확인한다. 세 시험 전에는 안뜰까지 들어가되 대홀 철창에서 막혀야 한다.
   - 활공으로 네 채광창 중앙과 처마·건물 접합부에 접근한다. 실내로 통과하거나 북·서 지붕에서 실내 전투가 시작되면 실패다. 외문으로 들어가 시점을 회전하며 천장 가림, 바닥 문양과 상자의 가독성도 확인한다.
   - 네 회랑의 나무통과 항아리를 부수고 동·남 보급함을 연다. 북·서 안뜰에서 한 명만 쓰러뜨리고 저장한 뒤 남은 한 명을 처치한다. 해당 안뜰 보급함만 열려야 한다. 수령 후 재진입 시 중복 지급이 없는지 확인한다.
2. 북쪽부터 또는 남쪽부터 두 시험을 진행한다. 주문 오답과 방패 재설정을 시험하고, 한 빛만 전달한 뒤 저장과 불러오기를 거친다. 앞서 완료한 시험과 전투가 돌아오면 실패다.
3. 동문으로 먼저 들어가도 궁수 시험을 건너뛸 수 없어야 한다. 양쪽 술사를 처치하고 정예를 쓰러뜨린 뒤 고리 둘을 맞춘다. 네 철창 모두 사라져야 한다.
4. 각 입구에서 대홀에 접근한다. 보스전 이탈과 재도전, 교차점 회피와 반격, 처치 후 중앙 상자 한 개를 확인한다. 가방이 가득 찬 상태에서 연 뒤 나중에 수령하고 다시 불러와 중복 지급이 없는지 확인한다.

### 개편 전 석상과 봉헌 기록

[초기 기호도](evidence/river-basin-starter-cave-expansion/Maze-Portal-TopView.png) · [배치도](evidence/river-basin-starter-cave-expansion/Maze-Portal-map.png) · [분위기 4컷](evidence/river-basin-starter-cave-expansion/Maze-Portal-shots.png)은 ImageGen 구상이다. 아래의 긴 회랑과 봉헌대 세 곳은 이전 구조다.

- 전투실과 보물실의 궁수 두 기에 목과 쇄골을 연결한 깃, 가슴띠를 고정하는 허리 버클, 세 겹 갑주와 금동 장식 장화를 적용했다. 앞쪽 허벅지가 갑주를 뚫던 부분을 넓혔다. Unity에서 두 모델의 삼각형 수와 재질 4종, 접지와 충돌을 확인했다. 후면에서 망토에 가린 다리는 Blender에서도 별도로 확인했다.
- Unity 동일 시점 비교 — 전신 전 / 후 · 목깃 전 / 후 · 허리와 골반 전 / 후 · 정강이 전 / 후 · 측면 전 / 후

### 이전 상체 조형과 봉헌 진행

- 마법사의 지팡이 쪽 엄지와 네 손가락의 방향을 바로잡고, 소매 끝에서 손등까지 팔의 곡선이 이어지도록 손목과 팔꿈치를 조정했다. 정면 [수정 전](evidence/river-basin-starter-cave-expansion/WristFront-Before.jpg) · [수정 후](evidence/river-basin-starter-cave-expansion/WristFront-After.jpg) / 측면 [수정 전](evidence/river-basin-starter-cave-expansion/WristSide-Before.jpg) · [수정 후](evidence/river-basin-starter-cave-expansion/WristSide-After.jpg)
- 궁수의 목덜미와 양팔을 다시 조각하고, 어깨와 손목에 금동 테두리를 둘렀다. 몸에서 떨어졌던 가로 장식을 걷어내고 몸통 표면을 따라 어깨부터 허리까지 가슴띠를 연결했다. 정면 [수정 전](evidence/river-basin-starter-cave-expansion/ArcherFront-Before.jpg) · [수정 후](evidence/river-basin-starter-cave-expansion/ArcherFront-After.jpg) / 사선 [수정 전](evidence/river-basin-starter-cave-expansion/ArcherSide-Before.jpg) · [수정 후](evidence/river-basin-starter-cave-expansion/ArcherSide-After.jpg)
- Unity 편집 모드에서 이전 조형의 [얼굴과 손가락](evidence/river-basin-starter-cave-expansion/Order-Details.jpg), [옆얼굴과 반대쪽 손](evidence/river-basin-starter-cave-expansion/Order-Profiles.jpg)과 수정 후 [전투실 전경](evidence/river-basin-starter-cave-expansion/Order-Revised-Hall.jpg), [보물실 전경](evidence/river-basin-starter-cave-expansion/Order-Revised-Treasury.jpg)을 확인했다. 석상 5기의 바닥 높이 차는 모두 0m이며 재질 누락은 없었다. 기사와 궁수의 렌더러 경계 상자에는 봉헌대가 걸리지만 실제 석상 충돌체와 겹치지 않는다. TPS 시점에서의 표정과 손동작은 사용자 테스트 대기.
- 수호상 전투실의 기사·마법사·궁수와 봉헌 보물실의 기사·궁수는 세 모델을 공유한다. 프로젝트 보유 ElfSelena의 얼굴·안구·손 메시를 바탕으로 투구와 후드 아래에 눈썹, 눈꺼풀, 홍채의 홈을 새겼다. 턱과 광대, 콧대와 시선 방향을 인물마다 다르게 조각했다. 손은 책을 받치는 자세와 손잡이를 감싸는 자세에 맞춰 마디마다 굽혔다. 배치와 봉헌 상호작용은 유지했다.
- [서쪽 입구](evidence/river-basin-starter-cave-expansion/Vow-Entry.jpg)에 화로 기둥과 진입 안내를 배치하고 [세 봉헌대](evidence/river-basin-starter-cave-expansion/Vow-Hall.jpg)를 추가했다. 동쪽 보물실 벽을 열고 철문과 언덕으로 이어지는 문턱을 설치했다. 문 중심은 서쪽 (2616, 53.15, 1493), 동쪽 (3116, 98, 1537)이다. [닫힌 동문](evidence/river-basin-starter-cave-expansion/Vow-Closed.jpg) · [열린 동문](evidence/river-basin-starter-cave-expansion/Vow-Open.jpg)
- [봉헌대 상호작용](../../Assets/02.Scripts/Gameplay/World/DungeonSealInteractable.cs)과 [동문·보상 복원](../../Assets/02.Scripts/Gameplay/World/DungeonSealGate.cs)을 연결했다. 편집 모드에서 저장한 프리팹에 별도 플래그 서비스를 연결하고 세 봉헌의 모든 조합 8건, 기존 상자 개봉 저장, 초기화까지 10건의 복원을 확인했다. 동문과 상자, 각 봉헌대 표시가 예상과 일치했다. 문 개폐 캡처는 편집 모드에서 표시 상태를 바꿔 촬영했다. 최종 프리팹 내부 참조 누락 0건.
- 서쪽 경사로를 문턱 높이에 맞췄다. 양쪽 통로의 중앙과 좌우 1m에서 25cm 간격으로 검사한 총 390개 표본에서 지면을 확인했다. 반경 0.36m 캡슐을 막는 충돌체는 동문 철문뿐이었다. 최종 캡처의 봉헌대 점등과 문 개방은 프리뷰에서 표시 상태를 바꿔 확인했다.
- 사용자 테스트 대기. 서쪽 진입 안내를 본 뒤 봉헌대 한 곳을 밝히고 저장·불러오기한다. 나머지 두 곳을 임의 순서로 밝힌 뒤 보물상자 수령과 동문 왕복을 확인한다.

## 세 석상과 경사 회랑

- [이전 수호상 전투실](evidence/river-basin-starter-cave-expansion/Order-Hall.jpg)에 기사·마법사·궁수를 왼쪽부터 놓았다. 중앙 마법사는 벽 쪽으로 1.35m 물리고 반사광 위치와 세기를 조정했다. [봉헌 보물실](evidence/river-basin-starter-cave-expansion/Order-Treasury.jpg) 양쪽에는 기사와 궁수를 배치했다. 봉헌대 설치 전 편집 모드에서 5기 모두 바닥과의 높이 차 0m, 다른 충돌체와 경계 중첩 0건, 석상 앞 20m 동선과 중앙 26×18m 방해물 0건을 확인했다.
- Astra가 Blender MCP로 조각 3종을 제작했다. 기사는 31,602, 마법사는 39,592, 궁수는 55,196삼각형이다. 석회암·금동·녹청·발광 장식의 재질 연결을 확인했다. FBX와 메타 파일은 저장소 제외 규칙에 따라 로컬 `Assets/08.Models/Environment/PilgrimVaultHQ/Order/`에 보존했다. [제작 원본](../../Tools/RiverBasinWorld/PilgrimVaultHQ/Order/order_statues.py) · [재임포트 검사](../../Tools/RiverBasinWorld/PilgrimVaultHQ/Order/fbx-checks.json)
- 경사 회랑 끝에서 벽이 기울어지며 생긴 틈을 보정했다. 네 경사에 맞춘 양방향 벽 메시를 근거리·원거리용으로 만들고 양 끝을 수직으로 정렬했다. 볼트·박공·덧지붕의 끝도 연장했다. 경사 벽 114곳의 양 끝 충돌 레이 19,152건에서 누락 0건을 확인했다. [같은 접합부 수정 전](evidence/river-basin-starter-cave-expansion/Vault-Seam-Before.jpg) · [수정 후](evidence/river-basin-starter-cave-expansion/Vault-Seam-After.jpg)
- 사용자 테스트 대기. 실제 TPS로 세 조각의 실루엣과 경사 접합부를 확인한다. 프레임 시간은 미측정이다.

## 이전 천구 수호상과 실내 조명

- 수호상실과 봉헌 보물실의 조각 4개를 두건·망토·금동 테두리와 청록 천구를 갖춘 석상으로 교체했다. 기단과 몸통 충돌을 분리했다. Astra가 Blender에서 만든 원본은 27,548삼각형이며 석회암·금동·음각·천구 네 재질을 쓴다. [제작 스크립트](../../Tools/RiverBasinWorld/PilgrimVaultHQ/Guardian/guardian.py) · [검사](../../Tools/RiverBasinWorld/PilgrimVaultHQ/Guardian/fbx-checks.json) · [쌍수호상](evidence/river-basin-starter-cave-expansion/Guardian-Pair.jpg) · [근접](evidence/river-basin-starter-cave-expansion/Guardian-Detail.jpg)
- 미궁 광원을 85개에서 146개로 조정했다. 아치 아래와 방 가장자리의 보조광, 천구와 얼굴을 위한 광원은 그림자를 끈다. 283칸의 바닥 4,528개 지점에서 광원 거리·범위·입사각으로 추정한 상대 밝기가 0.05 미만인 표본은 755개에서 0개로 줄었다. 가림과 렌더러별 광원 제한은 추정에 포함하지 않았다. 저장 씬에서 [석관실](evidence/river-basin-starter-cave-expansion/Guardian-Crossing.jpg) · [회랑](evidence/river-basin-starter-cave-expansion/Guardian-Passage.jpg) · [보물실](evidence/river-basin-starter-cave-expansion/Guardian-Treasury.jpg)을 촬영했다. 실제 TPS 이동 중 밝기와 프레임 시간은 사용자 테스트 대기다.

- 강 건너 석조 미궁의 직선 회랑을 폭 8m로 다시 배치했다. 벽 충돌체 사이 최소 실측 폭은 7.265m다. 기록실 48×40m, 석관실 56×48m, 수호상실과 보물실 각 48×48m를 두고, 각 실 중앙 26×18m의 몸통 높이 검사 상자에서 장애물 0개를 확인했다. [회랑](evidence/river-basin-starter-cave-expansion/Maze-Vault-Passage.jpg) · [기록실](evidence/river-basin-starter-cave-expansion/Maze-Vault-Archive.jpg)
- 바닥 283칸 위에 리브 볼트 천장을 연결하고 그 위를 회랑용·대형 전투실용 슬레이트로 덮었다. 경사와 입구 경사로를 맞추고 주변 수목의 뿌리 높이를 보호하며 지형 타일 4개를 보정했다. 저장 씬에서 [외관](evidence/river-basin-starter-cave-expansion/Maze-Vault-Exterior.jpg)과 [지도 반영 구역](evidence/river-basin-starter-cave-expansion/Maze-Vault-Map.png)을 촬영했다.
- Astra가 Blender MCP로 석벽과 천장 FBX를 제작했다. 석벽은 근거리 16,092·원거리 724삼각형, 볼트는 8,832·396삼각형이다. 내장 ImageGen의 석회암 알베도·탄젠트 공간 노멀을 URP Lit 석재와 바닥에 연결했다. 1024² 노멀을 선형 NormalMap으로 가져왔고 동일 조명에서 요철이 바뀌는지 촬영했다. [노멀 강도 0과 적용값 비교](evidence/river-basin-starter-cave-expansion/Maze-Vault-Normal.png) · [텍스처 프롬프트](../../Tools/RiverBasinWorld/PilgrimVaultHQ/imagegen-prompts.txt) · [벽·볼트 FBX 검사](../../Tools/RiverBasinWorld/PilgrimVaultHQ/fbx-checks.json) · [슬레이트 검사](../../Tools/RiverBasinWorld/PilgrimVaultHQ/slate-checks.json)
- 편집 모드에서 입구 경사로 0.5m 간격 통과, 바닥 중심 283개 위의 천장 충돌, 보물실 접근 칸까지 648m 격자 경로를 확인했다. 반경 0.39m의 캡슐 검사에서 280개 중심점이 연결됐고 3곳은 석관·수호상 배치와 겹친다. 기록실 보급함과 마지막 보물상자의 개봉·수령 플래그 분리, 반응형 자재 상자 2개와 나무통 1개의 개별 저장 ID를 확인했다.
- 저장된 프리팹에서 석벽·볼트 LODGroup 627개와 슬레이트 구간 149개를 확인했다. 갱신한 지도는 4096×4096 BC7이다. 석조 미궁 보물상자와 시작 땅굴 상자의 저장 플래그 분리 EditMode 검사 1건 통과(작업 ID `330fbdb12d6545c3b335caf0dca82e0d`).
- 사용자 테스트 대기. 실내에서 락온 회피·카메라 회전·조명 전환, 보급함과 보물상자 상호작용 및 저장 후 재방문을 확인한다. 실제 플레이 프레임 시간은 미측정이다.

## 이전 중정 배치

- [ImageGen 시안](evidence/river-basin-starter-cave-expansion/Maze-Pilgrim-Concept.png)을 바탕으로 기존 장회랑에 보행 바닥 105칸을 추가했다. 서쪽부터 서가를 둔 기록 중정, 석관과 기둥 두 줄, 쌍수호상이 선 관문, 화로 네 개가 둘러싼 보물실로 이어진다. 중정과 일부 회랑의 지붕을 열었다. 보물실은 북쪽 사면을 피해 남쪽으로 확장했다. 입구는 `(2616, 53.15, 1497)`, 상자는 `(3101, 100.49, 1537.70)`다. 저장 씬 전경 · 석관 회랑
- Unity 편집 모드에서 바닥 충돌과 반경 0.35m 캡슐 여유를 0.5m 간격으로 검사했다. 입구에서 바닥 394칸 중 수호상이 차지한 중심점 두 곳을 제외한 392칸까지 연결됐다. 보물상자 남쪽 접근 칸까지 최단 격자 경로는 640m였다. 상자의 개봉·수령 플래그와 [지도에 적용한 탑뷰](evidence/river-basin-starter-cave-expansion/Maze-Pilgrim-Map.png)의 4096×4096 BC7 지도 임포트를 확인했다.

<details><summary>내장 ImageGen 생성 프롬프트</summary>

게임 환경 배치 시안. 가로로 긴 조감도 한 장. 참고한 Unity 탑뷰의 서쪽 입구와 동쪽 보물실, 약 500m 길이의 녹색 언덕 부지와 세 갈림길을 살려 고대 석조 순례 미궁을 재설계한다. 서쪽은 문루 뒤 열린 기록 중정과 양옆 서가, 중앙은 석관을 둘러 걷는 지붕 없는 회랑과 짧은 기둥 열, 동쪽은 쌍수호상이 선 관문과 화로가 있는 큰 보물실. 방은 통로보다 넓고 일부 지붕을 걷어 실내와 우회로가 보인다. 회색 석판과 풍화된 석재, 황금색 등불, 주변 자연 초지. 게임 제작자가 읽기 쉬운 고각 정투영 건축 디오라마. 화면 전체에 서쪽부터 동쪽까지 빠짐없이 담고 글자·테두리는 생략.

</details>
- 두 지형 타일에 기단과 경사로의 기존 접지 높이를 옮기고 둘레를 기존 사면에 연결했다. 회랑 부지의 1m 격자 표본에서 이전 부지와의 상대 지면 높이 오차는 최대 1cm였다. 저장된 씬을 별도 프리뷰로 열어 [옛 자리의 초지](evidence/river-basin-starter-cave-expansion/Maze-FormerSite.png)와 [새 부지의 미궁](evidence/river-basin-starter-cave-expansion/Maze-NorthBank.png)을 촬영하고 [인게임 지도](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)에 반영했다.
- 사용자 테스트 대기. 입구에서 긴 회랑을 따라 보물실까지 걸으며 갈림길 식별, 오르막 접합부, 카메라 가림과 보상 상호작용을 확인한다.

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
