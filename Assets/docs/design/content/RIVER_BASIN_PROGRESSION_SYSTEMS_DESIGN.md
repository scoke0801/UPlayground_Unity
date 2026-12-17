# River Basin 4km 성장·경제·합류 구현 시스템 설계

- **상태** 설계 초안 · 2026-12-15. 코드·데이터는 변경하지 않았다. 구현은 사용자 승인 뒤 단계별로 진행한다.
- **목적** [구간별 성장·전투 밸런스 설계](../combat/RIVER_BASIN_PROGRESSION_BALANCE_DESIGN.md)와 [퀘스트 시나리오](RIVER_BASIN_QUEST_SCENARIO.md)가 요구하지만 현재 코드에 없는 시스템을 정한다. 각 시스템은 **현재 코드 → 변경 → 호환 → 검증** 순서로 쓴다.
- **표기** [코드]는 이번에 직접 읽어 확인한 사실, [설계]는 이 문서의 제안, [미확인]은 구현 착수 전 확인할 항목이다.
- **상태 문서** [작업 상태](../../../../docs/work-status/river-basin-progression-balance.md)

## 구현 진행

| ID | 상태 |
|---|---|
| S1 | **구현 반영(값 0)**. `PartyConfigSO.joinLevelBelowTop`, `PartyJoinLevelPolicy`, `PartyManager.InitializeLevelIfMissing` 연결. EditMode 통과. 기본값 0이라 게임 동작 변화 없음. 실제 값(3)은 ④·⑤ 합류를 쓸 때 사용자가 켠다 |
| S6 일부 | **구현 반영**. 시뮬레이터 합류 레벨 정책, 재생성 레벨 상승·경험치 배율·기준 레벨 모델 |
| S2 | **코드 구현 반영(기본값 감쇠 없음)**. `MonsterRespawnSettingsSO`에 경험치 기준 레벨·경험치 감쇠·드랍 확률 감쇠 필드와 `GetRespawnExpMultiplier`·`GetRespawnDropScale`, `ItemDropResolver.Resolve(…, dropChanceScale)`, `IItemService.GetDropItemList(table, scale)`(기본 구현 포함), `MonsterActor.SetRuntimeDropChanceScale`, `MonsterRespawnManager.ApplyLevelAndRewards` 연결. 설정 에셋 값은 아직 바꾸지 않았다(사용자 승인·보스 포함 퀘스트 후 켠다) |
| S3 | **코드 구현 반영(데이터 미반영)**. `ItemSO.vendorValue`, `MerchantEquipmentPricing`, `MerchantCatalogSO`의 장비 매입 설정(`BuysEquipment`·`TryGetSellUnitPrice`), `MerchantManager` 판매 경로, 상인 판매 UI 연결. 기본값은 매입 꺼짐·기준가 0이라 기존 거래 동일. **미반영**: 장비 103종 `vendorValue` 채우기, 제작 골드 비용, 정수 매입가 하향, 상인 카탈로그에서 매입 켜기(데이터 대량 수정은 사용자 확인 뒤) |
| S5 | **코드 구현 반영(데이터 미반영)**. FlowGraph `FlagCountCondition`(전역 플래그 N개 이상). 지역 공적 플래그 설정과 알현 그래프는 퀘스트 저작 때 만든다 |
| S4 | **부분 구현**: 추종 판정 정책 `EscortFollowPolicy`(따라가기·기다리기·복귀, 히스테리시스), 계약 `IEscortFollower`, FlowGraph `WaitEscortArriveNode`(도착 대기, 취소·종료 시 호송 종료). **미구현**: NPC 쪽 구현체. NPC 이동은 `NpcActorState`·`NpcBrain` 상태 전환과 KCC를 거쳐서 호송 상태 추가·전이 검증에 Play가 필요하다(아래 사유) |

## 0. 요약과 우선순위

| ID | 시스템 | 필요한 이유 | 코드 규모 | 데이터 위험 | 우선 |
|---|---|---|---|---|---|
| S1 | 합류 레벨 정책 | 늦게 합류한 동료가 시작 레벨이라 ④·⑤ 합류를 쓸 수 없다 | 작음(필드 1·분기 1) | 없음(기본 꺼짐) | 1 |
| S2 | 재생성 보상 감쇠 | ② 구간 재생성 경험치가 첫 처치와 같아 파밍이 이득이다 | 중간(설정 4필드·보상 2곳) | 없음(기본 꺼짐) | 2 |
| S3 | 골드 경제 | 판매·제작 비용이 없어 재화 수지가 닫히지 않는다 | 큼(상인·UI·생성기) | 중간(가격·레시피) | 3 |
| S4 | 호송 동행 | 화린·설아 합류 장면이 호송을 요구한다 | 큼(액터·흐름 노드) | 낮음 | 3 |
| S5 | 공적·알현 허가 | 알현 조건("두 곳 이상 + 소개")을 저장 가능한 상태로 만든다 | 작음~중간 | 낮음 | 2 |
| S6 | 시뮬레이터 후속 | 위 변경과 한계(재생성 레벨 상승·인원별 동료 격차)를 측정한다 | 중간(Editor) | 없음 | S1·S2와 함께 |

공통 원칙: **모든 새 필드의 기본값은 현재 동작과 같다**(꺼짐). 기존 저장은 그대로 복원된다. 수치는 SO에 두고 액터·권역 이름으로 분기하지 않는다. 구현은 [코드 작성 지침](../../guide/CODE_AUTHORING_GUIDE.md)과 [아키텍처](../../../../.claude/rules/architecture.md)의 asmdef 경계(Data는 Manager·Actor를 참조하지 않음, 하위 모듈에서 새 매니저 싱글톤 참조 금지)를 따른다.

## 1. S1 합류 레벨 정책

### 1.1 현재 코드

- [코드] `PartyManager.UnlockCharacter`(`Manager/Party/PartyManager.cs:518`)가 로스터에 추가하고 `InitializeLevelIfMissing`을 호출한다.
- [코드] `InitializeLevelIfMissing`(`:1575`)은 레벨이 없을 때만 `PartyMemberGrowthSO.initialLevel`(`Data/Party/PartyMemberGrowthSO.cs:141`, 기본 1)로 채운다. 이미 레벨이 있으면(이미 보유했던 캐릭터, 저장 복원) 건드리지 않는다.
- [코드] 합류자는 경험치를 소급 받지 않고, 이후 벤치 65%·레벨 차 보정(×0.3~2.5, 파티 최고+3 상한)으로 따라잡는다.
- [측정] 밸런스 시뮬레이션: 돌진 경로에서 항구 합류 동료 Lv.1, 주인공 Lv.18(10레벨 격차).

### 1.2 설계

`PartyConfigSO`에 필드 하나를 둔다.

| 필드 | 형 | 기본 | 의미 |
|---|---|---|---|
| `joinLevelBelowTop` | int(0 이상) | 0 | 0이면 현행. 양수면 새 합류자의 시작 레벨을 `max(initialLevel, 로스터 최고 레벨 − 값)`으로 한다. 레벨 상한을 넘지 않는다 |

변경 지점은 `InitializeLevelIfMissing` **한 곳**이다(신규 보유일 때만 로스터 최고 레벨을 읽는다). 초기 로스터 시딩(`InitializeRosterLevels`, 게임 시작)에서는 최고 레벨이 같아 영향이 없다. 권장 값 3(§12 밸런스 설계의 "합류 격차 3레벨 이내"). 캐릭터별 예외가 필요하면 `PartyMemberGrowthSO`에 `ignoreJoinFollow`를 두되 첫 구현에서는 두지 않는다.

- 합류 직후 스킬 포인트: 레벨당 1점 규칙이 그대로 적용되어 합류 시 `레벨−1`점을 받는다. 점수 소비 안내가 필요하면 기존 성장 안내(`FirstCompanionGuide`)에 위임한다 [미확인: 합류자가 점수를 많이 가진 채 시작해도 기존 UI가 안내하는지].
- 저장: 기존 레벨 저장 키를 그대로 쓴다. 신규 저장 항목 없음.

### 1.3 검증

- EditMode: ① `joinLevelBelowTop=0`이면 기존과 동일 ② 최고 레벨 18·값 3이면 15 ③ 최고 레벨이 낮아 `initialLevel`보다 작으면 `initialLevel` ④ 이미 레벨이 있는 캐릭터는 불변 ⑤ 레벨 상한 클램프.
- 시뮬레이터(S6)의 `JoinMembers`가 같은 정책을 따라야 한다.

### 1.4 위험

기존에 "유지"로 결정한 늦은 합류 격차(§13)를 뒤집는 설계다. 값 0으로 두면 아무 것도 바뀌지 않으므로 **④·⑤ 합류를 쓸 때만 켠다.** 켜면 합류 보상(캐릭터 육성 시간의 즐거움)이 줄어든다는 반론이 있어, 값은 합류 장면이 "오래 혼자 싸운 흔적"으로 설명하는 사정과 맞춰야 한다.

## 2. S2 재생성 보상 감쇠

### 2.1 현재 코드

- [코드] `MonsterRespawnManager.ApplyLevelAndRewards`(`Manager/World/MonsterRespawnManager.cs:553`)가 재생성 개체에 `ComputeTargetLevel`(`:589`) 레벨을 적용하고, 레벨 곡선 보상이 켜져 있으면 `Settings.CalculateKillExp(grade, targetLevel)`로 경험치를 준다.
- [코드] 목표 레벨 = 배치 레벨 + `floor(경과일 × levelUpPerGameDay 0.5)` + `floor(재생성 횟수 / respawnCountPerLevel 3)`, 상한 +20(`:589~600`). 즉 **재생성할수록 레벨이 오르고 경험치도 오른다.** 감쇠 없음.
- [코드] 첫 배치 개체는 `ApplyPlacedKillReward`(`:577`)로 같은 곡선을 쓴다.
- [코드] 드랍은 몬스터 정의의 `EffectiveDropTable`이 정하고, 재생성 여부를 반영하지 않는다(`MonsterActor.cs:1540`에서 표를 잡는다).
- [측정] 재생성 한 바퀴 ÷ 첫 처치 경험치: 보통 성향 ② 구간 남부항구 1.00·동안 1.01·채석장 0.85, ③~⑤ 0.09~0.29(재생성 레벨 상승 미반영).

### 2.2 설계

`MonsterRespawnSettingsSO`에 감쇠 필드를 둔다. 기본값은 감쇠 없음이다.

| 필드 | 기본(현행) | 제안 | 의미 |
|---|---|---|---|
| `respawnExpUsesBaseLevel` | false | true | 재생성 경험치를 배치 레벨로 계산 |
| `respawnExpFirst` | 1 | 0.5 | 첫 재생성 개체의 경험치 배율 |
| `respawnExpDecayPerCount` | 1 | 0.8 | 재생성 횟수가 늘 때마다 곱하는 값 |
| `respawnExpFloor` | 1 | 0.2 | 배율 하한 |
| `respawnDropScaleFirst` / `Decay` / `Floor` | 1/1/1 | 0.8/0.9/0.5 | 드랍 확률 배율(§2.4) |

**경험치 기준 레벨(측정으로 추가된 결정).** 재생성 레벨 상승식이 경험치까지 올리는 것이 실제 문제다. 시뮬레이터에서 레벨 상승(10게임일 가정)을 반영하고 첫 재생성 배율 0.5를 곱해도 재생성 효율이 첫 권역 2.97, 남부항구 1.44, 채석장 1.48로 상한 0.5를 크게 넘었다(낮은 레벨 몬스터가 +5레벨 오르면 필요 경험치 곡선이 가파르다). 그래서 **재생성 경험치는 올라간 레벨(`targetLevel`)이 아니라 배치 레벨(`state.baseLevel`)로 계산**한다. 능력치·위험은 올라간 레벨 그대로라 "위험은 오르고 보상은 오르지 않는" 방향이다. 필드 `respawnExpUsesBaseLevel`(bool, 기본 false=현행)로 둔다.

경험치 배율 `m(n) = max(floor, first × decay^(n−1))`, n = `state.respawnCount`(1부터). `ApplyLevelAndRewards`의 경험치 계산 직후에 곱한다. 첫 배치 개체(`ApplyPlacedKillReward`)는 곱하지 않는다. 재생성 횟수는 이미 `MonsterRespawnState`에 저장되므로 신규 저장이 없다.

**제안 값의 근거.** ② 구간 재생성 비율 0.82~1.0에 첫 재생성 0.5를 곱하면 0.41~0.50으로 상한 0.5 안이다. 이 값은 재생성 레벨 상승(경험치 증가)을 더하지 않은 근사이므로 S6의 확장 모델로 다시 확인한다 [대기].

### 2.3 레벨 상승과의 관계

감쇠가 있어도 재생성 개체의 레벨은 계속 오른다(위험도 압박 유지). 이는 "같은 곳을 반복하면 점점 보람이 적고 위험은 올라간다"는 의도다. 레벨 상승 자체를 줄이는 변경은 하지 않는다.

### 2.4 드랍 확률 배율

[설계] `MonsterActor`에 런타임 `DropChanceScale`(기본 1)을 두고, 드랍 추첨이 `dropItems`의 `rate`와 가중 그룹의 "아무것도 안 줄" 확률에 곱한다. 가중 그룹은 `noDropWeight`를 `sumW × (1−p·s) / (p·s)`로 환산한다(p = 현재 드랍 확률). 재료·장비를 구분하지 않는다. [미확인: 실제 추첨기(`ItemDropResolver`)의 호출 지점과 시그니처. 구현 전에 읽고 맞춘다.]

**재료 병목과의 균형.** 첫 처치 드랍만으로는 방어구 한 세트도 빠듯하다(첫 처치 장비 기대 약 13개). 드랍 배율을 낮추면 파밍 의존이 더 줄어든다. 따라서 드랍 배율은 **경험치 배율보다 약하게**(하한 0.5) 둔다. 재생성 한 바퀴의 재료 기대값이 첫 처치의 40~80%가 되게 하고, 시간당 효율은 게임 시간 척도(재생성 간격 240~720분이 실제 몇 분인지)를 측정한 뒤 정한다 [대기].

### 2.5 검증

- EditMode: 배율 곡선(n=1,2,5,큰 수의 하한), 기본값에서 기존 보상과 동일, 첫 배치 개체 불변.
- Play 확인(사용자): 같은 몬스터를 재생성으로 세 번 처치해 경험치가 줄고 레벨이 오르는지, 저장·복원 후 횟수가 이어지는지.

### 2.6 위험

플레이어가 재생성 사냥으로 막힌 구간을 우회하는 방식을 막는 변경이므로, 본선 위주 경로가 보스를 포함하도록 퀘스트가 바뀌기 전에 켜면 일부 플레이어가 레벨 부족으로 정체할 수 있다. 켜는 순서는 **보스 포함 퀘스트 → 감쇠** 순이다.

## 3. S3 골드 경제

### 3.1 현재 코드

- [코드] 상인 거래는 품목별 오퍼다. `MerchantCatalogSO.TryGetOffer(itemId)`로 오퍼를 찾고(`Data/Merchant/MerchantCatalogSO.cs:68`), `MerchantManager.TrySell`(`Manager/Item/MerchantManager.cs:191`)은 **오퍼가 있는 아이템만** 판매한다. 장착 중이면 `EquippedItem`을 돌려준다.
- [코드] 제작 비용은 `RecipeData.costType`(Free/Gold)·`costAmount`로 **이미 지원**한다(`Data/Crafting/RecipeData.cs:22`). 레시피 CSV 임포터도 Gold 열을 읽는다.
- [코드] 몬스터 직접 골드(`goldReward`) 필드가 있고 재생성에서 `goldPerLevelRate`로 스케일한다(`MonsterRespawnManager.cs:563`). 그러나 `Assets/10.Datas`의 1,171개 정의가 모두 0이다(양수 0건). 즉 **구조는 있으나 쓰지 않는다.**
- [코드] `ItemSO`에는 가격·가치 필드가 없다.

### 3.2 설계

| 구성 | 변경 | 코드 |
|---|---|---|
| (a) 장비 판매가 | `ItemSO.vendorValue`(int, 0 = 매입 불가). 값은 [경제 설계 7-4](ITEM_ECONOMY_BALANCE_DESIGN.md)의 밴드·단계표로 생성기가 채운다 | `ItemSO` 필드 1 |
| (b) 장비 일괄 매입 | `MerchantCatalogSO`에 `buysEquipment`(bool, 기본 false)·`equipmentBuyRatio`(0~1, 기본 1). `TryGetOffer`가 없으면 장비의 `vendorValue`로 가상 오퍼를 만든다 | 카탈로그 필드 2, `TrySell`·`GetSellAvailability` 분기 |
| (c) 롤 가산 | 매입가 = `vendorValue × (1 + 0.08 × 롤 랭크 합) × equipmentBuyRatio`. 롤 랭크는 아이템 인스턴스에서 읽는다 | 계산기 1개 [미확인: 인스턴스가 롤 랭크 합을 노출하는지] |
| (d) 제작 골드 | 레시피 `costType=Gold`, `costAmount`를 생성기로 채운다(코드 변경 없음) | 데이터 |
| (e) 정수 매입가 | 기존 상인 오퍼의 정수 매입가 18→4 하향 | 데이터. 사전 확인: 퀘스트·대화가 정수 판매를 전제하는가 |
| (f) 판매 UI | 상인 판매 목록에 "오퍼 없음 장비"를 표시하고 가격을 보여 준다 | `UI_Scene_Merchant` 수정 |
| (g) 몬스터 직접 골드 | 계속 0으로 둔다(이중 계산 방지) | 변경 없음 |

장착 중 아이템은 지금처럼 팔 수 없다. 판매는 한 트랜잭션(슬롯 제거 + 골드 지급 + 실패 시 복원)으로 현행 `TrySell` 구조를 유지한다.

### 3.3 값 산정

값은 [아이템 경제 설계 §7](ITEM_ECONOMY_BALANCE_DESIGN.md)을 그대로 쓴다. 장비 판매가(단계 0 → 3): B1 25→55, B2 70→145, B3 180→360(무기 ×1.5). 제작 골드(슬롯 I/II/III 합): B1 190, B2 620, B3 1,630. 무기 승급: B1→B2 400, B2→B3 1,000(B3은 B4를 도입하지 않으므로 승급 없음). 이 값은 [설계] 기대값이며 실제 세션 유입은 사용자 플레이로 확인한다 [대기].

### 3.4 단계

1. `vendorValue`·카탈로그 필드 추가(기본값으로 기존 동작 유지), 매입 계산기, 단위 테스트.
2. 기존 CSV 생성기(`BalancedEquipment.csv` 흐름)에 `vendorValue` 열을 추가해 장비 103종에 반영.
3. 상인 한 곳에서 시험 → 판매 UI → 나머지 상인.
4. 제작 골드·정수 매입가는 데이터 단계(사전 확인 선행).

### 3.5 검증·위험

- EditMode: 매입가 계산, 오퍼 있는 아이템·없는 장비·장착 중·인벤토리 가득 참·골드 상한, 실패 시 복원.
- 위험: 매입가를 잘못 정하면 장비 판매만으로 제작 비용이 즉시 채워지는 루프가 생긴다. 판매가 : 제작 비용 = 1 : 1.4~2 [설계 7-4]를 시뮬레이터(S6)의 골드 입력으로 먼저 확인한다. 정수 매입가 하향은 기존 상인 거래를 바꾸므로 퀘스트·대화 의존 검색이 선행이다.

## 4. S4 호송 동행

**보류 사유(2026-12-16).** 호송은 설아 합류 장면 하나만 필요로 하고, 그 장면의 NPC(짐꾼)·길·위치가 정해지지 않았다. 컨트롤러는 길 찾기 실패, 쓰러짐, 씬 이동, 저장 복원을 실제 Play에서 확인해야 하는데 에디터가 다른 세션의 Play로 반복 점유돼 확인할 수 없었다. 확인 없는 구현을 완료로 보고하지 않기 위해, 설아 합류 장면의 NPC와 경로가 확정되면 구현한다. 그 전까지 설아 장면은 "짐꾼 위치까지 걸어가 짐 회수" 같은 `ReachLocation`·`ItemDeliver` 목표로 대체할 수 있다.

### 4.1 현재 코드

- [코드] 호송·동행 NPC 코드가 없다(`Escort`·`호송`·`FollowPlayer` 검색 0건). `NpcActorState`는 Idle·Talk·Wander뿐이다.
- [코드] 영입 조우 프레임이 있다: `Gameplay/Encounter/Recruitment/RecruitmentEncounterAnchor`, `StoryManager.RecruitmentEncounters`, `FlowGraph/Nodes/RecruitmentEncounterNodes`. 구조형 영입(릴리)이 이 위에서 구현돼 있다.
- [코드] 퀘스트 목표 타입은 ItemCollect·ItemDeliver·ItemUse·MonsterKill·StoryProgress·ItemCraft·ItemEnhance·ReachLocation·StoryEvent다(`Data/Quest/QuestObjectiveType.cs`). 달성 대체 사실은 CharacterInRoster·GlobalFlagSet 등이다(`QuestObjectiveData.cs`).

### 4.2 설계

**새 목표 타입을 만들지 않는다.** 호송은 기존 `StoryEvent` 목표와 FlowGraph 노드로 표현한다.

| 구성 | 내용 |
|---|---|
| `EscortFollowerController`(Actor 모듈 컴포넌트) | 대상 NPC가 플레이어를 따라온다. 일정 거리(예: 6m) 이상 떨어지면 멈추고 기다린다. 전투 중에는 안전 거리로 물러난다 |
| 실패 규칙 | **실패하지 않는다.** 체력이 0이면 쓰러진 채 부활 링 대기(동료 전투의 기존 부활 연출 재사용 후보), 일정 시간 뒤 일어난다. 플레이어가 먼 곳으로 가면 호송 대상이 출발점으로 복귀하고 호송은 처음부터 다시 시작할 수 있다 |
| FlowGraph 노드 `EscortStart`/`EscortArrive` | 시작 시 대상 NPC에 컨트롤러를 켜고, 도착 지점 반경에 들어오면 스토리 이벤트 `rb_escort_<id>_arrived`를 보낸다 |
| 저장 | 호송 중 상태(대상 위치·진행 단계)는 `SceneEntityId` 기반으로 저장하고, 복원 시 마지막 안전 지점에서 재개한다 |

필수 불변식: 호송 대상이 죽어서 진행 불능이 되는 경우가 없다. 호송 도중 다른 지역으로 이동하면 호송은 중단되고 시작점에서 다시 받을 수 있다.

### 4.3 합류 장면과의 연결

- 화린 「약속한 짐」: 호송 대상은 **짐(수레)** 이다. 대상이 NPC가 아니라 움직이는 오브젝트라 `EscortFollowerController`의 이동부를 NavMesh 수레로 재사용하거나 플레이어가 끄는 형태로 단순화할 수 있다 [미확인: 수레 오브젝트의 에셋과 이동 방식]. 설계 단계에서 **짐 호송은 "플레이어가 짐을 들고 이동"(아이템 운반) 방식으로 대체**하는 안을 먼저 검토한다. 그러면 새 시스템이 필요 없다(`ItemDeliver`).
- 설아 「활을 든 길잡이」: 짐꾼 NPC를 마을까지 안내한다. 이 경우만 `EscortFollowerController`가 필수다.

### 4.4 검증·위험

- EditMode: 대기·이동 판정(거리 임계), 쓰러짐·복귀 상태 전이, 저장 복원.
- Play 확인: 호송 중 전투·지형 낙하·씬 이동·저장 복원.
- 위험: 장애물·좁은 길에서 길 찾기 실패. 호송 구간은 [미확인: NavMesh 커버] 길만 쓰고, 막히면 자동 순간이동(안전 지점)하는 안전 장치를 둔다. 비용이 큰 시스템이라 **화린은 운반 방식**, **설아만 호송**으로 범위를 최소화한다.

## 5. S5 공적·알현 허가

### 5.1 현재 코드

- [코드] `QuestWorldFact.GlobalFlagSet`으로 전역 플래그 기반 목표 달성을 지원한다. `GlobalFlagManager`가 저장 가능한 플래그를 갖는다.
- [미확인] 퀘스트 선행 조건·대화 조건이 "서로 다른 퀘스트 N개 완료" 같은 집계를 지원하는가.

### 5.2 설계

- 지역 본선 퀘스트 완료 때 전역 플래그 `rb_fame_<지역>`을 켠다(FlowGraph 노드 또는 퀘스트 완료 이벤트).
- 소개 플래그 `rb_introduced_by_<인물>`은 해당 인물과의 마지막 대화에서 켠다.
- 알현 허가 `rb_audience_open`은 "`rb_fame_*` 중 2개 이상 + 소개 플래그 1개 이상"일 때 켠다. 집계가 기존 조건 노드로 안 되면 **카운트 조건 노드 1종**(플래그 접두 + 임계값)을 FlowGraph에 추가한다. 대화 조건과 통행 조건이 같은 `rb_audience_open`을 조회한다.
- 플래그는 한 번 켜지면 꺼지지 않는다(공적은 되돌아가지 않는다). 재방문·저장 복원·씬 재진입에서 현재 상태를 읽는다(처음 표시되는 경우 포함).

### 5.3 검증

- EditMode: 집계 조건(1곳·2곳·소개 없음·소개만), 중복 집계 방지.
- Play: 지역 순서를 다르게(항구 먼저, 숲 먼저, 돌진) 해 알현이 열리는지, 열리기 전에 성채에서 말을 걸면 어떻게 반응하는지.

### 5.4 위험

조건이 지나치게 엄격하면 일부 경로(돌진)에서 알현이 안 열려 ③ 이후가 막힌다. 알현 허가는 **지역 본선 2개 완료**가 어떤 조합으로든 가능해야 하며, 소개 조건은 완료한 지역의 책임자 누구든 해당되게 한다.

## 6. S6 시뮬레이터 후속

위 시스템을 측정하려면 [권역 시뮬레이터](../../../../docs/work-status/region-progression-simulation.md)에 아래를 더한다. 기존 필드는 기본값으로 현행 동작을 유지한다.

| 항목 | 내용 | 관련 |
|---|---|---|
| 재생성 레벨·경험치 모델 | `ComputeTargetLevel`과 같은 식(경과 게임 일수·재생성 횟수)과 S2 배율을 한 바퀴 단위로 반영 | S2 |
| 합류 레벨 정책 | `JoinMembers`가 `joinLevelBelowTop`을 따른다 | S1 |
| 동료 격차 한도 인원별 | 한도를 출전 동료 수로 보정한다. 현재 1.35는 동료 1명 가정의 산물이고 3~4인에서는 약 1.7~2.0이 된다 | 밸런스 §12.1 4항 |
| 장비 획득 속도 | 풀세트 상시 착용 가정 대신 재료·골드 수급으로 밴드 도달 시점을 모델링한다 | S3 |
| 장착 기술 집중 투자 | 스킬 포인트를 전 스탯에 균등 분산하는 근사 대신 장착 기술 집중 투자 시나리오를 추가한다 | 전투력 분해 |
| 구간 내 일반:정예 구성비 입력 | 배치 변경 없이 구성비를 바꿔 위험도·처치 시간을 시험한다 | 밸런스 §4 |

## 7. 구현 순서와 의존

1. **S6 일부(재생성 모델·합류 정책 미러)** — 변경 전에 측정 기반을 만든다.
2. **S1** 합류 레벨 정책(작은 변경, 값 0).
3. **S5** 알현 허가(퀘스트 저작과 함께).
4. **S2** 재생성 감쇠 — 보스 포함 퀘스트가 들어간 뒤 켠다.
5. **S4** 호송(설아 합류에만), 화린은 운반 방식.
6. **S3** 골드 경제(단계 1·2 → UI → 데이터).
7. 모든 단계 후 시뮬레이터를 다시 돌려 도착 레벨 ±1, 재생성 비율 ≤ 0.5를 확인한다.

## 8. 공통 검증과 보고

- 각 시스템: EditMode 단위 테스트 + 기존 `UPlayGround.Combat.Tests` 회귀 + 한 번의 격리 Play 확인. 사용자 플레이 판정은 **사용자 테스트 대기**로 남긴다.
- Player·Addressables 빌드는 별도 지시 전 하지 않는다. `MonsterRespawnSettings`처럼 Addressables에 등록된 에셋 변경은 재빌드 전까지 Player에 반영되지 않는다.
- 새 에디터 도구는 [툴 런처 규칙](../../../../.claude/rules/code-conventions.md)에 따라 등록 여부를 정한다. 일회성 변환 스크립트는 등록하지 않는다.

## 9. 사용자 결정이 필요한 항목

| 항목 | 선택지 | 권고 |
|---|---|---|
| S1 합류 레벨 값 | 0(현행) / 3 / 2 | 0으로 구현하고 ④·⑤ 합류를 쓸 때 3으로 켠다 |
| S2 드랍 배율 | 경험치만 감쇠 / 드랍도 감쇠 | 경험치 먼저, 드랍은 게임 시간 척도 측정 뒤 |
| S3 판매 도입 범위 | 일반 상인만 / 전 상인 | 한 상인 시험 후 확대 |
| S4 화린 호송 | 운반 방식 / 수레 호송 | 운반 방식 |
| S5 알현 조건 | 두 곳 + 소개 / 세 곳 | 두 곳 + 소개 |
| 구현 착수 | S6 일부와 S1부터 / 전체 병행 | S6 일부와 S1부터 |
