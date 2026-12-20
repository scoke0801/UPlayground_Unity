# 궁극기 카메라 종료·복귀

2026-12-19. 구현·자동 검사·격리 Play 촬영 완료, **사용자 체감 확인 대기**.

## 전제

- `UltimateSequence_Raon`·`UltimateSequence_Hwarin`은 **의도적으로 사용하지 않는다**(2026-12-19 사용자 확인). 궁극기는 일반 공격 상태 경로로 실행된다.
- 라온 궁극기는 `Raon_LightDraw`를 재생하며 복귀 설정이 이미 있었다. 처음 분석의 "라온은 FOV만"은 오류였다.

## 원인

[CameraDirector](../../../Assets/02.Scripts/Camera/Modes/CameraDirector.cs)가 시퀀스가 스스로 끝난 경우에만 복귀 보간을 적용했다. 모션 이벤트 길이와 프로필 길이가 같아 이벤트의 정지가 먼저 오거나 복귀 값이 없으면 한 프레임에 컷됐다.

## 변경

- 마지막 샷 재생 중의 정지도 정상 종료로 처리한다. 그보다 이른 중단은 유지 없이 최대 0.2초만 보간하고 시점 방향을 바꾸지 않는다. 이 시간은 프로필의 `interruptedReturnDuration`이다.
- 프로필에 `returnBehindTarget`(캐릭터 등 뒤로 복귀)을 추가했다.
- 복귀 값(유지/보간, 등 뒤 복귀): CrossFall 0.2/0.6, Spear 0.15/0.5, SpinDraw 0.1/0.5, YuraEclipse 0.2/0.7, Staff 0.1/0.45.
- 리안 광각 줌·피치를 2.43초에서 3.4초로 늘렸다. `Lian_Ultimate.asset`은 Git 제외 파일이라 [에셋과 메타 사본](../evidence/ultimate-camera-return/Lian-source.zip)을 함께 보관한다.

## 측정

종료 뒤 45프레임의 프레임당 최대 카메라 이동·회전(30fps, 훈련 표적).

| 촬영 | 수정 전 | 수정 후 |
|---|---|---|
| 리리 적중 / 헛침 | 2.41m·16.5° / 1.86m·16.5° | 0.16m·1.4° / 0.15m·1.4° |
| 레이네 | 1.67m·8.7° | 0.17m·0.9° |
| 설아 | 1.53m·4.2° | 0.35m·0.4° |
| 유라 | 0.56m·6.0° (FOV 9.0) | 0.04m·0.4° (FOV 0.6) |
| 묘묘 | 2.46m·6.5° | 0.25m·0.7° |

- 라온(발도)·묘령은 전후 측정값이 같아 기존 복귀의 회귀는 없었다.
- 리안: 뒤로 물러난 광각 위치가 해제되는 시점이 발동 후 약 2.4초에서 3.4초로 늦춰졌다. 해제는 점진적이다.

시전 전 카메라를 90도로 돌린 리리 촬영은 종료 뒤 캐릭터 등 뒤(0도)로 돌아왔다.

## 영상

폴더: [evidence/ultimate-camera-return](../evidence/ultimate-camera-return/). 1280×720 30fps, 무음. 비교 영상은 왼쪽이 수정 전이다. 같은 이름의 txt는 프레임 기록(카메라 위치·회전·FOV·상태)이다.

- 전후 비교: [리리](../evidence/ultimate-camera-return/Lili-compare.mp4) · [리리 헛침](../evidence/ultimate-camera-return/LiliWhiff-compare.mp4) · [레이네](../evidence/ultimate-camera-return/Reine-compare.mp4) · [설아](../evidence/ultimate-camera-return/SeolA-compare.mp4) · [유라](../evidence/ultimate-camera-return/Yura-compare.mp4) · [묘묘](../evidence/ultimate-camera-return/Myomyo-compare.mp4) · [리안](../evidence/ultimate-camera-return/Lian-compare.mp4)
- 수정 후: [세라](../evidence/ultimate-camera-return/Sera.mp4) · [연화](../evidence/ultimate-camera-return/YeonHoa.mp4) · [묘령](../evidence/ultimate-camera-return/MyoRyeong.mp4) · [라온](../evidence/ultimate-camera-return/Raon.mp4) · [화린](../evidence/ultimate-camera-return/Hwarin.mp4) · [아린](../evidence/ultimate-camera-return/Arin.mp4) · [시점 90도 시전](../evidence/ultimate-camera-return/LiliYaw.mp4)

촬영 조건: RiverBasin4km 격리 저장, 파티 상한을 12명으로 임시 확장, 동료 렌더링 숨김, 게이지·쿨타임 초기화, 입력 처리 함수를 직접 호출. 실제 패드 입력과 실전 난전은 포함하지 않는다.

## 검사

EditMode 전체 3218개: 통과 3189, 실패 28, 건너뜀 1. 카메라 관련 실패는 `WeaponPresentationCameraTests`의 샷 수(기대 5, Spear 34) 1건이며 이번에 샷을 바꾸지 않았다. 나머지 실패는 밸런스·데이터·맵·AI 등이다. 수정 전 상태의 전체 실행과는 대조하지 않았다. 중단 복귀 시간을 프로필 필드로 옮긴 뒤에는 Cinematic 51개만 다시 실행했다(통과 50, 위 샷 수 1건 실패).

## 남은 것

- 묘령: `keepFinalViewDirection`이 켜져 있어 복귀 뒤 캐릭터 정면에서 조작이 이어지고 표적이 화면을 가린다. 의도 여부 확인 전까지 바꾸지 않았다.
- 화린·아린: 구도 변화가 작아 거리감이 멀다. 마무리 연출은 새 설계가 필요하다.
- 피격 중단 시의 짧은 복귀, 락온 상태, 실제 패드 조작감은 미확인.

[전투 위키](../../wiki/combat.md) · [전체 상태](STATUS.md)
