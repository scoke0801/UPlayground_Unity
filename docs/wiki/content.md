폭포 뒤 보물상자 R4: 내부 중심선으로 이동·접지, 기존 ID와 보상 계약 유지. 개방형 공간의 진입 캡슐27표본과 Nav 경로 통과. 실제 획득·저장 왕복은 사용자 테스트 대기. [작업 상태](../work-status/lake-waterfall.md#r4-표시-결함개방형-공간--반영저장).

# 콘텐츠와 진행

> 이 페이지는 아직 옛 작업 일지 형식이다. 새 기록은 [분야 페이지 작성 규칙](README.md#분야-페이지-작성-규칙)대로 작업당 한 행으로 쓰고, 이 페이지를 수정할 때 [월드와 아트](world-art.md)처럼 표 형식으로 바꾼다.

2026-12-05 River Basin 시작의 마을에서 중앙 길드까지의 첫 여정 플로우를 설계했다. 전투·장비·제작·수집·펫·공중 이동·동료·수영 안내를 이동 경로와 의뢰 목표에 나눠 배치하고, 활공을 등급이 있는 장비로 확장하는 안을 더했다. 신규 NPC·몬스터·기믹 후보와 결정 항목을 정리했다. D1~D7은 사용자가 확정했고 활공 장비는 행글라이더로 부른다. 1단계(안내 겹침 정리: 월드별 장비 안내 끄기, 안내창 최소 간격, 목서 접근 생활 안내, 본선 추적 복귀)를 구현해 관련 EditMode 39/39를 통과했다. 플레이 확인은 사용자 테스트 대기다. 2단계 행글라이더 장비 기반도 반영했으며(MCP 격리 Play 확인, 사용자 테스트 대기) 3~5단계 중 마루의 행글라이더 의뢰, 동굴 목표, 2등급 제작을 반영했고 길목 전투와 스킬 포인트 안내 계기 이동도 반영했고, 안내 판정을 출전 파티 기준으로 고쳤다(MCP 격리 Play 확인, 사용자 테스트 대기). ⑤ 길가 쉼터(길손, 약 의뢰, 재생하는 잎 지점, 약초 생선구이, 닭 사냥감)도 반영했다. 이후 제작 한 줄 안내도 반영했다. 선택 의뢰와 아트 패스는 작업 상태를 본다. [설계](../../Assets/docs/design/content/RIVER_BASIN_ONBOARDING_FLOW_DESIGN.md) · [상태](../work-status/river-basin-onboarding-flow.md)

스토리 진행 지도(툴 런처 콘텐츠 / 퀘스트): 퀘스트·목표 마커·보스와 몬스터(등급별)·NPC·상호작용 품목 배치를 실제 데이터와 월드 씬에서 읽어, 미니맵 위에 스토리 구간이나 난이도 구간별로 그린다. 데이터·씬이 바뀌면 자동으로 다시 계산한다. 계획과 검증 기록은 프로필 SO의 수동 입력이다. 자동 검사 통과, 창의 시각 확인은 사용자 테스트 대기. [상태](../work-status/river-basin-story-writing.md#스토리-진행-지도-도구-2026-12-20) · [공유용 HTML](../work-status/river-basin-story-quest-map.html)

River Basin 4km 퀘스트 시나리오와 동료 합류 구간을 초안으로 썼다(본선 보스 포함, 합류 장면 6곳, 구간별 경험치 배분). 인물·사정은 신규 제안이며 확정 전, 데이터 미변경. [시나리오](../../Assets/docs/design/content/RIVER_BASIN_QUEST_SCENARIO.md) · [상태](../work-status/river-basin-story-writing.md#퀘스트-시나리오와-동료-합류-구간)

River Basin 4km의 첫 동료 릴리 구조 지점을 마을 북서쪽 큰길에서 이어지는 동굴 안쪽으로 옮겼다. 샛길의 보물상자를 열고 위장 미믹을 처치하면 철창이 열린다. 안쪽 미믹을 이긴 뒤 릴리를 살피고 동행 대화를 마치면 합류한다. [시작 동굴 배치와 검증](../work-status/river-basin-starter-cave.md)

시작 동굴 상자를 열면 실제 보상인 회복약 세 병이 상자 안에서 보인다. 받으면 잠시 뒤 빈 상자가 되고, 가방이 가득 차면 나중에 받을 수 있도록 물약이 남는다. [보상 연출과 확인 절차](../work-status/river-basin-starter-cave.md#외관과-보물상자-재작업)

- 2026-11-15 [폭포 뒤 숨은 보물상자](../work-status/lake-waterfall.md#r3-낙수-수정숨은-동굴--반영검증): 동굴 안 고급 회복물약3개를 기존 DropItemActor·DungeonTreasure·SceneEntityId 계약으로 연결했다. 공유 저장/중복 방지 테스트와 실제 데이터 Ledger 보조 검사 통과. 실제 획득·지역 왕복/저장 복원·발견의 즐거움은 사용자 테스트 대기다.

펫 종료 수명 후속: 시작 경로 반복 측정에서 종료 중 틱 싱글톤이 null인 경우 PetManager 정리가 중단되는 오류를 수정했다. 짧은 PlayMode1/1과 실제 월드 종료에서 핸들36개 해제·정리 완료를 확인했다. [시작 경로 상태/근거](../work-status/startup-profiling.md)의 8단계를 본다. 펫 저장·동행 조작·연출 변경은 없다.

## 정본

- [콘텐츠 저작 규칙](../../Assets/docs/guide/CONTENT_SYSTEM_AUTHORING_GUIDE.md)
- [스토리 저작](../../Assets/docs/guide/STORY_PLOT_AUTHORING_GUIDE.md), [대사 어투](../../Assets/docs/guide/game_dialogue_natural_korean_guide.md)
- [게임 스토리 작성 스킬](../../.claude/skills/uplayground-story-writing/SKILL.md) · [River Basin 4km 메인 스토리 줄기](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md)
- [생명의 호수 내러티브 개편 계획](../../Assets/docs/design/content/lake-of-life/LAKE_OF_LIFE_NARRATIVE_OVERHAUL_PLAN.md)
- [현행 개편 구현 기록](../reviews/LAKE_NARRATIVE_OVERHAUL_IMPLEMENTATION.md), [개편 대사 원고](../reviews/LAKE_NARRATIVE_OVERHAUL_DIALOGUES.txt)
- [시나리오 전체 계획](../../Assets/docs/design/content/scenario-gameplay/00_MASTER_PLAN.md), [인수와 추적](../work-status/scenario-gameplay/07_ACCEPTANCE_AND_TRACEABILITY.md)

실제 재생 문안과 진행은 Dialogue/Quest/Flow 에셋을 조회한다. 원고나 계획이 실행 데이터를 자동으로 대체하지 않는다. 이번 정리는 플롯·대사·게임 에셋을 수정하지 않았다.

## 진행 기록

| 지역 콘텐츠 | 구현·검증 | 상태 |
|---|---|---|
| 호수 섬 | 「그물에서 풀린 줄」, 양쪽 수문과 방류, 암릉·수문 보상 상자를 배치했다. 씬 참조 확인, 실제 획득과 저장 복원은 사용자 테스트 대기다. | [좌표와 검증](../work-status/river-basin-world.md#호수-섬-조형-시안) |

- River Basin 4km 길드 접수대는 양피지 의뢰서와 상세창에 의뢰자·등급·보상을 표시한다. Unity Editor에서 기본 의뢰 세 건과 빈 목록의 표시를 확인했다. [작업 상태](../work-status/river-basin-guild-quest-board.md)

- 2026-12-10 River Basin 4km 전역의 퀘스트·몬스터·아이템·상호작용·퍼즐 배치 설계 초안을 작성했다. 현재 콘텐츠가 첫 본선에 몰려 있고, 확인한 신규 몬스터 7종은 드롭표와 경험치가 비어 있으며 배치별 레벨 항목이 없다. 구현은 하지 않았고 D1~D8은 결정 대기다. [설계](../../Assets/docs/design/content/RIVER_BASIN_CONTENT_PLACEMENT_DESIGN.md) · [실측과 상태](../work-status/river-basin-content-placement.md)

- 2026-12-02 시작의 마을에 선택 의뢰 「호숫가에서 사는 법」을 추가했다. 출구 경비병에게 칼을 받은 뒤 장작 줍기·약초 캐기·낚시를 안내하며, 먼저 주운 재료도 인정한다. 실제 조작과 저장 복원은 사용자 테스트 대기다. [설계](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md#시작의-마을-생활-의뢰) · [배치와 검증](../work-status/river-basin-story-writing.md#시작의-마을-생활-의뢰)

- 2026-12-01 River Basin 중앙성채 여정에 기본 공격·포인트 배분 안내, 첫 조우 EXP, 현수교 짐꾼 의뢰, 물길지기 수위 기록 EXP, 석교 너머 선택 전투를 연결했다. 컴파일, 가이드 EditMode 6건, 에셋 정적 검사를 통과했다. 실제 전투·저장·레이아웃은 사용자 테스트 대기다. [설계](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md#성채로-가는-길에서-성장-익히기) · [작업 상태](../work-status/river-basin-story-writing.md#중앙성채-여정과-성장-안내)

- River Basin 중앙 본선에 선택 의뢰 「비에 지워진 길표」와 「주인 잃은 짐」을 반영했다. 현수교 갈림길의 기울어진 길표와 석교 너머 길가의 상자에서 각각 시작한다. 길드 보고 전후의 실제 진행과 저장 복원은 사용자 테스트 대기다. [설계](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md#길드로-가는-길의-서브-퀘스트) · [배치와 검증](../work-status/river-basin-story-writing.md#길드로-가는-길의-서브-퀘스트)

- River Basin 4KM 새 게임에서 선택한 라온 또는 아린이 궁극기를 배운 상태로 시작하도록 임시 설정했다. 실제 타이틀 진입과 첫 전투는 사용자 테스트 대기다. [임시 설정과 검증](../work-status/river-basin-story-writing.md#새-게임-궁극기-임시-지급)

- 「큰길의 첫 의뢰」 첫 굽이에서 확정 드롭인 몬스터정수가 지면 레이어 차이로 표시되지 않던 경로를 수정했다. 첫 전투에서 직접 처치하고 줍는 확인은 사용자 테스트 대기다. [첫 전투의 바닥 드롭](../work-status/river-basin-story-writing.md#첫-전투의-바닥-드롭)

- RiverBasin4km의 성인식부터 길드 보고까지 대사를 개편했다. 촌장은 마을에서 자란 주인공을 배웅하고, 경비병은 통행을 막는 이유를 설명한 뒤 수락과 거절에 각각 답한다. 분기 경로의 정적 검사 통과. 새 게임 재생과 말투는 사용자 테스트 대기다. [도입 설계](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md#시작의-마을-도입과-첫-의뢰) · [검증 상태](../work-status/river-basin-story-writing.md#성인식부터-길드까지-대화-개편)

- 2026-11-29 River Basin 퀘스트 창 「수락 가능」에 호수·RedTree 퀘스트가 섞이던 원인을 수정했다. `QuestSO.availableMapIds`로 목록에 노출할 월드를 지정한다(비우면 전체). RedTree 18개는 `LakeOfLifeScenario`, River Basin 2개는 `RiverBasin4km`이다. 호수 월드가 아직 맵 DB와 빌드 씬에 있어 퀘스트를 비활성화하지 않았다. [상태와 검증](../work-status/river-basin-story-writing.md#퀘스트-창의-이전-월드-퀘스트-노출-수정)

- RiverBasin4km 프리뷰에서 성인식 직후 「떠날 채비」가 시작된다. 우물가의 친구, 촌장, 북서 출구, 경비병 순으로 안내한다. 경비의 부탁을 받으면 「큰길의 첫 의뢰」로 이어지고, 지정 Child Leaf 세 마리를 모두 처치하면 성채 마을의 길드 보고가 열린다. HUD는 수락과 목표 달성 때 잠시 표시된다. 저장본의 목표·마커와 NPC 연결을 확인했고 관련 EditMode 33건이 통과했다. 실제 HUD·대화·전투·이어하기는 사용자 테스트 대기다. [도입 설계](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md#시작의-마을-도입과-첫-의뢰) · [현재 작업 상태](../work-status/river-basin-story-writing.md#촌장과-경비병을-거치는-출발-퀘스트)

- 시작의 마을 첫 진입에 성인식 삽화를 재생한다. 우물가에는 소꿉친구 한 명이 팔짱을 끼고 웃는다. 라온으로 시작하면 아린이, 아린으로 시작하면 라온이 나온다. Unity에서 두 수정본의 임포트와 연결을 확인했고, 새 게임 화면은 사용자 테스트 대기다. [삽화와 작업 상태](../work-status/river-basin-story-writing.md#성인식-오프닝과-우물가-친구) · [로딩 재검증](../work-status/river-basin-story-writing.md#rb-open-04-재검증)

- 2026-11-28 River Basin 시작의 마을에 배웅 주민, 가게 주민, 어부를 프리뷰 배치했다. 대사와 의뢰 연결은 미수행이다. [배치와 검증](../work-status/river-basin-story-writing.md#시작의-마을-npc-배치)

- 2026-11-28 River Basin 명성 인게임 설계 확장. 공적이 알려지면 같은 경비나 책임자가 먼저 다가오고, 면담과 통행 허가를 주며 후속 의뢰를 맡긴다. 항구 작업 부두, 숲 회관과 샛길, 채석장 적재장, 성채 알현실을 후보로 삼았다. 설계 초안 단계다. [설계](../../Assets/docs/design/content/RIVER_BASIN_STORY_OPENING.md#재방문에서-체감하는-명성) · [작업 상태](../work-status/river-basin-story-writing.md)

- 2026-11-28 River Basin 스토리 줄기 초안. 성인이 된 주인공이 시작의 마을을 떠나 지역을 여행하며 명성을 쌓고, 새 의뢰와 인물을 만나 중앙 성채의 왕에게까지 닿는다. 지역별 사건과 첫 알현 내용은 설계 후보다. [작업 상태](../work-status/river-basin-story-writing.md) · [장면별 분기 작성 사례](https://raw.githubusercontent.com/robjsliwa/skills/main/skills/gamedev/beat-grill/SKILL.md) · [비선형 발견 설계 사례](https://github.com/mattstruble/skills/blob/main/game-narrative/SKILL.md) · [출시작 원고 사례](https://github.com/yannlemos/Sky-Caravan-Ink).

몬스터 드랍 후속(2026-11-14): [드랍 밸런스 상태](../work-status/monster-drop-balance.md). 신규 36표·105프로필·108몬스터 정의 연결 반영. 일반 장비15%/정예40%/보스1개+35% 추가, 게이트 재료1~2/3~4/6~8. 실제 SO 36만 회 추첨 오류0·기존 EditMode5/5·재적용 변경0·GUID 거부/중간 실패 롤백 확인. B3 파편 대체·후반 B3 상한은 임시 정책이다. 약체·드랍 null·야생동물은 보존, 플레이 체감/획득·저장 회귀는 사용자 테스트 대기. 신규 표/meta는 Git ignore 대상이므로 전달 시 함께 보존한다.

| 항목 | 근거 | 현재 판단 |
|---|---|---|
| 호수 내러티브 개편 | 위 구현 기록 | 시작–영입–묘령–신전–귀로와 저장/중단 복구 반영 기록. 자동 입력·지정 위치 검증과 실제 패드 완주·처음 보는 플레이어 이해도는 별도 |
| 기존 스토리 배치 | [배치 수정 기록](../reviews/LAKE_STORY_PLACEMENT_FIX.md), [재적용 계획](../reviews/LAKE_STORY_PLACEMENT_PLAN.json) | 측정·재현용 근거 보존. 좌표를 현재 변경된 씬에 무조건 재적용하지 않는다 |
| Red Tree 단계별 구현 | [R03](../work-status/red-tree-blessing/LAKE_OF_LIFE_RED_TREE_R03_IMPLEMENTATION.md), [R09](../work-status/red-tree-blessing/LAKE_OF_LIFE_RED_TREE_R09_IMPLEMENTATION.md) | 단계별 이력이다. 후속 개편과 현재 그래프를 먼저 대조하고 과거 시나리오를 최신으로 복구하지 않는다 |
| 아이템 경제(드랍·제작·성장) | [설계](../../Assets/docs/design/content/ITEM_ECONOMY_BALANCE_DESIGN.md), [수치 합격 보고](../work-status/item-economy-acceptance.md), [단계 이력](../work-status/item-economy.md) | 자동 기여도 108/108·기준 TTK 36/36·EditMode 30/30 통과. 활성 스탯 4종 일치. B1~B3 실제 103종, B4~B5 수치 제안. 공용 몬스터 HP 원본 보정/146액터 재베이크. 전체 드랍·제작·판매·스킨 구현은 미완료, 20분 플레이 사용자 테스트 대기. 빌드 없음 |
| 사용자 직접 테스트 피드백 | P04~P06 사용자 테스트 피드백(원문은 2026-11-13 output 정리로 삭제) | 반영 결과는 현재 시나리오 그래프·씬이 정본이다. 사용자 결과와 AI 자동 검사는 구분한다 |

2026-08-28 대사 추출본은 개편 계획에서 이미 현행 원고가 아니라고 명시했다. [역사 자료](../_archive/story/STORY_DLG_DIALOGUES.txt)로 분리했다. 구 수정 보고서와 당시 XML은 회귀 이력이며 현행 문안이나 현재 변경본 통과 증명이 아니다.

## 과거 사이클 안내 정리

콘텐츠·플롯 저작 지침과 온보딩에서 제거된 사이클 런·BossAssist 정산을 현행 구조로 안내하던 부분을 정리했다. 저장·지역 재진입·새 게임 경계는 실제 콘텐츠 정책을 확인하며, 일반 재방문에 일괄 리셋을 적용하지 않는다. 성장 정본은 [캐릭터 성장 가이드](../../Assets/docs/guide/CHARACTER_GROWTH_SYSTEM_GUIDE.md)다.

기존 콘텐츠 종합도는 [현행 문서 안내](../../Assets/docs/CONTENT_LINES_OVERVIEW.html)로 교체하고 원문은 역사 보관했다. 영입 장애의 과거 로그, 라이프사이클·보행 사이클·그래프 순환 같은 일반 용어는 유지한다. 이 문서 정리는 실제 퀘스트·저장·영입 동작을 변경하거나 재검증한 작업이 아니다. [정리 근거](cleanup.md)를 확인한다.

분야별 설계·상태·검증 문서 목록은 [설계 문서 분류](design-folder-map.md)에서 `콘텐츠` 행을 본다. 가이드는 제외한다.

River Basin 첫 여정에 비차단 한 줄 안내 기반과 길 보기·회피·교대·착용·제작·비행 안내를 반영했다. 「떠날 채비」가 라온·아린이 장착할 수 있는 카타나를 지급한다. 라온 새 슬롯에서 우물가부터 경비병까지 패드로 진행해 보상을 장착하고 안내가 닫히는 것을 확인했다. 제작 안내의 두 조건과 제작 뒤 안내 생략을 확인했다. 위치 이동을 사용한 격리 Play에서는 전망 자리 안내, 단구 착지, 마루 의뢰 완료와 선행 활공 후 안내 생략을 확인했다. 동굴의 음성 방향과 단서 가독성은 사용자 테스트 대기다. [한 줄 안내 기반](../work-status/river-basin-onboarding-flow.md#잔여-작업-1--한-줄-안내-기반) · [첫 여정 안내](../work-status/river-basin-onboarding-flow.md#잔여-작업-2--첫-여정-안내-연결) · [동굴 갈림길](../work-status/river-basin-onboarding-flow.md#잔여-작업-3--동굴-갈림길)

동굴 미믹의 몸통 찍기 충돌 약 0.67초 전에 `피하기`가 나타났다. 패드 회피로 몸통 찍기 피해를 피했고, 완료 뒤 같은 공격에서 안내가 생략됐다. 위치 이동·회복·레벨 조정 뒤에는 패드로 구조 상자 조사, 조우 처치, 릴리와의 대화를 진행했다. 릴리 합류와 안내 완료가 격리 저장에서 복원됐다. 이후 동굴 입구의 임시 합성 음성을 제거하고 구조 요청 자막을 유지했다. 변경 후 재방문은 사용자 테스트 대기다. [동굴 진행과 재방문](../work-status/river-basin-onboarding-flow.md#잔여-작업-3--동굴-갈림길)

전망 자리로 위치를 옮기고 1등급을 지급·장착한 격리 Play에서 라온·아린·릴리 모두 패드 도약 뒤 방향 입력 없이 단구에 닿았다. 첫 지면 접촉 때 스태미나는 약 42~45%였다. 2~4등급의 순항과 상승 차이도 측정했다. 장착은 교대와 격리 저장 복원 뒤에도 유지됐고, 해제 시 도약 입력으로 비행하지 않았다. 스태미나를 줄여 낙하를 재현한 뒤 패드로 전망 자리까지 걸어 돌아왔다. [행글라이더 검증](../work-status/river-basin-onboarding-flow.md#잔여-작업-2--첫-여정-안내-연결)

정수 0개로 쉼터에 도착한 상태에서 잎 채집과 재생을 확인했다. 위치 이동·레벨 조정 뒤 직전 길목의 적 둘을 패드로 처치해 정수 3개를 얻었다. 패드로 쉼터에 걸어 돌아와 길손 의뢰를 받고 제작 메뉴에서 약을 달이자 의뢰가 끝났다. 쉼터 배치에는 길목보다 가까운 정수 획득처가 확인되지 않았으며, 길목을 이미 정리한 상태의 추가 수급은 사용자 테스트 대기다. [쉼터 재료 수급과 제작](../work-status/river-basin-onboarding-flow.md#잔여-작업-2--첫-여정-안내-연결)

제작 메뉴의 레시피 목록을 패드로 탐색할 수 있게 했다. 재료를 지급한 격리 Play에서 약초 생선구이와 구운 고기를 패드로 각각 만들어, 제작 후 해당 레시피에 포커스가 남고 Cancel로 게임에 돌아가는 것을 확인했다. [제작 목록 검증](../work-status/river-basin-onboarding-flow.md#잔여-작업-2--첫-여정-안내-연결)

River Basin 석교 너머에 엔트와 어린잎 두 마리 조우, 선택 의뢰 「석교의 큰 놈」, 막기·교대 안내를 연결했다. 위치 이동을 사용한 격리 Play에서 라온·아린·릴리가 패드로 엔트의 실제 공격을 각각 막았고 모두 피해 0이었다. 방어 소켓이 비어 있던 아린의 일반 막기 예외를 수정하고 동일 조우에서 재검증했다. 위치 이동·레벨 조정 뒤 패드 처치와 중간·완료 상태의 저장 복원도 확인했다. 보조 없는 완료와 방어 연출 체감은 사용자 테스트 대기다. 오르막으로 옮긴 상자는 위치 이동 뒤 패드 조사로 의뢰 시작을 확인했다. [석교 조우와 상자](../work-status/river-basin-onboarding-flow.md#잔여-작업-4--석교-너머-조우)

길드 첫 보고 대사와 신발 착용 안내를 반영했다. 위치 이동과 선행 기록을 사용한 격리 Play에서 가상 패드로 말을 걸어, 릴리가 없을 때 동굴을 먼저 살펴 달라는 대사를 확인했다. 릴리 해금과 선행 기록이 있는 재현에서 접수원 보고부터 신발 장착까지 가상 패드로 진행했다. 보고를 마치자 튼튼한 행글라이더 제작법이 열렸고 제작 메뉴에서 만들어 볼 수 있었다. 제작법과 결과 장비, 신발 장착과 안내 완료가 격리 저장에서 복원됐다. 이미 제작법을 배운 기존 저장의 해금도 유지한다. [길드 보고](../work-status/river-basin-onboarding-flow.md#잔여-작업-5--길드-보고와-방어구-안내)

「마당에 떨어진 꾸러미」와 「버드나무 섬 앞에서」를 친구·어부 대화와 배치 데이터에 연결했다. 라온 새 슬롯에서 수락 전 원숭이 자동 수거를 확인했고, 경로 보조 뒤 반납했다. 아린 격리 실행에서는 패드로 자동 줍기를 끄고 시험용으로 복구한 꾸러미를 직접 주워 반납했다. 수락 전 소지품과 자동 줍기 설정은 저장 API로 복원했다. 수영 부표를 갈대 사이에서 보이도록 옮긴 뒤, 위치 이동을 쓴 격리 Play에서 패드로 수락·부표 도착·잠수·그물추 획득·반납을 진행했다. 의뢰 완료, 본선 추적 복귀, 빠른 수영 기록은 격리 저장에서 복원됐다. 두 의뢰의 보조 없는 완주와 수영 키보드 입력은 사용자 테스트 대기다. [마을 선택 활동](../work-status/river-basin-onboarding-flow.md#잔여-작업-6--마을-선택-활동) · [최종 검증 상태](../work-status/river-basin-onboarding-flow.md#잔여-작업-7--최종-검증-상태)

동굴의 흔적, 전망 자리와 단구의 바람 깃발, 쉼터 화덕의 낮·밤 화면을 격리 Play에서 확인했다. 사용자 테스트에서는 보조 없이 마을에서 길드까지 진행하며 동굴의 음성 방향, 길가 단서·상자·부표의 가독성, 방어 연출과 안내 간격을 확인한다. [최종 검증 상태](../work-status/river-basin-onboarding-flow.md#잔여-작업-7--최종-검증-상태) · [RB-ONB 확인 계획](../../Assets/docs/design/content/RIVER_BASIN_ONBOARDING_FLOW_DESIGN.md#10-확인-계획)

[위키 시작](README.md)
