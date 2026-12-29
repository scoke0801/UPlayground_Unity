# 본편 전투 후속 작업 — 플레이어 무기에 남은 기존 Trail 제거

Unity 본편에서 플레이어와 동료가 공격할 때 무기를 따라 생기는 기존 띠 모양 잔상을 제거해 줘. 속성을 부여하거나 공격 도중 교대해도 다시 나타나지 않아야 해. **베기는 날이 지나가는 면과 방향, 찌르기는 앞으로 파고드는 선과 끝점**이 보이게 하고, 둘은 반드시 다른 주효과를 사용해 줘. 실제 플레이에서 재현하고, 구현과 촬영 후 어색한 구간을 고쳐 같은 조건으로 다시 확인해 줘.

## 먼저 재현할 장면

1. 청운으로 무속성 평타 1·2타를 친 뒤 불 속성을 부여하고 같은 공격을 반복해 줘. 직전 검수에서 외부 효과 23종의 재생 99건 중 기존 무기 궤적이 함께 관측된 두 건은 불 속성 상태의 `Katana.Light.00`과 `Katana.Light.01`이었어. 각각 `SilkCut`과 `FrostEdge`는 정상 재생됐어. 이 기록만으로 다른 기술에 잔상이 없다고 판단하지 말고 현재 출전본을 다시 확인해 줘.
2. 청운 오의 `Katana.FinalArt`의 발도, 베기, 칼끝을 검집에 맞추는 순간을 정면과 옆에서 봐 줘. [Cheongun_LightDraw](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Cheongun/Cheongun_LightDraw.asset)에는 기존 입자 연출이 있어. 흰 띠가 남으면 발생원을 분리하고 오의 고유의 교차광과 타격 강조는 살려 줘.
3. 평타 또는 다단 기술 도중 교대해서 남은 공격을 수행하는 이전 캐릭터와 새 캐릭터를 동시에 봐 줘. 속성 부여·해제, 회피 취소, 무기 재장착, 풀 재사용 뒤에도 다시 확인해 줘.

## 코드에서 확인한 출발점

- [ActorWeaponTrailController.cs](../../Assets/02.Scripts/GameActor/Component/Common/ActorWeaponTrailController.cs)의 `StartAttackTrails`는 현재 속성 부여가 없고 `HasWeaponEffect`가 참일 때만 기존 궤적을 억제해. [BeginParticleEvent](../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_Particle.cs)의 `replacesWeaponTrail`이 없거나 모션이 비어 있어도 재생 경로로 들어가. 플래그가 없는 모션을 전부 누락으로 간주하지 말고 실제 공격과 준비·자세·복귀를 구분해 줘.
- `PlayAttackTrails`에서 속성별 INab `WeaponTrailEffect`와 [ActorWeaponTrailController.Blades.cs](../../Assets/02.Scripts/GameActor/Component/Common/ActorWeaponTrailController.Blades.cs)의 `BeginBlades`를 모두 확인해 줘. 후자는 런타임 메시 `칼날 궤적`을 만들며 날끝과 뿌리, 장착 무기, 소켓까지 사용해. Unity `TrailRenderer` 검색만으로는 찾을 수 없어. 속성 변경과 장비 갱신 때의 프리팹 교체·재활성, 지연 정지, 비활성화 시 정리도 추적해 줘.
- [SwapResidualAttackRunner.cs](../../Assets/02.Scripts/GameActor/Component/Player/SwapResidualAttackRunner.cs)는 재생 상태를 복원한 뒤 모션 인자 없이 `StartAttackTrails`를 호출해. [PlayerAttackState](../../Assets/02.Scripts/GameActor/State/Player/PlayerAttackState.cs), 차지 진입과 해제, 대시·점프·점프 대시 공격의 호출부까지 같이 확인해 줘. [EnemyAttackState](../../Assets/02.Scripts/GameActor/State/Enemy/EnemyAttackState.cs)도 같은 컨트롤러를 사용하므로 적 전용 연출은 보존해 줘.
- [속성 궤적 데이터](../../Assets/10.Datas/Resources/Combat/ElementalWeaponTrailLibrary.asset), 플레이어 모델과 무기 프리팹, [기존 저작 도구](../../Assets/02.Scripts/Editor/WeaponSignatureFxPolishAuthoring.cs)와 [비주얼 저작 도구](../../Assets/02.Scripts/Editor/WeaponSignatureVisualAuthoring.cs)도 확인해 줘. 재저작이나 캐시 갱신으로 되살아나지 않게 해 줘.

## 구현 범위

- [저장소 지침](../../AGENTS.md), [VFX 스킬](../../.claude/skills/uplayground-vfx/SKILL.md), [플레이 검증 스킬](../../.claude/skills/uplayground-playtest/SKILL.md)을 따라 줘. 이전 영상과 보고물은 용량 정리 대상이므로 현재 프로젝트의 `AbilitySetSO → AbilityAttackInfo.motionKey → MotionSet → 실제 프리팹`을 기준으로 조사해 줘. [이전 요청](webgame-combat-vfx-variation-prompt.md)은 연출 의도만 참고해 줘.
- 직전 적용 기준은 [Arsenal](../../Assets/03.Prefabs/Effects/Signature/Arsenal/) 23종, 모션 216개, 이벤트 316건이야. [Signature](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/) 밖의 Katana, Raon, UltimateRedesign 경로도 확인해 줘. [보유 목록](webgame-combat-vfx-inventory.csv)과 [지정한 FX 폴더](../../Assets/ExternalAssets/FX/)를 먼저 대조하고, 필요한 대체 효과는 구매 원본을 보존한 파생본으로 연결해 줘.
- 기존 띠가 비어 보이는 공격을 가리고 있었다면 실제 동작과 타격 시점에 맞춰 보완해 줘. 월영의 십자베기와 송곳니, 단홍의 섬광관통과 휘몰이, 청운의 발도 일섬과 파쇄참을 우선 비교해 줘. `Sword Slash`·`Slash_A/B` 계열과 `Prick` 계열의 구분을 유지해 줘. 무기별 방향·두께·길이·잔광을 맞추고 한 기술 안에서도 베기와 찌르기가 바뀌면 주효과를 나눠 줘.
- 속성 부여의 식별성은 전용 주효과의 색이나 날에 붙는 짧은 발광 등으로 유지해 줘. 풀 반환 시 색과 재질을 복구해 줘. 기존 띠의 투명도나 수명만 0으로 만들고 매번 생성·갱신하는 방식은 피하고, 불필요한 생성과 갱신 자체를 없애 줘. 공용 데이터와 컴포넌트는 남은 소비자를 확인한 뒤 정리해 줘.
- 전용 검광의 구성 입자, 활 화살·마력탄의 비행선, 조준 표식, 피격·지면 효과, 이동·회피 효과는 일괄 삭제하지 마. 피해량·타수·판정·캔슬·비용·쿨다운·입력과 청운의 손 소켓, 양손 파지, 납도 동작은 유지해 줘.

## 완료 확인과 전달

1. 쌍검·창·카타나·대검·도끼·검방패·활·지팡이의 평타, 강공격, 차지, 공중·대시 공격, 일반 기술과 오의를 조사해 줘. 각 경로의 대표 장면을 격리 Play에서 확인하고, 실제 연출이 비는 공격과 겹치는 공격을 고쳐 재촬영해 줘.
2. 무속성 및 불·물·자연·빛·어둠 부여와 해제, 교대 잔류 공격, 동료, 취소와 재시전에서 기존 무기 띠가 보이지 않고 기존 그리기 상태나 살아 있는 잔상이 남지 않는지 확인해 줘. `HasBladeStroke`에 더해 실제 메시 렌더러와 INab 인스턴스의 상태, 전용 효과의 활성 입자를 함께 기록해 줘. 적 공격은 변경 전후를 비교해 줘.
3. 청운은 평타 후 정지해 자연스럽게 전투가 끝나도록 기다리고, 자동 납도·오의 납도·납도 중 재공격을 확인해 줘. 은설의 유성시는 3초 이상 홀드하며 조준점을 옮기고 해제 시 한 번 발사, 회피 취소 시 발사 없음과 표식 정리를 확인해 줘.
4. [CombatElementTests](../../Assets/Tests/EditMode/Ability/CombatElementTests.cs), [SharedCombatEffectsTests](../../Assets/Tests/EditMode/Content/SharedCombatEffectsTests.cs), [PlayerCombatAbilityDataViewTests](../../Assets/Tests/EditMode/Ability/PlayerCombatAbilityDataViewTests.cs), [SignatureAbilityDataTests](../../Assets/Tests/EditMode/Ability/SignatureAbilityDataTests.cs)를 검토해 줘. 기존 연결을 강제하는 검사는 새 동작과 보존할 동작을 검증하도록 갱신하고, 재발 방지 검사를 추가해 줘. 작업 전후 같은 필터로 검사해 신규 실패를 구분해 줘. 직전 9개 검사군은 226건 중 219건 통과, 기존 실패 7건이었어.
5. 변경한 경로, 남겨 둔 효과와 이유, 실측 결과와 미검증 범위를 간단히 알려 줘. 소리 있는 기본 TPS 비교와 필요한 근접 장면만 짧게 남기고 원시 프레임·중간 영상·중복 보고물을 정리해 줘. 마지막에 **사용자 테스트 대기**와 확인할 입력 순서를 적어 줘. 커밋·푸시·Player 빌드·Addressables 빌드는 하지 마.

직전 EditMode 비교 필터는 `SignatureAbilityDataTests`, `PlayerCombatAbilityDataViewTests`, `PlayerStaminaDataTests`, `ProjectileAttackDataTests`, `CombatElementTests`, `ExplicitCollisionDetectionTests`, `MotionImpactTests`, `WeaponAimTests`, `SignatureMotionEventTests`야. `SharedCombatEffectsTests`는 이번에 추가로 확인해 줘.
