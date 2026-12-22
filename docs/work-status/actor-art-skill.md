# 액터 모델과 애니메이션 제작 스킬

**반영.** [액터 제작 스킬](../../.claude/skills/uplayground-actor-art/SKILL.md)을 추가하고 [저장소 작업 지침](../../AGENTS.md)과 [월드와 아트 위키](../wiki/world-art.md)에 연결했다. 자연물 메시, Blender 액션, GAS·MotionSet 저작은 기존 지침을 참조한다. 시안부터 Unity 프리뷰까지의 공통 절차와 접합·재질·표정 사례를 스킬에 담았다.

 [캐릭터 제작 스킬](../../.claude/skills/uplayground-character-production/SKILL.md#헤어-전용-4면도)에 헤어 신규 제작·형태 변경 전 전용 4면도를 그려 검수하고 Tripo 입력과 Blender 비교에 사용하는 절차를 반영했다. 실제 캐릭터 적용은 미수행이다.

 [리토폴로지와 최적화](../../.claude/skills/uplayground-character-production/references/topology.md#얼굴-외형과-인상-보존)에 원본 얼굴의 외형과 인상 보존을 채택 조건으로 명시했다. 실제 모델 비교는 미수행이다.

[기본 몸체와 의상 레이어](../../.claude/skills/uplayground-character-production/SKILL.md#기본-몸체와-의상-레이어)에 T포즈 몸체의 리깅·가중치·동작 검사를 두상과 헤어 조립보다 앞에 두었다. [착탈 검수](../../.claude/skills/uplayground-character-production/references/production.md#레이어별-착탈-검수)에 언더레이어와 겉옷의 독립 전환, 전체 해제 시 몸체 복원, 재착의와 LOD 확인을 반영했다. 스킬 문서만 변경했으며 실제 모델 전환은 미검증이다.

## 근거

2026-12-05 Codex 세션의 사용자 요청과 단계별 완료 보고를 아래 작업 상태 및 Unity FBX 임포터·스폰 프리팹 경로와 대조했다. 세션 ID는 로컬 Codex 기록 조회용이다.

| 액터 | 세션 ID | 제작 기록 |
|---|---|---|
| 거대 달팽이 | `01a24448-8dbd-76b0-98fc-1fc6d8b1d33d` | [시안·외형·리그·접합·재질](giant-snail.md) |
| 그루터기 트렌트 | `01a24449-3c26-7821-944c-b8cfb3afb19c` | [시안·외형·리그·임포트](stump-treant.md) |
| 강변 슬라임 | `01a2444a-bebb-7052-b634-200b71225557` | [시안·외형·모션·표정·전투 연결](slime.md) |

## 검증

- 저장소의 스킬 원본과 Codex 사용자 스킬 진입점의 메타데이터가 일치한다. 진입점은 저장소 원본을 참조한다.
- Node.js 정적 검사로 추가한 메타데이터와 문서 링크·앵커 24개를 확인했다. 세 액터의 저장된 FBX 임포터에서 각각 클립 7개와 이동 루프 플래그도 확인했다.
- 새 Codex 세션의 자동 선택과 스킬을 사용한 신규 액터 제작·Unity 플레이 검증은 미수행이다.
