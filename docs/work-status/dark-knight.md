# 흑기사 보스 작업 상태

[전투 설계](../../Assets/docs/design/combat/monster/DARK_KNIGHT_DESIGN.md) · [전투 위키](../wiki/combat.md)

## 현재 상태

**일반 흑기사 공격 3종 승인 완료**

[최종 모션](evidence/dark-knight/attacks-flow.mp4) · [청운 시점 실전](evidence/dark-knight/attacks-flow-play.mp4) · [최종 전후 비교](evidence/dark-knight/attacks-flow-comparison.mp4)

[공격 저작 스크립트](../../Tools/Locomotion/BakeDarkKnightAttacks.csx)로 [횡베기·올려베기·검의 심판](../../Assets/10.Datas/Actor/Boss/DarkKnight/)을 생성한다. 대기 자세에서 검을 당기고 회수하며, 심판은 첫 타의 궤적을 이어 왼쪽에서 머리 위로 검을 들어 올린다. 올려베기와 심판은 시련도 공유한다. 전용 전진 횡베기와 돌진을 다시 구울 때는 시련 이동 곡선을 유지한다.

- 일반 보스 격리 Play에서 공격 순서를 지정해 네 타격 모두 피해를 확인했다. 횡베기 진입 직후 게임 시간이 한 프레임 멈췄고 이후 공격 중 재생 정지나 역행은 없었다. 촬영 중 오류 0건, 원문 미확인 경고 1건이었다.
- Unity EditMode의 `BossTrialTests`와 `BladeWakeTests` 46건이 통과했다. 시련 올려베기 끝과 돌진 시작의 골반·양발 위치는 일치했다. 최종본의 시련 실전과 경사면은 별도로 확인하지 않았다.

## 별도 검증 자료

- 일반 3개 모션 4구간과 시련 8개 모션 9구간에서 `BladeWakeEvent`가 본 평가 후 검날 양끝을 추적한다. [검흔 설정](../../Assets/10.Datas/Actor/Boss/DarkKnight/BladeWake.asset)에서 리본 수명과 입자 밀도를, [재질](../../Assets/03.Prefabs/FX/DarkKnight/BladeWake.mat)에서 굴절 강도를 조정한다. 연무에는 프로젝트의 Hovl Studio `Noise28`을 사용한다. 시련 재저작 시에는 `BossTrialAuthoring.AddBladeWakes`가 원본 프레임을 각 동작의 시간으로 변환한다.

[시련 대련 장면](evidence/dark-knight/command.png) · [오른손 확대](evidence/dark-knight/grip.png) · [옆자락 확대](evidence/dark-knight/cloth.png) · [이동 6종 영상](evidence/dark-knight/locomotion.mp4)

[시련 전환 전후 영상](evidence/dark-knight/transition.mp4) · [첫 프레임](evidence/dark-knight/transition.jpg) · [일반 전환 영상](evidence/dark-knight/transition-normal.mp4) · [프레임별 정점·충돌체·깊이](evidence/dark-knight/transition.csv) · [허리 천 수정 전](evidence/dark-knight/waist-before.png) · [수정 후](evidence/dark-knight/waist-after.png)

이전 시련 검사에서 소환 직후 보행 중 허리 천과 충돌체가 최대 110mm 겹친 표본이 있었다. 화면 관통 여부와 원인은 미확인이다.

## 최초 이식 기록

- [Boss_DarkKnight](../../Assets/10.Datas/Actor/Boss/DarkKnight/ActorDef_BossDarkKnight.asset)를 ActorDatabase에 추가했다. 남성형 DarkKnight 툰 외형과 오른손 검을 사용했다. 원본은 유지하고 모델과 사망 클립만 Humanoid 복제본으로 가져왔다. 최초 이식 당시 대기·이동·피격·공격은 BossyEnemy 원본을 참조했다.
- [행동 규칙](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_DarkKnight.json)을 Unity 임포터로 생성하고 전용 행동 데이터에 연결했다. [AbilitySet](../../Assets/10.Datas/Ability/Actor/Boss/DarkKnight/AbilitySet_BossDarkKnight.asset)과 [모션 매핑](../../Assets/10.Datas/Actor/Boss/DarkKnight/BossDarkKnight_MotionSet.asset)에 세 공격을 연결했다.
- [BladeWake](../../Assets/03.Prefabs/FX/DarkKnight/BladeWake.prefab)는 검날 소켓에서 월드 공간으로 방출한다. [셰이더](../../Assets/03.Prefabs/FX/DarkKnight/BladeWake.shader)는 URP 불투명 화면 텍스처를 굴절시킨다. 해당 텍스처가 없으면 검흔과 입자만 그린다. 프로젝트 렌더 설정은 유지했다.
