# 전투와 실행 데이터

작업별 **현재 판정 한 줄**과 상태 문서 링크만 둔다. 2026-12-11까지 누적된 작업 기록 원문은 커밋 `fcb56f6a`의 이 파일에 있으며 현재 지시로 쓰지 않는다.

판단은 BT, 수치는 GAS, 타이밍은 MotionSet이 소유한다. 공격 실행 경로는 AbilitySet → GameplayAbility/Payload → MotionKey → 액터 MotionSet 매핑이다. `EnemyAttackDataSO`와 제거된 레거시 Resolver를 재도입하지 않는다.

## 정본

- [전투 저작](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md) — MotionWarp 설정(6.1)·MotionImpact 재베이크(6.2) 재발 방지 절차 포함 · [무기 모션 이식](../../Assets/docs/guide/WEAPON_MOTION_RETARGETING_GUIDE.md)
- [GAS 명세](../../Assets/docs/Complete/GAMEPLAY_ABILITY_SYSTEM_SPEC.md)
- [밸런스 도구](../../Assets/docs/guide/BALANCE_DESIGNER_TOOL_GUIDE.md) · [레벨·등급 정책](../../Assets/docs/LEVEL_GRADE_COMBAT_BALANCE_POLICY.md)
- [스탯 계산 가이드](../balanceguide/STAT_AND_LEVEL_BALANCE_GUIDE.md): 실제 `ActorStatContainer`·소비 코드와 대조한다. 과거 공격 필드를 새 계약으로 복구하지 않는다.
- [사운드 셋업](../SOUND_SYSTEM_SETUP_GUIDE.md): 참고 자료. 현재 Mixer·Addressable·서비스 계약과 대조 후 사용한다.
- [무기 IK 설계](../WEAPON_IK_SYSTEM_DESIGN.md): 코드에는 Phase 0 보조손 그립만 있다([구현](../../Assets/02.Scripts/GameActor/Component/Player/WeaponIKController.cs)).
- 분야별 설계·상태 문서 목록은 [설계 문서 분류](design-folder-map.md)의 전투 행. 구 [전투 밸런스 툴 문서](../_archive/combat/COMBAT_BALANCE_TOOLS_GUIDE.md)는 역사 비교용이다.

## 몬스터

| 대상 | 현재 판정 | 상태 문서 |
|---|---|---|
| 액터 렉돌(시체·피격 부위 임팩트) | 등록 196개 ID 전부와 미등록 SakuraDragon 포함 프리팹 187개 적용. EditMode 31건 통과, [평지 물리 748회](../work-status/evidence/actor-ragdoll/physics.csv) 동결·복원 확인. 샌드웜·사쿠라 드래곤·소울이터 재검사. 미등록 WoodlandWolf 원본 누락. 실제 입력·경사면·타격감 사용자 테스트 대기 | [적용 스킬](../../.claude/skills/uplayground-ragdoll/SKILL.md) · [작업 상태](../work-status/actor-ragdoll.md) |
| 드래곤 3종 | 우서퍼·테러브링어·소울이터 액터와 3단계 지상 BT, 공격 18개 연결. Unity BT 검사 통과, 실전 사용자 테스트 대기 | [작업 상태](../work-status/dragon-bosses.md) · [설계](../../Assets/docs/design/combat/monster/DRAGON_BOSSES.md) |
| 임프·퍼글린 지역형 8종 | 지역별 속성·성장·브레이크·행동 조정. 동레벨 예상 처치 시간 72건 통과, 실전 사용자 테스트 대기 | [지역형 전투 능력치](../work-status/quaternius-asset-survey.md#지역형-전투-능력치) |
| Griffin | 일반 바람과 모래 회오리의 중앙 이음선을 완화하고 [Unity 프리뷰](../work-status/evidence/griffin-boss/tornado-axis-softened.jpg) 확인. 실전 가독성 사용자 확인 대기 | [보스전 상태](../work-status/griffin-boss.md) · [설계](../../Assets/docs/design/combat/monster/GRIFFIN_BOSS_DESIGN.md) · [회전 공격](../work-status/griffin-spin.md) |
| 그리핀 보스 연결 | 별도 액터 `Boss_Griffin`(지상 AI·체력 구간·보스 BT)과 범용 3연속 직선 돌진 구현. Play에서 돌풍 1회·35% 돌진 발동 확인. 돌진 이동 실패(원인 미확정)와 피해 하향은 적용·재검증 대기 | [griffin-boss-encounter.md](../work-status/griffin-boss-encounter.md) · [설계](../../Assets/docs/design/combat/monster/GRIFFIN_BOSS_DESIGN.md#보스-구성) |
| Dryad | 꽃밭 시전의 [진홍빛 전신과 주변 번개 영상](../work-status/evidence/dryad-combat/dryad-lightning-windup.mp4) 확인. 전용 BT에 좌우 팔·빔·발밑 원형 AOE·회전 후퇴 연결, 꽃밭 예고의 꽃 문양과 빨간 게이지을 게임 카메라에서 확인. 격리 Play 촬영까지. 실제 타격·이동 타이밍 검증 미수행 | [dryad-combat.md](../work-status/dryad-combat.md) · [dryad-motion.md](../work-status/dryad-motion.md) |
| 필드 보스 첫 조우 | 흑기사 왼손 접촉점과 소울이터 입 안 발광점에 효과를 맞췄다. 6종 모두 최종 구도에서 각자의 대기 모션을 2초 보여준 뒤 암전. Unity 60fps 프리뷰 확인. 우서퍼·테러브링어는 고정 배치 없음. 실전 사용자 테스트 대기 | [영상과 전후 비교](../work-status/boss-intro.md#등장-영상) · [상태와 시안](../work-status/boss-intro.md) |
| 흑기사 보스 | BossyEnemy 모션·2페이즈 BT·검격 굴절 연결. 프리뷰와 입자 검사 통과, 실전 사용자 테스트 대기 | [상태](../work-status/dark-knight.md) · [설계](../../Assets/docs/design/combat/monster/DARK_KNIGHT_DESIGN.md) |
| 만개한 드라이어드 보스 | 일반 개체와 분리한 3페이즈 보스(`Boss_Dryad`) 데이터·BT·등록 완료. 실행 검증 미수행, 월드 배치·보스 체력바 없음 | [dryad-boss.md](../work-status/dryad-boss.md) · [설계](../../Assets/docs/design/combat/monster/DRYAD_BOSS_DESIGN.md) |
| 범위 공격 예고(AOE 텔레그래프) | 원형 AOE 기본 방침 반영. 전용 문양과 빨간 게이지, 문양 없는 기본 표시까지 게임 카메라 확인. 동료 예고 반응 주입 시험 확인, 실전 회피 검증 대기 | [aoe-telegraph.md](../work-status/aoe-telegraph.md) · [설계](../../Assets/docs/design/combat/AOE_TELEGRAPH_DESIGN.html) |
| 샌드웜 | 클립 8종·돌파 예고 연결, 사막 여덟 지점 근접 런타임 배치. 사구 회피·반격 조작감 사용자 테스트 대기 | [sandworm.md](../work-status/sandworm.md) · [설계](../../Assets/docs/design/combat/monster/SANDWORM_CONCEPT.md) |
| 보물상자 미믹 | 위장·공개·추격·공격 3종·전용 피격/사망 연결. TPS 미술·타격감 대기 | [mimic.md](../work-status/mimic.md) · [설계](../../Assets/docs/design/combat/monster/MIMIC_DESIGN.md) |
| 슬라임·달팽이·트렌트 | 액터 ID 발급, 락온·이동·기본 공격·사망 연결. 스탯 프로필 연결 남음 | [slime.md](../work-status/slime.md#초반-초지-전투-연결) · [giant-snail.md](../work-status/giant-snail.md) · [stump-treant.md](../work-status/stump-treant.md) |
| 숲의 수호자 보스 | 1단계 장판 기믹 구현, 브레이크 우회 결함 수정. 실제 키 입력 저지 대기 | [forest-warden-boss.md](../work-status/forest-warden-boss.md) · [설계](../../Assets/docs/design/combat/monster/FOREST_WARDEN_BOSS_DESIGN.md) |
| 몬스터 BT 개선 | P0~P2a 구현·자동 검사 통과, Staff 원거리 확장 연결. **P3~P5 미구현**(P2a 사용자 검수 선행), 페이크 공격 보류 | [STATUS](../work-status/monster-bt-improvement/STATUS.md) · [직접 테스트](../work-status/monster-bt-improvement/USER_TESTS.md) · [설계](../../Assets/docs/design/combat/monster/MONSTER_BT_BEHAVIOR_IMPROVEMENT_DESIGN.md) |
| 궁수 화살 높이 | 발사점·조준 데이터 수정. Unity 정상 컴파일·실제 경사 교전 검증 대기 | [archer-projectile/STATUS.md](../work-status/archer-projectile/STATUS.md) |

## 플레이어·무기

| 주제 | 현재 판정 | 상태 문서 |
|---|---|---|
| 캐릭터별 스킬 트리 | 12명 독립 성장·기술 장착·궁극기 기본 지급·저장 이전 반영. 관련 EditMode 통과, 실전 조작과 밸런스 사용자 테스트 대기 | [상태](../work-status/character-skill-tree.md) · [설계](../../Assets/docs/design/combat/player/CHARACTER_SKILL_TREE_EXPANSION.md) |
| 전투 조작감·타격감 | P0~P3 적용. 약 3타·타격 강약·정밀 마무리·회피 복귀·동료 응답 관련 EditMode 151건 통과. 전체 Ability·워프 오류 별도, F01~F10 사용자 테스트 대기 | [상태·검증](../work-status/combat-feel.md) · [설계](../../Assets/docs/design/combat/COMBAT_FEEL_DESIGN.md) · [리링크 조사](../../Assets/docs/design/combat/RELINK_COMBAT_RESEARCH.md) |
| 카타나 전투 정의 | P1~P4 반영. 아린·라온 반복 후 마무리 Play 확인, 설아 검사 실패·처형 체감 대기 | [katana-combat.md](../work-status/katana-combat.md) · [설계](../../Assets/docs/design/combat/player/KATANA_COMBAT_DESIGN.md) |
| 전체 액터 이동 | 사용자 요청으로 중단. 일반 116개·무기표 18개 중 대기 43셋·보류 22셋·불필요 69셋, 등록 446/534개 설정 연결. 사선 벽 달리기 0.39배 → 걷기 1배. 대검·검방패 4셋 175조합 중 발끝 173조합의 95백분위 87.62→46.44mm. 운반 4셋 168행 80.95→0.59mm. 야생동물 적용 10종, 회피 초과 9→3종. NPC 생성 수정 후 관련 18/18, 전체 재시험 전. 전진 전용 12셋 초안 미적용 | [작업 상태](../work-status/locomotion.md) · [전수표](../work-status/evidence/locomotion/coverage7/totals.csv) · [대검](../work-status/evidence/locomotion/heel-pilot/summary.json) · [특수 리그](../work-status/evidence/locomotion/skin-space/rigs.tsv) · [벽·교전 기록](../work-status/evidence/locomotion/field-4/summary.json) · [운반](../work-status/evidence/locomotion/cargo/carry-combined.tsv) · [야생동물](../work-status/evidence/locomotion/wildlife-ten/inventory.json) · [월식나방](../work-status/evidence/locomotion/moon-loop/moon-closed.csv) · [벽 영상](../work-status/evidence/locomotion/wall-first/wall-first.mp4) |
| 동료 동행 전투 | [보행 보정 스킬](../../.claude/skills/uplayground-locomotion/SKILL.md) 등록·전후 기록 재검증. [임프 발 접지](../work-status/companion-combat.md#임프-발-접지) — 실측 보폭·발 고정, 이동 가감속·재생 상한 1.3배 적용. [실전](../work-status/evidence/companion-combat/imp-pace-play.mp4) · [추격 전후 비교](../work-status/evidence/companion-combat/imp-pace-comparison.mp4). EditMode 181건 통과. 추격 압박·급반전 체감 대기. [보행과 무기 판정](../work-status/companion-combat.md#보행과-무기-판정) — 몬스터·동료 걸음 주기와 이동 방향 보정, 아군 부착형 판정 35cm 확대. 적 판정 유지. EditMode 176건 통과, 실전 사용자 테스트 대기. 개인별 부활 링·약공격 홀드 반영, 화면·입력 사용자 테스트 대기. 공격 위치 접근·제자리 회전 수정, EditMode 86건 통과. MCP 13초씩 비교 시 동료·임프 정지 중 대기 자세 회전 101→0프레임, 짧은 대기 15→7회. 양방향 타격·가드 FX, 원형 예고 회피와 정지 경계 보정 적용. 주입 시험 재출발 5→0회. 동료 공격과 몬스터 근접 조준 워핑 적용. 관련 EditMode 97건 통과. MCP로 동료 16구간·검병과 임프 10구간 확인. 다른 체형·지형 접촉 사용자 테스트 대기. 이전 격리 48초에서 같은 적 접근 중 급반전 0건. 자연 링크·합동 연출 체감 사용자 테스트 대기 | [보행 보정 후 전투](../work-status/evidence/companion-combat/stride-combat.mp4) · [확대 0.5배속](../work-status/evidence/companion-combat/stride-combat-slow.mp4) · [접근·회전 영상](../work-status/evidence/companion-combat/combat-footwork.mp4) · [검병](../work-status/evidence/companion-combat/warp-skeleton.mp4) · [임프 난전](../work-status/evidence/companion-combat/warp-party.mp4) · [워핑 적용 전 전투 29초](../work-status/evidence/companion-combat/companion-after.mp4) · [상태와 비교 영상](../work-status/companion-combat.md) · [아린 연계](../work-status/evidence/companion-combat/arin-counter.mp4) · [4인 난전](../work-status/evidence/companion-combat/party-pursuit.mp4) · [설계](../../Assets/docs/design/combat/player/COMPANION_COMBAT_DESIGN.md) |
| 무기별 투사체 VFX | 기본 모션 16개에서 비행 효과 해제, 활 기본 화살 복구. 데이터 확인, 플레이 미확인 | [작업 상태와 이전 영상](../work-status/weapon-flight-vfx.md) |
| 궁극기 모션 | 기존 12명 합성 모션 사용자 반려 후 구매 모캡으로 라온·레이네·설아 연결. 설아 회전 도약·만작 클로즈업·단발 착탄 [실전](../work-status/evidence/seola-airshot/SeolA-Dive-Gameplay.mp4) · [측면](../work-status/evidence/seola-airshot/SeolA-Dive-Side.mp4) 촬영, 사용자 테스트 대기 | [캐릭터별 재제작](../work-status/weapon-signature/PER_CHARACTER_REBUILD.md) · [설계](../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md) · [Blender 스킬](../../.claude/skills/uplayground-ultimate-animation/SKILL.md) |
| 궁극기 FX | 라온 발도 돌진, 화린 회전 FX 교체. 설아는 한 발 착탄과 충격파 실전 확인 | [라온](../work-status/raon-katana-ultimate-charge.md) · [설아](../work-status/weapon-signature/PER_CHARACTER_REBUILD.md#설아-bow) · [화린](../work-status/doubleaxe-whirlwind-fx.md) |
| 궁극기 얼굴 패널·컷인 | P0~P4 구현, 컷인 12종. 아린 사용자 통과, 나머지 미술 대기 | [STATUS](../work-status/weapon-ultimate-presentation/STATUS.md) · [설계](../../Assets/docs/design/combat/player/WEAPON_ULTIMATE_PRESENTATION_DESIGN.md) |
| 무기 9종 시그니처 | 궁극기 슬롯 연결 반영, PlayMode 12/13(보스 리안 1건 실패) | [STATUS](../work-status/weapon-signature/STATUS.md) · [SG 직접 테스트](../work-status/weapon-signature/USER_TESTS.md) |
| 가드 | 플레이어·몬스터 정면 방어와 몬스터 가드 브레이크 구현. 사용자 플레이 확인 대기 | [guard-system.md](../work-status/guard-system.md) |
| 투사체 패리 | P0~P4 구현·선택 검사 통과. 사용자 플레이 인수 대기 | [projectile-parry.md](../work-status/projectile-parry.md) · [PP 명세](../work-status/projectile-parry/USER_TEST.md) |
| MotionImpact·MotionWarp 빌드 차단 | 카타나 스킬 프로필 누락과 흑기사 걷기 태그를 고쳐 빌드 전 검사 5개 통과. Windows Player 재빌드 대기 | [motion-impact-build-fix.md](../work-status/motion-impact-build-fix.md) · [motionwarp-build-fix.md](../work-status/motionwarp-build-fix.md) |
| Katana 공격 FX | MotionSet 21개에 FX 24개. 실제 플레이 인수 대기 | [player-katana-fx.md](../work-status/player-katana-fx.md) |
| KINEMATION MotionWarping | 조사만. 전투 실행은 자체 MotionWarpController 유지 | [조사](../work-status/kinemation-motion-warping-investigation.md) |
| 무기 등록 클립 조사 | 원자료는 2026-11-13 output 정리로 삭제. 현행 에셋과 대조하려면 재조사 | — |

## 밸런스·환경 연동·사운드

| 주제 | 현재 판정 | 상태 문서 |
|---|---|---|
| 아이템·몬스터 체력 보정 | 146액터 체력 재베이크, TTK·기여도 검사 통과. 실전 품질 대기 | [item-economy-acceptance.md](../work-status/item-economy-acceptance.md) |
| 지역 스켈레톤 15종 | 일반 등급·속성·역할별 성장과 추격 배율 적용. 135건 예상 처치 시간 통과. EditMode 14건 통과, 그리핀 1건 실패. 실전 대기 | [능력치와 검증](../work-status/skeleton-stats.md) |
| 처치 경험치·레벨링·RiverBasin 전투 구간 | 파티 최고 레벨 +3 상한 시뮬레이션 확인. 벤치 65%와 4종 성장 규칙 반영. 보통 서쪽 Lv.23·돌진 Lv.18, 늦은 영입 격차와 본선 후반 난도 남음. Editor 점유로 재검사 보류, 실제 처치 보상 사용자 테스트 대기 | [region-progression-simulation.md](../work-status/region-progression-simulation.md) |
| RiverBasin 구간별 성장·전투 밸런스 설계 | 설계서·시뮬레이터 확장·프로필 수치(권역 목표·퀘스트 경험치) 반영 완료, 실제 118개체 실행(보통 24, 톱니 0/10·레벨로 불가). 본선 위주 벽은 구간 보스 포함 시 해소(16→23), 콘텐츠 저작 필요. 재생성 효율은 ②구간 초과. 골드·런타임 미구현, 사용자 플레이 판정 대기 | [상태](../work-status/river-basin-progression-balance.md) · [설계](../../Assets/docs/design/combat/RIVER_BASIN_PROGRESSION_BALANCE_DESIGN.md) |
| 불속성 부여 → 환경 점화 | 설계만. 런타임 미구현 | [상태](../work-status/reactive-environment.md#정규-월드-연결-확장-설계--2026-11-13) · [계약](../../Assets/docs/design/world-art/environment/REACTIVE_ENVIRONMENT_INTEGRATION.md#f-불속성-부여로-불-지르기) |
| 번개·천둥 SFX | CC0 5종 임포트. 게임 데이터 연결·청감 미수행 | [lightning-sfx-resources.md](../work-status/lightning-sfx-resources.md) |
| 잔상 텍스처·재질 오류 | 텍스처 조회와 추가 패스 복제 수정. 라온 궁극기 2회 재질 초과 0건. RF01과 시각 품질 사용자 확인 대기 | [afterimage-fauna-render-errors.md](../work-status/afterimage-fauna-render-errors.md) |

[위키 시작](README.md)
