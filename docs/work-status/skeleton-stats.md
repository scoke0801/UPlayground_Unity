# 지역 스켈레톤 능력치

[불씨](skeleton-cinder.md)와 [지역별 변종](skeleton-regions.md) 15종을 약체에서 일반 등급으로 올렸다. 기본형 3종은 유지한다. 최초 레벨은 1, 처치 경험치는 동레벨 일반 몬스터와 같은 18이다. 골드와 드롭, 모션, 공격 판정, 브레이크 게이지는 그대로다.

## 전투 역할

- 불씨는 불 속성으로 공격 배율이 높고 방어가 낮다. 얼음은 물 속성으로 방어와 강인도가 높다.
- 사막은 태양 문양에 맞춘 빛 속성으로 공격과 이동을 강화했다. 늪지는 자연 속성으로 체력이 가장 높다. 강가는 물 속성으로 기동력이 가장 높고 강인도가 낮다.
- 일반형은 접근 압박, 검병은 전열 유지, 활병은 원거리 견제를 맡는다. 공격 원본의 타격 피해는 일반형 15, 검병 22, 활병 18을 유지했다. 활병은 체력과 강인도를 낮춰 먼저 접근한 플레이어가 빠르게 정리할 수 있게 했다.

## 레벨 1 기준값

| 액터 | 체력 | 공격 배율 | 방어 | 이동 배율 | 강인도 | 예상 처치 시간(초) |
|---|---:|---:|---:|---:|---:|---:|
| [Skeleton_Cinder_Bow](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Cinder_Bow.asset) | 302.3 | 1.145 | 0.0% | 1.030 | 30.2 | 3.68 |
| [Skeleton_Cinder_Common](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Cinder_Common.asset) | 347.4 | 1.263 | 0.0% | 1.061 | 39.7 | 4.23 |
| [Skeleton_Cinder_Sword](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Cinder_Sword.asset) | 368.3 | 1.180 | 2.0% | 1.009 | 50.5 | 4.58 |
| [Skeleton_Desert_Bow](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Desert_Bow.asset) | 315.1 | 1.077 | 2.5% | 1.070 | 31.5 | 3.94 |
| [Skeleton_Desert_Common](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Desert_Common.asset) | 362.2 | 1.188 | 2.5% | 1.102 | 41.4 | 4.52 |
| [Skeleton_Desert_Sword](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Desert_Sword.asset) | 383.9 | 1.110 | 4.5% | 1.049 | 52.6 | 4.89 |
| [Skeleton_Ice_Bow](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Ice_Bow.asset) | 324.8 | 0.989 | 5.5% | 0.940 | 35.6 | 4.18 |
| [Skeleton_Ice_Common](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Ice_Common.asset) | 373.3 | 1.091 | 5.5% | 0.968 | 46.8 | 4.81 |
| [Skeleton_Ice_Sword](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Ice_Sword.asset) | 395.7 | 1.020 | 7.5% | 0.921 | 59.5 | 5.21 |
| [Skeleton_River_Bow](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_River_Bow.asset) | 311.9 | 1.028 | 1.5% | 1.130 | 29.0 | 3.86 |
| [Skeleton_River_Common](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_River_Common.asset) | 358.5 | 1.134 | 1.5% | 1.164 | 38.1 | 4.43 |
| [Skeleton_River_Sword](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_River_Sword.asset) | 380.0 | 1.060 | 3.5% | 1.107 | 48.4 | 4.79 |
| [Skeleton_Swamp_Bow](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Swamp_Bow.asset) | 344.1 | 1.009 | 1.0% | 0.960 | 33.7 | 4.23 |
| [Skeleton_Swamp_Common](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Swamp_Common.asset) | 395.5 | 1.113 | 1.0% | 0.989 | 44.3 | 4.86 |
| [Skeleton_Swamp_Sword](../../Assets/10.Datas/Ability/Attributes/Generated/AttributeProfile_Skeleton_Swamp_Sword.asset) | 419.2 | 1.040 | 3.0% | 0.941 | 56.3 | 5.26 |

[성장 설정](../../Assets/10.Datas/Stat/Generated)과 [몬스터 프로필](../../Assets/10.Datas/Actor/Profiles/Monster)은 각각 `MonsterScaling_{액터 ID}`, `MonsterProfile_{액터 ID}`다. 공통 성장 곡선을 복제해 일반 등급 배율을 조정하고 MonsterStatBakeService로 능력치를 계산했다. 공통 성장 곡선을 바꾸면 변종 복제본도 대조한다.

지상 AI의 추격은 EnemyChaseState가 달리기 속도에 [행동 설정](../../Assets/10.Datas/Actor/Enemy/BehaviorData)의 추격 배율을 곱해 처리한다. `BehaviorData_{액터 ID}`마다 기본형의 추격 배율 1.2에 표의 이동 배율을 곱한 값을 저장했다. 이동 배율을 다시 저작할 때 추격 배율도 함께 갱신한다. 행동 트리와 공격 선택 규칙은 기존 역할별 원본을 공유한다.

## 검증

- 15개 정의가 참조하는 능력치·성장·몬스터·행동 설정 60개의 GUID가 모두 다르고, 정의와 몬스터 프로필의 참조가 일치한다. Unity에서 레벨 1의 모든 베이크 값, 추격 배율, 원본 AbilitySet과 행동 트리 연결을 확인했다. 레벨 1·5·10·15·20·25·30·40·50에서 MonsterStatCalculator로 계산한 135건이 모두 [일반 등급 목표](../../Assets/docs/LEVEL_GRADE_COMBAT_BALANCE_POLICY.md) 4.5초의 ±20% 안이다. 범위는 3.68~5.26초다.
- [기준 라온의 동레벨 장비 포함 DPS](item-economy-acceptance/ttk.csv)를 기본 일반 체력 ÷ 4.5초로 환산했다. 기존 AbilitySet 평균 간격 1.2초, 무기 교체와 속성 상성·회피·브레이크는 제외한 추정이다.
- AbilityDataValidator 전체 검사에서 변경 대상 오류는 없다. 전체 오류 8건은 플레이어 기본 공격·궁극기 HitPhase 누락 2건, GE_Environment_SwampSlow 중첩 키 누락 1건, CharacterPassiveDatabase 중복 5건이다. 기존 스켈레톤 공격의 표시 아이콘·현지화 키 경고가 있다.
- Unity EditMode에서 AbilityDataIntegrityTests와 MonsterAbilitySetIntegrationTests 총 15건 중 14건 통과, 1건 실패, 건너뜀 0건. `Griffin_Elite`에서 실제 사용 세트 `AbilitySet_griffin_Elite`와 프로필 세트 `AbilitySet_griffin`이 서로 달라 동일 참조 검사가 실패했다. 스켈레톤 15종에 같은 참조 조건을 따로 적용한 결과 모두 통과했다. 그리핀은 변경하지 않았다.
- 사용자 테스트 대기. 동레벨 라온으로 속성 우위 없이 일반형·검병·활병을 단독 상대하고, 혼성 6~10마리에서 활병 선처치와 검병 경직, 불씨의 연속 피해, 강가 추격 중 회피 후 거리 확보를 확인한다. 단일 대상 3~6초, 무리 25~45초를 기준으로 기록한다.
