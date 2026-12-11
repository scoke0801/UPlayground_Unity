# Dryad 전용 전투 모션

기존 네 동작이 어색하다는 사용자 피드백을 반영해 Astra와 Blender MCP로 네 클립을 다시 제작했다. 구매 Idle의 평가 자세를 기준으로 진입과 복귀를 맞췄다. [개별 영상 재생 페이지](evidence/dryad-motion/index.html) · [Blender 원본](../../ArtSource/DryadMotion/Dryad_Motions.blend) · [Unity FBX](../../Assets/07.Animations/DryadMotion/) · [월드와 아트 위키](../wiki/world-art.md)

## 클립과 타격 기준

30fps 기준 Blender F1은 클립 시작 시각 0초다. 아래 시점은 전투 판정을 연결할 때 비교할 애니메이션 자세다.

| 클립 | 동작과 기준 자세 | Unity 프리뷰 |
|---|---|---|
| 왼팔 휘두르기 | 낮은 가로 궤적으로 쓸어 F27(0.867초)에 정면을 통과한다. 전체 60프레임. | [영상](evidence/dryad-motion/Dryad_Sweep_Left.mp4) |
| 오른팔 휘두르기 | 팔을 머리 위로 들고 사선으로 내려쳐 F39(1.267초)에 닿는다. 전체 78프레임. | [영상](evidence/dryad-motion/Dryad_Sweep_Right.mp4) |
| 양팔 빔 | 얼굴 아래에서 양쪽 꽃의 입구를 한 점으로 모아 조준한다. F61(2.000초)에 발사 자세, F65에 반동. 전체 105프레임. | [영상](evidence/dryad-motion/Dryad_Beam_Gather.mp4) · [Blender 차지 F36](evidence/dryad-motion/Blender_Beam_Frame36.png) |
| 회전 후퇴 | 한 바퀴 돌고 균형을 회복한다. 전체 75프레임. 후퇴 합성 영상은 F17~58 사이에 뒤로 1.70m 이동시킨다. | [후퇴 이동 합성](evidence/dryad-motion/Dryad_Spin_Retreat_Travel.mp4) · [제자리 FBX 재생](evidence/dryad-motion/Dryad_Spin_Retreat.mp4) |

## 빔 조준 손 위치 조정

차지 구간에서 손과 꽃술 중심을 정면으로 6.5cm 옮기고, 몸의 중심선을 기준으로 좌우 높이와 깊이를 맞췄다. 이 클립의 Unity 키프레임 압축을 해제해 정렬을 유지했다. 30fps 기준 F36 차지, F61 발사와 F65 반동 자세를 소비 프리팹에서 확인했다. [차지 정면](evidence/dryad-motion/Dryad_Beam_Front_F36.png) · [차지 측면](evidence/dryad-motion/Dryad_Beam_Side_F36.png) · [발사 정면](evidence/dryad-motion/Dryad_Beam_Front_F61.png) · [발사 측면](evidence/dryad-motion/Dryad_Beam_Side_F61.png)

추가 보정에서 양쪽 꽃술이 같은 발사점으로 모이게 했다. Unity 프리팹의 꽃술 메시 중심 사이 거리는 F36에서 29.63cm → 0.65cm, F61에서 44.62cm → 0.62cm로 줄었다. [차지 전후](evidence/dryad-motion/Dryad_Beam_Comparison_F36.png) · [발사 전후](evidence/dryad-motion/Dryad_Beam_Comparison_F61.png)

## 피격과 사망

Dryad MotionSet의 정면 피격과 사망 슬롯이 각각 구매 클립 Damage, Die에 연결돼 있다. 실제 소비 프리팹의 격리 프리뷰에서 피격 후 자세 복귀와 사망 시 골반 하강을 확인했다. [피격 영상](evidence/dryad-motion/Dryad_Hit.mp4) · [사망 영상](evidence/dryad-motion/Dryad_Death.mp4)

## 검증 범위

승인된 클립의 전투 연결과 검증 상태는 별도 기록에 정리했다. [Dryad 전용 전투 적용](dryad-combat.md)

네 FBX의 기존 GUID를 유지했고 Dryad 프리팹에서 새 클립을 재생해 확인했다. 게임 내 후방 이동은 모터가 담당하므로 회전 클립은 제자리로 저작했다. 실제 전투에서 공격 판정, 빔 이펙트, AI 후퇴 속도와의 동기화 및 TPS 시점의 동작 품질은 후속 연결과 사용자 테스트 대기다. [후퇴 상태](../../Assets/02.Scripts/GameActor/State/Enemy/EnemyFlying/EnemyFlyingRetreatState.cs) · [AOE 설계](../../Assets/docs/design/combat/AOE_TELEGRAPH_DESIGN.html)
