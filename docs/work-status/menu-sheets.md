# 훈련장·가이드·부활·길드 의뢰·상점

신규·개선 작업에는 [UI/UX 저작 규약 정본](../../Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md)을 적용한다. 아래 사진은 화면별 적용 사례이며 실제 입력과 미술 검수 상태는 검증 결과에서 구분한다.

[독립 메뉴](../../Assets/02.Scripts/UI/Common/MenuSheet.cs)는 [콘솔 메뉴 프레임](../../Assets/03.Prefabs/UI/Scene/ConsoleMenuFrame.prefab)의 글꼴과 주홍색·먹색 붓터치 버튼을 공유한다. 상점은 종이 목록과 남색 상세 영역을 유지하고 가격 옆의 빈 장식을 제거했다.

[대련장](../../Assets/02.Scripts/UI/Scene/UI_Scene_TrainingGround.cs)은 개인 대련에서 수준·무기·거리, 혼합 대련에서 수준과 여섯 상대의 배치, 보스 대련에서 상대와 거리를 고른다. 반복할 공격과 다시 시작은 대련 중에만 표시한다. [길드 의뢰](../../Assets/02.Scripts/UI/Scene/Quest/UI_Scene_GuildQuestBoard.cs)는 창구가 보이도록 한지를 오른쪽에 놓고 의뢰 세 건과 지도를 나란히 배치했다. 선택한 의뢰의 목표와 보상은 수령 버튼 위에 보인다.

[훈련장 입장](evidence/menu-sheets/training-layout.jpg)은 한지 가장자리를 살리고 제목과 장소를 가운데 모았다. [가이드](evidence/menu-sheets/guide-layout.jpg)는 이미지와 영상을 한지 밖에 분리하고 글만 있는 페이지는 중앙으로 옮긴다. [부활](evidence/menu-sheets/respawn-layout.jpg)은 배경 창과 두 카드의 면을 없애고 회복 비율을 원형 게이지와 숫자로 표시한다. 세 사진은 프로젝트 원화와 예시 수량으로 만든 별도 배치 시안이다. 글꼴, 줄바꿈, 게이지와 여백은 Unity에서 달라질 수 있다.

## 검증 결과

[개인 대련](evidence/menu-sheets/arena-single.jpg) · [혼합 대련](evidence/menu-sheets/arena-mixed.jpg) · [보스 대련](evidence/menu-sheets/arena-boss.jpg) · [길드 의뢰 목록](evidence/menu-sheets/guild-offer.jpg) · [두 번째 의뢰 수령 직전](evidence/menu-sheets/guild-accept.jpg)

위 다섯 장은 마을 플레이 사진에 Unity 편집 모드에서 실제 프리팹을 렌더링한 1440×810 미리보기다. 대련 시작 전 버튼 활성화와 조작 안내는 예시이고 길드 창구 연출과 지도 핀은 제외했다. 혼합 대련 거리 글자 넘침을 수정한 후 다섯 화면에서 TMP 넘침·잘림 0건. UI 보조 컴파일 오류 0건, 경고 3건. Unity EditMode 훈련장·포커스·메뉴 프레임·상점 51건 통과. 실제 기기 조작과 길드 의뢰 수주, 미술 품질은 사용자 테스트 대기다.

[이전 비교본](evidence/menu-sheets/comparison.jpg)과 아래 표의 사진은 팝업 변경 전 [마을 플레이 사진](evidence/console-menu/pause-reference.png) 위에 실제 프리팹을 렌더링한 1440×810 Unity 미리보기다. 당시 EditMode 51건 통과. 장치 안내와 수량은 예시이며 지도 핀은 포함하지 않았다. Player와 Addressables 빌드는 미수행이다.

## 사용자 테스트 대기

Unity Editor에서 Boot로 시작한다. 진행 중인 저장에 덮어쓰지 않도록 별도 테스트 슬롯을 사용한다. 키보드 방향키·Enter·Esc, 마우스 클릭, 게임패드 방향키·확인·취소로 각각 반복한다. 화면을 연 채 장치를 바꿨을 때 안내가 바뀌고, 지원 화면비 양끝에서 긴 문구와 비용이 잘리지 않아야 한다.

| 화면 | 재현과 기대 결과 |
|---|---|
| [훈련장](evidence/menu-sheets/training.jpg) | 게임 탭에서 입장 전 장소를 바꾼다. 대련 옵션이 섞이지 않아야 한다. 입장 후 개인·혼합·보스 대련을 전환하고 동료 편성에서 돌아와 시작·재시작·나가기를 확인한다. |
| [가이드](evidence/menu-sheets/guide.jpg) | 여러 페이지의 가이드에서 Space 또는 패드 확인을 한 번 누르면 선택한 버튼만 한 번 동작해야 한다. 이전·다음, 영상 재생, 마지막 장 닫기와 취소 후 전투 입력 복귀를 확인한다. |
| [부활](evidence/menu-sheets/respawn.jpg) | 부활석이 있을 때와 없을 때 각각 전멸한다. 무료 포탈 부활이 먼저 선택되고 부활석이 없으면 제자리 부활이 비활성화돼야 한다. 부활 방식 선택 전에는 취소로 닫히지 않는다. |
| [길드 의뢰](evidence/menu-sheets/guild.jpg) | 길드 창구에서 마우스와 패드로 의뢰를 바꾼다. 목록 강조·상세·지도 핀이 일치하고 확인 후 취소하면 해당 목록으로 돌아가야 한다. 수주와 재진입 후 목록도 확인한다. |
| [상점](evidence/menu-sheets/merchant.jpg) | 구매와 판매에서 두 번째 품목을 고르고 수량을 최소·최대까지 바꾼다. 합계가 단가와 수량의 곱과 일치하고 비활성 버튼에 갇히지 않아야 한다. 수량 조절에서 목록으로 돌아갈 때 같은 품목이 선택되어야 한다. |

실패 시 화면 이름, 장치, 직전 입력과 실제 결과, 재현 횟수 및 캡처를 함께 기록한다.
