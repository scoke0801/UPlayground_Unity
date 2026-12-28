# 야간 캐릭터 조명 조사 기록

## 현재 상태

RiverBasin4km의 **개편 전** 조명 경로를 로컬 소스와 에셋에서 역산했다. 아래 값은 기본 날씨 시간표의 예상 입력값이다. 실제 촬영의 날씨, 조명, 화면 측정값은 별도 비교 자료를 우선한다.

## 월드에서 얼굴까지

1. [시간](../../Assets/02.Scripts/Manager/GameTimeManager.cs)의 하루 진행률은 월드 시각의 분 단위를 1440으로 나눈 값이다. [WorldLightingManager](../../Assets/02.Scripts/Manager/World/WorldLightingManager.cs)가 맵 진입 시 [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 해와 달을 연결한다. 씬에 지정한 전역 Volume은 비어 있어 활성 전역 Volume을 우선순위로 찾는다.
2. [WorldLightingController](../../Assets/02.Scripts/Gameplay/World/WorldLightingController.cs)는 기본 키 8개를 SmoothStep으로 보간한다. 태양의 X축 회전각은 하루 진행률 × 360° − 90°, 달은 여기에 180°를 더하며 두 광원의 방위각은 30°다. 실제 셰이더가 보는 방향은 각각 `-transform.forward`다. 광량이 0.005를 넘는 동안 각각 켜진다.
3. [날씨 시간표](../../Assets/10.Datas/Environment/TerrainTreePromotion/RiverBasin4km_Weather.json)와 [환경 제어](../../Assets/02.Scripts/Gameplay/World/LivingWorld/EnvironmentController.cs)는 구름과 비구름에 따라 양쪽 강도에 `lerp(1 − 0.25 × 구름, 0.55, 비구름)`을 곱한다. 노출의 가산값은 `lerp(−0.1 × 구름, −0.25, 비구름)`이다. [하늘 프로필](../../Assets/10.Datas/World/Sky/Sky_RiverBasin.asset)의 광량 배수는 1이다. 보조광과 환경광 강도는 이 두 광량 배수의 대상에서 빠진다.
4. [씬 렌더링](../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.cs)은 활성 월드의 렌더 프로필과 하늘을 관리한다. [하늘 처리](../../Assets/02.Scripts/Gameplay/World/SceneEnvironmentRendering.Sky.cs)는 카메라 렌더 시작 때 원반과 구름, 안개, 태양 쿠키를 갱신한다. 이 맵은 구름 위치가 세션별로 달라지며 하늘 상태를 4초 시정수로 보간한다. 정지 상태에서 시간만 바꾸면 하늘은 그 시각의 상태에 도달하지 못할 수 있다. A/B는 같은 하늘 상태에서 찍고, 별도 Play라면 구름 오프셋도 대조해야 한다.
5. URP 17.3.0의 `UniversalRenderPipeline.GetBrightestDirectionalLightIndex`는 보이는 방향광 중 `RenderSettings.sun`을 먼저 선택한다. 해당 광원이 없으면 강도가 가장 큰 방향광을 선택한다. 월드 제어기는 `RenderSettings.sun`을 태양으로 고정하고, 달이 0.08보다 밝고 태양보다 강하면 소프트 그림자 설정만 달로 넘긴다. 약한 태양이 지평선 아래에 있어도 켜져 있으면 얼굴의 방향 기준이 된다.

### 기본값 재계산

| 시각 | 구름 | 태양 | 달 | URP 주광 / 그림자 설정 | 주광 RGB | 환경 배수 | 보조광 | 요청 EV |
|---|---:|---:|---:|---|---|---:|---:|---:|
| 05:00 | 0.421 | 0.071 | 0.430 | 해 / 달 | 0.72·0.54·0.42 | 0.920 | 1.350 | -0.072 |
| 08:00 | 0.631 | 0.733 | 0.015 | 해 / 해 | 1.00·0.78·0.64 | 0.918 | 0.475 | -0.077 |
| 12:30 | 0.624 | 1.049 | 0.000 | 해 / 해 | 1.00·0.98·0.93 | 0.998 | 0.183 | -0.062 |
| 12:40 | 0.606 | 1.050 | 0.000 | 해 / 해 | 1.00·0.98·0.93 | 0.996 | 0.185 | -0.061 |
| 18:10 | 0.100 | 0.654 | 0.130 | 해 / 해 | 1.00·0.71·0.53 | 0.889 | 0.676 | -0.023 |
| 19:30 | 0.100 | 0.286 | 0.313 | 해 / 달 | 0.94·0.49·0.32 | 0.854 | 1.167 | -0.042 |
| 22:50 | 0.100 | 0.000 | 0.570 | 달 / 달 | 0.55·0.62·0.85 | 0.900 | 1.350 | -0.060 |
| 00:00 | 0.100 | 0.000 | 0.585 | 달 / 달 | 0.55·0.62·0.85 | 0.900 | 1.350 | -0.060 |
| 03:00 | 0.243 | 0.045 | 0.496 | 해 / 달 | 0.57·0.48·0.47 | 0.912 | 1.350 | -0.062 |

주광 RGB는 `Light.color`에 쓰는 값으로 강도와 선형화 적용 전이다. 이 9개 시각은 비구름 계수가 0이다. 시각에 맞춰 조명 및 기상 키를 각각 SmoothStep으로 보간했다. `요청 EV`는 Volume 연결 여부와 후처리 상태에 따라 실제 화면에 적용되지 않을 수 있다. 실내 12:40도 동일한 전역 조명 곡선을 따르며 지붕 차폐는 표에 포함하지 않았다.

- 해와 달이 모두 켜지는 구간은 약 00:49~08:32와 17:26~20:45다. 약 00:49~05:54와 19:23~20:45에는 주광과 그림자 지정이 다르다. 그림자 지정은 실제 그림자 샘플을 보장하지 않는다. 약 00:49와 20:45의 태양 활성 전환에서 주광 방향이 뒤집히며, 같은 달빛이라도 주광과 추가광 경로에서 계수가 달라진다. 날씨를 별도로 고정하면 경계도 움직인다.
- 기존 `World Character Fill Light`는 카메라를 따라가는 그림자 없는 스폿 한 개다. 안쪽 32°, 바깥쪽 46°, 범위 28m이며 마스크는 Player, Enemy, Npc, Default다. 22:50 색은 (0.48, 0.54, 0.76), 강도는 1.35다. URP의 거리 감쇠에는 거리 제곱의 역수가 포함된다. 광축 위에서 2m에서 0.5m로 접근하면 이 항만 16배다. 색도와 과도한 고점을 함께 봐야 하는 이유다. [CameraManager](../../Assets/02.Scripts/Camera/CameraManager.cs)는 LateUpdate에 게임 카메라 포즈를 적용하므로 Update에 보조광 위치를 갱신하는 시점과도 차이가 있다. 별도 촬영 카메라에는 같은 보조광이 자동으로 따라가지 않는다.

## 화면과 암부의 해석

- [맵 URP](../../Assets/Settings/RiverBasin4km_RPAsset.asset)와 [PC 렌더러](../../Assets/Settings/PC_Renderer.asset)는 Forward+, HDR, SRP Batcher, 픽셀 단위 주광과 추가광을 쓴다. 두 그림자 맵은 각각 2048이고 주광 그림자 거리는 30m, 캐스케이드는 2개다. Editor에서 렌더러 구성이 같으면 활성 PC 에셋의 품질 일부만 빌린다. MSAA 2×, 렌더 배율 0.75에 `1080 / Screen.height` 상한이 걸린다. 별도 RT 파일의 세로 해상도와 내부 렌더 해상도를 구분한다.
- 씬의 MainCamera 태그는 ‘남쪽 조감 카메라’에 붙고 직렬화된 FOV는 60°다. 게임 카메라가 포즈를 갱신하기 전 값이다. `m_RenderPostProcessing = 0`이다. URP가 참조하는 [SampleSceneProfile](../../Assets/Settings/SampleSceneProfile.asset)에는 Neutral 톤매핑, Bloom 0.25, 비네트 0.2가 있으나 카메라의 후처리가 꺼지면 이 값만으로 화면의 보랏빛을 설명할 수 없다.
- 씬은 Trilight다. 하늘 (0.53, 0.65, 0.76), 수평 (0.41, 0.46, 0.43), 지면 (0.24, 0.26, 0.21)이다. 월드 제어기는 이 모드에서 환경 강도만 쓴다. Flat용 시간별 RGB는 적용하지 않는다. 기존 피부는 `SampleSH(n)`을 읽어 법선별 간접광을 더한다. 실제 SH 계수는 렌더러가 받는 프로브에 따라 달라지므로 환경 배수만으로 픽셀을 추정할 수 없다.
- 기본 Unity Fog는 꺼져 있다. [ToonFog](../../Assets/10.Datas/Environment/ToonFog/Fog_RiverBasin4km.asset)는 별도 렌더러 기능으로 활성화돼 있다. 근거리 보호 8m, 전투 시 12m이고 거리 밀도 0.0003, 높이 밀도 0.0008이다. 야간 산란광은 0.025로 줄어든다. 근접 얼굴과 원경의 대비를 평가할 때 분리해서 본다.
- 선형 색 공간과 선형 광량을 사용한다. [개편 전 피부 경로](../../Assets/06.Shaders/PlayerSkinLighting.hlsl)에서는 봄의 [피부 부모 재질](../../Assets/10.Datas/Player/Skin/Skin_Bom.mat) 기준으로 SH × 0.58과 직접광 × 0.74를 합산한다. 추가광은 감쇠와 랩 확산 후 0.78배로 들어간다. Forward+의 추가 방향광과 국소광은 별도 루프이며 같은 달빛이 항상 중복 합산되는 구조는 아니다. 기존 피부 패스는 `_LIGHT_COOKIES`, `_SCREEN_SPACE_OCCLUSION` 변형을 선언하지 않아 렌더러가 켠 구름 쿠키·SSAO가 그대로 피부에 중복 적용됐다고 보기 어렵다.
- 조명 합산 후 채널별 바운스 하한 쪽으로 92% 보정하고 최댓값 기준으로 압축했다. 이 압축은 푸른 채널이 먼저 높아지면 다른 채널도 비례 축소한다. 주광 휘도는 얼굴 명암 가중치에도 곱해져 약한 주광에서 면 구분이 사라진다. 목은 별도로 위쪽 SH와 턱 색을 사용한다. [봄의 투영 채색](../../Assets/06.Shaders/PlayerSkinPortrait.hlsl)은 앞머리, 눈, 입을 채색한 뒤 조명을 곱하고, [다른 기준 자세 경로](../../Assets/06.Shaders/PlayerSkinRest.hlsl)는 방향별 SDF, 접촉 마스크, 일부 홍채와 입술의 별도 밝기 제한을 쓴다. 따라서 색도와 휘도를 분리하고, 명암과 목 차폐를 함께 점검해야 한다.

## 8명 비교 계측

[Perf.csx](../../Tools/CharacterNightLighting/Perf.csx)는 격리 Play에서 기존 게임 카메라 뒤편의 CharacterPreview 레이어에 여덟 모델을 정지 배치한다. 복제 카메라는 이 레이어만 1920×1080 RT에 그린다. 예열 16프레임 이후 30프레임에 걸쳐 Editor 전체 프레임 비용을 기록한다. 본 게임 카메라, 에디터 및 월드 비용이 포함된다. 플레이어 여덟 명의 전투나 천 시뮬레이션 비용을 대표하지 않는다.

`visible_models`는 활성 렌더러의 가시 신호가 있는 모델 수, `materials_added`는 최초 목록에 없던 여덟 모델의 고유 공유 재질 수다. `-1`은 미수집이다. `main_ns`와 `render_ns`는 스레드 시간, `cpu_us`와 `gpu_us`는 프레임 타이밍이다. `delta_us`는 프레임 간격이다. 첫 표본에는 셰이더명과 `ShaderUtil.GetVariantCount(shader, false)` 및 첫 SubShader의 SRP 호환 코드가 있다. 변형 수는 프로젝트 셰이더 폴더 대상이며 Player 빌드 스트리핑 결과로 해석하지 않는다.
