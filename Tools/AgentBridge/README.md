# Codex와 Claude의 작업 조율

Windows에서 Node.js 22를 PATH에 두고 저장소 루트에서 두 CLI를 새로 시작한다. 기존 작업을 중단하거나 기존 Play를 넘겨받지 않는다. 연결 확인에는 `codex mcp get agent_bridge`와 `claude mcp get agent_bridge`를 쓴다. 두 세션에서 각각 `status`를 호출했을 때 sessions 목록에 서로의 ID가 있어야 한다.

각 CLI가 표준 입출력으로 실행한 서버가 같은 Windows 사용자와 프로젝트 경로의 명명된 파이프에 연결된다. 첫 연결 때 중계 프로세스가 시작되고 마지막 연결 종료 10초 뒤 종료된다. 별도 설치나 네트워크 포트가 필요 없다. 같은 사용자로 실행하는 신뢰한 로컬 도구끼리만 사용한다.

## Unity 테스트 인계

1. Codex가 `acquire(resource="unity", task="이동 테스트")`에서 acquired를 받고 실제 Play 소유 상태를 확인한다.
2. Claude도 같은 자원을 요청하면 중계 프로세스에서 기다린다. `acquire`의 `timeout`은 초 단위이며 생략하면 한 번에 최대 30분(1800초)을 기다린다. waiting이면 30초 안에 같은 요청을 보내 순번을 유지한다. 시간이 지나면 대기 순번이 취소된다.
3. Codex는 직접 시작한 Play를 종료하고 `release(resource="unity", note="테스트 종료, 편집 모드 확인")`를 보낸다. 대기 중인 Claude의 호출이 인계 메모와 함께 acquired로 끝난다. 이전 메모는 작업 성공을 보장하지 않는다.
4. 대기를 취소할 때도 release를 쓴다. 소유자 연결이 끊기면 다음 대기자에게 경고와 함께 순서가 넘어간다. 중계 프로세스 자체가 종료되면 모든 상태가 사라진다. 다시 연결하고 실제 에디터 상태를 확인한다.

Blender는 resource에 blender를 지정한다. 같은 연결에서 재획득은 중복 집계하지 않는다. 연결 하나를 공유하는 여러 작업은 같은 소유자로 보이므로 별도 CLI로 실행한다. 사용권은 협력 규칙이며 Unity와 Blender의 직접 조작을 차단하지 않는다. 연결이 살아 있는 동안 소유권은 만료되지 않는다.

두 클라이언트의 AgentBridge 호출 제한은 인계와 응답에 2분 여유를 두고 32분으로 맞춘다. Codex는 `.codex/config.toml`의 `tool_timeout_sec = 1920`, Claude는 `.mcp.json`의 `timeout` 값 1920000밀리초를 쓴다. 이전 버전에서 전환할 때는 진행 중인 작업과 반환을 마친 뒤 이 프로젝트의 모든 AgentBridge 연결을 닫고 10초 이상 기다렸다가 두 클라이언트를 다시 시작한다. 기존 중계 프로세스가 살아 있으면 이전 대기 시간이 적용된다.

## Codex 호출

Codex에서 `functions.exec`를 쓰는 경우 아래 두 줄을 한 번에 실행한다. 실제 작업에 맞춰 자원과 요약을 바꾼다.

```js
// @exec: {"yield_time_ms":1860000}
text((await tools.mcp__agent_bridge__acquire({resource:"unity", task:"이동 테스트"})).content)
```

실행 도구가 제어권을 돌려주기까지 31분, MCP 클라이언트의 호출 제한은 32분이다. 인계되면 즉시 반환된다. 실행 환경이 먼저 셀 ID를 돌려주면 `functions.wait`에 같은 `cell_id`와 `yield_time_ms: 1860000`을 전달한다. 같은 요청이 실행 중일 때 새로 줄을 서지 않는다. `release`도 같은 MCP 연결에서 호출한다.

새 연결의 `status`에서 `clientAcquireSeconds`는 연결 쪽 기본 대기 시간, `brokerAcquireSeconds`는 중계 프로세스의 기본 대기 시간이다. 중계기 값이 없으면 이전 버전이다. 새 연결은 구형 중계기가 일찍 보낸 `waiting`을 내부에서 처리해 기본 30분까지 같은 순번을 이어 간다. 최종 `waiting`에는 이번 호출의 제한과 경과 시간(`timeoutSeconds`, `elapsedSeconds`)이 초 단위로 표시된다. 이미 실행 중인 연결에는 코드가 자동 반영되지 않는다.

## 메시지

`status`의 sessions에서 수신 ID를 골라 `send(to="세션 ID", message="작업 끝나면 결과를 알려 주세요")`로 보낸다. 상대는 `wait()`로 수신하고 from에 적힌 ID로 답한다. 메시지 대기는 기본 45초, 최대 90초다. 먼저 도착한 메시지는 연결당 100건까지 메모리에 보관한다. `wait(timeout=0)`은 즉시 한 건을 확인한다. sent는 전달 접수만 의미한다. 다른 작업 중인 모델을 깨우거나 턴이 끝난 CLI가 자동으로 응답하게 하지는 않는다. 사용권 인계에는 별도 메시지가 필요 없다.

## 검증

저장소 루트에서 `node Tools/AgentBridge/test.cjs`를 실행한다. 독립 파이프에 세 연결을 열어 실제 에디터를 건드리지 않고 대기와 반환, 연결 종료 및 양방향 메시지를 검사한다.
