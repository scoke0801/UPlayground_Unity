# RiverBasin4km 원형 미궁탑 부지와 시안

## 등반 시련

[퍼즐 안내 HTML](../cloudspire-puzzles.html)에 퍼즐 10곳의 작동 조건·풀이·재시도와 수조 12곳·정규 관문 7곳을 정리했다. 저장 씬과 시련 코드·장치 설정을 대조했다. 기존 사진을 재사용했다. 퍼즐별 유추 가능성·예상 재미와 첫 플레이 관찰 항목을 추가했다. 입장 안내와 저장 씬, 기존 플레이 기록에 근거한 설계 평가이며 실제 유추와 재미는 사용자 테스트 대기다. [개선 6곳](../cloudspire-puzzles.html#improvements)은 저장 씬과 코드에 반영했으며, Unity 화면·음향 및 첫 플레이 확인은 사용자 테스트 대기다.

[시련 기획](../../Assets/docs/design/content/CLOUDSPIRE_ASCENT_TRIALS.md) · [씬 배치](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/bind_trials.cs.txt) · [검사](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/validate_trials.cs.txt) · [첫 징검돌 에디터 화면](river-basin-labyrinth-tower-evidence/trial-step.jpg) · [전체 등반 도감 45장](evidence/cloudspire-field-guide/cloudspire-66.html) · [도감 생성기](../../Tools/RiverBasinWorld/LabyrinthTower/build_field_guide.cjs) · [기존 사진 도감 37장](evidence/cloudspire-field-guide/index.html)

[구름첨탑 66층 등반 도감](evidence/cloudspire-field-guide/cloudspire-66.html)은 정문·기단 계단 9곳·1~66층·옥상 77개 지점을 담은 독립 HTML이다. [층별 길잡이](evidence/cloudspire-field-guide/cloudspire-66.html#route), [퍼즐과 조작 10곳](evidence/cloudspire-field-guide/cloudspire-66.html#puzzles), [몬스터 4종과 출현 구간 20곳](evidence/cloudspire-field-guide/cloudspire-66.html#monsters), [장치와 보상](evidence/cloudspire-field-guide/cloudspire-66.html#objects)으로 나눴다. 저장 씬과 옥상 프리팹에서 해골 검사 14체, 궁수 18체, 보스 2체를 확인했다. 32층은 수위가 봉인 조건이며 33층은 사수와 처치를 선택할 수 있다. 보급 상자는 1층을 포함해 13개이고 정상 보상은 별도다.

기존 37장에 장치 근접·게임 시점 3장과 이전 플레이 기록 5장을 더해 총 45장을 내장했다. Chrome 1,260px·390px 화면에서 사진 로드와 내부 링크, 검색·필터, 해답, 인쇄 준비와 복귀 등 31개 항목을 각각 확인했다. 이 문서 개정에서는 신규 플레이나 촬영을 하지 않았다. 원본 촬영본과 생성기는 보존하고 일회용 렌더 검사 파일은 정리한다.

기존 도감에는 라온 격리 플레이 네 번의 사진 37장이 들어 있다. 유리 수조와 상층 시련은 20261213_000941_996, 천구의와 관문은 20261213_004234_377, [도약 수정과 관측 고리](evidence/cloudspire-field-guide/index.html#extra1)는 20261213_013249_454에서 갱신했다. 촬영 위치와 시점을 조정했다. 30번과 37번은 UI를 제외한 실제 게임 카메라다.

- **적용**. 기단 징검돌·저울·등불, 7층 기억, 19층 질주, 33층 사수 또는 처치, 46층 도약, 61층 관측을 각각 한 곳만 배치했다. 필수 전투 11곳, 선택 순찰 6곳, 추가 보급 상자 8곳이다. 수조는 정문만 수동이고 나머지 11곳은 선행 조건 확인 후 접근 시 자동 구동한다. 재방문용 승강기는 그대로 둔다.
- **구조물**. [Astra의 Blender 제작 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/Glass/build_basin_glass.py)와 [유리 원본](../../Tools/RiverBasinWorld/LabyrinthTower/Glass/BasinGlass.json), [메시와 재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/FootwayCuts/), [배치 코드](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/bind_trials.cs.txt). 기존 기둥 안쪽에 반경 2.391m 유리와 상하 테두리를 12곳에 설치했다. 수면 반경 2.36m, 최고 수위 2m, 유리 상단 2.21m. Unity의 양면 투명 셰이더와 기존 청동 재질을 쓴다. 잠긴 계단은 같은 위치에 충돌 없는 메시를 표시하고 위층 덮개는 유지한다. 66개 천구의는 고리 중심을 고정해 회전 후 정렬한다.
- **검사**. 시련 33곳, 발판 20개, 차단문 21개, 전투원 31명, 저울·등불 각각 유일해. 정문 외 수동 수조 0개. 관문 7곳 모두 철문과 계단 시작점의 수평 차이 및 표시용 계단 끝 오차가 1mm 미만이다. 표식 사이 단순 이동 최대 2구간은 선택 보급과 자동 다리를 포함한 수치다.
- **격리 플레이**. 65층은 밸브와 저울팔 높이가 24m 달라 접근 기준을 밸브로 변경했다. 64층 해제 기록 주입 후 65층 자동 정렬을 확인했다. 옥상 처치만 남긴 메모리 복원에서 65·66층 모두 덮개 비활성 및 계단 활성을 확인했다. 1층 상호작용 호출 전후 회전각과 고리 중심 9회 측정에서 중심 변위는 소수점 4자리까지 0m였다. 5층 다리 자동 연결과 수조 최고 눈금 및 잠긴 계단을 촬영했다.
- **판정 범위**. 7층 오답 후 재시도, 19층 시간 초과 후 재출발, 33층 4초 사수, 46층 기본 점프와 61층 오른쪽 스틱 입력으로 개방했다. 구간별로 캐릭터 위치와 시작 시점을 지정했다. 33층 처치 대안, 파일 재접속, 옥상 직접 처치, 전체 완주 시간과 체감 난도·미술 품질은 사용자 테스트 대기다. 앞선 22개 퍼즐 반복 배치와 [기단 조작 시간](river-basin-labyrinth-tower-evidence/trial-times.csv)은 이전 버전 기록이다.

### 퍼즐 단서와 별 장치 애니메이션

정문·기단 1번·7·16·46·61층의 단서와 피드백을 반영했다. [퍼즐별 변경과 확인 항목](../cloudspire-puzzles.html#improvements)에서 확인할 수 있다.

- 정문은 수조의 목표 높이와 다리의 네모 표식을 연결한다. 16층은 조준틀 안내에 수조 접근을 명시하고, 목표 다리와 다른 갈래에 서로 다른 표식을 보여 준다. 수위 작동 중 움직이는 빛이 목표 눈금에서 다리 쪽으로 이어진다.
- 기단 징검돌은 맞는 돌을 밟으면 다음 돌까지 바닥 가까이 빛을 보낸다. 7층은 실제 발판의 월드 좌표로 외곽선을 그려 발판 범위를 보여 주며, 돌마다 다른 문양과 세 음을 시범과 입력에서 공유한다.
- 46층은 수정을 부유·회전시키고, 발판 중심 범위와 성공 시 위로 뻗는 별빛을 표시한다. 61층은 조준 중심을 고정한 채 고리를 흔들고, 발판 표시와 조준 유지량을 따로 표시하며 성공 시 출구 방향으로 빛을 보낸다. 플레이어 위치와 카메라 판정 수치, 기존 개방 기록은 유지한다. 연출 수치는 [공유 설정](../../Assets/10.Datas/Environment/CloudspireMechanism.asset)에서 조정한다.
- 저장 씬, 재생성 도구, 발광 재질과 음원 참조를 대조했다. 현행 Bee 참조 목록을 사용한 별도 Roslyn 컴파일에서 Assembly-CSharp가 통과했다. 기존 Editor가 다른 Play를 실행 중이어서 이번 변경의 Unity 재로드·화면·음향은 사용자 테스트 대기다. 별도로 정리할 부산물은 없다.

#### 사용자 테스트

RiverBasin4km에서 대상 퍼즐을 아직 풀지 않은 기록으로 시작한다. 46·61층은 기본 점프·카메라 입력을 사용하고 가능하면 키보드/마우스와 게임패드의 차이를 구분한다. 안내를 미리 보지 않은 사람이 처음 본 단서와 행동을 먼저 기록한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| 정문·16층 | 밸브를 돌리기 전 목표 눈금을 짐작한다. 16층에서는 조준틀 조사 후 수조 쪽으로 이동해 네모 표식 다리를 택한다. 수위 이동과 길 개방을 한 흐름으로 이해할 수 있어야 한다. |
| 기단 1번·7층 | 징검돌에서 빛을 따라 다음 발판을 찾고, 7층에서는 문양과 소리로 순서를 재현한다. 7층에서 가운데 돌을 바깥으로 돌아갈 때 의도하지 않은 입력이 발생하는지 확인한다. |
| 46층 | 수정의 부유와 회전, 중심 안팎의 바닥 표시 차이, 기본 점프 성공 직후 차단문 개방과 위로 향하는 빛을 확인한다. |
| 61층 | 발판을 유지한 채 시선을 옮겼다가 다시 조준하고, 발판에서도 내려온다. 바닥 표시와 고리 진행 표시가 각 실패 원인을 구별하게 해 주고, 정상 유지 시 차단문이 열려야 한다. 재입장 시 이미 해결한 차단문이 열린 상태인지 확인한다. |

결과는 항목별 통과·실패·미수행, 첫 단서, 실제 반응, 입력 장치로 기록한다. 실패 시 해당 층의 화면이나 로그를 함께 남긴다.

## 천구의와 관문

[Astra 제작기](../../Tools/RiverBasinWorld/LabyrinthTower/Armillary/build_armillary.py) · [Blender 미리보기](../../Tools/RiverBasinWorld/LabyrinthTower/Armillary/ArmillaryPreview.png) · [Unity 메시와 재질](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/Armillary/) · [임포트](../../Tools/RiverBasinWorld/LabyrinthTower/Armillary/import_armillary.cs.txt) · [씬 배치](../../Tools/RiverBasinWorld/LabyrinthTower/Armillary/bind_armillary.cs.txt) · [연결 검사](../../Tools/RiverBasinWorld/LabyrinthTower/Armillary/validate_armillary.cs.txt)

- 기존 FBX의 고리 렌더러를 끄고 Blender MCP에서 만든 삼중 고리, 팔각별 핵, 바닥 나침반과 받침 장식을 겹치지 않게 배치했다. 장치당 다섯 메시 5,092삼각형을 공유한다. 기존 탑의 무늬 없는 금속 장식에 맞춰 URP 재질과 메시 눈금을 사용했다. 새 조작 지점·충돌체·저장 키를 만들지 않았다.
- 정규 관문 7곳은 양옆 기둥에 황동 띠를 두르고 상부의 별을 해제 신호와 연결했다. 일반 층은 먼 외곽문 방향으로 짧게 별빛을 보낸다. 애니메이션과 조명은 [해제 연출](../../Assets/02.Scripts/Gameplay/World/DungeonArmillaryView.cs)과 [장치 설정](../../Assets/10.Datas/Environment/CloudspireMechanism.asset)에 있다.
- 저장된 천구의 66개와 관문 7곳의 연결, 받침대와 고리 중심 오차 1mm 이하, 새 충돌체 0개를 확인했다. 고리 세 개의 회전축과 속도가 다르다. 원본 장치를 재생성하면 상층 및 시련 연결 뒤에 천구의 배치를 다시 실행한다.
- 사용자 테스트 대기. RiverBasin4km 1층에서 수로를 건너 받침 앞에서 조작한다. 고리가 축을 벗어나거나 철문이 사라진 뒤 별빛 꼬리가 남지 않아야 한다. 근접 시 캐릭터 손과 장식의 간섭, 카메라 가림, 원거리 발광과 GPU 비용은 별도 확인한다.
- [1층 해제 연속 사진](evidence/cloudspire-field-guide/index.html#extra3) · [별빛 이동](evidence/cloudspire-field-guide/index.html#transfer) · [조작 공간](evidence/cloudspire-field-guide/index.html#platform). 20261213_004234_377에서 라온을 수조와 단상에 배치하고 기존 상호작용 함수를 호출했다. 작동 0.91초에 별빛 6개와 닫힌 문, 1.66초에 고리 정렬과 상승 중인 문, 2.86초에 문 비활성·잔상 0개를 확인했다. 네 표본에서 외륜과 핵의 중심 간격은 0.0000m였다. 메모리의 저장 플래그 재적용 후 상부 별 활성, 철문 비활성, 계단 활성, 잔상 0개였다. 계단 초입 3개 선의 캡슐 검사 90점에서 계단 자체 외 충돌이 없었다. 로그 표식 24 이후 오류 0건, 경고 2건이다. 시작 중 오류 1건은 Terrain_1_4 나무 원본과 ID 표 불일치였다. 별도 지형 작업으로 남긴다.

## 현재 상태

### 도약 수정과 관측 고리

- 46층 발판 위 2.4m에 [도약 수정](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/StarRelics/Leap.prefab)을 뒀다. 중심을 지나 뻗은 청록 수정과 위로 펼친 황동 날개 네 쌍이 도약 방향을 가리킨다. 높이 1.104m, 3,436삼각형이다. 정면의 날개가 수정을 가리지 않게 수직축으로 22.5도 돌렸다.
- 61층 [관측 고리](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/StarRelics/Sight.prefab)는 발판에서 수평 7m, 높이 6m에 두고 발판 위 1.55m를 향하게 했다. 지름 1.428m, 4,684삼각형이다. 팔각별 가운데 청록 보석이 조준점이다.
- [Blender 제작기](../../Tools/RiverBasinWorld/LabyrinthTower/StarRelics/build_star_relics.py)와 [렌더](../../Tools/RiverBasinWorld/LabyrinthTower/StarRelics/StarRelicsPreview.png), [ImageGen 청동 알베도](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/StarRelics/AstrolabeBronze.png), [Unity 변환](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/import_star_relics.cs.txt). Blender와 Unity가 같은 알베도를 읽는다. 재배치 시 두 프리팹을 먼저 준비한 뒤 등반 시련을 배치한다.
- 저장 씬에서 두 층의 기존 표식과 연결만 교체했다. 발판과 판정 중심, 진행 조건과 재방문 기록을 유지했다. 두 장치의 메시·재질·프리팹 참조, 충돌체 0개, 중심 및 고리 방향을 포함한 시련 33곳 검사를 통과했다.
- [발판과 도약 수정](evidence/cloudspire-field-guide/leap.jpg) · [46층 게임 카메라](evidence/cloudspire-field-guide/leap-tps.jpg) · [도약 수정 근접](evidence/cloudspire-field-guide/leap-crystal.jpg) · [관측 고리 근접](evidence/cloudspire-field-guide/sight.jpg) · [61층 게임 카메라](evidence/cloudspire-field-guide/index.html#extra2). 조명이 약한 실내에서 수정과 황동이 구분되도록 URP Lit의 발광을 조절했다.
- 라온 격리 실행 `20261213_013249_454`에서 두 발판으로 위치를 옮기고 시작 시점을 지정했다. 판정 전 두 표식과 차단문은 켜져 있었고 진행 기록은 꺼져 있었다. **46층**은 기본 점프 145ms 입력(`013800_840`)으로 성공했다. **61층**은 처음 화면 좌표 (0.500, 0.867)에서 오른쪽 스틱을 위로 510ms 입력(`013853_285`)했다. 수직 시점 한계 −30도에서 (0.500, 0.543)로 들어왔고 1초 관측 조건을 충족했다. 두 곳에서 각각 완료 기록이 켜지고 표식과 차단문이 꺼졌다. 완료 기록 주입과 별도 판정용 카메라는 사용하지 않았다.
- 첫 실행은 컴파일 대기로 타이틀에서 종료했다. 재시도 시 맵 로딩에서 기존 `Terrain_1_4` 나무 원본과 ID 표 불일치 오류 1건이 있었다. 준비 후 로그 기준점 24부터 두 구간 확인까지 신규 오류 0건, 경고 1건이다. 이번 확인은 두 구간에 한정했다. 실제 등반 중 시인성과 미술 품질은 사용자 테스트 대기다.
- 플레이 종료와 편집 모드 복귀를 확인했다. 이후 두 프리팹을 다시 읽어 각각 네 재질의 발광 설정을 확인했다. 도감 사진 29·30번과 촬영 원본의 바이트가 일치한다. 도감 내부 링크와 상태 문서·위키의 관련 링크를 검사했다. 문서 공백 검사는 통과했다. 씬 전체의 `git diff --check`는 Unity가 빈 YAML 값 뒤에 붙이는 공백을 보고했다. 직전 저장본과 비교해 두 층 외에는 바뀐 오브젝트가 없었다.
- 재확인할 때는 RiverBasin4km 미해결 기록에서 게임패드로 46층 발판에 서서 기본 점프를 하고 61층 관측석에서는 오른쪽 스틱으로 고리의 보석을 화면 중앙에 1초간 둔다. 시도 전에 문이 열리거나 성공 뒤 표식 또는 차단이 남으면 실패다. 기기별 가독성과 조작감은 별도로 확인한다.

### 경사로 난간과 카메라

[생성기](../../Tools/RiverBasinWorld/LabyrinthTower/build_cloudspire.py)에서 하부 8개 경사로와 전망대 연결로, 1~66층 경사로의 난간과 바닥을 동일한 각도·높이 표본으로 만들고 난간 기초를 4cm 묻었다. Blender에서 양쪽 난간 하단 168,586개 표본을 수직 투영해 최소 3.3cm가 바닥 아래임을 확인했다. 두 FBX의 메시 이름 302개를 대조했고 정점 변경은 해당 75개에 한정됐다. Unity용 두 FBX와 도구 폴더의 상부 FBX는 Git 제외 대상이다. 다른 작업 환경에서는 생성기 기본 실행과 상단의 상부 전용 실행 후 상부 FBX를 동일한 Authoring/LabyrinthTower 경로에 복사한다.

[카메라 규칙](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)에서 벽과 바닥을 함께 그리는 증축부 루트를 Solid로 지정하고 실내 판정을 유지했다. Unity Editor에서 [1층 접합부](river-basin-labyrinth-tower-evidence/ramp-contact.jpg)를 확인했다. 각 층 경사로 한 곳에서 피벗 높이 1.35m, 기본 거리 5m로 안팎 두 방향을 검사했다. 실제 CameraCollision과 가림 분류기를 거친 132회 모두 거리가 2.12~2.16m로 줄었다. 이동 중 시점 복귀와 좁은 곳의 장치 근접 조작은 사용자 테스트 대기다. 임시 생성물과 검사 스크립트는 정리하고 위 화면만 보존했다.

### 초반 등반 시간

**[정규 등반](../../Assets/docs/design/content/CLOUDSPIRE_DUNGEON_DESIGN.md#초반-등반-개선안) 16층까지 연결.** [씬 연결기](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/bind_ascent.cs.txt)의 0·1구간에서 나머지 하부 다섯 계단, 5층 수조와 중간 다리, 8층 보상 선반, 12층 양갈래 계단, 1·16층 도착 감지와 재방문 조건을 연결했다. [5층 다리](river-basin-labyrinth-tower-evidence/ascent-5.jpg) · [78개 입력 시점](river-basin-labyrinth-tower-evidence/ascent-16.csv).

격리 세션 `20261212_222005_736`에서 라온을 정문 수조 앞에 한 번 배치한 뒤 패드로만 연속 등반했다. 1층은 게임 103.93초·실제 133.66초, 16층은 누적 게임 280.57초·실제 313.18초다. 첫 2초 입력 안정화와 캡처 대기도 포함한다. 16층에서 접지와 체력 120/120, 플레이 중 추가 오류 0건을 확인했다. 1층·16층 도착 전후에 정문→1층과 1층→16층 이용이 각각 잠김에서 열림으로 바뀌었다. 선택 상자와 일부 갈림길을 생략한 사전 경로 기록이다. 5층 수조 이후 16층까지 물리적으로 상호작용 없이 통과 가능하므로 초행 때 선택 동선이 읽히는지는 사용자 테스트 대기다.

#### 초기 블록아웃

**[초반 등반 개선안](../../Assets/docs/design/content/CLOUDSPIRE_DUNGEON_DESIGN.md#초반-등반-개선안) 첫 블록아웃 적용.** [RiverBasin4km](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 정문 다리에서 기단 +92m까지 계단 4개를 추가했다. +46m에서 새 수조를 높은 눈금에서 낮은 눈금으로 돌려 도개교를 내린다. 정문 및 1층과 독립된 `RiverBasin.Cloudspire.LowerDrain.Aligned`를 사용하며 1층 완료 저장에서는 열린다. 1층 천구의 뒤쪽 창살문은 기존 `ClearGate_01`과 함께 열려 +4.5m 단상에서 2층까지 바로 잇는다. 기존 승강기·외곽 경사로는 유지했다. 수조로 계단 자체를 드러내는 연출과 전망길 분기, 당시 나머지 층의 새 경로와 승강기 재방문 제한은 미반영이었다.

- [Blender 계단 제작기](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/build_footway.py) · [모듈 시안](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/StairRunPreview.png) · [Unity 연결 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/Footway/bind_footway.cs.txt) · [씬용 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/FootwayCuts). 기존 석재·청동 재질을 재사용했다. 원본 FBX를 바꾸지 않고 개구부 메시 7개와 계단·평교·충돌·참 5개를 Unity 에셋으로 보존했다. 재생성 시 제작기 옆의 CloudspireFootway.fbx를 탑 Authoring 폴더에 복사해 가져온 뒤 깨끗한 대상 씬에서 스크립트를 실행한다. 새 FBX와 메타는 Git 제외 대상이며 저장 씬에서 이 신규 FBX를 직접 참조하는 곳은 없다.
- 격리 세션 `20261212_214728_334`에서 라온으로 정문 수조 앞부터 두 수조를 조작하고 +92m 도착까지 게임 77.12초, 실제 108.76초를 기록했다. 별도 1층 수조 앞에서 두 번 돌리고 천구의를 작동했다. 봉인 입력 시작부터 2층까지 9.60초, 계단 이동만 6.40초다. 체력 120/120, 접지 확인. [계단 위 라온](river-basin-labyrinth-tower-evidence/footway-kcc.png). 각 시작점은 위치 보조로 잡고 가상 패드를 사용했다. 실물 패드 입력 간섭으로 실패한 시도와 프레임 저하가 있어 초행 시간으로 사용하지 않는다.
- 독립 검토 후 기존 회랑 안쪽 난간 절단 범위를 줄이고 계단 개구부 5곳에 난간을 덧댔다. 최종 보행선 1,289점에서 바닥 누락 0건. 차단봉·승강장·계단문이 걸리는 지점은 실제 개방 후 통행으로 별도 확인한다.
- 최종 격리 세션 `20261212_220409_539`에서 정문 수조 앞부터 +92m까지 중간 위치 보조 없이 재통과했다. 게임 71.26초, 실제 129.88초. [배치 전](river-basin-labyrinth-tower-evidence/footway-before.jpg) · [배치 후](river-basin-labyrinth-tower-evidence/footway-after.jpg) · [난간](river-basin-labyrinth-tower-evidence/footway-rail.jpg) · [봉인문](river-basin-labyrinth-tower-evidence/footway-gate.jpg). 앞뒤 조명 조건은 다르다. 두 회차 모두 프레임 저하가 컸고 경로를 알고 조작했으므로 초행 소요 시간·길 찾기·시점 복귀·재미는 사용자 테스트 대기다.
- 최종 1층 수조 입력은 한 차례 재시도했다. 봉인 조작 시작부터 2층 접지까지 게임 8.89초, 그중 계단 이동 5.37초다. 실물 패드 입력이 섞여 Unity 격리 플레이의 자동 조작 동안만 가상 입력으로 제한한 후 원상 복귀를 확인했다. 기존 월드 로딩 오류 1건 외 조작 중 오류 증가 0건. 두 구간은 별도 시작이므로 정문→1층·16층 연속 등정은 미측정이다. 저장 복원, 역주행, 낙하와 우회 검사는 남아 있다. 최종 준비표의 지정 입력 해시 확인, 씬 내 12개 메시 참조 확인. 메시와 메타 합계 10,137,569바이트다.

#### 변경 전 비교 기록

Unity MCP 격리 세션 `20261212_204903_545`에서 라온으로 RiverBasin4km를 플레이했다. 시간 배율 1, 가상 패드 왼쪽 스틱 최대 입력, 별도 질주·점프·활공 없이 측정했다. 각 경로 시작점에 위치 보조를 쓰고 카메라 기준으로 스틱 방향을 자동 조절했다. 경로를 알고 이동한 1회 기록이며 초행 길 찾기와 로딩, MCP 호출 대기는 제외했다.

| 도보 구간 | 게임 시간 누적 | 기단 대비 높이 |
|---|---:|---:|
| 하부 첫 경사로 시작 | 0초 | 0m |
| 하부 두 번째 경사로 입구 | 1분 32초 | 23m |
| 세 번째 경사로 끝 | 4분 18초 | 69m |
| 다섯 번째 경사로 끝 | 7분 4초 | 115m |
| 일곱 번째 경사로 끝 | 9분 46초 | 161m |
| 여덟 번째 경사로 끝 | 11분 | 183m |
| 관측소 분기 통과 후 1층 석실 진입 | **12분 4초** | 212m |

하부는 두 번째 경사로 끝에서 입력을 나눠 167.58초와 556.01초를 합산했다. 실시간 합계는 725.33초다. 중간 위치 보정 없이 이동만으로 도착했다. 별도로 1층 봉인 해제 후 1층 경사로 입구에서 2층 석실까지 60.37초가 걸렸다. 2층은 1층보다 19m 높아 이후 층의 시간을 이 값으로 환산하지 않았다.

승강기 경로도 정문 수조부터 1층 봉인 해제와 16층 도착까지 패드로 확인했다. 정문 수위 조정 후 승강기 접근 7.06초, 1층 낮은 수위에서 수조 옆부터 봉인 앞까지 9.85초였다. 두 승강기 모두 입력 후 3초 시점에 도착을 확인했다. 수조 재조작과 난간 우회, 입력 재시도가 있어 승강기 경로 전체 연속 기록은 없다. 로딩 중 Terrain_1_4 나무 원본 불일치 오류 1건, 이후 플레이 오류 0건이다.

기존 하부 도보 구간은 4분 목표의 3배를 넘겼다. 다음 측정에서는 같은 출발점의 순수 이동과 정문부터 길 찾기·수문 조작을 포함한 시간을 구분한다.

**기단 지형 정리.** [Terrain 4_4](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_4_4_MarkedFields.asset)의 기단 아래 돌출부를 낮추고 반경 11.9m 중정은 Rock과 WeatheredRock으로 칠했다. Unity Edit Mode에서 중심 (2148, 2281) 기준 반경 11.9~62.5m에 석재 윗면 Y98.92 이상이던 1m 격자 829곳을 확인했다. 보정 후 반경 64m 내 12,853점 최고 Y98.843, 중정 경계 단차 약 7.7cm. [수정 전](river-basin-labyrinth-tower-evidence/plinth-before.jpg) · [수정 후](river-basin-labyrinth-tower-evidence/plinth-after.jpg) · [근접](river-basin-labyrinth-tower-evidence/plinth-close.jpg). 중정 둘레 기둥 4개의 하단 Y99.00과 기단 사이에 기존 8cm 틈이 있다. 원본 FBX는 유지했다. 실제 TPS로 경계 왕복 시 걸림과 원거리 지형 노출은 사용자 테스트 대기다.

**연출 개선 반영 · 격리 플레이 일부 확인.** 정문과 1·16·32·48·64~66층, 옥상에서 위치 보조와 가상 게임패드로 구간별 검증을 진행했다. 첫 등정 전체, 정상 보스 직접 처치, 파일 저장 왕복, 음향과 실제 카메라 품질은 사용자 테스트 대기다. [던전 설계](../../Assets/docs/design/content/CLOUDSPIRE_DUNGEON_DESIGN.md) · [월드 위키](../wiki/world-art.md)

### 플레이어의 장치 조작 동작

라온 기준으로 Blender MCP에서 30fps 제자리 모션 7개를 만들었다. [Blender 액션](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/Cloudspire.blend) · [저작 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/author.py) · [Unity 클립](../../Assets/07.Animations/Player/Cloudspire) · [재생 상태](../../Assets/02.Scripts/GameActor/State/Player/PlayerInteractionState.cs). 대상이 제공하는 모션이 있으면 장비를 수납하고 KCC로 접근한다. 입력을 받은 대상을 유지하며 지정 프레임에 한 번만 작동시킨다. 접촉 전에 상태를 벗어나면 작동하지 않고, 작동한 뒤 이동 입력으로 회복 동작을 끝낼 수 있다.

| 대상 | 연결 수 | 접촉 시점 (첫 프레임 0) | 격리 플레이 화면 |
|---|---:|---|---|
| 수조 | 7 | 10프레임, 0.333초 | [리안의 손 교대](river-basin-labyrinth-tower-evidence/gesture-players.html#Lian) |
| 승강기 | 12 | 10프레임, 0.333초 | [레이네의 손 놓기](river-basin-labyrinth-tower-evidence/gesture-players.html#Reine) |
| 봉인 | 66 | 11프레임, 0.367초 | [손 뻗기](river-basin-labyrinth-tower-evidence/gesture-press.jpg) · [측면](river-basin-labyrinth-tower-evidence/gesture-seal.jpg) |
| 조준틀 | 1 | 13프레임, 0.433초 | [조사](river-basin-labyrinth-tower-evidence/gesture-aim.jpg) · [측면](river-basin-labyrinth-tower-evidence/gesture-sight.jpg) |
| 상자 | 2 | 15프레임, 0.500초 | [개봉](river-basin-labyrinth-tower-evidence/gesture-reward.jpg) · [측면](river-basin-labyrinth-tower-evidence/gesture-chest.jpg) |

- 입력 한 번으로 수조가 11~21, 29~39, 47~57프레임에 40도씩 돌아간다. 처음에는 오른손을, 다음에는 왼손을 다시 잡는다. 승강기는 11~23, 32~44프레임에 32.5도씩 두 번 당긴다. 30fps 기준으로 수조는 총 2.23초, 승강기는 1.80초다. 축 회전과 손 고정 비율은 Blender의 같은 프레임에서 추출한다. 잠긴 수조는 안내만 표시한다.
- Blender MCP에서 [황동 손잡이 네 개](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/CloudspireGrips.blend)를 만들어 회전 장치 19개에 연결했다. [손 보정](../../Assets/02.Scripts/GameActor/Component/Player/PlayerGestureGrip.cs)은 발 IK 이후 골반 자세를 유지하고 팔이 짧을 때 쇄골과 척추 회전으로 거리를 보충한다. 손목에서 중지 첫 관절까지 55% 지점을 손잡이에 맞추고 교대 구간에는 바깥으로 4.5cm, 몸 쪽으로 9cm 뺀다. 리안은 조작 중 소매를 아래로 유도하고 종료 시 복원한다.
- [프리팹 검사](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/check-grips.csx) · [측정표](river-basin-labyrinth-tower-evidence/grip-final.csv). 플레이 가능 12명과 미사용 H09에 7개 클립을 적용했다. 회전 52조합의 완전 파지 표본 3,640개는 최대 편차 0.0mm, 전체 91조합의 접촉 이후 양발 변화는 최대 0.000mm로 기록됐다. 고정된 모델과 장치에서 반올림한 값이다. 나머지 39조합은 손 고정 대상에서 제외했다. 보정 전 왼발 변화(footMM)는 첫 프레임 기준으로 묘묘 상자에서 98mm를 넘었다.
- 의상은 5프레임 간격으로 스킨 메시를 구워 손바닥 10cm 밖의 정점이 축·테두리·살·손잡이 근사 부피에 들어오는지 검사했다. 리안은 0건이다. 설아의 정문 조작 캡처에서는 활이 보이지 않았다. 전체 8,049건 중 H09 4,106건, 설아 3,000건은 주로 활이다. 아린 끈 508건, 레이네 소매 333건, 세라 재킷 77건, 화린 몸체 25건은 각 모델의 누적 후보와 대표 메시다. 같은 정점이 중복되며 장비 수납과 실시간 천 시뮬레이션을 재현하지 않는다. 손가락 밀착과 의상 관통 여부는 TPS 사용자 테스트 대기다.
- [12명 장면 비교](river-basin-labyrinth-tower-evidence/gesture-players.html) · [두 회차 측정표](river-basin-labyrinth-tower-evidence/gesture-all.csv). 격리 세션 20261212_161307_582와 20261212_162143_212에서 해금·파티 편성·위치 이동과 진행 플래그 초기화를 보조하고 가상 게임패드로 정문 수조와 승강기를 조작했다. 사진은 고정 카메라로 찍었다. 최종 24회 모두 수조 3회 120도 또는 승강기 2회 65도 회전을 마치고 대기로 복귀했다. 완전히 잡은 손 1,205표본의 최대 편차는 0.45mm, 접촉 시점 대비 플레이어 로컬 양발의 최대 변화도 0.45mm였다. 손을 놓는 최대 거리는 회차별 95.8~100.6mm였다. 첫 검사 화린 수조는 1.39~1.68초 표본 공백으로 회전 구간이 2회만 검출됐고 120도에 도달했다. 재검사에서는 세 구간 모두 검출됐다.
- 세션 준비 때 발생한 Terrain_1_4 나무 ID 불일치 이후 플레이 상태의 오류 집계는 1건을 유지했다. 콘솔에는 재질 수가 서브메시 수보다 많은 오류도 남아 있다. 대상 미확인. 교체한 회전 장치 19개는 연결 시 서브메시와 재질이 각각 1개임을 검사했다.
- [이전 5명 검사](river-basin-labyrinth-tower-evidence/gesture-live.csv)에서 최대 76.7mm였던 레이네 승강기 손 편차는 재검사에서 0.40mm였다. 이 값은 쥔 동안의 거리다. 별도로 측정한 손 놓기 최대 거리는 같은 캐릭터의 승강기에서 311.0mm에서 97.5mm로 줄었다. 프레임 간격과 좌표 정밀도가 검사마다 달라 순간 최댓값을 놓칠 수 있다.
- 이전 버전 검증 기록은 다음과 같다.
- 격리 세션 20261212_154359_709에서 위치 보조와 가상 게임패드, 캐릭터 해금과 파티 편성 보조로 아린의 정문, 레이네의 승강 이동과 [중간 수위](river-basin-labyrinth-tower-evidence/gesture-ReineRing-3.jpg), 세라의 [높은 수위](river-basin-labyrinth-tower-evidence/gesture-SeraRing-3.jpg)를 확인했다. 고정 카메라 캡처다. 손가락 밀착, 의상 관통, 실제 TPS 시야, 피격 중단은 사용자 테스트 대기다.
- [64층 수정 전](river-basin-labyrinth-tower-evidence/gesture-RaonRing-1.jpg)에는 경사로가 라온을 옆으로 밀었다. 수조 부품 6개를 뒤로 3m 옮기고 7개 수조 앞 세 거리에서 바닥과 여유 공간을 확인했다. 21곳 모두 통과했다. 격리 세션 20261212_155023_251에서 40cm 옆으로 비켜 선 [라온의 64층 재검사](river-basin-labyrinth-tower-evidence/gesture-RaonFixed-3.jpg), [화린 정문 수조](river-basin-labyrinth-tower-evidence/gesture-HwarinTurn-2.jpg)와 [승강기](river-basin-labyrinth-tower-evidence/gesture-HwarinLift-3.jpg)의 비스듬한 진입을 확인했다. 화린은 1층에 도착했다.

- 격리 세션 20261212_151745_942와 20261212_152500_084에서 장치 앞으로 위치 보조 후 가상 게임패드를 사용했다. 정문 수조, 1층 승강 이동·상자 개봉과 수령·봉인 해제, 16층 관측과 수위 전환을 확인했다. 7종 모두 접촉 전후 상태와 대기 복귀를 기록했다. 기존 맵 로딩 오류 1건 외에 플레이 중 오류 증가가 없었다.
- 재저작 순서는 [라온 기준 자세 추출](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/dump.csx), Blender의 author.py, [Humanoid 변환](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/bake.csx), [프리팹 샘플 검사](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/sample.csx)다. 탑을 재생성하면 장치 연출 연결과 씬 저장 후 [조작 모션 연결](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/bind.csx)을 실행한다. 프레임과 접근 거리는 [수위 중간 설정](../../Assets/10.Datas/Environment/Cloudspire_Wheel.asset) 등 7개 SO에서 관리한다. 손잡이 재제작은 [grips.py](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/grips.py), 리안 모델 재연결은 [소매 바인딩](../../Tools/RiverBasinWorld/LabyrinthTower/Gestures/bind-cuffs.csx)을 사용한다. 리안 프리팹은 Git 추적 밖이므로 별도 배포 시 연결을 확인한다.

### 관측소 장치의 구동과 가독성

- 1층 승강판의 윗면을 향한 Unity 검사에서 1,793개 중 540개 표본이 바닥을 놓쳤다. Blender에서 판석 경계를 용접하고 윗면 법선을 바로잡은 뒤 Unity로 다시 가져왔다. 승강판 12개에서 21,516/21,516 지점이 통과했고 탑 렌더러 533개의 메시와 재질 슬롯이 일치했다. [승강판과 방향 문양](river-basin-labyrinth-tower-evidence/polish-0.jpg) · [16층 갈림길](river-basin-labyrinth-tower-evidence/polish-1.jpg) · [정문 수조](river-basin-labyrinth-tower-evidence/polish-2.jpg). 마지막 모델·물기둥 수정은 Editor에서 재검사했다.

- 수조 7개에 세 눈금과 물기둥을 붙였다. 손잡이를 돌리면 차단봉이 먼저 올라오고, 다리가 수평이 된 뒤 차단봉이 가라앉는다. 상행문 66개는 천구의가 돌면서 위로 열린다. 승강기 12개는 손잡이 65도 회전과 추 0.42m 상승 후 암전 중 이동한다. 다섯 기착지 양쪽에는 도착 감지 구역 10개를 뒀다. 구동 시간과 물소리·금속음은 [장치 연출 데이터](../../Assets/10.Datas/Environment/CloudspireMechanism.asset)에서 조정한다. 상·하부 모델을 다시 연결하면 마지막에 [연출 연결 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/bind_mechanism_feedback.cs.txt)를 실행해 확인 후 저장한다.
- 격리 세션 20261212_125701_999에서 라온의 위치만 보조 이동하고 Interact 입력으로 정문 수위 → 1층 이동 → 높은 눈금의 보상길 → 낮은 눈금의 두 길 개방 → 1층 천구의·문 개방 → 16층 도착 → 조준틀 조사 전 수위 고정 → 조사 후 중간·최고 눈금 → 1층 하행을 확인했다. 하행 직후 접지, 체력 120/120, 입력 구간 오류 0건이다. 맵 로딩 중 Terrain_1_4 나무 원본과 ID 표 불일치 예외가 별도로 발생했다. 세션 종료 후 Edit Mode 복귀를 확인했다.
- [플레이 중 높은 수위](river-basin-labyrinth-tower-evidence/play-high-0.jpg)에서 수면 아래가 비어 보여 원통형 물 메시와 잔물결 띠를 추가했다. Unity Editor에서 1층 장치 복제본에 실제 자세 계산을 적용한 [낮음](river-basin-labyrinth-tower-evidence/gauge-0.jpg) · [중간](river-basin-labyrinth-tower-evidence/gauge-1.jpg) · [높음](river-basin-labyrinth-tower-evidence/gauge-2.jpg). 물 높이는 0.24·0.92·1.60m다. 다섯 방의 수위 전환을 21개 시점씩 재생해 수면과 옆면 접합 오차 0.5mm 이내, 기울어진 다리의 통행 충돌 활성 0/504를 확인했다. [수위 선택 전](river-basin-labyrinth-tower-evidence/play-middle-1.jpg) · [두 길 개방](river-basin-labyrinth-tower-evidence/play-low-1.jpg).

### 기착지와 수위 장치 초판

- 정문 다리를 건너 첫 승강장으로 이동한다. 1층 부표를 높이면 저급 회복물약 세 병이 든 상자로 향하는 길이 열리고 물을 빼면 봉인 단상까지 이어진다. 16층은 가운데 조준틀을 조사해 네모 문양과 눈금을 확인한 뒤 수조를 돌린다. 세 다리의 입구는 같은 층에 있으며 다른 쪽을 골라도 경사로로 돌아올 수 있다. [정문 수조](river-basin-labyrinth-tower-evidence/lower-2.jpg) · [층간 승강장](river-basin-labyrinth-tower-evidence/lower-0.jpg) · [16층 배치](river-basin-labyrinth-tower-evidence/lower-1.jpg)
- 32층은 16층 클리어 후 활병이 등장하고 다리를 내리면 검병이 건너온다. 48층은 수위를 맞추거나 반대쪽 경사로를 올라 봉인에 접근한다. 64층 원형 표지와 옥상 장치는 정문으로, 역삼각형 장치는 이전 기착지로 돌아간다. 정상 보스 처치 후 [별지기의 외투](../../Assets/10.Datas/Item/Equipment/CloudspireCoat.asset) 한 벌을 받는다. 기존 상의 208의 능력치와 외형을 사용한 별도 장비 213이다. 상자 개봉과 수령은 따로 저장한다.
- Astra가 기존 석재·청동 재질로 승강장·문양·경사로 등 9개 메시를 제작했다. [Blender 원본](../../Tools/RiverBasinWorld/LabyrinthTower/LowerWorks/CloudspireLowerWorks.blend) · [제작 화면](../../Tools/RiverBasinWorld/LabyrinthTower/LowerWorks/LowerWorks_Review.jpg) · [제작 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/LowerWorks/build_lower_works.py) · [Unity 연결](../../Tools/RiverBasinWorld/LabyrinthTower/bind_lower_works.cs.txt). [모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/CloudspireLowerWorks.fbx)과 [.meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/CloudspireLowerWorks.fbx.meta)는 Git 무시 대상이라 함께 보존한다.
- Unity Editor에서 승강장 도착점 7곳과 손잡이 접근점 5곳의 바닥과 여유 공간, 수평 상태 다리 8개 바닥 1,320개 표본, 48층 경사로 바닥 240개 표본을 확인했다. 초기 32층 검병 경로는 끊겨 상단 참과 경사로의 내비게이션 영역을 연장했다. 동일 소스로 다시 구운 경로가 검병에서 손잡이까지 이어졌다. 승강기 대역 검사 11건 통과. 아래는 격리 세션 20261212_144358_187의 플레이 결과다. 캡처는 고정 검수 카메라로 촬영했다.
- 32층에서 16층 봉인 해제 후 활병이 공격했고 수위 조작 후 검병이 등장했다. 손잡이에서 기다리면 검병은 반대편에 머물렀다. 활병 처치 상태를 주입해 검병만 재시험했다. 다리 입구로 접근하면 검병이 건너와 공격했으나 근접전 중 4.5m 아래로 떨어져 추격이 끊겼다. [양쪽 고정 난간](river-basin-labyrinth-tower-evidence/hinge-guard-0.jpg)을 도개교와 경사로 사이에 추가했다. 같은 위치에서 체력 회복 후 재시험했을 때 검병의 세 표본 모두 높이 955.51m였고 라온 체력이 120에서 51.5로 줄었다. 양쪽 충돌 검사 50/50 통과. 반복 전투와 다른 위치에서의 낙하 방지는 미확인이다.
- [48층 우회로](river-basin-labyrinth-tower-evidence/summit-play-2.jpg) 끝으로 보조 이동해 수위 조작 없이 봉인을 해제했다. 64층 한 번, [65층 두 번](river-basin-labyrinth-tower-evidence/summit-play-1.jpg) 수조를 돌리고 각 봉인을 해제했다. [66층 다리](river-basin-labyrinth-tower-evidence/summit-play-0.jpg) 옆에서 낙하한 뒤 탑 로컬 (21.50, 1767.01, 0)에 접지했고 체력 120/120을 유지했다. 66층 봉인 해제 후 옥상에서 숲지기 등장과 상자 잠금을 확인했다.
- 테스트 처치 명령은 보상 조건을 충족하지 않았다. 격리 세션에서 보스 처치 플래그만 주입한 뒤 상호작용으로 개봉과 수령 플래그 설정, 재상호작용 차단, 정문 하행을 확인했다. 진행 플래그를 메모리로 내보내고 다시 읽은 직후 48·64층 문은 열렸고 상자는 재수령할 수 없었다. 인벤토리 수량과 파일 불러오기는 미검사다. 세션 오류 집계는 준비 시점과 종료 시점 모두 1건이었다. Edit Mode 복귀 후 난간을 씬에 저장했다.
- **사용자 테스트 대기.** 테스트용 슬롯에서 L1 정문부터 1층 상자 수령과 재방문, L2 16층 관측 전후 손잡이와 세 갈래, L3 32층 적 추격과 48층 우회, L4 하행·정문 복귀 후 불러오기, L5 보스 처치 후 가방이 찬 상태와 빈 상태의 보상 재수령을 확인한다. 상자는 공간이 생겼을 때 한 번만 지급되어야 한다. 항목별로 기기·실제 이동층·증상·콘솔 오류를 기록한다.

### 66층 증축과 옥상 연결

- 64층은 수조 손잡이를 한 번 돌리면 다리가 수평이 되어 높이 4.5m 단상의 봉인에 닿는다. 65층은 손잡이 두 번으로 부표를 1.36m 올린 뒤 봉인을 푼다. 66층에서 저울팔을 건너 중앙 섬의 천구의를 돌리면 옥상에 오를 수 있다. [Unity 65층 수조](river-basin-labyrinth-tower-evidence/upper-65.jpg) · [Unity 66층 중앙 섬](river-basin-labyrinth-tower-evidence/upper-66.jpg). 두 화면은 Editor에서 배치와 재질을 촬영한 것이다.
- 기존 64층 완료 플래그는 첫 다리와 문을 개방한다. 보스 처치 기록은 새 봉인과 다리를 통과시키고 재소환을 막는다. 미완료 수조의 중간 눈금은 불러오기 때 저수위로 돌아간다. 정렬된 수조는 다리가 걸린 상태로 복원한다. 실제 런타임 코드를 사용한 플래그·오브젝트 대역 검사에서 복원 사례 9건을 통과했다.
- 모델은 Astra가 Blender에서 기존 관측소의 석재·청동 재질을 재사용해 제작했다. 24개 메시, 삼각형 28,364개, 메시 전체 UV를 확인했다. 기존 모델 GUID를 보존하고 [추가 FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/CloudspireUpperWorks.fbx)와 [.meta](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/CloudspireUpperWorks.fbx.meta)를 함께 배치했다. 두 파일은 Git 무시 대상이므로 인계 시 함께 보존한다. [편집 원본](../../Tools/RiverBasinWorld/LabyrinthTower/CloudspireUpperWorks.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/upper_works_mechanisms.py) · [Unity 씬 연결](../../Tools/RiverBasinWorld/LabyrinthTower/bind_upper_works.cs.txt)
- Unity Editor에서 66개 봉인, 상부 두 다리 접지 78/78, 경사로 내측 보행 구간 729/729와 도착 문턱 333/333의 바닥·캡슐 여유를 확인했다. 옥상은 48m 올라가 월드 Y 1890.2이며 진입참과 소환점 사이 NavMesh 경로는 완전하다. 66층 중앙의 낙차 24m에 두었던 낙하 회수 볼륨은 2026-12-12에 제거했다. 떨어지면 65층 석실에 착지하고 치명 낙하 피해를 받는다([낙하 상태](fall-system.md)).
- **사용자 테스트 대기.** 테스트용 슬롯과 실제 조작 장치로 T66-1 새 진행에서 64층 손잡이·봉인 → 65층 두 눈금·봉인 → 66층 중앙 섬 → 옥상 보스를 진행한다. T66-2 66층 다리 양옆으로 각각 떨어져 같은 층 마른 발판으로 복귀하고 체력이 유지되는지 본다. T66-3 65층 첫 눈금과 정렬 직후에 각각 저장·불러오기하여 중간 눈금 초기화와 정렬 복원을 확인한다. T66-4 이전 64층 완료 저장에서는 새 두 층을 진행하고 보스 처치 저장에서는 문과 다리가 열리며 재소환이 없는지 확인한다. 항목별로 실제 진행과 체력, 입력 장치, 재현 위치를 기록한다.

### 이전 64층 제작 기록

옥상 석문과 난간, 64개 석실의 봉인석을 근접 시점에 맞춰 마감했다. 석문 양쪽 첫 쐐기돌이 기둥 머리에 걸치며 난간 덮개돌 96개와 기둥 꼭대기 15개를 보강했다. 석실마다 청동 천구의를 봉인 표시로 연결했다. 저장 씬에 천구의 참조 64개가 있으며 신규 장식의 콜라이더는 0개다. 실제 봉인 해제·재진입, TPS 전투와 프레임 비용은 사용자 테스트 대기다.

| 동일 Unity 카메라 | 변경 전 | 변경 후 |
|---|---|---|
| 옥상 석문 | [석문](river-basin-labyrinth-tower-evidence/surface-arch-before.jpg) | [쐐기돌과 종석](river-basin-labyrinth-tower-evidence/surface-arch-after.jpg) |
| 첫 석실 | [봉인석](river-basin-labyrinth-tower-evidence/surface-seal-before.jpg) | [청동 천구의](river-basin-labyrinth-tower-evidence/surface-seal-after.jpg) |
| 옥상 전경 | [전장](river-basin-labyrinth-tower-evidence/surface-roof-before.jpg) | [포장과 난간](river-basin-labyrinth-tower-evidence/surface-roof-after.jpg) |

ImageGen으로 석회암·현무암 판석·청동 알베도를 생성했다. 명도 기울기로 탄젠트 공간 노멀 3장을 만들고 청동은 녹청과 마모 차이를 메탈릭·매끄러움 마스크에 반영했다. 두 탑 모델과 신규 모델에서 파생 URP Lit 재질을 사용한다. Unity에서 파생 재질 5종의 노멀 활성화, 신규 메시 4종의 탄젠트, 봉인과 천구의의 위치 일치 및 상행문 64개 참조를 확인했다. 천구의는 층마다 4,660삼각형 메시 하나를 공유한다. [Unity 검증값](river-basin-labyrinth-tower-evidence/surface-validation.json) · [Astra·Blender MCP 제작 원본](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/CloudspireDetail.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/cloudspire_detail.py) · [적용 모델·재질·텍스처](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/SurfaceDetail)

64층 석실 위에 옥상 보스 전장을 만들었다. 마지막 봉인은 전용 상행문을 열고, 경사로는 월드 Y 1,842.2m의 진입참으로 이어진다. 평탄한 중앙 전투 공간의 지름은 60m다. 입구에서 보스 자리까지 41m이며 가장자리에는 석조 난간을 둘렀다. [Unity 옥상 전경](river-basin-labyrinth-tower-evidence/roof-boss-overview.jpg) · [전장 바닥](river-basin-labyrinth-tower-evidence/roof-boss-floor.jpg) · [진입참](river-basin-labyrinth-tower-evidence/roof-boss-landing.jpg)

### 옥상 통행 확인

씬을 다시 연 뒤 옥상 보스의 액터·소환점·전투 범위 참조와 64층 봉인의 상행문 참조가 유효함을 확인했다. [옥상 검증 기록](river-basin-labyrinth-tower-evidence/roof-boss-validation.json)

저장 씬에 옥상 전용 조우 프리팹을 연결했다. 64층 봉인을 풀고 전장에 들어오면 기존 보스 ‘숲의 수호자’가 입구 반대편에 등장한다. 처치 완료는 플레이어 파티에 보상이 귀속된 경우에 기록한다. 처치 전 이탈·플레이어 패배·불러오기 때는 진행 중인 조우를 정리한다. 살아 있는 보스만 전장 밖으로 밀려난 경우에도 다음 조우를 준비한다. 플레이 중 실제 소환·처치, 처치 후 저장과 재진입은 사용자 테스트 대기다. [조우 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/RoofBossEncounter.prefab) · [조우 스크립트](../../Assets/02.Scripts/Gameplay/Encounter/DungeonBossEncounter.cs)

64층 경사로와 옥상 입구 사이에서 캡슐을 양방향으로 424회 이동했고, 접지와 머리 여유 790개 표본이 통과했다. 난간은 72방향에서 충돌했다. 전용 NavMesh에서 중앙 반경 30m 안의 576개 표본까지 경로가 이어지고 입구에서 보스 자리로 가는 직선 경로도 확인했다. [Blender 제작 화면](river-basin-labyrinth-tower-evidence/roof-boss-blender.jpg)

### 하부 회랑과 64층

하부의 열린 골조 바깥에 9단 석조 전투 회랑을 둘렀다. 상부와 같은 아치·돌림띠·나선 띠가 기단부터 이어진다. 주요 외벽 지름은 기단 194m, 증축 첫 층 144m, 최상층 86m다. [Unity 하부와 접합부](river-basin-labyrinth-tower-evidence/combat-v2-facade.jpg) · [원경](river-basin-labyrinth-tower-evidence/combat-v2-distant.jpg) · [정문](river-basin-labyrinth-tower-evidence/combat-v2-entry.jpg) · [Blender 화면](river-basin-labyrinth-tower-evidence/combat-v2-blender.jpg)

아홉 외곽 회랑을 연결한 경사로를 따라 +183m 분기로 올라간 뒤 기단 기준 +212m의 첫 봉인 석실에 들어간다. 기존 중앙 관측소 길의 끝난간과 시준기는 보존했다. 새 외곽 회랑이 상층 등반로다. 하부 9개와 상부 64개 전투 공간에서 바닥과 캐릭터 크기 캡슐 11,753개 표본을 검사해 실패 0건이었다. 장애물 없는 원의 지름은 하부 각 22m, 증축 1층 88m, 32층 68m, 64층 48m다. 외문–기존 정문, 외곽 회랑과 상행 분기에서 바닥 1,239개 표본과 양방향 캡슐 이동 2,426회를 검사해 실패 0건이었다. [하부 회랑](river-basin-labyrinth-tower-evidence/combat-v2-lower-arena.jpg) · [첫 석실](river-basin-labyrinth-tower-evidence/combat-v2-chamber-01.jpg) · [정상 석실](river-basin-labyrinth-tower-evidence/combat-v2-chamber-64.jpg)

**사용자 테스트 대기.** 외문에서 외곽 회랑을 타고 첫 석실에 들어가 봉인 전후 상행문 통과와 저장·재진입을 확인한다. 이동과 회피 때 카메라가 벽에 닿는지, 실제 적과 교전할 때 공간이 어떻게 느껴지는지, 원경 프레임 비용은 별도 확인 대상이다. [제작 원본](../../Tools/RiverBasinWorld/LabyrinthTower/build_cloudspire.py) · [Unity 증축 모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/LabyrinthTower_Cloudspire.fbx) · [증축 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md#구름층까지-이어지는-증축) · [외관·단면 시안](river-basin-labyrinth-tower-evidence/cloud-tower-cutaway.jpg)

모험가 마을 전경과 주요 건물 배치 시안을 제작했다. 첨부한 Unity 탑뷰의 정문과 진입로를 기준으로 한 구상이다. 실제 부지 치수·접지·TPS 시야는 블록아웃 단계에서 확인한다. 기존 정문 앞 정리 구간의 TPS 통행은 사용자 테스트 대기다. [탑 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md)

### 외형 통일 후 저장본 확인

외문의 나선 띠는 문 양쪽에서 끊고, 진입판을 지형 99개 표본에 맞췄다. 씬을 다시 열어 봉인 64개의 연결과 재질 누락이 없음을 확인했다. 외장 장식 73개에서 충돌을 제외했고 상부 경사로 3,904개 표본이 통과했다. 확장 FBX는 메시 275개와 삼각형 562,188개이며 기존 GUID를 유지한다.

### 외형 통일 전 초안의 검증 기록

최고점은 월드 Y 1,851m다. Blender에서 UV가 있는 메시 258개, 삼각형 400,136개를 확인했다. Unity에서 증축 경사로 3,904개 표본과 기존 전망대 237개 표본의 바닥·머리 여유, 첫 문턱 21개 표본을 검사했다. 바닥 누락이나 머리 충돌은 없었다. 외벽 장식의 충돌을 제외하고 층간 접합부에 석조 버팀대 24개를 추가했다. 카메라 이름 규칙 EditMode 테스트 8개가 통과했다. FBX와 `.meta`는 Git 무시 대상이라 인계할 때 함께 보존한다. LOD와 프레임 비용은 미측정이다. [Blender 근접 화면](river-basin-labyrinth-tower-evidence/cloudspire-blender.jpg) · [접합부 Unity 화면](river-basin-labyrinth-tower-evidence/cloudspire-junction.jpg)

## 보물을 좇는 모험가 마을 시안


층별 단서를 맞춰 보는 원정대와 탑에서 건진 물건을 감정하는 상인들이 진입로 양옆에 자리 잡는다. 길 초입의 여관과 야영지에서 쉬고, 장터와 대장간에서 장비를 정비한 뒤, 정문 가까운 집결소 바깥 지도대에서 다음 원정을 준비한다. 기단 앞에는 공터를 두어 분기점에서 정문 쪽으로 열린 시야를 확보한다.

[마을 전경](river-basin-labyrinth-tower-evidence/adventurer-village-concept.jpg) · [주요 건물 배치도](river-basin-labyrinth-tower-evidence/adventurer-village-site-plan.jpg)

기본 제공 ImageGen에 사용자 첨부 탑뷰를 참조로 넣었다. 전경은 길 초입에서 올려다보는 시점으로, 석회암 원형 탑과 목조·석조 건물, 천막, 유물 감정과 원정 준비 장면을 요청했다. 배치도는 같은 구성을 수직 탑뷰로 그리고, 정문과 시설, 기존 도로 분기를 번호로 표시하도록 요청했다.

두 시안에서 진입로 양편의 시설 위치와 정문까지 이어지는 동선을 육안으로 대조했다. 배치도는 첨부와 비슷한 비스듬한 조감이며, 배치 위치는 이미지 안의 상대 위치를 나타낸다. Unity 배치와 플레이 검증은 미수행이다.

## 현재 위치와 탑 마을 (2026-12-10)

사용자 지정에 따라 `WB_LabyrinthTower_Observatory`를 **(2148, 99.2, 2281)** 로 옮겼다. 직전 위치 (2120, 102.7, 2417)에서 화살표 방향(남남동)으로 약 140m 옮긴 것이다. 회전 135°는 유지했다. 원래 B 부지의 지형을 +4.2m로 복사했다(반경 95m 완전 복사, 150m까지 완충). 직전 부지는 탑 작업 전 지형으로 되돌렸다. 정문 문턱 지면은 피벗 대비 −0.28m로 설계값(−0.26m)과 같다. 아래 B 부지 수치는 원래 위치 기준이다.

2026-12-11 사용자 요청으로 정문 앞 건물 15채를 철거하고 집터·샛길·소품을 정리했다. 북문 도로에서 정문으로 향하는 주 진입로는 유지했다. [반영 범위와 검증](river-basin-world.md#원형-미궁탑-마을)

## Unity B 부지 배치

RiverBasin4km 씬 루트에 모델 인스턴스 `WB_LabyrinthTower_Observatory`를 저장했다. 위치 (2220, 95, 2605), Y 회전 135°, 배율 1이다. 정문 중심은 (2264.19, 95, 2560.81)이고 설산 접근로를 향한다. 남쪽 구릉을 받치는 기단 하단은 로컬 −13m다. Editor에서 8개 URP/Lit 재질과 유효한 정적 MeshCollider 53개를 확인했다. 정문 중심선의 반경 64~75m 구간 지형은 Y94.74~94.86으로 앞마당 바깥 끝(Y94.70)과 일부 겹친다. 실제 캐릭터 왕복, TPS 가림, LOD와 프레임 비용은 미검증이다.

[동일 구도 배치 전](river-basin-labyrinth-tower-evidence/unity-approach-before.jpg) · [배치 후](river-basin-labyrinth-tower-evidence/unity-approach-after.jpg) · [Unity 정문](river-basin-labyrinth-tower-evidence/unity-gate.jpg) · [Unity 모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/LabyrinthTower_Observatory.fbx)

## 수위 관측소 아트와 탐험

하부 두 고리에서 유입구의 수위 눈금과 끊어진 부표를 찾고 중층의 청동 관측틀로 올라간다. 정상의 조망틀에서 중층 관측틀까지 108.89m 시선이 열린다. 석회암 알베도를 UV에 적용하고 원본 파일에 포함했다. 주동선 10,218개, 샛길 36개, 정상 조망틀 접근 75개 표본을 검사했다. 실패 0개, 주동선 최소 머리 여유 6.12m. Unity 씬 배치, 실제 TPS 가시성과 발견 난이도는 사용자 테스트 대기다.

[관측소 Blender 원본](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/LabyrinthTower_Observatory.blend) · [전체](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/High_water_observatory.jpg) · [수위 눈금](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Tide_gauge.jpg) · [부표](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Broken_float.jpg) · [중층 관측실](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Transit_chamber.jpg) · [정상 조망틀](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/Summit_sight.jpg) · [정적 검증](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/art_validation.json)

## Blender 동선 블록아웃

정문에서 +183m 전망층까지 주동선의 수평 누적 거리는 편도 1,304.47m, 중심선 최대 경사는 17.26°다. 중앙과 좌우 2.25m에서 바닥과 상부를 검사한 10,218개 표본에 바닥 누락이나 4m 미만 머리 여유는 없었다. 최소 머리 여유는 6.5m다. 실제 캐릭터의 왕복 시간과 카메라 가림, 지형 접지, 성채와의 실루엣은 Unity 배치 후 확인한다. 저장본을 다시 열어 메시 159개와 삼각형 36,988개를 확인했고 메시 유효성 오류는 0건이었다. 피벗은 문턱 높이의 기단 중심이며 정문은 Blender 로컬 −Y 방향이다. 중정 다리 위에서 끊긴 기둥은 후속 석조 작업에서 받침 아치로 연결한다. ImageGen 재질도 후속 제작 대상이다.

[Blender 원본](../../Tools/RiverBasinWorld/LabyrinthTower/LabyrinthTower_Blockout.blend) · [조감](../../Tools/RiverBasinWorld/LabyrinthTower/Elevation.png) · [평면](../../Tools/RiverBasinWorld/LabyrinthTower/Plan.png) · [단면](../../Tools/RiverBasinWorld/LabyrinthTower/Section.png) · [정문](../../Tools/RiverBasinWorld/LabyrinthTower/Gate_eye.png) · [중정](../../Tools/RiverBasinWorld/LabyrinthTower/Courtyard_eye.png) · [전망층](../../Tools/RiverBasinWorld/LabyrinthTower/Lookout_eye.png) · [측정 결과](../../Tools/RiverBasinWorld/LabyrinthTower/dimensions.json)

## B 부지 추가 조사

정문 방향을 북쪽 기준 135°·153°·180°·225°로 놓고, 기단 바깥에서 설산 접근로 메시 표본까지의 직선 지형을 5m 간격으로 측정했다. 135° 방향은 약 246m에 최대 경사 2.5°였다. 나머지 방향의 최대 경사는 차례로 5.3°·9.2°·12.2°였다. 남쪽 기단 외곽은 Y84.3, 남동쪽 정문 외곽은 Y94.7이다. 설계 피벗 Y95와 남쪽 단차 석축, 남동향 입구를 정하는 데 사용했다. Unity 씬은 Edit Mode 읽기 전용으로 조회했다. 실제 접근로 합류, 접지, 조망 및 조작 확인은 미수행이다. [기단과 정문·설산 접근로 확대 지도](river-basin-labyrinth-tower-evidence/site-b-approach.jpg)

## 최초 후보 비교와 시안

| 후보 | Unity 중심 (X, Y, Z), m | 반경 65m 지면 높이 / 표본 최대 경사 | 배치 판단 |
|---|---|---|---|
| A · 남부 두 호수 사이 구릉 | (1970, 37.7, 770) | 34.8~38.7m / 9.6° | 조사 당시 지형 기준 1순위. 부지 표고차가 3.9m다. 해안길 연결이 필요하다. |
| **B · 중앙 성채 북쪽 구릉** | (2220, 94.3, 2605) | 83.9~95.0m / 16.9° | **사용자 선택으로 확정.** 성채 쪽 조망에서 두 랜드마크의 실루엣을 확인한다. |
| C · 동부 사막 서쪽 초입 | (2970, 108.0, 1755) | 97.2~109.2m / 15.7° | R3 도로 메시 최근접 표본이 중심에서 약 141m다. 도로 표본과 탑 중심은 표고차 약 51m라 산자락을 따라 우회 진입선을 잡아야 한다. |

열린 Unity 씬의 Edit Mode에서 네 권역을 25m 간격으로 탐색했다. 각 후보는 반경 65m를 13m 격자로 표본화했으며, 최종 세 후보의 반경 안에서 Terrain 수목 인스턴스는 0개였다. 도로와 물가는 활성 메시의 정점을 비교했다. A 중심에서 노출 수면의 가장 가까운 정점은 약 230m, 해안길 메시 정점은 약 356m다. 탐색 반경과 메시 정점으로 구한 근사값이다.

**A 진입과 규모.** 동쪽 입구를 X2035/Z770 부근에 두면 해안길 X2326/Z771까지 직선 약 291m다. 지표를 5m 간격으로 재서 최대 구간 경사 11.1°를 확인했다. 초안은 기단 지름 125m와 지면 기준 높이 210m다. 시작 지점, 방앗간 마을, 기존 지상 석조 미궁에서 정상까지의 지형선은 10m 표본에서 지면에 가려지지 않았다. 이 계산은 건물·식생·안개·카메라 구도를 반영하기 전이다. A의 기초 접지, 진입로 보행과 충돌, 실제 TPS에서 탑이 얼마나 먼저 보이는지는 블록아웃 검증 항목이다.

**ImageGen 프롬프트.** 두 호수 사이 마른 초지 위의 지름 125m·높이 210m 원형 미궁탑을 왼쪽 조감과 오른쪽 동형 단면으로 보여 준다. 하부에는 막다른 골목이 있는 두 겹의 동심원 석벽, 중부에는 열린 수직 중정을 오가는 꺾인 계단과 교차 다리, 정상에는 끊어진 원형 석조 아치를 둔다. 회색 석회암과 절제된 청동 장식, 맑은 오후의 양식화된 게임 환경으로 그린다. 기본 제공 ImageGen을 사용했다. 지형 배경은 콘셉트 조감이며 좌표는 후보지 지도를 따른다.

[월드와 아트 위키](../wiki/world-art.md)
