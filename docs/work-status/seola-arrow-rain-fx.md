# 설아 궁극기 화살비 FX 개편

2026-11-29. 설아 궁극기 발사 경로에 신규 화살비를 연결했다. 실제 전투 카메라에서의 가독성과 연출 톤은 사용자 테스트 대기다. [전투 위키](../wiki/combat.md) · [설계](../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#설아-화살비-fx) · [발사 모션 작업](weapon-signature/PER_CHARACTER_REBUILD.md#설아-bow)

## 연출 피드백과 적용

> 추가적으로, 활 궁극기의 화살 비 FX도 너무 "미국 카툰"식 fX라서 구현하고자 하던 바와 안맞아. 확인하고 다시 제작해서 연결해줘

`FEEL-SEOLA-ARROW-RAIN-01` 연출 톤. 기존 프리팹을 샘플링하니 밝은 노란색 삼각형과 두꺼운 충격 링이 착탄 중심에 반복해서 겹쳤다. 기존 화살은 유지하고 날아가는 화살에 짧은 청백색 잔광을 붙였다. 화살마다 떨어지는 시각과 높이를 엇갈리게 했다. 지면에는 연한 회갈색 먼지와 끊어진 얇은 경계가 남는다.

[SeolA_Ultimate](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/SeolA_Ultimate.asset)의 `SpawnProjectileEvent`가 [Projectile_SeolAArrowRain](../../Assets/10.Datas/Projectile/Signature/Projectile_SeolAArrowRain.asset)을 실행한다. 공용 투사체는 기본 활 매핑과 라온 모델의 전이 의존성에서도 사용되므로 설아 발사 경로에 전용 정의를 연결했다. 1.467초 발사, 반경 4m, 발사 후 0.60초 첫 피해, 0.3초 간격으로 최대 6회, 2.4초 수명을 기존과 동일하게 맞췄다.

[SeolA_ArrowRain 프리팹](../../Assets/03.Prefabs/Effects/Signature/GripRevision/SeolA_ArrowRain.prefab)은 화살·잔광, 착탄 먼지, 착탄 경계의 파티클 시스템 세 개로 구성했다. 기존 [P09 화살](../../Assets/03.Prefabs/Weapon/Bow/Arrow_001.prefab)의 메시와 재질, [유라의 바람 마스크](../../Assets/03.Prefabs/Effects/Signature/GripRevision/Yura_WindRibbon.png)를 사용했다. [화살비 아트 에셋](../../Assets/03.Prefabs/Effects/Signature/GripRevision/SeolA_ArrowRain_Art.asset)에 새 경계 메시, 먼지 알파 텍스처와 URP 파티클 재질을 저장했다.

## 검증

- 동일한 고정 카메라에서 구현 전후의 Unity 격리 프리뷰를 렌더했다. 시간은 발사 이후 기준이다. [이전 낙하 0.465초](seola-arrow-rain-evidence/Before_465.png) · [이전 착탄 0.654초](seola-arrow-rain-evidence/Before_654.png) · [새 낙하 0.465초](seola-arrow-rain-evidence/New_465.png) · [새 착탄 0.654초](seola-arrow-rain-evidence/New_654.png) · [후반 낙하 1.11초](seola-arrow-rain-evidence/New_1110.png) · [마지막 착탄 잔향 2.20초](seola-arrow-rain-evidence/New_2200.png)
- 실제 설아 모델의 MotionKey 매핑과 투사체 정의, FX 참조를 확인했다. 격리 파티클 재생에서 발사 후 0.465초 낙하, 0.654초 착탄, 2.39초 잔류 입자 0개, 초기 위치에서의 재시작을 확인했다. 라온 모델 의존성에는 새 에셋이 없다.
- 투사체 정의 EditMode 27개 통과. 시그니처 투사체 수명 PlayMode 6개 성공. 투사체의 타격 상한과 풀 재사용을 다루는 기존 검사다.
- 실제 전투 카메라에서 경사와 착탄 위치의 정렬, 가림과 원거리 가독성은 사용자 테스트 대기다. 신규 FX 프리팹·아트 에셋과 기존 설아 모션은 프로젝트 Git 제외 경로다. 실제 에셋과 meta를 로컬에 보관했다.

## 사용자 테스트 대기

기존 전투 테스트에서 설아와 활을 선택하고 궁극기 게이지를 채운다. 평소 전투 카메라와 입력 장치를 사용한다.

| ID | 확인과 실패 기준 |
|---|---|
| AR01 | 평지에서 적에게 궁극기를 쓴다. 상승 사격 직후 목표 위로 화살이 떨어지고 첫 피해·카메라 흔들림과 착탄 먼지가 함께 시작한다. 화살이 안 보이거나 피해보다 한 박자 늦으면 실패다. |
| AR02 | 밝은 지면과 완만한 경사에서 적 여러 명에게 쓴다. 화살 방향, 착탄 위치와 적 실루엣이 읽혀야 한다. 경사에서 낙하 끝이 공중에 뜨거나 먼지와 경계가 지면에서 분리돼 보이면 실패다. |
| AR03 | 궁극기 종료 뒤 다시 쓰고, 가능하면 시전자 교대 또는 사망 회수도 확인한다. 이전 잔광이나 지면 표시가 재사용 위치에 남으면 실패다. |

실패 시 항목 ID, 실제 증상, 입력 장치와 시작 상태를 기록한다. 가능하면 화면 또는 Console 로그를 첨부한다.
