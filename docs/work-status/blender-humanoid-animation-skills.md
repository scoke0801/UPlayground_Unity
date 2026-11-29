# Blender 휴머노이드 애니메이션 스킬 조사

2026-11-28 기준. 저장소와 로컬 설치 스킬을 조사하고 공개 후보의 GitHub 원문에서 기능과 저장소 스타 수를 확인했다.

## 프로젝트 현황

- 조사한 프로젝트·사용자 스킬 경로에서 Blender 휴머노이드 클립 저작 전용 `SKILL.md`를 찾지 못했다. [unity-export](../../.claude/skills/unity-export/SKILL.md)는 Humanoid FBX와 Unity Avatar 매핑을 다룬다. 로컬 Codex의 `uplayground-motion-skill`은 기존 클립을 받아 MotionSet·GAS를 연결한다.
- [NPC 일상 애니메이션 지침 §6](../../Assets/docs/guide/NPC_DAILY_ANIMATION_AUTHORING_GUIDE.md#6-blendermcp-신규-제작)에 대상 리그 보존, 키 포즈, 손·발 접촉, IK 베이크, 반복·전환, Unity 재임포트 절차가 있다. 연목 수선 3구간의 `.blend`와 `build_repair.py`가 로컬에 있다. [수선 작업 상태](npc-daily-animation/STATUS.md) · [제작 원본](../../ArtSource/NpcDailyAnimations/P09RepairR3/)
- 전투에서 기존 무기 동작을 이식할 때는 원본 리그, 대상 모델, 클립별 보정의 책임을 구분하는 [무기 모션 이식 지침](../../Assets/docs/guide/WEAPON_MOTION_RETARGETING_GUIDE.md)을 따른다.

## 공개 스킬

| 저장소 | GitHub 표시 | 해당 스킬의 범위 |
|---|---:|---|
| [arjun988/blender-skills](https://github.com/arjun988/blender-skills) | 약 5.2천 | 현재 `unity-export`와 같은 원저장소. `animation`은 보행·달리기·대기·전투 키프레임, 루프와 NLA를 다룬다. `rigging`은 IK/FK, 스킨 웨이트와 변형 검사에 쓰인다. |
| [scenario-labs/skills](https://github.com/scenario-labs/skills) | 약 4.1천 | `scenario-blender-animation`은 블로킹, 타이밍·간격, 연기·립싱크와 프리뷰 검수에 중점을 둔다. `scenario-blender-rigging`은 Rigify, 웨이트, IK/FK와 발 롤을 다룬다. |
| [EL4CTEO/blender-skills](https://github.com/EL4CTEO/blender-skills) | 약 3.0천 | `blender-animation`은 Blender 5.x Action Slots, BVH·Mixamo 리타게팅, 루프 검사, 루트모션 및 베이크를 다룬다. 원저장소는 Blender 5.2 LTS 이상을 요구하고 5.3에서 검증했다고 명시한다. |

[MCP for Blender](https://github.com/ahujasid/mcp-for-blender)는 약 36.0천 스타를 받은 Blender 제어용 MCP다. 위 숫자는 각 스킬 팩 또는 MCP 저장소 전체의 스타 수다.

## 궁극기 제작 적용 판단

- 현재 궁극기 기준은 구매 모캡·키프레임 클립의 구간 편집, 리타임, 블렌드, 부분 레이어 보정이다. 라온 발도는 구매 모캡을 편집했고, 레이네 투척은 도약 하체와 투척 상체를 합성했다. 캐릭터별 30fps 연속 영상과 실제 플레이 판정이 필요하다. [궁극기 모션 제작 기준](../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md) · [캐릭터별 재제작 상태](weapon-signature/PER_CHARACTER_REBUILD.md)
- 궁극기 클립 편집과 합성을 위해 EL4CTEO의 `blender-animation`을 우선 검토한다. Action/NLA, 리타게팅, 베이크, 루트모션 처리가 구체적이다. arjun988의 `animation`은 준비 자세, 발동, 팔로스루와 복귀의 포즈를 검토할 때 참고한다. 실제 판정 및 캔슬 타이밍은 프로젝트의 MotionSet과 `motionKey`·`HitPhase` 계약에 따른다. [EL4CTEO 스킬](https://github.com/EL4CTEO/blender-skills/blob/main/skills/blender-animation/SKILL.md) · [arjun988 전투 애니메이션 레퍼런스](https://github.com/arjun988/blender-skills/blob/main/.claude/skills/animation/references/combat-animation.md) · [전투 시스템 저작 지침](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md)
## 설치와 검증

- 2026-11-28. EL4CTEO `blender-animation`과 `blender-core` 1.2.0을 로컬 Codex 사용자 스킬 경로에 설치했다. [설치한 GitHub 리비전](https://github.com/EL4CTEO/blender-skills/tree/ab601e27a247c18773924188eb580f81c561b249)
- [궁극기 애니메이션 스킬](../../.claude/skills/uplayground-ultimate-animation/SKILL.md)을 [AGENTS.md](../../AGENTS.md)의 작업별 지침에 연결했다.
- Blender 5.2.2 LTS에서 설치한 `bake_action.py --list`로 기존 `P09RepairR3.blend`의 Action 3개와 대상 리그 슬롯을 조회했다. 궁극기 클립 제작, 실제 베이크·리타게팅, Unity 임포트와 플레이 검증은 미수행이다.

[전투 위키](../wiki/combat.md) · [NPC 위키](../wiki/npc.md)
