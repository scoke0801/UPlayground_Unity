# RiverBasin4km 전역 콘텐츠 배치

[콘텐츠와 진행 위키](../wiki/content.md) · [월드와 아트 위키](../wiki/world-art.md) · [설계](../../Assets/docs/design/content/RIVER_BASIN_CONTENT_PLACEMENT_DESIGN.md)

## 현재 상태 · 2026-12-10

**설계 초안 작성. 구현·플레이 확인 미수행.** 씬, 배치 데이터, 코드를 바꾸지 않았다. 설계의 D1~D8은 사용자 결정 대기다.

## 실측 방법

- 대상: 빌드 설정의 `RiverBasin4km` 씬과 `Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_{OpeningEncounter,Sandworms,ExternalCreatures}.asset`.
- 처음에는 씬 YAML을 스크립트로 집계했다. 프리팹 안쪽 컴포넌트가 빠져 보관함 3개 중 1개만 잡혔으므로, 열린 Editor(편집 모드, 미저장 변경 없음)에서 컴포넌트를 읽기 전용으로 다시 조회했다. 설계의 수는 이 값이다. 씬은 저장하지 않았다.
- Editor 조회: `MonsterActor` 0, `NpcActor` 9, `RestPointActor` 0, `DropItemActor` 12, `GatheringActor` 11, `DungeonTreasureChest` 3, `FlowGraphInteractable` 5, `WildlifeHabitat` 1. 실행 중 생성되는 대상과 Additive 씬은 들지 않는다.
- 몬스터 26 = 첫 여정 16 + 샌드웜 8 + 외래 크리처 2(배치 데이터). 첫 여정 수에는 외형 시험 배치 3(Slime, StumpTreant, GiantSnail)과 동굴 미믹이 들어간다. `WaterkeeperPuzzleSite` 11, `PortalActor` 4는 YAML 집계값이다.
- 몬스터 `dropTable`·`expReward`는 설계에 적은 7종과 비교용 Golem_Normal만, 레벨·등급은 일부 ActorDef만 확인했다.

## 작업 중 바뀐 월드

작업하는 동안 다른 작업이 [성채와 미궁탑을 2차 이동](river-basin-world.md#중앙-성채와-원형-미궁탑-이동)했다. 설계는 새 중심 (2390, 1815)·(2120, 2417)을 쓰며, Editor에서 읽은 본채·탑 위치와 맞는다. [첫 여정 설계](../../Assets/docs/design/content/RIVER_BASIN_ONBOARDING_FLOW_DESIGN.md)의 성문·길드 좌표와 구간 거리, [퍼즐 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_PUZZLE_DESIGN.md)의 성채 조망 띠는 이동 전 기준이라 갱신이 필요하다. 이번 작업에서는 두 문서를 고치지 않았다.

## 읽은 지침의 범위

[콘텐츠 저작 지침](../../Assets/docs/guide/CONTENT_SYSTEM_AUTHORING_GUIDE.md) 4.2~4.5와 [오픈월드 맵 지침](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md)의 환경 배치 검수 기준·8절을 읽었다. 나머지 절은 구현 단계에서 대조한다.

## 다음 행동

1. 설계의 D1~D8 결정.
2. P0: 드롭표·경험치, 배치 레벨, 재생성 설정, 휴식 지점 1곳.
3. 첫 권역 블록아웃에서 지점 좌표·경사·시야를 재고 설계의 예산을 갱신.
