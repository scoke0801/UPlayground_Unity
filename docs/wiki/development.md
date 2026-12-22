# 개발과 검증

작업별 **현재 판정 한 줄**과 상태 문서 링크만 둔다. 2026-12-11까지 누적된 작업 기록 원문은 커밋 `fcb56f6a`의 이 파일에 있으며 현재 지시로 쓰지 않는다.

## 정본

- [asmdef 모듈화 계획](../../Assets/docs/Complete/ASMDEF_MODULARIZATION_PLAN.md) · [아키텍처 규칙](../../.claude/rules/architecture.md) · [코드 컨벤션](../../.claude/rules/code-conventions.md)
- [코드 작성 지침](../../Assets/docs/guide/CODE_AUTHORING_GUIDE.md) · [테스트 운영](../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md) · [카메라 이식 경계](../../Assets/docs/guide/CAMERA_MODULE_PORTABILITY_GUIDE.md)
- [공통 하네스](../../Tools/Harness/README.md) · [역할 분담](../../Tools/Harness/ROLES.md) · [기존 검사 실행기](../../Tools/README.md)
- [Hot Reload 사용](../../Assets/docs/guide/HOT_RELOAD_USAGE_GUIDE.md) · [MCP·Hot Reload 작업 설계](../../Assets/docs/design/dev-tools/UNITY_MCP_HOT_RELOAD_WORKFLOW_DESIGN.md)
- [Unity MCP 검증 스킬](../../.claude/skills/uplayground-playtest/SKILL.md) · [QA 접수 스킬](../../.claude/skills/qa-intake/SKILL.md)
- 분야별 설계·상태 문서 목록은 [설계 문서 분류](design-folder-map.md)의 개발 행.

## Agent 지침과 하네스 구성

- 공통 지침 정본은 [AGENTS.md](../../AGENTS.md) 하나다. [CLAUDE.md](../../CLAUDE.md)는 `@AGENTS.md` 가져오기와 Claude 전용 규칙만 담는다. 상세 규칙은 `.claude/rules/`(경로 범위 자동 로드)와 `Assets/docs/guide/`에 둔다.
- 되돌릴 수 없는 git·Unity 폴더 삭제 명령은 [가드 훅](../../.claude/hooks/Guard-DestructiveCommand.ps1)이 Bash·PowerShell 양쪽에서 차단한다.
- 역할 Agent(서브 프로그래머·디자이너·아티스트·QA)는 [ROLES.md](../../Tools/Harness/ROLES.md)의 위임 기준에 맞을 때만 쓴다. 위키는 리드만 쓴다.
- 하네스 자체 검사 `Tools/Harness/Test-Harness.ps1`: 2026-12-11 기준 43건 통과(Unity 미실행). 위키 전체 로컬 링크 검사가 포함된다.

**남은 확인:** Codex가 `.claude/rules/` 안내를 실제로 따르는지와 Codex 역할 정의 인식은 미확인. QA 검토자의 읽기 전용은 셸 쓰기에 대해 지시문과 가드 훅에만 의존한다. 선택 검증에서 에셋 경로 없는 검증기 오류가 누락될 수 있는 결함은 별도 C# 작업으로 남아 있다. 카메라 Phase 7 스모크 미완료 기록은 유효하다.

## 도구·인프라

| 주제 | 현재 판정 | 상태 문서 |
|---|---|---|
| P09 캐릭터 프리팹 빌더 | 프리셋·얼굴·의상·무기·데이터를 창 안의 착용 썸네일과 검색으로 선택. 썸네일은 버튼으로 일괄 베이크. 외부 모델 장비 창 통합, 스태프 미리보기 중 컴파일 크래시 수정. 관련 검사 통과, 직접 조작 사용자 테스트 대기 | [사용법과 검증](../work-status/p09-builder-ui.md) · [지팡이 선택 이력](../work-status/p09-builder-staff.md) |
| Unity MCP `uplay_*` 래퍼 | 6개 도구 구현·기존 Play 검증. [인게임 품질 검수](../../Assets/docs/guide/INGAME_QUALITY_REVIEW_GUIDE.md)와 재미 검증·증거 판정 절차 반영·사용자 테스트 대기. 지역 이동 치트 완료·불러오기 성공 경로·맵 `validate` 미확인, `plan`/`apply` 미지원 | [unity-mcp-uplay.md](../work-status/unity-mcp-uplay.md) · [설계](../../Assets/docs/design/dev-tools/UNITY_MCP_PROJECT_PORTING_DESIGN.md) |
| Unity Hot Reload | `IMPLEMENTED_UNVERIFIED`. 필수 45개 중 PASS 36·FAIL 0. Player 빌드·soak·Play 중 관찰 남음. D1~D4 확장 미구현 | [unity-hot-reload.md](../work-status/unity-hot-reload.md) · [설계 원문](../전달용/Unity_HotReload_Agent_Handoff/DESIGN_SPEC.md) |
| 개발용 자동 촬영 | QHD 30fps 사용자 편집본 28장면 3분 22.17초. 설산 47~52초, 필드곡 Elegant Agility만 반복. 외부 자막 UPlayground.srt 42구간에 미궁·포탑 구성, UI 구조 개편, 동료 전투 변경, 궁극기 사용법과 AI 제작 현황 반영. DitchDog 이동 검사 실패로 제외. 독점 모드 초기화 문제와 사용자 영상·음향 검수 남음 | [촬영 상태](../work-status/film.md) · [사용법](../../Tools/Film/README.md) |
| 빌드 매니저·번들 분리 | 구현·EditMode 통과. Development 전체 빌드 약 2시간 5분 실측, Grass 셰이더 키워드 축소 반영. 실제 빌드 시간 재측정 대기 | [build-manager.md](../work-status/build-manager.md) · [설계](../../Assets/docs/design/dev-tools/BUILD_BUNDLE_SEPARATION_DESIGN.md) |
| 시작 경로 프로파일링 | 13단계까지 진행. 외곽선 재질 공유·NPC 메시 정리·static batching 정규 반영. Boot 60초 시간 초과 원인 미확정, Impostor 정규 반영 보류, 전체 로딩 개선율 미확정 | [startup-profiling.md](../work-status/startup-profiling.md) |
| 코드 관계 그래프 | C# 2,172개 인덱싱, asmdef 순환 0. 몬스터↔전투 컴포넌트, 카메라 매니저↔전투 카메라 라우터 양방향 참조가 개선 후보 | [GRAPH_REPORT](../work-status/code-graph/GRAPH_REPORT.md) |
| QA 결과 접수 | 규칙·스킬 작성. 실제 제보 적용 사례 없음 | [qa-intake-skill.md](../work-status/qa-intake-skill.md) |

[위키 시작](README.md)
