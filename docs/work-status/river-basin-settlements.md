# River Basin 정착지 기획

## 현재 상태

호수 마을 초가 어가 1종을 [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 한 채 배치했다. [저장 후 외관](evidence/river-basin-settlements/saved.jpg) · [마을 배치](evidence/river-basin-settlements/village.jpg) · [현관](evidence/river-basin-settlements/open-door.jpg) · [실내](evidence/river-basin-settlements/interior.jpg). 사용자 테스트 대기. 나머지 건물 12종과 우물은 시안 단계다.

## 초가 어가 적용

- [ImageGen 4면 합본 14장과 요청문](../전달용/river-basin-settlements/lake-tripo-briefs.zip) 중 초가 어가만 4방향으로 나눠 Tripo HD 3.1에 제출했다. 모델 ID `01a2a37f-3363-747c-8e86-d2db7cc96834`. [원본 GLB](../../ArtSource/LakeChoga/house.glb) 39,060삼각형, [가공 스크립트](../../ArtSource/LakeChoga/Build.py)와 원본은 ArtSource의 Git 추적 제외 대상이다. Blender MCP 연결 실패 후 5.2 백그라운드로 문을 절단하고 내벽과 바닥, 경첩 문짝, 계단을 보완했다. 시안과 달리 양쪽에 굴뚝이 있다.
- [FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeChoga.fbx) 54,731삼각형, [외피](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeChoga.png)와 CitadelGuildHall 목재·회벽·청동·화강암 재사용. [프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeHouse_Choga.prefab)과 .meta, [문 상호작용](../../Assets/02.Scripts/Gameplay/World/HingedDoorInteractable.cs) 연결. 별도 LOD 미제작. 기존 LakeHouse_ 카메라 규칙을 사용한다.
- 저장 후 재개방해 프리팹 연결을 확인했다. Editor에서 실제 회전 코루틴을 직접 검사했다. 닫힘 차단, 개방 90도, 장애물 접촉 전 30도에서 닫힘 정지, 재개방과 재닫힘 통과. 반경 0.35m 캡슐로 계단 앞부터 실내까지 0.1m 간격 59개 지점 검사, 막힘과 바닥 누락 0. HTML 링크와 이미지 참조 192개 유효. ZIP 15개 항목은 원본 해시와 일치한다.
- 실제 플레이에서는 X 2332 / Z 983.55 남쪽에서 문을 열고 식탁 옆에 들어간 뒤 실내에서 닫고 다시 나간다. 양방향 입력, 카메라 가림과 계단 접지, 문짝 간섭 및 재방문 품질 확인이 남았다. Player·Addressables 빌드는 미수행이다.

## 조감과 확장 기획

[호수 마을 조감 시안 01](../전달용/river-basin-settlements/lake-village-01.png)을 ImageGen으로 제작해 기획안에 연결했다. HTML 참조 134개 확인. 우물과 호안 사이를 압축한 구도이며 실제 배치와 미술 인수는 미정이다.

[지도와 정착지 기획안](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SETTLEMENT_PLAN.html) 검토 대기. 기존 8개 생활권과 신규 8곳에 더해 사용자 표시 구역 11곳의 활용안을 정리했다. 호수 마을 앞 중앙섬과 남부 항구 갈림의 첫 시야·접지·기존 콘텐츠 중첩 확인이 남았다.

## 표시 구역 활용안

- 사용자 첨부 지도상의 붉은 윤곽을 정북 미니맵에 근사 투영했다. 서남 군도·동쪽 중앙섬·산정호는 기존 작업을 활용하며 남해 봉화길은 동서 세 구간으로 나눴다.
- HTML 참조 132개, 표식 31개, 구역 11곳의 윤곽·번호·목록 연결을 정적 검사했다. 최소 지도 폭 620px에서 표식 중심 간 최단 거리는 약 37px이다. 브라우저 시각 확인, 현장 실측과 플레이 검증은 미수행이다.

## 지도와 신규 지역

- [미니맵](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)과 [촬영 설정](../../Assets/10.Datas/Map/RiverBasin4km/MinimapConfig.asset), [시작 필드](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md)와 프리뷰 씬의 시작 좌표를 대조했다.
- 링크·이미지 참조 83개 유효, 표식 20개, 신규 상세 8건, 용도별 소계 24개 확인. 신규 두 마을은 74동과 68동으로 합산 시 1,098동이다. 브라우저 조작·현장 실측·사용자 플레이는 미수행이다.

## 기획 검증

- [월드 현황](river-basin-world.md)과 [설산 현황](snow-fortress.md), 프리뷰 씬과 RegionArt 에셋을 참조했다. 기존 건물 전수 집계와 확장 면적 검증은 남았다.
- HTML 링크 24개와 용도별 소계 24개를 검사했다. 총 956동은 기존 건물을 포함한 확장 가정이다.
- 기획 우선으로 전환하기 전 생성한 ImageGen 탐색 시안은 채택하지 않았다.
