---
name: uplayground-impact-vfx
description: UPlayground 전투의 명중·무기 기술 파티클을 ImpactLab 방식으로 제작하고 독립 시안 녹화, MotionSet·ContactFeedbackSO 연결, 피격 반동과 카메라 타이밍을 검증한다. 타격감 개선, 선명한 방사선이나 잘린 기둥 제거, 겹친 검광과 발광 정리, 무기별 타격 VFX 비교에 사용한다.
---

# 타격 VFX 제작과 검증

기준 경로는 저장소 루트다. 작업 전 `AGENTS.md`의 Unity 사용권·저장 규칙과 [공통 FX 절차](../../../.claude/skills/uplayground-vfx/references/project-workflow.md)를 확인한다. 환경, 예고, 평상시 무기 궤적은 [공통 스킬](../../../.claude/skills/uplayground-vfx/SKILL.md)을 쓴다.

## 먼저 발생 지점을 찾는다

1. 영상에서 발동 직전, 접촉, 최대 반동, 복귀를 고른다. 정지 사진만 있으면 보이는 모양과 시점 추정을 구분한다. 무기, 적의 발과 상체, 효과 중심을 각각 표시해 본다.
2. `AbilitySetSO`에서 해당 기술을 찾고 `AbilityAttackInfo.motionKey`와 각 히트 페이즈의 `contactFeedback`을 대조한다. 캐릭터가 공유하는 기술도 확인한다.
3. 아래 세 경로와 기존 트레일을 함께 찾는다. 빗나간 장면에서도 보이는 선은 발생원을 좁히는 단서다.

| 무엇을 따라가는가 | 먼저 확인할 곳 |
|---|---|
| 시전자와 무기 | MotionSet의 `BeginParticleEvent`, `replacesWeaponTrail`, 소켓과 회전 |
| 기술이 찍은 지점 | `WeaponTechniqueEvent`와 `WeaponTechniqueState`의 지면 탐색, `landingParticles`, `ShowFX`, `LineRenderer` |
| 실제로 맞은 적 | `ContactFeedbackSO`와 `CombatFeedbackDispatcher.ShowHitFx`, 피격 자세 |

`node .agents/skills/uplayground-impact-vfx/scripts/contacts.cjs AxeSunder`로 [연결 조회 도구](scripts/contacts.cjs)를 실행한다. 인자를 빼면 전체, 프리팹·설정·GA 파일명 일부를 주면 해당 항목과 공유 파일을 출력한다. 직접 연결된 Signature 파일 수와 개별 타격 횟수를 구분한다. 기술 이벤트, 동적 선택, 폴더 밖 프리팹은 별도로 추적한다.

## 제작하고 비교한다

- 지면 파쇄·풍압·투사체는 [모션에 맞춘 FX 제작과 검수](../../../.claude/skills/uplayground-vfx/references/motion-fx.md)를 함께 읽는다. 접촉 직후와 먼지가 걷힌 시점을 같은 구도에서 확인한다. 범위 공격의 지면 파쇄가 피격 대상 수만큼 발생하지 않게 한다.
- **시안만 요청**하면 전용 복제본 또는 미리보기 씬에 한정한다. 이미 연결된 프리팹과 공유 메시·재질·셰이더도 그대로 둔다.
- **제작**은 [형태·재질·시간 설계](references/impact-wash.md)에 따라 무기별로 읽힐 방향을 하나 정한다. 구매 원본을 보존하고 기존 입자 풀과 맞춘다.
- **다단 기술 예제**는 [쌍아 생성 본문](scripts/twin-fang.cs.txt)과 [인게임 비교](../../../docs/전달용/ImpactLab_TwinFang.html)를 참고한다. 기존 효과를 살펴볼 때는 저장된 프리팹을 연다. 파생 시안이 필요할 때만 편집 사용권을 받고 생성 본문을 Unity MCP codedom으로 실행한다. 기본 출력은 `Signature/TwinFangStudy`이며 기존 폴더가 있으면 중단한다. 새 시안의 획은 `sweep`, 폭과 높이의 변화는 `sz`, 지면 충격 시점은 `kick`에서 바꾼다.
- **단독 촬영**은 [촬영·연결 검증](references/review.md)과 [미리보기 본문](scripts/preview.cs.txt)을 사용한다. 조건을 맞춰 원속도와 느린 재생을 보고, 선이 보이거나 피사체를 가리면 수정 후 다시 찍는다.
- **인게임 적용**은 요청 범위에서 실제 발생원에 연결한다. 변경 전후 히트 페이즈, 판정 위치·반경, 이동, 캔슬 구간을 대조한다. 저작 도구가 이전 레이어를 되살리는지도 확인한다. 공용 설정에 영향이 있으면 범위를 보고한다.
- **결과**에 대표 이미지나 영상, 적용 경로, 실행한 검사와 미검증 항목을 남긴다. 자동 재현과 조작감·미술의 최종 판정을 분리하고 후자는 `사용자 테스트 대기`로 기록한다.
