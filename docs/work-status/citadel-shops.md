# 중앙 성채 장터와 공방

[배치 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md) · [길드 마감 기준](citadel-guild-hall.md) · [배치 전 성채](evidence/citadel-shops/Before.jpg)

## 길드 안뜰 곡물창고와 찻집 층계

사진의 목조 곡물창고와 붉은 창호 찻집은 각각 앞뒤 출입구가 같은 [기단 메시 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/CitadelGuildCourtFootings.asset)을 사용했다. 곡물창고 앞뒤를 8단·7단, 찻집 앞뒤를 15단·3단으로 교체했다. 좌우 지면 높이가 다른 곳에서는 수평 디딤돌의 한쪽 끝이 먼저 땅에 묻히고, 측면 석축은 지면 아래까지 내려간다.

RiverBasin4km 실행 중 앞쪽 두 곳을 촬영하고, 네 출입구의 좌·중·우 보행선에서 메시 충돌면과 지형 높이를 1,212회 표본 검사했다. 인접 표본 사이 최대 단차는 곡물창고 앞 0.178m·뒤 0.183m, 찻집 앞 0.186m·뒤 0.132m였다. 실제 TPS 왕복과 미술 인수는 사용자 테스트 대기다. [곡물창고 수정 전](evidence/citadel-shops/stair-granary-before.jpg) · [곡물창고 수정 후](evidence/citadel-shops/stair-granary-after.jpg) · [찻집과 뒤편 곡물창고](evidence/citadel-shops/stair-tea-after.jpg)

## 필지 실측

Unity의 RiverBasin4km 씬에서 본채 10.4×8m 외곽을 표시하고 네 모서리와 입구 앞 중앙선을 지형에 투사했다. 기존 중성 남쪽 연립 건물을 잡화상점, 남동쪽 창고를 무기상점, 04번 연립 공방을 대장간 필지로 골랐다. 정면은 순환로를 향한다. 03번 도자기 가판대와 길드 현관은 그대로 이용한다.

| 건물 | 중심 X·Z | Y 회전 | 기초 네 모서리 지면 최저~최고 | 입구 방향 5m / 10m 지면 |
| --- | --- | --- | --- | --- |
| 잡화상점 | 2287.7, 2031.0 | 195° | 95.67~96.27 | 95.37 / 94.69 |
| 무기상점 | 2357.3, 2055.0 | 133° | 84.92~86.74 | 86.60 / 87.59 |
| 대장간 | 2371.6, 2081.5 | 116° | 81.61~83.24 | 83.47 / 84.57 |

기존 성채 보급·재료상 목록은 StonegateCitadel의 Residents 폴더에 있다. 신규 거래·대화 데이터는 만들지 않는다. 실제 TPS 입력과 미술 인수는 사용자 테스트 대기다.

## 저장 프리팹

길드의 ImageGen 목재·회벽·석재·기와 재질과 지붕 제작 함수를 재사용했다. Astra 아티스트가 Blender MCP로 점포를 제작했고, 무기점은 전면의 두 진열대를 대표검 한 점이 들어가는 진열창으로 바꾸고 겹처마를 추가했다. FBX의 정면을 프리팹에서 180° 돌려 로컬 −Z로 맞췄다. [편집용 원본과 제작 스크립트](../../Tools/Art/CitadelShops/) · [Unity 모델과 재질](../../Assets/08.Models/Environment/CitadelShops/)

| 재개방한 프리팹 | 가시 렌더러 | 메시 충돌 + 반자 박스 | URP Lit 재질 | Unity 가시 메시 기본 삼각형 |
| --- | ---: | ---: | ---: | ---: |
| [잡화상점](../../Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelGeneralStore.prefab) | 41 | 6 + 1 | 12 | 181,801 |
| [무기상점](../../Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelWeaponShop.prefab) | 53 | 7 + 1 | 15 | 143,340 |
| [대장간](../../Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelSmithy.prefab) | 40 | 6 + 1 | 17 | 124,392 |

세 프리팹 모두 기본색 텍스처가 연결된 재질 6종을 확인했다. 입구, 접수 앞 손님, 점원, 회유, 재고 접근 위치를 각각 Transform으로 저장했다. 기존 성채 계층에서 06번 개념도 위치에 가까운 시설은 (2288.1, 92.8, 2052.2)의 우물이다. 이 우물과 02번 길드 입구는 필지 밖이다.

## 월드 배치와 저장본 검수

접수 위치에 지름 1m·높이 2m의 손님 충돌체를 추가한 검사에서도 잡화 선반, 무기 벽면 진열, 대장간 수통·모루·화구 옆을 오가는 12구간이 모두 연결됐다. [잡화 회유](evidence/citadel-shops/CitadelGeneralStore-occupied.txt) · [무기 회유](evidence/citadel-shops/CitadelWeaponShop-occupied.txt) · [대장간 작업 동선](evidence/citadel-shops/CitadelSmithy-occupied.txt)

[RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 ‘성채 삼중 성곽’ 아래에 세 필지를 저장했다. 바닥 Y는 잡화 96.36, 무기 87.12, 대장간 83.95m다. 기존 필지의 본채와 겹치는 외형은 원래 자리에서 비활성화하고 상자·항아리·나무를 측면으로 옮겼다. 폭 3.4m의 경사로에서 순환로까지 지면 높이에 맞춰 석재 보행면을 이었다. [전경](evidence/citadel-shops/MarketRoad.jpg) · [성곽 전경](evidence/citadel-shops/Overview.jpg)

| 건물 | 점원과 접근 | Unity 눈높이 화면 |
| --- | --- | --- |
| 잡화상점 | 기존 보급상 하루와 보유 상점 목록을 재사용했다. 차양 아래 진열 옆에서 들어와 계산대로 접근한다. | [도로](evidence/citadel-shops/CitadelGeneralStore-street.jpg) · [실내](evidence/citadel-shops/CitadelGeneralStore-inside.jpg) |
| 무기상점 | 기존 상인 외형 Merchant_02를 카운터 뒤에 배치했다. 전면 진열창에 대표검 한 자루를 두고, 뒷벽의 반복 검 여섯 자루를 Blink 무기 모델 네 점으로 교체했다. 왼쪽에는 활과 장창, 오른쪽에는 원형 방패와 양날도끼를 걸었다. 밝은 천 배경과 진열용 URP 재질을 적용했다. RiverBasin4km 실행 중 정면과 실내에서 네 실루엣과 방패 앞면을 확인했다. 조작·미술 인수는 사용자 테스트 대기다. [교체 전](evidence/citadel-shops/weapon-display-before.jpg) · [교체 후](evidence/citadel-shops/weapon-display-after.jpg) · [벽면 상세](evidence/citadel-shops/weapon-display-interior.jpg) | [도로](evidence/citadel-shops/CitadelWeaponShop-street.jpg) · [실내](evidence/citadel-shops/CitadelWeaponShop-inside.jpg) |
| 대장간 | 기존 일꾼 외형 Worker_03을 수리 접수대에 배치했다. 손님은 오른쪽에서 접수하고 왼쪽의 화덕·모루·냉각수통을 볼 수 있다. | [도로](evidence/citadel-shops/CitadelSmithy-street.jpg) · [실내](evidence/citadel-shops/CitadelSmithy-inside.jpg) |

잡화와 대장간 점원이 재고에 닿지 못하던 초기 경로를 수정했다. 카운터를 0.65m 앞으로 옮기고 선반을 옆으로 물린 뒤 세 프리팹의 입구→손님→회유→재고→점원→재고→손님→입구 21구간이 모두 연결됐다. Unity 근접 화면에서 보인 도리 위 틈은 [공용 목재 반자](../../Assets/08.Models/Environment/CitadelShops/CitadelShopCeiling.fbx)로 막았다.

**저장 월드 자동 검사.** 저장 씬을 Unity 프리뷰로 다시 열어 원본 프리팹 연결 각 1개와 재질 누락 0개를 확인했다. 지형과 씬 충돌을 포함한 임시 Humanoid NavMesh(반지름 0.5m, 높이 2m)에서 도로→경사로→문턱→손님 자리→회유 지점→문턱→경사로→도로의 21구간이 모두 PathComplete였다. 세 상점을 잇는 순환로와 복귀 9구간도 통과했다. [잡화](evidence/citadel-shops/CitadelGeneralStore-path.txt) · [무기](evidence/citadel-shops/CitadelWeaponShop-path.txt) · [대장간](evidence/citadel-shops/CitadelSmithy-path.txt) · [상점 간 경로](evidence/citadel-shops/market-to-smithy-path.txt)

기단 측면 네 곳을 각 11점씩 검사했다. 하단이 지면 아래로 들어가는 최소 깊이는 잡화 0.548m, 무기 0.423m, 대장간 0.275m다. 각 건물 안쪽 세 위치에서 눈높이 1.60m 위로 쏜 레이가 1.77m 뒤 반자 충돌면에 닿았다. 건물별 카메라 이름 규칙을 추가했다. [저장본 실측](evidence/citadel-shops/saved-audit.txt) · [가림 규칙](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)

**실제 플레이는 사용자 테스트 대기.** 촬영은 저장 씬의 고정 카메라로 했으며 점원에게 기본 대기 자세를 적용했다. 다른 플레이 세션의 입력을 점유하지 않았다. 남문에서 세 상점을 찾아 직접 걸어 들어가고, 문턱에서 후진·회전할 때 카메라가 처마에 걸리는지, 하루와 거래를 열 수 있는지 확인한다. 여러 캐릭터의 동시 교행, 야간 가독성과 원거리 성능도 남아 있다. 무기 판매와 수리 접수는 공간과 인물 배치까지 반영했다.
