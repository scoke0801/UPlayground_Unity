# 궁극기 모션 캐릭터별 재검증·재제작

2026-11-25 사용자 승인으로 시작. [설계 정본](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md) · [이전 제작 이력](MOTION_PRODUCTION.md) · [전투 위키](../../wiki/combat.md).

## 봄 지팡이 · 만화 해방

### 현재 상태

2026-12-30 사용자 승인. [Staff_FinalArt](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Staff_FinalArt.asset)의 3.50~4.82초 구간은 0.61배속이다. 첫 타격에서 마지막 타격까지 2.13초가 걸렸고 기존 8타와 반경 8m의 공격 범위를 유지했다. [전용 카메라](../../../Assets/10.Datas/Combat/WeaponPresentation/CameraSnapshots/CameraSnapshot_Bom_Beam.asset)와 빔 효과는 [편집기 저작 코드](../../../Assets/02.Scripts/Editor/CombatVfx/CombatVfxAuthoring.Beam.cs)를 통해 `CombatVfxAuthoring.ApplyStaffBeam()`으로 다시 생성할 수 있다.

## 화린 양날도끼

[천지붕괴 실전](../evidence/hwarin-solar/Hwarin-VFX-Gameplay.mp4) · [이전·현재 비교](../evidence/hwarin-solar/Hwarin-VFX-Compare.mp4) · [이전 투척 0.5배속](../evidence/hwarin-solar/Hwarin-Dual-Slow.mp4) · [HP와 날 위치](../evidence/hwarin-solar/Hwarin-VFX-Gameplay.txt) · [효과를 끈 측면](../evidence/hwarin-solar/Hwarin-Dual-Side.mp4) · [현재 에셋·효과 저작·계측](../evidence/hwarin-solar/Solar-VFX.zip) · [이전 모션 저작](../evidence/hwarin-solar/Solar-Dual.zip)

### 화염 효과

[Riot 전투 가독성](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/)의 중요도 구분과 [80 Level 화염 연출](https://80.lv/articles/using-unreal-engine-to-make-an-anime-inspired-stylized-fire-beam-vfx)의 소멸 시차를 참고했다. 외부 에셋 도입 없이 기존 프로젝트 재질을 사용했다. SolarKindle은 지연과 반경이 다른 세 갈래 불길에 짧은 궤적을 붙였다. SolarMeteor는 날에 붙은 불꽃과 공중에 남는 잔불을 구분했다. SolarImpact는 폭심에서 바깥으로 불기둥이 퍼지고 회수 전에 지면 문양이 옅어진다. 릴리와 공유하던 Firebird_Rupture는 보존했다. 이전 양손 투척판과 비교해 모션·카메라 해시가 같고 MotionSet은 28번 효과의 프리팹 참조만 달라졌다.

[연출 설계](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md)에 따라 Hwarin_SolarFall 클립과 MotionSet, 카메라, SolarKindle과 투척 전용 SolarMeteor을 수정했다. 기존 상승 동작과 RPG Animations Pack의 Item_Throw_1, Bow_Skill_2, Block_B_Hit_1 표본을 Blender에서 합성하고 Unity에서 손과 발을 보정했다. 구매 원본은 유지했다. 스크립트는 이전 Solar-Throw.zip의 original.txt·edit.txt와 구매 FBX 근육 곡선을 사용한 작업 기록이다.

| 클립 프레임 | 동작과 판정 |
|---|---|
| 34~88 | 자루 끝을 찍으며 첫 타. 각각 반경과 속도가 다른 세 줄의 불길이 아래에서부터 자루를 감아 날까지 올라간다. 얼굴과 자루를 잡은 카메라가 불길을 따라 위로 움직인다. |
| 111~135 | 날의 이동 거리에 맞춰 가속한다. 측면 표본에서 날 끝 평균 속도는 가슴 앞 114~120 약 6.3m/s, 낮은 궤도 128~132 약 13m/s다. 올려치며 두 번째 타격. |
| 135~165 | 도약하며 오른손 옆에서 도끼를 두 바퀴 돌린다. 155부터 양손으로 자루를 약 14cm 간격으로 잡고 머리 위에서 당긴 뒤 165에 두 팔로 던진다. Unity 포즈 표본에서 왼손 중지 기준점과 자루 축 사이 최대 거리는 약 1cm였다. |
| 165~192 | 도끼날이 회전하며 21프레임 동안 불씨를 흩뿌린다. 투척 직후 몸이 뒤로 밀려 공중에서 돌며 [공격 이동](../../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_AttackExcursion.cs)으로 1.85m 물러나 착지한다. 186에 도끼가 시전 지점 앞 1.98m에 꽂혀 마지막 피해를 준다. |
| 193~222 | 204에 자루를 잡고 상체로 반동을 받는다. 회수 피해는 없고 214부터 기존 취소 창을 유지한다. |

MotionSetValidation.Collect 지적 0건. RiverBasin4km 격리 세션에서 화린 해금·단독 편성·게이지 충전 후 2m 앞 훈련 표적에 가상 패드 SkillUltimate를 사용했다. 무음 원속도 30fps 실전 272프레임과 오프라인 측면 223프레임을 기록했다. 실전 영상 0부터 세어 4에 시전, 39·140·190에 HP 873.4379 → 788.459 → 705.7896 → 610.4636, 226에 Idle. 영상 169에 투척하고 170부터 후퇴했다. 174까지 약 0.75m 후퇴했다. 루트 Z는 958.80에서 956.95로 변했다. 마지막 피해 시 날 끝은 액터 기준 (0.020, −0.032, 3.830)m였다.

세 프리팹 재로드 후 스크립트·재질·셰이더·루프 설정 검사 통과. 같은 표적에 후퇴한 위치에서 재시전해 착탄 1회 명중과 이전 불길·잔상 소멸을 확인했다. 비교 영상은 왼쪽이 이전, 오른쪽이 현재이며 하늘과 광량은 다르다. 세션에 그래픽 링 버퍼 부족 경고가 있었다. 효과별 GPU 비용은 미측정이다. 사용자 테스트는 같은 맵에서 궁극기 게이지를 채우고 표적 전방 2m에서 시전해 불길이 얼굴과 손을 가리지 않는지, 착탄 뒤 회수할 때 날이 보이는지 확인한다. 재시전 시 이전 위치에 잔상이 이어지면 실패다.

벽으로 후퇴가 막히면 액터 기준 착탄점이 밀릴 수 있다. 도끼 자체의 벽 충돌과 비탈 추적은 없다. 벽·비탈·중단 복구·무게감·의상 가림은 사용자 테스트 대기. 로딩 중 Terrain_1_4 나무 원본과 ID 표 불일치 오류 1건. Player·Addressables 빌드는 미수행.

[이전 한 손 투척](../evidence/hwarin-solar/Hwarin-Sky-Gameplay.mp4) · [이전 지상 투척](../evidence/hwarin-solar/Hwarin-Mocap-Gameplay.mp4) · [이전 저작 자료](../evidence/hwarin-solar/Solar-Mocap.zip)

### 첫 투척 시안과 이전 자료

[첫 투척 시안](../evidence/hwarin-solar/Hwarin-Throw-Preview.mp4) · [이전 표본](../evidence/hwarin-solar/Solar-Throw.zip). 아래 기록은 현행 검증에서 제외한다.

### 투척 적용 전 내려찍기 버전

[클로즈업과 올려치기 비교](../evidence/hwarin-solar/Hwarin-FlameLift.mp4)는 왼쪽이 수정 전, 오른쪽이 수정 후다. 클로즈업은 0.5배속, 올려치기는 0.25배속이다. 기존 1.7초의 날 끝 섬광을 [자루 불꽃](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Hwarin_SolarKindle.prefab)으로 교체했다. Cartoon FX Remaster의 CFXR Fire에서 불꽃과 불씨만 파생해 1.60~3.03초에 DoubleAxe를 따라간다. 공중 섬광은 유지했다.

RiverBasin4km에서 화린이 양날도끼를 들고 훈련 표적 약 2m 앞에서 궁극기를 쓴다. 얼굴을 가리지 않고 불꽃이 자루에서 솟는지, 낮은 수평 베기에서 무릎을 펴고 날을 세워 뛰어오를 때 손이 튀거나 도끼가 멈추지 않는지 확인한다. 30·60fps 적중과 30fps 헛스윙을 촬영했고 대기 복귀 후 자루 불꽃은 0개였다. 강제 중단 시 잔류와 GPU 부하, 장시간 플레이 및 동작의 자연스러움은 사용자 테스트 대기.

[인게임 60fps](../evidence/hwarin-solar/Hwarin-SolarFall60.mp4) · [흔들림 비교 0.25배속](../evidence/hwarin-solar/Hwarin-Stability.mp4)에서 왼쪽은 수정 전, 오른쪽은 수정 후다. 비교본은 공격 시작을 기준으로 88~219프레임을 4배 길게 재생한다. 영상 보간은 하지 않았다.

[파지 처리](../../../Assets/02.Scripts/GameActor/Component/Player/PlayerEquipment.GripOffsets.cs)는 손이 단독으로 무기를 제어할 때 본 평가 후 받은 파지 표본을 즉시 적용한다. 회전 베기와 복귀 구간의 팔 곡선도 다듬었다. [이전 기록](../evidence/hwarin-solar/Hwarin-BeforeSync.txt)과 30fps 적중 기록에서 공격 시작을 0으로 두고 캐릭터 기준 도끼날 위치를 비교했다. 108~136프레임은 한 프레임 이동 벡터의 연속 차이 최댓값이 38.1cm에서 17.3cm로 줄었다. 프레임 간 최대 이동은 공중 156~175에서 11→5.8cm, 복귀 196~207에서 49.7→8.6cm다. 별도 [60fps 기록](../evidence/hwarin-solar/Hwarin-SolarFall60.txt)은 483프레임 중 81·283·384에 적중하고 455에 대기로 돌아왔다. 체공 뒤 가속하는 내려찍기는 30fps에서 최대 한 프레임에 1.83m를 이동한다.

[착지 후면 0.5배속](../evidence/hwarin-solar/Hwarin-Rear.mp4)은 앞선 파지 검증 세션에서 고정 카메라로 별도 촬영한 [기록](../evidence/hwarin-solar/Hwarin-Rear.txt)의 198~252번이다. 겉옷 입자 반경을 0.043m로 넓히고 월드 관성과 각도 복원 강도를 각각 0.24와 0.56으로 맞춰 일어설 때 안쪽 치마가 겉옷을 뚫는 현상을 줄였다. 프리팹에 저장한 값을 다시 로드해 확인했다. 파티 교체 직후와 촬영 후 Editor 오류 누계는 1건으로 같았다. 콘솔에는 Terrain_1_4 나무 원본 불일치가 표시됐다.

[회전 베기·착지 비교 0.5배속](../evidence/hwarin-solar/Hwarin-Finish.mp4)는 왼쪽이 수정 전, 오른쪽이 수정 후다. 101~130프레임은 도끼날의 양 끝을 수평으로 맞췄다. 정점 이후 양손 파지 목표 간격을 13cm에서 19cm로 넓혔다. 착지 후 골반이 급하게 틀어지지 않게 복귀를 앞당겼다. 화린 모델의 치마·겉옷 관성을 줄이고 골반과 양쪽 허벅지 충돌 범위를 넓혔다.

[도입부 0.5배속 비교](../evidence/hwarin-solar/Hwarin-Opening.mp4)는 왼쪽이 수정 전, 오른쪽이 수정 후다. [수정 전 기록](../evidence/hwarin-solar/Hwarin-Before.txt)과 적중 기록에서 공격 진입 직후 30프레임 동안 캐릭터 기준 도끼날의 최대 프레임 간 이동은 0.68m에서 0.17m로 줄었다. 지면을 짚을 때 오른손을 약 30cm 높여 팔뚝과 자루가 겹치던 자세를 폈다.

화린 기본 모델에서 의상 안쪽의 상완·전완·허리·허벅지 피부를 조절했다. 허벅지는 웅크릴 때 벨트 아래가 비지 않도록 hide_upperleg1을 10으로 두었다. 모든 동작에 적용되며 동작별 옷자락과 다른 시점의 관통 여부는 사용자 테스트 대기.

[팔 동작 확대 0.5배속](../evidence/hwarin-solar/Hwarin-Joints.mp4)은 적중 영상 중앙을 잘라 원본 프레임을 초당 15장씩 보여 준다. 공중 섬광은 도끼 끝에서 함께 움직인다.

[궁극기 적중](../evidence/hwarin-solar/Hwarin-SolarFall.mp4) · [헛스윙](../evidence/hwarin-solar/Hwarin-Miss.mp4) · [일반 스킬](../evidence/hwarin-solar/Hwarin-Inferno.mp4)

[Blender 카메라](../evidence/hwarin-solar/Hwarin-Camera.mp4) · [Blender 측면](../evidence/hwarin-solar/Hwarin-Side.mp4) · [작업본과 Git 제외 에셋](../evidence/hwarin-solar/Solar-source.zip) · [설계](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#화린-회전-fx)

화린의 [무기 매핑](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Hwarin_WeaponMotions.asset)에서 `DoubleAxe.Ultimate`는 [천지붕괴](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Hwarin_SolarFall.asset), `Hwarin.Inferno`는 이전 회전 궁극기를 쓴다. [불꽃 회오리](../../../Assets/10.Datas/Ability/Player/GA_Hwarin_Inferno.asset)는 기본 해금, 기존 편성 유지. 일반 강공 기술 Crush의 게이지 20%와 기존 재사용 12초를 적용했다. 별도 회전기 DoubleAxe.Ability는 유지했다.

전달 영상 15~21초를 기준으로 Honoka.fbx와 axe1_2h.fbx를 애니메이션 없이 불러와 새 동작을 만들었다. Blender 두 편은 Unity 클립을 역으로 샘플링한 무음 영상이며 실제 게임의 옷감·카메라·손 보정은 다를 수 있다. 30fps에서 [카메라](../../../Assets/10.Datas/Camera/SnapShot/Hwarin_SolarFall.asset)와 Firebird 효과 및 [도끼 궤적](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Hwarin_SolarTrail.prefab)를 맞췄다.

| 프레임 | 초 | 동작·연출 | 기본 피해 |
|---|---|---|---|
| 0~30 | 0~1.00 | 대기 자세에서 8프레임 동안 자루에 왼손을 붙이고 양손으로 들어 올린다 | 없음 |
| 34 | 1.13 | 오른손 역수로 자루 끝을 발앞에 수직으로 찍고 발밑에 충격을 준다 | 60.6 |
| 46~99 | 1.53~3.30 | 도끼 자루에 불꽃이 일며 얼굴을 보여 주고 86~98프레임에 오른손 안에서 도끼를 돌려 잡는다 | 없음 |
| 100~134 | 3.33~4.47 | 골반을 낮추고 몸통에 이어 수평으로 날을 휘두른다. 128프레임에서 낮게 버티고 무릎과 골반을 펴며 날을 세운다 | 없음 |
| 135 | 4.50 | 도약 직전 올려치기 | 60.6 |
| 141~185 | 4.70~6.17 | [불씨와 섬광](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Hwarin_SolarFocus.prefab)을 날 끝에 모으면서 정점 체공을 0.8초 늘린다 | 없음 |
| 186 | 6.20 | 공중에서 전방으로 0.43m 이동해 머리 뒤로 넘긴 도끼를 양손 간격을 벌려 내리찍는다. 착지 충격을 측면에서 보여 준다 | 80.8 |
| 214~222 | 7.13~7.40 | 시점과 조작 복귀 | 없음 |

이전 회전 5×24.24와 강타 80.8을 합친 기본 피해 202를 유지했다. 도끼 휘두르는 소리 3회에 첫 타격음과 착지 폭발음을 더했다. 첫 버전에서 흑골렘이 시전을 끊어 카메라 이벤트와 같은 구간에 무적을 적용했다. 불꽃 회오리는 이전 클립·판정 6회를 유지하고 얼굴 컷을 뺐다.

- 손목을 기준으로 양손 위치와 팔꿈치가 몸 밖을 향하는 방향을 함께 보정한다. 30fps 기준 파지 자세 223개를 손 로컬 좌표에 저장했다. 클립에서 전완과 손목에서 중지 뿌리로 가는 방향의 각도는 오른쪽 최대 32도, 왼쪽 최대 23도다. 8~46 및 99~222프레임에 왼손 중심과 자루 축의 최대 거리는 약 4.7cm다. 186프레임의 도끼날 기준점은 전방 1.97m다.
- RiverBasin4km 격리 세션에서 화린을 해금해 단독 편성했다. 훈련 표적 소환·위치 조정·게이지 충전 후 가상 패드로 실행했다. 1280×720, 30fps, 캡처 상하 방향 보정, 배속 변경 없음. 궁극기 두 영상은 이벤트에 지정한 원음 5개를 후시녹음했고 일반기는 무음이다.
- [적중 248프레임](../evidence/hwarin-solar/Hwarin-SolarFall.txt)에서 12에 공격 시작, 47·148·198에 HP 873.4379 → 799.3819 → 713.5179 → 628.8719, 234에 대기 복귀. [헛스윙 248프레임](../evidence/hwarin-solar/Hwarin-Miss.txt)에서 HP 61.01506 유지. [일반기 234프레임](../evidence/hwarin-solar/Hwarin-Inferno.txt)에서 게이지 100 → 80, 여섯 차례 피해, 162에 대기 복귀. 각 기록 열은 영상 번호(1부터), 엔진 프레임, 시간, 게이지, 상태, 표적 ID·HP, 골반·날 위치, 왼손 중지 근위 관절과 축의 거리, 표적 위치, 화각이다. 궁극기 두 편은 자루 끝, 양날을 잇는 축, 오른손 새끼손가락에서 검지로 향하는 벡터와 자루 방향의 내적을 덧붙였다.
- 성장 트리 검사 지적 0건, 최종 모션 참조 29건 및 시간 범위 검사 통과. WeaponGripOffsetTests의 10개 사례를 Editor에서 직접 호출해 통과했다. Test Runner 결과는 별도로 확인하지 못했다. 성문 벽 바로 옆에서 카메라가 가려졌다. 충돌 보정을 켜면 지면 아래가 노출돼 기존 설정을 유지했다. 협소한 곳의 구도와 손맛은 사용자 테스트 대기. Player·Addressables 빌드 미수행.
- 중간 캡처와 반복본은 정리하고 최종 영상과 프레임 기록, Blender 저작 스크립트·베이크 도구·Git 제외 에셋 및 메타만 근거로 보관한다.

## 리안 채찍 개화

[인게임 원본](../evidence/lian-tempest/Lian-Counter.mp4) · [⅓배속 이동과 카메라 높이](../evidence/lian-tempest/Lian-Counter-Flow.mp4) · [효과음 합성본](../evidence/lian-tempest/Lian-Counter-SFX.mp4) · [프레임 기록](../evidence/lian-tempest/Lian-Counter.txt)

- **돌진 종점 추적과 복귀 횡타 적용. 사용자 테스트 대기.** [카메라](../../../Assets/10.Datas/Combat/WeaponPresentation/CameraSnapshots/CameraSnapshot_Ultimate_Whip.asset)는 돌진하는 쪽에서 리안을 따라가며 끝 자세를 잡는다. 14프레임이던 소실은 4프레임으로 줄이고 그 자리에 잔상을 남긴다. 돌아오며 적을 베는 순간 [교차 효과](../../../Assets/03.Prefabs/Effects/Signature/EmberVault/Eclipse_Cross.prefab)와 타격을 맞추고 착지 후 채찍을 내려친다. 전체 화면의 흰 섬광은 없다.
- [궁극기](../../../Assets/10.Datas/Ability/Migrated/PlayerWhipAttackData/GA_PlayerWhipAttackData_Ultimate.asset)와 [전용 페이로드](../../../Assets/10.Datas/Ability/Player/Signature/Payload_Whip_Signature.asset)에서 두 번째 타격을 왕복으로 나눴다. 기본 피해 합 257, 경직 피해 합 237, 파괴 피해 합 157 유지. 개별 피해 보정과 적중 횟수에 반응하는 효과는 달라질 수 있다.
- [몸 제작](../../../Tools/UltimateRedesign/LianRecoil.py) · [작업본](../../../ArtSource/Animation/UltimateRedesign/Lian/LianRecoil.blend) · [FBX](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_Recoil.fbx) · [메타](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_Recoil.fbx.meta) · [채찍 베이크](../../../Tools/UltimateRedesign/BakeLianRecoil.cs.txt) · [체인](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_RecoilChain.anim) · [메타](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_RecoilChain.anim.meta). 바인드 자세에서 만든 키를 다시 편집했다.
- [공격 왕복 이벤트](../../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_AttackExcursion.cs)와 [공격 상태](../../../Assets/02.Scripts/GameActor/State/Player/PlayerAttackState.cs)가 [리안 타임라인](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Lian_Ultimate.asset)의 거리 곡선을 읽는다. KCC가 지형과 충돌을 처리한다. 고정 거리를 뺄 때 생기는 초과 복귀를 막기 위해 매번 시작점 기준 목표 위치와 실제 위치의 수평 차이를 계산한다. 상태를 벗어나면 이동을 종료한다.
- [화면 셰이더](../../../Assets/06.Shaders/Camera/PetalRush.shader) · [속도선](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_RecoilFlash.prefab) · [회오리](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_RecoilSpiral.prefab) · [돌진 타격](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_RecoilSurge.prefab) · [개화](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_RecoilBloom.prefab). 앞 버전의 잎과 발광 재질을 사용했다. 잔상이 궤적 렌더러의 MeshFilter를 찾으며 예외를 낸 문제는 [메시 렌더러만 복제](../../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_Afterimage.cs)하도록 수정했다.
- 돌진 7.54m, 진행각 왼쪽 10.4도. 전진과 귀환은 서로 반대 방향으로 회전한다. 발이 뜨는 높이는 클립에서, 평면 이동은 KCC에서 처리한다. 전방 4.5m 표적 기준 연출로, 적을 자동 추적해 이동 거리를 바꾸지는 않는다.
- [파티클 이벤트](../../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_Particle.cs)의 비부착 옵션으로 현재 공격이 맞힌 대상 위치에 효과를 띄운다. 대상이 없으면 지정 오프셋을 쓴다. 3타는 출발점으로 돌아와 한 박자 뒤 채찍 끝이 위에서 떨어질 때 발생한다.
- 격리 세션에서 리안 해금·교체와 훈련 표적 소환 후 30fps 연속 촬영. 65~72프레임 머리가 화면 중앙 부근에 있고 73~76프레임 잔상이 이어진다. 18·56·85·106프레임에 표적 체력이 감소했다. 복귀 횡타 때 810.55에서 782.76으로 감소했다. 전방 변위 최대 7.42m, 94프레임 원점 도착, 126프레임 Idle. 기존 Terrain_1_4 나무 ID 불일치 오류 1건.
- 효과음 합성본은 녹화 후 소리를 배치했다. Player·Addressables 빌드와 전체 EditMode 검사는 하지 않았다.
- 근접 촬영 시 지면 아래로 내려가는 문제로 연출 카메라 충돌 보정을 껐다. 벽 앞 가림, 낭떠러지, 강제 중단, 실제 소리와 조작감은 사용자 테스트 대기. 강제 중단 시 그 자리에서 이동이 끝난다.

### 이전 횡타안 (교체됨)

[수정본 효과음 합성](../evidence/lian-tempest/Lian-Thorn-SFX.mp4) · [인게임 원속도](../evidence/lian-tempest/Lian-Thorn.mp4) · [적중 기록](../evidence/lian-tempest/Lian-Thorn.txt) · [헛스윙](../evidence/lian-tempest/Lian-Thorn-Miss.mp4) · [헛스윙 기록](../evidence/lian-tempest/Lian-Thorn-Miss.txt)

- **이전 안.** 첫 버전의 제자리 회전 도약과 길게 치켜든 팔을 제거했다. 제공 영상 02:07~02:11의 첫 휘두르기 → 낮은 자세 → 표적 급접근 → 재등장과 횡타 → 왼팔을 뻗고 개화 순으로 다시 키를 잡았다. 소실은 카메라가 캐릭터 옆으로 전진해 구현했다. 원본의 카드와 흑백 전환은 재현하지 않았고 리안의 자연 속성에 맞춰 잎과 빛을 사용했다.
- [블렌더 작업본](../../../ArtSource/Animation/UltimateRedesign/Lian/LianThorn.blend) · [키 제작](../../../Tools/UltimateRedesign/LianThorn.py) · [몸](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_Thorn.fbx) · [메타](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_Thorn.fbx.meta) · [채찍 생성](../../../Tools/UltimateRedesign/BakeLianThorn.cs.txt) · [체인](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_ThornChain.anim) · [메타](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_ThornChain.anim.meta). 바인드 자세만 가져왔다. Blender 재임포트 127프레임 골반·오른손·양발 오차 0.002mm 미만. Unity 휴머노이드 30fps 4.2초 확인.
- [몸 타임라인](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Lian_Ultimate.asset) · [무기 타임라인](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Lian_Weapon_Ultimate.asset) · [12개 카메라 구간](../../../Assets/10.Datas/Combat/WeaponPresentation/CameraSnapshots/CameraSnapshot_Ultimate_Whip.asset) · [회오리](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_ThornSpiral.prefab). 기존 잎·빛 재질을 사용했다. 채찍 끝 지연을 최대 5.2프레임으로 늘리고 접촉 때 팽팽하게 폈다. 피해 계수는 유지했다.
- RiverBasin4km 격리 세션, 단독 편성·게이지·방향 설정, 4.4m 훈련용 표적, SkillUltimate 입력. 적중 기록 31~192, 헛스윙 16~177을 30fps 무편속으로 상하 반전 보정했다. 두 원본은 무음이며 별도 합성본은 이벤트에 연결된 효과음 5회를 덧입혔다. 세 영상 전체 디코드와 프레임 연속성 확인. HP 변화로 대조했으며 직접 피해 콜백은 수집하지 않았다.

| 원본 | 클립 프레임 | 동작과 효과 | 촬영 기록 |
|---|---|---|---|
| 02:07~08 | 0~30 | 뒷발에 체중을 싣고 앞발을 내딛어 횡타, 손을 넘겨 반동 흡수 | 62번 HP 873.44 → 803.61, 골반 높이 15~20f 약 0.70 → 0.55m |
| 02:08~09.5 | 31~75 | 낮게 숙인 뒤 카메라 전진, 표적을 감싸는 회오리 | 96번 HP 803.61 → 735.32 |
| 02:09.5~11 | 76~120 | 뒤로 당겨 97f 횡타, 왼팔을 뻗고 105f 수직 섬광 | 141번 HP 735.32 → 619.57, 170번 Idle |

- 촬영 뒤 마지막 판정을 3.20초에서 3.22초로 늦추고 시점을 캐릭터 뒤로 복귀시키도록 변경했다. 재촬영 중 다른 작업이 캐릭터를 교체해 해당 테이크는 제외했다. 두 조정의 최종 재검증과 벽 근처 시야, 사운드, 무게감은 사용자 테스트 대기. 초기 FBX의 리그 이름을 바로잡아 Avatar 유효성을 확인했다. 세션 로그에 지형 ID 불일치와 플레이 중 테스트 오류가 있었고 궁극기 입력 중 추가 오류는 없었다. 전체 검사는 아래 초안 기준이며 이번 수정 후 미수행했다.

### 초안 기록 (교체됨)



[적중 영상](../evidence/lian-tempest/Lian-Tempest.mp4) · [적중 기록](../evidence/lian-tempest/Lian-Tempest.txt) · [헛스윙 영상](../evidence/lian-tempest/Lian-Miss.mp4) · [헛스윙 기록](../evidence/lian-tempest/Lian-Miss.txt)

- **초안 폐기.** 사용자가 지정한 Umi × Mobius 트레일러 02:07~02:11의 횡회전·지면 폭발·수직 섬광을 리안의 자연 속성으로 변형했다. 원본의 소실과 장면 전환 구간은 낮은 회전 도약으로 이어 캐릭터와 표적이 계속 보이게 했다. 30fps 0~126프레임, 4.2초. 원본 영상이나 기존 궁극기 동작을 클립에 넣지 않았다.
- [작업본](../../../ArtSource/Animation/UltimateRedesign/Lian/LianTempest.blend)을 보존했다. FBX를 Blender에 다시 불러와 127개 프레임에서 골반·오른손·오른발 위치를 대조했다. 최대 오차는 0.006mm 미만이다.
- [Blender 키 제작](../../../Tools/UltimateRedesign/LianTempest.py)은 Lian_RestBind의 자세만 사용한다. [몸 FBX](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_Tempest.fbx)와 [메타](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_Tempest.fbx.meta)는 기존 리그의 휴머노이드 매핑만 공유한다. [채찍 베이크](../../../Tools/UltimateRedesign/BakeLianTempest.cs.txt)는 PlayerModel_Lian의 손 제약과 Sword_Blade01~11을 사용한다. [채찍 클립](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_TempestChain.anim) · [메타](../../../Assets/07.Animations/Player/UltimateRedesign/Lian_TempestChain.anim.meta)
- Whip.Ultimate → [리안 몸](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Lian_Ultimate.asset) · [채찍](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Lian_Weapon_Ultimate.asset) · [카메라](../../../Assets/10.Datas/Combat/WeaponPresentation/CameraSnapshots/CameraSnapshot_Ultimate_Whip.asset). Lian_WhipTrace와 SeolA_DiveImpact를 복제해 [잔상](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_TempestTrace.prefab), [회전 개화](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_TempestSurge.prefab), [수직 잎맥](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Lian_TempestBloom.prefab)을 제작했다. 원본 유지. 관련 에셋과 메타 중 일부는 저장소에서 추적하지 않는다.
- 격리 RiverBasin4km, 리안 단독 편성 및 게이지 충전, 훈련용 표적 4.6m 스폰 후 SkillUltimate 입력. 촬영은 1280×720 30fps, 무음, 상하 방향 보정 및 앞뒤 대기 구간 정리만 했다. 적중은 기록 47~208, 헛스윙은 23~184. 연속 프레임과 MP4 전체 디코드, 이벤트 19개 시간 및 이펙트 참조 확인. 별도 피해 이벤트 콜백은 미수집했다.

| 참조 구간 | 클립 프레임 | 연출·효과음 | 적중 기록 번호와 채찍 끝 전방 거리 | 표적 HP |
|---|---|---|---|---|
| 02:07~08 | 0~32 | 뒤로 감아 가로치기, 14f Heavy, 17f 판정, 18f 개화 | 78 · 5.50m | 873.44 → 813.04 |
| 02:08~09.5 | 33~74 | 낮은 시점에서 원회전, 46f Light, 50f 판정, 51f 잎 확산 | 112 · 5.25m | 813.04 → 732.66 |
| 02:09.5~11 | 75~110 | 어깨를 당겨 직선 타격, 101f Heavy, 105f Finish·판정·빛기둥 | 166 · 7.09m | 732.66 → 624.23 |
| 복귀 | 111~126 | 112·118f 취소 창, 카메라 복귀 | 186 · Idle | 추가 감소 없음 |

- 헛스윙도 36~162에서 Attack → Idle 확인. 판정별 피해 계수·비용·쿨다운 유지. 조작 재입력, 소리, 실전 난전과 벽 근처 시야는 사용자 테스트 대기. 지면 기준 충돌 계산 때 카메라가 땅 아래로 들어가 Whip 시퀀스의 충돌 보정을 껐다. 별도 월드 오류로 Terrain_1_4 나무 원본과 ID 표 불일치가 기록됐다. Player·Addressables 빌드 미수행.
- 격리 세션 종료 후 몸·채찍·카메라와 19개 이벤트가 유지됐다. Whip 전용 CombatMotionCatalog 없음. [전체 검사](../evidence/lian-tempest/Validation.txt)에서 MotionWarp 통과(미매핑 경고 12건). MotionImpact는 Player.Katana.Light.00 데이터 노후로 실패했다. 카타나 원본은 수정하지 않았다.

## 연화·묘묘 스태프

[연화 실전](../evidence/staff-impulse/YeonHoa-CircleImpulse.mp4) · [묘묘 실전](../evidence/staff-impulse/Myomyo-CircleImpulse.mp4) · [연화 기록](../evidence/staff-impulse/YeonHoa-CircleImpulse.txt) · [묘묘 기록](../evidence/staff-impulse/Myomyo-CircleImpulse.txt)

[연화 측면 동작](../evidence/staff-impulse/TidalImpulse-RiteSide.mp4) · [Blender 손·무기 끝 기록](../evidence/staff-impulse/RiteTip.csv) · 참고 영상

연화와 묘묘의 `Staff.Ultimate`는 같은 [원본 FBX](../../../Assets/07.Animations/Player/UltimateRedesign/TidalImpulse.fbx)에 각각 `Body/Inori_Blink`, `Face/Fcl_EYE_Close` 표정 곡선을 결합한 전용 클립을 사용한다. 이전 4.9초 영상은 현재본의 검증 근거로 쓰지 않는다. 구매 `Stander@Staff_Skill5_Pull` 하체를 편집한 작업본에서 새 프레임 0/12/42/59/80/87/94/99/103/174를 기존 하체 0/3/4/1/1/10/32/60/76/147에 맞췄다. 두 손 간격과 팔꿈치 궤적을 풀고 손목과 왼손 손가락·척추·목을 다시 키로 구웠다. 오른손 전용 파지 레이어를 유지한다.

| 클립 프레임과 시간 | 모션과 카메라 | VFX·사운드·피해 |
|---|---|---|
| 0~11 · 0~0.37초 | 눈을 감고 가슴 앞에서 양손으로 잡음 | 근접 구도, 피해 없음 |
| 11~44 · 0.37~1.47초 | 눈을 감은 채 시점이 위로 이동 | 발밑에서 물·숲 마법진 재생 후 종료 |
| 45~61 · 1.50~2.03초 | 눈을 뜨며 양손으로 머리 위까지 들어 올림 | 충전 전 대기 |
| 62~102 · 2.07~3.40초 | 높은 자세를 유지하다 왼손을 풀고 전방 조준 | 지팡이 끝 중심광과 수렴 입자 |
| 103~144 · 3.43~4.80초 | 후방 시점에서 빔 발사, 반동 | 발사음·진동. 103/108/113/118/123/128/133 기본 피해 각 20.571428, 140에 36. 합계 180 유지 |
| 145~174 · 4.83~5.80초 | 회수와 기본 시점 복귀 | 148/159에 취소 창 시작 |

마법진은 Hovl Studio의 물과 숲 궁수 효과를 복제했다. 빔의 바깥 폭 배율은 2.15에서 4.8, 중심부는 0.73에서 2.45로 키웠다. 공격 범위는 기존 1.6×1.6×18m를 유지한다.

Blender 재임포트 175프레임에서 손·발·머리·골반 최대 오차 0.002mm 미만. 측면 영상은 별도 렌더 1280×720 무음 30fps, 전체 디코딩 통과. CSV는 Blender 월드 m, 전방 −Y, 위 +Z. Unity에서 Humanoid 유효, 30fps 5.8초 및 양쪽 전용 클립·각 20개 이벤트 연결 확인. 촬영 시각 설정을 원래대로 복원했다.

RiverBasin4km 격리 세션 `20261218_200144_085`에서 해금·교대, 게이지 충전, 훈련 표적 소환 후 가상 게임패드 SkillUltimate 입력. 두 영상 모두 1600×900 무음 30fps 225프레임 연속 촬영으로 상하 방향 보정과 H.264 인코딩만 적용했다. 프레임 연속성 및 전체 디코딩 통과. 기록은 촬영 번호, Unity 프레임, 게임 시간, 게이지, 카메라 상대 위치, 지팡이 끝 로컬 위치, 눈 감기 값, 자루 기준 왼손 중지 첫 마디 좌표, 표적과 HP 순이다. 손가락 값은 피부 접촉 거리로 해석하지 않는다.

두 캐릭터 모두 촬영 31프레임에 눈 감기 값 100, 82프레임에 0. 기도 자세에서 들어 올렸을 때 지팡이 끝 높이는 연화 2.12→2.56m, 묘묘 1.82→2.35m다. 124·129·135·141·147·153·159·167프레임에 표적 HP가 감소했다. 연화 약 8.35m에서 780.9948→595.587, 묘묘 9m에서 960.7817→780.9948. 공격 종료 뒤 기본 카메라·Idle 복귀 확인. 전방 판정이며 옆으로 벗어난 비록온 표적을 자동 추적하지 않는다.

연화로 교대할 때 교체 특수 공격의 협주 게이지 소모 실패 1건과 무게 프로필 누락 경고가 있었다. 세션 로그에 Terrain_1_4 나무 ID 불일치와 Play 중 별도 테스트의 씬 생성 오류도 있다. 이 작업에서 해당 시스템은 수정하지 않았다. EditMode와 MotionWarp·MotionImpact 전체 검사는 미수행. 벽 주변 카메라 가림·취소 입력·사운드와 손맛은 사용자 테스트 대기.

## 세라·릴리 대검 교차 참격

### 현재 상태

사용자가 제공한 영상 `_B2kZ3XubbQ`의 7~13.5초 구간에서 검을 몸 앞에 당기는 자세, 대각선 교차 베기, 도약과 지면 강타를 분석했다. 앞선 모캡 편집안은 철회했다. [릴리 모델](../../../Assets/ExternalAssets/Character/lili/Models/lili.fbx)과 [대검](../../../Assets/ExternalAssets/Prop/Weapon/Blink/Art/Weapons/LowPoly%201/FreeRPGWeapons/FreeSwords/Sword4/Sword4_FBX.fbx)만 애니메이션 없이 불러와 0~200프레임의 자세를 새로 만들었다. 7초대 진입 타격은 별도 피해로 넣지 않고 낮은 자세에서 시작한다. 몸이 가려진 베기 사이의 전환은 회전 스텝으로 해석했다.

[연출 영상](../evidence/greatsword-cross/EmberVault-Lili.mp4) · [효과 없는 측면](../evidence/greatsword-cross/EmberVault-Side.mp4). 릴리의 Blender 프리뷰로 각각 1280×720, 960×540이며 30fps 201프레임, 무음, 후반 속도 변경 없음. 검광·파편·무대는 프리뷰용이다. 게임에서는 속성 검광과 캐릭터별 일곱 구간의 전용 프리팹을 사용한다.

- [신규 키 작성](../../../ArtSource/Animation/GreatSwordCross/EmberVault.py) · [작업본](../../../ArtSource/Animation/GreatSwordCross/EmberVault.blend) · [검 궤적](../../../ArtSource/Animation/GreatSwordCross/Blade.csv) · [내보내기 검사](../../../ArtSource/Animation/GreatSwordCross/export_check.py) · [영상 렌더](../../../ArtSource/Animation/GreatSwordCross/preview.py). 궤적 열은 프레임, 손잡이 XYZ, 검 끝 XYZ, 왼손 목표와의 거리(m)다. 오른손은 릴리 프리팹의 장착 오프셋을 적용했다.
- [실행 FBX](../../../Assets/07.Animations/Player/UltimateRedesign/GreatSword_EmberVault.fbx)와 [18개 카메라 구도](../../../Assets/10.Datas/Camera/SnapShot/GreatSword_CrossFall.asset)를 `GreatSword.Ultimate`의 [릴리](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Lili_Ultimate.asset) · [세라](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Sera_Ultimate.asset) · [공용](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/GreatSword_Signature.asset)에 연결했다. 원거리 낙검을 근접 두 번과 전방 2.3m에 떨어지는 반경 4m 강타로 변경했다.
- [실행 능력](../../../Assets/10.Datas/Ability/Migrated/PlayerGreatSwordAttackData/GA_PlayerGreatSwordAttackData_Ultimate.asset)과 [공용 페이로드](../../../Assets/10.Datas/Ability/Player/Signature/Payload_GreatSword_Signature.asset)는 합계 피해 141, 경직 34, 브레이크 22, 열 가중치 1을 유지한다. 기존 비용·쿨다운 유지.

| 프레임 | 초 | 검 끝 전방 거리 | 피해 | 동작과 효과음 |
|---|---|---|---|---|
| 61 | 2.03 | 2.45m | 28.2 | 대각선 내리베기, 약공격음 |
| 99 | 3.30 | 2.43m | 28.2 | 회전 후 올려베기, 강공격음 |
| 165 | 5.50 | 2.32m | 84.6 | 도약 강타, 마무리음·착지 효과·진동 |
| 185 / 188 | 6.17 / 6.27 | — | — | 두 취소 창 개방 |

### 대검 무게감과 검증

[측면 비교](../evidence/greatsword-cross/EmberVault-Weight.mp4)는 왼쪽이 직전 버전, 오른쪽이 수정 후다. [제이슨 드 헤라스의 근접 전투 분석](https://www.jasondeheras.com/gamedesign/2021/4/23/how-do-3rd-person-melee-combat-games-communicate-game-and-hit-feel)을 참고해 검을 낮게 끌다가 발과 골반으로 먼저 당기고, 첫 베기 뒤 몸이 검을 따라 낮아지도록 했다. 검 끝이 지면에서 약 2.5cm까지 내려오고, 버틴 뒤 회전하며 올려벤다. 둘째 판정·검광·소리를 12프레임 늦췄다. 첫 타와 강타 시점, 취소 창, 전체 길이는 유지했다.

[사쿠라이의 히트스톱 설명](https://www.youtube.com/watch?v=OdVkEOzdCPw)을 참고해 앞 두 참격의 허공 정지를 없앴다. 적중 감속은 70·80·135ms와 속도 배율 0.05로 설정했다. 실전 정책에 따라 제한될 수 있다. Blender 영상에는 적중 감속이 없다.

- FBX 재임포트 검 끝 최대 편차 0.006mm 미만. Unity에서 휴머노이드 6.666667초, 파일 ID 7400000, 세 MotionSet 클립과 둘째 판정 3.30초, 두 능력의 감속 시간을 확인했다.
- Unity 릴리 프리뷰에서 장착 오프셋과 검 길이로 201프레임을 계산했다. 165→169프레임 골반 높이 0.69→0.43m, 검 끝 높이 0.02→0.01m다. 왼손 본 원점과 보조 그립 표본 간격은 약 7cm로 손가락 접촉은 별도 확인이 필요하다.
- 세라의 기본 검은 로컬 -Z축으로 뻗는다. 세라 궁극기에서만 WeaponGripOffsetEvent로 위치와 회전을 지정했다. 위치 전용 요청과 회전 요청을 독립적으로 복구한다. WeaponGripOffsetTests 6/6 통과.

### 궁극기 전용 효과

[도약 전후 비교 영상](../evidence/greatsword-cross/EmberVault-VFX-Compare.mp4)은 왼쪽이 제거 전, 오른쪽이 제거 후다. 릴리와 세라의 MotionSet에서 139프레임의 Crown 이벤트를 제거했다. 날개와 월식 프리팹 원본은 보존했다. 도약 파동과 강타 시 화염·흑수정의 순차 분출에는 [입체 효과 셰이더](../../../Assets/06.Shaders/EmberVaultRelief.shader)를 계속 사용한다.

[릴리 화염](../evidence/greatsword-cross/Lili-Firebird-Preview.mp4) · [세라 흑수정](../evidence/greatsword-cross/Sera-Eclipse-Preview.mp4)는 Unity 격리 프리뷰다. 캐릭터별 MotionSet의 실제 클립과 파지·검광·파티클 설정, 카메라 프로필을 30fps로 샘플링했다. 조명 보정과 단색 검수 무대를 사용했다. 각 720p 201프레임 무음, 실전의 피격·히트스톱·물리·HUD는 포함하지 않는다.

- [연출 프리팹](../../../Assets/03.Prefabs/Effects/Signature/EmberVault) 중 12개와 [전용 셰이더](../../../Assets/06.Shaders/EmberVaultApparition.shader)를 새로 만들었다. 기존 단일 착지 이벤트를 교체하고 두 캐릭터의 MotionSet에 BeginParticleEvent를 각각 6개 연결했다. 기존 검광, 3타 판정, 취소 창, 공용 폴백은 유지한다.
- 2프레임에 발밑 인장이 켜지고 22프레임에 손잡이 부근에서 빛이 모인다. 61프레임의 사선에 99프레임의 반대쪽 절단선이 겹친다. 119프레임에 도약 파동을 준비하고 139~164프레임에는 캐릭터 뒤에 별도 효과를 띄우지 않는다. 165프레임에 전방 2.3m 지면에 화염 기둥 또는 흑수정과 충격파가 솟는다.
- 재질·셰이더 참조와 프리팹 연결, 프레임·영상 디코딩을 확인했다. 프리뷰 초기에 재생 중 시드를 변경해 Unity 콘솔에 오류가 남았다. 촬영 도구가 정지 후 초기화하도록 수정하고 재촬영했다. 기존 플레이 세션을 보존해 이번 전용 효과는 실전 미확인이다. 프리팹과 MotionSet은 현재 저장소의 Git 제외 경로에 있다.
- 사용자 테스트 대기. RiverBasin4km에서 각 캐릭터로 근접 표적에 궁극기를 발동하고 방향을 바꿔 재발동한다. 정점의 얼굴·검 가림, 경사면 착지 위치, 교대·취소 뒤 잔류, 밝은 배경 가독성과 GPU 성능을 확인한다.

### 전용 효과 추가 전 속성 검광 실전 기록

[릴리 불](../evidence/greatsword-cross/Lili-Element.mp4) · [릴리 기록](../evidence/greatsword-cross/Lili-Element.txt) · [세라 어둠](../evidence/greatsword-cross/Sera-Element.mp4) · [세라 기록](../evidence/greatsword-cross/Sera-Element.txt) · [전후 비교](../evidence/greatsword-cross/BladeSweep-Compare.mp4)

- 세 MotionSet에서 정면 고정 SlashVFXEvent 세 개를 제거하고 [칼날 궤적 이벤트](../../../Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_BladeSweep.cs) 한 개에 세 구간을 지정했다. 일반 공격 트레일을 멈추고 [장비의 실제 날 양끝](../../../Assets/02.Scripts/GameActor/Component/Player/PlayerEquipment.BladeSweep.cs)을 제약 평가 후 읽는다. 월드 궤적은 날 회전을 보간하고 다음 베기와 연결하지 않는다. 충돌·캔슬·게이지·착지 프리팹은 그대로다.
- [전용 URP 셰이더](../../../Assets/06.Shaders/BladeSweep.shader)와 [재질](../../../Assets/11.Material/BladeSweep.mat)은 현재 속성을 사용한다. 릴리는 붉은 화염과 금색 이중선, 세라는 먹빛 중심과 보라색 균열을 적용했다. 파편은 검 끝에서 발광 정점에 방출하며 피해 판정과 독립적이다.
- RiverBasin4km 격리 세션에서 전방 1.95m 훈련 표적에 가상 패드로 각각 두 차례 발동했다. 최종 영상은 각각 30fps 225프레임, 무음 720p이며 비교 영상은 좌측 이전, 우측 교체 후 타격 구간만 1/3속도로 편집했다. 기록 마지막 두 열은 활성 속성과 궤적 렌더러 활성 여부다.
- 두 캐릭터 모두 촬영 57~72, 96~112, 161~180프레임에만 렌더러가 활성화됐고 62·101·168프레임에 표적 체력이 감소했다. 릴리 768.19→618.44, 세라 799.59→647.37. 대기 복귀 후 활성 궤적 0개를 확인했다. 비교 촬영은 위치와 파티 구성이 서로 다르다.
- 촬영 중 그래픽 링 버퍼 부족, 캐릭터 무게 프로필 기본 배율 사용 경고가 있었다. 원인과 GPU 성능은 미확인이다. 다른 장비·전투 중 속성 전환·중단과 미술 품질은 사용자 테스트 대기. 훈련 표적 옆에서 방향을 바꿔 헛스윙하고 취소 후 일반 공격으로 이어갈 때, 이전 위치와 새 검이 연결되거나 파란 고정 참격이 중복되면 실패다.

### 검광 교체 전 게임 적용 확인

RiverBasin4km 격리 세션에서 해금·교대 후 게이지를 채우고 전방 1.95m에 훈련 표적을 소환했다. 가상 게임패드 SkillUltimate로 발동했다. 녹화는 게임 화면 1280×720, 30fps, 무음이며 크기 변경과 인코딩만 했다.

- [릴리 실전](../evidence/greatsword-cross/Lili-EmberVault.mp4) · [기록](../evidence/greatsword-cross/Lili-EmberVault.txt) 226프레임. 훈련 표적 HP 960.7817 → 936.8588 → 907.0714 → 818.5898.
- [세라 실전](../evidence/greatsword-cross/Sera-EmberVault.mp4) · [기록](../evidence/greatsword-cross/Sera-EmberVault.txt) 225프레임. 훈련 표적 HP 917.1097 → 891.4199 → 866.9742 → 794.2662.
- 두 영상 모두 촬영 62·101·168프레임에 체력이 줄고 시간 배율은 각각 0.05·0.05·0.02였다. 각 감속은 촬영에서 한 프레임씩 관측되어 실시간 지속 시간과 체감은 별도 확인이 필요하다. 강타 직후 검 끝은 캐릭터 기준면 아래 약 8cm까지 내려갔다. 두 캐릭터 모두 대기와 시야각 55도로 복귀하고 세라의 기본 회전과 위치도 복구됐다.
- 기록 열은 촬영 번호, Unity 프레임, 게임 시간, 게이지, 표적 체력, 시간 배율, 상태, 시야각, 캐릭터 기준 검 끝, 표적 뷰포트 좌표다. 세라에는 회전과 위치 오프셋이 추가된다. 연속 프레임과 전체 영상 디코딩을 확인했다.
- 로딩 중 Terrain_1_4 나무 원본 ID 불일치 오류가 있었다. 다른 장비, 헛스윙, 실전 취소, 벽 가림, 소리와 조작감은 사용자 테스트 대기. 작업본·FBX와 일부 MotionSet은 기존 Git 제외 경로에 있다.

## 원인 진단과 방식 전환

12명 실행 클립(`Assets/07.Animations/Player/UltimateRedesign/*_GripRevision.anim`)은 모두 각자의 `UltimateRedesign/*_Ultimate.asset`에 연결돼 있다(GUID 대조). 이 클립들은 다음 방식으로 만들어졌다(`ArtSource/Animation/UltimateRedesign/author_ultimate.py`, `author_remaining.py`).

- 구매 클립은 리그·bind로만 쓰고 `animation_data_clear()`로 동작을 지웠다. 설계 §4-2의 "구매 클립을 재료로"와 어긋난다.
- 몸 전체를 골반 5개 값(높이·전후·회전·기울기·비틀림)과 8~10개 키의 smoothstep 보간으로 합성했다. 키마다 속도가 0이 되어 포즈마다 멈칫한다. 오버슈트·팔로스루·예비동작이 구조적으로 나오지 않는다.
- 척추는 같은 값에 고정 비율(.45/.35/.2)을 곱해 동시에 움직이고, 팔·발은 목표점 IK다. 설계가 요구한 순차 가속이 없다.
- 손가락은 원본 1프레임에 고정, 화린 회전은 단일 공식이다.

GripRevision은 이 몸 동작 위에서 손 위치만 고쳤으므로 어색함이 남았다. **사용자 승인(2026-11-25): 절차 합성을 폐기하고, 구매 모캡·키프레임 클립을 바탕으로 구간 편집·리타임·블렌드와 필요한 레이어 보정만 한다.** 절차 저작은 원본에 없는 짧은 소품 동작(방패 이탈, 시위 해제 등)에만 보조로 쓴다. 생성기 키 튜닝은 재시도하지 않는다.

## 캐릭터별 루프

후보 2~3개 → 실제 모델·장비, 3/4 고정 카메라, FX·컷인 없는 **30fps 연속 영상** → 사용자 판정 → 통과 후 이벤트·판정·FX·카메라·컷인 재연결, MotionWarp(전투 지침 6.1)·MotionImpact 재베이크(6.2) → 실전 확인(UR 항목) → 문서 갱신. 12Hz 정지 샘플은 판정 근거로 쓰지 않는다.

보존: 현재 클립 GUID·백업·구매 원본·기존 미커밋 변경. Ability/Payload/MotionKey, 피해·비용·쿨다운 불변. 커밋·Player/Addressables 빌드 없음.

| 순서 | 캐릭터 | 상태 |
|---|---|---|
| 1 | 라온(구 Bokusei) | A+전진·실루엣 잔상 **실행 연결 완료**. 자동 검사·MotionWarp·MotionImpact 검증 통과, **사용자 실전 확인 대기**(R01~R06) |
| 2 | 레이네(Spear) | 창 돌진과 공중 청룡 휘두르기, 강하 후 물 폭발. [실전](../evidence/reine-breaker/Reine-Azure-Gameplay.mp4) · [청룡 1/3 속도](../evidence/reine-breaker/Reine-Azure-Slow.mp4)에서 5회 적중·카메라와 무기 길이 복원 확인. 사용자 테스트 대기 |
| 3 | 설아(Bow) | 회전 도약과 만작 연장 후 한 발을 꽂아 자연 속성 폭발. [실전](../evidence/seola-airshot/SeolA-Nature-Gameplay.mp4) · [측면](../evidence/seola-airshot/SeolA-Nature-Side.mp4) 확인, 사용자 테스트 대기 |
| 4 | 묘령(검방패) | [탑승 자세 수정 실전](../evidence/myoryeong-penance/Penance-Stance-Gameplay.mp4) · [전후 비교](../evidence/myoryeong-penance/Penance-Stance-InGame.mp4). 골반·검·접지 조정 후 탑승판 전환, 회수와 정면 마무리 확인. 사용자 테스트 대기 |
| 5 | 유라(쌍검) | [타격 섬광과 원형 폭발](../evidence/yura-eclipse/Yura-Tempest-Impact.mp4) · [교체 전 어둠 속성 검기 실전](../evidence/yura-eclipse/Yura-Tempest-Dark.mp4) · [색상 변경 전후 ¼배속](../evidence/yura-eclipse/Yura-Tempest-Dark-Compare.mp4). 사용자 테스트 대기 |
| 6~ | 나머지 7명 | 미착수 |

### 유라 쌍검 현재 상태

[지정 영상 분석](../evidence/yura-eclipse/Yura-Reference-Study.mp4)과 [동선](../evidence/yura-eclipse/Yura-Reference-Path.jpg)에서 2분 17.583초부터 17.700초까지 약 7프레임(60fps) 안에 지면을 가로질러 화면을 벗어나는 구간을 확인했다. 19.43초 무렵 전경 착지 후 교차 베기와 지연 충격이 이어진다.

[Blender 원본](../../../ArtSource/Animation/UltimateRedesign/Yura/Yura_Tempest.blend)은 Hichi를 애니메이션 없이 불러와 전신과 손가락을 새로 키잉했다. DualBlade.Ultimate의 [매핑](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Yura_WeaponMotions.asset)과 기존 양손 그립 보정은 유지했다. [MotionSet](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Yura_Ultimate.asset)의 기존 7구간을 [새 FBX](../../../Assets/07.Animations/Player/UltimateRedesign/Yura_Tempest.fbx) 하나로 교체했다. 두 경로는 Git 추적 제외 대상이다.

30fps 기준 21프레임 회전 베기, 33~61 눈 컷인, 63 도약, 72~160 사이 8프레임마다 12회 횡단, 169 전경 착지, 181 교차 참격, 194 충격, 202부터 순차 취소 허용으로 구성했다. [골반과 검 끝 좌표](../evidence/yura-eclipse/Tempest-path.csv)에서 골반 좌우 폭 8.59m, 깊이 4.37m, 최고 높이 4.05m다. 골반 이동을 포즈에 구웠고 컨트롤러는 제자리에 두도록 설정했다. [카메라](../../../Assets/10.Datas/Combat/WeaponPresentation/CameraSnapshots/CameraSnapshot_YuraEclipse.asset)는 머리 추적을 끄고 전방 1.45m를 중심으로 구도를 잡는다. [연타 영역](../../../Assets/10.Datas/Projectile/Signature/Projectile_YuraEclipse.asset)은 대상당 최대 12회다.

클립 GUID와 ID, 카메라·투사체·참격 참조, 전역 이벤트 29개 및 패턴 1개와 시간 범위를 정적으로 검사했다. [Blender 재임포트](../evidence/yura-eclipse/Tempest-roundtrip.json)에서 217프레임의 검 끝 위치 최대 오차는 0.004mm 미만이다. 세 영상 모두 1280×720 30fps로 전체 디코딩했다. 연출 영상은 별도 렌더러에서 컷인·잔상·검광·효과음을 합성했다. 고정 시점 두 편은 효과와 소리를 뺐다.

Unity에서 7.2초 Humanoid 클립과 유효한 Avatar, MotionSet 참조를 확인했다. 첫 녹화에서 카메라가 지면으로 당겨져 유라 궁극기 프로필의 충돌 보정을 끄고, 깨진 참격과 원형 효과는 구매 원본을 유지한 채 유라 전용 재질 7개와 대응 URP 셰이더로 교체했다. 첫 셰이더 로딩 시 일시적으로 청록 사각형이 보였고 재촬영 때 사라졌다.

마지막 원형 검기가 수평으로 겹치며 큰 검은 입자와 굴절이 몸을 가리는 문제를 수정했다. [카메라](../../../Assets/10.Datas/Combat/WeaponPresentation/CameraSnapshots/CameraSnapshot_YuraEclipse.asset) 193·197·206프레임에서 검기 중심을 내려다보는 각도는 각각 16.28°·17.52°·16.02°다. [원형 검기](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Yura_TempestCircle.prefab)의 본체는 유지하고 왜곡을 끈 뒤 보조 입자 6개의 화면 크기 상한을 0.022로 설정했다. 연타 영역에만 기존 고리를 유지한다. 아래 실전 녹화는 마무리 교체 전 자료다.

194프레임(6.4667초)의 마지막 BeginParticleEvent에 [폭발 전용 프리팹](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/Yura_TempestBurst.prefab)을 연결했다. 액터 중심 높이 0.65m에서 타격과 동시에 섬광과 방사형 검기를 터뜨린다. 0.047초에 외곽 파동, 0.055초에 파편이 이어지며 0.065초에 주 검기가 반경 약 2.2m에 도달한다. Eric VFX Studio의 구매 에셋 FX_Purple_Hit_02에서 입자 7종을 복제해 0.83배 크기, 1.55배 속도로 적용했다. 같은 폴더의 Yura_BurstRing 텍스처는 Unity에서 수식으로 직접 생성했고 URP 파티클 재질과 기존 유라 전용 Radial_01 및 Radial_01_AB 재질을 사용한다. 구매 원본과 판정은 유지했다.

[Unity 타격 프리뷰 정상·⅓배속](../evidence/yura-eclipse/Yura-Tempest-Impact.mp4)과 [섬광 추가 전 ½배속](../evidence/yura-eclipse/Yura-Tempest-Burst.mp4)은 고정 시드로 1/60초 간격을 샘플링했다. 타격 프리뷰 60fps 256프레임 전체 디코딩, 재로드 후 전역 이벤트 29개 중 마지막 연결과 클립·재질 확인. 0.083초 입자 102개, 0.6초 0개, 강제 정리 후 재발화 확인. 격리 Play 도구가 노출되지 않아 실전과 GPU 비용은 미검증이다. RiverBasin4km에서 유라로 훈련 표적 앞에서 궁극기를 사용해 연타 중 폭발이 없고 마지막에 한 번만 터지는지, 몸이 가려지거나 회피 취소 후 잔상이 남지 않는지 사용자 테스트 대기. 이전 정적 검사에서 샷 합계 206프레임, 검기 본체 활성과 왜곡 비활성, 입자 상한, 타이밍·참조를 확인했다.

[파티 데이터](../../../Assets/10.Datas/Party/PartyMemberData.asset)의 유라(type 8)는 어둠(combatElement 5)이다. [속성 표시색](../../../Assets/02.Scripts/UI/Common/UICombatElementDisplay.cs)의 #B076FF를 기준으로 유라 전용 참격과 원형 검기 재질, 파편의 붉은색을 남보라와 연보라로 바꿨다. 표적의 공통 피격 표시, 피해와 카메라는 유지했다.

RiverBasin4km 격리 Play 20261218_195614_400에서 유라 교대와 게이지 충전, 훈련용 표적 소환 후 SkillUltimate 입력으로 촬영했다. [프레임 기록](../evidence/yura-eclipse/Yura-Tempest-Dark.txt)과 영상에서 첫 타·연타·교차·마지막 검기의 보라색과 Idle 복귀를 확인했다. 촬영 중 logMark 14 이후 오류·경고 0건. 무음 1600×900 30fps 276프레임과 마지막 타격 비교본 전체 디코딩 통과. 비교본은 왼쪽이 이전 빨간색, 오른쪽이 수정한 보라색이며 표적 수와 방향은 다르다.

색상 변경 전 RiverBasin4km 격리 Play 20261218_193546_175에서 유라 교대, 게이지 충전과 전방 1.1m 훈련용 표적 소환 뒤 록온과 SkillUltimate 입력으로 재촬영했다. [프레임 기록](../evidence/yura-eclipse/Yura-Tempest-Circle.txt)과 1600×900 무음 30fps 276프레임에서 검기 전체가 타원으로 보이고 큰 검은 입자와 굴절은 재현되지 않았다. 작은 검은 파편은 남는다. 기본 카메라와 Idle 복귀 확인. 비교 영상은 왼쪽이 수정 전, 오른쪽이 수정 후이며 촬영 방향과 주변 액터는 다르다. 두 영상 전체 디코딩 통과. 로딩 중 테스트 실행·씬 생성 오류와 Terrain_1_4 나무 ID 불일치가 기록됐고 촬영 중 logMark 14 이후 새 오류와 경고는 없었다.

수정 전 RiverBasin4km 격리 Play 20261218_182110_732에서 해금·교대, 게이지 충전, 훈련용 표적 소환 후 록온과 SkillUltimate 입력을 사용했다. [근접 기록](../evidence/yura-eclipse/Yura-Tempest-Near.txt)과 [거리 비교 기록](../evidence/yura-eclipse/Yura-Tempest-Gameplay.txt)은 촬영 번호, Unity 프레임, 게임 시간, 게이지, 플레이어 위치, 골반 상대 위치, 골반 뷰포트 좌표, 카메라 상대 위치 순이다. 발동 후 63~168프레임 중 골반이 화면 밖에 있는 프레임은 각각 48개와 51개였다. 근접에서 첫 타와 연타, 마무리 피격을 확인했고 두 촬영 모두 기본 카메라와 Idle 상태로 복귀했다. 1600×900 무음 30fps 각 276프레임 연속 녹화 및 전체 디코딩 통과. 촬영 중 logMark 20 이후 오류·경고 0건. 로딩 시 Terrain_1_4 나무 ID 불일치는 별도 문제다. 벽 주변 카메라 가림, 취소 입력, 실제 사운드와 손맛은 사용자 테스트 대기. SignatureAbilityDataTests 미수행.

## 묘령 검방패

[탑승 자세 비교](../evidence/myoryeong-penance/Penance-Stance-Compare.jpg)는 위가 기존, 아래가 수정본이며 각각 56·60·66프레임이다. [오프라인 영상](../evidence/myoryeong-penance/Penance-Stance-Preview.mp4)은 예정 카메라 경로로 렌더한 무음 30fps 검수본이다. 50~77프레임에 양발을 고정하고 골반을 최대 약 12.5cm 낮춰 착지 충격을 받는다. 오른팔은 팔꿈치를 굽혀 검을 어깨 뒤에 두고 강타 직전 다시 들어 올린다. 방패와 함께 커지던 손잡이 5개 부품은 32~96프레임 전용 `MyoRyeong_PenanceDeck`에서 제외했다. 장착·투척·회수 방패 원본은 유지한다.

로컬 작업본은 `ArtSource/Animation/UltimateRedesign/MyoRyeong/Penance/Stance/PenanceStance.blend`다. Blender 재임포트에서 35~104프레임 장화와 방패판 교차 0건, 54~72프레임 양쪽 밑창과 판의 최소 간격은 각 1.5~2.1mm였다. Unity의 139프레임 골반 최대 오차는 0.003mm 이내였다. 총 19개 이벤트 중 강타 판정은 기존 2.6초 1회 유지. 투척·백덤블링과 카메라 설정은 그대로다.

[인게임 전체 영상](../evidence/myoryeong-penance/Penance-Stance-Gameplay.mp4)과 [기록](../evidence/myoryeong-penance/Penance-Stance-Gameplay.txt)은 RiverBasin4km에서 해금·게이지 충전 후 표적 없이 촬영했다. 1280×720, 30fps 무음 148프레임 원속도다. [사진](../evidence/myoryeong-penance/Penance-Stance-InGame.jpg)과 [1/3속도 비교](../evidence/myoryeong-penance/Penance-Stance-InGame.mp4)는 발동 시점을 맞춘 확대본으로 왼쪽이 기존, 오른쪽이 수정본이다. 1294프레임에 같은 위치의 방패 오브젝트 2개가 한 프레임 기록됐다. 1295부터 탑승판 1개, 1360에 원래 방패 1개, 1377에 왼손 장착 복원, 1400에 대기 진입 확인. 이번 수정 후 적중은 재검증하지 않았다. 첫 세션은 테스트 오류가 함께 발생하며 맵 로딩 실패, 재시도에서 촬영 성공. 지형 나무 데이터 오류는 기존과 동일하다. 자세와 조작감은 사용자 테스트 대기.

**자세 조정 전 기록**

[선행 투척·도약·백덤블링 측면 영상](../evidence/myoryeong-penance/Penance-Leap-Side.mp4)과 [정면 마무리 구도 시안](../evidence/myoryeong-penance/Penance-Leap-Front.mp4)은 1280×720, 30fps, 139프레임의 무음 오프라인 검수본이다. 기존 동작의 36프레임 상체 투척과 34프레임 하체 지지를 새 25프레임에 합치고 31프레임에 무릎을 한 번 더 굽힌 뒤 35프레임부터 도약한다. 54~87프레임 탑승과 강타 시각은 유지했다. 88~104프레임은 골반을 축으로 뒤로 한 바퀴 돌며 무릎을 접었다 펴고 114프레임에 방패를 받는다. 로컬 원본은 `ArtSource/Animation/UltimateRedesign/MyoRyeong/Penance/Leap/PenanceLeap.blend`이다. 두 FBX 재임포트에서 골반 오차 0.002mm 이내, 35~104프레임 장화와 방패의 메시 교차 0건, 투척·회수 시 손잡이와 장착점 일치. 76~104프레임 손잡이에서 18cm 이상 떨어진 검 부분과 몸·방패의 교차 0건.

Unity의 기존 클립 GUID를 유지해 교체했다. `MyoRyeong_Ultimate`의 투척음은 0.8초, 충전 종료와 방패 교대는 25/30초, 강타는 2.6초, 회수는 3.8초다. 139프레임의 골반 최대 차이는 0.003mm 이내다. 35프레임에 방패가 전방 2.78m, 높이 4.12m에서 2.48배로 펼쳐진 뒤 그 위치에서 기다리고 54프레임에 묘령이 올라탄다. 96프레임에 머리 높이 2.28m, 골반 2.51m로 반전된다. 정면 전신 시점은 4.17초에 도달한다. `keepFinalViewDirection`을 켜 정면을 유지하고, 잠시 뒤 게임 시야각과 거리로 부드럽게 전환한다.

[정면 마무리 실전 영상](../evidence/myoryeong-penance/Penance-Leap-Gameplay.mp4)과 [프레임 기록](../evidence/myoryeong-penance/Penance-Leap-Gameplay.txt)은 표적 없이 발동해 3551프레임 대기 진입까지 담았다. 종료 후 1초까지 추가 관찰해 수평각 129.82° 유지를 확인했다. 두 실전 영상은 1280×720, 30fps 무음이며 앞뒤만 잘라 각각 148·155프레임 연속으로 인코딩했다. 건물 인접 시 가림과 조작감은 사용자 테스트 대기다.

[적중 촬영](../evidence/myoryeong-penance/Penance-Leap-Hit.mp4)과 [측정값](../evidence/myoryeong-penance/Penance-Leap-Hit.txt)은 RiverBasin4km 격리 저장에서 캐릭터 해금·게이지 충전·적 생성 후 게임 입력으로 촬영했다. 2764프레임에 발동해 2842에 방패가 6.6배로 닿으며 궁수 HP가 47.67에서 0으로 떨어졌다. 동료의 선행 타격이 있었고 회수 때 동료가 화면 일부를 가렸다. 2902에 대기로 복귀했고 2932까지 카메라 수평각 69.26°를 유지했다.

**이전 시안과 검증 기록**

참회.mp4의 상승광과 지면 폭발을 묘령의 방패 투척, 공중 탑승, 낙하 강타와 반동 회수로 연결했다. Suiha와 P09 Sword_005·Shield_005에 Platform_Animation Sword&Shield의 Skill7_Around 역재생, Skill8_Air, Attack3을 편집한 1차 작업본을 리타임했다. 두 발을 방패 표면에 맞추고 뒤로 도약해 왼손으로 받는 동작을 추가했다. 세 영상 모두 오프라인 1280×720, 30fps, 139프레임이다. 연출본은 카메라 이동과 빛·충격파·파편·합성 음향을 포함하며 정면과 측면은 무음이다.

| 프레임 | 동작 | 확인 결과 |
|---|---|---|
| 36~53 | 왼손 투척 후 방패가 회전하며 수평으로 펼쳐짐 | 43프레임 높이 5.12m |
| 54~77 | 손잡이 쪽 뒷면을 딛고 검을 든 채 함께 하강 | 탑승 시 2.7배, 충돌 직전 6.58배 |
| 78~87 | 방패로 지면을 찍으며 몸을 낮춤 | 최대 6.6배, 문양이 있는 앞면이 지면에 닿음 |
| 88~113 | 뒤로 뛰어내리고 방패는 작아지며 튀어 오름 | 92프레임부터 상승, 98프레임 원래 크기 |
| 114~138 | 왼손으로 받아 팔을 접고 전투 자세 복귀 | 114프레임 방패 중심과 왼손 장착 기준점 일치 |

[방패 중심 XYZ(m)와 배율](../evidence/myoryeong-penance/FaceDown-shield.csv)은 첫 행이 0프레임이다. 로컬 작업본은 `ArtSource/Animation/UltimateRedesign/MyoRyeong/Penance/FaceDown/`의 `PenanceRide.blend`, `MyoRyeong_Ride.fbx`, `Ride_Shield.fbx`와 제작·검증 스크립트다. 기존 Git 제외 경로다. 두 FBX를 Blender에 재임포트해 139프레임의 골반·방패 중심과 크기를 대조했다. 골반 위치 최대 차이 0.002mm 이내. 48~100프레임 장화와 방패 삼각형 교차 0건. 78~92프레임 앞면이 아래를 향하고 최저점은 바닥에서 0.1mm 이내다. 114프레임 왼손 장착 기준점과 손잡이 중심 일치.

Unity에서 `SwordShield.Ultimate` → `MyoRyeong_WeaponMotions` → `MyoRyeong_Ultimate`에 4.6초 `MyoRyeong_PenanceRide`를 연결했다. 모델의 `PenanceShieldSocket`에 비행 방패를 붙이고 투척부터 회수까지 장착 방패를 숨긴다. 보조 소켓 없는 내장 무기도 주 무기를 제외하고 숨김 목록에 등록한다. 이동은 클립에 포함하고 착지 뒤 원래 위치로 뛰어내린다. 139프레임 Unity 샘플에서 골반 최대 오차 0.003mm 이내, 탑승·강타 때 방패 앞면 방향 (0, −1, 0). 전용 카메라의 지면 충돌 보정은 껐다. 지형과 구조물에 따른 가림은 사용자 테스트 대기.

기존 유도 투사체 발사를 제거하고 2.6초에 전방 2.78m, 반경 4.5m 구체로 0번 피해 단계를 한 번 실행한다. 비용·기본 피해·쿨다운 유지. 취소 창은 4.14초부터 열린다. MotionSet 검사 이상 없음. 전체 MotionWarp 검사 통과(미매핑 경고 12건), MotionImpact 검사는 `Player.Katana.Light.00` 재베이크 필요로 실패했다. Ability 전체 검사 오류 8건은 다른 데이터에서 발생했고 검방패 궁극기는 아이콘 경고와 현지화 안내가 남았다.

[RiverBasin4km 실전 영상](../evidence/myoryeong-penance/Penance-Gameplay.mp4)과 [프레임 기록](../evidence/myoryeong-penance/Penance-Gameplay.txt)은 1280×720, 30fps, 연속 163프레임, 무음이다. 격리 저장에서 묘령 해금·게이지 충전·궁수 배치 후 게임 입력으로 발동했다. Unity 6290프레임에 발동하고 6326에 장착 방패를 숨겨 비행 방패로 전환했다. 6368에 6.6배로 지면을 찍으며 표적 HP가 한 번에 129.36에서 0으로 감소했다. 6406에 장착 방패가 다시 보이고 6429에 대기 상태로 돌아왔다. 개활지 촬영이며 건물 근처에서는 연출 카메라가 벽 안으로 들어가는 경우를 확인했다. 취소 입력·경사면·손맛은 미검증이다. 세션 시작 시 별도 지형 오류(`Terrain_1_4` 나무 원본과 ID 표 불일치)가 기록됐다.

## 라온

설계 요구: 칼집 손 고정·낮은 골반의 축적 → 뒷발 추진과 발도 일섬 → 뻗은 검끝 끝 자세 → 명중 뒤 납도. 발도 때 칼집이 따라 돌면 실패.

### 후보 조사

라온 전용 Frank 무기 본 이식 클립(`Assets/07.Animations/Player/Raon/FrankWeapon/`)이 이미 칼날(`Weapon_Blade`)·칼집(`Sword_Case`) 트랙을 갖고 있다. 재설계 전 라온 궁극기 `Katana_Skill_Ultimate_RaonWeapon`은 이 중 `S3_Skill02`를 구간 체인으로 썼다. 변환된 Frank 클립 중 칼집에 넣은 상태로 시작하는 것은 S3 계열뿐이다. 미변환 Frank `S3_Attack01~03`, `Stance1_to_3`은 후속 후보다. Anime Katana Combat Pack·Grruzam Katana의 칼집 트랙 여부는 **미확인**이다(Anime `Charge_Attack` FBX 1개에서만 칼집 이름 문자열 미검출). 아린 후보 조사 때 확인한다.

이력 주의: 11-15에 반려된 시그니처 라온 클립(`Signature/Katana/Katana_Raon_Signature.anim`, `WeaponSignatureClipImport.cs`)은 `S3_Skill02`에서 **칼날·칼집 트랙만** 가져왔다. 몸 동작은 `docs/ArtSource/Animation/Signature/author_signature.py`의 같은 절차 합성(`animation_data_clear` + smoothstep)이다. 따라서 S3 모캡의 몸 동작은 재설계 이후 실행본으로 쓰인 적이 없다. 재설계 이전 실행본(B 계열)에 대한 사용자 평가는 기록에 없다.

라온 모델에 30Hz 샘플링해 측정했다(Editor 메모리 샘플, 게임 이벤트·KCC 미실행). 칼날 속도는 클립의 `Weapon_Blade` 본 원점 기준이며, 현재본의 `WeaponGripOffsetEvent` 보정과 ParentConstraint 오프셋은 적용하지 않았다. 수치 대비는 유효하지만 실제 칼끝 속도와 같지 않다.

| 클립 | 길이 | 루트 전진 | 골반 높이 | 발도→납도 | 칼날 최고 속도 |
|---|---|---|---|---|---|
| A `S3_Skill01` | 2.08초 | 1.57m | 0.52~0.74 | 1.30→1.70초 | 49.6m/s @1.30 |
| B `S3_Skill02` (재설계 전 실행본) | 3.45초 | 0 | 0.52~0.74 | 1.30→2.90초 | 32.1m/s @1.33 |
| C `S3_Combo01_All` | 2.17초 | 1.57m | 0.54~0.74 | 다단, 마지막 납도 | 40.8m/s @1.27 |
| 현재 `Raon_GripRevision` | 2.80초 | 0 | 0.75~0.92 | 칼집에서 거의 이탈 안 함 | **5.8m/s** |

칼날-칼집 거리는 S3 계열 시작 0.13m(납도 상태), 현재본 최대 0.30m다. 현재본은 발도 일섬이 실질적으로 일어나지 않는다.

### 연속 영상

`output/ultimate-redesign/raon-candidates/`: A · B · C · 현재 · 동시 비교 2×2(좌상 A, 우상 B, 좌하 C, 우하 현재) · A 2각도(왼쪽 기본, 오른쪽 축적 자세 t=1.0초의 몸 정면 3/4 고정). 720px, 30fps, 실제 PlayerModel_Raon과 Katana, 매 프레임 BakeMesh, 정면 3/4 고정 카메라, 1m 간격 바닥선. FX·KCC·MotionWarp·컷인은 실행하지 않는다. 미술·실전 인수가 아니라 후보 비교 자료다.

어깨선 기준 몸 방향(이동 방향 +Z=0°): A는 시작 -106°(칼집 쪽을 대상으로 향한 옆 자세) → 축적 중 -164°까지 감김 → 1.33초 +33°로 약200° 한 번에 풀림. 뒤집힌 클립이 아니라 감았다가 푸는 전신 동작이다. 현재본은 시작 11°로 정면에 가깝다.

캡처는 사용 중이던 Play 세션에서 PreviewRenderUtility 격리 장면으로 수행했다. Play는 종료하지 않았으며 Console 오류·경고에 이번 작업 관련 항목이 없었다(기존 TerrainCollider 경고만 반복).

### 2차: A + 전진 연장 + 잔상 (2026-11-25)

사용자 피드백: "조금 더 전진 + 잔상 남게". A를 채택하고 다음을 반영했다.

- 파생 클립 `Assets/07.Animations/Player/UltimateRedesign/Raon_Iai_S3Skill01.anim`(원본 `Raon/FrankWeapon/Raon_Frank_RPG_Katana_S3_Skill01.anim` 복사, 원본 보존). `RootT.z`만 수정했고 나머지 186개 커브는 원본과 동일하다. 1.27~1.43초 돌진 구간에서 원본 이동 진행률에 비례해 +1.5m를 더해 모캡 속도 곡선 모양을 유지했다. 최대 1.95→3.45m, 끝 위치 1.75→3.25m. 추가 거리는 한 값으로 조정 가능하다.
- 잔상 미리보기: 런타임 `AfterimageEvent`의 재질 생성 함수(`TryBuildAfterimageMaterials`)를 리플렉션으로 그대로 호출해 같은 외형으로 렌더링했다. 적용 예정 값은 1.25~1.45초, 생성 간격 1/60초, 알파 0.45, 유지 0.3초, 페이드 0.4초다(현재 MotionSet 값 0.05/0.08/0.15초 대비 오래 남음). 미리보기에서 시간에 따른 생성·유지·페이드를 직접 계산했으며, 실제 이벤트 실행은 아니다.
- 영상: 2각도(3/4·측면) · 돌진 구간 시트.
- 발견: 반투명 잔상에서 옷 안쪽 몸 메시(다리 피부)가 비쳐 보인다. 런타임 재질을 그대로 쓴 결과이므로 게임에서도 같다. 현재 잔상 구현(원본 텍스처 Unlit 반투명, 깊이 선기록 없음)의 한계이며 모든 캐릭터 잔상에 해당한다. 수정은 코드 변경이 필요하다.
- 아직 `Raon_Ultimate.asset`에 연결하지 않았다. 사용자 판정 뒤 클립 교체와 판정·잔상·MotionWarp·컷인·카메라 시점 재배치를 진행한다.

### 3차: 실행 연결 (2026-11-25, 사용자 승인 "ㄱㄱ")

`Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Raon_Ultimate.asset`의 클립을 `Raon_Iai_S3Skill01`(2.083초)로 교체하고 이벤트 14개를 새 동작에 맞춰 옮겼다. 이벤트 수·종류, HitPhase 0/1(판정 2회), 카메라 효과·FX 에셋, Ability/Payload/MotionKey, 피해·비용·쿨다운은 바꾸지 않았다. 이 에셋과 클립은 `.gitignore` 대상이라 수동 백업을 남겼다: [변경 전](../../../ArtSource/Animation/RaonIaiRebuild/Before/) sha256 `e619eb08…`, [변경 후](../../../ArtSource/Animation/RaonIaiRebuild/After/) `ae203745…`.

| 이벤트 | 이전(초) | 변경(초) | 비고 |
|---|---|---|---|
| 얼굴 컷인 | 0~2.8, 유지1.1 | 0~2.083, 유지0.7 | 0.24+0.7+0.3=1.24초에 끝나 1.27초 발도를 가리지 않음 |
| 축적 카메라 효과 | 0~1.133 | 0~1.2 | |
| 카메라 입력 잠금 | 0~1.533 | 0~1.6 | |
| MotionWarp(회전 전용) | 1.133~1.333 | 1.0~1.267 | 돌진 직전 대상 방향 정렬. 이동 가중치 0 유지 |
| 무적 | 1.133~1.433 | 1.2~1.45 | 돌진 구간 |
| 잔상 | 1.133~1.333 | 1.25~1.45 | 간격 1/60, 최대 13개, 풀 16, 유지 0.3, 페이드 0.4 |
| 판정 1 (phase0) | 1.333~1.433, 앞 0.5m 깊이2 | 1.267~1.383, 뒤 0.6m 중심 깊이3.2 | 돌진 경로 전체 포함 |
| 참격 FX | 1.333~1.883 | 1.267~1.817 | |
| 타격 카메라 | 1.333~1.533 | 1.267~1.467 | |
| 판정 2 (phase1) | 1.433~1.533, 앞 2m | 1.683~1.767, 중심 뒤 1.2m, 3×2×4.8, 방사 방향 | 납도 순간의 지연 베기. 지나친 경로와 앞쪽 모두 포함 |
| 2타 카메라 2종 | 1.433~1.592 | 1.683~1.842 | |
| 캔슬 창 2종 | 2.0~2.8 / 2.333~2.8 | 1.85~2.083 / 1.95~2.083 | 마지막 판정 뒤 동일 간격대 |

자동 검사:
- 연결 확인: 클립 해석, 이벤트 14개, 판정 모양 `Validate` 2/2 통과.
- MotionWarp(전투 지침 6.1): 누락 프로필 준비 후 `TryValidateMappedProfiles` 통과. 미매핑 경고 12건은 모두 다른 기존 모션이다. [준비](raon-rebuild/motionwarp-bake.txt) · [검증](raon-rebuild/motionwarp-validate.txt).
- MotionImpact(6.2): 라온 카탈로그 `RaonKatana`에 궁극기 항목이 없어 재베이크 대상이 아니다. 전체 빌드 검증은 `Player.Katana.Light.00` stale로 **실패**했다. 원본 에셋으로 일시 복원해도 같은 실패라 **이번 변경과 무관한 기존 결함**이다. 범위 밖이라 재베이크하지 않았다. 첫 실패에서 멈추므로 이후 항목은 미확인이다. [원문](raon-rebuild/motionimpact-validate.txt).
- EditMode `SignatureAbilityDataTests` + `KatanaMotionWarpTests` 46/46 통과. Console 오류 0.
- 미수행: PlayMode 실전, Player/Addressables 빌드.

### 4차: 실루엣 잔상·Katana 재베이크 (2026-11-25, 사용자 선택 "잔상 2번, 재베이크도")

**잔상 실루엣 모드(코드).** `Assets/02.Scripts/GameActor/Animation/MotionEvents/MotionEvent_Afterimage.cs`에 이벤트별 `renderMode`(원본 텍스처/단색 실루엣)를 추가했다. 기본값은 원본 텍스처라 기존 잔상 데이터와 `PlaySingleAt` 호출은 바뀌지 않는다.
- 실루엣은 틴트 색 단색이고, 같은 메시를 깊이 전용 재질로 먼저 그린 뒤 색을 그린다. 그래서 옷 안쪽 메시가 겹쳐 보이지 않고 바깥 면만 남는다. 원본에서 투명한 재질 슬롯은 기존처럼 숨긴다.
- 렌더 순서는 깊이 3100, 색 3101이다. 일반 투명 FX(3000)를 먼저 그리므로, 보이지 않는 잔상 깊이가 참격 FX를 가리지 않는다. 대신 잔상 앞에 있는 FX 위에 잔상이 덧그려질 수 있다.
- 깊이 패스 렌더러는 처음 실루엣을 쓸 때만 만들고, 이후 풀에서 재사용한다. 캡처마다 사용 여부를 다시 정하므로, 다른 모드 이벤트가 같은 풀을 써도 상태가 남지 않는다.
- 새 필드·enum이라 Hot Reload 대상이 아니어서 일반 컴파일했다. 컴파일 오류 0.

**라온 데이터.** 잔상을 `renderMode: 1`, 틴트 `(0.55, 0.8, 1)`로 바꿨다. 첫 렌더에서 돌진이 끝난 뒤(1.33~1.45초)에도 거의 멈춘 본체 위에 잔상이 생겨 라온을 푸르게 덮는 문제를 확인했다. 그래서 생성 구간을 돌진 구간 1.25~1.34초, 최대 6개로 줄였다. 유지 0.3초, 페이드 0.4초는 그대로다. 마지막 잔상이 등 뒤 코트 끝에만 살짝 겹친다. 영상: 실루엣 2각도(새 코드의 실루엣 재질 함수를 호출하고 에셋의 실제 값을 읽어 렌더링. 런타임 코루틴 실행은 아님). 변경 후 백업은 `ArtSource/Animation/RaonIaiRebuild/After/` sha256 `14f8b83c…`로 갱신했다.

**Katana MotionImpact 재베이크.** `CombatMotionImpactBaker.Bake(RaonKatana)`를 실행했다. 백업: `ArtSource/Animation/RaonIaiRebuild/BeforeImpactBake/`. Git diff 확인 결과 `RaonKatanaMotionImpact.asset`은 출처 지문 4개만, `RaonKatana.asset`은 측정 시각 4개만 바뀌었다. 운동 표본·속도 값은 그대로다. 오래된 지문만 갱신된 것이다.

**검증.**
- MotionWarp `TryValidateMappedProfiles` 통과, MotionImpact 전체 빌드 검증 통과 ([원문](raon-rebuild/final-validate.txt)).
- EditMode `AfterimageTextureTests` + `SignatureAbilityDataTests` + `KatanaMotionWarpTests` 50/50 통과. Console 오류 0.
- 미수행: PlayMode, 실제 런타임 코루틴에서 실루엣 잔상 표시, Player 빌드.

### 사용자 실전 확인 (라온)

열린 전투 테스트 흐름에서 라온으로 궁극기를 사용한다. 기본 전투 카메라로 처음부터 복귀까지 본다.

| ID | 확인 | 실패 기준 |
|---|---|---|
| R01 | 적 하나를 3~5m 앞에 두고 사용 | 웅크린 축적 → 순간 돌진 발도 → 납도가 끊기지 않아야 한다. 돌진 전에 적 방향으로 돌지 않거나 칼집이 칼과 같이 빠지면 실패 |
| R02 | 같은 상황에서 잔상 | 돌진 경로에 청백색 단색 실루엣 잔상 약6개가 남았다 사라져야 한다. 옷 안쪽이 비치거나, 본체를 덮거나, 참격 FX가 잔상에 가려지면 실패 |
| R03 | 판정 2회 | 돌진 중 1타, 납도 순간 2타가 들어가야 한다. 적을 지나쳤을 때와 적에게 막혔을 때 모두 확인 |
| R04 | 얼굴 컷인 | 컷인이 발도 순간(약 1.27초) 전에 사라져야 한다 |
| R05 | 무타깃·벽 앞·여러 적 | 벽을 뚫거나 공중에 뜨거나 엉뚱한 방향으로 돌진하면 실패 |
| R06 | 축적 중 피격, 종료 직후 이동·회피·교대 | 입력이 막히거나 카메라 잠금·잔상이 남으면 실패 |

결과 회신: `ID / 통과·실패 / 증상`.

라온 리드 소견(판정 아님): A가 설계 키포즈와 가장 가깝다. 약1.2초 낮은 축적 → 1.3초 순간 돌진 발도 → 칼끝을 뒤에 남긴 끝 자세 → 1.7초 납도다. 축적 구간이 정적이어서 컷인 0.24+1.1+0.3초와 겹치는 배치가 필요하다. 끝 자세 유지(약0.3초)는 짧아 연출에서 보강 여지가 있다. 대상까지 거리는 원본 1.57m이며 나머지는 기존 MotionWarp로 메운다.

## 레이네 (Spear)

### 현재 적용본 Reine_Breaker

[실전](../evidence/reine-breaker/Reine-Azure-Gameplay.mp4) · [청룡 1/3 속도](../evidence/reine-breaker/Reine-Azure-Slow.mp4) · [프레임별 실전 수치](../evidence/reine-breaker/Reine-Azure-Gameplay.txt)

청룡 추가 전 별도 렌더 — [전후 비교](../evidence/reine-breaker/Reine-Breaker-Compare.mp4) · [연출 영상](../evidence/reine-breaker/Reine-Breaker-Preview.mp4) · [효과 없는 측면](../evidence/reine-breaker/Reine-Breaker-Side.mp4) · [프레임별 위치](../evidence/reine-breaker/trajectory.csv) · [로컬 작업본](../../../ArtSource/Animation/ReineBreaker/)

사용자 제공 영상 `_B2kZ3XubbQ` 시작부를 60fps로 분석했다. 두 차례의 세로 창 회전, 낮은 직선 찌르기, 얼굴 강조, 급상승, 사선 강하와 연속 폭발을 읽었다. 섬광 너머의 자세와 실제 타격 수는 화면에서 확정하기 어려워 레이네가 창을 쥐고 직접 내려찍은 후 수압으로 파동을 일으키도록 정했다.

`reien_fbx`와 `Spear1h`는 애니메이션 없이 가져왔다. Blender의 57개 제어 키에서 179프레임을 베이크했다. FBX 0은 레스트, 1~179가 실행 구간이다. 기존 투척 클립과 구매 동작은 사용하지 않았다. `AbilitySet_PlayerSpear` → `GA_PlayerSpear_Ultimate` → `Payload_Spear_Signature` → `Spear.Ultimate` → `Reine_WeaponMotions` → `Reine_Ultimate` → `Reine_Breaker.fbx`. 수평 이동은 클립, 상승·하강은 KCC가 맡는다. 무기 숨김과 투사체는 제거했다.

| 원본 60fps | 새 동작 30fps | 시간 | 동작·카메라·효과 | 판정 |
|---|---|---|---|---|
| 8~44 | 0~23 | 0~0.77초 | 낮춰 잡고 세로 회전, 물고리, 돌진음 | 없음 |
| 48~91 | 24~47 | 0.8~1.57초 | 창끝을 앞으로 뻗고 돌진, 잔상 | 26~38 이동 경로에서 23 |
| 99~171 | 48~86 | 1.6~2.87초 | 정면 두 번째 회전, 얼굴 클로즈업과 압축 | 없음 |
| 182~255 | 87~128 | 2.9~4.27초 | 창을 따라 청룡이 솟고 휘돌며 급강하. 실측 상승 5.29m | 없음 |
| 261~320 | 129~154 | 4.3~5.13초 | 창끝 고정, 물 폭발, 첫 충돌음과 마지막 파열음 | 129·136·143·154에서 26·12·12·68 |
| 336~361 | 155~178 | 5.17~5.93초 | 159까지 창끝 고정 후 뽑고 반동 흡수, 160·166 캔슬 시작, 168 카메라 복귀 | 없음 |

전부 명중할 때 피해·강인도 피해·파괴 피해 합계 141·34·22 유지. 비용과 쿨다운 유지. 5회 분배는 이번 연출을 위한 선택이며 상태 이상과 타격당 부가 효과는 실전 확인 대상이다.

[우슈 창술의 직선 찌르기](https://wushuontario.ca/?page_id=2462), [가속과 감속의 프레임 간격](https://www.animationmentor.com/blog/Slow-in-and-slow-out-the-12-basic-principles-of-animation/), [사쿠라이의 히트스톱 설명](https://www.youtube.com/watch?v=OdVkEOzdCPw)을 참고했다. 길이와 시간은 레이네에 맞춰 정했다.

- 23프레임에 무릎을 접고 뒷손을 당긴 뒤 앞손을 따라 창대를 밀어낸다. 양손 기준점 간격은 23→27프레임에서 57→7cm다. 26~34프레임 창끝 높이의 최대 편차는 9.9→2.4cm로 줄었다. 129~159프레임에는 창끝을 지면 위 1.2cm에 고정하고 몸을 뒤늦게 일으킨다. 수치는 Blender 좌표 기준이다.
- 파지 이벤트의 무기 로컬 Y축 배율을 처음 10프레임 동안 1→1.54로 조절해 창 길이를 1.37→2.11m로 늘리고 166~178프레임에 복구한다. 착지 판정과 효과 중심을 전방 1.25→1.61m로 이동했다. 반경은 유지했다. 첫 찌르기·착지·마지막 파열 적중 시 각각 60·85·105ms 동안 8% 속도를 적용한다.
- 이전 프리뷰 세 편은 레이네 모델로 별도 렌더했다. 연출 영상의 배경과 물 효과는 시각화했고 효과음은 게임 음원을 합성했다. 적중 감속은 2·2·3프레임 정지로 근사했다. 무음 측면은 원속도이며 비교 영상은 원속도 뒤 찌르기와 착지를 1/3 속도로 반복한다. 위치표는 미터 단위이며 Z가 높이다.
- 세 영상 전체 디코드, FBX 재임포트 골반 오차 0.003mm 미만, 이벤트 30개 참조·시간, 판정 5회와 합계를 확인했다. Unity 휴머노이드 30fps·5.933334초 확인. Unity에서 레이네 정의부터 창 궁극기 페이로드까지 세 참조와 `Spear.Ultimate` 실행 키, 플레이어 모델부터 전용 모션·카메라·물 효과까지의 직접 참조를 각각 조회했다. 모션 이벤트 30개가 로드되고 길이 곡선 중간값은 1.54다. 임포트된 RootT.z는 시작 0.033, 1.5초에 3.031, 4.3초에 5.540을 기록했다. 실제 지형 이동과 워프는 별도 확인 대상이다. Combat 테스트 프로젝트 컴파일 오류 0, 경고 26건. Unity EditMode WeaponGripOffsetTests 5/5 통과. 이전 SignatureAbilityDataTests 11/14 통과, 대검·채찍 빈 시퀀스와 유라·라온 기대값 불일치 3건은 재검사하지 않았다.
- 2.90~4.367초에 공중 물고리를 청룡으로 교체했다. Hovl Studio의 프로젝트 보유 DragonHead.fbx를 사용했다. 물줄기와 뿔·수염을 더하고 26개 본으로 휘어지는 궤적을 만들었다. 액터에 부착한 전용 애니메이션으로 창의 회전 시점에 맞춘다. 적중 판정은 추가하지 않았다. 창끝과 용 머리는 각각 움직인다.
- 첫 실전에서 지면과 카메라 충돌로 시점이 발밑으로 밀려 창 스냅샷에서만 충돌을 껐다. 물 효과에서 GrabTexture 오류가 발생해 Stylized VFX Shuriken의 원본 재질을 보존하고 전용 복제본 12개에 대응 URP 셰이더를 연결했다. 회전과 얼굴 구도, 급강하 카메라를 조정했다. 청룡 셰이더 오류 0. 에셋 이름 경고 3건은 이름 일치 후 재촬영했다.
- RiverBasin4km 격리 Play에서 해금·편성·시간·위치·게이지를 조정하고 3.65m 앞에 훈련 표적을 소환했다. 가상 게임패드 SkillUltimate 입력으로 발동했다. 활성 플레이어에서 Spear.Ultimate → Reine_Ultimate → Reine_Breaker.fbx 경로 확인. 마지막 촬영에서 게이지 100→0, 표적 HP 873.44→744.71로 다섯 번 감소, 창 1→1.54→1배, 시야각 55도 복귀와 대기 상태, 활성 청룡 0개, 새 오류·경고 0건을 확인했다. 원속도 228프레임과 느린 재생 180프레임을 전체 디코드했다. 둘 다 720p 30fps 무음 게임 카메라 캡처로 HUD를 제외했다.
- 사용자 테스트 대기. 창 궁극기를 좁은 벽 옆과 경사면에서 발동해 지형·동료가 인물과 청룡을 가리는지, 착지 창끝과 양손 정렬, 타격감·사운드·취소 후 잔류를 확인한다. 장시간 성능은 미측정이다. FBX·MotionSet·청룡과 전용 재질은 Git 제외 경로라 로컬 ArtSource에도 메타와 함께 보존했다.

### 이전 시안 Reine_Tide

제공 영상 `_B2kZ3XubbQ`의 0~6.2초에서 창 회전, 얼굴 강조, 수직 상승과 사선 강하를 참고했다. 레이네는 기존 물 속성 단발 투척을 유지한다. 선행 돌진과 연타 피해는 추가하지 않았다. `Player.Spear.Ultimate` → `Payload_Spear_Signature` → `Spear.Ultimate` → `Reine_WeaponMotions` → `Reine_Ultimate` → `Reine_Tide`. 원본·피해·비용·쿨다운 및 0.4~0.85초 회전 워프 유지. [로컬 백업과 원본 프레임 대응표](../../../ArtSource/Animation/ReineLeapThrowRebuild/Tide/)는 Git 제외 대상이다.

| 30fps 기준 | 시각 | 동작과 이벤트 |
|---|---|---|
| 0~25 | 0~0.85초 | 창 준비, 얼굴 패널을 줄이고 0.72초부터 전용 카메라 |
| 26~44 | 0.85~1.47초 | 위로 11.2m/s, 회전 360도, 물고리. 중력 45 기준 1.55초에 3.92m 예상 |
| 41~51 | 1.37~1.70초 | 얼굴과 창을 당기는 자세 강조 후 목표 방향으로 전환 |
| 55 | 1.833초 | 원본 43프레임. 창 숨김과 투사체 1개 생성 동시 |
| 64 | 2.133초 | 0.3초 비행 후 반경 3.5m 단발 폭발 예상. 기존 착탄 키에 물 효과 연결, 사운드 변경 없음 |
| 66~100 | 2.2~3.35초 | 예상 착지, 2.85초 창 복원·카메라 종료·첫 캔슬, 3.05초 두 번째 캔슬 |

[연출 프리뷰](../evidence/reine-tide/Reine-Tide-Preview.mp4) · [측면 프리뷰](../evidence/reine-tide/Reine-Tide-Side.mp4)는 720p 30fps 101프레임 무음이다. Blender에서 레이네와 창 FBX에 Skill02와 Item_Throw_1을 다시 맞추고 같은 리타임과 계산 높이를 적용했다. 배경·카메라·물 효과·6m 표적 궤적은 별도 렌더이며 실제 Unity 화면과 차이가 있다. 측면은 효과 제외. 후시녹음과 재생 속도 편집 없음.

Unity에서 초기 클립·프리팹 임포트, MotionSet 직접 참조, 카메라 8개 샷 및 모델 손·머리 위치 샘플 확인. 기존 라온 일시정지 세션 유지 중 격리 렌더에서 PreviewRenderUtility 오류 후 Camera.Render 호출 중 MCP 연결 단절. Editor 강제 종료·재시작 없음. 이후 33→34프레임 회전 부호 보정, 연속 쿼터니언 내적 최솟값 0.956, 관리 참조 15쌍과 발사 1회, 영상 전체 디코드 통과. 최종 재임포트, EditMode·워프·임팩트 검사, 실제 창끝·착지·카메라 복귀·효과음·대상별 HP 및 인게임 촬영 미검증. 사용자 테스트 대기.

### 이전 적용본 Reine_LeapThrow 기록

설계 요구: 창끝·목표 정렬 → 반대 손을 떼고 창을 머리 뒤로 싣기 → 도약하며 골반·가슴 역회전(활 모양) → 골반→가슴→팔꿈치→손 순서 투척 → 놓은 뒤에도 팔·몸통이 목표 쪽으로 따라감 → 착지로 회수. 손 위치·발사 프레임 이동만으로 완료 금지.

### 원본 조사 (2026-11-26, Blender MCP)

레이네 창 MotionSet이 쓰는 원본은 모두 Frank Spear 팩(`Frank_SlashPack_Spear/FBX_Animation`)이다. 이 팩에는 투척 동작이 없다. 투척 원본은 RPG Animations Pack `Item_Throw_1/2`와 Platform `Stander@Sub_Throw1`뿐이다. Blender 5.2에서 6개를 가져와 30Hz로 골반·오른손 위치와 분절별 각속도 최고 시점을 쟀다. 투척 판정 기준은 설계의 순차 가속 여부다.

| 원본 | 길이 | 동작 | 각속도 최고 시점(골반→가슴→위팔→손) |
|---|---|---|---|
| `Item_Throw_1` | 2.00초 | 한 발 내딛는 오버핸드 투척, 깊은 팔로스루, 전진 0.6m | 0.73 → 0.87 → 0.87 → 0.87 (골반 선행, 팔·손은 30Hz에서 동시) |
| `Item_Throw_2` | 1.33초 | 제자리 짧은 투척 | 0.43 → 0.60 → 0.60 → 0.60 |
| 창 `Skill02` | 2.67초 | 웅크림 → 큰 도약 → 내려찍기 → 착지 회수. 높이가 본에 구워짐(Unity 골반 최고 3.23m) | 가슴·위팔·손 1.12~1.15 동시(투척 아님) |
| 창 `Skill01` | 2.00초 | 낮은 직선 찌르기 | 1.03~1.05 동시 |
| 창 `Skill03` | 3.00초 | 다단 찌르기 후 도약 내려찍기 | 다단 피크 |
| `Sub_Throw1` | 0.8초 | Biped 리그, 스케일 불일치 | 제외 |

### 1차 후보 영상

`output/ultimate-redesign/reine-candidates/`: A Item_Throw_1 · B Item_Throw_2 · C 창 Skill02 · 현재 GripRevision · 동시 비교 2×2(좌상 A, 우상 B, 좌하 C, 우하 현재. 짧은 클립은 끝 프레임 유지). 프레임 시트는 같은 폴더의 `*_sheet.png`. 720px, 30fps, 실제 `PlayerModel_Reine` + Spear(ParentConstraint 오프셋을 매 프레임 수동 적용), 정면 3/4 고정 카메라, 1m 바닥선. C만 도약 높이 때문에 화각을 52°로 넓혔다(나머지 34°). FX·KCC·MotionWarp·컷인 미실행. Play 중인 Editor에서 PreviewRenderUtility 격리 장면으로 렌더했고 Play는 건드리지 않았다.

알려진 한계(후보 비교 자료일 뿐 미술 인수 아님):
- 모든 원본은 원본 그대로다. 창은 손에 붙어 있고 놓지 않는다. 손가락 열림·무기 숨김·재파지는 채택 뒤 소품 레이어로 저작한다.
- A·B는 한손 물건 던지기라 준비 자세에서 창이 머리 뒤로 가로놓인다(대기 자세 기준 그립 오프셋). 창끝이 목표를 향하는 손목 보정과, 왼손이 창끝으로 조준하다 떼는 동작이 원본에 없다. 창 대기 자세에서 시작하는 블렌드도 필요하다.
- C의 높이는 본에 구워져 있어 실행 시 KCC 도약과 이중 상승이 된다. 쓰려면 루트 높이를 빼고 KCC가 높이를 맡게 해야 한다.

### 2차: 도약 조준 투척 합성·실행 연결 (2026-11-26, 사용자 지시 "도약 + 짚어던지기 구현 완료까지")

**합성 방식.** 리그가 다른 두 원본(Frank 74본, RPG 68본)을 리타깃 오차 없이 잇기 위해 Unity Humanoid 근육 공간에서 합성했다. Blender MCP는 원본 측정(순차 가속 판정)과 검수 보조에 썼다. 근육 값은 원본 그대로 쓰고 구간 리타임·가중 블렌드만 했다. 절차 저작은 투척 손목 방향 보정과 해제 순간 오른손 손가락 열림뿐이다. 재현 코드는 [`Tools/UltimateRedesign/BuildReineLeapThrow.cs.txt`](../../../Tools/UltimateRedesign/BuildReineLeapThrow.cs.txt)(MCP `execute_code` 본문)다.

| 출력 시각 | 하체(다리 근육) | 상체·몸통 회전 |
|---|---|---|
| 0~0.75초 | `Skill02` 0~0.36 웅크림 | `Skill02` 양손 창끝 조준 |
| 0.75~0.85 | `Skill02` 0.36~0.50 추진 | 0.70~0.90 `Item_Throw_1`로 전환 |
| 0.85~1.58 공중 | `Skill02` 0.50~0.92 체공 | `Item_Throw_1` 0.40~0.73 창 싣기(감속) → 0.73~0.87 투척(원속) |
| 1.433 해제 | | 손 속도 최고 13.2m/s @1.433 |
| 1.44~1.82 낙하 | 1.58~1.82 `Item_Throw_1` 런지 다리로 전환(착지 뻗기) | `Item_Throw_1` 0.87~1.00 팔로스루가 낙하 내내 목표로 이어짐 |
| 1.80 착지 | `Item_Throw_1` 1.00 런지 최저가 1.82에 오도록 대응 | |
| 1.82~2.95 | `Item_Throw_1` 1.00~2.00 흡수 → 일어섬. 다리는 끝까지 이 보폭 유지 | 2.25~2.60 `Skill02` 2.25~2.67 양손 창 대기로 복귀 |

- 오른손 손가락은 해제 전까지 `Skill02`의 자루 파지를 유지한다(`Item_Throw_1`은 작은 물건 파지).
- 높이: 매 프레임 가장 낮은 발을 `Skill02` 첫 프레임 서기 발 높이(0.017m)에 맞췄다. 원본에 구워진 도약 높이는 남지 않으며 높이는 KCC가 맡는다. 클립 설정은 기존 실행본과 같다(XZ·Y·회전 모두 포즈에 굽기).
- 수평: 끝 프레임이 캡슐 원점이 되도록 원본 간 차이(0.97m)를 체공 구간 강체 이동으로 흡수했다. 접지 구간은 디딘 발끝을 고정하도록 몸 XZ를 보정했다(웅크림은 앞에서, 착지~끝은 끝에서 거꾸로). 그 차이도 체공 구간에서 메운다. 착지 뒤 디딘 왼발 속도는 1.87~2.93초 동안 0이다. 남은 접지 미끄럼 최대 0.375m는 0.37초에 생긴다. 원본 창 모캡이 도약 보폭으로 발을 모으는 낮은 스텝이며, 원본에도 같은 동작이 있다.
- 1차 연결본의 결함 두 가지를 고쳤다. 하나는 런지 최저가 공중 1.62초(이론 높이 약 1.15m)에 오던 문제이고, 다른 하나는 선형 보정으로 접지 발이 0.28~0.38m, 끝 블렌드에서 약 1m 미끄러지던 문제다. 착지 직전 다리 전환은 0.24초로 늘려 발끝 속도를 13.5 → 8.1m/s로 낮췄다(공중 구간).
- 손목: 0.80~1.44초 창끝(+Y, 히트박스 중심 +0.28·위쪽 끝이 더 넓음으로 판정)이 싣기 때 앞·위(0,0.25,1), 해제 때 앞·아래(0,-0.35,1)를 향하도록 오른 전완 비틀기·손목 두 축을 탐색했다. 최대 오차 131.4° → 5.7°. 탐색 뒤 3탭 평활했다.
- 클립: `Assets/07.Animations/Player/UltimateRedesign/Reine_LeapThrow.anim` GUID `9a8ea1f0d73983946846a5333850182f`, 2.95초, 30fps, 근육 95 + RootT/RootQ. 저장 클립 재샘플과 합성 포즈의 골반 위치 차이 0. IK 목표 커브는 넣지 않았다(공격 중 발 IK 비활성). 기존 `Reine_GripRevision.anim`은 보존했다.
- 영상: 도약 투척 · 시트 · 렌더 입력값. 실제 모델·창. 에셋의 AddForce·중력 이벤트 값으로 계산한 KCC 이론 궤적(정점 1.35초 1.8m, 착지 1.80초)을 모델 위치에 적용했고, 에셋의 창 숨김 1.433~2.45초를 반영했다. 빨간 원은 6m 앞 목표 표시다. KCC·투사체·FX를 실제로 실행한 것은 아니며, 리드는 주요 프레임만 확인했다(영상 전체 재생 검수 아님).

**실행 연결.** `Reine_Ultimate.asset`의 클립을 교체하고 이벤트 12개를 새 동작에 맞췄다. 이벤트 수·종류, 투사체 정의·피해·targetMode, Ability/Payload/MotionKey, 비용·쿨다운은 바꾸지 않았다. 백업: [변경 전](../../../ArtSource/Animation/ReineLeapThrowRebuild/Before/) sha256 `79c00268…`, [변경 후](../../../ArtSource/Animation/ReineLeapThrowRebuild/After/) 에셋 `251a71d7…`·클립 `94b080cc…`.

| 이벤트 | 이전(초) | 변경(초) | 비고 |
|---|---|---|---|
| 도약 AddForce(위) | 0.867, 6.353 | 0.85, 7.2 | 정점 0.5초 뒤 1.8m |
| 상승 중력 | 0.867~1.433, ×0.2491 | 0.85~1.35, ×0.32 | 유효 중력 45×배율 기준 |
| 하강 중력 | 1.433~2.3, ×0.1065 | 1.35~2.10, ×0.3951 | 이론 착지 1.80초. 체공 1.43→0.95초 |
| 투사체 발사 + 창 숨김 | 1.633 | 1.433 | 손 속도 최고 프레임 |
| 창 복원 + 손 섬광 | 2.8 | 2.45~2.70 | 양손 파지 복귀 블렌드 중간. 2.40에서는 창이 손에서 늘어진 자세라 늦춤 |
| 도약 카메라 | 0.867~1.524 | 0.85~1.433 | |
| 발사 카메라 | 1.633~1.808 | 1.433~1.608 | |
| 얼굴 컷인 | 0~3.6, 유지1.1 | 0~2.95, 유지0.85 | 0.24+0.85+0.3=1.39초에 끝나 1.433 발사를 가리지 않음 |
| 캔슬 창 2종 | 2.96 / 3.28~3.6 | 2.45 / 2.65~2.95 | 창 복원과 같은 시각부터 |
| 파지 보정 | 0~3.6 | 0~2.95 | |

**검증.**
- EditMode `SignatureAbilityDataTests` + `WeaponAimTests` 29/29 통과(발사=숨김 동시, 캔슬은 발사 뒤, 중력 구간 비중첩 포함).
- MotionWarp `TryValidateMappedProfiles` 통과(미매핑 경고 12건은 라온 때와 같은 기존 모션), MotionImpact 전체 빌드 검증 통과. [원문](reine-rebuild/final-validate.txt). 레이네 궁극기에는 MotionWarp 이벤트가 없다.
- 위 테스트와 두 검증은 최종 클립·이벤트(창 복원 2.45초)로 다시 실행해 같은 결과를 얻었다. Console 오류 0. 검사는 Play가 꺼진 상태에서 실행했다. 그 사이 사용자가 Play를 오가며 MCP 연결이 몇 차례 끊겨 재실행했다.
- git 상태: 이 작업의 추적 파일 변경은 문서 2개(이 문서, 전투 위키)뿐이다. MotionSet·클립은 `.gitignore` 대상이라 백업으로 관리한다. 작업 중 보인 RiverBasin4km 씬과 월드 문서 3개의 변경은 같은 시간대(21:46~21:47)의 다른 강변 분지 작업이며 건드리지 않았다. `InitTestScene07609c79…`는 작업 전부터 있던 파일이다.
- 미수행: PlayMode 실전(KCC 실제 높이·착지 시점, 투사체 비행·착탄, 카메라), Player/Addressables 빌드.

알려진 위험(판정 아님): 실제 KCC 착지가 이론값 1.80초보다 빠르거나 늦으면 런지와 접지가 어긋날 수 있다. 가속 투척이 0.14초로 짧아 실제 카메라에서 읽히는지 확인이 필요하다. 클립 끝 보폭은 투척 원본의 서기 보폭이라, 대기 전환 블렌드에서 발이 움직일 수 있다.

### 3차: 착탄점 조준 IK·회전 워프 (2026-11-26, 사용자 피드백 "창을 되게 멀리 던지는 것처럼 보임")

**원인.** 투사체는 이미 보조 대상 발밑(없으면 정면 8m)을 지면에 투영한 점으로 날아간다(`TargetPosition` + `projectTargetToGround`). 몸은 원본 투척 그대로 수평 앞을 향한다. 측정(KCC 이론 궤적, 6m 앞 지면 목표)에서 해제 순간 창 축과 착탄점 사이 오차는 26.6°였다. 해제 뒤 팔로스루에서는 손목이 꺾여 창 축이 목표에서 75° 넘게 벗어나 기존 조준 가중치가 0이 되고, 팔은 착탄점보다 최대 43° 위를 가리켰다. 기존 `WeaponAimController`(발사·타격 구간에 가슴·팔을 돌려 무기 축을 목표에 맞추는 런타임 IK)는 지면 투영 발사를 조준 대상에서 제외하고 있었고, 레이네 발사 이벤트는 `suppressWeaponAim`도 켜져 있었다.

**검토 결론.** 위아래 조준은 런타임 IK, 수평 방향은 MotionWarp 회전으로 나눈다. MotionWarp 이동으로 도약 거리를 당기는 방식은 이 클립이 루트 XZ를 포즈에 굽고 높이를 KCC가 맡는 구조라 맞지 않아 제외했다. 클립에 고정 각도를 구우면 목표 거리마다 어긋나므로 쓰지 않았다.

**코드(옵트인, 기본값은 기존 동작).**
- `SpawnProjectileEvent.aimPoseAtResolvedTarget` 추가. 켜면 지면 투영·TargetPosition 발사에서도 자세 조준을 하며, 조준점은 발사와 같은 규칙(오프셋 + 지면 투영)으로 구한다. 대상이 없으면 정면 폴백 거리의 지면점을 쓴다. 발사 방향 계산(`TryResolveWeaponAim`)은 바꾸지 않았다. 조준 판정은 `UsesWeaponAimPose`로 한곳에 모았다.
- `WeaponAimController`: 옵트인 투척은 발사 뒤 손을 떠난 무기 축 대신 어깨→손 방향을 조준한다(팔로스루). `WeaponAimSettings.offHandGripDistance` 추가: 0(기본)이면 기존처럼 반대손이 항상 주손을 따르고, 0보다 크면 반대손이 무기 축에서 그 거리 안일 때만 따른다.
- 영향 측정: 레이네 일반 창 조준 이벤트 17건의 반대손-축 거리는 최대 0.146m라 레이네 값 0.3에서도 동작이 같다. H09 지팡이 22건 중 19건은 반대손이 축에서 0.44~0.92m 떨어져 있는데도 기존 규칙으로 주손을 따라간다. H09는 기본값 0이라 바뀌지 않으며, 의도된 동작인지는 범위 밖이라 확인하지 않았다(보고만 함).

**데이터.**
- `Reine_Ultimate` 발사 이벤트: `suppressWeaponAim` 0, `aimPoseAtResolvedTarget` 1, 조준 블렌드 0.20/0.12 → 0.30/0.35초(해제 전 싣기~투척, 해제 뒤 착지 직전까지 팔로스루).
- 회전 전용 MotionWarp 0.40~0.85초 추가(라온 궁극기 워프 설정 복제: 이동 가중치 0, 회전 1, 최대 8m). 도약 전 웅크림 동안 목표 방향으로 몸을 돌린다.
- `PlayerModel_Reine.prefab` `_weaponAim.offHandGripDistance` 0.3(한 줄 추가). 조준 각도 한계(팔 30°, 가슴 10°×0.3)는 일반 창 공격과 공유하므로 바꾸지 않았다.
- 백업: [조준 전](../../../ArtSource/Animation/ReineLeapThrowRebuild/BeforeAim/) 에셋 `251a71d7…`·프리팹 `add91789…`, [최종](../../../ArtSource/Animation/ReineLeapThrowRebuild/After/) 에셋 `f120615d…`·프리팹 `a5a7db5e…`.

**효과 측정(미리보기 재현).** 미리보기 렌더는 런타임 IK 콜백을 실행하지 않으므로, 컨트롤러와 같은 `WeaponAimMath`와 모델 설정값으로 가슴·팔 보정을 프레임마다 재현했다.

| 목표(앞 지면) | 해제 순간 창 축 오차 | 팔로스루(1.43~1.70초) 팔-착탄점 최대각 |
|---|---|---|
| 6m | 26.6° → 0.0° | 43° → 21° |
| 3.5m | 30.8° → 0.0° | 57° → 42°(팔 보정 한계 30°에 걸림) |

영상: 보정 전·6m·3.5m 나란히 · 6m · 3.5m · 측정 원문. 정면 3/4 카메라라 위아래 각도 차이가 화면에서 크게 보이지 않는다. 회전 워프는 미리보기에 반영되지 않았다.

**검증.** 컴파일 오류 0(새 직렬화 필드라 일반 컴파일). EditMode `WeaponAimTests`(옵트인·억제 우선·폴백 조준점 신규 검사 포함) + `SignatureAbilityDataTests` + `KatanaMotionWarpTests` 63/63 통과. MotionWarp 누락 프로필 준비 후 `TryValidateMappedProfiles` 통과(미매핑 경고 12건은 기존 모션), MotionImpact 전체 검증 통과 [원문](reine-rebuild/aim-warp-validate.txt). 미수행: PlayMode 실전(실제 IK·워프·보조 대상 선택), Player 빌드.

남은 판단(판정 아님): 3.5m처럼 가까운 목표는 팔 보정 한계 30° 때문에 팔로스루가 여전히 목표보다 약 40° 위를 가리킨다. 더 내려야 하면 이벤트별 조준 한계 덮어쓰기를 추가하거나, 클립 팔로스루 자체를 더 아래로 재저작해야 한다. 지금은 일반 창 공격과 공유하는 한계를 유지했다.

### 사용자 실전 확인 (레이네)

| ID | 확인 | 실패 기준 |
|---|---|---|
| N01 | 적 하나를 5~8m 앞에 두고 사용 | 웅크려 창끝 조준 → 도약 → 공중에서 창을 머리 뒤로 싣기 → 던짐 → 착지 → 창 대기가 끊기지 않아야 한다. 이중 상승·공중 정지면 실패 |
| N02 | 투척 순간 | 창끝이 목표 쪽을 향한 채 손에서 떠나야 한다. 창이 옆으로 누워 날아가 보이거나 발사보다 먼저 사라지면 실패 |
| N07 | 가까운(3~4m)·먼(7~8m) 적, 적 없음 | 웅크리는 동안 몸이 적 쪽으로 돌고, 던지는 팔과 팔로스루가 적 발밑 쪽으로 내려가야 한다. 창이 적보다 훨씬 먼 곳을 향해 던져지는 것처럼 보이거나, 해제 순간 팔이 튀거나, 왼팔이 오른팔에 끌려가면 실패 |
| N03 | 착지 | 착지 순간 런지로 무게를 받아야 한다. 발이 땅에 박히거나 뜨거나, 착지 전에 런지가 먼저 오면 실패 |
| N04 | 얼굴 컷인·카메라 | 컷인이 발사 전에 사라져야 한다. 도약·발사 카메라가 캐릭터와 착탄점을 놓치면 실패 |
| N05 | 경사·벽 앞·무타깃 | 지형 아래 착탄, 벽 관통, 창 미복구면 실패 |
| N06 | 종료 직후 이동·회피·교대 | 입력이 막히거나 창이 숨은 채 남으면 실패 |

결과 회신: `ID / 통과·실패 / 증상`.

### 1차 리드 제안 (이력)

리드 제안(판정 아님): 순차 가속을 갖춘 원본은 A뿐이다. 설계 전체(도약 투척)는 원본 하나로 나오지 않는다. 다음 조합을 Blender에서 레이네 리그(`Spear_RestBind.fbx`)로 리타깃해 만드는 것을 2차 후보로 제안한다: 창 대기 → C의 웅크림·도약 하체(루트 높이 제거, KCC 담당) + A의 상체 투척 궤적 → A의 팔로스루 → C의 착지 회수. 지상판(A + 창 대기 블렌드 + 손목·창끝 보정)도 함께 만들어 비교한다.

## 설아 (Bow)

### 현재 상태

[설계](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#설아-단발-착탄)와 [파티 데이터](../../../Assets/10.Datas/Party/PartyMemberData.asset)의 자연 속성에 맞춰 설아 전용 효과 세 개를 수정했다. [만작](../evidence/seola-airshot/SeolA-Nature-Draw.jpg)에서 잎이 금빛 화살촉으로 모이고 한 발이 연두색 궤적을 남긴다. 땅에 박힌 화살에서 [폭발](../evidence/seola-airshot/SeolA-Nature-Burst.jpg)이 일어나며 바닥에 잎맥이 펼쳐지고 작은 잎이 위와 바깥으로 흩어진다. 구매 원본과 속성 판정은 유지했다.

- [Blender 편집본](../../../ArtSource/Animation/SeolARebuild/DrawHold/SeolA_DrawHold.blend)과 [전달값](../../../ArtSource/Animation/SeolARebuild/DrawHold/transfer.txt) 기준 30fps 0~111프레임. 당기는 구간을 10프레임 늘리고 [근접 카메라](../../../Assets/10.Datas/Camera/SnapShot/SeolA_SpinDraw.asset)를 0.53초에서 0.87초로 연장했다. 71프레임 발사, 80프레임 지면 도달, 84프레임 폭발과 반경 4m 단발 피해, 카메라 진동을 맞췄다. [궁극기 모션 제작](../../../.claude/skills/uplayground-ultimate-animation/SKILL.md)에 이 작업의 프레임 대조 예시를 수록했다. Blender 원본과 GripRevision 효과 프리팹은 저장소 제외 경로에 있다.
- RiverBasin4km 격리 Play 20261218_131650_460에서 설아 교대와 게이지 충전, 해골 궁수 한 명 소환 후 LockOn과 SkillUltimate 입력. [기록](../evidence/seola-airshot/SeolA-Nature-frames.txt)의 첫 열은 원본 프레임, 이어서 발사체 ID와 상대 위치(m), 주변 적 ID와 HP다. 129~141에 발사체 하나, 138~141에 동일 위치, 142에 HP 104.5 → 0과 화면 피해 120을 확인했다. 로딩 시 Terrain_1_4 나무 ID 불일치 오류 1건, 촬영 중 logMark 26 유지.
- [실전](../evidence/seola-airshot/SeolA-Nature-Gameplay.mp4)과 [동시 촬영한 측면 모션](../evidence/seola-airshot/SeolA-Nature-Side.mp4)은 원본 44~223프레임, 720p 30fps 6초. 측면은 캐릭터 중심이라 착탄점이 화면 밖이다. 무음 Editor에서 촬영해 프리팹의 폭발음만 142프레임에 별도로 맞췄다. 두 영상 전체 디코딩 통과. 효과 교체 전 궁극기 데이터 EditMode 14/14 통과. 다중 표적과 벽 주변 시야, 실제 사운드 믹스와 연출 체감은 사용자 테스트 대기. Player 빌드 미수행.

### 이전 단발 착탄 기록

[설아 단발 착탄 설계](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#설아-단발-착탄)에 맞춰 화살비를 실행 경로에서 제외했다. 회전 도약과 만작 클로즈업을 유지하고 [클립](../../../Assets/07.Animations/Player/UltimateRedesign/SeolA_SpinShot.anim)의 장전용 화살을 해제 시점에 숨긴다. [MotionSet](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/SeolA_Ultimate.asset)과 [활 궁극기](../../../Assets/10.Datas/Ability/Migrated/PlayerBowAttackData/GA_PlayerBowAttackData_Ultimate.asset)가 같은 [발사체](../../../Assets/10.Datas/Projectile/Signature/Projectile_SeolA_Dive.asset)를 가리킨다.

- 61프레임에 AirShotArrow에서 [화살 한 발](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/SeolA_DiveArrow.prefab)을 쏜다. 비행 중 접촉을 무시하고 10프레임 뒤 목표 지면에서 [착탄 효과](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/SeolA_DiveImpact.prefab)와 반경 4m 피해를 한 번 발생시킨다. 기본 피해 139, 경직 417, 브레이크 149는 기존 여섯 타의 합이다. 실제 수치는 방어와 타격별 보정에 따라 달라진다. 화살 메시와 Cartoon FX Remaster 재질을 재사용했다.
- RiverBasin4km 격리 Play 20261218_001504_498에서 설아 해금·교대와 게이지 충전, 해골 궁수 한 명 소환 후 SkillUltimate 입력. [프레임 기록](../evidence/seola-airshot/SeolA-Dive-frames.txt)은 원본 프레임 번호, 발사체 ID와 플레이어 기준 위치(m), 적 ID와 HP 순이다. 89~98프레임에 발사체 하나가 보이고 99프레임에 HP 129.4 → 0, [피해 숫자 136](../evidence/seola-airshot/SeolA-Dive-Impact.jpg)을 확인했다. 촬영 중 logMark 16 이후 오류·경고 0건. 로딩 중 Terrain_1_4 나무 ID 불일치는 별도 문제다.
- [실전](../evidence/seola-airshot/SeolA-Dive-Gameplay.mp4)과 [측면](../evidence/seola-airshot/SeolA-Dive-Side.mp4)은 원본 18~161프레임, 720p 30fps 무음, 합계 7.72MB. 두 영상 디코딩 통과. [궁극기 데이터 EditMode](../../../Assets/Tests/EditMode/Ability/SignatureAbilityDataTests.cs) 14/14 통과. 여러 적 동시 피격과 이동 표적·벽 주변 카메라, 피격 취소는 사용자 테스트 대기. Player 빌드 미수행.

### 이전 회전 사격 기록

기존 공중 사격은 도약 높이와 역동성이 부족하다는 사용자 피드백으로 교체했다. [넥슨 공지](https://mabinogi.nexon.com/page/news/notice_view.asp?id=4890851)의 트라이 어설트는 직선 공격을 최대 세 번 잇는 기술이다. [프로젝트 설계](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#설아-단발-착탄)는 한 발로 목표 주변에 화살비를 유도한다.

- [Blender 작업본](../../../ArtSource/Animation/SeolARebuild/SpinShot/SeolA_SpinShot.blend)과 [전달값](../../../ArtSource/Animation/SeolARebuild/SpinShot/transfer.txt)은 구매 모캡 Bow_Attack_Jump_F_InPlace의 원본 프레임, 하향 회전, 추가 높이, 수직축 회전, 기울기를 기록한다. 각도 단위는 rad, 높이는 m다. [실행 클립](../../../Assets/07.Animations/Player/UltimateRedesign/SeolA_SpinShot.anim)은 30fps 0~101프레임이다. 반대로 24도 몸을 실었다가 35프레임까지 정면 기준 한 바퀴를 완성한다. 60프레임의 화살 뒤끝은 모델 기준 2.68m에서 4.91m로 높아졌다. KCC 접지는 유지한다.
- [MotionSet](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/SeolA_Ultimate.asset)의 [카메라](../../../Assets/10.Datas/Camera/SnapShot/SeolA_SpinDraw.asset)는 0.2~2.7초에 상승과 만작, 발사 후 전장을 보여 준다. [화살 효과](../../../Assets/03.Prefabs/Effects/Signature/GripRevision/SeolA_SpinCharge.prefab)는 AirShotArrow에 1.1~2.4초 부착한다. Cartoon FX Remaster의 flare add와 proc glow soft add 재질을 사용했다. 61프레임에 시위를 놓고 0.6초 뒤 첫 피해가 들어간다. 화살의 짧은 비행은 클립에 구운 연출이며 실제 피해 지점은 기존 목표 탐색과 반경 4m 화살비가 담당한다.
- 첫 촬영에서 시위가 눈을 가리고 잔광이 점선으로 끊겨 시점과 입자 밀도·감쇠를 수정했다. RiverBasin4km 격리 Play 20261218_000655_581에서 설아 해금·교대, 게이지 충전, 9m 전방 해골 궁수 둘 소환 후 SkillUltimate 입력으로 [실전](../evidence/seola-airshot/SeolA-Spin-Gameplay.mp4) · [측면](../evidence/seola-airshot/SeolA-Spin-Side.mp4) · [만작](../evidence/seola-airshot/SeolA-Spin-Draw.jpg)을 확인했다. 720p 무음 30fps 165프레임 각각 전체 디코딩 통과, 영상 합계 10.14MB. 로딩 중 Terrain_1_4 나무 ID 불일치 1건, 촬영 중 logMark 9 이후 오류·경고 0건. 모션 이벤트 9개 시간 범위와 에셋 GUID 연결 검사 통과.
- 사용자 테스트 대기. 근거리·이동 표적의 시각 궤적, 벽 근처 카메라 가림, 피격·취소·교대를 확인한다. 별도 EditMode·MotionWarp·MotionImpact 재검사와 Player 빌드는 미수행이다.

### 이전 공중 사격 기록

[설계](../../../Assets/docs/design/combat/player/ULTIMATE_MOTION_REDESIGN.md#설아-단발-착탄) 반영. [넥슨 알케믹 스팅어 공지](https://mabinogi.nexon.com/page/news/notice_view.asp?id=4890851)의 트라이 어설트를 참고했다. 도약과 공중 장전, 하향 단발은 사용자 요청에 맞춰 구성했다.

- [Blender 작업본](../../../ArtSource/Animation/SeolARebuild/AirShot/SeolA_AirShot.blend)에서 구매 클립 `Bow_Attack_Jump_F_InPlace`를 0~79프레임으로 편집했다. [전달값](../../../ArtSource/Animation/SeolARebuild/AirShot/transfer.txt)은 각 프레임의 원본 프레임 번호·하향 회전(rad)·추가 높이(m)다. 동일 모캡의 Unity 휴머노이드 커브에 적용하고 [설아](../../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_SeolA.prefab)의 왼손 제약과 오른손 중지를 기준으로 시위와 장전 화살을 베이크했다.
- [클립](../../../Assets/07.Animations/Player/UltimateRedesign/SeolA_AirShot.anim) · [MotionSet](../../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/SeolA_Ultimate.asset) · `Bow.Ultimate`. 2.633초, 44프레임에 해제. 공중 이동은 포즈에만 적용해 KCC는 접지 상태다. 화살 메시는 해제 직후까지 보여 준다. 적까지 비행하는 충돌체는 없으며 기존 목표 지점 화살비가 반경 4m에 0.6초 후부터 0.3초 간격으로 최대 6회 피해를 준다. 컷인을 0.53초로 단축했다.
- RiverBasin4km 격리 Play `20261217_234412_910`에서 설아 해금·교대, 게이지 충전, 9m 전방 해골 궁수 둘 소환 후 SkillUltimate 입력. [기본 화면](../evidence/seola-airshot/SeolA-Gameplay.mp4)과 [촬영용 측면 카메라](../evidence/seola-airshot/SeolA-Side.mp4)에서 도약·만작·해제·착지·연속 피해를 확인했다. 각 1280×720 무음 30fps 165프레임, 합계 8.92MB. 두 MP4 디코딩 통과. 로딩 중 Terrain_1_4 나무 원본 ID 불일치 오류가 있었고 촬영 중 logMark 17 이후 오류·경고 0건이다.
- 사용자 테스트 대기. 기본 후방 시점에서 장전 가독성, 이동 표적과 경사지, 피격·취소·교대 복귀를 확인한다. 이번 클립의 EditMode·MotionWarp·MotionImpact 검사와 Player 빌드는 미수행이다.

### 이전 하늘 사격 기록

2026-11-29 화살비 시각 개편은 [별도 작업 상태](../seola-arrow-rain-fx.md)에 기록했다. 아래의 발사 모션과 첫 타격·카메라 동기 기준을 이어서 사용한다.

설계 요구: 몸을 옆으로 세워 활과 등 사이를 크게 벌리고 시위를 끝까지 당김 → 활 방향이 먼저 확정되고 손가락 해제·상체 반동으로 발사 → 반동을 받는 활팔을 남겨 **상승탄→비**의 인과를 읽힌 뒤 복귀. 하늘을 보는 포즈가 목표 없는 만세로 보이면 실패(UR07: 만작에서 활·시위·손이 맞고 손을 놓는 순간 발사).

### 실행 계약 조사 (2026-11-28)

- 현재 실행본: `UltimateRedesign/SeolA_Ultimate.asset` → `SeolA_GripRevision.anim`(3.2초, 반려된 절차 합성 + 시위 커브). 발사 1.5초 `SpawnProjectileEvent` 1회, `targetMode 3`·지면 투영·폴백 12m, `suppressWeaponAim 1`. Ability `Player.Bow.Ultimate`/MotionKey `Bow.Ultimate`, 비용·쿨다운 12초는 이번에 건드리지 않았다.
- 투사체 `Projectile_BowSignatureRain`은 **비행하지 않는 지면 고정 장판**이다(`StationaryProjectileMotion` + `AreaTickProjectileBehavior` 반경 4m, 0.6초 뒤 0.3초 간격, 대상당 최대 6회, 수명 2.4초). 화살이 하늘로 오르는 궤적은 판정에 없고 순수 연출이다. 따라서 몸은 하늘로 쏘아 올리고, 비는 목표 지점에 떨어지는 그림이 판정과 맞는다.
- 그래서 레이네 때 추가한 `aimPoseAtResolvedTarget`(팔을 지면 착탄점으로 내림)은 설아에 켜지 않는다. 상향 사격을 지면으로 끌어내려 "만세/엉뚱한 조준" 실패를 만든다. `suppressWeaponAim 1` 유지가 기본안이다.
- 활 플레이어블은 설아 하나다([컨셉 설계 §2 대상표](../../../Assets/docs/design/combat/player/PLAYABLE_ULTIMATE_PRESENTATION_CONCEPT_DESIGN.md) 12명 중 Bow는 설아뿐).
- 11-14 컨셉 문서의 「B1(Bow_Skill_2) 현행 유지」는 11-15 재설계 이전 결정이며 이후 실행본은 GripRevision으로 바뀌었다. 승계하지 않았다.

### 원본 조사

RPG Animations Pack 활 클립 약 20개를 실제 설아 모델에 30Hz로 샘플링했다(Editor 메모리, KCC·이벤트 미실행): `Skill_1~8`, `Attack_E_Combo`, `Attack_Jump_F_R45`, `Attack A/B/D`의 `_Aim` 8개, `A_1_All`·`A_2_1_All`·`B_1_All`·`D_1_All`·`D_2_All`, `A_3_Start/Loop/End`. Attack C는 측정하지 않았다. 측정한 Skill 클립 설정은 회전·높이를 포즈에 굽고 XZ는 루트 이동이다. 시위 접점은 오른손 중지 근위지골과 정지 시위 거리로 판정했다. `A_1_All` 해제 구간(0.80~1.67초)에서 오른손 검지 굽힘은 74°로 변하지 않았다. 손가락 해제는 원본에 없으므로 채택 시 별도 저작이 필요하다.

| 원본 | 길이 | 동작 | 루트 | 판정 |
|---|---|---|---|---|
| `Bow_Skill_8` | 3.67초 | 0.5~1.4초 4연사 → 2.1초 뒤로 미끄러지며 손으로 바닥 짚기 → 복귀 | 후퇴 6.3m | 후반 "상향" 수치는 바닥 짚은 오른손 때문이며 하늘 사격이 아님(영상 확인) |
| `Bow_Skill_6` | 1.83초 | 공중 회전하며 1.13초 59° 상향 사격 | 후퇴 7.3m, 골반 1.53m 구움 | 사격 방향이 회전 중 계속 바뀜(조준 yaw -75→-161°). 이중 상승 위험 |
| `Bow_Skill_2` (구 B1) | 1.90초 | 뒤로 공중제비 후 공중 연사 | 후퇴 5.8m, 골반 1.68m 구움 | 하향·수평 연사. 상승탄 아님 |
| `Bow_Attack_A_1_All` | 2.33초 | 측면 자세(어깨선 약 80°) → 뺨 앵커 만작 유지 1.00~1.17초 → **1.20초 해제**(오른손 속도 0.6→2.0m/s) → 오른손이 뒤로 크게 튀는 팔로스루 1.20~1.33초 → 복귀 | 제자리 | 설계 키포즈(측면·만작·해제 반동)를 모두 가진 유일한 원본. 조준은 수평(-10°) |
| `Bow_Attack_A_3_Start/Loop/End` | 1.0/0.83/1.0초 | 활을 눕힌(캔트) 조준 세트. 앵커 조준 +13°(A_1보다 약 22° 높음). Start 끝 포즈 = `A_3_Aim` = End 첫 포즈라 이어 붙일 수 있음. End 0.03초 부근 해제 후 오른손 팔로스루 | 제자리 | 모캡 자체가 높은 조준. 활이 기울어진 외형 |
| `_Aim` 계열 | 0.67~1.0초 | 정지 조준 포즈(조준 오프셋 아님). 피치 A_1 -8°, A_2 -8°, A_3 +13°, B_2 0°, D_2 +13° | — | 단독 제외 |

### 1차 후보 영상

`output/ultimate-redesign/seola-candidates/`: A Skill_8 · B Skill_6 · C Skill_2 · D Attack_A_1_All 원본 · **F = D + 측굴 상향** · **G = A_3 Start→만작 0.3초→End + 측굴** · 현재 GripRevision · 동시 비교 2×3(위 A·B·C, 아래 D·F·현재. 짧은 클립은 끝 프레임 유지. A~C는 이동 범위를 담느라 캐릭터가 작게 보이는 참고용, G는 이 비교에 없음) · 시트 `*_sheet.png` · 렌더 기록.

조건: 720px·30fps, 실제 `PlayerModel_SeolA` + Bow(ParentConstraint 오프셋 매 프레임 수동 적용, `WeaponGripOffsetEvent` 미적용), 정면 우측 3/4 고정 카메라, 1m 바닥선, 전방 6m 빨간 원(목표 예시), 노란 선 = 시위 결합 중 오른손→왼손 조준 방향. 시위는 현재본만 클립 커브이고, 구매 원본은 메모리 안 근사(손가락 접촉 → 추종 → 해제 후 감쇠)이며 클립에 저장하지 않았다. A~C 연사 구간의 시위 해제 시점은 근사라 1~2프레임 어긋날 수 있다. FX·KCC·MotionWarp·컷인 미실행. Play가 꺼진 Editor에서 PreviewRenderUtility 격리 장면으로 렌더했다. 재현 본문: [`Tools/UltimateRedesign/RenderSeolACandidates.cs.txt`](../../../Tools/UltimateRedesign/RenderSeolACandidates.cs.txt). 프레임 PNG 폴더 정리는 셸 삭제 권한이 거부되어 남아 있다(영상과 무관한 중간 산출물).

**F 측굴 상향(후보 레이어, 미저장):** D 원본 위에 조준 수평축 기준 척추 측굴을 더했다(Spine 45%·Chest 55% 누적 52°, Neck 25% 되돌림). 가중치 0.55~1.10초 진입, 1.65~2.25초 복귀(smoothstep). 해제 순간 조준 각 -10° → **+40°**. 측면 자세라 이 축 회전은 뒤로 젖히기가 아니라 활궁 T자 측굴이 된다.

**G(후보 레이어, 미저장):** `A_3_Start`(1.0초) → `A_3_Aim` 만작 유지 0.3초 → `A_3_End`(1.0초), 총 2.3초. 측굴 27°(F의 약 절반), 진입 0.40~0.95초, 복귀 1.85~2.25초. 해제는 End 첫 부분 1.33초로 지정했다(자동 판정이 Start의 당기는 손 속도를 해제로 오인해 고정값 사용). 해제 조준 +34°. 활이 눕혀진 캔트 사격이라 F와 외형이 다르다. Start 초반에 손이 시위 근처를 지나며 시위가 약간 따라가는 근사 오차가 있다.

**근육 공간 재현 확인:** F의 만작 프레임(1.17초)에 측굴을 적용한 포즈를 `HumanPoseHandler.GetHumanPose`로 읽어 다른 프레임 위에 `SetHumanPose`로 다시 적용했다. 조준 피치 42.4° → 42.4°, 머리 방향 차 0°, 척추·가슴·목 근육 포화 없음(Spine Left-Right 0.64, Chest Left-Right 0.75, Neck Tilt -0.61). 27°(G 수준)도 동일하게 보존됐다. 따라서 채택 시 Humanoid 클립 근육 커브로 굽을 수 있다. 런타임 조준 IK는 쓰지 않는 쪽이 기본안이다.

리드 소견(판정 아님): A·B·C는 공중제비·회전·바닥 짚기 등 큰 이동이 주인공이고, 사격 방향이 목표와 맞지 않거나 상승탄이 없다. 루트도 5~7m 후퇴해 목표 지점 화살비와 거리가 벌어진다. D/F/G는 제자리에서 측면 만작 → 해제 → 팔로스루가 원본 모캡 그대로 읽힌다. 리드 권장은 F다. 활을 세운 정통 자세이고 발사각이 가장 높아(+40°) 상승탄→비가 가장 잘 읽힌다. 다만 절차 측굴량이 52°로 크다. G는 모캡 자체가 높은 조준이라 절차량이 절반이고 만작 유지가 이미 들어가 있지만, 활이 눕혀진 외형과 낮은 발사각(+34°)이 단점이다.

채택 시 예상 작업(공통): 클립 파생(측굴 근육 레이어, 시위 당김·해제 커브, **해제 프레임 오른손 손가락 열림 저작**) → 발사 이벤트 1.5초 → 해제 프레임(F 1.20초 / G 1.33초) → 컷인·캔슬 창·발사 FX 재배치 → MotionWarp(회전 전용 정렬 검토)·MotionImpact 검증 → EditMode → 실전 확인.

**컷인과 만작이 겹치는 문제(결정 필요):** 현재 컷인은 0.24+1.1+0.3 = 1.64초다. F는 만작 유지가 1.00~1.17초여서, 만작을 보이려면 컷인이 약 1.0초 전에 끝나야 한다(hold 약 0.45초 이하). F에 만작 정지 약 0.3초를 리타임으로 더하면(해제 약 1.5초, 총 약 2.6초) 현재 컷인 길이를 거의 유지할 수 있다. 리타임은 컷인 배치와 묶어서 정해야 한다. **(정정 2026-11-28: 계산 착오였다. 현재 컷인 1.64초는 +0.3초 리타임 뒤의 해제 1.467초보다 길어 해제를 가린다. 2차 연결에서는 리타임과 함께 컷인 유지를 1.1 → 0.7초로 줄였다. 아래 2차 표 참조.)**

판정 회신 예: `F 채택 / 만작 +0.3초 리타임` · `F 채택 / 컷인 단축` · `G 채택` · `다른 후보`.

### 2차: 하늘 사격 합성·실행 연결 (2026-11-28, 사용자 판정 "F 채택 / 당긴 자세 +0.3초")

**합성.** 원본은 `Bow_Attack_A_1_All` 하나다. Humanoid 근육 공간에서 리타임하고 레이어를 굽혔다. 재현 본문: [`Tools/UltimateRedesign/BuildSeolASkyShot.cs.txt`](../../../Tools/UltimateRedesign/BuildSeolASkyShot.cs.txt).

| 출력 시각 | 원본 시각 | 내용 |
|---|---|---|
| 0~1.00초 | 0~1.00 (원속) | 대기 → 화살 걸기(시위 결합 0.80초) → 당김 |
| 1.00~1.467초 | 1.00~1.167 (0.36배) | 만작 유지. 원본의 미세한 추가 당김이 그대로 늘어나 정지 대신 긴장으로 읽힘(+0.3초) |
| **1.467초** | 1.167 | **해제·발사**. 직후 오른손 팔로스루(손 속도 최고 5.1m/s @1.567) |
| 1.467~2.633초 | 1.167~2.333 (원속) | 팔로스루 → 대기 복귀 |

- 측굴: 척추(Spine 45%·Chest 55%) 누적 52°, 목 25% 되돌림. 가중치는 0.55~1.10초 진입, 1.95~2.55초 복귀(smoothstep). 저장 클립 재샘플에서 해제 순간 조준 피치 **+42.8°**, 방향 -11.8°(원본 측면 자세의 조준 방향 그대로)를 확인했다. 골반 왕복 편차는 0이다.
- 손가락: 해제 1.467~1.517초에 오른손 손가락 Stretched 근육을 0.85로 열고, 1.75초까지 유지한 뒤 2.00초까지 원본으로 되돌린다. 원본 손가락은 고정이라 이 부분만 절차 저작했다.
- 시위: `Weapon/Bow/Skeleton_P09_Bow/Bow_Root/String` 위치 커브. 0.80초(손가락-시위 최근접 0.119m)부터 0.10초 동안 결합하고, 해제까지 손가락을 따라간다(해제 직전 당김 0.261m). 해제 뒤에는 기존 `BakeBowString`과 같은 감쇠 반동을 쓴다.
- 클립: `Assets/07.Animations/Player/UltimateRedesign/SeolA_SkyShot.anim` GUID `b6bd60466257b1042bf91e9f840fa9e2`, 2.633초, 30fps, 커브 105개(근육 95 + RootT/RootQ 7 + 시위 3). 루트는 원래 방향을 유지한다(`keepOriginalOrientation`). 측면 자세를 몸 방향으로 정렬하면 조준이 약 80° 돌아가기 때문이다. 회전·높이·XZ는 포즈에 굽는 제자리 동작이다. 기존 `SeolA_GripRevision.anim`은 보존했다.

**실행 연결.** `SeolA_Ultimate.asset`의 클립을 교체하고 이벤트를 다시 배치했다. Ability/Payload/MotionKey, 투사체 정의·피해·targetMode·폴백 거리, `suppressWeaponAim 1`, 비용·쿨다운은 바꾸지 않았다.

| 이벤트 | 이전(초) | 변경(초) | 비고 |
|---|---|---|---|
| 하늘 FOV·Pitch 카메라 | 0~1.5 | 0~1.467 | 해제까지 축적 |
| 얼굴 컷인 | 0~3.2, 유지 1.1 | 0~2.633, 유지 0.7 | 0.24+0.7+0.3 = 1.24초에 끝나 만작 유지 후반(1.24~1.467)과 해제가 가려지지 않음 |
| 화살비 발사 | 1.5 | **1.467** | 해제 프레임 |
| 발사 섬광(활 부착) | 1.5~1.8 | 1.467~1.767 | |
| 필드 줌 카메라 | 1.5~3.2 | 1.467~2.633 | |
| 착탄 흔들림 | 2.773~2.965 | 2.067~2.259 | 기존 값(발사 +1.273)은 새 클립 끝(2.633)을 넘는다. 화살비 비주얼 `Bow_Signature.prefab`의 첫 착탄(충격·지면 링)은 발사 +0.60초이고, 이후 0.3초 간격으로 2.10초까지 6회다. 장판 첫 피해(activationDelay 0.6)도 같은 시각이라 흔들림을 발사 +0.6초로 맞췄다. 기존 값은 비주얼·피해 어느 쪽과도 맞지 않았다 |
| 캔슬 창(mask 1) | 2.2~3.2 | 2.10~2.633 | 측굴 복귀 중반부터. 발사 기준 0.70 → 0.63초 뒤로 짧아졌다. 새 클립은 팔로스루가 끝나면 바로 대기로 돌아오므로(원본 모캡 복귀 속도) 이전 클립 기준 지연을 유지할 근거가 없다 |
| 캔슬 창(mask 128) | 2.667~3.2 | 2.35~2.633 | 발사 기준 1.17 → 0.88초 뒤. 궁극기 뒤 경직이 짧아지는 변화이며 S07에서 확인 |
| 파지 보정(`WeaponGripOffsetEvent`) | 0~3.2 | **제거** | 절차 합성본 손 위치용 보정. 새 클립은 일반 활 공격과 같은 팩 모캡이고, 보정 없이 렌더에서 활 파지가 맞았다 |

이벤트 수 9 → 8. 백업: [변경 전](../../../ArtSource/Animation/SeolARebuild/Before/) `SeolA_Ultimate.asset` sha256 `7828f8ac…`, [변경 후](../../../ArtSource/Animation/SeolARebuild/After/) 에셋 `3c3907ba…`·클립 `afd24529…`. 두 파일 모두 `.gitignore` 대상이다.

**영상(저장 클립 그대로 재생).** 최종 · 시트 · 해제 근접 1.433/1.467/1.533초. 시위는 클립 커브로 표시했고, 하늘색 상자는 발사 이벤트 시각 표시다. FX·KCC·컷인·카메라 효과·투사체는 실행하지 않았다. 리드는 시트와 해제 전후 근접 프레임을 확인했다(시위 뺨 앵커 → 해제 뒤 손 펴짐·시위 복귀).

**검증.**
- MotionSet 재임포트 후 클립 해석(2.633초)과 이벤트 8개를 확인했다.
- MotionWarp `TryValidateMappedProfiles` 통과(설아 궁극기는 워프 없음, 미매핑 경고 12건은 기존 모션), MotionImpact 전체 빌드 검증 통과. [원문](seola-rebuild/final-validate.txt).
- EditMode `SignatureAbilityDataTests` + `ProjectileAttackDataTests` 40/40 통과. Console 오류 0.
- 추적 데이터: 검사 전후 `Assets/10.Datas`·`03.Prefabs`·`07.Animations`의 git 변경 목록이 작업 전과 같다(자동 재직렬화 없음).
- 미수행: PlayMode 실전(실제 Animator 루트 처리·컷인·카메라·화살비 FX와 발사 동기), Player/Addressables 빌드.

알려진 위험(판정 아님): 해제 조준 방향이 몸 정면에서 약 12° 왼쪽이다. 화살비는 목표 지점에 떨어지므로 판정에는 영향이 없지만, 가까운 목표에서는 쏜 방향과 비 위치가 어긋나 보일 수 있다. 궁극기 시작 시 목표 방향 정렬은 기존 전투 흐름에 맡겼고 MotionWarp는 추가하지 않았다. 측굴 52°는 절차 레이어라 실제 카메라에서 허리가 과하게 꺾여 보이면 각도를 줄인다(본문 상수 하나).

### 사용자 실전 확인 (설아)

| ID | 확인 | 실패 기준 |
|---|---|---|
| S01 | 적 하나를 6~10m 앞에 두고 사용 | 옆으로 서서 시위를 뺨까지 당김 → 잠깐 버팀 → 하늘로 쏨 → 손이 뒤로 튐 → 대기가 끊기지 않아야 한다. 몸이 엉뚱한 방향으로 돌아 있거나 발이 미끄러지면 실패 |
| S02 | 해제 순간 | 시위가 손과 함께 당겨져 있다가 손을 놓는 순간 튕기고, 같은 순간 발사 섬광이 나야 한다. 시위가 손과 따로 놀거나 섬광이 먼저·늦게 나면 실패 |
| S03 | 하늘로 쏜 뒤 | 위로 쏜 방향과 목표 위 화살비의 인과가 읽혀야 한다. 만세처럼 보이거나 허리가 과하게 꺾이면 실패 |
| S04 | 얼굴 컷인 | 컷인이 해제 전에 사라지고, 만작 버팀이 잠깐이라도 보여야 한다 |
| S05 | 화살비 피해·흔들림 | 첫 피해와 착탄 흔들림이 비가 떨어지는 그림과 맞아야 한다 |
| S06 | 가까운(3~4m)·적 없음·여러 적 | 비가 목표 또는 정면 12m에 떨어져야 한다. 쏜 방향과 비 위치가 크게 어긋나 보이면 실패 |
| S07 | 종료 직후 이동·회피·교대, 사용 중 피격 | 입력이 막히거나 활 파지가 어긋난 채 남으면 실패 |

결과 회신: `ID / 통과·실패 / 증상`.
