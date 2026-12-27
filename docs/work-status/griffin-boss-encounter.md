# 그리핀 보스 연결 작업 상태

설계: [그리핀 보스전 설계 — 보스 구성](../../Assets/docs/design/combat/monster/GRIFFIN_BOSS_DESIGN.md#보스-구성) · 돌풍 연출 상태: [griffin-boss.md](griffin-boss.md)

## 현재 상태

**구현·데이터 저작 완료. 공격 판정을 고쳤고 격리 Play에서 다섯 공격의 명중을 확인했다(날개 치기는 직접 발동해 확인).** 손맛과 난이도는 사용자 테스트 대기다.

판정이 어긋났던 원인은 셋이다.
- **판정 부위.** 이 리그의 `LeftHand`·`RightHand` 히트박스는 날개, `LeftFoot`·`RightFoot`은 앞발, `Head`는 머리에 붙어 있고 `Default`는 없다. 부리는 없는 그룹을 불러 판정이 열리지 않았고, 할퀴기는 거의 멈춘 날개로 판정했다. 부리는 `Head`, 할퀴기는 `RightFoot`으로 바꾸고 할퀴기 판정 시작을 0.40초에서 0.35초로 당겼다. 모션은 일반·정예 그리핀과 공유하므로 셋 모두 바뀐다.
- **돌진 범위.** 상자 범위에 "이동 경로를 이어서 검사"를 지정했는데 이 방식은 구형만 지원해 세 번 모두 판정이 시작되지 않았다. "윈도우 동안 따라가기"로 바꿨다.
- **교전 거리.** 보스는 2.6m에서 공격을 시작하는데 할퀴기는 2.4m까지만 닿는다. 2.3m로 줄였다.

돌진 이동 실패는 다시 나타나지 않았다. 두 세션에서 돌진마다 4~6.4m를 이동했다. 몸통 충돌 무시 적용 전후를 비교하지는 않아 그 수정이 원인이었는지는 단정하지 않는다.

**결정 필요.** 이제 돌진이 실제로 맞으므로 아래 1번이 급해졌다. 레벨 1끼리 맞붙은 Play에서 돌진 세 번의 피해가 49·48·42로 합계 139였고, 체력 120인 캐릭터는 세 번 다 맞으면 쓰러진다. 막을 수도 없는 공격이다.

**적용 대기.** 다른 작업의 Play를 재컴파일로 끊지 않도록, Editor가 비었을 때 한 번에 반영하고 `Combat.AuthorGriffinBoss`를 다시 실행한다.
1. **돌진 피해 40 → 24.** 보스 등급 피해 배율 1.6이 곱해져 회차당 약 64가 되므로, 체력 120인 캐릭터가 두 번에 쓰러진다. 숲의 수호자 장판과 같은 기준인 "세 번 모두 맞아도 생존"으로 맞춘다.
2. **돌진 MotionKey `GriffinBoss.GaleRush` → `Griffin.GaleRush`.** abilityId에서 최상위 접두사를 뗀다는 규약을 따른다.
3. **근접 사본의 피해 재검토.** 정예 수치 32/45/62를 그대로 가져와, 보스 배율을 곱하면 51/72/99다. 다음 Play에서 단타 피해를 측정해 기록하고 조정한다.

**다음 행동.** 적용 대기 항목을 반영한 뒤 격리 Play로 아래 「남은 확인」을 수행한다. 재현은 `spawnActor(Boss_Griffin, 1, 10)` → `MonsterActor.SetHealth`로 65% → 돌풍 종료 후 30% 순서다.

**커밋 시 주의.** `Assets/10.Datas/Actor/`(ActorDef 등)와 `Assets/03.Prefabs/Actor/Monster/`(보스 프리팹)는 `.gitignore` 대상이므로 `git add -f`가 필요하다. 추적 중인 ActorDatabase·FXPrefabDatabase가 이미 새 GUID를 참조하므로, 함께 올리지 않으면 다른 체크아웃에서 참조가 깨진다.

## 반영한 코드·데이터

| 구분 | 경로 | 내용 |
|---|---|---|
| 모션 이벤트 | [MotionEvent_LinearRush.cs](../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_LinearRush.cs) | 회차 조준·예고 `LinearRushAim`, 이동 구간 `LinearRushMove` |
| 전투 | [EnemyCombat.LinearRush.cs](../../Assets/02.Scripts/GameActor/Component/Enemy/EnemyCombat.LinearRush.cs) | 경로 탐색(벽·낙차·전투 영역), 예고 표시, 이동 속도·회전, 취소 회차 판정 차단 |
| 전투 | `EnemyCombat.BeginCollision` | 취소된 돌진 회차의 판정을 열지 않는 한 줄 |
| 이동 | [EnemyMovementController.LinearRush.cs](../../Assets/02.Scripts/GameActor/MovementController/EnemyMovementController.LinearRush.cs) | 돌진 이동 구간에만 Player·Enemy·Npc·Pet 몸통 충돌을 무시한다. 지형·벽 충돌은 유지 |
| 상태 | [EnemyAttackState.cs](../../Assets/02.Scripts/GameActor/State/Enemy/EnemyAttackState.cs) | 돌진 갱신·속도·회전 우선, 종료 시 초기화 |
| 저작 도구 | [GriffinBossAuthoring.cs](../../Assets/02.Scripts/Tool/Editor/Combat/GriffinBossAuthoring.cs) | `Combat.AuthorGriffinBoss`. 툴 런처에 등록하지 않음 |
| BT | [Boss_Griffin.json](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_Griffin.json) | Rules 포맷. 돌풍 착지 대기 5.16초(돌풍 모션 2.16초 + 3.0초)는 도구가 다시 쓴다 |
| 보스 데이터 | `Assets/10.Datas/Actor/Boss/Griffin/`, `Assets/10.Datas/Ability/Actor/Boss/Griffin/`, `MonsterActor_GriffinBoss.prefab` | ActorDef `Boss_Griffin`(등급 Boss), 근접 3종 사본, 돌풍 돌진, 보스 AbilitySet·BehaviorData·모션 매핑 |
| 공용 등록 | ActorDatabase, FXPrefabDatabase(`Griffin_ChargeTelegraph`), GameplayTagRegistry(`State.Encounter.Griffin.RushSpent`) | 각 1항목 추가 |

정예·일반 그리핀 에셋은 수정하지 않았다. 돌풍 Ability·모션은 다른 작업이 교체 중이어서, 보스는 정예 Set을 상속해 쓴다.

## 검증 기록

| 검사 | 주체 | 결과 |
|---|---|---|
| `dotnet build UPlayGround.Actor.csproj` | Agent | 오류 0 (충돌 필터 추가 후 재확인) |
| Unity 스크립트 컴파일 | Agent | Console Error 0건 (두 차례) |
| 저작 도구 실행 | Agent | 완료. 돌풍 `Actor.griffin.Gust.Wingbeat` 1개 식별, 모션 2.16초 |
| 프리팹 점검 | Agent | 비행 AI 0, 지상 AI 1, Missing Script 0. 외부 참조는 보스 모션 매핑·BehaviorData·AbilitySet과 공용 마스크·경직 데이터뿐 |
| 돌진 모션 | Agent | 총 8.70초. 조준 1.00 / 돌진 0.40 / (전환·예고 1.25 / 돌진 0.40) × 2 / 착지 1.20 + 숨 고르기 2.80 |
| `MonsterAbilitySetIntegrationTests` | Agent | 7/8. 실패 1건은 `Griffin_Elite` ActorDef(정예 Set)와 MonsterProfile(기본 Set) 불일치. 돌풍 작업의 미커밋 변경에서 생겼고 보스 데이터와 무관 |
| 격리 Play 1 (RiverBasin4km, 치트 사용) | Agent | 아래 표 |

| 항목 | 결과 |
|---|---|
| 소환 | 등급 Boss, 체력 3548, 지상 추격, 페이즈 Opening |
| 체력 65% | 페이즈 Gale. 돌풍 요청이 착지 대기 기록(쿨다운 `Griffin.GustLanding`)으로 남았고, 이후 돌풍은 활성화 불가(1회성 태그) |
| 체력 30% | 페이즈 Desperation. `Boss.Griffin.GaleRush` 실행(모션 2.55초 지점 관측) |
| 돌진 이동 | **실패.** 플레이어가 1.4m 앞에 있었고, 보스 위치가 거의 바뀌지 않았다. 원인은 미확정이다(몸통 충돌 유력, 경로 취소 가능). 충돌 필터를 수정했고 재검증 대기 |

**판정 수정 뒤 격리 Play 2회(RiverBasin4km, 청운, 치트 소환·체력 조정, 제자리에 서 있는 상대)**

| 공격 | AI가 스스로 쓴 판정 | 직접 발동해 잰 거리 |
|---|---|---|
| 할퀴기 | 1회 중 1회 명중(2.08m) | 1.36~2.4m 명중, 2.5·2.6m 빗나감 |
| 부리 | 10회 중 10회 명중 | 2.6m까지 명중 |
| 날개 치기 | 관측하지 못함 | 1.36·1.8·2.6m 명중 |
| 돌풍 | 1회 중 1회 명중 | - |
| 연속 돌진 | 3회 중 3회 명중, 회차당 1번 | - |

횟수는 수정을 모두 넣은 두 번째 세션의 값이다. EditMode는 관련 5개 묶음 20건 중 19건 통과했고, 실패 1건은 위 표의 `Griffin_Elite` 연결 불일치다. [판정 그룹 전수 검사](../../Assets/Tests/EditMode/Ability/MonsterHitboxGroupTests.cs)를 새로 넣어 없는 부위와 시작할 수 없는 범위를 찾아낸다. 일반·정예 그리핀의 Play와 빌드는 하지 않았다.

두 세션 모두 치트와 런타임 주입(`SetHealth`)을 썼으므로 진행 검증의 근거가 될 수 없다. 두 번째 격리 Play는 다른 작업이 Editor를 재컴파일하고 Play를 새로 시작해 중간에 종료됐다. 그 회차의 결과는 근거로 쓰지 않는다.

## 남은 확인

- 예고 띠의 방향·폭·길이가 실제 돌진 경로와 맞는지(`Griffin_ChargeTelegraph` 프리팹 축은 미확인)
- 회피 후 다음 회차를 피할 수 있는지
- 돌진·날개 치기·돌풍에 맞았을 때 타격 이펙트가 보이지 않음(FX DB에 `HeavyHit` 키가 없음)
- 벽·낭떠러지·전투 영역 가장자리에서 경로가 줄거나 취소되는지
- 돌풍 착지 대기 동안 보스가 제자리에 머무는지, 돌풍 → 기본 공격 → 돌진 순서가 지켜지는지
- 한 번에 100% → 30%로 떨어졌을 때 돌풍이 먼저 나가는지
- 사망·리스폰 뒤 1회성 태그(`GustSpent`·`RushSpent`)가 초기화되는지
- `AbilityDataValidator`·`CombatDataValidator`로 보스 Ability 검사(미실행)
- **사용자 테스트:** 착지 4초 안에 근접 콤보 한 세트가 들어가는지, 저공 비행 클립으로 표현한 돌진이 돌진처럼 읽히는지, 보스 체력 3548의 전투 시간

## 알려진 한계

- "내려찍기"에 대응하는 근접 모션은 확정하지 않았다. 보스 근접은 앞발·부리·날개 치기 3종이다.
- 돌풍 착지 기회는 BT가 제자리 대기(Idle)로 근사한다. 낮게 엎드린 착지 자세는 돌풍 교체 작업의 모션에 달려 있다.
- 경로를 확보하지 못해 취소된 회차는 이동과 판정 없이 모션만 재생한다.
