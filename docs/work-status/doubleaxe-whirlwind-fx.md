# 화린 그레이트 액스 회전 FX

2026-11-29. 일반 스킬과 궁극기 FX 구현 반영. 실제 전투 화면과 입력 검증은 사용자 테스트 대기다. [전투 위키](../wiki/combat.md) · [설계](../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#화린-회전-fx)

## 적용

| 입력 | 실행 모션과 연출 범위 |
|---|---|
| 일반 스킬 `DoubleAxe.Ability` | [Hwarin_WhirlwindSkill](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Hwarin_WhirlwindSkill.asset) 0.87~1.78초. 도끼 끝의 높이·각도에 맞춘 청회색 바람 두 줄기. |
| 궁극기 `DoubleAxe.Ultimate` | [Hwarin_Ultimate](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Hwarin_Ultimate.asset) 0.79~3.62초. 반복 불꽃 호 다섯 개를 금빛 바람 세 줄기로 교체했다. 기존 바닥 먼지와 4.07초 마무리 충격을 함께 사용한다. |

[화린 무기 바인딩](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Hwarin_WeaponMotions.asset)이 두 모션을 해석한다. 일반 스킬은 공유 모션을 복제해 화린 모델의 `Hips` 본에 맞췄다. 기존 `BeginParticleEvent`가 회전 중 본을 따라가고 이벤트 종료·중단 시 인스턴스를 제거한다. 피해·판정·클립·캔슬·카메라 데이터는 기존 값을 사용한다.

형태는 열린 호 메시로 제작했다. [일반 스킬 프리팹](../../Assets/03.Prefabs/Effects/Signature/GripRevision/DoubleAxe_WhirlwindSkill.prefab) · [일반 스킬 메시](../../Assets/03.Prefabs/Effects/Signature/GripRevision/DoubleAxe_WhirlwindSkill.asset) · [궁극기 프리팹](../../Assets/03.Prefabs/Effects/Signature/GripRevision/DoubleAxe_WhirlwindUltimate.prefab) · [궁극기 메시](../../Assets/03.Prefabs/Effects/Signature/GripRevision/DoubleAxe_WhirlwindUltimate.asset) · [궁극기 재질](../../Assets/03.Prefabs/Effects/Signature/GripRevision/DoubleAxe_WhirlwindUltimate.mat)

텍스처와 셰이더는 프로젝트의 [유라 바람 텍스처](../../Assets/03.Prefabs/Effects/Signature/GripRevision/Yura_WindRibbon.png)와 URP 파티클 재질에서 가져왔다. 회전의 진행 방향을 읽히게 하는 연출은 블리자드의 휠윈드 개발 설명을 참고했다. [Diablo IV 개발자 업데이트](https://news.blizzard.com/en-us/article/23746639/diablo-iv-quarterly-updatedecember-2021)

## 검증

- 화린 프리팹으로 Unity 격리 프리뷰를 렌더했다. 두 FX의 본 부착, 메시·재질 로드, 단일 입자 발화·수명 종료·재시작을 확인했다. 촬영은 클립과 무기 부착 포즈를 샘플링한 정지 화면이다. [일반 1.02초](doubleaxe-whirlwind-evidence/DoubleAxe_WhirlwindSkill_102.png) · [일반 1.33초](doubleaxe-whirlwind-evidence/DoubleAxe_WhirlwindSkill_133.png) · [궁극기 1.22초](doubleaxe-whirlwind-evidence/DoubleAxe_WhirlwindUltimate_122.png) · [궁극기 2.42초](doubleaxe-whirlwind-evidence/DoubleAxe_WhirlwindUltimate_242.png)
- 관련 EditMode 33/33 통과. 시그니처 이벤트, MotionImpact, 궁극기 얼굴 패널을 확인했다.
- 공유 일반 스킬에 FX를 붙인 중간 단계에서는 라온의 운동 데이터 지문이 달라졌다. 화린 전용 매핑으로 분리하고 공유 원본과 라온 의존성을 확인했다. 최종 전체 검사 호출은 MCP 응답 시간 제한으로 결과를 받지 못했고, 같은 지문 입력으로 라온의 런타임 카탈로그 연결과 네 타격 창의 지문을 대조해 4/4 일치를 확인했다.
- 신규 프리팹·메시·재질과 화린 전용 모션 데이터는 현재 프로젝트의 기존 Git 제외 규칙이 적용된다. 로컬 에셋과 `.meta`를 함께 보관했다.

## 사용자 테스트 대기

기존 전투 테스트 흐름에서 화린과 그레이트 액스를 선택한다. 평지에서 적 한 명을 앞에 두고 기본 전투 카메라와 평소 입력 장치로 확인한다.

| ID | 실행과 판정 |
|---|---|
| AX01 | 일반 스킬을 제자리와 이동 중 각각 사용한다. 바람이 도끼 회전을 따라가고 캐릭터와 적의 자세가 보인다. 바람이 반대로 감기거나 바닥에서 뒤늦게 따라오면 실패다. |
| AX02 | 궁극기 게이지를 채워 적 한 명과 여러 명을 상대로 사용한다. 회전 중 금빛 궤적이 이어지고, 회전이 끝난 뒤 내려찍기 충격이 따로 읽힌다. 바람이 끊기거나 마지막 타격을 가리면 실패다. |
| AX03 | 일반 스킬 중 피격 또는 허용 시점에 회피한 뒤 다시 사용한다. 궁극기도 종료 직후 이동하고 다음 발화에서 확인한다. 이전 바람이 남거나 두 겹으로 재생되면 실패다. |

실패 시 항목 ID, 실제 증상, 입력 장치와 시작 상태를 함께 남긴다. 가능하면 재현 화면 또는 Console 로그를 첨부한다.
