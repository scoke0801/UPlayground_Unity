---
paths:
  - "Assets/02.Scripts/Ability/**"
  - "Assets/02.Scripts/Data/Ability/**"
  - "Assets/02.Scripts/Data/Editor/Ability/**"
  - "Assets/10.Datas/Ability/**"
  - "Assets/Tests/**/Ability/**"
---

# Gameplay Ability 계약

시스템 설명은 [GAS 명세](../../Assets/docs/Complete/GAMEPLAY_ABILITY_SYSTEM_SPEC.md)에 있다. 플레이어와 몬스터가 같은 구조를 쓰며 공격·스킬 데이터의 단일 소스는 `AbilitySetSO`다.

```text
CharacterModelData.abilitySet
→ ActorAbilitySystem / PlayerCombatAbilityDataView
→ GameplayAbilitySO.Variant
→ UPlayGroundMotionAbilityPayloadSO
→ AbilityAttackInfo.motionKey
→ ActorAnimator.TryResolveAbilityMotion
→ PlayerActorAnimationMotionSet(WeaponType) / ActorAnimationMotionSet.abilityMotions
→ MotionSetAsset
```

- `GameplayAbilitySO`가 활성화 조건, 비용, 쿨다운, Variant 선택을 소유한다.
- `AbilityAttackInfo.motionKey`가 모션을, `baseInfo`가 히트 페이즈 수치를 소유한다. 둘을 섞지 않는다. 히트 페이즈가 없는 모션 전용 Ability도 실행된다.
- `motionKey`는 독립 문자열이다. `abilityId`에서 `Actor.`/`Player.`/`Monster.`/`Boss.` 접두사를 뗀 형태로 쓴다(`Actor.Ent.Attack.1.01` → `Ent.Attack.1.01`). 신규 생성은 `AbilityAssetFactory.BuildMotionKey`를 쓴다.
- 실제 모션 연결은 `ActorAnimationMotionSet.abilityMotions`가 소유한다. 플레이어는 현재 `WeaponType` 세트에서 찾고 없으면 `NoWeapon`으로 넘어간다.
- 시퀀스형 궁극기는 `UPlayGroundUltimateAbilityPayloadSO`가 `UltimateSequenceAsset`을 소유한다. `UltimateSequenceAsset.motionSet`은 에디터 미리보기용이다.
- `PlayerSkillSlot`은 입력 슬롯일 뿐 공격 수치의 원본이 아니다.
- 몬스터 BT는 AbilitySet에서 `aiSelectable`인 Ability만 고른다.
- 제거된 `PlayerAttackDataSO`, Variant V1 직접 실행 필드, `AnimKey`·Ref 폴백, 일회성 마이그레이션 도구를 되살리지 않는다.

## 모션이 정해지지 않은 공격

맞는 모션이 없으면 임의로 연결하지 말고 Payload의 `AbilityAttackInfo.isMotionContentPending`을 켠다. AI 선택에서 빠지고 `AbilityDataValidator`는 Warning을 낸다. 이 Warning은 정상이므로 Error로 올리지 않는다. 모션을 연결할 때 표시도 끈다. 켜 둔 채 Key가 해석되면 `MonsterAbilitySetIntegrationTests`가 실패한다.
