# River Basin 4km 길드 의뢰 연출

## 현재 상태

**구현 반영 · 사용자 테스트 대기.** 양피지 의뢰서와 오른쪽 상세창에 의뢰자·등급·보상을 표시한다. Unity Editor에서 기본 의뢰 세 건과 빈 목록의 표시를 확인했다. [등급 표기 변경 전 플레이 화면](evidence/river-basin-guild-quest-board/desk-parchment-play.jpg) · [11개 의뢰 영상](evidence/river-basin-guild-quest-board/desk-pages-playthrough.mp4) · [설계](../../Assets/docs/design/content/RIVER_BASIN_GUILD_QUEST_BOARD_DESIGN.md) · [콘텐츠 위키](../wiki/content.md)

## 구현과 검증

- 기본 ImageGen 도구로 기존 투명 종이 스프라이트를 양피지로 편집했다. 1122×1402 PNG와 기존 Unity GUID를 사용한다. [양피지 원본](../../Assets/04.Images/UI/GuildQuestPaper.png) · [이전 수제 종이 화면](evidence/river-basin-guild-quest-board/desk-paper-play.jpg)
- 게시 의뢰 세 건의 표기 정보는 QuestSO에 넣었다. 장작은 성채 길드 관리인·E·25골드, 약초는 성채 약방지기·E·30골드, 물고기는 길드 주방장·E·40골드다. 프리팹의 종이와 상세창 모두 퀘스트의 실제 보상을 표시한다.
- 난이도와 위험도를 제거한 뒤 Unity 정상 컴파일을 확인했다. Editor에서 실제 프리팹과 퀘스트 에셋으로 종이 세 장과 상세창의 의뢰자·E등급·보상을 비교했다. 빈 목록에서 표기가 지워지는 것도 확인했다. 변경 후 격리 Play는 미수행이다.
- Unity 정상 컴파일과 프리팹 참조를 확인했다. 격리 Play에서 지도 핀 세 개, 양피지 세 장, 약초 의뢰의 표기 정보와 30골드 보상 문구, 수락·탐험 복귀를 확인했다. 수락 후 약초를 지급해 목표를 달성하자 의뢰가 완료되고 소지 골드가 30 증가했다. 격리 세션 종료 기록에는 오류 1건이 집계됐다. 콘솔에는 지형 나무 ID 불일치가 기록되어 있으며 의뢰 표시·수락·보상 검증은 통과했다. 키보드·패드 실물 입력과 저장 복원은 사용자 테스트 대기다.

### 양피지 편집 프롬프트

> Precise texture edit for an in-game guild quest notice. Use the supplied transparent paper sprite as the edit target. Preserve exactly its portrait aspect ratio, position, irregular silhouette, transparent alpha outside the sheet, and quiet empty layout. Change only the paper material: make it convincingly aged medieval vellum parchment, warmer and several shades older than the reference, with a soft muted honey-ochre cream center, uneven toasted ochre and light umber oxidation concentrated in the outside 12%, restrained mottling and tiny specks near a few edges, and one or two very faint pressure creases and natural vellum grain. Uneven hand-worn corners. Flat orthographic texture scan, no added shadows. The middle two thirds must stay warm light cream and low-contrast so small black Korean text overlaid by the game is readable. No calligraphy, no signs, no seal, no printed artwork, no borders, no blood, no dramatic scorched black edges, no heavy dirty blotch in the reading zone. One blank aged sheet only on real transparent alpha.

### 이전 수제 종이 생성 프롬프트

> Photorealistic-natural game UI texture sprite. One completely blank, ordinary early-modern handmade rag-paper sheet for a busy fantasy guild clerk, a straight-on orthographic material scan. Tall 4:5 single sheet, almost rectangular, with genuinely transparent alpha only beyond its physical contour. Fill about 97% of the output with the sheet so the in-game overlay can be placed accurately. Realistic pale ivory off-white paper, tactile fine intertwined fibers and restrained grain, very soft warm patches toward a few edges, slight uneven natural deckle on all four edges with tiny subtle fibers, a very gently compressed corner. Clean, bright, matte, even flat scan light; blank quiet center designed to carry dark game text. No perspective, no desk, no cast shadow, no ink, no writing, no typography, no rules, no markings, no illustrations, no seal, no burnt edges, no crumpling, no decorative frame, no background. It must feel like a sheet in daily use and remain highly legible at roughly 200px on screen.

### 페이지와 접수대 검증 이력

- 첫 길드 보고를 완료한 격리 Play에 촬영용 의뢰 11개를 메모리에서 준비했다. 접수원에게 말을 걸어 실제 의뢰창을 열고 네 페이지를 넘겼다. 11번째 의뢰를 수락하고 탐험 화면으로 돌아오는 장면까지 촬영했다. MP4는 1280×720, 24fps, 10초, 무음이다.

- Unity 6000.3.21f1 정상 컴파일 후 격리 Play에서 검증용 임시 의뢰로 0·1·3·4·11개를 확인했다. 페이지마다 종이·목록·지도 핀 개수와 첫 의뢰가 일치했다. 11개일 때 마지막 페이지에 두 장과 `10~11 / 11`을 표시했다. 첫·마지막 페이지의 버튼 활성 상태, 페이지 전환 후 포커스, 빈 목록의 수락 차단·닫기, 마지막 페이지 의뢰 수락을 확인했다. 임시 의뢰는 격리 세션의 메모리 데이터에 넣었다.

- 접수대에는 월드 공간 TMP 텍스트를 쓰고, 지도는 RiverBasin4km 미니맵의 해당 지역을 확대해 표시한다. 퀘스트 SO와 씬의 기존 위치 마커를 사용한다.
- 첫 길드 보고를 완료한 상태와 접수원 앞 위치를 준비한 격리 Play에서 대화와 UI 선택을 호출했다. 종이 문구는 QuestSO와 일치했고, 선택한 핀은 약초 목표의 지도 변환 좌표와 일치했다. 약초 의뢰 수락·추적 및 카메라 복귀를 확인했다. [접수대 지도 화면](evidence/river-basin-guild-quest-board/desk-map-play.jpg)

### 이전 연출 검증 이력

- 길드 게시판의 종이·먹선·밀랍 인장 메시로 의뢰서 여섯 장을 접수대에 배치했다. 길드 프리팹을 별도 프리뷰에 복제해 이전 접수대 구도를 촬영했다. [이전 프리팹 캡처](evidence/river-basin-guild-quest-board/counter-shot.jpg)
- 별도 격리 Play에서 첫 보고를 완료한 상태와 접수원 앞 위치를 준비했다. 재방문 대화에서 이전 접수대 구도, 약초 의뢰 수락, 탐험 복귀를 촬영했다. [이전 접수대 영상](evidence/river-basin-guild-quest-board/counter-playthrough.mp4) · [당시 의뢰창 화면](evidence/river-basin-guild-quest-board/counter-playthrough.jpg)

- 초기 조감 연출의 격리 Play에서 재방문 대화, 약초 의뢰 수락과 탐험 복귀를 촬영했다. 촬영용 슬롯에 첫 보고 완료 상태를 준비하고 대화·선택 동작을 호출했다. [이전 조감 버전 영상](evidence/river-basin-guild-quest-board/guild-board-playthrough.mp4) · [당시 의뢰창 화면](evidence/river-basin-guild-quest-board/guild-board-playthrough.jpg)

- Unity 6000.3.21f1에서 변경된 UI와 Assembly-CSharp 컴파일을 확인했다. 기존 `RoadQuestCaveStepTests` EditMode 8/8이 통과했다.
- Unity에서 대화 그래프 16개 노드의 재생 연결, 기존 첫 보고 액션 3개, 선택지와 종료 액션, 카메라와 UI 프리팹의 직렬화 참조, 퀘스트 DB의 의뢰 3개 등록을 확인했다.
- RiverBasin4km 편집 화면에서 저장된 카메라 구도로 촬영했다. 16:9에서 산정호·폭포·세계수 마을·하류 합류점의 화면 가로 좌표는 0.29~0.43이며 의뢰창은 0.708부터 시작한다. [편집 모드 조감](evidence/river-basin-guild-quest-board/overview.jpg)

## 사용자 테스트 명세

RiverBasin4km 프리뷰를 격리 테스트 슬롯으로 Editor Play에서 실행한다. 성채 길드 접수원 앞에서 첫 보고를 할 수 있는 슬롯과 이미 보고한 슬롯을 각각 사용한다. 마우스·키보드와 게임패드에서 확인한다.

| ID | 조작 | 기대 결과 |
|---|---|---|
| RB-GUILD-01 | 릴리를 합류시킨 뒤 첫 보고를 마치고 `의뢰 보기`를 선택한다. 보고한 슬롯에서도 다시 말을 걸어 같은 선택을 한다. | 기존 보고와 보상이 처리되고 대화가 닫힌다. 왼쪽 의뢰서에 제목·본문·목표가 표시되고 오른쪽에 지역 지도와 의뢰창이 뜬다. |
| RB-GUILD-02 | 목록을 위아래로 이동해 종이와 지도 핀을 확인하고, 재료가 부족한 의뢰를 하나 받는다. | 선택한 종이와 핀이 강조된다. 고른 의뢰가 추적되고 카메라·HUD·이동이 복구된다. 호숫가에서 재료를 모으면 의뢰가 완료되고 다시 연 목록에서 빠진다. |
| RB-GUILD-03 | 카메라 이동 중과 의뢰창이 뜬 뒤 각각 Cancel로 닫는다. 다시 말을 걸고 저장·불러오기도 확인한다. | 닫기만 한 의뢰는 수락되지 않는다. 카메라·HUD·입력이 복구되고 의뢰창이 다시 열린다. 이미 수락한 의뢰의 진행은 저장에서 복원된다. |
| RB-GUILD-04 | 큰길 정리나 릴리 합류 전 길드 접수원에게 말을 건다. | 기존 보고 조건에 맞는 대화가 나오고 의뢰창은 열리지 않는다. |
| RB-GUILD-05 | 여러 페이지의 의뢰를 이전·다음으로 탐색한다. 의뢰를 모두 수락해 빈 목록도 연다. | 종이·목록·지도 핀이 함께 바뀐다. 마지막 페이지에는 남은 분량만 표시되고, 빈 목록에서는 돌아갈 수 있다. |

결과는 `항목 ID / 통과·실패·미수행 / 실제 결과 / 화면 또는 Console 로그` 형식으로 기록한다. 첫 보고의 전체 경로, 입력 장치별 조작, 취소 및 저장 복원은 사용자 테스트 대기다. Player·Addressables 빌드는 미수행이다.
