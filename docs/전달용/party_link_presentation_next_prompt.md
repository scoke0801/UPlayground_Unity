# 파티 연계 연출 구현 요청문

## 다음 세션에 바로 붙여넣기

```text
UPlayground에서 파티 연계 연출을 구현해 줘. 설계 정본은 Assets/docs/design/combat/player/PARTY_LINK_PRESENTATION_DESIGN.md야. (1) 합동 궁극기의 인원별 초상 컷인, (2) 브레이크 안내 UI 교체, (3) 동료가 연 브레이크로의 원거리 모션워핑 돌진까지 실제 코드·프리팹·데이터에 반영하고 검증해 줘.

시작 전
- AGENTS.md와 docs/wiki/combat.md에서 시작해. 필독: 설계 정본, UI/UX 저작 지침, 전투 시스템 지침, 코드 작성 지침, .claude/rules/architecture.md와 code-conventions.md, Hot Reload 운영 지침, uplayground-playtest 스킬. 새 FX를 만들면 uplayground-vfx 스킬도 읽어.
- git status와 diff로 FaceStrip, InputPrompt, UltimateSequence, WeaponPresentation, PartyConfig, SpecialBreakAttack 관련 미커밋 변경을 먼저 확인해. 궁극기 연출과 전투 HUD 작업이 진행 중이었으니 docs/work-status/weapon-ultimate-presentation/STATUS.md와 combat-input-hud.md를 읽어. 남의 변경은 보존하고, 고쳐야 할 파일이 다른 작업의 수정 중간 상태면 멈추고 알려 줘.

0단계 · 조사(코드 수정 없음)
- MotionWarpController로 12m를 갈 수 있는지 확인해. 실행 중에 보정 거리·속도 상한을 넘길 수 있는지, 없으면 어떤 요청 API가 필요한지, 돌진에 쓸 기존 대시 모션이 12명 모두 있는지.
- 결과를 docs/work-status/companion-combat.md의 "파티 연계 연출"에 기록하고 이어서 진행해. 모션워핑으로 불가능해 방식을 바꿔야 하면 먼저 물어봐.

1단계 · 합동 컷인
- 목표: 몇 명이 누구와 치는지 얼굴로 즉시 안다.
- 대상: UIFaceStrip과 프리팹·빌더, FaceStripRequest, PartyManager.SpendJointGauge, PartyConfigSO와 에셋, PlayerCombat.HitDetection.ShowCooperation.
- 완료 조건: 2·3·4명에서 시전자를 포함한 얼굴이 동시에 보인다. 단독 궁극기는 지금과 같다. 빗나가면 동료 초상도 게이지 소모도 없다. "N인 합동 궁극기"·"링크 어택" 문구가 없다. 궁극기 이벤트의 직렬화 필드는 그대로다.
- 검사: FaceStripPresenterTests, UltimateFaceStripTests, FaceStripPlayModeTests.

2단계 · 브레이크 안내
- 목표: 글을 읽지 않고 대상, 누를 버튼, 남은 시간, 누가 열었는지 안다.
- 대상: UIBreakInteraction과 프리팹, UIWorldSpaceHudLayer, ResidualPlayerCombat의 "지금 공격!".
- 완료 조건: 남은 시간 고리, 장치별 버튼 그림(글자 F 고정 제거), 동료가 연 경우 그 초상, 화면 밖 방향 표시, 동료가 연 순간의 짧은 초상 띠. 블록아웃 문구가 없고 노출음은 유지된다. 그림은 Assets/04.Images/UI/와 Assets/ExternalAssets/UI/에서 조달하고 트윈은 SetUpdate(true)를 써.
- 주의: LinkPartner는 OnBreakExposed 뒤에 채워지므로 MonsterBreakSignals.Exposed에서 읽어.

3단계 · 연계 돌진
- 목표: 동료가 멀리서 연 기회에 버튼 한 번으로 날아가 마무리한다.
- 대상: PlayerCombat의 후보 선정, ContextActionSelector와 PlayerActor.ContextAction, PlayerSpecialBreakAttackState, MotionWarpController, MonsterBreakGauge, SpecialBreakAttackAsset과 에셋·커스텀 인스펙터.
- 완료 조건: 설계 5장의 선정 조건과 우선순위를 지킨다. 입력 시 노출을 잠근다. 도착한 뒤에 피격 연출·공격 모션이 시작된다. 돌진 중 무적·교대 불가, 주변 적 정지는 대상 중심이다. 대상 사망·막힘·피사망·잡힘에서 조작과 잠금이 정상 복구된다. 4m 이내 특수 공격은 지금과 같다.
- SpecialBreakAttack.asset은 옛 필드가 남아 있으니 저장 후 diff를 확인해.

바꾸지 않는 것
브레이크 누적·노출 시간, 링크 직접 타격 +60%, 합동 1인당 +25%, 게이지 소모 규칙, 특수 공격 피해량. 동료의 특수 공격 합류, 연쇄 궁극기, 링크 게이지는 만들지 마. 화면에 새 문구를 넣지 말고 리링크의 명칭·그림을 가져오지 마. 캐릭터 이름으로 분기하지 마.

검증
- 컴파일 오류 0건, 위 FaceStrip 검사와 CombatTuningPolicyTests, CompanionMovementTests, 상호작용 우선순위 검사. 원거리 후보 조건·돌진 시간(30·60·120fps)·노출 잠금의 새 EditMode 검사. 마지막 수정 뒤 영향받는 검사를 다시 돌려.
- 열린 Unity Editor 하나에서 uplay_*와 격리 저장으로: 게이지를 채워 2·3·4명 컷인과 빗나감을 촬영하고, 동료를 출처로 브레이크 피해를 주입해 약 10m에서 입력해 도착·타격·복귀를 촬영해. 벽 뒤, 높이 차, 대상 사망도 확인해. 다른 작업이 Editor를 쓰면 Play는 보류해.
- 컷인의 멋과 길이, 돌진 속도감, 카메라 멀미, 버튼을 뺏긴다는 느낌, 실물 패드 글리프는 사용자 테스트 대기로 남겨.
- Player·Addressables 빌드와 커밋은 하지 마.

마무리
docs/work-status/companion-combat.md에 결과와 근거를 먼저 기록하고, docs/wiki/combat.md의 "파티 연계 연출" 행을 고쳐 쓴 뒤 링크와 페이지 크기(24KiB 이하)를 확인해. 최종 답변에 화면과 문서 링크, 남은 사용자 확인 항목을 알려 줘.
```

## 한 단계만 맡길 때

```text
docs/전달용/party_link_presentation_next_prompt.md의 요청문을 읽고 이번 세션은 1단계(합동 컷인)만 진행해 줘.
```

단계를 서브 Agent에 넘기면 [위임 브리프](../../Tools/Harness/ROLES.md#위임-브리프)를 채워 전달한다. 1·3단계는 `PartyManager`·`PlayerCombat`을 함께 건드리므로 병렬로 돌리지 않는다.
