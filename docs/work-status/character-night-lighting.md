# 플레이어 야간 조명

## 현재 상태

**2026-12-31 · Tripo 출전 9인 안구 조명 분리 · 사용자 승인** · [안구 재질별 처리](character-night-materials.md#tripo-출전-9인의-안구)

홍채와 흰자는 월드 조명과 저조도 보정을 받지 않는다. 9명의 정면·사선에서 세 조명 간 안구 내부 RGB 차이는 0이었다. 강 유역에서 월영의 낮·밤을 확인했다. 눈 렌더러 17개 모두 카메라 가림과 복원을 통과했다. 별도 문제로 은설의 화살촉이 숨지 않았다.

## 2026-12-27 야간 조명 기록

2026-12-27. [갤러리](../../output/CharacterNightLighting/index.html)에서 8명의 원화, 동일 조건 143쌍, 추가 강한 역광 1장과 영상 8편을 본다. **최종 미술 품질은 사용자 테스트 대기**다. [원화 분석](character-night-references.md) · [월드와 URP 조사](character-night-environment.md) · [재질 연결과 DX11 정적 연산량](character-night-materials.md) · [앞선 피부 작업](player-skin.md).

### 무엇이 바뀌었나

- 기존 피부는 선형광 RGB를 그대로 곱하고 암부에서 채널별 하한에 수렴했다. 얼굴 명암과 접촉 그림자의 크기까지 주광 휘도에 비례했다. 새벽 05시의 실측 주광은 약 (0.03, 0.02, 0.01)이었고, 이때 달의 실제 강도는 0.430이었다. 같은 인물도 22시 50분 주광이 (0.15, 0.20, 0.39)인 달로 넘어가면 강한 청색을 받았다. 근접하면 기존 카메라 스폿의 기여가 더 커졌다. 봄 저고리는 최소광 0.74와 무조명 비율 0.31로 그늘에서도 상대적으로 밝았다.
- [월드 조명 제어기](../../Assets/02.Scripts/Gameplay/World/WorldLightingController.cs)는 기존 광원 적용 직후 켜진 해·달의 선형색과 강도로 대표 방향과 광량을 한 번 산출한다. 반대 방향이 상쇄될 때 위쪽을 거쳐 부드럽게 연결한다. 월드 바인딩 시 [설정](../../Assets/10.Datas/Resources/PlayerLightingSettings.asset)을 읽고, 전역 벡터 3개로 공유하며 소유권 해제 시 초기화한다. 새 광원, 카메라, 별도 시간 진행, 프레임별 재질 생성이 없다. RenderSettings.sun, Volume, 그림자 소유권, 카메라 노출 및 전역 환경광은 유지했다.
- [PlayerLowLight](../../Assets/06.Shaders/PlayerLowLight.hlsl)는 대표 광량과 주광 중 큰 값에 표면 SH 휘도의 1/4을 더해 보정량을 연속 계산한다. 과도한 적·청 편차가 있는 강한 유색광에도 일부 적용한다. 프로필이 없는 프리뷰에서는 보정량이 0이다. 같은 휘도의 중성광과 원래 광색을 섞고 어두운 머리의 빛 받는 가장자리에는 차가운 반사를 준다. 안구는 원래 안료의 명도와 반사점을 사용한다.
- [피부](../../Assets/06.Shaders/PlayerSkinLighting.hlsl)는 Forward+ 추가 방향광의 일부를 주광과 합산하고 그 비율만큼 추가광 경로에서 뺀다. 두 그림자는 광량 가중 평균으로 연결한다. 낮의 기존 계산과 반구 확산광·따뜻한 반사광을 섞는다. 저조도에서 방향 명암의 감쇠를 완화하고 거리장과 접촉 가림의 중첩을 줄였다. 점·스폿광은 최대 채널에 맞춰 압축하고 따뜻한 광색은 일부 되돌린다. 턱 아래는 얼굴과 같은 광색을 쓴다.
- [투영 얼굴](../../Assets/06.Shaders/PlayerSkinPortrait.hlsl)의 앞머리 겹그림자, 홍채 하단과 반사점, 턱 경계 폭을 조정했다. 기존 PlayerSkin.shader의 4개 패스, PlayerSkinRest.hlsl의 거리장, 블렌드셰이프와 피부 부모·자식 재질은 그대로다. 머리와 눈은 Illustration, Porcelain, Silk, Silk Shadow, CharacterSilkInk, Organza, MukhwaEye, Geumhwi Skin·Brocade에 연결했다. CharacterToon은 기본 비활성이고 월령 9개 재질에서만 켰다. lilToon 구매 코드는 유지했고 봄·설화의 7개 재질만 최소광을 조정했다. 단홍과 설화의 밝은 안구에는 추가 반사를 얹지 않았다. 금휘의 전용 셰이더 및 일부 모델 재질은 로컬 Git 추적 밖이다.
- 실제 [주소 로드 결과](../../output/CharacterNightLighting/addresses.txt)는 Player/Model 8개, 공용 피부 29슬롯이다. 설화는 작업 중 별도 세션에서 스폰 주소가 추가되어 최신 프리팹으로 검증했다. ActorLineup 연결은 프리팹·재질 GUID로 확인했다. 해당 씬에서 별도 Play는 하지 않았다.

### 조정과 신규 인물

[PlayerLightingSettingsSO](../../Assets/02.Scripts/Gameplay/World/PlayerLightingSettingsSO.cs)의 값은 공통이다. 개별 피부색은 [부모 재질](../../Assets/10.Datas/Player/Skin)에서 관리한다.

| Inspector | 적용값 | 권장 시작 범위 | 기준 |
|---|---:|---:|---|
| 저조도 시작 휘도 | 0.78 | 0.70~0.85 | 높이면 더 밝은 곳부터 적용 |
| 휘도 전환 폭 | 0.52 | 0.40~0.60 | 시작 휘도 아래의 보간 폭 |
| 확산 보조광 | 0.105 | 0.08~0.14 | 가까운 얼굴과 전신을 동시에 확인 |
| 고유색 보존 | 0.8 | 0.70~0.87 | 노을과 등불의 온기가 남는지 확인 |
| 따뜻한 반사광 | 0.07 | 0.04~0.09 | 턱과 목 아래의 붉은 기 |
| 야간 음영 강도 | 0.92 | 0.8~1 | 코·턱 명암과 거리장 |
| 홍채 반사 | 0.16 | 0.08~0.18 | 투영 채색 등 기존 경로에 적용한다. Tripo 출전 9인의 독립 안구에는 적용하지 않는다. |
| 모발 반사 | 0.058 | 0.03~0.07 | 검은 머리의 윤곽과 흰 머리의 보존 |

신규 인물은 [피부 저작 절차](player-skin.md)의 원본 중간색과 UV 형식에 맞춰 부모 재질 및 부위별 Variant를 만든다. 기존 전용 헤어·눈이면 해당 형식과 원래 마스크를 사용한다. CharacterToon은 재질의 플레이어 저조도 반응을 천·모발·눈에 맞춰 선택하고 공용 오브젝트에는 끈다. lilToon은 하한과 무조명 비율을 함께 확인한다. 모델 주소와 라인업의 실제 재질을 대조한 뒤 12시 30분, 18시 10분, 22시 50분 정면과 상반신을 검사한다.

### 촬영과 결과

[촬영 도구](../../Tools/CharacterNightLighting/Capture.csx)를 격리 Play에서 사용했다. [이전 기록](../../output/CharacterNightLighting/before/measure.txt)과 [최종 기록](../../output/CharacterNightLighting/after/measure.txt)의 143쌍은 기록된 위치·시간·광원·안개 수치가 일치한다. 이전 로그의 back은 사선광으로 확인되어 사진을 strong으로 정정했다. 실제 뒤에서 받는 강한 역광 back은 개편 후에만 있다.

- RiverBasin4km의 Camera.main, FOV 22°, Linear, Trilight, 후처리 꺼짐. 시간별 날씨를 재평가하고 구름 위치를 고정했다. 2560×3840 JPEG이며 내부 3D 해상도는 월드 렌더 배율의 영향을 받는다. 별도 보정은 없다. 8개 스폰 모델을 복제해 Humanoid_Relaxed_Idle 0.5초로 고정했고 정지 비교에서 무기 등 눈 이외의 비스킨 렌더러를 숨겼다. 원래 갤러리의 정확한 카메라 좌표를 모두 복원할 수 없어 같은 마을에서 새 기준을 촬영했다.
- 야외 (2315.4, 36.04, 958.8), LakeHouse_13_01 실내 (2287, 36.54, 968). 05:00, 08:00, 12:30, 12:40 실내, 18:10, 19:30, 22:50, 00:00, 03:00과 야간 실내는 전원 정면이다. 22:50 정면·양 사선·측면·눈·목·상반신·전신도 전원이다. 건물 처마와 나무 아래는 봄만 위치를 옮겼다. 그림자 맵의 픽셀별 차폐율은 분리 계측하지 않았다. 봄의 실내와 야외 야간 볼 중앙값은 동일했다. 등불·전투광은 점광원, 안개는 밀도 조정, 암실은 해·달과 카메라 스폿을 끄고 기존 간접광을 유지한 통제 조건이다. 실내 출입 동선을 직접 따라간 시험은 아니다.
- 첫 촬영은 보조광 0.25로 낮과 밤의 차이가 작았다. 0.092로 다시 확인한 뒤 0.105로 조정했고 코·볼의 방향 명암과 혈색, 턱 반그림자 폭을 보완했다. [얼굴 영역 측정](../../output/CharacterNightLighting/metrics.csv)은 [인물별 고정 영역](../../Tools/CharacterNightLighting/metrics.py)의 JPEG sRGB 중앙값이다. 휘도는 역변환한 선형 Y, 대비는 5·95백분위의 차를 합으로 나눈 값이다. 전체 얼굴의 정밀 분할은 아니다.

| 22:50 | RGB 전 → 후 | 선형 Y 전 → 후 | 대비 % 전 → 후 |
|---|---|---:|---:|
| 봄 | 135 130 163 → 171 141 139 | .239 → .296 | 7.39 → 10.91 |
| 단홍 | 142 120 126 → 176 129 106 | .208 → .259 | 8.13 → 10.91 |
| 은설 | 143 140 185 → 179 150 157 | .281 → .336 | 8.43 → 11.69 |
| 청운 | 147 145 184 → 179 150 152 | .299 → .337 | 10.76 → 8.60 |
| 금휘 | 145 145 187 → 181 155 158 | .300 → .357 | 9.36 → 13.04 |
| 묵화 | 134 136 172 → 163 141 141 | .257 → .286 | 10.04 → 10.73 |
| 월령 | 131 132 172 → 167 144 150 | .243 → .304 | 9.24 → 14.57 |
| 설화 | 136 147 205 → 170 160 177 | .303 → .369 | 10.03 → 11.15 |

한낮 8인 모두 영역 중앙 RGB가 동일했다. 봄의 노을 채도는 43.08%에서 28.93%로 감소했다. 최종 정면 측정 영역에서 한 채널이라도 255인 비율은 전부 0%였다. 등불에서 봄은 193 144 136, 전투광에서 176 148 147이었다. 이 결과를 전체 화면이나 모든 이펙트에 일반화할 수 없다.

### 영상과 전환 검증

| 영상 | 조건 |
|---|---|
| [360도](../../output/CharacterNightLighting/rotate.mp4) · [카메라 접근](../../output/CharacterNightLighting/zoom.mp4) | 봄 고정 대기, 3°씩 120프레임과 4.5m → 0.59m 사선 접근 101프레임 |
| [시간 변화](../../output/CharacterNightLighting/time.mp4) | 12:30부터 다음 날 00:30까지 4분 간격 181프레임. 촬영마다 격리 시각을 지정해 하늘을 즉시 재평가했다. 실제 시계의 속도 설정은 바꾸지 않았다. |
| [등불](../../output/CharacterNightLighting/lamp.mp4) · [전투광](../../output/CharacterNightLighting/fx.mp4) | 따뜻한 점광원의 이동 및 차가운 펄스, 각각 90프레임 |
| [청운 TPS](../../output/CharacterNightLighting/live.mp4) | 23시경 가상 패드 약·강 이동, 시점, 공격, 대시, 강공격 12단계 완료. 수평 변위 8.0m. 210프레임 |
| [전투](../../output/CharacterNightLighting/encounter.mp4) · [적 공격](../../output/CharacterNightLighting/reaction.mp4) | 심야 해골 소환 후 공격·회피, 수평 변위 6.4m. 180프레임과 155프레임. 후속 무입력 실행 전후 HP 92 → 61.8. 피격 이벤트와 영상 프레임을 일대일로 기록하지는 않았다. |

봄 영상은 월드 내 촬영용 복제본 1440×2160이다. 청운은 [실제 카메라 기록](../../Tools/CharacterNightLighting/Live.csx) 1920×1080이며 촬영 시 captureDeltaTime을 1/30로 두고 복원했다. 영상은 모두 무음 H.264 30fps이고 [인코딩 도구](../../Tools/CharacterNightLighting/encode.py)로 전편 디코딩을 통과했다. 원본 렌더 성능을 뜻하지 않는다. [갤러리 생성기](../../Tools/CharacterNightLighting/gallery.py)는 현재 사진과 영상을 스캔한다. Chrome 1440×900, 1024×768, 390×844에서 전환, 원화, 원본, 슬라이더와 재생을 확인했다. 모바일 실기기는 미검증이다.

[얼굴 패치 RGB](../../output/CharacterNightLighting/transition-rgb.csv)는 1440×2160 원본의 (634,522)~(795,568) 평균이다. 17:18 → 17:22에 최대 채널 변화 21.31이 관찰됐다. 배경 문에도 그림자가 이동했다. [6초 단위 재측정](../../output/CharacterNightLighting/fine-rgb.csv)은 절반 해상도의 (317,261)~(397,284)이며 17:17, 20:42, 00:46부터 각각 61개 표본이다. 이웃 표본의 최대 채널 차는 각각 6.25, 2.90, 3.86이었다. 주광이 바뀌는 시각의 작은 차이와 건물 그림자를 지날 때의 변화가 남는다. 광원별 디버그 버퍼를 저장하지 않아 그림자만의 기여율은 미확정이다.

### 성능

[측정 본문](../../Tools/CharacterNightLighting/Perf.csx)은 게임 화면과 1920×1080 추가 카메라에 정지 모델 8명을 함께 표시했다. 구간마다 예열 16프레임과 측정 30프레임, Editor 전체 중앙값이다. 시간 전환은 18시부터 8분씩 지정했다. GPU와 CPU는 FrameTimingManager의 양수 표본만 집계했다.

| 항목 | [야간 전](../../output/CharacterNightLighting/before-night.csv) | [야간 후](../../output/CharacterNightLighting/after-night.csv) | [전환 전](../../output/CharacterNightLighting/before-transition.csv) | [전환 후](../../output/CharacterNightLighting/after-transition.csv) |
|---|---:|---:|---:|---:|
| Draw Calls | 13,225 | 13,246 | 13,331 | 13,331 |
| SetPass | 814 | 983 | 837.5 | 997 |
| CPU ms | 42.96 | 43.57 | 46.26 | 45.10 |
| GPU ms | 36.55 | 25.19 | 15.60 | 14.27 |
| GC B/프레임 | 29,045 | 27,757 | 29,293 | 29,268 |
| 보인 모델 / 고유 공유 재질 / 증가 | 8 / 129 / 0 | 8 / 129 / 0 | 8 / 129 / 0 | 8 / 129 / 0 |

- 야간 SetPass +169, 전환 +159.5는 미해결이다. 개편 후 lilToon 및 Hidden/lilToonOutline에서 SRP 조회 코드 1(미초기화)이 나왔다. 전후 다른 Play이며 월드 렌더량도 달랐다. 이후 재측정은 [야간](../../output/CharacterNightLighting/warm-night.csv)·[전환](../../output/CharacterNightLighting/warm-transition.csv) 모두 전체 Draw Calls가 602로 바뀌어 비교에서 제외했다. GPU 시간은 개편 후 전환 중 5,821.9ms 이상치까지 있어 성능 향상 판정에 쓰지 않는다. 할당과 시간의 셰이더 단독 기여, 장기 재질 증가율은 미측정이다.
- Player Skin과 CharacterToon은 전후 SRP 호환 코드 0, 피부 후보 Variant 389 → 389, 신규 키워드와 패스 0이다. Illustration 등 일부 전용 셰이더에는 기존 코드 15가 남는다. Illustration은 공용 ShadowCaster와 UnityPerMaterial 크기가 다르다. 정적 DX11 피부 명령 슬롯은 2469 → 2597(+5.18%), 샘플 명령은 44 → 44다. 빌드와 스트리핑은 실행하지 않았다.

### 사용자 테스트 대기와 잔여 위험

- 봄 옆목, 묵화의 짙은 턱 아래, 단홍의 경계, 청운의 감소한 피부 영역 대비, 설화의 흰색 분리 및 강한 역광의 연보라 기를 직접 확인한다. 실제 연속 실내외 이동, 모든 캐릭터의 전투·피격·눈 깜빡임·립싱크와 모든 날씨 조합은 미검증이다. 출전·밸런스·메시·표정 데이터를 수정하지 않았다.
- 첫 조정 세션에서 공유 재질 수가 서브메시 수보다 많다는 Unity 오류가 있었다. 설화 Snow_Face, Snow_hair, Snow_pin은 각각 1개 서브메시에 2개 재질을 갖는다. 원인 오브젝트를 특정할 로그가 없으므로 기존 외곽선 슬롯을 삭제하지 않았다. 재시작 시도 중 컴파일 대기 상태의 타이틀에서 CompanionActor 참조 오류 집계도 확인했다. 이 시도는 촬영에서 제외했다. 최종 격리 실행의 기준점 이후 오류 0, 경고 35건이었다. ShaderUtil에는 CharacterToon ClipDeathDissolve 초기화 경고가 남는다.
- 초기 확인 시 다른 작업의 프리팹 편집이 열려 있어 그대로 보존했다. 다음 인계 때 닫힌 상태를 확인한 뒤 최종 Play를 진행했다. [Unity PrefabStage 구현](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/SceneManagement/StageManager/PrefabStage/PrefabStage.cs)의 Play 전환부를 참고했다.
