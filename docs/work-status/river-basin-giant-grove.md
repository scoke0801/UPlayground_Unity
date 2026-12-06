# RiverBasin4km R1 거목 숲길

이 문서는 별도 식생 프리뷰를 처음 제작했을 때의 기록이다. 이후 기본 4km 씬의 지형 높이를 조정하고, 별도 프리뷰의 배치물도 새 지면에 맞춰 옮겼다. [현재 지형과 검증 상태](river-basin-r1-relief.md)

## 반영 상태

R1 세계수 마을 남쪽 목교로 이어지는 기존 길의 X 1278~1299 / Z 2100~2184 구간을 선택했다. 플랫폼은 Unity Editor Edit Mode이며, 원본 씬에 미저장 변경이 있어 별도 Additive 씬만 저장했다. 작업 종료 시 4km 씬과 숲 프리뷰를 같은 Editor에서 함께 열어 두었다. 기본 월드 저장본에서의 자동 로드와 정규 월드 반영은 미수행이다.

- [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_GIANT_GROVE_DESIGN.md) · [RiverBasin4km 원본 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)
- [별도 Additive 프리뷰](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km_GiantGrove.unity) · [씬 메타데이터](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km_GiantGrove.unity.meta)
- 기존 지형 침엽수 프리팹 세 종으로 43.7~60.9m 거목 7그루를 배치했다. Low Poly Fantasy Arena 2의 노출 뿌리 14개, Dreamscape East Lands의 이끼 암반 9개, 기존 서부 숲 관목·풀·꽃 30곳과 Toon Fog 국소 부피 1개를 연결했다. [침엽수 원본](../../Assets/03.Prefabs/Environment/ReactiveTrees/RiverBasinTerrain) · [서부 숲 식생 원본](../../Assets/03.Prefabs/Environment/RiverBasinWorld/ForestWest) · [뿌리 원본](../../Assets/ExternalAssets/Environment/LowPolyFantasyArena2/Prefabs/Nature) · [암반 원본](../../Assets/ExternalAssets/Environment/PolyartStudio/DreamscapeEastLands/Prefabs/Stones/Boulders)

## Editor 검증

- 숲 프리뷰 저장본을 닫았다가 Additive로 다시 열어 검증했다. 렌더러 125개에서 누락 메시와 재질은 0건이다. 거목 피벗은 지형 표면 0.22m 아래에 놓았다.
- 길을 따라 Z 2100~2184에서 0.5m마다, 길 폭 6m를 가로질러 0.5m마다 확인했다. 2,197개 지점 모두 지형 콜라이더가 받치고, 반경 0.36m 보행 캡슐과 새 콜라이더의 겹침은 0건이다. 초기 겹침이 있던 입구 뿌리는 길 쪽 길이를 줄인 뒤 재검사했다.
- 같은 진입 카메라의 전후 화면과 배치 후 숲 안쪽·조감을 확인했다. Edit Mode 고정 카메라로 촬영했다. [진입 전](river-basin-giant-grove-evidence/approach-before.jpg) · [진입 후](river-basin-giant-grove-evidence/approach-after.jpg) · [숲 내부](river-basin-giant-grove-evidence/inside-after.jpg) · [조감](river-basin-giant-grove-evidence/overview-after.jpg)

## 사용자 테스트 대기

두 씬을 함께 연 상태에서 기존 RiverBasin4km 플레이 경로로 R1 목교 남쪽 X 1299 / Z 2100에 접근한다. 지형 높이·도색, 맞춤 뿌리 아치와 광선은 이 프리뷰에서 미수행이다.

- `RB-GROVE-01` 평소 입력 장치로 목교 남쪽 X 1279 / Z 2182까지 걷고 대시로 되돌아온다. 뿌리·암반에 걸리거나 시야가 가까운 줄기에 가리는 위치를 기록한다.
- `RB-GROVE-02` 낮과 해질녘에 같은 구간을 북쪽과 남쪽으로 바라본다. 안개 너머 다음 진행 방향과 길 가장자리가 구별되는지, 목교 직전에 시야가 다시 트이는지 확인한다.

결과는 `항목 ID / 통과·실패·미수행 / 위치와 실제 결과 / 화면` 형식으로 기록한다. 실제 TPS 왕복, 미술과 성능은 사용자 테스트 대기다.
