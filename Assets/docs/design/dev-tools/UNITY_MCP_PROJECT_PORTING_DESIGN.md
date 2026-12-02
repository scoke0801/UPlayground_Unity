# Unity MCP 프로젝트 전용 계층(uplay 도구) 설계

- 작성일: 2026-12-01
- 문서 상태: **설계. 0~4단계 일부 구현.** 구현이 설계와 다르거나 미구현·미검증인 항목은 [작업 상태](../../../../docs/work-status/unity-mcp-uplay.md)가 정본이다. 아래 2~3절은 구현 전 조사 시점의 기록이며, 5절의 `mapId`·`arrivalId`·`title_ui`·`plan`/`apply`는 구현되지 않았다. 공용 진입은 Manager 계약 대신 UI 어셈블리의 `NewGameStartFlow`로 만들었다.
- 대상: `com.coplaydev.unity-mcp` v10.3.0, 단일 Unity Editor
- 조사 방식: 저장된 코드·설정의 정적 조사와 웹 조사. Unity 실행·플레이·토큰 계측은 하지 않았다.
- 관련: [Hot Reload 우선 적용 설계](UNITY_MCP_HOT_RELOAD_WORKFLOW_DESIGN.md) · [개발 위키](../../../../docs/wiki/development.md)

## 1. 목적과 원칙

Agent가 범용 MCP 호출과 즉석 C#을 조합하는 대신, 이 프로젝트의 행동 단위(시작·조작·치트·상태 확인·맵 작업)를 호출하게 한다.

1. **같은 경로.** MCP 전용 게임 로직을 만들지 않는다. 플레이어(또는 개발 치트 UI)가 부르는 것과 같은 함수를 부르거나 같은 입력 장치 경로를 지난다.
2. **어댑터는 얇게.** 도구는 인자 검사·대기·결과 요약만 한다.
3. **서버가 기다린다.** 로딩·보행·대화 대기를 모델의 반복 조회로 처리하지 않는다.
4. **충실도를 결과에 남긴다.** 우회 수단을 쓴 실행은 진행 검증 통과로 보고할 수 없다.

### 충실도 등급

| 등급 | 의미 | 예 | 증명할 수 있는 것 |
|---|---|---|---|
| `input` | 가상 장치 입력 | 스틱 이동, 공격, F11 | 바인딩·입력 레이어·선입력·상태 전이 |
| `shared` | UI와 같은 서비스 함수 | 새 게임 시작, `CheatManager` | 해당 함수 이후의 흐름. UI 조작은 미검증 |
| `assisted` | 입력은 가상 장치, 판단은 도구 | NavMesh 경로를 따라 스틱 보행 | 이동 가능성. 길 찾기·학습 경험은 미검증 |
| `injected` | 상태 직접 변경 | 치트, 대화 스킵 API | 재현 상황 만들기. 진행 검증 불가 |

세션에는 가장 약한 근거를 만든 이력(`usedCheats`, `usedAssist`, `usedInjection`)을 누적한다. 실행 중에는 초기화하지 않는다. 어느 등급도 사용자 체감·아트 확인을 대신하지 않는다.

## 2. 웹 조사와 채택 판단

2026-12-01에 조사했다. "원문"은 페이지를 읽은 것, "검색 요약"은 검색 결과 요약만 확인한 것이다.

| 자료 | 확인 내용 | 채택 판단 |
|---|---|---|
| [MCP for Unity 커스텀 도구](https://coplaydev.github.io/unity-mcp/guides/custom-tools) (원문, 버전 미표기) | Editor 어셈블리의 `[McpForUnityTool]` 정적 클래스, `HandleCommand(JObject)`, 중첩 `Parameters`. 장기 작업은 `RequiresPolling`+`PendingResponse`+상태 액션, 간격 0.1~5초, 제한 10분, 도메인 리로드를 넘는 상태는 `McpJobStateStore`로 보존. 새 도구는 클라이언트 재연결 필요 | 포크 없이 확장. 대기는 폴링 계약 사용 |
| [MCP for Unity 도구 그룹](https://coplaydev.github.io/unity-mcp/guides/tool-groups) (원문) | 세션별 `manage_tools`로 그룹 전환. 커스텀 도구의 그룹 지정 방법은 설명 없음 | 아래 3절 설치본 확인으로 보완 |
| [Writing effective tools for agents](https://www.anthropic.com/engineering/writing-tools-for-agents) (원문) | API를 일대일로 감싸지 말고 작업 흐름 단위로 통합, 접두 네임스페이스, 간결/상세 응답 선택(예시 206→72토큰), 페이지·잘라내기, 고칠 방법을 알려주는 오류, 실제 작업으로 평가 | 도구 6개 + `action`, 기본 간결 응답, 전후 계측 |
| [Code execution with MCP](https://www.anthropic.com/engineering/code-execution-with-mcp) (원문) | 비용 원인은 도구 정의 선적재와 중간 결과의 모델 경유. 사례에서 150,000→2,000토큰 | 중간 결과를 Editor 안에서 처리. 이 수치는 해당 사례이며 본 프로젝트 절감률이 아니다 |
| [Input System 테스트 문서](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Testing.html) (검색 요약) | `InputTestFixture`는 입력 시스템을 격리하고 실제 플랫폼 입력을 차단 | 실행 중인 게임에는 부적합. 가상 장치 + `QueueStateEvent` 사용 |
| [unity-playtest-agent](https://github.com/masontmorris/unity-playtest-agent) (검색 요약, 해커톤 산출물) | 입력 바인딩 사전 수집, 제한된 입력, 상태 전달 구조. 요약상 성공률은 낮음 | LLM의 실시간 조종을 목표에서 제외. 정해진 입력 시퀀스와 종료 조건을 Editor가 실행 |

도구 정의 비용은 클라이언트마다 다르다. 이번 Claude Code 세션에서는 Unity MCP 도구가 지연 로딩이었다. 따라서 이 프로젝트에서는 **호출 횟수, 응답 크기, 반복 작성하는 `execute_code`, 불필요한 재실행**을 우선 대상으로 본다. 실제 비중은 미계측이다.

## 3. 현재 기반 (정적 조사)

### 3.1 재사용할 것

| 영역 | 현재 코드 | 평가 |
|---|---|---|
| 진입 | `Tool/Editor/Map/ScenarioMapAuthoring.Smoke.cs`의 `StartSmoke`/`TickSmoke`, `PlayAuthoredScene` | 부팅·로딩·파티·카메라 준비 판정이 이미 있다 |
| 입력 | 시나리오 스모크들의 가상 `Gamepad` + `QueueStateEvent` | 실제 장치 경로는 검증된 방식으로 확장 가능. 버튼이 파일마다 하드코딩 |
| 치트 | `Manager/Cheat/CheatManager.*.cs`, `RecentLogs` | 검색으로 확인한 범위에서 F11 패널의 상태 변경은 `CheatManager`를 거치고, 다른 매니저 직접 참조는 조회·구독 용도였다. 실행 로그 재사용 가능 |
| 치트 입력 | `UI/CheatPanel` = `<Keyboard>/f11`, `UI_HUD_GamePlay` | 에디터·개발 빌드, 입력 레이어 `Level_0` |
| 에디터 도구 | `UPlaygroundToolCatalog.TryExecute`, `[UPlaygroundTool]` | ID로 실행하는 단일 통로. 인자 없는 메서드만 지원 |
| 맵 | `WorldBakePipeline.Bake`(영수증 반환), `WorldBakeValidation.Validate`, 시나리오·스토리 배치 검증 도구 | 헤드리스 호출 후보. `MapPlacementEditorWindow` 내부 로직의 분리 가능 여부는 미확인 |
| 전투 시험 | `CombatTestMapTool`, `CombatTestSessionWindow` | 준비 단계가 창 UI에 있어 API 분리 필요 |

### 3.2 발견한 차이와 위험

**① 에디터 진입 경로가 타이틀의 새 게임과 다르다.**

| 단계 | 타이틀 `UI_Scene_TitleMenu.StartNewGame` | `StartSmoke` → `TickSmoke` 새 게임 분기 |
|---|---|---|
| 시작 | Boot → Title → 캐릭터 선택 | 빈 씬 + `SceneContext(Loading)`에서 바로 Play |
| 새 게임 준비 | `ResetForNewGame()` | 호출 없음 |
| 시작 캐릭터 | 선택값 + 맵별 시작 스킬 노드 전달 | 레이아웃/세션값만 전달, 스킬 노드 없음 |
| 목적지 | `DefaultStartMapId`(`RiverBasin4km`) | 지정한 씬 |

코드로 확인한 결과 차이는 다음과 같다. 실행 화면에서의 확인은 하지 않았다.

- **시작 인벤토리:** `InventoryManager.ApplyStartingInventoryForNewGame`은 `ResetForNewGame`에서 직접, 또는 거기서만 켜는 `_pendingNewGameStartingInventory`를 통해 DB 로드 후 호출된다. 시작 장비 적용 플래그 `_applyStartingEquipmentOnSeed`도 같은 곳에서 켜진다. 따라서 이 진입의 새 게임 분기는 시작 지급을 거치지 않는다.
- **시작 스킬 노드:** `PartyManager`는 전달된 목록이 있을 때만 `GrantStartingNodes`를 부르며 `null`을 보충하는 다른 호출은 없다. `MapConfigDatabase.asset`의 `RiverBasin4km`에는 노드 2개가 지정돼 있다. 노드가 없는 맵에는 영향이 없다.
- 빈 씬에서 새로 Play하므로 타이틀 UI 숨김(`HideAllUI`) 누락은 영향이 없을 것으로 본다. 펫 초기 지급은 카탈로그 로드 경로에도 있다. 다른 `ResetForNewGame` 구현의 초기 지급 여부는 전수 확인하지 않았다.

시나리오 스모크가 빈 상태를 의도했는지는 확인하지 않았다. 어느 쪽이든 이 진입은 타이틀 새 게임의 대체 검증이 아니다. `ProjectSettings/EditorSettings.asset`의 `m_EnterPlayModeOptions: 1`은 도메인 리로드 생략 설정이므로 연속 실행의 상태 누수도 2단계에서 확인한다. 이 작업에서는 코드를 수정하지 않았다.

**② 세이브 격리가 일부에만 있다.** 첫 영입·약초·주민 생활 스모크는 `SaveManager._saveFolder`를 리플렉션으로 바꾼다. 확인한 일반 플레이 진입(`keepPlaying`)에는 이 격리가 없다.

**③ `TryPerformPlayerAction`은 실제 입력의 대체가 아니다.** HUD 클릭용 합성 경로이며 허용 액션이 제한되고 빈 `CallbackContext`를 보낸다. 입력 검증에 쓰지 않는다.

**④ MCP에서 멈출 수 있는 호출이 있다.** 진입 도구의 `SaveCurrentModifiedScenesIfUserWantsTo`, `ScenePlayHotkey`의 `DisplayDialog`는 모달 창을 띄울 수 있다.

**⑤ 설치본의 확장 조건.** 서버 그룹은 `core, animation, asset_gen, docs, probuilder, profiling, scripting_ext, testing, ui, vfx`이며 기본 활성은 `core`다. 사용자 정의 그룹이 동작한다는 근거는 없다. 도구 등록 코드는 WebSocket 전송에서 확인했다. 0단계 실측에서 이 환경(stdio 전송)의 커스텀 도구는 재연결 없이 `mcp__UnityMCP__<이름>`으로 직접 노출됐다. HTTP 전송은 확인하지 않았다.

## 4. 구조

```text
Agent
 └ uplay_* MCP 어댑터 (Assets/02.Scripts/Tool/Editor/AgentMcp/)
     ├ 사전 점검 · 폴링 작업 · 응답 요약
     ├ 공용 새 게임 진입 API ◀── UI_Scene_TitleMenu도 같은 함수 호출
     ├ InputManager 바인딩 → 가상 장치 → Input System → InputLayer/InputBuffer
     ├ CheatManager ◀── F11 패널 · 치트 콘솔
     └ 맵 파이프라인 · UPlaygroundToolCatalog
```

- 배치: 재사용할 `Tool/Editor/Map` 코드는 `Assembly-CSharp-Editor`에 컴파일된다. `MCPForUnity.Editor`는 `autoReferenced`이므로 어댑터를 같은 어셈블리에 두는 것이 첫 선택이다. 별도 asmdef는 이 코드를 참조할 수 없다.
- MCP 패키지 타입은 어댑터 폴더에서만 참조한다. 패키지 갱신의 영향을 한곳에 가둔다.
- MCP 도구는 툴 런처에 등록하지 않는다([코드 컨벤션](../../../../.claude/rules/code-conventions.md)).

## 5. 도구 6개

| 도구 | action | 핵심 |
|---|---|---|
| `uplay_state` | `snapshot`, `logs`, `capture` | 고정 형식 요약. 상세·캡처는 요청할 때만 |
| `uplay_session` | `start`, `load`, `travel`, `stop`, `status` | 준비 완료까지 한 번의 호출 |
| `uplay_input` | `list_actions`, `run` | 액션 이름 기반 시퀀스와 종료 조건 |
| `uplay_cheat` | `list`, `run` | `CheatManager` 호출과 새 로그만 반환 |
| `uplay_map` | `inspect`, `plan`, `apply`, `validate` | 프로젝트 맵 파이프라인 |
| `uplay_tool` | `search`, `run` | 카탈로그 도구 실행 |

### 5.1 진입 (`uplay_session`)

타이틀의 시작 순서를 Manager 계층의 **공용 새 게임 진입 API**로 옮기고 타이틀과 도구가 함께 부른다. 호출 순서를 도구에 복사하지 않는다. UI는 기존 규칙대로 서비스 계약을 통해 접근한다.

| `route` | 동작 | 용도 |
|---|---|---|
| `shared`(기본 권장) | Boot부터 실행, 준비 후 공용 API 호출 | 일상 검증 |
| `title_ui` | Boot → Title → 캐릭터 선택을 가상 입력으로 조작 | 진입·UI 변경 회귀 |

- 인자는 `character`, `mapId`(생략 시 기본 시작 맵), `arrivalId`, 저장 슬롯, `saveMode`로 둔다. 맵 지정은 타이틀에서 할 수 없는 개발 기능이므로 결과에 표시한다. `title_ui`에서는 `mapId`를 받지 않는다.
- 불러오기는 `SaveManager.LoadGameToScene`, 이동은 `CheatManager.TravelToMap`(치트로 기록)을 쓴다.
- 준비 완료: `BootState.Ready`, `LoadState.Completed`, 모든 배치 로더 완료, 파티 복원 대기 없음, 로딩 화면 없음, 카메라 준비. `TickSmoke`의 판정을 공용 함수로 분리해 스모크와 함께 쓴다.
- 대화를 자동 스킵하지 않는다. 필요하면 명시적 선택이며 `injected`로 기록한다.
- 같은 조건의 플레이가 이미 준비돼 있으면 `reused`를 반환한다. 조건에는 맵·캐릭터·저장 모드·치트 이력·코드 반영 세대를 포함한다. `fresh: true`일 때는 항상 새로 시작한다.
- `saveMode` 기본은 `sandbox`다. 리플렉션 대신 `SaveManager`에 에디터 전용 저장 위치 지정 지점을 두고, `Init` 이후 첫 읽기·쓰기 전에 적용한다. 실제 슬롯을 시험할 때는 샌드박스로 **복사**해서 읽는다. 세이브 외의 PlayerPrefs(입력 바인딩 등) 쓰기는 이 격리에 포함되지 않는다.

### 5.2 입력 (`uplay_input`)

```json
{"action":"run","steps":[
  {"move":[0,1],"until":"interactable","timeoutMs":8000},
  {"press":"Interact"},
  {"wait":"dialogueActive","timeoutMs":3000}
],"report":"concise"}
```

예시의 액션·조건 이름은 형식 설명용이다. 실제 이름은 `InputDefine`과 입력 에셋에서 읽는다.

- `InputManager`의 바인딩 정보로 현재 설정(리바인딩 포함)의 컨트롤을 찾아 가상 장치에 보낸다. 복합 키·홀드·시간차를 표현하고, 해석할 수 없는 바인딩은 실패시킨다.
- 한 호출의 시퀀스는 Editor가 프레임 단위로 실행한다. 단계 실패·시간 초과·사망·예상하지 않은 모달이면 중단하고 모든 입력을 해제한다.
- 1차 범위는 게임패드다. F11 같은 키보드 전용 입력과 마우스 조작이 필요하면 2차에서 추가한다. 따라서 `title_ui`는 게임패드로 조작 가능한 UI만 대상으로 한다.
- `walk_to`는 `assisted`다. 전투 중 즉각 반응(회피·패리 타이밍)을 모델 왕복으로 처리하지 않는다. 필요한 경우 별도의 시험 정책으로 만들며 난이도·손맛 판정에 쓰지 않는다.
- Editor 포커스가 없을 때의 동작은 실측한다. 입력 설정을 일시 변경하면 종료 시 원복하고 설정 에셋 diff를 확인한다. 가상 장치는 종료·오류·리로드에서 제거한다. 가상 입력은 HUD의 장치별 버튼 표시를 바꿀 수 있다.

### 5.3 치트 (`uplay_cheat`)

- 기본은 `shared` 방식으로 `CheatManager` 공개 함수를 부른다. 패널 UI 클릭은 치트 UI 자체를 검증할 때만 한다(F11은 키보드 입력 지원 후).
- 허용 명령을 이름·인자 형식·설명으로 명시 등록한다. 임의 리플렉션 호출은 제공하지 않는다. 새 치트는 `CheatManager`에 추가하고 UI와 MCP가 함께 쓴다.
- 문자열 ID는 실행 전에 검사하고, 틀리면 가까운 후보를 최대 5개 반환한다.
- 결과는 성공 여부와 이번 호출의 새 로그만 반환한다. 모든 실행은 `usedCheats`에 남긴다.
- `ReactiveEnvironmentCheats`처럼 `CheatManager` 밖의 치트는 필요가 확인될 때 연결한다.

### 5.4 맵 (`uplay_map`)

범용 `manage_gameobject`로 위치를 하나씩 바꾸고 캡처하는 방식을 기본에서 제외한다.

1. `inspect`: 대상 맵의 파이프라인·원본 데이터·읽어야 할 지침을 반환한다.
2. `plan`: 변경 없이 대상, 예상 생성·수정·삭제, 보호 대상 충돌을 반환하고 계획 토큰을 발급한다.
3. `apply`: 유효한 토큰만 적용한다. 입력이 바뀌었으면 거부한다. [Editor 데이터 도구 안전 규칙](../../../../.claude/rules/editor-data-tools.md)에 따라 실패 시 되돌릴 수 있는 파이프라인만 연결한다.
4. `validate`: 해당 검사를 실행해 실패 항목만 요약하고 전체 보고서는 파일로 남긴다.
5. 플레이 확인은 `uplay_session` → 지점 이동 → `uplay_state capture`로 한다. 지점 이동에는 새 API가 필요하며 `injected`로 기록한다. 도로·접지·미술 품질은 해당 지침과 사용자 확인이 필요하다.

- 모든 파이프라인이 `plan`을 지원하지는 않을 것이다. 지원하지 않으면 미지원을 반환하고 가짜 미리보기를 만들지 않는다. 첫 대상은 영수증과 검증이 있는 WorldBuilder를 우선 검토한다.
- MCP만 쓰면 `.claude/rules`가 자동 로드되지 않으므로 `inspect`가 필독 문서 경로를 반환한다.
- 일회성 시나리오 배치 도구는 상시 API로 승격하지 않는다.

### 5.5 도구 실행 (`uplay_tool`)

- `execute_code`로 카탈로그를 호출하던 반복을 `search`(필터·상한)와 `run(id)`로 대체한다.
- 등록 도구가 모두 안전한 것은 아니다. 읽기/쓰기/빌드/대화상자 속성을 별도 허용 목록에 두고, 미분류 도구는 실행하지 않는다. Player·Addressables 빌드는 차단한다.
- 예외 없이 끝난 것은 `invoked`다. 비동기 도구의 완료나 검증 통과로 보고하지 않는다.
- 인자가 필요한 도구는 명령행·`SessionState`를 흉내 내지 않고 인자를 받는 공용 함수로 분리한다.

## 6. 불필요한 실행과 토큰 절감 규칙

**실행 전 거부:** 컴파일 중·컴파일 오류, 저장하지 않은 씬 변경, 다른 uplay 작업 실행 중, 실행 모드 불일치, 존재하지 않는 ID. 저장하지 않은 씬은 자동 저장·폐기하지 않고 목록과 함께 반환한다. 무거운 작업을 시작하기 전에 이유와 다음 행동 하나를 알려준다.

**응답 계약:**

```json
{"ok":false,"code":"TIMEOUT","step":1,"fidelity":"input",
 "state":{"map":"…","playerState":"…","dialogue":false},
 "newErrors":{"count":3,"first":"…"},"report":"output/AgentMcp/<runId>/report.json",
 "next":"…"}
```

- 기본은 간결 응답, 상세는 요청 시 제공한다. 1차 목표 상한은 약 500토큰이며 측정해 조정한다.
- 로그는 이번 작업 구간의 새 항목만, 같은 메시지는 묶는다. 스택과 전체 목록은 파일에 둔다.
- 캡처는 실패 진단이나 화면 확인 요청 때만 만들고 경로를 반환한다. 화면 확인은 이미지를 실제로 열어 본 경우에만 보고한다.
- 대기는 폴링 계약으로 처리한다. 도메인 리로드를 꺼 둔 설정이므로 Play 상태가 바뀔 때 작업의 정적 상태를 직접 초기화하고, 컴파일 리로드를 넘는 작업 정보는 저장한다. 중단된 작업은 `interrupted`로 반환하며 자동 재실행하지 않는다.
- `execute_code`는 비상 수단으로 남긴다. 같은 목적의 코드를 반복 작성하면 도구 승격을 검토한다.
- 현행 [코드 컨벤션](../../../../.claude/rules/code-conventions.md)은 `execute_code`의 카탈로그 호출을 검증 도구의 실행 경로로 안내한다. 도입 시 이 문구도 함께 고친다. 도구가 분류되기 전까지는 기존 경로가 유효하다.
- 구현 뒤에는 짧은 플레이 검증 스킬(`.claude/skills/uplayground-playtest/`)과 AGENTS.md 표의 한 행으로 사용 순서를 안내한다. 다른 Agent도 읽을 수 있는 문서를 정본으로 둔다.

## 7. 도입 단계와 완료 조건

| 단계 | 내용 | 완료 조건 |
|---|---|---|
| 0. 실측 | 읽기 전용 시험 도구 1개 등록, 대표 작업 4개의 현재 비용 기록 | 직접 노출·재연결·폴링·리로드 복귀 확인, 기준값 기록 |
| 1. 관찰·실행 | `uplay_state`, `uplay_tool` | 게임 코드 수정 없이 동작. 대화상자·빌드 도구 차단 확인 |
| 2. 진입 | 공용 새 게임 API, 세이브 샌드박스, `uplay_session` | 타이틀 시작과 `shared`의 파티·스킬·플래그·맵 일치, 실제 세이브 파일 불변, 연속 2회 실행에서 상태 누수 없음 |
| 3. 조작 | `uplay_input`, `uplay_cheat` | 리바인딩 반영, 실패·리로드 후 입력 잔류 없음, 치트 이력 표시, 포커스 상실 동작 기록 |
| 4. 맵 | `uplay_map` 파이프라인 1개 | `plan` 무변경, 오래된 토큰 거부, 실패 시 원상 유지 |
| 5. 확장 | `title_ui`, 키보드·마우스, 추가 파이프라인 | 실제 사용 빈도가 확인된 항목만 |

대표 작업 4개:

1. 기본 맵에서 새 게임을 시작해 조작 가능 상태 확인
2. NPC까지 이동해 대화를 시작하고 끝내기
3. 지정 지역에서 아이템·몬스터를 준비해 공격 1회 확인
4. 맵 검증을 실행하고 실패 원인 확인

각 작업의 전후에서 호출 수, 입출력 토큰(측정할 수 없으면 직렬화 바이트), 소요 시간, `execute_code`·캡처·Play 재시작 횟수, 성공 여부를 같은 조건으로 비교한다. **측정 전의 절감은 설계 목표이며 성과가 아니다.**

## 8. 범위 밖과 남은 결정

범위 밖: MCP 패키지 포크, LLM의 실시간 전투 조종, Player 원격 조작, Player·Addressables 빌드, 범용 도구 전면 비활성화.

구현 전에 정할 것(권장안):

1. 일상 진입은 `shared`, 타이틀 전체 조작은 회귀 때만.
2. 입력 1차 범위는 게임패드.
3. 2단계의 런타임 수정(타이틀 시작 순서 공용화, 세이브 위치 지정 지점) 허용.
4. 첫 구현 범위는 0~2단계.
