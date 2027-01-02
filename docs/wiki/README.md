# UPlayground 작업 위키

주제에서 정본과 상태 문서를 찾는 색인이다. 필요한 분야만 연다. 판정, 경과, 수치, 화면은 상태 문서에 있고 여기에는 적지 않는다.

| 분야 | 페이지 |
|---|---|
| 개발 일지 | [2026.12.17~30 동료가 만든 빈틈, 내가 끝내는 한 방 · 촬영 대본](../전달용/devlog-20261230.md) |
| 전투·무기·밸런스 | [전투와 실행 데이터](combat.md) · [동료 전투 AI 설계안](../전달용/Companion_Combat_AI_Design.html) · [WebGame 보스전 패턴과 본편 이식](../../Assets/docs/design/combat/monster/WEBGAME_BOSS_DESIGN.html) · [보스전 Unity 에디터 지침](../전달용/webgame-boss-unity-guide.md) · [보스 구현 요청문](../전달용/webgame-boss-unity-prompt.md) · [보스 11종 TPS 전투 영상과 회귀 검증](../work-status/webgame-boss-unity-polish.md) · [흑기사 바르덴 보스전 개편과 장판 시안](../전달용/DarkKnight_Combat.html) · [흑기사 즉시 전환 시 허리 천 관통 수정 요청](../전달용/DarkKnight_Cloth_Next_Prompt.md) · [웹 무기 전투 이식](../work-status/weapon-web-port.md) · [화린과 야월의 양날도끼](../work-status/doubleaxe-web-port.md) · [타격감·VFX·사운드 개선 요청문](../전달용/webgame-combat-feedback-prompt.md) · [본편 적용과 플레이 비교](../reviews/WebGameCombatFeedback.md) · [기본 공격 궤적·48개 기술·자원 HUD 후속 요청](../전달용/webgame-combat-visual-quality-prompt.md) · [전투 연출 2차](../전달용/webgame-combat-vfx-polish-prompt.md) · [3차 요청과 화살비 조준](../전달용/webgame-combat-vfx-variation-prompt.md) · [VFX 목록](../전달용/webgame-combat-vfx-inventory.csv) |
| 스토리·퀘스트·아이템 경제 | [콘텐츠와 진행](content.md) |
| NPC 생활·외형·대사 Bake | [NPC](npc.md) · [성채 군중 검증](../work-status/evidence/citadel/crowd.html) · [주민 지도](../work-status/evidence/citadel/population.html) |
| 월드·환경·캐릭터 아트 | [월드와 아트](world-art.md) · [River Basin 식생 최적화 지시서](../전달용/river-basin-vegetation-optimization.md) · [AI 도시 제작 영상 분석](../전달용/ai-city/analysis.html) · [중앙 성채 상점가 설계 지침](../전달용/ai-city/design-guide.html) · [설화](../work-status/seolhwa.md) · [플레이어 8인 피부](../work-status/player-skin.md) · [Tripo 9인 피부와 손 승인 기록](../reviews/TripoPlayerSkinHandsFix.html) · [Tripo 플레이어 의상 얼룩 검수](../reviews/TripoOutfitTexture.html) · [야월 흰 깃과 8인 어깨 검수](../reviews/TripoShoulderFit.html) · [야월 얼굴과 편집용 프리팹](../work-status/yawol.md) |
| Tripo 플레이어 헤어 | [캐릭터별 헤어 개선 요청문과 검증 지침](../전달용/Tripo_Hair_Improvement_Prompt.md) |
| 플레이어 야간 조명 | [구현과 검증](../work-status/character-night-lighting.md) · [원화](../work-status/character-night-references.md) · [환경](../work-status/character-night-environment.md) · [재질과 연산](../work-status/character-night-materials.md) |
| UI·펫·이동·하늘 | [플레이어와 화면](player-ui.md) · [인게임 UI 아트워크](../work-status/ingame-ui-artwork.md) |
| 캐릭터 성장 트리·보상·검수 | [성장 개편 현황](../work-status/character-growth-overhaul.md) |
| 몬스터 AI·전투 회귀 테스트 | [일대일 자동 전투 도구](../../Tools/AgentMcp/Duel/README.md) · 숙련도별 가상 패드 조작, 전투 로그, MP4 녹화 |
| 구조·도구·성능 | [개발과 검증](development.md) |

정리 이력은 [정리 기록](cleanup.md)에 있다.

## 고칠 때

- 새 상태 문서나 설계 문서를 만들었을 때 해당 행에 링크를 추가한다. 이미 있는 작업의 단계가 끝났다고 고치지 않는다.
- 판정, 날짜, 검사 건수, 화면 링크를 넣지 않는다. `output/` 경로도 연결하지 않는다.
- 폐기한 작업은 행을 지우거나 「폐기한 시안」으로 옮긴다. 페이지마다 12KiB를 넘기지 않는다.

문서와 실제 코드·에셋이 다르면 실제를 따르고 문서를 고친다. `docs/_archive/`와 `Assets/docs/Complete/`는 현재 지시가 아니다. 2026-12-25 이전 위키 본문은 Git 이력에 있다.
