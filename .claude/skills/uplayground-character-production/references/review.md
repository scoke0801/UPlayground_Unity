# Unity와 인게임 대조

## 안구 분리와 시선 검사

플레이어 모델 연결·교체 후 EditMode의 `ActorCameraProximityDitherTests`를 실행한다. 제작 모델 검사에서 생략된 경우 실제 런타임 프리팹이 있는 환경에서 다시 검사한다. 별도 안구를 포함해 전신이 함께 사라지고 복원되어야 한다. 전용 셰이더에는 `_ActorCameraVisibility`와 `_DitherTex`를 선언하고 색상·깊이·법선에 같은 카메라 페이드를 적용한다. Play에서 카메라가 벽에 밀려 얼굴에 접근할 때와 다시 멀어질 때 눈이나 외곽선만 남지 않는지 확인한다.

[분리 안구 제작 지침](eyes.md)에 따라 안구를 하나씩 숨겨 피부에 남은 중복 홍채와 빈틈을 확인한다. Unity에서 머리를 고정한 뒤 중앙·좌우·상하와 전환 중간, 한쪽·양쪽 깜빡임, 웃음·화남과 시선 조합을 정면·사선·측면에서 촬영한다. 안구 돌출, 눈꺼풀 관통, 흰자 누출, 속눈썹 분리, 양안 초점과 피부톤 변경 시 눈 변색을 확인한다. LOD 전환·재임포트 후에도 동일하게 확인한다. 메시 변형 시선과 회전식 안구, 프리뷰와 실제 대화 재생은 구분해 보고한다.

## 얼굴 UV 경계 검사

1. 제작 정본과 실제 플레이용 프리팹에서 얼굴을 그리는 렌더러 → 서브메시 → 재질 → 기본 색상 텍스처(`_MainTex`, `_BaseMap` 등)를 추적한다. 금휘의 `Body` 두 번째 슬롯처럼 이름만으로 판단하기 어려운 경우가 있다.
2. UV 조각이 나뉜 얼굴 기본 색상 맵은 Texture Importer의 **Generate Mip Maps**를 끄고 Apply한다. 기존 GUID를 유지하고 생성기에서 설정을 덮어쓰면 생성 단계도 고친다. 별도 단일 얼굴 그림, 음영 마스크, 머리카락·의상·몸체에는 일괄 적용하지 않는다. 다른 부위와 아틀라스를 공유하면 소비처를 확인하고 필요하면 얼굴용으로 분리한다.
3. 새로 연결하거나 경로를 바꾼 맵은 [검사기](../scripts/check_face_mips.py)의 목록에 반영한다. 저장소 루트에서 아래 명령을 실행한다. 등록 전에는 명령 끝에 실제 이미지 경로를 붙여 해당 파일만 검사할 수 있다. 파일 누락이나 `enableMipMap` 오류를 해결하고 다시 실행한다.

~~~powershell
uv run --no-project python -X utf8 .claude/skills/uplayground-character-production/scripts/check_face_mips.py
~~~

4. 정적 검사 후 Unity에서 재임포트한 실제 연결 텍스처의 `mipmapCount == 1`을 확인한다. [8명 비교](../../../../docs/work-status/evidence/face-seams/party.png)처럼 같은 조명과 각도에서 얼굴 높이 약 100~140px와 근접 컷을 비교한다. 이마·코·볼·턱의 가는 선과 TPS 이동·거리 변화 중 눈과 속눈썹 깜빡임을 따로 기록한다. 선이 남으면 [금휘 비교 기록](../../../../docs/work-status/kingfisher-guard.md#얼굴의-가는-선-검증)을 참고해 원인을 분리한다.

## Tripo 리깅과 필드 검수

신규 휴머노이드의 기본 골격과 웨이트를 잡을 때 사용한다. 기존 플레이용 리그·프리팹·주소는 보존한다. 장비나 몸체가 이미 공용 리그에 맞으면 기존 리그 재사용 비용과 비교한다. 제작 시간은 재조립·보정·검수까지 포함해 측정한다.

1. **입력 준비** — 체형과 관절 주변 면 흐름을 확정한 T 자세 몸체 사본에서 손을 펴고 머리·손·발이 모두 있는지 확인한다. 기존 뼈대와 웨이트를 제거한다. 별도 헤어·의상·장비와 불필요한 재질은 제외한다. 외부 전송이 허용된 입력만 사용한다. Tripo에서 이족(`biped`)과 Unity 골격(`unity`)을 지정하고 원본 결과를 보관한다.
2. **Blender 조립** — 단위·축·원점을 맞추고 관절 중심, 좌우 방향과 본 계층을 대조한다. 웨이트를 전사할 때는 UV 경계에서 정점 수가 달라질 수 있으므로 위치 오차와 잘못 연결된 정점을 확인한다. 의상·머리카락의 보조 본, 물리와 무기 소켓을 다시 연결한다.
3. **변형 검사** — 다리를 벌리고 교차할 때 반대쪽 종아리 본이 정점을 끌어가는지 확인한다. 잘못된 영향만 제거하거나 같은 쪽에 합치고 정규화한다. 손은 빈손·파지·해제 순으로 확인한다. 손 모양을 고정하는 보정은 장비 전용 사본에만 적용하고 맨손의 손가락 변형을 보존한다.
4. **공용 모션 비교** — [Humanoid 검사](#humanoid-제작과-대상-모션-비교)를 거쳐 기준·자동 리깅 원본·보정본을 같은 시점과 구도에서 비교한다. 변형이 남은 프레임과 보정 전후 확대 컷을 남긴다. 본 매핑이 유효해도 파지·접지·공격 판정은 각각 검증한다.
5. **격리 플레이** — [플레이 검증 절차](../../uplayground-playtest/SKILL.md#격리-play)로 실제 출전 모델과 장비를 확인한다. 발 IK와 물리를 켜고 출발 첫걸음, 걷기 두 주기 이상, 질주·급회전·정지, 방어, 공격·회수와 중단 복귀를 TPS 시점에서 비교한다. [발 접지 지침](../../uplayground-locomotion/SKILL.md)에 따라 지지 구간의 발끝 수평 변위와 신발 밑창의 지면 침투를 따로 측정한다. 출발과 정상 보행을 분리하고 프레임률·경사·카메라 거리 차이도 기록한다.
6. **채택 판단** — 무기별 필수 판정 그룹(예: `MainWeapon`)의 등록, 타격 시점 활성화, 적 접촉·피해를 확인한다. 누락 시 기준 모델과 정상 출전 경로에서도 재현되는지 대조한다. 임시 등록으로 확인한 범위와 미수행 항목을 구분한다. 기존보다 접지·파지가 나빠졌거나 판정이 중단되면 플레이용 교체를 보류하고 원인과 남은 검증을 기록한다.

[금휘 사례](../../../../docs/work-status/kingfisher-guard.md#tripo-리깅-비교)에서 자동 리깅의 종아리 늘어짐과 손가락 벌어짐은 보정 후 사라졌다. [필드 비교](../../../../docs/work-status/kingfisher-guard.md#필드-비교)에서는 보정본의 발 침투가 더 깊었고 두 모델 모두 공격 판정이 중단됐다. 금휘의 정점 범위와 측정값은 다른 체형의 보정값이나 합격선으로 쓰지 않는다.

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
4. 플레이어 14는 `Assets/10.Datas/Party/PlayerCharacterCatalog.asset` → `Player/Definition/Mukhwa` → `Player/Model/Mukhwa` → 전용 변형 순으로 확인한다. Arin 카타나 AbilitySet과 성장 기준을 공유하고 별도 성장·스킬 트리와 `BlackPlum.` 노드 ID를 유지한다. 게이지는 Arin 임시 공유다. 기존 스폰·새 게임 선택지를 임의로 바꾸지 않는다.
5. `Assets/04.Images/UI/Portrait/Player_Mukhwa_SmallIcon.png`는 파티와 궁극기, `Player_Mukhwa_Full.png`는 파티 전신이다. 후자는 887×1774 투명 원화 편집본이다. 실제 크기에서 눈과 앞머리 잘림, 투명 가장자리, 전신 비율과 교대 시 잔상을 확인한다.

## 같은 조건으로 검수

- 변경 전후 좌우 순서를 고정하고 카메라 거리·화각·광원·노출·클립 시간·물리 상태를 기록한다. 카타나 대기 0.5초 물리 정지로 정면·사선·측면·후면·정수리와 얼굴·연결부 확대를 남긴다. 물리를 켜고 대기→방어→복귀, 일반·강공격, 달리기→질주→급정지, 좌우 급회전을 연속 촬영한다. 실제 TPS에서 머리와 검 궤적이 읽히는지, 두 번째 반복에서도 흔들림이 가라앉는지 본다.
- 리그 비교는 격리 저장 RiverBasin4km 평지 (2317.4, 36.0073166, 958.8), 단위 회전에서 Arin과 동일 입력으로 진행한다. README의 02(100%), 03(72%), Rear(후면) 입력표와 30fps를 사용한다. Take와 출력 경로를 새로 지정한다. Wear 임시 교체는 비교 실험에만 쓴다. 실제 발급은 격리 새 게임에서 Arin으로 시작해 `unlockCharacter`에 `Mukhwa`을 지정하고 파티 편성→교대→장비·성장 변경→저장·로드 후 각각의 상태를 확인한다.
- 동작 진입과 지지 발을 맞춰 원속도로 본다. 같은 클립의 정규화 시간 차이 0.015 이하 비교는 진단용이다. 양손·검 소켓 거리와 검 축, 양발 최저점의 중앙값과 최악 프레임을 함께 기록한다. 기존 평지 측정은 KCC 기준점 아래 10mm가 0이다. 대기 좌우 −0.04/−0.01mm라도 달리기 진입 −42.11mm와 강공격 −23.96mm가 남았다. 이동 위상·실속도·보폭을 먼저 대조한다.
- 피부·양말·구두, 무릎·치마, 노리개·앞판, 머리·옷은 각각 실제 변형면으로 확인한다. 고정 매듭과 가동부를 구분한다. `sway25/verify_motion.py`는 이전 메시 순서·본·기록 형식에 의존한다. 새 뒷머리와 현행 리그에 맞는지 검사하고 새 베이크를 얻는다. 과거 프레임 표와 구두 높이로 교차를 판정하지 않는다.
- `RearJoin.png`는 물리 정지, `Game.mp4`는 연결부 수정 전이다. 새 촬영에서 벌어짐·계단·깜빡임·관통·발 미끄러짐이 보이면 해당 프레임 앞뒤와 물리 켬/끔을 대조한다. 원인을 고친 뒤 동일 구간과 반대 방향을 재확인한다. 세션 오류와 프레임 누락도 남긴다. 미저장 씬이나 다른 작업으로 Play가 막히면 이유와 위 재현 순서를 남기고 사용자 테스트 대기로 둔다.
