# Project Hot Reload 사용 가이드

Play 중에 게임 코드의 메서드와 필드를 고치거나 더한 내용을 `Ctrl+R`로 바로 적용하는 Editor 전용 도구다. 수치 조정·로직 튜닝을 Domain Reload 없이 반복할 때 쓴다.

- 작업 상태·검증 결과: [unity-hot-reload.md](../../../docs/work-status/unity-hot-reload.md)
- 설계 정본: [DESIGN_SPEC.md](../../../docs/전달용/Unity_HotReload_Agent_Handoff/DESIGN_SPEC.md)
- MCP 연동·컴파일 복구 확장 설계: [UNITY_MCP_HOT_RELOAD_WORKFLOW_DESIGN.md](../design/dev-tools/UNITY_MCP_HOT_RELOAD_WORKFLOW_DESIGN.md)
- 현재 판정은 `IMPLEMENTED_UNVERIFIED`다. Play 중 실제 게임 관찰(P01~P03)과 UI 조작은 아직 사용자 확인 전이므로, 동작이 다르면 상태 문서에 기록한다.

## 할 수 있는 것과 없는 것

| 가능 | 불가능 (진단 탭에 거부 사유로 표시) |
| --- | --- |
| 허용 어셈블리에 든 메서드의 **본문** 변경. 메서드별 등록이나 attribute는 필요 없다 | 클래스·struct·enum 같은 타입의 추가·삭제, enum 값 변경, 생성자 본문 변경 |
| 클래스의 **필드**(인스턴스·정적), 자동 프로퍼티, `event` **추가·삭제**. struct는 정적 필드만 | struct의 인스턴스 필드, 제네릭 타입의 필드, `volatile`, `[ThreadStatic]` |
| 필드의 이름·형식·접근 수준·인스펙터용 attribute 변경. 이름이나 형식을 바꾸면 새 필드로 본다 | **이미 있던** 필드의 초기값 변경, 초기값에 람다가 든 새 필드, 생성자나 람다·코루틴·`async` 안에서 새 필드 사용 |
| `const` 추가·삭제·값 변경 | 고치지 않은 다른 어셈블리가 쓰는 필드의 삭제·형식 변경, 그런 `const`의 값 변경 |
| 호출 대상·상수·분기 변경 | 람다, async/iterator 등 생성 코드를 바꾸거나 그런 코드가 든 메서드를 추가 |
| 일반 메서드와 계산 프로퍼티(`=>`, 본문 있는 `get`/`set`) **추가·삭제**, 순서 변경 | 제네릭 메서드·타입, struct 인스턴스 메서드, `ref/out/in` 매개변수가 있는 메서드 |
| 메서드 이름·매개변수·반환 형식·접근 수준 변경 | `Update`·`OnEnable`·`OnTriggerEnter` 같은 Unity 메시지, `virtual`·`override`·인터페이스 구현, `[ContextMenu]`처럼 Unity가 찾는 attribute가 붙은 메서드의 추가·삭제 |
| 새 메서드를 다른 허용 어셈블리에서 호출, 이벤트에 등록·해제 | 고치지 않은 다른 어셈블리가 쓰는 메서드의 삭제·이름 변경 |
| | Burst/Jobs/ILPP 대상 (T40 거부 테스트는 아직 미수행) |

지원하지 않는 변경이 하나라도 섞이면 그 저장분 전체를 적용하지 않는다. 그 변경을 되돌리거나 정상 컴파일해야 다음 저장이 적용된다.

### 새 필드가 값을 갖는 방식

- 이미 만들어진 객체에서도 **초기값부터** 시작하고 객체마다 값을 따로 갖는다. 그 필드를 쓰는 코드만 고쳐 저장하면 값이 남고, 새 필드의 초기값을 고치거나 필드를 뺐다가 다시 더하면 초기값부터 다시 시작한다.
- `Awake`·`Start`·생성자는 다시 실행되지 않는다. 거기서 채우는 새 참조 필드는 기존 객체에서 `null`이므로, 쓰는 곳에서 `if (_x == null) _x = …`로 채우거나 초기값을 준다. 새로 만든 객체는 고친 `Awake`를 실행한다.
- 초기값은 객체를 만들 때가 아니라 그 필드를 처음 쓸 때 계산한다.
- 정상 컴파일하기 전까지 인스펙터, 프리팹·씬의 저장값, `JsonUtility`와 저장 파일, 리플렉션, `Instantiate` 복제에는 새 필드가 없다. `[SerializeField]`를 붙여도 초기값으로 동작하며 인스펙터에서 조절할 수 없다.
- 새 필드를 읽고 쓰는 데 일반 필드보다 시간이 더 든다(한 번에 약 0.15마이크로초). 프레임마다 수천 번 쓰는 코드의 성능은 정상 컴파일한 뒤에 잰다.

### 새 메서드가 불리는 방식

새로 더한 메서드는 정상 컴파일하기 전까지 **코드에서 직접 호출하거나 이벤트에 등록할 때만** 실행된다. 인스펙터의 `UnityEvent`, 애니메이션 이벤트, `Invoke("이름")`, 리플렉션은 찾지 못한다. 이름이나 매개변수를 바꾸기 전에 이벤트에 등록해 둔 메서드는 옛 내용을 계속 실행하므로 다시 등록한다.

## 1. 준비

1. 대상 범위는 `ProjectSettings/ProjectHotReload.json`이 정본이다. 현재 런타임 어셈블리 11개의 모든 메서드를 허용한다.
   - `allowlistedAssemblies`: 대상 어셈블리 이름. 새 런타임 asmdef를 만들면 여기에 추가한다.
   - `allowlistedMethods`: `"*"`는 위 어셈블리 전체다. 범위를 좁히려면 `네임스페이스.타입::메서드` 또는 `::*`를 쓴다. 비우면 아무것도 패치하지 않는다.
   - 개인 `UserSettings/ProjectHotReload.json`은 이 설정보다 **더 엄격하게만** 적용된다.
2. Editor의 코드 최적화를 **Debug**로 둔다(오른쪽 아래 벌레 아이콘). Release이면 JIT가 작은 메서드를 호출자에 복사해 옛 코드가 계속 실행될 수 있다. 그래서 아래 attribute를 붙여 정상 컴파일한 메서드만 대상이 된다. 세션을 시작할 때 실제 JIT 동작을 검사해 자동으로 정하며, 이유는 상태 문구에 나온다.
   ```csharp
   #if UNITY_EDITOR
   [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
   #endif
   ```
3. Worker를 빌드한다 (처음 한 번, 또는 Worker 코드를 바꾼 뒤).
   ```
   dotnet build Tools/HotReload.Worker/src/HotReload.Worker.csproj -c Release -o Tools/HotReload.Worker/bin/Release
   ```

## 2. 사용

1. Play에 들어간다. 세션은 자동으로 시작되고 뒤에서 준비한다(코드를 새로 컴파일한 뒤 첫 Play는 약 12초, 그대로면 1초 안. 컴퓨터 메모리가 부족하면 30초를 넘길 수 있다). 게임은 계속 실행된다.
2. 스크립트를 고쳐 저장하고 Unity에서 **`Ctrl+R`**(Assets › Refresh)을 누른다. Game 창에 결과가 잠깐 뜬다. 준비가 끝나기 전에 눌렀으면 준비가 끝나는 대로 적용한다.
   - `Hot Reload 적용 · 메서드 1개`: 다음 호출부터 새 코드가 실행된다.
   - `적용 안 됨 · Play가 끝나면 컴파일됩니다`: 지원하지 않는 변경이다. 이유와 위치는 Console에 있고, 게임은 지금 코드로 계속 실행된다.
   - `컴파일 오류 N건`: 고쳐서 다시 저장하고 `Ctrl+R`을 누른다.
3. Play를 끝내면 Unity가 고친 코드를 정상 컴파일한다.

편집 모드에서 `Ctrl+R`은 평소대로 정상 컴파일이다. **Play에 들어가기 전에 저장한 코드는 먼저 `Ctrl+R`로 컴파일한다.** 컴파일하지 않고 Play에 들어가면 그 변경은 이번 Play에서 적용할 수 없다.

저장만으로는 적용하지 않는다. 여러 세션이 같은 폴더를 고치므로 남이 작업 중인 코드가 실행 중인 게임에 섞이지 않게 하려는 것이다. 다만 `Ctrl+R`은 그때까지 저장된 스크립트를 모두 적용하므로, 다른 세션이 저장해 둔 변경도 함께 들어가고 그중 하나라도 지원하지 않으면 전체를 적용하지 않는다.

| `ProjectSettings/ProjectHotReload.json` | 값 | 뜻 |
| --- | --- | --- |
| `enabledByDefault` | `true` | Play에 들어갈 때 자동 시작. 개인 `UserSettings/ProjectHotReload.json`에서 `false`로 끌 수 있다 |
| `autoApply` | `false` | `Ctrl+R`에만 적용. `true`면 저장할 때마다 적용 |

`Ctrl+R` 적용은 Preferences › General › **Script Changes While Playing**이 `Recompile After Finished Playing`일 때 동작한다. 다른 값이면 Unity가 바로 컴파일하므로 세션이 정리된다. 되돌리기, 메서드 목록, 자세한 진단은 툴 런처의 **디버그 › Project Hot Reload** 창에 있다.

## 3. 되돌리기와 종료

| 동작 | 결과 |
| --- | --- |
| Rollback / Revert All | **코드만** 원복. HP·위치·저장 데이터는 그대로. 다시 적용하려면 `Ctrl+R`을 누른다(가져올 스크립트 변경이 없으면 반응하지 않으므로 새로 저장한다) |
| Stop, 소스를 고치지 않은 Play 종료 | 패치·lease 정리. Worker는 10분 동안 대기하다가 다음 시작에 다시 쓰인다(`workerStandbyMinutes`, 0이면 바로 종료) |
| 코드를 적용한 Play 종료 / Stop & Recompile | 패치·lease·Worker 정리. 정상 컴파일 요청 |
| 상태 `Quarantined` | 추가 패치 차단. 정상 컴파일 또는 Editor 재시작 필요 |

**패치는 임시다.** 소스를 되돌리지 않고 종료하면 정상 컴파일된 코드가 곧 최종 동작이므로, 종료 뒤 같은 동작인지 확인한다.

## 4. 주의

- 창 상단에 "Auto Refresh held by this session" 배지가 보이면 다른 에셋 import가 지연될 수 있다. Play 중 컴파일이 뒤로 미뤄지는 설정에서는 잡지 않는다. 도구는 사용자의 Auto Refresh 설정을 바꾸지 않는다.
- 세션이 켜져 있거나 Worker가 대기 중이면 `HotReload.Worker.exe`가 잠겨 Worker를 다시 빌드할 수 없다. 정상 컴파일을 한 번 하면 풀린다. 대기 중 메모리는 약 1.3GB다.
- 세션이 활성이면 빌드가 `BuildRequiresRecompile`로 막힌다.
- 정상 컴파일이 시작되거나 asmdef·rsp가 바뀌면 세션이 무효화되고 자신의 패치를 정리한다.
- 커밋 전에는 Rollback 또는 Stop으로 패치를 정리하고, 의도한 소스 변경만 남았는지 확인한다.

## 5. 에이전트 연동

uplay Play에서는 `uplay_session(action="reload")`를 쓴다(아래). 계획을 먼저 보고 적용하거나 되돌리는 등 세부 조작이 필요하면 파일 bridge를 쓴다.

1. `Library/ProjectHotReload/bridge/bridge-info.json`과 `session-token`을 읽는다.
2. `inbox/<GUID>.json`을 임시 파일로 쓴 뒤 rename한다.
3. 순서: `status` → Play 중 비활성 상태라면 `start` → `begin_edit_batch` → 소스 수정 → `end_edit_batch`(분석 완료 결과의 `planId`) → `apply(planId, expectedSourceRevision, expectedEffectiveGeneration)`.
4. 결과는 `outbox/<GUID>.json`에서 읽는다. `accepted`는 시작·분석 접수이며 완료가 아니다. 완료되면 같은 파일이 최종 결과로 바뀐다. 시작이 끝나기 전에는 `status`와 정지 명령만 받는다. 최종 receipt의 `State`, `ResultCode`, `SessionId`, `SourceRevision`, `EffectiveGeneration`을 확인한다. 세션 종속 요청에는 현재 `sessionId`, 배치 시작·종료에는 같은 `batchOwner`를 보낸다. 적용 요청의 예상 revision·generation은 분석 완료 receipt 값을 사용한다.

### Unity MCP와 함께 작업할 때

앞으로 MCP로 C#을 수정할 때는 **변경 전 Hot Reload 적격성을 확인하고 지원 범위에서 우선 사용한다.** 현재는 Play 중 허용 어셈블리의 메서드·필드 변경만 해당하며(위 표), Edit Mode에서 쓰기 위해 불필요하게 Play를 시작하지 않는다. 소스 변경 전 세션·배치 상태를 확인하고 다른 작업의 세션을 가로채지 않는다.

재컴파일이나 MCP 후속 작업이 막히면 먼저 소스 오류·지원 경계·도구 결함·Unity 진행 중·통신 단절을 구분한다. **도구 결함이면 Hot Reload를 수정하고 관련 회귀 검사와 원래 막힌 작업을 재수행한다.** 동일 요청·Refresh 반복이나 Editor 재시작만으로 종료하지 않는다. 차단 원인·수정·재시도 결과는 기존 작업 상태 문서에 남긴다. 현재 Play 종료 제한은 다른 MCP 명령으로 우회하지 않는다.

확장 설계의 비동기 컴파일 작업 추적·자동 복구·Edit Mode 패치는 아직 구현되지 않았다. MCP에서는 `uplay_session(action="reload")`만 연결돼 있다. 아래는 현재 도구로 수행할 절차다.

- **일반 코드 작업(Edit Mode):** 소스 저장 뒤 `refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=false)`로 정상 컴파일을 요청한다. Editor를 종료할 필요는 없다. 이후 `mcpforunity://editor/state`에서 컴파일 시작·완료 또는 Domain Reload 진행을 확인하고, 컴파일·리로드가 끝난 상태와 Console 컴파일 오류 부재를 확인한 뒤 후속 MCP 작업을 진행한다. 요청 직후의 `ready_for_tools=true`만으로 완료를 판단하지 않는다.
- **Play 상태 유지:** 소스는 파일 도구로 수정하고 `uplay_session(action="reload", files=[내가 고친 .cs])`로 적용한다. 고른 파일만 새 내용으로 보고 나머지는 실행 중인 코드로 두므로, 다른 세션의 미완성 저장이 섞이거나 막지 않는다. 결과는 `RELOADED`, `NO_CHANGE`, `COMPILE_ERROR`, `NEEDS_COMPILE`, `RELOAD_UNAVAILABLE`로 온다. 에셋을 새로고침하지 않아 `isCompiling`도 바뀌지 않는다. 현재 MCP의 `ManageScript`와 `refresh_unity`, 메뉴의 `Assets/Refresh`는 import와 컴파일을 예약하므로 Play 중에 쓰지 않는다.
- **지원 범위 밖 변경:** 새 타입, struct 필드, 생성 코드 변경처럼 위 표의 오른쪽에 든 변경이나 허용 어셈블리 밖 수정은 정상 컴파일로 전환한다. Play 상태 보존은 보장하지 않으며, Editor 재시작은 기본 절차가 아니다. 현재 설정은 에이전트의 `recompile_and_stop`을 통한 Play 종료를 허용하지 않는다(`allowPlayModeExitFromAgent=false`).
- **다른 세션의 저장:** 저장만으로는 실행 중인 게임이 바뀌지 않는다. Play 중에 `refresh_unity`나 `Ctrl+R`로 스크립트가 들어오면 그때까지 저장된 지원되는 변경이 모두 적용된다. 남의 Play에서 Refresh하지 않는다.

2026-11-13 연결 점검: 실제 파일 Bridge `status`가 `completed/Ok`, `SessionState=Disabled`로 응답했다. Worker 실행 파일 존재도 확인했다. 이번 점검에서 코드 수정·패치·정상 컴파일·Play 관찰은 수행하지 않았다. MCP Console 조회는 한 차례 응답 시간 초과였고 이후 상태 조회는 Editor 세부 정보가 비어 있어, MCP 후속 작업 연결 안정성은 미확인이다.

## 6. 직접 확인 체크리스트 (Play 관찰, 미수행)

| 항목 | 방법 | 기대 결과 |
| --- | --- | --- |
| P01 | 질주 중 `GetMaxMovementSpeed`의 Sprint 반환을 `* 1.5f`로 저장 | 다음 프레임부터 속도 증가. HP·입력·현재 상태·Animancer 재생 유지. Rollback 시 속도만 원복 |
| P02 | 다수 적 락온 중 `ResolveLockDistance` 비스윕 반환에 `+ 2f` 저장 | 락온 카메라 거리 증가. 락온 대상·카메라 리그 유지 |
| P03 | `GetPoiseDamageMultiplier` 반환을 2배로 저장 | 같은 공격의 Poise 감소·브레이크가 빨라짐. 적·플레이어 참조 유지 |
| 정상 컴파일 | 각 단계 후 Stop & Recompile | 정상 컴파일된 게임도 같은 동작 (소스를 되돌렸다면 원래 동작) |
| UI | 각 탭, Pause/Resume, Dry Run→Apply, Revert All | 버튼이 의도대로 동작, 진단 클릭 시 파일 이동 |

## 7. 문제 해결

| 증상 | 확인 |
| --- | --- |
| Start가 `BaselineMissing` | 컴파일 중이거나 마지막 컴파일이 실패한 상태. 정상 컴파일 완료 후 다시 Start |
| Start가 `Play Mode에서만 세션을 시작합니다` | Play 모드 진입 후 Start |
| 새 필드가 `null`이거나 0 | `Awake`·`Start`에서 채우는 필드는 기존 객체에 다시 실행되지 않는다. 초기값을 주거나 쓰는 곳에서 채운다 |
| 람다가 든 메서드가 고치지 않았는데 거부됨 | 위쪽에 줄이 늘어 `[CallerLineNumber]` 값이 바뀐 경우다. RenderGraph 패스를 만드는 메서드가 해당한다. 새 멤버를 그 메서드보다 아래에 두거나 정상 컴파일한다 |
| 적용되지 않음 | 진단 탭의 거부 사유. 상태에 `NoInlining 메서드만`이 보이면 코드 최적화를 Debug로 변경 |
| 상태에 `컴파일 뒤 바뀐 코드 N건 제외` | Play 전에 컴파일하지 않은 소스가 있다. 그 메서드만 빠지고 나머지는 쓸 수 있다. 전부 쓰려면 Play를 끝내 정상 컴파일한 뒤 다시 Play |
| `WorkerUnavailable` | Worker 빌드 여부(1단계 3번). `Worker와 패키지 버전이 다릅니다`가 보이면 다시 빌드 |
| `Quarantined` | 정상 컴파일 또는 Editor 재시작 |
| 상태에 `주기적으로 확인`이 보임 | 드라이브가 변경 알림을 지원하지 않아 1초마다 확인하는 중이다. 동작은 같고 감지만 늦다 |
| Play 진입이 매우 느림 | 월드 씬 기준 1회 약 1분(실측 52~77초). 비포커스 Editor에서 더 느릴 수 있다 |

## 8. 제거

`Packages/com.uplayground.hotreload`를 삭제하고 `ProjectSettings/ProjectHotReload.json`과 툴 런처의 해당 1줄을 지운다. 게임 코드의 `NoInlining`은 Editor 조건부라 남겨도 무해하다. 제거 후 clean compile은 아직 검증하지 않았다(T44).
