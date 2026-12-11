# River Basin 4km 폭포 뒤 동굴

## 현재 상태

**구현 반영.** 산정호와 북부 하단 폭포의 동굴을 열린 Unity 씬에서 확인했다. 각 동굴 안에 독립 보물상자를 하나씩 배치하고 씬을 저장했다. 진입로 전체의 실제 통행 및 상자 획득·저장 복원은 사용자 테스트 대기다. [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WATERFALL_CAVES_DESIGN.md) · [월드·아트 위키](../wiki/world-art.md#riverbasin4km-본편-월드)

## 반영 범위와 검증

- 첨부 화면을 Unity 조감과 대조했다. 1번은 세계수 산정호 폭포이며 2번은 북부 2단 폭포다. 새 공간은 북부의 하단 낙수 뒤에 배치했다.
- [저작 스크립트](../../Tools/RiverBasinWorld/Rebuild/waterfall-caves.cs.txt)는 국소 지형 구멍·전실·통로·방을 연결한다. 암반 렌더 메시와 MeshCollider는 같은 형상을 사용하고, 고형물 카메라 처리에 기존 이름 규칙 SO를 쓴다. 파생 에셋은 [Production/WaterfallCaves](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/WaterfallCaves/)에 있다.
- 첫 패스에서 Unity 카메라로 두 내부와 출구를 확인했다. 지형 복제본의 색 변화와 입구 경계가 보여 원본 TerrainData를 복사하고 구멍을 입구 주변으로 줄이는 보정을 시도했다. 북부 폭포는 이 보정에서 생성된 메시의 저장을 확인할 수 없어 첫 패스의 지형과 메시를 함께 저장했다. [산정호 첫 패스](evidence/river-basin-waterfall-caves/world-tree-first-pass.jpg) · [북부 첫 패스](evidence/river-basin-waterfall-caves/north-first-pass.jpg)
- 저장 전 파일이 작업 시작 전 사본과 일치했다. 저장본에서 기존 문서 6개의 두 지형과 부모 연결, 신규 문서 14개의 암반 메시와 충돌체, 재질과 계층을 확인했다. 기존 문서 ID 삭제·중복은 0건이다. 재로드 후에는 원본 대비 알파맵과 지형 이음새, 보행 캡슐, 천장, 수영과 보행 전환을 확인한다.
- 시작 동굴과 같은 외형과 보상 동작을 연결했다. 상자당 저급 회복물약 3개를 지급하며, 열림과 수령을 동굴별로 저장한다. 상자 앞 보행 캡슐과 상자별 바닥 9점·천장을 확인했다. 저장된 열림·수령 키 4개는 서로 다르고 기존 키와 충돌하지 않는다. [산정호 상자](evidence/river-basin-waterfall-caves/world-tree-chest.jpg) · [북부 상자](evidence/river-basin-waterfall-caves/north-chest.jpg)

## 사용자 테스트 명세

씬 저장 및 Editor 검사 후, RiverBasin4km에서 테스트용 저장 슬롯과 평소 쓰는 입력 장치로 확인한다.

| 항목 | 절차 | 기대 결과 |
|---|---|---|
| WFC-01 | 산정호 하류 소 X 869 / Z 2188에서 낙수 가장자리의 바위를 따라 올라간다. 방에 들어가 카메라를 한 바퀴 돌리고 출구로 돌아온다. | 물가에서 걷기로 자연스럽게 바뀐다. 절벽 위가 노출되거나 천장·벽이 사라지지 않으며 물빛으로 출구를 찾을 수 있다. |
| WFC-02 | 북부 하단 소 X 2843 / Z 3413에서 서쪽 바위를 끼고 낙수 뒤로 들어간다. 넓어진 방까지 걸어갔다가 속도를 바꿔 나오며 입구 시야를 확인한다. | 얕은 경사에 걸리지 않고 돌아올 수 있다. 가까이 접근할 때 입구가 읽히고 카메라가 바위를 통과하지 않는다. |
| WFC-03 | 두 상자를 차례로 열고 저장한 뒤 다시 불러온다. | 두 곳에서 각각 저급 회복물약 3개를 받는다. 불러온 뒤 열린 상태가 유지되고 보상이 다시 지급되지 않는다. |

회신 형식은 `항목 ID / 통과·실패·미수행 / 실제 결과 / 입력 장치와 화면 또는 위치`다. 실제 조작·수중 전환·카메라 및 아트 품질은 사용자 테스트 대기다.
