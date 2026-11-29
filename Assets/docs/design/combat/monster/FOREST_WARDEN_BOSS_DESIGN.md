# 보스 설계: 숲의 수호자 (장판 기믹)

작업 상태·검증 결과: [forest-warden-boss.md](../../../../../docs/work-status/forest-warden-boss.md)

엔트 모델과 모션을 복제한 지상 보스다. 사용자 결정(2026-11-28): 1단계는 "피하기 + 시전 끊기", 2단계에서 도넛형·동시 장판을 추가한다.

## 1. 기믹 (하나가 규칙 하나를 가르친다)

| 기믹 | 의도 | 예고 | 실패 대가 | 성공 보상 |
|---|---|---|---|---|
| 솟구치는 뿌리 | 제자리에 서 있지 말고 계속 움직이게 한다 | 플레이어 위치에 고정되는 반경 2.5m 장판 3연속(타격까지 약 0.9초) | 타당 24 | 시전 7.3초 동안 접근해 공격할 기회 |
| 대지의 분노 | 욕심을 멈추고 범위 밖으로 이탈하게 한다 | 보스 중심 반경 7m 장판, 약 2.6초 | 60 + 넘어짐 | 후딜 약 2.3초 반격 |
| 되살아나는 숲 | 도망 대신 달라붙어 몰아치게 한다 | 6.7초 회복 시전과 오라. 브레이크 게이지가 40%로 맞춰진다 | 최대 체력 20% 회복 | 기절 4초 + 브레이크 노출(받는 피해 1.3배) |

두 장판은 가드 불가다. 근접은 가지 휘두르기 2종(65%)과 뿌리 밟기 2종(35%)이며 회복 중인 플레이어는 밟기로 처벌한다. "회복 중"에는 1.2초 이상 서 있는 상태도 포함된다. 좌우 공격의 발동 거리는 같게 둔다(휘두르기 0.85~2.3m, 밟기 0~1.8m).

## 2. 페이즈 (행동 구성의 변화)

| 페이즈 | 체력 | 추가되는 행동 |
|---|---|---|
| Opening | 100~70% | 근접, 솟구치는 뿌리 |
| Overgrowth | 70~40% | 대지의 분노 |
| Desperation | 40% 이하 | 되살아나는 숲(최우선) |

`EnemyBehaviorSO.phases`는 낮은 체력 구간부터 나열해야 한다(`UpdatePhase`가 처음 만족하는 구간을 고른다).

## 3. 계층 책임

- **BT** `SourceJson/Boss/Boss_ForestWarden.json`: 페이즈·거리로 선택. 기믹은 `AbilityAIRole`로 구분한다 — 뿌리 `Signature`, 분노 `Finisher`, 회복 `Counter`.
- **GAS**: 피해·반경·쿨다운(18/22/34초)·저지 수치.
- **MotionSet**: `TelegraphEvent`와 범위 `BeginCollisionEvent` 쌍. 전체 시간 기준 `globalEvents`에 둔다.

기본값: 체력 7000, 브레이크 게이지 최대 300(저지에 필요한 양 120: 라온 약공격 약 12타, 강공격 약 7타), 반복 대기 8초.

## 4. 새 런타임 계약 (`AbilityAttackInfo`, 모두 기본 꺼짐)

- `telegraphImpactFXKey`: 판정이 열릴 때 장판 위치에 FX를 재생한다.
- `interruptibleByBreak` / `interruptGaugeRatio` / `interruptStunSeconds` / `channelCompleteHealRatio`: 시전 시작 시 게이지를 비율로 맞추고, 노출되면 기절시킨다. 이 시전은 일반 피격 경직으로 끊기지 않는다. 경직치 브레이크는 `CanPlayHitReaction`과 별개 경로이므로 `GameActorState.IgnoresPoiseDamage`로 시전 중 경직치 누적도 막는다.
- `useTelegraphPositionForHit` + 명시 판정 `WorldPosition` Anchor: 예고 위치가 판정 중심이 된다.
- 장판 지면 탐색은 `Player`·`Monster`·`Enemy` 레이어를 제외한다.
- `GroundTelegraphZoneView`: 반지름 1 프리팹. 안쪽 원이 테두리에 닿는 순간이 판정 시점이다. 평지 전제이며 경사면 밀착은 지원하지 않는다.

## 5. 데이터 재생성

`UPlaygroundToolCatalog.TryExecute("Combat.AuthorForestWardenBoss", ...)`. 원본 엔트 에셋은 수정하지 않는다. `Assets/10.Datas/Actor/`는 Git 제외 규칙 아래에 있으나 기존 액터 데이터는 강제 추가해 추적 중이므로, 보스 데이터도 커밋할 때 `git add -f`가 필요하다. 추적되는 `ActorDatabase`·`FXPrefabDatabase`와 EditMode 테스트가 이 데이터에 의존한다. 몬스터 프리팹 폴더도 제외 대상이다. 새로 생성하면 GUID가 달라지므로 `ActorDatabase`·`FXPrefabDatabase`의 기존 항목을 확인한다.

## 6. 2단계 후보

도넛형 장판(붙어야 안전), 동시 다중 장판. 현재 `BeginTelegraph`는 기존 장판을 지우므로 동시 표시에는 장판 수명 구조 변경이 필요하다.
