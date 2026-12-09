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

## 지면의 구름 그림자

구현 반영. RiverBasin4km에서 볼륨 구름을 통과하는 태양광을 적분해 방향광 쿠키를 만든다. 하늘과 같은 구름 밀도·군락·바람 좌표를 사용하므로 흐르는 구름을 따라 지형과 쿠키를 지원하는 재질 위로 그늘이 움직인다. 기본 하늘 프로필의 `groundCloudShadowStrength` 기본값은 0.55다. 낮은 태양에서는 감쇠를 부드럽게 줄이며, 씬 렌더링 소유권 해제 때 쿠키와 광원 설정을 복원한다. [환경 렌더링](../../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.Sky.cs) · [하늘 프로필](../../../Assets/02.Scripts/Data/World/SkyProfileSO.cs)

- Unity 6000.3.21f1 컴파일 및 Day Sky 셰이더 검사 통과. RegionalSkyTests, VolumetricCloudTests, SkyWeatherEffectsTests 39건 통과. MCP 테스트 작업 ID는 `782f426f9b1e4f6baeebe16349a59dad`다.
- Direct3D11에서 RiverBasin4km 하늘 재질과 프로필을 사용해 128×128 투과율을 측정했다. 맑음과 투영 경계는 255/255였고 구름이 있는 조건은 118~255/255였다. 바람 오프셋을 바꾸자 8,278픽셀이 10단계 넘게 변했다. 광원 평면에서 투영 중심을 두 축으로 512m 옮겼을 때 겹치는 내부 표본의 차이는 0이었다.
- **SKY-GROUND-01 · 사용자 테스트 대기.** RiverBasin4km의 격리 슬롯에서 Play Mode에 들어가 낮에 지형과 주변 오브젝트를 함께 본다. 구름이 이동할 때 밝은 부분과 그늘이 같은 방향으로 천천히 이동하는지 확인한다. 카메라를 돌리거나 조금 이동했을 때 그림자가 화면과 함께 밀리거나 사각 경계가 보이면 위치·시각·날씨와 영상을 기록한다. 해 질 무렵에 그늘이 부드럽게 옅어지는지 확인한다. 회신 형식은 `SKY-GROUND-01 / 통과·실패·미수행 / 관찰 결과 / 영상·로그`다.
- TPS 화면 품질, 실제 재질별 반응과 프레임 비용, Player·Addressables 빌드는 미수행이다.
