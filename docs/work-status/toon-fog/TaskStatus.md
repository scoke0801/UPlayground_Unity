# 툰 안개 작업 상태

[통합 계약](../../../Assets/docs/design/world-art/environment/TOON_FOG_INTEGRATION.md) · [통합](Integration.md) · [재질](MaterialCoverage.md) · [검증](Validation.md) · [성능](Performance.md) · [월드와 아트](../../wiki/world-art.md)

| 단계 | 상태 | 근거 |
| --- | --- | --- |
| 0 환경 조사 | Done | 실제 버전·렌더러·시작 Console·라온 렌더 큐 확인. 거리 기준과 실제 마을의 안개 끔 캡처 |
| 1 수학과 데이터 | Done | 공통 적분·프로필·품질 데이터. GPU 수학과 기존 수역 EditMode 회귀 통과 |
| 2 불투명 패스 | Done | PC Renderer 합성·정리 연결. 거리 큐에서 중립 및 켜짐 alpha 일치 |
| 3 높이와 팔레트 | Done | 256색 LUT·진단 연결. 높이 수치 적분 비교와 계곡 상단 캡처 |
| 4 국소 부피 | Done | 형상·경계·슬롯 구현. 교차 수학, 벽과 하늘 앞 부피 고정 화면. 진입·슬롯 교체 사용자 테스트 대기 |
| 5 재질과 수역 | In Progress | 투명과 굴절 경로 연결. Legacy/관리 수역 고정 화면 확인. 실제 외곽선·식생 움직임과 Fake Shadow 검증 대기 |
| 6 지역과 입력 | Done | 일곱 지역·DroughtVillage 날씨·교전·기준점 연결. 플레이 이동과 전투 전환 사용자 테스트 대기 |
| 7 수명과 성능 | In Progress | 중립·직교·원근 재진입과 CPU 렌더 요청 비교. 프레임 GPU·GC와 전체 카메라 스택, Player 변형 미검증 |
| 8 인수 | In Progress | 씬·근거·재현 명세 저장. 사용자 플레이·미술 인수 및 Player 검증 대기 |

Player·Addressables 빌드 미수행. [비교 씬](../../../Assets/01.Scenes/ArtReview/ToonFogValidation.unity)과 [실제 적용 씬](../../../Assets/01.Scenes/Scenario/DroughtVillage.unity).

## RiverBasin4km 적용

2026-11-22 **씬 반영 · 고정 화면 검증 통과 · 사용자 테스트 대기.** [RiverBasin4km](../../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 Built-in Fog를 끄고 루트 `Toon Fog World`에 [4km 프로필](../../../Assets/10.Datas/Environment/ToonFog/Fog_RiverBasin4km.asset), 공용 품질 에셋, 기존 날씨 컨트롤러를 연결했다.

평야와 성 팔레트를 사용하고 B1 강변을 기준으로 기준 고도 50m, 팔레트 원거리 2,200m, 최대 평가 거리 4,500m를 초기값으로 정했다. 씬 전역에 하나의 프로필이 적용된다. 기존 수역 Resolve가 공기 구간을 합성하고 Legacy 굴절용 추가 컬러 복사는 비활성 상태다. 저장 전후 씬을 비교해 안개 설정 외의 기존 작업이 보존된 것을 확인했다.

[D3D11 고정 카메라 비교와 사용자 확인 항목](Validation.md#riverbasin4km-고정-카메라)

## RiverBasin4km 야간 원경

> 설산이기는 한데, 멀리 보이는 설산이 버그처럼 보여서 수정이 필요해보여.

**RB-FOG-01 · S3 · 사용자 테스트 대기.** 호수 마을 시작점 (X 2317.4, Z 958.8)에서 밤에 북쪽을 볼 때 산맥이 큰 흰 면으로 보인다. Editor Play의 고정 구도에서 재현했다. 제보 시 저장 슬롯·입력 장치·무기와 이전 정상 시점은 미확인이다.

2026-11-28 호수 마을 시작점에서 23시의 밝은 설산 원경을 재현했다. 낮 팔레트의 밝은 산란광이 먼 지형에 덮이는 현상이었다. 게임 시계를 [4km 안개 프로필](../../../Assets/10.Datas/Environment/ToonFog/Fog_RiverBasin4km.asset)의 산란광 곡선에 연결했다. 낮 배율은 1, 밤 배율은 0.025다. 05:10~06:45와 17:45~18:50에 두 밝기를 부드럽게 연결한다.

Editor Play의 같은 카메라에서 원래 화면과 임시 팔레트 비교를 촬영했다. 야간 배율을 적용한 비교에서 능선의 눈과 바위가 구분된다. Unity 컴파일러로 데이터·게임플레이 어셈블리의 소스 컴파일을 확인했고, 저장 곡선의 낮·황혼·밤·자정 경계 값을 Unity에서 검사했다. [수정 전](../river-basin-night-fog-evidence/night-before.jpg) · [야간 배율 비교](../river-basin-night-fog-evidence/night-preview.jpg)

Editor Play에서 호수 마을 시작점의 북쪽 능선을 정오·해 질 무렵·23시에 같은 시점으로 본다. 낮에는 기존 원경 색이 보이고 일몰에는 서서히 어두워지며 23시에는 눈과 바위 경계가 구분돼야 한다. 확인 결과는 `RB-FOG-01 / 통과·실패·미수행 / 시각과 화면`으로 남긴다.

Editor에서 진행 중인 다른 테스트가 끝난 뒤 정상 컴파일·프로필 재로드와 새 코드 경로를 확인해야 한다. Player·Addressables 빌드는 미수행이다.

## RiverBasin4km 주간 설산 원경

**RB-FOG-02 · S3 · 구현 반영 · 사용자 테스트 대기.** 호수 마을 우물 앞에서 북쪽을 볼 때 주간에도 눈과 암벽이 흰 면으로 뭉개진다는 제보다. Editor Play의 시작 위치에서 정오에 재현했다. 제보 당시의 저장 슬롯, 입력 장치와 회귀 시점은 미확인이다.

2026-12-05 Editor Play에서 카메라 원경 한계 4,500m, Built-in Fog 비활성, 4km 전용 툰 안개 적용을 확인했다. [4km 프로필](../../../Assets/10.Datas/Environment/ToonFog/Fog_RiverBasin4km.asset)의 밝은 원거리 팔레트를 낮은 명도의 청회색으로 조정하고 거리 밀도를 0.00055에서 0.0003, 최대 불투명도를 0.90에서 0.62로 내렸다. 거리 안개만 계산하면 3,000m에서 불투명도가 약 81%에서 59%로 내려간다. 높이 안개와 야간 산란광 곡선은 기존값을 사용한다.

변경 프로필이 Editor Play에 로드됐음을 확인했다. 호수 마을에서 변경 후 촬영한 오전 화면에서 눈과 암벽의 명암이 드러난다. 전후 화면은 게임 시각과 카메라 각도가 조금 다르다. 조회한 구간의 새 오류는 0건이다. [변경 전 정오](../river-basin-night-fog-evidence/day-play-before.jpg) · [변경 후 오전](../river-basin-night-fog-evidence/day-play-after.jpg)

**RB-FOG-02 재확인.** Editor Play의 RiverBasin4km 호수 마을 시작점에서 우물 너머 북쪽 능선을 흐린 낮에 본다. 봉우리의 적설과 암벽이 서로 구분되고, 마을에서 산기슭까지 거리감이 이어지는지 확인한다. 같은 위치에서 23시에도 능선이 하얗게 뜨는지 확인한다. 화면 품질은 사용자 테스트 대기이며 Player·Addressables 빌드는 미수행이다.
