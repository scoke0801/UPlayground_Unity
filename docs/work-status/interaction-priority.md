# 상호작용 입력 우선순위

- 상태: A안 구현, **플레이 사용자 테스트 대기** (2026-12-18)
- 설계: [상호작용 입력 우선순위 설계](../../Assets/docs/design/ui-player/INTERACTION_PRIORITY_DESIGN.md)
- 순서: 브레이크 → 구조 → 줍기 → 대화·조사. 전멸 유예가 35% 아래면 구조 우선.

## 검증

- 수행: Core·Contracts·Data·Actor·UI·Assembly-CSharp·Editor·검사 프로젝트 `dotnet build` 오류 0.
- 수행: [선택 로직 검사](../../Assets/Tests/EditMode/ContextActionSelectorTests.cs) 7/7 통과. 보완 수정 뒤 콘솔에서 다시 7/7 통과.
- 수행: Unity 컴파일 오류 0, Core·UI·Input·Item·Movement·Combat·Ability Unity EditMode 1811/1818 통과(실패 7건은 데이터·수영 회복 검사). 실패: Griffin_Elite AbilitySet 연결, 수영 중 스태미나 회복 차단, `GA_PlayerKatanaAttackData_Rising` 비용, Myomyo·YeonHoa 지팡이 공격 수(2건), Boss_DarkKnight 등급 규칙, Sera 눈 깜빡임. 모두 이 작업이 바꾸지 않은 에셋·규칙을 검사한다.
- 미수행: 플레이 확인.

## 사용자 테스트 대기

| 번호 | 재현 | 기대 결과 |
|---|---|---|
| IP01 | 쓰러진 동료 곁에서 적을 브레이크 상태로 만든다 | 브레이크 F만 보이고 누르면 브레이크 공격 |
| IP02 | IP01에서 F를 누른 채 유지한다 | 브레이크 뒤에도 구조가 진행되지 않고, 뗐다 다시 누르면 구조 |
| IP03 | 구조를 길게 누르는 중에 브레이크 상태를 만든다 | 구조가 끊기지 않는다 |
| IP04 | 전멸 유예 게이지가 35% 아래일 때 IP01 | 구조 안내가 브레이크를 대신한다 |
| IP05 | NPC 곁에서 동료를 구조한다 | F 안내가 하나만 보인다 |
| IP06 | 게임패드로 바닥 아이템 곁에서 브레이크 대상을 만든다 | 브레이크가 먼저, 끝나면 줍기 |
| IP07 | 게임패드로 바닥 아이템 곁에 쓰러진 동료를 둔다 | 구조만 진행되고 같은 입력으로 줍지 않는다 |
| IP08 | 수영 중 줍기, 음용 중 브레이크와 대화 | 기존처럼 동작한다 |
| IP09 | 채집·조사처럼 진행형 상호작용 중 적을 브레이크한다 | 진행이 끊기지 않고 취소 입력도 그대로 동작한다 |
