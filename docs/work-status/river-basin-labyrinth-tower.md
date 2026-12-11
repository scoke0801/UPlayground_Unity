# RiverBasin4km 원형 미궁탑 부지와 시안

2026-12-09 · 사용자 선택으로 **B, 중앙 성채 북쪽 구릉**을 확정했다. 제작 설계와 Astra 인계 브리프를 작성했다. Blender에서 석회암 아케이드와 수위 관측소 탐험 공간을 제작했다. RiverBasin4km 씬에 배치했으며 TPS 왕복 검수는 사용자 테스트 대기다.

[제작 설계와 Astra 브리프](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md) · [후보지 지도](river-basin-labyrinth-tower-evidence/site-map.jpg) · [ImageGen 외관과 단면](river-basin-labyrinth-tower-evidence/concept.png) · [조사 대상 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

## 현재 상태

옥상 석문과 난간, 64개 석실의 봉인석을 근접 시점에 맞춰 마감했다. 석문 양쪽 첫 쐐기돌이 기둥 머리에 걸치며 난간 덮개돌 96개와 기둥 꼭대기 15개를 보강했다. 석실마다 청동 천구의를 봉인 표시로 연결했다. 저장 씬에 천구의 참조 64개가 있으며 신규 장식의 콜라이더는 0개다. 실제 봉인 해제·재진입, TPS 전투와 프레임 비용은 사용자 테스트 대기다.

| 동일 Unity 카메라 | 변경 전 | 변경 후 |
|---|---|---|
| 옥상 석문 | [석문](river-basin-labyrinth-tower-evidence/surface-arch-before.jpg) | [쐐기돌과 종석](river-basin-labyrinth-tower-evidence/surface-arch-after.jpg) |
| 첫 석실 | [봉인석](river-basin-labyrinth-tower-evidence/surface-seal-before.jpg) | [청동 천구의](river-basin-labyrinth-tower-evidence/surface-seal-after.jpg) |
| 옥상 전경 | [전장](river-basin-labyrinth-tower-evidence/surface-roof-before.jpg) | [포장과 난간](river-basin-labyrinth-tower-evidence/surface-roof-after.jpg) |

ImageGen으로 석회암·현무암 판석·청동 알베도를 생성했다. 명도 기울기로 탄젠트 공간 노멀 3장을 만들고 청동은 녹청과 마모 차이를 메탈릭·매끄러움 마스크에 반영했다. 두 탑 모델과 신규 모델에서 파생 URP Lit 재질을 사용한다. Unity에서 파생 재질 5종의 노멀 활성화, 신규 메시 4종의 탄젠트, 봉인과 천구의의 위치 일치 및 상행문 64개 참조를 확인했다. 천구의는 층마다 4,660삼각형 메시 하나를 공유한다. [Unity 검증값](river-basin-labyrinth-tower-evidence/surface-validation.json) · [Astra·Blender MCP 제작 원본](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/CloudspireDetail.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/cloudspire_detail.py) · [적용 모델·재질·텍스처](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/SurfaceDetail)

64층 석실 위에 옥상 보스 전장을 만들었다. 마지막 봉인은 전용 상행문을 열고, 경사로는 월드 Y 1,842.2m의 진입참으로 이어진다. 평탄한 중앙 전투 공간의 지름은 60m다. 입구에서 보스 자리까지 41m이며 가장자리에는 석조 난간을 둘렀다. [Unity 옥상 전경](river-basin-labyrinth-tower-evidence/roof-boss-overview.jpg) · [전장 바닥](river-basin-labyrinth-tower-evidence/roof-boss-floor.jpg) · [진입참](river-basin-labyrinth-tower-evidence/roof-boss-landing.jpg)

### 옥상 통행 확인

씬을 다시 연 뒤 옥상 보스의 액터·소환점·전투 범위 참조와 64층 봉인의 상행문 참조가 유효함을 확인했다. [옥상 검증 기록](river-basin-labyrinth-tower-evidence/roof-boss-validation.json)

저장 씬에 옥상 전용 조우 프리팹을 연결했다. 64층 봉인을 풀고 전장에 들어오면 기존 보스 ‘숲의 수호자’가 입구 반대편에 등장한다. 처치 완료는 플레이어 파티에 보상이 귀속된 경우에 기록한다. 처치 전 이탈·플레이어 패배·불러오기 때는 진행 중인 조우를 정리한다. 살아 있는 보스만 전장 밖으로 밀려난 경우에도 다음 조우를 준비한다. 플레이 중 실제 소환·처치, 처치 후 저장과 재진입은 사용자 테스트 대기다. [조우 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/RoofBossEncounter.prefab) · [조우 스크립트](../../Assets/02.Scripts/Gameplay/Encounter/DungeonBossEncounter.cs)

64층 경사로와 옥상 입구 사이에서 캡슐을 양방향으로 424회 이동했고, 접지와 머리 여유 790개 표본이 통과했다. 난간은 72방향에서 충돌했다. 전용 NavMesh에서 중앙 반경 30m 안의 576개 표본까지 경로가 이어지고 입구에서 보스 자리로 가는 직선 경로도 확인했다. [Blender 제작 화면](river-basin-labyrinth-tower-evidence/roof-boss-blender.jpg)

### 하부 회랑과 64층

하부의 열린 골조 바깥에 9단 석조 전투 회랑을 둘렀다. 상부와 같은 아치·돌림띠·나선 띠가 기단부터 이어진다. 주요 외벽 지름은 기단 194m, 증축 첫 층 144m, 최상층 86m다. [Unity 하부와 접합부](river-basin-labyrinth-tower-evidence/combat-v2-facade.jpg) · [원경](river-basin-labyrinth-tower-evidence/combat-v2-distant.jpg) · [정문](river-basin-labyrinth-tower-evidence/combat-v2-entry.jpg) · [Blender 화면](river-basin-labyrinth-tower-evidence/combat-v2-blender.jpg)

아홉 외곽 회랑을 연결한 경사로를 따라 +183m 분기로 올라간 뒤 기단 기준 +212m의 첫 봉인 석실에 들어간다. 기존 중앙 관측소 길의 끝난간과 시준기는 보존했다. 새 외곽 회랑이 상층 등반로다. 하부 9개와 상부 64개 전투 공간에서 바닥과 캐릭터 크기 캡슐 11,753개 표본을 검사해 실패 0건이었다. 장애물 없는 원의 지름은 하부 각 22m, 증축 1층 88m, 32층 68m, 64층 48m다. 외문–기존 정문, 외곽 회랑과 상행 분기에서 바닥 1,239개 표본과 양방향 캡슐 이동 2,426회를 검사해 실패 0건이었다. [하부 회랑](river-basin-labyrinth-tower-evidence/combat-v2-lower-arena.jpg) · [첫 석실](river-basin-labyrinth-tower-evidence/combat-v2-chamber-01.jpg) · [정상 석실](river-basin-labyrinth-tower-evidence/combat-v2-chamber-64.jpg)

**사용자 테스트 대기.** 외문에서 외곽 회랑을 타고 첫 석실에 들어가 봉인 전후 상행문 통과와 저장·재진입을 확인한다. 이동과 회피 때 카메라가 벽에 닿는지, 실제 적과 교전할 때 공간이 어떻게 느껴지는지, 원경 프레임 비용은 별도 확인 대상이다. [제작 원본](../../Tools/RiverBasinWorld/LabyrinthTower/build_cloudspire.py) · [Unity 증축 모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/LabyrinthTower_Cloudspire.fbx) · [증축 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md#구름층까지-이어지는-증축) · [외관·단면 시안](river-basin-labyrinth-tower-evidence/cloud-tower-cutaway.jpg)

모험가 마을 전경과 주요 건물 배치 시안을 제작했다. 첨부한 Unity 탑뷰의 정문과 진입로를 기준으로 한 구상이다. 실제 부지 치수·접지·TPS 시야는 블록아웃 단계에서 확인한다. 기존 정문 앞 정리 구간의 TPS 통행은 사용자 테스트 대기다. [탑 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

### 외형 통일 후 저장본 확인

외문의 나선 띠는 문 양쪽에서 끊고, 진입판을 지형 99개 표본에 맞췄다. 씬을 다시 열어 봉인 64개의 연결과 재질 누락이 없음을 확인했다. 외장 장식 73개에서 충돌을 제외했고 상부 경사로 3,904개 표본이 통과했다. 확장 FBX는 메시 275개와 삼각형 562,188개이며 기존 GUID를 유지한다.

### 외형 통일 전 초안의 검증 기록

최고점은 월드 Y 1,851m다. Blender에서 UV가 있는 메시 258개, 삼각형 400,136개를 확인했다. Unity에서 증축 경사로 3,904개 표본과 기존 전망대 237개 표본의 바닥·머리 여유, 첫 문턱 21개 표본을 검사했다. 바닥 누락이나 머리 충돌은 없었다. 외벽 장식의 충돌을 제외하고 층간 접합부에 석조 버팀대 24개를 추가했다. 카메라 이름 규칙 EditMode 테스트 8개가 통과했다. FBX와 `.meta`는 Git 무시 대상이라 인계할 때 함께 보존한다. LOD와 프레임 비용은 미측정이다. [Blender 근접 화면](river-basin-labyrinth-tower-evidence/cloudspire-blender.jpg) · [접합부 Unity 화면](river-basin-labyrinth-tower-evidence/cloudspire-junction.jpg)

## 보물을 좇는 모험가 마을 시안


층별 단서를 맞춰 보는 원정대와 탑에서 건진 물건을 감정하는 상인들이 진입로 양옆에 자리 잡는다. 길 초입의 여관과 야영지에서 쉬고, 장터와 대장간에서 장비를 정비한 뒤, 정문 가까운 집결소 바깥 지도대에서 다음 원정을 준비한다. 기단 앞에는 공터를 두어 분기점에서 정문 쪽으로 열린 시야를 확보한다.

[마을 전경](river-basin-labyrinth-tower-evidence/adventurer-village-concept.jpg) · [주요 건물 배치도](river-basin-labyrinth-tower-evidence/adventurer-village-site-plan.jpg)

기본 제공 ImageGen에 사용자 첨부 탑뷰를 참조로 넣었다. 전경은 길 초입에서 올려다보는 시점으로, 석회암 원형 탑과 목조·석조 건물, 천막, 유물 감정과 원정 준비 장면을 요청했다. 배치도는 같은 구성을 수직 탑뷰로 그리고, 정문과 시설, 기존 도로 분기를 번호로 표시하도록 요청했다.

두 시안에서 진입로 양편의 시설 위치와 정문까지 이어지는 동선을 육안으로 대조했다. 배치도는 첨부와 비슷한 비스듬한 조감이며, 배치 위치는 이미지 안의 상대 위치를 나타낸다. Unity 배치와 플레이 검증은 미수행이다.

## 현재 위치와 탑 마을 (2026-12-10)

사용자 지정에 따라 `WB_LabyrinthTower_Observatory`를 **(2148, 99.2, 2281)** 로 옮겼다. 직전 위치 (2120, 102.7, 2417)에서 화살표 방향(남남동)으로 약 140m 옮긴 것이다. 회전 135°는 유지했다. 원래 B 부지의 지형을 +4.2m로 복사했다(반경 95m 완전 복사, 150m까지 완충). 직전 부지는 탑 작업 전 지형으로 되돌렸다. 정문 문턱 지면은 피벗 대비 −0.28m로 설계값(−0.26m)과 같다. 아래 B 부지 수치는 원래 위치 기준이다.

2026-12-11 사용자 요청으로 정문 앞 건물 15채를 철거하고 집터·샛길·소품을 정리했다. 북문 도로에서 정문으로 향하는 주 진입로는 유지했다. [반영 범위와 검증](river-basin-world.md#원형-미궁탑-마을)

## Unity B 부지 배치

RiverBasin4km 씬 루트에 모델 인스턴스 `WB_LabyrinthTower_Observatory`를 저장했다. 위치 (2220, 95, 2605), Y 회전 135°, 배율 1이다. 정문 중심은 (2264.19, 95, 2560.81)이고 설산 접근로를 향한다. 남쪽 구릉을 받치는 기단 하단은 로컬 −13m다. Editor에서 8개 URP/Lit 재질과 유효한 정적 MeshCollider 53개를 확인했다. 정문 중심선의 반경 64~75m 구간 지형은 Y94.74~94.86으로 앞마당 바깥 끝(Y94.70)과 일부 겹친다. 실제 캐릭터 왕복, TPS 가림, LOD와 프레임 비용은 미검증이다.

[동일 구도 배치 전](river-basin-labyrinth-tower-evidence/unity-approach-before.jpg) · [배치 후](river-basin-labyrinth-tower-evidence/unity-approach-after.jpg) · [Unity 정문](river-basin-labyrinth-tower-evidence/unity-gate.jpg) · [Unity 모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/LabyrinthTower_Observatory.fbx)

## 수위 관측소 아트와 탐험

하부 두 고리에서 유입구의 수위 눈금과 끊어진 부표를 찾고 중층의 청동 관측틀로 올라간다. 정상의 조망틀에서 중층 관측틀까지 108.89m 시선이 열린다. 석회암 알베도를 UV에 적용하고 원본 파일에 포함했다. 주동선 10,218개, 샛길 36개, 정상 조망틀 접근 75개 표본을 검사했다. 실패 0개, 주동선 최소 머리 여유 6.12m. Unity 씬 배치, 실제 TPS 가시성과 발견 난이도는 사용자 테스트 대기다.

[관측소 Blender 원본](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/LabyrinthTower_Observatory.blend) · [전체](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/High_water_observatory.jpg) · [수위 눈금](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Tide_gauge.jpg) · [부표](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Broken_float.jpg) · [중층 관측실](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Transit_chamber.jpg) · [정상 조망틀](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Summit_sight.jpg) · [정적 검증](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/art_validation.json)

## Blender 동선 블록아웃

정문에서 +183m 전망층까지 주동선의 수평 누적 거리는 편도 1,304.47m, 중심선 최대 경사는 17.26°다. 중앙과 좌우 2.25m에서 바닥과 상부를 검사한 10,218개 표본에 바닥 누락이나 4m 미만 머리 여유는 없었다. 최소 머리 여유는 6.5m다. 실제 캐릭터의 왕복 시간과 카메라 가림, 지형 접지, 성채와의 실루엣은 Unity 배치 후 확인한다. 저장본을 다시 열어 메시 159개와 삼각형 36,988개를 확인했고 메시 유효성 오류는 0건이었다. 피벗은 문턱 높이의 기단 중심이며 정문은 Blender 로컬 −Y 방향이다. 중정 다리 위에서 끊긴 기둥은 후속 석조 작업에서 받침 아치로 연결한다. ImageGen 재질도 후속 제작 대상이다.

[Blender 원본](../../Tools/RiverBasinWorld/LabyrinthTower/LabyrinthTower_Blockout.blend) · [조감](../../Tools/RiverBasinWorld/LabyrinthTower/Elevation.png) · [평면](../../Tools/RiverBasinWorld/LabyrinthTower/Plan.png) · [단면](../../Tools/RiverBasinWorld/LabyrinthTower/Section.png) · [정문](../../Tools/RiverBasinWorld/LabyrinthTower/Gate_eye.png) · [중정](../../Tools/RiverBasinWorld/LabyrinthTower/Courtyard_eye.png) · [전망층](../../Tools/RiverBasinWorld/LabyrinthTower/Lookout_eye.png) · [측정 결과](../../Tools/RiverBasinWorld/LabyrinthTower/dimensions.json)

## B 부지 추가 조사

정문 방향을 북쪽 기준 135°·153°·180°·225°로 놓고, 기단 바깥에서 설산 접근로 메시 표본까지의 직선 지형을 5m 간격으로 측정했다. 135° 방향은 약 246m에 최대 경사 2.5°였다. 나머지 방향의 최대 경사는 차례로 5.3°·9.2°·12.2°였다. 남쪽 기단 외곽은 Y84.3, 남동쪽 정문 외곽은 Y94.7이다. 설계 피벗 Y95와 남쪽 단차 석축, 남동향 입구를 정하는 데 사용했다. Unity 씬은 Edit Mode 읽기 전용으로 조회했다. 실제 접근로 합류, 접지, 조망 및 조작 확인은 미수행이다. [기단과 정문·설산 접근로 확대 지도](river-basin-labyrinth-tower-evidence/site-b-approach.jpg)

## 최초 후보 비교와 시안

| 후보 | Unity 중심 (X, Y, Z), m | 반경 65m 지면 높이 / 표본 최대 경사 | 배치 판단 |
|---|---|---|---|
| A · 남부 두 호수 사이 구릉 | (1970, 37.7, 770) | 34.8~38.7m / 9.6° | 조사 당시 지형 기준 1순위. 부지 표고차가 3.9m다. 해안길 연결이 필요하다. |
| **B · 중앙 성채 북쪽 구릉** | (2220, 94.3, 2605) | 83.9~95.0m / 16.9° | **사용자 선택으로 확정.** 성채 쪽 조망에서 두 랜드마크의 실루엣을 확인한다. |
| C · 동부 사막 서쪽 초입 | (2970, 108.0, 1755) | 97.2~109.2m / 15.7° | R3 도로 메시 최근접 표본이 중심에서 약 141m다. 도로 표본과 탑 중심은 표고차 약 51m라 산자락을 따라 우회 진입선을 잡아야 한다. |

열린 Unity 씬의 Edit Mode에서 네 권역을 25m 간격으로 탐색했다. 각 후보는 반경 65m를 13m 격자로 표본화했으며, 최종 세 후보의 반경 안에서 Terrain 수목 인스턴스는 0개였다. 도로와 물가는 활성 메시의 정점을 비교했다. A 중심에서 노출 수면의 가장 가까운 정점은 약 230m, 해안길 메시 정점은 약 356m다. 탐색 반경과 메시 정점으로 구한 근사값이다.

**A 진입과 규모.** 동쪽 입구를 X2035/Z770 부근에 두면 해안길 X2326/Z771까지 직선 약 291m다. 지표를 5m 간격으로 재서 최대 구간 경사 11.1°를 확인했다. 초안은 기단 지름 125m와 지면 기준 높이 210m다. 시작 지점, 방앗간 마을, 기존 지상 석조 미궁에서 정상까지의 지형선은 10m 표본에서 지면에 가려지지 않았다. 이 계산은 건물·식생·안개·카메라 구도를 반영하기 전이다. A의 기초 접지, 진입로 보행과 충돌, 실제 TPS에서 탑이 얼마나 먼저 보이는지는 블록아웃 검증 항목이다.

**ImageGen 프롬프트.** 두 호수 사이 마른 초지 위의 지름 125m·높이 210m 원형 미궁탑을 왼쪽 조감과 오른쪽 동형 단면으로 보여 준다. 하부에는 막다른 골목이 있는 두 겹의 동심원 석벽, 중부에는 열린 수직 중정을 오가는 꺾인 계단과 교차 다리, 정상에는 끊어진 원형 석조 아치를 둔다. 회색 석회암과 절제된 청동 장식, 맑은 오후의 양식화된 게임 환경으로 그린다. 기본 제공 ImageGen을 사용했다. 지형 배경은 콘셉트 조감이며 좌표는 후보지 지도를 따른다.

[월드와 아트 위키](../wiki/world-art.md)
