# NPC 충돌 반응

- **FEEL-NPC-BUMP-01** “현재 NPC 부딪혀서 반응하는 처리. 너무 민감하게 반응하는 것 같아서 개선이 필요해. 빨리 달리기로 부딪힐 때만 대응”
- **구현 반영** 플레이어에게 이동 입력이 있고 지상 이동 상태에서 스프린트 중일 때 NPC 충돌 반응을 요청한다. 반응의 강도와 쿨다운, NPC 상황별 제한은 기존 수신기가 판정한다. [플레이어 충돌 콜백](../../Assets/02.Scripts/GameActor/MovementController/PlayerMovementController.cs) · [NPC 반응 수신기](../../Assets/02.Scripts/GameActor/Component/NPC/Bump/NpcBumpReceiver.cs)
- **자동 검사 통과** 2026-11-29 Unity 정상 컴파일과 도메인 리로드를 확인했다. `NpcBumpResolverTests`와 `NpcBumpMotionDataTests`는 EditMode 33/33 통과했다(MCP 작업 `f99a155551ba4f23aa10e10404f67f6c`). 실제 접촉 조건은 아래 Play Mode 절차로 확인한다.

## 사용자 테스트 대기

Editor Play Mode에서 RiverBasin4km 시작의 마을로 들어간다. 별도 저장 슬롯에서 평상시 상태의 주민 한 명을 골라 평소 입력 장치로 확인한다. [주민 위치](river-basin-story-writing.md#시작의-마을-npc-배치)

| ID | 조작 | 기대 결과 |
|---|---|---|
| BUMP-01 | 걷기와 일반 달리기로 주민에게 각각 닿는다. | 접촉할 때 주민의 움찔·밀림·충돌 대사가 발동하지 않는다. |
| BUMP-02 | 같은 주민 앞에서 거리를 두고 지상 스프린트로 정면 충돌한다. | 반응 가능한 주민이 충돌에 반응한다. |
| BUMP-03 | 주민에게 대시 동작 중 닿는다. | 대시가 지상 스프린트로 전환되기 전에는 충돌 반응이 발동하지 않는다. |

기대와 다르거나 Console에 새 오류가 나오면 `ID / 통과·실패·미수행 / 주민·입력 장치·실제 결과 / 화면 또는 Console 로그`로 기록한다.
