# P09 빌더 지팡이 선택

## 현재 상태

Unity Edit Mode에서 창 생성과 선택·해제 확인 통과. 런처에서 직접 여는 동작은 사용자 테스트 대기.

## 수정과 검증

- [Editor 데이터 도구 규칙](../../.claude/rules/editor-data-tools.md)에 따라 [BuildStaffPicker](../../Assets/02.Scripts/Editor/P09Builder/Window/P09CharacterPrefabBuilderWindow.cs)의 초기 선택만 인덱스로 변경했다. 미지정은 0번, 지정된 지팡이는 목록에서 해당 참조의 위치를 쓴다.
- Unity 6000.3.21f1에서 컴파일·도메인 리로드 후 MCP로 임시 빌더 창을 열었다. 패널에 붙이지 않은 검사에서는 선택 이벤트가 전달되지 않아 실제 창에서 다시 확인했다. 항목 5개 중 초기 표시가 ‘없음’이고 Staff_001 선택 시 직렬화 참조가 일치했으며 해제 후 null로 돌아왔다. 창을 닫은 뒤 Console 오류 0건. 프리팹 생성은 실행하지 않았다.
