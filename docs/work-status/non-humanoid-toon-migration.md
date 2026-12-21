# Non Humanoid lilToon 전환

기준일: 2026-11-13. 판정: **일반28개 + Stone Black/Normal2개 반영. Dryad 유지. Inferno는 표현 보존 예외로 원본 Graph 유지. 자동/API 검사와 정지 화면 확인 완료, 실제 플레이·최종 미술은 사용자 테스트 대기.**

[분야 위키](../wiki/world-art.md) · [최초 검토와 32개 목록](non-humanoid-toon-shader-review.md) · [검증 지침](../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md)

## 전체 액터 디졸브 색상 보존

[수정 후 비교 영상](evidence/actor-dissolve-recheck.mp4) · [프레임별 측정](evidence/actor-dissolve-frames.csv) · [수정 전 영상](evidence/actor-dissolve-preview.mp4)

**최종 인수 보류**. 원본의 색·광택·발광과 형상이 전환 순간에 유지되고, 중간에도 경계 밖의 탈색·장비 잔류·윤곽선 이상·관통 등 다른 아트 결함이 없어야 통과다. 끝에 모델이 사라지는 것만으로 통과시키지 않는다. 기본 자세에서 동시에 장비 여러 개가 노출되는 화린은 실제 플레이에서 장비 선택과 손 정렬을 따로 확인한다.

- [컨트롤러](../../Assets/02.Scripts/GameActor/Component/Common/DissolveController.cs)가 원본 재질을 복제하고 [URP Lit](../../Assets/Resources/Rendering/ActorLitDissolve.shader), [돌·용암](../../Assets/Resources/Rendering/ActorStoneDissolve.shadergraph), [소품](../../Assets/Resources/Rendering/ActorPropDissolve.shadergraph)용 변형에 연결한다. [모래](../../Assets/06.Shaders/Environment/SandwormDisturbedSand.shader)도 [같은 절단 함수](../../Assets/Resources/Rendering/ActorSurfaceClip.hlsl)를 쓴다. 원본 패키지와 구매 그래프는 유지했다. 원본이 갱신되면 변형과 대조한다.
- lilToon은 스킨 메시의 루트 본과 일반 메시의 렌더 행렬로 절단면과 경계 폭을 변환한다. Multi는 기존 셰이더를 유지하고 [키워드 보존 재질](../../Assets/Resources/Rendering/LilToonMultiDissolveKeepAlive.mat)을 추가했다. 혼합 모델은 외곽선이 바뀌지 않도록 초기화 때 속성 블록을 준비한다. 군집 배칭 비용은 측정 대기다.
- 동일 시점과 조명의 Unity 격리 프리뷰에서 기본 자세를 렌더링했다. 원본 및 진행도 0~100%까지 90등분한 91장씩 총 828장을 측정했다. 480×360 무손실 캡처의 원본 배경과 채널 차이가 8을 넘는 픽셀을 대상으로 평균 RGB 절대 차이를 계산했다. CSV의 step -1은 원본이며 changed_overlap은 양쪽에 남은 영역에서 한 채널이라도 25를 초과해 달라진 픽셀 수다. 발광 경계와 시간에 따라 움직이는 광택도 포함된다.
- 비교 영상은 원본·수정 전·수정 후 순이다. 준비 경로와 진행도 함수를 직접 구동했으며 실제 전투 사망 코루틴·TPS 카메라·움직이는 렉돌·재소환은 미확인이다. Player 빌드는 실행하지 않았다.
- 중간 검증에서 혼합 재질 외곽선과 눈·도구 일부가 달라졌다. 초기 속성 블록을 준비하고 불투명 표면의 알파를 유지하며, 마스크가 없을 때 노이즈를 껐다. 최종 캡처에서 화린·MonsterHonoka·NPC 준·검 스켈레톤의 원본과 진행도 0은 모든 RGB 픽셀이 일치했다.

| 영상 시작 | 대상 | 시작 차이 수정 전 → 후 (0~255) | 격리 프리뷰 재검증 |
|---|---|---:|---|
| 00:00 | 미믹 | 15.80 → 0.00 | 앞면과 잠금장치 유지 |
| 00:05 | 용암 골렘 | 28.90 → 0.01 | 붉은 균열 발광 유지 |
| 00:10 | NPC 준 | 0.00 → 0.00 | 중간 구간의 전신 백화 해소. 발광은 절단 경계에 남음 |
| 00:15 | 거대 달팽이 | 4.74 → 0.02 | 껍데기와 몸체 명암 유지 |
| 00:20 | MonsterHonoka | 9.91 → 0.00 | 도끼의 금속색과 눈 주변 색 유지 |
| 00:25 | 플레이어 화린 | 8.13 → 0.00 | 도구의 갑작스러운 소실과 시작 시 윤곽 변화 해소 |
| 00:30 | 검 스켈레톤 | 0.00 → 0.00 | 중간에 검만 남는 현상 해소 |
| 00:35 | 슬라임 | 0.19 → 0.20 | 시간에 따른 젤 광택 변화 |
| 00:40 | 달나방 | 0.00 → 0.00 | 날개와 갑옷 색 유지 |

최종 프레임에서 9종 모두 배경과 구분되는 픽셀이 없다. 별도로 MonsterBokusei, NPC_Citadel_Dam, Sandworm을 원본과 진행 7단계에서 표본 확인했다. Actor 모듈 컴파일 오류 0건, 경고 2건. Unity에서 추가 변형 3개의 셰이더 오류는 없으나 Lit 모션 벡터 패스의 패키지 include에서 pragma 무시 경고 4종이 남는다. 빌드 시 변형 보존과 모션 벡터는 미검증이다.

[수정 전 Unity 조회 목록](evidence/actor-dissolve.csv)은 [ActorDatabase](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset)의 534개 항목(프리팹 519개)과 플레이어 모델 주소 13개를 담는다. 몬스터 196, NPC 336, 플레이어 루트 1, 펫 1이다. 비활성 자식까지 포함하고 파티클과 VFX 렌더러는 제외했다. 플레이어 루트에는 모델이 없고 펫은 전투 시각 효과를 생성하지 않는다. DB 412개 항목과 플레이어 모델 6개에 URP/Lit이 있다. 재질 포함 여부로 실제 사망 연출 실행 여부를 판단할 수는 없다.

- [DissolveController](../../Assets/02.Scripts/GameActor/Component/Common/DissolveController.cs)는 지원 슬롯에서 원본 표면을 유지한다. 혼합 재질인 거대 달팽이도 같은 진행도를 공유한다. [CharacterToon](../../Assets/06.Shaders/CharacterToon.shader) 기본값과 명시적으로 비활성이던 재질 6개를 켰다. 변경 전 27개 DB 항목 중 8개가 비활성이었다.
- [공용 그래프](../../Assets/11.Material/ShaderGraph/DissolveShader.shadergraph)는 기본색과 텍스처를 곱한다. 원본의 UV 배율과 오프셋을 전달한다. lilToon 투명·컷아웃은 명시적 변환 규칙이 없으면 기존 셰이더와 블렌딩을 유지한다. 공용 경로에서 원본 전용 조명과 복합 발광까지 재현하지는 않는다.
- 자동 검사에서 Actor 모듈 컴파일 오류 0건, 경고 2건. 그래프 객체 107개와 연결 20개의 참조, 기본색 곱셈 입력을 확인했다.
- Unity에서 기존 Actor 어셈블리 설정 재임포트 후 변경 메서드 로드와 두 셰이더 오류 없음을 확인했다. 임시 URP/Lit 재질을 공용 재질로 변환해 색·텍스처·UV 배율·오프셋 4개 값이 일치했다. 전체 재조회가 시간 초과되어 최초 조사에서 CharacterToon을 사용한 27개 항목을 다시 조회했다. 27개 활성, 비활성 슬롯 0개다.
- **사용자 테스트 대기**. TPS에서 슬라임·거대 달팽이·인간형 무기·용암 골렘의 처치 직전과 소멸 첫 프레임을 비교한다. NPC 대역의 등장과 퇴장, 플레이어 교대 잔상과 무기 재장착도 확인한다. 경계 밖의 탈색, 불투명해진 머리카락, 사라지지 않는 장비와 그림자, 다음 등장에 남는 절단이 실패 조건이다. 군집 비용과 특수 재질의 시각 차이는 미확인이다.

## 이전 몬스터 머터리얼과 사망 디졸브 조회

2026-12-07에 Unity AssetDatabase로 `Assets/03.Prefabs/Actor/Monster`의 MonsterActor 프리팹을 로드해 MeshRenderer와 SkinnedMeshRenderer의 머터리얼을 조회했다. 비활성 장비와 보조 렌더러도 포함했다.

- Plant 계열, Griffin, Spider, Lich, Skeleton, Ent, 그루터기 트렌트, 일반·Black·Normal Golem 등은 lilToon 계열이다. Dryad는 lilToonMulti다. 인간형 상당수의 몸체도 lilToon이며 창병, 화린, 리안, 리리 등의 일부 무기는 URP/Lit이다.
- 슬라임은 CharacterToon이고 거대 달팽이는 CharacterToon과 URP/Lit이 섞여 있다. 현재 [CharacterToon 셰이더](../../Assets/06.Shaders/CharacterToon.shader)에는 사망 디졸브 입력이 없다. Mimic과 Sandworm 몸체는 URP/Lit이고 Inferno Golem은 전용 Shader Graph를 사용한다.
- 월드 데이터에서 MonsterActor 스크립트를 직접 참조하는 별도 프리팹 32개도 Unity로 조회했다. LakeWorld 31개 중 29개는 URP/Lit이고 골렘 2개는 Stone Golem Shader Graph를 사용한다. 같은 그래프를 Monster_Lucia도 사용한다. 여기서 조회한 것은 저장된 프리팹의 재질이며 씬별 실제 스폰 연결은 별도 확인 범위다.
- [MonsterActor의 사망 잔존 정리](../../Assets/02.Scripts/GameActor/Object/Monster/MonsterActor.cs#L1149)는 [DissolveController](../../Assets/02.Scripts/GameActor/Component/Common/DissolveController.cs#L415)를 호출한다. lilToon 디졸브 프로퍼티가 있는 슬롯은 원본 재질 복제본을 만들고, 기본 설정으로 Cutout 변환을 시도한다. 나머지 대상 슬롯은 공용 디졸브 재질의 복제본을 사용한다. 양쪽 모두 연출 시 렌더러 슬롯에 재할당한다.
- 슬롯을 그대로 유지하려면 현재 변형에서 디졸브가 실제로 컴파일된 Cutout 또는 Transparent 재질에 한해 슬롯별 MaterialPropertyBlock으로 값을 구동할 수 있다. 설치된 lilToon의 Forward와 그림자·깊이 패스는 Opaque 변형에서 디졸브 분기를 제외한다. `_DissolveParams`가 있어도 Opaque에는 셰이더 쪽 변경 또는 Cutout 설정이 필요하다.

Unity 에셋 조회와 코드·셰이더 대조를 수행했다. 진행 중이던 Play 세션에서 처치 재현과 화면 확인은 미수행이다.

### 머터리얼 교체 없는 사망 디졸브 검토

사용자는 디졸브를 시작하며 머터리얼이 바뀌는 프레임에 외형이 깨진다고 보고했다. 공용 디졸브 재질 경로는 원본의 색상 텍스처 위주로 복사하고, lilToon 경로는 Cutout으로 바꾸며 셰이더·큐·알파 임계값·블렌딩·깊이 쓰기가 달라질 수 있다. 전환 순간의 구체 원인은 실제 프레임 비교로 확인해야 한다.

권장안은 원본 표면의 툰 조명 위에 디졸브 경계색을 합성하고, 표면에 고정된 노이즈로 이미 사라진 픽셀을 잘라내는 방식이다. 진행도 0에서는 기존 픽셀과 그림자를 그대로 그리며, 진행도는 액터마다 독립적으로 전달한다. [CharacterToon](../../Assets/06.Shaders/CharacterToon.shader)의 Forward·DepthOnly·DepthNormalsOnly·ShadowCaster에서 같은 절단 함수를 공유한다. 화면 좌표를 쓰는 카메라 가시도와는 입력을 분리하고, 외곽선이 있는 셰이더는 외곽선에도 절단을 연결한다. 장비와 여러 렌더러에 걸친 메시가 같은 방향으로 사라지려면 액터 기준 좌표를 공유한다.

별도 오버레이 패스는 빛과 입자를 얹는 데 사용할 수 있다. 원본 표면을 픽셀 단위로 없애려면 원본 렌더 패스의 절단이나 별도의 마스크 합성이 필요하다. lilToon의 기존 Cutout·Transparent 재질에서 같은 방식으로 값을 구동하는 경로는 외형 차이가 큰 인간형의 이행에 사용할 수 있다. Opaque 재질은 현재 변형으로 구동할 수 없어 사전 변환과 평상시 외형 비교가 필요하다.

일반 몬스터의 공통 셰이더 후보는 CharacterToon이다. 식물·스켈레톤·거미·일반 골렘의 몸체와 장비부터 검토하고, 실제 스폰이 참조하는 프리팹까지 함께 대조한다. 눈·머리·투명 의상의 미술 의존도가 높은 인간형 lilToon과 Inferno 용암은 기존 표현을 우선한다. 슬라임은 이미 CharacterToon의 젤 표현을 사용하므로 해당 표현을 보존하며 같은 디졸브 입력을 쓸 수 있는지 확인한다. 거대 달팽이는 젖은 부위와 혼합 재질의 표현을 별도로 비교한다.

### Plant V1·일반 골렘 시범 적용

`Plant_1`과 `Golem_Normal` 액터 정의가 가리키는 두 프리팹에 CharacterToon 전용 재질을 연결했다. 노멀·금속성·거칠기·공동 음영·발광 맵을 원본 대응 재질에서 이관했다. 별도 월드 프리팹으로 복제된 재질과 다른 몬스터는 적용 범위 밖이다. 두 프리팹 경로는 저장소의 기존 Git 무시 규칙에 해당해 로컬에서 수정했다.

[CharacterToon](../../Assets/06.Shaders/CharacterToon.shader)의 색상·깊이·깊이 노멀·그림자 패스에 공통 절단 함수를 추가했다. 해당 재질을 명시적으로 활성화한 몬스터는 [DissolveController](../../Assets/02.Scripts/GameActor/Component/Common/DissolveController.cs)에서 사망 중 머터리얼 슬롯을 유지한다. 시작 프레임의 SRP Batcher 경로 전환을 피하도록 스폰 시 중립 속성 블록을 준비한다. 이 방식의 군집 렌더링 비용은 측정 대기다.

Unity 정상 컴파일 후 Console 오류 0건을 확인했다. 격리 프리뷰에서 시작 직전과 진행도 0의 픽셀 차이가 두 종 모두 0이었고 52%에서 일부가 가려졌으며 100%는 모델을 숨긴 배경과 일치했다. 머터리얼 참조 유지, 같은 프리팹의 별도 복제본에 진행도가 전달되지 않는 점, 두 액터 정의의 프리팹 연결도 확인했다. 식물 52% · 골렘 52%

열린 월드 프리뷰 씬에 미저장 변경이 있어 실제 처치나 TPS 카메라 재현은 미수행이다. 실전에서 공격 마지막 프레임부터 사라질 때까지의 외형, 그림자, 여러 마리가 사라지는 장면은 사용자 테스트 대기다.

## 1단계 — 현재 상태 대조

열린 Unity 6000.3.21f1의 AssetDatabase로 검토 목록 32개를 다시 로드했다. 연결이 일시적으로 끊겼으나 재연결 후 조회했다. 기존 LakeVillageWorld는 Play·일시정지 상태였으며 조사 중 씬 저장·전환은 하지 않았다.

- MeshRenderer/SkinnedMeshRenderer의 몸체·장비 919슬롯, 고유 재질 34개: URP/Lit 30, lilToonMulti 1, 전용 Graph 3. 일반 28개·Dryad 1개·Stone Golem 3개라는 분류가 현재 에셋과 일치했다. 비활성·LOD·파괴 조각을 포함한 참조 수이며 동시 드로우 수가 아니다.
- 원본 프로퍼티를 재조회했다. 일반군은 모두 Surface=0, AlphaClip=0, Cull=2. 식물도 Opaque 유지. Ent V1의 queue=1970도 보존 대상이다(Ent는 이후 [잎 배경 수정](#ent-잎-배경-수정-2026-12-18)에서 Cutout으로 변경).
- URP metallic 맵 R과 smoothness A를 lilToon metallic R·smoothness R로 분리해야 한다. 맵이 있으면 URP의 scalar metallic=0을 그대로 곱하지 않는다.
- AO는 lilToon의 그림자 경계 마스크로 이관하여 공동·틈의 어두움을 유지한다. URP 간접광 AO와 동일한 광학 결과는 아니다.
- 기존 계층 변환기는 공유 원본을 바꾸며, P09ToonLookProfileSO.ValidateBindings는 같은 셰이더를 요구한다. 둘 다 이번 일괄 전환에 사용하지 않는다.
- 플레이어 Raon과 NPC Jun의 실제 재질에서 그림자 경계·명도 하한·외곽선 설정을 조회했다. 피부용 그림자색은 몬스터에 복사하지 않는다.

근거: 실제 슬롯 목록, 프로퍼티 조회, Graph 연결 추적.

Stone Graph는 단순 스크롤이 아니라 Time×0.05가 용암 보조 텍스처의 UV **타일링**에 연결되어 있다. 눈·용암·적설·거미줄 발광이 별도로 합산된다. 정지 베이크만으로 Inferno를 동등하게 바꿀 수 없으므로 이 표현을 제거하는 교체는 하지 않는다. 후속 제작에서 정적 합성과 동적 합성을 구분한다.

기존 다수 미커밋·구매 원본·GUID/meta 보존. 이 단계에서 게임 에셋 변경 없음. 준비표: output/harness/20261113-144028-865fd8b4. 조회 로그는 다음 단계 입력·검증 근거로 보존한다.

## 2단계 — 대표 복제본 비교

프로젝트 소유 [복제 재질 폴더](../../Assets/11.Material/NonHumanoidToon)에서 Golem·Griffin Brown·Main Plant V1·Spider Minion V1 재질 4개를 제작했다. 원본 대응. [제작 스크립트](../../ArtSource/NonHumanoidToon/create-materials.csx)는 MCP 메서드 본문으로 사용하며 새 런타임 시스템을 추가하지 않는다.

[비교 촬영](../../ArtSource/NonHumanoidToon/render-comparison.csx)은 행동 컴포넌트 없는 시각 복제본을 Unity PreviewScene에서 렌더한다. Raon(오른쪽)·Jun(왼쪽)을 같은 조명·카메라에 배치했다. 55도 perspective, 1280×720, Golem/Plant/Spider는 거리7m, Griffin10.889m. 조명0=낮,1=밤,2=역광. 원본과 복제본을 각각 촬영해 총24장. 메인 씬·리그·Animator·MotionSet·액터 스크립트는 변경하지 않았다.

화면에서 실루엣·표면 무늬·발광 위치 유지, 과도한 흰 툰 반사 보정 후 일반군 확대의 기술적 표본으로 판단했다. Griffin 역광의 명도가 원본보다 높아지는 것은 툰 조명의 변화이며 최종 미술 인수는 사용자 테스트 대기다. 외곽선은 가는 다리/잎에 두껍게 겹치지 않도록 낮게 저작했다.

| 대표 | 낮 원본 / 교체 | 밤 원본 / 교체 | 역광 원본 / 교체 |
|---|---|---|---|
| Golem | 전 / 후 | 전 / 후 | 전 / 후 |
| Griffin | 전 / 후 | 전 / 후 | 전 / 후 |
| Plant | 전 / 후 | 전 / 후 | 전 / 후 |
| Spider | 전 / 후 | 전 / 후 | 전 / 후 |

이는 정지 자세의 Unity 비교이며 TPS 실제 조작·이동/공격·LOD 전환·실기 성능을 통과한 근거가 아니다. MCP 통신 오류 시에는 출력 파일 존재와 시각을 확인해 중복 생성을 피했다.

## 3단계 — 정규 프리팹 반영과 예외

[제작 원본과 재현 절차](../../ArtSource/NonHumanoidToon/README.md) · 원본/복제 GUID·사용 프리팹 manifest · 최종 슬롯 조회.

| 범위 | 적용 | 대응·실제 슬롯 기록 |
|---|---|---|
| Plant/Child/Root9, Griffin2, Spider6, Lich2, Ent2, Skeleton3, 일반 Golem1, 허수아비1, 카메라 시험2 | 28개 / 복제 재질30개 / 903슬롯 | 원본→복제, 프리팹별 수 |
| Stone Black·Normal | 2개 / 복제 재질2개 / 10슬롯 | 원본→복제, 프리팹별 수 |
| Dryad | 기존 lilToonMulti 유지 | 동일 조명 비교. 꽃/의상의 높은 명도는 원본 특성으로 남겼고 임의 교체하지 않았다 |
| Stone Inferno | 원본 Graph 및 5슬롯 유지 | 아래 동적 용암 예외. 표현 제거 없음 |

합계30개 프리팹·32개 복제 재질·913슬롯 교체. 현재 몸체/장비919슬롯은 lilToon계열914(Dryad1 포함), Inferno Graph5다. 고유 재질 수는 여전히34개다. VFX·AlwaysVisible·파티클은 교체 대상에서 제외했다. 중첩 카메라 시험 모델은 대상 액터에 재질 슬롯 override만 추가했다.

원본 BaseMap/색/UV, 노멀/강도, 발광/HDR RGB, metallic R, smoothness A→R, AO G→그림자 경계 마스크, Cull/큐를 이관했다. 추가 레이어/UV/렌더 모드가 조사 범위를 벗어나면 스크립트가 중단한다. 원본 발광 맵에 alpha 채널이 없음을 확인했고, URP에서 사용하지 않는 발광 색 alpha는1로 정규화했다. BaseMap alpha 검사에서는 Griffin·Plant 등의 실제 alpha0을 확인했다. 불투명 원본이 무시하던 alpha가 사망 Cutout 전환 때 구멍으로 되살아나지 않도록 복제본의 AlphaMaskMode=1/Scale=0/Value=1을 명시했다.

Golem·Stone Golem은 실루엣과 반사 표현을 유지하면서 외곽선 없는 lilToon으로 최종 조정했다. 나머지는 얇은 Outline 변형을 사용한다. 피부 MatCap/얼굴 그림자는 복사하지 않았다. Spider에만 낮은 림을 추가했고, 표면의 금속/거칠기 구분은 원본 마스크를 유지했다.

### Stone 정적 합성

Graph의 실제 슬롯을 따라 cavity R, dirt G, curvature B, 하체 마스크 G로 색을 순서대로 Lerp하고 원본 BaseColor를 곱했다. 매끄러움은 원본 Graph 그대로 ORM.G×_Roug이며 반전하지 않았다. 노멀은 원본을 공유한다. 눈동자 발광20, Black 거미줄0.06, Normal 적설1의 합산은 HDR EXR로 분리했다. 최종 해상도4096을 유지했다.

Black 전 / 후, Normal 전 / 후. 눈·적설·거미줄의 위치를 보존했고, 조명 반응의 명암은 툰으로 달라진다. Black/Normal 바탕·매끄러움 출력이 SHA256까지 같음을 확인해 Black 이름의 공유 파일로 합쳤다. 중복2파일 및 meta 75,380,903바이트를 정리했다.

### Inferno 예외 — 미전환

Graph는 Lava(UV0) + Snow(UV0×0.05×Time)×Lava.R을 발광에 합산한다. 시간에 따른 **타일링 배율**이므로 표준 lilToon의 이동/회전 설정으로 동등하게 보존할 수 없다. 정지 베이크나 스크롤로 바꾸면 용암의 변화가 달라진다. 따라서 원본 Graph를 유지했고 이1종의 시각적 이질감은 남는다.

대안은 정적 표면 베이크와 이 UV 수식만 추가한 lilToon 사용자 정의 발광 확장이다. 이 경우 사망 Cutout·디더 변형에서도 같은 수식을 유지해야 하므로 추가 셰이더 변형·실제 전투 검증이 필요하다. 이번에는 이름 기반 런타임 보정이나 표현 삭제를 추가하지 않았다.

## 4단계 — 검사와 화면 확인

| 검사 | 확인 주체·방식 | 결과·한계 |
|---|---|---|
| 원본 재질34 + 기존 meta66 | SHA256 자동 비교 | 100/100 보존. 구매 원본·대상 GUID 유지 |
| 대상32개 재질 외 직렬화 | 작업 전 사본 대조 | 32/32 보존. Unity 저장이 추가한6개 일반군과2개 Stone의 자동 필드만 분리 제거. 행동·리그·MotionSet·전투 데이터 유지 |
| 최종32개 프리팹 재로드 | 열린 Unity AssetDatabase | 몸체/장비919슬롯, 누락 참조·Missing Script0 |
| 셰이더 | Unity ShaderUtil | 복제본 lilToon/Outline 및 베이크 셰이더 오류0 |
| 기존 관련 EditMode | Test Runner | 18/18 통과: ActorColorChanger·ActorCameraProximityDither·ActorOutlineLod |
| 최종 복제 재질32개 | 실제 컴포넌트의 Editor 상태 주입/API | 32/32 통과: 피격 MPB 적용/원복, 사망 Cutout/디더 재질 생성, 메인/발광 텍스처 유지. 실제 전투·풀 수명·시간 진행 화면을 대신하지 않는다 |
| 대표4종 낮/밤/역광 | Unity PreviewScene 정지 화면 | 전후24장, 최종 Golem 외곽선 제거 후 교체 화면 갱신. 이동·공격·LOD 전환 미수행 |
| 정규 월드 조명 | LakeVillageWorld 실제 카메라의 임시 구도·시각 복제본 | 전 / 후. Raon/Jun과 같은 프레임 조명으로 촬영. 이2장은 외곽선 제거 **전 단계**의 톤 확인 근거다. 최종 외곽선 제거 뒤에는 Play 카메라가 없어 월드 재촬영하지 못했으며 최종 Preview는 위에 별도 보존했다. 실제 조작 TPS 통과가 아니다 |
| 최종 미술·긴 플레이 | 사용자 | 사용자 테스트 대기 |

월드 최초 촬영의 수관 가림은 비교 근거로 채택하지 않고 열린 구도 촬영으로 교체했다. 화면 상단의 기존 배경 차폐 영역은 이번에 수정하지 않았다. 정규 프리팹 반영 전부터 ActorDatabase 준비 timeout3건이 Console에 조회됐고, 세션 중 반응형 환경 저장 호환 오류1건도 관찰했다. 재질 이외의 원인은 이번에 수정하지 않았으며, Console 전체 오류0·월드 초기화/실제 플레이 통과를 주장하지 않는다.

### 성능 — 제한된 Editor 비교

동일 Golem16개·4×4배치/간격4m·카메라32m/FOV55·1280×720·동일 조명, 5회 워밍업+40회 동기 Preview.Render 호출을 측정했다. CPU i5-12400F, GPU RTX3060Ti. **CPU의 호출 경과 시간이며 GPU 시간·게임 전체 프레임·실기 성능이 아니다.**

| 판본 | 중앙값 | p95 | 원본 기록 |
|---|---:|---:|---|
| URP 원본 | 2.8259ms | 3.6832ms | 40표본 |
| 초기 Outline 교체본 | 4.9398ms | 5.3517ms | 40표본 |
| 최종 Golem 외곽선 제거 | 3.1164ms | 3.6512ms | 40표본 |

최종 중앙값은 원본보다 약0.29ms 높다. 단일 Editor 표본이므로 성능 개선이나 전체 프레임 예산 통과를 주장하지 않는다. 다른 종·다수 전투·GPU/메모리/실기 비교는 NH08 대기다.

## 사용자 직접 테스트 명세

현재 판정은 전 항목 **사용자 테스트 대기**다. Unity6000.3.21f1에서 기존 씬/작업을 보존하고 [Boot](../../Assets/01.Scenes/GameLogic/Boot.unity)의 정상 게임 시작 경로로 LakeVillageWorld에 진입한다. 별도 테스트 저장 슬롯을 사용하고 키보드/마우스 또는 게임패드를 기록한다. 개발 치트 패널의 스폰 탭에서 ActorDatabase의 대상 액터를 검색해 마리 수·전방 거리를 지정하고 '플레이어 전방에 스폰'을 사용한다. 데이터베이스에 없는 카메라 시험2개/허수아비는 프리팹 정지 검수와 실제 전투 대상을 구분한다. 원본 재질을 수정하거나 프리팹에 Play 변경을 Apply하지 않는다.

| ID | 절차 | 기대 결과·실패 기준 |
|---|---|---|
| NH01 | Golem/Skeleton, Griffin, Plant, Spider를 Raon/Jun과 같은 장소에서 낮·밤·역광 비교. 2/5/10/20m 거리 | 종·표면·눈/약점이 식별되고 새 분홍색/검은 덩어리·빛 번짐·과도한 외곽선 없음 |
| NH02 | 각 대표를360도 관찰하고 걷기/달리기/피격/공격을 각3회 확인 | 날개·가는 다리·잎/뿌리·장비의 선 끊김/팽창/겹침·스키닝 이상 없음 |
| NH03 | LODGroup이 있는 개체에서 전환 거리를 천천히 왕복하고 화면 밖으로 보낸 뒤 재진입 | 재질 복귀·외곽선·발광 위치 유지. LOD가 없는 개체는 거리/컬링만 기록 |
| NH04 | 연속 피격→플래시 종료, 피격 중 비활성/재등장 | 원래 색과 MPB로 복구. 눈/약점 발광이 손상되거나 빨강 잔류 없음 |
| NH05 | 사망→디졸브 완료→풀 복귀/재소환을5회 반복 | 사라지기 시작할 때 alpha 구멍 없음. 재사용 후 색·불투명도·발광·슬롯·렌더러 활성 복구. 동일 인스턴스 재사용 확인이 없으면 풀 검증은 미수행으로 기록 |
| NH06 | 카메라를 몸 표면~중심으로 접근한 뒤 충분히 이탈. 피격/사망과 겹쳐 확인 | 디더 전환/원복 정상, 원래 투명도·재질 복구, 외곽선만 남거나 실루엣이 잔류하지 않음 |
| NH07 | Black 거미줄·Normal 적설·Inferno 용암/눈동자를 낮/밤에20초 관찰 | Black/Normal 합성 위치 유지. Inferno는 원본처럼 시간에 따라 용암 밀도가 변함. Dryad 밝은 의상의 일관성도 사용자 판단 |
| NH08 | 동일 종16개, 같은 카메라/조명/해상도/후처리/AI 상태로 원본 대응표와 최종 재질을 Play 인스턴스에서만 비교 | Profiler CPU/GPU·메모리·Frame Debugger 패스를 기록. 원본 공유 재질 편집 금지. 워밍업 뒤 동일 구간을 측정하고 개체수/기기/값 없이 통과로 판정하지 않음 |

회신: ID / 개체·거리·조명·동작 / 통과·실패·미수행 / 실제 증상 / 화면·영상·Profiler 또는 Console. 전체32개 동시 소환은 요구하지 않는다. 빌드는 수행하지 않는다.

## Armored Stone Golem·Dark Knight 툰 적용 (2026-12-13)

**현재 상태** · 추천안을 두 패키지의 `Toon/Painted/`에 저장하고 기존 툰 프리팹 4개에 연결했다. 내장 ImageGen으로 만든 Skin1 3장과 다크나이트 남녀 공용 6장을 사용한다. [시안 비교](evidence/toon-paint/index.html) · [기존](evidence/toon-paint/original.png) · [색상만 변경](evidence/toon-paint/texture-only.png) · [재질 조정안](evidence/toon-paint/lineup.png) · [시안 후면](evidence/toon-paint/rear.png). 아래의 RiverBasin4km 촬영은 기존 버전이다. 새 재질의 인게임 확인과 미술 판정은 사용자 테스트 대기다.

- `StoneGolem_Skin1_Toon` 11개, `SKM_DKM_Full_Toon`과 `SKM_DKF_Full_Toon` 각 14개, `SM_DKM_Sword_Toon` 1개로 재질 슬롯 40개를 교체했다. 기존 프리팹의 GUID와 재질 슬롯 외 데이터는 유지했다. 기존 `M_*_Toon.mat`도 그대로 남겨 두었으므로 필요하면 같은 부위의 `M_*_Painted.mat`를 원래 재질로 교체할 수 있다.
- 저장된 프리팹 → 재질 → PNG의 GUID 연결 40개와 제작본 대비 PNG 9개의 해시 일치를 확인했다. 구매 재질·텍스처·프리팹, 기존 툰 재질·마스크, 관련 meta와 제작본의 준비표 해시는 변동이 없다. 새 PNG 9개와 재질 9개, 파일과 폴더 meta를 포함해 18,349,664바이트다. Unity 임포트는 sRGB, 밉맵, 고품질 압축을 사용하며 원본 알파가 필요한 다크나이트 갑옷은 최대 4096, 나머지는 최대 1024로 지정했다.

- 제작본은 Git 제외 경로 `ArtSource/NonHumanoidToon/ToonPaint/`에 있다. `prompts.md`에 편집 입력을 기록했다. `StoneGolem_Armor/Body/Weapon`과 `DKM_Armor/Boots/Gauntlets/Helmet/Pants/Sword` 각 PNG가 원본 재질 슬롯에 대응한다. 생성 RGB는 1254×1254다. 갑옷에는 `DKM_Armor_RGBA.png`를 대신 사용한다. 원본 TGA 알파를 결합한 4096×4096 PNG의 알파 16,777,216개를 재검사해 차이 0개를 확인했다.
- 동일한 대기 자세 0.5초, 조명과 카메라로 정면 3장을 촬영했다. 조정안은 lilToon의 `_BumpScale=0.16`, `_UseReflection=0`, `_ShadowBlur=0.04`로 두고 골렘 갑옷과 장비의 발광만 껐다. 골렘의 기존 눈과 가슴 발광, 양쪽 외곽선 설정은 유지했다. 검은 별도 전시했다. 일부 MCP 응답이 끊긴 후 디스크의 네 캡처를 직접 확인했다. 로그에 재질 수 경고가 있어 대상 프리팹 4개의 활성 렌더러를 조회했으며 서브메시 수와 슬롯 수 불일치는 없었다.
- Unity Editor에서 저장된 프리팹을 다시 로드해 40개 슬롯의 서브메시 수, 재질·셰이더·텍스처 참조, 렌더 큐와 조정값을 검사했다. 전부 일치했고 9장 모두 BC7과 밉맵을 사용한다. [저장본 정면](evidence/toon-paint/applied.png)은 재질을 임시 교체하지 않고 촬영했다. 다른 테스트와 리로드 중 MCP 응답이 끊겨 유휴 상태에서 다시 확인했고, 촬영 호출의 응답 유실 후 디스크의 검사 결과와 PNG를 직접 확인했다.
- 확인 P1 · 비교 페이지에서 마우스로 슬라이더를 움직여 골렘의 가슴 고리와 기사 흉갑의 밝은 면이 구분되는지 본다. P2 · 후면에서 망토의 찢어진 모양과 등판 경계를 확인한다. 생성 무늬는 기존 UV와 정확히 일치하지 않을 수 있다. 골렘 무릎 옆 틈은 기존 화면에도 보인다. 이상이 있으면 항목과 위치를 화면에 표시한다.
- 다른 작업의 Play가 진행되어 저장본의 후면 재촬영은 보류했다. 비교 페이지 후면은 시안이다. 해당 Play에서 `Terrain_1_4`의 나무 원본과 ID 표 불일치 오류가 관찰됐다. 지형과 해당 세션은 변경하지 않았다.
- 제작 PNG 10개(20,045,201바이트)와 프롬프트, 비교 자료와 적용본 캡처를 보존한다. 변환용 PNG와 임시 캡처, 입력·산출물 준비표와 임시 검사 목록은 결과 이관 후 정리했다.

`docs/전달용`의 두 unitypackage를 GUID를 유지한 채 `Assets/ExternalAssets/Character/ArmoredStoneGolem`·`DarkKnight`에 풀었다(Git 제외 경로). `ExtractMe`와 데모 씬은 넣지 않았다. 각 `Toon/` 폴더에 lilToon 재질·마스크·프리팹 변형이 있고 구매 원본 재질은 그대로다. 골렘은 Skin1만 만들었고 외곽선이 없다. Dark Knight는 얇은 외곽선, 갑옷은 양면 Cutout이다.

격리 Play의 RiverBasin4km에 런타임으로 세워 정지 화면을 확인했다(`output/toon-import-preview/`). 검은 촬영할 때만 손 본에 임시로 붙였으며 저장된 소켓은 없다. 남은 항목:

- 골렘 `Skin1` 구매 프리팹은 텍스처 없는 FBX 기본 재질을 참조한다. `Materials/*_Skin1`을 원본으로 써야 한다.
- 두 패키지의 Animator 기본 상태가 걷기이며, 골렘 외 스킨·액터 정의·MotionSet·전투 연결·실제 조작 확인은 미수행이다. 최종 미술 판정은 사용자 확인 대기다.

## Ent 잎 배경 수정 (2026-12-18)

Ent 알베도는 잎 주변만 알파 0인 단일 아틀라스라 Opaque 재질에서 잎 카드 배경이 검게 그려졌다. 위의 "Opaque 유지·queue 1970 보존" 결정은 Ent에 한해 대체한다.

- 툰 복제본 2종(`Ent_1_Material_1b1b8b73`, `Ent_2_Material_849d00f1`): `lilToonCutoutOutline`, Cutoff 0.5, AlphaMaskMode 0(Replace 상태면 알파가 1로 덮여 잘리지 않음), queue 2420/2450.
- `LakeWorld_Ent_*` 4종(툰 전환에서 빠져 URP/Lit 원본을 직접 참조)은 위 툰 복제본으로 교체했다(2026-12-19, 프리팹당 29슬롯. Lv03·15·20은 Ent_1, Elite는 Ent_2). 구매 원본 재질은 그대로다. 프리팹은 Git 추적 밖이라 교체 전 사본을 `output/ent-leaf-fix/backup/`에 두었다.
- 확인: Editor 프리뷰 렌더로 V1 정면, V2 앞·뒤, LakeWorld Lv15·Elite 툰 정면. 실제 플레이의 근접 디더·사망 디졸브·원거리 잎은 `사용자 테스트 대기`.

## 부산물·인계

원본 모델/텍스처·기존 미커밋·GUID/meta 보존. 커밋·Player·Addressables 빌드 없음. 새 런타임 분기·프레임워크 없음. 새 준비표는 output/harness/20261113-152338-bcf23f78이다.

최종 복제 재질32개·파생 마스크18PNG·Stone4EXR와 meta는 납품 에셋으로 총167,286,239바이트다. 캡처31장 약6MB·조회/검사 로그·제작 스크립트는 재개/검증 근거로 보존한다. 프리팹 상당수가 gitignore 대상이므로 교체 전 사본30개/9,207,964바이트는 원래 상태의 유일한 복구 근거일 수 있어 삭제하지 않는다. 이번에 만든 중복 베이크2개 및 meta만 제거했고 임시 Preview/월드 복제 객체는 매 촬영 후 정리했다. 관련 문서 로컬 링크147개 누락0과 변경 diff의 공백 검사를 확인했다.
