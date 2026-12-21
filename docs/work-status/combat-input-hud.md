# 공격과 스킬 HUD

## 연쇄 초상 띠

[4인 게임 화면](evidence/companion-combat/chain-finale/12_JointPortrait.png)에서 기존 캐릭터 컷인과 HUD 금선 먹선(`Img_HudInkStrip`)을 함께 사용한다. [합동 초상 셰이더](../../Assets/06.Shaders/JointPortrait.shader)로 눈매 중심의 사선 구도를 만들고, 2~4명 모두 높이를 화면의 최대 17%로 제한한다. 합류 시 앞선 얼굴은 그대로 보이고 새 얼굴만 들어온다. 마무리에는 금선을 밝힌 뒤 위로 걷는다. 단독 초상과 입력 경로는 유지한다.

초상 띠·궁극기·파티 관련 EditMode 24/24 통과. 격리 Play 1366×768에서 2인·4인 합류와 마무리를 확인했다. 다른 화면비와 실물 패드·키보드로 전투 중 시야가 충분한지는 사용자 테스트 대기다. [조작권 복귀와 연쇄 영상](companion-combat.md#합동-마무리-거리-보정)

## 소모품 퀵슬롯

[UI 저작 규약](../../Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md)에 따라 [게임플레이 HUD](../../Assets/02.Scripts/UI/HUD/UI_HUD_GamePlay.cs)가 기존 [퀵슬롯 HUD](../../Assets/02.Scripts/UI/HUD/QuickSlot/UI_HUD_QuickSlot.cs)를 열고 닫는다. 입력 등록과 초기 물약 배정은 퀵슬롯에서만 처리한다. 좌측 원의 전투 중 지름은 우측의 75%(300), 아이콘 한 변은 60이다. 양쪽 원의 중심을 하단에서 226으로 맞추고 내부 그룹만 확대한다. UI 테스트 프로젝트 보조 컴파일과 두 테마의 탐험·전투·LT 확대 여백 계산 통과. 변경 후 실제 화면 가독성은 사용자 테스트 대기. 네 방향이 실제 십자키 방향과 일치하고 조합 버튼이 같을 때만 중앙에 공통 버튼을 표시한다. 그 외에는 각 칸에 현재 장치의 바인딩을 표시한다.

[기본 입력](../../Assets/Resources/Input/PlayerInputActions.inputactions)은 패드 LT+십자키로 소모품 사용, 십자키 단독으로 파티 교체, LB로 가드한다. 키보드 F1~F4는 위·오른쪽·아래·왼쪽을 즉시 사용한다. 키보드 T는 스킬만 전환하며 소모품 사용 성공 시 해당 칸만 강조한다. 패드 LT는 양쪽 HUD를 강조한다. 사용자 재매핑은 유지한다.

기본·청자 테마의 소모품 크기와 불투명도는 탐험 85%·45%, 전투 100%·80%, 패드 전환 키 유지 115%·100%다. 사용한 칸은 짧게 빛나며 패드에서 체력 30% 이하에서는 바로 쓸 수 있는 회복약에 금색 테두리를 표시한다. 모션 축소 시 확대를 생략한다.

[인벤토리](../../Assets/02.Scripts/Manager/Item/InventoryManager.cs)는 효과 적용과 수량 차감 성공 후 [계열별 대기시간](../../Assets/02.Scripts/Data/Item/ConsumableCooldownGroupSO.cs)을 시작한다. [회복 물약 5종](../../Assets/10.Datas/Item/HealingPotionCooldown.asset)은 5초, [음식 2종](../../Assets/10.Datas/Item/FoodCooldown.asset)은 10초를 각각 공유한다. 계열 간에는 독립적이며 계열이 없으면 아이템 ID별로 처리한다. [저작 규칙](../../Assets/docs/guide/CONTENT_SYSTEM_AUTHORING_GUIDE.md)에 맞춰 편집기와 사냥 연결 도구를 갱신했다. 등록된 같은 계열 모두에 남은 초와 원형 게이지가 표시되고 사용한 칸만 빛난다. 소진된 칸은 비운다.

[공유 대기시간 검사](../../Assets/Tests/EditMode/Content/RewardSystemDataTests.cs)를 추가했다. AI가 콘텐츠 테스트·데이터 편집기·Assembly-CSharp-Editor 보조 컴파일을 확인했다. 에셋 7개의 GUID와 시간을 읽어 Unity 데이터 객체를 대체한 Mono 검사에서 같은 계열 공유, 서로 다른 만료 시점, 초기화, 개별 대기와 0초를 확인했다. Unity가 플레이 전환 중이라 실제 에셋 로드와 EditMode 실행은 미확인이다. **사용자 테스트 대기**. 물약의 마지막 한 개를 사용한 직후 다른 등급으로 교체해도 남은 시간이 유지되고 음식은 바로 사용 가능한지, 실패 시 소모나 시간 연장이 없는지 확인한다.

AI가 입력 파일과 생성 코드의 네 방향을 대조했다. UI 테스트·입력 테스트·UI 편집기 보조 컴파일 통과. [입력 중재 테스트](../../Assets/Tests/EditMode/Input/InputChordArbiterTests.cs) 중 십자키 조합과 단독 입력 두 건을 Mono에서 직접 실행해 통과했다. 키보드 단일 칸 강조와 대기 표시 변경 후 UI 테스트 프로젝트 보조 컴파일 통과(경고 33건, 오류 0건). Unity 상태가 최신으로 확인되지 않아 Test Runner 및 실화면은 미확인이다. **사용자 테스트 대기**. 키보드·패드 전환, 재매핑, 소모품 1회 소비와 파티 교체 분리, 저체력·재사용 대기·소진 시 강조 및 수량 가독성을 확인한다.

## 현재 상태

대시를 아래로 옮기고 기존 점프 안내 자리를 오른쪽 상황별 안내로 사용한다. 점프 조작은 유지한다. 평상시에는 브레이크 방패·상호작용 키·브레이크 이름을 모두 불투명도 32%로 표시하고 클릭을 막는다. 브레이크가 가능하면 세 요소를 함께 밝힌다. 연쇄 입력이 열리면 네 검으로 바꾸고 한 번 확대해 복원한다. 키와 이름표는 고정하며 원형 시간 표시를 함께 둔다. 모션 축소 시 확대를 생략한다. [파티 연계 상태](companion-combat.md#파티-연계-연출). 배치 변경 당시 Unity EditMode `SkillSlotChargeEffectTests` 10/10 통과. 이후 기본·청자 테마에 깨진 방패와 네 방향에서 중앙으로 모이는 검격 전용 스프라이트를 연결했다. 플레이어를 포함한 최대 4인 파티를 상징하며, 26픽셀 축소 미리보기에서 네 검을 확인했다. [공격·강공격·대시·브레이크·연쇄 궁극기 비교](evidence/combat-input-hud/ContextIcons.png). UI 테스트 프로젝트 컴파일과 두 테마 GUID 대조 통과. 대기 중 키 바인딩·이름·공통 투명도·클릭 차단을 검사하도록 테스트를 갱신했다. UI·Editor·테스트 개별 컴파일 통과. Editor 상태 수신이 불안정해 변경 후 EditMode 검사는 미실행. 키보드·패드와 실화면 가독성은 사용자 테스트 대기.

[플레이어 하단 HUD](../../Assets/03.Prefabs/UI/HUD/UI_HUD_PlayerInfo.prefab)는 480×22 체력 표시 폭을 유지하고 먹선 배경과 고정 마스크에 [비취색 재질](../../Assets/10.Datas/UI/HealthWater.mat)을 연결했다. [체력 셰이더](../../Assets/06.Shaders/UI/HealthWaterFunctions.hlsl)는 광택선을 없애고 청록과 연녹의 농담과 붓결을 원본 UV에 고정했다. 수치 뒤를 어둡게 하고 색 경계만 느리게 움직인다. 피해 잔상은 산호색, 수치는 19pt로 조정했다. [먹선 양끝 처리](../../Assets/02.Scripts/UI/HUD/UIHealthInkEdge.cs)는 체력 배경·마스크와 키 안내에만 오른쪽 끝을 반전해 적용한다. 체력 중앙의 입자를 덜고 붓결을 양끝에 집중했다.

궁극기 게이지는 ImageGen으로 만든 [금빛 구름 먹선](../../Assets/04.Images/UI/UltimateRail/Rail_CloudInk.png)을 프리팹과 [재생성 도구](../../Assets/02.Scripts/UI/Editor/UIHudPlayerInfoPrefabBuilder.CombatResources.cs)에 연결했다. 402×40 프레임의 좌우 360px을 8.4배로 나눠 기존 316×8 채움과 맞췄다. [속성색 셰이더](../../Assets/06.Shaders/UI/UltimateRailFunctions.hlsl)는 잔량 안에 두 줄의 결을 만들고 준비 상태에서 밝은 물마루를 흘린다. 기존 모션 축소 시계와 소비 잔상, 키 안내를 유지한다.

[공용 게이지](../../Assets/02.Scripts/UI/HUD/UIUltimateEnergyRail.cs)는 ⅓·⅔에 ImageGen으로 제작한 [구름 문양](../../Assets/04.Images/UI/UltimateRail/Rail_CloudSeal.png)을 20×20으로 배치한다. 비활성일 때 먹선과 어두운 금색을 유지하고, 한 칸이 차면 양끝과 같은 별빛·회전 광륜·속성색 불티를 켠다. 각 눈금은 양끝과 같은 점등·소등 시간을 쓰며 36×36 불티 영역에 공통 셰이더를 적용한다. 기본 기술과 속성 부여의 최대치 ⅓ 비용을 기준으로 삼았다. 개별 기술의 비용과 발동 조건은 유지한다. 게이지가 가득 차면 궁극기 습득 여부와 관계없이 양쪽 구름에 별빛·회전 광륜·불티를 켠다. 모션 축소 시 정지한 별빛만 남긴다. 발동 키와 재사용 시간은 기존 궁극기 상태를 따른다.

[구름 눈금의 비활성·한 칸·완충 비교](evidence/combat-input-hud/CloudSealStates.png)는 0%, 46%, 100%를 2배 크기로 그린 별도 시안이다. 키 안내와 선두 광원은 제외했다. [이전 프레임](evidence/combat-input-hud/CloudInkStudy.png)과 [이전 눈금](evidence/combat-input-hud/CloudInkSegments.png)은 비교용이다. 프리팹 내부 참조와 두 눈금의 스프라이트 GUID를 확인했다. UI·UI.Editor·UI.Tests 보조 컴파일과 채움·불티 HLSL 단독 ps_5_0 컴파일 통과. [눈금·완충·소비·모션 축소 검사](../../Assets/Tests/EditMode/UI/UltimateEnergyRailTests.cs)를 추가했다. RiverBasin4km 플레이 전환 중이어서 Unity EditMode 실행과 실제 화면 확인은 미수행이다. 한 칸씩 소비할 때 점등 수, 완충 후 양끝 효과, 모션 축소와 가독성은 사용자 테스트 대기다.

[선택 먹선](../../Assets/04.Images/UI/HudPartyInkRing.png)과 [물결 셰이더](../../Assets/06.Shaders/UI/PartyGaugeWater.shader)는 동일한 136×136 스프라이트와 중심을 사용한다. 원본의 투명도가 물빛의 경계를 정한다. 금분과 붓결의 밝기에 따라 짧은 물마루와 긴 잔광이 지나간다. 주기는 2.4초다. 선택과 무관하게 각자 완충 시 켜고 사망·소비 시 숨긴다. 모션 축소 시 흐름이 멈춘다. 협주 표시는 유지한다. [아이템 먹선](../../Assets/04.Images/UI/HudItemInk.png)은 필드 드롭 이름표와 획득 알림에 연결했다.

[Unity 실시간 영상](evidence/combat-input-hud/PartyInkFlow.mp4)은 Game 뷰에서 완충 표시를 잠시 켠 104프레임을 시간 간격에 맞게 인코딩했다. [60fps 비교 영상](evidence/combat-input-hud/PartyInkFlow60.mp4)은 Unity 연결 중단으로 정지 캡처와 셰이더 수식을 사용해 별도 렌더링했다. 실제 프레임 성능 측정에는 사용하지 않는다. 프리팹 중심·크기·이미지 일치와 셰이더 오류 0건 확인. UI 테스트 프로젝트 보조 컴파일 통과. 변경 후 EditMode 재실행은 미수행이다. 실전 완충·소비, 모션 축소와 물빛 품질은 사용자 테스트 대기다.
[이전 임시 미리보기](evidence/combat-input-hud/FramePreview.jpg)의 네 프레임 중 [구조 먹선](../../Assets/04.Images/UI/HudRescueInk.png)만 기본·청자 테마에 연결했다. 동료의 ‘길게 눌러 구조’에만 390×158로 표시한다. 본인 회복 안내는 기존 표시를 유지한다. 미리보기의 보스와 구조는 예시 상태였다. 동료 구조 후 본인 회복 안내 전환은 사용자 테스트 대기다.

[기본 동작 배치 시안](evidence/combat-input-hud/InkLayout.png)에 맞춰 기본·청자 테마에 [ImageGen 원형 배경](../../Assets/04.Images/UI/HudInkCircle.png)과 [시안의 중앙 링](../../Assets/04.Images/UI/HudModifierRing.png)을 연결했다. HUD 표시 시 400×400 패널에 키와 이름을 배치한다. 마름모는 투명한 클릭·펀치 대상으로 남기고 입력, 충전, 전환 트윈과 모션 축소 분기를 유지했다.

ImageGen으로 만든 [채색 산수화](../../Assets/04.Images/UI/HudSkillLandscape.png)와 [청록 물감](../../Assets/04.Images/UI/HudPaintBloom.png)을 두 테마에 연결했다. T/LT를 누르고 떼면 현재 농도에서 0.22초 동안 배경을 전환한다. 사용 가능한 슬롯을 클릭하거나 대응 키를 누르면 아이콘 뒤에서 0.42초 동안 물감이 번진다. 연타 시 같은 효과를 다시 시작한다. 모션 축소 시 번짐 없이 배경만 즉시 교체한다.

화면 클릭 FX(`UICursorClickEffect`)도 청록색 리플 대신 같은 물감 번짐을 쓴다. 그림·크기·시간은 테마 값을 공유한다. UI 컴파일 오류 0건이며, Editor가 Play 중이라 `SkillSlotChargeEffectTests`는 미수행이다. 실제 화면과, 슬롯 클릭 시 번짐 두 개가 겹쳐 보이는 느낌은 사용자 테스트 대기다. 화면 클릭 FX는 기존처럼 모션 축소 설정을 따르지 않는다.

UI 테스트·에디터 프로젝트 보조 컴파일 오류 0건. PNG 투명 모서리와 두 테마의 GUID를 확인했다. 기존 Play 세션은 변경 전 코드로 실행 중이며 새 이미지 임포트·Unity 컴파일·EditMode·화면 검증은 미수행이다. 연속 입력, T/LT 전환과 복귀, 충전, 모션 축소 및 필드 가독성은 사용자 테스트 대기다. [이전 프리뷰](evidence/combat-input-hud/InkHudAlignedUnity.png)와 아래 검증 기록은 원형 패널 반영 전 결과다.

## 구현 반영

[UI 저작 지침](../../Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md)과 [기본 키맵](../../Assets/Resources/Input/PlayerInputActions.inputactions)을 따른다. 평소에는 공격·강공격·대시·점프 네 칸만 표시한다. T 또는 LT를 누르는 동안 같은 네 위치에 장착 기술을 표시한다. 프레임과 이름표 크기, 버튼 중심은 고정한다. 키 그림에는 모양을 따라 얇은 외곽선을 두고, 빈 칸은 흐리게 표시한다. 궁극기와 속성 부여는 전용 조합으로 사용하며 이 HUD에 별도 칸을 만들지 않는다. 숨긴 쪽과 빈 칸은 클릭을 받지 않고 재사용 시간과 자원 상태는 계속 갱신한다.

| 동작 | 키보드 | 패드 |
|---|---|---|
| 장착 기술 1·2·3·4 | T + 1·2·3·4 | LT + X·Y·B·A |
| 궁극기 | Ctrl + R | LT + RT |
| 속성 부여 | Ctrl + T | LT + RB |
| 대시 | Shift | B |
| 슈퍼 점프 | B | RB |
| 가까운 아이템 줍기 | N | LB + RB |
| 상호작용 | F | RT |

숫자키 단독은 캐릭터를 교체한다. T를 먼저 누르고 숫자키를 누르면 해당 칸의 기술을 사용한다. 별도 회피·무기 장착 및 해제·웅크리기는 기본 바인딩과 재지정 목록에서 제거했다. 기존 프로필의 해당 항목은 적용하지 않는다. 기존 프로필의 사용자 지정 실행키는 유지하고 [장착 기술과 전용 조합의 전환키](../../Assets/02.Scripts/Manager/Input/InputManager.BindingProfile.cs)는 각 동작의 기본 키맵에서 읽는다.

- [프리팹 생성 도구](../../Assets/02.Scripts/UI/Editor/UIHudCombatWidgetsPrefabBuilder.cs)가 이미지와 키 조합, 이름표, 잠금, 충전과 재사용 대기 표시를 연결한다. 전용 그림이 없는 기술은 공통 문양을 쓴다.
- [HUD](../../Assets/02.Scripts/UI/InputPrompt/UI_HUD_Skill.cs)는 장착 정보가 늦게 도착하거나 교체되면 기술 ID를 기준으로 표시를 갱신한다. [슬롯](../../Assets/02.Scripts/UI/InputPrompt/UISkillSlot.cs)은 입력과 회복 시 강조한다.
- 로컬 에셋은 `Assets/03.Prefabs/UI/HUD/Skill/UI_HUD_Skill.prefab`과 `Assets/04.Images/UI/SkillIcon/Hud*.png` 및 각 메타 파일이다. Git 추적 밖이므로 다른 환경으로 전달할 때 함께 복사한다.

## T와 숫자키 조합 검증

- [조합 중재](../../Assets/Tests/EditMode/Input/InputChordArbiterTests.cs) 21건 통과. 숫자키 1~4 각각의 단독 교체와 T 조합 기술 전달을 포함한다. 첫 EditMode 실행은 49건 중 48건 통과, [입력 계약](../../Assets/Tests/EditMode/UI/InputContractTests.cs)의 기존 물리 경로 허용 목록에서 1건 실패했다.
- [검사기](../../Assets/02.Scripts/UI/Editor/UIInputContractValidator.cs)의 기존 공유 키 목록을 교체했다. T·Ctrl·숫자키 1~4의 실제 키맵, 생성 코드, 허용 동작 집합 일치 및 UI 테스트 프로젝트 보조 컴파일을 확인했다. 다른 플레이 실행 중으로 Unity 재검증 대기다.

## 중앙 전환키와 트윈

- [이름표 축소 시안](evidence/combat-input-hud/InkHudLabelLayout.png)을 거쳐 키 그림과 이름표 중심을 슬롯 위아래 64로 맞췄다. 이름표 본문 너비 96은 유지했다. 기본 문양은 투명 여백에 따라 1~5만큼 보정했고 재사용 시간과 장착 기술 그림은 프레임 중앙을 유지한다.
- 2026-12-13 18시 33분 Unity TestResults.xml에서 [중앙 안내 겹침 검사](../../Assets/Tests/EditMode/UI/SkillSlotChargeEffectTests.cs)를 포함해 EditMode 56/56 통과, 실패·건너뜀 0건을 확인했다. Unity 컴파일과 UI 테스트 프로젝트 보조 컴파일 오류 0건. 최종 프리뷰는 별도 씬에서 예시 기술과 키 그림을 넣어 렌더링한 키보드 기본·기술(두 칸 비움), 패드 기본·기술 순이다. 실제 플레이와 전환 중 움직임은 미확인이다.

- [HUD](../../Assets/02.Scripts/UI/InputPrompt/UI_HUD_Skill.cs)는 중앙 키와 ‘기술’을 한 줄로 놓는다. FPS 표시와 동일한 먹선 배경을 중앙과 기본·기술 이름표 8곳에 사용한다. 기술 모드에서는 중앙 문구와 기술명이 금색으로 바뀐다. [슬롯](../../Assets/02.Scripts/UI/InputPrompt/UISkillSlot.cs)의 그림과 중앙 키는 [테마](../../Assets/10.Datas/UI/UIVisualTheme.asset)의 누름 배율과 전환 시간을 따른다. 모션 축소 시 색과 내용만 바뀐다.
- [위치 조정 전 Unity 프리뷰](evidence/combat-input-hud/InkHudUnity.png)는 왼쪽부터 키보드 기본·기술, 패드 기본·기술이다. 전투 HUD 프리팹의 복제본에 예시 기술과 키 이미지를 넣어 별도 씬에서 렌더링했다. 금선과 글자 간격을 픽셀 단위로 확인하기 위해 PNG로 보관한다. 실제 플레이 캡처는 아니다.
- 먹선 적용 후 Unity EditMode 55/55 통과(실패·건너뜀 0건). 2026-12-13 18시 19분 TestResults.xml에서 기본·청자 테마의 [FPS 스프라이트와 불투명도 일치 검사](../../Assets/Tests/EditMode/UI/SkillSlotChargeEffectTests.cs) 2건을 포함해 확인했다. UI 테스트 프로젝트 보조 컴파일 오류 0건. 로컬 원본 `Assets/04.Images/UI/Img_HudInkStrip.png`와 해당 메타 파일은 Git 추적 밖이다.
- [입력 표시](../../Assets/02.Scripts/UI/InputPrompt/UIInputPromptIcon.cs)와 [글리프 해석](../../Assets/02.Scripts/UI/InputPrompt/InputGlyphResolver.cs)은 현재 장치에서 실제 전환키와 일치하는 조합만 단축한다. 다른 조합은 두 키를 모두 표시한다. 키 설정과 입력 판정은 유지했다.
- Unity 컴파일 후 EditMode 18/18 통과. 2026-12-13 17시 27분 Unity TestResults.xml에서 [입력 표시 12건](../../Assets/Tests/EditMode/UI/InputPromptAvailabilityTests.cs)과 [슬롯 6건](../../Assets/Tests/EditMode/UI/SkillSlotChargeEffectTests.cs)을 확인했다. UI 테스트 프로젝트 보조 컴파일 오류 0건. 콘솔에 기존 메시 재질 수 불일치가 남았다. 실제 화면과 Player·Addressables 빌드는 미수행이다.

### 사용자 테스트 대기

1. 필드에서 T와 LT를 번갈아 누른다. 중앙 키 표시가 장치를 따라 바뀌고, 누르면 기술 네 칸에 두 번째 버튼만 보이며 놓으면 기본 동작이 같은 자리로 돌아와야 한다. 숫자키 단독 교체와 T 조합 기술, Ctrl + R 궁극기와 Ctrl + T 속성 부여를 각각 확인한다.
2. 기술 한 칸을 재지정한 뒤 해당 키로 사용한다. 빠르게 전환하면서 쿨다운 숫자와 빈 칸을 확인한다. 숨은 동안 회복된 칸은 다시 열 때 회복 강조가 없어야 한다.
3. HUD 모션 축소를 켜고 전환한다. 확대 없이 글자와 색이 바뀌고 중앙 안내가 클릭을 가로채지 않아야 한다. 밝은 배경에서 중앙 안내와 위아래 이름표·버튼이 겹치지 않는지 확인한다.

## 중앙 전환키 추가 전 검증

- Unity 격리 플레이에서 가상 패드·키보드·마우스로 녹화했다. [전체 영상](media/combat-input-hud/Gameplay.mp4)과 [HUD 확대 영상](media/combat-input-hud/HUD.mp4)은 11초, 30fps, 무음이다. 두 영상 모두 330프레임을 디코딩했다. [기본 화면](media/combat-input-hud/Gameplay.jpg)과 [기본·LT·Ctrl 비교](media/combat-input-hud/Controls.jpg)를 함께 확인할 수 있다.
- 기본 네 칸 164프레임, 스킬 네 칸 166프레임, 동시 표시 0프레임. 각 쌍의 중심과 프레임 크기(94×94), 키 중심 오프셋(0, 45)이 일치했다. 라온의 파도베기와 질풍 이연은 LT+X와 Ctrl+우클릭으로 사용했고 전환 뒤에도 남은 재사용 시간이 표시됐다.
- 조합 입력 검사에서 중복 실행을 방지하고 단일 실행으로 재측정했다. 입력 중재 후 패드와 키보드·마우스의 조합 12개에서 해당 기술만 전달됐다. Ctrl 없이 좌클릭·우클릭·Shift·Space·Q를 누르면 각각 공격·강공격·대시·점프·회피만 전달됐다. 미장착 기술은 입력 전달까지만 확인했다.
- Unity EditMode 입력 계약·조합 중재·입력 표시·슬롯 테스트 42건 통과, 실패·건너뜀 0건. 순수 C# 입력 중재 17건과 게임·UI·입력 테스트 코드의 보조 컴파일도 통과했다. Player·Addressables 빌드는 실행하지 않았다.
- 실물 패드와 네 기술을 모두 장착했을 때의 조작감은 사용자 테스트 대기다. 플레이 진입 시 기존 지형 나무 ID와 메시 재질 수 불일치 로그가 있었다.
