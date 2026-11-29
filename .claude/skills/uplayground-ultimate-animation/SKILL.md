---
name: uplayground-ultimate-animation
description: "UPlayground 궁극기용 휴머노이드 클립을 Blender에서 편집·합성·리타게팅·베이크하고 대상 리그와 Unity 실행을 검증한다. 구매 모캡 편집, 구간 리타임, 부분 레이어, 무기 파지·궤적, 루트모션 보정에 사용한다."
---

# UPlayground 궁극기 애니메이션

1. [궁극기 모션 제작 기준](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md)과 [캐릭터별 진행](../../../docs/work-status/weapon-signature/PER_CHARACTER_REBUILD.md)에서 대상 캐릭터의 수정 범위, 실제 사용 클립, 남은 검증을 확인한다. 원본 클립과 공유 에셋을 보존하고 실제 대상 모델·리그·무기에서 재현한다.
2. 설치된 EL4CTEO `blender-animation`과 `blender-core`에서 사용할 Action/NLA·리타게팅·베이크 절차를 읽는다. 로컬에 없다면 [고정 버전의 애니메이션 스킬](https://github.com/EL4CTEO/blender-skills/tree/ab601e27a247c18773924188eb580f81c561b249/skills/blender-animation)과 [공통 스킬](https://github.com/EL4CTEO/blender-skills/tree/ab601e27a247c18773924188eb580f81c561b249/skills/blender-core)을 참조한다. 실제 Blender 버전과 MCP 도구 목록에 맞춰 실행한다.
3. 구매 모캡·키프레임 클립의 주요 동작과 관성을 살려 구간 편집·리타임·블렌드·부분 레이어 보정을 한다. 리타게팅이 필요하면 레스트 포즈와 본 매핑을 확인하고, 무기·손가락 본은 실제 대상 기준으로 확인한다. 루트 이동, 발 접지, 손·무기 파지와 해제, 발동의 실루엣과 무기 궤적을 실제 리그로 검수한다. 작업용 복제본에서 베이크하고 클립과 루트·소품 커브를 재임포트로 확인한다.
4. Unity에 연결할 때 `unity-export`, `uplayground-motion-skill`과 [전투 시스템 저작 지침](../../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md)을 적용한다. `AbilityAttackInfo.motionKey`로 MotionSet을 연결하고, 실제 궤적에 맞춰 MotionSet의 타격·캔슬 이벤트와 GAS `HitPhase`를 확인한다. 루트 이동의 소유권과 기존 MotionWarp·MotionImpact 연결을 확인하고 필요한 데이터는 클립 변경에 맞춰 재베이크한다.
5. 캐릭터별 30fps 연속 영상에서 준비·발동·타격·복귀를 확인한다. 최종 실전 타격과 미술 검수 상태는 자동 검사 결과와 구분해 기록한다.
