---
paths:
  - "Assets/02.Scripts/**"
  - "Assets/Tests/**"
---

# 코드 컨벤션

주변 코드의 스타일을 먼저 따른다. 값의 자리, 일반화, 주석을 두고 판단이 갈릴 때만 [코드 작성 지침](../../Assets/docs/guide/CODE_AUTHORING_GUIDE.md)을 본다.

## 이 프로젝트의 규칙

- **데이터:** 기획이 조정할 밸런스·연출 수치는 SO(`Assets/10.Datas/`), 인스턴스마다 다른 값은 `[SerializeField]`, 바뀔 일 없는 계약값은 상수. 액터·스테이지 이름으로 분기하지 않는다.
- **핫패스:** `Update`류, KCC 콜백, `UpdateState`, 히트 판정, BT 평가에서 `GetComponent`, `Find*`, `Camera.main`, LINQ, 매 프레임 할당, 문자열 결합을 쓰지 않는다. 액터별 `Update` 대신 `IManagedTick`을 `AgentTickManager`에 등록한다. 진단 로그는 `RuntimeLog.Trace`/`TraceThrottled`를 쓴다.
- **주석:** 한국어. 클래스와 공개 메서드에 `/// <summary>` 한 줄, 그리고 코드만 보고 알 수 없는 이유와 제약만 쓴다. 날짜와 작업자는 쓰지 않는다.
- **네임스페이스:** `UPlayGround` 아래 폴더 경로를 따른다. `UPlayGround.Object` 네임스페이스가 있어서 static 코드에서는 `UnityEngine.Object`를 명시해야 컴파일된다.
- **이름:** 상태는 `{액터타입}{액션}State`, 컴포넌트는 `{액터타입}{기능}`. 대형 클래스는 `클래스명.기능.cs`로 partial 분리한다.
- **UI:** `UI_Base` 계열 화면만 `UI_HUD_`/`UI_Scene_`/`UI_Popup_`/`UI_System_` 접두사를 쓴다. 보조 클래스는 `UIXxx`다. 프리팹 이름은 클래스 이름과 같게 한다.

## 툴 런처

에디터 도구에는 `[UPlaygroundTool("ID")]`를 붙이고 Unity 상단 메뉴에는 올리지 않는다.

- `UPlaygroundToolsLauncher.cs`의 `s_categories`에는 사람이 반복해서 여는 도구만 올린다. 편집기, 모니터, 상시 검증, 플레이 테스트 진입점이 여기에 해당한다.
- 씬 제작, 일회성 마이그레이션, Agent 결과 확인용 검증과 촬영은 올리지 않는다. `Tools/AgentMcp/tool-allowlist.json`에 있으면 MCP `uplay_tool`로, 없으면 `UPlaygroundToolCatalog.TryExecute("ID", out string error)`로 실행한다. 허용 목록에는 쓰기 범위가 보고서뿐이고 대화상자가 없는 도구만 추가한다.
- 사용자 테스트용 임시 진입점은 테스트가 끝나면 내린다.
