# RiverBasin4km R1 숲길 지면 조형

## 구현 반영

세계수 마을 진입 목교 남쪽 X 1255~1340 / Z 2087~2154의 Terrain 높이를 조정했다. 길 양옆에 시차를 두고 둔덕과 낮은 골이 이어지며, 보행 중심은 낮은 마루를 넘은 뒤 완만히 내려간다. 기존 대비 지형 높이 변화는 −3.25~+5.94m, 길 중심은 −1.60~+1.41m다. 목교와 마을 NavMesh 범위는 조형 구간 밖이다.

기본 RiverBasin4km 씬이 사용하는 TerrainData를 저장했다. 도로 표현 메시 정점 313개와 기존 수목 28그루의 Y를 지면에 맞추고 항상 같은 나무로 식별되도록 승격 표의 위치만 동기화했다. 이전에 만든 별도 숲 프리뷰의 배치물도 43개를 재접지했다. 기본 씬에서 지형만 볼 수 있도록 검증 후 별도 프리뷰 씬은 닫았다.

- [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_GIANT_GROVE_DESIGN.md#숲길-지면) · [월드 아트 위키](../wiki/world-art.md)
- [TerrainData](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_2_4_WorldTreeBasin.asset) · [도로 표현 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/WorldTreeBasin/WB_P04_Road_R1_WorldTreeBasin.asset) · [수목 승격 표](../../Assets/10.Datas/Environment/TerrainTreePromotion/1d6bdbd49749cc443903346e7c1cb666.asset)
- 기존 SnowFortress 프리뷰도 같은 지형과 도로 에셋을 참조한다. WorldBuilder 저작 데이터로의 재기록과 재생성·발행은 미수행이다. 작업 전 에셋 백업은 로컬 `output/harness/20261206-004048-441d5b16/before/`에 보존했다.

## 확인

Unity 고정 카메라에서 추가 식생 프리뷰를 닫은 상태로 촬영했다. 길 폭 6m의 884개 표본 모두 지형 콜라이더가 받쳤고 최대 경사는 13.4°다. 기존 수목 3,008개와 승격 표 간 위치·수종·ID 검사에서 불일치와 중복 ID는 0건이다.

도로 메시를 새 높이에 맞추면서 전체 노멀과 탄젠트를 재계산했다. 영향 구간 밖의 원래 노멀을 되돌리고 추가 탄젠트를 제거하려는 후처리는 공유 메시 변경으로 자동 승인 검토가 거부했다. 최종 상태는 Unity에서 확인한 재계산본이다.

| 시점 | 변경 전 | 변경 후 |
|---|---|---|
| 숲길 진입 | [전](river-basin-r1-relief-evidence/approach-before.jpg) | [후](river-basin-r1-relief-evidence/approach-after.jpg) |
| 둔덕 사이 | [전](river-basin-r1-relief-evidence/inside-before.jpg) | [후](river-basin-r1-relief-evidence/inside-after.jpg) |
| 조감 | [전](river-basin-r1-relief-evidence/overview-before.jpg) | [후](river-basin-r1-relief-evidence/overview-after.jpg) |

실제 TPS 체감은 사용자 테스트 대기다. `RB-R1-RELIEF-01`은 기본 RiverBasin4km에서 X 1299 / Z 2099부터 북쪽 목교까지 평소 입력 장치로 걷고 대시로 돌아온다. 낮은 마루 뒤에서 시야가 열리는지, 길 가장자리 경사 때문에 카메라가 튀거나 조작이 끊기는 지점이 있는지 확인한다. 결과는 `RB-R1-RELIEF-01 / 통과·실패·미수행 / 좌표와 증상 / 화면`으로 기록한다.
