# 월드와 아트

**Dryad 전용 전투 모션.** Astra와 Blender MCP로 낮은 왼팔 가로치기, 오른팔 사선 내려치기, 양팔 빔, 회전 후퇴를 재제작하고 기존 피격·사망 영상도 추가했다. 빔 차지와 발사에서 양손 꽃술을 한 점으로 모았다. [발사 자세 전후 비교](../work-status/evidence/dryad-motion/Dryad_Beam_Comparison_F61.png) Unity에서 Generic 클립 네 종을 임포트하고 실제 Dryad 프리팹에 격리 재생했다. 전투 데이터 연결과 실제 TPS 검수는 미수행이다. [원본·FBX·재생 영상](../work-status/dryad-motion.md)

**RiverBasin4km 전역 콘텐츠 배치 설계.** 권역별 몬스터·아이템·휴식 지점·퍼즐 예산과 제작 순서를 초안으로 작성했다. 첫 제작 권역은 채석장·갱도를 권장한다. 씬은 바꾸지 않았다. [설계](../../Assets/docs/design/content/RIVER_BASIN_CONTENT_PLACEMENT_DESIGN.md) · [실측과 상태](../work-status/river-basin-content-placement.md)

**외부 크리처 반입과 Rotten Demon 텍스처 검토.** Rotten Demon·Foe Creature·Ditch Dog·Sakura Dragon을 ExternalAssets에 반입했다. Foe Creature는 Unity MCP로 Asset Store 다운로드와 임포트를 수행했다. 후속 세 모델의 재질 참조와 모션 3·5·17개를 각각 확인했다. Rotten Demon은 원본 UV를 유지한 피부 BaseColor 변형이 가능하며 실제 카툰풍 적용과 네 모델의 TPS 검수는 미수행이다. [반입 상태와 검토 근거](../work-status/quaternius-asset-survey.md#선택한-외부-크리처-반입)

**외부 사이트 무료 크리처 조사.** Unity Asset Store·Sketchfab·itch.io·Fab의 무료 모델 5개를 사진으로 비교했다. 원형 미궁탑 수호자에 Foe Creature, 갈대물 늪 포식자에 Ditch Dog를 우선 검토한다. Unity 적용은 미수행이다. [신규 후보 사진 비교](../work-status/quaternius-free/index.html#new-creatures) · [구성과 제약](../work-status/quaternius-asset-survey.md#외부-사이트-무료-몬스터크리처-추가-조사)

**RiverBasin4km 원형 미궁탑.** 사용자 선택으로 중앙 성채 북쪽 B 부지 (2220, 94.3, 2605)를 확정했다. 정문은 설산 접근로와 이어지는 남동쪽을 향한다. 동심원 미궁에서 중정의 다리와 계단을 타고 오르는 석탑의 제작·배치 설계를 작성했다. Blender에서 석회암 아케이드와 수위 관측소의 탐험 샛길 세 곳, 정상 조망틀을 제작했다. [관측소 외관](../../Tools/RiverBasinWorld/LabyrinthTower/ArtPass/High_water_observatory.jpg) RiverBasin4km 씬 B 부지에 배치하고 정문과 53개 충돌 메시를 확인했다. TPS 왕복은 사용자 테스트 대기다. [Unity 배치 화면](../work-status/river-basin-labyrinth-tower-evidence/unity-approach-after.jpg) [블록아웃 조감](../../Tools/RiverBasinWorld/LabyrinthTower/Elevation.png) [제작 설계와 Astra 브리프](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md) · [실측·위치 지도·ImageGen 시안](../work-status/river-basin-labyrinth-tower.md)

**Quaternius 무료 에셋 포함.** Bestiary·Medieval Village·Fantasy Props Standard를 `Assets/ExternalAssets/`의 Character·Environment·Prop에 각각 추가했다. Unity 6에서 원본 FBX 272개를 모두 읽었다. Village의 덩굴과 울타리 8개는 색상 텍스처 연결을 확인해야 하며, 씬 배치·TPS 검수는 미수행이다. 추가로 제안한 Fantasy Monster 01, Bat, Mushroom King은 사용자 결정으로 채택 후보에서 제외했다. [임포트와 조사 기록](../work-status/quaternius-asset-survey.md) · [무료 모델 사진 비교](../work-status/quaternius-free/index.html)

**몬스터 툰 셰이딩과 사망 디졸브.** 몬스터 프리팹에 lilToon과 CharacterToon이 혼재한다. 기존 사망 디졸브는 렌더러에 임시 머터리얼을 할당하며, 불투명 lilToon은 기존 셰이더에서 디졸브 파라미터만으로 처리할 수 없다. [Unity 조회 결과와 셰이더 제약](../work-status/non-humanoid-toon-migration.md#몬스터-머터리얼과-사망-디졸브-조회)

몬스터 사망 디졸브를 Plant V1과 일반 골렘에 시범 적용했다. 머터리얼 슬롯을 유지하며 Unity 프리뷰에서 디졸브 직전과 진행도 0의 픽셀이 일치했다. 실제 처치 화면과 군집 렌더링 비용은 확인 대기다. [시범 적용 범위와 검증](../work-status/non-humanoid-toon-migration.md#plant-v1일반-골렘-시범-적용)

**고블린 근접형·궁수·주술사 — 미술 품질 실패·폐기.** 2026-12-07 사용자 최종 판정으로 세 병종의 제작을 종료했다. [실패 기록](../work-status/goblin-art.md)

**액터 모델과 애니메이션 제작.** 거대 달팽이·그루터기 트렌트·강변 슬라임의 제작 대화와 임포트·검수 기록을 바탕으로 시안, 모델, 리그, 클립, Unity 검수 절차를 정리했다. [제작 스킬](../../.claude/skills/uplayground-actor-art/SKILL.md) · [근거와 작업 상태](../work-status/actor-art-skill.md)

**RiverBasin4km 갈대물 늪 이동 방해.** 못과 샛물길에 발이 잠기면 3초짜리 이동속도 감소가 갱신된다. 격리 Play에서 달리기·전력질주·웅크려 걷기 감속, 해제, 파티 교체 중 유지, HUD, 본류 미적용을 확인했다. 확인 중 발견한 웅크림 해제 불가 결함은 수정하고 Play에서 확인했다. 체감과 아이콘 가독성은 사용자 테스트 대기다. [작업 상태](../work-status/river-basin-swamp.md#늪-이동속도-감소)

**RiverBasin4km 갈대물 늪 물가 접합.** 09번 배후습지 앞 본류의 동안 둑이 수면 외곽을 덮도록 복원했다. 같은 측면 구도와 낮은 시점에서 삼각형 절단선 해소를 확인했다. [작업 상태와 전후 화면](../work-status/river-basin-swamp.md#동안-본류-물가-접합)

**RiverBasin4km 갈대물 늪 동안.** 수위 차가 큰 좁은 수로를 걷고 만입과 낮은 퇴적지가 있는 배후습지로 재조형했다. 저장 씬의 수면 높이와 서안 보행 경로를 확인했다. [작업 기록과 조감 전후](../work-status/river-basin-swamp.md#동안-배후습지-재조형)

**RiverBasin4km 갈대물 늪 샛물길.** 못 8곳을 샛물길 5개로 잇고, 서안 수문을 걷었다. 버드나무와 갈대 잎색을 낮췄으며 저장 씬에서 서안 보행 경로 6/6을 확인했다. [저작 근거와 Unity 비교](../work-status/river-basin-swamp.md#샛물길과-식생-색)

**RiverBasin4km 갈대물 늪 지면.** B2 양안의 낮은 둔치를 따라 젖은 흙이 못 사이를 잇고 외곽에서 초지로 점차 바뀐다. Unity에서 조감과 눈높이 전후를 비교했다. [조감 전후와 검증](../work-status/river-basin-swamp.md#범람원-지면-연결)

**RiverBasin4km 외성 농가 그림자.** 종이등 두 개의 그림자 해상도를 256으로 조정했다. 같은 위치의 Unity 렌더에서 12장이 자동 축소 없이 그려졌다. 실제 플레이와 기존 36장 로그의 발생 위치는 확인 대기다. [작업 상태와 검증](../work-status/river-basin-world.md#외성-농가-종이등-그림자)

**RiverBasin4km 갈대물 늪 이전.** B2 교량 양쪽에 못 11개와 습지 식생을 배치하고, 수문과 관리초소를 서안에 옮겼다. 남서 호안은 이전 사본과 높이·도색의 일치를 확인했다. 서안 NavMesh 6구간 연결을 확인했으며 첫 방문 시간은 사용자 테스트 대기다. [양안 조감](../work-status/river-basin-swamp-evidence/north-after-overview.jpg) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SWAMP_DESIGN.md) · [작업 상태](../work-status/river-basin-swamp.md#b2-범람원-이전)

**RiverBasin4km 남서 호숫가 방앗간 마을.** 좌표 (1135, 17, 1175)에 방앗간·광장 주점·민가·곡물창고·농가를 배치했다. [작업 상태와 Unity 화면](../work-status/river-basin-world.md#남서-호숫가-방앗간-마을)

**RiverBasin4km R1 숲길 지면 조형.** 세계수 마을 목교 남쪽의 Terrain 높이맵을 바꿔 길 양쪽에 둔덕과 낮은 골을 만들었다. 길은 완만히 올랐다 내려가며, 도로 표면과 기존 수목이 새 지면에 맞춰진다. 4km 기본 프리뷰에서 확인할 수 있다. [작업 상태와 전후 화면](../work-status/river-basin-r1-relief.md)

**RiverBasin4km 거목 숲길 프리뷰.** R1 세계수 마을 남쪽의 기존 숲길에 44~61m 거목 일곱 그루, 노출 뿌리와 낮은 이끼 암반, 수관 아래에 머무는 안개를 배치했다. 별도 씬을 4km 프리뷰와 함께 열어 검토할 수 있다. 저장본에서 길 폭 6m의 2,197개 표본을 확인했고 새 배치와 겹친 표본은 없었다. [설계와 검증 화면](../work-status/river-basin-giant-grove.md)

River Basin 4km 중앙 성채를 사용자가 지정한 큰길 위 초지 (2390, 1815)로 옮기고 23.3m 낮춰 지면에 맞췄다. 원형 미궁탑은 (2148, 2281)로 옮기고 정문 앞에 모듈형 건물 15채의 탑 마을과 골목을 만들었다([탑 마을](../work-status/river-basin-world.md#원형-미궁탑-마을)). 지형·큰길과 성문 연결·길표 방향·NavMesh·미니맵을 새 위치에 맞췄고 저장 씬 탑뷰로 확인했다. 실제 TPS 통행은 사용자 테스트 대기다. [이동 범위와 위험](../work-status/river-basin-world.md#중앙-성채와-원형-미궁탑-이동)

River Basin 4km 중앙 성채에서 길드 정문을 가리던 찻집과 곡물창고를 서쪽 순환로 쪽으로 옮겼다. 저장 씬에서 정문 시야와 경사판 충돌을 확인했다. 실제 TPS 이동은 사용자 테스트 대기다. [길드 앞마당 재배치와 검증](../work-status/river-basin-world.md#중앙-성채-길드-앞마당-재배치)

중앙 성채의 장터 가판과 건물 32동을 재배치했다. 포목점 옆 가판을 물리고 농가와 창고 사이에 통로를 냈다. [배치 전후와 검증](../work-status/river-basin-world.md#중앙-성채-건물-간격과-골목)

중앙 성채 외성 호박밭 6곳의 흙바닥과 덩굴을 Blender에서 다시 제작했다. 세 이랑 사이로 고랑이 이어지며 성벽 옆 밭에서는 울타리와 수확 바구니가 보인다. [성벽 옆 전후 화면·눈높이·여섯 밭 검증](../work-status/river-basin-world.md#중앙-성채-외성-호박밭)

거대 달팽이에 강변 슬라임의 젤 반사 효과를 적용했다. 올리브색 몸체와 밝은 발바닥의 반사 강도를 따로 맞추고 Unity 프리뷰에서 확인했다. [달팽이 유체 재질](../work-status/giant-snail.md#몸체-유체-재질)

시작의 마을 북서 출구 바깥에 있던 외형 확인용 모델을 강변 슬라임·그루터기 트렌트·거대 달팽이 몬스터 액터로 교체했다. Unity Editor에서 세 액터 프리팹의 참조와 인접 스폰 인덱스를 확인했다. 실제 스폰과 락온은 사용자 테스트 대기다. [위치와 검증 상태](../work-status/river-basin-world.md#시작의-마을-몬스터-외형-테스트-배치)

강변 슬라임의 청록색 젤 표면에 흐르는 반사광을 적용하고 피격·공격·사망·이동에 눈 표정을 추가했다. Unity 프리뷰에서 확인했다. [재질과 표정 비교](../work-status/slime.md#젤-표면과-표정)

거대 달팽이 양쪽 눈자루 뿌리를 머리에 이어 붙였다. Unity 근접 화면과 기존 클립 7개의 표본 자세를 확인했다. [접합부 전후](../work-status/giant-snail.md#눈자루-뿌리와-머리-접합)

**강변 슬라임 몬스터.** Blender MCP 외형과 ImageGen 재질에 피격 2종, 사망, 공격 3종, 점프로 이동하는 반복 모션을 제작했다. Unity의 Generic FBX에서 30fps 클립 7개와 이동 루프 경계를 확인했다. 실제 월드에서는 미술 검수와 이동·공격 연결이 남아 있다. [모델과 검수 화면](../work-status/slime.md) · [애니메이션](../work-status/slime.md#애니메이션)

**거대 달팽이 몬스터.** 2차 외형에 이동, 피격 2종, 사망, 공격 3종을 제작했다. Unity Generic FBX에 30fps 클립 7개를 임포트하고 이동 루프와 공격 접촉 자세를 확인했다. [모델·시안](../work-status/giant-snail.md) · [애니메이션과 검수 화면](../work-status/giant-snail.md#애니메이션)

**RiverBasin4km 시작 땅굴과 석조 미궁.** 시작 동굴을 숲 가장자리로 옮기고, 지형과 연결되는 땅굴 입구와 굴곡진 내부 암반으로 재작업했다. 기존 석조 문루는 별도 초지에 확장한 미궁에 썼다. 두 장소를 RiverBasin4km 씬에서 편집할 수 있다. [배치와 검증](../work-status/river-basin-starter-cave.md#시작-땅굴과-북동쪽-석조-미궁)

시작 땅굴의 입구와 실내 벽을 불규칙한 석회암 절리로 다시 제작했다. 승인된 천장을 기준으로 입구와 첫 벽의 접합을 맞추고, 철창 앞의 반복된 수평 돌출을 줄였다. [같은 구도 전후와 검증](../work-status/river-basin-starter-cave.md#입구와-실내-양쪽-벽-재작업)

중세 석조 감옥 프리팹을 추가했다. 성인 NPC 크기의 캡슐로 닫힌 철문의 차단과 열린 문의 통행을 확인했다. [배치 방법과 Unity 화면](../work-status/watch-prison.md)

RiverBasin4km 중앙 성채의 03번 장터와 04번 공방 사이에 진입 가능한 잡화상점·무기상점·대장간을 저장했다. 저장 씬의 도로↔접수 왕복 21구간과 상점 사이 9구간이 연결됐다. 실제 TPS 왕복·가림 전환과 하루 거래는 사용자 테스트 대기다. [배치·프리팹·눈높이 화면](../work-status/citadel-shops.md)

건물을 신축·증축할 때는 길드 작업에서 확인한 [건물 제작과 근접 검수](../../.claude/skills/uplayground-environment-assets/references/buildings.md)를 따른다. [길드의 전후 화면과 월드 배치 기록](../work-status/citadel-guild-hall.md)

**RiverBasin4km 원경 식생 전환.** 숲 수목의 표시 한계를 420m로 늘리고 침엽수의 저해상도 메시 전환을 앞당겼다. 숲과 시작 초원의 주요 풀은 지형 표시 경계 전에 서서히 작아진다. 저장값을 확인했고 TPS 화면과 프레임 시간은 사용자 테스트 대기다. [변경 범위와 확인 경로](../work-status/river-basin-world.md#4km-원경-식생-전환)

**RiverBasin4km 활공 시 능선 수관 떨림.** 저해상도 침엽수 잎 재질 3개의 알파 컷오프를 0.17로 내려 원경 수관을 보정했다. Unity 고정 카메라 2곳에서 저장본의 전후 화면을 확인했다. 연속 활공은 사용자 테스트 대기다. [전후 화면과 재현 조건](../work-status/river-basin-world.md#활공-시-능선-수관-떨림)

2층 모험가 길드를 RiverBasin4km 중성 남서쪽 02번 부지에 배치하고 기존 접수원을 1층 카운터 뒤로 옮겼다. 저장 씬에서 순환로·현관·2층 집무실의 경로를 확인했다. [월드 위치와 사진](../work-status/citadel-guild-hall.md#성채-배치도-02번-월드-배치) · [층별 제작 기록](../work-status/citadel-guild-hall.md#길드마스터-집무실-증축)

중앙 성채 배치도 02번 모험가 길드의 현관·지붕·접수대·재질을 재작업했다. Unity에서 눈높이 현판과 실내 근접 화면, 정문과 양측 통로 13구간을 확인했다. 실제 월드의 동시 교행·미술·렌더링 비용은 확인 대기다. [건물·화면·검증 기록](../work-status/citadel-guild-hall.md)

River Basin 4km의 구조된 릴리는 엎드려 있다가 플레이어가 살피면 손으로 땅을 짚고 몸을 일으켜 말을 건넨다. [기절·회복 자세](../work-status/evidence/mimic/Mimic_Lili_Recover_Unity.png) · [월드 위치와 확인 방법](../work-status/mimic.md#river-basin-4km-첫-동료-배치) · [양손 확대 영상](../work-status/evidence/mimic/Mimic_Lili_Rescue_Hands_30fps.mp4) · [전신 영상](../work-status/evidence/mimic/Mimic_Lili_Rescue_30fps.mp4)

**중앙 성채 건물 근접 보정.** 마구간 물통·칸막이 가로대, 창고 등 생활 시설의 처마 받침, 염색집 선반·차양, 성문 앞 경사 울타리를 수정했다. [Unity 근접 화면과 검증](../work-status/river-basin-world.md#마구간-접지와-처마울타리-보정)

세탁장 기둥과 수조를 분리하고 수면 반사를 줄였다. 창고의 파란 지붕 아래는 동서 양쪽에서 벽체가 이어지는지 확인했다. [세탁장·창고 비교 화면](../work-status/river-basin-world.md#세탁장-수조와-창고-처마)

**RiverBasin4km 중앙 성채 생활 시설.** 감옥·병영 등 건물 11종을 제작해 저장 씬에 배치했다. 임시 NavMesh에서 11곳 모두 경사로와 출입구가 연결됐고, 감옥의 경비·수용 마당 접근과 감방 3곳의 차단을 확인했다. 실제 수감자 NPC 배치와 TPS 미술 검수는 대기 중이다. [배치도](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md#개편-시안) · [좌표·화면·검증](../work-status/river-basin-world.md#중앙-성채-생활-시설-월드-배치)

**보물상자 미믹.** ImageGen 시안과 아틀라스를 바탕으로 Blender MCP에서 모델·리그·클립 7종을 제작했다. Blender 재임포트와 Unity Generic 모델 로드를 확인했다. [원본·자세·검증](../work-status/mimic.md)

**RiverBasin4km 꺼진 피난등 설계.** B 구역 물높이 기둥 서쪽에서 시작해 북쪽 턱으로 오르는 위치를 실측했다. HTML 설계서에 배치 지도와 갈림길의 ImageGen 시안을 내장했다. 블록아웃과 실제 플레이는 미수행이다. [HTML 설계서](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SHELTER_LANTERN_DESIGN.html) · [실측과 다음 검증](../work-status/river-basin-puzzle.md#꺼진-피난등-배치-실측) · [조사와 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_PUZZLE_DESIGN.md#7-공식-사례와-다음-퍼즐-설계)

**RiverBasin4km 빈 공간 퍼즐 · B 구역 구현 및 석조 아트 반영, 사용자 테스트 대기.** 중앙 남부 하천 평원의 세 물돌, 수위 기록, 기둥 새김 자리와 피난 표식을 풍화 석조 모델로 마감했다. Blender FBX 재임포트, Unity 적용 화면과 퍼즐 상태 검증을 기록했다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_PUZZLE_DESIGN.md) · [작업 상태](../work-status/river-basin-puzzle.md) · [기둥 적용 화면](../work-status/river-basin-puzzle-evidence/waterkeeper-unity-pillar.png) · [제안 위치 지도](../work-status/river-basin-puzzle-evidence/puzzle-map-overview.svg) · [후보 B 상세](../work-status/river-basin-puzzle-evidence/puzzle-map-zone-b.svg)

**RiverBasin4km B3 C1 폭포와 수영로.** 현수교 아래 소와 합류부 쪽 상류를 넓히고 깊게 팠다. C1 낙차는 6.2m이며 물 뒤에 수영으로 접근하는 암반 동굴, 소에 물고기 11마리와 물풀 38군락을 배치했다. 저장본에서 수면 연결·수중 광학·동굴 충돌을 검사했다. 실제 수영과 TPS 카메라는 사용자 테스트 대기다. [작업 상태와 화면](../work-status/river-basin-world.md#b3-c1-폭포와-수영로)

**RiverBasin4km B1 석교.** 석교 전용 수면을 본류에 연결하고 양쪽 접합부의 강바닥 재질과 높이를 부분 보정했다. Unity 조감과 낮은 시점에서 확인했으며 실제 수영은 사용자 테스트 대기다. [양쪽 비교와 검증](../work-status/river-basin-world.md#b1-석교-양쪽-수면)

**RiverBasin4km 강·호수·폭포 경계.** 본류 35개 타일과 연결 수면의 렌더링을 통일하고, 실측 하상 위의 빈틈을 보정했다. 폭포 7곳은 상류와 물줄기가 겹치는 구간에서 아래 수면이 이어 보이게 했다. [변경 범위와 화면 검수](../work-status/river-basin-world.md#4km-수면-이음매)

**RiverBasin4km 수영·수중 시점.** 저장된 수영 표면 32곳에 수중 프로필과 접촉 파문을 연결했다. 수영 이음매와 잠수·재부상 화면은 사용자 테스트 대기다. [적용 범위와 검증](../work-status/river-basin-world.md#4km-수영과-수중-시점-검토)

**RiverBasin4km 시작의 마을 호숫가 능선.** 마을 뒤쪽 절벽을 섬이 있는 호수까지 연장하고, 양쪽 물가와 기존 절벽 접합부의 낮은 통로를 막았다. 풀 사면과 암반의 높이와 폭을 다듬고 암석·목서 군락을 배치했다. 저장본에서 육상 통과 검사 3곳과 기존 보행 연결 8개를 확인했다. 실제 점프·회피와 TPS 미술은 사용자 테스트 대기다. [전후 화면과 작업 상태](../work-status/river-basin-world.md#시작의-마을-호숫가-능선-연결)

**RiverBasin4km 바람그늘 우물 쉼터.** 남쪽 사구의 우물과 야자 4그루를 새로 조형하고 흙집 6채, 돌담, 차양과 하역 소품, 주변 낙석을 마감했다. Unity 프리뷰에 반영했으며 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다. [전후 화면과 작업 상태](../work-status/river-basin-desert-well-art.md)

**RiverBasin4km 짐꾼 그늘터와 사막길 표식.** 사암 단애 앞의 낮은 돌담, 천 차양, 흙집, 하역 소품과 낙석을 다듬고 옛 수로 주변의 길 표식 15개를 석재 이정표로 바꿨다. 프리뷰 씬에 저장했으며 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다. [전후 화면과 작업 상태](../work-status/river-basin-desert-props.md)

**RiverBasin4km 건물 표면 날씨.** 중앙 성채의 기와는 비에 젖고, 설산 지붕에는 눈이, 사막 외장에는 모래가 쌓인다. Windows 빌드에서 두 성채의 지붕이 분홍색으로 표시돼 공용 셰이더가 보조 패스를 직접 컴파일하고 URP Lit으로 대체할 수 있게 수정했다. 새 Player 화면과 GPU 비용은 사용자 테스트 대기다. [적용 범위와 확인 절차](../work-status/river-basin-world.md#4km-건물-표면-날씨)

**RiverBasin4km 지역별 날씨.** 같은 시간표의 강수가 설산에서는 눈, 사막에서는 모래바람으로 바뀐다. 천둥은 비가 이어지는 동안에만 들린다. 저장 씬의 날씨 연결과 지역 경계를 확인했다. 실제 화면과 소리는 사용자 테스트 대기다. [적용 상태와 확인 경로](../work-status/river-basin-world.md#4km-지역별-날씨)

**RiverBasin4km 빗줄기.** 비 재질의 밝기 기반 투명도를 활성화했다. Unity 고정 비교에서 빗줄기를 감싸던 어두운 사각 테두리가 사라졌다. 실제 이동 중 시야는 사용자 테스트 대기다. [원인과 검증](../work-status/river-basin-world.md#4km-빗줄기-사각-테두리)

**RiverBasin4km 사막 모랫길과 탐험 거점.** 네 노면의 사막 구간을 모래에 묻히는 표현으로 바꿨다. 북쪽 망루 취락, 작은 암벽의 짐꾼 그늘터, 긴 단애의 옛 채석 흔적, 남쪽 사구의 우물 쉼터를 프리뷰에 저장했다. 새 길 다섯 곳의 보행 표본 9,870개에서 구멍과 장애물 겹침이 없었다. 실제 TPS 이동·카메라와 미술 인수는 사용자 테스트 대기다. [전후 화면과 확인 경로](../work-status/river-basin-desert-discovery.md)

**RiverBasin4km R3 초지와 사막 연결 본선.** 기존 접속점을 유지하면서 1.74km의 선형을 다듬고 초지와 모래 언덕에 접지한 새 노면과 노견을 저장했다. 저장본의 지면·통행 표본 45,305곳을 확인했고 실제 TPS 카메라로 사막 오르막을 촬영했다. 전체 수동 왕복은 사용자 테스트 대기다. [전후 화면·조사·검증](../work-status/river-basin-world.md#r3-초지와-사막-연결-본선)

**RiverBasin4km 중앙 성채 도로와 가판대 배치.** 내성 동쪽 포석을 북동 문루까지 잇고 중성·외성 순환로의 합류부와 노견을 다듬었다. 가판대 22곳과 농막 9곳의 열린 면, 건물 문 앞 여유, 경사 기단을 정비했다. 저장본의 진입부·노견 검사와 임시 NavMesh 검사가 통과했다. 실제 TPS와 미술 인수는 사용자 테스트 대기다. [씬·전후 화면·확인 경로](../work-status/river-basin-world.md#중앙-성채-도로와-가판대-배치)

**RiverBasin4km 전망실 지도대 재제작.** Astra와 Blender MCP로 목재 몰딩, 황동 장석, 방위반, 지형 부조를 모델링하고 ImageGen 종이결을 실제 지도에 합성했다. 중앙 성채 최상층의 기존 자리에 적용했다. [Unity 적용 화면과 원본](../work-status/river-basin-lookout-map.md)

**RiverBasin4km 중앙 성채 실내 카메라.** 본채와 성채 실내 건물의 벽이 카메라를 막도록 이름 규칙을 수정했다. 저장본에서 상층 벽 방향 12곳의 차단과 남북 출입구의 통과 여유를 확인했다. 실제 TPS 조작은 사용자 테스트 대기다. [원인과 재검증 절차](../work-status/river-basin-world.md#중앙-성채-실내-카메라-벽-관통)

**RiverBasin4km 본채 상층 천장과 전망실.** 계단실 벽 위로 하늘이 보이던 틈을 막았다. 상층을 경비실·기록실·전망실로 꾸몄고, 최상층에 남향 전망창과 실제 River Basin 지도대, 보상 상자를 놓았다. 저장본에서 천장 둘레 264/264와 보행 표본 4,692개를 확인했다. 실제 TPS와 보상 획득은 사용자 테스트 대기다. [전후 화면과 검사](../work-status/river-basin-world.md#중앙-본채-상층-천장과-전망실)

**RiverBasin4km 본채 북문과 최상층 개방.** 외부 북쪽 계단에서 북문으로 들어갈 수 있게 하고, 기존 회랑에서 최상층까지 세 계단을 연결했다. 의전 단상·의자·등불을 재제작해 ImageGen 직물과 자단을 적용했다. Unity 저장본 보행 표본 3,252개와 실내 지붕 5곳을 확인했다. 실제 TPS 조작은 사용자 테스트 대기다. [작업 상태와 검증](../work-status/river-basin-world.md#중앙-본채-북문과-최상층-개방)

**RiverBasin4km 중앙 본채 재건축.** 기와지붕 네 겹과 열린 남문, 등불을 단 실내 전각, 내부 계단으로 잇는 상층 회랑을 새로 모델링해 프리뷰에 저장했다. Unity Editor에서 정문·전각·계단·회랑의 보행 표본 1,360개를 검사했다. 실제 TPS 조작은 사용자 테스트 대기다. [건축 원본·Unity 화면·검증](../work-status/river-basin-world.md#중앙-본채-재건축과-실내-개방)

**RiverBasin4km 중앙 성채 삼중 성곽 건축 재제작.** 외성 30채는 낮은 처마와 목재 덧창, 중성 24채는 높은 청록 기와와 장식 처마받침, 내성 12채는 겹지붕과 금빛 마감으로 구분했다. 프리뷰 저장본에서 건물 지붕 충돌 62/62와 정자 2/2를 확인했다. 실제 TPS와 미술 인수는 사용자 테스트 대기다. [Unity 전후 화면·Blender 원본·검사 결과](../work-status/river-basin-world.md#중앙-성채-삼중-성곽-건축-재제작)

**RiverBasin4km 중앙 성채 실내와 외성 농막.** 건물 63채의 실내 여유를 보강하고 농막 9개를 교체했다. 연립 공방의 큰 판재형 진열장을 열린 선반으로 바꿨으며, 농막 내부 소품을 벽 쪽으로 모았다. [전후 화면과 검증](../work-status/river-basin-world.md#중앙-성채-실내-확장과-외성-농막)

**RiverBasin4km 중앙 성채 건물과 가판대 변형.** 13종을 사용해 건물 62채와 가판대 34개를 교체했다. 저장본에서 통행 표본 14,694/14,694, 천장 충돌 62/62를 확인했다. 실제 TPS 조작과 미술은 사용자 테스트 대기다. [전후 화면과 확인 절차](../work-status/river-basin-world.md#중앙-성채-건물과-장터-가판대-변형)

**RiverBasin4km 외성 기와집 실내 탐색.** 참고 이미지의 `House_Tile_D` 한 채에 양쪽 출입구, 작업방, 측면 마루를 제작해 씬에 반영했다. Unity Editor 통행 캡슐 909/909와 천장 충돌을 확인했다. TPS 조작·카메라·미술은 사용자 테스트 대기다. [전후 화면과 검증](../work-status/river-basin-world.md#외성-기와집-실내-탐색)

**RiverBasin4km 전체 지도 재촬영.** 11월 29일 저장된 프리뷰를 정북 기준 4096×4096으로 다시 찍고 남부 호수 주변과 서쪽 숲의 변화를 확인했다. 기존 전체 지도 연결과 좌표 규격을 확인했고, 게임 화면은 `RB-MAP05` 사용자 테스트 대기다. [지도와 작업 상태](../work-status/river-basin-world.md#4km-미니맵-재촬영과-ctrl-이동)

**RiverBasin4km 설산 서쪽 골목.** 사용자 요청으로 기본 씬의 옛 폐성 벽과 잔해를 제거하고 오르막과 돌 표식을 유지했다. [저장본 확인과 화면](../work-status/snow-fortress.md#서쪽-골목-옛-폐성-제거)

**RiverBasin4km 채석장 갱도 카메라.** 천장 충돌 규칙을 적용한 뒤에도 외부가 보인다는 제보를 받아 A·B·C 입구와 중앙 미로의 연결부, 입구 경사로의 천장 이음을 보수했다. Unity에서 접속부 상단 3곳의 차폐와 보행 개구부를 확인했다. 실제 TPS 화면은 `QCAM-01` 사용자 테스트 대기다. [작업 상태와 재현 절차](../work-status/river-basin-world.md#채석장-갱도-카메라-관통과-디더링)

**RiverBasin4km 설산 본성 실내.** 중앙 홀의 깃발을 MagicaCloth2로 연결하고 책장·등화대·양쪽 계단을 보강했다. Editor Play에서 깃발 6개의 윗단 고정과 아랫단 움직임, 계단 64개 지지면과 임시 NavMesh 4경로를 확인했다. 실제 조작과 천 움직임의 미술 확인은 사용자 테스트 대기다. [실내 화면과 작업 상태](../work-status/snow-fortress.md#본성-실내-소품과-깃발)

**RiverBasin4km 설산 본성 상층 의자.** 목재 프레임과 눈꽃 문장의 의전 의자로 교체했다. 저장본에서 의자 앞과 상층으로 이어지는 동선을 확인했다. [의자 화면과 검증](../work-status/snow-fortress.md#상층-의전-의자)

**RiverBasin4km 설산 성채 적설과 본성 확대.** 기본 씬의 주거·장터·성벽에서 셰이더로 적설을 표시한다. 본성을 폭 약 68m, 높이 약 53m로 확대하고 석재 줄눈과 버트레스를 보강했다. 저장본에서 적설 메시 0개, 셰이더 오류 0개, 임시 NavMesh 4경로 연결을 확인했다. 실제 TPS와 미술 확인은 사용자 테스트 대기다. [적용 상태와 Unity 화면](../work-status/snow-fortress.md#건축-적설과-본성-확대)

**RiverBasin4km 설산 성채 바위와 경사 장터.** 건물·성벽이나 길에 걸친 바위 21개를 옮기고 동일한 바위 44개를 비활성화했다. 장터 양쪽 가판 8개에 수평 디딤단을 만들고 표지대·화로·우물을 재배치했다. 저장본의 활성 바위 43개에서 건축 관통이 없었고, 가판 접근과 중앙 통로 표본 720개가 통과했다. 실제 TPS와 미술 확인은 사용자 테스트 대기다. [수정 전후와 Unity 검사](../work-status/snow-fortress.md#바위-관통과-경사-장터-보정)

**RiverBasin4km 건축 배치 겹침 수정.** 64개 지형 타일의 건축 배치 689개를 조사해 중앙 성채·항구·사막 R4·설산의 건축물과 차양 12개를 옮겼다. 설산 본성 창과 탑을 관통한 옛 성벽과 석축을 정리하고 문턱을 다시 이었다. Unity 저장본에서 확인된 비의도 교차 0건, 보행 지지면과 캡슐 여유 924/924, 본성 임시 NavMesh 4/4를 확인했다. 실제 TPS 플레이와 미술 확인은 사용자 테스트 대기다. [전후 화면과 검증](../work-status/river-basin-world.md#건축-배치-전수-조사)

**RiverBasin4km 설산 성채 기본 씬 연결.** 기본 씬에 성채 도시와 실내 본성을 한 번 배치하고 본성 부지 지형을 연결했다. Unity에서 단독 재개방해 도시·본성 각 1개와 임시 NavMesh 4개 경로를 확인했다. [기본 씬 연결 및 검증](../work-status/snow-fortress.md#기본-riverbasin4km-씬-연결)

**RiverBasin4km 설산 내성 본성과 실내 탐색.** 문루 양쪽을 망루와 잇고, 약 53 × 39m 본성 안에 중앙 홀·두 방·상층 갤러리를 구성했다. 검토용 씬에서 임시 NavMesh 4경로와 실내 천장 충돌을 확인했다. 실제 TPS 입력과 미술 인수는 사용자 테스트 대기다. [문루](../work-status/snow-fortress-citadel-evidence/gate-final.jpg) · [중앙 홀](../work-status/snow-fortress-citadel-evidence/hall-final.jpg) · [작업 상태](../work-status/snow-fortress.md#내성-본성과-실내-탐색)

**RiverBasin4km 사암골과 옛 취수장.** 사용자 조감에서 초도 배치를 블록아웃 수준으로 판정했다. 반복 둔덕을 걷고 해안에서 취수장 뒤로 이어지는 사암 단애, 시장 옆 낮은 암벽, 붕괴한 수문 제방을 프리뷰에 저장했다. 최종 Editor에서 보행 캡슐 겹침 0/1,233, 임시 NavMesh 8/8, R4/R5 지반과 타일 경계 높이 변화 0m를 확인했다. 실제 TPS와 최종 미술 인수는 사용자 테스트 대기다. [같은 구도의 조감 전후](../work-status/river-basin-desert-waterworks.md#사암-단애-재작업) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_DESERT_SETTLEMENT_EXPANSION_DESIGN.md#사구-너머의-옛-취수장)

**RiverBasin4km 동부 사막 정착지 확장.** 프리뷰에서 네 구역의 지형 경사와 수위를 실측하고 기존 시장·포구·R5 망루·사구 발치를 기준으로 후보지를 좁혔다. 중심 교역 마을 블록아웃을 진행 중이다. [인계 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_DESERT_SETTLEMENT_EXPANSION_DESIGN.md) · [부지 실측](../work-status/river-basin-world.md#동부-사막-정착지-확장-설계)

**RiverBasin4km 사막 우물 교역소 재구성.** 고립 암봉의 조감을 지적받아 연결된 사암 절벽과 사면, 높은 주거단, 계단과 천막 장터로 교체했다. Editor에서 교역소 경로 다섯 곳을 확인했다. 미술 인수와 실제 TPS 확인은 사용자 테스트 대기다. [조감](../work-status/river-basin-desert-market-composition/aerial.jpg) · [작업 상태](../work-status/river-basin-world.md#동부-사막-우물-교역소-재구성)

**RiverBasin4km 동부 사막 실게임 아트 마감.** 평지붕 사암 주택·포구·작물과 관개, 우물 교역소의 사암 단애, 망루와 외해 전망 마당을 프리뷰에 저장했다. 동쪽 사구의 바람 방향을 조형했다. Editor에서 보행 캡슐 겹침 0/3,130과 NavMesh 경로 7/7을 확인했다. 독립 아트 검수는 프리뷰 화면 조건부 통과이며, 실제 입력과 사용자 미술 인수는 대기다. [Unity 조감](../work-status/river-basin-desert-finish-evidence/overview.jpg) · [작업 상태와 확인 경로](../work-status/river-basin-world.md#동부-사막-실게임-아트-마감)

**RiverBasin4km 동부 사막 환경 배치.** 동쪽 호숫가 정착지와 우물 교역소를 꾸미고, R5에서 바위를 돌아 전망대로 이어지는 208m 샛길과 사구 여섯 곳을 프리뷰에 저장했다. Editor에서 샛길 보행 캡슐 1,065개가 통과했다. 실제 TPS 주행과 미술 인수는 사용자 테스트 대기다. [Unity 조감](../work-status/river-basin-desert-coast-evidence/overview.jpg) · [작업 상태와 검증](../work-status/river-basin-world.md#동부-사막-환경-배치)

**RiverBasin4km 설산 성채 도시.** 약 187 × 207m의 성곽 안에 시가지 건물 56동을 배치하고 남문·시장·양쪽 골목·고딕 내성을 연결했다. Editor의 중앙 보행 표본 276개와 임시 NavMesh 4경로를 확인했다. 실제 입력 주행과 미술 인수는 사용자 테스트 대기다. [Unity 조감](../work-status/snow-fortress-city-evidence/overview.jpg) · [시장](../work-status/snow-fortress-city-evidence/market.jpg) · [작업 상태와 검증](../work-status/snow-fortress.md)

**RiverBasin4km 상선 근거리 외관 개선.** 상선 두 척에 곡면 판재·선미 방향타·선실 창틀·돛 봉제선을 저작하고 씬과 항구 프리팹에 저장했다. 기존 접안·충돌과 보행 회귀 3,186개를 확인했다. 실제 플레이 성능과 LOD 체감은 확인 대기다. [Unity 근접](../work-status/river-basin-harbor-evidence/r4-final-deck.jpg) · [작업 상태와 근거](../work-status/river-basin-world.md#상선-근거리-외관-개선)

**RiverBasin4km 지형 색 경계 보정.** 산정호와 세계수 숲, 성마을, 항구, 채석장에 연결된 지형 10장의 도색을 복원했다. Unity의 같은 구도에서 숲과 채석장의 긴 직선 이음이 사라진 것을 확인했다. 실제 플레이 미술 확인은 사용자 테스트 대기다. [숲 조감 전후](../work-status/river-basin-terrain-seam-evidence/forest-overview.jpg) · [작업 상태와 검증](../work-status/river-basin-world.md#지형-색-경계-보정)

**RiverBasin4km 방파제·중앙 부두·등대 개선.** 보행로 사석을 바깥으로 옮기고 꺾임의 빈 모서리를 이었다. 부두 접속부의 상판을 기존 목재와 맞추고 등대를 곡면 석조와 유리 등실로 제작했다. 보행 1,113표본과 방파제 NavMesh 2경로를 확인하고 프리뷰에 저장했다. [Unity 방파제](../work-status/river-basin-harbor-evidence/r3-after-coast.jpg) · [작업 상태와 검증](../work-status/river-basin-world.md#방파제중앙-부두등대-개선)

**R1 세계수 계곡 횡단.** 광장 뿌리에서 갈라지는 두 가지길과 맞은편 수문, 귀환 다리를 RiverBasin4km 프리뷰에 저장했다. 사용자 미술 의견을 반영해 수문 기단을 암벽과 작은 돌마루로 재작업했다. Editor 보행 표본 1,167개에서 지지면 누락과 보행 캡슐 겹침이 각각 0건이다. 실제 조작·저장 복원·미술 인수는 사용자 테스트 대기다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_TREE_CROSSING.md) · [기단 재작업과 검증 화면](../work-status/river-basin-world-tree-crossing.md#수문-기단-재작업)

**R1 나무 사이 회랑.** 차양 마루·높은 회관·염색 작업장을 놓고 북쪽 전망대와 중앙 회관을 수관 순환로로 연결했다. 수문 계단참에는 나무뿌리 지지대를 적용했다. 굽이에서 벌어진 널판과 난간을 잇고 시각 바닥 4,355표본을 검사했다. 수관 보행 1,161표본의 지지면 누락과 보행 캡슐 간섭은 각각 0건이다. 실제 TPS와 미술 인수는 사용자 확인 대기다. [작업 상태와 Unity 화면](../work-status/river-basin-world-tree-crossing.md#나무-사이-회랑과-석단-지지대)

**R1 엘프 마을 생활 시설.** 촌장의 집, 의뢰소, 아이템샵, 대장간, 주민 집을 실내 가구와 함께 RiverBasin4km 프리뷰에 저장했다. Edit Mode에서 건물 진입 492표본과 기존 회랑 1,161표본의 지지면과 보행 캡슐을 검사했다. 실제 TPS 통행과 미술 인수는 사용자 확인 대기다. [건물별 Unity 화면과 검증](../work-status/river-basin-world-tree-crossing.md#엘프-마을-생활-시설)

**R1 세계수 원경.** 높이 약 91m의 초록 수관이 동남쪽 약 330m 거리에서 뒤편 능선 위로 드러난다. 지상·상부 회랑 1,572개 표본에서 세계수에 막힌 곳은 없었다. [같은 시점 변경 전](../work-status/river-basin-world-tree-evidence/landmark-before.jpg) · [변경 후](../work-status/river-basin-world-tree-evidence/landmark-after.jpg) · [작업 상태](../work-status/river-basin-world.md#세계수-원경-실루엣)

**RiverBasin4km 산정호와 세계수 마을.** 호수를 43m 높이고 약 39m의 폭포와 엘프 마을 진입 목교를 프리뷰에 저장했다. Blender 세계수를 광장 중심에 심고 네 갈래 길을 이었다. Editor 하천·목교·NavMesh 표본 검사를 통과했고 TPS 플레이·미술 확인은 사용자 테스트 대기다. [Unity 조감](../work-status/river-basin-world-tree-evidence/overview.jpg) · [폭포와 마을 근거 및 작업 상태](../work-status/river-basin-world.md#산정호와-세계수-마을-구현)

**라온 레퍼런스 톤 시안 R.** 실제 모델에는 반영하지 않은 lilToon 복제 시안이다. 복숭아빛 피부 그늘과 명암 경계 띠, 숯빛 머리와 남색 그늘, 노을 윤곽·역광을 적용했다. 대화 리그는 lilToon의 채널별 상한 때문에 키라이트와 환경광의 합을 1 아래로 둬야 피부색이 하얗게 뜨지 않는다. 사용자 미술 판정 대기. [대화 클로즈업](../work-status/raon-toon-reflook-dialogue.png) · [플레이 조건](../work-status/raon-toon-reflook-play.png) · [작업 상태](../work-status/character-toon.md#레퍼런스-톤-시안-r)

**라온 얼굴 입체감 시안 F.** R에서 얼굴만 바꾼 복제 시안이다.
- 원본 얼굴 재질은 두 번째 그늘색이 거의 흰색이라, 깊은 그늘을 다시 밝혀 얼굴이 평평해 보인다. 이 그늘을 끄고 그림자 경계를 0.5로 올리면 얼굴 옆선과 턱의 입체감이 생긴다.
- 코 그늘은 노멀 보간으로 일부 생기지만 모양이 고르지 않다. 깔끔하게 하려면 SDF 얼굴 그림자가 필요하다.
- lilToon은 뒤쪽 점광원을 메인 빛 방향에 섞으므로, 대화 장면 윤곽광을 얼굴 가까이 두면 얼굴 그늘이 뒤집힌다.

**사용자 판정: "재질 + 코·턱 노멀" 조합이 가장 좋다(아래 SDF 시안보다 선호). 실제 모델에는 미반영.**
- 대화 조명의 머리 뒤 점광원 아래에서는 얼굴 재질에 정면 빛 방향 보정(`_LightDirectionOverride` (0, 0.5, 2, 1))이 필요하다.
- 낮 플레이에서는 이 보정이 입체감을 줄인다. 대화 중에만 켜야 한다.

[비교](../work-status/raon-toon-facevolume.png) · [대화](../work-status/raon-toon-facevolume-dialogue.png) · [플레이](../work-status/raon-toon-facevolume-play.png) · [작업 상태](../work-status/character-toon.md#얼굴-입체감-시안-f)

**라온 SDF 얼굴 그림자 시안.** F의 얼굴 재질에 lilToon SDF 그림자(`_ShadowMaskType` 2)를 켠 복제 시안이다.
- Codex CLI가 원본 얼굴 메시에서 SDF 텍스처를 계산해 구웠다.
- 피부만 SDF를 쓰면 눈 흰자·속눈썹 겹이 노멀 음영으로 남아, 그늘 속에 밝은 사각형이 생긴다. 사용자는 이것을 "버그처럼 보임"으로 판정했다. 정면 기준 그늘 지도 하나를 피부·눈·투명 겹 세 재질에 함께 써야 한다.
- 작은 코 그림자 섬은 화면에서 분홍 조각으로 보여 뺐다.
- 빛의 좌우 각도에 따라 그늘 경계가 옆선에서 얼굴 안쪽으로 한 줄로 들어온다. 정확히 90° 옆이나 뒤에서 오는 빛에서는 얼굴 앞면 전체가 그늘이 된다.

사용자 판정: 채택하지 않음(F의 재질 + 코·턱 노멀을 선호). 참고용 에셋으로 보존한다.
- 대화 조건: 뒤쪽 윤곽광이 있으면 얼굴 전체가 한 번에 그늘이 된다.
- 낮 플레이: 거의 평평하게 밝아 F보다 못했다.

[비교](../work-status/raon-toon-facesdf.png) · [대화](../work-status/raon-toon-facesdf-dialogue.png) · [플레이](../work-status/raon-toon-facesdf-play.png) · [작업 상태](../work-status/character-toon.md#sdf-얼굴-그림자-시안)

**라온 lilToon 조정 A′.** 원본 A의 복제 재질에서 밝기 하한, 림, 역광만 올렸다. 밤(횃불 없음) 화면의 52%가 바뀌어 얼굴과 옷깃이 읽히고, 노을 역광에서는 어깨에 윤곽이 생긴다. 그림자의 환경광 반영은 민감도 시험에서 효과가 없었다. 후방 TPS의 검은 등판은 재질값으로 개선되지 않았다. 사용자 미술 판정 대기. [A·A′ 비교](../work-status/raon-toon-aprime.png) · [레버 민감도](../work-status/raon-toon-lever-sweep.png) · [작업 상태](../work-status/character-toon.md#원본-a의-liltoon-값-조정-a)

**라온은 원본 A를 유지한다.** G까지 본 사용자가 기존 lilToon을 가장 선호했다. H는 A의 겉옷에만 원본 마스크 기반 환경 반사를 켠 비교용 재질이다. [정면·후면 A/H](../work-status/raon-toon-original-trim.png) · [판정 기록](../work-status/character-toon.md)

**RiverBasin4km 항구 건축과 주변 환경 개선.** Blender 건물 6종으로 기존 외관 37동을 교체하고 시장·어망 건조·하역·텃밭 33곳을 배치했다. 돌계단과 낮은 담, 해안 식생을 추가해 프리뷰에 저장했다. 보행 3,186표본, 지붕 충돌·LOD 37동, NavMesh 3개 경로와 카메라 규칙 검사 8개를 확인했다. 플레이·미술 인수가 남아 있다. [Unity 조감](../work-status/river-basin-harbor-evidence/r2-overview.jpg) · [작업 상태와 근거](../work-status/river-basin-world.md#항구-건축과-주변-환경-개선)

**라온 월드 비교 G.** 의상 직조·테두리·등판 자수, 홍채와 앞머리 그림자를 저작하고 실제 RiverBasin4km 지형에서 연속 베기 자세를 촬영했다. 근접 디더와 피격색 관련 EditMode 검사 12개 통과. 실게임 플레이와 사용자 미술 인수 대기. [전투 거리](../work-status/raon-toon-fabric-world.jpg) · [표정](../work-status/raon-toon-iris.png) · [동작 영상](../work-status/raon-toon-fabric-motion.mp4) · [작업 상태](../work-status/character-toon.md)

**라온 얼굴·표면 F 비교.** 라온 UV의 볼·턱·입술 채색과 원본 모발 방향·의상 노멀·광택 지도를 적용했다. 얼굴 확대와 후방 비교에서 의상 차이는 제한적이며 미술 채택 대기다. [A·E·F 비교](../work-status/raon-toon-surface.png) · [광원별 E·F 비교](../work-status/raon-toon-surface-lighting.png) · [작업 상태](../work-status/character-toon.md)

**라온 외형 재조정.** D의 미술 채택을 보류하고 E에서 얼굴의 따뜻한 그늘과 옷의 보랏빛을 복원했다. 평상시 재질 디더는 꺼져 있다. E에서 보류한 근접 페이드는 G 작업에서 연결했다. [A·D·E 무손실 비교](../work-status/raon-toon-painted.png) · [확인 결과](../work-status/character-toon.md)

**캐릭터 툰 셰이더.** 라온 D에 방향성 림과 금속 반사를 적용했다. RTX 3060 Ti Editor의 4명 비교에서 카메라 GPU 중앙값은 기존 lilToon 5.510ms, 신규 C 0.662ms, D 1.018ms였다. 실전 전투와 사용자 미술 인수 대기. [대기 자세 비교](../work-status/raon-toon-rim-metal.jpg) · [카타나 확대](../work-status/raon-toon-metal.jpg) · [설계](../../Assets/docs/design/world-art/CHARACTER_TOON.md) · [측정 조건과 결과](../work-status/character-toon.md)

**RiverBasin4km 채석장·지하 미로.** 판석과 암석층을 작업 단구와 인접 사면에 넓히고 입구 화로에 불꽃과 불빛을 연결했다. 넓힌 아치에서 묘실까지 보행로를 잇고 순환로 두 개와 미굴착 접속부 세 곳을 뒀다. Editor 보행 캡슐 표본 2,022개와 카메라 규칙 테스트 8개를 통과했다. TPS 플레이와 미술 확인은 사용자 테스트 대기다. [시안](../work-status/river-basin-world.md#채석장과-지하-미로-시안) · [구현·캡처·검증](../work-status/river-basin-world.md#채석장과-지하-미로-구현)

**RiverBasin4km 북동 문루.** 성마을에서 설산길로 나가는 성벽 사이에 기와 문루를 설치했다. 양쪽 성벽 접점, 폭 3.60m의 통행 표본 1,022개와 상향 천장 충돌을 Unity Editor에서 확인했다. [전후 4구도](../work-status/river-basin-keep-north-gate-evidence/index.html) · [작업 상태](../work-status/river-basin-world.md#북동-문루)

**RiverBasin4km 성문 안 성마을 재구성.** 외곽 성벽으로 성문과 마을 경계를 연결하고 북동쪽에 설산길 출구를 뒀다. 장터와 우물에서 본채 돌계단과 민가 골목으로 갈리도록 가옥과 작업 뜰을 배치했다. Unity Editor에서 4개 경로의 보행 표본 2,380개와 고정 카메라 8구도를 확인했다. 사용자 미술 확인 대기다. [전후 8구도](../work-status/river-basin-keep-town-evidence/index.html) · [작업 상태](../work-status/river-basin-world.md#성문-안-성마을-재구성)

**RiverBasin4km 사면과 물가 재작업.** 성채 옹벽 뒤 둔덕, 항구 방파제와 호안 접점, 설산 폐성의 기반암과 붕괴 지표를 프리뷰에 저장했다. 호수 뜰 담을 민가 방향으로 연장하고 권역별 반복 배치와 지면을 손봤다. Unity Editor의 새 표본에서 길 11개 겹침 0/32,188, 담 이음 17/17, 연장 방파제 이음 3/3을 확인했다. 미술은 사용자 확인 대기다. [전후 37구도](../work-status/river-basin-groundwork-evidence/index.html) · [작업 상태와 미검증](../work-status/river-basin-world.md#사면과-물가-재작업)

**RiverBasin4km 길과 돌담 재정비.** 성채·호수 마을·항구에 연속된 돌담 세 줄을 세우고, 고립 소품을 사면·수관·작업 자리와 연결했다. 길 11개 구간을 넓히고 숲길과 사막·항구 길이 나무와 사면을 돌아가게 했다. Unity Editor에서 돌담 이음 15/15와 길 6,975표본의 장애물 겹침 0을 확인했다. 실제 TPS 체감과 미술 판정은 사용자 테스트 대기다. [전후 비교](../work-status/river-basin-natural-evidence/index.html) · [기준과 작업 상태](../work-status/river-basin-world.md#길과-돌담-재정비)

**RiverBasin4km 권역 공간 재작업.** 기존 17장에 대한 사용자 미술 판정을 반영해 권역별 상용 사례를 다시 조사했다. 성채·장터, 호수와 중앙 본선, 숲, 채석장과 던전, 사막, 항구, 설산 폐성의 접근 구도와 배치를 프리뷰에 반영했다. Editor에서 새 배치의 보행 캡슐 겹침 0/6,041, Editor Play에서 정오·19시 등잔 전환 4/4를 확인했다. 미술 인수와 연속 TPS 동선은 사용자 테스트 대기다. [지역별 사례와 기준](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#상용-월드-사례와-재작업-기준) · [전후 비교](../work-status/river-basin-redress-evidence/index.html) · [작업 상태](../work-status/river-basin-world.md#권역-공간-재작업)

**RiverBasin4km 성채 카메라와 중앙 본선 연결 검증.** 본채 발판·기단을 페이드되는 전각과 난간에서 분리했다. 19시 성채 22/22 지점과 낮 호수 마을–B3·E2–B1–본채 왕복 94/94 지점을 가상 패드로 통과했다. B1 서안–숲길 R1과 채석 고갯길–작업 단구를 연결했고 성채 출발로 서부 51/51, 동부 38/38 지점에 도달했다. 카메라 체감과 마커 없는 초견 길 찾기는 사용자 테스트 대기다. [성채와 연결로 작업 상태](../work-status/river-basin-world.md#중앙-본선과-성채-이후-연결-검증)

**RiverBasin4km B1 석교와 성채 조망 아트 패스.** B3 접근길에서 목서를 길 어깨로 옮기고 석교 양안의 묻힌 판석 끝을 드러냈다. 성채가 보이는 갈림길에는 회색 오르막을 가리키는 목제 화살표를 달았다. 초견 길 찾기와 미술 인수는 사용자 테스트 대기다. [좌표·전후 화면·검증](../work-status/river-basin-world.md#b1-석교와-성채-조망-아트-패스)

**RiverBasin4km B3 현수교와 E2 갈림길 아트 패스.** 동쪽 흙길과 서쪽 자갈길을 현수교 목재 발판에 잇고, E2 분기에서는 이정표와 관목을 옮겨 돌 표식과 하강 방향을 드러냈다. 마커 없는 초견 길 찾기와 미술 인수는 사용자 테스트 대기다. [좌표·전후 화면·Editor 검증](../work-status/river-basin-world.md#b3-현수교와-e2-갈림길-아트-패스)

**RiverBasin4km 호수 마을 첫 방문 아트 패스.** 프리뷰 시작점을 B1 접근부에서 호수 마을 남쪽 입구로 옮겼다. 어부집 계단과 가게 차양을 접지하고, 우물 갈림길에서 서안까지 흙길을 이었다. 목서와 관목 일부를 옮겨 물가 내리막에서 버드나무 섬이 보인다. 마커 없는 야간 초견 길 찾기와 미술 인수는 사용자 테스트 대기다. [좌표·전후 화면·Editor Play 결과](../work-status/river-basin-world.md#호수-마을-첫-방문-아트-패스)

**RiverBasin4km 호수 마을 시작 필드 재설계.** 시작점과 우물을 작업마당으로 모으고, 서안길의 어구 창고·목서 군락을 거쳐 버드나무 섬이 드러나게 했다. 배는 서안 수선터에 있다. 기존 북서 B3 출구는 별도 갈래로 이어진다. 프리뷰 저장과 Editor 배치 검사를 마쳤다. 마커 없는 초견과 야간 이동은 사용자 테스트 대기다. [설계 정본](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md) · [전후 화면과 검증](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계)

**RiverBasin4km 시작 마을 바깥 초지.** 마을 북서 출구에서 B3로 나오는 구릉 두 타일에 지표 색과 암반 변화를 넣고 풀·억새·들꽃 군락을 배치했다. 프리뷰 저장본에서 초본 33,451개, 지형 높이·수목·콜라이더 연결을 확인했다. 실제 TPS 이동과 미술은 사용자 테스트 대기다. [권역 전이 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#마을-바깥-초지와-권역-전이) · [저장본 확인과 전후 화면](../work-status/river-basin-world.md#시작-마을-바깥-초지-식생)

**RiverBasin4km 시작 마을 초지 잔디 보정.** 참고 이미지에 맞춰 북서 출구 앞의 낮은 잔디 피복과 지표 팔레트를 다시 작업했다. 밝은 연두와 그늘 녹색이 지표와 잔디에서 함께 이어진다. Unity 저장본에서 지표색 6,948칸, 초본 148,977개와 도로 완충 범위를 확인했다. 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다. [적용 범위와 전후 화면](../work-status/river-basin-world.md#시작-마을-초지-잔디-보정)

**시작 마을 초지 직립 잔디 시험.** Astra의 독립 이미지 검토와 Unity 후보 비교 후 LowPolyFantasyArena2의 `Grass_01_LOD1`을 47×46m 시험 구역에 적용했다. 기존 초본 2,644개를 바꿨으며 저장본에서 지형·충돌과 외곽 배치를 대조했다. 풀잎은 위로 섰고 참고 이미지보다 잎 면과 지면 틈이 선명하다. 실제 TPS와 성능은 사용자 테스트 대기다. [후보 비교](../work-status/river-basin-world.md#기본-잔디-메시-교체-검토) · [시험 적용과 전후 화면](../work-status/river-basin-world.md#직립-잔디-시험-구역)

**시작 마을 초지 잎 재작업.** 창처럼 보이던 직립 잎을 Astra가 제작한 짧고 가늘게 휜 잎으로 시험 구역에서 교체했다. 저장본의 시험 잔디는 3,531개이며 단색 텍스처를 저장해 지표 격자 얼룩도 수정했다. 두 방향의 고정 화면을 확인했다. 실제 TPS와 프레임 비용은 사용자 테스트 대기다. [전후 화면과 저장본 검사](../work-status/river-basin-world.md#가늘고-짧은-잎으로-시험-재작업)

**시작 마을 초지 조감의 색 띠 보정.** 흙길 양옆에 청록색 띠를 만들던 전용 지표는 기존 초지 텍스처를 재사용하고 가중치를 최대 22.7%로 낮췄다. 동일 조감의 두 구도와 저장본 범위를 확인했다. [전후 화면과 검사](../work-status/river-basin-world.md#조감에서-보이는-초지-색-띠-보정)

**시작 마을 초지 탑뷰 보정.** 플레이 제보 위치에서 기존 부채꼴 잎을 재현하고 두 타일의 잔디를 Astra가 제작한 짧은 곡엽으로 교체했다. 95,778개 피복 칸을 유지했고 같은 각도의 저장본에서 흩어진 잎 끝을 확인했다. 실제 플레이 화면과 프레임 비용은 사용자 테스트 대기다. [전후와 저장본 검사](../work-status/river-basin-world.md#플레이-탑뷰의-초지-실루엣-보정)

**시작 마을 북서 출구 초지의 지상 피복 보강.** B3 접근로 옆 한 구역에서 Astra가 곡엽의 겹침과 지표색을 맞추고 흰 들꽃 군락을 보탰다. 현행 `Terrain_4_2` 파생 지형을 저장했고, 동일한 낮은 각도의 전후 화면과 도로·수면 이격을 확인했다. 실제 TPS 이동과 프레임 비용은 사용자 테스트 대기다. [작업 상태와 전후 화면](../work-status/river-basin-world.md#북서-출구-초지의-지상-피복-보강)

**시작 마을 북서 출구 남쪽 사면.** 사용자 캡처 위치에 Astra의 층이 다른 곡엽과 작은 꽃 군락을 적용했다. 낮은 구도와 탑뷰에서 지표 노출이 줄었고, 저장본의 지형·수면·도로 이격과 북쪽 기존 보강 구역을 대조했다. 실제 TPS 이동과 프레임 비용은 사용자 테스트 대기다. [작업 상태와 전후 화면](../work-status/river-basin-world.md#북서-출구-남쪽-사면의-잔디-피복-재작업)

**RiverBasin4km 시작 골짜기 조감 보강.** 근접 풀이 보이지 않는 거리에서도 능선의 암반, 마른 초지, 강변의 지표와 수관이 구분되도록 지형 7장과 목서 11개 군락을 반영했다. 저장본 재확인과 고정 구도 비교를 수행했다. 실제 TPS 이동과 원경 수목의 성능 계측은 사용자 테스트 대기다. [조감 전후와 검증](../work-status/river-basin-world.md#시작-골짜기-조감-보강)

**RiverBasin4km 시작 골짜기 조감 보강.** 시작 마을에서 B3 방향으로 보이는 일곱 지형 타일에 능선 암반, 마른 초지, 젖은 호안의 지표를 나눴다. 반응형 목서 175그루를 11개 군락에 배치하고 원경 수관이 보이는 저장본을 확인했다. 실제 이동·벌목과 성능은 사용자 테스트 대기다. [조감 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md#시작-골짜기-조감) · [전후 화면과 저장본 검사](../work-status/river-basin-world.md#시작-골짜기-조감-보강)

**RiverBasin4km 표시한 외곽 평원.** 사용자 첨부 구도의 서쪽 수로와 성채 남쪽 강 건너 평원까지 지표 색과 호안 전이를 확장했다. 14개 지형 타일과 목서 22개 군락을 저장했고 같은 조감 및 양쪽 지상 시점에서 확인했다. 실제 이동과 성능은 사용자 테스트 대기다. [조감 전후와 검증](../work-status/river-basin-world.md#표시한-외곽-평원-식생)

**시작 마을 주변 파괴 식생.** 기존 벌목 목서 99그루에 이어 서안과 B3 방향 단구의 나무 83그루와 마을 관목 68개에 파괴를 연결했다. Editor에서 추가 대상의 피격 구성을 확인하고 대표 3종의 파괴 및 환경 저장 복원을 검사했다. 실제 기본 공격, 낙하와 재진입은 사용자 테스트 대기다. [작업 상태와 확인 절차](../work-status/river-basin-world.md#시작-마을-주변-반응형-식생)

**RiverBasin4km 호수 마을 건조대 빨래.** 설산 본성 깃발을 참고해 우물과 어구 창고의 빨래 여섯 장에 MagicaCloth2를 적용했다. Editor Play에서 윗단 고정과 아랫단 움직임을 측정했다. 실제 천 움직임의 미술 확인은 사용자 테스트 대기다. [배치와 검증](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계)

**RiverBasin4km 호수 마을 북서 돌담.** 담을 가로지른 나무를 민가 뜰 안쪽으로 옮기고 줄기 밑동을 지면에 맞췄다. 북서 출구의 보행 표본에서 옮긴 나무와 겹치지 않았다. [전후 화면과 검증](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계)

**RiverBasin4km 호수 마을 생활 소품.** Astra와 Blender MCP로 다섯 종류를 다시 만들고 ImageGen 재질을 연결해 기존 배치 여덟 곳을 교체했다. Editor Play에서 접지와 재질을 확인했다. 근접 장면의 미술 품질과 실제 통행은 사용자 확인 대기다. [작업 상태와 검증](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계)

**RiverBasin4km 호수 마을 갈림길 시설.** 북서·물가 표지판, 민가 목책, 길가 등잔과 가게 삼베 차양을 재제작했다. Editor Play에서 방향과 정오 소등·22시 점등을 확인했다. 기본 TPS의 미술과 통행은 사용자 확인 대기다. [작업 상태와 검증](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계)

**RiverBasin4km 본채 계단과 상단 마당.** 계단 정상의 중앙 난간 세 칸을 열고 문등과 동쪽 벽면 소품을 배치했다. 낮 Editor Play 왕복 11/11 지점 통과, 19시 입구와 장터·남서 문루 귀환 구도를 확인했다. 문등은 본채와 함께 페이드된다. 계단 가까이에서 카메라가 당겨지고 석재가 흐려지는 체감은 사용자 테스트 대기다. [배치·왕복·가림 화면](../work-status/river-basin-world.md#중앙-성채-본채-계단과-상단-마당)

**RiverBasin4km 중앙 성채 첫 방문.** 남서 문루 너머 오른쪽에 가판대·등잔·짐을 모으고, 왼쪽 본채 계단 발치까지 기존 자갈 재질을 이었다. Editor Play 가상 패드로 오르막부터 첫 갈림과 문루 귀환까지 18/18 지점을 연속 통과했고 19시 고정 화면에서 등잔을 확인했다. 카메라 당김의 체감과 초견 가독성은 사용자 테스트 대기다. [구간별 화면·검증·테스트 명세](../work-status/river-basin-world.md#중앙-성채-남서-문루와-장터-첫-방문)

**RiverBasin4km 문루·부두·사막 국소 보정과 중앙 본선 연결.** 문루 모서리 틈을 닫고 부두 상면의 열린 줄눈을 맞췄다. 사막은 낮은 흙더미와 지붕 높이를 살리고 판벽과 소품을 지면에 맞췄다. 호수 마을부터 성채까지 연속 입력으로 걸은 뒤 북서 출구와 B3 양쪽의 끊긴 길을 이었다. 마커 없는 야간 초견 길 찾기는 사용자 테스트 대기다. [좌표·전후 화면·검증](../work-status/river-basin-world.md#문루부두반지하-가옥과-중앙-본선-연결)

**RiverBasin4km 접근로 접지와 성채 문루.** 문루 안쪽에서 떠 보이던 붉은 문패를 보정하고, 통과 시 등잔도 문루와 함께 페이드되도록 연결했다. 호수 북서 출구·B3·B1·성채와 항구 시장·부두에 지면 마모와 소품을 더했고, 사막 흙집의 기단을 사면에 맞췄다. 최종 Editor Play에서 문루 양방향과 해질녘·야간 항구, 사막 접근 5/5를 재확인했다. 마커 없는 야간 초견 길 찾기는 사용자 테스트 대기다. [좌표·비교 화면·검증](../work-status/river-basin-world.md#접근로-접지와-성채-문루-보정)

**RiverBasin4km 국소 지형 보정.** `Terrain_3_2` 선택 화면에 표시된 동쪽 홈은 이웃 `Terrain_4_2` 안에서 확인했다. 기존 양 사면을 이어 홈을 완화했고 인접 타일 네 변의 높이차는 0m를 확인했다. [좌표·비교 화면·검사](../work-status/river-basin-world.md#terrain_3_2-선택-화면의-동쪽-홈-보정)

**RiverBasin4km 건축 근접 디테일과 시간대별 조명.** 건축 렌더러 125개에 근접 재질을 적용하고 숲 오두막·성채 상가·항구 창고에 목제 덧문을 배치했다. 기존 월드 시계에 연결한 등잔 13개와 발광면 22개의 시간 전환을 Editor Play에서 확인했다. [작업 상태와 비교 화면](../work-status/river-basin-world.md#건축-근접-디테일과-시간대별-조명)

**RiverBasin4km 1차 제작 아트 패스.** 권역 접근로 11개와 짧은 접속로 6곳에 권역별 흙·낙엽·자갈·모래·눈 재질을 적용했다. B1 원경, 성채 장터, 채석 작업장, 항구 하역장 등 주요 조망에 소품과 식생을 배치했다. 정적 보행 캡슐 8,064개에서 새 충돌이 없었고 대표 접근로 9/9와 던전 3/3을 가상 입력으로 통과했다. [작업 상태와 비교 화면](../work-status/river-basin-world.md#여덟-권역-1차-제작-아트-패스)

**RiverBasin4km 권역 아트 개선·재검증.** 채석장 묘실과 상부 지름길의 정상 보행, 성채 문루 양방향, E2 직진과 숲 R1 접근을 복구하고 가상 입력으로 확인했다. 숲 수목 ID 표 동기화, 목교 상판과 던전 이음부 정리, 포탈 도착 카메라와 항구 첫 돛대 조망을 적용했다. 초견 길 찾기와 청감은 사용자 테스트 대기다. [개선·재검증 로그와 화면](../work-status/river-basin-region-verification.md#개선-및-재검증) · [씬 반영 상태](../work-status/river-basin-world.md#여덟-권역-실물-배치와-연결)

**RiverBasin4km 여덟 지역 회색 매스 배치 완료.** 호수 마을·중앙 성채에 이어 깊은 숲 마을, 채석장, 던전 입구, 사막 마을, 항구마을, 설산 밑 폐성까지 프리뷰 씬에 저장했다. 이번 배치의 검증은 사용자 지시에 따라 미수행이다. [지역별 배치 내역](../work-status/river-basin-world.md#여덟-지역-회색-매스-배치)

**RiverBasin4km 중앙 본선 첫 블록아웃.** 호수 마을 주거와 출구, B3·E2의 갈림길, 성채 남서 문루와 시장을 프리뷰 씬에 저장했다. 고정 화면에서 B3 접근과 다리 아래 폭포, B1 뒤 성채 지붕, 문루 구도를 확인했다. Editor Play 가상 패드로 마을 출구·B3·B1·문루 통과 4/4 확인. 마커 없는 연속 왕복은 사용자 테스트 대기다. [화면·검증·테스트 명세](../work-status/river-basin-world.md#호수-마을에서-성채까지-첫-블록아웃)

**RiverBasin4km 여덟 지역 부지 확정.** 호수 마을과 중앙 성채는 기존 앵커, 깊은 숲 마을은 R1 수관 안쪽, 항구는 `coast-dock` 끝과 남쪽 해안, 폐성은 고산 유적 남쪽 턱에 둔다. 기존 채석 단구 아래 갱도 입구와 R5→R4 이음부 서쪽의 사막 마을 부지를 확정했다. [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [부지 지도](../work-status/river-basin-region-sites-evidence/site-map.jpg) · [실측](../work-status/river-basin-world.md#4km-지역-콘셉트-재검토)

**RiverBasin4km 저지대 전역 기복.** 남부 해안, 서부 숲, 중앙 분지, 동부 사막·산기슭에 비대칭 능선과 안부 24곳을 조형했다. 가늘고 긴 홈 제보 후 전역 패스에서 새로 낮춘 표본을 복원하고 지상 수목과 미니맵을 갱신했다. Unity에서 보정 영역 밖 표본과 타일 경계 112곳의 높이를 확인했다. 시야 변화와 실제 탐험 경로는 사용자 테스트 대기다. [권역별 비교·검사](../work-status/river-basin-world.md#4km-저지대-전역-기복)

**RiverBasin4km 평지 기복·B3 협곡.** Blender 현수교, 4단 폭포, 회백색 암반과 목서, 바닥 길과 출구 두 곳을 저장했다. 가상 게임패드 Play로 다리 왕복, B3 웅덩이 상륙, E1·E2 복귀를 검증했다. 평지 체감 제보에 따라 B3에서 호수 마을로 향하는 길 왼쪽에 기존 단구를 잇는 사면을 조형했다. WorldBuilder 명령으로 저장했고 목서·노두 접지, 보행 NavMesh, 미니맵을 갱신했다. 타일 경계 112곳과 보행 경로 4개를 Editor에서 확인했다. 새 사면의 실제 조작·외형은 사용자 테스트 대기다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_GORGE_RELIEF_DESIGN.md) · [검증과 화면](../work-status/river-basin-gorge-relief.md#b3에서-호수-마을로-이어지는-사면--2026-11-23)

**RiverBasin4km 미니맵 전역 재촬영.** 사면을 반영한 씬에서 64개 Terrain을 정북 기준 4096×4096으로 촬영하고 탐험로·B3 본선 점선을 다시 그렸다. Unity에서 기존 GUID와 지도 중심·규격을 확인했다. 실제 HUD 확인은 사용자 테스트 대기다. [지도와 검증](../work-status/river-basin-world.md#4km-미니맵-재촬영과-ctrl-이동)

**RiverBasin4km 호수 마을 접근로.** 지도에서 각져 보이던 B3 접근로를 굽은 흙길로 다시 그렸고, 주변에 반복되던 단구를 넓은 능선 두 줄로 이어 조형했다. 보행 경로 네 개와 Terrain 경계 112곳을 Editor에서 확인했다. 실제 보행과 HUD는 사용자 테스트 대기다. [지도 전후·현장 화면·검증](../work-status/river-basin-gorge-relief.md)

**RiverBasin4km 첨부 지도 범위.** 사막을 동쪽 호수 동편과 남동부까지, 설산을 북쪽 산줄기 전역으로 확장했다. 숲 연못·서남 호수·동쪽 호수에 섬 네 곳과 발견 보상을 추가했다. 최종 지도와 수영 표면, Editor Play 보상 4곳 등록을 확인했다. 수영 왕복과 실제 획득·재방문은 사용자 테스트 대기다. [지도 전후](../work-status/river-basin-marked-regions-evidence/map-before-after.jpg) · [반영과 검증](../work-status/river-basin-marked-regions.md)

**RiverBasin4km 호수·동부·설산 탐험.** 중앙섬 두 곳을 각각 3.2배·2.7배로 넓혔다. 채석 단구, 돌산 능선, 사막 모래골, 설산 허리길과 계곡 전망을 저작하고 지도를 갱신했다. 수영 단면 33개와 Terrain 경계 112개 검사 통과, Editor Play 발견 보상 등록 5/5 확인. 마커 없이 길 찾기, 수영 왕복, 실제 획득·재방문은 사용자 테스트 대기다. [지도 전후](../work-status/river-basin-exploration-evidence/map-before-after.jpg) · [반영과 검증](../work-status/river-basin-exploration.md)

**RiverBasin4km 남부 호수 섬.** 두 호수의 보행교 10개와 남안 B5를 철거하고 수영 판정을 연결했다. 버드나무·바위·갈대 군락으로 섬과 호안을 꾸미고 상륙로를 열었다. 저장본의 입수·상륙 33개 단면 검사 통과, 미니맵 갱신. 수영·비행 조작과 경관은 사용자 테스트 대기다. [전후 화면과 검증](../work-status/river-basin-world.md#4km-남부-호수-섬)

## 본편 월드 제작 지침

**RiverBasin4km 숲 협곡.** 호수 마을에서 B3로 향하는 기존 길 198m를 암벽과 수관으로 감쌌다. 현재 지형 두 장을 복제해 조형했고 중앙 능선은 길 기준 약 14m와 11m다. 저장 씬에서 통행 표본 600개와 기존 NavMesh의 양방향 연결을 확인했다. 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_GORGE_RELIEF_DESIGN.md#호수-마을과-b3-사이의-숲-협곡) · [전후 화면과 검증](../work-status/river-basin-gorge-relief.md#호수-마을과-b3-사이의-숲-협곡)

신규 3D 오브젝트와 블록아웃 대체 모델은 Astra 아티스트가 Blender MCP로 만들고 ImageGen 텍스처를 연결한다. Blender 원본과 Unity 저장본에서 확인한 결과를 인계한다. [3D 오브젝트 제작 지침](../../Assets/docs/guide/WORLD_OBJECT_PRODUCTION_GUIDE.md)

맵에서 건물·오브젝트·식생을 새로 놓거나 수정·재생성할 때는 중첩, 경사면 접지와 건물 지지대, 동일 건물 반복을 탑뷰와 실제 TPS 카메라에서 검수한다. 도로 배치는 전용 지침을 따른다. [환경 배치 검수 기준](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md#환경-배치-검수-기준) · [도로 제작·품질 검증 지침](../전달용/world_road/world_road_generation_guidelines.html)

**RiverBasin4km 도로 생성 · 2026-11-27.** 1차 파일럿의 각진 접속과 균일한 띠를 재작업했다. R5 분기부 175.4m와 전망대·해안 연결 365.7m에 곡선, 마모, 모래와 석편 노견을 적용했다. 회랑 충돌 0건, 재생성과 Undo/Redo를 확인했다. 기존 R5 외곽 NavMesh 공백 5곳과 일부 횡경사 권장치 초과가 남아 있다. 실제 TPS 왕복은 사용자 테스트 대기다. [도로 제작·품질 검증 지침](../전달용/world_road/world_road_generation_guidelines.html) · [작업 상태 및 전후 화면](../work-status/river-basin-world.md#도로-생성-지침-연결)

**R5 분기 지형과 방향 표식.** 원신·명조 비교에서 정한 도로 위계를 첫 구간에 적용했다. 본선과 망루 보급길의 통행면을 보정하고 갈래에 사암 표식을 배치했다. 저장된 지형과 회랑 점검을 마쳤으며 실제 TPS 양방향 길 찾기와 미술 인수는 사용자 테스트 대기다. [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md) · [전후 화면 및 검증](../work-status/river-basin-world.md#도로-생성-지침-연결)

**RiverBasin4km 지도 재촬영 · 2026-11-22.** 저장된 씬에서 정북 지도 PNG를 다시 촬영하고 Unity 재임포트와 기존 스프라이트 참조를 확인했다. [현재 지도](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)

**사막·설산 공용 발자국.** 평가된 발 포즈와 마지막 접지 위치를 추적해 출발·정지·공격에서 새로 디딘 발을 기록한다. 두 지형의 전환과 걷기·달리기 회귀를 Editor Play로 재검증했다. 자세가 안정된 정지 상태에서 추가 기록 0회, EditMode 27/27 통과다. [변경과 검증](../work-status/river-basin-sand-footprints.md#출발정지공격의-새-접지)

**RiverBasin4km 북부 설산.** 채석 요새 접근로에서 폭포 동쪽을 거쳐 고원 순환로까지 1.98km의 동선을 열었다. 동선 폭 6m의 최대 표본 경사는 43.6°이며, 전체 112개 타일 경계 높이 차는 0m다. 4개 타일에 근경 눈 노멀, 눈 발소리·눈가루와 사막 공용 발자국 캐시를 연결했다. 라온으로 눈 표면 전환과 타일 경계 양쪽의 발자국을 확인했다. 전체 동선 양방향·착지·시청각 인수는 사용자 테스트 대기다. [작업 상태](../work-status/river-basin-north-alpine.md)

**RiverBasin4km 미연결 구역 동선(2026-11-22).** R1~R5 및 연못·선착장 가지길의 G2 블록아웃을 씬에 저장했다. R3는 요새 아래 R5로 합류하고 R4는 남안에서 수영·비행으로 유출 하천을 건넌다. R4 하강 경사·실제 이동·갈림길 가독성은 사용자 테스트 대기다. [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_OFFROUTE_REGIONS_DESIGN.md) · [작업 상태](../work-status/river-basin-world.md#4km-미연결-구역-동선-설계)

**RiverBasin4km B1 수중 합성.** 각도에 따른 반사와 청록색 광학 프로필로 B1의 남색 단색 띠를 완화했다. Editor의 수평 잠수·수면 올려다보기·수면 위 고정 구도를 비교했다. 실제 잠수와 재부상은 사용자 테스트 대기다. [수정 전후와 검증](../work-status/river-basin-world.md#4km-b1-수중-합성-개선)

**RiverBasin4km 동부 사막과 발자국.** 동부 모래 권역을 Terrain 여섯 타일, 약 0.405㎢로 확장했다. 기존 분지에서 서쪽 사면과 동쪽 협곡 바닥으로 이어지며 모래 발자국과 발소리를 공유한다. 높이·수신 마스크 경계 오차 0, EditMode 21건 통과. [확장 지도](../work-status/river-basin-sand-footprints-evidence/river-basin-desert-expanded-map.png) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SAND_FOOTPRINTS_DESIGN.md) · [구현과 검증](../work-status/river-basin-sand-footprints.md)

**월드 안개 조사(2026-11-21).** `RiverBasin4km`의 전환 전 기준은 지수 제곱 거리 안개였다. `LakeVillageWorld` 저장본에는 선형 안개(110~1,250m), 호숫가 하늘 프로필, 폭포 입수 물보라의 `Mist` 파티클이 연결돼 있다. [전환 전 4km 씬 조사](../work-status/river-basin-world.md#4km-거리-안개-조사) · [호수 씬](../../Assets/01.Scenes/Scenario/OpenWorld/LakeVillageWorld.unity) · [호숫가 하늘 프로필](../../Assets/10.Datas/World/OpenWorld/LakeVisualV2/LakeShoreSky.asset)

**툰 안개.** PC Renderer에 거리 팔레트·높이 적분·국소 부피를 연결하고, 사막 마을의 날씨·플레이어 기준점·교전 입력을 연동했다. 일곱 지역 프리셋과 비교 씬을 추가했다. EditMode 44/44 통과. 밀도 0의 RGBA 중립성과 직교 카메라 제외, 사막 마을·관리 수역 고정 화면을 확인했다. 외곽선·식생·HUD와 실제 플레이, GPU·Player 검증이 남아 있다. [통합 계약](../../Assets/docs/design/world-art/environment/TOON_FOG_INTEGRATION.md) · [검증 기록](../work-status/toon-fog/Validation.md) · [단계별 상태](../work-status/toon-fog/TaskStatus.md) · [비교 씬](../../Assets/01.Scenes/ArtReview/ToonFogValidation.unity)

**RiverBasin4km 툰 안개.** Built-in Fog를 끄고 4km 전용 프로필과 기존 날씨 컨트롤러를 연결했다. B1 진입로와 수면 고정 시점에서 수역 합성 경로의 적용을 확인했다. 실제 플레이 가독성과 수면 경계는 사용자 테스트 대기다. [4km 적용 상태](../work-status/toon-fog/TaskStatus.md#riverbasin4km-적용) · [전후 화면](../work-status/toon-fog/Validation.md#riverbasin4km-고정-카메라)

**RiverBasin4km 설산 원경.** 시간대별 안개 밝기에 이어 4km 전용 거리 안개의 색과 불투명도를 조정했다. 호수 마을의 변경 후 오전 화면에서 눈과 암벽의 명암이 드러난다. 흐린 낮과 야간의 실제 화면 품질은 사용자 테스트 대기다. [주간 비교와 재현 위치](../work-status/toon-fog/TaskStatus.md#riverbasin4km-주간-설산-원경) · [야간 비교](../work-status/toon-fog/TaskStatus.md#riverbasin4km-야간-원경)

[오픈월드 맵 제작 가이드](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md)에서 지역의 탐험 목표, 랜드마크, 이동 동선을 정한다. 거점과 주변 동선을 블록아웃으로 주행해 본 뒤 아트와 콘텐츠를 배치한다.

**RiverBasinWorld · 4km 제작용 지형.** 북부 산맥과 동부 협곡을 4km 월드 좌표에서 새로 만들고, 같은 씬에 제작 TerrainData 64장·지형 재질·타일별 수면을 연결했다. Editor 재개방에서 경계 112곳과 콜라이더·수면 참조를 확인했다. [공간 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md) · [4km 씬과 검증](../work-status/river-basin-world.md#4km-제작용-heightmap-적용)

**북부 산맥 원경.** Terrain 원경 전환 거리를 늘린 비교에도 회색 면이 남아, 북부 지형 21장의 바위·절벽·적설 배합을 보정했다. [원인과 검증](../work-status/river-basin-world.md#북부-산맥-원경-재질-보정)

**동부 사면 반복.** 사용자 구도에 드러난 그리드 반복을 줄이도록 동부 타일 16장의 암석·풍화암·건조 지면 배합을 바꿨다. [같은 구도의 비교와 적용](../work-status/river-basin-world.md#동부-사면-재질-반복-보정)

**타일 이음새·합류부·설산.** 64개 지형의 공유 재질 경계를 블렌딩하고, 합류부와 도로 사면을 보정한 높이·수면을 저장했다. 설산은 새 적설 텍스처와 고도·경사 마스크를 사용한다. [Unity 적용과 검증](../work-status/river-basin-world.md#타일-이음새합류부설산-보정)

**RiverBasin4km B1 석교와 상류 수영로 첫 제작.** 4km 씬에 P04 석교·착지, P05 수역과 양안 자갈길, 플레이어·TPS 카메라·물소리를 연결했다. 2026-11-21 검증은 B1 접근로에서 시작했다. 현재 프리뷰는 호수 마을에서 시작한다. [B1 적용과 검증](../work-status/river-basin-world.md#4km-b1-석교와-상류-수영로) · [현재 시작점](../work-status/river-basin-world.md#호수-마을-첫-방문-아트-패스)

**RiverBasin4km 북부 2단 폭포(2026-11-22).** 본류가 초원 한가운데서 끊기던 상류 끝(X 2844 / Z 3418)에 바위 틈 샘 → 상단 폭포 9.4m → 얕은 립 웅덩이 → 본 폭포 11.2m(폭 13m) → 수심 4m 낙수 웅덩이 → 기존 본류를 연결했다. 지형은 WorldBuilder Sculpt 명령으로 기록해 재생성에도 남는다. 가상 패드 Play 3경로(웅덩이 횡단 왕복, 하류 출구, 립에서 낙하 후 수영·상륙) 모두 통과했다. 미술·물소리 청감은 사용자 테스트 대기다. [적용과 검증](../work-status/river-basin-world.md#4km-북부-2단-폭포) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#북부-본류-폭포)

**RiverBasin4km 다음 제작.** B1 성능과 청크 로딩을 먼저 계측하고 호수 마을 → B3 → B1 → 중앙 성채 정문을 도보로 왕복할 수 있게 연결한다. 본선을 인수한 뒤 B2·B4로 순환로를 닫고 폭포·사막·숲으로 확장한다. [제작 순서와 인수 조건](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md#b1-이후-제작-방침) · [현재 상태](../work-status/river-basin-world.md#4km-다음-제작-방침)

**RiverBasin4km 서부 숲 식생 우선 검증.** 숲 연못 동쪽의 약 126m Play 구간에 0.5m 격자의 낮은 풀을 보강했다. 목서 사이에 자작나무·너도밤나무와 어린 나무 군락을 섞어 높이와 수관을 다양화했다. [검증 씬과 왕복 결과](../work-status/river-basin-world.md#4km-서부-숲-식생-검증) · [잔디 보정 전후](../work-status/river-basin-world.md#사용자-제보에-따른-잔디-밀도-보정) · [수목 후보와 배치](../work-status/river-basin-world.md#수형-다양화와-어린-나무)

**RiverBasin4km 숲 연못 동쪽 제작 적용.** 126m 첫 구간에 수목 219그루, 풀 65,277개와 관목 26개를 옮겼다. 가상 패드로 숲길과 상주 타일 경계를 왕복했다. 1080p Editor의 CPU·GPU p95가 16.7ms 목표를 넘었고, 거리·밀도 축소로 개선되지 않아 풀 90m·표시 밀도 100%, 나무 340m·빌보드 95m를 다음 숲길의 비교 기준으로 둔다. 정규 청크 재진입과 미술 인수는 대기 중이다. [제작 씬과 검증 근거](../work-status/river-basin-world.md#4km-숲-연못-동쪽-식생-적용)

**RiverBasin4km 서부 가을 숲 전역.** X 440~1450 / Z 1600~2900과 사당 능선에 새 수목·관목 18,447개와 수관 아래 성긴 풀을 결정적 스크립트로 배치했다. 파일럿 구간은 보존했고 경계 밖 50m는 밀도를 서서히 맞췄다. 핵심 숲의 수관 피복은 55%이고 길·수면·부지 침범은 0이다. 대형 수종의 줄기 충돌도 확인했다. 가상 패드로 네 경로를 왕복해 막힘 0과 안정 지지 100%를 확인했다. 1080p Editor의 CPU·GPU p95는 16.7ms 목표를 넘고, 원인 미분류인 1.8~8.9초 프레임 정지가 있다. 미술 인수와 Player 계측은 대기 중이다. [배치·검증·남은 항목](../work-status/river-basin-world.md#4km-서부-가을-숲-전역-식생)

**서부 숲 식생.** 지형 12장에서 숲 경계 안 풀 인스턴스 2,771,383개와 프리팹 11종을 확인했다. 4km 씬에는 날씨와 목서 6종의 나무 승격을 연결했다. 목서 6,118그루는 평소 TerrainTree로 표시하며, 반응형 실물의 상한은 32개다. 이동 성능과 사당 능선 수관 색, 벌목·연소의 실제 조작은 사용자 테스트 대기다. [풀 비교 캡처](../work-status/river-basin-world.md#지면-식생-자연화-사용자-제보--2026-11-21) · [승격 설계](../../Assets/docs/design/world-art/environment/TERRAIN_TREE_PROMOTION_DESIGN.md) · [구현·검증 상태](../work-status/river-basin-world.md#반응형-수목-승격-설계와-play-실측)

**서부 숲 지면 식생 레퍼런스 비교.** Phase 1 지표·밑동 색과 Phase 2 가을 풀·억새 배율 및 환경 풍향 휨을 제작 반영했다. Phase 3은 기존 수관 피복 추정치 24.1%인 X 1170 / Z 2270에 주변의 키 큰 풀 1,311포기를 옮겼다. 숲 안 풀 총량 2,304,680개와 나무 배열을 보존했다. 고정 구도, Game 뷰 영상, Editor 성능 값과 사용자 확인 항목을 기록했다. [Phase 1 색](../work-status/river-basin-world.md#phase-1-제작-반영) · [Phase 2 형태·바람](../work-status/river-basin-world.md#phase-2-풀-형태와-방향성-바람) · [Phase 3 열린 풀밭](../work-status/river-basin-world.md#phase-3-서부-숲의-열린-풀밭) · [설계](../../Assets/docs/design/world-art/environment/RIVER_BASIN_GROUND_VEGETATION_REFERENCE_DESIGN.md)

| 제작 단계 | 지침 |
|---|---|
| 지형과 수계 | [지형 저작](../../Assets/docs/guide/WORLDBUILDER_TERRAIN_AUTHORING_GUIDE.md) · [수계 저작](../../Assets/docs/guide/WORLDBUILDER_WATER_AUTHORING_GUIDE.md) · [지형·물 아트 작업 교훈](../../Assets/docs/guide/TERRAIN_WATER_ART_LESSONS.md) |
| 거점·도로·교량 | [월드 계획 저작](../../Assets/docs/guide/WORLDBUILDER_PLANNING_AUTHORING_GUIDE.md) · [카메라 가림 체크리스트](../../Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md) |
| 식생·소품·콘텐츠 배치 | [바이옴·식생·동굴](../../Assets/docs/guide/WORLDBUILDER_ECOLOGY_AUTHORING_GUIDE.md) · [자동 배치와 Override](../../Assets/docs/guide/WORLDBUILDER_PLACEMENT_AUTHORING_GUIDE.md) · [NPC·적·포털 배치 도구](../../Assets/docs/guide/MAP_PLACEMENT_TOOL_GUIDE.md) |
| 발행과 플레이 검증 | [Bake·발행](../../Assets/docs/guide/WORLDBUILDER_BAKE_AUTHORING_GUIDE.md) · [청크 스트리밍](../../Assets/docs/guide/WORLDBUILDER_STREAMING_AUTHORING_GUIDE.md) · [C 월드 검증 사례](../work-status/open-world/WORLDBUILDER_P10_STREAMING.md) |

2026-11-19 **WorldToon 경량 월드 툰 셰이더군 구현(G0~G6 Editor 범위)**: `Assets/06.Shaders/WorldToon/`에 Mesh(Lite/Standard/Far)·Foliage·Terrain4(+원거리 Basemap) 셰이더, `Tool/Editor/WorldToon/`에 분석·복제·적용·복구·Terrain/식생 검사·검증 씬 도구를 두었다. 대표 변형 300개 D3D 컴파일 PASS, EditMode 8/8 PASS, 검증 씬 낮·밤 캡처로 그림자·추가 광원·데칼·Terrain 구멍·5레이어 차단을 확인했다. 실제 월드 적용은 없다: NPC·몬스터는 lilToon 보호, 식생은 메시 Read/Write 꺼짐, 주요 지형은 4레이어 초과로 보류했고 바위·소품(URP/Lit)만 후보다. GPU 성능은 `NOT_MEASURED`, Player 빌드 항목(T26~T28)은 `사용자 지시 대기`, 외형은 `사용자 테스트 대기`. 판정·근거는 [작업 상태](../work-status/worldtoon.md), 프로젝트 결정은 [통합 계약](../../Assets/docs/design/world-art/environment/WORLDTOON_EXISTING_INTEGRATION.md)과 [결정 기록](../work-status/worldtoon/Decisions.md), 원문은 [전달 패키지](../전달용/WorldToon_Handoff/START_HERE.md).

2026-11-19 **WorldBuilder P05 수계 저작**. 강·호수·바다·폭포를 SO로 저작하고 비파괴 지형 조형, URP 수면, 물리 수역 조회와 기존 수영 어댑터를 적용했다. 전용 2km 검증 씬의 512m 첫 확인 구역에서 수면과 폭포를 Play Mode로 확인했다. 최종 P05 EditMode **28/28 통과, 실패0·건너뜀0**이다. 실제 KCC·저작 UX·미술·청감은 사용자 테스트 대기다. [P05 검사·화면·인계](../work-status/open-world/WORLDBUILDER.md#p05-종료-인계), [수계 저작 지침](../../Assets/docs/guide/WORLDBUILDER_WATER_AUTHORING_GUIDE.md).

2026-11-18 **WorldBuilder P04 구현·자동 게이트 통과**: Region/POI·부지·Spline 도로·필수 교량 연결, 계획 SO/지형/씬 Undo와 실패 복원을 구현했다. 전체2km 규격을 유지한 별도512m 검증 구역에서 실제 연결 화면을 확인했고, P04 종료 시점 **91/91 통과(실패0·건너뜀0)**, 실제128m/512m Agent 교량 횡단·계획 이동/삭제/첫 적용 Undo/Redo·실패 복원·GUID 보존을 확인했다. 독립 QA가 최종 원문과 코드56/원본210/검증 자산98개 지문을 대조했다. [P04 상태·검사](../work-status/open-world/WORLDBUILDER.md#p04-종료-인계), [P04 저작·사용자 테스트](../../Assets/docs/guide/WORLDBUILDER_PLANNING_AUTHORING_GUIDE.md).

2026-11-17 **WorldBuilder P03 구현·자동 검사 통과**: 전역 후보·안정 ID/sourceIdentity·회전 footprint 공간 해시·실제 필터·수동 Override와 P02 Dirty 연결. 최종 관련 **EditMode60/60**, Delete/변환 각20회 Undo/Redo·Dirty/Full·저장/재로드·결합 실패 복원 확인. 독립 QA 지적을 수정·재검증했다. [코드·데이터·검증·남은 항목](../work-status/open-world/WORLDBUILDER.md#p03--공통-배치-기반-2026-11-17), [배치 저작/테스트 지침](../../Assets/docs/guide/WORLDBUILDER_PLACEMENT_AUTHORING_GUIDE.md).

별도 [P03 검증 씬](../../Assets/WorldBuilder/Worlds/d303d303d303d303d303d303d303d303/P03Validation.unity)은 2,048m·2049²·700m 규격을 유지하고512m 구역에 기본 소품250개를 저장했다. 경계 양쪽123/127개·고정 footprint/spacing·Delete 부재·Pin 보존·실제 카메라 캡처 확인. B/C·전달본145파일 SHA 변경0. Dirty는 전역 재평가를 사용하며 부분 갱신 성능 최적화는 후속이다. 실제 창/Scene UX·기존 도메인 리로드/디스크 실패·미술 인수는 사용자 테스트 대기다. P03 종료 당시에는 P04 착수 전이었다.
2026-11-16 WorldBuilder 미리보기 광택 제보 수정: RGBA 알파1이 최대 smoothness로 해석돼 금속처럼 보였다. B/C 전용 TerrainLayer와 생성 코드를 **매끄러움 상수0**으로 수정했고 실제 Unity 전후 화면에서 반짝임 제거를 확인했다. 지형/원본34파일 SHA 변경0. [수정·검증·사용자 확인](../work-status/open-world/WORLDBUILDER.md#사용자-제보--미리보기-지형-광택-수정-2026-11-16).

2026-11-16 [빌드 식생 검정 원인·수정](../work-status/vegetation-build-black.md#지정-빌드-내부-분석과-수정--2026-11-16): 지정 Player 내부15종에서 SSAO off 변형0, 관련 식생·Terrain/Lit의 DBuffer off도0임을 확인했다. Quality RP 사전 필터가 원인이어서 기존 호수 Renderer를 기본 RP의 대체 Renderer로 등록하고 렌더 설정을 콘텐츠/Player 지문에 반영했다. 수정 전 실패 재현·수정 후 **BuildManager EditMode33/33 통과**, 같은 식생 셰이더의 DBuffer 입력 없는 on 변형에서RGB0/정상 off 변형에서초록색을 GPU로 재현했다. 이전 주변광 후보는 근거 불충분으로 보류. 임시 분석 자료5.10GB 제거·작은 근거 보존. 새 Player/Addressables 빌드·수정본 화면은 사용자 테스트 대기다.

2026-11-16 WorldBuilder 지역형 HeightMap: [설계 정본](../../Assets/docs/design/world-art/open-world/WORLDBUILDER_REGIONAL_HEIGHTMAP_DESIGN.md)에 따라 **P00 조사·P01 수치 기반·P02 비파괴 저작 구현과 자동 검사 통과**. [작업 상태·자산·검증·남은 확인](../work-status/open-world/WORLDBUILDER.md), [지형 저작 지침](../../Assets/docs/guide/WORLDBUILDER_TERRAIN_AUTHORING_GUIDE.md).

P01은 B(−80/480m)·C(0/700m)를 각각4×4 Terrain으로 저장하고 재로드·방향 화면을 확인했다. C700m의 경사 중앙값30.31°/p90 60.04°/p99 73.94°/최대83.28°여서 후속 필수 동선 조형이 필요하다. P01의 실제 KCC·동적 LOD·미술 인수는 사용자 테스트 대기다.

P02는 TerrainOperation·Sculpt/RAW 세션·Undo/Redo·Dirty DAG를 구현했다. **최종 EditMode38/38 통과**, 높이/Hole 각20회 Undo/Redo·Dirty/Full bit 동등·타 객체/native 브러시 Undo 격리 확인. 툴 런처 **월드 / 맵 → WorldBuilder 지형 저작**, C 저작 정의 연결 완료(명령0·씬dirty=false). P01파일94개와 B원본24파일 SHA 보존. 실제 브러시/외부 편집기 UX·디스크 중간 실패·실제 도메인 리로드 실험은 미수행/사용자 확인 대기다. P02 종료 당시 P04 이후·PlayMode·Player/Addressables 빌드는 미수행이었으며 컨셉 PNG를 Terrain 입력으로 사용하지 않는다.

미니맵 물 가독성 수정(2026-11-15): 활성 물 표면7개에 밝은 파랑 불투명 재질을 임시 적용해 재촬영·배경 연결했다. 촬영 후 원래 재질7/7 복원 확인, 씬·품질 설정 보존. [현재 지도·검증](../work-status/lake-waterfall.md#폭포-반영-미니맵-재촬영--2026-11-15).

폭포 미니맵 갱신(2026-11-15): 현재 호수 월드를3600×4200 재촬영해 LakeVillage MinimapConfig 배경에 반영했다. 기존 GUID·중심·범위 유지, 폭포 원본 픽셀과 임포트 참조 확인. 실제 HUD 가독성은 사용자 확인 대기. [작업 기록](../work-status/lake-waterfall.md#폭포-반영-미니맵-재촬영--2026-11-15).

- 2026-11-15 [빌드 근거리 검정 출력](../work-status/vegetation-build-black.md#거리-의존-제보와-빌드-수집-누락): 기본 RP는 SSAO/Decal on, 실행 호수 RP는 off인데 씬 참조 RP의 빌드 포함 옵션이 꺼진 설정 결함을 확인·1줄 수정했다. 실제 씬→RP→Renderer·빌드 프로필 정적 검사 및 **Unity 네이티브 빌드 RP 수집 목록에 기본/호수 RP 2개 포함 확인 통과**. 콘텐츠+Player 전체 빌드의 근/원거리 화면은 사용자 테스트 대기다. 앞선 HLSL 미초기화 경고 제거는 별도 보정이며 이 증상의 해결 근거가 아니다.

- 2026-11-15 [폭포 R4 표시 결함·개방형 공간](../work-status/lake-waterfall.md#r4-표시-결함개방형-공간--반영저장): 상류·낙수 단일 메시 연결, 사각 외벽·별도 길 제거, 사면 안쪽의 넓게 열린 공간과 중앙 상자 반영·저장. 캡슐27표본 막힘0·Nav 경로 Complete·ID15,751개 고유. 실제 이동·미술·보상 왕복은 사용자 테스트 대기. 아래 R3 형상은 수정 전 이력이다.

- 2026-11-15 [폭포 R3·숨은 동굴](../work-status/lake-waterfall.md#r3-낙수-수정숨은-동굴--반영검증): 낙수 접선·중력 곡선/두께/비말 보정, 폭포 뒤 실제 동굴9.5m·마른 바닥·진입 경사·보물상자1개 반영. 기존ID15,750개 유지+신규1개, 캡슐26표본 막힘0·동굴 Nav 경로 Complete·672타일 저장. 카메라/보상 계약 EditMode16/16, 실제 보상 데이터 중복/소비 복원 보조 확인. 실제 조작·발견·미술·저장 왕복은 사용자 테스트 대기다. [설계](../../Assets/docs/design/world-art/environment/LAKE_WATERFALL_CAVE_DESIGN.md).

- 2026-11-15 [폭포 R2 재저작·상류 시작 보정](../work-status/lake-waterfall.md#r2-재저작--현재-저장본): 폭18.6m, 지형 하상·낙구·호수 소로 재구성하고 추가 돌10개 제거·기존 돌 낮춤. T자 물판 대신 지형에 닫힌 상류 소로 연결했다. 지형 원본 보존·지정 밖 높이변경0·배치ID15,750개 보존·672타일 NavMesh 저장 확인. 주변 경로는2쌍 Complete/기존2쌍 Partial 유지. 별도 고사목3개의 자동성 반응 구성 변경이 있어 전체 보존 감사는 실패로 기록했다. 실제 이동·수영·미술 인수는 사용자 테스트 대기다. 아래 R1은 실패 이력이다.

- 2026-11-15 [폭포 측면·주변 돌 사용자 재제보](../work-status/lake-waterfall.md#사용자-재제보--실패-수정-대기): 상류 물판이 하상 없이 뜨고 돌이 선돌처럼 반복되는 미술 실패를 확인했다. 기존 정면 캡처를 인수 근거로 승계하지 않는다. 하상·낙구부터 다시 구성할 예정이며 다른 MCP의 같은 씬 작업과 겹쳐 Unity 쓰기는 대기 중이다.

- 2026-11-15 [호수 북동 폭포](../work-status/lake-waterfall.md): 북동 숲 사면에서 호수로 흐르는 폭포를 저장했다. RiverBasinWorld 낙수 재질·물보라 재사용, 전용 메시·재질과 호안 암반10개, 기존 장식 바위3개 보정. 고정 구도 확인·지형 높이 변경0. MCP 단절로 최종 재로드·충돌·물살 검증은 미수행이며 사용자 테스트 대기다. 별도 환경 피격체1,000개 변경은 주체 미확정 상태로 보존하고 백업 대조 근거를 기록했다.

- 2026-11-15 [사진 속 약초 작업대 수정](../work-status/npc-daily-animation/LAKE_ACTIVITY_FIX.md#사용자-스크린샷-재제보--약초-작업대-실제-대상-수정): 앞선 다른 식탁 보정을 이 제보의 해결로 볼 수 없음을 정정했다. Hazel_Worktable_R2를 원래 충돌/접촉 범위에 맞추고 병·단지·약초 그릇 네 곳의 잘못된 압축 항아리 세트를 개별 원본 모델로 복구했다. 기존 기능 루트·진행 ID와 구매 원본 보존. 실제 Unity 전후 화면·접촉 측정 근거 연결.

- 2026-11-15 [NPC 전수 생활 보완](../work-status/npc-daily-animation/LAKE_ACTIVITY_FIX.md#사용자-지적에-따른-전수-확대): 연결 지역 포함 83명 조사·58명 행동 보완. 상점 장부·천·채소 작업면 3곳에 기존 FarmLand 자산 배치, 실제 호수 상점 화면 확인. 지역 전체 접촉·미술 인수는 사용자 테스트 대기.

- 2026-11-15 [생활 행동·식탁 접촉 수정](../work-status/npc-daily-animation/LAKE_ACTIVITY_FIX.md): 교체된 식탁의 실제 메시 상판 기준으로 소품 8개를 보정했다. 기존 위치·진행 ID 보존, 전체 월드 재생성 없음. 수치 검사와 실제 플레이 시각 확인은 구분하며 최종 사용자 테스트 대기.

- 2026-11-15 [잔상 텍스처·Fauna 렌더 오류 수정](../work-status/afterimage-fauna-render-errors.md): Fauna 깊이·노멀 샘플 수가 다르면 DepthOnly로 출력해 MSAA4 RenderGraph attachment 오류를 방지한다. Unity 컴파일·관련 EditMode22/22·PlayMode2/2 통과, RF02 본편 화면 품질 사용자 테스트 대기.

LakeVillageWorld 대기 프레임 저하(2026-11-14~15): [조사·최종 근거](../work-status/lake-village-idle-performance.md#debug-최종-판정--acceptance-3). **Editor Debug의 초기화 후 대기 기준 통과**: 맑음/비 각600프레임, 평균40.01/36.73FPS·임의500ms 최저33.81/31.46FPS.2560×1440/MSAA4와18,472대상을 유지하며 그림자25m/1cascade·SSAO off·빈 Decal 패스off를 전용 에셋에 저장했다. 최신 회귀100/100, 강수 위치/차폐 차이0, GPU 유효 표면45개 통과/8개 미관측이다. 단일 프레임 최대88.25ms와 기존 ActorDatabase 지역 배치 시간 초과2건은 남는다. 전체 NPC 정상 배치·이동/전투·미술 인수는 사용자 확인 대상이며 대기 수치를 전체 월드 품질 통과로 승계하지 않는다.

## LakeVillageWorld 식생 전수 전환 — 2026-11-14

나무 벌목 마무리(2026-11-15): [정본](../../Assets/docs/design/world-art/environment/TREE_DESTRUCTION_COMPLETION_DESIGN.md)에 따라 **런타임·5종4,767개 SO/FX 반영·관련 자동 검사 통과**다. 낙하→정착→보상1회/목재·먼지FX→줄기·수관·밑동 소거를 연결했다. 저장/구버전 이관·보상 pending/좌표 복원·강수/열/전파·충돌/Nav 종료를 포함한다. EditMode80/80·본편 복제본15/15·기본/공유 버퍼 셰이더58패스 통과. 큰 월드 좌표의 디더 붕괴와 기존 생성기의 피벗 상수 좌표를 수정했고 LOD0/1/2 중간 소거·최종 픽셀0을 GPU 캡처로 확인했다. 독립 코드 재검토에서 추가 확정 결함 없음. 실제 입력·FX/청감·그림자·KCC/Nav/성능·미술 인수는 [사용자 테스트 대기](../work-status/reactive-environment-tests.md#낙하-완료드롭fx소거-사용자-인수--2026-11-15)다. [작업 상태·원본 근거](../work-status/tree-destruction.md#낙하-완료-수명-구현--2026-11-15).

옆 나무 피격 BUG-DT-02·큰 잔해 FEEL-DT-01(2026-11-15): 수관/impostor 입력 Box를 제외하고 본편4,767개를 줄기 Capsule 피격으로 전환·저장했다. 전수 입력 오류0, 실제 물리 재현15개에서 첫 나무75/이웃100 및 첫 나무 파괴 후에도 이웃 오탐0을 확인했다. 기존 물리 MeshCollider17,920개 변경0·대상 나무 ID/외형 변경0·구매 원본/meta234개 변경0. 다른 MCP/테스트 요청이 있으면 대기하도록 짧은 묶음으로 적용했으며 사용자 원래 입력 재시험은 대기다. 큰 잔해는 위 마무리 설계로 방향을 확정했으며 런타임 수명/형상 반영은 대기다. [최종 근거·스크립트·인수](../work-status/tree-destruction.md#bug-dt-02--feel-dt-01--옆-나무-피격과-큰-잔해).

나무 파괴 외형 결함 BUG-DT-01(2026-11-15): 원본별/LOD별 슬롯 순서를 고정한 생성기 때문에 잎에 나무껍질이 붙었다. 생성기를 재질 참조 기준으로 수정하고 잘못된 잔해4종34슬롯·실행 복제본을 바로 교정했다. 자산5종60슬롯·실행4,767그루57,204슬롯 불일치0, 구매 원본/meta234개 변경0·씬 저장 없음. [원인·사진·수정·재검증](../work-status/tree-destruction.md#bug-dt-01--파괴-잎에-나무껍질-재질이-붙음). 같은 나무의 근/중/원거리 외형은 사용자 재시험 대기이며 이전 기능 자동 검사 통과가 외형 통과를 뜻하지 않는다.

제외 고사목 식별(2026-11-15): [본편 실제 사진3장·좌표·제작 출처](../work-status/tree-destruction.md#제외-고사목-실제-배치-사진--2026-11-15)를 기록했다. 프로젝트 `ArtSource/PoorVillage/build_poor_village.py`의 절차적 Blender 모델 Terrain_DeadTree가 동일하게3개 배치되어 있다. 촬영 중 씬/오브젝트 변경 없이 뷰를 복원했다. 파괴 전환 승인은 아직 받지 않았다.

일반 수목 파괴 연결(2026-11-15): [작업 상태·검증 근거](../work-status/tree-destruction.md). FullTree5종4,767개에 내구도100·목재1~4개·종류별 Stump/Trunk·방향성 낙하/막힘 잔해를 연결해 본편 씬에 저장했다. 환경 통합40/40·복제본 실제 피격/JSON15개 시나리오·식생15,396개 전수 구성 통과, 배치 ID/원형 외형 변경0·구매 원본/meta234개 해시 변경0. 보호829개와 나머지 식생은 보존했다. 고사목3개 추가 전환은 자동 승인 검토에서 범위 확장/기존 구성 제거로 거절되어 미적용이다. [직접 공격·낙목/KCC/Nav·저장/지역 왕복·성능·미술 인수](../work-status/reactive-environment-tests.md#일반-나무-파괴-연결-인수--2026-11-15)는 사용자 테스트 대기이며 종전 대기 성능 인수를 승계하지 않는다.

2026-11-21 **EastLands 상호작용 수목 3종 저작 반영.** 직립·굽은 침엽수와 키 큰 대나무를 배치용 프리팹으로 추가했다. EditMode 55/55, 낙하·보상·복원 9/9와 인접 줄기 피격 9/9를 통과했다. 본편 플레이는 사용자 테스트 대기다. [프리팹·검증 상태](../work-status/tree-destruction.md#eastlands-상호작용-수목-확장).

2026-11-21 **상호작용형 수목 7종·소품 2종.** 목서와 대나무 군락에 이어 붉은 활엽수·작은 대나무·나무통·도자기 화병을 추가했다. 신규 4종 파괴·복원 8/8, 소품 원소 반응 2/2. 전체 환경 목록과 상호작용 목록을 연결했다. [카탈로그](../../output/asset-catalog/index.html) · [적용과 검증](../work-status/tree-destruction.md#수목과-파괴-소품-추가).

2026-11-21 **환경 에셋 전수 조사·상호작용형 수목 19종.** 카탈로그 3,176개 경로와 수목·소품 1,129개 Unity 프리팹을 확인했다. EastLands 절단 대응 17종 연결과 Blender 제작 Fir_02 반영. 신규 수목 자동 재현 36/36, 본편 사용자 테스트 대기. [전수 조사·프리팹·남은 범위](../work-status/tree-destruction.md#전체-카탈로그-조사와-수목-확장).

**Fir_02 밑동 근접 외형 개선.** 남은 잎 카드를 제거하고 절단 둘레·나무껍질·뿌리 형태를 다시 저작했다. 가까운 LOD는 원주 48분할, 파괴·보상·복원 3/3이다. [전후 캡처와 재검증](../work-status/tree-destruction.md#fir_02-밑동-근접-실루엣-개선).

전환 전 조사(2026-11-15): 당시 식생15,396개는 전부 비파괴였다. [조사 당시 구성](../work-status/reactive-environment.md#나무-파괴-연결-재확인--2026-11-15)은 과거 근거이며, 이후 일반 수목4,767개는 위 파괴 연결 결과로 대체됐다.

[최종 결과·검증 근거](../work-status/reactive-environment.md#식생-전수-전환-결과--2026-11-14): 식생15,396/15,396개와 Terrain10층을 실제 본편에 연결·저장했다. 재로드 후 전수 구성 유효, 누락/중복 ID·배치/활성/ID 변경0, 원본/메타332개 해시 변경0이다. 퀘스트/수중/채집 시각 식생829개를 비가연·비파괴 정책으로 보호한다. 외형·LOD·바람·알파와 기존 채집 소유권을 보존한다.

[표현 최적화·최종 자동 검증](../work-status/reactive-environment.md#공유-표현-버퍼와-전환-최종-자동-검증--2026-11-14): 활성 식생15,284개+Terrain 셀3,188개(총18,472대상), 강수 판정 전수 차이0. Native 강수 묶음과 공유 GPU 표현으로 강수 중앙 tick은 Editor에서220~230ms→67~74ms, 표현은약60ms→10ms로 줄었다. CPU 화학·전파·저장과 카메라 밖 대상 처리는 유지한다. GPU 일반/인스턴싱 출력 대조와 열/물·JSON·ID 재등록·Terrain 원본 복구를 확인했다.

**전수 전환·자동 검증과 최종 플레이 인수를 구분한다.** 일반 공격 입력·실제 저장/지역 왕복·KCC/Nav·모든 LOD/임포스터·목표 기기 성능·미술/청감은 [LV-V01~06 사용자 테스트 대기](../work-status/reactive-environment-tests.md#lakevillageworld-식생-전수-전환-인수-전환-완료사용자-검수-대기-2026-11-14)다. 강수 tick 잔여67~74ms는 목표 기기 FPS 통과 근거가 아니며 성능 인수는 보류다. 기존 재생성 원본 부재와 비식생을 포함한 W 전체 인수는 이번 식생 전환으로 해소되지 않는다.

## 환경 에셋 카탈로그

2026-11-21: 오브젝트를 배치·교체할 때 먼저 [환경 에셋 카탈로그](../asset-catalog/index.html)에서 프리팹 경로와 외형을 찾는다. 나무·그루터기·통나무, 덤불·꽃·풀, 바위·돌, 건물·구조물, 소품, 던전 키트 6개 페이지에 3,176개를 캡처 사진·이름·경로·크기·삼각형 수와 함께 담았고, 경로를 클릭하면 복사된다. 새 오브젝트를 만들기 전에 기존 팩에 쓸 만한 것이 있는지 먼저 확인하는 용도다.

- 캡처 조명은 인게임 낮 시간대(WorldLighting `time01=0.38` 태양·LakeVillageWorld 하늘·LakeAtmosphere 볼륨)를 임시 씬에 복제해 찍었다.
- 한계: 카테고리는 자동 분류, 캡처는 LOD0·고정 조명이라 실제 플레이 화면과는 다르고 색감은 참고용이다. 44개 제외·7개 빈 캡처가 있다. 미술 품질 판단의 근거로 쓰지 않는다. [범위·한계·검증](../work-status/asset-catalog.md)
- 팩이 바뀌면 [재생성 절차](../../Tools/AssetCatalog/README.md)로 갱신한다. 결과물은 `docs/asset-catalog/`에 있고 Git 커밋은 하지 않았다.

## 환경 에셋 제작 스킬

2026-11-28. 소품·시설물, 건물·차양, 식생, 천 작업의 Blender 저작과 Unity 배치·검증을 [uplayground-environment-assets](../../.claude/skills/uplayground-environment-assets/SKILL.md)에 정리했다. 호수 마을 사례의 방향 표지·시각 연동 등잔·뿌리 접지·MagicaCloth2 검증을 재사용할 수 있다. [작성 상태와 원래 사례](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계)

## 유기체 모델링 품질 스킬

2026-11-15: 환경·소품 모델이 프리미티브 조합·플랫 셰이딩으로 각지고 로우폴리해 보이는 문제(예: PoorVillage `Terrain_DeadTree`)를 줄이려 [organic-modeling-quality 정본](../../.claude/skills/organic-modeling-quality/SKILL.md)과 공용 Blender 함수 [organic_lib.py](../../.claude/skills/organic-modeling-quality/templates/organic_lib.py)를 추가했다. `environment-artist` 스킬과 [artist 역할 정본](../../Tools/Harness/roles/artist.md)에서 참조한다.

- 구매 팩 FBX 20개 실측: 전부 스무스 셰이딩 100%·커스텀 노멀. 각져 보이는 원인은 셰이딩이 아니라 형태다. LOD0 삼각형 수는 활엽수 줄기 약1,400~3,000, 고사목 1,810~24,826, 그루터기 890, 통나무 744~860, 바위 소160~433/중252~1,334/대5,150. LOD1은 55~75%, LOD2는 30~55%.
- 검증: Blender 5.2.2 백그라운드 CLI에서 레시피 5종(나무·고사목·바위·통나무·그루터기)이 수치 기준 통과, FBX 왕복에서 tris·스무딩·노멀 보존. 하네스 검사 43개 통과.
- 첫 적용 비교(2026-11-15, Blender CLI 임시 씬, 저장·Unity 변경 없음): 기존 `Terrain_DeadTree`(844 tris, 스무스 69%, 90° 직각 에지, 막대형 뿌리·가지 15조각)와 새 레시피 고사목(3,996 tris, 스무스 100%, 중앙 에지각 13°, 한 덩어리)을 4구도로 렌더 비교했다. 새 쪽은 뿌리·가지가 줄기에서 이어져 나오고 실루엣이 유기적이다. 뿌리 굴곡은 아직 약하다. 기존 배치 3개 교체와 Unity 적용은 승인 전이라 하지 않았다.
- Unity 첫 적용(2026-11-15, A안 별도 에셋): `ArtSource/PoorVillage/build_deadtree_organic.py`(seed 37, base_r 0.55)로 `Assets/08.Models/PoorVillage/Terrain_DeadTree_Organic.fbx`(LOD0/1/2 3,990/2,592/1,596 tris, 기존 meta 설정 동일)와 같은 이름의 프리팹(PoorHouse_Wood_Weathered 재질, LOD2 MeshCollider)을 만들었다. 프리뷰 씬 비교 렌더(`output/PoorVillage/DeadTreeOrganic-20261115/`, Git 무시)에서 Y-up·스케일1·밑동 접지를 확인했다. 새 쪽이 높이 6.54m로 기존 5.28m보다 24% 크다(교체 시 약0.81배 보정 필요). LOD2 p90 에지각이 45.9°로 기준을 조금 넘는다. 기존 배치 3개 교체와 월드 조명 확인은 사용자 승인 전이라 하지 않았고, 미술 품질은 사용자 확인 대기다.
- 고사목 3개 교체(2026-11-15): 사용자 승인·권한 허용 후 LakeVillageWorld의 empty-space-0031·marked-0018·marked-0024를 `Terrain_DeadTree_Organic`으로 제자리 교체했다(Undo 1그룹, **씬 미저장**). 이름·경로·회전·SceneEntityId·placementGuid를 보존했다. 배율 ×0.8075로 높이를 기존과 같게(6.60/7.92/7.13m) 맞췄고 marked-0024만 접지를 위해 0.133m 내렸다. 반응 바인딩은 LOD 렌더러 3개와 루트 MeshCollider·입력 Box로 다시 연결하고 입력 범위·샘플을 새 형태에 맞췄다. `_sourceId`는 새 프리팹 GUID로 갱신했다. 교체로 생긴 null 참조·Console 오류 0. 전후 캡처(월드 조명)는 `output/PoorVillage/DeadTreeOrganic-20261115/replace/`(Git 무시)에 있다. 한계: 뿌리 노출 부족(원 피벗이 지형 아래라 ×0.81 축소와 겹쳐 뿌리가 묻힘), "부러진 고목" 인상 약화. 미술 품질과 Play 반응(피격·연소·비·채집·LOD)은 사용자 테스트 대기다. `dead-tree-destruction-apply.csx`는 새 구조와 맞지 않아 파괴 연결 전에 수정이 필요하다. 재생성 계획 JSON(`empty-space-plan.json`, `marked-infill-plan.json`)은 기존 프리팹 경로를 그대로 참조하므로 재생성 스크립트를 돌리면 기존 고사목으로 돌아간다.
- **미수행:** 대화형 Blender MCP 실행, Unity 임포트·lilToon 화면 확인, 크기·축 확인, 석조 소품 실증, 버텍스 컬러·AO 베이크. 미술 품질(기존 팩과의 어울림)은 사용자 확인 대기. 렌더는 셰이딩·실루엣 확인일 뿐이다.

## Unity FX 제작 스킬

2026-11-14: [uplayground-vfx 정본](../../.claude/skills/uplayground-vfx/SKILL.md)을 작성하고 Codex 사용자 스킬 폴더에 설치했다. 기존 Unity MCP·Shuriken·MotionEvent·무기 궤적·풀을 활용하며 VFX Graph 노드 편집 제한을 명시했다. 정본/설치본 구조 검사와 3개 파일 해시 대조 통과. 실제 FX 제작·Unity 실행·미술 검증은 미수행이다. [설치·검증·사용법](../work-status/uplayground-vfx-skill.md).

2026-11-19 **WorldBuilder P06 기술 검증 완료**: 별도 2km 씬의 동굴·소유 HoleCut·P05 건조 체적과 바이옴·Terrain 식생을 검증했다. 프로젝트 KCC 양방향 횡단·끝막이 벽 차단, 생태 EditMode 9/9, 실제 도메인 리로드 후 Sculpt 캡처, T24 생성과 T26 카메라 근거를 연결했다. 본편 입력·카메라와 저작 UX·미술·청감은 사용자 테스트 대기다. [P06 종료 검증](../work-status/open-world/WORLDBUILDER.md#p06-close) · [P06 저작 지침](../../Assets/docs/guide/WORLDBUILDER_ECOLOGY_AUTHORING_GUIDE.md).

2026-11-19 **WorldBuilder P07 검증·Bake·발행**. 별도 2km 월드에서 T17 AI 링크·KCC 통과, T20 격리 revision 발행·교체·Rollback, T21 Editor 로드와 영향 회귀 10/10을 확인했다. Player 판정은 사용자 지시 대기다. [P07 작업 상태와 근거](../work-status/open-world/WORLDBUILDER.md#p07-bake) · [저작 지침](../../Assets/docs/guide/WORLDBUILDER_BAKE_AUTHORING_GUIDE.md).

2026-11-20 **WorldBuilder P08 스트리밍**. 별도 2km 월드에 16개 Additive 청크를 발행했다. Editor 이동 실패·재시도, 실제 저장 A→B→Rollback A, T20 발행 복구, T21 Editor 검사와 T23 회귀 153/153을 확인했다. 50회 왕복의 소유 핸들과 지형·NavMesh·proxy는 안정적이며 전체 Editor 메모리 판정은 보류다. Player와 실제 입력·저작 UX는 대기 상태다. [P08 작업 상태](../work-status/open-world/WORLDBUILDER.md#p08-streaming) · [저작 지침](../../Assets/docs/guide/WORLDBUILDER_STREAMING_AUTHORING_GUIDE.md).

2026-11-20 **WorldBuilder P09 v1 단계 완료 · P10 착수.** 사용자 결정으로 P09를 마감하고 잔여 검증을 후속 항목으로 넘겼다. 4km Dirty 재생성은 중앙값 2.63초, 해시 3/3이다. 생산 브리지의 AI pin·Title 실패 복귀·격리 저장 재진입과 T20 실제 Editor 재시작을 통과했다. 기존 회귀 실패 31건의 통합 재실행은 통과 30, 세라 얼굴 모프 재현 1이다. 세라 얼굴 콘텐츠 누락은 P09 이전 붉은나무 R03·R06에도 기록돼 있고 RifleGirl 모델 46개에서 기존 모프를 찾지 못했다. U03용 2km·4km 격리 씬은 준비했고 U01~U04는 사용자 테스트 대기다. [P09 작업 상태](../work-status/open-world/WORLDBUILDER.md#p09-validation) · [검증 매트릭스](../work-status/open-world/WORLDBUILDER_P09.md) · [사용자 검수](../work-status/open-world/WORLDBUILDER_P09.md#사용자-검수-대기).

Editor GPU 왕복 p95/p99는 2km 13.79/16.34ms, 4km 13.83/16.16ms다. 진단 Player의 D3D11·D3D12 FrameTiming 27,603행과 D3D12 직접 연결 3,705행에서 유효 GPU 표본은 0개였다. 진단 Player P08의 세 스냅샷에서 PhysX +2,647,920B와 검증 이벤트 문자열 +57,000B를 확인했다. PhysX 크기는 월드 종료 후 워밍업보다 작아졌다. 4km Bake 후속 A/B의 Unity 할당 피크는 8.78GiB에서 5.10GiB로 감소했고 청크 64개와 링크가 일치했다. GPU 미수행과 4km Bake 메모리 경고는 후속 기록에 유지한다. [메모리·GPU 기록](../work-status/open-world/WORLDBUILDER_P09.md#진단-player-빌드와-p08-스냅샷) · [v1 판정](../work-status/open-world/WORLDBUILDER_P09.md#v1-판정).

4km Bake 기록의 Windows working set 최대는 저장 씬 재개방부터 첫 청크 최종 저장 직전 사이에 관측됐다. 최적화 후에도 Terrain 복제·Navigation·청크 저장 구간마다 Unity 할당이 1GiB 이상 증가했다. [단계별 Bake 메모리](../work-status/open-world/WORLDBUILDER_P09.md#4km-bake-메모리).

Windows Development 진단 Player 빌드가 성공했다. 보관 Addressables 파일 105개의 지문이 새 패키지와 일치했고, 2km·4km·P08의 청크 로드·해제를 세 번씩 완료했다. 기존 저장 슬롯 5개와 프로젝트 설정 지문을 보존했다. [빌드·런타임 검증](../work-status/open-world/WORLDBUILDER_P09.md#진단-player-빌드와-p08-스냅샷).

U04는 Boot에서 새 게임으로 라온을 선택하고, 저장 화면의 빈 슬롯에만 저장한 뒤 타이틀의 불러오기에서 그 슬롯을 선택한다. 현재 첫 빈 슬롯은 화면 3이다. [U04 검수 절차](../work-status/open-world/WORLDBUILDER_P09.md#사용자-검수-대기).

**WorldBuilder P10-A~D 구현·Editor 검증 완료 · T35 사용자 테스트 대기.** C 아틀라스를 2,048m × 2,048m, 높이 0~700m로 적용했다. 바이옴 5개, 수계, POI 3곳, 도로 루프와 교량을 저장했다. Unity NavMesh에서 체크포인트 139구간을 양방향 검증했고, 강가↔호수 1,434m의 단일 역방향 질의는 부분 경로였다. 7개 지역 자동 배치, Dirty/Full 일치, Lock과 Override 21건을 확인했다. 실제 플레이어로 접근로·교량·타일 경계 5구간을 주행했고 TPS 화면 7장을 저장했다. 경관과 실제 조작 품질, 전 구간 수동 주행은 T35 검수에 남긴다. [P10 작업 상태와 검증](../work-status/open-world/WORLDBUILDER_P10.md) · [TPS 검수 절차](../work-status/open-world/WORLDBUILDER_P10.md#후속-게이트)

**P10 C Editor 발행·핵심 횡단 통과.** 배치 377개와 기존 나무 1,260그루를 적용한 512m 청크 16개를 발행했다. 필수 AI 경로 133구간과 실제 TPS 교량·타일 경계 왕복, 목적지 청크 지연·실패·재시도를 확인했다. Editor 왕복 프레임 p95는 188.6/187.6ms로 기록됐다. 전체 도로 루프와 표현 품질은 사용자 테스트 대기다. [검증 프롬프트·MCP 결과](../work-status/open-world/WORLDBUILDER_P10_STREAMING.md)

- RiverBasin4km 프리뷰에 삼중 성곽과 두 마을을 배치했다. 북쪽 계단 끝에서 내벽까지 23.58m이며 외성 북문에서 앞마당으로 이어진다. 저장본 정적 검사 통과, TPS 보행·미술·성능 확인 대기. [장면과 검증 기록](../work-status/river-basin-world.md#삼중-성곽과-누각-앞마당)

- RiverBasin4km 중앙도시의 분홍 나무 46그루를 초록 목서로 교체했다. 프리뷰 씬 저장본과 Unity 조감에서 확인했다. [작업 상태](../work-status/river-basin-world.md#삼중-성곽과-누각-앞마당)

[깊은 숲 마을 시안](../work-status/river-basin-world.md#깊은-숲-마을-시안)에서 R1 목교 주변 주택 세 채의 배치와 남쪽 진입 시점을 볼 수 있다.

- 삼중 성곽에 진입문 다섯 곳과 연결길을 추가했다. [문루 위치와 검증 기록](../work-status/river-basin-world.md#성곽-진입문-다섯-곳)

**RiverBasin4km 깊은 숲 엘프 마을 블록아웃 반영.** R1 실개천 옆 장터와 거목 아래 회관·수관 주거를 확장 배치했다. 저장본에서 회랑과 양쪽 경사로의 바닥과 중앙선 충돌을 확인했다. 실제 TPS 동선과 수관 가림은 사용자 테스트 대기다. [엘프 마을 시안](../work-status/river-basin-region-sites-evidence/deep-forest-elven-village.png) · [블록아웃과 검증](../work-status/river-basin-world.md#깊은-숲-엘프-마을-블록아웃)

**RiverBasin4km 깊은 숲 엘프 마을 아트 패스 반영.** 프리뷰에서 중앙 회관, 잎무늬 난간, 수관 주거, 염색 장터를 맞춤 Blender 메시와 보유 소품으로 교체했다. 저장본의 메시 참조와 회랑 중앙선 충돌을 확인했고 TPS 가림, 성능과 최종 미술 인수는 사용자 확인 대기다. [아트 패스와 검증](../work-status/river-basin-world.md#깊은-숲-엘프-마을-아트-패스)

**RiverBasin4km 깊은 숲 엘프 마을 외곽 확장.** 중앙 수관 회관 주변에 새 건물 35동을 배치해 지붕 외곽을 약 184 × 176m로 넓혔다. 464m 순환길이 네 구역과 동쪽 공동 작업 마당을 잇는다. [조감 전후와 검증](../work-status/river-basin-world.md#깊은-숲-엘프-마을-외곽-확장)

**RiverBasin4km 채석장 지상 탐험 확장.** 프리뷰에 채석 단구와 순환로를 저장했다. 새 갱구 두 곳은 기존 미로에 연결했고 강 쪽에는 독립 보물 동굴을 뒀다. Editor 정적 보행 표본 2,283개 통과, TPS 동선·보상 저장과 미술 인수는 사용자 테스트 대기다. [시안·구현·검증](../work-status/river-basin-world.md#채석장-지상-탐험-확장-시안)

**RiverBasin4km 채석장 권역 확장.** 사용자 표시 범위에 맞춰 서쪽 강변에서 북쪽 능선과 동쪽 사면까지 지형 타일 3장을 쓰고, 새 거점 네 곳을 기존 채석장과 연결했다. [권역 배치와 검증](../work-status/river-basin-world.md#채석장-권역-확장)

**RiverBasin4km 채석장 빈 구간 보강.** 강변과 분지 사면에 작업 흔적과 절리층 13곳, 샛길 7개, 채광 지점 6개를 배치했다. Editor 보행·배치 검사를 통과했고 TPS 탐색과 채광 저장은 사용자 테스트 대기다. [비교 화면과 검증](../work-status/river-basin-world.md#채석장-빈-구간-보강)

**RiverBasin4km 채석장 절개면과 석분.** 작업지 13곳에서 기존 채석 절리 메시를 재사용하고, 지형 3장에 암반과 석분이 이어지게 마감했다. Editor 보행 표본 9,246개를 통과했다. [전후 비교와 검증](../work-status/river-basin-world.md#채석장-절개면과-석분)

**RiverBasin4km 채석장 지상 재구성.** 사용자 피드백을 반영해 석회암 절개면 세 단, 중앙 인양 광장, 하단 선별 마당, C 앞 목재 적재대와 동쪽 목계단을 프리뷰에 새로 제작했다. Editor 보행 표본 3,672개에서 누락과 장애물 겹침은 0건이다. TPS와 미술 인수는 사용자 테스트 대기다. [지상 전후와 검증](../work-status/river-basin-world.md#채석장-지상-재구성)

**RiverBasin4km 채석장 권역 갱구 네 곳.** 표시 구역마다 갱구를 만들고 두 지하 집하장과 운반 본선으로 중앙 채석장의 A 갱도에 연결했다. 저장본의 지상 입구부터 중앙 묘실까지 보행 표본 5,796개가 통과했다. 실제 TPS 왕복과 미술 인수는 사용자 테스트 대기다. [입구 위치와 연결 검증](../work-status/river-basin-world.md#권역-갱구-네-곳과-중앙-채석장-연결)

**RiverBasin4km 권역 갱구 작업장 확장.** 네 갱구를 인양장·하역장·사면 작업장·선별장으로 조성하고, 기존 운반길에서 작업 마당으로 갈라지는 지선 8개를 뒀다. 기존 권역길 인접 표본 700개와 갱구에서 묘실까지 5,796개를 검사했다. 실제 플레이와 미술 인수는 사용자 테스트 대기다. [전후 조감과 구역별 화면](../work-status/river-basin-world.md#권역-갱구-작업장-확장)

**깊은 숲 수종 교체.** 깊은 숲과 진입로의 일반 식생 18,395곳을 파괴형 침엽수에 연결하고 세계수는 별도 비파괴 랜드마크로 잎 색을 맞췄다. Unity 배치 연결 검사를 통과했고 벌목 조작과 저장 복원은 사용자 테스트 대기다. [화면과 작업 상태](../work-status/river-basin-world.md#진입로와-세계수-재검수)

**RiverBasin4km 벌목 연출.** 지형 수목의 같은 프레임 승격·파괴에서 원형 충돌을 먼저 갱신한다. 수목은 낙하 또는 막힌 경로에서의 붕괴를 마친 뒤 장작을 판정하고, 상부가 사라진 자리에 밑동을 남긴다. 파괴 가능 관목도 정착 후 장작을 판정한다. 실제 공격 시 연출은 사용자 테스트 대기다. [작업 상태와 재현 절차](../work-status/river-basin-world.md#벌목-낙하와-장작-드롭)

깊은 숲의 침엽수 세 모델은 줄기 형태에 따라 잎 색도 조금씩 다르다. [군락 색 조정과 비교 화면](../work-status/river-basin-world.md#침엽수-군락의-잎-색)

**RiverBasin4km 벌목 방향과 피격 등록.** 목서·침엽수는 근접 타격을 받은 쪽에서 멀어지는 방향을 우선한다. 플레이어가 낙하 경로에 있어도 넘어가며, 지형과 구조물에는 안전 각도에서 정착한다. [작업 상태와 재확인 절차](../work-status/river-basin-world.md#벌목-낙하와-장작-드롭)
서부 숲 GPU 비용, 주행 중 긴 프레임, 지형 상주 메모리와 성채 렌더링의 조사 순서는 [심리스 월드 성능 조사](../work-status/river-basin-world.md#심리스-월드-성능-조사)에 기록했다.
RiverBasin4km에 원경용 0.8 렌더 스케일을 적용했다. [30FPS 목표와 Editor 확인 조건](../work-status/river-basin-world.md#원경-30fps-목표)
실행 중 전용 프로필 연결을 확인했다. [1440p 공유 세션의 프레임 시간과 1080p 검증 조건](../work-status/river-basin-world.md#원경-30fps-목표)

RiverBasin4km 전용 URP를 MSAA 2×와 내부 스케일 0.75로 조정하고 지형 침엽수 3종의 가장 먼 LOD를 더 일찍 종료한다. 시작 지역 정지 드로우 콜은 약 2만 9,600개에서 9,700개로 줄었다. 1080p Editor Debug에서 일부 구간의 평균 FPS는 개선됐으나 저장본 반복 계측에서는 30FPS 유지 목표에 미달했다. [성능 조사와 검증 상태](../work-status/river-basin-world.md#원경-30fps-목표)

RiverBasin4km의 판정 해상도를 4K Game View로 변경했다. Editor Play에서 내부 높이를 1080픽셀로 제한하고 기존 FSR로 확대한다. 저장본의 4K Editor Debug 평균은 시작 지역 20~21FPS, 서부 숲 25~26FPS, 성채 24~25FPS로 30FPS 유지 목표에 미달했다. [4K 계측과 렌더 설정](../work-status/river-basin-world.md#4k-editor-후속)

깊은 숲 엘프 건물은 사용자 미술 검수에서 불합격했다. 교체 대상과 근접 화면은 [깊은 숲 건물 근접 재제작](../work-status/river-basin-world.md#깊은-숲-건물-근접-재제작)에 기록한다.
회관·주거·장터·염색대 4종을 재제작해 프리뷰에 배치했다. 저장본의 LOD·재질 참조 225개를 확인했으며 TPS와 미술 인수는 사용자 테스트 대기다.

**RiverBasin4km 첫 여정의 동굴 흔적.** 갈림길 장화 한 짝과 끌린 자국 일곱 곳을 제작해 배치 데이터에 연결했다. Unity 모델 참조와 도로에서 입구까지의 NavMesh 연결을 확인했다. 격리 Play의 도로 가장자리 화면에서 장화와 동굴로 향하는 자국을 함께 확인했다. 평소 시선에서의 가독성은 사용자 테스트 대기다. [도로 가장자리 화면](../../output/AgentMcp/captures/river-basin-cave-clues-133700.png) · [배치·검증 상태](../work-status/river-basin-onboarding-flow.md#잔여-작업-3--동굴-갈림길)

**RiverBasin4km 첫 여정의 행글라이더 표지.** 전망 자리와 단구에 양면 천과 국소 바람에 반응하는 깃발을 배치했다. 격리 Play에서 두 깃발 천의 렌더 메시가 변하는 것을 확인했다. 전망 자리와 단구 접근 카메라에서 깃발과 착지점이 보였으며, 다른 접근 각도와 움직임의 자연스러움은 사용자 테스트 대기다. [배치·검증 상태](../work-status/river-basin-onboarding-flow.md#잔여-작업-7--최종-검증-상태)

**RiverBasin4km 서안 수영 부표.** 접근 화면에서 갈대 뒤에 숨었던 나무통 부표와 감지 볼륨을 남쪽으로 1.35m 옮겼다. 새 Play에서 갈대 사이로 보이는 것을 확인했고, 위치 보조 뒤 패드로 부표에 도달해 목표가 바뀌었다. [전후 화면과 검증](../work-status/river-basin-onboarding-flow.md#잔여-작업-6--마을-선택-활동)

**RiverBasin4km 길가 쉼터 조명.** 도로 접근 시 화덕 주변의 강한 노란 빛을 줄였다. 저장된 씬의 낮·밤 카메라에서 불꽃과 길손이 보이는 것을 확인했다. [전후 화면과 검증](../work-status/river-basin-onboarding-flow.md#잔여-작업-7--최종-검증-상태)

도토리 방패 고블린 전사는 사용자 요청으로 폐기했다. [폐기 기록](../work-status/goblin-art.md#도토리-방패-고블린-전사)

**RiverBasin4km 외부 크리처.** 미궁탑 북서쪽에 가면 파수꾼, 갈대물 늪 둔치에 중립 갈대도롱뇽을 배치했다. 벚꽃 용은 사용자 결정으로 폐기해 배치와 스폰 등록에서 제거했다. [좌표와 액터 검증](../work-status/quaternius-asset-survey.md#riverbasin4km-액터-배치)

**외부 크리처 모션과 재질.** 가면 파수꾼은 무릎과 전완을 거쳐 몸통이 지면에 닿도록 Astra와 Blender MCP로 사망 클립을 다듬었다. 갈대도롱뇽의 여섯 재질 슬롯에 `CharacterToon`을 적용했다. [사망 모션 영상](../work-status/evidence/external-creature-motions/foe-creature-death-polish.mp4) · [툰 셰이딩 비교](../work-status/evidence/external-creature-motions/ditch-dog-toon-comparison.jpg) · [검증 기록](../work-status/quaternius-asset-survey.md#크리처-후속-수정)

**갈대도롱뇽 원본색 복구.** 사용자 프리팹 화면에서 색이 탁해진 부분을 확인했다. Astra와 다시 검토해 여섯 슬롯의 기본색을 복구하고 약한 조명에서도 눈·치열과 막의 색이 구분되도록 재질을 조정했다. [원본·이전·현재 비교](../work-status/evidence/external-creature-motions/ditch-dog-color-restoration.jpg) · [작업 기록](../work-status/quaternius-asset-survey.md#ditch-dog-원본색-복구)

**갈대도롱뇽 색 변종.** 원본 갈대색에 청록 이끼도롱뇽과 호박빛 호박도롱뇽을 추가했다. 두 변종은 독립 액터 ID를 갖고 갈대도롱뇽의 모델·리그·모션을 공유한다. [Unity 비교 화면](../work-status/evidence/external-creature-motions/ditch-dog-three-variants.jpg) · [액터와 검증 기록](../work-status/quaternius-asset-survey.md#갈대도롱뇽-색-변종-3종)

**갈대도롱뇽 변종 표면.** ImageGen으로 만든 이끼와 보석 패치를 이끼도롱뇽의 등·어깨와 호박도롱뇽의 등·이마에 구웠다. 노멀을 두 변종에 연결하고 보석 면의 반사를 별도로 조정했다. [Unity 적용 화면](../work-status/evidence/external-creature-motions/ditch-dog-imagegen-surfaces.jpg) · [원본과 검증 기록](../work-status/quaternius-asset-survey.md#이끼보석-표면-텍스처)

설산 본성을 Blender 제작 얼음 궁전으로 교체했다. 앞 문루·성벽의 서리 마감과 노천 채굴터 6곳이 이어진다. [모델 교체와 Unity 전후 화면](../work-status/snow-fortress.md#얼음-궁전-외관-모델-교체)에서 지붕 접합 검사와 남은 플레이 검수를 확인할 수 있다.

설산 본성과 앞 성벽의 얼음 재질 6종을 전용 URP 셰이더에 연결했다. [얼음 광학 셰이더와 Unity 비교 화면](../work-status/snow-fortress.md#얼음-광학-셰이더)

설산 본성의 반복 첨탑과 뿔 장식을 교체하고 채굴터에 층상 판빙·전단 절벽·절삭면·얼음턱을 배치했다. [Blender 원본과 Unity 전후 화면](../work-status/snow-fortress.md#반복-빙정과-첨탑-조형-교체)

설산 망루 기단과 채굴터에 무료 눈더미와 빙폭을 배치했다. [출처와 Unity 전후 화면](../work-status/snow-fortress.md#무료-눈더미와-빙폭-배치)
