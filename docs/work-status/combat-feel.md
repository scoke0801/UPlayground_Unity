# 전투 조작감과 타격감

## 현재 상태

[전투 위키](../wiki/combat.md) · [리링크 조사](../../Assets/docs/design/combat/RELINK_COMBAT_RESEARCH.md) · [전투 고도화 설계](../../Assets/docs/design/combat/COMBAT_FEEL_DESIGN.md)

P0~P3 런타임과 데이터 적용, 관련 EditMode 151건 통과. 변경한 타격 데이터의 오류는 0건이며 전체 프로젝트의 Ability·MotionWarp 검사에는 별도 오류가 남아 있다. 실제 조작감·타격감은 **사용자 테스트 대기**다. 먼저 F01~F03의 전진 연계와 이동 복귀를 비교한다.

## P0 카타나 리듬

- [아린 전용 모션](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Arin_Katana_Light_02.asset)과 [라온 전용 모션](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Raon_Katana_Light_02.asset)을 각 WeaponMotions 표의 `Katana.Light.02`에만 연결했다. 두 복제본의 창 시작은 225ms, 마지막 판정 종료는 243.11ms다. 공유 모션과 클립은 유지했다. A를 재현하려면 전용 키만 제거해 기존 폴백으로 돌리고 운동 표본을 다시 베이크한다.
- 프로젝트의 MotionSet 폴더는 Git에서 제외된다. 전용 모션 두 개와 메타 및 두 WeaponMotions 표는 로컬 작업 트리에서 별도로 보존한다. 약 3타의 자동 검사는 [RaonComboTrainingTests](../../Assets/Tests/EditMode/Ability/RaonComboTrainingTests.cs)에 추가했다. 현재 간격은 계산값이며 실제 프레임과 접지는 F01~F03에서 비교한다.

## P1 접촉

- [공격 판정](../../Assets/02.Scripts/GameActor/Component/Player/PlayerCombat.HitDetection.cs)에서 유효한 피해만 선별한다. 같은 갱신의 처치·실제 노출·가드 파괴·일반 피해 중 한 대상이 공통 충격을 얻는다. 동급이면 선호 대상·거리·개체 번호 순이다. 이후 대상은 자신의 반응과 피해 표시를 유지한다. 검기는 공격당 한 번, 공격 적중 통지는 실제 피해 대상별로 유지한다. 투사체·범위기는 최초 유효 피해에서 한 번만 공통 표현을 쓰며 조작자 정지·전역 감속·카메라 개입은 생략한다.
- [정책](../../Assets/10.Datas/Combat/Policy/PlayerExecutionPolicy.asset)에 난무 중간 12ms, 기본 35ms, 강세 50ms, 강 마무리·반격 80ms, 노출 105ms를 넣었다. 수동 0을 보존하고 운동 표본을 역할 범위로 제한한다. 위치·피해 배율 계산과 처형 설정은 유지한다. 첫 비교는 공통 정지 길이와 기존 피격자 감속 배율을 사용한다. 다섯 역할의 전역 감속은 0이다. 미지정 공격은 기존 등급표를 사용한다.
- [약타 카메라](../../Assets/10.Datas/Camera/CombatCamera/CCP_LightHit.asset)에서 시야각 효과와 자동 회전을 끄고 방향 반동을 남겼다. 이 프로필 변경은 같은 프로필을 쓰는 다른 무기에도 적용된다. 난무 중간은 카메라를 생략한다. 소리는 기존 피격자 경로의 약·강·붕괴음을 재사용하고 진동은 역할별로 조정한다.

## P2 정밀 입력과 회피 복귀

- [입력 버퍼](../../Assets/02.Scripts/Data/Input/InputBuffer.cs)는 만료용 게임 시각과 정밀 판정용 비감속 시각을 구분한다. 조합키 중재기의 원 시각과 짧은 강공격의 누름 시작 시각을 보존한다. 해금된 마무리 네 경로는 실제 창 개방 기준 ±120ms를 유지한다. 포커스 상실·일시정지 이전 입력으로 강화하지 않는다. 정밀 성공은 기존 퍼펙트 가드 음원과 150ms 날빛으로 알린다. 방어 성공음과 구별되는지는 F06에서 확인한다.
- [카타나 AbilitySet](../../Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/AbilitySet_PlayerKatanaAttackData.asset)의 지상 약공격 후속 경로에만 회피 직후 0.3초를 설정했다. 적중한 원본과 위치만 보관하며 다음 공격 시작, 다른 행동, 재회피, 장비·캐릭터 변경과 만료로 무효화한다. 반격·처형 우선순위, 해금·비용과 회피 무적은 유지한다. 회피 전 정밀 성공 자격은 이월하지 않는다.

## P3 교전과 동료

- [공격 상태](../../Assets/02.Scripts/GameActor/State/Player/PlayerAttackState.cs)에서 이미 확정한 연계를 응징 가능한 후딜로 알리지 않는다. 적의 공격 빈도·체력·노출 길이는 바꾸지 않았다.
- [파티](../../Assets/02.Scripts/Manager/Party/PartyManager.Companions.cs)는 조작자가 발생시킨 실제 노출 한 회차에 대기시간이 끝난 가까운 동료 한 명을 지정한다. [동료 BT의 공격 행동](../../Assets/02.Scripts/GameActor/Object/Player/CompanionActor.Combat.cs)이 구조·회피 뒤에 빈 측면과 경로를 확인하고 기존 장착 기술이나 평타를 사용한다. [파티 설정](../../Assets/10.Datas/Party/PartyConfig.asset)의 초기값은 5m, 1.1초, 좌우 68도다. 응답 시간 0으로 끌 수 있다. 강제 공격·추가 피해·노출 연장·별도 카메라는 없다. 마지막 게이지 1을 남기는 기존 동료 규칙과 펫 구독은 유지한다.

## P0~P3 자동 검사와 인계

- Unity 6000.3.21f1 EditMode 첫 실행 150건 중 라온의 기존 경로를 고정한 검사 한 건이 실패했다. [경로 검사](../../Assets/Tests/EditMode/Movement/KatanaMotionWarpTests.cs)에서 원래 폴백과 현재 전용 키를 모두 확인하도록 고치고 난무 두 변형 검사를 추가했다. 최종 실행 `9b091589616143db99ced12702dbc1b5`는 **151건 통과, 실패 0, 건너뜀 0**이다. 대상은 RaonComboTraining, PlayerCombatAbilityDataView, MotionTimelineResolver, InputBuffer, InputChordArbiter, CombatTuningPolicy, MotionImpact, CombatSoundData, KatanaMotionWarp의 9개 테스트 클래스다.
- [어빌리티 전수 검사](../../Assets/02.Scripts/Data/Editor/Ability/AbilityDataValidator.cs)에서 수정한 14개 어빌리티와 기본 세트의 오류는 0건, 표시 아이콘 누락 경고는 14건이다. 전체에는 오류 8건과 경고 634건이 남아 있다. 오류는 PlayerDefault의 일반 기술·궁극기 HitPhase 누락 2건, SwampSlow의 stackingKey 누락 1건, CharacterPassiveDatabase의 정밀 회피·가드 식별자 충돌 4건과 발동 효과 참조 누락 1건이다. 이 에셋들은 수정하지 않았다.
- 같은 Editor의 별도 몬스터 검사 기록에서는 `Griffin_Elite` 프로필과 액터의 AbilitySet 연결 불일치가 보고됐다. 이번 151건에 포함되지 않으며 다른 작업의 수정 여부도 확인하지 않았다.

- [카타나 어빌리티](../../Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/AbilitySet_PlayerKatanaAttackData.asset) 14개 파일, 15개 실행 모션, 29개 타격 단계의 역할을 검사했다. 아린·라온의 실제 전용 표와 폴백 표에서 각각 15개 키의 판정 번호와 단계가 모두 일치했다. 난무 기본 6타·강화 4타는 중간 역할과 마지막 강타를 구분한다.
- 전용 약 3타 두 개에서 클립, 재생 속도, 타격 시각과 이벤트 참조 순서를 원본과 대조했다. 추가된 Unity 직렬화 기본값 외의 동작 차이는 창 시작이다. 두 복제본에만 워프 측정을 실행했다. 이전 궤적과 같고 각 복제본의 사용 리그 지문 하나만 바뀌었다. [라온 측정](../../Assets/10.Datas/Editor/CombatMotionAnalysis/RaonKatana.asset)과 [운동 표본 4개](../../Assets/10.Datas/Combat/MotionImpact/RaonKatanaMotionImpact.asset)를 다시 굽고 `MotionImpactBuildValidation`을 통과했다. 운동 데이터의 피해 관련 수치는 유지했다.
- **전체 MotionWarp 검사 실패**. `TryValidateMappedProfiles` 결과 [Katana_Skill_1](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Skill_1.asset)과 [Katana_Skill_2](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Skill_2.asset)에 v3 프로필이 각각 11건 누락됐다. 미매핑 경고도 12건이다. 변경한 두 모션에 해당하는 오류는 없다. 이 두 기존 스킬은 플레이어와 몬스터 양쪽에서 참조해 이번 약 3타 변경 범위에서 제외했다. 플레이어 빌드 전에 별도 점검이 필요하다.
- 현재 Unity 프로젝트가 생성한 `Assembly-CSharp`과 Ability·Combat·Input·Movement 테스트 어셈블리의 `dotnet build --no-restore`가 오류 0건으로 끝났다. 처음 사용한 구버전 GameActor 프로젝트는 소스 생성기 경로가 끊겨 있었다. 실제 Actor 프로젝트와 Unity가 갱신한 참조로 확인했다.
- 하네스 자체 검사 44건, 코드·문서 공백 및 문서 링크 확인 통과. Unity가 저장한 에셋은 Git 공백 검사에서 빈 `telegraphImpactFXKey` 12줄과 기존 미커밋 경로의 빈 `_tagName` 5줄이 검출된다. 역할과 복귀 시간이 들어간 SO의 직렬화 형식을 유지했다. 워프 도구가 비운 기존 로그는 원래 바이트로 복원했다.
- 에디터 응답 지연 중 저장 여부는 파일과 실제 도구 결과로 대조했다. 초기·검증 준비표는 해시 대조 후 정리했다. 동시 작업의 기존 변경과 플레이 세션은 보존했다.
- PlayMode 자동 조작, 실제 패드·음향·영상 비교, 캐릭터별 피해량·접지 비교와 Player·Addressables 빌드는 미수행이다. F01~F10은 사용자 테스트 대기다.

## 참고작 조사

- 2026-12-13. 사용자 소감은 기반은 갖춰졌으나 공격이 손에 붙는 느낌과 타격감이 부족하다는 것이다. 특정 캐릭터·장치·장면으로 한정된 결함 제보는 아니다.
- 공식 게임플레이 설명과 개발진 인터뷰, 캐릭터별 공략, 사운드 기술 자료, 확장판 가독성 강연 소개를 대조했다. 공식 스킬·링크 어택 시연에서 접근, 접점, 자세, 잔광과 적 반응을 표본 확인했다. [영상 원본과 장면별 시각](../../Assets/docs/design/combat/RELINK_COMBAT_RESEARCH.md)에 기록했다.
- 두 영상은 30fps 무음이다. 음향은 기술 자료를 사용했다. 본편 직접 조작, 입력 지연·히트스톱 실측, 청감 평가는 미수행이다.
- 공개 원본에서 다시 받을 수 있어 임시 영상 두 개와 빈 폴더 `output/relink-feel-research/`를 정리했다(합계 17,132,418바이트). 문서와 메타 파일을 보존하고 준비표는 설계 대조에 계속 사용한다.

## 구현 전 기준선과 설계

- [전투 조작감과 타격감 설계](../../Assets/docs/design/combat/COMBAT_FEEL_DESIGN.md)에 무기별 비교, 단계별 변경 범위, 되돌릴 조건을 정리했다. 설계와 색인, 설계 문서 메타만 작성했다. 기존 카타나·동료 전투 작업 및 위키의 다른 행은 보존했다.
- [아린 기본 경로](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Combo_Attack_1_3_PlayerGrounded.asset)와 [라온 전용 경로](../../Assets/10.Datas/Ability/Player/Raon/Motion_Raon_Light_02_Flow.asset)에서 약 3타의 판정 종료 0.24310972초, 콤보 창 시작 0.75초를 대조했다. 두 표의 8개 키씩 16개 매핑에서 로컬 이벤트 시각, 재생 속도, 시간 링크 비활성, 이벤트 참조 번호를 정적으로 확인했다.
- 원래 소수값으로 계산한 약 3→4타 첫 판정 사이 간격은 940.04ms, 창 시작만 225ms로 앞당기는 시안은 433.15ms다. 약 3→갑옷 가르기는 1051.35ms와 544.46ms다. 전환되는 첫 프레임, 실제 접촉, 입력 지연을 측정한 값은 아니다.
- [공격 상태](../../Assets/02.Scripts/GameActor/State/Player/PlayerAttackState.cs), [피드백 처리](../../Assets/02.Scripts/GameActor/Combat/Feedback/CombatFeedbackDispatcher.cs), [공격 판정](../../Assets/02.Scripts/GameActor/Component/Player/PlayerCombat.HitDetection.cs)을 대조했다. 이동 중 예약 취소, 막힘과 일반 적중의 혼동, 여러 프레임에 걸친 정지 재시작은 **검증할 가설**이다.
- 다른 무기 8종은 공용 무기 표에서 대표 동작을 표본 확인했다. 각 캐릭터의 전체 변형·장비 조합·저장 진행 상태는 미검증이다. [기존 카타나 상태](katana-combat.md)의 설아 스킬트리 검사 실패와 [동료 상태](companion-combat.md)의 근접 겹침 문제는 별도 과제다. 기존 Play 기록은 새 시간표의 검증에 사용하지 않는다.

## 설계 당시 문서 검증과 정리

- 하네스 자체 검사 44건 통과. 변경한 문서 5개의 로컬 링크 대상과 새 문서의 표·메타, 기존 파일 diff와 공백을 확인했다. 새 설계·조사 문서와 메타, 작업 상태, 전투 설계 색인 및 위키 행을 유지한다.
- 해시 대조에 쓴 준비표 `output/harness/20261213-010650-a6e6e99a/`, `output/harness/20261213-012825-30c71f80/`를 정리했다. 이 작업에서 만든 임시 영상과 준비표의 삭제를 확인했다.
- 최초 설계 단계는 [문서 전용 검증 범위](../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md)를 적용했다. 이후 구현 결과는 위 P0~P3 자동 검사에 기록했다.

## 플레이 비교 명세

**현재 작업본은 B와 P1~P3를 함께 적용한 상태다.** 우선 현 상태로 F01~F10을 확인한다. A와 비교할 때는 P1~P3와 장비를 고정하고 창만 원복한 별도 비교본을 사용한다. C의 추가 자세 유지는 라온 카타나 약 3타에만 적용했다. 다음 입력·이동·방어가 없을 때 0.25~0.42초 구간을 0.55배로 보여 준다. 끝나는 시각과 창은 그대로다. F01~F03에서 비교할 때는 [플레이어 실행 정책](../../Assets/10.Datas/Combat/Policy/PlayerExecutionPolicy.asset)의 `attackPoseLinger`를 켜고 끈다. [구현 상태](webgame-import.md) 플레이 감각은 사용자 테스트 대기다.

### 준비

- Unity 6000.3.21f1의 [CombatTestMap](../../Assets/01.Scenes/Test/CombatTestMap.unity)을 [전투 테스트 맵 지침](../../Assets/docs/guide/COMBAT_TEST_MAP_VALIDATION.md)에 따라 사용한다. 별도 테스트 슬롯에서 시작한다. 에셋 복구·초기화 기능은 쓰지 않는다. 파티 구성이 제한되면 4인 항목만 별도 테스트 저장의 RiverBasin4km에서 확인한다.
- A·B의 작업본 식별자, 변경한 MotionKey와 창, 실제 적용 카메라 프로필, 입력 장치, 프레임 제한, 공격 속도·장비·성장 해금 상태, 대상과 거리를 적는다. 시험 간에는 같은 캐릭터, 같은 평지, 같은 적과 시작 거리, 같은 카메라 옵션을 유지한다.
- 아린부터 시작한다. 라온은 별도 반복한다. 단독, 공격 속도 1배, 락온, 정지한 단일 대상, 처형이 불가능한 체력으로 시작한다. 기본 키 기준 약은 좌클릭 또는 패드 X, 강은 우클릭 또는 Y다. 가드·회피는 현재 바인딩을 쓴다. 갑옷 가르기는 먼저 해당 마무리를 해금하고, 정밀 비교는 찰나의 일격 해금 여부를 구분한다.
- 첫 비교는 F01~F03만 한다. A→B와 B→A 순서를 번갈아 각각 5회, 중립과 전진을 분리한다. 60fps 기준으로 비교하고 30·120fps에서 경계를 다시 확인한다. 감각 평가 중에 내부 수치나 판본 이름을 먼저 보여주지 않는다.

| ID | 조작 | 기대와 실패 기준 |
|---|---|---|
| F01 | 중립에서 약 3타가 닿을 때 약을 한 번만 더 누른다. 전진 유지로 반복한다. | 4타 첫 베기가 한 번 이어진다. 1타로 복귀, 지상 이동 이탈, 추가 연타가 필요하면 해당 시각을 남긴다. |
| F02 | 같은 상황에서 마지막 입력만 강으로 바꾼다. 이어서 3타에서 손을 떼거나 걷기만 시도한다. | 해금된 갑옷 가르기가 한 번 나온다. 충격 전에 자세가 잘리거나, 누르지 않은 후속이 나가거나, 이동이 답답해지면 실패다. |
| F03 | 약 9회 이상으로 6→4 반복을 거쳐 강으로 마무리한다. 약 3타 전후에 회피·가드도 각각 시도한다. | 반복 뒤 끊어베기와 방어 우선권을 확인한다. 판정 중 이중 공격, 가드 고착, 발 미끄러짐, 칼 궤적 단절은 별도 실패다. |
| F04 | 허공, 방어 중인 적, 실제 피해를 받은 적, 가드 파괴, 브레이크를 섞어 보고 숫자를 보지 않고 결과를 말한다. 무음·진동 끔도 각각 비교한다. | 결과별 신호가 일치한다. 무효인데 명중음·검기가 생기거나 단순 경직이 브레이크처럼 보이면 실패다. |
| F05 | 한 명, 한 프레임 세 명, 간격을 두고 시간차로 맞는 세 명을 동일한 한 번의 베기로 공격한다. 다단기도 반복한다. | 대상별 유효 피해는 보존한다. 같은 창에서 공격자 정지와 전체 반동은 각 1회 이하, 검기는 공격당 1회 이하로 지급한다. 새 대상이 맞을 때마다 정지 종료가 밀리면 실패다. |
| F06 | 약 1·2·3타 및 난무 마지막 접촉에 맞춘 강, 이른 강, 연타를 해금 전후 비교한다. | 이른 입력도 일반 마무리로 이어진다. 해금 후 의도한 정밀 성공은 소리와 날빛으로 구별된다. 빗나가면 검기는 늘지 않는다. |
| F07 | 약 2 적중→일반 회피→약 또는 강을 시험한다. 빗나감·재회피·피격·교대·정밀 회피·처형 가능 상황을 따로 확인한다. | 복귀안에서만 약 3 또는 2타 뒤 마무리를 보장한다. 기존 반격·처형을 가로채거나 비용·검기가 중복되면 실패다. |
| F08 | 적의 정면·끝거리·측면·벽 앞에서 1타와 강타를 쓴다. 락온 해제, 수동 카메라, 화면 흔들림 끔으로 반복한다. | 첫 포즈, 발 접지, 보이는 접촉과 피해가 일치한다. 벽 너머 추적, 목표 관통, 입력과 반대인 강제 회전은 실패다. |
| F09 | 일반·정예·보스를 단독과 4인 편성으로 비교한다. 브레이크에 스킬, 교대, 조건부 처형을 각각 선택한다. | 적 예고·자기 접점과 빈틈을 읽을 수 있다. 동료가 마지막 게이지를 없애거나 조작권을 빼앗거나 위기 구조 안내를 가리면 실패다. |
| F10 | 대검 강 1, 채찍 강 1, 활 첫 발사 직후 다른 행동을 비교한다. | 대검 준비와 끝타가 보인다. 채찍 중간타마다 조작이 잠기지 않는다. 뒤늦은 착탄이 새 행동을 멈추지 않는다. |

### 기록과 판정

개발용 비교 때만 `ComboRouteRunner.DebugLog`를 켜면 후속 입력·확정·전환의 순번과 시각, 대표 타격의 역할·운동 표본 사용 여부·정지 요청 길이를 기존 전투 로그에서 볼 수 있다. 정지 요청 길이와 실제 복귀 시간은 따로 측정한다.

- **조작 기록**　입력 순번·원 시각, 로컬 회수, 창 개폐, 전환 가능 시각, 실제 다음 모션 및 첫 변화, 충돌 개폐, 적용 결과, 정지 시작·복귀, 취소 이유를 같은 실행 회차로 맞춘다. 게임 시간과 실시간을 분리한다. 영상만으로 버튼 접수 시각을 역산하지 않는다. 계측하지 못한 칸은 미측정으로 둔다.
- **1차 채택 기준**　조작 가능한 중립 상태에서 공격을 눌렀을 때와 연계가 가능해진 뒤 예약을 실행할 때를 구분한다. 후자는 첫 유효 갱신에서 한 번 실행돼야 한다. 유효한 예약 누락·중복, 잘린 최종 판정, 비용·자원 중복은 허용하지 않는다. 같은 목표 한 명과 세 명의 공격자 정지 차이는 한 렌더 프레임 이내를 목표로 한다. 눈에 보이는 최초 접촉과 피격 개시의 차이도 한 프레임 이내를 목표로 하되 캡처 해상도와 판정 시각을 같이 적는다.
- **사용자 판단**　판본마다 ‘원한 동작이 나왔다’, ‘맞은 순간과 무게가 분명했다’, ‘다음 위험을 볼 수 있었다’를 1~5점으로 따로 남긴다. 빠른 판본이 더 가볍거나 걷기·방어가 나빠지면 보류한다. 채택 후보는 같은 상대와 장비에서 30초 전투로 피해·검기·브레이크·피격 변화를 대조한다.
- **회신**　`항목 ID / 판본·캐릭터·장치·fps / 통과·실패·미수행 / 실제 결과와 체감 / 재현 횟수 / 오류·영상 시각 또는 로그`. 조작 실패와 Console 오류 유무를 분리한다.
- **구현 이후 자동 검사**　데이터는 [전투 저작 지침](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md)에 따라 Ability·MotionKey·HitPhase·공유 역참조를 확인한다. 모션 복제·매핑·워프·접촉 변경에 따라 MotionWarp 프로필, MotionImpact 카탈로그와 지문을 별도로 준비·검증한다. 기존 `RaonComboTrainingTests`, `PlayerCombatAbilityDataViewTests`, `InputBufferTests`, `MotionTimelineResolverTests`, `MotionImpactTests`, `CombatSoundDataTests`, `KatanaMotionWarpTests` 중 해당 범위를 실행한다. 새 경계 사례는 시간차 다중 적중, 판정 종료와 창 개방이 같은 갱신, 회피 복귀 만료·교대 중단에 둔다.
