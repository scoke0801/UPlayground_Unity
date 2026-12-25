# 발 접지 적용 범위와 예외

[예외표](exemptions.csv)는 일반 보행의 발 고정이 필요 없거나 현행 등록 경로가 없는 셋 69개·등록 ID 12개와 기술 보류 셋 3개·등록 ID 18개를 지정한다. 나머지는 [보고서 도구](../../../../Tools/Locomotion/report.py) 판정을 따른다. 이동 속도, 착지 연출, 공격 도달이나 실제 플레이 품질은 별도 검증 대상이다.

저장소 루트에서 `report.py` 실행 시 `--override docs/work-status/evidence/locomotion/exemptions.csv`를 추가한다. 증거 열은 저장소 상대 경로다. 프리팹·BT·폴백 변경 후에는 예외를 재확인한다. [액터 목록](inventory-actors.csv)에서 ID별 정의와 프리팹, [모션 목록](inventory.csv)에서 GUID별 슬롯, [클립 목록](inventory-clips.csv)에서 실제 클립 GUID와 파일 ID를 대조할 수 있다.

## 보폭을 다른 곳에서 정하는 셋 52개

- 무기표 18개는 무기별 일반 셋을 고른다. [플레이어 애니메이터](../../../../Assets/02.Scripts/GameActor/Animation/PlayerActorAnimator.cs)의 `ResolveStrideSource`는 장비 셋에 슬롯이 없으면 맨손 셋을 조회한다. 무기표에 등록된 모든 무기가 실제로 장착됐다고 판정하지 않는다.
- [폴백 공급표](links-slots.csv)의 `HumanoidFallbackMotionSet`, `Humanoid_Player_CommonAnimationSet`, `Set_Katana` 3개는 클립을 제공한다. [ActorAnimator](../../../../Assets/02.Scripts/GameActor/Animation/ActorAnimator.cs)는 호출한 셋에서 보폭을 읽는다.
- [연결표](links.csv)의 V01~30은 각각 Editor 제작 프리셋의 `ExternalMotionSet`에만 연결됐다. [빌더](../../../../Assets/02.Scripts/Editor/P09Builder/Build/Steps/ApplyWeaponStep.cs)가 프리팹 생성 단계에서 배정한다. 직접 키는 대기 하나이며 폴백은 NPC 남성 17개·여성 13개다. 새 프리팹 생성 시 체형별로 다시 측정한다.
- [프리팹별 애니메이터](links-bindings.csv)에서 `WhipMotionSet`은 리안의 `WhipWeapon` 하위 오브젝트용이다. 리안 본체는 별도의 셋을 쓴다.

## 고정 표적과 비보행 9개 셋

- 훈련 표적의 `TrainingDummy_FlinchMotionSet`과 과거 `TraningDummy_MotionAsset`은 피격·사망만 있고 이동·폴백은 없다. 등록된 [정의](../../../../Assets/10.Datas/Actor/DataBase/Training_Dummy.asset)와 [프로필](../../../../Assets/10.Datas/Actor/Profiles/Monster/MonsterProfile_Training_Dummy.asset)의 지정 BT는 [루트와 노드가 비어 있다](../../../../Assets/10.Datas/AI/BehaviorTree/Generated/BT_Training_Dummy.asset). 순찰 플래그는 켜져 있으나 [실행기](../../../../Assets/02.Scripts/GameActor/AI/BehaviorTree/Runtime/BehaviorTreeRunner.cs)의 `StartTree`는 루트 없이 시작하지 않는다. [표적 프리팹](../../../../Assets/03.Prefabs/Actor/Monster/MonsterActor_Training_Dummy.prefab)에 외부 추격을 유발할 EnemyDetection도 없다.
- 드라이어드 일반·보스 2개 셋은 하체가 꽃잎으로 구성되며 전진 세 키는 `Anim_Dryad_Move`, 후진은 별도 회전 모션이다. 리치 1개 셋은 척추·꼬리 구조에 전진 세 키가 같은 Walk다. 두 리그 모두 좌우 다리 사슬이 없다. 지상 AI 사용과 발 접지 여부를 구분했다.
- [슬라임](../../../../Assets/08.Models/Characters/Runtime/Monster/Slime/Slime_Animation.fbx.meta)의 `Move_Hop`과 [미믹](../../../../Assets/08.Models/Characters/Runtime/Monster/Mimic/Mimic.fbx.meta)의 `Mimic_Hop`은 몸체 도약이다. [샌드웜](../../../../Assets/08.Models/Characters/Runtime/Monster/Sandworm/Sandworm.fbx.meta)은 느린 걷기까지 `Burrow_Travel` 잠행을 쓴다. [거대 달팽이](../../../../Assets/08.Models/Characters/Runtime/Monster/GiantSnail/GiantSnail.fbx.meta)는 연속 근육발의 앞·중간·뒤 본으로 변형한다. 도약 착지와 잠행 높이, 근육발의 추진 주기는 따로 확인한다.

## 현재 등록되지 않은 제작·실험·이전 버전 8개 셋

일반 셋 GUID의 앞 여섯 자리로 표기한다. [셋과 무기 연결](links.csv), [실행 가능한 클립과 실제 프리팹](survey-43/bindings.tsv), [직접·상속 슬롯](survey-43/slots.tsv)을 DB와 Addressables의 실제 정의에 대조했다. 자동 적용에서 제외하며 기등록 캐릭터의 보폭을 복사하지 않는다. 예외표의 `미등록/N`은 등록 수 0, 기존 프리팹 표본 수 N, 보폭 미설정이 모두 유지될 때만 허용한다. 같은 수의 다른 프리팹으로 교체하는 경우와 씬 직결 변경은 별도로 다시 확인한다.

| 대상 | 현재 연결 및 재검사 조건 |
|---|---|
| `63f66d` · `d6746e` Assassin | 달리기 클립을 공유한다. 참조하는 프리팹과 무기표가 없고 유라는 적 `48ab26`, 플레이어 `597eac` 쌍검이다. |
| `a39b32` 창 · `62be58` 채찍 | [제작 입력](../../../../Assets/02.Scripts/Editor/P09Builder/Build/Steps/ApplyWeaponStep.cs)이다. 필드 창병은 `59f031`, 적 리안은 `61d7bc`, 플레이어 리안은 `09c62b`를 골라 쓴다. |
| `7a8e9c` 쌍도끼 | 이전 화린·리안 무기표 11번에만 있다. 현재 사용 중인 표는 화린 `8ef5ce`와 리안 `e899fc`다. |
| `802383` · `6480e1` 카타나 | 전자는 실험용 PlayerModel_Raon_S3ScaleCandidate와 복제 입력, 후자는 구 MonsterActor_Raon과 구 씬 CombatTest·LakeOfLife·HarvestOfPlain에 남는다. 현재 플레이어는 `bdf6b9 → e65aab → efc23c`, 현행 훈련장과 대체자는 `a522fa`다. 전진 3키는 플레이어와 동일 체형·클립·시간 표본 26~28이라 중복으로 합산하지 않았다. |
| `b52f88` 사쿠라드래곤 | 프리팹과 정의가 서로 참조하고 외부 스폰 연결은 발견하지 못했다. [스킨 측정](skin-space/rigs.tsv)의 비순환과 접지 오차를 재등장 전 검토한다. |

## 기술 보류 및 오분류 방지

- [본체 식물](../../../../Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_MainPlant.asset)과 [뿌리 식물](../../../../Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_PlantRoot.asset) 각 9개 ID는 기본 추격 배율 0, 순찰 꺼짐, 이동 슬롯은 대기뿐이다. 체력 40% 이하 단계에는 추격 배율 1.2가 있다. [EnemyAIController](../../../../Assets/02.Scripts/GameActor/Component/Enemy/EnemyAIController.cs)의 `HandleTargetAcquired`는 BT 바깥에서도 추격 상태로 전환할 수 있다. 저체력에서 외부 감지 시 이동하는지 확인할 때까지 보류한다. 새끼 식물은 별도 보행 리그다.
- 미등록 [늑대 정의](../../../../Assets/10.Datas/World/Wildlife/Combat/Wolf_Definition.asset)의 프리팹 GUID `7a10a5f358588a84b9bde31660fbbfde`는 디스크 대조에서 해석되지 않았다. [빌더](../../../../Assets/02.Scripts/Tool/Editor/Map/WildlifeWolfAuthoring.cs)의 `PrefabPath`에도 전투 프리팹이 없다. [원본 리그](../../../../Assets/08.Models/Wildlife/WoodlandWolf.fbx.meta)와 걷기·달리기 클립의 각 22개 경로는 존재한다. 별도 야생동물 프로필 APD_Wolf를 대체 프리팹으로 쓰지 않는다.
- 그리핀은 [추격](../../../../Assets/02.Scripts/GameActor/State/Enemy/EnemyFlying/EnemyFlyingChaseState.cs)에서 Run, [순찰](../../../../Assets/02.Scripts/GameActor/State/Enemy/EnemyFlying/EnemyFlyingPatrolState.cs)에서 Walk를 사용한다. 월식나방도 지상 AI와 발끝 본이 있다. 두 그룹은 공중 전용으로 제외하지 않았다.
