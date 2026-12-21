# 권역 성장·전투 구간 시뮬레이션 (RiverBasin4km)

[전투 위키](../wiki/combat.md) · [밸런스 도구 지침](../../Assets/docs/guide/BALANCE_DESIGNER_TOOL_GUIDE.md#권역-성장-시뮬레이션) · [필드 몬스터 배치](river-basin-monsters.md) · [배치 명세 HTML](../../Assets/docs/design/content/RIVER_BASIN_MONSTER_PLACEMENT.html) · [레벨·등급 정책](../../Assets/docs/LEVEL_GRADE_COMBAT_BALANCE_POLICY.md)

## 현재 상태 · 2026-12-20 레벨 구간 재조정

**맵 레벨 구간을 Lv.1~50으로 다시 매겼다(사용자 결정, 향후 Lv.99까지 권역을 붙여 확장).** 권역 목표 레벨은 A 1~5 · W/P 6~12 · Q/ES 9~16 · M/D 16~26 · N 26~38 · IS 30~40 · F 38~50이다. 기존 배치 101건을 구간 안 상대 위치대로 옮기고 몬스터 77곳·265개체를 더했다(118 → 383). 12-14의 인간형 허용 권역 제한은 사용자 요청으로 뒤집었다. 인간형 계열에 `Enemy_P09`·`Enemy_Field`를 더하고 허용 권역을 전체로 바꿨다. 퍼글린·월식나방·리치·도롱뇽·드라이어드 계열도 추가했다. 보통 성향 서쪽 먼저 최종 Lv.47, 권역 도착 레벨은 새 구간 안이다. 단독 처치 시간은 전 권역 목표 안이지만 위험도 중앙값이 갱도 1.43·늪 1.38·섬 1.51·설산 1.55로 상한 1.35를 넘는다. 장비 밴드가 Lv.25까지만 있어 이후 유효 체력 성장이 멈춘 채 계산되기 때문이며, 밴드 확장이 남은 결정이다. 상세와 남은 위험은 [몬스터 확장](river-basin-monsters.md#2026-12-20-몬스터-확장과-레벨-구간-재조정). 아래 12-14 기록은 옛 구간(Lv.1~25) 기준이다.

## 이전 상태 · 2026-12-14

**파티 최고 레벨 기준 상한을 Unity에서 재검증하고 벤치 비율과 몬스터 4종 성장 규칙을 반영했다.** 실제 처치 경험치와 전투 체감은 사용자 테스트 대기다.

## 바꾼 것

### 레벨링

- **처치 경험치 = 몬스터 레벨 곡선 기준.** [MonsterRespawnSettingsSO](../../Assets/02.Scripts/Data/World/MonsterRespawnSettingsSO.cs) `CalculateKillExp(등급, 레벨)` = 그 레벨 필요 경험치 × 0.10 × 등급(약 0.6·일반 1·정예 2.75·보스 10). [MonsterRespawnManager](../../Assets/02.Scripts/Manager/World/MonsterRespawnManager.cs)가 배치·씬·재생성 개체에 주입한다. 설정은 [MonsterRespawnSettings](../../Assets/10.Datas/Balance/MonsterRespawnSettings.asset)(Addressables `Content_Data`, 키 `MonsterRespawnSettings`). `useLevelCurveKillExp`를 끄면 이전 동작.
- **레벨 차 경험치 보정(신규).** 캐릭터마다 `clamp(1 + 0.15 × (몬스터 레벨 − 캐릭터 레벨), 0.3, 2.5)`. 계수는 파티 성장 곡선 [LevelCurve_Default](../../Assets/10.Datas/Party/Growth/LevelCurve_Default.asset)([LevelCurveSO](../../Assets/02.Scripts/Data/Party/LevelCurveSO.cs))가 소유한다. 경로: [MonsterActor](../../Assets/02.Scripts/GameActor/Object/Monster/MonsterActor.cs)가 보상에 `sourceLevel`을 싣고 → [RewardManager](../../Assets/02.Scripts/Manager/Reward/RewardManager.cs) → `IPartyService.GrantBattleExpToRoster(amount, sourceLevel)` → [PartyManager](../../Assets/02.Scripts/Manager/Party/PartyManager.cs)가 캐릭터별 배율을 곱한다. 퀘스트 등 레벨 없는 보상은 배율 1이다. 낮은 레벨이 높은 몹을 잡으면 더 받고(늦게 합류한 동료·벤치가 따라잡음), 낮은 몹 반복 사냥은 효율이 떨어진다.

- **보너스 상한(악용 방지).** `LevelCurveSO.maxBonusLevelGap = 3`. 파티 최고 레벨 + 3을 넘는 몬스터는 그 레벨 몬스터의 경험치로 계산한다. Lv.5가 Lv.20 몹을 잡을 때 처치당 경험치가 적정 지역 대비 20배 → 2.9배, 재생성으로 +20레벨 된 몹은 1.8배로 묶인다. 지급 전 최고 레벨을 고정하고 상한 적용 후 레벨과 각 멤버 레벨의 차이로 보정한다.

### 전투 구간 배치

[배치 데이터](../../Assets/10.Datas/Map/Placement/) 4개 파일(`FieldEncounters`·`Interiors`·`Sandworms`·`ExternalCreatures`)과 [배치 명세 HTML](../../Assets/docs/design/content/RIVER_BASIN_MONSTER_PLACEMENT.html)을 함께 고쳤다. `FieldBosses`·`OpeningEncounter`는 건드리지 않았다(보스 등장 작업이 수정 중, 첫 여정은 온보딩 설계).

| 구분 | 내용 |
|---|---|
| 종 교체 27개체(새 GUID) | 설계 4.1의 "사람은 항구·가도"에 맞춰 허용 권역 밖 인간형을 지역 종으로. 채석장 Q01·Q02·Q04(거미·스켈레톤), 사막 D01·D04(사막 스켈레톤·임프), 늪 N01·N02·N04(늪 스켈레톤·임프), 외곽 섬 E04(강 스켈레톤), 항구 P04(강 임프·스켈레톤 궁수, 인간형 과다 해소). E03 배회 강적 `Griffin_Normal` → `Griffin_Elite`. 인간형 48 → 22. 미사용이던 `ImpDune`·`ImpMarsh` 첫 배치 |
| 레벨 다듬기 | Q01 5→6, E01 5→8, N01 12→10, N02 15→14, M01 10→11, M05 16→15, 동안 쪽 샌드웜 13→12 |
| 레벨 0 지정 | 샌드웜 8: Lv.12~15, 외래 크리처·늑대: Lv.16(아래 공통 성장 규칙 적용) |
| 접지·겹침 | 위치는 그대로이고 교체 종의 캡슐이 모두 기존 이하(인간형 r0.5/h2.0 → 임프 r0.35/h1.7, 스켈레톤·거미 r0.5/h2.0, 그리핀 동일)라 [기존 92개체 검증](river-basin-monsters.md#확인-근거)을 승계한다. 실제 모델 발끝·경사 이동은 사용자 확인 대기 |

### 배치 레벨과 동료 성장

- [PartyConfig](../../Assets/10.Datas/Party/PartyConfig.asset)와 시뮬레이션 프로필의 벤치 비율을 0.5에서 0.65로 높였다. 출전 비율은 1이다.
- Slime·Sandworm·FoeCreature·DitchDog의 MonsterActorProfileSO에 [MonsterScaling_Default](../../Assets/10.Datas/Stat/Generated/MonsterScaling_Default.asset)를 연결했다. 명시 레벨이 있는 12개체(2·8·1·1)와 같은 프로필을 쓰는 다른 배치·재생성에 영향을 준다. ApplyRuntimeLevel이 체력·공격력·강인도 등 기본 능력치를 다시 계산한다. 개별 AttributeProfile과 등급은 유지했다.

### 시뮬레이터

[RegionProgressionSimulator](../../Assets/02.Scripts/Data/Balance/RegionProgressionSimulator.cs) · [RegionCombatModel](../../Assets/02.Scripts/Data/Balance/RegionCombatModel.cs) · [전투 수치 제공자](../../Assets/02.Scripts/Tool/Editor/Balance/RegionCombatModelProvider.cs) · [프로필](../../Assets/10.Datas/Balance/RegionProgression_RiverBasin4km.asset)

- 처치 단위 경험치, 파티원별 레벨(라온 시작 · 릴리 첫길 합류 · 화린 항구 합류 벤치), 레벨 차 보정.
- 파티원 능력치 = 기본 프로필 + 레벨까지 받은 스킬 포인트를 트리 전체에 고르게 투자한 기대값 + 레벨 구간 장비 밴드(아이템 경제 `BalanceBands.csv`), 런타임 `CharacterEffectiveStatCalculator`로 접는다. 기본 루프 DPS는 라온 Lv.1 B1 = 82.13(아이템 경제 기준)으로 보정.
- 몬스터 = 런타임 `MonsterStatCalculator.CalculateAtLevel`. 처치 시간은 정책대로 **조작 캐릭터 단독** 기준으로 판정하고 파티(동료 DPS × 기여율 0.35) 값은 참고로 표시한다. 위험도 = 몬스터 1타 피해 ÷ 조작 캐릭터 유효 체력, Lv.1 일반 대비. 일반 등급만 0.75~1.35로 판정.
- 인접 급등은 높이 12m 이상 차이(다른 층)와 보스를 뺀다. 종 계열별 허용 권역과 한 계열 50% 초과(조우 묶음 2개 이상 권역)를 표시한다.

## 반복 결과 (보통 성향 = 조우 80%·보스 처치, 서쪽 먼저)

| 지표 | 시작(정의 보상) | 1차 곡선 보상 | 최종 |
|---|---|---|---|
| 최종 레벨 | 7 | 21 | **23** |
| 갱도·사막·늪·섬·설산 도착 | 6/6/6/7/7 | 10/12/14/16/18 | **11/13/15/18/20** |
| 벤치(화린) 설산 도착 | — | 13(주인공 18) | **18(20)** |
| 인접 레벨 급등(350m·5레벨) | 30(레벨 0 포함) | 10 | **0** |
| 허용 권역 밖 인간형 | — | 7권역 | **0** |
| 일반 단독 처치 시간(4종 변경 전) | — | — | **3.8~4.3초**(목표 3~6) |
| 정예·보스 단독(4종 변경 전) | — | — | **39~44초 · 105~119초**(목표 35~60 · 90~180) |
| 권역 위험도 중앙값(4종 변경 전) | — | — | **0.82~1.12**(약체 위주 채석장·갱도 0.43~0.44 제외) |

### 상한 적용 후 경로 비교

Unity에서 118개체를 읽어 계산한 주인공/화린의 최종 레벨이다. 0.65는 프로필 복제본에서 먼저 비교했다.

| 경로 | 보통 0.5 | 보통 0.65 | 본선 위주 0.65 | 완전 공략과 재사냥 1회 0.65 |
|---|---|---|---|---|
| 서쪽 먼저 | 23/19 | 23/20 | 13/11 | 25/23 |
| 남쪽 먼저 | 23/19 | 23/20 | 13/11 | 25/23 |
| 동쪽 먼저 | 22/19 | 22/20 | 13/11 | 24/22 |
| 늪·설산 먼저 | 18/7 | 18/8 | 11/5 | 23/9 |

- 서쪽 먼저에서 설산 진입 시 화린은 16 → 18, 주인공은 20이다. 첫길은 명시 레벨이 둘뿐이고 중앙값이 도착보다 3 높아 어려움이다. 서부숲부터 설산까지 적정이다.
- 돌진은 늪과 설산 진입 시 중앙값이 각각 12·11레벨 높다. 화린이 아홉 번째 권역인 항구에서 Lv.1로 합류할 때 주인공은 Lv.18이다. 남은 두 권역은 저레벨이다.
- 4종 변경 전 동료 포함 처치 시간은 단독의 약 74%(일반 2.8~3.3초, 보스 76~88초)다. 정책 목표(단독)는 바꾸지 않았다.
- 처치 경험치는 조우 비율을 곱한 기대값이다. 기준 DPS와 체력 목표가 같은 경제 모델에 묶여 있어 처치 시간은 모델 일관성 검사로만 본다.

## 남은 문제·결정

1. **본선 위주(조우 50%·보스 생략)는 후반부에서 여전히 벽(서쪽 먼저 설산 진입 Lv.11, 중앙값 +9)** 이다. 메인 줄거리가 성채까지만 저작돼 있고 RiverBasin 메인 퀘스트(`prepare`·`road`·`lake_shrine`) 경험치가 0이다. 이후 메인 퀘스트를 만들 때 레벨 곡선 1레벨분 안팎의 경험치를 넣는 방안은 추가 시뮬레이션이 필요하다.
2. 돌진 경로의 늦은 합류 격차가 10레벨이다. 합류 레벨 보정 정책은 미결정이다.
3. **`Griffin_Normal` 데이터 불일치.** 프로필 등급은 일반인데 개별 체력은 아이템 경제 보정 때의 정예값(3,548)이다. 배치 레벨을 받으면 일반 체력(약 380)으로 계산된다. 이번 배치에서는 E03을 `Griffin_Elite`로 바꿨다. 다른 사용처는 그대로다.
4. 명시 레벨이 없는 Mimic·StumpTreant·GiantSnail은 성장 규칙이 없다. 첫 여정의 기본 능력치를 유지했다.
5. 첫 여정의 식물 9/15 과다는 온보딩 설계로 유지했다.
6. 레벨 숫자는 몬스터 체력을 거의 바꾸지 않는다(Lv.1→20 +4%, 공격력 +57%). 플레이어 성장(DPS +21%, 유효 체력 +53%)과 맞물려 동레벨 위험도는 평평하지만, 레벨 차이가 체감 난이도를 크게 바꾸지는 않는다. 아이템 경제 TTK 검증이 이 곡선에 묶여 있어 바꾸지 않았다.

## 검증

- Unity 편집 모드에서 파티 최고 레벨 상한으로 4경로 × 3성향 × 2비율을 비교했다. 인접 급등 0건, 종 구성 경고 1건이다. 저장된 배치·프로필을 별도로 읽어 0.65의 최종 레벨 12쌍도 대조했다.
- 4종의 정의 → 프로필 → 공통 성장 규칙 GUID를 확인했다. 저장된 성장 곡선과 등급 계수로 계산한 예상 체력은 슬라임 Lv.1·8 약 370, 샌드웜 Lv.12~15 약 376~384, 외래 크리처·늑대 Lv.16 약 384다. 공격력 배율은 각각 1·1.21, 1.33~1.42, 1.45다. 실제 플레이 측정값이 아니다.
- 하네스 자체 검사 44건과 문서 링크 확인 통과. EditMode 요청은 다른 작업의 Play 전환과 겹쳐 실행 0건이다. 재조회 중에도 Editor가 사용 중이라 테스트와 변경 후 전투 시간 재측정은 미수행이다.
- 이전 기록은 EditMode 21건, 인계 메시지는 25건으로 다르다. 현재 결과와 구분한다.
- 이전 보상·파티 관련 기존 테스트 47/48 통과. 실패 1건 `CharacterSkillProgressionServiceTests.플레이어블_12명_트리는_선택형_세_분기와_실제_Ability를_유지한다`(설아 `Nenmir.Attack.TautString` Ability 누락)는 이번에 바꾸지 않은 스킬 트리·Ability 데이터 검사이며 원인은 조사하지 않았다.
- 미수행: Play에서 처치 경험치·레벨 차 배율 실측, 교체 종의 실제 접지·AI 동작, 전투 재미. **사용자 테스트 대기.**

### 직접 플레이 확인 절차

RiverBasin4km에서 조작 캐릭터와 벤치 동료의 레벨·누적 경험치를 기록하고 게임패드로 진행한다. 경험치 패시브와 다른 보상이 없는 상태에서 확인한다.

1. EXP-1. Lv.1 일반 몬스터를 잡는다. 같은 레벨 출전 캐릭터는 10을 받고 벤치에는 0.65 비율과 반올림이 적용돼야 한다. 미지급이나 중복 지급은 실패다.
2. EXP-2. 최고 레벨 5인 파티로 Lv.8과 그보다 높은 일반 몬스터 보상을 비교한다. 파티 레벨이 같으면 주인공 보상은 반올림 오차 내에서 같아야 한다.
3. STAT-1. 첫길 슬라임과 사막 샌드웜, 외래 크리처·늑대의 표시 레벨과 실제 체력, 피격 피해를 확인한다. 동레벨 일반 적에 비해 과도하게 오래 버티거나 한 번에 쓰러지면 위치·장비·레벨을 기록한다.

Player 검증 전 MonsterRespawnSettings 등록을 반영한 Addressables 재빌드가 필요하다. 이번 작업에서는 두 빌드 모두 실행하지 않았다.

## 다른 작업과 겹친 파일

`PartyManager.cs`(궁극기 합동 공격 작업 중)와 `MonsterActor.cs`(보스 등장 작업 중)에는 경험치 분배·보상 레벨 전달만 국소 수정했다. 후속 작업에서 PartyConfig의 벤치 비율만 변경했다. `FieldBosses`·보스 프로필·동료 코드는 건드리지 않았다. 배치 명세 HTML은 다른 작업의 W08 좌표 변경을 보존한 채 해당 행만 고쳤다.

## 후속 확장

말미 전투·톱니·동료 격차·저숙련 성향·재생성 효율·드랍 기대값 열을 추가했다. 구현·실행 결과는 [구간별 성장·전투 밸런스 설계 상태](river-basin-progression-balance.md#시뮬레이터-확장p1--구현-범위)에 있다.

## 다시 실행하는 법

툴 런처 → 게임플레이 / 밸런스 / 권역 성장 시뮬레이션 → [실행]. 경험치 비율·등급 배율은 `MonsterRespawnSettings`, 레벨 차 계수는 `LevelCurve_Default`, 파티·장비 밴드·합격 기준·종 규칙은 프로필 SO에서 고친다.
