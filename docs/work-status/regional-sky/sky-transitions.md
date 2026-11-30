# 날씨와 낮밤의 하늘 전환

[지역 하늘 설계](../../../Assets/docs/design/world-art/environment/REGIONAL_SKY_ATMOSPHERE_DESIGN.html)

## 반영

- [하늘 렌더링](../../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.Sky.cs)은 날씨 구름량과 먹구름 강도를 지역 프로필과 같은 전환 속도로 보간한다. 경계를 되돌아오면 현재 표시값부터 이어지고, 씬 진입과 순간이동은 목적지 값을 바로 적용한다.
- [DaySky](../../../Assets/06.Shaders/DaySky.shader)는 별이 드러나는 고도 구간에서 [볼륨 구름](../../../Assets/06.Shaders/DaySkyCloudVolume.hlsl)의 태양광과 월광 기여를 교차 보간한다. 같은 군락의 밀도가 바뀌는 동안 광선 표본 간격은 군락의 거리장을 계속 따른다.

## 검증

- 정적 검사에서 변경 파일의 공백 오류가 없음을 확인했다.
- 열린 Unity 6000.3.21f1의 EditMode에서 `RegionalSkyTests`, `SkyWeatherEffectsTests`, `VolumetricCloudTests` 39건이 통과했다. 실패와 건너뜀은 0건이다. 실행 ID는 `824d2de1f24a408cadbdd11b85d6a46b`이다. 강수 경계 왕복과 순간이동을 검사하고, 볼륨 구름 재질의 셰이더 오류도 검사했다.
- 사용자 테스트 대기. RiverBasin4km에서 카메라를 고정한 채 시계를 흘려 새벽·황혼을 관찰한다. 구름의 밝은 면과 윤곽이 이어지는지, 황혼 GPU 프레임 시간에 뚜렷한 증가가 없는지 확인한다.
- 사용자 테스트 대기. 비가 오는 시간에 우천 지역과 눈 또는 모래바람 지역의 경계를 걸어서 왕복한다. 먹구름 색과 파란 틈이 연속적으로 바뀌고 방향을 바꿨을 때 중간 상태부터 이어지는지 확인한다.
