# 플레이어와 화면

UI 신규 작성과 개선은 [UI/UX 저작 규약 정본](../../Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md)을 따른다. 메뉴·팝업 구성은 3.4~3.5절, 입력과 사진 검수는 7~8절에서 확인한다.

| 주제 | 현재 판정 | 작업 상태 |
|---|---|---|
| 아이템과 안내 아이콘 | 나침반·아이템·일반 UI 총 32종 적용. 일반 UI 6종의 연결 16건 확인. 드롭 25종 중 특수 회복물약 등 13종을 추가로 다듬고 Unity 세 방향 촬영. 실제 플레이 사용자 테스트 대기 | [일반 UI 비교](../work-status/icon-review.html#hold) · [드롭 조형 비교](../work-status/field-drops.html#unique) · [검증](../work-status/icon-review.md) |
| 훈련장·가이드·부활·길드 의뢰·상점 | 공용 글꼴·붓터치 버튼, 훈련장·가이드 한지와 부활 원형 회복 표시. 대련 방식별 설정과 길드 의뢰 목록·수령 배치 개선. Unity 프리팹 5장 확인, EditMode 51건 통과. 실기 조작·수주·미술 사용자 테스트 대기 | [화면 사진과 검증 절차](../work-status/menu-sheets.md) |
| 게임 탭 원화 | RiverBasin4km 갈림길의 카툰풍 배경을 흐린 낮 색감으로 조정했다. 배경 참조와 12명 합성 확인. 기존 프리팹의 캐릭터 전환과 미등록 처리는 유지했다. 실제 재진입과 미술은 사용자 테스트 대기 | [적용과 검증](../work-status/console-menu.md#게임-탭-원화) · [12명 미리보기](../work-status/evidence/console-menu/pause-layers.jpg) |
| 타이틀과 주인공 선택 | 타이틀 왼쪽 메뉴의 선택 항목에만 먹선 표시. 주인공 선택은 배경 이미지 없이 기존 딤을 쓰고 카드·상세에 한지 적용. 프리팹 참조 검사 통과. 새 배치와 실제 조작은 사용자 테스트 대기 | [적용 범위와 검증](../work-status/title-character-menu.md) |
| 콘솔 게임식 수묵 메뉴 | 도감 그림 중앙 정렬, 동료 상세 잘림과 전신 중복 수정, 원형 강조와 옛 회색 배경 제거, 닫을 때 패널이 남는 현상과 탭 전환 끊김 수정. 편집기 검사 통과. 실제 조작과 미술은 사용자 테스트 대기 | [설계](../../Assets/docs/design/ui-player/CONSOLE_MENU_DESIGN.md) · [제보 반영](../work-status/console-menu.md#사용자-제보-반영) · [여덟 화면과 검증](../work-status/console-menu.md#일곱-본문-검증) · [닫기 수정](../work-status/console-menu.md#닫을-때-패널이-남는-현상-수정) · [탭 전환 수정](../work-status/console-menu.md#탭-전환-끊김-수정) |
| 적 체력 HUD | 일반·정예 머리 위 추적, 보스 상단 고정, 속성 아이콘 연동. 이름 먹선을 체력바 폭 기준으로 늘림(EditMode UI 검사 통과, 화면 미확인), 플레이 사용자 테스트 대기 | [상태와 HP01~05](../work-status/enemy-hp-hud.md) |
| 상호작용 입력 우선순위 | F·RT 공유. 근접 브레이크→구조→원거리 연계→대화·조사→줍기(전멸 직전 구조 우선). 선택 검사 8/8 통과, IP01~11 사용자 테스트 대기 | [설계](../../Assets/docs/design/ui-player/INTERACTION_PRIORITY_DESIGN.md) · [상태](../work-status/interaction-priority.md) |
| 보스 등장 이름 패널 | 먹선과 금색 장식, 한국어 이름을 화면 오버레이에 고정하고 대기 모션이 재생되는 2초간 이름을 유지한 뒤 암전. 6종 프리뷰 확인, 실제 조우와 전투 화면 복귀는 사용자 테스트 대기 | [영상과 검증 범위](../work-status/boss-intro.md#등장-영상) |
| 공격·스킬 HUD | [연쇄 초상 띠](../work-status/combat-input-hud.md#연쇄-초상-띠)에 HUD 먹선·금선과 사선 초상 적용. 2·4인 화면 확인.  [좌하단 소모품 퀵슬롯](../work-status/combat-input-hud.md#소모품-퀵슬롯)은 우측 원형 패널 지름의 75%로 확대하고 중심 높이를 맞춤. 패드 LT+십자키, 키보드 F1~F4 즉시 사용. 키보드는 사용한 칸만 강조, 패드는 LT·저체력 강조. 물약 5초·음식 10초를 계열별로 공유하고 남은 초와 원형 게이지를 표시. 계열 타이머 Mono 검사 통과. 보조 컴파일과 Mono 입력 중재 2건 통과, 실화면과 단일 소비 사용자 테스트 대기. 아래 대시와 오른쪽 브레이크·연쇄 안내 반영. 대기 시 브레이크 방패·키·이름을 함께 흐리게 표시하고 연쇄 가능 시 네 검으로 바꿔 한 번 강조한다. 기존 배치·설정 EditMode 10/10, 강조 변경 후 EditMode 미실행. [브레이크와 4인 연쇄 전용 아이콘](../work-status/evidence/combat-input-hud/ContextIcons.png) 두 테마 연결 후 보조 컴파일 통과, Unity 로드·실제 입력 사용자 테스트 대기. 수묵 패널과 구조 안내, 선택 먹선에 겹쳐 흐르는 개별 완충 물빛, 아이템 먹선 반영. 화면 클릭 FX를 스킬 슬롯의 물감 번짐으로 통일(화면 확인은 사용자 테스트 대기). 공용 게이지 ⅓·⅔ 구름 눈금과 양끝에 동일한 별빛·광륜·불티 적용. [상태별 별도 렌더 시안](../work-status/evidence/combat-input-hud/CloudSealStates.png) 확인, UI·편집기·테스트 보조 컴파일 및 HLSL 단독 컴파일 통과. Unity 화면·EditMode 미확인. 실전 완충·모션 축소·아이템 가독성 사용자 테스트 대기 | [상태와 Unity 화면](../work-status/combat-input-hud.md) · [물결 MP4](../work-status/evidence/combat-input-hud/PartyInkFlow.mp4) |

> 이 페이지는 아직 옛 작업 일지 형식이다. 새 기록은 [분야 페이지 작성 규칙](README.md#분야-페이지-작성-규칙)대로 작업당 한 행으로 쓰고, 이 페이지를 수정할 때 [월드와 아트](world-art.md)처럼 표 형식으로 바꾼다.

**낙하 피해(2026-12-12 갱신).** 8m 초과 착지는 피해를 받고 22m 이상은 최대 체력 50%를 잃으며 착지한 자리에 남는다. 위치 복귀는 바닥도 수면도 없는 맵 이탈에만 남겼다. 깊은 물·활공은 안전하다. 정상 컴파일·Movement EditMode 449/449 통과, 플레이는 사용자 테스트 대기. 플레이어 프리팹 연결은 Git 추적 밖이다. [설계](../../Assets/docs/design/ui-player/FALL_SYSTEM_DESIGN.md) · [상태](../work-status/fall-system.md)

**행글라이더 장비 기반 반영(2026-12-05).** 파티 공용 칸에 행글라이더를 장착해야 날 수 있고, 4등급의 속도·고도·스태미나는 등급 SO가 정한다. 기존 저장·다른 월드는 3등급을 지급한다. 관련 EditMode 106/107(실패 1건은 기존 수영 회복 검사)과 MCP 격리 Play에서 1·3등급 수치를 확인했다. 강유역 새 게임은 마루 의뢰에서 낡은 행글라이더를 빌리고(MCP 격리 Play에서 장착·비행·보고까지 확인), 2등급 제작을 더했다. 인벤토리 UI 프리팹은 Git 추적 밖이다. 조작감은 사용자 테스트 대기다. [설계](../../Assets/docs/design/content/RIVER_BASIN_ONBOARDING_FLOW_DESIGN.md#5-활공-장비-신규-시스템-설계) · [비행 입력 계약](../../Assets/docs/design/ui-player/GLIDING_INPUT_DESIGN.md) · [상태](../work-status/river-basin-onboarding-flow.md#구현-2단계--행글라이더-장비-기반--2026-12-05)

RiverBasin4km의 두 출발 메인 퀘스트는 수락과 목표 달성 시 기존 퀘스트 HUD를 잠시 표시한다. 퀘스트 에셋의 `showInHudOnUpdate`로 지정한다. [작업 상태](../work-status/river-basin-story-writing.md#촌장과-경비병을-거치는-출발-퀘스트)

RiverBasin4km에서는 플레이를 새로 시작할 때 구름의 시작 배치가 달라진다. 같은 플레이 중 재입장하면 처음 정한 배치를 이어 쓴다. 실제 화면 비교는 사용자 테스트 대기다. [구름 배치 작업 상태](../work-status/river-basin-world.md#플레이마다-달라지는-구름-배치)

RiverBasin4km에 기본 하늘 프로필을 연결해 구름 이동이 세계 시계를 사용하도록 했다. Unity에서 저장 참조를 확인했고 치트 배속에 따른 화면 비교는 사용자 테스트 대기다. [시계 배속과 구름 이동](../work-status/river-basin-world.md#시계-배속과-구름-이동)

**전망실 지도대 조사.** RiverBasin4km 중앙 성채 최상층에서 지도대를 조사하면 전체 지도의 안개가 걷힌다. 밝힌 영역은 기존 탐험 기록으로 저장된다. [동작과 검증](../work-status/river-basin-lookout-map.md)

지도 탐험 안개(2026-11-27): [설계](../../Assets/docs/design/ui-player/MAP_EXPLORATION_FOG_DESIGN.md)·[작업 상태](../work-status/map-exploration-fog.md). RiverBasin4km 전체 지도에서 지나간 주변만 드러나고, 마을·포탈·NPC·적 아이콘은 안개 속에서 숨는다(퀘스트·사용자 마커는 유지). 세이브 3.7에 기록하며 이전 저장은 전부 안개다. HUD 미니맵·지역 목록은 레거시라 대상에서 뺐다. Editor·Development 빌드용 치트(지역 이동 탭 `현재 지도 전부 밝히기`, 저장에 남음)를 추가했다. 컴파일·UI EditMode 193/193·Development 설정 스크립트 컴파일·펫 저장 31/31 통과. Play Mode에서 안개 표시와 임시 마커의 표시/숨김을 확인했고 치트의 Play 확인은 미수행이다. 이동·저장·입력·치트와 체감은 MF01~MF10 사용자 테스트 대기다.

퀘스트 길안내 연출(2026-11-29). X 또는 L3+서쪽 버튼을 누르면 붉은 나비 6마리가 차례로 날아올라 길을 안내한다. 5초가 지나거나 재생 중 다시 누르면 최대 2.4초 동안 디졸브된다. 실제 월드의 길안내·미관·입력은 사용자 테스트 대기다. [설계](../../Assets/docs/design/ui-player/QUEST_PATH_GUIDANCE_DESIGN.md) · [작업 상태 및 확인 절차](../work-status/quest-path-guidance.md#재입력-디졸브와-붉은-나비-6마리-2026-11-29)

**RiverBasin4km 섬과 보행교 미니맵.** 남부 호수의 섬 8개와 보행교 10개가 들어간 실제 지형을 4096×4096으로 다시 촬영했다. 기존 미니맵 스프라이트 GUID와 좌표를 유지했다. [지도와 검증](../work-status/river-basin-world.md#4km-남부-호수-섬)

**RiverBasin4km 지도 배경.** 12월 11일 재촬영한 4096×4096 지도를 기존 배경 스프라이트에 반영하고 Unity에서 지도 설정 연결을 확인했다. 북부 폭포 동굴 타일의 유실된 지면 칠을 복원한 상태로 전체를 찍었다. 새 배경의 게임 화면은 `RB-MAP05` 사용자 테스트 대기다. [재촬영과 확인 절차](../work-status/river-basin-world.md#4km-미니맵-재촬영과-ctrl-이동)

미니맵 물 가독성 수정(2026-11-15): 활성 물 표면7개에 밝은 파랑 불투명 재질을 임시 적용해 재촬영·배경 연결했다. 촬영 후 원래 재질7/7 복원 확인, 씬·품질 설정 보존. [현재 지도·검증](../work-status/lake-waterfall.md#폭포-반영-미니맵-재촬영--2026-11-15).

폭포 미니맵 갱신(2026-11-15): 현재 호수 월드를3600×4200 재촬영해 LakeVillage MinimapConfig 배경에 반영했다. 기존 GUID·중심·범위 유지, 폭포 원본 픽셀과 임포트 참조 확인. 실제 HUD 가독성은 사용자 확인 대기. [작업 기록](../work-status/lake-waterfall.md#폭포-반영-미니맵-재촬영--2026-11-15).

드롭 표시 후속(2026-11-14): [분산·크기 개선과 DS01~05](../work-status/drop-item-scatter-size.md). 새 보상의 목표 간격0.55m/최대반경1.2m·지형 안전 후보 검사, 모델0.38m·부유0.35m·이름표 기준0.75m와 링/기둥 축소 반영. 이름표 크기/겹침 회피·클릭/패드·획득 거리4m는 유지한다. 컴파일/관련 EditMode22/22·실제 모델3종 크기 검사 통과, 실제 화면/수거·저장은 사용자 테스트 대기다.

## 정본

- [UI와 입력 저작](../../Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md)
- [펫 V2 설계](../../Assets/docs/design/ui-player/pet-system/PET_SYSTEM_V2_DESIGN.html), [V2 구현 기록](../work-status/pet-system/PET_SYSTEM_V2_IMPLEMENTATION.html)
- [펫 V3 설계(전투 지원·성장 고도화)](../../Assets/docs/design/ui-player/pet-system/PET_SYSTEM_V3_DESIGN.html), [V3 상태·P1~P3 검증·사용자 테스트](../work-status/pet-system/PET_SYSTEM_V3_STATUS.md)
- [지역 하늘 설계](../../Assets/docs/design/world-art/environment/REGIONAL_SKY_ATMOSPHERE_DESIGN.html), [하늘 후속 확인](../work-status/regional-sky/REGIONAL_SKY_FOLLOWUP_TEST_SPEC.html)
- RiverBasin4km에 태양 방향을 따라 지평선과 구름을 물들이는 황혼 효과를 적용했다. 태양 원반을 점진적으로 감쇠하고 볼륨 구름은 지평선 부근에서 확산광을 거쳐 밝은 면을 바꾼다. 적운과 고층운의 형태가 천천히 변한다. 실제 전환 화면과 구름 흐름은 사용자 테스트 대기다. [하늘 전환 검증 상태](../work-status/regional-sky/sky-transitions.md)
- 황혼이 끝난 뒤 지평선과 구름에 푸른빛이 남도록 4km 하늘 프로필을 조정했다. [고정 카메라 밝기 비교](../work-status/regional-sky/sky-transitions.md#황혼에서-밤으로-넘어갈-때의-밝기)

## 진행 기록

**훈련장 진입 불가 수정(2026-11-28).** `1674cd12`의 씬 목록 정리에서 `CombatTestMap`·`CameraTestMap`이 빌드 설정에서 빠졌다. 그래서 `TrainingGroundTravel.CanEnter`가 거짓이 되어 게임 메뉴의 훈련장 버튼이 숨겨졌다. 두 씬을 다시 등록했고, 설정의 훈련 맵·복귀 지역이 씬 목록에 켜져 있는지 확인하는 EditMode 검사를 추가했다. `BuildProfile_Developement`·`BuildProfile_Release`의 씬 목록은 변경하지 않았다. 두 프로필에는 훈련 맵과 RiverBasin4km이 없으므로 Player 빌드 구성은 별도 결정이 필요하다. 검증: Play Mode에서 스크립트 호출로 RiverBasin4km → `CombatTestMap` 입장, 훈련 세션 등록, 대련 시작, 입장 전 좌표 복귀를 확인했다. 게임 메뉴 버튼을 통한 실제 조작과 카메라 테스트 맵 입장은 사용자 테스트 대기이며, 추가한 EditMode 검사는 미실행이다. 복귀 중 `LayaTrainingHost.OnDestroy` → `ShowSummary`(84행)에서 `NullReferenceException` 1건이 기록됐다(미수정).

**구름의 태양 가림.** Day Sky에서 구름 투과율에 따라 태양 원반을 감쇠한다. 얇은 구름은 빛을 일부 통과시키고 두꺼운 구름은 원반을 가린다. Unity 셰이더 검사, 관련 EditMode 32건, GPU 픽셀 비교를 통과했다. 이동하는 구름을 실제 TPS 카메라에서 보는 검수는 사용자 테스트 대기다. [검증과 확인 절차](../work-status/regional-sky/sun-cloud-occlusion.md)

**지면의 구름 그림자.** RiverBasin4km의 볼륨 구름이 태양광을 가리는 곳에 이동하는 그늘을 적용했다. 관련 EditMode 39건과 GPU 투과율 검사를 통과했다. 실제 TPS 화면은 사용자 테스트 대기다. [검증과 확인 절차](../work-status/regional-sky/sun-cloud-occlusion.md#지면의-구름-그림자)

훈련장 스태미나 후속(2026-11-15): [정정·연결 복구·HUD05](../work-status/hud-pet-effects-gauge.md#훈련장-스태미나-후속). 사용자 정정에 따라 상시 표시를 철회하고 필드와 같은 소비/회복 표시·지연 숨김을 유지한다. HUD보다 늦게 준비되거나 씬 이동으로 바뀐 플레이어의 이벤트·위치 추적 연결 누락을 보완했다. 정상 컴파일·수정 후 스태미나 EditMode 10/10 통과, 실제 훈련장 화면은 사용자 테스트 대기다.

HUD 배치·게이지 후속(2026-11-15): [반영·검증·HUD01~04](../work-status/hud-pet-effects-gauge.md). 펫 대기 표시 숨김·발동 알림 오른쪽 분리, 버프/디버프 행 48px 하향과 게이지 초기화 순서에 따른 이벤트 구독 누락 보완을 반영했다. 11월 20일 필살기 키 안내의 프리팹 참조를 복구해 관련 EditMode 42/42를 통과했다. [HUD06 실물 장치 전환 확인](../work-status/hud-pet-effects-gauge.md#필살기-입력-안내-후속). 실제 훈련장 교체·재진입과 화면 품질은 사용자 테스트 대기다.

펫 V3 P1~P3(2026-11-14): [상태·최종 검증·사용자 테스트](../work-status/pet-system/PET_SYSTEM_V3_STATUS.md). 신호 지원·공용 유대 3원천·두 슬롯·가벼운 손놀림·브레이크 교란과 메뉴/HUD를 반영했다. 전체 구현 후 최종 펫 EditMode72/72·AI 회귀27/27·PlayMode16/16, 펫 GA/GE42개 오류0·경고0 및 UI 연결을 확인했다. 전수 GAS에는 범위 밖 오류7·경고599가 남아 있다. A/B는 Astra 재검토 후 보류 유지. 실제 반응·성장 속도·패드/화면·교란 밸런스는 사용자 테스트 대기다.

공중 비행 버그 수정(2026-11-28): [원인·검증·GF01~GF03](../work-status/gliding-input.md#활공-펫-재탑승스태미나-소모-수정2026-11-28). 이중 점프 뒤 펫이 새 행글라이더에 다시 타지 않던 착지 대기 조건을 보완하고, 활공 순항에 초당 5의 스태미나 소모를 추가했다(가속 중에는 기존 15). 관련 EditMode 115/116 통과, 실패 1건은 수영 회복 규칙과 어긋난 기존 검사다. 실제 비행은 사용자 테스트 대기다. 개발 빌드에서는 F11 치트 패널의 [행글라이더 장착 버튼](../work-status/gliding-input.md#치트-패널-행글라이더-장착-버튼)으로 바로 시험할 수 있다(화면 확인 대기).

공중 비행 입력(2026-12-12 갱신): [입력 설계](../../Assets/docs/design/ui-player/GLIDING_INPUT_DESIGN.md)·[작업 상태](../work-status/gliding-input.md#ws-상승하강-폭-확대2026-12-12). 자동 순항·W 상승/S 하강·A/D 선회. 네 등급의 상승·하강 폭과 반응을 키우고 1등급도 약하게 오르게 했다. Movement EditMode 449/449 통과, 실제 조작은 미수행(GV01·GV02 사용자 테스트 대기).

드롭 이름표 후속(2026-11-13): [모델 조사·연결선 개선 상태·DI01~04](../work-status/drop-item-presentation.md), [모델 확장 검증](../work-status/drop-item-world-model-expansion.md). 장비 모델 재사용과 가늘어지고 흐려지는 연결선·실제 부유 추종·이름표 뒤 렌더링을 반영했다. 최종 소스 컴파일과 EditMode8/8은 후속에서 확인했다. 실제 비활성 수명·사용자 화면/획득 확인은 대기다.

| 항목 | 근거 | 반영과 검증의 경계 |
|---|---|---|
| 슈퍼 점프·활공 | 작업 상태 문서(2026-11-13 output 정리로 삭제) | Raon 인게임 연결·도약 지면 VFX 기록. 문서 상단 최신 범위는 Raon, 다른 캐릭터 확대를 가정하지 않음. 실제 인게임 입력·지형별 시각 검수 미수행 |
| 펫 화면 V2 | 검사 JSON(2026-11-13 output 정리로 삭제) | Unity 내 검증 메서드 직접 호출·참조 검사와 API/EventSystem 기반 화면 확인 기록. 실물 패드·월드 전투 중 거래·독립 Player는 미수행. NUnit Test Runner 전체 테스트 결과로 바꾸어 표현하지 않음 |
| 하늘·날씨 개선 | 결과·테스트 요약(2026-11-13 output 정리로 삭제) | 관련 EditMode 38/38 기록. PlayMode는 사용자 테스트 대기. 이 후 변경된 환경·셰이더가 있다면 재검증 범위에 포함 |
| 지역 하늘 | 기존 확인 JSON(2026-11-13 output 정리로 삭제) | 하늘·날씨 후속 변경과 함께 대조. 현재 화면 품질은 재확인 |

[툰 워터 월드 분석·상태](../work-status/toon-water-world.md)에 기존 수영·잠수와 수중 렌더링의 재사용 지점 및 신규 설계와의 차이를 연결했다. 설계 연결만으로 기존 하늘·날씨·카메라의 검증 상태가 바뀌지 않는다.

[수영·화면 후속](../work-status/water-swim-interaction-fix.md): 캐릭터 잠수 기반 HUD 착색 제거·숨 경고 유지, Shift 홀드 고속 수영·카메라 방향 수직 이동과 수영 중 즉시 획득 반영. 관련 EditMode 85/85 통과. 실제 입력·획득/저장 플레이는 사용자 테스트 대기.

시선 기반 수영 개선(2026-11-14): [통합 설계](../../Assets/docs/design/world-art/environment/TOON_WATER_EXISTING_INTEGRATION.md#시선-기반-수직-반응-개선)와 [후속 상태](../work-status/water-swim-interaction-fix.md#2026-11-14-시선-기반-상승하강-개선)에 웹 조사·적용·검증을 반영했다. 전용 상승·하강 키 없이 수평 여유±4도·배율2.6·진입대기0.1초·수직수렴14/s의 공통 SO를 연결하고 경계각 반올림에 의한 잠수 진입을 막았다. 정상 컴파일·관련 EditMode89/89·Unity 프리팹17/17과 현재 씬 Player 참조 검사 통과. 실제 조작 감각은 SS01~SS05 사용자 테스트 대기다.

모든 UI 트윈은 `SetUpdate(true)`를 적용한다. 초기 포커스·게임패드 이동·Cancel·탭 전환·일시정지 시 동작은 화면별 인수 조건이다. 문서와 자동 참조 검사만으로 조작 품질을 승인하지 않는다.

분야별 설계·상태·검증 문서 목록은 [설계 문서 분류](design-folder-map.md)에서 `UI·플레이어` 행을 본다. 가이드는 제외한다.

[위키 시작](README.md)


