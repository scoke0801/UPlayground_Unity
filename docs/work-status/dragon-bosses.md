# 드래곤 3종 전투 데이터

## 현재 상태

[설계와 리링크 조사](../../Assets/docs/design/combat/monster/DRAGON_BOSSES.md) · [전투 위키](../wiki/combat.md)

액터 3종과 지상 보스전 데이터 발급 및 [ActorDatabase](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset) 등록 반영. 실전은 **사용자 테스트 대기**. 별도 월드 조우, 전용 HUD, 공중전, 전용 파티클과 보상표는 포함하지 않았다.

| 소환 ID | 액터와 모션 | BT 원본 | 능력 | 프리팹 |
|---|---|---|---|---|
| Boss_Usurper | [Usurper](../../Assets/10.Datas/Actor/Boss/Usurper/ActorDef_BossUsurper.asset) | [JSON](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_Usurper.json) | [AbilitySet](../../Assets/10.Datas/Ability/Actor/Boss/Usurper/AbilitySet_BossUsurper.asset) | [Prefab](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_BossUsurper.prefab) |
| Boss_TerrorBringer | [TerrorBringer](../../Assets/10.Datas/Actor/Boss/TerrorBringer/ActorDef_BossTerrorBringer.asset) | [JSON](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_TerrorBringer.json) | [AbilitySet](../../Assets/10.Datas/Ability/Actor/Boss/TerrorBringer/AbilitySet_BossTerrorBringer.asset) | [Prefab](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_BossTerrorBringer.prefab) |
| Boss_SoulEater | [SoulEater](../../Assets/10.Datas/Actor/Boss/SoulEater/ActorDef_BossSoulEater.asset) | [JSON](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_SoulEater.json) | [AbilitySet](../../Assets/10.Datas/Ability/Actor/Boss/SoulEater/AbilitySet_BossSoulEater.asset) | [Prefab](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_BossSoulEater.prefab) |

## 저작 및 검증

- Four Evil Dragons Pack PBR의 Red, Green, Purple 모델과 전용 Generic 리그를 사용했다. 구매 원본과 meta는 보존했다. 기존 클립으로 구성해 Blender 제작은 생략했다. 우서퍼의 앞발 공격은 Unity 샘플링에서 머리가 전방 12m 이상 나가므로 제자리 강공격에는 물기의 재생 속도를 조절했다.
- 각 6개 전용 공격과 5개 기본 동작을 연결했다. 정적 검사에서 3종의 DB 등록, 액터와 프리팹 참조, 18개 공격의 MotionKey, 24회 예고 종료와 충돌 시작 시점, 반경, 클립 길이 안의 판정을 확인했다.
- 사용자 홈의 BT 검사기는 abilityRole을 인식하지 못해 실패했다. 프로젝트의 같은 [검사기](../../.claude/skills/generate-bt-json/scripts/validate_bt_json.py)로 strict 검사 3건 오류·경고 0. Unity에서 JSON을 다시 가져와 각 84개 오브젝트를 저장하고 BehaviorTreeAssetValidator 통과.
- Unity에서 각 24개 SO를 조회했다. 프리팹 루트 스크립트 누락과 애니메이션 경로 불일치 0건. AbilityDataValidator 오류 0건, 표시 아이콘 미지정 경고와 이름 번역 키 안내가 남는다.
- CombatDataValidator 전체 검사 후 경로·맥락·메시지에 세 드래곤 이름이 있는 지적 0건을 Unity 세션에서 재조회했다. EditMode 통합 테스트, Play 전투와 Player 빌드는 미수행. 다른 작업의 Editor 세션을 유지했다.
- Unity 정지 프리뷰에서 원본 Green과 Purple의 색 차이를 확인한 뒤 [테러브링어](../../Assets/11.Material/Boss_TerrorBringer.mat)와 [소울이터](../../Assets/11.Material/Boss_SoulEater.mat)의 전용 재질을 연결했다. 소울이터 원본 발광 맵의 청색 채널이 약해 보정했다. 변경 후 색과 실제 조명에서의 발광 범위는 사용자 확인 대기.

## 사용자 테스트

전투 테스트 맵에서 위 ActorDef를 하나씩 소환한다. 동일 장비와 레벨로 진행하며 기존 세이브에 저장하지 않는다.

1. 정면과 옆에서 물기와 강공격을 유도한다. 입과 예고 원이 어긋나는지, 뒤로 빠진 뒤 추격이 재개되는지, 몸 아래에서 카메라가 가려지는지 본다.
2. 체력 70% 아래에서 우서퍼의 세 원을 한 방향으로 걸어 피한다. 테러브링어에게는 5m 지점에서 두 번째 파동 전까지 벗어난다. 예고보다 먼저 맞거나 원 밖에서 맞으면 실패다.
3. 35% 아래에서 소울이터의 영혼 흡수를 한 번은 저지하고 한 번은 끝까지 허용한다. 저지 시 회복 없이 반격 기회가 생기고 완주 시 최대 체력 8%를 회복하는지 확인한다. 테러브링어의 천벌 저지도 확인한다.
4. 세 종류 모두 처치까지 진행한다. 공격을 반복하며 제자리에서 멈추는지, 실전 최대 체력과 전투 시간, 사망 모션과 록온 해제를 기록한다. 체력 재베이크 시 의도한 등급별 격차를 다시 확인한다.
