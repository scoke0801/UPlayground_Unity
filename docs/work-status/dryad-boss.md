# 작업 상태: 만개한 드라이어드 보스

설계: [DRYAD_BOSS_DESIGN.md](../../Assets/docs/design/combat/monster/DRYAD_BOSS_DESIGN.md) · [전투 위키](../wiki/combat.md) · 일반 개체는 [dryad-combat.md](dryad-combat.md)

**판정(2026-12-11): 데이터 저작·연결 완료. 실행 검증 미수행.**

## 연결 상태

- `Boss_Dryad`를 [ActorDef_BossDryad](../../Assets/10.Datas/Actor/Boss/Dryad/ActorDef_BossDryad.asset)로 만들고 ActorDatabase에 등록했다. 보스 전용 프리팹이 전용 AbilitySet·MotionSet·BehaviorData를 참조한다.
- 전용 BT는 [Boss_Dryad.json](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_Dryad.json)에서 가져온다. 저작 도구 `Combat.AuthorDryadBoss`를 다시 실행하면 보스 에셋만 덮어쓴다.
- 일반 `Dryad` 에셋은 수정하지 않았다.
- 월드 배치는 하지 않았다.

## 확인한 것

| 항목 | 결과 |
|---|---|
| 저작 도구 실행 | 완료 로그 확인 |
| 저장 에셋 재조회(파일) | ActorDef·프리팹의 전용 참조, Ability 6개의 거리·피해·역할·MotionKey, 연속 개화 타격 2.5/3.5/4.5초 |
| 컴파일 | Unity 컴파일 후 오류 0 |

## 미수행

- AbilityDataValidator·CombatDataValidator, MonsterAbilitySetIntegrationTests.
- Play Mode의 소환, 페이즈 전환, 패턴 선택, 장판 이탈. 반경 6m 예고 표시 크기.
- Player 빌드(지시 전까지 생략).

## 남은 결정과 알려진 공백

- 체력 6000은 AttributeProfile에 직접 넣은 값이다. `ItemEconomyCombatCalibration`이나 Monster Stat Generator로 재베이크하면 스케일 계산값으로 덮일 수 있다. 숲의 수호자도 같다.
- 실제 최대 체력과 타격당 피해(보스 등급 배율 적용 여부)는 Play에서 아직 재지 않았다. 측정 결과에 따라 수치를 바꿀 수 있다.
- `ActorIdType`(자동 생성 열거형)에는 아직 `Boss_Dryad`가 없다. 전투 테스트 소환은 actorId 문자열을 쓰며, 월드 배치를 정할 때 ID를 다시 생성한다.
- 보스 체력바가 없다. 프로젝트 공용 보스 HUD가 필요하다.
- 브레이크 노출 중 기절 모션이 없다.
- 월드 배치 위치와 조우 방식.

## 사용자 테스트 명세

준비: 툴 런처 → 전투 테스트 맵 → Play → 전투 테스트 준비 창에서 `Assets/10.Datas/Actor/Boss/Dryad/ActorDef_BossDryad.asset`을 골라 보스전 소환. 기존 저장 슬롯에 저장하지 않는다.

| ID | 절차 | 기대 / 실패 기준 |
|---|---|---|
| DB01 | 거리를 바꿔 가며 70%까지 교전 | 팔 공격·광선·꽃밭 폭발이 섞여 나온다 / 한 패턴만 반복, 서 있기만 함 |
| DB02 | 70% 이하에서 연속 개화를 계속 걸어 피하기 | 장판 3개가 순서대로 차고 터진다 / 예고와 판정 어긋남, 마지막 두 번 반응 불가 |
| DB03 | 35% 이하에서 만개를 밖으로 달려 피하기 | 6m 원이 보이고 빠져나갈 수 있다 / 원 크기가 판정과 다름, 시간 부족 |
| DB04 | 큰 시전 뒤 파고들어 브레이크 | 노출 4초 동안 피해 증가 / 틈이 없음, 경직이 너무 잦음 |
| DB05 | 처치까지 1회 | 전투 시간(목표 약 2분), 지루한 구간, 불합리한 피해 평가 |

회신 형식: `항목 ID / 통과·실패·미수행 / 실제 결과 / 첨부 또는 로그`
