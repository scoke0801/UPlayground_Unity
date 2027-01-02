# 전투와 실행 데이터

판단은 BT, 수치는 GAS, 타이밍은 MotionSet이 소유한다. 무엇이 끝났고 무엇이 남았는지는 상태 문서의 「현재 상태」에 있다.

## 저작 기준

| 주제 | 문서 |
|---|---|
| 전투 공통 | [전투 저작](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md) · [Ability 계약](../../.claude/rules/gameplay-ability.md) · [GAS 명세](../../Assets/docs/Complete/GAMEPLAY_ABILITY_SYSTEM_SPEC.md) · [설계 목록](../../Assets/docs/design/combat/README.md) |
| 밸런스 | [밸런스 도구](../../Assets/docs/guide/BALANCE_DESIGNER_TOOL_GUIDE.md) · [레벨·등급 정책](../../Assets/docs/LEVEL_GRADE_COMBAT_BALANCE_POLICY.md) · [스탯 계산](../balanceguide/STAT_AND_LEVEL_BALANCE_GUIDE.md) |
| 무기 모션 | [모션 이식](../../Assets/docs/guide/WEAPON_MOTION_RETARGETING_GUIDE.md) · [무기 IK 설계](../WEAPON_IK_SYSTEM_DESIGN.md)(보조손 그립만 구현) |
| 사운드 | [사운드 셋업](../SOUND_SYSTEM_SETUP_GUIDE.md) |

## 몬스터와 보스

| 주제 | 문서 |
|---|---|
| 몬스터 BT 개선 | [상태](../work-status/monster-bt-improvement/STATUS.md) · [계열별 일대일 점검](../work-status/monster-bt-improvement/DUEL_REVIEW.md) · [사용자 테스트](../work-status/monster-bt-improvement/USER_TESTS.md) · [설계](../../Assets/docs/design/combat/monster/MONSTER_BT_BEHAVIOR_IMPROVEMENT_DESIGN.md) |
| 보스 첫 조우 | [상태](../work-status/boss-intro.md) |
| 보스 브레이크 구조 | [설계](../../Assets/docs/design/combat/monster/BOSS_BREAK_REWORK_DESIGN.html) |
| 흑기사 | [상태](../work-status/dark-knight.md) · [설계](../../Assets/docs/design/combat/monster/DARK_KNIGHT_DESIGN.md) |
| 그리핀 | [보스전](../work-status/griffin-boss.md) · [보스 연결](../work-status/griffin-boss-encounter.md) · [회전 공격](../work-status/griffin-spin.md) · [설계](../../Assets/docs/design/combat/monster/GRIFFIN_BOSS_DESIGN.md) |
| 드래곤 3종 | [상태](../work-status/dragon-bosses.md) · [설계](../../Assets/docs/design/combat/monster/DRAGON_BOSSES.md) |
| 드라이어드 | [일반 개체 전투](../work-status/dryad-combat.md) · [모션](../work-status/dryad-motion.md) · [보스](../work-status/dryad-boss.md) · [보스 설계](../../Assets/docs/design/combat/monster/DRYAD_BOSS_DESIGN.md) |
| 숲의 수호자 | [상태](../work-status/forest-warden-boss.md) · [설계](../../Assets/docs/design/combat/monster/FOREST_WARDEN_BOSS_DESIGN.md) |
| 샌드웜 | [상태](../work-status/sandworm.md) · [설계](../../Assets/docs/design/combat/monster/SANDWORM_CONCEPT.md) |
| 보물상자 미믹 | [상태](../work-status/mimic.md) · [설계](../../Assets/docs/design/combat/monster/MIMIC_DESIGN.md) |
| 슬라임·달팽이·트렌트 | [슬라임](../work-status/slime.md) · [거대 달팽이](../work-status/giant-snail.md) · [그루터기 트렌트](../work-status/stump-treant.md) |
| P09 적 무기 | [단계별 무기](../work-status/p09-arsenal.md) · [상위 창병](../work-status/p09-spear.md) |
| 범위 공격 예고 | [상태](../work-status/aoe-telegraph.md) · [설계](../../Assets/docs/design/combat/AOE_TELEGRAPH_DESIGN.html) |
| 궁수 화살 높이 | [상태](../work-status/archer-projectile/STATUS.md) |
| 렉돌 | [상태](../work-status/actor-ragdoll.md) · [스킬](../../.claude/skills/uplayground-ragdoll/SKILL.md) |

## 플레이어와 동료

| 주제 | 문서 |
|---|---|
| 전투 퀄리티 업 | [검토와 우선순위](../work-status/combat-quality-review.html) |
| 무기 정체성 | [무기 9종 설계](../../Assets/docs/design/combat/player/WEAPON_IDENTITY_DESIGN.html) · [무게와 타임스케일](../../Assets/docs/design/combat/player/WEAPON_IDENTITY_DESIGN.html#weight) · [모션 제작 목록](../../Assets/docs/design/combat/player/WEAPON_IDENTITY_DESIGN.html#motion) · [별도 세션 요청문](../../Assets/docs/design/combat/player/WEAPON_IDENTITY_DESIGN.html#prompt) |
| 조작감·타격감 | [상태](../work-status/combat-feel.md) · [설계](../../Assets/docs/design/combat/COMBAT_FEEL_DESIGN.md) · [리링크 조사](../../Assets/docs/design/combat/RELINK_COMBAT_RESEARCH.md) |
| 전투 구도 | [화면 분석](../../Assets/docs/design/combat/encounter/RELINK_COMBAT_COMPOSITION_ANALYSIS.md) |
| 모션 레퍼런스 | [12명 방향 초안](../../Assets/docs/design/combat/player/COMBAT_MOTION_REFERENCE_DRAFT.md) |
| 카타나 | [전투 정의](../work-status/katana-combat.md) · [설계](../../Assets/docs/design/combat/player/KATANA_COMBAT_DESIGN.md) · [공격 FX](../work-status/player-katana-fx.md) |
| 이동과 발 접지 | [상태](../work-status/locomotion.md) · [스킬](../../.claude/skills/uplayground-locomotion/SKILL.md) |
| 동료 동행과 파티 연계 | [상태](../work-status/companion-combat.md) · [동행 설계](../../Assets/docs/design/combat/player/COMPANION_COMBAT_DESIGN.md) · [연계 연출 설계](../../Assets/docs/design/combat/player/PARTY_LINK_PRESENTATION_DESIGN.md) · [동료 7명 등록](../work-status/party-seven.md) |
| 스킬 트리 | [상태](../work-status/character-skill-tree.md) · [설계](../../Assets/docs/design/combat/player/CHARACTER_SKILL_TREE_EXPANSION.md) |
| 가드·투사체 패리 | [가드](../work-status/guard-system.md) · [패리](../work-status/projectile-parry.md) · [패리 사용자 테스트](../work-status/projectile-parry/USER_TEST.md) |
| 무기별 투사체 VFX | [상태](../work-status/weapon-flight-vfx.md) |

## 궁극기

| 주제 | 문서 |
|---|---|
| 모션 | [캐릭터별 재제작](../work-status/weapon-signature/PER_CHARACTER_REBUILD.md) · [스킬](../../.claude/skills/uplayground-ultimate-animation/SKILL.md) · [설계](../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md) |
| 봄 만화 해방 | [승인된 8타 연출과 재생성 방법](../work-status/weapon-signature/PER_CHARACTER_REBUILD.md#봄-지팡이--만화-해방) |
| 시그니처 9종 | [상태](../work-status/weapon-signature/STATUS.md) · [사용자 테스트](../work-status/weapon-signature/USER_TESTS.md) |
| 얼굴 패널·컷인·카메라 | [상태](../work-status/weapon-ultimate-presentation/STATUS.md) · [사용자 테스트](../work-status/weapon-ultimate-presentation/USER_TESTS.md) · [카메라 복귀](../work-status/weapon-ultimate-presentation/CAMERA_RETURN_ANALYSIS.md) · [설계](../../Assets/docs/design/combat/player/WEAPON_ULTIMATE_PRESENTATION_DESIGN.md) |
| FX | [라온 납도](../work-status/raon-light-draw.md) · [라온 돌진](../work-status/raon-katana-ultimate-charge.md) · [설아 화살비](../work-status/seola-arrow-rain-fx.md) · [화린 회전](../work-status/doubleaxe-whirlwind-fx.md) · [대검](../work-status/weapon-signature/GREATSWORD_VFX_REVISION.md) |

## 성장과 밸런스

| 주제 | 문서 |
|---|---|
| RiverBasin 성장 | [구간 시뮬레이션](../work-status/region-progression-simulation.md) · [구간별 설계 상태](../work-status/river-basin-progression-balance.md) · [설계](../../Assets/docs/design/combat/RIVER_BASIN_PROGRESSION_BALANCE_DESIGN.md) |
| 몬스터 능력치 | [체력 보정](../work-status/item-economy-acceptance.md) · [지역 스켈레톤](../work-status/skeleton-stats.md) |

## 오류 수정과 조사

| 주제 | 문서 |
|---|---|
| 빌드 차단 | [MotionImpact](../work-status/motion-impact-build-fix.md) · [MotionWarp](../work-status/motionwarp-build-fix.md) |
| 잔상·MSAA 오류 | [상태](../work-status/afterimage-fauna-render-errors.md) |
| KINEMATION MotionWarping | [조사](../work-status/kinemation-motion-warping-investigation.md)(전투는 자체 MotionWarpController 유지) |
| 번개·천둥 SFX | [리소스](../work-status/lightning-sfx-resources.md) |

[위키 시작](README.md)
