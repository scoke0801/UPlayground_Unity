# RiverBasin4km 원형 미궁탑 부지와 시안

2026-12-09 · 사용자 선택으로 **B, 중앙 성채 북쪽 구릉**을 확정했다. 제작 설계와 Astra 인계 브리프를 작성했다. Blender에서 석회암 아케이드와 수위 관측소 탐험 공간을 제작했다. RiverBasin4km 씬에 배치했으며 TPS 왕복 검수는 사용자 테스트 대기다.

[제작 설계와 Astra 브리프](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md) · [후보지 지도](river-basin-labyrinth-tower-evidence/site-map.jpg) · [ImageGen 외관과 단면](river-basin-labyrinth-tower-evidence/concept.png) · [조사 대상 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

## 서쪽 60m 이동 (2026-12-09)

사용자 요청으로 `WB_LabyrinthTower_Observatory`를 (2220, 95, 2605)에서 **(2160, 95, 2605)** 로 서쪽 60m 옮기고 씬을 저장했다. 200m 이동은 강 수면(Water_3_5, x 1878~2048)과 겹쳐 60m로 제한했다. 도착 지점 반경 100m의 Terrain 수목은 0그루이고, 반경 70m 지면 평균 높이는 90.2→90.1로 같아 Y는 유지했다. 중심부 지면은 약 4m 낮아져 기단 하단 −13m로 접지한다. 아래 정문 좌표와 접근로 수치는 이동 전 기준이다. 렌더 탑뷰 캡처가 이전 위치로 보여 Scene 뷰 확인 대기, 정문 접근로 합류와 TPS 확인은 사용자 테스트 대기다.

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
