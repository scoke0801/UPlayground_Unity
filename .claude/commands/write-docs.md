# 시스템 가이드 문서 작성

`$ARGUMENTS`: `<SystemName> [<SourcePath>]`

`Assets/docs/guide/<SYSTEM_NAME>_GUIDE.md`에 저작·사용 지침을 쓴다. 설계 문서는 `Assets/docs/design/<분야>/`에 두므로 이 명령으로 만들지 않는다.

- 소스에서 확인한 클래스·메서드·필드 이름만 쓴다. 비슷한 기존 가이드의 형식을 따른다.
- 코드를 열면 바로 알 수 있는 API 목록 대신 셋업 순서, 자주 틀리는 점, 타이밍 제약, 확장 방법을 쓴다.
- 새 파일의 `.meta`는 Unity가 만든다. Editor가 꺼져 있으면 `TextScriptImporter` 형식으로 직접 만든다.
- 다 쓰면 `Assets/docs/ProjectReadme.md`의 `### 시스템별 상세 가이드 문서` 표에 한 줄을 추가한다. 자주 놓치는 작업이면 `AGENTS.md` 표에도 연결한다.
