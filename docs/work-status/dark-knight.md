# 흑기사 보스 작업 상태

[전투 설계](../../Assets/docs/design/combat/monster/DARK_KNIGHT_DESIGN.md) · [전투 위키](../wiki/combat.md)

## 구현 반영

- [Boss_DarkKnight](../../Assets/10.Datas/Actor/Boss/DarkKnight/ActorDef_BossDarkKnight.asset)를 ActorDatabase에 추가했다. [프리팹](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_BossDarkKnight.prefab)은 남성형 DarkKnight 툰 외형과 오른손 검을 사용한다. 원본은 유지하고 모델과 사망 클립만 Humanoid 복제본으로 가져왔다. 대기·이동·피격·공격은 BossyEnemy 원본을 참조한다.
- [행동 규칙](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_DarkKnight.json)을 Unity 임포터로 생성하고 전용 행동 데이터에 연결했다. [AbilitySet](../../Assets/10.Datas/Ability/Actor/Boss/DarkKnight/AbilitySet_BossDarkKnight.asset)과 [모션 매핑](../../Assets/10.Datas/Actor/Boss/DarkKnight/BossDarkKnight_MotionSet.asset)에 세 공격을 연결했다.
- [BladeWake](../../Assets/03.Prefabs/FX/DarkKnight/BladeWake.prefab)는 검날 소켓에서 월드 공간으로 방출한다. [셰이더](../../Assets/03.Prefabs/FX/DarkKnight/BladeWake.shader)는 URP 불투명 화면 텍스처를 굴절시킨다. 해당 텍스처가 없는 설정에서는 잔광만 목표로 한다. 프로젝트 렌더 설정은 유지했다.

## 검증

- 좌우 걷기 매핑이 미등록 태그 `Walk.L`/`Walk.R`라 Player 빌드 검증에 실패했고 런타임에서도 선택되지 않았다. 런타임이 요청하는 `Walk.F.L90`/`Walk.F.R90`으로 바꿨다. 실제 좌우 이동 재생은 **사용자 테스트 대기**다.
- 편집 모드에서 ActorDatabase를 다시 가져온 뒤 전용 ActorDef 참조 1건과 `Contains("Boss_DarkKnight")`의 참 반환을 확인했다. 하네스 자체 검사 44개와 설계·상태 링크 검사를 통과했다.
- Unity MCP로 프리팹과 SO를 재조회했다. Humanoid 아바타 2개가 유효하고 모션 슬롯 12개와 공격 3개가 연결됐다. AI 역할과 HitPhase 수는 Opener 1, Punish 1, Signature 2다. 전용 SO에서 누락된 관리 참조 타입을 찾지 못했다.
- 격리 프리뷰에서 대기·횡베기 자세를 확인했다. 이식된 프리팹의 검끝을 30fps 기준 횡베기 68, 올려베기 93, 연격 55·120프레임에서 측정했다. 전방 좌표는 각각 1.71, 1.89, 1.89, 1.68m다. 충돌은 액터 기준 명시적 구체라 사거리 끝과 측면에서 체감 오차를 확인해야 한다.
- 셰이더 오류 없이 지원됨을 확인했다. 네 효과 이벤트를 검날에 실행한 뒤 60Hz로 입자를 시뮬레이션했다. 최대 입자는 각각 21, 30, 25, 29개였고 0.5초 뒤 모두 0개였다.
- **사용자 테스트 대기**. 다른 플레이 세션을 중단하지 않았다. 전투 소환 후 60% 전후의 공격 선택, 측면 회피와 후딜, 손잡이 밀착, 실제 TPS 화면의 굴절과 피격 피드백을 확인한다. 월드 배치와 Player·Addressables 빌드는 수행하지 않았다.
