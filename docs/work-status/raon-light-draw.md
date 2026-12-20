# 라온 카타나 궁극기

## 현재 상태

[유리 파편과 조작 재개 실전 영상](evidence/raon-light-draw/Raon-Glass.mp4) · [프레임별 위치·시점·입력 잠금](evidence/raon-light-draw/Raon-Glass.txt) · [최신 Git 제외 에셋과 메타, Blender 작업본](evidence/raon-light-draw/Glass-source.zip)

- 발도 돌진 중 빠른 공전을 한 번의 컷으로 교체했다. 납도 후 마지막 방향을 유지하고 조작 재개부터 0.62초 동안 거리·화각·기울기를 정리한다. 이전 공전 설정은 사용하지 않는다.
- [검선 셰이더](../../Assets/06.Shaders/LightFilament.shader)로 황금빛 교차선 7개에 움직이는 반짝임과 가는 끝을 넣었다. [화면 절단과 파편](../../Assets/06.Shaders/Camera/SpeedRadialBlur.shader)은 월드 화면을 사선으로 갈라 양쪽으로 밀고, 그 장면을 담은 삼각 조각을 회전시키며 떨어뜨린다. 납도 자세와 무적 시간을 늘리고 스냅샷 동안 플레이어 행동 입력을 차단한다.
- RiverBasin4km 격리 플레이에서 흑골렘을 소환하고 게이지 충전 후 가상 패드로 1280×720, 30fps 연속 174프레임을 촬영했다. 두 검 소리는 후시녹음했다. 0부터 세어 44프레임에 첫 타로 처치해 이 영상에서는 두 번째 피해량을 확인할 수 없다.
- 78프레임에 절단 시작. 87프레임에 이동 입력 후 107까지 좌표가 같고 두 잠금이 유지됐다. 108에서 화면 효과와 두 잠금이 함께 종료됐다. 120에 같은 입력으로 가상 패드 검사에서 약 0.9m 이동했다. 108과 173의 카메라 수평각은 모두 270.06도다.
- 카메라 렌더링 모듈 CLI 빌드 오류 0개, 경고 14개. Unity 최종 셰이더 2패스 오류 없음. 맵 로딩 시 기존 지형 나무 ID 예외가 발생했다. 근접 벽·락온·일반 기술 편성과 실기 조작감은 사용자 테스트 대기.

아린은 전용 복사본 [Arin_LightDraw](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Arin_LightDraw.asset)를 [전용 매핑](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Arin_WeaponMotions.asset)의 `Katana.Ultimate`에 연결했다. 애니메이션 클립·카메라·VFX·소리는 라온과 공유하고, 0.75~1.1초 칼날 응축 VFX의 부착 지점만 아린 칼 원점의 `[HitBox] MainWeapon`으로 바꿨다. `Raon_LightDraw`의 이후 이벤트 수정은 아린에게 자동 반영되지 않는다. 라온 전용 칼날·칼집 본 트랙은 아린에게 적용되지 않는다. 두 파일은 Git 제외 대상이며 되돌리려면 `Katana.Ultimate`를 `Arin_Ultimate`(`bb0e8c1d5abad76469564bd19075ab30`)로 연결한다. Unity 임포트와 참조 검사는 통과, 아린 플레이 확인은 **사용자 테스트 대기**.

## 이전 2.6초 버전 기록

[수정 전 왼쪽 · 수정 후 오른쪽 비교](evidence/raon-light-draw/Raon-Return-Compare.mp4) · [수정 후 실전](evidence/raon-light-draw/Raon-Return-Combat.mp4) · [카메라 위치·회전·화각](evidence/raon-light-draw/Raon-Return-Combat.txt)

Unity에서 2.6초 클립과 신규 데이터 임포트 확인. 성장 트리 전체 검사 지적 0건. 격리 실전 촬영 완료. 일반 기술 장착 후 직접 발동과 연출 체감은 사용자 테스트 대기.

[복귀 조정 전 흑골렘 실전](evidence/raon-light-draw/Raon-LightDraw.mp4) · [같은 시점 측면](evidence/raon-light-draw/Raon-Side.mp4) · [위치와 HP](evidence/raon-light-draw/Raon-LightDraw.txt) · [Git 제외 에셋과 메타, Blender 작업본](evidence/raon-light-draw/LightDraw-source.zip)

[설계](../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md) · [참고 GIF](../전달용/레퍼런스.gif) · [이전 발도](raon-katana-ultimate-charge.md)

## 제작

- 라온의 [전용 매핑](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Raon_WeaponMotions.asset)에서 Katana.Ultimate는 Raon_LightDraw, Raon.Iai는 기존 Raon_Ultimate를 사용한다. 장착 목록에 발도 일섬을 기본 해금했다. 기존 편성과 다른 캐릭터는 유지했다. 기존 공격의 피해와 12초 쿨다운은 유지하고 일반 기술의 자원 규칙을 적용했다.
- [Blender 작업본](../../ArtSource/Animation/RaonLightDraw/Raon_LightDraw.blend)과 [원본 프레임 대응](../../ArtSource/Animation/RaonLightDraw/retime.py). 라온 S3Skill01의 휴머노이드 및 소품 키를 리타임했다. 원래의 돌진 거리를 보존했다. 회전 워프만 사용한다.
- [모션 이벤트](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Raon_LightDraw.asset) · [카메라](../../Assets/10.Datas/Camera/SnapShot/Raon_LightDraw.asset). Hovl Glow1cg 재질과 Stylized VFX URP 소리를 사용했다.

| 30fps | 초 | 동작과 연출 | 기본 피해 |
|---|---|---|---|
| 22.5 | 0.75 | 칼날 응축 | 없음 |
| 33 | 1.10 | 발도 돌진과 검 소리 | 378.75 |
| 39 | 1.30 | 통과 지점에 검선 7개 | 없음 |
| 66 | 2.20 | 납도 사선과 진동, 두 번째 검 소리 | 126.25 |
| 94.2 | 3.14 | 파편 낙하 종료, 행동 잠금 해제 | 없음 |
| 96 | 3.20 | 클립 종료 | 없음 |

## 이전 납도 후 시점 복귀 실험 기록

- 기존 촬영 84→85프레임에서 약 9.1m 이동했다. 라온 스냅샷이 정상 종료되면 마지막 구도를 0.36초 유지하고 1.35초 동안 실시간 플레이 시점으로 공전한다. 위치와 회전, 화각을 함께 보간한다. 공격, 피해 판정, 입력 잠금 시간은 그대로다.
- [카메라 모드 전환](../../Assets/02.Scripts/Camera/Modes/CameraDirector.cs)은 다음 모드가 플레이 시점이고 복귀 시간이 지정된 경우에만 보간한다. 다른 연출 진입이나 대상 교체 시 중단한다. [프로필](../../Assets/02.Scripts/Data/Camera/CameraSnapshotProfile.cs)과 [저작 창](../../Assets/02.Scripts/Editor/CameraData/CameraSnapshotEditorWindow.cs)에서 설정한다. 다른 프로필의 기본 복귀 시간은 0초다.
- 카메라 모듈 CLI 컴파일 오류 0개, 경고 12개. Unity 재컴파일 후 설정값을 확인했다. 근접 벽, 락온 중 급회전, 수동 입력 체감은 사용자 테스트 대기.
- 격리 세션에서 흑골렘 소환과 게이지 충전 후 가상 패드로 촬영했다. 30fps 174프레임, 5.8초다. 마지막 참격은 82프레임, 구도 유지 90~101프레임, 복귀 완료 약 142프레임이다. 복귀 구간 한 프레임 최대 변위는 0.56m였다. 이전과 동일하게 효과음을 후시녹음했다. 무음 비교본은 참격을 맞춘 별도 전투 두 개를 원속도로 나란히 놓았다.
- 이번 전투에서는 골렘이 살아남아 복귀 후반 라온을 가린다. 추가 촬영은 이동 테스트 컴파일과 별도 테스트 실행이 겹쳐 진행하지 못했다. 촬영 세션 종료와 편집 모드 복귀를 확인했다. 비교 영상과 실전 영상, 위치 로그를 보존하고 추출한 임시 프레임은 정리했다.

## 복귀 조정 전 검증과 한계

- RiverBasin4km 격리 세션에서 라온 단독으로 흑골렘을 소환하고 게이지 충전 후 가상 패드 SkillUltimate를 입력했다. 촬영 프레임 43과 76에서 같은 대상의 HP가 369.6033 → 15.78113 → 0으로 변했다. 사이에 추가 피해가 없었다. 오른손과 칼날 본 원점의 최대 거리는 5.12cm였다. 날 끝의 실제 접촉 오차는 별도로 계측하지 않았다.
- 게임 카메라와 측면을 각각 1280×720, 30fps, 연속 135프레임으로 저장했다. 속도 편집 없이 두 효과음을 발도와 마무리에 후시녹음했다. 측면 화면은 돌진 후 라온 일부가 오른쪽으로 나간다. 큰 적과 겹칠 때 순간적으로 인물이 가려질 수 있다. 카메라와 촬영 시간 설정 복원, Idle 복귀와 격리 세션 종료를 확인했다.
- [구도 조정 전 훈련 표적](evidence/raon-light-draw/Training.mp4)과 [기록](evidence/raon-light-draw/Training.txt)에서 두 차례 피해 확인 후 잔상과 카메라를 조정하고 파편을 추가했다. 라온 장착 목록 7번째 항목 Player.Raon.Iai를 조회했다. 실기 조작, 효과음 실시간 믹스, 일반 스킬 편성 후 발동은 미검증이다. Player·Addressables 빌드는 실행하지 않았다.
- 맵 로딩 중 Terrain_1_4 나무 원본과 ID 표 불일치 예외가 발생했다. 월드 데이터는 수정하지 않았다. 영상과 프레임 기록, 제작본을 보존하고 임시 JPG와 분석본 등 약 246MiB를 정리했다.
