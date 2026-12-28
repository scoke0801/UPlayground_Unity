# Unity MCP 프로젝트 전용 계층(uplay) 작업 상태

- 설계: [UNITY_MCP_PROJECT_PORTING_DESIGN.md](../../Assets/docs/design/dev-tools/UNITY_MCP_PROJECT_PORTING_DESIGN.md)
- 코드: `Assets/02.Scripts/Tool/Editor/AgentMcp/` (MCP 어댑터는 하위 `Mcp/`), 공용 시작 순서 `Assets/02.Scripts/UI/Scene/NewGameStartFlow.cs`
- 사용자 결정(2026-12-01): 설계 8절 권장안 4개를 채택했고 "끝까지 진행" 지시를 받아 0~4단계를 범위로 한다. 5단계는 사용 빈도 확인 뒤다.

## 인게임 검증과 품질 인수

- [전달 설계](../전달용/Unity_MCP_Runtime_Validation_Design.html)와 현행 입력 파서·실행 결과·응답 어댑터·캡처 범위를 대조해 [검증 스킬](../../.claude/skills/uplayground-playtest/SKILL.md)에 [실행과 판정 절차](../../.claude/skills/uplayground-playtest/references/runtime.md)를 연결했다. 전달 원문은 현재 Git 미추적 상태다. 설계의 `validation_*`와 QA Player는 이번 구현 범위에 포함하지 않았다.
- [인게임 품질 검수 지침](../../Assets/docs/guide/INGAME_QUALITY_REVIEW_GUIDE.md)에 분야별 합격선, 증거 요건, 결함 등급과 사용자 명세를 정리했다. 평지 이동·약공 대조·문 앞 락온은 절차 예시다. 실제 게임의 품질 판정은 사용자 테스트 대기다.
- 재미 검증에 초행과 재방문 구분, 자발적 선택과 발언 대조, 강적 반격 사례를 반영했다. 실제 재미 가설은 사용자 테스트 대기다.
- 스킬 형식 검사, 입력 예시 JSON 파싱, 관련 문서의 로컬 경로, 하네스 자체 검사 44건 통과. 문서 작업으로 Unity 컴파일·Play·Player 및 Addressables 빌드는 미수행이다.

## Play를 끄지 않고 코드 적용 (2026-12-28)

- `uplay_session`에 `reload(files)`를 더했다. uplay가 시작한 Play에서만 Hot Reload로 적용하고, 결과와 적용 뒤 새 오류 수를 돌려준다. 결정과 실측은 [Hot Reload 상태](unity-hot-reload.md)와 [ADR 0009](unity-hot-reload/adr/0009-agents-share-play.md)에 있다.
- Play 중 스크립트가 import돼 컴파일이 종료 뒤로 예약된 상태를 `snapshot`은 `compileAfterPlay`로 표시한다. `uplay_tool`도 이 상태를 컴파일 중으로 보고 막지 않는다.
- 확인: `AgentMcpTests` 41/41 통과. 미수행: 다시 연결한 MCP 클라이언트에서 `files`를 직접 보내기.

## 세션 시작·종료를 한 번의 호출로 대기 (2026-12-27)

- `uplay_session`에 MCP 패키지의 서버 폴링(`RequiresPolling`, `PollAction=status`, 최대 240초)을 켰다. start·load는 `READY`나 실패까지, stop은 Play 종료까지 기다렸다가 돌아온다. 진행 중 응답은 `AgentResult.Pending`으로 표시한다. Codex의 unityMCP 호출 제한은 120초에서 300초로 늘렸다.
- 종료 중 `status`가 Play가 끝나기 전에 `STOPPED`를 돌려주던 동작을 `STOPPING`으로 구분했다. 상태 응답에 `playing`과 `compiling`을 더했다.
- 확인: `AgentMcpTests` 30/30 통과. 새 stdio 클라이언트에서 `start Cheongun` 1회 호출 41.8초 뒤 `READY`, `stop` 1회 호출 3.1초 뒤 `STOPPED`. 새 오류 0, 격리 저장 폴더 삭제 확인.
- 미수행: `load`의 대기, 240초 시간 초과 뒤 `status`로 이어서 기다리기, 로딩 중 연결이 끊겼을 때의 자동 재조회.
- 이미 열린 세션은 MCP를 다시 연결하기 전까지 이전처럼 `PENDING`을 바로 받는다.
- 기본 캐릭터를 타이틀에서 고를 수 없던 `Raon`에서 `Cheongun`으로 바꿨다. 기본값이 다시 선택 불가가 되면 `AgentMcpTests`가 실패한다.
- **타이틀에서 멈추던 문제:** `refresh_unity(scope=scripts)`로만 컴파일하면 에셋 DB에 스크립트 변경 표시가 남아, Play에 들어가는 순간 컴파일이 다시 예약된다. 이 컴파일은 Play가 끝나야 시작하는데 세션은 그 끝을 기다렸다. 이제 새로고침과 컴파일을 먼저 끝낸 뒤 들어가고, Play 중에는 컴파일을 기다리지 않는다. Play 중 예약되면 `data.note`로 변경 전 코드임을 알린다.
- **시작 호출이 연결 오류로 돌아오던 문제:** 재연결 직후 MCP 서버의 도구 목록 통신이 Play 진입과 겹치면 연결이 끊겼다. 조회에 두 번 답한 뒤 들어가게 했다(조회가 없으면 8초 뒤).
- **가이드 팝업:** `READY` 뒤 자동으로 닫고 수를 `dismissedGuides`에 남긴다. 닫는 동안 입력 단계의 시간도 멈춘다. `guides=true`면 닫지 않는다.
- 확인: `AgentMcpTests` 34/34. 스크립트 변경 직후 `start` 1회 67.5초, 변경 없이 1회 44.8초에 `READY`. 팝업 2개 자동 닫힘과 입력 완료, `guides=true` 유지와 뒤로 가기 닫힘. 새 오류 0.
- stdio에서 여러 세션이 서로 연결을 끊던 한계는 아래 「HTTP 전송 전환」으로 해소했다.

## HTTP 전송 전환 (2026-12-28 완료)

- **현재 구성:** Unity가 띄운 HTTP 서버 하나(`http://127.0.0.1:8080/mcp`)를 모든 세션이 공유한다. Editor가 열릴 때 서버도 자동으로 시작한다. EditorPrefs는 `MCPForUnity.UseHttpTransport=true`, `AutoStartOnLoad=true`, `ProjectScopedTools.LocalHttp=false`다.
- **클라이언트:** `.codex/config.toml`과 `~/.codex/config.toml`의 `unityMCP`는 둘 다 `url` 방식이어야 한다. 한쪽에 `command`가 남으면 설정이 합쳐져 `url is not supported for stdio`로 Codex가 시작되지 않는다. Claude Code는 로컬 범위 `UnityMCP`(`type=http`, `timeout=300000`)를 쓴다.
- **사용 정보 전송 끔:** 서버가 Editor의 환경 변수를 이어받으므로 [AgentMcpServerEnvironment.cs](../../Assets/02.Scripts/Tool/Editor/AgentMcp/Mcp/AgentMcpServerEnvironment.cs)가 `UNITY_MCP_DISABLE_TELEMETRY=1`을 지정한다.
- **전환 이유:** stdio는 새 연결이 오면 기존 연결을 모두 끊는다(v10.4.0 이후 main도 같다). 끊긴 쪽은 같은 명령을 최대 5번 다시 보내며, 원래 명령이 그 전에 끝났으면 다시 실행될 수 있다(코드로 확인, 재현은 하지 않음).
- **동시 접속:** 편집 모드에서 클라이언트 4개의 동시 호출 21건 성공. 가짜 Unity와 클라이언트 5개로 긴 작업 중 조회 40/40, 중복 실행 0.
- **실제 클라이언트:** Claude Code가 `uplay_session start`·`stop`을 각각 한 번 호출해 `READY`(54.2초)와 `STOPPED`를 받는 동안 Codex의 `uplay_state` 3회가 모두 성공했다. Claude Code는 별도 시험 서버의 75초 호출도 기다렸다.
- **컴파일:** 도메인 리로드 뒤 자동으로 다시 연결된다. 그동안 온 새 조회는 최대 8초 기다렸다 성공했고, 리로드 순간 실행 중이던 호출만 실패로 돌아왔다. 이때는 재전송되지 않으므로 결과를 확인한 뒤 다시 호출한다.
- **자동 시작:** 서버를 내리고 자동 시작 기록을 지운 뒤 리로드해 약 11초 만에 새 서버와 연결을 확인했다. Editor를 실제로 껐다 켜는 확인은 미수행이다.
- **남는 제한:** Unity가 바쁘면 `read_console`은 약 6초 뒤 재시도 안내를 돌려준다. 명령은 하나씩 처리되므로 AgentBridge 사용권은 그대로 쓴다. Claude 데스크톱 앱의 `unityMCP`는 stdio로 남아 있어 Unity에 연결되지 않는다.
- **되돌리기:** Unity의 MCP 창에서 전송 방식을 stdio로 바꾸고, 클라이언트 세 곳을 `uvx --offline --from mcpforunityserver==10.3.0 mcp-for-unity --transport stdio`로 되돌린다.

## 래퍼 검증 스킬 개선 (2026-12-05)

- 기존 [프로젝트 스킬](../../.claude/skills/uplayground-playtest/SKILL.md)에 [래퍼 변경 검증](../../.claude/skills/uplayground-playtest/references/wrapper.md)을 연결했다. CoplayDev의 현재 스키마 대조, Unity Open MCP의 작업별 참조 문서, Unity MCP Efficient의 본문 결과 판정과 재전송 방지 방식을 현행 어댑터에 맞췄다. Becool3000의 브리지 진단은 기존 Editor 운영과 역할이 겹치고, Efficient 스킬은 별도 HTTP 프록시를 전제로 해서 외부 스킬 설치는 생략했다. [CoplayDev](https://github.com/CoplayDev/unity-mcp/blob/beta/unity-mcp-skill/SKILL.md) · [Unity Open MCP](https://github.com/AlexeyPerov/Unity-Open-MCP/blob/master/docs/skills.md) · [Unity MCP Efficient](https://github.com/Vangardo/unity-mcp-efficient#problems-handled-at-the-boundary) · [Unity Dev Assistant](https://github.com/becool3000/unity-dev-assistant-skills).
- 실제 연결에서 `uplay_*` 6개의 노출과 치트 `args` 객체·입력 `steps` 배열을 확인했다. `uplay_state snapshot`은 `mode=edit`, `uplay_session status`는 `NO_SESSION`, `uplay_map inspect`는 정상 프로필과 `UNKNOWN_PROFILE` 거부를 반환했다. 거부 응답의 MCP `isError=false`와 본문 `success=false`를 함께 확인했다.
- 첫 `editor/state`는 `ready_for_tools=true`여도 Editor·컴파일·테스트 데이터가 `null`이었다. 다시 읽었을 때 `activity.phase=idle`, 컴파일·에셋 갱신·테스트 비활성이 확인됐다. [Editor 운영](../../.claude/skills/uplayground-playtest/references/editor.md)에 부분 응답 판정 기준을 반영했다.
- 하네스 자체 검사 43건, 스킬 머리말과 로컬 링크 25개 확인이 통과했다. 이번 변경은 스킬과 문서 범위다. Unity 컴파일·EditMode·Play·맵 검증기 실행은 미수행이다.

## 스킬 운영 개선 (2026-12-04)

- 기존 [프로젝트 스킬](../../.claude/skills/uplayground-playtest/SKILL.md)에 목적별 첫 호출, 격리 Play의 진입·종료, 끊긴 응답 복구, 검사 보고서 판정을 반영했다. [Editor 운영](../../.claude/skills/uplayground-playtest/references/editor.md)에 인스턴스 확인·배치 결과·컴파일·테스트 작업 진단을 두었다. C# 변경의 적격성과 복구는 기존 Hot Reload 문서를 따른다.
- 웹 조사 결과를 [패키지 manifest](../../Packages/manifest.json)의 CoplayDev v10.3.0과 현재 도구에 대조했다. Unity Technologies가 교체를 안내한 대상은 자체 `com.unity.ai.assistant`의 Editor 내 서버이며, 공개 문서는 GitHub에서 설치한 제3자 패키지를 영향 범위에서 제외한다. 이 저장소는 현행 CoplayDev 연결을 기준으로 삼았다. [Unity 안내](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli) · [CoplayDev 저장소](https://github.com/CoplayDev/unity-mcp).
- 현재 연결의 읽기 전용 확인은 통과했다. `project/info`는 저장소 경로와 Unity 6000.3.21f1, `editor/state`는 UPlayground에서 유휴 상태를 반환했다. `snapshot`은 RiverBasin4km, `session status`는 `NO_SESSION`, `map inspect`는 프로필과 열린 대상 씬, `tool search`는 실행 가능한 스토리 배치 검증을 반환했다. 장면 조회 2건을 묶은 배치는 두 결과가 성공했고, 병렬 요청의 실제 적용은 `false`였다. 현재 치트 인자 스키마는 객체로 노출됐다.
- 하네스 자체 검사 43건과 변경 문서의 로컬 링크 21개가 통과했다. 스킬 머리말은 PowerShell로 검사했다. 현재 환경에서 Python 실행 경로를 사용할 수 없어 `quick_validate.py`는 미수행이다. Play·맵 `validate`·불러오기·컴파일·테스트 작업과 연결 실패 복구의 실제 실행은 미수행이다. 이전 작업의 실측과 한계는 아래 기록을 따른다.

## 치트 `equipGlider` 추가 (2026-12-05)

`uplay_cheat`에 `equipGlider(itemId)`를 더했다. 파티 행글라이더를 장착하고, 보유하지 않았으면 하나 지급하며, 0 이하는 해제한다. 컴파일 뒤 `list` 응답에서 명령과 인자를 확인했고 격리 Play에서 601·603 장착을 실행했다. 도구 이름·인자 스키마는 바뀌지 않았다. [작업 기록](river-basin-onboarding-flow.md#구현-2단계--행글라이더-장비-기반--2026-12-05)

긴 EditMode 전체 실행(약 36분)은 `run_tests` 작업 추적이 초기화 시간 초과로 실패 처리했고, 뒤이어 요청한 실행은 Unity 쪽에 대기해 중복 실행됐다. 취소 뒤에는 `TestRunStatus`의 실행 중 표시가 남아 `MarkFinished`로 정리했다. 전체 실행 대신 `group_names`로 범위를 좁힌다.

## 단계 상태

| 단계 | 상태 | 근거 |
|---|---|---|
| 0. 노출 확인 | 구현 반영·확인 | 아래 |
| 1. `uplay_state`, `uplay_tool` | 구현 반영·확인 | 아래 |
| 2. 진입 | 구현 반영·새 게임 확인. 불러오기 성공 경로 미검증 | 아래 |
| 3. 조작·치트 | 입력·치트 구현 반영·확인(2026-12-02 추가 검증). 치트 일부 명령의 한계는 아래 | 아래 |
| 4. 맵 | `uplay_map inspect` 구현 반영·확인. `validate`는 실행 확인 전. `plan`/`apply` 미지원 | 아래 |
| 도입 문서 | 반영 | AGENTS.md 표, 코드 컨벤션, [uplayground-playtest 스킬](../../.claude/skills/uplayground-playtest/SKILL.md) |

## 0~1단계 (2026-12-01)

- 당시 전송 방식은 **stdio**였다. 커스텀 도구가 컴파일 직후 재연결 없이 `mcp__UnityMCP__uplay_*`로 노출됐고 이후 컴파일 뒤에도 호출됐다. 현재는 위 「HTTP 전송 전환」의 구성을 쓴다.
- `uplay_tool`: 검색(필터 "검증" 36건 중 5건 반환), `스토리 배치 검증` `INVOKED`(새 오류 0), `BUILD_BLOCKED`, `UNCLASSIFIED` 확인.
- 허용 목록은 [tool-allowlist.json](../../Tools/AgentMcp/tool-allowlist.json) 3개이며 모두 보고서 파일만 쓴다.

## 2단계: 진입

- 타이틀과 도구가 `NewGameStartFlow.TryStart`를 함께 부른다. 타이틀 프리팹의 `_mapConfigDB`와 Addressables `MapConfigDatabase`는 같은 에셋(GUID `a2af1c6a…`)이다.
- `uplay_session start Raon`: Boot → 타이틀 → `RiverBasin4km` `READY`. 세 번 실행해 약 73~90초, 새 오류 0.
- `verify`(2회 실행 동일): 시작 인벤토리 3종 기대 수량 일치, 서사 주인공 Raon의 `Bokusei.Special.HeavenlyBlade` 랭크 1, 다른 트리인 `Arin.…`은 0. 연속 실행의 중복 지급 없음.
- 재호출 `REUSED`, 게임 카메라 캡처를 열어 시작 지점의 플레이어·NPC·펫을 확인했다(오버레이 UI 제외, 미술 품질 판정 아님).
- 저장 격리: 격리 폴더 확인 뒤 `SaveGameDetailed(0)`를 실행해 파일이 격리 폴더에만 생겼다. 실제 `saves/` 5개 파일의 이름·크기·수정 시각은 전 구간 동일하다.
- 종료 뒤 `playModeStartScene`(이전 값 없음)과 저장 위치 지정이 복원됐다.
- 폴링: 당시에는 첫 호출이 즉시 `PENDING`을 반환해 `status`를 직접 다시 호출했다. 현재는 [서버가 대신 기다린다](#세션-시작종료를-한-번의-호출로-대기-2026-12-27).
- 로딩 중 `Timeout receiving Unity response`, `Connection closed before reading expected bytes`가 여러 번 났다. 잠시 뒤 `status`로 확인하며 부작용 명령을 새 ID로 다시 보내지 않는다.
- 명령 재전달: `start`를 한 번 호출했는데 3초 전에 만든 작업이 `BUSY`를 돌려줬다. Editor.log에는 `Suppressed duplicate command resent on a new connection; awaiting the in-flight result`가 있다. 패키지는 실행 중인 명령만 억제하므로, 끝난 명령은 uplay의 `requestId`로 막는다. 같은 `start`/`load`는 같은 작업으로 응답하고 `stop`은 `ALREADY_STOPPED`를 반환한다.
- 격리 폴더: 정상 `stop`이면 삭제하고 실패 세션은 남긴다. 삭제 코드가 생기기 전의 폴더 2개는 부산물로 지웠다.

### 불러오기: 실패 사례와 발견

- `load slot=0`은 실제 슬롯의 복사본을 읽었으나 저장된 씬 `LakeOfLife`가 빌드 씬 목록에 없어 전환이 거부됐다(사용자가 Console 오류를 전달).
- 슬롯 1은 **추정**이다. 기존 `P04 아린 시작` 검사는 이 슬롯의 씬이 `LakeOfLifeScenario`이길 요구하는데, `EditorBuildSettings.asset`에서 `LakeOfLife*.unity` 항목을 찾지 못했다. 슬롯을 직접 복호화하는 확인은 연결 끊김으로 끝내지 못했다. 따라서 불러오기 성공 경로를 시험할 저장이 없을 수 있다.
- 도구 결함: `LoadGameToScene`이 `true`여서 시간 초과까지 기다릴 상태였다. `IsLoading` 확인을 추가했다(컴파일 반영, 실행 확인 전).
- **기존 게임 결함 후보(S2, 미수정):** `LoadGameToScene`은 모든 매니저에 저장 데이터를 적용한 뒤, 씬 전환이 거부돼도 `true`를 반환한다. 타이틀 계속하기와 슬롯 메뉴는 `HideAllUI` 뒤 이 반환만 믿으므로 실제 플레이어가 UI가 닫힌 타이틀에 남을 수 있다. 코드 판독이며 화면 재현은 하지 않았다.

## 3단계: 입력·치트

- `list_actions`: 게임패드 바인딩이 조합 키까지 해석됐다(예: `Dodge` = `leftShoulder+rightShoulder`). 키보드 전용 `CheatPanel`은 해석되지 않는다.
- 실행 `verify-move-attack-1`: Editor 비포커스 상태에서 이동 → 공격(`state:Attack`) → 조합 키 회피(`state:Dodge`) 8단계 `DONE` 3.7초, 구간 새 오류 0. 이동 거리는 실행 전 위치를 남기지 않아 판정하지 않았다. 이후 결과에 시작·끝 위치와 수평 거리를 기록한다.
- 외부 종료: 입력 검증 중 uplay `stop` 없이 Play가 종료됐다. 세션은 `STOPPED`, 다음 입력은 `NO_OWNED_SESSION`으로 거부됐다. 가상 패드 0개, 입력 설정 기본값, 저장 위치 지정·시작 씬 복원, 해당 격리 폴더 삭제를 확인했다.
- 수정: 사전 조건 거부가 `requestId` 캐시에 고정되던 결함을 고쳤다(거부는 저장하지 않음).
- EditMode `AgentMcpTests`: 최신 코드에서 **23/23 통과**(2026-12-01 22:12, [테스트 코드](../../Assets/02.Scripts/Editor/AgentMcpTests.cs)). 바인딩 해석·재설정·조합 키, 시퀀스 검사, 도구 거부 규칙, 치트 인자, requestId, 맵 프로필 경로를 다룬다. 그 앞의 한 실행은 다른 작업의 컴파일과 겹쳐 초기화 시간 초과로 실패했다.

### 마지막 통합 검증: 중단

치트와 거리 측정을 모은 마지막 Play는 완료하지 못했다. 진입이 평소보다 크게 느렸고, 부팅 `Ready`·`Title` 씬에서 `isCompiling=true`가 이어졌다. 방금 감지된 외부 파일 변경과 같은 시기라 다른 작업의 스크립트 변경이 Play 중 컴파일을 건 것으로 판단한다. 재시도하지 않고 `stop`했다. 이때 `status`에 대기 이유가 없던 결함은 `blockers: compiling` 기록으로 고쳤다(실행 확인 전). 이후 다른 작업의 Play에는 격리 저장 경고가 없었고 실제 `saves/` 5개 파일은 그대로였다.

- `uplay_cheat`의 `args`를 `object`로 바꾼 뒤 클라이언트에 보이는 스키마는 계속 배열이었다. 2026-12-02에는 서버가 `[{...}]`를 Unity에 전달하기 전에 객체가 아니라며 거부했다. 서버는 최신이고 클라이언트 쪽 도구 정보가 오래된 것이다. **객체로 보낸다.**

### 추가 통합 검증 (2026-12-02, Editor 단독 사용)

컴파일 뒤 `AgentMcpTests` 23/23 통과. `uplay_session start Raon`은 48.6초에 `READY`, 새 오류 0.

| 항목 | 결과 |
|---|---|
| 이동 | 1.5초 입력으로 수평 8.1m |
| 입력 `requestId` 재전달 | 같은 `runId` 반환, 다시 실행하지 않음 |
| 시점 이동 | 카메라 yaw 0 → 101.8 |
| `walkTo` | 7.8m 보행 후 도착, 원장 `usedAssist`, `canProveProgression=false` |
| `cancel` | 2회 `CANCELLED`. 두 번째는 `GroundMove` 중이었고 이후 `Idle`로 멈춤 |
| UI 입력 | `UI/Cancel`로 `UI_Popup_Guide`를 닫아 일시정지 해제 |
| 치트 `requestId` 재전달 | 회복물약 5 → 7(9가 아님) |
| 치트 성공 | `grantItem`, `setLevel`, `healParty`, `alwaysParry`, `resetSwapCooldowns`, `revealMap`, `skipToMinute`, `advanceMinutes`, `unlockCharacter`, `spawnActor`+`killNearby`(1마리), `acceptQuest`(수락 가능 목록의 퀘스트) |
| 치트 거부 | 없는 `actorId`는 `UNKNOWN_ACTOR` |
| 종료 | 가상 패드 0개, 입력 설정 기본값, 저장 위치 지정·시작 씬 복원, 해당 격리 폴더 삭제, `ProjectSettings` 변경 없음 |

확인된 한계(미수정):

- `verify`는 기대 수량과 달라도(5 대 7) `OK`를 반환한다. 호출한 쪽이 수치를 대조해야 한다.
- `completeQuest`는 두 번 `CHEAT_FAILED`를 반환했고 로그가 없어 사유를 알 수 없다.
- `UI_Popup_Guide`로 `paused=true`여도 `ready=true`다. 이후 가이드 팝업은 세션이 자동으로 닫게 했다. 다른 모달의 중단은 미구현이다.
- `travel CombatTestMap`은 훈련장 UI까지 전환됐으나 30초 뒤 `mapId`가 비고 플레이어 위치가 원점, 일시정지 상태였다. 이동 완료는 확인하지 못했고, 이 상태에서는 `mapId` 대기 사유 때문에 입력이 거부된다.
- 틀린 `actorId` `Wolf`는 소환 가능 485건 중 후보를 하나도 알려주지 못했다.
- 여전히 미수행: `compiling` 대기 표시와 불러오기 즉시 실패의 실행 확인, 대상 씬을 연 맵 `validate`, 불러오기 성공.
- 격리 폴더 `output/AgentMcp/saves/20261201_235754_807`은 이 작업의 실행이 아니어서(생성 시각 기준 추정) 남겨 두었다.

## 4단계: 맵

- 프로필 데이터 [map-profiles.json](../../Tools/AgentMcp/map-profiles.json): `river-basin`, `lake-scenario`. `inspect river-basin`이 파이프라인·필독 지침·검증 도구를 반환하는 것을 확인했다.
- `validate`는 `profile`과 `validator`를 받고, 프로필의 씬이 열려 있지 않으면 `TARGET_SCENE_NOT_OPEN`으로 거부한다(EditMode 확인). 검사하지 않은 맵이 통과로 보이던 허점을 막은 것이다. 통과 시에는 `uplay_tool`의 허용 목록 실행 경로를 그대로 쓴다.
- `plan`/`apply`는 `UNSUPPORTED`다. `WorldBakePipeline`에는 변경 없는 미리보기가 없다. 설계 7절의 4단계 완료 조건(`plan` 무변경·오래된 토큰 거부·실패 시 원상 유지)은 **충족하지 않았다.**

## 알려진 한계

- 입력은 게임패드만 지원한다. F11·마우스·타이틀 화면 조작(`title_ui`)은 5단계다.
- 맵·캐릭터 외 진입 인자(`mapId`, `arrivalId`)는 지원하지 않는다. 지역 이동은 `travel` 치트다.
- 설계의 "예상하지 않은 모달이면 입력 중단"은 구현하지 않았다. 중단 조건은 단계 시간 초과·사망·Play 종료·일시정지다.
- 설계의 응답 약 500토큰 상한과 상세 보고서 파일은 구현하지 않았다.
- `uplay` 세션은 코드 반영 세대를 재사용 조건에 넣지 않는다.
- 이미 있던 시나리오 스모크 3종의 리플렉션 저장 우회와 `StartSmoke`의 새 게임 차이는 바꾸지 않았다.

## 비용 계측

- 기존 경로(`execute_code` + 상태·Console 반복 조회)의 같은 조건 기준값은 **미수행**이다. 동시 작업이 Editor를 함께 써 추가 점유를 피했다. **토큰 절감은 주장하지 않는다.**
- uplay 경로 관찰값: 새 게임 진입은 `start` 1회 + `status` 1~2회(각 응답 약 300바이트, 대기는 별도). 입력 8단계는 `run` 1회 + `status` 1회(결과 약 800바이트). `list_actions` 전체는 약 3.5KB다.

## 동시 작업 주의

- 작업 시간 동안 다른 작업이 같은 저장소와 Editor를 사용했다(하늘·조명 C#, `CameraOccluderNameRules.asset`, `CitadelGuildHall` 프리팹, EditMode 테스트 실행). 이 작업의 컴파일은 그 미커밋 C#을 함께 컴파일했다. 해당 파일은 수정하지 않았다.
- uplay Play 한 번은 Editor를 2~5분 점유한다. [역할 분담 하네스](../../Tools/Harness/ROLES.md)의 Unity 슬롯 규칙에 따라 한 작업만 써야 한다.
- 다른 작업의 프리팹에서 `RuntimeNavMeshBuilder: Source mesh COL_* does not allow read access` 7건이 났다(메시지에 따르면 Player에서는 동작하지 않음). 이 작업에서 수정하지 않았다.

## 사용자 테스트 대기

**T1. 타이틀 새 게임 회귀.** 준비: 일반 Play(Boot 씬, `Ctrl+H` 또는 재생). 입력 장치 자유.

1. 타이틀 → 새 게임 → 라온 선택. 기대: `RiverBasin4km`에 도착하고 UI가 정상 표시된다.
2. 시작 지급품 3종이 있다: `상의_1` 1개(장비라 장착 상태일 수 있음), `저급 회복물약` 5개, `경험의 물약` 1개.
3. 라온 스킬 트리의 전용 기술 `천검의 경지`가 습득 상태다.
4. 캐릭터 선택에서 취소하면 타이틀 메뉴가 다시 보인다.

회신: `항목 번호 / 통과·실패·미수행 / 실제 결과`. 새 게임 뒤 저장하면 실제 슬롯을 쓰므로 저장하지 않는다.
