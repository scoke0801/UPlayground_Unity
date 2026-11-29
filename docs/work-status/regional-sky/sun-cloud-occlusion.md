# 구름의 태양 가림

구현 반영. [지역 하늘 설계](../../../Assets/docs/design/world-art/environment/REGIONAL_SKY_ATMOSPHERE_DESIGN.html)의 태양 원반 합성에 적용했다. 기존 구름 적분의 투과율을 재사용해 조기 종료 시 남던 원반의 잔광을 없앴다. 투과율 제곱으로 중간 밀도에서 원반을 더 부드럽게 감쇠한다. [하늘 셰이더](../../../Assets/06.Shaders/DaySky.shader) · [볼륨 구름 적분](../../../Assets/06.Shaders/DaySkyCloudVolume.hlsl)

## 검증

- 열린 Unity 6000.3.21f1에서 Day Sky를 다시 임포트했다. 지원 상태 정상, 셰이더 오류와 메시지 0건.
- Unity Test Runner의 RegionalSkyTests, VolumetricCloudTests, SkyWeatherEffectsTests 32건 통과, 실패와 건너뜀 0건. MCP 테스트 작업 ID는 `16a58de8f269482da13a2bf038a18081`이다.
- Direct3D11에서 임시 HDR 카메라로 원반을 켜고 끈 중심 픽셀의 선형 밝기 차를 측정했다. 합성 입력 기준 맑음 2.000, 얇은 고층운 1.200, 얇은 볼륨 구름 0.521, 두꺼운 볼륨 구름 0.000, 두꺼운 평면 구름 0.000이었다. 두꺼운 볼륨 구름의 배경·구름 성분은 0.098로 남았다.
- RiverBasinSky 재질과 실제 적운 군락 텍스처를 사용해 바람 오프셋 24개에서 같은 픽셀을 비교했다. 맑은 방향의 원반 성분은 1.880, 중간 감쇠는 5개, 원반 성분이 0.002 미만인 경우는 6개였다. 임시 카메라와 재질은 측정 후 제거했다.

## 사용자 테스트 대기

**SKY-SUN-01**. RiverBasin4km 또는 LakeVillageWorld Play Mode에서 낮의 태양을 실제 TPS 카메라로 바라본다. 맑은 틈에서 구름 가장자리와 두꺼운 중심으로 태양이 차례로 들어가고 다시 나오는 모습을 관찰한다. 얇은 가장자리에서는 원반이 흐려지고 두꺼운 중심에서는 흰 점이 사라져야 한다. 등장과 가림에 깜빡임이 있거나 두꺼운 구름 안에 흰 점이 남으면 화면과 함께 위치·시각·날씨를 기록한다. 낮은 태양에서도 한 번 반복한다.

TPS 연속 화면과 Player·Addressables 빌드는 미수행이다.
