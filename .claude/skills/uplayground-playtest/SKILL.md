---
name: uplayground-playtest
description: UPlayground를 Unity MCP의 uplay_* 도구로 실행·조작·확인한다. 게임을 플레이 모드로 띄워 상태를 보거나, 가상 게임패드로 입력하거나, 치트로 상황을 만들거나, 맵 검증·에디터 검증 도구를 돌릴 때 사용한다. 코드 수정·컴파일만 하는 작업이나 사용자 체감·아트 품질 판정에는 쓰지 않는다.
---

# uplay 플레이 검증

정본: [설계](../../../Assets/docs/design/dev-tools/UNITY_MCP_PROJECT_PORTING_DESIGN.md) · [작업 상태(검증 범위와 알려진 한계)](../../../docs/work-status/unity-mcp-uplay.md)

## 확인이 안 된 부분과 주의 (2026-12-02)

- `uplay_map validate`는 대상 씬을 연 상태에서 실행해 보지 않았다. 처음 쓸 때 보고서를 확인하고 결과를 작업 상태 문서에 기록한다.
- `verify`는 수량이 달라도 `OK`다. `expected`와 `actual`을 직접 대조한다.
- 안내 팝업으로 일시정지돼도 `ready=true`일 수 있다. `paused`와 `ui`를 함께 보고, `{press:'Cancel', map:'UI'}`로 닫는다.
- `load`는 성공을 확인하지 못했다. 슬롯 0은 빌드 목록에 없는 씬을 가리켜 실패했고 슬롯 1도 같은 상태로 추정한다. 불러올 수 있는 저장이 있는지 모르면 `start`를 쓴다.

## Play에 들어가기 전

- `mcpforunity://editor/state`에서 Play·컴파일·테스트가 모두 유휴인지 확인한다.
- 다른 작업이 같은 Editor를 쓰는 흔적(방금 바뀐 파일, 실행 중 테스트)이 있으면 진입하지 않는다. Play 한 번이 Editor를 몇 분 점유하고, Play 중 스크립트 변경은 컴파일을 걸어 세션을 멈춘다.
- 코드·데이터 확인만으로 답할 수 있으면 Play를 켜지 않는다.

## 순서

1. `uplay_state` — 지금 상태를 먼저 본다.
2. `uplay_session` `start`(character) 또는 `load`(slot). `PENDING`이면 충분히 기다린 뒤 `status`. 기본 시작 맵은 보통 1~4분 걸린다.
3. 필요하면 `uplay_cheat`로 상황을 만든다. 이후 실행은 진행 검증 근거가 아니다.
4. `uplay_input` `run` → `status`. 여러 단계를 한 번에 보내고 `wait`/`until`로 결과를 확인한다. 단계마다 호출하지 않는다.
5. 화면 판단이 필요할 때만 `uplay_state` `capture` 후 이미지를 연다(오버레이 UI 제외).
6. `uplay_session` `stop`. 확인이 끝나면 바로 종료한다.

## 규칙

- `uplay_input run`·`uplay_cheat run`에는 `requestId`를 넣는다. 응답이 끊기면 **같은** ID로 다시 보낸다.
- `Timeout receiving Unity response`, `Connection closed…`는 로딩 중에 날 수 있다. 30초쯤 뒤 `status`로 확인한다.
- `PLAY_IN_USE`, `NO_OWNED_SESSION`, `DIRTY_SCENES`는 우회하지 않는다. 사용자의 플레이·씬 변경을 보호하는 거부다.
- `uplay_cheat`의 `args`는 객체로 보낸다. 클라이언트에 보이는 스키마가 배열이어도 서버는 배열을 거부할 수 있다.
- `walkTo`는 경로를 도구가 정한다(`assisted`). 길 찾기·학습 경험의 근거로 쓰지 않는다. 전투 반응 타이밍·손맛 판정은 사용자 테스트로 남긴다.
- 맵 작업은 `uplay_map inspect`가 알려주는 지침을 먼저 읽는다. `validate`는 `profile`을 받고 그 씬이 열려 있을 때만 실행한다. `uplay_tool`로 직접 실행하는 검증은 열린 씬을 검사하므로 씬을 먼저 확인한다.
- 도구의 인자 형식을 바꾼 뒤에는 `/mcp` 재연결이 필요할 수 있다. MCP 서버가 처음 등록한 스키마를 유지하는 것을 관찰했다.
- `uplay_tool`의 `INVOKED`는 통과가 아니다. 보고서 파일로 판정한다.
- 같은 목적의 `execute_code`를 반복해서 쓰게 되면 uplay 도구 추가를 제안한다.
