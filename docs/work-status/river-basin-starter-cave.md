# River Basin 시작의 마을 동굴 작업 상태

[설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_CAVE.md)

## 배치

- RiverBasin4km의 `Opening Road Encounter`가 동굴 프리팹을 생성한다. 입구 기준점은 `(2228, 41.35, 1080)`, 입구에서 구조실까지 직선 깊이는 53m다. [월드 배치 데이터](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset) · [동굴 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStarterCave.prefab)
- 길가에 있던 릴리 구조 프리팹 한 건의 좌표만 구조실로 이동했다. 시작 의뢰의 길가 몬스터와 진행 조건은 기존 배치를 쓴다. 동굴 초입 몬스터 3마리와 샛길 미믹 1마리는 별도 배치다.
- 상자 개봉과 샛길 미믹 처치는 전역 플래그에 저장한다. 보상은 기존 회복 물약 3개다. 가방이 가득 차면 철창 조건을 먼저 기록하고 나중에 상자에서 다시 받을 수 있다. 철창의 차단 콜라이더와 NavMesh 장애물은 철창이 올라간 뒤 함께 해제한다. 실내 바닥의 NavMesh는 동굴 배치가 활성화될 때 준비한다.
- 미술은 블록아웃 단계다. 기존 암석·던전 바닥·철 재질과 던전 상자·벽등 모델을 재사용했다. [입구](evidence/river-basin-starter-cave/Approach.png) · [잠긴 철창](evidence/river-basin-starter-cave/Portcullis.png) · [열린 철창](evidence/river-basin-starter-cave/PortcullisOpen.png)

## 검증

- 경사로 보정 전 EditMode 검사 2개 통과. 작업 ID는 `dea5be28186045e6957de13a9e24aa1e`다. 최종 저장 파일의 Unity 내부 참조, 경사로와 바닥의 0.23m 겹침, 두 문양의 위치, 최신 월드의 배치 참조를 정적으로 검사했다. 최종 테스트 코드도 Unity C# 컴파일러로 컴파일했다. 격리 세션 종료 요청 후 Unity MCP 연결이 끊겨 최종 EditMode 재실행 결과는 확보하지 못했다.
- 격리된 라온 새 게임 `20261202_232154_650`에서 실제 RiverBasin4km 배치 로드를 확인했다. 상자 상호작용을 두 번 호출해 회복 물약이 3개만 들어오고 철창이 잠긴 상태를 확인했다. 샛길 미믹에 라온 공격으로 피해를 주입해 처치 플래그가 기록되는 것을 확인했다.
- 철창 닫힘 상태에서 충돌 레이가 막히고 구조실까지의 NavMesh가 부분 경로였다. 두 조건을 충족한 뒤 전체 경로가 열렸다. 샛길 미믹 처치만 기록된 상태 및 두 조건이 모두 기록된 상태를 메모리 저장으로 복원해 문양·충돌·장애물 상태를 확인했다.
- 경사로 끝의 틈을 고쳐 바닥 접합부 8곳의 지면 히트와 NavMesh 연결을 확인했다. 게임패드 보조 이동 `233038_237`에서 경사로부터 초입까지 12.7m 이동 후 접지했다. 양쪽 샛길의 NavMesh도 확인했다.
- 구조실에 접근한 뒤 포획 상호작용, 방출, 구조 미믹 생성, 강제 처치 후 회복을 확인했다. 가상 게임패드로 대화를 마친 뒤 라온·릴리 로스터와 합류 플래그를 확인했다.
- 실제 공격 입력으로 두 미믹을 쓰러뜨리는 과정, 디스크 저장 후 재접속, 플레이 시점의 미술과 카메라 품질은 사용자 테스트 대기다.
