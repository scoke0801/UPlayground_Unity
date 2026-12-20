# 콘솔 메뉴 후속 리워크 요청문

## 다음 세션에 바로 붙여넣기

```text
UPlayground에서 사용자 확정안인 공통 메뉴와 가방을 기준으로 나머지 일곱 페이지의 본문을 전면 리워크해 줘. 대상은 지도·제작·임무·동료·펫·도감·게임이야. 현재 가방의 구조와 상단 탭, 하단 조작 안내, 입력과 정지 규칙은 유지해. 실제 Unity 프로젝트에 코드·프리팹·ImageGen 원화와 참조를 반영하고 검증까지 진행해 줘.

저장소의 AGENTS.md와 docs/wiki/player-ui.md에서 시작해. 아래 자료와 실제 프리팹을 대조하고 패드·키보드 기준 화면 두 장을 먼저 열어 봐.
- Assets/docs/design/ui-player/CONSOLE_MENU_DESIGN.md
- Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md
- docs/work-status/console-menu.md
- docs/work-status/evidence/console-menu/inventory-pad.jpg
- docs/work-status/evidence/console-menu/inventory-keyboard.jpg

미술 방향
밝은 종이의 여백, 가장자리의 옅은 푸른 수묵, 짙은 남색 상세 영역과 주홍 붓결을 이어 가 줘. 캐릭터와 물품은 선명한 현대 서브컬처 판타지풍으로 유지해. 전통 복식과 기와, 민속 문양 위주의 조선풍 아이콘은 피하고 작게 봐도 기능이 읽히는 실루엣을 써 줘. 콘솔 RPG와 상용 서브컬처 게임의 공식 메뉴 자료를 웹에서 조사하고, 화면별로 어떤 조작 흐름을 참고했는지 출처를 남겨 줘.

기존 프레임·붓결·글리프·캐릭터 원화를 먼저 재사용해. 부족한 아이콘과 프레임은 ImageGen으로 새로 만들고, 투명 여백과 가장자리, 축소 가독성, 스프라이트 분할과 필요 시 9슬라이스를 확인해. Assets/04.Images/UI/의 원화와 .meta, 실제 프리팹이나 데이터의 참조를 함께 관리해. 문자·수치·키 표시는 런타임 UI로 두고 다른 게임의 원화나 화면을 복제하지 마.

그대로 유지할 동작
- 지도 → 가방 → 제작 → 임무 → 동료 → 펫 → 도감 → 게임 순서와 현재 탭의 주홍 밑줄을 유지해. 공통 프레임의 안전 영역은 상단 9%, 본문 86%, 하단 5%야. 페이지별 루트와 전환 연출, 스크롤, 미리보기가 공통 띠를 덮거나 클릭을 가로채지 않게 해.
- Start와 백틱으로 마지막 페이지를 열고 첫 진입은 가방으로 해. View와 M은 지도, LT/RT와 Q/E는 메인 전환, LB/RB와 Z/C는 하위 분류야. I는 가방, P는 동료야. B/Esc로 한 단계씩 돌아가고 대상과 포커스를 복원해. 확인창과 하위 화면을 조작할 때 뒤의 탭과 Start가 작동하지 않게 해.
- 메뉴가 열린 동안 정지를 유지하고 마지막에만 해제해. 기존 감속과 다른 정지 요청을 보존하고 트윈은 SetUpdate(true)를 사용해. 전투 중 가방 사용 제한과 필드 퀵슬롯은 유지해. 옛 HUD 메뉴 아이콘·물결표와 오른쪽 격자 패널을 되살리지 마.

페이지별 목표
- 지도는 지도 면적을 우선해. 지역·범례와 필터·확대 축소·이동 확인을 정리하고 탭 전환과 줌 입력을 분리해.
- 제작은 분류, 레시피 목록, 결과와 재료를 연결해. 보유량과 부족량, 제작 가능 여부, 제작 뒤 바뀐 수량과 선택이 바로 읽혀야 해.
- 임무는 상태별 목록에서 목표와 진행 상황을 바로 읽게 해. 추적·완료·포기 조건을 보존하고 포기처럼 되돌리기 어려운 행동은 확인 절차를 점검해.
- 동료는 캐릭터 일러스트와 전투 편성을 중심으로 구성해. 현재 선택, 배치, 저장 여부를 구분하고 스킬트리에서 돌아와도 원래 동료에 포커스가 있어야 해.
- 펫은 미리보기와 동행 상태, 스킬과 지원 슬롯을 명확히 구분해. 잠긴 항목과 빈 슬롯을 구분하고 메뉴 정지 중 미리보기도 점검해.
- 도감은 필터와 목록에서 상세로 자연스럽게 이어지게 해. 미발견·발견 상태를 구분하고 기존 공개 조건을 유지해. 긴 설명과 미리보기 모두 화면 안에 들어와야 해.
- 게임은 재개·저장·설정·수련장·타이틀·종료를 패드만으로 이용할 수 있게 해. 수련장 표시 조건과 저장·설정 하위 화면의 복귀 동작을 보존해.

가방은 왼쪽 동료와 장비, 중앙 목록, 오른쪽 상세와 고정 행동이 기준이야. 다른 페이지에서는 같은 정보 위계와 입력 피드백을 살리면서 지도·캐릭터·미리보기 등 주 콘텐츠에 맞춰 열 수와 폭을 정해. 빈 목록·긴 한글·선택·선택할 수 없는 이유·확인·취소 후 복귀까지 설계해. 게임 데이터, 해금 규칙과 저장 형식은 그대로 유지해.

기술 및 검증
ConsoleMenuFrame과 ConsoleMenuSession을 공통으로 쓰고 UI_Base.MainPageOrder, UIPrefabDatabase와 연결된 실제 페이지 및 생성기를 확인해. 기존 GUID와 참조를 보존하고 생성기를 다시 실행해도 새 구성이 유지되게 해. 사용자의 미커밋 변경과 Git 추적 밖 원본을 지켜 줘.

Unity Editor는 이미 열린 하나만 사용해. 관련 EditMode 검사와 화면별 프리팹 미리보기를 확인하고 1280×720, 1024×768, 2100×900에서 공통 탭의 좌우와 중앙 클릭, 고정 행동 영역, 포커스와 스크롤을 점검해. 사용자나 다른 작업의 플레이는 중단하지 마. 실제 플레이·실물 패드·미술 품질은 편집기 검사와 구분해서 보고해. 별도 지시 없이 Player·Addressables 빌드나 커밋은 하지 마.

페이지별 적용 결과와 대표 화면, 테스트 결과와 남은 사용자 확인 항목을 docs/work-status/console-menu.md에 기록하고 docs/wiki/player-ui.md의 기존 행을 갱신해. 최종 답변에 확인 가능한 화면과 문서 링크를 포함해 줘.
```

## 한 페이지만 맡길 때

다음 문장을 별도 세션에 붙여넣고 메뉴 이름만 바꾼다. 화면의 우선순위나 작업 순서를 새로 정할 수 있다.

```text
docs/전달용/console_menu_next_prompt.md의 요청문을 읽고 이번 세션은 ‘제작’ 본문에만 적용해 줘. 사용자 확정안인 공통 메뉴와 가방 구조를 유지하고 다른 페이지 본문은 변경하지 마. 실제 연결, 편집기 검증, 대표 화면과 문서 갱신까지 진행해 줘.
```

## 시작점

[확정 설계](../../Assets/docs/design/ui-player/CONSOLE_MENU_DESIGN.md) · [작업 상태](../work-status/console-menu.md) · [플레이어 UI 위키](../wiki/player-ui.md) · [패드 기준 화면](../work-status/evidence/console-menu/inventory-pad.jpg) · [키보드 기준 화면](../work-status/evidence/console-menu/inventory-keyboard.jpg)

| 메뉴 | 페이지 코드 | 프리팹 | 관련 저작 코드 |
|---|---|---|---|
| 지도 | [UI_Scene_Map](../../Assets/02.Scripts/UI/Scene/Map/UI_Scene_Map.cs) | [지도 프리팹](../../Assets/03.Prefabs/UI/Scene/Map/UI_Scene_Map.prefab) | [UIMapPanelsBuilder](../../Assets/02.Scripts/UI/Editor/UIMapPanelsBuilder.cs) |
| 제작 | [UI_Scene_CraftMenu](../../Assets/02.Scripts/UI/Scene/Crafting/UI_Scene_CraftMenu.cs) | [제작 프리팹](../../Assets/03.Prefabs/UI/Scene/Craft/UI_Scene_CraftMenu.prefab) | [UICraftMenuPrefabBuilder](../../Assets/02.Scripts/UI/Editor/UICraftMenuPrefabBuilder.cs) |
| 임무 | [UI_Scene_QuestMenu](../../Assets/02.Scripts/UI/Scene/Quest/UI_Scene_QuestMenu.cs) | [임무 프리팹](../../Assets/03.Prefabs/UI/Scene/Quest/UI_Scene_QuestMenu.prefab) | [UIQuestMenuPrefabBuilder](../../Assets/02.Scripts/UI/Editor/UIQuestMenuPrefabBuilder.cs) |
| 동료 | [UI_Scene_PartyMenu](../../Assets/02.Scripts/UI/Scene/Party/UI_Scene_PartyMenu.cs) | [동료 프리팹](../../Assets/03.Prefabs/UI/Scene/Party/UI_Scene_PartyMenu.prefab) | [UIPartyMenuPrefabBuilder](../../Assets/02.Scripts/Editor/UIPartyMenuPrefabBuilder.cs) |
| 펫 | [UI_Scene_PetMenu](../../Assets/02.Scripts/UI/Scene/Pet/UI_Scene_PetMenu.cs) | [펫 프리팹](../../Assets/03.Prefabs/UI/Scene/Pet/UI_Scene_PetMenu.prefab) | [PetSystemAuthoring](../../Assets/02.Scripts/Editor/PetSystemAuthoring.cs) |
| 도감 | [UI_Scene_MonsterCodex](../../Assets/02.Scripts/UI/Scene/Codex/UI_Scene_MonsterCodex.cs) | [도감 프리팹](../../Assets/03.Prefabs/UI/Scene/Codex/UI_Scene_MonsterCodex.prefab) | [UIMonsterCodexPrefabBuilder](../../Assets/02.Scripts/UI/Editor/UIMonsterCodexPrefabBuilder.cs) |
| 게임 | [UI_Scene_PauseMenu](../../Assets/02.Scripts/UI/Scene/UI_Scene_PauseMenu.cs) | [게임 프리팹](../../Assets/03.Prefabs/UI/Scene/UI_Scene_PauseMenu.prefab) | [UIPauseMenuPrefabBuilder](../../Assets/02.Scripts/UI/Editor/UIPauseMenuPrefabBuilder.cs) |
