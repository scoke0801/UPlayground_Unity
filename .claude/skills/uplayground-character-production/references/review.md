# Unity와 인게임 대조

## Humanoid 제작과 대상 모션 비교

1. 기준 캐릭터와 실제 장비·동작을 정한다. 프로젝트의 플레이어 정의 → AbilitySetSO → 공격의 `AbilityAttackInfo.motionKey` → 실행 MotionSet → AnimationClip을 추적한다. 이동·방어는 실제 상태에서 선택되는 MotionSet을 확인한다. 동명 에셋이 있으면 실행 경로와 클립 GUID·fileID로 식별한다.
2. FBX를 Humanoid로 임포트한다. 표준 본 매핑, T 자세, 좌우 축, 손가락, 발끝, 유효 Avatar와 실효 humanScale을 확인한다. 의상·모발 보조 본은 변형용으로 유지한다. 공용 구동을 캐릭터별로 분기하거나 기존 모션을 수정해 오차를 감추지 않는다.
3. 기준과 대상의 실제 프리팹에 동일한 프로젝트 클립을 적용한다. 장비, 시작점, 입력, 재생 속도, 루트 이동 책임, 카메라를 맞추고 먼저 물리를 끈 상태에서 같은 정규화 시간의 자세를 비교한다. 이후 공용 IK와 물리를 켜고 실제 전환과 원속도 연속 재생을 촬영한다. 이동은 두 주기 이상, 공격은 진입·접촉·회수와 중단 후 복귀를 포함한다.
4. 양쪽의 MotionSet·클립 경로, 입력과 시간, 동일 시점 비교 컷·영상, 최대 오차 프레임을 기록한다. 지지 발 미끄러짐, 무릎 꺾임, 손과 손잡이, 검 끝 궤적과 판정 시점, 의상 관통을 대조한다. 차이가 나면 매핑·기준 자세 → 스케일·바인드 → 소켓·제약 → IK·물리 순으로 원인을 분리하고 같은 모션을 재검사한다. [무기 모션 이식 지침](../../../../Assets/docs/guide/WEAPON_MOTION_RETARGETING_GUIDE.md)을 따른다.

### 검은 매화의 비교 예시

[플레이어 카타나 기술](../../../../Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/AbilitySet_PlayerKatanaAttackData.asset)과 Arin을 기준으로 [대기](../../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Idle.asset)·[달리기](../../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Run.asset)·[질주](../../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Sprint.asset)·[방어](../../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Guard.asset)·[일반 공격](../../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Combo_Attack_1_1_PlayerGrounded.asset)·[강공격](../../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Katana/Katana_Heavy_Attack_1_PlayerGrounded.asset)을 양쪽에 적용한다. [기준 기록](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/Arin02.txt)과 [대상 기록](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/Equal02.txt)은 과거 실행 예시다. 다음 절의 51본·배율·재구축 스크립트는 검은 매화 복원에만 쓴다.

## 재구축과 연결

`ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/README.md`에서 해당 절만 읽는다. 이 폴더의 .blend는 구동 골격 작업본이다. 편집하려는 표면이 실제로 어느 메시에서 오는지 Unity 렌더러부터 역추적한다.

1. 골격을 바꾸는 경우 Inspect.cs.txt → rig.py → Avatar.cs.txt 순으로 확인한다. Arin 관절 중심과 축, Sway 손가락 길이, 고정 자식의 원래 바인드와 축 차이를 보존한다. Humanoid 매핑 51개와 누락 0, 유효 Avatar를 확인한다.
2. Build.cs.txt는 상위 Sway와 전용 FBX에서 프리팹을 다시 저장한다. 수동 변경과 하위 변형의 fileID 참조를 먼저 보존한다. 전용 뒷머리 임포트 후 `arinSize=true`를 확인한다. false는 Tall이다. 루트 약 0.857156, 실효 humanScale 약 0.830318, 검 월드 배율 1, 오른손·가슴 제약 오프셋을 Arin과 대조한다. 루트만 키워 발이나 검을 맞추지 않는다.
3. Unity 재임포트 후 표시 스킨 14개, 본과 바인드 수, 셰이프·재질·탄젠트, 누락 스크립트 0, MagicaCloth 5개, 발소리·장비·글라이더를 확인한다. 부모 비활성 상태와 자식 변형의 `_definition` 재정의를 보존한다. 컴포넌트 수와 매 프레임 실제 실행 수를 분리한다.
4. 플레이어 14는 `Assets/10.Datas/Party/PlayerCharacterCatalog.asset` → `Player/Definition/BlackPlum` → `Player/Model/BlackPlum` → 전용 변형 순으로 확인한다. Arin 카타나 AbilitySet과 성장 기준을 공유하고 별도 성장·스킬 트리와 `BlackPlum.` 노드 ID를 유지한다. 게이지는 Arin 임시 공유다. 기존 스폰·새 게임 선택지를 임의로 바꾸지 않는다.
5. `Assets/04.Images/UI/Portrait/Player_BlackPlum_SmallIcon.png`는 파티와 궁극기, `Player_BlackPlum_Full.png`는 파티 전신이다. 후자는 887×1774 투명 원화 편집본이다. 실제 크기에서 눈과 앞머리 잘림, 투명 가장자리, 전신 비율과 교대 시 잔상을 확인한다.

## 같은 조건으로 검수

- 변경 전후 좌우 순서를 고정하고 카메라 거리·화각·광원·노출·클립 시간·물리 상태를 기록한다. 카타나 대기 0.5초 물리 정지로 정면·사선·측면·후면·정수리와 얼굴·연결부 확대를 남긴다. 물리를 켜고 대기→방어→복귀, 일반·강공격, 달리기→질주→급정지, 좌우 급회전을 연속 촬영한다. 실제 TPS에서 머리와 검 궤적이 읽히는지, 두 번째 반복에서도 흔들림이 가라앉는지 본다.
- 리그 비교는 격리 저장 RiverBasin4km 평지 (2317.4, 36.0073166, 958.8), 단위 회전에서 Arin과 동일 입력으로 진행한다. README의 02(100%), 03(72%), Rear(후면) 입력표와 30fps를 사용한다. Take와 출력 경로를 새로 지정한다. Wear 임시 교체는 비교 실험에만 쓴다. 실제 발급은 격리 새 게임에서 Arin으로 시작해 `unlockCharacter`에 `BlackPlum`을 지정하고 파티 편성→교대→장비·성장 변경→저장·로드 후 각각의 상태를 확인한다.
- 동작 진입과 지지 발을 맞춰 원속도로 본다. 같은 클립의 정규화 시간 차이 0.015 이하 비교는 진단용이다. 양손·검 소켓 거리와 검 축, 양발 최저점의 중앙값과 최악 프레임을 함께 기록한다. 기존 평지 측정은 KCC 기준점 아래 10mm가 0이다. 대기 좌우 −0.04/−0.01mm라도 달리기 진입 −42.11mm와 강공격 −23.96mm가 남았다. 이동 위상·실속도·보폭을 먼저 대조한다.
- 피부·양말·구두, 무릎·치마, 노리개·앞판, 머리·옷은 각각 실제 변형면으로 확인한다. 고정 매듭과 가동부를 구분한다. `sway25/verify_motion.py`는 이전 메시 순서·본·기록 형식에 의존한다. 새 뒷머리와 현행 리그에 맞는지 검사하고 새 베이크를 얻는다. 과거 프레임 표와 구두 높이로 교차를 판정하지 않는다.
- `RearJoin.png`는 물리 정지, `Game.mp4`는 연결부 수정 전이다. 새 촬영에서 벌어짐·계단·깜빡임·관통·발 미끄러짐이 보이면 해당 프레임 앞뒤와 물리 켬/끔을 대조한다. 원인을 고친 뒤 동일 구간과 반대 방향을 재확인한다. 세션 오류와 프레임 누락도 남긴다. 미저장 씬이나 다른 작업으로 Play가 막히면 이유와 위 재현 순서를 남기고 사용자 테스트 대기로 둔다.
