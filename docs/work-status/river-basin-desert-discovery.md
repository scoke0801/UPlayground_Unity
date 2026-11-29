# River Basin 4KM 사막 모랫길과 탐험 거점

2026-11-28 RiverBasin4km 프리뷰 저장본에 반영했다. 편집 모드의 화면과 지형·충돌 검사는 통과했다. 실제 조작과 미술 인수는 사용자 테스트 대기다. [동부 사막 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_DESERT_SETTLEMENT_EXPANSION_DESIGN.md) · [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

## 반영 범위

| 구역 | 반영 내용 및 위치 |
| --- | --- |
| 사막 도로 | R3의 사막 구간, R4a, R5, 해안 전망대 샛길의 정점 피복을 모래 지형 도색과 지면 요철에 맞춰 낮췄다. 바람이 쌓아 올린 모래 사이로 다져진 길을 드문드문 읽을 수 있다. 네 노면의 경로와 접속 지점은 기존 좌표를 사용한다. |
| 북쪽 표시 구역 | X3912/Z1818 부근. 망루 뒤에 평지붕 가옥 여섯 채와 우물, 차양, 하역 마당을 배치했다. 기존 망루길과 양쪽에서 만나는 샛길을 뒀다. |
| 작은 암벽 | X3698/Z1417에서 X3699/Z1357까지. 창고 두 동, 그늘막, 짐과 낮게 무너진 담을 암벽 발치의 두 작업 자리로 묶었다. 교역소 남쪽 길에서 걸어 들어간다. |
| 긴 해안 단애 | X3942/Z1289 부근과 단애를 따라 북쪽으로 이어지는 띠. 취수장 앞에서 접근하는 길, 걸어서 통과하는 절석 출입구, 돌담과 작업 자리, 크기가 섞인 낙석을 배치했다. |
| 남쪽 표시 구역 | X3713/Z902 부근. 우물, 야자와 두 차양이 있는 마당을 가옥 여섯 채와 낮은 방풍벽이 감싼다. 취수장 서쪽에서 사구를 돌아 진입하고 마당을 순환할 수 있다. |

사막 건축 FBX, 사막 야자와 재질, 우물·가판·화물 프리팹, EastLands 바위를 재사용했다. 새 배치는 기존 `RiverBasin · 사막 물길과 해안 전망대` 아래 `사막 · 망루 취락과 모래길 쉼터`에서 관리한다. 지붕과 석조 구조물은 현행 `RB_Adobe`와 `RB_DesertStonework_` 카메라 이름 규칙을 적용한다. 생성 메시와 메타 파일은 씬과 함께 관리한다. [노면 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinDesertTrailWear.asset) · [샛길 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinDesertDiscovery.asset) · [노면 저작](../../Tools/RiverBasinWorld/Rebuild/desert-trail-wear.cs.txt) · [거점 저작](../../Tools/RiverBasinWorld/Rebuild/desert-discovery.cs.txt)

## 저장본 검증

- 같은 Editor에서 저장 씬을 다시 열었다. 네 도로의 원본 정점 좌표·삼각형·법선과 RGB가 일치했고 39,900개 정점의 피복만 감소했다. R5 시험 구간은 노면 폭을 가로지르는 1,319개 지형 표본에서 구멍이 없었다. [도로 전](river-basin-desert-discovery-evidence/before-road-0.jpg) · [도로 후](river-basin-desert-discovery-evidence/after-road-0.jpg)
- 새 길 다섯 곳에서 폭 3.3m를 가로지르는 보행 캡슐 9,870개를 검사했다. 구멍과 장애물 겹침은 각각 0건이었고 최대 종단·횡단 경사는 20.2°와 16.0°였다. 집 14채에서 기단 지지 표본 126/126과 지붕 충돌 14/14를 확인했다. 집 본체와 다른 구조물 충돌 겹침은 0건이었고 야자 6개에는 기존 줄기와 잎 재질이 연결됐다. [검사 기록](river-basin-desert-discovery-evidence/editor-checks.json)
- Unity 편집 카메라에서 같은 구도의 조감과 접근 시점을 비교했다. 근접 화면은 지면 위의 편집 카메라에서 촬영했다. [전체 전](river-basin-desert-discovery-evidence/before-0.jpg) · [전체 후](river-basin-desert-discovery-evidence/after-0.jpg) · [망루 취락](river-basin-desert-discovery-evidence/detail-0.jpg) · [낮은 암벽](river-basin-desert-discovery-evidence/detail-1.jpg) · [긴 단애](river-basin-desert-discovery-evidence/detail-2.jpg) · [남쪽 쉼터](river-basin-desert-discovery-evidence/detail-4.jpg)
- 망루와 긴 단애 조감은 각각 같은 위치에서 비교했다. 남쪽 쉼터는 지면 가까이에서 우물과 가옥 사이의 시야도 확인했다. [망루 전](river-basin-desert-discovery-evidence/before-1.jpg) · [망루 후](river-basin-desert-discovery-evidence/after-1.jpg) · [단애 전](river-basin-desert-discovery-evidence/before-2.jpg) · [단애 후](river-basin-desert-discovery-evidence/after-2.jpg) · [남쪽 쉼터 접근](river-basin-desert-discovery-evidence/detail-3.jpg)

## 사용자 테스트 대기

RiverBasin4km 프리뷰의 Editor Play에서 평소 쓰는 이동 입력으로 확인한다. 위치는 위 표에서 확인할 수 있다. 기존 저장 슬롯은 테스트 중 덮어쓰지 않는다.

| 항목 | 조작 | 기대 결과 |
| --- | --- | --- |
| RB-DESERT-01 | R5 분기에서 망루까지 걷고 180° 돌아 본선으로 복귀한다. | 바람에 덮인 노면이 굵은 선처럼 보이지 않으며, 길이 옅어지는 지점에서도 망루와 바위 표식으로 방향을 잡을 수 있다. |
| RB-DESERT-02 | 교역소 남쪽에서 작은 암벽 뒤로 돌아 짐꾼 그늘터를 확인하고 취수장 쪽으로 향한다. 취수장에서 긴 단애를 따라 절석 출입구를 통과한다. | 모래와 돌담 사이에서 이동이 끊기지 않고, 출입구를 지날 때 카메라가 석재를 관통하거나 튀지 않는다. |
| RB-DESERT-03 | 취수장 서쪽에서 남쪽 우물로 가고 마당을 한 바퀴 돈 뒤 입구로 나온다. 망루 취락에서도 우물 앞을 돌아 기존 길로 복귀한다. | 입구, 우물, 차양이 보행 눈높이에서 순서대로 보이고 마당을 도는 동안 콜라이더에 걸리지 않는다. |

문제가 있으면 `항목 ID / 통과·실패·미수행 / 실제 결과 / 화면 또는 로그`로 기록한다. Player와 Addressables 빌드는 미수행이다.
