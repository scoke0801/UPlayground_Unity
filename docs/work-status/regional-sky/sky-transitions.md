# 날씨와 낮밤의 하늘 전환

[지역 하늘 설계](../../../Assets/docs/design/world-art/environment/REGIONAL_SKY_ATMOSPHERE_DESIGN.html)

## RiverBasin4km 황혼과 구름 후속

- 원반과 광륜은 월드 태양이 비활성화되는 광량에 닿기 전에 감쇠한다. 황혼에는 [DaySky](../../../Assets/06.Shaders/DaySky.shader)가 태양 고도와 방향에 따라 따뜻한 지평선 띠, 보라빛 상층, 구름에 남는 빛을 더한다. 강수 시 색 번짐을 줄인다.
- [볼륨 구름](../../../Assets/06.Shaders/DaySkyCloudVolume.hlsl)은 태양이 지평선에 닿을 때 차폐 방향의 영향을 확산광으로 넘기고 반대쪽 광원에 서서히 되돌린다. 조명 차폐 계산은 밀도 표본당 한 번이다. 시간대 경계에서도 같은 누적 세계 시각으로 구름 위치를 평가한다.
- [4km 하늘 프로필](../../../Assets/10.Datas/World/Sky/Sky_RiverBasin.asset)에 황혼 팔레트와 형태 변화 속도 0.0014를 설정했다. 기존 세션별 시작 배치와 누적 바람 이동에 적운의 침식 변화와 고층운의 별도 변화 속도를 더했다. 프로필은 기존 Git 제외 경로에 있다.

### 확인 결과

- 열린 Unity EditMode에서 `RegionalSkyTests`, `SkyWeatherEffectsTests`, `VolumetricCloudTests` 39/39 통과. 첫 실행은 초기화 제한 시간 내 시작하지 못했다. 초기화 제한 시간을 늘려 재실행한 결과의 ID는 `a5d98d43cb374d2ab49ea1e6ac96faa7`이다.
- 저장 씬에서 4km 프로필, DaySky_Clear 재질, 세션별 구름 배치 설정을 대조했다. 열린 Unity에서 프로필의 새 필드와 셰이더 지원 여부를 읽었고 렌더 후 셰이더 오류·경고는 0건이었다.
- Unity 프리뷰 씬에서 DaySky_Clear 재질로 [낮](../../../output/RegionalSky/RiverBasinTwilight/day.png), [황혼](../../../output/RegionalSky/RiverBasinTwilight/twilight.png), [밤](../../../output/RegionalSky/RiverBasinTwilight/night.png)을 렌더했다. 세계 시각과 카메라를 고정한 채 태양 방향의 고도 성분만 +0.001에서 -0.001로 바꾼 [직전](../../../output/RegionalSky/RiverBasinTwilight/before-horizon.png)·[직후](../../../output/RegionalSky/RiverBasinTwilight/after-horizon.png) 비교에서 RGB 채널 평균 차이는 255단계 기준 0.18 이하였다. 어느 한 채널이라도 8단계를 넘긴 픽셀은 129,600개 중 8개였다. 이 비교는 지평선에서 구름 조명이 교대하는 구간을 확인한 것이다.

### 사용자 테스트 대기

RiverBasin4km Editor Play에서 별도 저장 없이 야외의 트인 지평선을 본다. 개발 치트의 시간 탭에서 시작 시각을 잡은 뒤 탭을 닫고 같은 방향을 유지한다.

| 항목 | 절차와 기대 결과 |
| --- | --- |
| RB-SKY-01 | 해 방향을 향해 해 뜨기·지기 직전부터 시계를 연속 진행한다. 해가 사라지기 전후로 하늘 밝기와 색이 이어지고, 주황빛 지평선 위로 보라빛이 잠시 남는다. 육안으로 보이는 밝기 점프나 특정 시점의 프레임 멈춤은 실패다. |
| RB-SKY-02 | 큰 적운 한 덩어리를 정해 같은 전환을 관찰한다. 윤곽이 갑자기 사라지거나 이동하지 않고 밝은 면과 그늘이 이어져야 한다. |
| RB-SKY-03 | 맑은 낮 x1에서 지형 능선을 기준으로 1분 관찰한 뒤 x60으로 비교한다. 구름이 천천히 이동하고 가장자리가 조금씩 변해야 한다. 시계를 정지하면 구름도 멈추고 같은 저장에서 Play를 다시 시작하면 시작 배치가 달라야 한다. |
| RB-SKY-04 | 저녁 19시부터 22시까지 시계를 연속 진행한다. 주황빛이 사라진 뒤에도 지평선과 구름 윤곽이 푸른빛 속에 잠시 읽히고, 밤이 깊어지면서 서서히 어두워져야 한다. |

결과는 `항목 ID / 통과·실패·미수행 / HUD 시각·배속과 실제 증상 / 화면 또는 로그`로 기록한다.

### 황혼에서 밤으로 넘어갈 때의 밝기

황혼 산란이 사라질 때 팔레트도 심야 색에 도달해 지평선과 구름의 대비가 크게 줄었다. 4km 하늘 프로필의 새벽·저녁 중간 키에 푸른 색을 남겼다. 약 20시 10분에도 구름 윤곽이 읽히고 약 21시 36분에 기존 심야 색에 도달한다. 같은 Unity 고정 카메라로 밝기 변화를 확인했다. [20시 10분 전](../../../output/RegionalSky/RiverBasinTwilight/night.png) · [20시 10분 후](../../../output/RegionalSky/RiverBasinBlueHour/night.png) · [21시](../../../output/RegionalSky/RiverBasinBlueHour/2100.png) · [22시](../../../output/RegionalSky/RiverBasinBlueHour/2200.png) · [황혼](../../../output/RegionalSky/RiverBasinBlueHour/twilight.png)

## 이전 반영

- [하늘 렌더링](../../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.Sky.cs)은 날씨 구름량과 먹구름 강도를 지역 프로필과 같은 전환 속도로 보간한다. 경계를 되돌아오면 현재 표시값부터 이어지고, 씬 진입과 순간이동은 목적지 값을 바로 적용한다.
- [DaySky](../../../Assets/06.Shaders/DaySky.shader)는 별이 드러나는 고도 구간에서 [볼륨 구름](../../../Assets/06.Shaders/DaySkyCloudVolume.hlsl)의 태양광과 월광 기여를 교차 보간한다. 같은 군락의 밀도가 바뀌는 동안 광선 표본 간격은 군락의 거리장을 계속 따른다.

## 이전 검증

- 정적 검사에서 변경 파일의 공백 오류가 없음을 확인했다.
- 열린 Unity 6000.3.21f1의 EditMode에서 `RegionalSkyTests`, `SkyWeatherEffectsTests`, `VolumetricCloudTests` 39건이 통과했다. 실패와 건너뜀은 0건이다. 실행 ID는 `824d2de1f24a408cadbdd11b85d6a46b`이다. 강수 경계 왕복과 순간이동을 검사하고, 볼륨 구름 재질의 셰이더 오류도 검사했다.
- 사용자 테스트 대기. RiverBasin4km에서 카메라를 고정한 채 시계를 흘려 새벽·황혼을 관찰한다. 구름의 밝은 면과 윤곽이 이어지는지, 황혼 GPU 프레임 시간에 뚜렷한 증가가 없는지 확인한다.
- 사용자 테스트 대기. 비가 오는 시간에 우천 지역과 눈 또는 모래바람 지역의 경계를 걸어서 왕복한다. 먹구름 색과 파란 틈이 연속적으로 바뀌고 방향을 바꿨을 때 중간 상태부터 이어지는지 확인한다.
