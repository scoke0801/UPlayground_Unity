# UPlayground Unity MCP Editor 운영

## 연결과 상태

- 적용 기준은 [패키지 manifest](../../../../Packages/manifest.json)의 CoplayDev `com.coplaydev.unity-mcp` v10.3.0과 현재 클라이언트가 노출한 도구 스키마다. `uplay_*`는 [프로젝트 C# 어댑터](../../../../Assets/02.Scripts/Tool/Editor/AgentMcp/Mcp/)에서 표준 MCP 도구로 등록된다. 최신 상류 예제의 도구와 인자는 설치본·현재 연결에서 대조한다.
- 대상이 불분명하거나 인스턴스가 여럿이면 `mcpforunity://instances`를 읽고 UPlayground의 `Name@hash`로 `set_active_instance`를 지정한다. `mcpforunity://project/info`의 `data.projectRoot`가 작업 저장소인지 확인한다. Codex 리소스 읽기의 서버 키는 `unityMCP`이며 URI는 그대로 전달한다.
- 변경이나 테스트 전 `mcpforunity://editor/state`의 `data.staleness.is_stale`, `data.advice.ready_for_tools`, `blocking_reasons`, `data.compilation`, `data.assets`, `data.tests`, `data.editor.play_mode`를 확인한다. 스냅샷이 오래됐거나 Editor가 전환 중이면 `recommended_retry_after_ms`와 실제 작업 상태를 보고 다시 조회한다. `uplay_state snapshot`은 게임·씬 상태를 보완한다. 테스트나 import가 유휴인지 확인할 수 없는 연결에서는 조회·정적 확인까지만 진행한다.
- `ready_for_tools=true`여도 `editor`, `compilation`, `tests` 또는 필요한 활동 필드가 `null`이면 해당 상태는 미확인이다. 프로젝트 경로를 확인한 뒤 읽기 전용 `uplay_state snapshot`으로 호출 경로를 확인하고 Editor 상태를 다시 읽는다. `snapshot`의 `mode=edit`은 컴파일·import·테스트 유휴의 증거로 쓰지 않는다.

## 일반 호출과 컴파일

- GameObject나 에셋 조회는 대상과 반환 필드를 좁힌다. 독립 조회는 `batch_execute`로 묶을 수 있다. `fail_fast`는 이후 호출을 중단하는 옵션이므로 앞 단계 결과는 남는다. 배치 전체의 `success`와 함께 각 항목의 `callSucceeded`와 `result.success`를 확인한다. `parallel: true`를 요청해도 실제 적용은 `parallelApplied`로 확인한다. 컴파일·Play 전환·저장처럼 앞 단계 완료에 의존하는 후속 호출은 분리한다.
- C# 수정 전 [Hot Reload 가이드](../../../../Assets/docs/guide/HOT_RELOAD_USAGE_GUIDE.md)와 [컴파일·복구 설계](../../../../Assets/docs/design/dev-tools/UNITY_MCP_HOT_RELOAD_WORKFLOW_DESIGN.md)를 따른다. 자신이 시작한 Play 중에 지원되는 변경을 했으면 Play를 끄지 않는다. 저장한 뒤 `uplay_session reload(files=[내가 고친 .cs])`로 적용하고 결과를 확인한다. Play 중 `Assets/Refresh`는 다른 세션의 저장까지 적용하고 컴파일을 Play 종료 뒤로 예약하므로 쓰지 않는다. 사용자가 `Ctrl+R`을 눌러 `compiling=true`가 계속 보이면 예약됐다는 뜻이며 기다릴 필요가 없다. 미지원 변경은 정상 컴파일을 요청하고, 리로드 후 최신 Editor 상태·Console 오류·후속 MCP 조회로 반영을 확인한다.
- 테스트는 [프로젝트 검증 지침](../../../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md)에 따라 관련 필터만 실행한다. `run_tests`가 반환한 `job_id`를 `get_test_job(wait_timeout=60)`으로 기다려 최종 상태와 실행·실패·건너뜀 건수를 확인한다. `tests_running`이나 연결 끊김이면 기존 작업 ID와 Editor 상태를 먼저 확인한다. 작업 기록만 남은 것이 확인됐을 때 `clear_stuck` 지원 여부를 본다. 정리 명령은 실제 실행 중인 테스트를 중지하지 않는다.

## 응답 끊김과 도구 누락

1. Play 로딩·컴파일·리로드 직후의 연결 오류는 Editor 상태와 기존 작업의 `status`로 진행 여부를 확인한다. 반영 여부가 불명확한 쓰기 호출은 대상과 결과부터 대조한다.
2. `uplay_*`가 사라졌거나 `args` 타입이 소스와 다르면 [래퍼 변경 검증](wrapper.md)의 등록 확인 순서를 따른다.
3. 같은 오류가 이어지면 차단된 단계와 상태, 도구 오류, 마지막 성공 호출을 기록한다. 독립적인 오프라인 검증은 계속한다. 프로젝트 작업 중에는 열린 Editor 하나를 유지하며, 재시작부터 시도하거나 잠금·`Library`·`Temp`를 삭제하지 않는다.

상류 자료는 버전 차이를 확인할 때 참고한다. [CoplayDev 연결 진단](https://coplaydev.github.io/unity-mcp/guides/troubleshooting) · [일괄 호출](https://coplaydev.github.io/unity-mcp/reference/tools/core/batch_execute) · [테스트 작업](https://coplaydev.github.io/unity-mcp/reference/tools/testing/run_tests) · [커스텀 도구](https://coplaydev.github.io/unity-mcp/guides/custom-tools).
