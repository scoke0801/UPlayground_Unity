---
name: uplayground-playtest
description: UPlayground 인게임 검증·상용 품질 검수·회귀 재현·플레이 증거 판정, Unity MCP 래퍼(uplay_*) 변경·검증, 격리 Play, 상태·로그 조회, 게임패드 입력, 치트 재현, 맵·Editor 검증과 연결 진단에 사용한다.
---

# UPlayground Unity MCP 검증

UPlayground의 `uplay_*`를 우선 사용한다. [프로젝트 설계](../../../Assets/docs/design/dev-tools/UNITY_MCP_PROJECT_PORTING_DESIGN.md)와 [작업 상태](../../../docs/work-status/unity-mcp-uplay.md)에서 지원 범위와 이전 검증 결과를 확인한다. 일반 MCP 호출, 컴파일·테스트, 연결 복구가 필요하면 [Editor 운영](references/editor.md)을 연다.

래퍼의 도구 이름·인자·응답·등록·재시도 동작을 변경하거나 검증할 때는 [래퍼 변경 검증](references/wrapper.md)을 연다.

인게임 동작·회귀를 판정할 때는 [시나리오와 증거 판정](references/runtime.md)을 먼저 읽는다. 체감·화면·사운드·완성도 검수에는 [인게임 품질 검수 지침](../../../Assets/docs/guide/INGAME_QUALITY_REVIEW_GUIDE.md)을 함께 적용한다. 사용자 직접 테스트 운영과 빌드 제한은 [테스트 작업 지침](../../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md)을 따른다.

실행 전에 확인할 플레이어 행동과 실패 조건을 정한다. 호출 성공, 입력 완료, 게임 결과, 사용자 품질 판정을 각각 기록한다. 설계안의 `validation_*`를 호출하거나 없는 관측값을 추정하지 않는다.

재미·몰입·지루함·재도전 의욕을 검토할 때는 [재미 검증](../../../Assets/docs/guide/INGAME_QUALITY_REVIEW_GUIDE.md#재미-검증)을 적용한다. 기대하는 경험과 반대 증거를 먼저 정하고, 실제 선택과 사용자 발언을 근거로 지지·반증·보류를 기록한다. 자동 입력만 있으면 재미는 사용자 테스트 대기다.

## 작업에 맞는 시작점

| 목적 | 첫 호출 |
|---|---|
| 현재 게임·씬 상태 또는 오류 확인 | `uplay_state snapshot`. 상세 UI·파티가 필요하면 `detailed: true` |
| 맵 저작 경로·검증 선택 | `uplay_map inspect(profile)`. 프로필은 [map-profiles.json](../../../Tools/AgentMcp/map-profiles.json)에서 확인 |
| 기존 Editor 검증 찾기 | `uplay_tool search(filter, limit)`. 열린 씬과 `runnable` 확인 |
| 새 게임·가상 입력·치트 재현 | 아래 격리 Play 절차 |

## 격리 Play

에디터 플레이 화면을 동영상으로 녹화할 때는 [Unity Recorder 촬영 절차](../../../.agents/skills/uplayground-recorder/SKILL.md)를 따른다. 아래 `capture`는 정지 화면 확인용이다.

1. 코드·데이터 조회로 답할 수 있으면 그 경로에서 끝낸다. Play가 필요하면 `mcpforunity://editor/state`에서 UPlayground 인스턴스, Play 전환·컴파일·에셋 갱신·테스트 유휴를 확인한다. `uplay_state snapshot`의 `dirtyScenes`와 `compileFailed`도 확인한다. 사용자나 다른 작업이 Editor를 쓰고 있으면 조회와 오프라인 검사를 진행한다.
2. `uplay_session start(character)`로 타이틀과 같은 새 게임 경로를 실행한다. `load(slot)`은 저장 복사본에서 시작하며, 현재 빌드 씬에 연결된 슬롯을 확인했을 때 사용한다. 알려진 불러오기 사례와 한계는 작업 상태를 확인한다. 두 호출은 `READY`나 실패까지 최대 240초를 기다렸다가 돌아오므로 `status`를 반복하지 않는다. 시간 초과, `PENDING`, 연결 오류로 끊겨도 작업은 계속되므로 `status`를 한 번 호출해 이어서 기다린다. `READY` 뒤 실제 `mapId`, `player`, `paused`, `ui`를 확인한다. 가이드 팝업은 `READY` 뒤 자동으로 닫히고 닫은 수는 `status`의 `dismissedGuides`에 남는다. 닫는 동안 입력 단계의 시간도 멈춘다. 팝업 자체를 확인할 때는 `start(guides=true)`로 시작하고 `{ "press": "Cancel", "map": "UI" }`로 닫는다. 시작 지급을 검사할 때는 `verify`의 `expected`와 `actual`을 직접 비교한다.
3. `uplay_input list_actions(filter)`로 필요한 게임패드 바인딩을 확인한다. `run(requestId, steps)`에 연속 입력과 `wait`·`until`을 묶고 `status`에서 같은 `runId`의 마지막 결과와 관찰값을 읽는다. 도중에 멈춰야 하면 현재 작업의 입력을 `cancel`한다. 치트가 필요한 재현은 `uplay_cheat list`로 명령과 인자를 확인한 뒤 격리 세션에서 `run(requestId, command, args)`를 실행한다. `args`는 객체로 보낸다.
4. 확인 전 `snapshot`의 `logMark`를 기록하고, 필요한 시점에 `logs(since, limit)`나 입력 결과의 `logs`로 새 오류를 확인한다. 컴파일·리로드를 지나면 로그 기준점을 다시 잡는다. 화면이 필요하면 `capture`의 이미지 파일을 직접 연다. 게임 카메라 캡처에는 오버레이 UI가 빠진다.
5. Play 중 C#을 고쳤으면 저장한 뒤 `uplay_session reload(files=[내가 고친 .cs])`로 적용한다. Play와 진행 상태는 유지된다. `RELOADED`면 `newErrors`를 확인하고 이어간다. `COMPILE_ERROR`면 고쳐서 다시 부른다. `NEEDS_COMPILE`일 때만 Play를 끝내고 정상 컴파일한다. `files`를 생략하면 다른 세션이 저장한 변경까지 적용하므로 자기 파일을 적는다.
6. 이번 작업에서 시작한 세션은 성공·실패 모두 `stop`한다. 다음 대기자가 Play를 이어받을 때는 [켠 채 넘기기](../../../Tools/AgentBridge/README.md#play를-켠-채-넘기기)를 따른다. `stop`은 Play가 끝날 때까지 기다린다. `STOPPED`와 `data.playing=false`로 종료를 확인하고, `STOPPING`이나 시간 초과면 `status`를 한 번 호출해 이어서 기다린다. `data.compiling=true`면 컴파일이 끝난 뒤 다음 작업을 한다. `REUSED`는 기존 플레이의 위치·진행을 이어받으므로 현재 작업의 새 세션으로 취급하지 않는다. 저장은 uplay의 격리 경로를 사용한다. `PLAY_IN_USE`, `NO_OWNED_SESSION`, `NOT_OWNED`, `DIRTY_SCENES`가 반환되면 해당 상태를 보존하고 범용 Play·강제 저장·런타임 주입으로 우회하지 않는다.

입력·치트 재시도에는 같은 내용과 같은 `requestId`를 쓴다. 응답이 끊기면 먼저 상태를 조회한다. 시작·종료는 `uplay_session status`, 입력은 `uplay_input status`에서 확인한다. `uplay_session status`는 준비·종료가 진행 중이면 끝날 때까지 기다린다. 기다리지 않고 현재 상태만 보려면 `uplay_state snapshot`을 쓴다. `walkTo`는 보조 경로 탐색이다. 치트·보조·주입 여부와 `ledger.canProveProgression`을 확인하고, 개입이 있었던 실행은 상태 재현 근거로 기록한다. 전투 손맛·길 찾기·화면 품질 등은 [사용자 테스트 지침](../../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md)을 따른다.

## 맵과 Editor 검증

1. 프로필을 모르면 `uplay_map inspect`를 인자 없이 호출해 `matched`와 `profiles`를 확인한다. `inspect(profile)`의 `readFirst`, `activeScene`, `isTargetSceneOpen`, `validators`를 읽는다. 대상 씬이 활성인 Edit Mode에서 `validate(profile, validator)`에 프로필이 반환한 검증기 ID를 전달한다. `plan`·`apply`는 미지원이므로 저작은 프로필의 파이프라인을 따른다.
2. 맵 프로필 밖 검증은 `uplay_tool search`로 ID와 조건을 확인한 뒤 `run(id)`를 호출한다. 직접 실행하는 검증도 열린 씬을 대상으로 삼을 수 있으므로 씬 경로와 [허용 목록](../../../Tools/AgentMcp/tool-allowlist.json)의 실행 조건을 확인한다.
3. `INVOKED`가 오면 `data.output`의 보고서가 이번 호출로 생성·갱신됐는지 확인하고 `data.logs`와 함께 판정한다. 대상 씬에서의 맵 `validate` 성공 경로는 [작업 상태](../../../docs/work-status/unity-mcp-uplay.md)에 첫 실행과 결과를 기록한다.
