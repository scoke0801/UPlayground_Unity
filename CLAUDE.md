@AGENTS.md

# Claude Code 전용

- `.claude/rules/`는 `paths`에 맞는 파일을 열 때 자동으로 로드된다. Unity MCP로만 에셋을 다루면 로드되지 않으므로 AGENTS.md 표에서 필요한 규칙을 직접 연다.
- 반복문이나 명령 치환이 든 셸 명령은 승인 요청을 띄우기 쉽다. 읽기·검색은 Read/Grep/Glob으로 하고 셸 명령은 단순하게 나눈다.
- 되돌릴 수 없는 git 명령과 Unity `Library`·`Temp`·`ProjectSettings`·`Packages` 삭제는 `.claude/hooks/Guard-DestructiveCommand.ps1`이 막는다. 막히면 우회하지 말고 사용자에게 필요한 명령을 알려 준다.
