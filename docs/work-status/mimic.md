# 미믹 제작 상태

- 설계 정본은 [미믹 설계](../../Assets/docs/design/combat/monster/MIMIC_DESIGN.md)에서 관리한다.
- 2026-11-30 ImageGen 콘셉트 시안을 제작했다. 닫힌 위장 자세, 열린 공개 자세와 공격 3종을 한 장에 담았다. [콘셉트 원본](evidence/mimic/concept.png)

## 모델·모션

### 동료 구조 연출

구조 대상은 [플레이어 모델 릴리](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Lili.prefab)다. 미믹과 릴리의 움직임을 하나의 타임라인에 담았다. Blender에서 30fps 기준 1–61프레임은 물린 채 발버둥치는 구간, 61–123은 뱉기와 착지, 123–151은 엎드린 기절 자세, 151–211은 팔로 몸을 일으키는 회복 구간이다. [편집 원본](../../Tools/ArtSource/Mimic/Mimic_Lili_Rescue.blend) · [Unity FBX](../../Assets/08.Models/Characters/Mimic/Mimic_Lili_Rescue.fbx)

River Basin의 구조용 미믹은 접근하면 도움을 청하고, 플레이어가 직접 상호작용할 때 전투를 시작한다. [구조 장면 설계](../../Assets/docs/design/combat/monster/MIMIC_DESIGN.md#동료-구조-연출)

Unity에 두 리그를 포함한 Generic FBX로 임포트했다. `StruggleLoop`와 `StunnedLoop`는 반복, `SpitOut`은 단발이다. 원본 미믹·릴리의 재질 21개와 GUID가 일치한다. 참고 이미지에 맞춰 릴리의 머리와 손을 입 안으로 접고 허리를 앞턱에 걸쳤다. 첫 프레임에서 좌우 무릎 중심은 바닥 위 9.3cm와 10.4cm, 두 장화 메시의 최저점은 모두 바닥에서 1mm 이내다. [Unity 자세 비교](evidence/mimic/Mimic_Lili_Rescue_Unity.png)

이전 방출·착지 검증 기록. 69프레임부터 미믹이 몸을 움츠렸다가 73프레임에 턱을 튕기고, 75프레임에는 측면에서 두 몸이 분리된다. 릴리의 골반은 시작 높이 0.46m에서 84프레임에 1.66m까지 오른다. 착지 후 멈출 때까지의 수평 변위는 2.82m다. Unity 프리뷰에서 세 클립을 이어 두 각도로 촬영했다. [30fps 영상](evidence/mimic/Mimic_Lili_Rescue_30fps.mp4)

실제 TPS 카메라에서 접근할 때 다리의 실루엣이 보이는지, 뱉기에서 기절 루프로 넘어갈 때 위치가 튀지 않는지는 사용자 테스트 대기다.

공중에서 릴리의 몸이 일자로 굳고 착지 직전부터 누워 보인다는 피드백에 따라 방출 후의 자세를 다시 잡았다. 뒤로 튕겨 날아간 배우가 접촉 뒤에도 다리가 돌아간 경험, 정점에서 앞선 다리와 뒤따르는 다리가 서로 다른 방향으로 움직이는 애니메이터의 분석을 참고했다. [배우 Alex Armbruster 인터뷰](https://matthewtoffolo.com/2017/01/22/interview-with-stunt-performer-alex-armbruster-suicide-squad-x-men-days-of-future-paste/) · [Jason Martinsen의 공중 자세·착지 분석](https://www.animationmentor.com/blog/tutorial-animate-a-jump-and-land/)

81·85프레임에서는 골반이 돌아가며 한쪽 무릎이 몸 앞으로 접힌다. 95–108프레임에는 한쪽 장화가 올라간 채 몸이 옆으로 말렸다가 다리가 차례로 내려온다. 평면 기준 첫 접촉은 99프레임 재킷이다. 장화의 최저점은 이때 바닥 위 7.3cm에서 101프레임 18.7cm로 더 올랐다가 108프레임 4mm로 내려온다. 75–151프레임의 릴리 스킨 메시 정점을 매 프레임 검사해 평면 관통이 없음을 확인했다. 수정 전 사선, 수정 후 사선, 수정 후 측면을 같은 프레임에서 비교했다. [공중·착지 수정 전후 6컷](evidence/mimic/Mimic_Lili_Rescue_Unity.png)

방출할 때 펴진 채 고정되던 양손에 손목과 손가락 마디별 움직임을 추가했다. 104프레임에는 바닥을 짚는 왼손이 펴지고 오른손은 굽힌 채 따라온다. 기절 자세에서는 손가락이 느슨하게 굽는다. Unity에서 5프레임 간격으로 샘플링해 양손의 손가락 본 30개 모두 회전함을 확인했다. [손 확대 영상](evidence/mimic/Mimic_Lili_Rescue_Hands_30fps.mp4) · [손 자세 수정 전후](evidence/mimic/Mimic_Lili_Rescue_Hands.png)

### River Basin 4km 첫 동료 배치

현재 배치는 [시작의 마을 동굴](river-basin-starter-cave.md)에 있다. 아래 좌표와 화면은 이전 길가 배치 검증 기록이다.

현재 연출은 **엎드린 릴리 발견 → 플레이어가 살핌 → 릴리가 눈을 뜨고 팔로 상체를 일으킴 → 동행 대화 → 첫 동료 안내** 순이다. 기절 루프 끝에서 2초짜리 `Recover`를 시작한다. 몸을 일으킨 뒤에는 마지막 자세를 유지하고, 대화는 릴리의 위치에 둔 배우를 카메라 상대로 사용한다. [기절·회복 두 시점](evidence/mimic/Mimic_Lili_Recover_Unity.png) · [월드의 기절 자세](evidence/mimic/RiverBasin_Lili_Rescue_Prone.png)

이번 수정본의 프리팹 연결 EditMode 검사는 1/1 통과했다(작업 ID `77a3c49a927d47fe89924bbe70a561c5`). 격리된 라온 새 게임에서 두 번째 상호작용으로 회복과 대화를 시작했다. 대화를 취소하고 미영입인 것을 확인한 뒤 다시 말을 걸었다. 네 줄을 끝까지 진행하니 로스터가 라온·릴리가 되고 첫 동료 안내가 한 번 표시됐다. 전투 승리는 테스트용 처치 명령으로 진행했다. 두 번째 격리 세션에서는 이 대화 네 줄의 시선 높이를 0.75m 낮춘 측면 투샷으로 확인했다. 첫 줄과 셋째 줄에서 이름판 위로 릴리 얼굴과 상체, 라온이 함께 보인다. [첫 대사](evidence/mimic/RiverBasin_Lili_Rescue_Dialogue.png) · [동행 요청](evidence/mimic/RiverBasin_Lili_Rescue_Dialogue_Join.png) · [합류 화면](evidence/mimic/RiverBasin_Lili_Rescue_Joined.png)

시작 마을의 북서쪽 큰길에서 첫 굽이를 지난 왼쪽 노견에 배치했다. 위치는 (2231, 38.51212, 1080), 회전은 Y축 45°다. 도로 중심에서 7.6m, 가장 가까운 첫 의뢰 몬스터에서 36.4m 떨어져 있다. 배치 중심의 지형 경사는 0.78°다. 실제 RiverBasin4km 씬의 RuntimePlacementLoader가 읽는 배치 SO에 프리팹 1개를 등록했다. [월드 배치 데이터](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset) · [구조 프리팹](../../Assets/03.Prefabs/Story/Story_RiverBasin_LiliMimicRescue.prefab)

라온 또는 아린 한 명으로 출발하면 14m 안에서 릴리의 “도와줘!”가 보인다. 상자에 상호작용하면 도움말이 사라지고, 방출 클립 뒤에 기절한 릴리와 전투용 미믹이 남는다. 미믹이 죽으면 릴리 곁에서 다시 상호작용할 수 있다. 릴리가 회복하고 네 마디 대화가 끝나면 기존 파티 서비스로 영입한다. 대화를 취소하면 다시 말을 걸 수 있고, 승리 후 영입 전 저장을 복원하면 전투를 끝낸 상태에서 릴리를 다시 살필 수 있다. [실제 합류 대화](../../Assets/10.Datas/Dialogue/RiverBasinOpening/DLG_RiverBasin_LiliMimicRescue.asset) 릴리를 이미 보유한 슬롯에서는 포획 연출을 숨긴다. 방출 중 저장한 슬롯은 접근할 때 전투부터 복원한다. [구조 진행 코드](../../Assets/02.Scripts/Gameplay/Encounter/Recruitment/MimicRescueEncounter.cs)

새 게임 확인은 타이틀에서 시작한다. 월드 씬을 Editor에서 직접 실행할 때는 편의 기능이 전체 캐릭터를 보유 처리해 구조 연출을 숨긴다. 릴리 미보유 상태에서 말풍선과 상호작용을 확인하고, 방출 도중 물러나도 미믹이 플레이어를 노리는지, 릴리는 엎드려 있는지 확인한다. 미믹을 쓰러뜨린 뒤 릴리에게 말을 걸고 상체가 올라가는지, 대화를 취소해도 영입되지 않는지, 끝까지 이야기했을 때 첫 동료 안내와 릴리 교체가 가능한지 확인한다. 완료 후 별도 슬롯으로 저장·재진입해 구조가 반복되지 않는지 확인한다.

대화 추가 전 배치본 검증 이력. Unity EditMode의 배치·감지 검사 20/20 통과(작업 ID `436e50db84824d7e9e207bf5f2130477`). Editor Play Mode에서 타이틀 새 게임 경로로 라온을 생성하고 RiverBasin4km에서 말풍선과 상호작용 가능 상태를 확인했다. 플레이어를 인자로 상호작용 메서드를 호출해 방출, 실제 전투 미믹 1개 생성, 기절 루프와 연출용 미믹 숨김을 확인했다. 생성한 미믹의 사망 처리를 호출하자 릴리 보유와 첫 동료 안내, 세 진행 플래그를 확인했다. 합류 기록이 먼저 복원되고 로스터가 늦게 적용되는 경우에는 기존 영입 API로 보유 상태를 맞춘다. 실물 입력·일반 공격 처치·디스크 저장 왕복은 사용자 테스트 대기다. [실제 월드 화면](evidence/mimic/RiverBasin_Lili_Rescue_World.png)

### 전투용 모델


- Astra 아티스트가 Blender MCP 5.2.2로 메시·스킨·7개 클립을 제작했다. 검은 철띠와 판자, 이빨은 메시로 만들고 표면에는 ImageGen 아틀라스를 적용했다. [편집 원본](../../Tools/ArtSource/Mimic/Mimic_Final.blend) · [텍스처 원본](../../Tools/ArtSource/Mimic/Mimic_Atlas.png)
- FBX 재임포트에서 35,364삼각형, 본 10개, 30fps 클립 7개를 확인했다. 혀끝은 18프레임에 몸통 중심에서 전방 2.378m, 바닥에서 0.576m에 닿는다. 몸통박치기는 25프레임까지 1.50m 전진한다. [Blender 실측](evidence/mimic/Blender_FBX_QA.json)
- 자세 확인 [위장](evidence/mimic/Disguise.png) · [공개](evidence/mimic/Reveal.png) · [도약](evidence/mimic/Hop.png) · [혀 채찍](evidence/mimic/TongueLash.png) · [깨물기](evidence/mimic/Bite.png) · [몸통박치기](evidence/mimic/BodySlam.png)
- Unity Generic 모델에서 7개 클립과 아바타, URP 재질 7개를 로드했다. 위장, 전투 대기, 도약을 루프로 지정했다. 아바타 루트는 `MimicRoot`다. 수동 PlayableGraph를 30fps로 평가해 몸통박치기 20프레임 0.99m, 25프레임과 마지막 프레임 1.50m의 +Z 이동 및 피치·수직 이동 0을 확인했다. [Unity FBX](../../Assets/08.Models/Characters/Mimic/Mimic.fbx)
- 적용 화면은 Unity 격리 프리뷰에서 클립을 샘플링하고 스킨을 베이크해 촬영했다. [위장](evidence/mimic/Unity_Disguise.png) · [공개](evidence/mimic/Unity_Reveal.png) · [혀 채찍](evidence/mimic/Unity_TongueLash.png)

## Unity 전투 연결

- 액터 ID `Mimic`을 기존 ActorDatabase에 등록했다. 저장된 프리팹·정의·BT를 Unity에서 다시 로드해 참조, Missing Script 0개, 3종 Ability와 본 부착 판정 8개를 확인했다. Rules JSON의 최종 수정본을 재임포트하며 BT의 GUID를 유지했다. [프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_Mimic.prefab) · [액터 정의](../../Assets/10.Datas/Actor/DataBase/Mimic.asset) · [BT 원본](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/EnemyBehavior_Mimic.json)
- 순찰하지 않으며 시야가 열리고 2.4m 안으로 들어온 대상을 탐지한다. 위장용 Idle, 공개용 Reveal, 전투 대기와 도약은 각각 전용 클립이다. 깨물기 12–15프레임, 혀 채찍 16–20프레임, 몸통박치기 20–25프레임에 각 공격의 판정 볼륨을 연다.
- Unity 컴파일 후 생성 도구를 실행했다. BT JSON strict 오류·경고 0개, EditMode `EnemyDetectionTests` 18/18 통과. 해당 검사에 일반 감지와 외부 어그로 모두에 대해 범위 밖을 거절하고 가까운 대상은 획득하는 새 사례가 포함된다.
- 격리 Editor Play Mode에서 4.5m 외부 어그로 거절과 정지, 2.1m 감지, 공개 모션 약 1.17초, 전투 대기, 도약 추격과 3종 공격 진입을 확인했다. 1.05m 시나리오에서 깨물기 판정이 0.418초에 열린 프레임을 기록했다. 실제 플레이어의 피해 타이밍과 TPS 전투 감각은 사용자 테스트 대기다. [Play Mode 기록](evidence/mimic/Unity_RuntimeSmoke.txt)
- 제작 중간 FBX와 초기 Blender 사본은 최종 에셋 검증 후 정리했다. 편집용 최종 Blender 원본, ImageGen 원본, Unity 임포트 파일과 각 메타를 보존했다.

## 전용 피격·사망 모션

- Astra가 Blender MCP에서 기존 리그를 복제해 `Mimic_Hurt`와 `Mimic_Die`를 저작했다. 격리 MCP 내보내기 응답이 시간 초과되어 복제본을 Blender에서 별도로 내보냈다. 원본 전투용 Blender·FBX·메타의 SHA-256은 작업 전과 일치한다. [편집 원본](../../Tools/ArtSource/Mimic/Mimic_Reactions.blend) · [Unity 임포트 FBX](../../Assets/08.Models/Characters/Mimic/Mimic_Reactions.fbx)
- Hurt는 30fps 기준 4프레임에 몸통·뚜껑의 반동이 가장 크고 16프레임(0.533초)에 전투 대기 자세로 돌아온다. Die는 21프레임에 상자 옆면이 바닥에 닿고 40–46프레임에 멎는다. 전체 길이는 1.533초다. [피격 정점](evidence/mimic/Blender_Mimic_Hurt_4.png) · [사망 접지](evidence/mimic/Blender_Mimic_Die_21.png) · [사망 최종 자세](evidence/mimic/Blender_Mimic_Die_46.png)
- `Mimic_Motions`의 전후좌우 피격과 넉백 슬롯에 Hurt를, 사망 슬롯에 Die를 연결했다. 일반 피격 오버레이는 프리팹 마스크를 통해 몸통·뚜껑·혀에 적용된다. 두 모션 모두 한 번 재생하고 기존 상태 종료 처리를 따른다. [상태 모션 매핑](../../Assets/10.Datas/Actor/Enemy/Mimic/Mimic_Motions.asset) · [프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_Mimic.prefab) · [피격 마스크](../../Assets/10.Datas/Actor/Enemy/Mimic/Mimic_Hurt.mask)
- Unity Editor에서 액터 정의 → 전투 프리팹 → 모션 슬롯과 두 클립을 다시 로드했다. 격리 프리뷰에서 실제 프리팹의 두 클립을 30fps로 샘플링했다. 두 클립의 액터 루트 이동·회전은 0이며 스킨 메시의 최저점은 지면 위 3mm였다. 몸통 회전 변화는 Hurt 15.3°, Die 87.1°였다. [Unity 피격 프리뷰](evidence/mimic/Unity_Mimic_Hurt.png)
- 연결과 프리뷰 검증 뒤 Unity Editor에서 다른 작업의 Play 세션이 실행 중이었다. 이번 작업의 Editor Play Mode 전투 검증은 미수행이며 실제 TPS 시점의 확인은 사용자 테스트 대기다. 평지에서 기본 공격과 마무리 일격으로 MI04–MI05를 확인한다.

## 사용자 플레이 검증

전투 테스트 환경의 평지에 미믹 하나를 배치한다. 플레이어 캐릭터와 카메라가 정상 초기화된 상태에서 각 항목을 별도로 실행한다. 소환 위치와 방향을 제외한 프리팹 설정은 기본값을 사용한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| MI01 위장·공개 | 3m 밖에서 정면과 후면에 잠시 서면 닫힌 상자가 가만히 있다. 2.4m 안으로 들어가면 입을 여는 동작이 한 번 재생된다. 약 1.17초간 공개가 끝날 때까지 추격·공격이 시작되지 않는다. |
| MI02 벽과 추격 | 얇은 벽으로 사이를 가리고 접근한다. 직접 시야가 열릴 때까지 위장한다. 공개 뒤 거리를 벌리면 도약으로 따라오고, 착지할 때 땅을 지나치게 미끄러지거나 파고들지 않는다. |
| MI03 공격 | 가까운 거리의 깨물기, 중거리의 혀 채찍과 몸통박치기를 각각 확인한다. 입·혀·몸이 닿는 순간과 피해 시점이 일치하며 한 공격에 피해가 중복되지 않는다. 몸통박치기는 예비 동작 후 앞쪽으로 나와 착지한다. |
| MI04 피격 | 위장이 풀린 미믹에게 치명타가 아닌 기본 공격을 한 번 맞힌다. 상자와 뚜껑이 짧게 반동하고 혀가 뒤따른다. 반동 후 미믹의 대기·이동이 이어지며 상자가 순간이동하거나 지면에 파묻히지 않는다. |
| MI05 사망 | 같은 미믹에게 마무리 일격을 가한다. 사망 모션이 한 번 재생되어 옆면으로 쓰러지고, 자세가 멎은 뒤 정리된다. 연속 피격 직후에도 피격 자세에서 사망으로 전환되며 되돌아 서거나 반복하지 않는다. |

`항목 ID / 통과·실패·미수행 / 실제 결과 / 화면 또는 로그` 형식으로 기록한다. 실제 TPS 시점의 미술과 공격 예비 동작 판정은 사용자 테스트 대기다.
