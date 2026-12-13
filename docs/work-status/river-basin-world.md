# RiverBasinWorld — 제작·검증 상태

## 호수 섬 조형 시안

[ImageGen 조형 시안](lake-island-concept.png)을 RiverBasin4km 프리뷰에 적용했다. 첨부 화면 순서에 따라 서남 호수, 동쪽 호수, 숲 산정호로 대응했다. 기존 TerrainData를 복제해 네 구역의 표고·지표와 충돌 지형을 바꾸고 기존 수면과 발견 보상을 보존했다.

| 현장 (월드 X/Z) | 배치와 검수 화면 |
|---|---|
| 서남 중앙섬 1112 / 836 | 입구에서 보상실까지 약 16m 깊이의 굽은 암실을 냈다. 꺾이는 벽에 막혀 입구에서 상자가 보이지 않는다. [암릉](evidence/lake-islands/sculpt-ridge.jpg) · [내부 통로](evidence/lake-islands/sculpt-passage.jpg) · [보상실](evidence/lake-islands/sculpt-chamber.jpg) |
| 서남 동쪽 섬 1416 / 795 | 나룻배·통발·그물 작업터를 남안 모래턱에 놓았다. 의뢰 「그물에서 풀린 줄」은 물가의 밧줄을 건져 건조대에 다시 매는 작업이다. [작업터](evidence/lake-islands/approach-landing.jpg) |
| 동쪽 중앙섬 2824 / 990, 2839 / 978 | 두 수문 사이에 30단 석계단을 놓고 저수조와 원래 호수까지 방류선을 냈다. 두 손잡이를 풀면 하류 물길과 보상 상자가 활성화된다. [수로 조감](evidence/lake-islands/after-sluice.jpg) · [수차와 계단](evidence/lake-islands/approach-sluice.jpg) |
| 숲 산정호 650 / 2130 | 수위 134m에 맞춘 자갈톱 안쪽에 얕은 후미를 만들었다. 기존 버드나무 두 그루와 갈대 72포기를 군락으로 배치했다. [습지](evidence/lake-islands/after-wetland.jpg) |

암릉의 톱니를 제거하고 입구에서 낮아지는 비대칭 층리와 사면을 연결했다. 보상실은 돌출 줄무늬를 걷고 지면에 박힌 암반과 육각 석등을 넣었다. 한지 창 안에 광원을 두고, 젖은 석회암의 매끄러움을 0.73에서 0.21로 낮췄다. 동굴 벽의 직접 반사 하이라이트와 환경 반사를 껐다. [입구 눈높이](evidence/lake-islands/sculpt-entry.jpg) · [석등과 암벽](evidence/lake-islands/sculpt-wall.jpg) · [창살 근접](evidence/lake-islands/sculpt-lamp.jpg)

Blender MCP로 암릉, 보상실, 석등, 어부 작업터, 수문, 석축, 계단, 전석 군집을 제작했다. ImageGen의 석회암·참나무·삼끈·철 표면에서 알베도와 탄젠트 공간 노멀을 만들었다. 동굴에는 반복 대칭을 줄인 별도 ImageGen 석회암과 해당 표면에서 만든 노멀맵을 쓴다. [Blender 제작 원본과 검수](../../Tools/RiverBasinWorld/LakeIslandArt/) · [Unity 재질과 모델](../../Assets/WorldBuilder/LakeIslandArt/)

**Editor 검증.** 동굴 중심선 131점에서 폭 0.74m, 높이 1.84m 캡슐 간섭 0건. 입구에서 상자까지 시선은 암벽에 막혔다. 계단 중심선 90점 모두 디딤판과 닿았고 인접 표본 최대 높이 차는 0.20m였다. 재질 7개의 노멀 참조, 입력 5곳·퀘스트 마커 2곳·수문 2곳·상자 2곳과 방류 연결을 확인했다. [측정 결과](evidence/lake-islands/editor-check.txt) · [지형·배치 저작](../../Tools/RiverBasinWorld/LakeIslandRelief/) · [콘텐츠 배치와 검증](../../Tools/RiverBasinWorld/LakeIslandContent/)

저장소에서 FBX와 해당 Unity 임포터 메타는 Git 제외 대상이다. 제작 폴더의 Export 사본과 임포트 설정을 대조해 모델 8개와 메타 8개의 해시 일치를 확인했다. 새 체크아웃은 Unity를 열기 전에 Blender에서 [복원 스크립트](../../Tools/RiverBasinWorld/LakeIslandArt/restore.py)를 실행한다. Export 사본이 없을 때의 Blender 재생성 경로는 새 체크아웃에서 미검증이다.

**사용자 테스트 대기.** 암릉 안으로 걸어 들어가 상자를 열고 왕복한다. 나루에서는 작업터를 먼저 찾은 경우와 밧줄을 먼저 건진 경우에 각각 의뢰를 마친다. 동쪽 섬에서는 하류 수문을 먼저 조사한 뒤 저장하고, 이어하기에서 상류 수문을 열어 방류와 보상 획득을 확인한다. 두 상자의 재방문 시 중복 지급과 습지 상륙 시 TPS 시야도 확인 대상이다.

## 깊은 숲 산정호 폭포 양안

**BUG-산정호-01 · S3 · 제보 “버그”.** 조감과 하류 근접 화면에서 낙수 양쪽 절벽에 초록색 수면이 겹쳤다. Unity에서 후보 렌더러를 하나씩 숨겨 호수 타일 `Water_1_4`가 양쪽 면을 그리는 것을 확인했다. 산정호 높이를 반영한 호수 메시가 원래 하류 방향으로도 이어져 절벽을 타고 내려왔다. 파생 호수 메시의 삼각형을 동쪽 기슭에서 절단하고 절단선을 덮는 지형을 중앙 물길 바깥에 연결했다. 수계와 동굴 지형을 재생성하면 양안 배치 후 [수면 경계 보정](../../Tools/RiverBasinWorld/ElvenVillage/world-tree-lake-edge.cs.txt)을 적용한다.

**고정 카메라 재검증 통과.** [수정 후 하류 근접](evidence/forest-falls/cliff-fix-2.jpg) · [조감](evidence/forest-falls/cliff-fix-0.jpg) · [호수에서 본 기슭](evidence/forest-falls/cliff-fix-1.jpg). 절벽 구간 442점에서 해당 호수 타일의 물 판정은 0건, 중앙 접근로 416점의 호수·낙구 수면 판정 누락은 0건이다. 실제 수영에서 낙구를 넘고 동굴로 왕복하는 검증은 사용자 테스트 대기다.

산정호 낙구(X 851 / Z 2188) 양쪽에 솟아 있던 평행한 흙둑을 호수 안쪽부터 낮췄다. 양안의 대형 바위 2종 14개를 절벽·판석·전석·강돌 9종 각 1개로 다시 구성하고 목서 관목 7개를 곁들였다., 폭포 전용 재질에서 하단 거품의 양과 폭 방향 반복을 줄였다. [재배치 원본](../../Tools/RiverBasinWorld/ElvenVillage/world-tree-falls-banks.cs.txt)

같은 Unity 고정 카메라로 [하류 조감 전](evidence/forest-falls/before-0.jpg)·[후](evidence/forest-falls/after-0.jpg), [호수 유입부 전](evidence/forest-falls/before-1.jpg)·[후](evidence/forest-falls/after-1.jpg), [수면 가까이에서 본 낙수 전](evidence/forest-falls/before-2.jpg)·[후](evidence/forest-falls/after-2.jpg)를 비교했다. 중간 검수에는 정적 배치의 잔상을 피하기 위해 임시 렌더 파이프라인 복제본을 썼고, 최종 촬영은 프로젝트 렌더 설정에서 진행했다. 낙구 바로 옆에는 낮은 흙 어깨가 남는다.

**사용자 테스트 대기.** RiverBasin4km에서 호수 안쪽(X 818 / Z 2188)에서 낙구를 향해 헤엄친 뒤 하류 소에서 뒤돌아본다. 흙둑의 노출과 낙수 경계를 살피고, 폭포 뒤 동굴까지 왕복하며 암반·카메라에 걸리는 곳이 있는지 확인한다. [동굴 왕복 확인 위치](river-basin-waterfall-caves.md#사용자-테스트-명세)

## 중앙 성채와 원형 미궁탑 이동

**현재 위치 (2026-12-10 2차 이동).** 중앙 성채 중심은 **(2390, 1815)**, 원형 미궁탑은 이후 **(2148, 99.2, 2281)** 로 한 번 더 옮겼다([원형 미궁탑 마을](#원형-미궁탑-마을)). 사용자가 Scene 뷰 화면에 원으로 지정한 위치다. Scene 뷰 카메라로 화면 좌표를 지형에 투영해 원 중심을 구했다(성채 원 x 2175~2616 / z 1625~2002, 타워 원 x 2012~2229 / z 2338~2487). 1차 이동(12-09, 서쪽 200m → (2102, 2103), 타워 서쪽 60m)은 이번 작업으로 대체됐다.

- **성채 높이.** 목적지 초지가 옛 성채 언덕보다 23~30m 낮아 성채 전체를 **23.3m 낮췄다**. 원래 위치 기준 이동량은 (+88, −23.3, −288)이다. 원 안에서 가장자리 지형 차이(RMS)가 가장 작은 곳은 동쪽 끝 (2478, 1791)의 11.3m였지만, 원 중앙(14.1m)을 택했다.
- **오브젝트.** 1차 이동과 같은 31개 그룹과 개별 소품 40개를 옮겼다. 기존 오브젝트를 새로 만들지 않아 SceneEntityId는 그대로다. 새 성곽 안(반경 145m)에 있던 계수나무 20그루(수목 군락 13·14)를 지웠다. 지면이 바뀐 구역의 오브젝트 186개는 기존 지면 대비 높이를 기록해 두었다가 다시 맞췄다.
- **지형.** 원본 지형 백업에서 다시 계산했다. 새 부지에는 원래 성채 지형을 −23.3m로 복사했다(반경 142m 완전 복사, 215m까지 완충). 원래 언덕 자리는 서쪽 자연 지형으로 되돌렸다. 1차 이동 부지와 1차 연결 도로 평탄화 자리는 원래 지형으로 복원했다. 타워 지형은 [원형 미궁탑 마을](#원형-미궁탑-마을)에서 다시 정했다. 바뀐 지형 에셋: `Terrain_3_3`·`3_4`·`4_3`·`4_4`·`5_3`. `5_3`은 지형 레이어 순서가 달라(FineDesertSand) 이름으로 대응시켜 도색했다.
- **도로.** 원본 메시에서 다시 만든 복제 메시가 `Production/RegionArt/CitadelRelocation/`에 있고, 원본 에셋은 그대로다.
  - `lake-loop`: 성채 안 포석을 옮기고, 석교 동쪽 갈림길(X 1915)에서 옛 서문으로 가던 지선을 지웠다.
  - 큰길 `R3`: 새 성곽 안 구간(x 2249~2504)을 잘라 서문(69m)과 동문(124m)에 이었다.
  - `alpine-approach`: 북문에서 기존 북동쪽 길까지 304m를 새로 이었다.
  - 연결 구간과 기존 진입부 110m의 지형을 도로 폭에 맞춰 깎고 메웠다. 종단 경사 상한은 12%로 잡았고, 3m 간격 실측 최대는 북문 14%, R3 서쪽 17%, R3 동쪽 14%다. 횡단 경사는 최대 4%다. 최대 깎기는 북문 쪽 10.3m다.
  - 도로 지침 대조(12-10):
    - R3는 Main 등급(폭 6m, 권장 종단 8°, 높이 수정 최대 1.5m)이다. 서쪽 연결은 종단 17%(약 9.6°), 깎기 최대 4.8m로 기준을 넘는다.
    - 북문 연결은 Local 등급(권장 12°)이다. 종단 14%(약 8°)는 통과하지만, 깎기 10.3m가 높이 수정 1m 기준을 넘는다.
    - 연결 구간의 노면 폭은 R3 7.2m, 북문 4.2m로 만들었다.
  - 평탄화 뒤 처리: 12-10 점검에서 첫 평탄화가 기존 도로 정점과 주변 오브젝트를 다시 맞추지 않은 것을 찾아 보정했다.
    - 도로 재접지: [원형 미궁탑 마을](#원형-미궁탑-마을) 참고.
    - 오브젝트 166개를 기록한 지면 대비 높이로 다시 맞췄다.
    - R3 서쪽 연결 도로 폭 안의 바위 3개를 성채 중심 반경 168~178m로 옮겼다(도로와 1.7m 이상).
    - 성곽 안(반경 136m)에서 원래 성채 지형 복사본과 어긋난 1,221칸을 복원했다. 동문 쪽 최대 2.53m, 서문 0.96m, 북문 0.54m였다.
    - 동문 앞 복원 경계(반경 136~140m)에는 0.4~0.5m의 얕은 골이 남았다. 성벽 기초 아래라 다듬지 않았다.
- **안내.** 석교 동쪽 갈림길의 「성채 오르막 방향 나무 표지」(길표 서브 퀘스트 `rb_side_citadel_sign`)를 큰길 방향으로 47° 돌렸다. 퀘스트·대사 문구(「석교를 건너면 성채 지붕이 보일 거예요」, 「큰길을 따라가면 석교 너머 성채가 보이는 오르막」, 「성채 마을 길드」)는 큰길 위의 새 위치와 맞아 고치지 않았다. 퀘스트 목표·마커는 장면 오브젝트를 참조하므로 오브젝트와 함께 옮겨졌다. 데이터 에셋에 성채 좌표를 직접 적은 곳은 없다.
- **NavMesh.** `B3 보행 내비게이션`(x 1102~2362, z 925~1965)을 다시 구웠다. 새 성채의 서쪽 일부(x 2362 미만)가 이 범위에 들어가 NavMesh가 생겼다. 나머지 성채 구역은 범위 밖이다.
- **미니맵.** 기존 촬영 방식(점선 탐험로·B3 본선 포함)으로 전체를 다시 찍어 적용했다. 4096×4096 BC7과 GUID를 유지했다. 이전 지도는 `output/RiverBasinWorld/MapRefresh/20261210-citadel-stage2-before/`에 있다.
- **확인.** 저장 씬을 다시 열어 탑뷰 렌더와 미니맵 후보로 성채 1곳·타워 1곳·도로 연결을 확인했다. 씬 YAML에서 1차·원래 부지 좌표가 남은 컴포넌트 필드는 0건이다.
- **주의(GPU Resident Drawer).** 스크립트로 정적 오브젝트를 옮긴 뒤 Editor 렌더가 옛 위치에 계속 그려졌다. 씬을 다시 열어도 남았고, 스크립트 도메인을 다시 불러온 뒤에야 사라졌다. 같은 증상이 보이면 데이터 문제로 단정하기 전에 도메인 재로드부터 한다.
- **미수행·위험.** 실제 TPS 이동과 카메라, 성곽 외곽 둑 경사, 깎은 북문 도로 양옆 사면의 외관, NavMesh 경계가 성채 안을 가르는 점, 남문 도로 없음을 확인하지 않았다. `Tools/RiverBasinWorld/Rebuild/*.cs.txt` 제작 스크립트를 다시 실행하면 성채가 옛 좌표에 다시 생기므로 재실행 전에 좌표를 갱신해야 한다.
- **사용자 테스트 대기.** 석교 갈림길에서 큰길을 따라 서문으로 들어가 길드 보고까지 진행한다. 북문으로 나가 북동쪽 길과 원형 미궁탑 정문을 왕복하고, `M` 지도에서 성채와 타워 위치를 확인한다.

## 원형 미궁탑 마을

**2026-12-11 집터 정리 반영.** 마을 조성 직전 백업으로 집터 평탄화가 바꿨던 높이 표본 2,469개를 복원했다. 최대 복원량은 2.98m다. 집으로 향하던 샛길과 수레·상자·울타리 9개를 철거했다. 탑과 북문 도로를 잇는 주 진입로와 정문 앞 광장은 유지했다. [정리 후 Unity 탑뷰](river-basin-labyrinth-tower-evidence/tower-approach-cleared.jpg)

- **Edit Mode 통과.** 저장 씬에서 진입로 정점 725곳의 지형 충돌을 검사했다. 노면과 지면 간격은 0.059~0.150m다. 국소 최대 종단 경사는 작업 전후 모두 15.3°다. 소품 삭제로 끊긴 씬 참조는 0개다. [진입로 재현 스크립트](../../Tools/RiverBasinWorld/TowerVillage/build-village.cs.txt)는 C# 구문 검사를 통과했다. 작업본에는 부분 복원만 적용했다.
- **미니맵 갱신.** 집터 주변 7,482픽셀을 새 촬영본으로 갱신했다. 그 밖의 픽셀과 4096×4096 BC7, 밉맵 13단계, 기존 GUID를 확인했다. [미니맵](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)
- **사용자 테스트 대기.** 북문 도로에서 정문까지 걸으며 집터 주변 지면과 진입로 통행을 확인한다. 변경 전 씬·지형·도로 메시·지도 사본(합계 67.0MB)은 `output/RiverBasinWorld/TowerApproachCleanup/`에 보관했다.

### 건물 제거 기록

**2026-12-11 건물 제거 반영.** 사용자 이미지에 표시된 정문 앞 건물 15채와 건물 콜라이더 60개를 [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에서 제거했다. 탑, 골목과 샛길, 지형, 소품 9개, 프리팹 원본은 유지했다. [배치 재현 스크립트](../../Tools/RiverBasinWorld/TowerVillage/build-village.cs.txt)는 기존 대지·샛길 좌표를 사용해 배치를 다시 계산할 때 건물을 생성하지 않는다.

- **Edit Mode 통과.** 저장본을 다시 열어 건물이 사라진 것을 확인했다. 이번 씬 변경은 해당 계층 삭제로 구성되며 삭제 ID를 참조하는 잔존 씬 항목은 0개다. [제거 후 Unity 탑뷰](river-basin-labyrinth-tower-evidence/village-buildings-removed.jpg)
- **미니맵 갱신.** 저장본을 다시 촬영해 건물 주변 733픽셀을 갱신했다. 구역 외 픽셀과 기존 4096×4096 BC7, 밉맵 13단계, GUID를 대조했다. [미니맵 원본](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)
- 변경 전 사용자 편집을 포함한 씬과 지도 사본(합계 66.1MB)은 `output/RiverBasinWorld/TowerVillageRemoval/`에 보관했다.

### 이전 마을 배치 기록

2026-12-10 사용자 요청으로 원형 미궁탑을 남남동으로 약 140m 옮겨 **(2148, 99.2, 2281)** 에 두고, 정문(남동) 앞에 마을을 만들었다. 건물은 12-09에 임포트한 Quaternius Medieval Village MegaKit(CC0)의 모듈 FBX로 조립했다. 씬 루트는 `RiverBasin · 탑 마을`이다. [탑 위치와 지형](river-basin-labyrinth-tower.md#현재-위치와-탑-마을-2026-12-10)

- **건물.** 2m 격자·층고 3.12m 모듈로 8종 프리팹을 만들었다(`Assets/03.Prefabs/Environment/RiverBasinWorld/TowerVillage/TV_House_*`). 오두막(회벽·벽돌), 2층 좁은 집 2종, 2층 4×4, 6×8 2층 여관, 6×6 공방, 4×8 긴 집이다. 박공·처마·모서리 기둥·덧창·굴뚝을 모듈 그대로 쓴다. 시제품 근접 검수에서 2층 `Wall_Plaster_WoodGrid`가 회벽 없는 격자로 속이 비쳐 회벽 벽으로 바꿨다. 집은 15채이고 모두 탑 중심에서 109m 이상 떨어져 있다. 크기·층수·재질·방향(골목을 따라 ±7°)을 섞었다. **문은 닫힌 외관이라 실내에 들어갈 수 없고 NPC는 없다.**
- **충돌과 카메라.** 집마다 몸체 상자 충돌 1개와 지붕·박공 메시 충돌을 넣었다. `CameraOccluderNameRules.asset`에 `TV_House_` 접두 규칙(Auto, 지붕 제공)을 추가했다. `CameraOccluderNameRulesTests` EditMode 8/8 통과. 15채 모두 실내에서 위로 쏜 광선이 지붕 충돌에 맞는다. 건물끼리 충돌 겹침은 0건이다. 집 기초 네 모서리의 지면 대비 높이는 묻힘 0m, 들뜸 최대 0.04m다. 샛길 폭(±0.9m) 전체가 다른 집의 처마 범위(몸체 +1.2m)와 소품을 지나지 않는지 스크립트로 검사해 막힘 0건이다. 처음 배치에서 샛길 하나가 다른 집을 관통하던 것을 이 검사로 찾아 집 3채의 위치를 옮겼다.
- **골목과 대지.** 정문 앞마당 (2201, 2228)에서 북문 도로 (2343, 2213)까지 146m 골목을 내고, 각 집 문 앞에서 골목까지 샛길을 이었다. 도로 지침 Local 등급을 기준으로 삼았다. 실측은 다음과 같다.
  - 종단 경사: 최대 11.9°(5m 구간, 기준 12°)
  - 횡단 경사: 수평(기준 6°)
  - 노면과 지면 차이: 0.10m 이내. 이후 골목 정점을 지면 +0.06m 이상으로 올렸다.
  - 높이 수정: 최대 1.45m로 **Local 기준 1m를 넘는다**. x 2260 부근의 얕은 골 때문이다.
  - 골목 끝과 북문 도로 정점 간격: 1.3m
  - 알파맵 텍셀(4m)이 골목 폭보다 커서, 노면은 북문 도로와 같은 자갈 재질의 리본 메시(`Production/RegionArt/TowerVillage/TowerVillage_Lanes.asset`)로 만들었다. 광장(반경 10m)만 흙(Sandstone)으로 칠했다.
  - 집 대지는 문턱 높이로 평탄화했다(발자국 +1m, 4m 완충). 원래 대지 모서리 높이 차는 최대 약 3m였다.
- **도로 재접지.** 확인 중에 2단계 성채 이동 연결부의 기존 도로 정점이 묻히거나 뜬 것을 발견해 지면에 다시 붙였다. 북문 도로 합류부는 최대 1.48m 묻혀 있었고, R3 서문·동문 진입부는 최대 4.66m 떠 있었다. 고친 정점은 alpine 134+16, R3 904+12, lake-loop 68+60개다(마을 재생성과 성곽 안 복원 뒤 재실행 포함).
- **재현.** `Tools/RiverBasinWorld/TowerVillage/`에 있다. 지형 백업(원래 지형·탑 작업 전·마을 직전)과 높이 기록은 `output/RiverBasinWorld/TerrainBackups/20261210-citadel-tower-village/`에 복사했다. 원래 지형은 Git 이력에도 있다.
  - `build-houses.cs.txt`: 프리팹 조립
  - `build-village.cs.txt`: 지형·골목·배치
  - `redrape-roads.cs.txt`: 도로 재접지
  - `build-village`는 마을 직전 지형 백업에서 매번 다시 계산하고 루트를 지운 뒤 다시 짓는다. 재실행 전에 위 폴더의 `previllage_Terrain_4_4_MarkedFields.asset`을 `Assets/_TmpTerrainBackup/pv_Terrain_4_4_MarkedFields.asset`으로 복사하고, 이어서 `redrape-roads`를 실행한다.
- **외부 에셋 의존.** `Assets/ExternalAssets/`는 Git 제외 경로다. 마을 프리팹은 이 머신의 FBX GUID를 참조하므로, 다른 작업 환경에서는 같은 팩을 같은 경로에 임포트해야 한다.
- **확인.** 도메인 재로드 뒤 마을 탑뷰, 골목 눈높이 2구도, 성채 서문·동문·북문 바깥 눈높이 화면, 미니맵 전체 재촬영(4096 BC7, GUID 유지)으로 확인했다. 이전 지도는 `output/RiverBasinWorld/MapRefresh/20261210-tower-village-before/`에 있다.
- **미수행.** NavMesh(마을은 B3 NavMesh 범위 밖), 실제 TPS 이동·카메라 가림 확인, 미술 품질 확인. 탑 정문 앞마당과 골목 시작점 사이 12m는 탑 기단 지면을 그대로 쓴다.
- **사용자 테스트 대기.** 북문 도로에서 골목으로 들어와 탑 정문까지 걷는다. 집 처마 아래와 집 사이에서 카메라를 돌려 지붕을 파고들지 않는지, 문턱과 샛길에서 걸림이 없는지 확인한다. 마을 규모·밀도와 건물 양식이 탑과 어울리는지는 미술 판단이 필요하다.

## 외성 농가 종이등 그림자

외성 농가의 종이등 Point Light 두 개가 각각 1024 해상도로 그림자 맵 6장을 요청했다. 두 등불의 그림자를 유지하고 프리팹의 해상도 등급을 High에서 Low로 변경했다. PC 프리뷰와 RiverBasin4km 런타임 URP 에셋에서 Low는 256이며, 아틀라스 크기는 2048이다. [농가 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/House_Tile_D_Explore.prefab)

Unity Edit Mode에서 같은 농가를 고정 카메라로 렌더링했다. 변경 전에는 맵 12장을 가로·세로 각각 절반으로 축소한다는 로그가 나왔다. 프리팹 재임포트 후에는 256 해상도의 맵 12장이 그려졌고 축소 로그가 나오지 않았다. 같은 해상도의 임시 Point Light 네 개를 추가한 부하 검사에서도 맵 36장이 모두 256으로 그려졌고 축소 로그가 나오지 않았다. 기존 36장 로그가 발생한 당시의 씬과 조명 구성은 미확인이다.

**사용자 테스트 대기.** RiverBasin4km 플레이에서 성채 외성 농가의 안팎을 오가며 종이등 그림자와 새 축소 로그를 확인한다. 36장 로그가 다시 뜨면 당시 위치와 카메라 방향을 기록한다.

## 남서 호숫가 방앗간 마을

4km 기본 씬의 남서 호숫가 빈 초지에 회벽·목골·붉은 기와로 지은 건물 다섯 채를 배치했다. 북쪽에서 들어오면 민가와 농가 사이로 물레바퀴가 보이고, 광장 서쪽 주점은 처마 아래 카운터를 향해 열려 있다. 농산물 가판, 수레, 꽃과 나무는 기존 에셋을 사용했다. 마을 루트는 (1135, 17, 1175)다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [프리팹과 모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/MillHamlet/)

Astra 아티스트가 Blender로 제작하고 ImageGen 목재 텍스처를 사용했다. 편집 원본은 [방앗간](../../ArtSource/RiverBasinWatermill/), [주점](../../ArtSource/PlazaTavern/), [민가·곡물창고·농가](../../ArtSource/MillHamletHouses/)에 있다. 세 부속 건물은 문이 닫힌 외관용 모델이다.

Unity에서 씬 저장본을 다시 읽어 마을 루트 한 개, 렌더러 205개, 충돌체 53개, 누락 재질 0개와 물레바퀴 회전 클립 연결을 확인했다. 두 입구의 중심선 5.6m를 반지름 0.31m 캡슐로 검사했다. 방앗간 문 앞 화분을 옮긴 뒤 방앗간과 주점 각각 29개 지점에서 막힘이 없었다. [씬 검사](evidence/mill-hamlet/scene-check.txt) · [통행 검사](evidence/mill-hamlet/entry-check.txt)

같은 월드 위치의 고정 카메라로 기록했다. 입구 화분의 마지막 위치 조정은 충돌 검사에 반영했다. [배치 전](evidence/mill-hamlet/before.jpg) · [마을 전경](evidence/mill-hamlet/approach.jpg) · [방앗간](evidence/mill-hamlet/mill.jpg) · [주점](evidence/mill-hamlet/tavern.jpg)

**사용자 테스트 대기.** 북쪽 돌길에서 광장으로 걸어 내려와 방앗간 현관과 주점 카운터까지 들어간다. 경사면 보행, 처마 아래 카메라 가림, 움직이는 바퀴와 월드 조명에서의 재질은 실제 TPS로 확인한다.

## 4km 원경 식생 전환

### 활공 시 능선 수관 떨림

> 자글자글한게 버그같음.

- **BUG-RB-VEG-02 · S3 · 사용자 테스트 대기.** 활공 중 멀리 보이는 능선의 수관이 검고 밝은 점들로 갈라져 보인다는 화면 제보다. 정확한 위치·입력 장치·발생 빈도와 회귀 시점은 확인되지 않았다.
- **진단.** 4km 저장본에서 카메라를 초원 위와 서부 숲 진입부에 각각 고정해 유사 증상을 재현했다. Toon Fog를 끈 비교에도 점무늬가 남았고 Terrain 수목을 숨기면 숲 능선의 점무늬가 사라졌다. 표시 거리와 안티앨리어싱을 바꾼 고정 캡처에서도 수관 안쪽의 점무늬가 남았다. 저해상도 침엽수 잎 재질의 알파 컷오프를 0.29에서 0.17로 낮추자 안개 너머 수관 실루엣이 이어졌다.
- **구현 반영.** 지형 침엽수 3종에 쓰는 LOD1·LOD2 잎 재질만 수정했다. Unity에서 저장본을 다시 불러와 재질 3개의 0.17 값과 인스턴싱, 타일 10장의 수목 18,395그루를 확인했다. [저해상도 잎 재질](../../Assets/10.Datas/Environment/TerrainTreePromotion/) · [초원 전](river-basin-canopy-evidence/meadow-before.png) · [초원 후](river-basin-canopy-evidence/meadow-after.png) · [숲 전](river-basin-canopy-evidence/forest-before.png) · [숲 후](river-basin-canopy-evidence/forest-after.png)
- **확인 경로.** Editor 고정 카메라는 1030×580, MSAA 4×, FOV 55°였다. 초원은 X 2317 / Y 97 / Z 1060에서 피치 7°·방위 0°, 숲은 X 1470 / Y 169 / Z 2190에서 피치 8°·방위 270°다. `RB-VEG-04`는 평소 입력 장치로 제보 당시 활공 경로를 다시 지나며, 같은 능선을 향해 이동하고 좌우로 천천히 시선을 돌려 수관이 점처럼 반짝이는지 확인한다. 결과는 `RB-VEG-04 / 통과·실패·미수행 / 위치와 방향 / 영상` 형식으로 남긴다. 연속 활공 화면과 GPU 비용은 미측정이다.

> 현재는 가까이 갈때마다 나무나 식생이 팝하고 튀어나와서 별로야

- **FEEL-RB-VEG-01 · 사용자 테스트 대기.** RiverBasin4km 이동 중 나무와 식생이 갑자기 나타나 원경이 끊겨 보인다는 제보다. 특정 위치, 발생 빈도, 마지막 정상 시점, 입력 장치는 확인되지 않았다. 변경 전 Unity에서 수목 18,395그루가 상주 지형 10장에 있었고 청크 스트리머는 확인되지 않았다. 수목 표시 거리는 340m였으며 지형 수목 전환 폭은 타일별로 5m 또는 14m였다.
- **수목 구현 반영.** 4km 저장본의 숲 설정 타일 12장에서 수목 표시 거리를 420m, 빌보드 전환 폭을 14m로 맞췄다. 침엽수 3종의 화면 높이 기준을 40%·25%에서 50%·30%로 올려 가까운 구간에서 더 일찍 저해상도 메시로 전환한다. 최원경 렌더러는 기존 LOD2 메시이며 420m Terrain 컷오프와 수종별 종료는 실제 화면에서 확인해야 한다. [4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [침엽수 생성 코드](../../Assets/02.Scripts/Editor/RiverBasinTerrainTreeAuthoring.cs)
- **풀 구현 반영.** 인스턴싱 풀 재질 8개에서 포기 중심을 기준으로 크기를 서서히 줄인다. ForestWest 풀 6개는 58~78m, 시작 초원 초록 풀과 낮은 풀은 50~68m를 사용한다. 풀 표시 한계는 기존 80~90m다. 억새·꽃·낙엽은 각자의 셰이더에서 기존 방식으로 표시된다. ForestWest 재질 6개는 기존 Git 제외 경로에, 시작 초원 재질 2개는 기존 미추적 폴더에 있다. [풀 셰이더](../../Assets/06.Shaders/Foliage/UPG_Grass.shader) · [ForestWest 재질](../../Assets/10.Datas/World/RiverBasinWorld/ForestWest/) · [시작 초원 재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow/)
- **검증.** Unity Preview Scene에서 저장된 타일 64장과 수목 18,395그루를 확인했다. 수목이 있는 10장 모두 표시 한계 420m, 빌보드 기준 95m, 전환 폭 14m였다. 가져온 침엽수 3종의 LOD와 풀 재질 8개의 인스턴싱·페이드 값을 확인했다. Editor Direct3D11 풀 셰이더 패스 10개를 컴파일해 오류 0건과 기존 GBuffer 사용 중단 예정 경고 1건을 확인했다. 위키 링크와 변경 범위의 diff 검사도 통과했다. TPS 화면과 CPU·GPU p95는 사용자 테스트 대기다. 기존 숲 거리 비교에서는 수목 표시 거리를 바꿀 때 GPU 비용이 달라져 전후 성능은 같은 조건에서 재측정한다. [기존 거리 계측](../../Tools/RiverBasinWorld/Rebuild/ForestWest_BenchTreeDist_PlayMode.txt)

**확인 경로.** 변경본을 반영한 Editor에서 테스트 슬롯과 평소 사용하는 입력 장치로 실행한다.

1. `RB-VEG-01` 시작 마을의 초원 외곽을 숲 쪽으로 달린 뒤 같은 길을 되돌아온다. 평소 TPS 높이에서 풀 포기가 덩어리째 튀지 않고 서서히 밀도가 이어지는지 본다.
2. `RB-VEG-02` 서부 숲 연못 동쪽에서 반대편 수관을 바라보고 전후로 이동한다. 95m 주변과 먼 능선에서 수관이 줄 단위로 꺼지거나 밝기가 갑자기 바뀌면 위치와 카메라 방향을 남긴다.
3. `RB-VEG-03` 단풍·침엽수가 함께 보이는 길과 연못 동쪽에서 기존과 동일한 해상도·날씨·카메라 방향으로 CPU/GPU p95를 비교한다. 수목이 더 멀리 보이는 구간의 지속적인 프레임 시간 상승과 경계의 순간 끊김을 따로 본다.

회신은 `항목 ID / 통과·실패·미수행 / 위치와 증상 / 영상 또는 Profiler 캡처` 형식으로 남긴다. [월드와 아트 위키](../wiki/world-art.md)

## 중앙 성채 도시 개편 시안

### 중앙 성채 생활 시설 월드 배치

#### 세탁장 수조와 창고 처마

세탁장 수조를 처마 기둥에서 떨어뜨려 두 시설 사이에 바닥이 드러나도록 했다. 수조 턱에 덮개돌과 빨래판을 얹고 전용 수면 재질로 흰 반사광을 줄였다. Unity에서 같은 자리의 [수정 전](evidence/citadel-expansion/wash-before.jpg)과 [수정 후](evidence/citadel-expansion/wash-after.jpg), [수조 옆 눈높이](evidence/citadel-expansion/wash-detail.jpg)를 확인했다.

위 Unity 캡처는 수조를 처음 분리한 판이다. 이때 도로에서 출입구까지 경로가 이어졌으나 수조 옆 뒤뜰 경로는 끊겼다. 최종 FBX는 기단 사이를 2.05m로 넓혔다. Blender에서 통로 9m의 243개 표본을 검사한 결과 중심선과 충돌체 사이의 최소 거리는 0.698m였다. 프로젝트 FBX와 내보낸 원본의 해시가 일치한다. 최종 재임포트 시 Unity MCP 연결이 끊겨 뒤뜰 경로와 최종 Unity 화면은 재검증 대기다. [충돌 실측](../../Tools/Art/CitadelExpansion/Export/wash-fit-audit.json)

창고에서 표시된 파란 지붕 아래는 현행 모델의 목재 벽체가 막고 있다. [동쪽 처마](evidence/citadel-expansion/register-east.jpg)와 [서쪽 처마](evidence/citadel-expansion/register-west.jpg)를 확인했다. 실제 플레이어 이동과 카메라 조작은 사용자 테스트 대기다.

#### 마구간 접지와 처마·울타리 보정

마구간 물통 밑면과 충돌면이 각각 모델 바닥보다 20cm, 20.5cm 높았다. 마구간 앞 판석과 원형 받침을 물통 아래까지 이어 시각·충돌 바닥을 맞췄다. 칸막이에서 28cm 떨어져 있던 가로대는 칸막이 쪽으로 옮기고 자유단에 세로 기둥을 세웠다. 같은 지붕 제작 방식을 사용한 건물 11종은 지붕 곡면 아래에 도리와 서까래를 맞췄다. [물통](evidence/citadel-expansion/fixed-tub.jpg) · [칸막이](evidence/citadel-expansion/fixed-stalls.jpg) · [창고 처마](evidence/citadel-expansion/fixed-warehouse.jpg)

사진에 나온 측면 작업대는 기존 외성 염색집이다. 외성 2곳의 전면 판재를 열린 선반과 천 걸이로 바꾸고 중성 1곳에도 해당 변형에 맞는 선반과 차양 받침을 적용했다. [이전](evidence/citadel-expansion/dye-side-before.jpg) · [수정 후](evidence/citadel-expansion/dye-side-after.jpg)

성채 농가 울타리 9줄의 가로대 18구간을 지면 경사에 맞추고 끝기둥 9개를 보강했다. 세 단계 LOD와 충돌 형상을 함께 수정했다. 중성 남문 앞 두 구간을 길가 쪽으로 2.3m 옮긴 뒤 끝기둥과 문루 통행 중심선 사이의 수평거리는 3.49m였다. 지형·충돌체 기준 임시 NavMesh에서 좌·중·우 세 경로의 성문 통과를 확인했다. 실제 TPS 조작은 사용자 테스트 대기다. [문루 앞 울타리](evidence/citadel-expansion/fixed-fence.jpg) · [경사 실측](evidence/citadel-expansion/fence-fit.txt) · [성문 검사](evidence/citadel-expansion/gate-after-fit.txt) · [시설 출입 검사](evidence/citadel-expansion/nav-after-fit.txt)

건물 프리팹 11개의 이름을 카메라 가림 규칙에 등록했다. Unity EditMode에서 `CameraOccluderNameRulesTests` 8건 통과, 실패·건너뜀 0건을 확인했다. 실제 TPS 카메라의 실내 진입·이탈은 사용자 테스트 대기다.

중성 북쪽에 감옥과 병영, 외성에 공동 빵집·안뜰 주택·마구간·창고·세탁 마당·곡물창고를 배치했다. 각 필지에 실제 지면 모서리 높이에 맞춰 석축과 순환로 쪽 진입 경사로를 만들었다. 서쪽 주택은 기존 필지의 약 6m 높이 차를 피해서 서문 남쪽으로 옮겼다. [부지별 좌표와 비활성화한 기존 배치물](evidence/citadel-expansion/sites.txt) · [편집 원본과 FBX 검사](../../Tools/Art/CitadelExpansion/Export/) · [Unity 프리팹](../../Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelExpansion/)

남문 경비 초소, 우물 장터 점포, 대장간 보조 작업채를 더해 모두 11곳을 저장했다. 기존 여관을 계속 사용한다. 저장 씬을 다시 열어 프리팹 출입 지점 11개와 가시 재질 누락 0개를 확인했다. 지형·충돌체 기반 임시 NavMesh에서 11곳의 경사로 끝→출입구와 감옥의 출입구→경비·수용 마당 경로가 연결됐다. 고정 철창 안쪽 수감자 배치 지점 3곳은 모두 보행면을 찾았고, 외부에서 철창을 통과하는 경로는 끊겼다. 실제 범죄자 NPC 생성, 감방 문 개폐, TPS 이동과 미술 인수는 별도다. 건물에는 별도 원거리 LOD가 없다. [소형 건물 좌표](evidence/citadel-expansion/annex-sites.txt) · [경로 검사](evidence/citadel-expansion/nav.txt)

Unity 고정 화면에서 기존 건물의 GPU Resident Drawer 잔상이 보여 촬영 중에만 해당 기능을 끈 URP 복제본을 사용했다. 촬영 후 기존 설정으로 복귀했다. [배치 전](evidence/citadel-expansion/before.jpg) · [배치 후](evidence/citadel-expansion/after.jpg) · [감옥](evidence/citadel-expansion/jail.jpg) · [수용 마당에서 본 감방](evidence/citadel-expansion/yard.jpg) · [마구간](evidence/citadel-expansion/outer.jpg) · [장터 점포](evidence/citadel-expansion/market.jpg)

**사용자 표시 구역 반영.** 외성의 반복 주택과 빈 띠를 제빵·건조, 주거·세탁, 마구간·수레, 저장·하역 마당으로 나눴다. 중성 북쪽에는 범죄자 NPC가 머무를 감방과 수용 마당을 갖춘 감옥(J), 동쪽에는 별도 병영을 제안했다. 동문 주변은 창고와 생활 마당으로 구분했다. [보강 배치도](evidence/citadel-layout-revision/plan-v2.png) · [감옥과 외성 건물 변형 시트](evidence/citadel-layout-revision/buildings-v2.png) · [배치 범례](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md#개편-시안)

위 내용은 개편 시안 제작 시점의 기록이다. 실제 필지와 저장본 검증은 위 월드 배치 기록을 따른다.

기존 조감에서는 순환로를 따라 고립된 건물과 비슷한 폭의 빈 터가 반복된다. [성곽 탑뷰](river-basin-keep-court-evidence/walled-town-plan.jpg), [상점 배치 후 Unity 조감](evidence/citadel-shops/Overview.jpg), [길드 위치](citadel-guild-hall.md#성채-배치도-02번-월드-배치), [세 상점 필지 실측](citadel-shops.md#필지-실측)을 기준으로 개편안을 만들었다. 장터는 분수 후보 대신 기존 우물을 구심점으로 삼았고, 거리와 경사가 다른 세 상점은 기존 필지를 기준으로 보조 건물과 마당을 배치했다.

**개념 시안 제작 완료.** 내장 ImageGen으로 [도시 배치도](evidence/citadel-layout-revision/plan.png), [건물 시트](evidence/citadel-layout-revision/buildings.png), [길드 앞 눈높이](evidence/citadel-layout-revision/street.png)를 만들었다. [생성 프롬프트와 참조](evidence/citadel-layout-revision/imagegen-prompts.md) · [배치 범례와 제작 후보](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md#개편-시안)

**Unity 블록아웃과 플레이 확인 미수행.** 실제 배치 단계에서 남문→길드 간판→우물 장터→대장간 진입을 눈높이에서 확인하고, 남쪽 점포 앞 경사·기단 및 성문·순환로 연결을 측정한다. 세부 문루 위치와 포석 폭은 씬에서 대조한다.

## 중앙 성채 건물과 NPC 배치 설계

**배치 개념도 제작.** 기존 삼중 성곽과 순환로, 남서쪽 길드 접수 위치를 기준으로 건물·NPC·상호작용 8곳을 정리했다. 접수원 기준점은 스토리의 기존 보고 위치이며, 장터·공방·농막에 제시한 기준점은 이전에 저장한 배치 기록과 대조했다. 건물 용도와 NPC가 서는 자리 일부는 블록아웃 후보로 제안했다. [최종 ImageGen 배치도](river-basin-citadel-placement.png) · [번호별 배치와 확인 경로](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md)

내장 ImageGen에서 [성곽 탑뷰](river-basin-keep-court-evidence/walled-town-plan.jpg)와 [삼중 성곽 건축 조감](river-basin-central-districts-evidence/after-0.jpg)을 참조했다. 이미지의 삼중 성곽, 번호 8개와 한글 범례를 눈으로 확인했다. 첫 보고는 성문과 길드를 잇는 01 → 02 순서로 표기했다. 구체적인 경로는 기존 성벽 개구부와 순환로를 기준으로 블록아웃에서 확인한다. Unity 씬 배치·NavMesh·TPS 플레이 확인은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

<details>
<summary>ImageGen 프롬프트 전문</summary>

처음 생성

```text
Use case: infographic-diagram. Create a single landscape Korean game level design placement map titled “River Basin 중앙 성채”. This is an actionable bird’s-eye annotated plan for the existing Unity TPS town. Reference 1 is the existing plan silhouette for the three nested irregular oval walls and center keep; reference 2 is the updated Unity style (stone walls, red-brown farm roofs, teal shop roofs, deep blue tiered East Asian tiled palace). Reconstruct a NORTH UP, near-orthographic plan with complete three nested walls visible, +X east/right, +Z north/up, arranged as a roughly circular town (no giant water, no extra districts), gentle lower right roof visible only if it does not obscure ground. Center keep at map center, slightly west; center keep has front steps toward bottom and a paved court. Retain a southern public gate route at approximately 6–7 o'clock and an eastern gate route at approximately 2–3 o'clock. High visual legibility of existing lanes, doors, open-front stalls, and front door aprons. Cream quiet margins, spruce/moss grassy terrain, grey stone, restrained architectural shadows. Format landscape, around 73% map left, 27% clean paper legend right, dark large Korean typography and padding, north arrow at top. There must be exactly 8 ID markers, each exactly once on the map and once in legend. CARVE OUT the roadside space for every NPC, keep the lane centers vacant. Precise positions relative to the plan:
01 amber at SOUTH public entrance in OUTER wall at bottom slightly left of center, NPC guard on a shoulder inside the gate.
02 amber just SOUTHWEST of central keep in MIDDLE ring, on the southwest arc of commercial ring around 7 o’clock, significantly inside 01 and outside inner wall. Teal roof Guild’s entrance faces south or southwest, small guild flag, fixed receptionist on the entry apron and external quest board along the wall facing the road. This is the primary arrival destination. Use an AMBER thin dashed path connecting 01 to 02 following existing openings and paths without crossing any wall.
03 blue slightly EAST of 02 on the same southern arc near central south, open market stalls with canvas facing road, a supply trader and a material trader each standing at their open shop front.
04 blue on middle ring southeast/east arc next lot beyond market, one workshop courtyard with a crafting bench at side and attendant by door.
05 blue on middle-ring southwest/west arc, farther along ring from 02, visible inn door with rest interaction at entrance off road.
06 blue in a small open apron on middle ring southern section close to market, slightly offset from the road, with fountain and side benches, an idle resident and pedestrian.
07 oxblood on the INNER citadel front steps/courtyard in front of palace south façade, threshold off the main circulation lane with one guard/audience attendant. Connect from public ring using real inner gate in southwest.
08 blue in OUTER ring southeast between the outer and middle walls, field shed and loading space with porter off the road.
Distinct ID symbols: amber circle 01 and 02, blue circle 03 through 06 and 08, oxblood circle 07. Each symbol identifies the exact interaction pad on the ground rather than the building roof; use short precise leader lines when needed. Tiny subtle human silhouettes reveal standing positions. Existing ring roads should be easy to read. The dashed amber route should be easy to trace but avoid running through walls, houses, or character dots. Right legend labels in clear clean Hangul, verbatim, exactly these 8 lines in order, no other market labels on map:
“01 남쪽 성문 · 경비병”
“02 모험가 길드 · 접수원 · 의뢰판”
“03 장터 · 보급상 · 재료상”
“04 공방 · 장인 · 작업대”
“05 여관 · 휴식”
“06 분수 쉼터 · 주민”
“07 중앙 본채 · 알현 안내”
“08 외성 농막 · 짐꾼”
Add the small legend text “점선  첫 의뢰 보고 동선” in amber under legend and “배치 개념도” unobtrusively. No scale bar, no extra lettering, no invented POIs. Carefully proofread all IDs and Hangul. Emphasize immediately legible architectural footprint and approach in a polished editorial landscape planning board.
```

최종 편집

```text
Use case: precise-object-edit. Create the final version of this supplied River Basin 중앙 성채 placement map with a numbered itinerary instead of a painted travel line. Completely ERASE all yellow dashed road markings and all yellow arrowheads on the left map panel, restoring ordinary uniform gray paving or grass underneath them. The left side must have ZERO painted path lines, ZERO yellow route arrows. Keep the eight round numbered map pins and their fine white pointer lines, including the amber 01 and 02 pins. In the right panel, remove the sample yellow dash stroke and replace its whole caption row with this exact single line of readable Korean text, “첫 의뢰 보고  01 → 02”, in the same warm amber color, centered. Preserve the other eight Korean rows, heading, 01–08 pins, and the map artwork. Embellishments are unnecessary. This is a text-localization and line-removal edit only. Do not move buildings or numbered pins.
```

</details>


## B3 C1 폭포와 수영로

2026-11-29 **RiverBasin4km 프리뷰 구현 반영.** 첨부 화면과 열린 Editor의 선택 타일 `Terrain_3_3`을 대조했다. B3 현수교 아래 C1(X 1658 / Z 1659), 현수교 양쪽의 소와 X 1722 / Z 1728에서 B1 합류부로 이어지는 지류를 제작 범위로 삼았다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#b3-c1-폭포와-수영로) · [적용 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

- C1 주변 수면 메시의 너비를 구간별 최대 2.56~3.17m 키우고 양쪽 강둑으로 서서히 잇는다. C1 아래 소 중심의 주요 표본 수심은 기존 약 3.6m에서 5.1~5.7m로 깊어졌다. 합류 전 지류 중앙은 4.15~4.75m이며 그 너비는 양안 합계 최대 약 2.2m까지 늘고 기존 B1 접합에 도달하기 전에 원래 단면으로 돌아간다. 낙구 표고를 1.2m 낮춰 낙차를 5m에서 6.2m로 늘리고 물보라와 착수점을 내렸다. [소 변경 전](river-basin-c1-evidence/pool-before.jpg) · [소 변경 후](river-basin-c1-evidence/pool-after.jpg) · [합류 조감](river-basin-c1-evidence/inlet-after.jpg)
- C1 낙수 가장자리를 돌아 낮은 턱을 오르면 암반 통로가 마른 방으로 꺾인다. 동굴 메시와 충돌체에 같은 형상을 쓰고 카메라 규칙에 Solid를 적용했다. 소의 양쪽에 수심을 확인한 물풀 38군락을 심고 중앙에 순환 경로가 있는 농어 11마리를 배치했다. 구매 모델은 기존 꼬리 애니메이션과 텍스처를 사용하며, 씬에서 파생 URP 재질을 연결했다. [동굴 입구](river-basin-c1-evidence/entrance-after.jpg) · [동굴 내부](river-basin-c1-evidence/chamber-after.jpg) · [수중 화면](river-basin-c1-evidence/underwater-after.jpg)
- 저작은 [C1 하상·수면·동굴](../../Tools/RiverBasinWorld/GorgeRelief/c1-swim-grotto.cs.txt), [수중 식생·재질](../../Tools/RiverBasinWorld/GorgeRelief/c1-swim-grotto-detail.cs.txt), [상류 합류](../../Tools/RiverBasinWorld/GorgeRelief/c1-inlet-join.cs.txt) 순서다. C1의 파생 TerrainData, 메시, 애니메이션, 재질은 [Production/C1SwimGrotto](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/C1SwimGrotto)에 저장했다. WorldBuilder로 지형이나 수면을 재생성한 뒤에는 이 파생 지형과 수영 판정 참조를 확인한다.

**Editor 검사 통과.** 동굴 바닥과 보행 캡슐 각각 216개, 내부 천장 135개 표본을 통과했다. 기존 C1 상류에서 합류부까지 1m 간격 116개 표본에서 수영 높이를 찾았고 인접 표본의 최대 수위 차는 0.048m였다. 물고기 경로 수중 여유 539개 표본과 순환 클립 11개를 확인했다. 카메라의 수중 광학은 소·상류·합류에서 켜지고 동굴 안에서 꺼졌으며 네 위치의 거절된 영역은 0개였다. 카메라 이름 규칙 EditMode 검사 8개가 통과했다. [검사 기록](river-basin-c1-evidence/editor-checks.txt)

**사용자 테스트 대기.** `RiverBasin4km`를 기본 TPS 캐릭터로 Play한다. 키보드·마우스 또는 게임패드를 사용한다.

| 항목 | 시작 위치와 확인할 동작 | 기대 결과 |
|---|---|---|
| C1-01 | B3 현수교 X 1622 / Z 1620 아래의 소에서 입수하고 잠수했다가 재부상한다. | 입수와 잠수 전환이 이어지고 물고기와 양안 물풀이 하상이나 수면을 뚫지 않는다. |
| C1-02 | C1 낙구 X 1658 / Z 1659에서 바위를 끼고 낙수 옆을 돌아 동굴로 오르고, 방 안에서 카메라를 돌린 뒤 되돌아 나온다. | 수영에서 보행으로 바뀌고 방 안에서는 수중 색이 사라진다. 천장·벽 뒤가 드러나거나 출입이 막히지 않는다. |
| C1-03 | X 1722 / Z 1728에서 시작해 X 1808 / Z 1796 합류부까지 수면을 따라간다. | 접합에서 수영이 끊기거나 수면이 튀지 않고 B1 수역에 이어진다. |

회신 형식은 `항목 ID / 통과·실패·미수행 / 실제 결과 / 화면 또는 위치`다. 실제 입력과 TPS 시야, 폭포·동굴의 미술 인수는 이 단계에 남아 있다.

## B1 석교 양쪽 수면

기존 수면 검사에서 빠졌던 WorldBuilder 수면 두 조각을 확인했다. 석교 수면의 양 끝 중심은 본류보다 하류 0.08m, 상류 0.31m 높았다. 원본 횡단면 6개를 따라 하나의 시각 메시를 만들고 양쪽 끝의 정점 높이를 본류 삼각형에 맞췄다. 원래의 수영 삼각형 11개와 물리 수계 참조를 유지하고, 카메라 수중 체적과 화면에 그리는 메시의 역할을 분리했다. [저작 원본](../../Tools/RiverBasinWorld/Rebuild/bridge-water-join.cs.txt) · [같은 카메라에서 본 양쪽 접합부](river-basin-water-evidence/b1-bridge-joins.jpg)

수면을 연결한 뒤 남은 직선은 강바닥 재질 급변과 지형 높이 턱에서 생겼다. 양쪽 접합부 주변에서만 강을 따라 도색과 높이를 보간했다. 높이 표본 3,781개와 도색 표본 431개를 처리했고 두 지형 원본을 적용 전에 백업했다. 최대 높이 보정량은 상류 1.270m, 하류 0.730m였다. [부분 보정 원본](../../Tools/RiverBasinWorld/Rebuild/bridge-riverbed-join.cs.txt)

본류와 석교 메시가 함께 덮는 지점 170곳의 수위를 대조했다. 최대 높이 차이는 하류 90곳에서 2.7mm, 상류 80곳에서 8.0mm였다.

지형 보정 뒤 공유 경계 513점에서 높이 차이 0m를 확인했다. 상류 중앙의 3m 구간 높이 차이는 약 1.14m에서 0.44m로 줄었다. 같은 카메라로 양쪽을 비교하고 낮은 시점에서도 하류를 확인했다. 수영 높이장 삼각형 11개와 물리 수계 연결을 확인했다. 실제 플레이에서 양쪽 접합부를 헤엄쳐 통과하는 검수는 사용자 테스트 대기다.

## 4km 수면 이음매

강·호수의 수영 허용 상자가 야외 수면의 그림까지 잘랐고, 연결 타일은 서로 다른 광학 경로에서 물빛과 반사를 계산했다. 같은 수역 프로필로 시각 전용 메시를 등록하고, 수면에서 보이는 하상까지 광학 거리를 계산한다. 수중 카메라의 체적 제한과 수영 높이장은 기존 설정을 사용한다. 저장 씬의 본류 타일 35개, 수영 표면 32개, 수역 연결 62개(시각 전용 30개)의 참조를 검사했다. [재연결 절차](../../Tools/RiverBasinWorld/Rebuild/connect-visible-water.cs.txt)

현재 지형과 수면 삼각형을 1m 격자로 대조해 33개 원본 메시 가장자리의 빈칸 4,258개를 권역별 메시 4장으로 이었다. 낙구·관개 시설의 경계, 다른 수위로 이어지거나 48m 안에서 둑을 찾지 못하는 연결 구역은 자동 확장에서 제외했다. 북부 2단, B3 4단, 세계수 폭포의 재질 3종에 상류·측면·착수부 전이를 적용했다. [격자 검사와 메시 생성](../../Tools/RiverBasinWorld/Rebuild/shoreline-gaps.cs.txt)

Unity 편집 카메라를 활성 수면 60곳에 놓고 렌더 자료를 검사했다. 누락 0건, 예산 탈락 0건, 해당 구도에서 동시 등록 최대 8개였다. 메시 좌표 240건과 폭포 재질 연결 7/7을 확인했다. B3 유입부와 낙구, 북부 폭포는 같은 카메라로 수정 전후를 비교했다. 세계수 강 합류부도 위와 낮은 시점에서 확인했다. [수정 전후 화면](river-basin-water-evidence/shore-joins.jpg) · [세계수 강 합류부](river-basin-water-evidence/world-tree-confluence.jpg)

수면·수중 GPU 계약을 포함한 EditMode 회귀 검사 35개 통과. 직접 플레이에서 수영하며 접합부를 통과할 때의 연속성과 프레임 성능은 사용자 테스트 대기다. 폭포 공용 셰이더와 북부 폭포 재질은 저장소의 기존 Git 제외 경로인 `Assets/10.Datas/World/`에 있다.

## 플레이마다 달라지는 구름 배치

RiverBasin4km에서 플레이를 시작할 때 구름 군락 한 주기 안에서 수평 시작점을 뽑는다. 같은 플레이에서 씬에 다시 들어오면 같은 시작점을 쓴다. [하늘 렌더링 코드](../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.Sky.cs)

저장 씬의 설정과 DaySky_Clear 재질 참조, 24km 적운 군락 좌표까지 연결을 확인했다. Assembly-CSharp 보조 컴파일 오류 0개, 경고 68개. Unity MCP 연결이 테스트 요청 중 끊겨 EditMode 결과는 미확인이다. 같은 시작 지점에서 Play를 두 번 시작해 같은 방향의 구름 윤곽을 비교하는 화면 검수는 사용자 테스트 대기다.

### 시계 배속과 구름 이동

**BUG-RIVER-BASIN-SKY-01 · S3 · 구현 반영.** 제보는 “치트로 시간 배속해놓고 보는데 구름이 안움직여”다. RiverBasin4km 플레이에서 개발 치트의 시계 배속을 올렸을 때 관찰했다. 정확한 배속, 재현 빈도, 마지막 정상 시점, 캐릭터·무기·저장 슬롯·입력 장치는 미확인이다. 기대 동작은 시계 배속에 따라 구름 이동도 빨라지는 것이다.

4km 씬의 기본 하늘 프로필이 비어 있어 구름 위상에 세계 시각을 적용하는 경로가 건너뛰어졌다. 기존 [Sky_RiverBasin 프로필](../../Assets/10.Datas/World/Sky/Sky_RiverBasin.asset)을 [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 연결했다. 열린 Unity에서 저장 씬을 다시 읽어 프로필 참조, DaySky_Clear 재질의 구름 시계 속성, 구름 이동 배율 1, 시작 배치 무작위 활성화를 확인했다.

**사용자 테스트 대기.** 4km 맵에서 맑은 낮에 한 방향을 고정해서 본다. 개발 치트의 시간 탭에서 x1과 x60을 바꿔 같은 구름 윤곽이 지형 실루엣에 대해 얼마나 빨리 이동하는지 비교한다. 정지를 누르면 구름의 위치도 멈춰야 한다. 시계만 빨라지거나 정지 중에도 구름이 흐르면 배속과 HUD 시각을 함께 기록한다.

## 4km 수영과 수중 시점 검토

2026-11-29 저장 프리뷰에서 수영 표면 32개와 수중 프로필 연결 32개를 일대일로 대조하고 소유 오브젝트와 파문 설정 참조를 확인했다. B1은 기존 삼각형 체적을 사용한다. 추가한 야외 수역은 화면에서 가장 가까운 수면 교차점과 카메라 위치로 물속 거리를 추정하며 수역 상자 경계에서 감쇠를 끝낸다. 카메라 수역을 우선 등록하고 수영 판정 전용 합류부에서는 중복 수면을 그리지 않는다. 여러 수면을 한 시선으로 관통하는 원경은 근사 처리다.

공용 수위에 높이 변위를 더하지 않고 입수·수영 접촉 파문을 연결했다. 공통 수영 설정의 이음매 유예는 0.12초다. 수면을 찾지 못해도 잠시 마지막 수위를 유지하며 지면과 폭포 낙하 판정은 즉시 처리한다.

저장 씬의 참조 검사 32/32, 최종 Editor C# 보조 빌드 오류 0개·경고 71개. 야외 수역 경계에서 광학 길이를 검사하는 GPU 회귀 사례 2개를 추가했다. 열린 Unity의 외부 변경 Reload 확인에서 대기 중이라 Test Runner와 GPU 실행 결과는 미확인이다.

사용자 테스트 대기. B1과 남부 호수에서 카메라만 잠그기, 캐릭터만 잠그기, 수중에서 수평 보기와 수면 올려다보기를 비교한다. 호수 타일 경계를 헤엄칠 때 상태 이탈·재진입과 이동 파문을 확인한다.

- 설계 정본: [정규 월드 제작 설계](../../Assets/docs/design/world-art/open-world/REGULAR_WORLD_PRODUCTION_DESIGN.html) (좌표·치수·예산은 블록아웃에서 조정할 시작값이며 구현 완료 수치가 아니다)
- 저작 지침: [오픈월드 맵](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md), [지형·물 교훈](../../Assets/docs/guide/TERRAIN_WATER_ART_LESSONS.md)
- 저작 원본·기록 스크립트: [Tools/RiverBasinWorld/README.html](../../Tools/RiverBasinWorld/README.html)
- 분야 위키: [월드와 아트](../wiki/world-art.md) (표의 「강 유역 월드」 행)
- 현재 판정은 **성마을 북동 문루 프리뷰 저장 · 사용자 미술 확인 대기 · P5 정규 등록 미제작**이다.

## 4km 지역별 날씨

**구현 반영.** 빌드 설정의 RiverBasin4km에 적용했다. 기존 일일 시간표는 10:00~11:30에 강수가 가장 강하고 12:00에 그친다. 지형 저작 좌표의 설산 남쪽 경계와 사막 서쪽 경계를 사용해 비를 눈과 모래바람으로 바꾼다. 사막에서는 카메라 근처의 먼지 입자가 바람을 타고 흐르며 툰 안개가 짙어진다. 지역이 바뀌면 이전 입자를 걷고, 비가 끊기면 예약된 천둥과 재생 중인 소리를 종료한다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#지역별-날씨) · [시간표와 경계](../../Assets/10.Datas/Environment/TerrainTreePromotion/RiverBasin4km_Weather.json) · [지형 저작 원본](../../Tools/RiverBasinWorld/Rebuild/marked-biomes.cs.txt)

**검증.** 저장된 씬의 빌드 설정, 시간표 GUID, 비·눈·먼지·천둥 프리팹 연결, 지붕 레이어, 먼지 방출량, 지형 저작 경계를 대조했다. Unity가 생성한 Editor 컴파일 인자로 Roslyn 보조 컴파일을 실행해 런타임·Editor·콘텐츠 테스트 어셈블리 3개 모두 오류 0건을 확인했다. 실제 시간표 계산 코드의 독립 실행에서 세 지역, 경계 양쪽, 12:00 종료, 날짜 순환을 포함한 8/8이 통과했다. 열린 Editor의 Play 세션을 유지해 정상 리로드와 EditMode 테스트 실행은 미수행이다.

**사용자 테스트 대기.** RiverBasin4km Editor Play의 TPS 탐험 상태에서 게임 시간을 10:30으로 맞춘다. 먼저 날씨 미리보기를 끈 상태에서 확인한다. 반복할 때는 툴 런처의 날씨 미리보기에서 ‘뇌우’를 선택하고, 마치면 ‘시간표로 복귀’를 누른다. X/Z는 원본 지도 좌표이며 해당 지면으로 이동한다.

| 항목 | 확인 절차와 기대 결과 |
|---|---|
| RBW01 | 중앙 분지 X 1620 / Z 2230의 야외에서 비가 내리고 원거리 번개 뒤 천둥이 들린다. |
| RBW02 | 북부 설산 X 3350 / Z 3650에서 눈이 내린다. 비와 천둥이 없어야 한다. |
| RBW03 | 사막 X 3724 / Z 1680에서 모래가 옆으로 흐르고 길이 읽힌다. 비·눈·천둥이 없어야 한다. |
| RBW04 | 강수 시간에 X 3130 / Z 1620 부근의 사막 경계를 양방향으로 넘는다. 플레이어 위치에서 비와 모래바람이 전환되고, 사막에 들어간 뒤 이전 번개의 천둥이 들리지 않아야 한다. |
| RBW05 | 눈·비·모래바람이 나오는 곳에서 지붕 안팎을 오가고 12:00까지 시간을 진행한다. 지붕 아래에서는 입자가 멎고, 12:00에는 새 강수와 천둥이 멎어야 한다. |

회신은 `항목 ID / 통과·실패·미수행 / 실제 증상 / 화면·영상 또는 Console` 형식을 사용한다.

## 4km 건물 표면 날씨

**구현 반영.** 중앙 성채 기와 128슬롯에 젖음과 가까운 빗방울 자국을, 동부 사막 흙집·외부 석재 181슬롯에 모래 퇴적을, 설산 성채 지붕 85슬롯에 가변 적설을 연결했다. 원본 재질을 복제해 적용했다. 눈과 모래는 지역 날씨가 끝나는 12:00 이후에도 남으며 시간표에 따라 18:00까지 줄어든다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#건물-표면-날씨) · [재질](../../Assets/11.Material/LivingWorld/Environment/BuildingWeather) · [시간표](../../Assets/10.Datas/Environment/TerrainTreePromotion/RiverBasin4km_Weather.json)

**검증.** 저장 씬·프리팹의 394슬롯과 복제 재질 8개의 연결을 대조했다. Unity Editor 인자로 실행한 Roslyn 보조 컴파일은 런타임과 콘텐츠 테스트 어셈블리에서 오류 0건이었다. 실제 시간표 코드의 퇴적 시각 검사 7/7이 통과했다. 독립 D3D11 픽셀 셰이더 검사에서 기존 눈·가변 눈·비·모래 경로 4종을 컴파일했다. 비와 모래 계산은 추가 텍스처 샘플이 0회이고, 가변 눈은 기존 눈의 1회를 재사용한다. Editor Play 세션을 유지해 Unity import·EditMode 실행·게임 카메라·GPU 시간 측정은 미수행이다.

**Windows 빌드 지붕 오류 수정 반영.** 설산 성채 지붕·성벽과 중앙 성채 기와가 분홍색으로 보이는 증상이 보고됐다. 2026-11-29 Windows 빌드의 BuildReport와 직렬화된 셰이더에서 공용 셰이더·날씨 복제 재질 8개·비/눈/모래 픽셀 변형의 포함을 확인했다. 해당 빌드의 공용 셰이더는 그림자와 깊이 등 보조 패스를 URP Lit에 대한 참조로 저장했다. 공용 셰이더에 보조 패스 6개를 직접 선언하고, 날씨 셰이더를 사용할 수 없는 경우 URP Lit으로 대체하도록 설정했다. 열린 Unity Editor에서 임포트 메시지 0건, Forward+·DBuffer와 DOTS 인스턴싱을 포함한 D3D11 컴파일 표본 38/38 통과를 확인했다. 런타임에서 분홍색을 유발한 정확한 지점은 미확정이다. 새 Player 빌드와 실행은 미수행이다. [공용 셰이더](../../Assets/06.Shaders/Environment/SettledSnowLit.shader)

**사용자 테스트 대기.** Unity가 새 변경을 불러온 후 RiverBasin4km에서 평소 조명과 TPS 카메라로 확인한다.

| 항목 | 확인 절차와 기대 결과 |
|---|---|
| RBW06 | 10:30~11:30에 중앙 성채의 적색·옥색 기와를 가까이 본다. 지붕이 젖고 빗방울 자국이 짧게 퍼져야 한다. 멀어지면 물기만 남는다. |
| RBW07 | 10:00와 12:00에 설산 성채 지붕을 같은 구도에서 본다. 기존 적설보다 눈의 면적이 넓어지고, 18:00에 기본 적설로 돌아와야 한다. |
| RBW08 | 11:30~12:00에 사막 흙집과 외부 계단을 본다. 지붕과 계단 디딤면에 모래가 쌓이고 수직 벽은 바탕이 읽혀야 한다. |
| RBW09 | 새 Windows Development Player에서 설산 성채를 활공 시점과 지상에서 보고 중앙 성채 문루에 접근한다. 지붕·성벽·기와의 분홍색이 사라지고 RBW06~08의 날씨 반응도 보여야 한다. |

회신은 `항목 ID / 통과·실패·미수행 / 실제 증상 / 화면·영상 또는 Console` 형식을 사용한다.

## 4km 빗줄기 사각 테두리

**BUG-RB-RAIN-01 · S3.** 사용자 제보 “버그처럼 보여 개선해줘.” RiverBasin4km 플레이 화면에서 반투명 사각형 안에 빗줄기가 보인다. 기대 결과는 빗줄기의 가장자리가 배경에 자연스럽게 섞이는 것이다. 발생 빈도·회귀 여부·캐릭터·무기·저장 슬롯·입력 장치는 모름.

**구현 반영.** 씬이 사용하는 공용 비 재질에 밝기 기반 투명도를 켰다. Cartoon FX Remaster의 빗줄기 텍스처는 검은 가장자리에도 알파가 1이라, 기존 설정에서는 그 부분이 어두운 사각 띠로 합성됐다. 이제 밝은 빗줄기만 남고 양 끝은 배경에 부드럽게 섞인다. 같은 재질을 참조하는 환경 프리팹에도 적용된다. [비 재질](../../Assets/11.Material/LivingWorld/Environment/Rain.mat)

**Unity 고정 렌더 검증.** 실제 프리팹의 파티클 렌더러로 동일한 입자 12개를 비교했다. 배경보다 어두워진 픽셀은 9,486개에서 0개로 줄었고, 수정 후 밝은 빗줄기 픽셀은 6,374개였다. 셰이더 오류는 없었다. 캡처는 `output/WeatherSky/RiverBasinRainComparison/`에 있다.

**사용자 테스트 대기.** BUG-RB-RAIN-01은 RiverBasin4km 강수 중 야외에서 카메라를 하늘과 나무 쪽으로 돌리며 확인한다. 밝은 하늘과 어두운 수관 앞에서 빗줄기가 보이고, 움직일 때도 사각 테두리나 판 모양 잔상이 없어야 한다. 증상이 남으면 같은 시점의 화면을 첨부한다.

## 중앙 성채 도로와 가판대 배치

**2026-11-28 프리뷰 저장.** 내성 동쪽에서 끊기던 포석을 북동 문루 방향으로 이었다. 중성·외성 순환로와 골목의 T자 접합은 폭이 서서히 바뀌고 포석·자갈·잔디가 섞이도록 다듬었다. 지형을 따라가는 새 표면을 별도 에셋으로 저장했다. 기존 성문·계단 연결, 지형 높이와 밭이랑을 보존했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [도로 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinCitadelStreetFinish.asset) · [도로 제작 스크립트](../../Tools/RiverBasinWorld/Rebuild/central-citadel-streets.cs.txt)

가판대 22곳과 농막 9곳의 열린 면을 가까운 길과 사람이 서는 쪽으로 돌렸다. 순환로와 점포 출입구 앞에 놓이던 가판대는 옆으로 비켜 두었다. 지형 높이에 맞춰 돌기단과 충돌면을 연장하고 입구에 석재 경사로를 연결했다. 19곳에는 새 노면 연결을 만들었고 11곳은 기존 길에 연결했다. 1곳은 입구 앞만 마감했다. [진입부 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinCitadelFrontages.asset) · [진입부 제작 스크립트](../../Tools/RiverBasinWorld/Rebuild/central-citadel-frontages.cs.txt) · [개별 위치·방향](river-basin-citadel-streets-evidence/frontage-plan.txt)

| 구도 | 변경 전 | 저장본 |
|---|---|---|
| 북동 문루에서 본채 북쪽 계단 | [전](river-basin-citadel-streets-evidence/before-0.jpg) | [후](river-basin-citadel-streets-evidence/after-0.jpg) |
| 남쪽 장터와 중성 순환로 | [전](river-basin-citadel-streets-evidence/before-1.jpg) | [후](river-basin-citadel-streets-evidence/after-1.jpg) |
| 동남쪽 농막과 경사 기단 | [전](river-basin-citadel-streets-evidence/before-2.jpg) | [후](river-basin-citadel-streets-evidence/after-2.jpg) |
| 순환로 옆 가판대와 점포 입구 | [전](river-basin-citadel-streets-evidence/before-3.jpg) | [후](river-basin-citadel-streets-evidence/after-3.jpg) |

**Unity 저장본 검사 통과.** 저장 후 씬을 다시 열어 북동 연결부 전폭 441개 지점, 진입부 바닥·캡슐 1,725개 지점, 기단 모서리 접지 124곳에서 위반 0건을 확인했다. 북동 연결부의 표본 최대 지면 경사는 4.4°, 진입 경사로의 표본 최대 경사는 32.4°다. 검사용으로 만든 임시 NavMesh에서 31곳의 왕복 62/62가 연결됐다. 중앙 성채의 상시 NavMesh 등록과 실제 NPC 보행 검증은 미수행이다. 전후 화면은 Editor 고정 카메라다. [저장본 검사](river-basin-citadel-streets-evidence/saved-validation.txt) · [임시 NavMesh](river-basin-citadel-streets-evidence/navmesh-probe.txt) · [북동 연결부 지상](river-basin-citadel-streets-evidence/after-5.jpg) · [농막 기단 지상](river-basin-citadel-streets-evidence/after-4.jpg)

**사용자 테스트 대기.** RiverBasin4km 프리뷰를 격리 슬롯에서 열고 평소 입력 장치로 걷는다.

| 항목 | 경로와 기대 결과 |
|---|---|
| RB-CITADEL-ROAD-01 | X2325/Z2158에서 본채 동쪽을 따라 X2323/Z2138까지 양방향으로 걷는다. 갈래를 쉽게 찾을 수 있고 포석이 문자 그대로 끊겨 보이거나 경계에서 캐릭터가 튀는 구간이 없어야 한다. |
| RB-CITADEL-STALL-01 | X2298/Z2179 가판대와 옆 점포 입구를 연달아 오간다. 길에서 가판대 열린 면이 보이고, 가판대와 점포의 출입이 서로 막히지 않아야 한다. |
| RB-CITADEL-SHED-01 | X2382/Z2058 농막과 X2326/Z2016 농막에 길에서 다가가 들어갔다 나온다. 낮은 쪽 기단 모서리 밑으로 틈이 보이거나 문턱에 걸리면 실패다. |

회신은 `항목 ID / 통과·실패·미수행 / 실제 결과 / 화면 또는 로그`로 남긴다. Player·Addressables 빌드와 정규 월드 발행은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

## 중앙 성채 실내 카메라 벽 관통

**BUG-RB-KEEP-CAM-01 · S3.** 제보 원문은 “River Basin 4KM 맵의 중앙성채 내부 건물에서 카메라가 벽을 통과하는 문제 수정요청.”이다. `RiverBasin4km`의 본채 중층 계단참에서 창호 쪽으로 시점을 돌리면 외벽이 화면을 채우고 캐릭터가 가려진다. 실행 중이던 씬에서 해당 카메라 방향을 확인했다. 반복 빈도, 회귀 시점, 저장 슬롯, 입력 장치는 미상이다.

**구현 반영.** 중층 재현 방향에서 스피어캐스트가 상층 외벽 `KeepAccessSpandrels`에 4.143m 지점으로 적중했다. 런타임 페이드 분류기가 그 외벽을 충돌에서 제외해 6m 요청 거리가 그대로 허용됐다. 상층 외벽, 본채 전각 외벽, 성채 실내 건물 키트의 구조체를 `Solid`로 지정했다. 농막에는 열린 지붕 구조의 기존 자동 분류가 적용된다. [카메라 이름 규칙](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset) · [카메라 가림 지침](../../Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md)

**자동 검사 통과.** `CameraOccluderNameRulesTests` EditMode 8/8. 저장된 프리뷰 씬과 수정 에셋을 Unity에서 로드해 재현 방향의 허용 거리가 3.993m로 줄어든 것을 확인했다. 본채 상층 세 층에서 네 방향 벽 차단 12/12, 남북 출입문 중심 카메라 경로 각 3m, 실내 건물 9종의 구조 콜라이더 1,552/1,552의 `Solid` 판정을 확인했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

**사용자 테스트 대기 (RB-KEEP-CAM-01).** `RiverBasin4km`를 Editor Play에서 테스트 슬롯과 평소 입력 장치로 연다. 본채 중층 계단참(X 2295.7 / Z 2118.2)에서 창호 방향으로 카메라를 돌리고, 벽 모서리를 따라 빠르게 회전하며 계단을 오르내린다. 카메라가 벽 앞에서 당겨지고 실내가 보이는지, 계단·출입구를 지날 때 시점이 튀거나 멈추지 않는지 확인한다. 결과는 `RB-KEEP-CAM-01 / 통과·실패·미수행 / 위치·입력 장치·증상 / 화면 또는 로그`로 기록한다. [월드와 아트 위키](../wiki/world-art.md)

## 중앙 본채 상층 천장과 전망실

**전망실 지도대 후속 작업.** 지도대 외형을 재제작하고 조사 시 RiverBasin4km 전체 지도를 공개하도록 연결했다. [적용 화면과 검증](river-basin-lookout-map.md)

**사용자 사진 재현과 수정.** 아래층 외벽보다 바로 위층 바닥이 좁아, 계단 근처에서 천장과 벽 사이의 열린 둘레로 하늘이 보였다. 같은 고정 카메라에서 두 층의 틈을 재현했다. Astra 기반 Blender MCP로 벽 머리까지 이어지는 목재 천장과 계단 개구 안쪽의 마감 부재를 제작하고 프리뷰에 적용했다. [접합 수정 전](river-basin-keep-upper-rooms-evidence/before-0.jpg) · [같은 구도 수정 후](river-basin-keep-upper-rooms-evidence/after-0.jpg) · [위층 접합](river-basin-keep-upper-rooms-evidence/after-1.jpg)

**상층 공간 구성.** 회랑 위 경비실에는 무기걸이와 교대조 탁자를, 다음 기록실에는 책장·책·두루마리와 기록 탁자를 두었다. 최상층은 남향 전망창에서 성마을과 들판을 내려다보고, 지도대에서 북쪽을 위로 맞춘 실제 River Basin 전역 지형을 살펴볼 수 있다. 북서쪽의 탐색 상자는 프로젝트의 기존 보물상자 상호작용과 희귀 회복약 1개를 연결했다. [경비실](river-basin-keep-upper-rooms-evidence/after-7.jpg) · [기록실](river-basin-keep-upper-rooms-evidence/after-8.jpg) · [최상층 전망](river-basin-keep-upper-rooms-evidence/after-5.jpg) · [지도대](river-basin-keep-upper-rooms-evidence/after-6.jpg)

**2026-11-28 저장본 검사.** Blender에서 외부 기와를 제외한 상층 가장자리 5,280개 방향을 검사했다. 외부로 열린 방향은 남향 전망창의 21개였다. Unity 프리뷰를 다시 열어 보행 표본 4,692개에 실패가 없었고, 두 층의 둘레 메시 264/264, 남쪽 전망 시야 5/5, 수정 메시와 재질의 누락 0개를 확인했다. 보상 상자의 고유 씬 ID, 상호작용 데이터와 수량을 확인했다. [Blender 검사](river-basin-keep-upper-rooms-evidence/blender-qa.json) · [Unity 보행 기록](river-basin-keep-upper-rooms-evidence/editor-checks.txt) · [시야와 상자 검사](river-basin-keep-upper-rooms-evidence/visual-and-reward-checks.txt)

**사용자 테스트 대기 (RB-KEEP-ROOMS-01).** RiverBasin4km 프리뷰에서 격리된 슬롯과 평소 입력 장치로 계단을 오른다. 각 방에 들르고, 경비실 및 기록실 계단 옆에서 카메라를 위로 돌려 천장 이음을 확인한다. 최상층으로 올라가 지도대를 보고 남향 창에서 바깥을 살핀 뒤 북서쪽 상자를 연다. 획득·저장 후 다시 불러왔을 때 결과는 플레이 검수 항목이다. [Blender 원본](../../Tools/RiverBasinWorld/Source/RiverBasinCentralKeepUpperRooms.blend) · [Unity 에셋과 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep/UpperRooms) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [월드와 아트 위키](../wiki/world-art.md)

## 중앙 본채 북문과 최상층 개방

**FEEL-RB-KEEP-STAIRS-01 · 사용자 테스트 대기.** “중앙성채 계단이 너무 빠듯하게 배치되어있다.” 사진의 창호와 마주 보는 두 난간을 기준으로 본채 중층·최상층 진입부를 조정했다. 프리팹에서 두 계단의 상단을 기존 바닥 끝에 고정하고 진행 방향 길이를 80%로 줄였다. 메시·난간 충돌·보행 경사면에 같은 변환을 적용했다. 저장값 기준으로 초입 평지는 각각 1.12m와 1.14m 늘었고 상단 위치 오차는 0.001m 이내다. 경사는 각각 46.49°와 47.64°다. RiverBasin4km 프리뷰에서 평소 입력 장치로 두 계단을 오르내리며 첫 단 앞에서 반대쪽 계단으로 돌아설 때 난간에 걸리는지, 창호 쪽으로 카메라를 돌릴 때 캐릭터가 가려지는지 확인한다. 아래의 과거 보행 검사는 변경 전 결과다.

**2026-11-28 프리뷰 저장.** 북쪽 계단과 본채 중심을 잇는 북문을 만들고 계단 앞 돌난간 중앙 세 칸을 제거했다. 남문과 북문 사이에 전각을 가로지르는 통로가 생겼다. 기단의 바닥·계단 표본 5,185개를 기존 모델과 대조했다. 난간이 차지했던 360개 표본이 보행면 높이로 돌아갔고 다른 4,825개의 높이는 같았다. [북문 이전](river-basin-keep-access-evidence/before-0.jpg) · [북문 이후](river-basin-keep-access-evidence/after-0.jpg) · [기단 검사](river-basin-keep-access-evidence/north-stone-landing.txt)

Astra 기반 Blender MCP 작업으로 의전 단상과 의자, 등불을 재제작해 전각 서쪽에 배치했다. 단상에는 둥근 모서리와 황동 띠, 의자에는 돌림 가공 다리·곡선 팔걸이·직물 좌판과 등판을 넣었다. 등불 네 개는 48분할 몸체에 황동 살과 이중 갓을 달았다. 의전 소품용 1254 × 1254 알베도 두 장을 내장 ImageGen으로 생성하고 Blender 원본과 Unity 재질에 연결했다. [기존 의전석](river-basin-keep-access-evidence/before-1.jpg) · [재제작 의전석](river-basin-keep-access-evidence/after-3.jpg) · [Blender 소품](river-basin-keep-access-evidence/blender-court.png) · [금사 직물](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep/Access/KeepCourtBrocade.png) · [자단](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep/Access/KeepCourtRosewood.png) · [생성 프롬프트](river-basin-keep-access-evidence/imagegen-prompts.md)

기존 회랑부터 세 계단을 이어 본채 원점보다 27.75m 높은 최상층 실내까지 올라간다. 최상층 바닥은 약 6.4 × 6.3m다. 각 층에 계단 개구와 난간을 놓고 회벽, 목재 벽판과 창호를 마감했다. 중층에서 최상층 계단으로 돌 때 여유가 나도록 양쪽 하단 난간의 시작점을 0.59m 뒤로 옮겼다. [Unity 실내 계단](river-basin-keep-access-evidence/after-4.jpg) · [Unity 최상층](river-basin-keep-access-evidence/after-5.jpg) · [Blender 계단 단면](river-basin-keep-access-evidence/blender-access-cutaway.png) · [Blender 최상층](river-basin-keep-access-evidence/blender-crown-interior.png)

**최종 저장본 검사 통과.** Blender에서 원본을 다시 열어 내벽 420개 표본과 계단·입구 경로 8개를 확인했다. Unity 프리뷰를 다시 열어 정문과 북문, 외부 북쪽 계단, 내부 네 계단과 각 층 도착부의 바닥·캡슐 표본 3,252개에서 실패 0개를 확인했다. 모든 층의 카메라 지붕 표본 5/5가 통과했다. 새 계단 디딤판 아래 연속 경사 충돌의 기울기는 27.54°, 40.13°, 41.26°로 배치된 플레이어 KCC의 안정 경사 한도 60° 이내다. [Blender 검사](river-basin-keep-access-evidence/blender-qa.json) · [Unity 검사](river-basin-keep-access-evidence/editor-checks.txt) · [계단 충돌](river-basin-keep-access-evidence/stair-collision.txt)

**사용자 테스트 대기.** RiverBasin4km 프리뷰를 격리 슬롯으로 Editor Play에서 열고 평소 입력 장치로 확인한다. RB-KEEP-ENTER-02는 북쪽 돌계단 시작 X 2300 / Z 2142에서 북문과 남문을 오간다. RB-KEEP-CLIMB-01은 전각 오른쪽 계단부터 최상층까지 오르내리고 중층 회전부와 계단 아래에서 시점을 돌려 본다. 문턱에 걸리거나 카메라가 벽을 넘는 경우 항목 ID와 위치, 화면을 기록한다. Player·Addressables 빌드와 정규 월드 발행은 미수행이다. [Blender 원본](../../Tools/RiverBasinWorld/Source/RiverBasinCentralKeepAccess.blend) · [Unity 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep/Access/RiverBasinCentralKeepOpenTiers.prefab) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [월드와 아트 위키](../wiki/world-art.md)

## 중앙 본채 재건축과 실내 개방

**2026-11-28 프리뷰 저장.** 남쪽 돌계단 위에서 막혀 있던 중앙 본채를 재건축했다. Blender에서 청록 기와지붕 네 겹, 금빛 지붕 장식, 붉은 기둥과 격자 창호를 만들었다. 폭 약 4m의 열린 남문으로 약 18 × 17m 전각에 들어가고, 오른쪽 계단으로 높이 4m의 상층 회랑에 올라간다. 전각 안에는 등불, 나무 들보, 단상과 좌석을 배치했다. [Blender 원본](../../Tools/RiverBasinWorld/Source/RiverBasinCentralKeep.blend) · [Blender 외관](river-basin-central-keep-evidence/blender-model.jpg) · [Unity 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep/RiverBasinCentralKeep.prefab) · [FBX·재질·meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

기존 돌기단·남북 계단에 맞춰 새 본채를 연결했다. 문등 두 개는 기존 시간대 연동과 발광 참조를 사용하며 새 문기둥으로 옮겼다. 원래 본채 메시와 이전 지붕 장식 에셋은 프로젝트에 보존했다. 실내 이동 범위는 전각과 상층 회랑이다. [이전 외관](river-basin-central-keep-evidence/before-0.jpg) · [재건 외관](river-basin-central-keep-evidence/after-0.jpg) · [정문](river-basin-central-keep-evidence/after-1.jpg) · [실내 전각](river-basin-central-keep-evidence/after-2.jpg) · [상층 회랑](river-basin-central-keep-evidence/after-3.jpg)

**Unity 저장본 검사 통과.** 기존 정문 중심선에서 벽 충돌을 재현했다. 변경본은 정문과 전각 665개, 내부 계단 243개, 상층 회랑 452개의 보행 표본에서 바닥 누락과 캡슐 겹침이 각각 0개였다. 입구 전후 바닥 높이차는 3.5cm, 회랑 난간 차단 30/30, 카메라 실내 판정용 상향 레이 4/4였다. Unity에서 1m 단위와 원점, UV 및 재질 참조를 확인했다. Editor 고정 화면에는 GPU Resident Drawer의 이전 메시 잔상이 생겨 캡처 중에만 렌더 파이프라인 임시 복제본을 사용했다. 원래 프로젝트 설정으로 복귀했다. [기존 문 충돌](river-basin-central-keep-evidence/baseline-door.txt) · [검사 로그](river-basin-central-keep-evidence/editor-checks.txt)

**사용자 테스트 대기 (RB-KEEP-ENTER-01).** RiverBasin4km 프리뷰를 격리 테스트 슬롯으로 Editor Play에서 연다. 장터 쪽 X 2300 / Z 2090의 남쪽 돌계단에서 출발해 정문을 통과한다. 전각 오른쪽 X 2306 / Z 2112의 계단을 올라 회랑을 끝까지 걸은 뒤 같은 경로로 돌아온다. 문턱의 걸림, 계단의 발 위치, 회랑에서 시점을 돌릴 때의 카메라와 조명을 확인한다. 결과는 항목 ID, 입력 장치, 발생 위치와 화면을 함께 남긴다. Player·Addressables 빌드와 정규 월드 발행은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

## 중앙 성채 삼중 성곽 건축 재제작

**2026-11-28 프리뷰 저장.** 중앙 도시의 건축 66채를 외성·중성·내성으로 나눠 저작했다. 기존 건물의 출입구와 실내 구조를 기준으로 지붕과 외장을 다시 만들고 같은 필지에 연결했다. 새 건물 그래픽은 기존 아틀라스를 쓰며 세 구역의 파생 FBX와 전용 재질에 저장했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [Unity 에셋과 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralDistricts) · [Blender 원본](../../Tools/RiverBasinWorld/Source/RiverBasinCentralDistricts.blend) · [Blender 저작 모델 비교](river-basin-central-districts-evidence/blender-models.jpg)

| 구역 | 적용 | 형태 |
|---|---:|---|
| 외성 | 30채 | 낮은 처마와 소박한 목재 덧창으로 농가와 민가를 구성했다. 기존 탐색용 기와집 한 채도 같은 색조로 맞췄다. |
| 중성 | 24채 | 청록 기와, 높은 용마루와 채색 처마받침으로 상점·여관·공방을 구분했다. |
| 내성 | 12채 | 건물 9채와 정자 2채에 겹지붕을 올렸다. 중앙 본채의 지붕 색조를 맞추고 꼭대기에 금빛 장식을 달았다. |

**Blender와 Unity 검사.** Blender에서 FBX 메시 50개의 UV와 면적을 확인했다. 단위는 미터이며 Unity에서 임포트 스케일 1과 모델 회전 0°를 확인했다. 프리뷰를 다시 열어 건물 62채의 지붕과 외장 메시 153개에 누락 참조가 없음을 확인했다. 같은 62채의 콜라이더 ID와 바운드 2,074개가 변경 전후 일치했다. 건물 중앙의 상향 지붕 광선 62/62와 정자 2/2가 맞았다. 전용 기와집과 본채는 렌더 메시를 파생시키고 기존 물리 메시를 사용한다. 표준 건물만 집계한 지붕 꼭대기 평균은 외성 4.52m, 중성 6.12m, 내성 6.99m다. [검사 원본](river-basin-central-districts-evidence/editor-checks.txt) · [위치와 변경 높이](river-basin-central-districts-evidence/placements.txt)

**고정 카메라 확인.** 같은 위치에서 세 구역을 전후 비교했다. 광원과 지형 배치가 포함된 저장본 화면에서 가옥의 지붕 단계와 정자의 상부 처마 접합을 확인했다. [변경 전 조감](river-basin-central-districts-evidence/before-0.jpg) · [변경 후 조감](river-basin-central-districts-evidence/after-0.jpg) · [외성 민가](river-basin-central-districts-evidence/detail-1.jpg) · [중성 여관 처마](river-basin-central-districts-evidence/after-2.jpg) · [내성 정자](river-basin-central-districts-evidence/after-3.jpg)

**사용자 테스트 대기 (RB-TOWN-06).** RiverBasin4km 프리뷰를 Editor Play로 열고 평소 쓰는 입력 장치로 북쪽 외성 농가에서 중성 여관을 거쳐 내성 정자와 본채까지 걸어간다. 민가와 여관의 문턱을 왕복하고 처마 밑과 정자에서 카메라를 돌린다. 이동 중 외성·중성·내성의 차이가 읽히는지, 문턱에서 걸리거나 카메라가 지붕을 통과하는지 확인한다. 결과는 항목 ID, 입력 장치, 위치, 증상과 화면을 함께 남긴다. 런타임 성능 측정과 정규 월드 발행은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

## 중앙 성채 실내 확장과 외성 농막

사용자 제보의 작업대와 붉은 판재는 중앙 성채의 `RowWorkshops` 계열이고, 짚지붕 농막은 외성 농경지의 `PF_Shed_Crops`에 포함되어 있었다. `RiverBasin4km`에서 건물 62채를 사용하는 실내 키트 9종을 보강했고, 먼저 제작한 외성 기와집 한 채도 깊이를 10% 늘렸다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [파생 메시와 농막 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StonegateTown/SpacePass) · [Blender 원본](../../Tools/RiverBasinWorld/Source/StonegateTownInteriors.blend)

- 건물의 벽을 처마 안쪽에서 바깥으로 옮기고 문을 넓혔다. 낮은 민가·농가·연립 공방의 천장을 0.22m 높였다. 공방의 기둥을 벽 쪽으로 옮기고 큰 판재형 진열장을 열린 선반으로 바꿨다. 작업대와 벤치는 얕게 만들었고, 항아리와 상자는 벽 쪽 또는 가구 아래에 모았다. [연립 공방 이전](river-basin-stonegate-space-evidence/before-2.jpg) · [연립 공방 이후](river-basin-stonegate-space-evidence/after-2.jpg) · [상점 이전](river-basin-stonegate-space-evidence/before-3.jpg) · [상점 이후](river-basin-stonegate-space-evidence/after-3.jpg) · [민가 이전](river-basin-stonegate-space-evidence/before-4.jpg) · [민가 이후](river-basin-stonegate-space-evidence/after-4.jpg)
- 농막 9개를 목재 널 지붕, 기둥 받침돌, 판재 바닥으로 재제작했다. 항아리와 상자를 뒤쪽 모서리로 옮기고 갈퀴와 곡식 다발을 걸어 입구와 중앙을 비웠다. 경사에 맞춰 디딤돌 22개를 놓았다. 같은 구도의 Unity 캡처에서 바닥과 지형의 접합을 확인했다. [농막 이전](river-basin-stonegate-space-evidence/before-1.jpg) · [농막 이후](river-basin-stonegate-space-evidence/after-1.jpg)

**저장본 검사.** 기본 축척에서 반지름 0.35m, 높이 1.52m 플레이어 캡슐이 방 중앙에서 도달할 수 있는 바닥 면적을 0.125m 간격으로 비교했다. 9종 모두 약 20~55% 늘었고, 연립 공방은 18.875㎡에서 28.203㎡로 늘었다. 저장본에서 건물·가판대 출입 14,694/14,694, 초기 기와집 909/909, 농막 1,269/1,269와 찻집 계단 72/72가 통과했다. 농막의 최대 디딤 단차는 0.198m다. [검사 로그](river-basin-stonegate-space-evidence/verification.txt)

**사용자 테스트 대기.** 기존 `RB-TOWN-02` 및 `RB-TOWN-03` 동선에서 방향을 돌리거나 가구를 옆으로 돌 때 카메라와 조작의 여유가 생겼는지 확인한다. `RB-TOWN-05`는 외성 농막에서 경사진 진입로, 디딤돌, 작업 공간을 왕복한다. 입구 걸림, 카메라 관통, 화면이 어두워 소품이 읽히지 않는 증상은 항목 ID·좌표·입력 장치와 함께 남긴다.

## 중앙 성채 건물과 장터 가판대 변형

2026-11-28 `RiverBasin4km` 성마을과 삼중 성곽에서 기존 민가·상점·여관·공방·창고 62채, 가판대 34개의 위치와 원본을 조사했다. 내성 남서쪽 포석광장 (2274, 92, 2055)에서 참고 이미지의 두 가판대를 확인했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [기존 배치 조사](river-basin-stonegate-town-evidence/initial-inventory.txt)

- **저장본 반영 6개.** 사진의 두 가판대는 아마색 천 차양의 채소 가판과 기와 도자기 가판으로 교체하고 판매 면을 포석길 쪽으로 열었다. 성문 안 성마을에는 판벽 민가, 옆마루 농가, 상층으로 올라가는 찻집, 석재 화덕 공방을 한 채씩 배치했다. 여섯 기존 인스턴스는 같은 계층에서 비활성화했다. 공방 후문을 막던 기존 항아리 단은 입구 옆으로 옮겼다. [사진 구도 이전](river-basin-stonegate-town-evidence/before-0.jpg) · [사진 구도 이후](river-basin-stonegate-town-evidence/after-0.jpg)
- **제작 13종.** 팔작·맞배·편경사 지붕과 천 차양을 조합하고, 판벽·회벽과 통풍구·판매대·마루를 용도에 맞췄다. 찻집에는 목계단과 난간, 공방에는 화덕과 작업대, 창고에는 선반과 적재 공간을 넣었다. [전체 외형](river-basin-stonegate-town-evidence/asset-variants.jpg) · [Unity 프리팹과 재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StonegateTown) · [Blender 원본](../../Tools/RiverBasinWorld/Source/StonegateTown.blend)
- **전체 적용.** 사용자 승인 뒤 남은 건물 58채와 가판대 32개를 교체해 총 건물 62채, 가판대 34개를 저장했다. 기존 인스턴스 96개는 씬에서 비활성화해 원래 배치와 프리팹 참조를 보존했다. 지형 고저차가 있는 출입구에 디딤돌 65개를 맞췄고, 통행을 막은 항아리 단 3개를 옮겼다. 장터 연립 공방의 기존 시각 연동 벽등을 새 외벽에 옮겼고 기존 덧문은 비활성화했다.

**최종 저장본 검사.** 씬을 다시 열어 96개 모두 진입, 건물 62채 양방향 출입, 가판대 34개 전면 접근을 확인했다. 캡슐·지지면 14,694/14,694, 상향 천장 충돌 62/62, 메시·재질 누락 0건이다. 이 검사에서 최대 단차는 0.229m였다. 벽체 및 가판대 구조 충돌 상자 1,899개를 대조해 인접 건물·성벽과 5.6cm를 넘는 관통은 0건이었다. [저장본 검사 로그](river-basin-stonegate-town-evidence/rollout-checks.txt)

[내성 전경](river-basin-stonegate-town-evidence/rollout-inner.jpg) · [중성 장터](river-basin-stonegate-town-evidence/rollout-market.jpg) · [서쪽 진입로](river-basin-stonegate-town-evidence/rollout-west.jpg) · [상가](river-basin-stonegate-town-evidence/rollout-shops.jpg) · [가판대](river-basin-stonegate-town-evidence/rollout-stalls.jpg) · [외성 판벽 민가](river-basin-stonegate-town-evidence/rollout-farms.jpg)

**선행 검증.** 씬 플레이어의 반지름 0.35m, 높이 1.52m 캡슐을 사용했다. 대표 배치 6개와 포석 통로에서 1,404/1,404, 13종 프리팹의 기본 통로·마루·찻집 계단에서 2,019/2,019 표본이 통과했다. 당시 측정한 찻집 상층 계단의 최대 단차는 0.187m였다. [대표 배치와 프리팹 검사](river-basin-stonegate-town-evidence/editor-checks.txt)

새 외벽·천장과 보행면의 이름 분류를 등록했고 `CameraOccluderNameRulesTests` 8/8이 통과했다. [모델 크기·삼각형 수](river-basin-stonegate-town-evidence/asset-checks.txt) · [카메라 분류 에셋](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)

[동쪽 골목 이전](river-basin-stonegate-town-evidence/before-3.jpg) · [동쪽 골목 이후](river-basin-stonegate-town-evidence/after-3.jpg) · [판벽 민가 실내](river-basin-stonegate-town-evidence/inside-cottage.jpg) · [측면 마루](river-basin-stonegate-town-evidence/inside-porch.jpg) · [장터 이전](river-basin-stonegate-town-evidence/before-2.jpg) · [장터 이후](river-basin-stonegate-town-evidence/after-2.jpg) · [찻집 계단](river-basin-stonegate-town-evidence/inside-inn.jpg) · [찻집 위층](river-basin-stonegate-town-evidence/inside-inn-gallery.jpg) · [공방 이전](river-basin-stonegate-town-evidence/before-4.jpg) · [공방 이후](river-basin-stonegate-town-evidence/after-4.jpg) · [화덕](river-basin-stonegate-town-evidence/inside-forge.jpg)

**사용자 테스트 대기.** `RiverBasin4km`의 중앙 성채에서 평소 입력 장치와 테스트 슬롯으로 확인한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| RB-TOWN-01 | 내성 남서 포석길에서 양쪽 가판대로 들어갔다 나온다. 길을 향해 진열 면이 읽히고 가운데 통행이 열려 있어야 한다. |
| RB-TOWN-02 | 동쪽 골목의 판벽 민가와 옆마루 농가를 양방향으로 지나고 공방 후문을 통과한다. 문틀과 항아리 단에 걸리지 않고 실내에서 TPS 카메라를 돌릴 수 있어야 한다. |
| RB-TOWN-03 | 장터 찻집의 양쪽 출입구와 상층 계단을 왕복한다. 뒤뜰 쪽 단차와 위층 계단에서 걸림이나 카메라 관통이 없어야 한다. |
| RB-TOWN-04 | 중성 장터에서 외성 농가까지 걸으며 창고·가판대·민가에 들어간다. 건물 외형과 쓰임이 구별되고 경사지 문턱에서 걸림이 없어야 한다. |

회신 형식은 `항목 ID / 통과·실패·미수행 / 입력 장치와 시작 상태 / 실제 결과 / 화면 또는 콘솔 로그`다.

## 외성 기와집 실내 탐색

2026-11-28 중앙 성채의 `성채 삼중 성곽 / 외성 농가와 텃밭`에서 참고 이미지와 성벽 경사, 나무, 회색 진입로가 일치하는 `House_Tile_D` 한 채를 교체했다. `RiverBasin4km`에서 위치 (2183.212, 81.519, 2122.283), 회전과 배치 축척 0.543을 유지했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [원본 프리팹](../../Assets/03.Prefabs/Environment/WorldCities/StonegateEast/House_Tile_D.prefab)

기와지붕과 단청을 살리고 실내 너비 약 5.0m, 깊이 약 3.3m의 작업방을 마련했다. 회색 길에서 돌계단을 올라 열린 문으로 들어가면 작업대·선반·항아리·등화가 보인다. 반대쪽 문으로 뒤뜰에 나가거나 옆문을 통해 지붕이 덮인 마루에 갈 수 있다. 문턱과 바닥·난간은 Solid로 분류하고 외벽과 천장 충돌은 기존 `House_Tile_D` 지붕 규칙으로 연결했다. [재제작 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/House_Tile_D_Explore.prefab) · [FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/House_Tile_D_Explore.fbx) · [Blender 원본](../../Tools/RiverBasinWorld/Source/House_Tile_D_Explore.blend) · [카메라 분류 에셋](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)

**Unity Editor 검사.** 씬 플레이어의 높이 1.52m, 반지름 0.35m 캡슐로 양쪽 출입구·측면 마루·작업대 접근 동선의 909개 표본을 검사했다. 바닥 지지와 캡슐 여유 909/909, 최대 단차 0.174m, 상향 천장 충돌 본채 2.63m·마루 2.12m, 메시·재질 누락 0건이다. `CameraOccluderNameRulesTests`는 EditMode에서 8/8 통과했다. [저장본 물리 검사](river-basin-tile-house-evidence/editor-checks.txt)

[길 쪽 이전](river-basin-tile-house-evidence/before-0.jpg) · [길 쪽 이후](river-basin-tile-house-evidence/after-0.jpg) · [뒤뜰 이전](river-basin-tile-house-evidence/before-1.jpg) · [뒤뜰 이후](river-basin-tile-house-evidence/after-1.jpg) · [작업방](river-basin-tile-house-evidence/inside-0.jpg) · [측면 마루 연결](river-basin-tile-house-evidence/inside-1.jpg) · [마루에서 본 작업방](river-basin-tile-house-evidence/inside-2.jpg) · [양쪽 문 사이 통로](river-basin-tile-house-evidence/inside-3.jpg)

**사용자 테스트 대기.** Unity에서 `RiverBasin4km`의 `House_Tile_D_Explore`를 찾는다. 테스트 슬롯이나 기존 저장에 영향을 주지 않는 Editor 플레이 상태에서 평소 키보드·마우스 또는 게임패드로 이동한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| RB-HOUSE-01 | 회색 진입로에서 계단을 올라 실내 작업대까지 걸은 뒤 뒤뜰 문으로 나가고 되돌아온다. 문틀, 계단, 문턱에서 걸림이나 높이 튐이 없어야 한다. |
| RB-HOUSE-02 | 실내에서 측면 마루까지 왕복하고 양쪽 문 앞과 작업방 안에서 TPS 시점을 회전한다. 플레이어가 벽에 오래 가려지거나 카메라가 지붕을 뚫지 않아야 한다. 오류 로그는 화면 체감과 별도로 기록한다. |
| RB-HOUSE-03 | 낮과 저녁에 작업대·선반·마루를 살핀다. 출입구를 알아볼 수 있고 등화·재질이 다른 건물과 자연스럽게 어울리는지 확인한다. |

회신 형식은 `항목 ID / 통과·실패·미수행 / 입력 장치와 시작 상태 / 실제 결과 / 첨부 또는 콘솔 로그`다.

## 건축 배치 전수 조사

맵 배치 작업에 공통 검수 기준을 연결했다. 중첩, 경사면 접지와 건물 지지대, 동일 건물 반복, 도로 배치에 적용한다. 이번 반영 범위는 문서이며 씬 변경과 Unity 재검증은 미수행이다. [환경 배치 검수 기준](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md#환경-배치-검수-기준)

설산 성채의 바위와 경사 장터는 후속 제보를 받아 지역 프리팹의 배치와 포석을 추가로 보정했다. [바위 관통과 경사 장터 보정](snow-fortress.md#바위-관통과-경사-장터-보정)

**BUG-RB-BUILDING-01 · S3 · Unity Editor 재현.** 제보 원문은 “건물들이 서로 겹쳐있는 문제가 발생하고 있다.”이다. 기본 `RiverBasin4km` 씬에서 중앙 성채의 동쪽 내성 외곽과 남서쪽 가판대를 조감하면 성벽이 지붕과 기둥을 절단한다. 재현 빈도는 현재 저장본에서 동일하며 회귀 시점 및 플레이 시작 상태는 미상이다. 기대 결과는 건물과 가판대의 지붕·기둥에 구조물 관통이 없고 기존 길에서 접근할 수 있는 배치다.

### 구현 반영

64개 지형 타일에 걸쳐 가옥, 장터, 차양, 성벽, 문루, 채석장 갱구와 설산 본성 등 활성 건축 배치 689개를 조사했다. 중앙 성채 9개, 항구·사막 R4·설산 각 1개를 옮겼다. 변경 지점의 포석·창고 진입로, 함께 배치된 소품 4개와 설산 공방 석축을 맞췄다. 설산 본성에서는 창과 탑을 관통하던 성벽 끝단 2개를 비활성화하고 서쪽 인접 모듈의 끝을 0.70m 늘렸다. 동쪽에 남은 옛 석축 13면을 정리하고 진입로 상면·옹벽을 본성 바닥에 이었다. [기본 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [설산 지역 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab)

| 지점 | Unity 확인 화면 |
|---|---|
| 중앙 성채 동쪽 내성 외곽 `(2343, 90, 2143)` | [수정 전](river-basin-building-overlap-evidence/east-market-before.jpg) · [수정 후](river-basin-building-overlap-evidence/east-market-after.jpg) |
| 중앙 성채 남서쪽 가판 `(2274, 92, 2058)` | [수정 전](river-basin-building-overlap-evidence/southwest-market-before.jpg) · [수정 후](river-basin-building-overlap-evidence/southwest-market-after.jpg) |
| 중앙 성채 중성 창고 `(2260, 95, 2044)` | [수정 전](river-basin-building-overlap-evidence/warehouse-before.jpg) · [수정 후](river-basin-building-overlap-evidence/warehouse-after.jpg) |
| 항구 중앙 시장 `(2845, 11, 253)` | [수정 전](river-basin-building-overlap-evidence/harbor-before.jpg) · [수정 후](river-basin-building-overlap-evidence/harbor-after.jpg) |
| 사막 R4 호숫가 차양 `(3316, 29, 918)` | [수정 후](river-basin-building-overlap-evidence/desert-r4-after.jpg) |
| 설산 시장과 주거가의 공방·여관 `(3274, 205, 3297)` | [수정 전](river-basin-building-overlap-evidence/snow-workshop-before.jpg) · [이동한 공방과 석축](river-basin-building-overlap-evidence/snow-workshop-after.jpg) |
| 설산 본성 동·서 성벽 끝단 | [동쪽 전](river-basin-building-overlap-evidence/snow-keep-east-before.jpg) · [동쪽 후](river-basin-building-overlap-evidence/snow-keep-east-after.jpg) · [서쪽 전](river-basin-building-overlap-evidence/snow-keep-west-before.jpg) · [서쪽 후](river-basin-building-overlap-evidence/snow-keep-west-after.jpg) |
| 설산 본성 문턱 `(3304, 233, 3343)` | [수정 전](river-basin-building-overlap-evidence/snow-keep-entry-before.jpg) · [수정 후](river-basin-building-overlap-evidence/snow-keep-entry-after.jpg) |

### 검증

- **건축 배치 검사 통과.** Unity에서 저장본을 단독 재개방했다. 활성 배치 687개에서 Y 0.12m, 회전된 XZ 경계 0.08m 이상이 겹치는 후보 35쌍의 렌더 삼각형을 대조했다. 검출된 12쌍은 계단·난간, 등잔, 갱구 이음, 붕괴 제방처럼 서로 맞물리도록 저작된 접점이었다. 이 범위에서 비의도 교차는 0쌍이다. 모듈식 성벽끼리 만나는 경계 323쌍은 후보 집계에서 제외했고, 건물과 성벽이 만나는 쌍은 검사에 포함했다. [검사 결과와 재배치 좌표](river-basin-building-overlap-evidence/placement-review.txt)
- **Editor 보행 검사 통과.** 변경 구역 9개 경로, 924개 보행 캡슐 표본에서 지지면 누락과 구조물 겹침이 0이었다. 설산 본성은 문루 밖에서 홀까지, 홀에서 양쪽 방과 상층 갤러리까지 충돌체로 생성한 임시 NavMesh 4경로가 모두 연결됐다. [Editor 검사 원본](river-basin-building-overlap-evidence/editor-traversal.txt)
- **사용자 테스트 대기.** 기본 씬을 열고 평소 입력 장치로 `RB-BLD-01` 내성 동쪽·남서쪽 포석 진입, `RB-BLD-02` 항구 장터와 R4 호숫가 차양 주변, `RB-BLD-03` 설산 공방 옆 골목과 본성 문턱 왕복을 확인한다. 처마 관통, 도로 단절 또는 카메라가 구조물에 끼는 증상이 보이면 항목 ID·좌표·화면을 남긴다. Player·Addressables 빌드는 미수행이다. [월드와 아트](../wiki/world-art.md)

## 동부 사막 정착지 확장 설계

사용자 표시 지도의 네 구역을 저장된 프리뷰와 대조해 부지를 실측했다. 아래 좌표는 건축 검토 범위이며, 사용자 표시의 픽셀을 필지 경계로 해석한 값은 아니다. [사용자 표시 지도](../../Assets/docs/design/world-art/open-world/river_basin_desert_settlement_assets/user-marked-map.png) · [Unity 권역 조감](river-basin-desert-expansion-evidence/region-survey.jpg) · [인계 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_DESERT_SETTLEMENT_EXPANSION_DESIGN.md)

| 구역 | Unity 실측과 배치 판단 |
|---|---|
| 절벽 교역 마을 | 우물 시장 X3632/Z1512. 서쪽 X3498~3553/Z1534~1558 완경사와 중턱 X3553~3600/Z1489~1520, R5 동쪽 X3691~3720/Z1514~1538을 건축 후보로 잡았다. 필지 중심 경사는 약 2~18°. X3560/Z1552의 기존 절벽 충돌은 피한다. |
| 호숫가 관개 농경촌 | R4 포구 X3320/Z904. 호수 메시 Y24.04m. 기존 북쪽 수로 X3322/Z932 주변을 우선 검토한다. X3336~3362/Z977~1007의 저지 표본은 Y16.68~20.93m이며, X3360/Z952는 Y29.99m에 경사 46.6°다. 주거는 수면 위의 작은 단으로 나누고, 공급 수로는 호수와 별도 양수·저수 경로가 필요하다. |
| 해안 망루 마을 | R5 분기 X3724/Z1735, 망루 X3911/Z1796, 전망 마당 X4074/Z1762. X3888~3929/Z1811~1819 후보의 높이는 Y54.75~59.02m, 경사 1.9~14.6°. 건축 후보의 가장 동쪽 표본은 외해 마당보다 서쪽으로 145m 떨어져 있다. 외해 수면 Y0.04m. |
| 사구 발치 쉼터 | 서쪽 발치 X3797~3824/Z1359~1386은 Y59.51~61.85m, 경사 2.9~6.9°. 사구 X3870/Z1350의 Y81.12m 표본보다 약 19.6m 낮다. 기존 도로 메시까지 직선으로 약 161~186m 남아 별도 샛길이 필요하다. |

### 중심 교역 마을 블록아웃

**2026-11-27 Unity 프리뷰 저장.** `RiverBasin · 사막 물길과 해안 전망대` 아래 `절벽 교역 마을 확장 · 블록아웃`에 기존 사암 주택 키트로 서쪽 주거단 9동, 시장 서편 주거 골목 9동, 동쪽 하역 마당 6동을 배치했다. 기존 시장 주변 주택과 부속채 8동을 포함하면 32동이다. 새 건물 중심의 동서 범위는 222m다. 기존 수로의 두 텃밭 사이로 시장에 들어오는 길과 북쪽 절벽 발치의 복귀 길을 두고, R5의 동쪽에는 차양과 화물 적치부를 배치했다. 기존 R4/R5와 지형·물 데이터를 사용해 보행로 메시 네 개를 별도 에셋에 저장했다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [보행로 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinDesertSettlementBlockout.asset) · [기존 키트 제작 원본](../../Tools/RiverBasinWorld/DesertArchitecture/)

**Editor 검사.** 씬을 다시 열어 새 건물의 지붕 충돌 24/24와 필지 간 충돌을 확인했다. 기존 카메라 이름 규칙 `RB_Adobe`와 `RB_DesertStonework_`를 사용한다. 보행로 중앙과 좌우의 캡슐 1,650개에서 장애물 중첩 0건, 최대 지형 경사 22.5°다. 대상 씬의 충돌 형상으로 임시 NavMesh를 만들어 시장 진입·순환과 상단 계단·하역부까지 14/14 경로가 이어지는 것을 확인했다. 오류 재질과 누락 스크립트는 0건이다. [검사 원문](river-basin-desert-expansion-evidence/editor-check.txt)

**Unity 조감·눈높이 확인.** 조감에서 새 주거 두 동이 기존 텃밭과 겹치는 것을 확인해 남쪽 빈 필지로 옮겼다. 하역 차양과 시장 천막은 토색 건물 사이에서 방향을 구분해 준다. 새 건물의 높은 기단과 계단, 서쪽 구역의 반복되는 실루엣은 아트 패스 검토 항목이다. [기존 조감](river-basin-desert-expansion-evidence/aerial-before.jpg) · [확장 조감](river-basin-desert-expansion-evidence/aerial-after.jpg) · [시장 동쪽 진입](river-basin-desert-expansion-evidence/market-east-after.jpg) · [시장 서쪽 진입](river-basin-desert-expansion-evidence/market-west-after.jpg) · [서쪽 주거 골목](river-basin-desert-expansion-evidence/west-lane.jpg) · [하역 마당](river-basin-desert-expansion-evidence/loading-court.jpg)

**사용자 테스트 대기.** `RiverBasin4km` 프리뷰에서 X3503/Z1541 서쪽 골목 → X3634/Z1509 시장 → X3698/Z1523 하역 마당을 왕복한다. 시장에서 X3609/Z1524 계단과 북쪽 우회길을 각각 타 보고 입구의 가독성, 계단과 밭 경계의 걸림, 카메라 급당김을 확인한다. 임시 NavMesh는 Editor 검사용이며 런타임 Bake·실제 TPS 조작·독립 미술 검수는 미수행이다. 농경촌·망루 마을·사구 쉼터는 위 실측을 토대로 배치와 접속로를 설계할 단계다.

## 동부 사막 우물 교역소 재구성

사용자가 교역소 조감에서 지형과 따로 선 암봉과 비어 있는 마을 구성을 지적했다. 이전 프리뷰의 독립 아트 조건부 통과는 해당 시점 화면 검수 기록으로 남긴다. 현재 변경의 미술 수용 여부는 사용자 테스트 대기다.

우물 교역소 뒤 암봉 그룹을 프리뷰 씬에서 제거하고, 기존 절벽 에셋을 사암 재질로 연결했다. 지형 두 타일에는 절벽 뒤로 이어지는 사면을 조형했다. 상단 주거 골목과 옹벽을 놓고, 기존 주거 앞 마당과 장터에서 계단을 따라 올라갈 수 있게 했다. 장터에 돌 포장, 천 차양 세 곳과 물자 배치를 더했다. [교역소 조감](river-basin-desert-market-composition/aerial.jpg) · [시장 접근](river-basin-desert-market-composition/market-eye.jpg) · [주거단](river-basin-desert-market-composition/upper-lane.jpg)

Unity Editor에서 상·하단을 잇는 NavMesh 경로 5/5, 기존 네 길의 보행 캡슐 겹침 0/3,130, 지붕 콜라이더 13/13을 확인했다. 저장본을 다시 열어 두 타일 접합부의 추가 높이차, 원본 도색 픽셀차와 R5 길 아래 높이차가 모두 0임을 확인했다. 실제 TPS 카메라·보행 및 최종 미술 인수는 사용자 테스트 대기다. [Editor 검사](river-basin-desert-market-composition/editor-check.txt) · [NavMesh 검사](river-basin-desert-market-composition/navmesh-check.txt)

## 동부 사막 실게임 아트 마감

**2026-11-27 프리뷰 저장.** 호숫가·교역소·전망대에서 기존 반지하 흙집과 임시 밭을 교체했다. Astra와 Blender로 평지붕 주택 2종, 부속채와 사각 망루를 제작했다. 사면에는 현관 계단과 접지 기단을 맞추고, 포구에 목재 접속로와 배를 배치했다. 시장 쪽 사암 기둥은 판매대 뒤에 두고, 구매 에셋의 밀·당근·수박 274포기를 흙두둑과 두 줄의 물 수로에 연결했다. 원경 작물 정점은 근경 203,745개에서 15,042개로 줄었다. [Blender 원본과 미리보기](../../Tools/RiverBasinWorld/DesertArchitecture/) · [호숫가](river-basin-desert-finish-evidence/lake-ground.jpg) · [교역소](river-basin-desert-finish-evidence/market-approach.jpg) · [작물과 수로](river-basin-desert-finish-evidence/irrigation.jpg)

R5 망루에서 보행 가능한 절석 난간까지 오솔길을 이어 외해가 보이는 목적지를 열었다. 동쪽 경계에 사암층과 외해 수면을 연결하고 여섯 사구에 바람받이 완사면과 바람그늘 급사면을 만들었다. [망루 접근](river-basin-desert-finish-evidence/watch-approach.jpg) · [외해 조망](river-basin-desert-finish-evidence/overlook-ground.jpg) · [해안과 사구](river-basin-desert-finish-evidence/dunes.jpg)

**Editor 검사.** 호숫가·우물 마당·망루·외해 조망로에서 보행 캡슐 겹침 0/3,130, 최대 표본 경사 18.5°, NavMesh 경로 7/7을 확인했다. 새 주택과 망루의 지붕 콜라이더 10/10, 활성 구형 흙집 0, 오류 재질과 누락 스크립트 0, 사구 경계 높이 및 원래 지형 도색 차이 0이다. [Unity 검사](river-basin-desert-finish-evidence/editor-check.txt) · [NavMesh 검사](river-basin-desert-finish-evidence/navmesh-check.txt)

**카메라 규칙과 독립 아트 검수.** 카메라 가림 이름 규칙 EditMode 8/8 통과. 작업에 참여하지 않은 아트 디자이너가 기존·중간·최종 Unity 화면을 비교해 프리뷰 화면을 조건부 통과로 판정했다. 초기 지적이었던 원경 수면의 사선 공백과 난간 전층의 밝은 틈을 보정하고 재검수했다. 호숫가의 높은 계단과 기단, 수로의 직선 단면, 난간 상부 일부 밝은 줄눈은 인수 확인 항목으로 기록했다. [최종 해안](river-basin-desert-finish-evidence/coast.jpg) · [최종 전망 마당](river-basin-desert-finish-evidence/overlook-ground.jpg)

**사용자 테스트 대기.** `RiverBasin4km` 프리뷰에서 기존 플레이 진입 방식과 사용 중인 장치로 다음 세 구간을 확인한다. 정규 월드 발행과 Player 빌드는 미수행이다.

| 항목 | 시점과 경로 | 확인 및 실패 기준 |
|---|---|---|
| DS01 | R4 호숫가 X3300 Z855에서 포구를 지나 북쪽 계단 앞까지 | 목재 접속부를 왕복할 때 발이 걸리지 않고, 지면과 계단 기단의 경계가 자연스럽다. |
| DS02 | 우물 교역소 X3651 Z1489에서 천막과 우물을 지나 밭까지 | 판매대와 주 통로가 눈에 들어오고 흙두둑과 수로가 이어진다. 주택 모서리와 천막에서 카메라 진입·급당김이 없다. |
| DS03 | R5 X3724 Z1738에서 망루를 지나 X4077 Z1768 난간까지 | 바위 우회로가 이어지고 도착하면 바다가 열린다. 난간과 사구에 걸림·낙하 혼동이 없다. |

문제가 보이면 항목 ID, 발생 지점과 진행 방향, 입력 장치, 화면을 기록한다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [월드 위키](../wiki/world-art.md)

## 도로 생성 지침 연결

### R3 초지와 사막 연결 본선

**P0 기준선 · 2026-11-28.** 첨부 화면과 열린 RiverBasin4km의 Scene View 구도가 일치했다. 화면 중앙의 길은 R3 본선이며, 서쪽 호수 순환로와 동쪽 R5를 잇는다. 원본은 약 1m마다 5열로 접지한 별도 메시로, 직선 구간이 짧은 급회전으로 이어지고 사막 경사에서 멀리 보이는 노면이 끊긴다. 원본 인덱스는 모든 행을 참조한다. [첨부 구도 재현](river-basin-road-evidence/r3-baseline-scene.jpg) · [사막 쪽 탑뷰](river-basin-road-evidence/r3-baseline-top.jpg)

미국 산림청 지침에서 지형 굴곡을 따르고 절·성토를 줄이는 원칙을, Galin 외의 연구에서 경사와 곡률을 함께 평가하는 원칙을 채택한다. R3 양 끝 접속점을 고정하고 사면에서 길의 폭과 노견에 걸친 경사·장애물·접지를 검사한다. [USFS 저교통량 도로 지침](https://www.fs.usda.gov/t-d/programs/forest_mgmt/projects/lowvolroads/ch4.pdf) · [Galin 외, Procedural Generation of Roads](https://diglib.eg.org/items/0aba12a9-bdbc-43a2-982c-5d1a9a43a2ba)

**R3 프리뷰 반영 · 2026-11-28.** 급회전을 넓은 곡선으로 바꾸고, 사막 턱을 도는 세 후보 중 전체 폭의 최대 경사가 가장 낮은 선형을 선택했다. 호수 순환로 접속점 X1896/Z1992와 R5 접속점 X3376/Z2016을 유지했다. 중심선은 1,816m에서 1,742m로 짧아졌고 최소 회전 반경은 2.83m에서 25.85m로 커졌다. 다져진 노면에서 모래와 잔돌이 섞인 노견으로 이어지도록 폭과 농도를 달리했다. 표면은 0.5m 이하 간격으로 다시 접지해 사막 사면에서 보이던 단절을 줄였다. 서쪽 진입부의 기존 성채 방향 표지를 남쪽으로 2.8m 옮겨 통행 폭을 확보했다. 지형 높이와 도색, 기존 공유 재질은 유지했다. [저장 씬 조감](river-basin-road-evidence/r3-saved-scene.jpg) · [탑뷰](river-basin-road-evidence/r3-saved-top.jpg) · [초지 진입 전](river-basin-road-evidence/r3-baseline-grass.jpg) · [후](river-basin-road-evidence/r3-checknear-grass.jpg) · [Play Mode TPS](river-basin-road-evidence/r3-tps-dune.jpg)

**Unity 저장본 검사.** 노견을 포함한 45,305개 지점에서 지면 누락 및 통행 캡슐 접촉은 0건이었다. 최대 종단 20.10°, 횡단 20.12°로 작업 차단 기준 25° 이내다. 지침의 초기 권장값 18°/10°는 넘으므로 사막 오르막의 조작감은 남은 확인 항목이다. 저장 메시가 같은 입력으로 재생성한 정점·법선·색·인덱스와 일치하고, 셰이더 진단은 0건이다. 기존 NavMesh 지지점은 원본 11/49, 수정본 11/48이고, 지지된 인접 구간의 양방향 20/20 질의는 통과했다. 기존 AI 지지 공백은 남아 있다. 적용 직전 씬과 대조해 변경된 직렬화 값 네 개가 메시·재질 참조와 표지 높이·위치임을 확인했다. [회랑 계측](river-basin-road-evidence/r3-main-corridor.json) · [제작 스크립트](../../Tools/RiverBasinWorld/Rebuild/desert-r3-road.cs.txt) · [저장 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinR3Road.asset)

**RB-ROAD-04 · 사용자 테스트 대기.** RiverBasin4km 프리뷰에서 X2526/Z1916 초지 진입부부터 X3035/Z1917 모래턱과 X3276/Z1821 사막 오르막을 거쳐 R5 합류까지 왕복한다. 정면과 역방향에서 다음 굽이가 보이는지, 노견이 각지거나 깜빡이는 곳이 있는지, 경사 전이에서 캐릭터가 튀거나 미끄러지는지 확인한다. Editor Play에서 실제 캐릭터와 카메라로 사막 오르막 한 지점의 화면을 확인했다. 전체 구간 수동 왕복, 월드 전체 확장, NavMesh 재Bake와 Player·Addressables 빌드는 미수행이다. 결과는 `RB-ROAD-04 / 통과·실패·미수행 / 증상·위치 / 화면`으로 기록한다. [R3 반영 후 지도 재촬영](#4km-미니맵-재촬영과-ctrl-이동)

### R5 해안 망루 연결

**R5 분기 지형·방향 표식 · 2026-11-27 · 프리뷰 저장.** X3724/Z1738 분기 전후의 본선과 망루 보급길 첫 굽이에 저폭 절·성토를 적용했다. 본선은 넓은 노면으로 이어지고, 보급길 입구는 폭을 줄여 X3733/Z1747.6 사암 돌무더기가 갈래를 짚는다. 첫 굽이를 넘어 망루까지는 노면이 이어지며, 해안 전망 쪽으로 갈수록 옅어진다. 지형은 별도 TerrainData로 저장하고 렌더러와 TerrainCollider에 함께 연결했다. [탑뷰 전](river-basin-road-evidence/r5-fork-baseline-0.jpg) · [후](river-basin-road-evidence/r5-fork-saved-0.jpg) · [교역소 방향 전](river-basin-road-evidence/r5-fork-baseline-2.jpg) · [후](river-basin-road-evidence/r5-fork-saved-2.jpg) · [망루 방향](river-basin-road-evidence/r5-fork-saved-3.jpg)

저장본의 실제 높이 표본 911곳에서 최대 절·성토량은 0.391m였다. 작업 구간 코어 최대 횡경사는 보정 전 9.1°에서 7.2°로 낮아졌다. 저장 후 지면 레이 1,935곳과 같은 지점의 통행용 캡슐 검사에서 지면 누락과 장애물 접촉이 0건이었다. 원본 도색 가중치를 복제 타일에 명시적으로 넣고 전체 알파맵, 영향 범위 밖 높이, 원본 두 에셋 해시가 동일함을 확인했다. 기존 NavMesh 지지 표본 26곳을 확인했다. [제작 스크립트](../../Tools/RiverBasinWorld/Rebuild/r5-fork-landform.cs.txt) · [단면 계측](river-basin-road-evidence/r5-fork-applied.txt) · [저장 후 검사](river-basin-road-evidence/r5-fork-verify.txt)

**사용자 테스트 대기 · RB-ROAD-03.** 프리뷰에서 실제 플레이어로 R5 남쪽 X3724/Z1726과 북쪽 X3730/Z1754에서 각각 분기로 들어간다. 지도와 퀘스트 표식을 참고하지 않고 본선과 망루 갈래를 구분한 뒤, 돌무더기 앞에서 보급길로 들어가 X3764/Z1747 첫 굽이에서 망루가 읽히는지 확인한다. 돌아올 때도 폭 차이가 읽히고 경사 전이에서 캐릭터가 튀거나 미끄러지지 않는지 본다. 위 화면은 동일 위치의 Editor 고정 카메라다. NavMesh 재Bake와 Player·Addressables 빌드는 미수행이다.

**레퍼런스 재평가 · 2026-11-27.** 원신은 석문과 망서 객잔을 잇는 이동에서 낭떠러지 길, 습지, 멀리 보이는 거점을 이어 썼고, 수메르 사막에서는 아루 마을과 협곡·오아시스가 각각 독립된 방향 단서가 된다. 명조의 리나시타 외곽은 풍차와 물길로 열린 지형의 방향을 전하고, 라군나는 항구 수로와 도시 접근 구조로 거점 진입을 구분한다. 이 사례를 근거로 River Basin의 R5 본선, 망루 보급길, 망루 뒤 조망 오솔길에 각각 별도 가독성 기준을 정했다. 저장된 2차 표면은 본선과 갈래의 읽힘이 약해 미술 인수 보류다. 중단된 가독성 보정은 스크립트에 남았으며 씬과 생성 에셋의 저장 해시는 2차와 동일했다. [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [원신 수메르 개발자 소개](https://blog.playstation.com/?p=369917) · [원신 리월 개발자 해설](https://genshin.hoyoverse.com/en/news/detail/103681) · [명조 라군나](https://www.youtube.com/watch?v=-jaT9w0Dj1U) · [명조 리나시타 외곽](https://www.youtube.com/watch?v=yMMkg12m7pA)

**2차 마감 · 2026-11-27 · 프리뷰 반영, 미술 인수 대기.** 사용자 첨부 화면에서 잔존한 R5와 해안길의 각진 선형, 균일하고 흐린 폭을 1차 파일럿의 시각 결함으로 확정했다. R5 분기 전후 175.4m와 전망대를 지나 해안 조망 지점까지 365.7m를 다시 연결했다. R5는 바위 남쪽에서 능선을 감싸도록 옮겼고, 전망대 전후 길은 한 곡선으로 연결했다. 모래와 잔자갈의 농도, 폭과 풍화 무늬를 달리하고 분기·암석 발치·전망대 주변에 기존 East Lands 석편을 모아 배치했다. 정점 표면과 잔자갈 노멀은 전용 재질에서만 활성화했다. [1차 탑뷰](river-basin-road-evidence/after-0.jpg) · [2차 탑뷰](river-basin-road-evidence/r2-after-0.jpg) · [분기 지상](river-basin-road-evidence/r2-after-4.jpg) · [암석 지상](river-basin-road-evidence/r2-after-5.jpg) · [해안 연결](river-basin-road-evidence/r2-after-6.jpg)

노견까지 27,125점의 충돌 0건, 최소 회전 반경은 R5 14.91m·해안길 33.17m, 최대 횡경사는 16.33°·22.50°다. 기존 NavMesh에서 지지된 인접 구간 양방향 46/46가 연결됐다. R5 서쪽과 남쪽 외곽의 기존 지지점 누락 5곳은 남아 있다. Terrain 높이와 도색 원본을 유지했고, 저장 참조와 재생성 해시 일치, Undo/Redo, Editor 셰이더 진단 0건을 확인했다. [2차 Bake 스크립트](../../Tools/RiverBasinWorld/Rebuild/desert-lookout-road-r2.cs.txt) · [저장 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinLookoutRoadR2.asset) · [2차 수치와 NavMesh 공백 좌표](river-basin-road-evidence/r2-corridor.json)

`RB-ROAD-02`는 새 프리뷰 씬에서 R5 곡선 X3734/Z1765 → 분기 X3724/Z1738 → 망루 X3918/Z1783 → 해안 X4078/Z1768까지 왕복한다. 지상 화면은 고정 카메라 캡처다. 실제 TPS에서 분기 가독성, 풍화된 모래 위의 길 식별, 횡경사와 발자국을 확인하는 작업은 사용자 테스트 대기다. 월드 전체 확장과 Player·Addressables 빌드는 미수행이다.

아래는 1차 파일럿 이력이다.

**2026-11-27 지침 연결 완료.** 대상은 [RiverBasin4km 프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)이다. 병행 작업 중이므로 이번 단계는 문서 연결로 마쳤다. 기존 생성 코드·데이터 분석, 기준 화면 촬영, 도로 변경, Bake 및 Unity 검증은 미수행이다. [도로 제작·품질 검증 지침](../전달용/world_road/world_road_generation_guidelines.html) · [월드와 아트 위키](../wiki/world-art.md#정본과-지침)

**P0 기준선 · 2026-11-27.** 지침 사진의 망루와 분기를 저장 씬과 대조해 `해안 전망대 샛길`(R5 X3724/Z1738 → 해안 오솔길 X3918/Z1783)을 선정했다. 기존 [샛길 제작 스크립트](../../Tools/RiverBasinWorld/Rebuild/desert-coast-art.cs.txt)는 꺾은선 제어점을 선형 보간해 지형을 따라가는 별도 메시를 만든다. [후속 마감](../../Tools/RiverBasinWorld/Rebuild/desert-set-dressing-finish.cs.txt)은 재질과 메시 가장자리를 조정하지만 꺾은선은 그대로다. 따라서 해당 구간의 각진 방향 전환과 단색 띠는 그리드 탐색보다 저장된 선형 표면에서 직접 재현된다. 해당 512m 타일의 높이맵은 513, 알파맵은 128로 간격은 각각 1m, 약 4m다. [전체 탑뷰](river-basin-road-evidence/before-0.jpg) · [R5 합류 근접](river-basin-road-evidence/before-1.jpg) · [암석 옆 지상 구도](river-basin-road-evidence/before-2.jpg) · [망루 접근 지상 구도](river-basin-road-evidence/before-3.jpg).

**P1 선형 후보 검증.** 원래 제어점을 둥글게 처리했을 때 전체 회랑에서 암석 두 곳에 걸렸다. 제어점을 조정한 세 후보는 암석을 피했고, 그중 전체 종단 경사가 가장 낮았던 후보를 선택했다. R5 분기점은 X3724/Z1738에 유지했고, 전망대 쪽 X3918/Z1783 주변에서 후속 오솔길과 표면이 만나도록 약 5m를 겹쳤다. 0.5m 간격의 종단과 11.6m 폭을 검사했다. [파일럿 계측](river-basin-road-evidence/corridor.json)

**P2·P3 파일럿 반영.** 사막 발자국이 사용하는 인접 Terrain의 공통 알파맵 해상도를 유지하기 위해 기존 도로 셰이더에 중심선 거리, 노견 폭 변화, 가장자리 침식과 접속부 감쇠를 메시 정점 마스크로 구웠다. R5에서 갈라지는 곳과 해안 오솔길로 이어지는 곳은 폭을 좁히고 투명도를 낮춰 겹침을 줄였다. Terrain 높이와 충돌은 유지했다. [탑뷰 전](river-basin-road-evidence/before-0.jpg) · [후](river-basin-road-evidence/after-0.jpg) · [분기 근접 전](river-basin-road-evidence/before-1.jpg) · [후](river-basin-road-evidence/after-1.jpg) · [암석 구간 전](river-basin-road-evidence/before-2.jpg) · [후](river-basin-road-evidence/after-2.jpg) · [망루 접근 전](river-basin-road-evidence/before-3.jpg) · [후](river-basin-road-evidence/after-3.jpg)

**P4 파일럿 Bake·Editor 검사.** 208.5m 구간, 10,475개 회랑 표본에서 장애물 충돌은 0건, 최소 회전 반경은 17.78m였다. 최대 종단 19.01°, 횡단 22.10°는 파일럿에서 잡은 25° 차단 기준 이내이며, 지침의 Trail 시작 권장값 18°·10°는 초과한다. 특히 X3811.7/Z1760.7의 횡경사는 플레이 검증 대상으로 남긴다. 기존 NavMesh에서 R5 접근부터 해안 연결까지 체크포인트 5개와 구간 4개가 연결됐다. [회랑 JSON](river-basin-road-evidence/corridor.json) · [NavMesh 기록](river-basin-road-evidence/navmesh.txt)

같은 입력으로 생성한 메시와 저장된 메시의 SHA-256이 일치했고 Undo/Redo로 원본과 새 메시 참조가 돌아오는 것을 확인했다. 적용 전 씬과 비교했을 때 샛길 MeshFilter의 참조 한 줄이 바뀌었다. 기존 사막 TerrainData와 표면 에셋의 해시는 동일했다. [Bake 스크립트](../../Tools/RiverBasinWorld/Rebuild/desert-lookout-road.cs.txt) · [저장 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinLookoutRoad.asset)

재실행은 편집 모드의 저장된 RiverBasin4km 씬에서 스크립트 본문을 Unity MCP `execute_code`에 전달한다. 기본 `validate`는 회랑 리포트를 만들고 `apply`는 한 구간을 갱신한다. `verify`는 저장 참조와 메시 해시를 대조한다. 적용 직후 Unity Undo로 원본을 복구할 수 있다. 스크립트의 실패 복구는 이번 작업에서 새로 생성한 출력 에셋을 삭제하므로 이를 실행할 때 MCP 코드의 기본 패턴 검사 해제가 필요하다.

**사용자 테스트 대기.** 전후 지상 화면은 같은 Editor 고정 카메라에서 촬영했다. 실제 플레이어와 평소 입력 장치로 R5 분기 X3724/Z1738에서 암석 옆 X3791/Z1759와 횡경사 지점 X3812/Z1761을 지나 전망대 접속 X3918/Z1783까지 왕복한다. `RB-ROAD-01`에서 분기가 방향을 유도하는지, 암석 구간에서 막힘이나 발 미끄러짐이 있는지, 접속부에서 길이 끊기거나 발자국이 사라지는지 확인한다. 회신 형식은 `RB-ROAD-01 / 통과·실패·미수행 / 좌표와 증상 / 화면`이다.

월드 전체 확장, 지형 절·성토, 공용 Junction 도구, 타일 경계·3개 Seed 회귀, 에셋 생성 실패 주입, Player·Addressables 빌드는 미수행이다.

## 동부 사막 환경 배치

**2026-11-27 프리뷰 저장.** `RiverBasin · 사막 물길과 해안 전망대`에 R4 호숫가의 흙집·창고·샘터, 기존 사막 우물 골목을 둘러싼 야자수와 밭, R5에서 갈라지는 전망대 샛길을 넣었다. 경사가 급한 호숫가에는 소규모 정착지를 두고 기존 우물 마을을 교역 거점으로 활용했다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [호숫가](river-basin-desert-coast-evidence/lakeside.jpg) · [교역소](river-basin-desert-coast-evidence/market.jpg) · [전망대](river-basin-desert-coast-evidence/lookout.jpg)

기존 흙집·창고·우물·그늘막·망루를 재사용했다. 야자수는 Quaternius의 CC0 모델 세 종류를 Blender 5.2에서 FBX로 변환하고 Unity URP 재질에 원본 텍스처와 잎 알파 컷아웃을 연결했다. `Terrain_7_2`의 복제본에 사구 여섯 곳을 조형했다. [야자수 원본과 라이선스](https://poly.pizza/m/VYslw9DEi6) · [변환 스크립트](../../Tools/RiverBasinWorld/export-desert-palms.py) · [사구 조감](river-basin-desert-coast-evidence/dunes.jpg)

**Editor 검증.** 샛길 207.9m에서 보행 캡슐 겹침 0/1,065, 진행 방향 최대 표본 경사 18.7°를 확인했다. 사구 타일의 경계 높이 표본 2,048곳과 도색 텍스처를 원본과 대조해 차이 0을 확인했다. 저장 파일을 다시 열어 신규 렌더러 78개, 누락 메시·스크립트 0, Terrain과 콜라이더의 지형 데이터 참조 일치를 확인했다. [검증 원본](river-basin-desert-coast-evidence/editor-check.txt) · [월드와 아트 위키](../wiki/world-art.md)

**사용자 테스트 대기.** 실제 TPS 주행, 카메라 가림과 야간 시인성, 미술 인수가 남아 있다. 외해 수면·해안 절벽·관개 수로, NavMesh 재베이크와 정규 월드 발행은 미반영 상태다.

## 지형 색 경계 보정

**RB4-SEAM01 · 2026-11-27 프리뷰 반영.** 사용자가 표시한 산정호 남쪽 숲의 색 단차는 복제 시 기존 도색이 단일 초지 레이어로 초기화되면서 생겼다. Unity의 같은 구도에서 재질을 통일하거나 원경 베이스맵 전환을 늦춰도 직선은 남았다.

산정호 6장, 성마을 2장, 항구 1장에 이전 도색을 복원했다. 산정호의 낙구 바위와 물길 자갈은 기존 도색 비중을 유지했다. 채석장 1장은 석분 작업면의 도색을 유지하고, 외곽 바탕을 복원한 뒤 네 이웃 타일과 약 32m 폭으로 연결했다. [숲 조감](river-basin-terrain-seam-evidence/forest-overview.jpg) · [숲 반대 조감](river-basin-terrain-seam-evidence/forest-reverse.jpg) · [숲 지상](river-basin-terrain-seam-evidence/forest-ground.jpg) · [채석장](river-basin-terrain-seam-evidence/quarry.jpg) · [항구](river-basin-terrain-seam-evidence/harbor.jpg). 비교 사진은 왼쪽이 변경 전, 오른쪽이 변경 후다.

**Unity Editor 검증.** 64장의 공유 경계 112곳에서 레이어별 가중치를 비교했다. 숲의 대표 경계 3곳은 샘플당 가중치 차이 합의 평균이 1.648~2.001에서 0.001~0.002로 줄었다. 채석장 네 변은 0.534~2.000에서 0.004~0.006으로 줄었다. 숲 남동쪽 두 경계에는 국소 가중치 차이가 남아 있다. 수정한 10장은 재임포트 후 도색, 높이, 지형 홀, 수목과 풀 배치, 충돌 데이터 참조를 검사했다. 프리뷰 씬 파일의 해시가 일치했다. [검사 원본](river-basin-terrain-seam-evidence/editor-checks.txt) · [월드와 아트 위키](../wiki/world-art.md)

**사용자 테스트 대기.** `RiverBasin4km`에서 산정호 남쪽 숲을 조감하고, X 984 / Z 2009 부근에서 북동쪽으로 이동해 숲 바닥 색이 타일을 따라 끊기는지 확인한다. `RB4-SEAM01 / 통과·실패·미수행 / 증상과 위치 / 화면`으로 기록한다. 실제 TPS 이동 중 미술 확인은 미수행이다.

### 숲속 마을 도색 복원

**RB4-SEAM02 · 2026-12-11 반영.** 숲속 마을이 올라간 `Terrain_2_4`의 `ElfCivicTerrain`은 단일 초지 도색으로 저장되어 있었다. 같은 타일의 `Terrain_2_4_WorldTreeBasin`에서 숲과 초지 도색을 복원했다. [적용 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/ElfCivicBuildings/ElfCivicTerrain.asset)

**Unity Editor 검증.** 재임포트한 도색 표본 128×128이 원본과 일치했다. 네 변의 높이 차이는 0m였고 높이·홀·수목·풀 분포 및 콜라이더 참조가 유지됐다. 서·남·북쪽 경계의 레이어 가중치 차이 합의 평균은 1.6034~2.0000에서 0~0.0016으로 줄었다. 동쪽은 평균 0.0242로 줄었으며 국소 차이는 남아 있다. 동일 구도 조감에서 밝은 사각 경계가 사라졌고 서쪽 숲 지상에서도 전이를 확인했다. [조감 전](river-basin-terrain-seam-evidence/village-overhead-before.jpg) · [조감 후](river-basin-terrain-seam-evidence/village-overhead-after.jpg) · [지상 전](river-basin-terrain-seam-evidence/village-ground-before.jpg) · [지상 후](river-basin-terrain-seam-evidence/village-ground-after.jpg) · [측정 기록](river-basin-terrain-seam-evidence/village-editor-checks.txt)

**사용자 테스트 대기.** `RiverBasin4km`에서 서쪽 숲 X1009 / Z2290에서 마을 쪽으로 이동하며 지면 색이 끊겨 보이는지 확인한다. 실제 TPS 이동 확인은 미수행이다.

### 산정호와 숲속 마을 권역 외곽 전이

**RB4-SEAM03 · 2026-12-11 반영.** 추가 표시에서 산정호와 마을을 둘러싼 직선 띠를 확인했다. 서부 숲 전용 Forest·Meadow 도색의 기존 전이 폭은 사각형 안쪽 40m였다. 활성 제작 지형 9장에서 기존 색 보정 가중치를 기본 Forest·Meadow로 점차 돌렸다. 좌표가 같은 타일 끝에는 동일한 전이 함수를 적용했다. 네 변의 전이 폭을 약 190~370m 범위에서 위치에 따라 바꾸고, 모서리에서 각 변의 전이를 곱해 겹치는 부분도 부드럽게 줄였다.

**Unity Editor 검증.** 저장한 9장을 재임포트해 전체 알파맵 채널과 높이·홀·수목·풀 분포 및 콜라이더 참조를 확인했다. 같은 조감 두 구도에서 권역을 두르던 짙은 직선 띠가 완만한 색 전이로 바뀐 것을 확인했다. 동쪽 숲 가장자리는 지상 높이에서도 확인했다. [조감 전](river-basin-terrain-seam-evidence/forest-region-overhead-before.jpg) · [조감 후](river-basin-terrain-seam-evidence/forest-region-overhead-after.jpg) · [사선 조감 전](river-basin-terrain-seam-evidence/forest-region-oblique-before.jpg) · [사선 조감 후](river-basin-terrain-seam-evidence/forest-region-oblique-after.jpg) · [지상 전](river-basin-terrain-seam-evidence/forest-region-ground-before.jpg) · [지상 후](river-basin-terrain-seam-evidence/forest-region-ground-after.jpg) · [검사 기록](river-basin-terrain-seam-evidence/forest-region-checks.txt)

**사용자 테스트 대기.** 산정호 주변 고지와 마을 동쪽 X1435 / Z2290 주변에서 이동하며 거리별 지표 색 전이를 확인한다. 실제 TPS 이동 확인은 미수행이다.

## 세계수 원경 실루엣

사용자가 표시한 동남쪽 원경에서 세계수 수관이 뒤편 능선에 묻혔다. 광장 기준 높이를 59.8m에서 91.2m로 늘리고 수관 폭을 이전보다 약 39% 넓혔다. 수관은 초록색이며, 약 330m 거리의 같은 Editor 카메라에서 수관 윗부분이 능선 위 하늘에 드러난다. [변경 전](river-basin-world-tree-evidence/landmark-before.jpg) · [변경 후](river-basin-world-tree-evidence/landmark-after.jpg)

굴곡진 줄기와 뿌리가 길을 비키도록 프리팹의 방향을 48° 돌리고 저장했다. 기존 마을 NavMesh 에셋을 다시 구워 지상 경로 4/4를 확인했다. 세계수 충돌과 보행 캡슐 겹침은 지상 0/1,206, 상부 회랑 0/366이다. 실제 플레이 카메라와 미술 인수는 사용자 테스트 대기다. [검사 원본](river-basin-world-tree-evidence/landmark-checks.txt) · [월드와 아트 위키](../wiki/world-art.md)

## 세계수 확대와 초록 수관

사용자 요청에 따라 세계수 높이를 44.4m에서 59.8m로 늘리고 가로·세로 폭을 약 20% 넓혔다. 네 가지 LOD 모두 EastLands의 02 초록색 잎 재질을 연결했다. 목교와 약 315m 떨어진 숲길 고정 화면에서 수관이 주변 숲 위로 드러난다. [목교 변경 전](river-basin-world-tree-evidence/red-tree-after-bridge.jpg) · [변경 후](river-basin-world-tree-evidence/green-tree-after-bridge.jpg) · [315m 원경](river-basin-world-tree-evidence/green-tree-after-far.jpg)

세계수 프리팹을 저장하고 확대된 충돌을 반영해 마을 NavMesh를 다시 구웠다. Editor에서 보행 경로 4/4를 확인했고 지상 1,188개와 상부 회랑 366개 표본에서 세계수 충돌에 막힌 곳은 없었다. 실제 플레이 카메라와 미술 인수는 사용자 테스트 대기다. [검사 결과](river-basin-world-tree-evidence/green-tree-checks.txt) · [월드와 아트 위키](../wiki/world-art.md)

## 붉은 세계수 교체

현재 프리뷰에는 [확대된 초록 세계수](#세계수-확대와-초록-수관)가 배치되어 있다.

**2026-11-27 프리뷰 저장.** 사용자가 수관과 줄기의 초안 품질을 반려했다. 붉은나무 시나리오의 `Heart_AncientTree`가 참조하는 EastLands 거목 원본을 확인하고, 줄기와 잎 메시 및 03 적색 잎 재질로 교체했다. 광장 기준 수관 높이는 44.4m다. 뿌리 광장과 회랑 사이에 들어가도록 회전과 가로·세로 비율을 조정했다. [같은 조감 변경 전](river-basin-world-tree-evidence/red-tree-before-aerial.jpg) · [변경 후](river-basin-world-tree-evidence/red-tree-after-aerial.jpg) · [광장 근접](river-basin-world-tree-evidence/red-tree-after-plaza.jpg) · [목교 조망](river-basin-world-tree-evidence/red-tree-after-bridge.jpg)

**저작과 검증.** Blender에서 구매 원본의 줄기·수관과 네 단계 LOD를 확인했다. 지역 전용 프리팹은 원본 메시와 재질을 참조하고, 줄기 LOD3을 정적 충돌에 쓴다. 렌더 LOD의 삼각형은 55,613 / 37,836 / 23,289 / 9,539개다. 마을 NavMesh를 다시 구웠고 지상 경로 4/4를 통과했다. 보행 캡슐과 세계수 충돌의 겹침은 지상 0/1,188, 상부 회랑 0/366이다. 재질 누락과 셰이더 오류는 0건이다. [Blender 원본 확인 화면](river-basin-world-tree-evidence/red-tree-source-blender.jpg) · [프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/WorldTreeBasin/PF_R1_RedWorldTree.prefab) · [프리팹 .meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/WorldTreeBasin/PF_R1_RedWorldTree.prefab.meta) · [제작 스크립트](../../Tools/RiverBasinWorld/ElvenVillage/world-tree-red-hero.cs.txt) · [검사 결과](river-basin-world-tree-evidence/red-tree-checks.txt) · [상부 회랑](river-basin-world-tree-evidence/red-tree-after-gallery.jpg)

**사용자 테스트 대기.** `WT-02`에서 목교로 접근할 때 지붕 위의 붉은 수관이 방향을 알려 주는지, 광장과 회랑에서 카메라가 줄기와 낮은 가지를 지날 때 시야가 유지되는지 확인한다. Play Mode 카메라, 미술 인수, 대상 기기 GPU 성능은 미검증이다. [월드와 아트 위키](../wiki/world-art.md)

## 산정호와 세계수 마을 구현

초안 세계수는 [붉은 세계수](#붉은-세계수-교체)로 교체했다.

**2026-11-27 프리뷰 저장.** R1 서쪽 숲 연못과 섬을 함께 43m 높였다. 산정호의 물이 약 39m 떨어져 마을 진입 목교 아래를 지나 기존 본류에 합류한다. 기존 돌과 식생을 재배치하고 물보라·낙수음·수영 판정을 연결했다. 세계수 광장에 네 갈래 길과 시장 판매대 두 곳을 연결했다. 목교는 24.6m이며 기존 `WB_P04_Bridge_` 카메라 이름 규칙을 사용한다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#r1-산정호와-세계수-광장) · [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

**저작 원본.** 세계수는 Blender MCP로 제작해 높이 약 37m, 수관 너비 48m로 잡았다. LOD별 삼각형은 14,992 / 8,172 / 4,474개다. Unity에서 기존 구매 바위와 엘프 마을 재질을 사용했고, 낙수 재질과 지형 여섯 장은 이 구간 전용으로 복제했다. [Blender 원본](../../Tools/RiverBasinWorld/ElvenVillage/RiverBasin_WorldTree.blend) · [Blender 화면](river-basin-world-tree-evidence/world-tree-blender.png) · [FBX와 메타데이터](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/ElvenVillage/SM_RBElf_WorldTree.fbx) · [FBX .meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/ElvenVillage/SM_RBElf_WorldTree.fbx.meta)

**Unity Editor 검증.** 지형 경계 11,286개 표본의 높이차는 0m다. 하천 중심선 318/318개에서 하류 방향 수위와 수심을 확인했다. 목교 상판 121/121개와 보행 캡슐 장애물 0건, 진입로에서 마을까지 NavMesh 경로 4/4개, 합류부 수영 판정과 낙구 물살의 시작·해제 조건을 확인했다. 새 계층의 누락 스크립트·메시·셰이더 오류는 각각 0건이다. [검사 원본](river-basin-world-tree-evidence/editor-checks.txt) · [같은 조감 변경 전](river-basin-world-tree-evidence/overview-before.jpg) · [변경 후](river-basin-world-tree-evidence/overview-match.jpg) · [폭포](river-basin-world-tree-evidence/falls.jpg) · [목교](river-basin-world-tree-evidence/bridge.jpg) · [마을](river-basin-world-tree-evidence/village.jpg) · [광장](river-basin-world-tree-evidence/plaza.jpg) · [합류부](river-basin-world-tree-evidence/confluence.jpg)

**재현.** [저작 스크립트](../../Tools/RiverBasinWorld/ElvenVillage)에서 Blender의 `build-world-tree.py`로 FBX를 내보낸다. Unity MCP에서 `world-tree-shape.cs.txt`와 각 제작 본문을 연결해 terrain → water → village → bridge → polish → connect → nav 순으로 실행한다. 지형 단계는 기존 프리뷰 원본에서 1회 적용한다. 새 수계·마을 데이터는 [WorldTreeBasin](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/WorldTreeBasin)에 저장했다. 작업 전 씬은 로컬 `output/harness/20261127-140453-6e4132f3/RiverBasin4km.before.unity`에 보존했다. WorldBuilder 재생성 및 정규 월드 등록은 미수행이다.

**사용자 테스트 대기.** `RiverBasin4km`를 Play하고 목교 남쪽 **1279 / 2182**에서 시작한다. `WT-01` 목교를 양방향으로 건너 상판 단차와 난간 가림을 확인한다. `WT-02` 지도 표식 없이 세계수 광장에 들어가 시장과 수관 회랑으로 갈라지는 길을 찾는다. `WT-03` 산정호 낙구 **851 / 2188**의 물살, 낙하, 하류 수영 복귀와 폭포 소리를 확인한다. `항목 ID / 통과·실패·미수행 / 증상·위치`로 기록한다. 실제 Play Mode 조작·카메라·청감과 미술 인수는 이 단계에 남아 있다. [월드와 아트 위키](../wiki/world-art.md)

## 산정호와 세계수 마을 시안

첨부된 Unity 조감 두 장을 참고해 기본 제공 ImageGen으로 시안을 제작했다. 작은 섬을 품은 기존 호수를 숲이 이어지는 산등성이 위로 올리고, 마을 쪽 절벽의 폭포에서 웅덩이를 거쳐 마을 서쪽으로 강이 흐르도록 그렸다. 기존 진입로는 목교로 물길을 건너고, 마을 중앙의 세계수 광장을 향해 가옥과 골목을 배치했다. [조감 PNG](river-basin-world-tree-concept.png)

Unity 반영과 확인 항목은 [산정호와 세계수 마을 구현](#산정호와-세계수-마을-구현)에 기록한다.

## 상선 근거리 외관 개선

**2026-11-27 프리뷰 저장.** 항구의 상선 두 척을 Blender MCP에서 새로 저작한 근접 외관으로 교체했다. 선체는 곡면 판재와 수선 아래 젖은 목재가 이어지고, 선미에는 둥근 판재·방향타, 선실에는 곡면 지붕과 깊이 있는 창틀을 넣었다. 갑판의 해치·키·통·계류 고리와 밧줄 사다리, 돛의 봉제선과 처짐을 메시로 저작했다. [Unity 선실 전](river-basin-harbor-evidence/r4-before-deck.jpg) · [Unity 선실 후](river-basin-harbor-evidence/r4-final-deck.jpg) · [Blender 원본](../../Tools/RiverBasinWorld/HarborCity/RiverBasinMerchantShipDetail.blend) · [Blender 검수](river-basin-harbor-evidence/r4-blender-merchant.png)

**연결과 검증.** 기존 접안 위치와 충돌체를 유지했다. 씬과 항구 프리팹에서 두 척 각각 LOD 2단계, 재질, 원래 충돌 참조를 확인했다. 기존 보행 회귀 3,186개에서 지지면 누락·큰 단차·장애물 겹침은 각각 0건이었다. 실제 플레이 성능과 LOD 전환 체감은 사용자 확인 대기다. [상선 전체](river-basin-harbor-evidence/r4-final-merchant.jpg) · [두 번째 상선](river-basin-harbor-evidence/r4-final-second-ship.jpg) · [검사 원본](river-basin-harbor-evidence/r4-merchant-checks.txt)

## 방파제·중앙 부두·등대 개선

**2026-11-27 프리뷰 저장.** 서쪽 호안, 동쪽 호안, 등대 앞 꺾임의 사석 세 곳을 방파제 바깥으로 옮겼다. 서쪽 기중기와 받침을 보행 띠에서 이격하고, 동쪽 꺾임의 빈 모서리를 석재 상판과 충돌로 이었다. 중앙 부두 경사에서는 석재 덧면을 걷어내고 기존 부두와 같은 목재 재질을 적용했다. [방파제 전](river-basin-harbor-evidence/r3-before-coast.jpg) · [방파제 후](river-basin-harbor-evidence/r3-after-coast.jpg) · [서쪽 호안 후](river-basin-harbor-evidence/r3-after-west.jpg) · [부두 입구 전](river-basin-harbor-evidence/r3-before-entrance.jpg) · [부두 입구 후](river-basin-harbor-evidence/r3-after-entrance.jpg)

등대는 Blender MCP에서 곡면 석조 조적, 돌출 회랑, 금속 난간, 유리 등실, 렌즈와 구리 지붕을 제작했다. 원형 충돌 프록시와 LOD 두 단계를 연결했다. [등대 전](river-basin-harbor-evidence/r3-before-lighthouse.jpg) · [등대 후](river-basin-harbor-evidence/r3-after-lighthouse.jpg) · [Blender 원본](../../Tools/RiverBasinWorld/HarborCity/RiverBasinLighthouse.blend)

**검증.** 새로 검사한 방파제·부두 보행 표본 1,113개와 기존 항구 경로 3,186표본에서 지지면 누락·큰 단차·장애물 겹침은 각각 0건이다. Unity 저장본에서 기존 NavMesh 3경로와 방파제·등대 입구 2경로를 확인했다. 카메라 규칙 EditMode 8개를 통과했다. 실제 TPS 왕복과 야간 미술은 사용자 확인 대기다. [검사 원본](river-basin-harbor-evidence/r3-waterfront-checks.txt) · [월드와 아트 위키](../wiki/world-art.md)

## 항구 건축과 주변 환경 개선

**2026-11-27 프리뷰 저장.** 사용자가 지적한 반복 입면과 건물 사이 빈 땅을 보완했다. 상인 여관, 도선사 가옥, 생선 가게, 밧줄 작업 가옥, 보세창고, 어망창고 6종을 Blender MCP에서 제작해 기존 외관 37동을 교체했다. 겹기와, 박공 통풍창, 지붕 돌출창, 창틀과 셔터, 하역문과 차양을 메시로 만들었다. 건물별 근거리·원거리 LOD 두 단계와 몸체·지붕 충돌을 연결했다. [Blender 원본](../../Tools/RiverBasinWorld/HarborCity/RiverBasinHarborArchitecture.blend) · [Blender 검수](river-basin-harbor-evidence/r2-blender-buildings.png) · [Unity 조감](river-basin-harbor-evidence/r2-overview.jpg) · [상가 근접](river-basin-harbor-evidence/r2-front.jpg)

**주변 환경.** 화물 적재 9곳, 어망 건조 7곳, 시장 상품 5곳, 민가 텃밭 12곳을 배치했다. 작업 마당 포장 15곳, 돌계단 35곳, 낮은 돌담 42개와 기존 해안 식생 150개를 추가했다. 비탈에 맞춰 기단 폭과 출입구 계단을 조정했다. [시장 광장](river-basin-harbor-evidence/r2-square.jpg) · [창고 입면](river-basin-harbor-evidence/r2-freight.jpg) · [조선 골목](river-basin-harbor-evidence/r2-shipyard.jpg)

**Unity Editor 검증.** 보행 표본 3,186개에서 지지면 누락·장애물 겹침·큰 단차 각각 0건, 지붕 충돌과 LOD 연결 각각 37/37, 저장본 NavMesh 경로 3/3, 카메라 가림 규칙 EditMode 8/8을 확인했다. 저장한 프리뷰와 항구 배치 프리팹에 반영했다. 실제 TPS 왕복·야간 가독성·LOD 전환 체감·프레임 비용과 미술 인수는 확인 대기다. [검사 원본](river-basin-harbor-evidence/r2-editor-checks.txt) · [RiverBasin4km 프리뷰](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [월드와 아트 위키](../wiki/world-art.md)

## 항구도시 1차 구현

**2026-11-27 구현 반영.** RiverBasin4km 프리뷰에서 기존 건물 네 동을 도시 배치로 교체했다. 시장·주거·창고·동부 조선 구역을 길로 잇고, 가옥과 창고 37동에 기존 아틀라스의 골목 셔터를 추가했다. 신규 세관까지 건물 38동이다. 시장 아케이드 6개, 상선 2척과 선석 두 곳, 하역 기중기 3개, 조선 선대와 외항 석축을 연결했다. 항만 대로의 굴곡은 전용 TerrainData로 낮춰 시장 출구에서 중앙 부두가 보이도록 했다. [구현 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_HARBOR_VILLAGE_DESIGN.md) · [배치 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinHarborCity.prefab) · [항구 지형 사본](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_5_0_HarborCity.asset)

**저장 상태.** 사용자 승인 후 항구의 근접 아트, 지형 연결, 통행 보정과 NavMesh를 산정호 변경과 함께 RiverBasin4km 프리뷰에 저장했다. 저장한 씬이 미저장 변경 없는 상태이고 세관과 산정호 본 폭포가 남아 있음을 열린 Unity Editor에서 확인했다. [RiverBasin4km 프리뷰](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

**저작 출처.** 가옥·창고·포석 텍스처·안벽·시장 소품은 기존 프로젝트 에셋을 사용했다. 상선, 아케이드, 기중기, 조선 선대, 세관은 Blender MCP에서 제작해 FBX로 임포트했다. Poly Haven의 CC0 상선도 비교했고 이번 배치에는 프로젝트 재질과 규모에 맞춘 자체 제작 모델을 적용했다. [상선 Blend](../../Tools/RiverBasinWorld/HarborCity/RiverBasinMerchantShip.blend) · [구조물 Blend](../../Tools/RiverBasinWorld/HarborCity/RiverBasinHarborStructures.blend) · [Blender 상선 화면](river-basin-harbor-evidence/blender-merchant.png) · [Unity FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/HarborCity) · [Poly Haven 상선](https://polyhaven.com/a/dutch_ship_large_01) · [CC0 안내](https://polyhaven.com/license)

**Unity Editor 확인.** 중앙 대로, 서쪽 하역장, 동쪽 조선길에서 보행 캡슐 3,186개를 표본 검사했다. 세 경로에서 지지면 누락·장애물 겹침·0.48m 초과 단차는 각각 0건이다. 카메라 가림 이름 규칙 EditMode 검사 8개가 통과했다. 항구 NavMesh는 시장에서 중앙 부두·서쪽 선석·동쪽 수변까지 경로 3/3을 완성했으며 해저 확인점은 경로 탐색 대상에서 빠진다. [검사 원본](river-basin-harbor-evidence/editor-checks.txt) · [보행 검사 코드](../../Tools/RiverBasinWorld/HarborCity/check-harbor-paths.cs.txt) · [항구 NavMesh](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinHarborCityNav.asset)

**미술 근거와 남은 확인.** 시안 대비 일부 건물 사이에 빈 초지가 남고 입면과 생활 소품 밀도가 낮다. TPS 주야간 왕복과 카메라 체감, 프레임 비용, 사용자 미술 인수가 남아 있다. Player·Addressables 빌드는 미수행이다. [작업 전 조감](river-basin-harbor-evidence/before-overview.jpg) · [Unity 조감](river-basin-harbor-evidence/final-overview.jpg) · [시장 아케이드](river-basin-harbor-evidence/final-square.jpg) · [시장 출구](river-basin-harbor-evidence/final-market.jpg) · [상선 선석](river-basin-harbor-evidence/final-west.jpg) · [조선 선대와 세관](river-basin-harbor-evidence/final-shipyard.jpg) · [월드와 아트 위키](../wiki/world-art.md)

## 항구도시 확장 시안

**2026-11-27 시안·설계 갱신.** 사용자 레퍼런스 두 장의 시가지 밀도와 상선 규모를 반영했다. 해안 약 300m에 4~5개 블록과 35~45동을 배치하는 목표를 잡고, 기존 시장과 중앙 부두 사이를 항만 대로로 연결했다. 서쪽 상선 선석 두 곳, 동쪽 조선소와 어선 선착장을 계획했다. [항구도시 구현 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_HARBOR_VILLAGE_DESIGN.md) · [조감](river-basin-harbor-evidence/harbor-city-overview.png) · [시장 출구 TPS](river-basin-harbor-evidence/harbor-city-market-tps.png) · [생성 프롬프트](river-basin-harbor-evidence/harbor-city-imagegen-prompts.md)

**검증.** 시안과 설계 링크를 확인했다. 프리뷰 반영과 Unity Editor·Play Mode 검증은 미수행이다. 확장 범위의 지형·수심·타일 경계를 측량한 뒤 회색 매스와 선체 대체 매스로 통행과 항로 폭을 검사한다. [월드와 아트 위키](../wiki/world-art.md)

## 항구마을 조감과 TPS 시안

**2026-11-27 초기 시안 기록.** 기존 방파제와 중앙 부두를 바탕으로 상부 시장에서 소형 어선 하역장으로 내려가는 어항 규모를 검토했다. 현재 규모와 배치는 위 항구도시 확장안을 따른다. [초기 조감](river-basin-harbor-evidence/harbor-overview.png) · [초기 시장 출구 TPS](river-basin-harbor-evidence/harbor-market-tps.png) · [초기 생성 프롬프트](river-basin-harbor-evidence/imagegen-prompts.md)

**검증.** 저장된 프리뷰의 항구 오브젝트 이름, 기존 부지와 접속 좌표, 시안 두 장과 문서 링크를 확인했다. 프리뷰 반영과 Unity Editor·Play Mode 검증은 미수행이다. 구현 단계는 현행 수면·접지·가시선 측량과 동일 카메라 기준 캡처부터 시작한다. [월드와 아트 위키](../wiki/world-art.md)

## 북동 문루

**2026-11-27 프리뷰 저장 · 사용자 미술 확인 대기.** 설산길이 지나는 북동쪽 빈 성벽에 기존 StonegateEast 기와 문루를 소형으로 변형해 넣었다. 문루의 좌우 석축이 기존 벽에 겹쳐 맞물리고, 골목 포석과 성 밖 길이 개방된 문 아래로 이어진다. [동일 카메라 전후 4구도](river-basin-keep-north-gate-evidence/index.html)

**Unity Editor 확인.** 폭 3.60m의 통행 띠에서 캡슐 1,022개 표본 모두 접지했으며 장애물 겹침은 0개다. 성벽 두 쪽의 투영 충돌면 접합과 상향 지붕 레이 169/169를 확인했다. 고정 카메라 네 구도의 시작점과 전방 2m에서 문루의 신규 충돌체 겹침은 0개다. 연속 TPS 이동, 동적 카메라 체감과 미술 인수는 사용자 확인 대기다. [검사 원본](river-basin-keep-north-gate-evidence/editor-checks.txt) · [월드와 아트 위키](../wiki/world-art.md)

## 성문 안 성마을 재구성

**2026-11-27 프리뷰 저장 · 사용자 미술 확인 대기.** 사용자가 성채 조감에서 마을이 읽히는지 지적했다. 성문 양쪽을 외곽 성벽으로 이어 경계를 만들고 북동쪽 설산길에 맞춰 나가는 입구를 뒀다. 문루 안 포석 장터에서 본채 계단과 동쪽 민가 골목으로 갈린다. 우물은 장터 가장자리에, 창고와 작업장은 하역 공간 옆에 배치했다. StonegateEast 건물 9동과 모서리 감시탑을 사용했고 민가·창고 터의 높이는 기존 지형을 복제해 조정했다. [전후 8구도](river-basin-keep-town-evidence/index.html) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

**Unity Editor 확인.** 문루–장터, 장터–본채 계단, 민가 골목, 설산 출구의 보행 캡슐 2,380개에서 지지면을 확인했고 장애물 겹침은 0개였다. 폭 3.20~4.10m의 검사 띠를 사용했다. 성벽·탑 34개는 각각 이웃 구조물과 위에서 쏜 레이가 함께 적중하는 표본을 확인했다. 건물과 탑 10개의 중앙 접지와 지붕 충돌 표본, 촬영 카메라 8개의 시작점과 전방 2m를 점검했다. [검사 원본](river-basin-keep-town-evidence/editor-checks.txt)

**남은 확인.** 바깥사면과 성벽 안쪽 빈 뜰의 마감, 기본 TPS 왕복과 카메라 가림 체감, 야간 가시성은 확인이 남았다. 이 변경본의 NavMesh 재베이크와 Player·Addressables 빌드는 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

## 사면과 물가 재작업

**2026-11-26 프리뷰 반영 · 사용자 미술 확인 대기.** 직전 저장본에 대한 사용자 판정은 미술 불합격이다. 그 씬을 기준으로 성채·장터, 호수 마을, B3·B1 본선, 깊은 숲 마을, 채석장·던전, 사막 마을, 항구, 설산 폐성을 점검했다. 권역별 불합격 구도와 상용 게임 비교는 [같은 카메라의 전후 사진 37쌍](river-basin-groundwork-evidence/index.html)에 있다.

- 성채 문루 바깥에 옹벽을 받치는 둔덕과 반대 어깨의 배수 지형을 조형했다. 항구 양쪽 방파제는 기존 석축 3개와 매입한 사석으로 호안까지 연결했다. 폐성의 외벽 밑에는 낮은 기반암층과 붕괴 퇴적면을 만들었다.
- 호수 마을은 뜰 둔덕과 민가 기단 방향의 담 꺾임을 만들었다. B3–E2 중간의 반복 표식 4개를 숨겼다. 숲의 개울과 채석 단구에 맞춰 지면 재질을 섞고, 채석장 상부 귀환 문턱 작업면 쪽에 절리 한 곳을 매입했다. 사막 귀환 방향의 사암 두 개는 방향과 매입 깊이를 조정했다.
- [RiverBasin4km 프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 지형 타일 8개의 전용 사본을 연결했다. 4개 타일은 높이와 재질, 4개 타일은 재질을 수정했다. 기존 모델과 재질을 재사용했다.

**Unity Editor 확인.** 11개 길에서 지면 표본 32,188개의 신규·이동 충돌체 겹침이 0개였다. 길 지면 메시를 보존했고, 보호한 표본에서 Terrain 높이 편차는 0.000m였다. 돌담 접합 17/17, 모듈 중앙 접지 20/20, 연장 방파제의 투영 충돌면 접합 3/3, 고정 카메라 시작 겹침과 전면 2m의 신규 장애물 0개를 확인했다. 채석장 상부 귀환 좌표에서도 신규 겹침 0개다. 타일 경계 높이와 TerrainCollider 연결을 확인했다. [검사 원본](river-basin-groundwork-evidence/editor-checks.txt)

**남은 화면 문제와 사용자 테스트.** 성채 남사면에는 기단과 큰 지형의 연결이 남았다. 항구 하역장은 넓은 단색 평면으로 보이고, 호안 가까이에서는 일부 석축 끝의 두께가 도드라진다. 설산 산길은 눈 위에 일정한 폭의 띠처럼 보인다. 호수 뜰과 숲 마을의 생활 공간, B1 숲 분기, 채석 상부 절개면, 사막 우물 뒤 사구는 추가 마감이 필요하다. 연속 TPS 입력, 항구 수영·상륙, 던전 전환, NavMesh 재베이크와 빌드는 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

## 길과 돌담 재정비

**2026-11-26 구현 반영.** 반복 배치, 연결 이유가 없는 돌담, 폭이 좁고 일자로 이어지는 비정비 길을 불합격 조건으로 반영했다. [설계 기준](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#배치와-길의-미술-불합격-기준) · [Unity 전후 비교 12구도](river-basin-natural-evidence/index.html)

| 대상 | 변경 |
|---|---|
| 자연스러운 배치 | 성채·B3의 고립 암반을 이웃 노두 쪽으로 옮겼다. 사막 바위 다섯 개를 기울이고 매입해 사면에 묶었다. 채석 사면에서 따로 보이던 절리 한 곳을 비활성화했다. 항구 가판 지지목을 지면까지 맞추고, 상자와 갈대를 각각 하역 가판과 물가 군락으로 옮겼다. |
| 돌담 | 성채 문루 기단에 붙는 옹벽, 호수 민가 뜰 경계, 항구 하역 사면 옹벽의 세 줄을 이어 배치했다. 성채 장터 계단 옆에 따로 놓였던 돌담은 비활성화했다. 18개 모듈의 연결 지점 15곳에서 양쪽 충돌 메시를 확인했다. |
| 길 | 성채–B1, 호수–B3, B3–B1, B1 서안 분기, 숲길 R1, 채석, 사막, 항구, 폐성을 잇는 11개 기존 지면 메시의 중심과 폭을 조정했다. R1은 기존 수목 사이로, 사막은 우물 남쪽으로, 항구 하역길은 사면을 따라 틀어 부두 입구에 맞췄다. 길 안의 표지와 돌무더기를 어깨 밖으로 옮겼다. [파생 지면 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinNaturalPaths.asset) |

**Unity Editor 확인.** 폭이 적용된 구간의 중심부 폭은 4.13~6.02m다. 지면 메시 전체 폭의 70%로 근사했으며, 교대와 문턱의 접속 테이퍼는 폭 집계에서 제외했다. 1,395단면의 중앙과 좌우 6,975표본에서 지형 이외 콜라이더 겹침은 0곳이다. 가판 하부 정점 24개를 최대 43.2cm 연장했고 시각·충돌 메시 양쪽에 반영했다. [검사 원본](river-basin-natural-evidence/editor-checks.txt)

**사용자 테스트 대기.** 기본 TPS로 호수 출구 X 2306 / Z 985, 숲길 X 1257 / Z 2255, 항구 사면 X 2826 / Z 198에서 길을 왕복한다. 돌담이 중간에서 끊겨 보이거나 가판이 떠 보이는 구도, 나무를 지날 때 어깨가 좁아지는 위치, 회전할 때 갈림길이 사라지는 지점을 기록한다. 런타임 수목 충돌, 연속 카메라 체감, NavMesh 재베이크와 빌드는 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

## 권역 공간 재작업

**2026-11-26 구현 반영.** 사용자가 기존 17장 전체를 블록아웃 미만으로 판단했다. 사진을 다시 보고 개발사 공개 자료에서 지역별 공간 기준을 조사했다. 중앙 본선과 여덟 권역의 주요 접근 지점에 적용했다. [기존 사진 보고서](../../output/RiverBasinWorld/Acceptance/river-basin-work-area.html) · [지역별 참고 사례와 에셋 선택](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#상용-월드-사례와-재작업-기준) · [수정 전후 14구도와 12시·19시 4구도](river-basin-redress-evidence/index.html)

| 구간 | 저장한 변경과 확인 사항 |
|---|---|
| 성채와 장터 | 오르막 양쪽의 자연 암반과 낮은 옹벽이 문루로 시선을 모은다. 장터 건물 전면에 가판과 물류를 연결하고 길 어깨에서 자갈 면이 번지게 했다. 세 가판에 기존 월드 시각에 연동된 각등을 달았다. |
| 호수와 B3·B1 본선 | 북서 출구의 돌담과 수관으로 거주지 경계를 만들었다. 서안은 갈대와 낮은 암반을 모으고 섬 조망을 열어 뒀다. B3 접근 끝의 바위와 수목 사이로 교대가 드러나고 B1 너머 성채 경사는 길과 낮은 바위 덩어리로 구분한다. |
| 서부 숲 | 강가에서 숲으로 향하는 방향에 작은 수목군을 두고 R1 안에서 관목과 암반 사이의 낙엽 지면을 연결했다. |
| 채석장과 던전 | 절리 2종을 5곳에 배치해 사면과 하단 작업면을 구분했다. 인양틀 쪽에는 궤도·수레·목재를, 폐갱도 쪽에는 문턱을 감싸는 암반을 뒀다. 신규 절리 한 곳이 운반로를 침범해 사면 쪽으로 옮기고 축소한 후 재검사했다. |
| 사막 마을 | 우물 골목 양쪽 사암 덩어리를 키우고 채도가 낮은 기존 사막 재질을 적용했다. 그늘과 적재품이 있는 가판을 우물 근처에 뒀다. |
| 항구 | 육상 하역 자리에 가판, 해안에 수선 오두막과 목선·예비 목재·계류주를 묶었다. 지붕 장식 단품으로 배치했던 시안을 실제 기둥과 벽이 있는 프리팹으로 교체했다. 등잔 받침은 오두막 벽 충돌면에 맞췄다. |
| 설산 폐성 | 낮게 매입한 암반과 끊긴 성벽을 연결해 성벽 잔해의 실루엣을 만들었다. 동쪽 산길과 폐성 접근을 분리한다. |

저장 씬의 `RiverBasin · 권역 공간 재구성` 아래에 프로젝트 프리팹 159개, 지형에 맞춘 지면 메시 4개, 채석 절리 5개, 시각 연동 등잔 4개를 배치했다. Blender MCP 내보내기 연결이 끊겨 별도의 Blender 배경 프로세스로 두 메시와 소스 파일을 제작했다. 소스의 폴리곤은 높은 절리 116삼각형, 낮은 절리 76삼각형이며 두 형태에 UV를 넣었다. Unity에서는 기존 채석 재질과 메시 콜라이더를 사용하고 FBX 가져오기 단위를 배치에서 보정했다. 외부 무료 재질은 후보와 라이선스까지 확인했다. 이번 저장본은 프로젝트의 기존 재질을 쓴다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [Blender 원본](../../Tools/RiverBasinWorld/GorgeRelief/RB_QuarryCut.blend) · [Unity FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/GorgeReliefArt/RB_QuarryCut.fbx) · [지면 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinRedressSurface.asset)

**검증.** Editor에서 본선·숲길·채석장 운반로·폐갱도 두 입구·사막·항구·설산 8개 동선의 보행 캡슐 6,041개를 검사했다. 새 오브젝트와 겹침 0, 누락 스크립트 0, 신규 배치의 오류 재질 0이다. Editor Play에서 12시 등잔 4개가 꺼지고 19시에 4개가 켜졌다. Play 전후 저장 파일 다섯 개의 해시가 같고 Console 오류가 0건이다. 새 배치 이후 연속 입력·NavMesh 재베이크·성능 실측·Player/Addressables 빌드는 미수행이다. [결과 원본](river-basin-redress-evidence/editor-checks.txt)

**사용자 테스트 대기.** 프리뷰를 기본 TPS로 열어 성채 접근 X 2221 / Z 2097과 항구 경사 X 2826 / Z 198에서 문루와 부두를 먼저 발견하는지 확인한다. R1 X 1257 / Z 2255에서 목교·민가 쪽 시선이 이어지는지, 채석 단구 X 3198 / Z 2204에서 폐갱도 입장과 상부 귀환이 이어지는지 확인한다. 19시에는 성채 계단과 장터의 진행 방향을 식별하는지 본다. 항구 호안과 방파제, 설산 폐성 주변 지표, 성채 바깥 사면의 넓은 지면 마감은 여전히 거칠다. [지역별 기준](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#상용-월드-사례와-재작업-기준) · [월드와 아트 위키](../wiki/world-art.md)

## WorldBuilder 신규 제작

### B1 석교와 성채 조망 아트 패스

**2026-11-25 프리뷰 씬 반영.** B3에서 오는 길의 목서가 석교 진입축을 덜 가리고, 양안의 판석 끝이 지면과 또렷이 맞닿는다. 다리 건너편에서는 능선 위 성채 지붕과 회색 오르막 방향 표지가 함께 보인다. 마커 없는 초견 길 찾기, 해질녘·악천후 시인성, 미술 인수는 사용자 테스트 대기다. 문루 진입은 다음 구간의 검증 범위다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

| 지점 | 월드 X / Y / Z (m) | 변경과 확인 결과 | 같은 구도 |
|---|---|---|---|
| B3 쪽 첫 조망 | 고정 카메라 **1689.000 / 54.300 / 1811.700**, 목서 **1695.200 / 51.568 / 1828.000** | 길 가장자리에 걸리던 목서를 왼쪽 수목군 쪽으로 약 4.8m 옮기고 기존 매입 깊이를 유지했다. 수관이 왼쪽 화면을 감싸고, 길축과 석교 입구가 함께 보인다. | [전](river-basin-b1-art-evidence/before-from-b3.jpg) · [후](river-basin-b1-art-evidence/after-from-b3.jpg) |
| B1 남서·북동 접속 | 남서 판석 끝 **1721.601 / 52.270 / 1844.668**, 북동 판석 끝 **1758.399 / 52.270 / 1875.332** | 지형에 물리던 판석 20장을 끝으로 갈수록 최대 2.4cm 올렸다. LOD 3종의 렌더 메시를 파생 에셋으로 저장했다. 기존 BoxCollider 3개와 MeshCollider 1개를 사용한다. | [남서 전](river-basin-b1-art-evidence/before-south-joint.jpg) · [후](river-basin-b1-art-evidence/after-south-joint.jpg) · [북동 전](river-basin-b1-art-evidence/before-north-joint.jpg) · [후](river-basin-b1-art-evidence/after-north-joint.jpg) |
| 성채 조망 갈림길 | 기준 카메라 **1896.000 / 62.422 / 1992.000**, 새 화살표 **1904.741 / 61.993 / 1995.826** | 기둥과 낮은 돌을 분기 사이 길 어깨로 옮겼다. 기존 사각 판자 대신 기존 목제 화살표 프리팹을 붙여 회색 성채 오르막을 향하도록 돌렸다. 성채 지붕은 두 길 너머 능선 위로 보인다. | [갈림길 전](river-basin-b1-art-evidence/before-fork.jpg) · [후](river-basin-b1-art-evidence/after-fork.jpg) · [성채 조망](river-basin-b1-art-evidence/after-vista.jpg) |

**Editor 정적 검사.** LOD0의 끝 판석을 150곳 비교했다. 수정 전 146곳에서 지형이 판석을 덮었고 수정 후에는 0곳이다. 끝 판석의 최종 상면은 지형보다 1.19~2.71cm 높다. 양안과 교량의 5열 지지면 레이 1,045곳에서 누락 0, 인접 지지면 최대 높이차 8.1mm를 기록했다. 석교를 가로지르는 저장 NavMesh는 `PathComplete`다. 성채 조망점은 검색 반경 3m에서 저장 NavMesh 종점을 찾지 못해 해당 구간은 실제 플레이어 입력으로 확인했다. 누락 스크립트는 0개다. [검사 로그](river-basin-b1-art-evidence/editor-checks.txt) · [배치 실측](river-basin-b1-art-evidence/changes.txt) · [고정 카메라 좌표](river-basin-b1-art-evidence/after-cameras.txt) · [파생 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinB1LandingPass.asset)

**낮 Editor Play.** 처음에만 B3 쪽 접근로 X 1682 / Z 1803으로 위치를 설정하고 가상 Gamepad의 양쪽 스틱과 기본 TPS를 사용했다. (1692.383 / 51.640 / 1815.271)에서 목서 사이로 석교가 보인다. 양안 접속부를 지나 (1894.877 / 59.955 / 1990.963)에서 표지와 성채 지붕을 확인하고, 갈림길 너머 (1924.767 / 62.203 / 2011.559)에서 방향을 돌렸다. 석교를 다시 건너 남서 접근로 (1707.429 / 51.755 / 1832.878)까지 연속 이동했다. 총 604.13m, 중간 위치 재설정 0회다. 전체 비접지 표본 81개가 있었고, 시작 위치 설정 직후에도 비접지 표본이 기록됐다. [첫 접근 TPS](river-basin-b1-art-evidence/after-input-1.jpg) · [남서 접속 TPS](river-basin-b1-art-evidence/after-input-4.jpg) · [갈림길 TPS](river-basin-b1-art-evidence/after-input-13.jpg) · [왕복 입력 로그](river-basin-b1-art-evidence/after-input.txt)

같은 세션에서 위치 재설정 없이 석교 양안 접속부를 133.78m 추가 왕복했다. 비접지 표본은 0개였다. [북동 접속 TPS](river-basin-b1-art-evidence/after-bridge-contact-6.jpg) · [남서 접속 재통과](river-basin-b1-art-evidence/after-bridge-contact-9.jpg) · [접속부 재검증 로그](river-basin-b1-art-evidence/after-bridge-contact.txt)

**RB-B1-ART-01 · 사용자 테스트 대기.** 대상 씬의 낮 기본 TPS에서 B3 쪽으로부터 석교에 접근한다. 걷거나 달릴 때 목서 사이에서 길과 교량이 함께 보이는지, 양안 접속부에서 발이나 카메라가 걸리는지 확인한다. 이어서 지도·마커 없이 성채 방향을 고른다. 해질녘·안개에서도 표지와 회색 오르막이 구분되는지 확인한다. `RB-B1-ART-01 / 시간·구간 / 통과·실패·미수행 / 실제 결과 / 화면`으로 기록한다.

**백업과 Editor 상태.** 작업 전 [디스크 씬](../../output/river-basin-b1-art-20261125/disk-before.unity)과 [열린 씬](../../output/river-basin-b1-art-20261125/open-before.unity)을 각각 백업했다. Editor Play를 종료하고 저장 데이터를 대조했다. 구매 원본은 기존 참조를 사용했고 변경한 판석은 파생 에셋에 저장했다. Player·Addressables 빌드와 커밋은 미수행이다. [종료 상태와 해시 대조](river-basin-b1-art-evidence/editor-session.txt)

### B3 현수교와 E2 갈림길 아트 패스

**2026-11-25 프리뷰 씬 반영.** 마을 쪽에서 굽이를 넘으면 현수교가 보이고, 그 앞 갈림길에서는 오른쪽 흙길이 교대로, 왼쪽 회색 자갈길이 돌 표식과 E2 하강로로 이어진다. 맑은 낮 화면과 가상 입력으로 확인했다. 지도 없이 처음 길을 고르는 경험과 야간·악천후 시인성은 사용자 테스트 대기다. [협곡 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_GORGE_RELIEF_DESIGN.md) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

| 지점 | 월드 X / Y / Z (m) | 변경과 확인 결과 | 같은 구도 |
|---|---|---|---|
| 마을 쪽 굽이와 동쪽 교대 | 고정 조망 **1648.000 / 50.700 / 1580.000**, 바깥 발판 **1638.901 / 48.035 / 1599.719** | 굽이와 수목 너머에서 다리 탑이 먼저 드러나는 구도를 유지했다. 길이 흐려지던 23.67m에 기존 황갈색 흙 재질을 이어 발판으로 유도했다. 양안에서 지형에 묻혔던 목재 발판을 올리고 현수교 상판 재질로 판재를 나눴다. | [첫 조망 전](river-basin-b3-art-evidence/before-first-bridge.jpg) · [후](river-basin-b3-art-evidence/after-first-bridge.jpg) · [동쪽 접합 전](river-basin-b3-art-evidence/before-east-deck.jpg) · [후](river-basin-b3-art-evidence/after-east-deck.jpg) |
| 서쪽 교대 | 바깥 발판 **1605.098 / 48.035 / 1640.280**, 자갈 접속 시작 **1604.200 / 48.259 / 1655.300** | B1 쪽 기존 자갈길에서 발판까지 17.98m를 이었다. 발판에 가까워지며 폭을 줄여 교대 입구를 읽을 수 있다. | [전](river-basin-b3-art-evidence/before-west-deck.jpg) · [후](river-basin-b3-art-evidence/after-west-deck.jpg) |
| E2 갈림길 | 이정표 **1651.900 / 48.604 / 1556.900**, 첫 돌 표식 **1639.480 / 48.770 / 1543.710** | 이정표를 두 길 사이로 옮기고 관목 두 개를 어깨 쪽으로 옮겼다. 회색 자갈길 중심과 돌무더기 실루엣이 입구와 복귀 방향에서 보인다. | [갈림길 전](river-basin-b3-art-evidence/before-junction.jpg) · [후](river-basin-b3-art-evidence/after-junction.jpg) · [하강 방향 전](river-basin-b3-art-evidence/before-e2-mouth.jpg) · [후](river-basin-b3-art-evidence/after-e2-mouth.jpg) |
| E2 마지막 내리막 | 고정 카메라 **1495.000 / 37.200 / 1447.800**, 옮긴 관목 **1498.200 / 37.267 / 1443.400** | 렌즈 가까이 걸리던 관목을 경사 어깨로 옮겨 하단의 물과 자갈길이 보이게 했다. | [전](river-basin-b3-art-evidence/before-e2-top.jpg) · [후](river-basin-b3-art-evidence/after-e2-top.jpg) |

[배치·접합 좌표](river-basin-b3-art-evidence/changes.txt) · [고정 카메라 좌표](river-basin-b3-art-evidence/after-cameras.txt) · [현수교 파생 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinB3LandingPass.asset)

**정적 검사.** 양안 교대에서 중심과 좌우 0.85m 세 열을 0.125m 간격으로 조사했다. 지지면 레이 258개가 모두 표면에 닿았다. 발판 구간 162곳에서는 목재 발판이 최상면이며, 표본 사이 최대 높이차는 2.5cm였다. 저장된 NavMesh에서 교량 양쪽, 갈림길에서 E2 상단, E2 상단에서 하단까지 세 경로 모두 `PathComplete`였다. 누락 스크립트는 0개다. [검사 로그](river-basin-b3-art-evidence/editor-checks.txt) · [수정 전 접합 높이](river-basin-b3-art-evidence/before-contact-deck-rays.txt)

**낮 Editor Play.** 가상 Gamepad 양쪽 스틱과 기본 TPS로 검증했다. 처음에만 마을 쪽 접근로 X 1672 / Z 1535로 위치를 설정했다. 갈림길과 굽이를 지나 현수교를 건너 (1603.453 / 48.066 / 1653.158)에 도달하고 갈림길로 돌아왔다. 왕복 261.12m이며 비접지 표본은 73개다. [다리 첫 노출](river-basin-b3-art-evidence/after-main-play-2.jpg) · [발판과 상판 접합](river-basin-b3-art-evidence/after-main-play-5.jpg) · [상판에서 내려다본 폭포](river-basin-b3-art-evidence/after-main-play-6.jpg) · [교량 왕복 입력](river-basin-b3-art-evidence/after-main-play.txt)

이어서 위치 재설정 없이 E2 상단 (1492.414 / 34.549 / 1450.745)과 하단 (1464.794 / 29.557 / 1470.438)을 거쳐 갈림길 (1655.478 / 48.734 / 1554.737)로 복귀했다. 왕복 460.04m의 비접지 표본은 0개다. [첫 돌 표식](river-basin-b3-art-evidence/after-e2-play-2.jpg) · [E2 경사](river-basin-b3-art-evidence/after-e2-play-9.jpg) · [하단에서 복귀 방향](river-basin-b3-art-evidence/after-e2-play-10.jpg) · [하강·복귀 입력](river-basin-b3-art-evidence/after-e2-play.txt)

동쪽 흙길의 렌더 메시를 연장한 뒤 최종 저장본을 다시 열었다. 카메라 초기화를 기다리고 굽이에서 한 번 위치를 설정했다. (1648.600 / 45.990 / 1578.400)에서 흙길과 발판을 밟아 다리 중앙 (1622.299 / 47.361 / 1619.563)까지 50.05m를 이동했다. 비접지 표본은 0개다. [최종 굽이 TPS](river-basin-b3-art-evidence/saved-east-ready-0.jpg) · [최종 발판 TPS](river-basin-b3-art-evidence/saved-east-ready-3.jpg) · [최종 입력 로그](river-basin-b3-art-evidence/saved-east-ready.txt)

**RB-B3-ART-01 · 사용자 테스트 대기.** 대상 씬의 기본 TPS로 마을에서 B3 방향을 따라 간다. 지도와 마커를 끄고 갈림길에서 다리와 하강로를 각각 찾는다. 다리 입구와 발판 사이에서 지표가 끊겨 보이거나 조작이 걸리는지 확인한다. E2로 내려갔다가 같은 갈림길로 돌아오며 방향을 놓친 지점을 남긴다. 야간과 안개에서 이정표 및 하강로 가독성은 별도 확인한다. `RB-B3-ART-01 / 시간·구간 / 통과·실패·미수행 / 실제 결과 / 화면`으로 기록한다.

**백업과 Editor 상태.** 작업 전 [디스크 씬](../../output/river-basin-b3-art-20261125/disk-before.unity)과 [열린 씬](../../output/river-basin-b3-art-20261125/open-before.unity)을 각각 백업했다. 새 판재와 길 메시를 권역용 에셋에 저장했다. 기존 씬 인스턴스에만 발판, 이정표, 관목 보정을 적용했다. 작업 중 시작한 Play를 종료했고 종료 전후 Console 오류는 0건이다. Player·Addressables 빌드는 미수행이다. [Editor 종료 상태와 저장 데이터 해시 대조](river-basin-b3-art-evidence/editor-session.txt)

### 시작의 마을 몬스터 외형 테스트 배치

**구현 반영.** 시작의 마을 북서 출구 바깥 초지에 있던 외형 확인용 모델 3개를 인접 스폰 몬스터 액터로 교체했다. 강변 슬라임 (2246, 38.439, 1086), 그루터기 트렌트 (2257, 38.732, 1095), 거대 달팽이 (2268, 39.098, 1105)의 위치·회전·배치 GUID를 유지했다. 이 세 배치에는 의뢰 처치 플래그가 비어 있다. [배치 데이터](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset)

**Unity Editor 데이터 검사 통과.** 재가져온 배치 에셋에서 세 액터 ID가 각각 한 건이며, 액터 DB에서 각 `MonsterActor` 프리팹과 능력치 프로필을 찾았다. 인접 스폰 인덱스 16건의 중복·누락 여부와 구역 경계를 확인했다. 이후 사용자 제보에 따라 세 액터의 락온 표식·이동·전투·사망 구성을 연결했다. [전투 연결과 재검증](slime.md#초반-초지-전투-연결)

**사용자 테스트 대기.** RiverBasin4km의 새 시작 상태에서 평소 입력 장치로 북서 출구 밖 초지에 접근한다. `RB-OPEN-ACTORS`에서 세 종류가 한 마리씩 보이는지, 각각 락온되는지, 첫 의뢰 처치 목표가 이 배치와 독립적인지 확인한다. 누락·중복·락온 실패·의뢰 카운트 변경이 있으면 해당 몬스터와 화면 또는 로그를 기록한다. 결과 형식은 `RB-OPEN-ACTORS / 통과·실패·미수행 / 실제 결과 / 첨부 또는 로그`다.

### 시작의 마을 호숫가 능선 연결

**2026-11-29 · 프리뷰 저장, 사용자 테스트 대기.** 마을 뒤쪽 절벽을 첨부 표시선을 따라 섬이 있는 호수까지 연장했다. 이미지에서 지적된 양쪽 물가의 낮은 통로와 기존 절벽 접합부를 다듬었다. 접합부의 정상부를 연결하고, 능선은 폭이 다른 풀 사면과 암반이 번갈아 보이도록 조형했다. Dreamscape East Lands의 암석·목서·관목·억새를 능선과 발치에 배치하고, 높이가 달라진 기존 자연물 9개를 재안착했다. [설계 정본](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#마을-뒤편-경계)

**저장본.** RiverBasin4km에서 `Terrain_{2_1,2_2,3_1,3_2,4_1}_LakesideRidge.asset` 다섯 개를 Terrain과 TerrainCollider에 연결했다. B3 보행 데이터를 다시 베이크해 전용 에셋으로 저장했다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [지형 폴더](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/) · [B3 보행 데이터](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterLakesideRidgeNav.asset)

**Editor 저장본 검사.** 1m 격자와 충돌 캡슐로 양쪽 물가와 접합부 3곳의 육상 연결이 끊긴 것을 확인했다. 연장부 182개 단면에서 60도 이상 경사가 3.5m 이상의 높이 차로 이어졌다. 지형 타일 경계 표본 7,695곳의 높이 변경량이 일치했다. 기존 노면 표본 10,773곳의 지형 높이 변경과 새 배치물 콜라이더의 노면 겹침은 각각 0건이다. 우물·북서 길목·첫 전투·물가 샛길·B3의 지정 경로 8개는 연결됐다. [검사 기록](river-basin-starter-ridge-extension-evidence/editor-checks.md)

**고정 카메라 비교.** [조감 전](river-basin-starter-ridge-extension-evidence/before-overview.jpg) · [조감 후](river-basin-starter-ridge-extension-evidence/after-overview.jpg) · [마을 뒤편 전](river-basin-starter-ridge-extension-evidence/before-village.jpg) · [마을 뒤편 후](river-basin-starter-ridge-extension-evidence/after-village.jpg) · [능선 접근 전](river-basin-starter-ridge-extension-evidence/before-approach.jpg) · [능선 접근 후](river-basin-starter-ridge-extension-evidence/after-approach.jpg) · [섬 맞은편 물가 전](river-basin-starter-ridge-extension-evidence/before-lake.jpg) · [섬 맞은편 물가 후](river-basin-starter-ridge-extension-evidence/after-lake.jpg) · [마을 쪽 물가 후](river-basin-starter-ridge-extension-evidence/after-east-shore.jpg)

**사용자 테스트 대기.** RiverBasin4km의 새 시작 상태에서 평소 입력 장치로 확인한다.

- **SR-04 양끝과 접합부.** 마을 쪽 물가, 마을 뒤편의 기존 절벽과 새 능선 접합부, 섬 맞은편 물가에서 달리기·점프·회피로 땅을 따라 넘어가 본다. 올라갈 수 있거나 바위가 계단이 되면 좌표와 사용한 동작을 기록한다.
- **SR-05 미술.** 마을 뒤편과 큰길에서 능선을 바라본다. 접합부에서 높이가 갑자기 바뀌거나 사면이 같은 높이로 이어져 인공 벽처럼 보이는 지점을 기록한다.
- **SR-06 기존 출구.** 우물에서 북서 길목을 거쳐 첫 전투 장소로 갔다 돌아온다. 어구 창고 앞 샛길도 왕복해 충돌과 카메라 걸림을 확인한다.

결과는 `항목 ID / 통과·실패·미수행 / 증상과 위치 / 입력 장치 및 첨부`로 기록한다. 수영 우회, 실제 조작, 미니맵 갱신, Player 및 Addressables 빌드는 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

### 호수 마을 남쪽 능선

마을 남쪽 능선의 최초 반영 기록이다. 현재 저장본의 범위와 검증은 [시작의 마을 호숫가 능선 연결](#시작의-마을-호숫가-능선-연결)에 있다.

**2026-11-28 · 구현 반영, 사용자 테스트 대기.** 첨부 구도에서 마을 뒤편에 해당하는 남쪽 초원을 두 겹의 능선으로 조형했다. 북쪽 사면에는 풀과 암반을 섞고, 발치와 완경사에는 기존 Dreamscape East Lands의 강바위, 목서, 관목 프리팹 40개를 배치했다. 마을 안까지 이어지던 회색 해안길은 능선 안에서 끝나도록 전용 메시로 다듬었다. [시작 필드 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#마을-뒤편-경계) · [조감 전](river-basin-starter-ridge-evidence/before-from-north.jpg) · [조감 후](river-basin-starter-ridge-evidence/after-from-north.jpg) · [남쪽 지상 시점](river-basin-starter-ridge-evidence/after-back-east.jpg)

**저장본.** RiverBasin4km 씬에 전용 TerrainData와 동일한 TerrainCollider, 해안길 메시, 재베이크한 B3 NavMesh를 연결했다. 공유 지형과 B3 내비게이션 원본을 보존했다. 작업 전 씬과 지형 사본은 `output/RiverBasinWorld/StarterRidge/backup/`에 보관했다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [지형](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_4_1_StarterRidge.asset) · [해안길](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterCoastRoad.asset) · [B3 보행 데이터](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterRidgeNav.asset)

**Editor 검증 통과.** 저장본에서 높이 변경은 X2166–2497 / Z810–950 범위였다. 타일 경계와 Z951부터의 지형 높이 변경은 0건이다. X2240–2400의 남북 직진 단면 161개 모두 플레이어의 안정 경사 60도를 넘는 구간이 있었으며, 연속 상승량의 최소치는 7.25m였다. 마을 쪽 보행 구역으로 나온 새 배치물 콜라이더는 0건이다. B3 재베이크 뒤 사면 아래에 남던 보행 표본이 205건에서 0건으로 줄었다. 우물·북서 길목·첫 전투·물가길 입구·B3 교량을 잇는 지정 경로 8개가 연결됐다. [저장본 검사](river-basin-starter-ridge-evidence/editor-checks.json) · [시작 지상 시점](river-basin-starter-ridge-evidence/after-start.jpg) · [북서 큰길 지상 시점](river-basin-starter-ridge-evidence/after-road.jpg)

**사용자 테스트 대기.** RiverBasin4km에서 새 시작 상태로 플레이한다. 사용 중인 키보드·마우스 또는 게임패드로 다음 항목을 확인한다.

- **SR-01 남쪽 직진.** 시작 지점에서 마을 뒤편으로 돌아 걷기·달리기·점프를 시도한다. 옛길이 출구처럼 보이거나 암반을 타고 바로 넘어가면 위치와 조작을 기록한다. 능선 끝을 멀리 돌아가는 우회나 활공은 별도 확인 범위다.
- **SR-02 출발 흐름.** 우물과 가게를 들른 뒤 북서 길목 주민을 지나 큰길의 첫 조우로 이동하고 마을로 돌아온다. 출구를 쉽게 찾고 충돌과 카메라 걸림 없이 왕복할 수 있는지 본다.
- **SR-03 물가 샛길.** 우물에서 동북 어구 창고를 지나 호숫가로 걸어갔다가 돌아온다. 길이 계속 읽히고 양방향 통행에 걸림이 없는지 본다.

결과는 `항목 ID / 통과·실패·미수행 / 증상과 위치 / 입력 장치 및 첨부`로 기록한다. Unity 고정 카메라 비교를 수행했다. 실제 TPS 조작, 미니맵 갱신, Player 및 Addressables 빌드는 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

### 시작 마을 바깥 초지 식생

**2026-11-29 · 프리뷰 씬 저장.** 마을 북서 출구 바깥부터 B3 접근로 사이의 열린 구릉을 대상으로 잡았다. X1800–2350 / Z1038–1490 안에서 초지 비율이 높은 곳을 골라 기존 지표의 색과 암반 비중을 바꾸고, 완경사와 사면에 녹색 풀·마른 풀·억새·들꽃 군락을 나눴다. B3 경로 중심선 10m 이내와 수면 표본은 배치에서 제외하고 외곽 밀도를 서서히 낮췄다. 기존 ForestWest Terrain Detail 프리팹 4종과 RiverBasin 지표 레이어를 재사용했다. [권역별 설계와 원신·명조 사례](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#마을-바깥-초지와-권역-전이) · [저작 작업 파일](../../Tools/RiverBasinWorld/Rebuild/starter-meadow.cs.txt)

**Editor 저장본 검증.** `Terrain_3_2`와 `Terrain_4_2`에 기존 지형의 파생 에셋을 연결했다. 씬을 다시 읽어 초본 33,451개와 지표 가중치가 바뀐 5,451칸을 확인했다. 각 타일의 Terrain과 TerrainCollider가 동일 에셋을 참조하며 지형 높이 전체, 구멍, 수목 인스턴스가 원본과 일치했다. 적용 직전 저장본과 비교한 씬 변경은 두 타일의 Terrain과 TerrainCollider 참조 네 줄이다. 최종 Editor Console 오류는 0건이다. [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [저장본 검사](river-basin-starter-meadow-evidence/editor-checks.txt)

**고정 카메라 비교.** [북서 길 전](river-basin-starter-meadow-evidence/before-0.jpg) · [북서 길 후](river-basin-starter-meadow-evidence/saved-0.jpg) · [초지 근접 전](river-basin-starter-meadow-evidence/before-3.jpg) · [초지 근접 후](river-basin-starter-meadow-evidence/saved-3.jpg) · [조감 전](river-basin-starter-meadow-evidence/before-2.jpg) · [조감 후](river-basin-starter-meadow-evidence/saved-2.jpg)

**RB-MEADOW-01 · 사용자 테스트 대기.** RiverBasin4km의 마을 시작점에서 평소 키보드·마우스나 게임패드로 시작한다. 우물을 지나 북서 출구로 나가 B3 방향의 흙길을 따라가면서 길 좌우의 지표 색이 달라지는지 본다. 초지에서 마을을 향해 돌아오며 풀의 표시 거리가 끊겨 보이거나 길로 삐져나오는 곳, 시야가 답답한 곳을 기록한다. 결과는 `RB-MEADOW-01 / 통과·실패·미수행 / 위치와 실제 결과 / 입력 장치와 첨부`로 남긴다. 플레이 성능 계측은 미수행이다. 호안과 섬, B3 건너편, 성채와 다른 바이옴의 전이는 이후 권역별 적용 범위다. [월드와 아트 위키](../wiki/world-art.md)

### 시작 마을 초지 잔디 보정

**2026-12-01 · 참고 이미지에 맞춰 재작업하고 RiverBasin4km 지형 에셋에 저장.** 시작 마을 북서 출구에서 B3로 이어지는 초지(X 1800~2350, Z 1038~1490)에서 첫 보정 후에도 어두운 맨땅과 별개로 보이는 풀 포기가 크게 남았다. 낮은 잔디를 초지 전반에 이어 깔고, 밝은 연두와 짙은 녹색을 지표와 풀에 같은 흐름으로 배치했다. 기존 잎 메시를 낮고 넓게 적용하고, 밝은 띠에는 낮은 풀, 그늘 띠에는 조금 더 높은 풀의 비율을 높였다. B3 중심선 기준 10m 안쪽, 수면과 급경사는 새 초지 처리에서 제외했다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#마을-바깥-초지와-권역-전이) · [재질·프리팹·지표 레이어](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow)

**Unity 저장본 검사.** 두 타일의 새 지표색 6,948칸과 초본 합계 148,977개를 확인했다. 첫 보정본과 지형 높이·구멍·수목·억새·들꽃을 대조했고 TerrainCollider 참조와 도로 완충 범위를 검사했다. 같은 근접·길가 카메라에서 첫 보정본과 다시 비교했다. 참고 이미지보다 가까운 잎의 폭과 퍼지는 실루엣은 여전히 크게 읽힌다. [첫 보정 근접](river-basin-starter-meadow-evidence/soft-grass-near-after.jpg) · [재작업 근접](river-basin-starter-meadow-evidence/reference-near-after.jpg) · [재작업 지상](river-basin-starter-meadow-evidence/reference-eye-level-after.jpg) · [재작업 길가](river-basin-starter-meadow-evidence/reference-road-after.jpg) · [자동 검사](river-basin-starter-meadow-evidence/reference-checks.txt)

**RB-MEADOW-02 · 사용자 테스트 대기.** 기본 TPS 카메라로 우물에서 북서 출구를 지나 B3 방향 흙길을 걷고, 길 옆 초지로 들어갔다가 마을 쪽으로 돌아온다. 밑동이 지표에 자연스럽게 이어지고 키가 다른 군락과 꽃이 읽히는지, 달리면서 풀 표시가 튀거나 길을 가리는지 확인한다. 결과는 `RB-MEADOW-02 / 통과·실패·미수행 / 위치와 실제 결과 / 입력 장치와 첨부`로 남긴다. 실제 TPS 플레이와 프레임 비용은 미계측이다. [월드와 아트 위키](../wiki/world-art.md)

#### 기본 잔디 메시 교체 검토

현행 두 초지 프리팹은 `SM_Farm_MediumGrass_02_LOD0`를 공유한다. Astra와 첨부 After 및 현행 적용 화면을 대조한 결과, 밑동 한 점에서 방사형으로 눕는 긴 잎이 근접 구도의 주요 차이였다. After에서 찾아볼 실루엣은 발목 부근에 드러나는 가늘고 곧은 잎과, 몇 걸음 앞에서 포기 경계가 사라지는 낮은 바탕이다.

Unity 임시 장면에서 카메라와 배치를 고정해 기존 Farm 계열 네 종, Idyllic 카드와 LowPolyFantasyArena2를 비교했다. Farm 계열과 Idyllic 카드는 포기 윤곽이 반복됐다. LowPolyFantasyArena2의 [Grass_01.fbx](../../Assets/ExternalAssets/Environment/LowPolyFantasyArena2/Models/Nature/Grass_01.fbx)가 비교한 후보 중 세로로 선 잎이 가장 잘 드러났다. 같은 임시 잔디 재질과 높이에서 LOD1은 뾰족한 잎 끝을 유지했고 LOD2는 끝과 폭의 변화가 단순했다. 모델의 삼각형은 LOD0 353개, LOD1 210개, LOD2 90개이며 현행 메시의 84개와 비교했다. [현행 표본](river-basin-starter-meadow-evidence/mesh-review-current.jpg) · [Idyllic 표본](river-basin-starter-meadow-evidence/mesh-review-idyllic.jpg) · [LOD1 표본](river-basin-starter-meadow-evidence/mesh-review-upright-lod1.jpg) · [LOD2 표본](river-basin-starter-meadow-evidence/mesh-review-upright-lod2.jpg)

**판정 · 기본층 교체 권고.** LOD1 형태를 시각 기준으로 삼고 LOD2의 밀도와 비용을 별도 검증한다. 잔디와 지표의 국소 색을 맞춘 뒤 발목부터 몇 걸음 앞까지 풀의 윤곽이 어떻게 이어지는지 확인한다.

#### 직립 잔디 시험 구역

**2026-12-01 · RiverBasin4km 저장본에 시험 적용.** `Terrain_4_2`의 X 2127~2174 / Z 1208~1254 구역에서 기존 잔디 2,644개를 `Grass_01_LOD1`으로 교체했다. 외곽 6m에서 기존 풀과 섞이고 B3 중심선에서 11m 이상 떨어져 있다. 잎 끝과 밑동 톤을 낮추고 시험 구역 안 20칸의 밀도를 조정했다. 타일의 전체 개체 수와 지표 가중치, 높이·구멍, 수목·억새·꽃, 시험 구역 밖 잔디 배치를 Unity에서 대조했다. 시험 프리팹은 로컬 구매 원본의 LOD1 메시를 참조한다. [저장본 검사](river-basin-starter-meadow-evidence/upright-pilot-checks.txt)

**화면 비교.** 가까운 화면에서 옆으로 눕는 부채꼴이 줄고 뾰족하게 선 잎이 보인다. 원본처럼 부드럽게 이어지는 초원에 비해 시험 구역은 넓은 잎 면과 사이사이 지면이 선명하게 드러난다. 조감에서 보이는 격자 얼룩은 시험 전후 화면에 모두 나타난다. [근접 전](river-basin-starter-meadow-evidence/upright-pilot-near-before.jpg) · [근접 후](river-basin-starter-meadow-evidence/upright-pilot-near-after.jpg) · [낮은 카메라 전](river-basin-starter-meadow-evidence/upright-pilot-tps-before.jpg) · [낮은 카메라 후](river-basin-starter-meadow-evidence/upright-pilot-tps-after.jpg) · [조감 전](river-basin-starter-meadow-evidence/upright-pilot-overhead-before.jpg) · [조감 후](river-basin-starter-meadow-evidence/upright-pilot-overhead-after.jpg)

**RB-MEADOW-03 · 사용자 테스트 대기.** 마을에서 B3 방향으로 가다가 X 2158 / Z 1220 부근 초지에 들어가 정지와 달리기로 비교한다. 잎 끝이 가까이서 읽히고 몇 걸음 앞에서는 지표와 이어지는지, 시험 외곽에서 재질과 모양 차이가 튀는지 확인한다. 결과는 `RB-MEADOW-03 / 통과·실패·미수행 / 위치와 실제 결과 / 입력 장치와 첨부`로 남긴다. 실제 TPS 조작·프레임 비용은 미계측이며, 확대 적용 판단은 이 구역의 결과에 따른다. [월드와 아트 위키](../wiki/world-art.md)

#### 가늘고 짧은 잎으로 시험 재작업

사용자 검수에서 `Grass_01_LOD1`의 넓고 뾰족한 잎이 지면에서 솟는 창처럼 보였다. Astra가 뿌리를 분산한 짧은 곡엽 30개로 새 메시를 제작했다. Blender 5.2.2에서 삼각형 210개, 폭과 깊이 각각 0.976m, 최대 높이 0.241m를 확인했다. Blender MCP 연결이 끊겨 Blender 백그라운드 실행으로 저장했다. 현행 잔디 재질을 활용해 형상과 톤을 맞춘다. [Blender 원본](../../Tools/RiverBasinWorld/StarterMeadow/SM_StarterMeadow_SoftBlades.blend) · [Unity용 FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow/SM_StarterMeadow_SoftBlades.fbx)

기존 조감의 격자 얼룩은 초지 전용 레이어 2종의 흰색 텍스처가 에셋 참조로 저장되지 않아 생겼다. 단색 텍스처를 파일로 저장해 연결한 뒤 레이어 재임포트와 동일 조감에서 사라진 것을 확인했다. [격자 수정 전](river-basin-starter-meadow-evidence/upright-pilot-overhead-after.jpg) · [격자 수정 후](river-basin-starter-meadow-evidence/ground-texture-fixed-overhead.jpg)

**Unity 저장본 반영.** `Terrain_4_2` 시험 구역의 2,644개를 새 메시로 교체하고 기존 시험 칸에만 887개를 추가했다. 고정 카메라 전후와 반대 방향을 비교했다. 넓게 선 잎 면이 가늘고 휜 짧은 잎으로 바뀌었다. 참고 이미지에 비해 낮은 구도 전경의 피복이 성기다. 저장 씬에서 3,531개, 인스턴싱, 메시와 지표 텍스처 참조, 시험 범위, 높이·구멍·지표 가중치·수목·꽃·억새·충돌 연결을 확인했다. 실제 TPS 이동과 프레임 비용은 미계측이다. [같은 지표로 비교한 교체 전](river-basin-starter-meadow-evidence/soft-blade-mesh-before.jpg) · [교체 후](river-basin-starter-meadow-evidence/soft-blade-tps-after.jpg) · [근접](river-basin-starter-meadow-evidence/soft-blade-near-after.jpg) · [반대편](river-basin-starter-meadow-evidence/soft-blade-reverse-after.jpg) · [최종 조감](river-basin-starter-meadow-evidence/soft-blade-overhead-after.jpg) · [저장본 검사](river-basin-starter-meadow-evidence/soft-blade-checks.txt)

#### 조감에서 보이는 초지 색 띠 보정

**2026-12-01 · RiverBasin4km 저장본 반영.** 사용자 캡처에서 흙길 양옆이 연두·청록색 띠로 보였다. 초지 전용 단색 지표의 높은 가중치가 원인이었다. 두 전용 레이어에 기존 `Meadow`의 지표 텍스처를 재사용하고, 이전 가중치의 23%만 남겨 기존 초지·숲바닥·마른 초지 비중을 되돌렸다. 두 타일 6,948칸을 조정했으며 저장본의 전용 레이어 합계는 최대 22.7%다. 시험 잔디의 밑동과 잎끝 색도 지상 구도에서 맞췄다. [같은 조감 수정 전](river-basin-starter-meadow-evidence/ground-blend-overview-before.jpg) · [수정 후](river-basin-starter-meadow-evidence/ground-blend-overview-after.jpg) · [지상](river-basin-starter-meadow-evidence/ground-blend-eye-level-after.jpg)

**저장본 확인.** 두 타일에서 보정 영역 밖 지표 가중치의 차이는 0이다. 높이, 구멍, 수목, 콜라이더와 풀·억새·들꽃 배치를 확인했다. Unity 고정 화면 두 조감에서 띠가 사라졌다. 실제 TPS 이동은 사용자 테스트 대기다. [가까운 조감 전](river-basin-starter-meadow-evidence/ground-blend-detail-before.jpg) · [가까운 조감 후](river-basin-starter-meadow-evidence/ground-blend-detail-after.jpg) · [저장본 검사](river-basin-starter-meadow-evidence/ground-blend-checks.txt)

#### 플레이 탑뷰의 초지 실루엣 보정

플레이 위치 X 2293.3 / Z 1079에서 탑뷰 제보를 재현했다. 앞서 제작한 짧은 곡엽 시험 구역 밖이라 기존 부채꼴 메시가 양쪽 지형에 남아 있었다. 두 타일의 잔디 148,159개를 짧은 잎으로 교체하고 중복을 걷어 잔디가 있던 95,778칸을 유지했다. 첫 고정 탑뷰에서는 직립에 가까운 잎이 너무 적게 보여, Astra가 잎 끝이 옆으로 휘는 180삼각형 변형을 제작했다. 정사영 탑뷰에서 각 잎의 방향이 분산되는 것을 확인했다. Terrain Detail이 직접 참조할 수 있게 FBX를 좌표와 단위가 구워진 상태로 다시 내보냈고 Unity 임포트에서 1.027 × 0.241 × 1.107m를 확인했다. [제보 재현](river-basin-starter-meadow-evidence/top-view-repro-before.jpg) · [짧은 잎의 중간 비교](river-basin-starter-meadow-evidence/top-view-short-blade-intermediate.jpg) · [새 곡엽 Blender 탑뷰](river-basin-starter-meadow-evidence/top-view-canopy-blender.png) · [Blender 원본](../../Tools/RiverBasinWorld/StarterMeadow/SM_StarterMeadow_CurvedCanopy.blend)

**Unity 저장본 반영.** 같은 위치와 각도로 찍은 고정 탑뷰에서 방사형 포기가 줄고 흩어진 잎 끝이 보인다. 시험 구역과 지상 각도도 확인했다. 플레이 타이틀은 유지하고 별도 미리보기 씬에서 촬영했다. 실제 플레이 화면과 조명 상태는 추가 확인이 필요하다. 두 타일에서 기존 피복 칸, 꽃·억새 배치, 지형 높이·구멍, 지표 가중치, 수목과 콜라이더를 대조했다. 실제 TPS 이동과 프레임 비용은 미계측이다. [제보 위치 수정 후](river-basin-starter-meadow-evidence/top-view-repro-after.jpg) · [기존 시험 구역](river-basin-starter-meadow-evidence/top-view-former-pilot-after.jpg) · [지상](river-basin-starter-meadow-evidence/top-view-low-camera-after.jpg) · [조감](river-basin-starter-meadow-evidence/top-view-overview-after.jpg) · [저장본 검사](river-basin-starter-meadow-evidence/top-view-checks.txt)

#### 북서 출구 초지의 지상 피복 보강

**2026-12-06 · RiverBasin4km 저장본 반영.** Astra가 B3 접근로 옆 `Terrain_4_2`의 X 2102~2214 / Z 1169~1271 초지를 보강했다. 기존 곡엽 메시(포기당 180삼각형)를 재사용해 더 높고 폭이 넓은 잎이 겹쳐 보이도록 배치했다. 잎끝 명도와 밑동 색을 지표에 맞추고, 기존 백색 들꽃을 군락으로 보탰다. 추가 잔디와 꽃은 기존 잔디가 있던 범위 안에서 바깥으로 갈수록 성기게 배치했다. [잔디 프리팹·재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow/) · [파생 지형](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_4_2_NorthwestMeadow.asset)

저장 씬의 Terrain과 TerrainCollider가 같은 파생 지형을 참조한다. Unity 재로드에서 곡엽 12,908개와 꽃 배치값 626개가 추가되고 지표 가중치 430칸이 바뀐 것을 확인했다. 기존 잔디·억새 배열, 높이·구멍·수목은 일치했다. 변경된 식생 칸 중심은 B3 본선 중심선에서 최소 13.33m 떨어져 있고, 수면 삼각형과 교차한 칸 중심은 0개다. 같은 낮은 카메라의 전후 화면에서 노출 지표가 줄고 꽃 군락이 보인다. [전](river-basin-starter-meadow-evidence/ankle-before-0.jpg) · [후](river-basin-starter-meadow-evidence/ankle-after-0.jpg) · [역방향](river-basin-starter-meadow-evidence/ankle-after-1.jpg) · [탑뷰](river-basin-starter-meadow-evidence/ankle-after-2.jpg) · [경계 조감](river-basin-starter-meadow-evidence/ankle-edge-after-2.jpg) · [저장본 검사](river-basin-starter-meadow-evidence/ankle-checks.txt)

**RB-MEADOW-01 · 사용자 테스트 대기.** RiverBasin4km 시작 마을에서 평소 입력 장치로 북서 출구를 나와 B3 본선을 따라간다. 초지 중심 X 2158 / Z 1220 부근으로 들어갔다가 길로 복귀하며, 발밑에 잎이 겹쳐 읽히고 꽃이 무리로 보이는지 확인한다. 시선을 낮추고 경계를 왕복할 때 색 띠, 갑자기 나타나는 포기, 길을 가리는 잎이 보이면 위치와 화면을 남긴다. 실제 TPS 이동과 CPU·GPU 프레임 비용은 미계측이다. 회신 형식은 `RB-MEADOW-01 / 통과·실패·미수행 / 위치와 실제 결과 / 화면 또는 영상`이다.

#### 북서 출구 남쪽 사면의 잔디 피복 재작업

사용자 캡처에서 탑뷰의 잎은 가는 선으로 흩어지고, 낮은 구도에서는 황록색 지표가 잎 사이로 넓게 드러났다. Unity Scene 뷰의 X 2151.64 / Z 1057.16에서 왼쪽 노란 나무, 뒤쪽 절벽, 오른쪽 둔덕과 전경의 꽃 세 묶음을 대조해 촬영 사면을 찾았다. 앞서 보강한 북쪽 초지에서 약 163m 떨어진 `Terrain_4_2` 구간이다. 탑뷰는 같은 사면에서 꽃 위치를 기준으로 재구성했다. [낮은 구도 기준 화면](river-basin-starter-meadow-evidence/slope-before-0.jpg) · [탑뷰 기준 화면](river-basin-starter-meadow-evidence/slope-before-1.jpg)

**2026-12-06 · RiverBasin4km 저장본 반영.** Astra가 휘어진 잎 36가닥을 묶은 피복용 메시를 만들었다. 포기당 108삼각형이며, 잎은 낮게 휘는 형태와 위로 서는 형태를 섞었다. 사면의 기존 상층 잔디 4,365개를 걷고 새 잎 포기 19,425개를 배치했다. 작은 꽃 군락 506개를 보태고 큰 꽃 배치 33개를 줄였다. 새 지표 레이어는 기존 초지 텍스처를 재사용하고 잎 밑동과 색을 맞췄다. Blender 라이브 연결이 끊긴 뒤 별도 백그라운드 실행에서 원본 저장과 FBX 내보내기를 마쳤다. Terrain Detail이 읽는 메시 좌표에 축과 미터 단위를 적용하고 Unity 가져오기와 저장 화면을 확인했다. [Blender 원본](../../Tools/RiverBasinWorld/StarterMeadow/SM_StarterSlope_SweptLeaves.blend) · [Unity 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/StarterMeadow/SM_StarterSlope_SweptLeaves.fbx) · [파생 지형](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_4_2_StarterSlope.asset)

**저장본 확인.** 작업 범위 X 2059~2216 / Z 1038~1131 안에서 식생 8,032칸, 지표 883칸이 바뀌었다. 변경 식생 칸 중심과 B3 중심선은 최소 15.23m 떨어져 있고 수면과 교차한 칸 중심은 0개다. 지형 높이·구멍·수목과 콜라이더 연결, 북쪽 기존 보강 잔디 12,908개의 배열을 대조했다. 저장 씬에서 새 지형 참조 두 곳을 이전 GUID로 돌려 계산한 SHA-256은 작업 직전 해시와 일치했다. 동일 구도에서 식생을 숨긴 화면과 색이 유사한 픽셀의 비율은 낮은 전경 86.6% → 1.2%, 탑뷰 92.0% → 8.5%로 줄었다. 동일 카메라에서 얻은 색 비교 지표다. [낮은 구도 후](river-basin-starter-meadow-evidence/slope-after-0.jpg) · [탑뷰 후](river-basin-starter-meadow-evidence/slope-after-1.jpg) · [TPS 높이 고정 카메라](river-basin-starter-meadow-evidence/slope-after-2.jpg) · [도로와 경계](river-basin-starter-meadow-evidence/slope-edge.jpg) · [저장본 검사](river-basin-starter-meadow-evidence/slope-checks.txt) · [화면 차이 측정](river-basin-starter-meadow-evidence/slope-cover.txt)

**RB-MEADOW-02 · 사용자 테스트 대기.** RiverBasin4km 시작 마을 북서 출구에서 X 2152 / Z 1057 사면을 지나고 반대 방향으로 돌아온다. 평소 입력 장치로 시선을 낮췄다 높이며 전경과 중경의 잎이 이어지는지, 경계에서 잎과 색이 갑자기 끊기는지, 달리는 동안 프레임이 끊기는지 확인한다. 타일에 저장된 배치값과 메시로 계산한 전체 삼각형은 약 133만 개 늘었다. 실제 렌더링 삼각형과 CPU·GPU 프레임 시간은 미계측이다. 회신 형식은 `RB-MEADOW-02 / 통과·실패·미수행 / 위치와 실제 결과 / 화면 또는 영상`이다.

### 시작 골짜기 조감 보강

**2026-11-29 · RiverBasin4km 씬 저장.** 사용자 조감에서 근접 풀이 사라지고 마을부터 B3까지 비슷한 초록 면으로 읽혔다. 시작 골짜기 X1710–2740 / Z825–1550 중 일곱 지형 타일의 초지 가중치를 바꿨다. 서쪽은 능선의 암반과 발치 나무, 가운데는 황토빛 마른 초지와 열린 녹색 초지, 오른쪽은 젖은 호안·하안단구 수목으로 구분했다. 물가 전이는 수면 메시를 6m 간격으로 표본화해 정했다. [설계 정본](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#시작-골짜기-조감) · [저작 작업 파일](../../Tools/RiverBasinWorld/Rebuild/starter-valley.cs.txt)

**수목과 조망.** RiverBasinTerrain의 녹색·금색·동색 반응형 목서 프리팹 6종을 재사용해 11개 군락에 175그루를 배치했다. 새 인스턴스의 기존 저해상도 수관 메시를 먼 거리까지 표시해 조감에서도 군락이 남는다. 본선·물가 샛길의 경로 데이터 중심선 24m 이내와 작업마당 반경 105m, 수면 근처, 기존 충돌체 주변은 신규 수목 후보에서 제외했다. [Unity 조감 전](river-basin-starter-valley-evidence/before-overview.jpg) · [Unity 조감 후](river-basin-starter-valley-evidence/saved-overview.jpg) · [기존 Scene 뷰 전](river-basin-starter-valley-evidence/before-scene-view.jpg) · [기존 Scene 뷰 후](river-basin-starter-valley-evidence/saved-scene-view.jpg) · [길 높이 전](river-basin-starter-valley-evidence/before-ground.jpg) · [길 높이 후](river-basin-starter-valley-evidence/saved-ground.jpg)

**Editor 저장본 검증.** 지표 변경 18,528칸을 저장하고 적용 계획과의 레이어 가중치 최대 오차 0.0020을 확인했다. 일곱 타일의 높이·구멍·기존 지형 수목·근접 초본 밀도와 TerrainCollider 연결을 대조했다. 신규 수목 영속 ID 175개 중 누락·중복은 0건이다. 씬의 기존 오브젝트 삭제 0건, 기존 오브젝트 변경은 지형 참조 14줄과 루트 목록 추가 1건이다. Editor Console 오류는 0건이다. [검사 기록](river-basin-starter-valley-evidence/editor-checks.txt) · [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [마른 초지 레이어](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Layers/StarterDryMeadow.terrainlayer)

**RB-VALLEY-01 · 사용자 테스트 대기.** RiverBasin4km 시작 상태에서 마을→북서 출구→B3 본선과 마을→목선 수선터를 각각 왕복한다. 조감에서 능선·초지·호안이 구분되는지, 지상에서 수관이 튀거나 길과 전투 시야를 가리는지 확인한다. 문제가 있으면 `RB-VALLEY-01 / 통과·실패·미수행 / 위치와 실제 결과 / 입력 장치와 첨부`로 남긴다. 실플레이의 벌목·저장 복원과 이동 성능 계측은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

### 시작 골짜기 조감 보강

**2026-11-29 · 프리뷰 씬 저장.** 사용자 조감에서 근접 초본이 표시 거리 밖으로 사라져 골짜기가 한 색의 초록 평원으로 읽혔다. 마을·B3 접근로·강변을 포함한 X1710–2740 / Z825–1550 범위에서 지표를 다시 구성했다. 서쪽 능선 사면에는 암반과 수목 발치의 어두운 지표를, 길 양쪽 빈터에는 기존 초지 텍스처에서 파생한 마른 초지를, 수면 가장자리에는 자갈과 젖은 지표를 넣었다. 능선 발치와 하안단구에 목서 175그루를 11개 군락으로 배치했다. B3 길과 물가 샛길, 마을 마당은 중심부를 비웠다. 새 수목의 기존 저해상도 메시 LOD가 조감 거리에서도 유지되게 설정했다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#시작-골짜기-조감) · [저작 작업 파일](../../Tools/RiverBasinWorld/Rebuild/starter-valley.cs.txt)

**Editor 저장본 검증.** TerrainData 파생본 7장에 지표 가중치 18,528칸을 적용했다. 씬을 다시 읽어 지형 높이 전체, 구멍, 기존 수목과 근접 초본 지도, TerrainCollider 참조를 원본과 대조했다. 수목 영속 ID 175개에 누락·중복이 없었고, 최종 Console 오류는 0건이다. 적용 직전 씬과 파일 ID 단위로 비교해 기존 오브젝트 삭제 0개와 새 군락 루트·지형 참조의 변경을 확인했다. [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [지표 레이어](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Layers/StarterDryMeadow.terrainlayer) · [저장본 검사 기록](river-basin-starter-valley-evidence/editor-checks.txt)

**고정 카메라 비교.** [골짜기 조감 전](river-basin-starter-valley-evidence/before-overview.jpg) · [골짜기 조감 후](river-basin-starter-valley-evidence/saved-overview.jpg) · [열린 Scene 뷰 전](river-basin-starter-valley-evidence/before-scene-view.jpg) · [열린 Scene 뷰 후](river-basin-starter-valley-evidence/saved-scene-view.jpg) · [길 높이 전](river-basin-starter-valley-evidence/before-ground.jpg) · [길 높이 후](river-basin-starter-valley-evidence/saved-ground.jpg)

**RB-VALLEY-01 · 사용자 테스트 대기.** RiverBasin4km에서 마을 남쪽 조감으로 능선·열린 초지·강가가 각각 읽히는지 확인한다. 이어서 마을 시작점에서 평소 입력으로 북서 출구를 지나 B3 방향을 왕복하며 길 가림, 수목 근접 접지, 원경 LOD가 한꺼번에 바뀌는 지점을 본다. 결과는 `RB-VALLEY-01 / 통과·실패·미수행 / 위치와 증상 / 입력 장치와 첨부`로 기록한다. 실제 TPS 이동과 원경 수목의 성능 계측은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

### 표시한 외곽 평원 식생

**2026-11-29 · 첨부 표시 구역 확장.** 열린 Scene 뷰에서 표시선을 지형에 투영했다. 서쪽 수로 양안과 능선 바깥, B3 접근부의 빈 구릉, 성채 남쪽과 동쪽의 강 건너 완경사를 이어 저작했다. 시작 골짜기의 마른 초지 레이어와 녹색·금색·동색 목서를 재사용했다. 수면 메시의 거리에 따라 젖은 호안을 만들고, 나무는 물에서 조금 물러선 지형에 묶었다. 기존 길 중심선과 실제 노면 메시, 성채 부지와 시작 마을 작업마당을 배치에서 보호했다. [설계 정본](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#수로와-성채-남쪽-평원) · [저작 작업 파일](../../Tools/RiverBasinWorld/Rebuild/starter-valley.cs.txt)

**씬 저장과 Editor 검증.** 14개 지형 타일에 지표 가중치 41,546칸을 반영하고 기존 목서 6종으로 수목 268그루를 22개 군락에 배치했다. 저장본에서 초기 지형과 높이·구멍·근접 초본·기존 수목의 일치 및 TerrainCollider 참조를 확인했다. 신규 수목의 영속 ID 누락·중복과 최종 Editor Console 오류는 각각 0건이다. 기존 Scene 뷰와 양쪽의 길 높이 고정 구도를 비교했다. 실제 TPS 통행과 프레임 비용은 미계측이다. [조감 전](river-basin-marked-fields-evidence/before-scene-view.jpg) · [조감 후](river-basin-marked-fields-evidence/saved-scene-view.jpg) · [서쪽 지상](river-basin-marked-fields-evidence/saved-west-ground.jpg) · [강 건너 지상](river-basin-marked-fields-evidence/saved-east-ground.jpg) · [저장본 검사](river-basin-marked-fields-evidence/editor-checks.txt) · [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

**RB-MARKED-01 · 사용자 테스트 대기.** RiverBasin4km 시작 상태에서 B3로 이동하고 서쪽 수로와 성채 남쪽 평원이 보이는 지점에서 각각 둘러본다. 높은 시점에서는 군락과 열린 들판, 젖은 호안이 구분되는지 확인한다. 정상 TPS로 도로를 따라가며 수관 가림과 길 가장자리의 통행 여부를 본다. `RB-MARKED-01 / 통과·실패·미수행 / 위치와 실제 결과 / 입력 장치와 첨부`로 기록한다. [월드와 아트 위키](../wiki/world-art.md)

### 시작 마을 주변 반응형 식생

- **BUG-SV-01 · S3 · 사용자 제보.** “시작의 마을 진입 후, 보여지는 식생들이 파괴 가능한 환경 식생이 아니야.” 시작 마을에 들어가 일반 수목과 관목에 접근해 기본 공격했을 때 기존 벌목·환경 파괴가 동작하는 것이 기대 결과다. 사용자 캡처 1건을 받았으며 재현 빈도, 회귀 시점, 사용 무기·저장 슬롯·입력 장치는 미확인이다.

- **구현 반영.** 시작 필드 계층 전체와 마을·서안길 인접 구간(X 2200~2520, Z 875~1125)의 직접 배치 식생을 점검했다. 목서 4종 99그루는 기존 반응형 벌목 프리팹으로 교체했다. 관목 67개와 꽃·갈대·억새 31개는 기존 인스턴스에 환경 반응을 연결했다. 꽃·갈대에 기존 바람·알파 설정을 복사한 반응형 재질 2개를 추가했다. 충돌체가 있는 갈대의 형상은 연료 소진 후에도 유지된다. 같은 구간에 지형 수목 인스턴스는 없었고, 실물 메시가 없는 키 큰 풀 인스턴스 4개는 전환 대상에서 제외했다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [목서 프리팹](../../Assets/03.Prefabs/Environment/ReactiveTrees) · [식생 저작 지침](../../Assets/docs/guide/REACTIVE_ENVIRONMENT_AUTHORING_GUIDE.md)
- **Editor 구성 검사 통과.** 교체 전후 목서의 월드 변환, LOD 메시와 전환 높이가 일치했다. 저장 후 씬을 다시 열어 대상 197개의 날씨·표면·피격 구성과 씬 배치 ID를 검사했다. 구성 오류와 중복 ID는 0건이었다. [적용 후 Scene View](../../output/harness/20261129-111026-0aec023a/starter-vegetation-scene-view.png)
- **사용자 테스트 대기.** `SV-01` 테스트 슬롯으로 시작의 마을에 들어가 우물·서안길 목서 줄기를 기본 공격한다. 피격과 벌목이 진행되고 쓰러진 자리와 이동 충돌이 일치하는지 확인한다. `SV-02` 같은 경로에서 관목·갈대에 불과 비가 닿을 때 젖음·연소·그을림을 확인한다. 실패 시 항목 ID, 시작 상태와 입력 장치, 위치, 화면 또는 Console 로그를 남긴다.

- **BUG-SV-01 · 구현 반영.** 기본 시작 맵 RiverBasin4km에서 관목에는 연소·젖음만 연결돼 있었고, 서안의 나무 3그루와 B3 방향 단구의 나무 80그루가 기존 전환 범위에서 빠져 있었다. 해당 나무를 기존 벌목 목서 프리팹으로 교체하고 배치 위치·회전·수관 높이를 맞췄다. 호숫가 큰 나무와 자작나무는 벌목 가능한 목서로 교체되어 외형이 달라진다. 기존 목서 관목 67개와 서안 관목 1개는 원래 외형을 유지하고 내구도가 소진되면 지상부가 사라지도록 연결했다. 기존 관목의 저장 정의 ID와 배치 ID를 유지했다. [시작 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [목서 관목 프로필](../../Assets/10.Datas/Environment/Profiles/BreakableOsmanthusShrub.asset) · [서안 관목 프로필](../../Assets/10.Datas/Environment/Profiles/BreakableValleyShrub.asset)
- **BUG-SV-01 · Editor 검사 통과.** 수정 대상 151개에서 유효한 파괴 정의와 전투가 조회하는 레이어의 피격 Collider를 확인했다. 저장 YAML에서 기존 배치 ID 663개 유지, 신규 84개, 중복 0개를 확인했다. 격리된 Editor 씬에서 대표 나무 1개와 두 관목 유형에 피해를 주어 등록·내구도 감소·파괴 형상 전환·환경 원장 재반입을 확인했다. 종전 관목 기록을 재반입한 경우에도 젖음 값이 복원되고 파괴가 진행됐다. 이번 작업 전 미커밋 씬 사본 36,192,486바이트는 `output/StarterVegetationBug/RiverBasin4km-before.unity`에 보존했다.
- **BUG-SV-01 · 사용자 테스트 대기.** Editor의 새 플레이 세션에서 테스트 슬롯으로 시작의 마을에 들어간다. 평소 입력으로 서안 돌담 근처 큰 나무와 관목, B3 방향 단구의 목서 줄기를 기본 공격한다. 나무는 누적 타격 뒤 벌목되고 관목은 파괴 뒤 사라져야 한다. 같은 슬롯을 다시 불러와 파괴 상태를 확인한다. `BUG-SV-01 / 통과·실패·미수행 / 위치와 실제 결과 / 입력 장치와 화면 또는 로그`로 기록한다.

### 호수 마을 시작 필드 재설계

**2026-11-27 설계 작성.** 원신 몬드 서장, 젤다 시작의 대지, 명조 1.0 황룡 도입부를 참고했다. 남쪽 출발에서 우물 곁 작업마당으로 시선을 모으고, 동북 방향의 어구 작업길과 서안의 버드나무 섬을 차례로 발견하도록 계획했다. 북서 출구는 B3 본선으로 이어지는 다른 선택으로 두었다. [설계 정본](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

**프리뷰 씬 반영.** 작업마당을 다져진 흙과 양쪽 낮은 돌담으로 묶고, 우물을 X 2321.3 / Z 965.6으로 옮겼다. 시작점은 X 2317.4 / Z 958.8이다. 실제 TPS 초기화에서 카메라가 북쪽을 향하므로, 시작 방향을 별도로 강제하는 대신 마당 입구의 위치를 조정했다. 서안길 초입에 보트 창고·나룻배·건조대를 배치하고, 길 중간의 목서 군락과 바위에서 기존 둔덕까지 시선을 이었다. 서안에서는 수선 소품과 갈대를 입수로 옆에 모았다. 새 배치는 `RiverBasin · 호수 마을 시작 필드` 계층에 저장했다. 기존 환경 프리팹과 흙길 재질을 재사용했고 작업마당 메시를 권역 에셋으로 저장했다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [작업마당 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterFieldSurface.asset)

**Unity Editor 검사.** 보행 캡슐 표본 4,286곳에서 신규 소품 및 이동한 우물과 겹침이 없었다. 플레이어를 제외한 시작 카메라 앞 구체 레이 적중 0개, 새 계층의 누락 스크립트·메시·지원되지 않는 재질 0개다. 기존 NavMesh에서 우물 갈림과 북서 출구에는 완전 경로가 있었고, 서안 조망과 얕은 물 진입 두 지점은 변경 전 배치에서도 2m 내 NavMesh 표본이 없었다. 서안의 각진 수면 명암은 고정 화면에서도 여전히 보인다. [Editor 검사](river-basin-starter-field-evidence/editor-checks.txt) · [같은 조감 전](river-basin-starter-field-evidence/before-overview.jpg) · [후](river-basin-starter-field-evidence/after-overview.jpg) · [서안길 전](river-basin-starter-field-evidence/before-lane.jpg) · [후](river-basin-starter-field-evidence/after-lane.jpg) · [섬 공개](river-basin-starter-field-evidence/after-island.jpg)

**Editor Play 시작 화면 확인.** 입력 없이 시작해 플레이어가 X 2317.400 / Y 36.007 / Z 958.800에 접지하고 기본 북향 카메라에 작업마당·우물·양쪽 길이 들어오는 것을 확인했다. Console에는 작업 구역 밖 `Terrain_0_3`의 수목 원본과 ID 표 불일치 예외 1건이 있었다. 이 지형과 ID 표는 이번 배치에서 편집하지 않았다. Play를 종료했고 저장 슬롯 파일 5개의 해시와 열린 씬·디스크 씬의 일치를 확인했다. 연속 이동 입력은 미수행이다. [실제 TPS](river-basin-starter-field-evidence/play-start.jpg) · [시작 좌표](river-basin-starter-field-evidence/play-start.txt) · [종료 확인](river-basin-starter-field-evidence/editor-session.txt)

**창고 앞 목선 배치 보정.** 사용자 지적을 반영해 마을 초원에 추가한 나룻배를 제거하고, 보트 창고 인스턴스는 기존 소형 목조 건물을 사용하는 어구 창고로 교체했다. 건조대는 출입구 옆에 두고 서안 수선터의 기존 목선은 유지했다. 저장본 Editor Play의 고정 카메라에서 창고 앞에 선박이 없는 것을 확인했고, 보행 캡슐 표본 4,286곳에서 새 겹침은 0건이다. [수정 화면](river-basin-starter-field-evidence/work-shed-play-lane.jpg) · [보정 검사](river-basin-starter-field-evidence/work-shed-checks.txt)

**건조대 빨래 Magica Cloth.** 우물 곁 (2330 / 970.2)과 어구 창고 옆 (2356.6 / 982.2) 건조대에 각각 독립된 삼베 세 장을 연결했다. 기존 메시와 삼베 재질을 사용해 천을 나무 틀에서 분리했다. 설산 본성 깃발의 MeshCloth와 방향성 기류를 참고해 윗단을 고정하고, 건조대 두 곳에 작은 바람 구역을 하나씩 배치했다. Editor Play 194프레임에서 여섯 장이 초기화됐고, 고정 정점의 변위는 0mm, 아랫단의 시작 표본 대비 최대 이동은 천마다 2.9~9.6cm였다. 이전부터 기록된 `Terrain_0_3` 수목 ID 예외가 다시 나왔고, 빨래 초기화 오류는 없었다. Play 종료 후 저장 슬롯 5개의 해시가 일치했다. [설산 기준](snow-fortress.md#본성-실내-소품과-깃발) · [우물 곁 천](river-basin-starter-field-evidence/laundry-final-0-b.jpg) · [창고 옆 천](river-basin-starter-field-evidence/laundry-final-1-b.jpg) · [실측](river-basin-starter-field-evidence/laundry-final-magica-play.txt)

**RB-START-04 · 사용자 테스트 대기.** 기본 프리뷰를 Play하고 두 건조대의 양쪽에서 빨래를 5초씩 본다. 윗단이 가로봉에 붙고 아랫단의 움직임이 장마다 조금씩 다르며, 천이 갈라지거나 나무를 뚫고 튀는 흔들림이 없는지 확인한다.

**북서 출구 돌담과 나무 배치 보정.** 기존 노란 잎 나무 `TGV_Hero_Tree_01A`의 뿌리가 민가 뜰 돌담을 가로지르고 있었다. 나무를 뜰 안쪽 약 6.2m 옮기고 줄기 밑동을 지면에 맞췄다. 돌담과 줄기 충돌 경계의 간격은 1.91m이며 북서 출구의 보행 캡슐 828곳에서 나무와 겹치지 않았다. 동일 위치의 Editor 화면으로 뿌리 접지를 확인했다. 연속 조작은 미수행이다. [변경 전](river-basin-starter-field-evidence/tree-wall-before.jpg) · [변경 후](river-basin-starter-field-evidence/tree-wall-after.jpg) · [실측](river-basin-starter-field-evidence/tree-wall-checks.txt)

**호수 마을 생활 소품 재제작.** Astra와 Blender MCP로 손수레·나무 대야·뚜껑 달린 통·짚더미·통나무를 만들고, 민가 뜰과 마을 길의 기존 배치 8곳에 연결했다. 곡면을 세분하고 나무판 이음, 철띠, 바퀴 살과 짚줄기를 실루엣으로 표현했다. ImageGen으로 목재·나이테·철·짚 아틀라스를 만들고 얕은 반사의 URP Lit 재질 네 개에 연결했다. 보행 회랑 캡슐 표본 4,545곳에서 새 충돌체 겹침 0건이다. [Blender 원본](../../ArtSource/WorldCities/LakeVillage/LakeStarterProps.blend) · [ImageGen 아틀라스](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeStarterProps/LakeStarterProps_Albedo.png) · [배치와 충돌 검사](river-basin-starter-props-evidence/editor-checks.txt)

**생활 소품 근접 검증.** Blender에서 다섯 형태를 확인했다. 짚더미는 초기 Unity 화면에서 가운데로 잔디가 많이 보여 낮은 중심부와 가는 겉줄기로 다시 정리했다. 최종 저장본 Editor Play에서 여덟 배치의 접지·충돌체·ImageGen 재질을 확인하고 정오 고정 화면을 남겼다. 재질의 Smoothness는 0.05~0.19이며 커스텀 셰이더는 사용하지 않았다. 기존 `Terrain_0_3` 수목 ID 예외가 다시 나왔다. Play 이후 저장 슬롯 파일 다섯 개의 해시는 일치했다. [Blender 화면](river-basin-starter-props-evidence/blender-viewport.png) · [제작 전](river-basin-starter-props-evidence/before-overview.jpg) · [최종 배치](river-basin-starter-props-evidence/final-all.jpg) · [정오 근접](river-basin-starter-props-evidence/final-details.jpg) · [Play 검사](river-basin-starter-props-evidence/play-checks.txt)

**RB-START-05 · 사용자 테스트 대기.** 프리뷰를 Play하고 민가 뜰 (2301 / 976)에서 손수레, 나무 대야, 통과 짚더미를 기본 TPS로 둘러본다. 햇빛을 받는 곡면의 반사, 처마 그늘 안에서 재질이 구분되는지, 민가 계단과 북서 출구 사이가 자연스럽게 통행되는지 확인한다.

**갈림길 시설과 가게 차양 재제작.** Astra와 Blender MCP로 화살표 표지판, 목책, 기둥 등잔, 가게 삼베 차양 네 종을 제작했다. 표지판 두 개는 북서 B3와 동북 물가의 진행 방향을 각각 가리킨다. 북서 민가의 분절 목책은 연속 가로널로 교체하고 길 어깨 안으로 물렸다. 북서 출구와 서안 내리막의 새 등잔은 기존 시각 제어에 연결했다. 가게 차양은 기존 기둥을 활용하고 벽등을 삼베 아래로 내렸다. 기존 목재·철 재질과 새 ImageGen 석재·앰버 유리·삼베 재질을 사용했다. [Blender 원본](../../ArtSource/WorldCities/LakeVillage/LakeStarterFixtures.blend) · [재질 아틀라스](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeStarterFixtures/LakeStarterFixtures_Albedo.png) · [Editor 배치 검사](river-basin-starter-fixtures-evidence/editor-checks.txt)

**시설 검증.** Blender에서 네 모델을 확인했다. Unity에서는 보행 표본 4,321곳에서 새 시설과 겹침 0건을 확인했고, 표지 방향과 등잔 위치를 보정한 뒤 북서길 1,085곳을 다시 검사했다. 차양 장선과 기존 두 기둥의 수평 편차는 각각 5mm이며, 천 전면을 가로대에 맞춰 내려 재임포트했다. Editor Play 12:00에 두 길가 등잔이 꺼지고 22:00에 유리 발광과 점광이 켜졌다. 저장 파일 5개 해시는 일치했다. 기존 `Terrain_0_3` 수목 ID 예외는 다시 확인됐다. [Blender 화면](river-basin-starter-fixtures-evidence/blender-review.png) · [표지판](river-basin-starter-fixtures-evidence/day-signs.jpg) · [목책과 등잔](river-basin-starter-fixtures-evidence/night-fence-lamp.jpg) · [가게 차양](river-basin-starter-fixtures-evidence/day-shop.jpg) · [Play 검사](river-basin-starter-fixtures-evidence/play-checks.txt)

**RB-START-06 · 사용자 테스트 대기.** 기본 TPS에서 우물과 북서 출구를 오가며 표지판이 길 방향과 맞는지, 목책이 중간에서 끊겨 보이지 않는지 확인한다. 22:00에는 북서 출구와 서안 내리막의 등잔빛을 보고, 가게 앞에서는 삼베 차양과 기둥 접합부를 양쪽에서 확인한다.

**2026-11-28 환경 에셋 제작 스킬.** 호수 마을의 조달·재제작·배치·인수 경험을 스킬로 정리했다. 곡면과 무광 재질, 표지 방향·등잔 연동, 차양의 접합, 뿌리 접지, 독립 천 패널과 MagicaCloth2 검증을 항목별 참조에 뒀다. 저장소 정본과 Codex 사용자 설치본의 파일 해시를 대조했다. 이번 단계는 제작 절차를 정리하는 문서 작업이다. [스킬 정본](../../.claude/skills/uplayground-environment-assets/SKILL.md) · [항목별 제작과 인수](../../.claude/skills/uplayground-environment-assets/references/production.md)

**사용자 테스트 대기.** `RiverBasin4km` 프리뷰에서 저장 불러오기 없이 시작한다. 기본 TPS, 지도·마커 숨김, 12:00과 22:00을 각각 사용하고 입력 장치를 기록한다. 실제 수영·미술 인수와 출발 시각별 길 찾기는 이 검증에 남는다.

| 항목 | 절차와 판정 |
|---|---|
| RB-START-01 | 움직이기 전 프레임에서 처음 향하고 싶은 곳을 말하고 30초 동안 직접 이동한다. 우물·작업마당까지 이어지는 발밑과 건물 출입면을 알아볼 수 있는지 확인한다. |
| RB-START-02 | 우물에서 동북쪽을 선택한다. 먼저 눈에 띈 단서와 멈칫한 지점을 기록한다. 시작 후 3분 내 섬이 보이는 위치에 도달하는지, 물가에서 마을 방향을 다시 찾는지 확인한다. |
| RB-START-03 | 우물에서 북서쪽을 먼저 선택해 B3 접속부까지 갔다가 되돌아온다. 입구를 찾는 데 지도나 물가 방문이 필요한지, 걷기·달리기와 카메라 회전에 길막·당김이 있는지 확인한다. |

`항목 ID / 시간대·입력 장치 / 통과·실패·미수행 / 실제 결과와 위치 / 화면 또는 로그`로 기록한다.

### 호수 마을 첫 방문 아트 패스

**2026-11-25 프리뷰 씬 반영.** 북서 출구 접속부, 마을 안쪽, 서안 물가까지 작업했다. 첫 방문자가 마을 지붕과 우물에서 방향을 잡고, 둔덕을 넘으면 수면과 버드나무 섬을 발견하는 구성을 확인했다. 마커 없는 야간 초견 길 찾기와 미술 인수는 **사용자 테스트 대기**다. 섬을 정면으로 보는 고정 구도에서 수면의 각진 명암 경계가 보인다. 장마·안개, 지면 전체 마감, 월드 Bake와 정규 월드 등록 후의 시작 동선은 이번 검증 범위 밖이다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [직전 북서 출구 검증](river-basin-local-defects-evidence/final-sections-play.txt) · [월드와 아트 위키](../wiki/world-art.md)

| 지점 | 월드 X / Y / Z (m) | 변경과 확인 결과 | 같은 구도 |
|---|---|---|---|
| 첫 조망 | 이전 Player (1706.967 / 51.925 / 1832.472), 새 시작 접지 (2311.000 / 35.958 / 953.000), 기본 카메라 (2311.000 / 38.578 / 948.149) | 기존 직접 Play는 B1 접근부에서 시작했다. 프리뷰 Player와 초기 카메라 배치를 마을 남쪽으로 옮겼다. 입력 전 기본 TPS에서 목서와 지붕, 우물, 배경 설산이 보인다. 약 7m 이동해 우물 쪽으로 시선을 돌리면 가게와 지붕 사이의 물가 방향 흙길이 드러난다. 수면은 둔덕을 지난 뒤 열린다. | [고정 전](river-basin-lake-village-evidence/before-fixed-arrival.jpg) · [고정 후](river-basin-lake-village-evidence/final-fixed-arrival.jpg) · [기본 TPS](river-basin-lake-village-evidence/final-nw-play-0.jpg) · [몇 걸음 뒤](river-basin-lake-village-evidence/final-nw-play-1.jpg) |
| 어부집 출입면 | 계단 기준 (2318.959 / 36.268 / 951.068), 기존 배 (2319.190 / 35.805 / 952.355) | 문을 가로막던 목선 메시를 분리했다. 가게의 기존 석재 계단으로 단을 낮춰 문턱과 지면을 이었다. 가상 패드로 아래 계단에 올랐다가 우물 쪽으로 돌아왔다. | [전](river-basin-lake-village-evidence/before-fixed-fisher.jpg) · [후](river-basin-lake-village-evidence/final-fixed-fisher.jpg) · [계단 TPS](river-basin-lake-village-evidence/final-fisher-play-3.jpg) |
| 가게 출입면 | 차양 기둥 하단 (2339.128 / 35.952 / 963.561), (2334.974 / 35.962 / 964.910), 상자 (2339.950 / 35.991 / 963.180), 통 (2340.580 / 35.982 / 962.370) | 떠 있던 차양 기둥 두 개의 밑단을 약 0.4m 늘려 지면에 묻었다. 상자와 통을 차양 옆으로 모았고 골목에서 가게 문턱까지 흙길을 덧댔다. 낮 Play에서 문 앞마당을 거쳐 동북 골목으로 나갔다. | [전](river-basin-lake-village-evidence/before-fixed-shop.jpg) · [후](river-basin-lake-village-evidence/final-fixed-shop.jpg) |
| 북서 출구 | 울타리 기둥 (2309.250 / 35.962 / 976.250), (2307.430 / 35.969 / 979.280), B3 접속부 보행 (2277.282 / 37.372 / 1021.162) | 끊어져 보이던 울타리 두 모듈의 방향과 위치를 맞췄다. 손수레와 자루를 울타리 안쪽 집 방향에 모았다. 입구 등잔 옆에서 기존 흙길이 이어지고 배치 뒤에도 B3 방향으로 걸어 나가 다시 돌아올 수 있었다. | [마을 쪽 전](river-basin-lake-village-evidence/before-fixed-nw-village.jpg) · [마을 쪽 후](river-basin-lake-village-evidence/final-fixed-nw-village.jpg) · [B3 연결 Play](river-basin-lake-village-evidence/final-nw-play-7.jpg) |
| 우물에서 서안 | 흙길 시작 (2319.500 / 36.040 / 971.500) → 끝 (2474.000 / 22.758 / 1068.000) | 기존 흙길 재질의 가장자리를 퍼뜨려 우물 갈림길, 가게 골목, 서안 내리막을 연결했다. 서안 길 길이는 207.0m다. | [골목 전](river-basin-lake-village-evidence/before-fixed-lane.jpg) · [골목 후](river-basin-lake-village-evidence/final-fixed-lane.jpg) · [내리막 전](river-basin-lake-village-evidence/before-fixed-bank-approach.jpg) · [내리막 후](river-basin-lake-village-evidence/final-fixed-bank-approach.jpg) |
| 섬 조망과 물가 | 고정 카메라 (2454.000 / 29.450 / 1079.700), 새 등잔 접지 (2450.600 / 28.778 / 1078.500), 수선 자리 목선 (2468.200 / 23.993 / 1064.350) | 시야를 막던 목서 두 그루와 관목 세 개를 옮겼다. 목서 한 그루는 마을 가장자리, 나머지 식생은 서안 양옆에 두었다. 표지와 시각 연동 등잔을 길 어깨에 두고, 물가까지 내려가며 수면과 섬이 함께 보이는 것을 확인했다. | [전](river-basin-lake-village-evidence/before-fixed-island.jpg) · [후](river-basin-lake-village-evidence/final-fixed-island.jpg) |

[인스턴스와 메시 좌표 기록](river-basin-lake-village-evidence/changes.txt) · [고정 카메라 좌표](river-basin-lake-village-evidence/final-fixed-cameras.txt) · [파생 메시 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinLakeVillagePass.asset)

**Editor 정적 검사.** 흙길 세 메시의 정점 2,744개가 지형보다 4.3cm 높고 길 자체의 충돌체는 0개다. 지름 0.70m 캡슐로 서안 중심 228곳과 북서 출구 중심 76곳을 검사해 지형 외 겹침 0곳을 확인했다. 가게 차양, 어부집 벽, 석재 계단, 배의 렌더와 충돌 메시가 일치한다. 계단의 두 수직 레이가 각각 Y 36.236m와 36.045m의 돌 디딤면에 닿았다. Terrain 64개와 누락 스크립트 0개를 확인했다. [검사 로그](river-basin-lake-village-evidence/editor-checks.txt)

**낮 Editor Play 연속 입력.** 저장본에서 시작해 게임 시각만 12:00으로 맞췄다. 실제 Input System의 가상 Gamepad 왼쪽·오른쪽 스틱을 사용했다. 북서 출구 왕복, 어부집, 물가 세 구간은 같은 Play의 연속 이동이며 위치 재설정은 0회다. 시작 사진은 좌우 스틱을 넣기 전에 촬영했다. [기존 Play 시작 화면](river-basin-lake-village-evidence/initial-start.jpg) · [기존 시작 좌표](river-basin-lake-village-evidence/initial-start.txt) · [새 시작 좌표와 초기 카메라](river-basin-lake-village-evidence/saved-start.txt)

| 구간 | 결과 | 실제 화면과 입력 기록 |
|---|---|---|
| 시작 → 북서 출구 → 우물 곁 | (2311.000 / 35.958 / 953.000)에서 시작했다. 울타리와 등잔 곁을 지나 B3 흙길의 (2277.282 / 37.372 / 1021.162)까지 걷고 마을로 되돌아왔다. 왕복 153.60m. | [울타리와 출구](river-basin-lake-village-evidence/final-nw-play-3.jpg) · [접속](river-basin-lake-village-evidence/final-nw-play-7.jpg) · [입력 로그](river-basin-lake-village-evidence/final-nw-play.txt) |
| 우물 곁 → 어부집 → 우물 곁 | (2318.541 / 36.149 / 951.963)의 계단을 밟고 마을 중심으로 돌아왔다. 왕복 36.84m. | [계단](river-basin-lake-village-evidence/final-fisher-play-3.jpg) · [입력 로그](river-basin-lake-village-evidence/final-fisher-play.txt) |
| 우물 곁 → 가게 앞마당 → 물가 | (2434.314 / 35.801 / 1053.264)에서 수면과 굽는 내리막이 보인다. (2456.278 / 27.260 / 1079.385)에서 버드나무 섬과 얕은 물가로 이어지는 길이 한 화면에 들어온다. (2472.135 / 23.096 / 1068.895)의 얕은 물까지 215.63m를 이동했고 비접지 표본은 0이다. | [가게 앞](river-basin-lake-village-evidence/final-bank-play-4.jpg) · [내리막](river-basin-lake-village-evidence/final-bank-play-11.jpg) · [섬](river-basin-lake-village-evidence/final-bank-play-14.jpg) · [얕은 물 도달](river-basin-lake-village-evidence/final-bank-play-17.jpg) · [입력 로그](river-basin-lake-village-evidence/final-bank-play.txt) |

**해질녘 고정 화면.** 18:33에 어부집과 가게 등잔이 문 주변 벽과 출입면을 밝힌다. 북서 출구와 서안 점광을 켜고 끈 비교에서 등잔 발치와 흙길 가까운 쪽이 옅게 밝아진다. 먼 구간에 닿는 빛과 기둥 등잔의 유리 밝기는 약하다. [어부집](river-basin-lake-village-evidence/final-dusk-fisher.jpg) · [가게](river-basin-lake-village-evidence/final-dusk-shop.jpg) · [서안 점광 끔](river-basin-lake-village-evidence/dusk-point-off-bank-approach.jpg) · [서안 점광 켬](river-basin-lake-village-evidence/dusk-point-on-bank-approach.jpg) · [북서 점광 끔](river-basin-lake-village-evidence/dusk-point-off-nw-village.jpg) · [북서 점광 켬](river-basin-lake-village-evidence/dusk-point-on-nw-village.jpg) · [조명 실측](river-basin-lake-village-evidence/dusk-lights.txt)

**RB-LAKE-ART-01 · 사용자 테스트 대기.** 지정 프리뷰를 직접 열어 기본 TPS로 Play한다. 12:00에 우물 곁에서 두 출구를 각각 찾고, 18:33에 어부집과 가게의 입구가 구별되는지 본다. 22:00에는 지도와 마커 없이 새로 시작해 먼저 물가를 찾고 마을로 돌아와 B3 쪽 흙길에 접속한다. 목적지를 놓치거나 지도를 열게 된 첫 위치를 화면과 함께 남긴다. 결과는 `RB-LAKE-ART-01 / 시간대·구간 / 통과·실패·미수행 / 실제 결과 / 화면`으로 기록한다.

**백업과 Editor 상태.** 작업 전 디스크와 열린 씬을 각각 [디스크 백업](../../output/river-basin-lake-village-20261125/RiverBasin4km.disk-before.unity), [열린 씬 백업](../../output/river-basin-lake-village-20261125/RiverBasin4km.open-before.unity)에 저장했다. 시작 시 열린 씬은 대상 한 개, Edit Mode, 미저장 변경 0건이었으며 두 백업의 SHA-256이 같다. 새 메시만 권역용 에셋에 넣어 구매 원본을 보존했다. 작업 중 시작한 Play를 종료했고 마지막 씬 사본의 해시가 디스크와 일치한다. 종료 직전과 직후 Console 오류는 각각 0건이다. [작업 종료 상태와 저장 슬롯 해시 비교](river-basin-lake-village-evidence/editor-session.txt)

### 4km 지역 콘셉트 재검토

**2026-11-23 부지 확정.** 열린 `RiverBasin4km` 저장 씬에서 Terrain 64장, 기존 배치, R1·R4·R5·`coast-dock`·설산길 중심선을 대조했다. 부지 24곳의 중심 높이와 2m 격자 경사를 비교하고, 기존 수면 메시와 접근 시점을 확인했다. [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [부지 지도](river-basin-region-sites-evidence/site-map.jpg) · [Unity 고정 카메라 15컷](river-basin-region-sites-evidence/site-contact-sheet.jpg) · [기존 동선 좌표](../../Tools/RiverBasinWorld/Rebuild/offroute-blockout-4km.csv)

| 조사 | 관찰과 결정 |
|---|---|
| 호수 마을·B3·성채 | 마을 중심에서 섬의 가설 수관 상단까지 지형이 시선을 약 0.7m 가린다. 서안 물가 X 2457 / Z 1080에서는 지형 시선이 열리며, 현장 화면 전경에 목서가 걸려 블록아웃에서 조망 틈을 잡아야 한다. B3 마을 쪽 교대 약 36m 전에서 현수교, 다리 위에서 하류 협곡을 고정 촬영했다. B1 이후 X 1896 / Z 1992에서 성채 문루의 가설 14m 상단까지 지형 시선이 열린다. |
| 숲 마을 | 반경 60m Terrain 수목은 강가 앵커 2그루, R1 X 1248 / Z 2292에서 165그루, 더 북쪽 X 1224 / Z 2352에서 176그루였다. 확정한 부지는 수관이 이어지고 표본 경사 중앙값·최댓값이 4.4°·11.0°다. 북쪽 대안은 5.0°·14.8°다. 강가 앵커를 서부 연결점으로 쓰고 수관 아래에 마을을 둔다. |
| 채석장·던전 | 작업 단구는 요새보다 북서쪽이고 중심 고도 차는 약 49m다. 동쪽 절개 암석 바로 앞 X 3210 / Z 2202의 12 × 12m 대기면은 Y 93.69~93.98, 최대 경사 2.7°다. 북쪽 대기면 X 3201 / Z 2238은 최대 27.7°다. 확정한 입구 방향에는 기존 절개 암석이 있고, 발견물은 Z 2215에 있어 입구 공사에서 따로 보존한다. |
| 사막 마을 | R4 시작점 Y 61.85를 갈림길로 비우고 서쪽 사면의 X 3632 / Z 1512를 택했다. 동쪽 대안 Y 59.39보다 약 5.1m 높고 서쪽 대안보다 부지 최대 경사가 낮다(14.4° 대 18.6°). 수면 메시가 중심점과 겹치지 않았다. 국지 배수와 골목 입구의 가림은 블록아웃에서 잡는다. |
| 항구마을 | 기존 선착장 앵커 Y 9.99에서 남쪽 해안까지 육상 연결이 필요하다. X 2826에서 Z 160은 지면 Y 1.33, Z 145는 지면 Y −1.55이고 수면은 Y 0.04였다. 시장은 기존 길과 이어지는 X 2790 / Z 270에 두고, 해안의 얕은 굽이를 방파제로 감싸는 배치를 택했다. |
| 설산 밑 폐성 | 기존 유적 남쪽 20m의 바위턱에서 40 × 32m 표본의 높이 범위는 Y 195.21~198.21, 최대 경사는 15.0°다. 기존 유적 중심 표본의 최대 경사는 25.8°였다. 폐성 중심을 바위턱에 두면 기존 오르막 중심선과 약 22m 떨어지고, 남쪽 접근에서 가설 8m 문루까지 지형 시선이 열린다. |

**부지 확정 단계의 검증 범위.** 높이·경사·수면은 저장 씬의 Editor 실측이다. 지형 시선은 2m 간격으로 Terrain 높이와 비교했다. 고정 화면은 비교 시트로 합쳤다. 첫 회색 매스 반영은 [중앙 본선 블록아웃](#호수-마을에서-성채까지-첫-블록아웃)에 기록한다. 갱도 연결, 사막 배수, 항구 정박 수심은 미수행이다. [월드와 아트 위키](../wiki/world-art.md)

### 호수 마을에서 성채까지 첫 블록아웃

**2026-11-24 구현 반영.** [RiverBasin4km 프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 `RiverBasin · 호수 마을–B3–성채 블록아웃` 아래에 Unity 기본 큐브로 만든 36개 매스를 저장했다. 호수 마을은 주택 다섯 채와 북서 육상 출구·동북 물가 방향을 잡았다. B3 앞 갈림길에 표식과 E2 하강 방향 돌을 놓았다. 성채에는 기존 본채를 살려 남서 문루와 성벽, 시장 매스 세 동을 배치했다. 처음 잡은 문루 축은 기존 본채의 충돌체에 막혀 20m 남쪽의 기존 도로로 옮겼다. 씬에서 이 루트를 접어 두면 배치 전체를 찾아 편집할 수 있다. [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)

| 검사 | 결과 |
|---|---|
| Unity 고정 카메라 | [마을 출구](river-basin-mainline-blockout-evidence/01-village.jpg) · [B3 굽이 전](river-basin-mainline-blockout-evidence/02-b3-before.jpg) · [교대 약 36m 전](river-basin-mainline-blockout-evidence/03-b3-first.jpg) · [E2 갈림길](river-basin-mainline-blockout-evidence/04-b3-fork.jpg) · [다리 위에서 본 폭포](river-basin-mainline-blockout-evidence/05-b3-overlook.jpg) · [B1 뒤 성채 원경](river-basin-mainline-blockout-evidence/06-keep-after-b1.jpg) · [문루 통과 구도](river-basin-mainline-blockout-evidence/07-keep-gate.jpg) · [마을 귀환 구도](river-basin-mainline-blockout-evidence/08-village-return.jpg) |
| Editor 경로·충돌 | 기존 NavMesh에서 마을→B3 955m, B3 횡단 72m, B3 갈림길→E2 상단 196m, E2 경사로 35m `PathComplete`. 성채 문루는 현재 NavMesh에서 끝점을 찾지 못했다. 대신 기존 도로를 따라 X 2238~2320의 문루 통과 구간을 플레이어 치수에 가까운 캡슐로 87곳 검사했고 장애물에 걸린 표본은 0곳이었다. [경로 검사 로그](river-basin-mainline-blockout-evidence/editor-checks.txt) |
| Editor Play 가상 패드 | 마을 북서 출구, B3 현수교, B1 석교, 성채 새 문루를 각각 시작점에서 통과했다. **4/4 통과**, 수영 전환 0회. 전체 경로의 연속 조작과 카메라 체감은 사용자 테스트 대기다. [가상 입력 로그](river-basin-mainline-blockout-evidence/play-checks.txt) |

#### 사용자 테스트 대기

저장된 4km 프리뷰 씬을 단독 Play로 열고 기본 TPS 카메라를 사용한다. 지도 마커 없이 접근 순서와 귀환 방향을 본다.

| 항목 | 재현과 기대 결과 |
|---|---|
| RB-MAIN-01 | 호수 마을 X 2320 / Z 970에서 북서 출구로 나와 B3까지 간다. 멀리서부터 계속 보이는 대신 굽이 뒤에 다리가 드러나는지, 귀로에서 마을 지붕이 방향을 잡아 주는지 확인한다. |
| RB-MAIN-02 | B3 직전 X 1656 / Z 1555에서 직진과 왼쪽 하강을 비교한다. 하강 표식을 따라 E2 상단 X 1492 / Z 1450을 찾고 협곡을 본 뒤 같은 경사로로 돌아온다. 교대의 절벽을 곧장 내려갈 길로 오인하거나 복귀 방향을 놓치면 실패다. |
| RB-MAIN-03 | B1을 건너 X 1896 / Z 1992의 갈림길에서 성채 지붕을 보고 문루 X 2270 / Z 2088까지 간다. 문루 중앙을 통과해 돌아오며 충돌이나 TPS 카메라 급당김이 있는지 확인한다. |

### 여덟 지역 회색 매스 배치

**2026-11-24 구현 반영.** 중앙 본선에 이어 [RiverBasin4km 프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 `RiverBasin · 권역 여섯 곳 블록아웃` 아래에 Unity 기본 메시 매스 103개를 저장했다. 지역별 하위 루트에서 각각 편집할 수 있다. [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [확정 부지 지도](river-basin-region-sites-evidence/site-map.jpg)

| 지역 | 저장한 배치 |
|---|---|
| 깊은 숲 마을 | R1 양옆에서 기존 수목 사이를 골라 주택 세 채를 배치했다. 실개천 윤곽, 목교, 연못·사당 방향 표식을 놓았다. |
| 채석장 | 하단 작업 단구에 인양틀을 놓고 상부 요새 접근로 양쪽에 통제 시설 매스를 세웠다. |
| 던전 | 기존 절개 암석 앞 X 3215.4 / Z 2204에 서향 갱도 입면과 끊긴 운반 흔적을 배치했다. 상부 운반길 옆에 귀환 문턱 위치를 잡았다. |
| 사막 마을 | 평지붕 건물 다섯 채, 굽은 입구 양쪽 사암 매스, 골목 그늘막과 R4 하강 표식을 놓았다. |
| 항구마을 | 시장과 창고를 해안 접근로에 맞춰 배치했다. 해안 경사 끝에 부두를 잇고 방파제 두 줄, 정박선과 돛대, 등대를 놓았다. |
| 설산 밑 버려진 성채 | 고갯길 서편에 낮은 무너진 문루와 끊긴 성벽을 놓고 안뜰과 고원 오르막 분기를 표시했다. |

이번 저장 범위는 프리뷰 씬의 공간 배치다. 실개천은 윤곽 매스, 던전은 입구와 귀환 위치까지 반영했다. 내부 연결, 수계 조형, 최종 아트는 후속 작업이다. 사용자 지시에 따라 새 배치의 조망·보행·카메라·충돌·수면 검증과 캡처는 미수행이다. 작업 중 생성한 임시 파일은 없다. [월드와 아트 위키](../wiki/world-art.md)

### 여덟 권역 실물 배치와 연결

**2026-11-24 아트 배치 반영.** [RiverBasin4km 프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 기존 환경 프리팹 35종을 연결했다. 호수·숲·사막 주거, 성채 문루와 시장, 채석 인양틀, 항구 부두·정박선·등대, 설산 폐성과 B3 방향 표식을 `RiverBasin · 지역 아트` 아래에 저장했다. 이전 회색 매스를 비활성 상태로 보관했다.

**채석장 던전 연결 저장.** 하단 입구를 절개 암석 앞 X 3214.65 / Z 2204에 배치했다. 프리뷰 씬 지하에 4m 모듈 바닥 18칸, 낮은 양쪽 회랑, 높은 중앙 묘실과 등잔을 배치했다. 하단 왕복과 상부 운반길 왕복에 기존 `PortalActor`를 쓴다. 상부 지름길은 던전 안에서 상호작용해 해금하며 이후 운반길에서도 들어올 수 있게 기존 포탈 활성화 플래그에 연결했다. 기존 시나리오와 퀘스트는 그대로 유지한다.

**R1 숲 물길 연결 저장.** X 1224 / Z 2308의 샘에서 시작해 X 1243 / Z 2305의 목교 아래를 지나 X 1258 / Z 2305의 자갈 여울까지 약 35m의 실개천을 조형했다. 기존 얕은 물 프로필을 수면에 연결했고, WorldBuilder 조형 명령 `074e9019b07e4cd58956c3b026459ede`에 강바닥 높이를 기록했다. [수면 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/R1_ForestCreekSurface.asset) · [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)

**배치 전 백업.** 씬·Terrain·월드 정의와 조형 직전 씬 사본은 `output/RiverBasinWorld/RegionArt/before`에 약 25.2MiB로 보존했다. 조형 세션 스냅샷은 WorldBuilder 저작 기록에 남겼다.

**2026-11-24 실물 배치 독립 검증.** 하단 귀환, 상부 포탈 해금·왕복과 격리 저장 재진입, 숲 목교 양방향·얕은 물 발소리 반응을 Editor Play 입력으로 확인했다. 하단에서 묘실로 향하는 회랑이 소품에 막혀 상부 포탈은 서쪽 회랑에서 별도로 시작했다. 호수 마을부터 B3·B1을 건너는 연속 입력은 성채 문루 문턱에서 막혔다. 숲 개울 두 나무의 ID 표 불일치가 수목 승격 초기화를 중단했다. 재현 좌표, 고정 화면, 입출력 로그와 사용자 테스트 대기 항목은 [독립 검증 보고](river-basin-region-verification.md)에 기록했다. [월드와 아트 위키](../wiki/world-art.md)

**2026-11-24 결함 개선·재검증.** 던전 소품을 묘실 남쪽으로 옮기고 바닥·천장 이음부와 도착 카메라를 보완했다. 하단 입장부터 묘실, 상부 해금·왕복, 격리 저장 재진입까지 걸어서 확인했다. 문루 문턱, E2 표식과 숲 표지를 보정해 기존 차단 구간을 통과했다. 수목 ID 표 두 높이를 동기화했고 목교 상판을 덮던 R1 메시와 항구 원경 돛대를 보완했다. [항목별 재검증과 비교 화면](river-basin-region-verification.md#개선-및-재검증) · [월드와 아트 위키](../wiki/world-art.md)

### 여덟 권역 1차 제작 아트 패스

**2026-11-24 프리뷰 씬 반영.** 기존 접근로 11개의 표시 메시를 지형에 맞춰 다시 입히고 권역 연결길 6개를 저작했다. 호수의 황갈색 흙, 숲의 낙엽 흙, 성채·채석장의 자갈, 사막의 단단한 모래, 해안 자갈, 설산의 눈 섞인 길에 서로 다른 바닥 재질을 적용했다. 길 가장자리에서 지형과 섞이도록 하고, 조망에서 보인 그림자 경계선을 셰이더에서 보정했다. 목교와 부두에서 길 표면이 교량 상판과 겹치지 않도록 경계를 유지했다. [지면 셰이더](../../Assets/06.Shaders/RiverBasinTrail.shader) · [메시와 재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinTrailSurfaces.asset)

**접근 조망과 생활 흔적.** 호수 출구의 수레·울타리, B1 너머의 낮은 노두, B3 갈림길 어깨, 성채 장터, 숲 개울가의 장작, 채석장의 운반 자리, 던전 묘실의 석관·촛대, 사막 샘터의 그늘과 항아리, 항구 하역장과 폐성의 붕괴 흔적을 기존 프리팹 38개로 배치했다. 중심 보행선은 열어 두고 전경과 가장자리에서 목적지가 보이게 했다. [프리팹·좌표·원본 경로](river-basin-production-art-evidence/asset-placement.txt) · [같은 구도 전후](river-basin-production-art-evidence/before-after.jpg) · [13개 고정 화면](river-basin-production-art-evidence/contact-sheet-1.jpg)

**Editor 정적 검증 통과.** 길 렌더러 17개와 재질 6종, 길 충돌체 0개, 기존 길 메시의 삼각형 연결 11/11 일치를 확인했다. 아트 배치 계층의 Missing Script는 0개였고, 9개 동선의 중심선과 좌우에 보행 캡슐 8,064개를 대조해 새 소품 충돌 0개를 확인했다. [정적 검사](river-basin-production-art-evidence/editor-checks.txt) · [카메라 좌표](river-basin-production-art-evidence/fixed-camera.txt)

**Editor Play 통과.** 호수 출구, B1 이후, 성채 문루, 숲 목교, 채석 단구, 사막 진입, 항구 하강, 폐성 옆 오르막, E2 하강 접근 9/9를 가상 패드로 통과했다. 던전 입장·묘실·하단 귀환 3/3과 Console 오류 0건을 확인했다. 이후 항구 상자 위 밧줄만 조정해 같은 정적 충돌 검사를 다시 통과했다. Play 종료 후 목교 상판 위 길 겹침 표본 0/335, 수목 ID 표 3,264/3,264와 기존 저장 파일 해시 일치를 확인했다. [접근로 입력](river-basin-production-art-evidence/approaches-play.txt) · [던전 입력](river-basin-production-art-evidence/quarry-play.txt) · [Console](river-basin-production-art-evidence/console.json) · [종료 검사](river-basin-production-art-evidence/final-session.txt)

작업 직전 프리뷰 씬은 `output/RiverBasinWorld/RegionArt/before-production-art-pass`에 보존했다. 미술 인수는 플레이어 시점의 초견 흐름과 시간대별 화면을 직접 확인하는 단계다. [지역별 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

### 건축 근접 디테일과 시간대별 조명

**2026-11-24 프리뷰 씬 반영.** 건축 렌더러 125개에 근접 재질을 연결해 목재, 지붕, 회벽, 기단과 던전 석재의 표면 차이를 살렸다. 숲 오두막·성채 상가·항구 창고에 목제 덧문 4곳을 배치했다. 재질은 씬용 복제본을 만들고 프로젝트에 있는 노멀 맵을 참조했다. [건축 전후 비교](river-basin-architecture-lighting-evidence/architecture-before-after.jpg) · [재질 출처와 배치 좌표](river-basin-architecture-lighting-evidence/authoring.txt)

호수 마을 북서 출구, 성채 문루와 장터, 숲 오두막, 사막 샘터, 갱도 입구, 항구 창고와 부두 경사에 등잔 13개를 배치했다. 등잔과 창 발광면 22개를 기존 게임 시계에 연결했다. 폐성은 기존 월드 조명에 연결한 달 방향광으로 윤곽을 드러냈다. 부두 경사와 문루의 길 표면에는 등잔 빛이 닿도록 기존 길 셰이더에 URP 추가 광원 처리를 넣었다. [시계 연동 컴포넌트](../../Assets/02.Scripts/Gameplay/World/WorldTimeFixtureGroup.cs) · [씬용 근접 아트 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinArchitectureDetails.asset)

| 판정 | 확인 방식 | 재현과 결과 |
|---|---|---|
| 통과 | Editor 정적 | 저장한 프리뷰 씬의 `RiverBasin · 처마와 생활 조명`을 확인했다. 씬용 재질 19개, 등잔 13개, 발광면 22개를 읽었고 새 충돌체·Missing Script·길 셰이더 오류는 각각 0개였다. [정적 검사](river-basin-architecture-lighting-evidence/editor-checks.txt) |
| 통과 | Editor Play | 맑은 날씨로 고정한 뒤 기존 게임 시계를 12:00 → 18:30 → 22:00 → 06:00 → 12:00으로 설정했다. 정오 소등, 해질녘 부분 점등, 야간 완전 점등과 달 활성, 새벽 감광, 정오 재소등을 5/5 확인했다. 런타임 Console 오류는 0건이다. [시간 전환](river-basin-architecture-lighting-evidence/time-play.txt) · [Console](river-basin-architecture-lighting-evidence/console.json) |
| 통과 | 고정 화면 | 9개 시점을 같은 위치로 비교했다. 성채 문루 양옆과 부두 하강 시작·끝을 밤에도 구분할 수 있고, 항구 창고 벽에 등잔 빛이 닿는다. 폐성은 달빛에서 석벽 윤곽을 확인했다. [시간대 비교](river-basin-architecture-lighting-evidence/lighting-comparison.jpg) · [폐성 야간](river-basin-architecture-lighting-evidence/night-08-alpine.jpg) |
| 실패 | 고정 화면 | X 2259.000 / Y 87.883 / Z 2090.500에서 성채 문루 안쪽을 보면 붉은 가로 부재 끝이 기둥과 떨어져 보인다. 작업 전 화면에도 나타난다. [작업 전](river-basin-architecture-lighting-evidence/before-03-keep.jpg) · [야간](river-basin-architecture-lighting-evidence/night-03-keep.jpg) |
| 미수행 | Editor Play | 이번 근접 아트 작업에서는 실제 입력 동선 재검증, 강우·안개에서의 시인성, 야간 조명 성능 실측은 수행하지 않았다. |
| 사용자 테스트 대기 | Editor Play | 마커 없는 야간 초견 동선과 플레이어 카메라의 근접 가림, 권역별 아트 인수. |

Play를 종료하고 대상 씬 한 개, 미저장 변경 0건, 기존 저장 파일 3개의 해시 일치를 확인했다. 작업 전 씬은 `output/RiverBasinWorld/RegionArt/before-architecture-lighting-pass`에 보존했다. [종료 검사](river-basin-architecture-lighting-evidence/final-session.txt) · [월드와 아트 위키](../wiki/world-art.md)

### 접근로 접지와 성채 문루 보정

**2026-11-24 프리뷰 씬 반영.** 성채 문루의 동쪽 붉은 부재는 `StonegateEast/Castle_Gate.prefab` 모델에 포함된 문패다. 동쪽 아치의 안쪽 면이 비어 있어 서쪽에서 문패 뒷면이 하늘 위로 노출됐다. 이 인스턴스에 파생 메시를 연결해 문패 양끝을 석재까지 연장하고 안쪽 아치 면을 채웠다. 측면 TPS 시점에서 문루가 페이드될 때 따로 남던 등잔 두 개를 기존 문루 가림 그룹에 포함했다. [문루 파생 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinGateLintel.asset) · [등잔 연결 근거](river-basin-approach-art-evidence/fixture-links.txt)

호수 북서 출구부터 B3·B1과 성채 문루까지 길 옆에 흙 마모·낮은 돌·풀을 붙였다. 항구는 창고 하역 자리의 상자와 밧줄이 부두 입구의 적재 자리로 이어지게 배치하고, 경사 입구 표지에 등잔을 추가했다. 기존 프리팹 인스턴스 39개와 기존 길 재질을 참조하는 마모 메시 15개를 적용했다. 사막 마을에서는 흙집 석재 기단 밑면을 경사에 맞춰 최대 0.872m 연장했다. 반지하 가옥은 0.57m 올리고 외벽에서 분리돼 있던 장식 차양을 비활성화했다. [소품 배치와 좌표](river-basin-approach-art-evidence/placements.txt) · [돌·밧줄 최종 배치](river-basin-approach-art-evidence/refined-props.txt) · [지면 마모](river-basin-approach-art-evidence/wear-surfaces.txt) · [사막 접지](river-basin-approach-art-evidence/desert-contact.txt)

| 주요 지점 | 월드 X / Y / Z | 확인 방법과 관찰 결과 | 근거 |
|---|---|---|---|
| 문루 서쪽 접근과 동쪽 문패 | 촬영 2259.000 / 87.883 / 2090.500, 문패 2274.086 / 91.980 / 2087.206 | 서쪽에서 붉은 뒷면 대신 석재 아치가 보인다. 동쪽은 문패가 석재에 붙어 읽힌다. 서쪽에서 올려 보면 아치 모서리에 작은 틈이 남는다. | [서쪽 전](river-basin-approach-art-evidence/before-gate.jpg) · [서쪽 후](river-basin-approach-art-evidence/after-gate.jpg) · [동쪽 전](river-basin-approach-art-evidence/before-gate-east.jpg) · [동쪽 후](river-basin-approach-art-evidence/after-gate-east.jpg) |
| 호수 북서 출구 | 돌 2312.900 / 36.039 / 976.500 | 길이 울타리와 흙 마모 사이에서 이어지는 것을 고정 시점으로 확인했다. 가상 패드로 마을에서 출구까지 걸었다. | [전](river-basin-approach-art-evidence/before-lake.jpg) · [후](river-basin-approach-art-evidence/after-lake.jpg) |
| B3 갈림길과 현수교 | 갈림길 돌 1654.100 / 48.870 / 1549.400, 첫 조망 1648.000 / 50.700 / 1580.000 | 갈림길 표지와 낮은 길 어깨가 함께 보인다. 첫 조망에서 현수교 입구와 상판이 보인다. E2 접근과 현수교 횡단을 개별 입력 경로로 확인했다. | [갈림길 전](river-basin-approach-art-evidence/before-fork.jpg) · [갈림길 후](river-basin-approach-art-evidence/after-fork.jpg) · [현수교 전](river-basin-approach-art-evidence/before-b3-first.jpg) · [현수교 후](river-basin-approach-art-evidence/after-b3-first.jpg) |
| B1 너머 성채 방향 | 돌 1900.800 / 60.290 / 1991.700, 촬영 1896.000 / 62.422 / 1992.000 | 길 옆 접지 디테일 위로 성채 지붕이 보인다. B1 이후 접근 일부를 가상 패드로 걸었다. | [전](river-basin-approach-art-evidence/before-b1.jpg) · [후](river-basin-approach-art-evidence/after-b1.jpg) |
| 항구 창고·시장 진입 | 통 2811.800 / 9.980 / 249.350, 등잔 2820.250 / 11.915 / 245.200 | 하역 소품이 창고 옆의 일하는 자리를 만든다. 어둠에서 실루엣만 잡히던 시장 표지에 월드 시계 연동 등잔을 배치했다. | [시장 전](river-basin-approach-art-evidence/before-harbor-top.jpg) · [시장 후](river-basin-approach-art-evidence/after-harbor-top.jpg) |
| 항구 경사와 부두 입구 | 경사 돌 2829.900 / 8.739 / 197.600, 부두 상자 2821.200 / 1.721 / 162.000 | 경사 끝에 인접한 하역 소품과 입구 등잔을 고정 화면에서 확인했다. 가상 패드로 상판까지 내려갔다. 상판에 보이는 작은 얼룩은 작업 전후에 남는다. | [경사 전](river-basin-approach-art-evidence/before-harbor-mid.jpg) · [경사 후](river-basin-approach-art-evidence/after-harbor-mid.jpg) · [입구 전](river-basin-approach-art-evidence/before-harbor-entry.jpg) · [입구 후](river-basin-approach-art-evidence/after-harbor-entry.jpg) |
| 사막 흙집 | 기단 3620.000 / 65.442 / 1516.000, 반지하 가옥 3631.000 / 63.204 / 1525.000 | 고정 시점에서 흙집 기단 아래의 틈이 닫혔다. 반지하 가옥의 사면 교차와 이웃 원경 소품에는 추가 확인이 필요하다. | [기단 전](river-basin-approach-art-evidence/before-desert-footing.jpg) · [기단 후](river-basin-approach-art-evidence/after-desert-footing.jpg) · [반지하 가옥 전](river-basin-approach-art-evidence/before-desert-awning.jpg) · [반지하 가옥 후](river-basin-approach-art-evidence/after-desert-awning.jpg) |

깊은 숲 남쪽 접근, 채석장 작업 단구, 던전 묘실, 설산 폐성 오르막은 대표 고정 화면으로 검토했다. 전수 배치 검사와 수관 아래 전 구간의 근접 확인은 남아 있다. 주 동선과 조망 앵커는 기존 콘셉트의 위치를 사용했다. [숲](river-basin-approach-art-evidence/before-forest.jpg) · [채석장](river-basin-approach-art-evidence/before-quarry.jpg) · [묘실](river-basin-approach-art-evidence/before-dungeon.jpg) · [폐성](river-basin-approach-art-evidence/before-alpine.jpg) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)

**Editor 정적 검사.** 변경한 충돌체를 기준으로 접근로 여섯 곳에서 보행 캡슐 3,336개를 대조해 교차 0건을 확인했다. 지형 높이 기준 검사의 부두 상판 표본 78개는 제외하고 입력 테스트에서 확인했다. 마모 메시 충돌체·누락 스크립트·조명 참조 누락은 각각 0개다. 문루와 흙집 기단의 렌더·충돌 메시가 일치하고, 문루 중심 위쪽 레이가 지붕 충돌체에 닿았다. [정적 검사](river-basin-approach-art-evidence/editor-checks.txt)

**Editor Play 1차.** 시작 위치를 옮긴 뒤 가상 패드 왼쪽 스틱을 실제 Input System에 넣었다. 호수 북서 출구, E2 갈림길, B3 횡단, B1 이후, 문루 양방향, 항구 해질녘·야간 진입, 사막 마을 접근 9/9를 통과했다. 문루 양방향 입력에서 문루의 페이드 동작과 등잔 분리를 관찰했다. [1차 입력 로그](river-basin-approach-art-evidence/approaches-play.txt)

**Editor Play 최종.** 문루 양방향, 해질녘·야간 항구, 사막 진입 5/5를 재통과했다. 문루의 가림이 걸린 프레임에서 캐릭터가 보였고 등잔도 문루와 함께 페이드됐다. 두 방향에서 카메라와 캐릭터 머리 사이의 레이가 문루에 닿은 프레임은 19개와 20개였다. 기존 페이드의 희미한 등잔 윤곽은 남는다. [최종 입력 로그](river-basin-approach-art-evidence/final-approaches-play.txt) · [가림 수정 전](river-basin-approach-art-evidence/tps-gate-west-east-2.jpg) · [서→동 가림 수정 후](river-basin-approach-art-evidence/tps-final-gate-west-east-2.jpg) · [동→서 가림 수정 후](river-basin-approach-art-evidence/tps-final-gate-east-west-2.jpg)

**항구 시간대 비교.** 맑은 날씨로 게임 시계를 18:30과 22:00에 맞췄다. 시장 등잔이 표지판과 길 가장자리를 비추며 경사 표지, 부두 입구 등잔과 상판이 이어서 보인다. 시장에서 상판까지 입력으로 내려간 위치는 각각 (2825.995, 0.974, 153.663), (2825.994, 0.975, 153.670)이다. 1차와 최종 Unity Console에서 오류는 각각 0건이었다. [야간 표지 전](river-basin-approach-art-evidence/pre-sign-night-harbor-sign.jpg) · [야간 표지 후](river-basin-approach-art-evidence/final-night-harbor-sign.jpg) · [해질녘 표지](river-basin-approach-art-evidence/final-dusk-harbor-sign.jpg) · [해질녘 부두 입구](river-basin-approach-art-evidence/final-dusk-harbor-entry.jpg) · [야간 부두 입구](river-basin-approach-art-evidence/final-night-harbor-entry.jpg) · [시간대·시점 로그](river-basin-approach-art-evidence/final-harbor-time.txt) · [Console](river-basin-approach-art-evidence/console.json)

**미수행·사용자 테스트 대기.** 강우·안개 시인성, 조명 성능 실측과 중앙 본선 전체 연속 주행은 미수행이다. 마커 없는 야간 초견 길 찾기와 권역별 미술 인수는 사용자 테스트 대기다.

사용자 테스트 `RB-NIGHT-01`은 RiverBasin4km Editor Play의 맑은 22시와 기본 TPS 카메라에서 지도 마커를 끄고 시작한다. 호수 북서 출구에서 B3 본선·E2 분기를 읽고 현수교와 B1을 거쳐 성채를 찾는다. 항구에서는 시장에서 배가 있는 부두를 찾아 내려간다. 되돌아가거나 지도를 열게 된 첫 지점, 문루 가까이에서 캐릭터가 가려진 지점이 있으면 입력 장치와 화면을 함께 남긴다.

작업 시작 시 열린 Editor에서 대상 씬 한 개와 Play 종료 상태를 확인했다. 디스크와 열린 씬 사본을 대조해 사용자가 조정 중이던 바위 인스턴스 네 곳의 Y 차이를 식별했다. 이번 아트 변경만 디스크에 저장하고 네 곳의 열린 값은 Editor에 다시 적용했다. 두 사본은 `output/RiverBasinWorld/RegionArt/before-approach-contact-pass/`에 보관했다. 최종 대조에서 이 네 곳의 높이만 저장본과 열린 씬 사이에 차이가 났다. Editor Play를 종료했고 게임 저장 파일 5개의 해시가 일치했다. [종료 검사](river-basin-approach-art-evidence/final-session.txt) · [주간 전후 모음](river-basin-approach-art-evidence/day-before-after.jpg) · [촬영 좌표](river-basin-approach-art-evidence/fixed-camera.txt) · [월드와 아트 위키](../wiki/world-art.md)

### 문루·부두·반지하 가옥과 중앙 본선 연결

**2026-11-25 프리뷰 씬 반영.** 11월 24일 비교 화면의 문루 모서리 틈, 부두 상판의 검은 자국, 사막 가옥 주변의 들뜸을 재현했다. 한 번의 중앙 본선 주행에서 호수 북서 출구의 흙길이 잔디 앞에서 끝나고 B3 서쪽에서 다음 길이 흐려지는 것을 확인했다. 설계의 첫 조망과 접근 방향을 따라 본선 지표를 잇고 B3 서쪽의 길 위 식생을 양옆으로 옮겼다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [메시와 배치 기록](river-basin-local-defects-evidence/mesh-adjustments.txt)

| 주요 지점 | 월드 X / Y / Z (m) | 정적 확인과 반영 결과 | 화면 |
|---|---|---|---|
| 성채 문루 서·동쪽 | 서쪽 카메라 2259.000 / 87.883 / 2090.500, 동쪽 카메라 2283.000 / 90.350 / 2085.700 | 서쪽에서 비치던 하늘색 틈 두 곳을 재현했다. 씬 전용 아치의 양쪽 가장자리 정점 네 개를 옆 석재 안으로 연장했다. 동쪽에서 문패와 아치 통로를 비교했다. | [서쪽 전](river-basin-local-defects-evidence/before-gate-west.jpg) · [서쪽 후](river-basin-local-defects-evidence/after-gate-west.jpg) · [동쪽 전](river-basin-local-defects-evidence/before-gate-east.jpg) · [동쪽 후](river-basin-local-defects-evidence/after-gate-east.jpg) |
| 항구 안벽과 목재 상판 | 입구 카메라 2826.100 / 5.150 / 174.000, 상판 근접 카메라 2826.100 / 2.450 / 153.500, 안벽 중심 2826.000 / 1.460 / 158.400 | 그림자를 꺼도 검은 자국이 남았다. 근접 시 자국이 판재와 석판 사이의 열린 줄눈으로 이어졌다. 목재 모듈 다섯 개와 경사진 안벽 한 곳의 상면이 맞닿도록 메시를 보정했다. 입구와 근접 구도에서 끊긴 검은 줄이 사라졌다. | [그림자 끔](river-basin-local-defects-evidence/no-shadows-harbor-close.jpg) · [입구 전](river-basin-local-defects-evidence/before-harbor-entry.jpg) · [입구 후](river-basin-local-defects-evidence/after-harbor-entry.jpg) · [목재 근접 전](river-basin-local-defects-evidence/before-harbor-close.jpg) · [목재 근접 후](river-basin-local-defects-evidence/after-harbor-close.jpg) · [석재 근접 전](river-basin-local-defects-evidence/before-quay-close.jpg) · [석재 근접 후](river-basin-local-defects-evidence/after-quay-close.jpg) |
| 반지하 가옥과 이웃 흙집 | 가옥 3631.000 / 63.204 / 1525.000, 이웃 짚단 3620.271 / 64.673 / 1522.514 및 3621.324 / 64.572 / 1522.011 | 남쪽 오르막에서 흙더미가 사면에 잠기는 부분은 낮은 반지하 실루엣을 만든다. 북쪽 출입면과 동쪽 판벽의 하단 틈은 별도 결함이었다. 판벽과 지주 하단을 지면에 맞추고 돌 여섯 개, 장작 더미, 항아리와 뚜껑, 이웃 짚단 두 개를 내렸다. 출입구 발 아래의 열린 공간과 지붕 높이는 고정 구도로 확인했다. | [남동쪽 전](river-basin-local-defects-evidence/before-desert-awning.jpg) · [남동쪽 후](river-basin-local-defects-evidence/after-desert-awning.jpg) · [북쪽 전](river-basin-local-defects-evidence/before-desert-entry.jpg) · [북쪽 후](river-basin-local-defects-evidence/after-desert-entry.jpg) · [이웃 기단 전](river-basin-local-defects-evidence/before-desert-footing.jpg) · [이웃 기단 후](river-basin-local-defects-evidence/after-desert-footing.jpg) |
| 호수 북서 출구와 B3/E2 분기 | 출구 끝 2282.000 / 37.207 / 1011.000, 갈림길 주행 1656.671 / 48.768 / 1554.355, 현수교 첫 조망 1648.000 / 50.700 / 1580.000 | 북서 출구의 흙길을 동쪽 교대까지 928.2m 이었다. 황갈색 본선이 교대로 굽고 회색 E2 하강길은 표지 옆으로 갈린다. 첫 조망에서 현수교 입구와 상판을 확인했다. | [출구 전](river-basin-local-defects-evidence/before-lake-continuity.jpg) · [출구 후](river-basin-local-defects-evidence/after-lake-continuity.jpg) · [분기 전](river-basin-local-defects-evidence/before-fork-entry.jpg) · [분기 후](river-basin-local-defects-evidence/after-fork-entry.jpg) · [첫 조망 전](river-basin-local-defects-evidence/before-b3-first.jpg) · [첫 조망 후](river-basin-local-defects-evidence/after-b3-first.jpg) |
| B3 서쪽 교대와 B1 이후 | 목서 이동 후 1600.800 / 47.982 / 1657.800, B1 상판 주행 1739.651 / 52.260 / 1859.719, 성채 조망 카메라 1896.000 / 62.422 / 1992.000 | B3 서쪽에서 B1까지 244.0m의 회색 길을 이었다. 본선 중심을 가리던 목서 한 그루와 관목 두 개를 길 어깨로 옮겼다. B1 이후 흙길 분기와 능선 위 성채 지붕이 함께 보인다. | [서쪽 교대 전](river-basin-local-defects-evidence/before-b3-west.jpg) · [서쪽 교대 후](river-basin-local-defects-evidence/after-b3-west.jpg) · [B1 접근 후](river-basin-local-defects-evidence/after-b1-approach.jpg) · [성채 조망](river-basin-local-defects-evidence/after-b1-view.jpg) |

**Editor 정적 검사.** 문루와 반지하 가옥의 렌더·충돌 메시가 일치했다. 서쪽에서 틈이 보이던 두 픽셀의 레이가 보정한 아치에 닿았고, 지붕 수직 레이도 충돌했다. 부두 6개 인스턴스의 BoxCollider 참조와 지면 높이를 확인했다. 본선 지표 두 메시의 정점 13,706개는 지형 표본보다 4.1cm 높고, 지표 충돌체는 0개다. B3 동쪽 교대와 B1 진입 끝단을 제외한 본선 중심 캡슐 485개에서 지형 외 충돌 겹침이 없었다. 누락 스크립트와 시작·종료 Console 오류는 각각 0건이다. [정적 검사](river-basin-local-defects-evidence/editor-checks.txt) · [고정 카메라 좌표](river-basin-local-defects-evidence/camera-views.txt) · [Console](river-basin-local-defects-evidence/console.txt)

**중앙 본선 연속 Editor Play.** 세 건의 국소 보정을 적용한 뒤 길 표면을 추가하기 전에 주행했다. 호수 마을 (2320.000, 36.137, 970.000)에서 한 번 위치를 설정하고 가상 Gamepad로 북서 출구, B3/E2 갈림길, 현수교, B1 석교, 성채 문루를 이어서 통과했다. 도착점은 (2305.440, 89.083, 2085.072)이며 이동 1,940.8m, 312.6초, 수영 0프레임이다. 이동 중 TPS 카메라가 한동안 아래를 향해 가상 패드 오른쪽 스틱 입력으로 시점을 되돌렸다. 도중 위치 재설정은 0회였다. [연속 입력 로그](river-basin-local-defects-evidence/main-route-play.txt) · [현수교 첫 노출](river-basin-local-defects-evidence/route-b3-first.jpg) · [B1 이후](river-basin-local-defects-evidence/route-b1-vista.jpg) · [성채 도착](river-basin-local-defects-evidence/route-keep-in.jpg)

**저장본 구간별 Editor Play.** 가상 Gamepad와 기본 TPS를 사용했다. 각 구간의 시작점만 설정했다.

- 문루는 양방향으로 통과했다. 측면 시점에서 카메라와 캐릭터 머리 사이의 레이가 문루에 닿은 프레임은 서→동 43개, 동→서 10개다. 해당 화면에서 캐릭터가 보였고 등잔은 문루와 함께 페이드됐다. 희미한 등잔 윤곽은 남는다. [서→동](river-basin-local-defects-evidence/gate-west-east-occlusion.jpg) · [동→서](river-basin-local-defects-evidence/gate-east-west-occlusion.jpg)
- 항구는 맑은 18시 33분과 22시 23분 고정 화면에서 시장 표지 등잔, 경사, 부두 입구의 연결을 확인했다. 두 시간대에 (2816.000, 10.135, 248.000)에서 경사진 석재 안벽과 목재 모듈 이음부를 건너 상판 안쪽 (2826.000, 0.850, 약 139.74)까지 걸었다. 수영은 두 번 모두 0프레임이다. [해질녘 표지](river-basin-local-defects-evidence/harbor-dusk-sign.jpg) · [경사](river-basin-local-defects-evidence/harbor-dusk-slope.jpg) · [해질녘 접합부](river-basin-local-defects-evidence/harbor-dusk-5.jpg) · [야간 표지](river-basin-local-defects-evidence/harbor-night-sign.jpg) · [야간 입구](river-basin-local-defects-evidence/harbor-night-entry.jpg) · [야간 접합부](river-basin-local-defects-evidence/harbor-night-5.jpg)
- 북서 출구에서 (2221.524, 38.791, 1097.442)까지 새 흙길을 따라갔다. 별도 갈림길 재주행에서는 (1661.031, 48.948, 1548.039)에서 바위 충돌체에 걸렸다. 바위를 (1660.600, 48.833, 1548.900)에서 (1664.100, 48.853, 1551.300)으로 옮긴 뒤 같은 시작점부터 갈림길, B3, B1, 성채 지붕 조망점 (1895.435, 59.993, 1991.505)까지 이어 달렸다. E2는 본선에서 갈리는 방향을 확인했다. [호수 출구 재검증](river-basin-local-defects-evidence/lake-recheck-1.jpg) · [바위 전](river-basin-local-defects-evidence/before-fork-boulder.jpg) · [바위 후](river-basin-local-defects-evidence/after-fork-boulder.jpg) · [현수교 첫 노출](river-basin-local-defects-evidence/b3-b1-recheck-2.jpg) · [B1 이후 지붕](river-basin-local-defects-evidence/b3-b1-recheck-17.jpg)
- 사막에서는 가옥 북쪽 출입면을 따라 (3640.000, 61.378, 1531.800)에서 (3628.737, 62.478, 1529.891)까지 걸어 판벽, 돌과 항아리 접지를 확인했다. [TPS 화면](river-basin-local-defects-evidence/desert-front-3.jpg)

[문루·항구·호수 구간 및 최초 B3 실패 로그](river-basin-local-defects-evidence/final-sections-play.txt) · [바위 보정 후 B3~B1 및 사막 통과 로그](river-basin-local-defects-evidence/fork-and-desert-play.txt)

**미검증 및 사용자 테스트 대기.** 저장본 전체를 한 번에 다시 주행하는 검증, E2 하강로 내부 주행, 강우·안개 시인성과 야간 조명 성능 계측은 미수행이다. 마커 없는 야간 초견 길 찾기와 아트 인수는 `RB-NIGHT-01` 사용자 테스트 대기다.

**Editor 상태와 백업.** 단일 Unity Editor에서 대상 씬 한 개와 Edit Mode를 확인했다. 디스크와 열린 씬을 각각 `output/RiverBasinWorld/RegionArt/before-local-defects-20261125-211104/`의 `disk.unity`, `open.unity`로 백업했다. 두 SHA-256 해시가 일치했고, 직전 작업에서 열려 있던 바위 네 곳의 Y 차이는 이번 시작 상태에 없었다. Play 종료 후 열린 씬 사본과 저장본의 해시도 일치했다. 대상 씬을 Edit Mode로 다시 열었으며 저장 슬롯 파일 5개의 해시는 작업 전과 같다. [월드와 아트 위키](../wiki/world-art.md)

### 4km 저지대 전역 기복

**2026-11-23 구현 반영.** “산지가 아닌 이상 대체로 너무 평탄해”, “언덕도 없고 경사 높은 지역 없고 ‘탐험’할 맛이 없어”라는 제보를 반영했다. 남부 해안, 서부 숲, 중앙 분지, 동부 사막과 산기슭에 비대칭 능선과 안부 스물네 곳을 조형했다. Terrain 64장 중 51장에 영향을 주며, 기본 조형에서 2m 이상 높이 변화 구역은 약 2.48㎢, 최대 상승은 약 32m다. WorldBuilder AddDelta 패치 16개를 저장하고, 새 급사면에는 기존 권역 재질을 섞었다. 동부 바위 보호 경계가 둥글게 드러난 곳은 사면으로 연결하고 소품 세 개를 재접지했다. 지면 높이에 따라 수목 7,229개의 높이와 승격 에셋 10개를 동기화했다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#저지대-전역의-능선과-골짜기) · [좌표](../../Tools/RiverBasinWorld/Rebuild/world-relief-4km.csv) · [WorldDefinition](../../Assets/10.Datas/WorldBuilder/6effd90b68ea4b3d8f8caa5197fcfe34_Authoring.asset)

| 권역 | 조형 영향 범위에서 경사 24° 이상인 4m 격자 표본 | 적용 후 목표 경험 |
|---|---:|---|
| 남부 해안 | 707 → 6,110 | 만에서 능선 너머 다음 해안 조망 |
| 서부 숲 | 1,876 → 8,162 | 숲 안부와 연못 전망 사이의 시야 변화 |
| 중앙 분지 | 4,491 → 9,473 | 낮은 본선과 능선 조망길 사이 선택 |
| 동부 사막·산기슭 | 3,311 → 6,673 | 사암 사면을 돌아 좁은 골짜기로 내려가기 |

**Editor 검사 통과.** 저장본 높이 표본 16,641개와 조형값을 대조해 최대 편차 2.33cm를 확인했다. 수계 보호 표본 2,568개와 동선·거점 보호 표본 603개의 높이 편차는 0.04mm 미만이었다. Terrain 경계 112곳의 높이 차는 0m다. 길과 B3 현수교를 포함한 NavMesh 네 경로가 모두 `PathComplete`였다. 수목 데이터 18,666개에서 위치·프로토타입 불일치가 0건이며 배치 ID 순서도 보존했다. 저장 자산 해시가 달라진 조형 영역 밖 타일 다섯 장은 높이 편차 0.04mm 미만, Terrain Hole 변경 0건을 확인했다. [사전 계산](river-basin-world-relief-evidence/preflight.txt) · [저장본 검사](river-basin-world-relief-evidence/checks.json)

**Unity 화면과 지도.** 권역별 같은 조감 위치에서 촬영했고, 전역 미니맵을 4096²로 다시 만들었다. 기존 지도 스프라이트 GUID와 중심 좌표를 확인했다. [권역별 전후 비교](river-basin-world-relief-evidence/before-after.jpg) · [중앙 보행 높이 적용 전](river-basin-world-relief-evidence/central-ground-before.jpg) · [중앙 보행 높이 적용 후](river-basin-world-relief-evidence/central-ground-after.jpg) · [갱신한 전역 지도](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)

**RB-RELIEF01 · 사용자 테스트 대기.** `RiverBasin4km` Editor Play에서 새 저장을 만들 필요 없이 기존 플레이어와 평소 입력 장치로 확인한다. 중앙 분지 X/Z `(2508, 1550)` → `(2562, 1626)`, 남부 해안 `(1398, 364)` → `(1557, 274)`에서 낮은 쪽으로 우회한 뒤 사면을 오른다. 서부 `(1069, 2214)`와 동부 `(3641, 1794)`에서도 양쪽 경사를 비교한다. 올라갈 방향을 알아볼 수 있고, 능선 위에 도착했을 때 이전에 가려졌던 풍경이 보여야 한다. 길이 막히거나 경사가 읽히지 않으면 `RB-RELIEF01 / 좌표 / 진행 방향 / 증상`으로 기록한다. 실제 조작·카메라 품질과 전역 성능, Player·Addressables 빌드는 미수행이다.

#### 능선 발치의 인공 홈 보정

사용자 제보 “이 인위적인 파임은 뭐임”의 형태와 같은 홈을 서부 숲 남쪽에서 확인했다. 전역 기복 패스가 능선 한쪽에 적용한 절토가 떠 있는 물길처럼 길고 좁게 드러났다. 비교 위치 X/Z `(832, 1616)`은 전역 조형 전 56.87m에서 52.87m로 내려갔다. 첨부 이미지 각각의 좌표는 확인하지 못했다.

전역 기복 패치의 음수 높이값만 취소하는 AddDelta 패치 15개를 저장했다. Terrain 45장의 1m 표본 753,678개를 복원했고, 비교 지점은 56.87m로 돌아왔다. 조형 규격의 절토 입력을 0m로 갱신하고 수목 높이와 미니맵을 다시 맞췄다. Editor 검사에서 복원 격자 최대 편차 2.29cm, 보정 영역 밖 검사 표본의 높이 변화 0m, 타일 경계 112곳의 오차 0m를 확인했다. NavMesh 경로 4개와 수목 배치 18,666개가 통과했다. 사용자 제보 구도의 재확인과 실제 조작은 대기다. [검사 수치](river-basin-world-relief-evidence/groove-checks.json) · [갱신한 미니맵](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)

#### Terrain_3_2 선택 화면의 동쪽 홈 보정

첨부 구도를 Unity에서 재현했다. 선택 윤곽은 `Terrain_3_2`이지만, 원으로 표시된 홈은 동쪽 이웃 `Terrain_4_2`의 X 2094.79 / Y 40.20 / Z 1304.83 부근에 있다. 홈 양쪽 사면의 높이와 경사를 연결하는 WorldBuilder AddDelta 패치를 적용했다. 주변 바위 네 개는 당시 지면 대비 높이차를 유지하도록 Y를 맞췄다. [조감·근접 전후](river-basin-tile-3-2-evidence/before-after.jpg) · [WorldBuilder 패치](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/Patches/Terrain_4_2_ShallowGroove_2095_1305.bytes)

**Editor 정적·고정 화면 통과.** 1m 높이 표본 544개를 보정했다. 대표 횡단면의 1m당 최대 높이차는 0.656m에서 0.072m로 낮아졌다. 보정 마스크 밖 높이 변화와 인접 타일 네 변의 경계 오차는 0m다. 지형 충돌체 수직 Raycast 15/15와 `Terrain_3_2` 에셋 해시 일치를 확인했다. 씬 파일은 백업 대비 바위 네 개의 Y만 달라졌다. Editor Play 보행은 미수행이다. [보정 수치](river-basin-tile-3-2-evidence/checks.txt) · [경계와 충돌체 검사](river-basin-tile-3-2-evidence/final-editor-check.txt) · [월드와 아트 위키](../wiki/world-art.md)

### 4km 남부 호수 섬

**FEEL-RB-LAKES-01 · 경관과 이동 방식.** 사용자 피드백을 두 호수 섬과 R4 남안에 반영했다.

> 1. 다리만 덜렁 있는게 이뻐 보이지 않는다.
> 2. 섬만 덜렁 있는게 이뻐보이지 않는다.
> 3. 다리만 너무 길게 배치되어 예쁘지 않다.
> 이동 수단은 다리가 아니라 헤엄도 있고 공중 날기도 있으니 다리는 굳이 없어도 될 것 같다

**구현 반영.** 호수 보행교 10개와 52m B5 보행교를 철거했다. 서남쪽 호수는 버드나무와 자갈, 호수 마을 쪽은 넓은 수관과 갈대를 중심으로 배치했다. 섬 여덟 곳과 호안·유출 하천 양안에 구매 수목·바위·갈대 프리팹 502개를 군락으로 두고 상륙 방향을 비워 뒀다. 기존 수면 메시 10개에 수영 조회와 얕은 물 발소리 프로필을 연결했다. B1 석교와 기존 Sculpt 지형을 보존했다. [저작 스크립트](../../Tools/RiverBasinWorld/Rebuild/lake-islands-swim-art.cs.txt) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#남부-호수의-섬과-수영-동선)

**Editor 검사 통과.** 저장 씬을 다시 열어 횡단 11곳에서 중심과 좌우 1.8m의 단면을 확인했다. 양쪽 마른 땅과 수심 1.2m 이상 구간이 이어진 표본은 33/33이고, 경로 표본 위 충돌물은 0건이다. B5가 있던 구간은 깊은 물 약 22m, 양안 최대 종경사 23.7°다. 씬 레코드 감사에서 삭제는 교량 계층 두 곳에 한정됐다. 재촬영한 미니맵은 기존 GUID와 4096×4096 BC7 규격을 유지한다. [수치 검사](river-basin-lakes-evidence/swim-shore-editor-audit.txt) · [미니맵](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)

| Unity 고정 구도 | 변경 전 | 변경 후 |
|---|---|---|
| 서남쪽 호수 | [교량과 작은 섬](river-basin-lakes-evidence/west-before.png) | [버드나무와 상륙면](river-basin-lakes-evidence/west-after.png) |
| 호수 마을 | [교량과 초지 섬](river-basin-lakes-evidence/east-before.png) | [갈대와 중앙섬 수관](river-basin-lakes-evidence/east-after.png) |
| 유출 하천 | [B5 보행교](river-basin-lakes-evidence/outlet-before.png) | [양안의 수영 진입부](river-basin-lakes-evidence/outlet-after.png) |

**RB-ISLAND01 · 사용자 테스트 대기.** `RiverBasin4km`에서 서남쪽 호수 북안 (949, 1150) → 섬 → 남안 (1100, 550), 호수 마을 서안 (2452, 1065) → 섬 → 남안 (2900, 693)을 키보드 또는 게임패드로 수영한다. 역방향도 확인하고, 비행 가능한 상태라면 중앙섬의 열린 구간에 착지한다. 입수·출수가 자연스럽고 낮은 자갈면에서 카메라 가림이나 걸림 없이 움직이는지 본다. `RB-ISLAND01 / 호수와 방향 / 통과·실패·미수행 / 실제 증상 / 화면 또는 로그`로 기록한다. 실제 Play Mode 이동 계측과 성능 교차 검사는 미수행이다.

**보존과 정리.** 원래 섬 모양은 [초기 Sculpt 패치](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/Patches/1e41f2f3dbdb49c49aec4918b6beb653.bytes)에 있다. 적용 전 씬과 미니맵 사본은 로컬 `output/RiverBasinLakes/`의 `before-20261122-100305-173.unity`와 `minimap-original.png`에 보존했고, 중간본 10개(59.07MB)를 정리했다.

### 4km 미니맵

- **구현 반영.** [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 `SceneContext.WorldMapConfig`에 [전용 설정](../../Assets/10.Datas/Map/RiverBasin4km/MinimapConfig.asset)을 연결하고 탐험 HUD를 켰다. 기존 호수 월드의 아이콘과 표시 범위를 기준으로 미니맵은 한 변 약 90m를 보여준다. 탐험 HUD 설정은 월드 시계와 NPC 주변 대사에도 적용된다.
- **지도 원본.** 현재 Unity 씬의 64개 Terrain을 X/Z 0~4096m, 중심 (2048, 2048)에서 정북 기준으로 촬영했다. 지도에서 수계를 읽기 쉽도록 촬영 중에만 물 표면 42개를 파란색으로 표시하고 원래 재질을 복원했다. [배경 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)는 4096×4096, BC7, 밉맵 13단계로 임포트됐다. 수목 디테일은 촬영 이미지에서 희미하다.
- **Editor 검증 통과.** 저장된 씬의 지도 GUID를 확인했다. 씬 단독 Play Mode에서 HUD가 자동으로 표시됐고, 게임 HUD의 지도 토글을 호출해 전체 지도도 같은 스프라이트와 월드 좌표 설정을 사용함을 확인했다. 월드 북동 모서리 (4096, 4096)는 지도 중심 기준 (2048, 2048)로 변환됐다.
- **RB-MAP01 · 사용자 테스트 대기.** `RiverBasin4km` 씬을 열고 별도 저장 불러오기 없이 Play한다. B1 진입로에서 북쪽으로 이동하고 회전하며 미니맵의 플레이어 표시와 강·석교 위치를 비교한다. 키보드 `M`으로 전체 지도를 열어 현재 위치와 북쪽 상류·동부 사막의 방향이 맞는지 보고 다시 닫는다. 검은 배경, 위치 어긋남, 지도 열기·닫기 실패가 있으면 `RB-MAP01 / 결과 / 발생 위치와 증상 / 화면 또는 로그`로 기록한다.

### 4km 미니맵 재촬영과 Ctrl 이동

- **2026-12-11 전역 재촬영 · Editor 에셋 확인 통과.** [재촬영 스크립트](../../Tools/RiverBasinWorld/Rebuild/map-recapture.cs.txt)로 저장된 RiverBasin4km를 다시 찍어 적용했다. 미궁탑 옥상과 숲속 마을 북쪽 길이 새로 반영됐고, 서부 숲에 있던 타일 색 얼룩이 사라졌다. 4096×4096 BC7, 밉맵 13단계, 기존 GUID, 중심 (2048, 2048), `MapConfigDatabase` 연결을 확인했다. 씬과 `.meta`는 변경이 없다. 직전 지도는 `output/RiverBasinWorld/MapRefresh/20261211-before/`에 있다. 게임 화면 확인은 `RB-MAP05` 사용자 테스트 대기다. [지도 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)
  - **지면 칠 복원.** `Production/WaterfallCaves/Terrain_5_6_WaterfallCave.asset`(X 2560~3072 / Z 3072~3584)의 지면 칠이 Meadow 100%로 유실돼 눈·바위가 초록으로 보였다. 높이와 레이어 구성이 같은 `Terrain_5_6.asset`의 알파맵을 복사한 뒤 다시 촬영했다. 저장 후 재임포트해 원본과 차이 0, 동굴 구멍 319칸 유지를 확인했다. 수정 전 사본은 `output/RiverBasinWorld/TerrainPaint/20261211-before/`에 있다. 폭포 동굴 저작을 다시 실행하면 이 타일의 칠을 확인한다. 게임 화면 확인은 사용자 테스트 대기다.
  - **남부 호수 섬 타일.** `Terrain_2_1_MarkedFields.asset`의 Meadow 99%는 호안 능선(`LakesideRidge`) 단계에서 칠해진 상태라 복원 대상이 아니어서 수정하지 않았다. 타일 경계(X 1024, Z 512)에 물가 색이 끊겨 보이는 자국은 남아 있다.

- **2026-12-09 전역 재촬영 · Editor 에셋 확인 통과.** 저장된 RiverBasin4km(씬 미수정 상태)를 기존 촬영 스크립트로 정북 기준 재촬영했다. 수면 렌더러 83개는 촬영 중에만 지도용 파랑을 적용하고 복원했다. Unity에서 4096×4096, BC7, 밉맵 13단계, 기존 스프라이트 GUID, 중심 (2048, 2048), 범위 4096×4096m를 확인했고 `.meta`·`MinimapConfig.asset`은 변경이 없다. 직전 지도는 `output/RiverBasinWorld/MapRefresh/20261209-before/`에 보존했다. 게임 화면 확인은 `RB-MAP05` 사용자 테스트 대기다. [지도 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)
- **2026-11-29 전역 재촬영 · Editor 에셋 확인 통과.** 저장된 RiverBasin4km를 정북 기준으로 재촬영했다. 전후 이미지에서 남부 호수 사이의 초지와 능선, 서쪽 숲의 변화를 확인했다. 수면 렌더러 69개는 촬영 중에만 지도용 파랑을 적용했다. Unity에서 `MapConfigDatabase`의 RiverBasin4km 항목이 새 PNG를 기존 스프라이트 GUID와 파일 ID로 읽으며, 4096×4096 BC7과 밉맵 13단계를 확인했다. 지도 중심 X/Z (2048, 2048)와 범위 4096×4096m를 유지했다. [현재 지도](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)
- **RB-MAP05 · 사용자 테스트 대기.** RiverBasin4km를 Play하고 키보드 `M`으로 전체 지도를 연다. 탐험 안개가 걷힌 구간에서 남부 호수 주변 지형이 새 지도에 보이고 현재 위치 표시가 주변 지형과 맞으면 통과다. 결과는 `RB-MAP05 / 통과·실패·미수행 / 증상·위치 / 화면`으로 기록한다.

- **2026-11-28 R3 반영 전역 재촬영 · Editor 에셋 확인 통과.** 저장된 RiverBasin4km를 기존 촬영 방식으로 다시 찍었다. 전후 확대에서 초지부터 사막 사면까지 R3의 새 곡선이 들어갔고 이전 꺾은선이 사라진 것을 확인했다. 동일 경로에 적용한 PNG는 Unity에서 4096×4096, BC7, 밉맵 13단계로 확인했다. 기존 GUID, 스프라이트 참조, 중심 (2048, 2048), 범위 4096×4096m와 임포트 설정을 유지했다. 최신 배경을 게임 안에서 열어 보는 확인은 `RB-MAP04` 사용자 테스트 대기다. [갱신된 지도 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png) · [R3 도로 작업](#r3-초지와-사막-연결-본선)

- **2026-11-27 전역 재촬영 · Editor 에셋 확인 통과.** 저장된 `RiverBasin4km`를 편집 모드에서 정북 기준으로 다시 촬영했다. 설산 성채 도시, 채석장 작업장, 사막 정착지, 항구도시 등 11월 23일 이후 배치가 지도에 반영됐다. 수면은 부모 이름 대신 물 셰이더 3종으로 찾아 렌더러 65개를 촬영 중에만 파랑으로 표시했다. 옛 `quarry` 점선은 재구성한 채석장 작업장을 가로질러 제외했고, 설산 산길 점선은 성벽 안(X 3158~3348 / Z 3168~3392)에서 생략했다. 나머지 탐험로와 B3 본선 점선은 유지했다. 그 밖의 새 길은 씬의 지형·메시로 찍힌 모습이며 점선을 추가하지 않았다. 기존 GUID·4096×4096·BC7·밉맵 13단계·중심 (2048, 2048)를 확인했고, `.meta`와 `MinimapConfig.asset`은 변경이 없으며 촬영 후 씬은 저장 상태다. 직전 지도는 `output/RiverBasinWorld/MapRefresh/20261127-213202/`에 보존했다. [지도 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png) · [촬영 스크립트](../../Tools/RiverBasinWorld/Rebuild/map-recapture.cs.txt)
- **RB-MAP03 · 사용자 테스트 대기.** 이 씬을 Play하고 키보드 `M`으로 전체 지도를 연다. 설산 성채, 채석장, 사막 마을, 항구의 모습이 보이고 현재 위치 표시가 주변 지형과 맞으면 통과다. 결과는 `RB-MAP03 / 통과·실패·미수행 / 증상·위치 / 화면`으로 기록한다.
- **2026-11-23 전역 재촬영.** B3 사면 반영 후 저장된 `RiverBasin4km`의 Terrain 64개를 정북 기준으로 다시 촬영하고, 탐험로와 B3 본선 점선을 원본 경로로 다시 그렸다. 수면과 낙수 렌더러 56개는 촬영 중에만 파랑으로 표시했다. Unity에서 기존 지도 GUID·4096×4096·BC7·밉맵 13단계와 중심 X/Z (2048, 2048)를 확인했다. PNG `.meta` 해시는 동일하고 촬영 후 씬은 저장 상태를 유지했다. 새 배경의 실제 HUD 확인은 `RB-MAP02` 사용자 테스트 대기다. [지도 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png) · [직전 사면 작업](river-basin-gorge-relief.md#b3에서-호수-마을로-이어지는-사면--2026-11-23)
- **구현 반영.** 2026-11-22에 열린 `RiverBasin4km` 씬의 활성 Terrain 64개를 정북 기준으로 다시 촬영했다. 수면은 촬영 중에만 밝은 파랑으로 표시했다. [지도 PNG](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)는 4096×4096, BC7, 밉맵 13단계로 임포트됐다. 기존 스프라이트 참조, 중심 X/Z (2048, 2048), 범위 4096×4096m를 유지했다.
- **Editor Play Mode 통과.** HUD의 지도 토글을 호출해 전체 지도를 열고 새 배경의 에셋 경로를 확인했다. 가상 좌측 Ctrl과 EventSystem 클릭으로 X/Z (1780.97, 1887.47)에 이동했다. Game View 포커스를 설정한 뒤 가상 우측 Ctrl과 마우스 클릭을 UI 입력 모듈로 처리해 X/Z (1687.97, 1863.47)의 지면에 도착했다. 두 시도 모두 X/Z 오차 0m, Console 오류 0건이다. 기존 치트 연결을 사용했다.
- **RB-MAP02 · 사용자 테스트 대기.** Editor에서 이 씬을 Play하고 키보드 `M`으로 전체 지도를 연다. 강과 남쪽 호수 위치를 확인하고, 마커가 없는 땅을 Ctrl+좌클릭한 뒤 지도를 닫는다. 선택 지점에 도착하면 통과다. 실제 입력이나 지도 가독성 문제가 있으면 `RB-MAP02 / 결과 / 클릭한 위치와 증상 / 화면 또는 로그`로 기록한다. 현재 HUD 설정에서 소형 미니맵은 기본 비표시다.

### 4km 수중 색과 수면 경계 조사

- **FEEL-RIVER-BASIN-01 · 수중 연출.** 사용자 제보 “Riber Brains 4Km 맵 수중 쉐이더 왜ㅑ 이렇까?” 첨부 화면에서 가까운 암반은 또렷하고 화면 위쪽은 남색 단색에 가깝다. B1 Play 구간의 기존 [수중 캡처](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_B1_Underwater.png)에서도 같은 양상을 확인했다. 제보 화면의 정확한 위치·시야각과 재현 빈도는 모름.
- 열린 Editor의 활성 씬은 `RiverBasin4km`였다. B1의 `UnderwaterRegion`은 [UpperOptics](../../Assets/10.Datas/World/ToonWater/UpperOptics.asset)에 연결돼 있고, 마지막 수중 합성 기록은 수역 1개·체적 셀 11개·거절 0개였다. Play Mode는 미수행.
- [수중 합성](../../Assets/06.Shaders/Water/WaterSceneResolve.shader)은 수면 아래에서 비스듬히 올려다볼 때 전반사를 적용하며, 반사색을 수중 산란색으로 근사한다. [수중 광학](../../Assets/06.Shaders/Water/WaterCommon.hlsl)은 물속 경로가 길수록 같은 산란색에 가까워진다. 파도 프로필도 비어 있어 수면 각도 변화가 적다. 첨부 화면에서 두 경로가 차지하는 픽셀의 구분은 미확인.

### 4km B1 수중 합성 개선

- **구현 반영.** 수면 아래의 Fresnel 반사율을 물과 공기의 굴절률로 계산해 임계각에서 전반사로 연속적으로 이어지게 했다. 반사 방향에 따라 먼 물의 산란색에서 얕은 물의 색으로 이어진다. 이 계산은 관리 수역의 공통 셰이더에 적용된다. B1이 사용하는 [UpperOptics](../../Assets/10.Datas/World/ToonWater/UpperOptics.asset)는 남색 위주의 산란과 흡수를 청록 쪽으로 보정하고 기존 집광 무늬(Caustics) 세기를 0.12에서 0.22로 올렸다. 이 프로필과 메타는 기존 저장소의 월드 데이터 제외 규칙에 속한다.
- **Editor 고정 카메라 확인.** B1 좌표 X 1655 / Z 1961의 수평 잠수, 올려다보기, 수면 위 구도에서 수정 전후 각 3장(640×360, MSAA 1배)을 촬영했다. 최종 3장 모두 카메라당 합성 1회, 수역 1개·셀 11개, 거절·자홍색 픽셀 0이었다. 위를 바라볼 때 반사 영역의 밝기 변화와 하늘 경계의 전이를 확인했다. 카메라는 같으며 시간과 조명 상태는 고정하지 않았다. [수평 전](../../output/RiverBasinWorld/UnderwaterReview/under-level-before.png) · [수평 후](../../output/RiverBasinWorld/UnderwaterReview/under-level-final.png) · [위쪽 전](../../output/RiverBasinWorld/UnderwaterReview/under-up-before.png) · [위쪽 후](../../output/RiverBasinWorld/UnderwaterReview/under-up-final.png) · [수면 위 전](../../output/RiverBasinWorld/UnderwaterReview/above-before.png) · [수면 위 후](../../output/RiverBasinWorld/UnderwaterReview/above-final.png)
- **자동 검사.** 수치 검사에서 반사율의 0~1 범위, 단조성, 임계각 연속성과 수직 입사 약 2.04%를 확인했다. Unity `WaterRenderingContractTests`는 Play Mode 전환 중 실행 요청이 거절되어 미수행이다.
- **사용자 테스트 대기.** `FEEL-RIVER-BASIN-01`의 B1 수영로에서 잠수하고 시선을 수평에서 위로 올린 뒤 재부상한다. 수면 아래 반사의 톤 변화, 바닥과 물빛 구분, 재부상 시 급격한 색 점프 유무를 확인한다. 실제 입력·밤·비·GPU 시간은 미수행. 수정 전후 비교에 쓴 사진 6장은 보존했고 중간본 3장은 정리했다.

### 4km 북부 2단 폭포

2026-11-22 **제작 씬 반영·저장 · 가상 패드 Play 3경로 통과 / 미술·청감 사용자 테스트 대기.** 사용자 요청("RiverBasin4km에 폭포 연결해줘. 게임적으로 예쁘게 어울리게")으로 설계 순서(본선 → B2~B4 → 폭포)보다 앞당겨 제작했다.

- **위치 결정.** 설계의 X 2800 / Z 3300 부근은 폭 150m가 넘는 평탄한 초원이라 낙차를 만들면 보(洑)처럼 읽힌다. 반면 본류 상류 끝(계획 첫 제어점 X 2850 / Z 3360)은 초원 한가운데서 사각 수면으로 뚝 끊겨 있었다([작업 전](../../output/RiverBasinWorld/NorthFalls/before-downstream.png)). 그래서 그 바로 북쪽 산체 계곡 입구(립 X 2844 / Z 3418)에 폭포를 두었다. 이곳은 양옆 사면이 폭포를 감싸고, 폭포가 강이 시작되는 지점이 된다. 하류 방향은 (−0.08, 0, −1)이다.
- **구성.** 바위 틈 샘(수위 156.6) → 상단 폭포 약 9.4m(폭 6m) → 얕은 립 웅덩이(147.2, 수심 0.6m로 걸어서 건넌다) → 본 폭포 11.2m(폭 13~14m, 던짐 4m) → 낙수 웅덩이(136.04, 폭 약 26m, 중심 수심 4.0~4.2m) → 기존 본류 머리(136.04에서 하류로 0.09m/m 하강)로 이어진다. 웅덩이 서쪽 s 12~32는 17° 자갈 출구로 비워 두었고, 하류는 10° 이하로 얕아져 본류로 걸어 나간다.
- **지형.** Terrain_5_6 한 장의 X 2817~2865 / Z 3361~3452(3,249표본, 최대 절토 12.67m·성토 3.51m)만 바꿨다. 네이티브 높이를 고친 뒤 `WorldTerrainAuthoringSession.CaptureSculpt`로 **지형 명령 스택 7번째(AddDelta, 소유자 없음)**로 기록했다. 그래서 WorldBuilder 지형 재생성에도 유지된다. 적용 후 `EnsureReadyForBake`에서 미캡처 변경이 없음을 확인했다. alphamap은 4m 해상도(128²)라 급경사 NorthCliff·Rock, 립 하상 WeatheredRock, 물가 0.9m Shore만 칠했다.
- **수면·낙수.** 수면은 기존 본류와 같은 `Surface.mat`(Lake Water)의 1m 격자 3장(샘·립 웅덩이·낙수 웅덩이)이다. 모두 `FootstepWaterSurface`에 등록해 웅덩이는 수영, 립 웅덩이·샘은 얕은 물 걷기가 된다. 낙수는 호수 폭포 R3의 양면 중력 곡선 방식을 따른다. 재질은 `Lake Wide Fall` 복제본에 강 합성 값을 `Surface.mat`에서 복사했고, 몸통 색을 강의 탁한 초록으로 맞췄다(첫 청록은 렌더 비교에서 어긋났다). 상·하 폭포에는 `WaterfallLink`를 연결했다. 본류 머리 `Water_5_6`은 원본 WaterJoined 자산을 두고, 세 꼭짓점이 모두 웅덩이 안인 삼각형 32개만 뺀 파생 메시로 교체했다. 웅덩이 수면은 본류가 아직 136.04로 평평한 s 48까지 덮는다. 하류 하상은 본류의 실제 수면(s 46부터 하강)에서 깊이를 빼서 만들었고, 서쪽 굴착 폭은 본류 서안(q≈+3)에 맞췄다. 첫 시도에서는 평평한 웅덩이 수위 기준으로 대칭 굴착해, 수면 없는 갈색 오목지와 수심 0의 투명 띠가 생겼다([진단: 웅덩이만 끔](../../output/RiverBasinWorld/NorthFalls/diag-junction-poolOff.png)).
- **P05 대신 수작업 수면을 쓴 이유.** (1) 잇는 본류가 P05가 아닌 기존 Lake Water 수면이라, 폭포의 립 합성이 같은 셰이더 계열이어야 경계가 남지 않는다. (2) P05 수계를 재생성하면 B1 계층과 수영 어댑터를 지우고 다시 만들어 B1 재검증이 필요하다. (3) P05 폭포 curtain은 립→착지를 잇는 평평한 직선 띠다. 지형만 WorldBuilder 명령 스택에 기록했다.
- **암반·식생·연출.** 월드가 쓰는 Polyart EastLands 바위·절벽 17개는 낙구 양끝의 사각 윤곽과 지형 모서리를 덮는 기둥 바위, 웅덩이를 감싸는 절벽, 샘 바위, 물가 바위, 웅덩이 출구 여울의 반쯤 잠긴 강돌 3개다(총 20개). 목서·관목·갈대 12개도 함께 배치했다. 물보라·미스트 14개는 기존 RiverBasinWorld 입자를 복제했다. 소리는 B1 강바닥 루프와 구분되는 저역 굉음 12초 루프를 결정적 합성해 본 폭포(10~110m)와 상단 폭포(5~45m)에 붙였다.
- **Play 검증(가상 패드, 1920×1080).** [웅덩이 횡단 왕복](../../Tools/RiverBasinWorld/Rebuild/NorthFalls_PoolCross_PlayMode.txt): 동쪽 둑 → 수영 → 서쪽 자갈 출구 → 역방향, 수영 진입·이탈 각 2회, 막힘 0. [하류 출구](../../Tools/RiverBasinWorld/Rebuild/NorthFalls_Downstream_PlayMode.txt): 웅덩이 수영 → 본류 쪽 걸음 전환, 막힘 0. [립 낙하](../../Tools/RiverBasinWorld/Rebuild/NorthFalls_LipJump_PlayMode.txt): 동쪽 사면 → 립 웅덩이 걷기 → 낙구 낙하 약 14m → 수영 → 서쪽 상륙, 막힘 0. 당시에는 낙하 피해가 없었다. 이후 추가한 [낙하 피해](fall-system.md)에서도 깊은 물 착지는 안전하지만 이 동선은 다시 확인해야 한다. Play 중 Console 오류는 0이다. 실제 입력·카메라 체감은 대신하지 않는다.
- **화면.** [하류 TPS](../../output/RiverBasinWorld/NorthFalls/play-tps-downstream-final.png) · [서쪽 출구 TPS](../../output/RiverBasinWorld/NorthFalls/play-tps-west-beach.png) · [정면](../../output/RiverBasinWorld/NorthFalls/v2-front.png) · [측면](../../output/RiverBasinWorld/NorthFalls/v2-side.png) · [조망](../../output/RiverBasinWorld/NorthFalls/v2-vista.png) · [수중](../../output/RiverBasinWorld/NorthFalls/v2-underwater.png) · [하류 접합부 TPS 구도](../../output/RiverBasinWorld/NorthFalls/junction-final-tps.png) · [하류 접합부 서쪽](../../output/RiverBasinWorld/NorthFalls/junction-final-west.png)
- **남은 확인·주의.** (1) 하류에서는 본류 수면이 출구 여울(s≈49)에서 웅덩이 쪽으로 완만하게 오르는 경사 꺾임이 보인다. 여울 강돌로 자연 지형처럼 보이게 했으나, 미술 인수는 사용자 확인이 필요하다. (2) 기존 본류 `Water_5_6`에는 수면 등록이 없어 웅덩이를 벗어나면 수영이 아니라 걷기다(작업 전부터 같은 상태). (3) 물소리는 합성 임시 음원이며 청감 인수 대기다. (4) 성능·밤·비 미계측. (5) 작업 후 검사에서 B1 P05 수계 계층 지문이 P05 수면 재질 값 차이로 불일치했다. 작업 전 상태는 확인하지 않았다. 이번 작업에서 해당 재질을 바꾸지 않았고 git 기준 변경도 없다. P05 재생성 전에 확인해야 한다.
- **재생성 시 유지 범위.** 지형은 명령 스택 7번째라 WorldBuilder 지형 재생성에도 남는다. P05 수계 재생성은 이 폭포를 건드리지 않는다. 다음 경우에는 표시된 단계를 다시 실행해야 한다. 본류 수면(WaterJoined)을 다시 생성하면 잘라낸 `Water_5_6`이 원본으로 돌아가 웅덩이 위에 사각 머리가 다시 겹치므로 `north-falls-trim`을 다시 실행한다. P06 생태 등으로 alphamap을 다시 쓰면 `north-falls-paint`를 다시 실행한다(paint는 작업 전 백업 기준이라 그 백업도 갱신해야 한다). 수작업 메시·바위·입자는 지형 높이가 바뀌면 water 이후 단계를 다시 실행한다.
- **저작 기록·되돌리기.** [Tools/RiverBasinWorld/Rebuild/north-falls-*.cs.txt](../../Tools/RiverBasinWorld/Rebuild/north-falls-run.cs.txt)를 `north-falls-run.cs.txt`가 공용 형상 정의와 함께 terrain → paint → water → trim → dress → fx → capture 순으로 실행한다. `north-falls-reset`은 이번 Sculpt 명령만 지형 스택에서 빼고 「북부 폭포」 계층·생성 메시·재질·본류 메시·alphamap을 작업 전으로 되돌린다. 작업 전 사본은 `output/RiverBasinWorld/NorthFalls/backup/`(Terrain_5_6·씬·월드 정의·alphamap)에 있다. 제작 반복 중 생긴 미참조 Sculpt 패치·세션 4벌은 지웠다(그 반복들에 대한 Editor Undo는 쓸 수 없다). 최종 패치 `86ff23fc…`와 세션 스냅샷 `c1920703…`(84MB, 미추적)만 남겼다. 기존 작업들도 세션 스냅샷을 보존해 왔다. 다만 100MB 미만이라 커밋할 때 함께 포함될 수 있다.

사용자 테스트: RiverBasin4km을 단독 Play하고 Hierarchy의 `북부 폭포`로 이동하거나 하류 본류(X 2836 / Z 3362)에서 북쪽을 본다. 결과는 `NF-조망/접근/수영/상륙/립낙하/소리 | 통과·실패·미수행 | 증상·위치`로 남긴다.

### 4km 거리 안개 조사

2026-11-21 열린 Unity Editor의 활성 [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에서 `RenderSettings.fog` 활성, `ExponentialSquared`, 밀도 `0.00062`를 읽고 저장값과 대조했다. `PC_RPAsset`의 기본 Renderer에 [수중 렌더러 기능](../../Assets/02.Scripts/Gameplay/World/UnderwaterRendererFeature.cs)이 활성화되어 있다. 이 기능이 수역을 합성할 때 [WaterCommon](../../Assets/06.Shaders/Water/WaterCommon.hlsl)에서 공기 구간의 거리 안개를 계산한다. Play Mode 화면과 Player 확인은 미수행이다. [월드 위키](../wiki/world-art.md)

### 4km 서부 가을 숲 전역 식생

2026-11-21 **제작 씬 반영 · 자동 검사와 Editor Play 왕복 통과 / 성능 목표 미달 / 미술 인수 사용자 테스트 대기.** 설계의 [서부 가을 숲](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#서부-가을-숲과-수변-식생) 범위 X 440~1450 / Z 1600~2900과 사당 접근 능선에 126m 파일럿의 수종·풀 규칙을 넓혔다. 설계 순서상 본선(호수 마을 → B3 → B1 → 성채)이 먼저지만 사용자 요청에 따라 숲을 앞당겼다. 본선 도로가 확정되면 숲 가장자리를 아래 스크립트로 재평가한다.

- **방식.** 이 월드에는 P06 `WorldEcology`가 없고 P06 적용은 alphamap을 다시 쓰므로 쓰지 않았다. 전역 좌표 기반 결정적 스크립트 [forest-west-populate.cs.txt](../../Tools/RiverBasinWorld/Rebuild/forest-west-populate.cs.txt)(인자 [forest-west-run.txt](../../Tools/RiverBasinWorld/Rebuild/forest-west-run.txt))로 TerrainTree·Terrain Detail·표시 거리만 썼다. 높이·지표 재질은 그대로다. 파일럿의 나무 219그루(식재 범위 X 845~1023 / Z 2174~2384), 풀(상자 X 826~1024 / Z 2172~2412), 관목 오브젝트 26개는 유지했다. 상자 안에서 파일럿 나무가 없던 서쪽·북쪽 띠는 새 수목으로 채웠다. 저장본은 기록 파일 내용을 그대로 붙여 실행한 결과이며, 같은 인자로 dry 실행해 생성 수와 피복률이 같게 나오는 것을 확인했다. 인자 파일은 `mode=dry`로 두었다.
- **배치.** `Terrain_0~2_3~6` 12장에 파일럿과 같은 순서의 수목 프로토타입 12종 + 목서 관목 3종, 풀 3종(0.5m 셀·InstanceCountMode)을 맞췄다. 새 인스턴스는 18,447개로 대형·어린 활엽수 10,780, 묘목 5,432, 관목 2,235다. 구역별 수종은 연못·개울 둑 자작나무 위주, 숲 안 목서·너도밤나무, Z 2720 이북과 사당 능선길 구리·황금 목서, 길·가장자리 어린 나무·어린 활엽수다. 낮은 주파수 잡음으로 수관이 비는 공터를 만들고 풀은 수관 아래에서 성기게, 공터·길가에서 촘촘하게 했다.
- **수치(정적).** 핵심 숲 수관 피복 55.4%(숲 안 59.6, 능선 55.6, 물가 28.9, 가장자리 29.2). 대형 수목 최근접 간격 p10/p50/p90 7.2/8.1/10.8m. 파일럿 포함 전 수목 18,666그루 중 순환로·사당길 중심 4m 안 0, 길 중심에서 수관 반경+2m 안의 어린 활엽수 0, 실제 수면 메시 아래 0, 강가 마을·사당 부지 0, 지면 이탈 0. 첫 감사에서 길 4m 안 묘목 11그루, 길로 가지가 넘어오는 어린 활엽수 8그루를 찾아 스크립트 최종 필터로 막았다. 숲 타일 10장의 표시 설정은 풀 90m·나무 340m·빌보드 95m로 같다.
- **파일럿 경계.** 바깥 대형 수목 밀도가 파일럿의 약 두 배라 상자 바깥 50m에 걸쳐 대형 수목(0.5배→1배)과 풀(0.75배→1배)을 서서히 늘렸다. 대형 수목 밀도는 상자 안 47그루/ha, 바깥 60m 띠 72그루/ha다. [북쪽 경계](../../Tools/RiverBasinWorld/Rebuild/ForestWest_PilotSeam_North.png) · [서쪽 연못 둑](../../Tools/RiverBasinWorld/Rebuild/ForestWest_PilotSeam_West.png). 서쪽 연못 둑 공터에 같은 크기의 자작나무 묘목이 고르게 흩어져 있어 군락처럼 보이지 않는 점은 미술 확인 항목이다.
- **나무 충돌.** 숲 타일 10장 모두 TerrainCollider 나무 충돌이 켜져 있다. Play에서 대형 수종 9종(목서 6, 자작나무, 너도밤나무 2)은 네 방향 수평 레이가 모두 줄기에 맞았다. 어린 활엽수·너도밤 묘목·관목은 충돌이 없다(아래 결함).
- **화면.** [내부 수관과 하층 풀](../../Tools/RiverBasinWorld/Rebuild/ForestWest_S1_Interior.png) · [순환로에서 강가 마을 방향](../../Tools/RiverBasinWorld/Rebuild/ForestWest_LoopToVillage.png) · [사당 능선길](../../Tools/RiverBasinWorld/Rebuild/ForestWest_ShrineRidge.png) · [TPS 순환로](../../Tools/RiverBasinWorld/Rebuild/ForestWest_LoopEdge_TPS.png) · [TPS 사당 능선](../../Tools/RiverBasinWorld/Rebuild/ForestWest_ShrineRidge_TPS.png). 이 다섯 장은 파일럿 경계 보정으로 재생성하기 전 배치다. 수종·규칙은 같지만 개별 나무 위치는 다르다. 상공 캡처는 나무 표시 거리 밖이 섞여 밀도 판단에 쓰지 않는다([참고](../../Tools/RiverBasinWorld/Rebuild/ForestWest_S1_Aerial.png)).
- **Editor Play 왕복(1920×1080, 가상 패드, [프로브](../../Tools/RiverBasinWorld/Rebuild/forest-west-probe.cs.txt)).** 순환로 가장자리(Z 2560 경계), 숲 안 자유 보행(X 1024 경계), 사당 능선길, 개울 동안(Z 2048 경계) 최종 배치로 다시 왕복한 네 경로 모두 막힘 0, 안정 지지 100%(5,557 / 4,524 / 5,355 / 3,149 표본)다. 이전 배치 첫 실행의 막힘 1건은 3m 안 장애물이 없는 지점의 2.65초 프레임 정지에 따른 오판이었다. 그래서 판정에 프레임 수 기준을 함께 쓰도록 고쳤다. Console 오류는 기존 Localization 1건뿐이다. [순환로](../../Tools/RiverBasinWorld/Rebuild/ForestWest_LoopEdge_PlayMode.txt) · [숲 안](../../Tools/RiverBasinWorld/Rebuild/ForestWest_Interior_PlayMode.txt) · [사당 능선](../../Tools/RiverBasinWorld/Rebuild/ForestWest_ShrineRidge_PlayMode.txt) · [개울](../../Tools/RiverBasinWorld/Rebuild/ForestWest_CreekBank_PlayMode.txt)

**성능 목표 미달.** 최종 배치 이동 CPU p95는 23~42ms, GPU p95는 15~33ms로 16.7ms를 넘는다(사당 능선 CPU 23~25 / GPU 15~17ms, 순환로 33~40 / 25~28ms, 숲 안 30~32 / 25ms, 개울 36~42 / 31~33ms). 파일럿 기준은 CPU 39~42 / GPU 20~21ms였다. 이동 중 1.8~8.9초의 프레임 정지가 경로마다 0~1회 나타났다(개울 복귀 8.9초, 사당 복귀 1.8초, 이전 배치 순환로·숲 안 2.6~2.8초). 같은 지점에 서서 다시 계측하면 재현되지 않아 원인은 미분류다. 플레이 체감에 직접 닿는 문제라 Profiler로 먼저 분류해야 한다.

| 같은 지점 정지 계측 (X 1000 / Z 2450, 서향) | CPU p50 1회 / 2회 | GPU p50 1회 / 2회 |
|---|---:|---:|
| 전체 | 24.3 / 25.4ms | 19.4 / 21.5ms |
| 풀 끔 | 21.8 / 35.7ms | 19.4 / 16.5ms |
| 나무 끔 | 17.6 / 20.7ms | 17.1 / 14.9ms |
| 식생 모두 끔 | 16.9 / 18.3ms | 15.1 / 11.0ms |

정지 계측은 재생성 전 배치에서 했다. 나무가 가장 큰 항목이고(표시 340m 안 4,431그루), 식생을 모두 꺼도 CPU가 16.7ms 근처다. 나무 표시 340/260/200/140m 비교는 같은 340m 설정이 30.9 → 27.4ms로 흔들려 Editor에서 효과를 판정하지 못했다. 저장값 340m를 유지한다. [식생 항목 비교](../../Tools/RiverBasinWorld/Rebuild/ForestWest_Bench_PlayMode.txt)(2회차 기록) · [나무 거리 비교](../../Tools/RiverBasinWorld/Rebuild/ForestWest_BenchTreeDist_PlayMode.txt). 목표 판정은 Profiler를 붙인 Player 계측이 필요하며 별도 지시 전에는 실행하지 않는다.

**남은 항목.**
- 사용자 테스트 대기: 실제 입력으로 숲길·공터·연못 조망 확인, 카메라 회전 가림, 수종·색 배합과 길 양옆이 가로수처럼 곧게 늘어서 보이는지에 대한 미술 판단, 밤 장면.
- 해결(2026-11-28): `TerrainCollider: MeshCollider is not supported` 경고. 외부 원본은 두고 [프로젝트 Variant 2종](../../Assets/03.Prefabs/Environment/RiverBasinWorld/TerrainTrees/)을 만들어, 4km 씬이 쓰는 TerrainData 12장의 프로토타입 8·11번만 교체했다. 어린 GenTree는 휘어진 줄기를 따라 루트 캡슐 3개를 두었다. 약 1.8m의 `TGV_Beech_Sapling_01A`는 가는 묘목 군락에서 이동이 걸리지 않도록 충돌을 두지 않았다(기존처럼 통과).
  - 확인: 임시 평지의 Play Mode 검사에서 캡슐이 인스턴스 회전 90°와 크기 1.5배를 따랐다. Play 중 TerrainData 12장을 임시 생성했을 때와 씬을 다시 열었을 때 해당 경고는 0건이었다(교체 전 상태를 같은 방식으로 돌린 대조 실행은 미수행). HEAD와 비교해 높이·알파·구멍·디테일·나무 인스턴스는 같고 프로토타입 참조만 다르다. 타일 7장은 파일이 약 263KB 줄었다. 이 중 `Terrain_2_3`·`Terrain_0_6`을 새 경로에 첫 임포트해 대조한 결과, 스플랫 서브에셋 4개의 fileID와 픽셀 해시가 같았다(크기 감소의 직렬화상 원인은 특정하지 않음). 수목 승격 표는 갱신할 항목이 없었다.
  - 공유 범위: 같은 TerrainData를 쓰는 `RiverBasin4kmSnowFortress` 씬에도 교체가 적용된다(해당 씬은 열어 확인하지 않음). Variant 경로는 기존 `.gitignore`의 `/Assets/03.Prefabs/Environment/*` 규칙에 걸려 추적되지 않는다. 같은 지형이 참조하는 VisualR1 수목 프리팹도 같은 상태다. 지형 에셋만 다른 작업 환경에 옮길 때는 이 폴더를 함께 옮긴다.
  - 사용자 테스트 대기: 어린 GenTree 줄기 충돌감과 주변 길 막힘. NavMesh는 다시 베이크하지 않아 NPC 경로가 새 충돌과 겹치는지는 확인하지 않았다.
  - 주의: 씬이 쓰지 않는 이전·검토용 TerrainData(`Terrain_2_4.asset`, `ForestReview_Terrain_1_4.asset` 등)는 원본 프리팹을 계속 참조한다. 이것을 복사해 타일을 다시 만들면 Variant로 다시 바꿔야 한다.
- 미수행: 청크 로드·재진입, Player 계측, 숲 바닥 지표 재질 보정(현재 Meadow·Forest 혼합 유지), 갈대·수생 식물 호안 띠.

#### 지면 식생 자연화 (사용자 제보 · 2026-11-21)

**제작 씬 반영 · 같은 구도 비교 캡처 완료 / Play 계측·미술 인수 사용자 테스트 대기.** 사용자 제보는 "잔디 배치가 인위적이고 어디나 같은 풀"이다. 원인은 이전 스크립트 세 곳이었다. 수관 원 경계에서 풀 밀도가 0/1로 끊겼고, 길 가장자리 감쇠 폭이 모든 길에서 같았다. 또 모든 칸이 같은 3종을 70/20/1.5% 비율로 뽑아 균일한 점무늬가 됐다.

- **방식.** 풀은 나무 배치와 분리한 결정적 스크립트 [forest-west-grass.cs.txt](../../Tools/RiverBasinWorld/Rebuild/forest-west-grass.cs.txt)(인자 [forest-west-grass-run.txt](../../Tools/RiverBasinWorld/Rebuild/forest-west-grass-run.txt), `scale=1.4`)가 소유한다. 그늘은 실제 배치된 TreeInstance(17,691그루)와 이후의 반응형 수목 GameObject에서 계산한다. 그래서 나무를 다시 배치하면 이 스크립트를 이어서 실행한다. [forest-west-populate.cs.txt](../../Tools/RiverBasinWorld/Rebuild/forest-west-populate.cs.txt)는 이제 나무만 쓴다. 파일럿 상자의 풀도 같은 규칙으로 다시 만들었다. 옛 균일 풀과 새 풀 사이에 이음새가 생기기 때문이다. 본문은 [run-script.cs.txt](../../Tools/RiverBasinWorld/Rebuild/run-script.cs.txt)로 파일을 그대로 컴파일해 실행한다.
- **규칙.** 수관 그늘은 연속값으로 바꾸고 4m 블러와 잡음을 넣었다. 길 거리와 감쇠 폭(1.2~4.7m)은 잡음으로 흔들었다. 도메인 왜곡한 저주파 잡음으로 군락 유형을 고른다. 유형은 물가(짙은 녹색), 숲 바닥(포기로 뭉치고 맨땅·낙엽 더미 얼룩), 무성한 풀밭(키 큰 황갈색 풀 포함, 칸당 최대 2), 건조 능선·양지 사면(마른 황토색), 보통 틈이다. 약 4m 주기 잡음으로 포기를 만들고, 그늘이 옅은 곳에는 억새·들꽃 군락을 둔다.
- **에셋.** [환경 에셋 카탈로그](../asset-catalog/plant.html)에서 Farmlands 풀 3종 메시, Farmlands 키 큰 풀, EastLands 억새, Toon Golden Valley 들꽃 군락 2종과 낙엽 더미를 골랐다. 구매 원본 대신 프로젝트 소유 재질 복제본(`Assets/10.Datas/World/RiverBasinWorld/ForestWest/` 8개, 인스턴싱 켬)과 Detail 프리팹(`Assets/03.Prefabs/Environment/RiverBasinWorld/ForestWest/` 11개)을 만들었다. 가을 풀은 B1 재질보다 밑동을 밝게 해 지면과 이었다. 어두운 포기가 밝은 지면에서 구멍처럼 보였기 때문이다. B1 재질은 그대로다. Idyllic FlowerMeadow는 위에서 삼각형 판으로 보여 폐기했다.
- **수량.** 숲 경계 안 풀 인스턴스 3,240,697 → 2,771,383(85%). 프로토타입은 3종에서 11종으로 늘었다. 인스턴스 총량은 줄었지만 패치·프로토타입별 그리기 호출은 늘 수 있다. 성능 판정은 Play 계측이 필요하다.
- **비교.** 같은 위치에서 적용 전후를 찍었다. [숲 안 전](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/Before_Interior.png) · [숲 안 후](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/After_Interior_1.png) · [능선 전](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/Before_Ridge.png) · [능선 후](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/After_Ridge2.png) · [공터 들꽃 군락](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/After_Overview2.png). Editor Console의 풀 관련 오류는 0건이다.
- **사용자 테스트 대기.** 실제 이동 중 풀 밀도의 변화와 색 배합, 길 가장자리, 들꽃·억새 군락의 빈도, 숲 바닥 낙엽 더미를 확인한다. 이동 계측(CPU·GPU p95)은 미수행이다. 지표 재질이 밝은 단색 잔디라 풀 사이 바닥이 인공적으로 보이는 문제는 남아 있다. 숲 바닥 지표 재질 보정은 별도 작업이다.
- **저장 에셋 재확인.** Unity Editor에서 지형 12장을 읽어 숲 경계 안 인스턴스 2,771,383개, 각 타일의 프로토타입 11종, 누락된 풀 프리팹 참조 0건을 확인했다. 연결 재질은 9종이며 새로 생성된 재질 수는 확인하지 않았다. 풀 프리팹과 재질 경로는 현재 Git 제외 대상이다. 나무 배치 스크립트는 현재 풀 쓰기를 건너뛰며, 건너뛴 지점 아래에 옛 풀 배치 코드가 남아 있다.

#### 서부 숲 지면 식생 레퍼런스 비교

2026-11-23 **Phase 0 지표 요인 비교와 Phase 1 색 보정 후보 구현.** 제작 씬을 미리보기로 열어 지형 데이터·레이어·풀 재질을 메모리에서 복제했다. 같은 네 구도를 1280×720, FOV 54로 렌더했다. 재현 절차는 제작 씬을 편집 모드로 연 뒤 [측정 스크립트](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/measure-ground-vegetation.cs.txt) 본문을 Unity MCP에서 실행하는 것이다. [설계](../../Assets/docs/design/world-art/environment/RIVER_BASIN_GROUND_VEGETATION_REFERENCE_DESIGN.md)

- **지표.** X 440–1450 / Z 1600–2900과 교차한 타일 9장 모두 레이어 8개를 사용한다. 7장은 URP Terrain/Lit, `Terrain_0_5`와 `Terrain_1_5`는 Sand Lit이다. Meadow의 원본 알베도는 평균 선형 휘도 약 0.353, Forest는 0.203이다. 각 구도 전방 12m 표본에서 Meadow 비중은 숲 안 48.6%, 능선 76.9%, 공터 71.0%, 낮은 공터 72.2%였다. 가까운 타일의 풀과 나무를 숨긴 비교에서는 알베도 감쇠와 Meadow를 Forest로 치환하는 조작 모두 노출된 지표를 어둡게 했다. Meadow 전량 치환은 흙색 얼룩이 강하게 드러나는 진단용 조작이다. [지표 비교와 보정 후보](river-basin-grass-reference-evidence/ground-comparison.jpg) · [타일·재질 원시 측정](river-basin-grass-reference-evidence/measurements.txt)
- **풀과 성능.** 같은 사각형 안에 저장된 풀 수는 2,304,680개다. 앞서 보고한 2,771,383개는 사당 능선까지 포함한 배치 범위다. InstanceCountMode의 API 상한은 프로토타입별 셀당 16, 관측 최대는 2였다. 제작 타일은 90m, 검증 씬의 직렬화 값은 80m 8장과 90m 1장이다. 풀 11종 중 7종이 `UPG_Grass` 원본을 쓴다. 80m·디더링·노이즈 배수는 정지 이미지로 기여도를 확정하기 어렵다. 같은 기준값으로 연달아 렌더해도 Editor 바람 시간에 따라 픽셀이 움직였다. 후처리를 끄면 이 구도에서는 화면 평균이 소폭 밝아졌다. [요인 비교](river-basin-grass-reference-evidence/factors.jpg) · [이미지 변화량](river-basin-grass-reference-evidence/image-deltas.txt)
- **색 보정 후보.** 기존 스플랫·풀 수·풀 종·거리·셰이더를 유지한 복제본에서 Forest와 Meadow 알베도 remap을 완만하게 낮추고, `UPG_Grass` 재질 6개의 밑동 녹색 성분을 함께 낮췄다. 숲 안 지표와 풀 밑동의 색 차이가 줄었고 공터와 능선의 변화는 작았다. [비교 이미지의 마지막 두 열](river-basin-grass-reference-evidence/ground-comparison.jpg)
- **검증.** 편집 모드에서 게임 카메라 렌더 52장과 캡처 중 오류·경고 0건을 기록했다. MCP 응답은 전송 중 끊겼으나 디스크의 52장과 마지막 로그까지 확인했다. 실제 Game 뷰의 날씨·움직임, draw call, CPU/GPU, 플레이 품질은 미수행이다. 과거 캡처의 뷰 종류는 확인할 수 없었다. 사용자 테스트는 같은 네 구도에서 그림자 속 밑동이 구멍처럼 보이는지, 걸을 때 풀밭 밀도와 길 가장자리가 읽히는지 확인하고 구도명·통과/실패·화면으로 회신한다. Player 성능 계측은 사용자 지시 대기다. Phase 2 바람과 Phase 3 열린 풀밭은 후속 작업이다.
- **근거 보관.** 비교판 2장과 측정값(382,102바이트)은 이 문서 옆에, 최종 전체 해상도 PNG 52장(97,159,557바이트)은 `output/RiverBasinWorld/GrassReferencePhase0/`에 보관했다. 초기 캡처와 연결 확인 이미지(64,522,409바이트)를 정리했고, 임시 미리보기 씬과 복제본은 Unity에서 닫고 해제했다.

##### Phase 1 제작 반영

- **지표 색 저장 완료.** 타일 9장의 미사용 Sandstone·WeatheredRock 슬롯에 보정 Forest·Meadow 레이어를 넣었다. 숲 사각형 X 440–1450 / Z 1600–2900 안에서만 해당 가중치를 옮기고, 안쪽 40m에 걸쳐 전환했다. 복제본과 실제 저장 작업에서 모두 8개 슬롯과 알파맵 전체 채널의 재읽기 검사를 통과했다. 제작 씬 파일, 공유 원본 레이어, 풀·나무 배치, 지형 높이는 같은 데이터를 사용한다. [적용 스크립트](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/apply-ground-tone.cs.txt) · [보정 레이어와 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/ForestWestGround/) · [적용 검사](river-basin-grass-reference-evidence/production-apply.txt)
- **풀 밑동 색 저장 완료.** 초기 자동 승인 검토 이후 사용자가 `Terrain_0_6`·`Terrain_1_6`·`Terrain_2_6`을 포함한 재질 적용 범위를 승인했다. 제작 타일 12장의 Detail 참조를 확인하고 `FW_MI_Grass` 재질 6개의 `_ColorBottom`에 후보와 같은 RGB 배율 0.94/0.89/0.95를 적용했다. 백업과 비교해 재질 6개에서 해당 속성만 변경됐고 meta의 SHA-256은 같았다. 이 재질은 기존 Git 제외 경로에 있다. [적용 스크립트](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/apply-grass-bottom-tone.cs.txt) · [재질 검사](river-basin-grass-reference-evidence/grass-bottom-apply.txt)
- **저장본 확인.** 보정 가중치가 생긴 알파맵 표본 80,519개, 범위 밖 표본 0개, 누락된 풀 프리팹·재질 참조 0개를 확인했다. 타일 9장의 meta는 백업과 SHA-256이 같았다. 경계 안쪽·타일 경계·범위 밖을 포함한 6구도 전후 12장을 렌더했고 캡처 중 오류는 0건이었다. 숲 안 지표에서 색 변화가 가장 뚜렷했고, 타일 경계 비교에서 새 색 경계가 눈에 띄지 않았다. 실제 Game 뷰에서 이동 중 거리별 경계·디더링과 드로우 콜/CPU/GPU는 사용자 테스트 대기다. 같은 여섯 구도와 경계에서 지면 색 띠 또는 밝기 튐이 보이면 위치와 화면을 남긴다. Phase 2 바람과 Phase 3 열린 풀밭은 후속이다. [제작 전후 비교](river-basin-grass-reference-evidence/production-comparison.jpg) · [저장본 촬영 스크립트](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/capture-production-ground.cs.txt)
- **복구 근거.** 작업 직전 타일 9장과 meta(43,868,785바이트)는 `output/RiverBasinWorld/GrassReferencePhase1/backup-20261123-215356-731/`에 있다. 전후 원본 PNG 12장(23,774,897바이트)은 같은 Phase 1 폴더에 보관했다. 임시 렌더 리소스는 해제했다.
- **풀 밑동 저장본 확인과 복구.** 사당 능선·서북 사면을 포함한 8구도의 전후 16장을 렌더했고 캡처 오류는 0건이었다. 서부 숲 안쪽 풀 밑동의 색 변화는 작았다. 실제 Game 뷰에서 눌러붙는 어두운 포기나 이동 중 색 튐이 생기는지 사용자 확인이 필요하다. `output/RiverBasinWorld/GrassReferencePhase1/grass-bottom/`에 PNG 16장(30,310,761바이트)과 `backup-20261123-215750-096/`의 재질·meta 12개(34,069바이트)를 보관했다. [풀 밑동 전후 비교](river-basin-grass-reference-evidence/grass-bottom-comparison.jpg)
- **피드백 후 지표 톤 보강.** 사용자 비교에서 차이가 작아 노출 지표가 많은 숲 안과 타일 경계를 중심으로 기존값·중간값·강한 값을 복제본에서 비교했다. 숲 안에서 풀 사이가 갈색 흙으로 읽힌 강한 값을 채택했다. 전용 레이어 2개의 `DiffuseRemapMax`는 Forest (0.231, 0.30, 0.52, 1), Meadow (0.260, 0.286, 0.64, 1)이며 각각 해당 속성 한 줄만 바뀌었다. 제작 저장본 8구도에서 오류 0건이다. 숲 안 확대 영역의 평균 sRGB G−R은 최초 10.44 → 기존 보정 8.27 → 최종 0.08이었다. 풀의 화면 점유율이 높은 능선과 공터의 변화는 작았고, 실제 이동과 성능은 검증 대기다. 비교 원본 PNG 26장(50,735,254바이트)과 이전 레이어·meta(2,079바이트)는 `output/RiverBasinWorld/GrassReferencePhase1/tone-tuning/`에 보관했고 임시 미리보기 씬은 해제했다. [최초·이전·최종 확대 비교](river-basin-grass-reference-evidence/ground-tone-final.jpg)

##### Phase 2 풀 형태와 방향성 바람

- **제작 반영.** 타일 9장에서 키 큰 가을 풀의 메시 높이 환산 범위를 0.50–0.90m, 억새를 0.56–0.90m로 조정하고 폭에 편차를 줬다. 경계 타일 8장은 두 프로토타입의 숲 안·밖 밀도 배열을 나눠 숲 밖 63,178포기의 기존 배율을 보존했다. 서부 숲 인스턴스 2,304,680개와 기존 셀별 총량을 유지했다. 나무 배열과 프리팹 순서는 적용 전후 일치했다. [복제 비교](river-basin-grass-reference-evidence/phase2-shape-comparison.jpg) · [경계와 범위 밖](river-basin-grass-reference-evidence/phase2-boundary-comparison.jpg) · [셀 검사](river-basin-grass-reference-evidence/phase2-preview-checks.txt)
- **셰이더.** `UPG_Grass`의 본체·그림자·깊이·노멀·모션 벡터에 동일한 변위 함수를 연결했다. 모션 벡터에는 이전 풍향과 이전 프레임 시간도 입력한다. 밟기 입력에 프레임 이력이 없어 벡터의 전후 위치에는 같은 접촉 오프셋을 적용한다. 반응형 파생은 `VegetationReactionShaderAuthoring.Generate`로 재생성했다. 원본·파생은 각 10패스, 가져오기 오류 0건이다. 기존 URP GBuffer 폐기 예정 경고 1건씩 남아 있다.
- **사용처.** 공용 셰이더의 새 바람 배율 기본값은 0이다. 제작 씬에서 원본 셰이더를 직접 참조한 7종의 전용 재질 6개에만 0.23m 또는 0.32m를 저장했다. 이 재질은 서부 숲과 사당 능선 타일 12장에서 사용한다. 별도 B1 가을 풀과 `TD_Grass_Fresh`·`TD_Grass_Lime`는 배율 기본값을 사용한다. 억새는 기존 PlantGraph로 바람을 처리한다. 제작 타일에는 `TerrainDetailReaction` 컴포넌트가 없음을 확인했다.
- **Editor Play.** 2560×1440, 품질 0, VSync 1, 같은 TPS 좌표·FOV·날씨에서 정지 계측 8초. CPU p50/p95 25.76/40.00 → 23.66/32.02ms, GPU 22.16/28.98 → 21.81/27.29ms, 드로우 콜 p50/p95 10,183/10,185 → 10,185/10,188. 측정 구간 뒤 패드 입력에서 플레이어 밟기 입력 최고값은 0.833 → 0.850, 수집 구간 Console 오류는 0건이다. 단일 Editor 구도 참고값이다. 영상은 실제 Game 뷰의 약 3fps 표본을 재생한다. [전 로그](river-basin-grass-reference-evidence/phase2-before-play.txt) · [후 로그](river-basin-grass-reference-evidence/phase2-after-play.txt) · [전 영상](river-basin-grass-reference-evidence/phase2-game-before.mp4) · [후 영상](river-basin-grass-reference-evidence/phase2-game-after.mp4)
- **회귀 검사.** 환경 반응·환경 바람 상태·식생 저작·반응 통합 EditMode 4개 그룹에서 83/83 실행을 마쳤고 작업은 성공 상태다. 방향성 바람을 켠 같은 파생 풀을 GPU로 렌더해 젖음 7,844픽셀의 명도 감소, 연소 5,572픽셀의 적색 발광 증가, 완전 소진 뒤 남은 픽셀 0을 확인했다. 모션 벡터 패스가 이전 풍향을 읽고 파생 셰이더의 연료 소거가 해당 패스에도 적용되는지 소스를 대조했다. [젖음·연소·소진 검사](river-basin-grass-reference-evidence/phase2-reaction-render.txt)
- **재현과 복구.** [복제 촬영 스크립트](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/capture-vegetation-shape.cs.txt) · [제작 반영 스크립트](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/apply-vegetation-shape.cs.txt) · [Play 계측·촬영](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/probe-vegetation-play.cs.txt) · [제작 적용 기록](river-basin-grass-reference-evidence/phase2-production-checks.txt). 작업 직전 타일·전용 재질·meta와 셰이더는 `output/RiverBasinWorld/GrassReferencePhase2/`에 백업했다. 타일·전용 재질 meta 15개는 백업과 SHA-256이 일치했다.

##### Phase 3 서부 숲의 열린 풀밭

- **제작 반영.** 기존 수관의 중심과 LOD0 메시 반경을 표본화해 피복 추정치 24.1%인 X 1170 / Z 2270을 골랐다. 볕이 드는 X 반경 약 18m, Z 반경 약 24m의 기존 식생 셀에 키 큰 가을 풀 1,311포기를 보탰다. 가장자리는 수관 그늘과 군락에 따라 성기게 했고, 인접 띠에서 같은 풀 1,311포기를 회수했다. `Terrain_2_4`의 해당 레이어 패치 총량은 6,163개, 서부 숲 전체는 2,304,680개다. [낮은 두 시점과 가장자리](river-basin-grass-reference-evidence/phase3-meadow-comparison.jpg)
- **복제 후 저장.** 복제 씬의 세 구도 전후 6장과 풀 셀 재읽기를 확인했다. 제작에 적용한 패치의 SHA-256이 복제 검증본과 일치한다. 추가 셀과 기존 길 중심 사이 최소 146.17m, 수면·보호 부지 침범 0이다. 나무를 고르거나 이동시키지 않고 기존 `TreeInstance` 배열의 모든 값과 프로토타입 순서가 일치하는지 확인했다. 같은 나무 인덱스와 벌목·반응 배치표를 사용한다. [복제 지형 검사](river-basin-grass-reference-evidence/phase3-preview-checks.txt) · [제작 적용 기록](river-basin-grass-reference-evidence/phase3-production-checks.txt)
- **Game 뷰.** 남쪽 X 1170 / Z 2250에서 Phase 2와 같은 해상도·품질·풍향으로 서서 8초씩 계측한 뒤 가상 패드로 풀밭 쪽을 걸었다. 최초 전후 계측 카메라 위치는 (1170.00, 66.98, 2245.15), 피치 14°, FOV 55°다. 수집 구간의 Unity 오류는 전후 0, 최대 플레이어 밟기 입력은 0.841 → 0.834였다. 영상은 실제 Game 뷰의 약 3fps 표본을 재생한다. [전 영상](river-basin-grass-reference-evidence/phase3-game-before.mp4) · [후 영상](river-basin-grass-reference-evidence/phase3-game-after.mp4)
- **재현.** [수관 표본화](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/find-meadow.cs.txt)로 후보를 찾고 [풀밭 패치](../../Tools/RiverBasinWorld/Rebuild/GrassCompare/shape-open-meadow.cs.txt)의 `preview`에서 촬영했다. `apply`는 같은 패치 해시를 확인하고 한 TerrainData의 풀 레이어만 저장한다. 적용 직전 TerrainData와 meta는 `output/RiverBasinWorld/GrassReferencePhase3/`에 보관했다.

| Editor 정지 계측 | CPU p50 / p95 (ms) | GPU p50 / p95 (ms) | 드로우 콜 p50 / p95 |
|---|---:|---:|---:|
| [Phase 3 전](river-basin-grass-reference-evidence/phase3-before-play.txt) | 23.13 / 249.10 | 21.24 / 25.25 | 11,039 / 11,039 |
| [Phase 3 전 재측정](river-basin-grass-reference-evidence/phase3-before-repeat-play.txt) | 24.11 / 34.88 | 21.39 / 29.17 | 11,034 / 11,034 |
| [Phase 3 후](river-basin-grass-reference-evidence/phase3-after-play.txt) | 24.25 / 32.34 | 21.62 / 28.09 | 11,040 / 11,648 |

첫 기준 측정에 순간 지연이 있었고, 적용 후 드로우 콜 상위 표본이 늘었다. 표의 값에는 Editor 전체 프레임의 변동이 포함된다. 이후 별도 월드 기복 저작으로 제작 지형이 바뀌어 같은 조건의 추가 계측은 보류했다.

- **최신 저장본 확인.** 월드 기복 작업 후에도 풀밭 패치 해시, 서부 숲 저장 풀 2,304,680개, 누락 참조 0을 확인했다. 남쪽 지면 높이는 Y 64.32m에서 73.16m로 올라갔다. 같은 X/Z와 지면 기준 카메라 높이로 세 구도를 다시 찍었으며, 최신 지형에서는 낮은 시점으로 사면을 따라 이어지는 풀과 성근 나무가 보인다. 촬영 오류 0건이다. [최신 지형의 풀밭](river-basin-grass-reference-evidence/phase3-current-terrain.jpg) · [최신 에셋 재검사](river-basin-grass-reference-evidence/phase3-final-recheck.txt)

###### 사용자 테스트 대기

같은 `RiverBasin4km`를 Editor Play하고 평소 쓰는 입력 장치로 이동한다. X/Z 좌표를 기준으로 아래 항목을 확인한다.

| ID | 이동과 관찰 지점 | 통과 조건 |
|---|---|---|
| FG-01 풀 형태와 시야 | 숲 안 (1000, 2450), 능선 (1360, 2850), 공터 (1130, 2330)를 기본 TPS 시점으로 걷는다. | 가을 풀과 억새 높이가 구별되고 캐릭터와 길이 걷는 동안 읽힌다. |
| FG-02 바람과 밟기 | 풀밭 남쪽 (1170, 2250)에서 북쪽을 보고 잠깐 서 있다가 (1170, 2270)까지 걷는다. 돌아서 경계를 다시 지난다. | 멀리 있는 풀 결은 풍향을 따르고, 가까운 풀은 발 주변에서만 눕는다. 수관과 풀 밀도 전환에 눈에 띄는 띠가 없다. |
| FG-03 사당 능선 | (1310, 3235)에서 기존 사당길을 따라 걷는다. | 공유 재질의 바람으로 길과 진행 표식이 가리지 않는다. |

결과는 `항목 ID / 통과·실패·미수행 / 좌표·방향 / 화면 또는 로그`로 남긴다. 실제 퀘스트 진행과 저장·재로드, Terrain Detail 모션 벡터 버퍼의 픽셀 판정은 미수행이다. Player·Addressables 빌드와 Player 성능 계측은 사용자 지시 대기다.

#### 반응형 수목 승격 설계와 Play 실측

##### 벌목 낙하와 장작 드롭

**플레이어 충돌 제외 · 구현 반영.** 사용자 요청에 따라 낙하 방향 탐색과 물리 틱에서 플레이어 레이어를 제외한다. 플레이어가 경로에 머물러도 낙하가 진행된다. 지형·구조물 접촉은 기존 안전 각도에서 정착한다. RB-VEG-06의 플레이어 대기는 이 정책으로 대체했다.

- Unity EditMode **61/61 통과**. 지형 시험은 플레이어가 있는 경우와 없는 경우 모두 지면에 닿기 직전 정착했다. 실제 목서·침엽수 프리팹 4종의 복제본은 지형이 없는 시험 환경에서 플레이어 캡슐이 경로에 남아 있는 동안 각 수종의 목표 각도 85°까지 회전했다. 실제 맵의 플레이어 입력 확인은 사용자 테스트 대기다.

**RB-VEG-06 · S3 · 구현 반영.** 사용자 제보는 “나무가 자기 자신한테 부딪혀서 그런지 넘어가다가 마는데?”였다. RiverBasin4km Play에서 목서 두 그루가 각각 진행도 0.015와 0.052에 `BlockedDuringFall`로 정착한 것을 확인했다. 두 위치를 정착 후 같은 각도로 재검사했을 때 충돌체가 남아 있지 않았다. 나무 자신의 하위 콜라이더는 검사에서 제외된다. 해당 두 건을 멈춘 콜라이더는 기록되지 않았다.

- 플레이어만 낙하 경로를 막으면 SO에 저작된 초기 막힘 시간만큼 마지막 안전 각도에서 기다린다. 그 안에 플레이어가 비키면 같은 방향으로 낙하를 이어가고, 계속 막히면 안전하게 정착한다. 지형·구조물의 정착 판정은 유지한다.
- Unity EditMode **61/61 통과**. 목서·침엽수 실제 프리팹 4종을 복제해 약 6° 기울었을 때 플레이어 캡슐을 0.2초 동안 넣었다. 네 그루 모두 약 6°를 유지하다가 캡슐을 치운 뒤 약 14.7°까지 낙하를 이어갔다.
- **사용자 테스트 대기.** 나무가 기울기 시작한 뒤 경로 가장자리에 잠깐 들어갔다가 나온다. 멈췄던 줄기가 이어서 쓰러지고 보상은 정착 뒤에 한 번 나오는지 확인한다.

**RB-VEG-05 · S2 · 구현 반영.** 사용자 제보는 “나무들 파괴가 안되고 있는데? 공격도 안되고”였다. RiverBasin4km Play Console에서 `ReactiveEnvironmentDestruction` 생성 중 `LayerMask.NameToLayer` 호출 예외가 반복됐다. RB-VEG-04에서 추가한 정적 초기화가 원인이었다. 레이어 조회를 컴포넌트의 `Initialize`로 옮겨 인스턴스 생성 중 Unity API 호출을 제거했다. 첨부 화면의 나무 좌표와 무기·입력 장치는 미상이다.

- Play 종료 후 최신 어셈블리가 로드됐으며 해당 타입에 정적 초기화가 없는 것을 확인했다. 실제 목서 2종·침엽수 2종 프리팹 복제본 4개에서 줄기 Collider가 피격 대상으로 연결됐다. `HitRequest` 4회에 내구도가 100→75→50→25→0으로 줄고, 0.6초 후 절단 줄기 회전이 진행됐다. 반응형 환경 EditMode **61/61 통과**.
- 같은 지형 6타일의 144개 표본에서 가까운 플레이어 때문에 초기 막힘으로 분류되는 수가 23→9로 줄었다. 남은 9개는 플레이어 충돌 범위가 절단점 앞까지 걸친 배치였다. 실제 맵에서 플레이어 입력으로 벌목하는 확인은 사용자 테스트 대기다.

**RB-VEG-04 · S3 · 구현 반영.** 사용자 제보는 “나무 넘어가는 모션이 아예 안나와”였다. 위치와 실행 환경은 미상이다. 실제 지형 6타일의 수목 배치를 복제해 절단점 뒤 0.6m에 플레이어 캡슐을 두자 144그루 중 23그루에서 낙하 대신 대체 잔해가 표시됐다. 해당 23그루는 캡슐을 치우면 쓰러졌다.

- 낙하 방향 반대쪽에 완전히 위치한 플레이어의 충돌 범위가 회전에서 멀어지는 줄기 밑단에 닿는 경우를 제외한다. 플레이어가 절단점 앞에 걸치거나 실제 낙하 경로로 들어오면 각도 검사에서 계속 막힌다.
- 런타임·Editor 테스트 어셈블리 독립 컴파일을 통과했다. 절단점 뒤 플레이어와 낙하 경로를 막는 플레이어를 기존 회귀 검사에 넣었다. 열린 RiverBasin4km의 Play 세션을 유지했으며, 해당 세션에서 새 코드가 아직 로드되지 않은 것을 확인했다. 수정 후 Unity 테스트와 지형 복제본 재시험은 미수행이다.
- **사용자 테스트 대기.** RB-VEG-03A에서 줄기에 바짝 붙은 상태로 마지막 타격을 하고 그 자리에서 낙하를 본다. 문제가 남으면 위치, 무기, Editor 또는 exe 여부와 화면을 남긴다.

**RB-VEG-03 · S3 · 구현 반영.** 제보 원문은 “근데, 넘어가는 게 아니라 제자리에서 파괴된 메시가 가라앉은 것 처럼 보이는 나무들이 있어. 이게 아니라 맞은 방향 반대편으로 자연스럽게 넘어가는게 좋아. 개선해”였다. 발생 좌표, 빈도, 무기·슬롯·입력 장치는 미상이다.

- 막힘에 따라 낙목의 세로 배율을 줄이던 처리를 제거했다. 목서와 침엽수에 근접 타격을 하면 공격자 바깥쪽을 우선하며, 장애물이 있으면 그 방향의 좌우로 안전 궤적을 찾는다. 중간에 막힌 줄기는 마지막 안전 각도에 정착한다. 처음부터 낙하가 불가능하면 저작된 짧은 잔해를 사용한다.
- **자동 검증 통과.** 반응형 환경 EditMode 60/60. 처음부터 막힌 경우의 대체 잔해, 쓰러지던 줄기가 막혔을 때의 각도와 크기, 저장 복원, 장작 1회 지급과 밑동 유지, 지형 접지 검사를 포함한다.
- **RB-VEG-03A · 사용자 테스트 대기.** RiverBasin4km에서 평지와 경사의 목서·침엽수를 서로 다른 방향에서 벤다. 열린 곳에서 수관이 공격자로부터 멀어지고, 벽이나 이웃 줄기 주변에서는 갈 수 있는 방향으로 기울거나 안전한 각도로 멈추는지 확인한다. 줄기가 세로로 눌리지 않아야 하며 정착 뒤 장작이 한 번 나오고 밑동이 남아야 한다. 증상이 남으면 위치와 무기, 영상을 기록한다.

**RB-VEG-02 · S3 · 구현 반영.** 사용자 재확인에서 “아직 나무가 쓰러지는 연출 없이 사라지는 경우가 있고, 연출 끝나기도전에 사라지는 경우도 빈번함”을 보고했다. 밑동 유지 요청도 반영했다. 캐릭터·무기·슬롯·입력 장치는 미상이다.

- 목서의 지형 원형에 줄기 Collider가 있다. 승격과 파괴가 같은 프레임이면 해당 지형 타일에 원형 숨김을 먼저 반영한 뒤 낙하 경로를 검사한다.
- 목서 4종과 침엽수 3종은 앞·옆·뒤 낙하 경로를 검사하고 빈 경로가 없으면 안전 각도까지 쓰러진다. 처음부터 막히거나 초반에 멈춘 상부는 현재 위치에서 짧게 주저앉는다. 쓰러짐 또는 붕괴가 끝난 뒤 0.45초의 정착 여운을 거쳐 장작을 판정하고 상부만 소거한다. 공용 수종 프리팹·레시피를 사용하는 지역에도 적용된다.
- 직접 배치 수목은 원래 밑동을 유지하고 지형 수목은 기존 밑동 프로토타입으로 인계한다. 저장을 다시 불러와도 파괴된 수목의 밑동이 보인다.
- **자동 검증 통과.** Unity 반응형 환경 EditMode 77/77 통과. 최초 막힘과 낙하 중 막힘 각각에서 붕괴 중 저장 복원, 드롭과 상부 소거 순서, 밑동 유지를 확인했다. 실제 프리팹 16개를 임시 프리뷰 씬에 인스턴스화해 막힌 상부가 움직이고 마지막에 비활성화되며 밑동이 활성으로 남는 것을 검사했다.
- **사용자 테스트 대기.** RB-VEG-02A는 평지와 경사의 목서·침엽수에 강한 공격을 한 번 가해 낙하와 드롭 순서를 확인한다. RB-VEG-02B는 벽이나 다른 줄기 가까이에서 낙하·붕괴와 상부 소거 사이에 끊김이 있는지 확인한다. RB-VEG-02C는 저장·재진입 후 같은 자리의 밑동과 장작 중복 여부를 확인한다. 문제가 보이면 항목 ID와 위치, 무기, 입력 장치, 화면 또는 Console 로그를 남긴다.

**RB-VEG-01 · S3 · 구현 반영.** 제보 원문은 “현재는 그냥 바로 사라지면서 어색하게 보여”였다. RiverBasin4km에서 반응형 식생을 마지막 타격으로 파괴할 때의 시각 결함이다. 발생 빈도, 회귀 여부, 캐릭터·무기·슬롯·입력 장치는 미상이다.

- 수목은 완전히 비어 있는 낙하 경로를 우선한다. 경로가 지형에 닿으면 가능한 방향으로 쓰러지고 마지막 안전 각도에서 정착한다. 구조물이나 액터로 낙하가 막히면 기존 안전 붕괴를 사용한다.
- 마을의 파괴 가능 관목 두 정의는 원래 형상을 0.7초 동안 기울인다. 파괴 시 충돌을 해제하고 저장에서 복원할 때 경과 시간에 맞춰 각도를 복원한다.
- 타격 파괴 보상은 정착 뒤 기존 드롭 원장에서 한 번 처리한다. 목서 4종·침엽수 3종은 기존 장작 수량 범위에 60%, 관목 두 정의는 장작 1개에 25%를 적용한다. 공용 수종 정의를 참조하는 다른 지역도 같은 확률을 사용한다. 화재 보상은 별도 드롭 표를 따른다. 드롭 서비스가 지연되면 저장된 위치로 재시도한다.
- **자동 검증 통과.** Unity 컴파일 오류 0건, 반응형 환경 통합·연출 EditMode 75/75 통과. 지형 접촉 전 낙하, 관목 중간 각도 복원, 장작 지급과 시각 정리 순서를 자동 검사했다. Unity에서 대상 정의 9개의 레시피 유효성과 장작·확률·수량 참조를 확인했다.
- **사용자 테스트 대기.** RiverBasin4km Editor Play에서 테스트용 슬롯과 평소 입력 장치를 사용한다. RB-VEG-01A는 연못 동쪽 목서와 깊은 숲 침엽수를 평지와 경사에서 기본 공격으로 파괴한다. 마지막 타격 후 나무가 쓰러지고, 드롭이 나온 경우 정착 뒤 장작이 먼저 나타나며, 수관은 이어서 정리되어야 한다. RB-VEG-01B는 시작 마을의 관목에서 같은 순서를 확인한다. 중복 드롭이나 즉시 소실, Console 오류가 보이면 항목 ID·위치·무기·입력 장치와 화면 또는 로그를 기록한다.

**구현 및 제작 씬 반영.** 4km 씬의 지형 10장에 목서 6종 **6,118그루**를 연결했다. 씬은 RiverBasin 날씨 시간표를 사용한다. 사당 능선 금색·구리색 목서를 위해 기존 씬의 색과 임포스터 텍스처를 반응형 재질 복제본에 옮겼다. 자작나무·너도밤나무·어린 활엽수와 관목은 TerrainTree로 유지한다. [지형 나무 승격 설계](../../Assets/docs/design/world-art/environment/TERRAIN_TREE_PROMOTION_DESIGN.md) · [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

- **채택 방향.** 평소에는 TerrainTree로 두고 상호작용이 일어난 나무만 반응형 GameObject로 승격한다. 원장에는 승격된 실물만 등록하고 바뀐 나무만 저장한다. 선례는 지형 풀을 셀 단위 C# 객체로 반응시키는 `TerrainDetailReaction`이다. [지형 나무 승격 설계](../../Assets/docs/design/world-art/environment/TERRAIN_TREE_PROMOTION_DESIGN.md)
- **Play 실측(Terrain_1_4, 1,820그루).** 런타임 사본 생성 3.7ms·4.3MB, 한 그루 숨김 직후 정지 없음(3회), 숨긴 나무는 화면에서 사라짐. 줄기 충돌은 콜라이더 데이터 재지정(3~7ms)으로만 제거됐고 대조 나무는 유지됐다. 플레이어가 그 타일에 서 있는 상태에서 재지정해도 KCC 안정 지지가 끊기지 않았다. 사본 직후 한 나무의 높이가 0으로 읽힌 결과는 원인 미확인이며 설계 문서에 기록했다. 한 그루의 프로토타입 교체는 Unity가 거부해 밑동 교체는 전체 배열 재설정(0.08~0.38ms)으로 한다. Play 종료 뒤 원본 에셋과 씬은 변경 없음. 세부는 설계 문서의 실측 표.
- **상한과 저장.** 32개를 넘기지 않으며 타격으로 풀이 찼을 때 반응이 끝난 실물을 먼저 반환한다. 전부 반응 중이면 새 타격은 받지 못하며 지속 열은 다시 조회한다. 베이기 전의 부분 피해는 현재 실행에서만 이어지고, 저장은 벌목·연소 변화만 기록한다. 낙하·연소 중인 목서는 로드 후 기존 원장에서 이어진다.
- **측정 중 정지.** 2.0초(숨김 전)와 1.3초(숨김 15프레임 뒤) 정지가 있었다. 반복 3회에서는 숨김 직후 정지가 없어 숨김 비용으로 판정하지 않았다. 앞서 기록된 원인 미상 정지와 함께 Profiler로 분류할 항목이다.
- **재배치.** 원본 TerrainData를 다시 저작한 뒤 [4km 승격 연결 도구](../../Assets/02.Scripts/Editor/RiverBasinTerrainTreeAuthoring.cs)의 `Apply()`를 실행한다. 같은 위치·수종의 ID를 이어받는다. 이 단계에서는 지형이나 풀 배치 스크립트를 재실행하지 않았다.
- **구현본 Editor Play 확인.** 날씨 준비, 지형 사본 10장 순서 검증, 초기 활성 실물 0개를 확인했다. `Terrain_1_4`의 금색 목서(X 925 / Z 2332)에 줄기 프록시를 통해 피해를 전달하니 내구도 100→99, 등록 1개, 저장 0개였다. 다음 프레임에 지형 원형 숨김, 지형 줄기 레이 0/4, 플레이어 안정 지지를 확인했다. 벌목 타격은 낙하 레코드를 만들고 보상 확정 뒤 같은 인덱스를 밑동으로 바꿨다. 메모리에서 반응 원장을 내보내고 다시 불러와 밑동 유지와 원본 프로토타입 보존을 확인했다. 근처 목서에 지속 열원을 두자 별도로 승격되고 그을림이 저장됐다.
- **자동 검증.** Unity 정상 컴파일과 반응형 환경 통합 EditMode 56개가 통과했다. 부분 피해는 실제 저장에서 제외되며 같은 실행에서 재승격하면 이어지고, 벌목은 저장·로드 뒤 한 레코드로 남는 회귀 검사를 포함한다. 에셋 감사에서 ID 6,118개 중복 0건, 표시·승격 프리팹의 LOD 렌더러 24개 메시·재질 일치와 인스턴싱 활성화를 확인했다. 작업 전과 Play 종료 후 원본 TerrainData 12장 SHA-256이 모두 일치했다.
- **사용자 테스트 대기.** 연못 동쪽에서 목서 타격·낙하·밑동과 자작나무의 이동 충돌을 확인하고, 사당 능선에서 금색·구리색 목서의 피격 전후 수관 색과 LOD 전환을 확인한다. 연쇄 전파, 비에 의한 소화, 실제 저장 슬롯 재진입, 여러 타일 동시 승격 시 프레임 시간도 남아 있다. 원거리 직격 투사체는 플레이어 주변 프록시가 있는 범위에서 미승격 나무를 맞힐 수 있다. 불이 꺼져 살아남은 나무의 그을림은 다음 승격 때 다시 표시된다.

### 4km 숲 연못 동쪽 식생 적용

2026-11-21 **제작 씬 반영 및 정적 검사 통과.** 약 126m 숲길의 시작은 X 988 / Z 2320, 연못 조망은 X 880 / Z 2257이다. [환경 에셋 카탈로그](../asset-catalog/tree.html)에서 확인한 Dreamscape EastLands 목서, Toon Golden Valley 자작나무·너도밤나무·어린 나무와 Farmlands 어린 활엽수의 검증 배치를 [RiverBasin4km 제작 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 옮겼다. 연못 측 자작나무 21그루, 숲 내부 목서와 너도밤나무, 밝은 틈의 어린 나무 44그루를 포함해 TerrainTree 219그루와 프리팹 관목 26개를 배치했다.

- `Terrain_1_4`에 0.5m 셀, 풀 65,277개, 풀 표시 90m, 나무 표시 340m 및 빌보드 기준 95m를 적용했다. 길 중심이 읽히도록 검증본 도색을 경로 주변 409개 표본에 섞었다. 타일 가장자리의 재질 가중치는 기존 제작 데이터를 유지했다.
- 검증 씬에서 1080p 가상 패드 왕복 시 지지 표본 1,482개 모두 안정이었다. 연못 앞 회전 캡처에서 캐릭터와 호안이 보였다. [검증 씬 왕복 로그](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Review_PlayMode.txt) · [연못 방향](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Review_Orbit2.png)
- 제작 씬을 다시 열어 Terrain 및 TerrainCollider 64쌍, Missing Script 0건, 대상 타일 전체 높이 일치, 동쪽 경계 높이차 0m를 확인했다. [제작 씬 에셋 검사](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Assets.txt)
- **제작 씬 Editor Play 통과.** B1 기본 시작점에서 로드한 뒤 검증 입력으로만 숲길 시작점에 이동했다. 가상 패드로 126m 구간을 왕복해 안정 지지 888/888을 확인했다. 두 방향에서 낮은 풀 사이의 길이 읽혔고 연못 앞과 숲 내부에서 카메라를 회전한 캡처에 캐릭터가 보였다. [숲길 진입](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Production_Start.png) · [역방향](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Production_MidBack.png) · [연못이 열리는 장면](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Production_Orbit3.png) · [수관 아래 회전](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Canopy_Orbit3.png) · [왕복 로그](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Production_PlayMode.txt)
- **상주 타일 경계 Editor Play 통과.** X 1008 / Z 2329에서 X 1040 / Z 2344까지 왕복해 X 1024를 양방향으로 넘었다. 안정 지지 197/197. 서쪽을 바라본 두 경계 캡처에서 가까운 풀과 수관의 갑작스러운 누락이 관찰되지 않았다. 이 경로는 `Terrain_1_4`와 `Terrain_2_4`가 모두 상주한 제작 씬이다. [동쪽으로 통과](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Boundary_CrossEast.png) · [서쪽으로 복귀](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Boundary_CrossWest.png) · [경계 로그](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_Boundary_PlayMode.txt)

**1080p Editor 성능 목표 미달.** RTX 3060 Ti, D3D11, PC 품질·렌더 스케일 1, VSync 1에서 워밍업 후 같은 카메라와 가상 패드 경로로 한 번씩 왕복했다. 캡처 없이 `FrameTimingManager`의 유효 CPU/GPU 표본을 집계했다. CPU는 프레임 전체 시간이다.

| 설정 | CPU p95 진행 / 복귀 | GPU p95 진행 / 복귀 |
|---|---:|---:|
| 저장값 · 풀 90m, 표시 밀도 100%, 나무 340m | 39.27 / 41.88ms | 21.33 / 20.30ms |
| 비교값 · 풀 70m, 표시 밀도 75%, 나무 280m | 39.84 / 44.84ms | 22.29 / 21.34ms |
| 진단 · 대상 타일 풀·수목과 관목 숨김 | 35.10 / 41.99ms | 19.39 / 22.23ms |

나무 빌보드 기준은 두 표시 설정에서 95m였다. 거리·밀도 축소는 CPU·GPU p95를 줄이지 못했다. 식생 숨김도 16.7ms를 넘어 이 구간 식생만 줄여서 목표를 달성할 근거는 부족하다. 서부 숲의 다음 길 주변 배치는 풀 0.5m 셀과 현재 표시 밀도·거리, 나무 표시 340m·빌보드 95m를 기준으로 시작한다. 범위를 넓힐 때는 16.7ms 목표와 청크 경계 재검증을 근거로 밀도·거리를 확정한다. 모든 Play 확인 뒤 Console 오류 0건이었고, 진단값을 복원하고 편집 모드로 돌아왔다. [저장값 계측](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_BenchA_PlayMode.txt) · [거리·밀도 축소 계측](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_BenchB_PlayMode.txt) · [식생 숨김 비교](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_BenchNoVegetation_PlayMode.txt)

실제 입력으로 길과 캐릭터 실루엣을 확인하는 미술 인수는 사용자 테스트 대기다. 이 월드의 청크 로드·해제 및 Player 계측은 미수행이다. 다음 본선 제작 순서는 호수 마을과 B3 → B1 → 성채 연결이다. [본선 제작 방침](#4km-다음-제작-방침)

### 4km 서부 숲 식생 검증

2026-11-21 **서부 숲 식생 검증 씬 저장.** [RiverBasin4km_ForestReview](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/ForestReview/RiverBasin4km_ForestReview.unity)을 단독으로 열고 Play한다. 숲길 입구에서 출발해 수관 아래를 지나 연못이 보이는 지점까지 약 126m를 왕복한다. 제작 월드의 Terrain 9장을 배경으로 사용하고 식생과 검증용 지면 도색은 `Terrain_1_4` 복제본에 넣었다. 제작 씬과 원본 `Terrain_1_4` 파일의 SHA-256을 대조했다. [숲 검증 경로 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#서부-가을-숲과-수변-식생)

- 기존 Dreamscape 수목 6개 프리팹으로 TerrainTree 175그루를 배치했다. 길 가장자리와 수목 아래에 관목 26개, 길과 물가를 피해 풀 Terrain Detail 2종 13,175개를 저장했다. 풀 표시 거리는 90m, 나무 빌보드 거리 설정은 95m다. 길 132개 표본의 최대 경사는 12.69°다.
- 첫 카메라 검사에서 나무와 관목은 보였고 풀은 화면에 나타나지 않았다. 기존 Terrain Detail 전용 풀 프리팹과 `InstanceCountMode` 조합으로 바꾼 뒤 TPS 근경에서 풀 렌더링을 확인했다. [식생 적용 TPS](../../Tools/RiverBasinWorld/Rebuild/ForestReview_TPS_Plants.png) · [같은 위치에서 식생 숨김](../../Tools/RiverBasinWorld/Rebuild/ForestReview_TPS_WithoutPlants.png) · [숲 내부](../../Tools/RiverBasinWorld/Rebuild/ForestReview_TPS_Canopy.png) · [연못 앞](../../Tools/RiverBasinWorld/Rebuild/ForestReview_TPS_Pond.png)
- **Editor Play 검증 통과.** GameManager `Ready`와 TPS `InGame`에서 가상 패드로 같은 길을 왕복했다. KCC가 이동 표본 2,537개에서 안정 지지를 유지했고 Console 오류는 0건이었다. 2560×1440 Editor의 이동 중 p95는 23.47ms다. 같은 정지 구도에서 식생을 켬 → 끔 → 켬으로 바꾼 세 구간의 p50은 16.13 → 15.88 → 16.11ms, p95는 23.05 → 24.81 → 24.56ms였다. 이 반복의 변동 폭으로 개별 식생 비용을 판정할 수 없다. [왕복·프레임 기록](../../Tools/RiverBasinWorld/Rebuild/ForestReview_PlayMode.txt)
- 사용자 확인 항목은 양방향 길 가독성, 수관 그늘에서의 풀 색과 밀도, 나무 근경과 원경 전환, 연못이 처음 드러나는 구도다. 서부 전역 밀도 확정, P06 재생성, 청크 발행과 1080p CPU/GPU 계측은 후속 범위다.

#### 사용자 제보에 따른 잔디 밀도 보정

숲 바닥에서 큰 풀 포기 사이가 넓게 비어 보인다는 제보를 반영했다. Terrain Detail 격자를 1m에서 0.5m로 줄이고, 배치 수를 13,175개에서 65,277개로 늘렸다. 낮은 풀 50,117개를 바탕으로 중간 풀 14,108개와 큰 포기 1,052개를 섞었다. 숲길 중심에서 2.25m를 비우고 군락과 물가에서 밀도를 완만하게 조절했다. 보고 시점의 Scene View 카메라 자세와 화각을 같은 해상도로 재현해 빈 지면이 줄었는지 확인했다. [보정 전](../../Tools/RiverBasinWorld/Rebuild/ForestReview_Grass_Before.png) · [보정 후](../../Tools/RiverBasinWorld/Rebuild/ForestReview_Grass_After.png)

#### 수형 다양화와 어린 나무

처음 사용한 Dreamscape 수목 6종은 목서 계열의 색상과 수형 변형이었다. Toon Golden Valley 자작나무·너도밤나무와 Farmlands 활엽수·어린 나무 후보 26개를 Unity에서 로드해 높이, 수관 폭, LOD, 셰이더 지원과 충돌 참조를 비교했다. 검증 구간의 시야와 수관 간격에 맞는 중형 후보를 선택했다.

| 배치 | 적용한 프리팹과 수량 |
|---|---|
| 연못 쪽 밝은 사면 | `TGV_Birch_Tree_04B` 21그루. 가는 밝은 줄기가 기존 목서 사이에서 읽힌다. |
| 숲 안쪽 수관 | `TGV_Beech_Tree_03B` 11그루, `TGV_Beech_Tree_05A` 8그루, `PF_Farm_GenTree_B_Young_01` 4그루. 넓고 낮은 수관을 다른 높이로 섞었다. |
| 수관 사이 작은 군락 | `TGV_Birch_Sapling_01B` 12그루, `TGV_Beech_Sapling_01A` 32그루. 약 2.3~4m 높이의 어린 나무를 17개 군락으로 배치했다. |

기존 큰 나무 중 44그루를 교체하고 어린 나무 44그루를 추가했다. 저장본에는 수목 프리팹 12종과 나무 219그루가 있으며, 가장 가까운 어린 나무 중심은 숲길 중심과 약 6.59m 떨어져 있다. 물가 아래와 연못 조망을 여는 경로 끝은 군락 배치에서 비웠다. 동일한 제보 시점에서 줄기와 수관이 구분되는 화면과 어린 나무 근접 화면을 확인했다. [혼합 수관과 잔디](../../Tools/RiverBasinWorld/Rebuild/ForestReview_MixedTrees.png) · [어린 자작나무 근접](../../Tools/RiverBasinWorld/Rebuild/ForestReview_Saplings.png)

TPS 입구 캡처에서 Farmlands 어린 활엽수의 낮은 가지가 플레이어를 가리는 것을 확인해 해당 나무를 숲 안쪽으로 옮겼다. 같은 시작 카메라에서 플레이어와 길이 보이는 것을 확인했다. 최종 가상 패드 왕복에서 이동 표본 2,589개가 모두 안정 지지였고 Console 오류는 0건이었다. 2560×1440 Editor 이동 p95는 23.66ms다. 실제 카메라 조작과 식생 외형은 사용자 테스트 대기이며, 1080p CPU·GPU 계측은 미수행이다. [보정 후 TPS 입구](../../Tools/RiverBasinWorld/Rebuild/ForestReview_Mixed_TPS_Plants.png) · [최종 왕복 기록](../../Tools/RiverBasinWorld/Rebuild/ForestReview_Mixed_PlayMode.txt)

### 4km 다음 제작 방침

2026-11-21 **설계 반영.** 다음 납품 구간은 호수 마을 출구에서 B3와 B1을 지나 중앙 성채 정문까지 이어지는 약 1.9km 본선이다. B1 성능과 Editor 청크 로딩의 기준을 먼저 잡고, B3 단면과 도로 소켓을 실측해 본선의 건조 왕복을 제작한다. 기존 61.96ms는 캡처가 섞인 Editor p95 기록이므로 병목과 목표 품질 검증은 다음 계측에서 확인한다. 이번 변경은 설계·문서 연결에 반영했으며 신규 씬 제작과 계측은 미수행이다. [B1 이후 제작 방침](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#b1-이후-제작-방침)

### 4km 미연결 구역 동선 설계

2026-11-22 **G2 블록아웃 구현 반영 · Editor 형상 검사 통과 · 사용자 테스트 대기.** 열린 Unity의 Terrain 64개와 실제 수면 메시 35개를 기준으로 경로를 조정했다. [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 `미연결 구역 동선 블록아웃`에 길 메시 11개와 갈림길·전망 표지를 저장했다. R4 남안 B5는 후속 피드백으로 수영 구간으로 바꿨다. [초기 블록아웃 지도](river-basin-offroute-evidence/river-basin-offroute-blockout-map.png) · [설계와 구현 결정](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_OFFROUTE_REGIONS_DESIGN.md#8-구현-결정과-저작-원본)

- **구현 결정.** R1은 첫 방문부터 양방향으로 열었다. R2는 기존 경로 ID를 쓰고 성채 동쪽으로 접속한다. R3는 요새 아래에서 R5로 합류한다. R5는 능선과 사막 남쪽을 잇는다. R4는 동안과 남안에서 유출 하천을 수영하거나 비행으로 건너 호수 마을에 닿고, 해안 선착장으로 가지길을 낸다.
- **Editor 검사 통과.** 초기 육상 11구간의 수면 침범 표본 0과 중심선 위 기존 충돌체 레이 0을 확인했다. 교량 철거 전 수치와 변경 후 입수·상륙 경사를 각각 보존했다. [초기 수치 근거](river-basin-offroute-evidence/blockout-editor-audit.txt) · [남안 수영 검사](#4km-남부-호수-섬)
- **Unity 고정 구도.** [남안 수영 진입부](river-basin-lakes-evidence/outlet-after.png) · [R4 호수 동안](river-basin-offroute-evidence/R4-shore-blockout.png) · [R1b 연못 가지길](river-basin-offroute-evidence/R1b-pond-blockout.png)
- **남은 제작.** R4a는 1m 표본에서 p90 26.9%, 최대 38.2%다. 사용자 주행 결과를 바탕으로 지그재그와 사면 폭을 보정한다. 호수 마을에서 B1로 돌아오는 기존 `lake-loop` 남서 접속부와 B3는 본선 제작이 남아 있어 동쪽 대순환 전체 인수는 대기다. 씬의 활성 NavMesh가 없어 경로 연결 자동 검사는 미수행이다. P04/P05 도로·교량 마감, P06 식생·지면, 실제 조우·휴식지점, Player·Addressables 검증은 미수행이다.
- **저작 원본과 보존.** [중심선 CSV](../../Tools/RiverBasinWorld/Rebuild/offroute-blockout-4km.csv) · [저작 스크립트](../../Tools/RiverBasinWorld/Rebuild/offroute-blockout.cs.txt). 현재 지형과 `terrain-plan-4km.json`, 초기 후보 지도, 저장 씬의 검사 자료를 보존했다. 적용 직전 사용자 변경을 포함한 씬 사본은 로컬 `output/RiverBasinOffroute/before-20261122-094328-082.unity`에 있다. 임시 격자 표본·탐색·비교 파일 4개(8.42MB)를 정리했다.

**사용자 테스트 대기.** `RiverBasin4km`를 Editor에서 열고 별도 저장 불러오기 없이 Play한다. 블록아웃 지도의 X/Z 위치와 갈림길 표지를 참고해 키보드나 게임패드로 확인한다.

| ID | 시작과 확인 지점 | 기대 결과 |
|---|---|---|
| RB4-R01 | 강가 마을 (1312, 2060) → 연못 분기 (1152, 2640) → 사당 (1280, 3256). 연못 가지길과 역방향도 확인 | 표지와 노면이 이어지고 숲 굽이에서 카메라가 이동 방향을 가리지 않는다. |
| RB4-R02 | B1 동쪽 (1896, 1992) → 요새 아래 (3376, 2016). 성채 동쪽 (2324, 2116) → 요새 (3336, 2132)도 확인 | 저지대 길과 성채 접근로가 모두 R5로 연결되고 요새 쪽 분기가 읽힌다. |
| RB4-R03 | 사막 남쪽 (3664, 1472) → 호수 동안 (3392, 1000) | 걷기·달리기·회피로 내려올 수 있고 급경사에서 미끄러짐·낙하·카메라 가림이 없다. |
| RB4-R04 | 동안 → 남안 수영 횡단 (3114, 564) → 호수 마을 (2320, 972), 역방향 포함 | 수영으로 걸림 없이 입수·상륙하고, 비행이 가능할 때 반대편 착지 여유가 있다. |
| RB4-R05 | 성채 → 요새 → 사막 → 동안 → 남안 횡단 → 호수 마을 | 길을 놓친 지점과 도착 시간을 기록한다. 호수 마을에서 성채로 돌아오는 본선은 후속 확인한다. |
| RB4-R06 | R1 숲 굽이·R4 하강·남안 횡단에서 밤과 전투 직후 카메라 확인 | 밝기와 카메라가 달라져도 다음 진행 방향과 발밑이 읽힌다. |

결과는 `ID / 통과·실패·미수행 / 입력 장치와 위치 / 실제 증상 / 화면 또는 로그`로 기록한다.

### 4km B1 석교와 상류 수영로

2026-11-21 **B1 플레이 구간 구현 반영.** 당시 [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 단독 Play는 B1 남서쪽 접근로에서 시작했다. 테스트는 활성 저장 슬롯 없이 진행했다. 현재 시작점은 [호수 마을 남쪽 입구](#호수-마을-첫-방문-아트-패스)다.

- **교량.** 기존 석교 원본의 석재 재질, LOD 3단, 상판·난간 충돌을 재사용했다. 양안 착지 실측에 맞춰 길이 48m, 상판 높이 Y 52.25m로 배치하고 아치 하부와 충돌 메시를 하상까지 내렸다. `Castle_Moat_Bridge`의 기존 Solid 카메라 규칙을 사용한다. 양안 세 경로의 지지면 레이 201개에서 누락 0, 침수 0, 최대 표본 경사 6.38°를 확인했다. [P04 계획](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/B1_Plan.asset) · [단면·지지면 기록](../../Tools/RiverBasinWorld/Rebuild/B1_SectionAndDeck.json)
- **수계.** X 1655 / Z 1961.6의 횡단에서 수면 폭 약 28m, 수심 1.8m 이상 연속 폭 약 17m, 최대 3.19m를 확인했다. 양쪽 수중 경사 약 21.5~21.7°, 물살 0.35m/s다. 수영 어댑터는 수면과 같은 P05 수역을 조회한다. 교량과 상류를 하나의 수역 ID로 연결하고 겹치는 레거시 수면만 잘라냈다. 기존 높이 패치 3건은 적용 순서를 보존한 채 P04·P05보다 먼저 평가하도록 옮겼고, 이 전환만 비교했을 때 기존 높이 16,785,409개는 모두 같았다. [P05 수계](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/B1_WaterSystem.asset)
- **경관·음향.** 양안의 자갈길을 교대 접근로에 연결하고 하상은 자갈과 암반으로 도색했다. 수영 진출입부는 바위와 갈대 사이로 열어 두고, 기존 수목·암석·성채 프리팹을 배치했다. 교량과 수영로에 12초 합성 물소리의 3D 루프를 놓았다. P05 수면 셰이더를 기존 수중 합성에 연결했다. 카메라를 수면 아래에 둔 Play 캡처에서 광학 프로필 `UpperOptics`, 수역 1개, 체적 셀 11개와 합성 실행을 확인했다. P05 수계를 다시 생성하면 씬의 `UnderwaterRegion`에서 새 수영 어댑터를 다시 연결하는 확인이 필요하다. [교량 진입](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_B1_Play_Bridge.png) · [가상 패드 수영](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_B1_Play_Swim.png) · [성채 원경](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_B1_Keep.png)
- **출수 재현과 수정.** 첫 가상 패드 실행에서 수영 부력이 플레이어를 양쪽의 완만한 하상에 붙잡아 걸어서 나오지 못했다. 수면에서 진행 방향의 걸을 수 있는 경사를 감지하면 발 높이가 하상을 따라가도록 수정했다.
- **검증.** Unity 재개방에서 Terrain 64장, 콜라이더 참조, 공유 경계 112곳 높이 차 0m, Missing Script 0을 확인했다. 양안 자갈길 중심을 따라 캡슐 겹침 464곳을 검사했고 장애물과 겹치는 표본은 0이었다. 가상 패드로 석교 양방향, 수영 양방향, 각각 입수한 둑으로 복귀 총 6개가 통과했다. 두 물소리 소스의 재생을 확인했다. 도구 입력으로 시작 좌표를 옮긴 뒤 실제 게임 입력과 KCC로 이동했다. 관련 EditMode 110/110 통과, 실패·건너뜀 0이다. 단독 시작에서 서비스 미등록과 캐릭터 무게 프로필 폴백 경고가 있었다. [Play Mode 기록](../../Tools/RiverBasinWorld/Rebuild/B1_PlayMode.txt)
- **남은 인수.** 실제 입력·회피·카메라 회전, 물소리의 거리감·반복감 및 미술 품질은 사용자 테스트 대기다. 수중 합성 연결 후 가상 패드 실행에서 Editor 프레임 시간 95백분위는 61.96ms였다. 캡처가 포함된 Editor 값이며 1080p 목표 품질의 CPU/GPU 계측은 미수행이다. 월드 Bake·스트리밍과 호수 마을에서 성채까지 이어지는 완성 동선은 미수행이다. B2~B4, 폭포, 사막과 숲은 후속 제작 범위다.

### 4km 게임월드 제작 인계

2026-11-21 **제작 착수 전 기준 기록.** B1 상류 양안 수영로와 석교를 첫 인수 구간으로 잡고, B2~B4, 북부 폭포, 사암 사막, 서부 가을 숲으로 이어가는 설계를 확정했다. 최신 반영 범위는 [B1 작업 상태](#4km-b1-석교와-상류-수영로)에서 확인한다. [4km 게임월드 제작 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#4km-게임월드-제작) · [월드와 아트 위키](../wiki/world-art.md)

- 씬 직렬화에서 Terrain 64장과 수면 메시 35개를 대조했다. 4km Authoring의 `_planning`, `_ecology`, `_waterSystem`은 미연결 상태다. 제작용 Profile 참조는 높이 범위 −32~768m인 `Production/Profile.asset`을 가리킨다. [4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [4km Authoring](../../Assets/10.Datas/WorldBuilder/6effd90b68ea4b3d8f8caa5197fcfe34_Authoring.asset)
- 최종 Joined RAW에서 계획 수위 기준으로 교량마다 1m 간격 하상 횡단 표본을 뽑았다. 중앙 깊이는 B1~B4 순으로 2.71/2.90/2.64/2.63m, 연속 젖은 폭은 약 22/22/26/28m다. 지류 교량의 계획 gap 22m는 현장 경간 확정에 쓰기 전에 다시 재야 한다. B1 상류 X 1670 / Z 1960에서는 기존 계획 직선상 수심이 약 0.01m이고 횡단면 가장 깊은 표본은 약 2.86m여서, 저작 시 현재 물길에 맞춰 수영 중심선을 옮겨야 한다. RAW 근사 단면이며 실제 수면 메시·물리 체적의 측정은 후속 제작에서 수행한다. [4km 계획 JSON](../../Tools/RiverBasinWorld/Rebuild/terrain-plan-4km.json) · [측정 RAW](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4097_Joined_R16LE_SouthFirst.raw)
- 저장 캡처에서 동부 사면은 녹색 지표가 우세했다. 채석 요새 동쪽에서 사암 단구와 모래 분지를 한 구역으로 설계하고, 숲은 서부 연못과 사당으로 이어지는 수관·하층 식생·수변 군락을 정했다. [동부 비교 기준 화면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_EastSlopeFinal.png)
- 다음 작업은 보정 지형 재평가와 B1의 실제 양안·수영 단면 확정이다. 현장 좌표·치수, Unity 적용, 본편 입력·수영·카메라·음향·프레임 성능 검증은 미수행이다. [제작 순서와 인수](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#제작-순서와-인수)

### 타일 이음새·합류부·설산 보정

2026-11-21 사용자 시점의 직선 재질 이음새, 도로 사면의 급한 꺾임, 하천 교차부의 돌출과 적설이 읽히지 않는 문제를 보정했다.

- 지형 64장의 레이어 순서를 통일하고 공유 경계 양쪽 20m에서 가중치를 섞었다. 저장된 경계 112곳에서 재질 가중치 최대차는 0.00392로, 8비트 한 단계다. 적용 직전 부동소수 기준 최대차는 약 0.941이었다.
- 가까운 물길의 폭·수위를 합류부에서 섞고, 도로의 중앙 높이를 유지하면서 물가와 연결되는 사면의 영향량을 줄였다. 교량 예정지 둘레의 원형 높이 마스크는 하천 횡단면 기준으로 바꾸고, 지류 끝이 본류 바깥 둑을 뚫고 나온 부분을 잘랐다. B1 기존 암반 띠의 가중치는 수면 고도에 따라 자갈과 풀로 옮겼다. [최종 HeightMap](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4097_Joined_R16LE_SouthFirst.raw)은 불변 Base 위의 절대 높이 패치 3건으로 적용했다. 수면 메시 35개를 맞춰 저장했고 물길 중심선 표본 1,194개에서 단절이 검출되지 않았다. [경사·수계 검사](../../Tools/RiverBasinWorld/Rebuild/joined-height-validation.json)
- 설산 레이어에 내장 ImageGen으로 생성한 [알파인 적설 알베도](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Layers/AlpineSnow_Albedo.png)를 적용했다. 높은 완사면과 눈이 쌓이기 쉬운 오목한 면의 눈 비중을 올리고 가파른 절벽은 암반이 드러나게 했다. 북부 470m 이상 표본에서 평균 눈 가중치는 46.7%다.
- 최종 Unity 확인에서 공유 경계 높이 차 0m, RAW 대비 최대 오차 0.01223m, 레이어와 TerrainCollider 참조를 확인했다. 합류부 바깥 둑의 물 돌출은 사라졌고, B1 양안에 옅은 띠가 남아 있다. [설산 화면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_Joined_SnowRange.png) · [합류부](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_Joined_RiverJunction.png) · [사면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_Joined_SlopeTransition.png). 실제 플레이·수영·프레임 성능 검사는 미수행이다.

ImageGen 프롬프트

> Generate a production game terrain seamless repeatable square PBR base-color texture tile, top-down planar orthographic, raw alpine snow material. Neutral off-white with a subtle cool blue cast inside very small shadows, soft compact windblown fine snow and softly packed fine grain, slightly varied micro-scale soft shallow waves, seamless tile periodic in both X and Y. Flat diffuse albedo only with uniform exposure, palette predominantly matte bright white. Do not include rocks, dirt, any ground objects, trees, footprints, large cracks, border, drop shadows, words, lighting gradient, perspective, horizon, scenery, mountains or mockup. Very low visual contrast and controlled fine grain for Unity Terrain tiling across hundreds of meters. Fill every pixel with the texture.

### 동부 사면 재질 반복 보정

2026-11-21 사용자 Scene View 구도에서 동일한 암석 패턴이 전경 절개면을 덮고, 뒤쪽 사면에도 풀과 암반 띠가 유사한 대비로 이어지는 것을 확인했다. 화면 중심과 좌우를 쏜 TerrainCollider 레이로 동부·중동부 사면을 식별했다.

- 동부 TerrainData 16장에 원래 15.3m 암석과 다른 알베도·노멀을 쓰는 40×29m 풍화암 레이어를 섞었다. 경사·고도·볼록한 면과 낮은 면을 바탕으로 암반과 퇴적토·건조 풀의 분포를 조정했다. 구릉 실루엣과 높이 데이터는 유지했다.
- 같은 카메라 위치에서 반복이 많이 보였던 전경 암석을 비교했다. 적용 타일 16장의 텍스처 참조, 레이어 8개 이하와 양자화된 가중치 합 0.9922~1.0118을 확인했다. HeightMap 대비 최대 오차는 이전과 같은 0.01223m였다. 플레이 성능은 미측정이다. [적용 후 Unity 화면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_EastSlopeFinal.png)

### 북부 산맥 원경 재질 보정

2026-11-21 사용자 원경 캡처를 보고 북부 산맥을 고정 카메라에서 확인했다. 대표 타일의 바위 텍스처와 가중치가 연결돼 있었으며, Unity Terrain 원경 전환 거리를 일시적으로 1,000m에서 3,500m로 바꾼 비교에서도 산맥이 균일한 회색으로 보이는 현상은 남았다. 이전 북부 대표 타일 두 곳의 회색 바위 가중치는 평균 85~88%였다.

- 북부 TerrainData 21장에 프로젝트의 기존 Cliff 알베도·노멀을 사용하는 전용 절벽 레이어를 연결했다. 고도, 경사, 사면 방향에 따라 절벽과 눈 노출을 나눴다. 대표 `Terrain_4_7`의 최종 평균은 바위 63.0%, 절벽 13.9%, 눈 15.3%다.
- Unity에서 적용 후 바위·눈·절벽 레이어를 읽고 고정 시점의 원경을 촬영했다. 적용 타일의 RAW 대비 높이 오차는 이전과 같은 최대 약 0.01223m였다. 원경 전환 거리는 기존 1,000m다. 실제 플레이 중 프레임 성능과 미술 인수는 미수행이다. [보정 후 Unity 화면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_NorthCliffFinal.png)

### 4km 제작용 HeightMap 적용

기존 `RiverBasin4km` 씬과 월드 ID를 유지하고 4km 월드 좌표에서 생성한 제작 지형으로 교체했다. 북부는 봉우리·안부·침식 골짜기로 구분하고 동부에는 층상 협곡 사면을 저작했다. 원래 있던 두 호수·숲 연못·7개 물길과 거점 연결 관계를 이어갔다.

- [같은 RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [4km 원시 HeightMap](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4097_Production_R16LE_SouthFirst.raw) · [저작 좌표·산체 계획](../../Tools/RiverBasinWorld/Rebuild/terrain-plan-4km.json) · [지형도](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4km_Production_Relief.png)
- 4,096m 정사각, 4,097² 표본, 1m 간격이다. 프로필 수직 범위 −32~768m와 실제 고도 −30.58~688.39m를 구분한다. 제작 Base는 `Production/Height.bytes`이며 이전 `Source/BaseHeight.bytes`와 미리보기 TerrainData를 보존했다. [4km 원본 검증](../../Tools/RiverBasinWorld/Rebuild/production-height-validation.json)
- 512m TerrainData·콜라이더 64장을 씬에 연결하고, 실제 지형 텍스처 6종의 가중치를 경사·고도·호안 위치로 저장했다. 수면은 타일 단위 메시 35개와 기존 Lake Water 계열의 전용 복제 재질을 사용한다. 넓고 평평한 수면 내부는 큰 삼각형으로, 호안과 강은 작은 삼각형으로 구성했다. [산맥 화면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_Final_NorthRange.png) · [전체 조감](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_Final_Overview.png) · [상류 근접](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_Final_UpperRiver.png)
- 저장 씬 재개방에서 타일 경계 112곳의 높이 차 0m, 새 RAW 대비 최대 오차 0.01223m, 콜라이더·수면 참조를 확인했다. 물길 중심선 1,194개 표본의 단절과 교량 예정 구간 외 동선 1,245개 표본의 침수는 0이다. 일반 순환로 중심선 최대 경사는 8.86°다. 고산 접근로는 9.63°다.
- 조감에서 좁은 물길 일부가 점선처럼 보이는 표현은 남아 있다. 실제 도로·교량 배치, 수영 판정, TPS 이동 및 미술 인수, Bake·스트리밍은 미수행이다. 첫 4km 비교판은 아래 이력에 남긴다.

### 강둑 보정과 4km 미리보기

사용자 근접 캡처의 사각 수면 가장자리와 일정한 강둑 단면을 보정했다. 강폭·하상 깊이·둑의 사면을 구간별로 바꾸고, 수면 삼각형은 지형과 수위가 만나는 위치에서 잘랐다. 기존 2km 씬의 지형에는 절대 높이 보정 패치 1건을 더했고 수면 메시 자산을 갱신했다. 2km Base RAW와 서쪽 수계 수정 전후 기록은 보존했다.

- [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [4km 조감](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4km_Overview.png) · [숲 연못 합류부](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4km_ForestShore.png) · [남서 호수](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_4km_SouthwestInlet.png)
- 첫 4km 판은 2km 계획의 수평 좌표를 두 배로 옮기고 같은 고도를 사용했다. 중간 표본은 보간해 4,096m 정사각형에 4,097² 높이 표본과 512m Terrain 64장을 저장했다. 재개방 검사에서 콜라이더 참조와 경계 112곳이 일치했으며 Base RAW 대비 최대 높이 오차는 약 5.87mm다. [4km 원본 메타데이터](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Source/BaseHeight.json)
- 수면을 잘라 낸 뒤 물길 제어점 59곳이 수면 삼각형 안에 있는지 검사했다. [보정한 2km 수치 검사](../../Tools/RiverBasinWorld/Rebuild/shore-validation.json)는 중심선 표본 615개 수면 연결과 교량 예정 구간 외 동선 표본 609개 침수 0을 기록한다. 이 검사는 발행본의 플레이 검증을 대신하지 않는다.
- 첫 4km 판의 색과 물 재질은 검토용이다. 4km 기준에서 거점 사이 이동 시간, 넓어진 교량 횡단부와 세부 호안 아트, 실제 수영과 TPS 이동, Bake·스트리밍은 미수행이다.

### 남서 호수와 서쪽 숲 수계

사용자 표시를 따라 본류 중류에서 남서 호수로 이어지는 지류와 두 하구를 추가했다. 서쪽 숲에는 상류 개울과 연못을 두고, 연못 물길은 남서 호수로 연결했다. 기존 순환로 일부를 호안 북쪽으로 옮겼고, 새 지류 횡단 B3·B4의 상판 높이를 계획에 반영했다.

- [갱신한 수계 지형도](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_WestWater_Relief.png) · [Unity 적용 화면](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_WestWater_Unity.png) · [변경본 RAW](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_2049_WestWater_R16LE_SouthFirst.raw)
- [같은 WorldBuilder 미리보기 씬](../../Assets/WorldBuilder/Worlds/f150b4516d3140f58fae94b43f64432c/Preview/WorldPreview.unity)에 RAW의 높이 변경 831,765개를 절대 높이 패치 1건으로 저장했다. Base RAW와 월드 ID를 보존했다. 4m 격자로 만든 검토용 수면 메시를 함께 저장했다. Editor에서 재개방해 지형 16장과 수면 자산을 읽었고 지형 경계 24곳의 높이 차 0m, 변경 RAW 대비 최대 오차 약 5.87mm를 확인했다.
- [수치 검사](../../Tools/RiverBasinWorld/Rebuild/west-water-validation.json)에서 남서 호수 중심 수심 9m·숲 연못 중심 수심 6m, 7개 물길 중심선 표본 615개의 수면 연결, 교량 예정 구간을 제외한 동선 표본 609개의 침수 0을 확인했다. 순환로 중심선 최대 기울기는 16.47°다.
- 정식 물리 수역과 수영, 교량 제작과 실제 주행은 남아 있다. 검토용 수면은 좁은 하천 가장자리에서 4m 격자가 보인다. 아래 기록은 서쪽 수계 변경 전 기준 지형의 제작·검증 이력이다.

2026-11-20 **독립 신작 HeightMap과 Unity 지형 블록아웃 생성 · Editor 재개방 및 수치 검사 통과.** v1.1 전달 HTML의 2km·1m 표본·512m 타일 계약과 지형/수면 분리 원칙을 반영했다. C 아틀라스의 5개 바이옴과 3개 거점이 맡는 공간 역할을 검토해 재구성했다. 새 지형의 수직 범위는 −32~352m로 정했다. C의 이미지와 RAW는 픽셀 정합된 지도가 아니며 700m 설정은 C의 원본 자산에 해당한다. 신규 원본은 이전 RiverBasin Terrain 및 C RAW를 입력으로 사용하지 않는다.

| 산출물 | 위치 |
|---|---|
| 신규 공간 설계 | [강 유역 월드 재설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md) |
| 저작 원본 | [지형·수계·동선·조망 계획](../../Tools/RiverBasinWorld/Rebuild/terrain-plan.json) · [높이맵 생성기](../../Tools/RiverBasinWorld/Rebuild/generate-heightmap.mjs) |
| 생성물 | [새 R16 RAW](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_2049_R16LE_SouthFirst.raw) · [수계·동선 지형도](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_Relief.png) · [수치 검사 결과](../../Tools/RiverBasinWorld/Rebuild/terrain-validation.json) |
| Unity 월드 | [지형 미리보기 씬](../../Assets/WorldBuilder/Worlds/f150b4516d3140f58fae94b43f64432c/Preview/WorldPreview.unity) · [Unity 조감 캡처](../../Tools/RiverBasinWorld/Rebuild/RiverBasin_Unity_Overview.png) · [WorldDefinition](../../Assets/10.Datas/WorldBuilder/f150b4516d3140f58fae94b43f64432c_Authoring.asset) |

- 2,048m 정사각형에 512m Terrain 16장을 배치했다. R16 little-endian 남쪽 첫 행, 2049² 표본, 실측 높이 −16.71~294.84m다. Node에서 같은 입력으로 다시 생성했을 때 RAW SHA-256 `bdb14bc21b18839ede1bfcf3dcc572f4cf48337efb379e3941421bcebb12f0f6`이 일치했다.
- Unity에서 저장 씬의 타일 16개·콜라이더와 도색 레이어를 확인했다. 경계 24곳의 높이 차 0m, RAW 대비 Terrain 높이 최대 오차 약 5.87mm다. 저작 정의의 P02 입력 검사도 통과했다. 물과 도로는 수계·동선 지형도에 표시하며 Unity 조감은 지형과 임시 바이옴 색을 렌더링한다.
- 동선 5개에서 교량 중심 반경 32m의 연결 예정 구간을 빼고 628개 중심선 구간을 검사했다. 계획 수위 기준 침수 0, 최대 기울기는 호수 순환 14.70°, 고산 접근 17.28°다. 교량 위치 2곳에서 하상과 예정 상판의 수위 여유를 확인했다. 상판과 양안 접근부는 아직 제작 전이다.
- 관측자 지면 높이 +2m에서 가상 성채 높이와 교량을 잇는 지형 차폐 검사 기준으로 마을→성채, 굽이→첫 교량, 교량 이후→성채 3개 후보는 열린다. 고산 유적→호수는 능선에 가린다. X 1520/Z 1770 후보는 호수 수면 중심으로 시선이 열리지만 접근로·TPS 검증은 남아 있다.
- 호수 마을에서 첫 교량을 지나 중앙 성채로 오르는 구간의 실제 주행, 교량 접속 경사와 조망, 급한 절개면의 아트 보정은 후속 블록아웃에서 확인한다. 물 메시·물리 수역, 도로·교량, 건물·식생, 콘텐츠, Bake·스트리밍은 미수행이다.

## WorldBuilder HeightMap · 2026-11-20

**기준 지형과 저작 정의 생성 완료 · Editor 재개방 검증 통과.** 독립 씬의 마지막 저장 지형을 이관했다. 초기 `Generated/*.f32`와 1cm 넘게 다른 타일 표본이 37,104개였고 최대 차이는 약 11.08m였다. 원본 씬과 TerrainData 9장의 전후 SHA-256이 모두 일치했다.

| 산출물 | 경로 |
|---|---|
| 설계 | [독립 정규 월드 제작 설계안](../../Assets/docs/design/world-art/open-world/REGULAR_WORLD_PRODUCTION_DESIGN.html) · [실제 제작 경로 입력](../../Tools/RiverBasinWorld/production-plan.json) |
| 교환용 HeightMap | [SouthFirst R16 RAW](../../Tools/RiverBasinWorld/WorldBuilder/RiverBasin_1537_R16LE_SouthFirst.raw) |
| WorldBuilder 원본 | [BaseHeight.bytes](../../Assets/WorldBuilder/Worlds/5f12bb1019204196a2324aaf28a2f9dc/Source/BaseHeight.bytes) · [원본 규격과 SHA-256](../../Assets/WorldBuilder/Worlds/5f12bb1019204196a2324aaf28a2f9dc/Source/BaseHeight.json) |
| 저작 에셋 | [WorldProfile](../../Assets/10.Datas/WorldBuilder/5f12bb1019204196a2324aaf28a2f9dc.asset) · [WorldDefinition](../../Assets/10.Datas/WorldBuilder/5f12bb1019204196a2324aaf28a2f9dc_Authoring.asset) |
| Unity 미리보기 | [WorldPreview.unity](../../Assets/WorldBuilder/Worlds/5f12bb1019204196a2324aaf28a2f9dc/Preview/WorldPreview.unity) · [Editor 조감 캡처](../../Tools/RiverBasinWorld/WorldBuilder/RiverBasin_Terrain_Overview.png) |

- 규격은 1,536m × 1,536m, 1m 간격, 1,537² 전역 표본, 512m Terrain 3×3, 타일당 513² 표본이다. RAW는 4,724,738바이트의 헤더 없는 unsigned 16-bit little-endian이며 첫 행은 남쪽이다. 원점 고도 −32m, 수직 범위 288m, 실제 표면 높이 약 −14.68~207.58m를 보존했다.
- 후속 배치에는 `X(새 월드) = X(기존) + 768`, `Z(새 월드) = Z(기존) + 768`, `Y(새 월드) = Y(기존)`를 사용한다. 예를 들어 기존 제작 계획의 숲 다리 B1 중심은 새 월드에서 `(1075.20, 77.00, 752.64)`다. 좌표 변환 후 실제 접근로와 착지를 다시 확인한다.
- Unity의 기존 RAW 코덱과 Terrain 미리보기 생성기를 사용했다. 방향 표본 검사, RAW SHA 확인과 재가져오기, 저작 정의 연결을 통과했다. 저장 씬을 재개방해 TerrainData 해상도·위치·콜라이더 참조, 공유 경계 12곳, 원본 대비 2,368,521개 타일 표본을 대조했다. 저장된 Terrain 높이와 경계 차이 0m, RAW 인코딩 최대 오차 약 2.20mm다. RAW와 BaseHeight의 SHA-256은 `01a533e4d6572ee3be42f4188ecff375e6241caec53f5111d4cad2274afd4d49`다.
- 조감에서는 기존 하상과 산체가 읽힌다. 직선적인 수로 굽이와 일부 급한 둑·절개면도 남아 있다. 다음 블록아웃은 호수 마을 입구에서 호안과 숲 다리를 지나 초원으로 돌아오는 대표 구간에서 하상·호안 단면, 양안 접근 경사, TPS에서 다리가 처음 보이는 위치를 검증한다. 높이 보정은 저작 정의의 명령과 패치에 남긴다.
- 수면, 도로, 교량, 거점, 식생과 콘텐츠는 후속 저작 범위다. 실제 TPS 이동·조망·미술 인수와 Bake·스트리밍은 이 단계에서 미수행이다.

## 반영된 에셋

| 구분 | 위치 |
|---|---|
| 씬 | `Assets/01.Scenes/Ingame/Worlds/RiverBasinWorld.unity` (MapID `RiverBasinWorld`) |
| 전용 데이터 | `Assets/10.Datas/World/RiverBasinWorld/` (VisualR1: `RiverBasinPipeline.asset`, `RiverBasinSky.mat`) |
| 하늘·날씨 | `Assets/10.Datas/World/Sky/Sky_RiverBasin.asset`, `Assets/10.Datas/World/LivingWorld/Environment/RiverBasin_Weather_v1.json` |
| 납품 자산 폴더 | `Assets/03.Prefabs/Environment/RiverBasinWorld/`, `Assets/08.Models/World/RiverBasinWorld/`, `Assets/04.Images/World/RiverBasinWorld/` |
| 저작 입력 | `Tools/RiverBasinWorld/` (`world-plan.json`, `production-plan.json`, `asset-sources.json`, `Generated/*.f32`, `Source/`, `VisualR1/`, `VisualR3/`) |

최종 입력 기준 경로 길이는 A=2.315km, B=1.598km, C=2.472km, 대표 구간 평면 354.8m다. 길이는 XZ 평면 합계이며 이동 시간으로 환산하지 않는다.

## 단계 기록

| 단계 | 내용 | 상태 |
|---|---|---|
| 설계 | 지역·경로·VP·POI·검증 계획 | 문서 완료. 실제 조망·초견 검증은 미수행 |
| 1차 제작 | 전용 Terrain 9장, 교량·사당·수목 군락, 지도 계약·재질·수면 굽이, 검병 1명·발견 상자 1개 | 씬 저장됨. 기록 스크립트는 재실행 금지 |
| VisualR1 | 파이프라인·하늘 재질 | 데이터 존재. 개별 판정 기록 없음 |
| VisualR3 (B1, 2026-11-09) | 지형·물 비주얼 개선, 폭포 립 연결 | 교훈은 [지형·물 교훈](../../Assets/docs/guide/TERRAIN_WATER_ART_LESSONS.md)에 정리. 사용자 지적 후 재수정 |
| P5 | 정규 등록, 지도 배경, 정상 맵 전환 | **미제작** |

## 검증 결과

| 확인 | 결과 | 근거 |
|---|---|---|
| 정적 지지면·통행 중심선·양방향 NavMesh | 통과 | Tools README (원본 보고서는 삭제됨) |
| 카메라 가림 이름 규칙 | 8/8 | 위와 동일 |
| 단독 Play 초기화·실제 카메라 렌더 | Ready | 위와 동일. 입력 기반 검증 아님 |
| 경고 | 미등록 서비스 2건, 무게 프로필 폴백 1건, Localization 오류 | 위키 기록 |
| 미술 | NO-SHIP | 위키 기록. 사용자 인수 대기 |

## 사용자 테스트 대기·미수행

실제 입력 이동, 전투, 카메라, 물가 복귀, 밤, 저장/재진입, 성능, 미술 품질. 위 표의 한 항목만으로 전체 통과를 판단하지 않는다.

## 차단·주의

- **근거 소실:** `output/RiverBasinWorld/`(`RESULT.html`, `TEST_SPEC.html`, `audit.json`, 캡처)는 2026-11-13 output 정리로 삭제됐다. Tools README의 해당 링크는 끊겨 있다. 위 검증 수치는 그 보고서를 현재 다시 확인한 값이 아니다.
- **재실행 금지:** `build-world.csx`, `revise-stage.csx`, `finish-*.csx`, `place-encounter.csx`는 기록용이다. 수동 최종 배치가 반영돼 있어 재실행해도 같은 씬이 나온다고 보장하지 않는다. 재생성이 필요하면 현재 씬·전용 데이터·meta·ManualGameplay ID부터 보호한다.
- **git ignore:** 환경 에셋은 git ignore 대상이라 저장소 diff만으로 변경·복구 여부를 판단하지 않는다.
- 기존 OpenWorld 생성기와 과거 일회성 스크립트는 실행하지 않는다.

## 다음 행동

1. 사용자가 미술 방향을 확정하고 사용자 테스트 명세를 새로 작성한다(삭제된 `TEST_SPEC.html` 대체).
2. `audit-world.csx`·`capture-world.csx`로 현재 씬을 다시 검사해 이 문서의 검증 표를 갱신한다.
3. 위 경고 3종과 Localization 오류를 원인 분류한다.
4. P5 정규 등록은 사용자 지시 후 착수한다.

## 프리뷰 씬 구간별 아트 작업

### 중앙 본선과 성채 이후 연결 검증

**1단계 · 성채 카메라 보정 반영.** 계단 발판·기단, 좌우 난간과 상단 입구 양옆 석재 난간, 상부 전각을 렌더·충돌 메시로 나눴다. 발판·기단은 기존 `Castle_Terrace_Stairs`의 Solid 이름 규칙을 사용한다. 전각과 난간만 가림에 따라 페이드된다. 통행구를 포함한 총 51,810면은 보존했다. 최종 가상 패드 왕복은 11/11, 접지 581/581이다. 상단 전환부의 카메라 최단 거리는 중간 보정본 1.28m에서 2.43m로 늘었다. 인접 표본 최대 거리 변화 2.41m는 남아 있으며 실제 조작의 당김 체감은 사용자 테스트 대기다. [최종 메시 검사](river-basin-mainline-acceptance-evidence/01-upper-rails-authoring.txt) · [왕복 로그](river-basin-mainline-acceptance-evidence/01-stair-upper-final.txt) · [TPS 보정 구도](river-basin-mainline-acceptance-evidence/01-stair-upper-final.jpg)

**2단계 · 성채 첫 방문 조망.** 같은 카메라에서 낮과 게임 시각 19시의 마지막 굽이, 장터 진입, 본채 계단과 귀환 조망을 비교했다. 문루 이후 오른쪽 가판대와 왼쪽 계단을 구분할 수 있고 19시에는 가판대와 본채 문등이 각각 두 방향을 밝힌다. [낮 장터 진입](river-basin-mainline-acceptance-evidence/02-day-06-entry.jpg) · [19시 장터 진입](river-basin-mainline-acceptance-evidence/02-dusk-06-entry.jpg) · [19시 본채 문등](river-basin-mainline-acceptance-evidence/02-dusk-02-climb.jpg) · [19시 귀환](river-basin-mainline-acceptance-evidence/02-dusk-05-return.jpg)

19시 오르막부터 본채 문 앞과 오르막 귀환까지 실제 Input System의 가상 패드로 연속 이동했다. 22/22 지점, 634.7m, 수영 0표본, 접지 2,445/2,445다. 보행 검증은 물리 스텝을 유지하고 게임 시간 배율 2.2를 썼다. [19시 보행 로그](river-basin-mainline-acceptance-evidence/02-dusk-walk.txt)

**3단계 · 중앙 본선 연속 왕복 통과.** 12시에 호수 마을에서 출발해 B3 갈림에서 E2 하강로 초입을 들렀다가 본선으로 돌아왔다. B3 현수교·B1 석교와 성채 문루를 지나 본채 상단까지 올라간 뒤 호수 마을로 되돌아왔다. 지점 94/94, 총 4,069.9m, 접지 13,761/13,761, 수영 0표본이다. 시작 위치 설정 1회. 게임 시간 배율 2.65, 고정 물리 스텝 0.02초였다. [왕복 로그](river-basin-mainline-acceptance-evidence/03-mainline-play.txt) · [통과 지점](river-basin-mainline-acceptance-evidence/03-mainline-waypoints.csv)

**4단계 · 성채 이후 두 권역 연결.** B1 서안 X 1706 / Z 1832의 갈림에서 숲길 R1 남쪽으로 이어지는 492.4m 길과 채석 고갯길 X 3092 / Z 2112에서 작업 단구까지 내려가는 148.2m 길을 새로 그렸다. 지표는 기존 사면 높이와 권역 재질을 따르고, 길 입구와 합류부에는 기존 석재 표식 프리팹을 배치했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [연결로 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinKeepBranchPaths.asset) · [메시 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinKeepBranchPaths.asset.meta) · [좌표와 배치](river-basin-mainline-acceptance-evidence/04-branch-authoring.txt) · [연결로 중심선](river-basin-mainline-acceptance-evidence/04-branch-waypoints.csv) · [권역 동선 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#경로와-첫-조망)

| 구간 | 동선과 비교 화면 |
|---|---|
| 서부 숲 | 성채 남서 문루 → B1 서안 갈림 → 새 흙길 → R1 → 숲 마을 남쪽 진입. [서안 작업 전](river-basin-mainline-acceptance-evidence/04-before-b1-fork.jpg) · [서안 작업 후](river-basin-mainline-acceptance-evidence/04-after-b1-fork.jpg) · [R1 진입](river-basin-mainline-acceptance-evidence/04-after-forest-entry.jpg) |
| 동쪽 채석장 | 성채 장터 동쪽 길 → 고갯길 → 새 하강로 → 작업 단구와 갱도 앞. [갈림 표식](river-basin-mainline-acceptance-evidence/04-after-quarry-fork.jpg) · [하강로](river-basin-mainline-acceptance-evidence/04-after-quarry-descent.jpg) · [단구 도착](river-basin-mainline-acceptance-evidence/04-after-quarry-bench.jpg) |

**Editor Play 두 연결로 통과.** 성채 장터에서 각각 한 번 출발했다. 채석장 작업 단구 38/38 지점과 1,265.3m, 숲 마을 남쪽 51/51 지점과 1,398.2m다. 각 경로에서 수영 표본 0개이며 접지는 동부 4,450/4,450, 서부 3,965/3,965다. 최종 Play Console 오류 0건이다. [동쪽 입력](river-basin-mainline-acceptance-evidence/04-east-walk.txt) · [서쪽 입력](river-basin-mainline-acceptance-evidence/04-west-walk.txt) · [Play 세션](river-basin-mainline-acceptance-evidence/session.txt)

돌 표식 두 곳이 사전 보행 폭 검사에 걸려 길 가장자리로 옮겼다. 같은 위치를 Play 검증에 적용한 뒤 Edit Mode 저장본에도 반영했다. 최종 캡슐 충돌 0/1,287, 누락 스크립트 0개다. [최종 정적 검사](river-basin-mainline-acceptance-evidence/04-branch-validation.txt)

**NavMesh 범위 확인.** 프리뷰의 활성 Surface는 B3 보행 볼륨 한 개다. 4m 표본은 B1 서안에서 잡혔고 성채 문루·상단 마당·숲 진입·동쪽 분기·채석장 작업 단구에서 비어 있었다. 검증 세션의 NavMeshAgent는 0개였다. 이번 연결로 인수 범위는 플레이어 도보다. 구역 간 NPC 이동을 저작할 때 출발지·목적지와 필요한 Bake 범위를 함께 정한다. [NavMesh 실측](river-basin-mainline-acceptance-evidence/04-nav-final.txt)

**사용자 테스트 대기.** `RiverBasin4km` Editor Play에서 평소 입력 장치로 `RB-KEEP-01~03`, `RB-COURT-01~03`을 확인한다. 발판이 보이는 상태에서 문기둥 옆과 상단 난간 진입 시점의 카메라 당김이 조작을 방해하는지 기록한다. 중앙 본선과 두 연결로에서는 마커 없이 첫 갈림의 방향을 읽고 목적지에 도착하는지 확인한다. 결과는 `항목 / 통과·실패·미수행 / 좌표와 방향 / 화면·로그`로 남긴다.


### 중앙 성채 남서 문루와 장터 첫 방문

**2026-11-26 프리뷰 씬 반영.** 문을 통과해 오른쪽으로 보이는 첫 가판대와 상자·포대·통·항아리를 장터 가장자리에 모았다. 가판대 기둥에 기존 시각 연동 등잔을 달고, 왼쪽 본채 계단 발치에는 작은 석등을 놓았다. 기존 자갈 재질을 사용해 장터 앞과 계단 발치까지 밟힌 지표를 이었다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [지표 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinKeepEntryWear.asset) · [메시 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinKeepEntryWear.asset.meta) · [석등 원본](../../Assets/03.Prefabs/Environment/WorldCities/StonegateEast/Prop_Stone_Lantern.prefab)

| 구간 | Unity 고정 카메라 확인 |
|---|---|
| 성채 오르막 | X 1892와 1943 표본에서는 본채 지붕이 보이고, X 2012 표본에서는 능선 오른쪽으로 문루 지붕이 처음 식별된다. X 2080 부근에서는 문 개구부가 열리고, X 2198 굽이에서는 자갈길과 문이 한 프레임에 들어온다. [B1 뒤](river-basin-keep-entry-evidence/before-00a-b1.jpg) · [X 1943](river-basin-keep-entry-evidence/before-00b-ridge.jpg) · [X 2012](river-basin-keep-entry-evidence/before-00c-ridge.jpg) · [X 2080](river-basin-keep-entry-evidence/before-01-uphill.jpg) · [마지막 굽이](river-basin-keep-entry-evidence/after-03-bend.jpg) |
| 문턱 | 서쪽 접근, 아치 내부, 동쪽 귀환 구도에서 길이 문 아래로 이어지는 모습을 확인했다. [문 앞](river-basin-keep-entry-evidence/after-04-gate.jpg) · [아치 내부](river-basin-keep-entry-evidence/after-05-threshold.jpg) · [귀환](river-basin-keep-entry-evidence/after-09-return.jpg) |
| 장터 진입 | 문을 나오면 오른쪽 차양과 등잔이 먼저 들어온다. 조금 더 걸으면 왼쪽 계단까지 이어지는 자갈과 석등으로 본채 방향을 읽을 수 있다. [진입 전](river-basin-keep-entry-evidence/before-06-entry.jpg) · [진입 후](river-basin-keep-entry-evidence/after-06-entry.jpg) · [장터 쪽](river-basin-keep-entry-evidence/after-10-market.jpg) · [계단 갈림](river-basin-keep-entry-evidence/after-07-fork.jpg) |

**Editor 정적 검사 통과.** 장터 앞 가장자리 캡슐 5개가 가판대에 닿아 가판대를 남쪽으로 0.48m 물렸다. 최종 검사에서 1,182개 중 비지형 충돌 0개(문루 735, 계단 발치 183, 장터 앞 264)다. 문턱 중심선을 0.25m 간격으로 읽은 최대 높이차는 3.1cm다. 문루 렌더·충돌 메시가 일치하고 중앙 상향 레이가 문루에 닿았다. 지표 정점 858개는 지형보다 4.2cm 높고 충돌체가 없다. 씬 누락 스크립트, 시계 연동 광원 16개와 발광 렌더러 25개의 누락 참조는 각각 0개다. [검사와 배치 좌표](river-basin-keep-entry-evidence/editor-checks.txt) · [고정 카메라 좌표](river-basin-keep-entry-evidence/camera-views.txt)

**Editor Play 문루와 장터 왕복 통과.** X 2248에서 한 번 시작 위치를 설정한 다음 가상 패드로 문턱·장터 앞·본채 계단 발치·문턱 귀환까지 14/14 지점을 연속 통과했다. 접지 표본은 996/996이다. 문루 측면에서 카메라와 캐릭터 머리 사이의 레이가 42표본에서 문루에 닿았으며 양방향 캡처에서 캐릭터가 보였다. 카메라와 머리 사이의 최소 거리는 2.90m, 인접 표본 사이 최대 거리 변화는 1.99m였다. [보행 로그](river-basin-keep-entry-evidence/play-checks.txt) · [서→동](river-basin-keep-entry-evidence/play-gate-out.jpg) · [동→서](river-basin-keep-entry-evidence/play-gate-back.jpg)

**오르막부터 이어 걷기 통과.** 낮에 X 2015.6 / Z 2060.7에서 출발해 마지막 굽이, 문루, 장터 앞, 본채 계단 발치를 거친 뒤 문루 밖으로 돌아왔다. 75.7초 동안 18/18 지점에 도달했고 이동 중 위치 재설정은 0회, 접지 표본은 3,199/3,199다. 문루 근처의 카메라 최단 거리는 2.90m, 인접 표본 최대 변화는 1.97m였다. Console 오류 0건이며 활성 저장 슬롯은 비어 있었다. [오르막 연속 입력 로그](river-basin-keep-entry-evidence/approach-play.txt)

**해질녘 고정 구도.** Editor Play에서 실제 게임 시계를 19:00으로 맞췄다. 등잔이 가판대의 기둥과 차양 밑을 밝히며, 맞은편 계단과 접속 지표도 확인할 수 있다. [문을 나온 구도](river-basin-keep-entry-evidence/dusk-06-entry.jpg) · [계단 쪽](river-basin-keep-entry-evidence/dusk-07-fork.jpg) · [장터 쪽](river-basin-keep-entry-evidence/dusk-10-market.jpg) · [게임 시계와 조명 값](river-basin-keep-entry-evidence/dusk-checks.txt)

**사용자 테스트 대기.** `RiverBasin4km` Editor Play의 맑은 날과 기본 TPS 카메라를 사용한다. 평소 입력 장치와 격리 테스트 슬롯으로 초견 길 찾기와 카메라 당김의 체감을 확인한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| RB-KEEP-01 | 낮에 X 2012 / Z 2057 부근 오르막부터 지붕을 따라가 문루(X 2270 / Z 2088)를 지나 장터 첫 갈림까지 이어서 걷는다. 마지막 굽이에서 길과 문을 함께 볼 수 있고, 문을 나온 뒤 오른쪽 장터와 왼쪽 본채 계단을 구분할 수 있어야 한다. |
| RB-KEEP-02 | 문을 양방향으로 걸으며 문기둥 가까이에서 카메라를 옆으로 돌린다. 발이 걸리거나 시점이 급히 당겨지거나 캐릭터가 가려지는 지점을 확인한다. |
| RB-KEEP-03 | 맑은 19시에 문 안쪽 X 2278 / Z 2086과 첫 갈림 X 2289 / Z 2086에서 본다. 등잔 아래 가판대와 계단 방향을 구분할 수 있어야 한다. |

재현 시 `항목 ID / 통과·실패·미수행 / 시각·입력 장치와 증상 / 화면 또는 Console 로그`를 남긴다. [월드와 아트 위키](../wiki/world-art.md)

## 채석장과 지하 미로 시안

**2026-11-27 시안 제시.** 첨부한 스크린샷 3장을 기준으로 내장 ImageGen에서 채석장 조망, 입구 근경, 지하 단면을 한 장으로 제작했다. 판석은 작업 단구에서 인접 사면까지 넓히고 가장자리는 자갈과 풀로 잇는다. 기존 삼발 화로에는 작은 불꽃과 불티를 넣고, 아치 너머에는 암반을 따라 내려가는 보행 통로를 둔다. [생성 시안](river-basin-gorge-relief-evidence/quarry-dungeon-concept.png)

**제안 동선.** 하단 입구 → 목재 지보가 있는 갈림방 → 두 높이를 잇는 순환 갱도 → 기존 중앙 묘실 → 상부 운반길 지름길. 단면의 점선은 측면 가지 세 곳의 확장 후보를 나타낸다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [구현 결과](#채석장과-지하-미로-구현)

## 채석장과 지하 미로 구현

**2026-11-27 프리뷰 씬 구현 반영.** 작업장과 사면에 판석 1,435장을 놓고 기존 Rock·WeatheredRock 레이어를 주변 사면까지 블렌딩했다. 기존 삼발 화로에 Fantastic Dungeon Pack의 URP 불꽃·불티와 따뜻한 점광을 붙였다. 입구 아치의 너비 배율을 약 1.74배로 키웠으며 Y 94.9m 높이에서 개구부 폭은 3.63m다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [채석장 위에서](river-basin-gorge-relief-evidence/quarry-paving.jpg) · [화로와 아치](river-basin-gorge-relief-evidence/quarry-entrance.jpg)

**지하 동선.** 새 경사로가 하단 입구에서 4m 격자 갱도 26칸을 거쳐 Y 71.5m의 기존 묘실로 직접 이어진다. 다른 높이에 두 순환로를 뒀다. 교차 버팀목으로 표시한 막힌 가지 세 곳은 모듈을 연장할 접속부다. 기존 하단 포탈 한 쌍을 비활성화하고 상부 운반길 포탈의 저장 플래그와 왕복 목적지를 연결했다. 미로·지면 메시와 지형 파생본, 격자 저작 소스를 저장했다. [초입 갱도](river-basin-gorge-relief-evidence/quarry-tunnel.jpg) · [갈림길](river-basin-gorge-relief-evidence/quarry-junction.jpg) · [묘실 문턱](river-basin-gorge-relief-evidence/quarry-crypt-doorway.jpg) · [묘실](river-basin-gorge-relief-evidence/quarry-crypt.jpg) · [갱도 저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-dungeon.cs.txt)

**확장 접속부.** 입구층 북쪽 X 3240 / Z 2218, 아래층 동쪽 X 3238 / Z 2224, 묘실 앞 서쪽 X 3206 / Z 2212의 폐쇄면과 콜라이더를 각각 독립 오브젝트로 뒀다. 새 갱도를 붙일 때 접속부의 바닥과 천장 이음을 맞춘 뒤 폐쇄면과 버팀목을 걷어낸다. [갱도 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinQuarryDungeon.asset) · [지형 파생본](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_6_4_QuarryDungeon.asset)

**검증.** 저장 씬을 다시 읽어 바닥·충돌과 상부 포탈의 연결을 확인했다. 다섯 경로에서 좌우 표본을 포함해 바닥 및 캡슐 표본 2,022개를 확인했고 실패 0이다. 최대 경사 37.4°, 최소 천장 여유 2.22m이며 접속부 폐쇄면의 충돌은 3/3이다. 원본과 비교해 지형 높이는 일치하고 입구 바깥의 홀 변경은 0이다. 신규 그룹의 누락 스크립트·오류 재질 0, 카메라 가림 이름 규칙 EditMode 8/8이다. 화로는 Editor에서 2.1초 시뮬레이션한 정지 화면을 확인했다. [Editor 검사 원본](river-basin-gorge-relief-evidence/quarry-dungeon-checks.txt)

**사용자 테스트 대기.** 격리 테스트 슬롯으로 `RiverBasin4km` Editor Play에서 확인한다. Player·Addressables 빌드와 NavMesh 베이크는 미수행이다.

| 항목 | 실행과 기대 결과 |
|---|---|
| RB-QUARRY-01 | 작업 단구에서 낮과 밤에 입구를 본다. 판석 경계가 사면에 섞이고, 불꽃이 화로 위에 붙어 움직이며 아치 너머 첫 경사로가 보여야 한다. |
| RB-QUARRY-02 | 입구에서 두 순환로와 묘실을 돌아 다시 하단 입구까지 걸어 나온다. 화면 전환이나 바닥 이탈이 없고, 갈림길과 좁은 문턱에서 TPS 카메라가 암벽 밖을 비추지 않아야 한다. |
| RB-QUARRY-03 | 묘실 서쪽에서 상부 지름길을 해금한다. 운반길↔묘실 왕복 후 테스트 슬롯으로 재진입해 해금 상태가 유지되는지 확인한다. |

[권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

### 중앙 성채 본채 계단과 상단 마당

**2026-11-26 프리뷰 씬 반영.** 계단 정상의 석재 난간이 본채 문 앞까지 이어지는 길을 막고 있었다. 씬 전용 본채 메시에서 중앙 세 칸의 난간만 열어 폭 5.23m의 통행구를 만들었다. 계단과 좌우 난간은 원본 형태를 유지한다. 문 양옆 기둥에 기존 월드 시계와 연결한 등잔 두 개를 달았고, 동쪽 벽이 들어간 자리에 작은 상자와 자루를 놓았다. 본채 문 앞 상단 마당과 계단이 이번 범위다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [원본 FBX](../../Assets/08.Models/WorldCities/Stonegate/Castle_Keep.fbx) · [씬 전용 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinKeepLanding.asset) · [메시 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinKeepLanding.asset.meta) · [배치 좌표와 원본 경로](river-basin-keep-court-evidence/placements.txt)

**Editor 정적 검사 통과.** 계단 시작부터 상단 마당까지 5개 보행선에서 바닥 레이 845개가 모두 닿았고, 같은 위치의 상체 캡슐 충돌은 0개였다. 최대 단차는 35.7cm다. 본채의 렌더·충돌 메시가 일치하고 처마 상향 레이도 본채에 닿았다. 등잔 18개와 발광 렌더러 27개의 누락 참조는 0개다. [검사 로그](river-basin-keep-court-evidence/editor-checks.txt)

**낮 Editor Play 최종 왕복 통과.** 장터 첫 갈림에서 가상 패드로 계단 중앙을 올랐다. 문 앞에서 오른쪽 스틱으로 시점을 돌리고 동쪽 난간 쪽으로 내려가 첫 갈림으로 돌아왔다. 17.01초 동안 11/11 지점에 도달했다. 접지는 581/581 표본, 도중 위치 재설정은 0회다. 카메라와 머리 사이 최단 거리는 2.99m, 인접 표본 최대 거리 변화는 1.96m였다. Console 오류 0건이며 활성 저장 슬롯은 비어 있었다. [가림 보정 전 보행](river-basin-keep-court-evidence/play-checks.txt) · [최종 보행](river-basin-keep-court-evidence/final-play.txt) · [세션 상태](river-basin-keep-court-evidence/session.txt)

**TPS 가림 보정.** 상단에서 동쪽 난간 쪽으로 시점을 돌릴 때 본채가 페이드되고 등잔만 남는 구도를 재현했다. 문등과 동쪽 소품을 본채 계층에 연결해 함께 페이드되도록 했다. 재검증 화면에서 캐릭터는 보였고 계단 전체가 흐려지는 순간은 남는다. [보정 전 화면](river-basin-keep-court-evidence/play-stair-camera.jpg) · [보정 후 화면](river-basin-keep-court-evidence/final-stair-camera.jpg) · [보정 전 화면 재현 로그](river-basin-keep-court-evidence/camera-play.txt)

**낮·해질녘 고정 카메라.** 낮에는 계단 중간에서 통행구 너머 본채 문이 드러난다. 게임 시각 19시에는 문등 두 개가 입구를 밝힌다. 상단에서 돌아서 내려다보면 두 시간대 모두 장터 차양과 남서 문루가 보인다. [난간 개방 전](river-basin-keep-court-evidence/before-03-arrival.jpg) · [난간 개방 후](river-basin-keep-court-evidence/after-03-arrival.jpg) · [낮 등반](river-basin-keep-court-evidence/day-02-climb.jpg) · [낮 귀환](river-basin-keep-court-evidence/day-05-return.jpg) · [19시 등반](river-basin-keep-court-evidence/dusk-02-climb.jpg) · [19시 문 앞](river-basin-keep-court-evidence/dusk-03-arrival.jpg) · [19시 귀환](river-basin-keep-court-evidence/dusk-05-return.jpg) · [보행선 밖 소품](river-basin-keep-court-evidence/day-08-side-props.jpg) · [조명 값](river-basin-keep-court-evidence/dusk-checks.txt) · [촬영 좌표](river-basin-keep-court-evidence/camera-views.txt)

**사용자 테스트 대기.** `RiverBasin4km` Editor Play 기본 TPS에서 평소 입력 장치와 격리 테스트 슬롯으로 확인한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| RB-COURT-01 | 낮에 장터 첫 갈림에서 X 2300 / Z 2090의 첫 단부터 X 2300 / Z 2105의 문 앞까지 걸어간다. 계단과 상단 사이에서 멈추거나 발이 걸리지 않고 입구가 정면에 보여야 한다. |
| RB-COURT-02 | 문 앞에서 카메라를 돌린 뒤 난간 가까이로 내려간다. 캐릭터가 가려지거나 카메라가 조작을 방해할 정도로 당겨지는 위치와 방향을 기록한다. |
| RB-COURT-03 | 19시에 계단 중간에서 본채 문을 보고, 상단에서 장터와 남서 문루 방향으로 돌아선다. 계단 끝과 문등, 장터의 차양과 문루 방향을 구분할 수 있어야 한다. |

재현 시 `항목 ID / 통과·실패·미수행 / 시각·입력 장치와 증상 / 화면 또는 Console 로그`를 남긴다. [월드와 아트 위키](../wiki/world-art.md)

### 2026-11-27 북쪽 계단과 문루

프리뷰 씬에서 북쪽 계단 끝(Z 2142)을 가로지르던 성벽을 계단 바깥으로 돌리고 벽체 한 칸을 추가했다. 북문 중심을 유지하고 문루와 양옆 직선 벽체의 Y 회전을 28.95도로 맞췄다. 저장한 씬을 다시 열어 [북측 전경](river-basin-keep-court-evidence/north-wall-gate.jpg)과 [계단 하부 여유 공간](river-basin-keep-court-evidence/north-wall-clearance.jpg)을 확인했다. 북문 통과와 계단 아래 회전은 사용자 플레이 테스트 대기다.

[외성·중성·내성 ImageGen 시안](river-basin-keep-court-evidence/walled-town-concept.png)은 바깥 농가에서 중성 장터를 거쳐 중앙 누각으로 들어가는 구성을 제안한다. 시안 검토 단계이며 외성·중성 마을은 미제작이다.

### 삼중 성곽과 누각 앞마당

2026-11-27 사용자 승인 시안을 RiverBasin4km 프리뷰 씬에 적용했다. 기존 누각과 장터를 품는 내성 북벽을 넓히고 정자 두 채가 있는 마당을 냈다. 반경 89m 중성에는 상점·공방·가판대, 반경 129m 외성에는 농가·밭이랑·농막을 배치했다. 두 구역에 민가와 상업 건물 54채를 추가했고 건물 아래 지형은 타일 두 장의 씬 전용 사본에 정리했다. 호수길과 산길은 두 성벽의 문을 통과한다. [전경](river-basin-keep-court-evidence/walled-town-overview.jpg) · [계단과 마당](river-basin-keep-court-evidence/walled-town-court.jpg) · [배치](river-basin-keep-court-evidence/walled-town-plan.jpg) · [승인 시안](river-basin-keep-court-evidence/walled-town-concept.png)

저장본을 다시 열어 Editor 물리 검사로 계단 끝 중앙에서 북벽까지 23.58m를 측정했다. 외성 북문 진입로, 새 문루 다섯 곳의 통로, 내성 앞마당의 상체 캡슐 321표본에서 차단 0건이었다. 새 성곽 계층의 MeshRenderer에서 메시·재질 누락 0건. TPS로 외성에서 누각까지 걸을 때 보이는 풍경, 경사 보행감과 카메라 가림, 성능은 사용자 테스트 대기다. 적용 범위는 프리뷰 씬이다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)

**중앙도시 수목 교체.** RiverBasin4km 프리뷰에서 분홍색 나무 46그루를 맵에 이미 쓰이는 초록색 목서로 교체했다. 각 나무의 위치와 회전을 유지하고, 새 프리팹의 높이를 기존 나무에 맞추기 위해 배치 스케일에 0.6을 곱했다. 저장본에서 목서 프리팹 46개를 확인했고 Unity 조감에서 초록 수관이 표시되는 것을 확인했다. 플레이 중 미술 확인은 사용자 테스트 대기다. [Unity 조감](river-basin-keep-court-evidence/central-town-green-trees.png) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

## 깊은 숲 마을 시안

R1 남쪽 진입 굽이와 목교를 기준으로 주택 세 채의 배치와 첫 시야를 그렸다. 처마 밑 약초와 장작은 첫 집의 생활 흔적으로 제안한다. [조감도와 진입 시점](river-basin-region-sites-evidence/deep-forest-hamlet-concept.png)은 ImageGen 시안이며 실제 카메라에서의 가림과 목교 정렬은 블록아웃 확인 전이다.

### 성곽 진입문 다섯 곳

표시된 외성 두 곳, 중성 두 곳, 내성 한 곳의 벽체를 문루로 교체했다. 남쪽과 동쪽에서 마을 순환길로 들어갈 수 있고 내성 동남문 안쪽 길은 대장간 옆 골목으로 연결된다. 문턱 주변 지면을 고르고 [연결길 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSideGatePaths.asset)를 배치했다. [Unity 전경](river-basin-keep-court-evidence/five-side-gates.jpg)

Editor 검사에서 문루 5개의 렌더·충돌 메시를 확인했다. 각 연결길의 중앙과 좌우 0.38m를 따라 반경 0.31m 캡슐로 검사한 1,266표본 중 차단은 0건이다. 실제 TPS 왕복과 문 아래 카메라 전환은 사용자 테스트 대기다.

사용자 피드백을 반영한 [엘프 마을 확장 시안](river-basin-region-sites-evidence/deep-forest-elven-village.png). 개울가 장터와 염색 공방 위로 거목의 주택과 공중 회랑이 이어지며, 중앙 회관의 청록빛 지붕이 진입 방향을 알린다. 기존 세 가구 부지보다 큰 마을을 제안한 콘셉트로 실제 점유 면적과 높이는 미확정이다.

## 깊은 숲 엘프 마을 블록아웃

**프리뷰 씬 구현 반영.** 기존 실개천과 목교가 있는 R1을 기준으로 약 85 × 75m에 거목 네 그루, 수관 회관과 주거 두 곳, 지상 건물 두 동, 장터 매스 일곱 동을 배치했다. 기존 초가 세 채는 해당 씬에서 비활성화했다. 중앙 회관과 두 수관 거점을 약 10m 높이의 회랑으로 이었고, 동남쪽과 서쪽에서 지상에 접속한다. `Terrain_2_4` 전용 사본에서 진입 시야와 시설에 겹친 수목 15개를 덜어냈다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)

저장한 씬을 다시 열어 약 0.5m 간격으로 회랑·경사로 바닥과 연결부를 검사했다. 바닥 265/265개, 중앙선 인체 캡슐 차단 0건, 새 마을 메시·재질 누락 0건이다. 고정 카메라에서 청록 지붕이 남쪽 진입 시야에 들어오는 것을 확인했다. 회랑 가장자리 일부에 수관이 들어오며, 최종 건축의 곡선과 거목에 물리는 접합부는 아트 패스에서 다룬다. [조감도](river-basin-region-sites-evidence/elf-blockout-overview.jpg) · [남쪽 진입](river-basin-region-sites-evidence/elf-blockout-entry.jpg) · [회랑](river-basin-region-sites-evidence/elf-blockout-gallery.jpg) · [장터](river-basin-region-sites-evidence/elf-blockout-market.jpg)

**사용자 테스트 대기.** 남쪽 R1에서 회관을 찾아 동남쪽 경사로로 올라간다. 북동·서쪽 거점을 거쳐 내려오며 회랑 진입부, 난간 옆 시야, 경사로 조작감을 확인한다. 지상에서 기존 목교를 건너 R1과 R1b 접근이 읽히는지 확인한다. 실제 TPS 플레이, NPC 이동, 월드 Bake, Player 빌드는 미수행이다.

## 깊은 숲 엘프 마을 아트 패스

**2026-11-27 프리뷰 반영 · 사용자 미술 확인 대기.** 맞춤 건축 모듈 8종을 Blender에서 제작해 중앙 회관, 수관 주거, 회랑, 장터에 적용했다. 회관은 겹쳐 이은 청록 기와와 굽은 목재 골조로, 회랑은 잎무늬 난간과 짜맞춘 널판으로 마감했다. 주거에는 벽·창·현관을, 장터에는 천막·판매대·석축·염색 건조대를 넣었다. 기존 거목과 FarmLand의 바구니·통·농산물 상자·목재 노멀, DreamscapeEastLands의 등잔을 재사용했다. Poly Haven의 CC0 나무껍질을 후보로 검토했고 적용 재질은 프로젝트 보유 에셋으로 구성했다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [Blender 원본](../../Tools/RiverBasinWorld/ElvenVillage/RiverBasin_ElvenVillage.blend) · [FBX와 meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/ElvenVillage/) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

대화형 Blender MCP 포트가 연결되지 않았고 백그라운드 MCP는 120초 제한에 걸렸다. 동일 제작 코드를 Blender 5.2.2에서 직접 실행했다. Blender 회관 렌더에서 지붕을 뚫는 골조를 찾아 지붕 아래로 이동했다. Unity에서 받은 4개 구도로 재질, 석축과 널판의 높이, 회랑의 시야를 비교했다. [Blender 회관](river-basin-region-sites-evidence/elf-art-blender-hall.jpg) · [Unity 조감도](river-basin-region-sites-evidence/elf-art-overview.jpg) · [남쪽 진입](river-basin-region-sites-evidence/elf-art-entry.jpg) · [회관과 회랑](river-basin-region-sites-evidence/elf-art-gallery.jpg) · [개울가 장터](river-basin-region-sites-evidence/elf-art-market.jpg)

저장본을 다시 열어 맞춤 아트의 3단계 LOD 그룹 220개와 렌더러 660개를 확인했다. 메시·재질 누락 0건, 약 0.5m 간격의 회랑·경사로 바닥 265/265개, 중앙선 인체 캡슐 차단 0건이다. 회랑의 결합 에셋은 메시 압축 후 약 37MB다. 아트 전체의 LOD0 합계는 716,854삼각형이다. 실제 프레임 성능은 미측정이다.

Play Mode에서 실제 플레이어를 남쪽 진입, 회관, 북동·서쪽 수관 거점에 각각 배치해 네 곳의 접지와 추적 카메라를 확인했다. 이 화면에서 주거 안으로 들어온 수목 두 개와 진입로 표식을 보완하고 다시 확인했다. 남쪽 외곽 X 1257 / Z 2255는 Play 시작 직후 검사에서 미접지가 나왔고 같은 좌표를 안정화 후 재검사해 접지를 확인했다. 기본 시선으로 길을 찾으며 연속 보행하는 체감, 야간 가독성, NPC 길찾기, 프레임 성능 및 정규 월드 Bake·등록은 미수행이다. [TPS 진입](river-basin-region-sites-evidence/elf-play-south.jpg) · [TPS 회관](river-basin-region-sites-evidence/elf-play-hall.jpg) · [접지 기록](river-basin-region-sites-evidence/elf-play-grounding.txt) · [월드와 아트 위키](../wiki/world-art.md)

## 채석장 지상 탐험 확장 시안

[ImageGen 배치 시안](river-basin-quarry-surface-concept.png). 기존 입구 A에서 중앙 채석면 B와 상부 적재장 C를 지나 강가로 돌아오는 운반길을 제안한다. B·C는 기존 갱도와 잇고 강가 D에는 상자 하나를 둔다. 그림은 상대 배치안이며 입구 높이와 보행 경사는 블록아웃에서 확인할 항목이다.

**프리뷰 구현 반영.** 기존 작업장에 이어 절개 단구 3단, 목재 인양틀, 수레가 있는 상부 적재장과 쇄석 순환로를 배치했다. B는 기존 동쪽 접속부, C는 북쪽 접속부와 이어지며 두 갱도는 교차부에서 층을 달리한다. D에는 기존 아이템 획득 방식으로 붉은 광석 1개를 주는 상자를 배치했다. 상자에는 고유 씬 ID를 부여했다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#채석장-지상-순환과-신규-갱구) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-surface-expansion.cs.txt)

**Editor 정적 검사 통과.** 지선 합류부와 단구 진입 램프 경사를 정리한 뒤 새 갱도와 지상 경로의 바닥 및 보행 캡슐 표본 2,283개에서 실패 0을 확인했다. 저장 씬에서 상자의 콜라이더, 획득 액터, 씬 ID 컴포넌트를 확인했다. [Editor 검사 원본](river-basin-quarry-expansion-evidence/editor-checks.txt)

**Editor 고정 카메라 확인.** 신규 순환로와 단구, 갱구 두 곳, 독립 동굴 내부를 촬영했다. 갱구 외곽과 쇄석길 경계의 자연스러움은 미술 검수 항목이다. [전경](river-basin-quarry-expansion-evidence/overview.jpg) · [채석 단구](river-basin-quarry-expansion-evidence/benches.jpg) · [B 갱구](river-basin-quarry-expansion-evidence/lower-mouth.jpg) · [C 갱구](river-basin-quarry-expansion-evidence/upper-mouth.jpg) · [D 내부](river-basin-quarry-expansion-evidence/treasure-cave.jpg)

**사용자 테스트 대기.** 기존 작업장에서 순환로를 양방향으로 돌고, B로 들어가 묘실과 C를 거쳐 지상으로 나온다. 지상에서 단구 진입 램프와 D 쪽 갈림을 게임패드로 오가며 막힘과 카메라 가림을 확인한다. D에서는 상자를 획득한 뒤 테스트 슬롯을 다시 불러와 붉은 광석 지급과 상자의 소모 상태를 확인한다.

### 첫 시안과 현재 프리뷰 대조

**2026-11-27 배치 차이 확인.** 시안은 연속된 밝은 절개면과 중앙 인양 작업장을 중심으로 강변에서 상부 적재장까지 이어지는 구도다. 현재 프리뷰에는 3단 작업면·순환 운반로·인양틀이 있으나, 절개면은 흙·암반 사면 위의 낮은 석재열로 끊어지고 인양틀은 하단 가장자리에 있다. A·B·C 갱구와 작업 시설도 시안의 위계대로 한눈에 읽히지 않는다. 후속 권역 확장과 석분 마감은 작업지 범위와 지면 표현을 바꿨다. [ImageGen 원본](river-basin-quarry-surface-concept.png) · [현재 Unity Editor 전경](river-basin-quarry-surface-evidence/concept-review-current.png)

**갱구와 지하 연결.** 시안의 지상 고도 순서는 C > B > A다. 현재 A의 입구 바닥 설계값은 약 93.8m이며, 열린 씬의 B와 C 진입 기준점은 각각 79.4m, 87.7m여서 A > C > B다. B·C의 기존 갱도 접속부 두 곳은 폐쇄 오브젝트가 비활성이고 활성 벽 메시에는 두 개구부가 반영돼 있다. 기존 묘실과 D의 독립 갱도 및 상자가 활성 상태다. 후속 확장으로 북쪽 능선에 별도 갱구와 상자가 추가됐다. [A 입구 저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-dungeon.cs.txt) · [B–D 저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-surface-expansion.cs.txt)

**검증 범위.** 열린 프리뷰의 오브젝트와 고정 카메라 화면을 확인했다. 지하 평면 전체의 시안 일치 여부와 A–C 연속 보행·D 보상 저장은 이번에 재검증하지 않았다.

## 채석장 첫 시안 배치 반영

**2026-11-27 프리뷰 구현 반영.** 중앙 사면을 세 단으로 다듬고 절리가 이어지는 밝은 석재 절개면을 노출했다. 인양틀을 중간 단구 중앙에 옮기고, 밧줄에 매단 판석과 적재 더미·수레·그늘막·깃발을 배치했다. 지상 순환로에서 강 쪽으로 갈라지는 하층 운반길을 새로 연결했다. [첫 시안](river-basin-quarry-surface-concept.png) · [수정 전](river-basin-quarry-surface-evidence/concept-review-current.png) · [같은 구도 수정 후](river-basin-quarry-concept-evidence/final-overview.png) · [중앙 작업장](river-basin-quarry-concept-evidence/final-yard.png) · [강 쪽 접근](river-basin-quarry-concept-evidence/final-shore-road_1.png)

**갱구와 지하 연결.** 하층 A는 X 3173.5 / Y 76.25 / Z 2220에 놓고, 약 34m 갱도로 묘실 앞 서쪽 접속부에 합류시켰다. 입구 높이는 A 76.25m, B 79.4m, C 87.7m다. B·C는 기존 하부·상부 순환로에 연결되고 D는 독립 막다른 갱도로 상자 한 개를 둔다. 기존 고지대 아치는 보조 진입로로 유지했다. [A 입구](river-basin-quarry-concept-evidence/final-gate-a.png) · [서쪽 접속부](river-basin-quarry-concept-evidence/final-west-junction.png) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#채석장-지상-순환과-신규-갱구)

**Editor 검증 통과.** 일곱 경로의 보행 표본 3,408개에서 바닥 누락과 캡슐 겹침은 0건이다. 절개면 렌더·충돌 메시가 모두 일치했고 신규 그룹에서 누락 스크립트나 오류 재질을 찾지 못했다. 기존 지형의 석분 도색을 복원했고 중앙 작업면 밖 도색 표본은 일치했다. D의 상자 콜라이더·획득 액터·씬 ID를 확인했다. 카메라 가림 이름 규칙 EditMode 테스트는 8/8 통과했다. [검사 기록](river-basin-quarry-concept-evidence/editor-checks.txt) · [검사 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-concept-check.cs.txt)

**사용자 테스트 대기.** RiverBasin4km 프리뷰를 기존 진입 절차로 Editor Play에서 열고, 저장·보상 확인에는 테스트 슬롯을 사용한다.

| ID | 조작과 기대 결과 |
|---|---|
| RB-QUARRY-CONCEPT-01 | 지상 순환로에서 강 쪽 갈림을 찾아 A 입구 (3173.5, 76.25, 2220)에 도착한다. 세 단의 절개면과 중앙 인양틀이 길에서 보이고, B와 C가 작업장과 적재장으로 구분되어야 한다. |
| RB-QUARRY-CONCEPT-02 | A에서 곡선 갱도를 따라 묘실 앞에 닿는다. 묘실에서 B 또는 C의 순환로로 나갔다가 돌아온다. 서쪽 접속부에서 걸림이나 바닥 이탈이 없고 TPS 카메라가 벽 뒤로 빠지지 않아야 한다. |
| RB-QUARRY-CONCEPT-03 | D 입구 (3144, 66.7, 2249)에서 상자까지 걸어간 뒤 붉은 광석을 받고, 저장 후 다시 진입한다. 상자는 한 번만 보상하고 갱도는 들어온 길로 되돌아온다. |

결과는 `ID / 통과·실패·미수행 / 사용한 입력 장치와 실제 증상 / 화면 또는 Console 로그`로 기록한다.

## 채석장 지상 재구성

**프리뷰 구현 반영.** 첫 반영본의 지상이 시안에 미달한다는 사용자 피드백을 받아 작업장 지형과 배치를 다시 제작했다. 밝은 석회암 세 단과 넓은 석분 작업면을 만들고 황갈색 운반길 밖 사면에는 나무 23그루와 관목을 배치했다. 중앙 광장에 대형 목재 인양틀, 매단 판석, 궤도, 수레와 작업 천막을 모았다. 하단을 선별 마당으로 구분하고 외곽 운반길에서 중앙 광장으로 오르는 난간 목계단을 연결했다. C 앞에는 천막과 판석을 올린 7.28 × 3.68m 목재 적재대를 만들었다. [원본 시안](river-basin-quarry-surface-concept.png) · [직전 저장본](river-basin-quarry-concept-evidence/final-overview.png) · [현재 같은 구도](river-basin-quarry-ground-rebuild-evidence/surface-overview.png) · [작업장 정면](river-basin-quarry-ground-rebuild-evidence/saved-workyard.png) · [목계단과 인양장](river-basin-quarry-ground-rebuild-evidence/saved-central-stairs.png) · [C 앞 적재대](river-basin-quarry-ground-rebuild-evidence/upper-deck.png)

**Editor 정적 검사 통과.** 목계단과 광장 연결, 하단 선별 마당, 상부 적재대, 기존 순환로 및 지하 동선의 보행 표본 3,672개에서 바닥 누락과 캡슐 겹침 0건을 확인했다. 작업면 바깥 도색과 기존 지형 홀의 변경은 0건이다. 절개면 렌더·충돌 메시가 3/3 일치한다. [검사 기록](river-basin-quarry-ground-rebuild-evidence/editor-checks.txt) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#채석장-지상-순환과-신규-갱구)

**사용자 테스트 대기.** 기존 RiverBasin4km Editor Play 진입 절차로 들어가서 아래를 확인한다. 입력 장치와 증상, 화면을 함께 기록한다.

| ID | 조작과 판정 |
|---|---|
| RB-QUARRY-GROUND-01 | 외곽 운반길에서 하단 판석 더미와 중앙 인양틀을 찾는다. 동쪽 목계단을 왕복하고 광장으로 꺾을 때 바닥에서 밀리거나 카메라가 난간과 암벽에 끼지 않아야 한다. |
| RB-QUARRY-GROUND-02 | 상부 운반길에서 C 앞 데크까지 왕복한다. 발판과 길 사이에서 걸리지 않고, 천막과 적재물이 갱구를 찾는 표식으로 읽혀야 한다. |
| RB-QUARRY-GROUND-03 | 작업장 아래와 상부 운반길에서 각기 내려다본다. 연속된 절개면과 밝은 석분, 초록 사면, 황갈색 길이 구분되어야 한다. |

## 권역 갱구 네 곳과 중앙 채석장 연결

**프리뷰 구현 반영.** 사용자 조감에서 표시한 서쪽 고갯길, 강변 운반로 굽이, 북서 사면과 동쪽 채광터에 진입 가능한 갱구를 각각 만들었다. 각 입구는 지상 운반길에서 짧은 샛길로 찾아갈 수 있다. 석조 아치·작업등·적갈색 깃발을 배치했다. [권역 조감](river-basin-quarry-regional-entrances-evidence/regional-overview.png) · [서쪽 고갯길](river-basin-quarry-regional-entrances-evidence/west-pass.png) · [강변 굽이](river-basin-quarry-regional-entrances-evidence/riverside-bend.png) · [북서 사면](river-basin-quarry-regional-entrances-evidence/northwest-slope.png) · [동쪽 채광터](river-basin-quarry-regional-entrances-evidence/east-workings.png)

**지하 연결.** 서쪽 두 갱구는 서쪽 집하장, 북서·동쪽 갱구는 중앙 집하장에 합류한다. 집하장끼리 본선으로 잇고 중앙 집하장에서 기존 A 갱도를 개방했다. 네 입구 모두 큰 채석장과 묘실로 걸어갈 수 있는 구조다. 새 가지와 본선의 중심선 길이 합계는 약 976m다. [중앙 집하장](river-basin-quarry-regional-entrances-evidence/central-junction.png) · [A 갱도 접속부](river-basin-quarry-regional-entrances-evidence/seam-to-a.png) · [갱도 저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-regional-entrances.cs.txt) · [이음부 마감 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-regional-seams.cs.txt)

**Editor 물리 표본 검사 통과.** 네 입구의 접근로와 지하 가지, 두 집하장 문턱, 기존 A 분기에서 5,610개 표본을 확인했다. Editor Play로 로드된 저장본에서는 중앙 묘실까지 포함해 5,796개 표본을 재검사했고 바닥 누락과 장애물 겹침은 0건이다. 두 타일의 기존 도색과 기존 홀은 일치했으며, 새 갱구의 개구부에만 새 홀 셀 141개를 만들었다. 화면은 배치 확인 때 촬영했고 이후 문턱 양쪽과 집하장 천장 이음을 마감했다. [검사 기록](river-basin-quarry-regional-entrances-evidence/editor-checks.txt)

**사용자 테스트 대기.** RiverBasin4km Editor Play에서 입구별로 지상 운반길에서 출발한다. 각 경로에서 같은 입력 장치를 쓰고 물리 걸림·카메라·길 찾기를 각각 기록한다.

| ID | 시작 지점 | 확인 |
|---|---|---|
| RB-QUARRY-REGION-01 | 서쪽 고갯길 X 2867 / Z 2273 | 서쪽 집하장과 본선을 거쳐 중앙 집하장에 닿는다. |
| RB-QUARRY-REGION-02 | 강변 굽이 X 3023 / Z 2341 | 꺾이는 운반 갱도를 따라 서쪽 집하장에 합류한다. |
| RB-QUARRY-REGION-03 | 북서 사면 X 3156 / Z 2460 | 내려가는 갱도에서 중앙 집하장을 찾는다. |
| RB-QUARRY-REGION-04 | 동쪽 채광터 X 3414 / Z 2439 | 수레 옆 입구에서 중앙 집하장으로 간다. |
| RB-QUARRY-REGION-05 | 중앙 집하장 X 3200 / Z 2356 | 남쪽 가지를 통해 기존 A 갱도와 묘실에 닿고, A에서 역방향으로 돌아온다. |

## 권역 갱구 작업장 확장

**프리뷰 구현 반영.** 네 갱구 양옆의 지형을 다듬고 석회암 절개면, 석분 작업면과 보조 적재 마당을 조성했다. 서쪽 고갯길에는 목재 인양틀과 궤도 수레, 강변 굽이에는 하역 차양, 북서 사면에는 절리 앞 작업 발판, 동쪽 채광터에는 선별 차양과 궤도를 배치했다. 각 작업장에 기존 운반길에서 갈라지는 연결길을 두 곳 냈다. [확장 전 권역](river-basin-quarry-regional-entrances-evidence/regional-overview.png) · [확장 후 권역](river-basin-quarry-entrance-yards-evidence/saved-overview.png) · [서쪽 고갯길](river-basin-quarry-entrance-yards-evidence/saved-west.png) · [강변 굽이](river-basin-quarry-entrance-yards-evidence/saved-riverside.png) · [북서 사면](river-basin-quarry-entrance-yards-evidence/saved-northwest.png) · [동쪽 채광터](river-basin-quarry-entrance-yards-evidence/saved-east.png)

**Editor 검사 통과.** 작업 마당 연결길 8개에서 보행 공간을 확인했다. 갱구부터 중앙 묘실까지 5,796개 표본에서 바닥 누락과 장애물 겹침은 0건이다. 기존 권역길 주변 700개 표본에서 바닥 누락과 신규 배치물 충돌이 없었다. 기존 지형 홀은 두 타일 모두 같고, 신규 그룹의 누락 스크립트와 오류 재질은 0건이다. [검사 원본](river-basin-quarry-entrance-yards-evidence/editor-checks.txt) · [지형과 작업장 배치 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-regional-workyards.cs.txt) · [절개면과 운반길 마감 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-regional-workyards-finish.cs.txt) · [마당 연결길 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-regional-workyard-trails.cs.txt)

**사용자 테스트 대기.** 기존 RiverBasin4km Editor Play 진입 절차로 들어가 네 입구를 확인한다. `RB-QUARRY-YARD-01`은 각 입구에 도착하기 전부터 작업장과 갱구가 구분되는지 본다. `RB-QUARRY-YARD-02`는 두 마당을 걸어 보고 운반길과 갱구로 돌아온다. 절개면 근처에서의 카메라, 경사와 연결길의 이음, 미술 인수는 실제 조작으로 확인한다. 결과는 ID, 입력 장치, 증상, 화면 또는 로그를 적는다.

## 채석장 권역 확장

**프리뷰 구현 반영.** 사용자 표식을 같은 방향의 Unity 전경과 대조했다. 기존 작업장 주변에서 서쪽 강변, 분지 안쪽, 북쪽 능선, 동쪽 사면으로 확장했다. 지형 타일 3장에 강변 하역장, 3단 노천 채석장, 북쪽 옛 작업지, 동쪽 조망대를 배치했다. 기존 채석장의 A–D 입구와 묘실에 닿는 지상 길을 두 곳에서 연결했다. 새 운반로와 샛길의 합계는 약 1,968m다. 북쪽 갱구는 별개 동굴이며 상자에서 희귀 회복약 1개를 얻는다. [기존 전경](river-basin-quarry-region-evidence/before.jpg) · [확장 전경](river-basin-quarry-region-evidence/overview.jpg) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#강변에서-북쪽-능선까지) · [저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-region.cs.txt)

**Editor 정적 검사 통과.** 새 길과 북쪽 동굴에서 바닥 및 보행 캡슐 표본 6,408개, 기존 채석장 동선에서 2,283개를 재확인했다. 실패는 각각 0개다. 디스크의 프리뷰에서 파생 지형·메시 참조와 두 보물상자의 씬 ID를 확인했다. [검사 기록](river-basin-quarry-region-evidence/editor-checks.txt) · [강변 하역장](river-basin-quarry-region-evidence/river-landing.jpg) · [노천 채석장](river-basin-quarry-region-evidence/main-quarry.jpg) · [북쪽 갱구](river-basin-quarry-region-evidence/ridge-mouth.jpg) · [동쪽 조망대](river-basin-quarry-region-evidence/east-overlook.jpg)

**사용자 테스트 대기.** 서쪽 고갯길부터 하역장과 분지 안쪽 채석장을 지나 능선으로 올라가고, 동쪽 조망대를 지나 기존 채석장까지 이동한다. 분지 안쪽에서 갈림길과 세 단구 진입을 확인한다. 북쪽 갱구에서는 입구 카메라, 상자 획득과 저장·불러오기를 확인한다. 길 가장자리와 채석면, 거점 사이의 밀도는 미술 검수 항목이다.

## 채석장 빈 구간 보강

**프리뷰 구현 반영.** 사용자 표시 구간의 강변, 분지 안쪽, 동쪽 사면에 작업 흔적과 노출 암반 13곳을 배치했다. 폐적재장, 판석 시험장, 가공마당, 선별장을 수레·판석·지보목으로 구분했다. 작업지 7곳으로 이어지는 샛길을 내고, 6곳에는 기존 암석더미 상호작용을 연결했다. 지형 높이와 동굴 개구부는 그대로 두고 작업지와 절리층 주변의 지면 재질을 혼합했다. [같은 구도 변경 전](river-basin-quarry-density-evidence/before.jpg) · [보강 후](river-basin-quarry-density-evidence/overview.jpg) · [저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-density.cs.txt)

**Editor 정적 검사 통과.** 샛길 555개 보행 표본과 작업지 기준점 13개, 채광 데이터와 씬 ID 6개를 확인했다. 권역 운반길과 북쪽 갱도의 기존 6,408개 표본도 모두 통과했다. [검사 기록](river-basin-quarry-density-evidence/editor-checks.txt) · [낮은 채광터](river-basin-quarry-density-evidence/lower-quarry.jpg) · [판석 가공마당](river-basin-quarry-density-evidence/slab-yard.jpg) · [북쪽 절리층](river-basin-quarry-density-evidence/north-outcrop.jpg)

**사용자 테스트 대기.** 강변에서 동쪽으로 걸으며 다음 작업지가 어디서 눈에 들어오는지, 각 작업지가 서로 구분되는지 확인한다. 채광터에서는 접근, 상호작용, 소진과 저장 복원을 확인한다.

## 채석장 절개면과 석분

**프리뷰 구현 반영.** 기존 `RB_QuarryCut`의 높은 절리와 낮은 절리를 작업지 13곳에서 재사용했다. 이끼가 보이던 기존 장식 암반 303개를 비활성화하고 절개면 52구간과 그 아래 폐석을 배치했다. 절개면 뒤 지표를 사면에 이어 붙였다. 채광 6곳은 기존 ID와 상호작용에 새 절리 모형을 연결했다. [같은 구도 변경 전](river-basin-quarry-surface-evidence/before.jpg) · [변경 후](river-basin-quarry-surface-evidence/overview.jpg) · [낮은 채광터](river-basin-quarry-surface-evidence/lower-quarry.jpg) · [판석 가공마당](river-basin-quarry-surface-evidence/slab-yard.jpg)

**지면 마감.** 채석장 지형 세 장의 파생본에서 암반·풍화암·흙을 작업권 전체에 섞었다. 중앙 타일의 마감 중심에서 초원·숲 레이어 평균 가중치가 94%에서 4%로 줄었다. [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#노출-암반과-석분) · [저작 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-stone-finish.cs.txt)

**Editor 정적 검사 통과.** 절개면 52구간의 렌더·충돌 메시가 일치한다. 샛길 555개, 권역 운반로와 북쪽 동굴 6,408개, 기존 채석장 2,283개 표본에서 바닥과 캡슐 검사를 모두 통과했다. TPS에서 작업면이 주변 지형에 붙어 보이는지와 채광 조작·저장 복원은 사용자 테스트 대기다. [검사 기록](river-basin-quarry-surface-evidence/editor-checks.txt)

## 깊은 숲 엘프 마을 외곽 확장

**프리뷰 저장 · 사용자 미술 확인 대기.** 숲의 크기에 비해 기존 마을이 작아 보인다는 사용자 지적을 반영했다. 수관 회관과 기존 R1을 중심에 두고 남쪽 여관, 동쪽 직물 장터, 북쪽 주거와 회관, 서쪽 공방의 네 지구를 둘렀다. 동쪽에는 판매대·공방·주거 여섯 동이 안쪽을 향하는 공동 작업 마당을 두었다. 신규 35동의 지붕 외곽은 동서 183.9m × 남북 175.9m다. 외곽 순환길은 464m이며 샛길로 기존 중심과 북쪽 숲길에 이어진다. 엘프 건축 모듈과 기존 숲길 재질을 재사용했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)

같은 카메라에서 이전 배치와 확장 배치를 비교했다. 회랑과 실개천 주변의 기존 중심은 보존하고, 외곽 지구용 지형 사본에서 건물과 동선에 겹친 수목과 풀을 정리했다. 비탈에 있는 현관 아홉 곳은 계단으로 연결했다. Unity의 주요 길 중앙선 798개, 계단 디딤단 152개에서 인체 높이 충돌 0건, 신규 메시·재질 누락 0건이었다. 확장 지구 연속 조작, 야간 가독성, 성능과 정규 월드 발행은 미수행이다. [확장 전](river-basin-region-sites-evidence/elf-town-before.jpg) · [확장 후](river-basin-region-sites-evidence/elf-town-after.jpg) · [동쪽 장터 길](river-basin-region-sites-evidence/elf-town-east.jpg) · [월드와 아트 위키](../wiki/world-art.md)

## 채석장 갱도 카메라 관통과 디더링

**BUG-RIVERBASIN-QUARRY-01 · S3 · 실패 (사용자 제보).** “RiverBasin 4KM맵, 채석장 동굴안에 들어가면 카메라의 표면이 깨져서 보임”, “동굴 디더링도 문제임”. RiverBasin4km의 채석장 갱도를 들어가면 천장과 벽 바깥으로 지형·물색이 드러나고, 암반에 디더링이 보인다. 기대 결과는 카메라를 돌려도 갱도의 천장과 벽이 불투명하게 유지되고 지하 동선이 읽히는 것이다. 빈도, 회귀 여부, 입구, 캐릭터·무기, 저장 슬롯과 입력 장치는 확인되지 않았다.

**구현 반영.** 굴곡이 있거나 경사진 천장은 자동 분류의 평판 판정을 통과하지 못하면 페이드 대상이 되어 카메라 암이 통과할 수 있었다. `Dng_Roof_QuarryMaze`를 `Solid`로 지정하고 지붕 제공 플래그를 유지했다. Unity에서 활성 천장 50개의 렌더·충돌 메시가 일치했다. 변경 전 규칙으로 48개가 `Fade`였으며 변경 후 50개 모두 `Solid`와 지붕 제공으로 분류됐다. 채석장 벽·바닥 콜라이더 171개도 `Solid`였다. [카메라 이름 규칙](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)

**Unity Editor 검사 통과.** 실제 천장 50곳에서 표면 1m 아래부터 카메라 암을 1.5m 뻗었다. 변경 전에는 44곳에서 천장을 넘어갔고, 변경 후에는 50곳 모두 천장 앞에서 멈췄다. 이름 규칙 EditMode 테스트 8개도 통과했다.

**후속 제보.** “채석장 동굴, 카메라 뚫림 문제 수정 요청.” 첨부 화면의 불투명한 암벽 사이로 지상 작업대와 물이 드러난다. 정확한 갱도 위치, 빈도, 캐릭터·무기, 저장 슬롯과 입력 장치는 미확인이다. 현재 저장 씬의 바닥에서 카메라 암을 뻗어 검사했을 때 갱도 암벽과 천장이 페이드로 무시되는 사례는 나오지 않았다.

**접속부 메시 보수.** 중앙 미로와 A·B·C 갱도의 사각·아치 단면 사이에서 천장 위쪽이 열린 것을 확인했다. 끝단을 같은 평면에 맞추고 아치 밖의 열린 부분을 암벽 면으로 막았다. 입구 경사로 끝의 천장 중앙점도 인접 천장과 맞췄다. 씬이 참조하는 기존 메시 10개를 갱신했다. 같은 메시가 렌더링과 충돌에 쓰이며, 기본 프리뷰와 설산 복제 씬이 에셋을 공유한다. [접속부 보수 소스](../../Tools/RiverBasinWorld/GorgeRelief/quarry-camera-seams.cs.txt)

**Unity Editor 물리 검사.** A·B·C 접속부 상단 중앙의 광선은 변경 전 3곳 모두 통과했으며 저장 후 3곳 모두 차단됐다. 후속 검사에서 아치보다 높은 차폐 표본 153/153, 접속부 바닥 표본 273/273, 보행 캡슐 273/273이 통과했다. 세 접속부에서 렌더와 충돌이 같은 메시를 참조했고, 경사로 끝의 천장 중앙 높이는 인접 변의 중간값인 90.500m다. 저장된 에셋의 오브젝트 ID 집합을 대조해 기존 메시 10개만 바뀐 것을 확인했다.

**EditMode 회귀 검사.** `UPlayGround.CameraOcclusion.Tests` 43/43 통과.

**사용자 테스트 대기 (QCAM-01).** Unity Editor에서 `RiverBasin4km`를 새 Play 세션으로 시작한다. 기본 TPS에서 평소 쓰는 마우스 또는 게임패드로 제보한 갱구의 경사로를 지나 A·B·C 접속부를 양방향으로 걸으며 카메라를 좌우·상하로 돌린다. 천장과 벽 너머로 지상 작업대·하늘·물이 새어 보이지 않고, 좁은 곳에서 가까워진 카메라가 출구에서 다시 넓어져야 한다. 결과는 `QCAM-01 / 통과·실패·미수행 / 실제 결과`로 기록하고, 실패하면 갱구 또는 분기와 카메라 방향이 보이는 화면을 첨부한다.

## 깊은 숲 수종 교체

시작의 마을은 낮고 둥근 목서 수관을 기준으로 삼았다. 깊은 숲은 세계수 주변 620m의 기존 목서 자리 중 2,435곳을 Dreamscape East Lands의 침엽수로 바꿨다. 바깥 150m에서 교체 비율이 낮아진다. 곧은 줄기 856그루, 굽은 줄기 1,006그루, 여러 줄기 573그루다. 가까운 수관이 희게 뜨는 부분을 전용 잎 재질로 보정했다. [변경 후 Unity 화면](river-basin-world-tree-evidence/forest-conifers.jpg)

프리뷰에서 교체한 나무 전체의 표시 모델, 피격 액터와 파괴 정의, 그루터기, 배치 ID 및 지형 인덱스를 검사해 불일치 0건을 확인했다. 저장 표의 기존 ID 변경은 0건이다. 기존 세이브에서 이미 벤 목서의 상태 복원, 실제 벌목과 TPS 이동 중 경관은 사용자 테스트 대기다.

### 진입로와 세계수 재검수

첫 적용에서 목서 일부와 별도 식재한 자작·너도밤나무가 함께 보였다. 두 번째 적용은 깊은 숲 지형 10장의 기존 수목·관목 자리 18,361곳을 침엽수 3종으로 통일하고 작은 식생에는 낮은 배율을 적용했다. Unity에서 18,361곳의 승격 참조·ID·인덱스 오류 0건을 확인했다. 이후 광장 주변의 수목 8그루와 숲 연못 관목 26곳도 같은 지형 승격 방식으로 옮겨 최종 18,395곳이다. 두 타일 재검사에서 기존 ID 제거 0건이었다. 진입로 너머 능선이 비어 보이는 원경 LOD도 수정했다. [같은 시점 변경 전](river-basin-world-tree-evidence/approach-before.jpg) · [변경 후](river-basin-world-tree-evidence/approach-after.jpg)

세계수는 별도 랜드마크로 두고 잎 LOD 4단계에 근·원경 전용 녹색 재질을 연결했다. 세계수 계층의 파괴 컴포넌트 0개, 지형 파괴 수종은 일반 침엽수 3종임을 확인했다. 벌목 조작·저장 복원과 식생 증가에 따른 플레이 성능은 사용자 테스트 대기다. [마을과 세계수](river-basin-world-tree-evidence/village-canopy-after.jpg)

### 침엽수 군락의 잎 색

곧은 줄기에는 기존 짙은 녹색을 유지하고 굽은 줄기에는 올리브색, 여러 줄기에는 청록색을 조금 더했다. 지형 수목과 벌목용 액터의 LOD0~2 재질 일치를 Unity에서 검사했다. [같은 시점 변경 전](river-basin-world-tree-evidence/palette-before.jpg) · [변경 후](river-basin-world-tree-evidence/palette-after.jpg)

## 심리스 월드 성능 조사

2026-12-06 Editor Debug, RTX 3060 Ti, 1080p Game View에서 격리 새 게임으로 서부 숲 연못 동쪽(X1000/Z2450)을 측정했다. 기존 프로필의 4× MSAA에서 정지·회전 프레임 p95는 30.60/29.29ms였고 333개 중 8개가 33.33ms를 넘었다. 시험용 2×에서는 p95 26.46/26.35ms, 344개 중 초과 0개였다. 4× 반복에서 1.35초 CPU 지연 1회가 관측됐다. 1캐스케이드와 렌더 스케일 0.7까지 낮춘 조건에서는 일관된 추가 개선이 확인되지 않았다. 각 설정의 정지·회전 표본은 약 4초이며, 단일 비교만으로 목표 달성을 판정하지 않는다.

세 지점에서 반복 비교했다. 서부 숲은 정지·회전 p95 28.31/28.47ms에서 27.40/27.00ms로 줄었다. 시작 지역(X2317/Z959)은 47.18/46.22ms에서 42.78/45.91ms로 줄었으나 평균 27.35/27.40FPS에 머물렀다. 성채 길드 앞(X2256/Z2110)은 두 조건 모두 평균 38FPS 이상이고 p95 29ms 이하였다. 4× 회전에서 212ms, 2× 정지에서 255ms 지연이 각 한 번 있었다. 시작 지역의 남은 병목을 우선 확인한다.

시작 지점에서 지형 수목 표시를 끄면 정지 드로우 콜 중앙값이 29,549에서 9,125로, 프레임 p95가 48.56ms에서 33.91ms로 줄었다. 지형의 수목 표시 한계 200~300m, 빌보드 전환 35m, 완전 LOD 수 상한 16의 영향은 작았다. 지형 정밀도와 풀, 그림자, 해상도도 개별 비교했다. 카메라 원경을 1,800m로 제한하거나 SSAO와 DBuffer를 함께 끄는 시험에서는 평균이 30FPS 전후였지만 회전 중 33.33ms 초과가 남았다. 해당 시험 변경은 복원했다.

- 서부 숲 연못 동쪽에서 서쪽을 보는 기존 1080p 계측에서 전체 표시 GPU p50은 21.49·21.30ms, 수목을 끈 조건은 14.93ms였다. 현재 수목 설정에서 원경 수관과 그림자 패스를 개별 비교하고 활공 중 팝인·떨림을 함께 본다. [숲 실측](../../Tools/RiverBasinWorld/Rebuild/ForestWest_Bench_PlayMode.txt)
- 기존 왕복 복귀 구간의 프레임 시간 p95는 기본 42.00ms, 식생 실험 비활성 41.73ms였다. X1024 경계 통과는 0회다. 첫 진입·재방문과 실제 경계 왕복에서 메인 스레드·GPU·GC·대기 시간을 나눠 기록한다. [기본](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_BenchA_PlayMode.txt) · [비교](../../Tools/RiverBasinWorld/Rebuild/ForestPilot_BenchNoVegetation_PlayMode.txt)
- Build Settings 활성 4km 프리뷰 씬에서 직접 직렬화된 Terrain·TerrainCollider 각 64개, MeshRenderer 4,515개, LODGroup 392개, PrefabInstance 4,532개를 집계했다. 청크 스트리머 GUID 직접 참조는 없었다. 시작·숲·성채·복귀의 지형·텍스처 상주 메모리를 재고 기존 발행용 스트리머의 활성화 시간과 비교한다. 성채는 전망·골목에서 실제 가시 렌더러와 그림자 드로우를 확인한 뒤 결합 여부를 판단한다.
- 시작 전투 배치 6건 중 5건은 근접 생성이다. 마을 최초 진입에서 동기 생성 스파이크가 관측될 때 일반 배치의 프레임 분산을 검토한다. 현재 설정의 CPU·GPU p95 및 메모리 최대치는 사용자 테스트 대기다.

### 원경 30FPS 목표

#### 4K Editor 후속

사용자가 Game View 3840×2160을 판정 해상도로 지정했다. RTX 3060 Ti/D3D11, Editor Debug 격리 Play에서 시작 지역의 4K 출력과 실제 카메라 크기를 확인했다. 스케일 0.75(2880×1620 내부)는 정지 평균 16.63FPS였다. 0.50(1920×1080 내부)의 첫 정지/회전은 19.88/18.92FPS였고 반복은 11.44/13.96FPS였다. 0.45 이하에서도 30FPS에 도달하지 않았다. 짧은 CPU Profiler 표본에서 불투명 패스의 SRP Batcher 셰이더 적용 자체 시간이 프레임당 5.6~8.1ms였고, Depth Normal 사전 패스와 ReactiveEnvironment 갱신 비용도 관측됐다.

스케일 0.50에서 SSAO와 DBuffer를 잠시 끄자 시작 지역 정지 드로우 콜은 약 9,700개에서 6,460개로 줄었고 평균 FPS는 21.59에서 21.40이었다. LOD Bias 완화와 원경 제한을 더해도 기준을 충족하지 못했다. 씬 데이터 수정을 뒷받침할 일관된 이득이 없는 시험 설정은 복원했다.

RiverBasin4km 씬의 Editor Play에 내부 렌더 높이 1080픽셀 상한을 지정했다. 3840×2160 출력에서 기존 FSR로 1920×1080 내부 영상을 확대한다. 출력이 낮아지면 기존 프로필의 최대 스케일 0.75 범위에서 다시 계산한다. 설정은 씬 소유권으로 관리하는 URP 복제본에 적용하며, Play 종료와 씬 전환은 기존 복원 경로를 따르게 했다. [씬 렌더 설정 코드](../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.cs) · [4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

**4K 30FPS 목표 미달.** 최종 저장본은 3840×2160 출력, 1920×1080 내부, MSAA 2×, VSync 1로 적용됐다. 6초 예열 뒤 각 위치에서 정지 10초와 좌우 회전 12초를 측정했다. 문서의 이전 1080p 수치는 이번 판정에 합산하지 않는다.

| 위치 | 평균 FPS 정지/회전 | 프레임 p95 정지/회전 |
|---|---:|---:|
| 시작 지역 | 20.06 / 20.78 | 61.34 / 56.71ms |
| 서부 숲 연못 | 24.58 / 25.91 | 51.12 / 50.49ms |
| 중앙 성채 길드 앞 | 24.38 / 24.82 | 51.26 / 50.71ms |

정상 컴파일과 도메인 리로드를 확인했다. Game View를 4K→1080p→4K로 바꿨을 때 에디터 복제본의 스케일은 0.50→0.75→0.50이었고 원본 URP는 세 번 모두 0.75였다. 원시 기록은 `output/RiverBasinWorld/Editor4K/`에 보존한다.

병목 분리를 위해 시작 지역에서 카메라의 월드 지오메트리만 잠시 숨긴 시험은 정지/회전 평균 34.66/39.00FPS였다. 같은 시험의 전체 월드 표본은 19.73/16.86FPS였다. 카메라 설정은 복원했다. GPU 비용을 더 줄이려면 월드 지오메트리의 불투명 패스 제출량을 낮추는 변경을 측정해야 한다.

격리 Play를 종료했고 Edit Mode의 PC_RPAsset 복원, 원본 프로필 스케일 0.75와 Dirty 해제, Game View 3840×2160을 확인했다. 종료 중 에셋 가져오기와 MCP 응답 지연이 있었다. 이후 다른 아트 에셋의 가져오기 로그가 확인되어 추가 Play는 보류했다. 실제 이동·활공과 4K FSR 미술 품질은 사용자 테스트 대기다.

#### 1080p 적용과 이전 계측

**2026-12-06 저장본 반영.** RiverBasin4km 전용 URP 프로필의 MSAA를 4×에서 2×로 낮췄다. 지형용 침엽수 3종의 마지막 LOD 종료 기준을 화면 높이 0.4%에서 1.6%로 높였고, 같은 값을 신규 프리팹 생성 경로에도 반영했다. 실제 지형 수목 데이터와 상호작용용 프리팹은 그대로다. 시작 지역의 고정 야간 TPS 전후 화면에서 근경 수목과 설산 실루엣을 확인했다. 멀리서 작게 보이는 침엽수는 더 일찍 사라지므로 활공 중 전환은 사용자 테스트 대기다. [전용 URP 프로필](../../Assets/Settings/RiverBasin4km_RPAsset.asset) · [침엽수 프리팹](../../Assets/03.Prefabs/Environment/ReactiveTrees/RiverBasinTerrain/) · [침엽수 생성 코드](../../Assets/02.Scripts/Editor/RiverBasinTerrainTreeAuthoring.cs)

시작 지역의 런타임 LOD 비교에서 MSAA 2×로 고정한 뒤 마지막 LOD를 0.4%에서 1.6%로 조정하자 정지 드로우 콜 중앙값이 29,614에서 9,732로 줄었다. 평균 정지·회전 FPS는 26.37/27.17에서 32.30/32.92로 올랐다. 짧은 반복에서 프레임 시간이 달라져 저장본 재진입 계측으로 최종 판정한다. 내부 렌더 스케일 0.8과 그림자 설정을 유지했다.

**저장본 재진입 계측.** 정상 재컴파일 뒤 격리 새 게임에서 런타임 침엽수 프리팹 3종의 최종 LOD 1.6%, 지형 수목 18,395그루, 전용 URP의 2× MSAA와 스케일 0.8을 읽었다. 환경은 Unity 6000.3.21f1, Editor Debug, RTX 3060 Ti/D3D11, 1920×1080 Game View, VSync 1이다. 각 지점에서 6초 안정화 뒤 정지와 좌우 약 22도 회전을 각 15초 측정했다. 가장 느린 0.5초 구간과 프레임 p95는 별도 지표다.

| 위치 | 평균 FPS 정지/회전 | 가장 느린 0.5초 구간 FPS 정지/회전 | 프레임 p95 정지/회전 | 33.33ms 초과 정지/회전 |
|---|---:|---:|---:|---:|
| 시작 지역 | 34.06 / 33.34 | 30.98 / 26.50 | 32.24 / 34.16ms | 15/511 · 32/500 |
| 서부 숲 연못 | 45.72 / 44.82 | 37.07 / 33.43 | 24.64 / 26.63ms | 1/685 · 1/673 |
| 중앙 성채 길드 앞 | 40.89 / 40.76 | 39.17 / 35.79 | 27.26 / 28.09ms | 0/613 · 4/612 |

프레임 CSV와 고정 화면은 `output/RiverBasinWorld/Editor30/`에 보관한다. 시작 지역 회전의 짧은 구간 저하와 세 지점의 개별 프레임 초과가 남아 있다. 일반 입력으로 시작 지역에서 바깥길을 달린 뒤 되돌아오고, 연못 동쪽에서 회전하거나 활공해 수관이 한꺼번에 끊겨 보이는지 확인하는 검증은 사용자 테스트 대기다.

**최종 내부 해상도 조정.** 0.8에서 0.75로 낮춰 1080p 출력의 내부 3D 해상도를 1440×810으로 설정했다. 시작 지역 회전 비교에서 GPU p95가 34.84ms에서 31.38ms로 줄었고 0.5초 최저 구간은 25.03FPS에서 30.48FPS로 올랐다. 0.7 반복 측정은 1.32초 CPU 지연을 포함해 변동이 컸다. 0.75의 고정 화면에서 시작 지역 근경과 능선 실루엣을 확인한 뒤 최종 저장 설정으로 선택했다.

**30FPS 유지 목표 미달.** 스케일 0.75 저장본 재진입에서 시작 지역 평균 정지/회전 16.72/28.92FPS, 서부 숲 42.86/39.47FPS, 성채 35.04/34.34FPS였다. 정지 10초와 회전 12초 표본이다. 같은 세션에서 안정화 후 다시 측정했을 때도 시작 지역 14.31/15.66FPS, 서부 숲 23.92/26.02FPS, 성채 23.94/23.32FPS였다. 반복 구간은 정지 8초와 회전 10초였다. 수목 18,395그루와 시작 지점 드로우 콜 약 9,700개가 유지됐으나 CPU와 GPU 프레임 시간이 함께 늘었다. Debug, VSync 1, Game View 1080p, Profiler 비활성, 셰이더 컴파일 유휴를 확인했다. 반복 성능 저하 원인은 미확인이다.

느려진 세션에서 0.75→0.8→0.75를 다시 비교했다. 시작 지역 정지 GPU p95는 50.45→64.03→50.54ms였고 평균 FPS는 19.96→17.31→19.90이었다. 0.75의 정지 비용 감소가 반복돼 설정을 유지한다. 정지·회전 모두 30FPS 목표에는 미달했다. 격리 Play를 종료하고 Game View를 이전 3840×2160으로 복원했다. 이번 판정 해상도는 1920×1080이다. Play 종료 시 `No Locale could be selected` 로그가 1건 기록됐다.

**사용자 테스트 대기.** Editor Debug에서 Game View를 Full HD로 맞추고 별도 테스트 슬롯과 평소 입력 장치로 진행한다.

- `RB-PERF-01` 시작 지역 우물 앞에서 북쪽과 북서쪽을 번갈아 보고 바깥길을 달려 왕복한다. 로딩이 끝난 평상시 0.5초 FPS 표시가 30 아래로 반복 하락하거나 조작 중 끊김이 있으면 발생 시점과 방향을 남긴다.
- `RB-PERF-02` 서부 숲 연못 동쪽에서 반대편 능선을 보고 낮게 이동한 뒤 활공한다. 수관이 덩어리째 사라지거나 밝기가 떨리면 위치와 방향, 가능하면 화면을 남긴다.

회신 형식은 `항목 ID / 통과·실패·미수행 / 해상도 및 화면에 표시된 FPS / 위치와 증상`이다.

**2026-12-01 적용 이력.** RiverBasin4km의 활성 씬 렌더 설정에 [전용 URP 프로필](../../Assets/Settings/RiverBasin4km_RPAsset.asset)을 연결했다. PC 프로필에서 렌더 스케일을 0.8로 조정했다. 당시 1080p Game View의 내부 3D 해상도는 1536×864였고 FSR 1.0과 MSAA 4×를 썼다. 프로필 차이·씬 GUID 참조를 확인했다.

Editor Play 실측은 대기 중이다. Boot 편집 상태에서 격리 세션 상태 조회가 연결 종료로 반복 실패했다. 1080p Game View에서 시작 후 숲 연못 동쪽(X1000/Z2450)에서 서쪽을 향해 로딩·셰이더 준비가 끝난 뒤 30초씩 정지·좌우 회전한다. 프레임 간격의 최대값, 33.33ms 초과 횟수, CPU/GPU p95와 능선 수관 반짝임을 기록한다. 목표는 두 구간 모두 초과 0프레임이다.

**동시 작업 중 1440p 참고 관측.** RiverBasin4km Play에서 전용 URP 적용을 확인했다. 카메라 시작 좌표 (2233.47, 40.37, 1080.10), 출력 2560×1440. 다른 세션이 이동·회전하는 동안 처음 5초 제외 후 연속 662프레임을 수집했다. Editor 갱신 간격 중앙값 44.52ms, p95 82.36ms, 최대 259.95ms, 33.33ms 초과 631회. 고유 FrameTiming CPU p95 81.84ms(662개), GPU p95 54.58ms(양수 627개). 실험 중 카메라 방향은 시작점에서 최대 170.3도 변했다. 조건이 달라 1080p 서부 숲 판정에는 포함하지 않는다.
[1440p 원시 표본 662행](../../Tools/RiverBasinWorld/Rebuild/RiverBasin4km_1440p_SharedObservation.csv). GPU 시간이 0인 행은 GPU 백분위 계산에서 제외했다.

**1080p 재시도.** 유휴 확인 후 격리 세션 20261201_235754_807을 시작하고 Game View의 Full HD 프리셋(index 3)을 확인했다. 월드 진입 뒤 다른 작업의 컴파일과 프리팹 검사가 겹쳤고, 계측 시작 직전 Game View와 메인 카메라가 모두 3840×2160(index 6)으로 바뀌었다. 해상도 검사에서 프로브가 플레이어 이동 전에 종료됐다. 따라서 서부 숲 1080p 유효 표본은 0개다. 다음 비교는 같은 Editor의 다른 작업이 끝난 뒤 수행한다.

## 깊은 숲 건물 근접 재제작

기존 엘프 건물은 과한 반사와 단순한 형태로 사용자 미술 검수에서 불합격했다. 프리뷰에서 활성인 회관 골조 34개, 주거 벽체 27개, 장터 11개, 염색대 3개가 각각 3단계 LOD를 사용한다. 주거는 골조와 벽체를 조합하므로 모듈 수와 동수가 다르다. 마을 중심·외곽·블록아웃 루트의 충돌체 721개를 교체 전 기준으로 기록했다. [외곽 주거](river-basin-forest-buildings/before-0.jpg) · [수관 회관](river-basin-forest-buildings/before-1.jpg) · [장터와 염색대](river-basin-forest-buildings/before-2.jpg)

**프리뷰 재배치 반영 · 사용자 미술 확인 대기.** 회관은 박공 트러스·목심·서까래, 주거는 측면 창·셔터·창턱·마루, 가판은 천막 가장자리와 진열대, 염색대는 직물 고리와 통의 판재를 다시 제작했다. ImageGen 목리·녹청·직물 텍스처를 사용했고 지붕 재질의 금속성을 0, 매끄러움을 0.24로 낮췄다. 기존 위치·회전·진입 방향에 새 FBX 4종의 LOD 3단계를 연결했다. [Blender 원본과 제작 스크립트](../../Tools/RiverBasinWorld/ElvenVillage/CloseRange/) · [Unity 모델·재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/ElvenVillage/CloseRange/) · [외곽 주거](river-basin-forest-buildings/after-0.jpg) · [수관 회관](river-basin-forest-buildings/after-1.jpg) · [장터와 염색대](river-basin-forest-buildings/after-2.jpg)

저장 씬을 다시 열어 225개 렌더러의 LOD 등록, 재질 슬롯 수, 지정 텍스처 연결에서 오류 0건을 확인했다. 교체 전후 충돌체 721개의 경계·활성 상태가 동일했다. 외곽 현관 진입판·계단 중심 175곳 모두 바닥이 검출됐다. 동쪽 작업 마당 디딤단 한 곳(X 1303.11, Z 2304.62)은 인체 여유 검사에서 기존 지형과 겹쳤다. 실제 보행 차단 여부는 미확인이다. 사용자 테스트는 남쪽 진입에서 수관 회관을 거쳐 동쪽 마당으로 걸으며 역광·야간의 반사, 가까운 목재와 천의 질감, 디딤단 통과와 프레임을 확인한다. 정규 월드 Bake 및 Player 빌드는 미수행이다.
## 중앙 성채 건물 간격과 골목

중성 장터의 가판과 공방, 외성의 주택·창고 등 32동의 위치 또는 방향을 조정했다. 포목점에 붙은 찻집 가판을 옆으로 물리고, 외성 농가와 창고가 마당을 사이에 두도록 틀었다. 성문·길드·감옥 등 고정 시설과 기존 순환로를 기준으로 주변 건물과 성벽, 도로 폭, 경사와 소품을 대조했다. [성채 배치 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md)

Unity에서 활성 건물·성벽 등 260개의 렌더러 경계를 수평면의 볼록 외곽선으로 묶었다. 건물이 포함된 인접 쌍의 외곽선이 겹친 사례는 7쌍에서 0쌍으로, 분리축 기준 간격 2m 미만은 33쌍에서 9쌍으로 줄었다. 남은 9쌍에는 경비초소·감옥과 성벽 사이가 포함된다. 건물 바깥 치수에 관한 수치이며 보행 검사는 별도로 수행한다. 이동 후 경사 진입판 11곳에서 길 쪽 끝을 지면에 맞췄고 보이는 면과 충돌면에 같은 메시를 연결했다. [진입면 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/CitadelRelocatedApproaches.asset)

[재배치 위치도](river-basin-keep-court-evidence/spacing-site-plan.svg) · [재배치 전 성채 전경](river-basin-keep-court-evidence/spacing-city-before.jpg) · [재배치 전 포목점과 가판](river-basin-keep-court-evidence/spacing-market-before.jpg)

독립 검토에서 저장 씬의 31동 이동, 1동 제자리 회전, 전체 12동의 회전 변화와 경사 진입로 31개의 시각·충돌 메시 참조를 대조했다. 이동 대상에 딸린 진입판 17개의 도로 쪽 양끝 34점을 Unity에서 측정한 결과 지형과의 높이 차이는 -2.6~+6.6cm였다. 새 현관과 기존 순환로 사이 14곳에 다진 흙길을 이어 붙였다. 세 골목에서 반경 33cm 캡슐을 9점씩 검사해 창고와 농가 사이에서 장독대가 걸리는 것을 발견했고, 장독대를 옆마당으로 4.47m 옮겼다. 실제 TPS 왕복 이동과 카메라 가림은 사용자 테스트 대기다.

최종 저장 씬을 다시 열어 진입 골목 메시 670정점이 연결된 것을 확인했다. 장독대 이동 후 같은 캡슐로 포목점, 창고·농가, 찻집 옆 골목을 다시 검사해 27개 표본 모두에서 장애물과 겹치지 않았다. [포목점과 가판 사이에서 내려다본 장터](river-basin-keep-court-evidence/spacing-market-eye.jpg)

### 중앙 성채 길드 앞마당 재배치

**구현 반영 · 사용자 테스트 대기.** 길드 현관을 가리던 찻집과 곡물창고를 중성 서쪽 순환로 너머의 빈 필지로 옮겼다. 찻집의 새 월드 좌표는 X 2256 / Y 87.01 / Z 2110, 곡물창고는 X 2261.5 / Y 89.72 / Z 2132다. 두 건물 출입구를 순환로 쪽으로 돌리고 곡물창고 옆에 장독대를 배치했다. 기존 길드와 접수원 위치, 건물 프리팹 참조, 순환로를 유지했다. [성채 배치 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md#모험가-길드의-두-층) · [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

경사에 맞춘 석축과 경사판 4곳은 시각과 충돌에 같은 메시를 쓴다. 씬을 다시 열어 참조를 대조했고, 경사판 52개 표본과 길드 정면 12m의 17개 표본 모두에서 바닥을 검출했다. 반경 30~32cm 캡슐 검사에서 장애물과 겹친 표본은 0개였다. 스토리 배치 검증 도구는 오류·경고 없이 저장 씬의 배치 목록을 출력했다. 실제 TPS로 순환로에서 길드 정면으로 진입하고, 찻집 정면과 곡물창고 양쪽 문턱을 왕복하는 확인이 남았다. 월드 Bake는 미수행이다. [석축·경사판 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/CitadelGuildCourtFootings.asset)

[조감 전](river-basin-keep-court-evidence/guild-spacing-before-0.jpg) · [조감 후](river-basin-keep-court-evidence/guild-spacing-after-0.jpg) · [눈높이 전](river-basin-keep-court-evidence/guild-spacing-before-1.jpg) · [눈높이 후](river-basin-keep-court-evidence/guild-spacing-after-1.jpg) · [새 필지](river-basin-keep-court-evidence/guild-spacing-relocated-0.jpg) · [찻집](river-basin-keep-court-evidence/guild-spacing-relocated-1.jpg) · [곡물창고](river-basin-keep-court-evidence/guild-spacing-relocated-2.jpg)

기존 사용자 수정이 들어 있는 작업 전 씬 사본은 `output/RiverBasinWorld/GuildSpacing/RiverBasin4km.before.unity`에 보관했다(37,264,187바이트).

## 중앙 성채 외성 호박밭

**경작지와 덩굴 재제작.** 사용자가 지적한 성벽 옆 밭은 X 2406.54 / Z 2152.28이다. 처음 수정한 화면에서도 이랑 사이에 잔디가 남아 흙 세 덩어리처럼 보였다. Astra 아티스트가 Blender로 밭 가장자리부터 세 이랑과 고랑까지 이어지는 단일 표면과, 낮은 줄기에서 넓은 잎 여덟 장과 꽃이 뻗는 호박 덩굴을 제작했다. Blender MCP 연결이 끊긴 뒤 Blender CLI로 FBX 내보내기와 재수입 검증을 마쳤다. [제작 원본](../../Tools/RiverBasinWorld/KitchenGarden/) · [Unity 모델·재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/KitchenGarden/)

활성 경작지 6곳의 경사에 맞춰 흙 표면을 구부리고 고랑을 어둡게 채색했다. 맨 가장자리는 기존 잔디로 옅어진다. 43개 식재 위치에 덩굴 72개와 열매 34개를 배치하고 열매 하단을 실제 두둑 높이에 맞췄다. 노출된 두 곳에는 낮은 목책, 수확 바구니와 물뿌리개를 배치했다. 흙은 기존 경작토 텍스처를 썼다. 저장본의 덩굴 LOD 그룹 6개와 식재 렌더러 재질을 확인했으며 누락된 재질은 0개였다.

Unity 편집 모드에서 같은 구도로 전후를 비교하고 지상 1.65m 눈높이와 6곳 전경을 확인했다. 실제 TPS 이동 중 화면과 사용자 미술 검수는 대기 중이다. [재제작 전](river-basin-keep-court-evidence/kitchen-garden-before.jpg) · [재제작 후](river-basin-keep-court-evidence/kitchen-garden-after.jpg) · [눈높이](river-basin-keep-court-evidence/kitchen-garden-eye.jpg) · [6곳 전경](river-basin-keep-court-evidence/kitchen-garden-six.jpg)

### 첫 배치 수정

RiverBasin4km 프리뷰의 외성 텃밭 7곳 중 작물이 보이던 6곳을 수정했다. 같은 모양의 호박 68포기를 성장 단계와 열매 모양이 다른 8종 43포기로 바꿨다. 비활성 배치 16개가 있던 자리에는 새 작물을 심지 않았다. 장터와 밭이 공유하던 메시에서 해당 밭의 표면을 분리해 18개 흙두둑에 기존 경작토 재질을 연결했다.

Unity 편집 모드에서 저장 씬을 다시 열어 활성 작물 수를 확인하고, 동쪽 밭을 같은 위치와 화각으로 촬영했다. 실제 플레이 카메라에서의 이동과 사용자 미술 검수는 대기 중이다. [수정 전](river-basin-keep-court-evidence/pumpkin-before.jpg) · [수정 후](river-basin-keep-court-evidence/pumpkin-after.jpg)

