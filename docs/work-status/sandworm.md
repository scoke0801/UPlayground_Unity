# 샌드웜 작업 상태

## 2026-12-05 외형·행동 콘셉트

- Astra 아티스트가 외형과 4컷 방향을 잡았고 리드가 내장 ImageGen으로 시안을 생성했다. [시안 원본](evidence/sandworm/sandworm-concept-v1.png) · [생성 프롬프트](evidence/sandworm/imagegen-prompt.txt)
- 전신과 턱 확대, 잠복·예고·돌파·회복의 형태를 이미지로 검토했다. 첫 컷의 모래 융기 방향과 마지막 컷의 반격 거리는 TPS 블록아웃에서 확인할 항목이다.
- Blender MCP 모델링, Unity 배치·플레이 확인과 전투 데이터 저작은 미수행이다. 미술 방향과 행동 가독성은 사용자 확인 대기다.
- [외형과 행동 설계](../../Assets/docs/design/combat/monster/SANDWORM_CONCEPT.md)를 Blender 블록아웃의 기준으로 사용한다.

## 2026-12-05 기본 외형 제작 및 Unity 임포트

- Astra 아티스트가 시안의 체절, 사암 등판, 구릿빛 목, 위턱 두 장과 삽날 아래턱을 모델링했다. Blender MCP 라이브 연결은 WinError 10054로 끊겼고 MCP 백그라운드 호출은 시간 초과됐다. 동일 스크립트를 격리 Blender 5.2.2 CLI에서 실행했다. [편집 원본](../../Tools/CreatureArt/Sandworm/Sandworm.blend) · [모델 생성 스크립트](../../Tools/CreatureArt/Sandworm/build_sandworm.py) · [Blender 전신](evidence/sandworm/blender-body.png) · [Blender 턱](evidence/sandworm/blender-jaw.png)
- 내장 ImageGen으로 등판과 목의 알베도 두 장을 생성했다. Blender 원본에 텍스처를 패킹했고 Unity는 두 텍스처를 1024×1024, 밉맵 11단계의 sRGB 알베도로 가져왔다. [텍스처 생성 프롬프트](evidence/sandworm/imagegen-material-prompts.txt)
- FBX와 URP Lit 재질 여섯 종을 연결하고 모델 프리팹의 머리 방향을 +Z, 최저점을 Y=0으로 맞췄다. Unity 임포트 기준 전장 12.06m, 폭 3.34m, 높이 2.81m, 메시 52개, 삼각형 25,784개다. Blender 원본은 삼각형 25,844개이며 비매니폴드·면적 퇴화는 0건이었다. [FBX](../../Assets/08.Models/Characters/Sandworm/Sandworm.fbx) · [배치용 외형 프리팹](../../Assets/08.Models/Characters/Sandworm/Sandworm_Visual.prefab) · [Unity 임포트 수치](evidence/sandworm/unity-import-audit.json)
- Unity 격리 미리보기에서 재질과 열린 턱을 확인했다. 닫힘 시험 자세에서 아래턱 가장자리와 위턱이 교차하므로 실제 입 닫힘을 저작할 때 회전축과 한계를 조정한다. [Unity 전신](evidence/sandworm/unity-model-full.png) · [Unity 턱](evidence/sandworm/unity-model-jaws.png) · [Blender 닫힘 시험](evidence/sandworm/blender-jaw-closure.png)
- 기존 리버 베이슨 씬의 저장 변경은 없었다. 사막 배치와 TPS 플레이, 리깅·애니메이션·충돌·행동 데이터는 미수행이며 기본 외형은 사용자 미술 확인 대기다. 모델 폴더와 .meta는 작업공간에 보존했으며 기존 Git 무시 규칙이 적용된다. 생산용 FBX와 동일한 해시의 임시 반출본만 제거했다.
- 단계 검증 준비표 갱신은 PowerShell 샌드박스 실행 도우미 시작 실패로 미수행했다. 별도 파일 검사에서 문서 링크 18개, FBX 해시, Unity 산출물 10개 및 .meta를 확인했다.

## 턱·등판 곡면 및 마모 재작업

Astra가 턱의 평평한 모서리와 등판 외곽을 다듬고, ImageGen 표면 4종으로 바랜 상아와 모래 마찰 자국, 사암의 갈라진 결, 목의 거친 가죽을 표현했다. 같은 Unity 구도로 [수정 전 전신](evidence/sandworm/unity-before-wear-full.png), [수정 후 전신](evidence/sandworm/unity-model-full.png), [수정 전 턱](evidence/sandworm/unity-before-wear-jaws.png), [수정 후 턱](evidence/sandworm/unity-model-jaws.png)을 확인했다. Unity 임포트는 49메시, 107,976삼각형, 전장 12.165m이며 기존 프리팹 접지를 다시 맞췄다. 실게임 성능과 미술 인수는 사용자 확인 대기다. [재검사 수치](evidence/sandworm/unity-wear-audit.json)

## 원형 치열 개정

바다칠성장어의 동심 치열을 참고해 이전 위턱과 삽날 아래턱을 제거했다. 머리 둘레를 사암 갑판 15장으로 넓히고 입 안에 이빨을 바깥부터 25개, 22개, 18개 배치했다. [참고 자료 및 행동 설계](../../Assets/docs/design/combat/monster/SANDWORM_CONCEPT.md)

Unity에서 FBX와 기존 프리팹의 연결을 확인했다. 60메시, 139,320삼각형, 재질 6종이다. 정면에서 인두가 가로로 잘려 보이는 문제를 면 방향 수정 후 재임포트하고 촬영했다. [정면](evidence/sandworm/unity-ring-mouth.png) · [전신](evidence/sandworm/unity-ring-body.png) · [측면](evidence/sandworm/unity-ring-profile.png). 실게임 TPS 거리와 움직이는 실루엣은 미검증이다.

## 치열·인두·복부 정밀화

바깥과 안쪽 이빨의 길이·간격·곡률을 달리해 세 줄의 깊이 차를 드러냈다. 58개 치근이 구강 벽에 들어가는 것을 Blender에서 확인했다. 인두 주름과 복부 굴곡에 각각 ImageGen으로 만든 어두운 점막과 모래에 닳은 가죽 텍스처를 연결했다. [이전 정면](evidence/sandworm/unity-ring-mouth.png) · [수정 정면](evidence/sandworm/unity-refined-mouth.png) · [전신](evidence/sandworm/unity-refined-body.png) · [측면](evidence/sandworm/unity-refined-profile.png) · [텍스처 프롬프트](evidence/sandworm/imagegen-material-prompts.txt)

Unity 프리팹을 재임포트하고 63메시·151,152삼각형, 재질 6종의 알베도 연결과 최저점 Y=0을 확인했다. 실제 사막의 TPS 시점과 성능은 사용자 확인 대기다.

## 행동 애니메이션 설계

잠복 중의 접근 방향, 돌파 직전 확정되는 경로, 돌파 뒤 옆구리가 드러나는 반격 기회를 기준으로 [행동별 애니메이션 설계](../../Assets/docs/design/combat/monster/SANDWORM_CONCEPT.md)를 작성했다. 설계 당시 [FBX 임포트 설정](../../Assets/08.Models/Characters/Sandworm/Sandworm.fbx.meta)은 `importAnimation: 0`이고 클립 목록이 비어 있었다. 다음 제작 단계에서 연속 동작을 블록아웃하고, 사막 TPS 시점에서 좌우 회피와 측면 반격이 실제로 가능한지 확인한다. 리깅·클립 제작·전투 데이터 연결은 미수행이다.

## 전용 리그와 전투 동작 제작

[편집용 리그와 액션](../../Tools/CreatureArt/Sandworm/Sandworm_Rigged.blend)에서 행동 8종과 예고·돌파·회복·잠수를 114프레임으로 이은 전투 클립 `Breach_Cycle`을 제작했다. 기존 모델 GUID와 외형 프리팹, 재질 6종을 유지했다. Blender에서 잠복 시작·종료 시 메시 전체가 지면보다 0.779m 낮았고 돌파 F35의 머리 각도는 29.78°였다. [돌파 정점](evidence/sandworm/rig-side-038.jpg) · [목 노출](evidence/sandworm/rig-side-045.jpg)

Unity 격리 미리보기에서 F35의 바깥 치열 중심은 외형 프리팹 기준 전방 5.26m, 높이 0.49m였다. F45의 목 시작점은 전방 3.08m, 높이 0.32m였다. 이 위치를 기준으로 전투 프리팹의 외형 오프셋과 예고 위치를 정했다.

## 액터 연결과 검증

[전투 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_Sandworm.prefab)과 [액터 정의](../../Assets/10.Datas/Actor/DataBase/Sandworm.asset)를 `Sandworm`으로 ActorDatabase에 등록했다. 일반 엔트의 능력치·강인도 프로필을 초기값으로 재사용했다. [행동 트리](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/EnemyBehavior_Sandworm.json)에서 잠복 추격과 돌파를 선택한다. [AbilitySet](../../Assets/10.Datas/Actor/Enemy/Sandworm/AbilitySet_Sandworm.asset), `Sandworm.Breach` 키, [실행 타임라인](../../Assets/10.Datas/Actor/Enemy/Sandworm/Sandworm_Breach_Cycle.asset)이 예고 원과 모래 소리, 단일 타격, 목 노출, 잠수를 잇는다. 전방 1.85m에 반경 1.8m의 원을 고정하며, F35–39만 타격한다. 보통은 F45–92에 목을 때릴 수 있고 늦은 강경직은 클립을 마칠 때까지 잠수를 한 번 미룬다.

출현 전에 지면 높이·경사와 머리 둘레의 공간을 검사한다. 샘플 사이의 좁은 균열과 실제 사구의 울퉁불퉁한 경계는 사용자 플레이 검증 대상이다. 잠복 시 목 피격과 몸막힘을 끄고 사막 모래 재질의 융기를 표시한다. 사망·중단 때에는 융기와 노출을 정리한다. 목과 머리의 피격 레이어 마스크는 FBX Animator 기준 경로로 확인했고 63개 스킨 메시의 컬링 범위에 모든 클립의 프레임별 변형을 포함했다.

Unity EditMode에서 샌드웜 피격·지형·사망·강경직 15건, 기존 몬스터 Ability 통합 8건이 통과했다. 선택 GAS 검사에서 오류는 없었고 돌파 Ability의 표시 아이콘 경고와 현지화 키 안내가 남았다. [Test Runner 결과](evidence/sandworm/unity-editmode.json)

[30fps 동작 영상](evidence/sandworm/unity-breach-preview.mp4)과 [주요 자세 6컷](evidence/sandworm/unity-breach-sequence.jpg)은 Unity에서 임포트된 Generic 클립을 재생하고 각 프레임의 변형 메시를 샘플링한 편집용 미리보기다. 영상의 지면은 평지이며 융기 이동은 미리보기용이다.

### 실제 전투 확인

RiverBasin4km 격리 새 게임에서 `spawnActor(Sandworm, 1, 5)`로 라온 전방 5m에 소환했다. 첫 실행에서 추격이 약 2.5m에 멈추고 돌파하지 않는 현상을 재현했다. 거리 조건이 임포트 단계에서 `-1`로 고정돼, 실제 블랙보드의 `Target.Distance`와 `optimalCombatDistance`를 비교하도록 Rules를 수정하고 같은 GUID로 다시 가져왔다. 수정본 BT 엄격 검사 오류·경고 0건.

두 번째 격리 세션에서 잠복 추격 → 돌파 → 목 노출 → 재잠복과 반복 공격을 확인했다. 첫 공격에서 라온 HP가 120에서 105.87로 감소했고, 목이 열린 동안 유지됐다. 다음 돌파에서 89.89로 감소했다. [실제 TPS 화면](evidence/sandworm/unity-game-breach.jpg) · [상태·체력 기록](evidence/sandworm/unity-runtime-smoke.txt). 시작 마을 평지에서 소환한 결과이며 격리 세션은 종료했다. 사구 배치와 경사면의 시인성, 직접 회피 후 측면 반격의 조작감은 사용자 테스트 대기다.

사용자 테스트는 사구 평지와 경사면에서 각각 한 마리를 소환해 진행한다. 움직이는 모래 융기가 멈추면 옆으로 한 번 회피하고, 목이 낮아지는 순간 기본 공격을 한 번 넣는다. 돌파가 회피 방향을 다시 따라 돌거나, 옆구리에서 몸통 접촉 피해를 받거나, 목에 무기가 닿는데도 피해가 없으면 해당 지형과 방향을 기록한다.

## 사구의 돌파 예고

30fps 기준 F0에 모래가 부풀고 F6부터 입이 올라온다. F27까지 목·몸통·등판은 지면 아래에 두고 세 겹 치열을 벌렸다 조인다. 돌파 타격은 F35부터 열린다. 출현 지점의 지면 법선에 맞춘 모래 둔덕은 사막 지형과 같은 모래 텍스처를 사용한다. 돌파 때 튄 모래 알갱이는 중력으로 떨어지고 잠복하면서 둔덕은 가라앉는다. [30fps 모션 영상](evidence/sandworm/sand-mouth-and-grains.mp4) · [연속 자세](evidence/sandworm/sand-mouth-and-grains.jpg)

RiverBasin4km 격리 플레이에서 라온을 사구로 이동시킨 뒤 샌드웜을 소환했다. 지형의 고운 모래 가중치는 0.937이었다. 실제 카메라에서 0.410초에 입만 노출됐고, 1.185초에 돌파 자세로 이어졌다. [예고](evidence/sandworm/desert-sand-tell.jpg) · [돌파](evidence/sandworm/desert-sand-strike.jpg) · [재생 기록](evidence/sandworm/desert-sand-runtime.txt)

노출·모래 이벤트와 몬스터 AbilitySet 연동 EditMode 검사 26건을 통과했다. 회피 입력 시점의 체감과 미술 품질은 사용자 테스트 대기다. [검사 결과](evidence/sandworm/sand-mouth-editmode.json)
## 상단에서 보이는 구강 깊이

입술을 세 곳에서 서로 다른 높이로 들어 올리고, 바깥 송곳니가 먼저 솟은 뒤 중앙으로 굽도록 치관을 다시 조형했다. 구강의 깊이에 따라 다른 압축률을 적용해 바깥 치열과 안쪽 치열 사이로 벽이 보인다. 인두 재질은 구강 벽의 UV 깊이를 따라 중앙으로 갈수록 어두워진다. 예고 중 머리 갑판과 등판은 지면 아래에 있다.

Unity Editor에서 전투 프리팹의 돌파 클립을 13프레임에 샘플링해 같은 자세를 두 각도에서 촬영했다. FBX 클립 9개와 인두 재질의 깊이 맵 연결도 확인했다. [Unity 사선·탑뷰](evidence/sandworm/unity-raised-fangs.jpg) · [Blender 사선](evidence/sandworm/raised-fangs-oblique-013.jpg) · [Blender 탑뷰](evidence/sandworm/raised-fangs-top-013.jpg)

RiverBasin4km 격리 플레이에서 같은 사구로 이동해 샌드웜을 소환했다. 플레이어 어깨 너머로 치관이 서로 다른 높이에서 겹치는 예고 자세를 확인했다. [수정 후 전투 화면](evidence/sandworm/desert-raised-fangs.jpg) · [수정 전](evidence/sandworm/desert-sand-tell.jpg)

## RiverBasin4km 사막 배치

씬의 `Desert_SandwormHabitats` 아래 기존 세 개체를 옮기고 같은 프리팹 다섯 개체를 더했다. 북서쪽 모래턱, 서쪽 열린 사구, 북쪽 고지, 망루 남쪽, 교역 마을 동쪽, 호수 동쪽, 해안 단애 남쪽과 남쪽 쉼터 외곽에 한 마리씩 둔다. 시작점 간 최소 수평 간격은 246m로, 반경 18m 전투 영역 사이에 최소 210m가 남는다. 순찰 반경 8m와 기존 잠복 이동·돌파 동작을 사용한다. [배치 좌표와 행동 설계](../../Assets/docs/design/combat/monster/SANDWORM_CONCEPT.md#riverbasin4km-사막-활동-구역)

Unity에서 개체당 13개 지면 표본을 확인했다. 최대 경사는 13.7°였고, 고운 모래 가중치는 표본 전체에서 0.87 이상이었다. 검사 지점에서 지표면 위 장애물 콜라이더를 검출하지 않았다. 검사한 도로·샛길 메시의 정점과 시작점 사이 최단 거리는 약 56m였다. 기존 NavMesh가 일부 구역에만 있어 격리 플레이에서 KCC 이동과 복귀를 확인해야 한다.

프로젝트 미니맵의 사막 전체를 내장 ImageGen으로 표시했다. 실제 시작점은 설계의 Unity 좌표를 기준으로 확인한다. [사막 전체 ImageGen 배치도](evidence/sandworm/desert-habitat-wide-map.png) · [생성 프롬프트](evidence/sandworm/desert-habitat-wide-map-prompt.txt)

씬의 사전 배치 8개를 전용 PlacementData로 Bake했다. 좌표·회전·스케일을 보존하고 씬의 `Desert_SandwormHabitats`에는 기존 시스템의 `RuntimePlacementLoader`를 연결했다. 64m 격자로 조회하며, 플레이어가 해당 생성 지점의 수평 100m 이내에 들어올 때 0.25초 주기로 평가한다. 기존 생존 개체는 재진입 시 중복 생성하지 않으며, 거리가 멀어지면 기존 원거리 휴면 정책을 따른다. [샌드웜 런타임 배치 데이터](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_Sandworms.asset)

저장 파일에서 로더 연결, 고유 배치 ID 8개, 생성 구역 8개, 사전 배치 0개를 확인했다. 열린 씬의 각 생성 지점 동쪽 99m·101m를 같은 거리 함수로 평가해 대상 1개·0개를 확인했다. 기존 인접 스폰 EditMode 검사 9건이 통과했다. 열린 씬에 다른 미저장 변경이 있어 격리 Play 진입은 보류했다. 실제 스폰과 전투는 사용자 테스트 대기다.

- SW-PLAY-01. 별도 테스트 슬롯에서 생성 지점과 100m 이상 떨어진 곳에서 시작한다. 사막 개체가 없는 상태로 접근해 100m 경계를 넘으면 해당 개체만 생성되고 잠복 순찰을 시작해야 한다. 이어 접근하면 예고 후 돌파한다.
- SW-PLAY-02. 돌파를 옆으로 피하고 시작점에서 멀어진다. 개체가 활동 구역으로 돌아가 다시 잠복 순찰하면 통과다. 통행로까지 따라오거나 돌아온 뒤 멈춰 있으면 실패다.
- SW-PLAY-03. 개체를 공격한 뒤 100m 경계를 벗어났다가 다시 들어간다. 같은 생존 개체가 유지되고 중복 생성이나 체력 초기화가 없어야 한다.
