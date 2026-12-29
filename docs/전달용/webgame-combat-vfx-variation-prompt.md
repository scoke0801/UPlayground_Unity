# 본편 전투 3차 개선 — 무기와 동작이 읽히는 VFX, 화살비 낙하지 조준

Unity 본편에서 직접 수정하고 플레이해 줘. 가장 중요한 기준은 **칼을 휘둘렀는지 앞으로 찔렀는지, 어느 무기의 몇 번째 공격인지, 화살비가 어디에 떨어질지** 한눈에 알아보는 것이다. 조작의 쾌적함과 동양풍 액션의 미술 완성도를 우선해 줘. 후보 추천이나 설계에서 끝내지 말고 실제 출전본에 적용하고, 기본 TPS 화면에서 보고 고치고 다시 확인해 줘.

## 1. 사용할 수 있는 효과부터 확인

- [저장소 지침](../../AGENTS.md), [VFX 스킬](../../.claude/skills/uplayground-vfx/SKILL.md), [플레이 검증 스킬](../../.claude/skills/uplayground-playtest/SKILL.md), [전투 저작 지침](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md)을 따른다. 미커밋 작업과 구매 원본, GUID, 메타 파일, 기존 검수본을 보존한다.
- [프로젝트 VFX 목록](webgame-combat-vfx-inventory.csv)을 먼저 열고 현재 폴더와 대조한다. 2026-12-28 기준 프리팹 926개와 VFX Graph 68개다. 이름, 경로, GUID, FX 키, 접촉 효과 SO, 플레이어 모션의 직접 참조 수와 파일을 담았다. 직접 참조는 MotionSet의 particlePrefab과 vfxPrefab만 집계했다. 0건인 항목도 키 호출, 투사체, 무기 궤적, 풀, 중첩 프리팹, 동료를 통해 실행될 수 있다.
- 사용자가 첨부한 첫 화면은 [Assets/ExternalAssets/FX](../../Assets/ExternalAssets/FX/)의 16개 폴더 전체다. 두 번째는 [Hovl Studio](../../Assets/ExternalAssets/FX/Hovl%20Studio/) 내부다. 두 경로를 우선 조사하고 [본편 FX](../../Assets/03.Prefabs/FX/), [Effects](../../Assets/03.Prefabs/Effects/), [2차 Brush](../../Assets/03.Prefabs/Effects/Signature/Brush/)와 함께 비교한다. 외부 폴더에만 818개가 있고 그중 Hovl Studio 프리팹이 262개다.
- [2차 영상 색인](../../output/CombatVfxPolish/index.html), [48개 기술별 판정](../../output/CombatVfxPolish/timeline.csv), [효과 교체표](../../output/CombatVfxPolish/bindings.csv), [실제 재생 기록](../../output/CombatVfxPolish/fx.csv), [검증 보고](../../output/CombatVfxPolish/report.md)를 본다. [무기별 원래 의도](webgame-combat-visual-quality-prompt.md)와 [2차 요청](webgame-combat-vfx-polish-prompt.md)을 참고하되 실제 출전 데이터와 이번 요청을 우선한다. 1차는 사용자 승인, 2차는 사용자 테스트 대기 상태다.

|검토 대상|먼저 열어 볼 후보와 확인할 점|
|---|---|
|베기와 찌르기|Stylized VFX URP의 SlashesPiercing 및 Slashes Piercing 폴더. 같은 Generic 계열의 PS_Slash_Generic, PS_SlashCircle_Generic, PS_Piercing_Generic과 VFX_Slash_Generic, VFX_Piercing_Generic을 나란히 재생해 본다.|
|칼의 평면·회전·끝선|Hovl Studio의 Sword slash VFX, Simple Stylized Slash 두 팩, Trails VFX URP, INab Studio, Anime VFX URP. 공통 궤적과 겹치는지 먼저 본다.|
|관통·발사·접촉|Hovl Studio의 AAA Projectiles Vol 1, RPG VFX Bundle, 3D Lasers Pack과 Casual_Hit, Eric VFX Studio 등. 비행체 전체와 발사·접촉용 부품을 구분한다. 레이저형 효과를 활에 되살리지 않는다.|
|낙하지·영역·잔향|Hovl Studio의 AOE Magic spells Vol.1, Magic circles, Map track markers VFX의 Marker 3 Zone Loop와 Marker 5 Circle Loop, Spell Area of Effect FREE, Magic effects pack. 실제 지형에서 원 둘레와 중심이 읽히는지 본다.|
|나머지 자원|Cartoon FX Remaster, FreeQuickEffectsVol1, NamuFX, Stylized Character Dissolve Shader, UIFX도 목록에서 확인한다. Hovl Studio의 HSFiles에는 공용 재질·텍스처·메시 등이 있다. 데모 용도와 전투 용도를 구별한다.|

위 이름은 탐색 출발점이다. 먼저 실제 프리팹을 열어 발화·정점·소멸을 보고 역할별 후보를 좁힌다. 선택한 이유와 탈락한 대표 이유를 간략히 남긴다. 장식용 스크립트, 카메라 흔들림, 별도 충돌·데미지, 소리, 자동 파괴, 광원과 왜곡이 같이 붙는지 확인한다. 구매 에셋 수정은 프로젝트 소유 파생본에서 하고 어울리는 후보가 없을 때만 기존 재질·메시·입자를 조합하거나 새로 제작한다.

## 2. 같은 무기 안에서도 동작에 맞게 다르게

**베기와 찌르기의 주효과는 반드시 분리한다.** 색·크기·회전만 바꾼 동일한 원호를 찌르기에 쓰지 않는다. 공통 재질과 실제 접촉의 작은 보조 입자는 공유해도 된다. 같은 성격의 기술끼리는 좋은 효과를 재사용하되 모양, 움직이는 방향, 길이, 속도 변화, 사라지는 방식과 발화 순서에 의미 있는 차이를 둔다.

1. 실제 출전 캐릭터의 AbilitySetSO → AbilityAttackInfo.motionKey → MotionSet → 무기 소켓·궤적·투사체·접촉 SO·FX 키를 따라간다. 평타, 강공격, 일반 기술 48개, 오의를 검토한다. 이름으로 동작을 추정하지 말고 공격 준비부터 끝까지 보고 연속기의 각 타를 나눈다. 베었다가 찌르는 기술은 타격마다 연출을 바꾼다.
2. **베기**는 실제 칼날이 그리는 얇은 곡면의 시작과 끝이 보여야 한다. 가로·세로·사선·올려베기·회전은 칼의 평면과 진행 방향을 따른다. **찌르기**는 끝에서 앞으로 가늘게 좁아지는 선, 밀려난 공기, 짧은 관통 잔광을 쓴다. 카메라를 향해 찌를 때도 깊이가 읽혀야 한다. **찍기**는 하강과 바닥 반응을 나누고, **막기**는 방패 면에서 반사되게 한다. 헛치기에 피격용 섬광·충돌음·히트스톱을 추가하지 않는다.
3. 월영의 **십자베기와 송곳니**부터 비교한다. 2차 데이터에서 두 기술 모두 MoonArc를 쓰고, 송곳니에 원호가 두 번 연결돼 있다. 찌르는 순간의 곡선을 먼저 교체한다. 단홍의 **섬광관통과 휘몰이**, 청운의 **발도 일섬과 파쇄참**을 같은 거리에서 비교한다. 실제 동작과 맞는 기존 차이는 유지한다.
4. 접촉 효과도 검사한다. 현재 Metal은 Arrow·Bash·Drive·Flash·Riposte·Spike에서, Needle은 Cross·Edge·Flurry·Nick에서 공유된다. 화살 착탄, 방패 타격, 날끝 관통이 화면에서 같은 금속 불꽃처럼 보이면 역할별로 나눈다. 공용 SO를 변경할 때 다른 무기와 동료까지 영향을 조사한다.
5. 먼저 대표 베기·찌르기·화살비 한 장면씩 본편에 적용하고 밝은 바닥, 야간, 근접 다수전에서 확인한다. 효과가 상대의 자세와 예고, 내 무기, HUD를 가리거나 겹쳐 보이면 다시 손본 뒤 나머지 무기로 확장한다.

|무기|살릴 차이|
|---|---|
|쌍검|두 손의 짧은 연속 절선, 송곳니의 전방 찌르기, 난무 마지막의 한 번 큰 교차|
|대검|넓은 날의 관성과 지면 충격의 시간차, 올려치는 방향과 내려찍는 방향|
|창|창끝의 축 방향 관통, 옆으로 베는 쓸기, 낙성창의 수직 착탄과 푸른 파동|
|카타나|발도 한 줄, 돌진이 지나간 자리, 납도 뒤 지연 타격과 정적|
|검과 방패|검날의 절선, 방패 면의 둔중한 반사, 시야가 트인 보호 파동|
|양날도끼|세로 회전과 가로 휘두름의 관성, 걸어 당기기와 내려찍기의 파편|
|활|시위, 속사·관통 화살의 비행, 유성시의 화살비, 오의의 단발 낙하 화살을 각각 구분|
|지팡이|작은 평타 마력탄, 별의 축적, 공격 영역과 보호·치유 영역의 서로 다른 흐름|

동양풍의 얇은 검광, 빛이 풀리는 가장자리, 공간에 남았다 사라지는 입자를 유지한다. 불투명한 반구, 굵은 검은 테두리, 만화식 별 폭발과 방사선, 화면을 덮는 색면은 피한다. 청운의 한 날 한 궤적, 월영의 양손 판정과 벽·후방 차단, 실제 청운 오의에서만 나오는 금색 교차광을 보존한다. 단홍·금희·은설·봄의 고유 오의와 그림 컷인, 자원 HUD도 유지한다.

## 3. 유성시 화살비 — 누르고 조준한 뒤 손을 떼면 발사

**목표는 기술 버튼을 누른 채 낙하지를 자유롭게 옮기고, 그 버튼에서 손을 떼는 순간 최종 지점을 확정해 한 번 발사하는 조작이다.** 대상은 일반 활 기술 [Player.Bow.Art.Meteor](../../Assets/10.Datas/Ability/Player/Signature/GA_Bow_Meteor.asset)다. 은설·설아 오의의 단발 낙하 화살은 그대로 둔다.

현재 소스에는 이미 공통 지점 선택 경로가 있다. 실제 동작을 첫 번째로 재현하고, 끊어진 부분이나 누락이 있으면 기존 경로를 고쳐 구현한다.

- [PlayerActor.Input.cs](../../Assets/02.Scripts/GameActor/Object/Player/PlayerActor.Input.cs)의 HoldingSkill·SetSkillReleased, [PlayerAttackState.cs](../../Assets/02.Scripts/GameActor/State/Player/PlayerAttackState.cs)의 실제 장착 칸, BeginAim·AimStep·EndAim, [WeaponTechniqueState.Fields.cs](../../Assets/02.Scripts/GameActor/Animation/MotionEvents/WeaponTechniqueState.Fields.cs)의 지점 선택·CastField·TickShower, [WeaponTechniqueEvent.cs](../../Assets/02.Scripts/GameActor/Animation/MotionEvents/WeaponTechniqueEvent.cs)의 표식 생성과 정리를 확인한다.
- [Bow_Meteor.asset](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Bow_Meteor.asset)에는 발사 직전 LoopEvent와 waitForSkillRelease가 있다. 현재 코드상 조준 시간 2.6초가 지나면 홀드 중에도 루프가 풀린다. 조준 이동 속도 11, 입력 데드존 0.2, 사거리 22m, 기본 전방 9m, 분포 반경 4.2m, 기본 화살 26발이다. [혜성](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Staff_Comet.asset)도 공통 경로를 사용하며 현재 제한은 3초다.
- 현행 2.6초보다 길게 눌러 보고 손을 떼기 전에 발동하면 유성시에서 해제 입력을 기다리게 고친다. 표식 수명도 함께 처리한다. 공통 구조와 기술별 설정을 활용하고 혜성의 기존 정책을 무심코 변경하지 않는다. 짧게 탭하면 기존 기본 지점에 신속히 시전되도록 한다. 정상 해제와 조작 취소·입력 포커스 상실을 구분한다.
- 홀드 중에는 캐릭터가 걸어 나가는 대신 이동 입력으로 지점을 옮긴다. 키보드와 패드에서 카메라 방향을 기준으로 움직여야 한다. 처음에는 유효한 표적이나 기본 전방 지점을 잡고, 직접 움직이면 표적 추적을 풀어 손을 뗀 자리를 유지한다. 사거리 끝, 경사면, 벽과 지형 아래, 표적 사망을 확인한다.
- [FXPrefabDatabase.asset](../../Assets/10.Datas/Path/FXPrefabDatabase.asset)에서 조준 표식 Staff_Seed와 화살비 Volley_Rain을 따로 확인한다. 현재 Staff_Seed는 지팡이와 공유된다. 작은 점만 보이거나 지형에 묻히면 활 전용 얇은 범위 표시를 만든다. 표식 중심·분포 반경·실제 낙하 위치를 맞추고, 표식 대상 추가 추적 화살은 기본 26발과 구분해 확인한다.
- 버튼에서 손을 떼면 조준 위치를 고정하고 활시위 해제 → 비행 → 낙하 → 접촉을 기존 모션 시점과 연결한다. 지연 낙하 중 이동하거나 카메라를 돌려도 낙하지가 따라오지 않아야 한다. 홀드 중 선행 피해, 해제 시 중복 발사, 중복 비용·쿨다운, 취소 후 표식·루프 잔류를 막는다. 기술 진입 시점의 Commit과 실제 발사 시점을 따로 확인한다. 동료 AI는 사람의 버튼을 기다리며 멈추면 안 된다.

## 4. 완료 기준과 전달

- 베기와 찌르기를 같은 거리·카메라에서 번갈아 보여 준다. 소리를 끄고도 이동 방향과 무기 차이가 읽히는지 보고, 정상 속도와 프레임 단위로 날끝·발화·접촉·소멸을 대조한다. 다른 방향, 연타, 취소, 교대, 속성 부여·해제, 풀 재사용을 점검한다.
- 유성시를 다른 기술 칸에도 등록해 짧은 탭, 홀드 후 좌우·앞뒤 이동, 2.6초 초과 유지, 놓기, 회피 취소, 피격, 교대, 입력 중단, 반복 시전, 락온 유무를 확인한다. 마우스·키보드와 패드 양쪽에서 조준점 이동과 해제 시점을 기록한다. 버튼을 짧게 한 번 누른 영상으로 홀드 검증을 갈음하지 않는다. 혜성과 동료도 회귀 확인한다.
- [기존 낙하 기술 검사](../../Assets/Tests/EditMode/Ability/PlayerCombatAbilityDataViewTests.cs)를 참고해 데이터 연결과 실제 해제·취소 동작을 검증한다. 기존 2차 EditMode는 196건 중 192건 통과, 4건 실패였다. 현재 기준을 다시 확인하고 신규 실패와 구분한다. 연출을 맞추기 위해 피해량·타수·판정·캔슬 구간을 변경하지 않는다.
- 전투 데이터와 프리팹·재질·필요한 코드까지 실제 적용한다. Unity MCP 사용권과 격리 저장 절차를 지킨다. 컴파일, 관련 회귀 검사, 실제 Play, 영상 확인, 수정 후 재촬영까지 마친다. 커밋·푸시·Player 빌드·Addressables 빌드는 하지 않는다.
- 새 결과는 `output/CombatVfxVariation/`에 둔다. **무기별 변경과 확인 결과를 한 색인에 정리하고, 소리 있는 기본 TPS 영상은 달라진 구간 위주로 짧게 남긴다.** 기존 영상과 바로 비교할 시각, 바뀐 기술·주효과·선정 이유, 공유를 유지한 이유, 화살비의 홀드·위치 이동·해제와 취소 장면을 포함한다. 긴 영상 재복제, 중간 보고서 누적, 원시 프레임과 시험 렌더 보관을 피한다.
- 적용·확인·미검증을 분리해 보고하고, 마지막에 **사용자 테스트 대기**로 짧은 입력 순서와 확인할 차이를 적는다.
