# Unity MCP 프로젝트 전용 계층(uplay) 작업 상태

- 설계: [UNITY_MCP_PROJECT_PORTING_DESIGN.md](../../Assets/docs/design/dev-tools/UNITY_MCP_PROJECT_PORTING_DESIGN.md)
- 코드: `Assets/02.Scripts/Tool/Editor/AgentMcp/` (MCP 어댑터는 하위 `Mcp/`), 공용 시작 순서 `Assets/02.Scripts/UI/Scene/NewGameStartFlow.cs`
- 사용자 결정(2026-12-01): 설계 8절 권장안 4개를 채택했고 "끝까지 진행" 지시를 받아 0~4단계를 범위로 한다. 5단계는 사용 빈도 확인 뒤다.

## 인게임 검증과 품질 인수

- [전달 설계](../전달용/Unity_MCP_Runtime_Validation_Design.html)와 현행 입력 파서·실행 결과·응답 어댑터·캡처 범위를 대조해 [검증 스킬](../../.claude/skills/uplayground-playtest/SKILL.md)에 [실행과 판정 절차](../../.claude/skills/uplayground-playtest/references/runtime.md)를 연결했다. 전달 원문은 현재 Git 미추적 상태다. 설계의 `validation_*`와 QA Player는 이번 구현 범위에 포함하지 않았다.
- [인게임 품질 검수 지침](../../Assets/docs/guide/INGAME_QUALITY_REVIEW_GUIDE.md)에 분야별 합격선, 증거 요건, 결함 등급과 사용자 명세를 정리했다. 평지 이동·약공 대조·문 앞 락온은 절차 예시다. 실제 게임의 품질 판정은 사용자 테스트 대기다.
- 재미 검증에 초행과 재방문 구분, 자발적 선택과 발언 대조, 강적 반격 사례를 반영했다. 실제 재미 가설은 사용자 테스트 대기다.
- 스킬 형식 검사, 입력 예시 JSON 파싱, 관련 문서의 로컬 경로, 하네스 자체 검사 44건 통과. 문서 작업으로 Unity 컴파일·Play·Player 및 Addressables 빌드는 미수행이다.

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

- 전송 방식은 **stdio**(`MCPForUnity.UseHttpTransport=false`)다. 커스텀 도구가 컴파일 직후 재연결 없이 `mcp__UnityMCP__uplay_*`로 노출됐고 이후 컴파일 뒤에도 호출됐다. HTTP 전송은 확인하지 않았다.
- `uplay_tool`: 검색(필터 "검증" 36건 중 5건 반환), `스토리 배치 검증` `INVOKED`(새 오류 0), `BUILD_BLOCKED`, `UNCLASSIFIED` 확인.
- 허용 목록은 [tool-allowlist.json](../../Tools/AgentMcp/tool-allowlist.json) 3개이며 모두 보고서 파일만 쓴다.

## 2단계: 진입

- 타이틀과 도구가 `NewGameStartFlow.TryStart`를 함께 부른다. 타이틀 프리팹의 `_mapConfigDB`와 Addressables `MapConfigDatabase`는 같은 에셋(GUID `a2af1c6a…`)이다.
- `uplay_session start Raon`: Boot → 타이틀 → `RiverBasin4km` `READY`. 세 번 실행해 약 73~90초, 새 오류 0.
- `verify`(2회 실행 동일): 시작 인벤토리 3종 기대 수량 일치, 서사 주인공 Raon의 `Bokusei.Special.HeavenlyBlade` 랭크 1, 다른 트리인 `Arin.…`은 0. 연속 실행의 중복 지급 없음.
- 재호출 `REUSED`, 게임 카메라 캡처를 열어 시작 지점의 플레이어·NPC·펫을 확인했다(오버레이 UI 제외, 미술 품질 판정 아님).
- 저장 격리: 격리 폴더 확인 뒤 `SaveGameDetailed(0)`를 실행해 파일이 격리 폴더에만 생겼다. 실제 `saves/` 5개 파일의 이름·크기·수정 시각은 전 구간 동일하다.
- 종료 뒤 `playModeStartScene`(이전 값 없음)과 저장 위치 지정이 복원됐다.
- 폴링: stdio에서 첫 호출은 즉시 `PENDING`을 반환했다. `status`를 직접 다시 호출한다. 서버 폴링 미들웨어는 사용·확인하지 않았다.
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
- `UI_Popup_Guide`로 `paused=true`여도 `ready=true`다. 모달 중단 미구현과 같은 항목이다.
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
