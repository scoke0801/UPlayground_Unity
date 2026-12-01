# 미믹 제작 상태

- 설계 정본은 [미믹 설계](../../Assets/docs/design/combat/monster/MIMIC_DESIGN.md)에서 관리한다.
- 2026-11-30 ImageGen 콘셉트 시안을 제작했다. 닫힌 위장 자세, 열린 공개 자세와 공격 3종을 한 장에 담았다. [콘셉트 원본](evidence/mimic/concept.png)

## 모델·모션

- Astra 아티스트가 Blender MCP 5.2.2로 메시·스킨·7개 클립을 제작했다. 검은 철띠와 판자, 이빨은 메시로 만들고 표면에는 ImageGen 아틀라스를 적용했다. [편집 원본](../../Tools/ArtSource/Mimic/Mimic_Final.blend) · [텍스처 원본](../../Tools/ArtSource/Mimic/Mimic_Atlas.png)
- FBX 재임포트에서 35,364삼각형, 본 10개, 30fps 클립 7개를 확인했다. 혀끝은 18프레임에 몸통 중심에서 전방 2.378m, 바닥에서 0.576m에 닿는다. 몸통박치기는 25프레임까지 1.50m 전진한다. [Blender 실측](evidence/mimic/Blender_FBX_QA.json)
- 자세 확인 [위장](evidence/mimic/Disguise.png) · [공개](evidence/mimic/Reveal.png) · [도약](evidence/mimic/Hop.png) · [혀 채찍](evidence/mimic/TongueLash.png) · [깨물기](evidence/mimic/Bite.png) · [몸통박치기](evidence/mimic/BodySlam.png)
- Unity Generic 모델에서 7개 클립과 아바타, URP 재질 7개를 로드했다. 위장, 전투 대기, 도약을 루프로 지정했다. 아바타 루트는 `MimicRoot`다. 수동 PlayableGraph를 30fps로 평가해 몸통박치기 20프레임 0.99m, 25프레임과 마지막 프레임 1.50m의 +Z 이동 및 피치·수직 이동 0을 확인했다. [Unity FBX](../../Assets/08.Models/Characters/Mimic/Mimic.fbx)
- 적용 화면은 Unity 격리 프리뷰에서 클립을 샘플링하고 스킨을 베이크해 촬영했다. [위장](evidence/mimic/Unity_Disguise.png) · [공개](evidence/mimic/Unity_Reveal.png) · [혀 채찍](evidence/mimic/Unity_TongueLash.png)

## Unity 전투 연결

- 액터 ID `Mimic`을 기존 ActorDatabase에 등록했다. 저장된 프리팹·정의·BT를 Unity에서 다시 로드해 참조, Missing Script 0개, 3종 Ability와 본 부착 판정 8개를 확인했다. Rules JSON의 최종 수정본을 재임포트하며 BT의 GUID를 유지했다. [프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_Mimic.prefab) · [액터 정의](../../Assets/10.Datas/Actor/DataBase/Mimic.asset) · [BT 원본](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/EnemyBehavior_Mimic.json)
- 순찰하지 않으며 시야가 열리고 2.4m 안으로 들어온 대상을 탐지한다. 위장용 Idle, 공개용 Reveal, 전투 대기와 도약은 각각 전용 클립이다. 깨물기 12–15프레임, 혀 채찍 16–20프레임, 몸통박치기 20–25프레임에 각 공격의 판정 볼륨을 연다. 피격·사망은 기존 상태의 대체 동작을 사용한다.
- Unity 컴파일 후 생성 도구를 실행했다. BT JSON strict 오류·경고 0개, EditMode `EnemyDetectionTests` 18/18 통과. 해당 검사에 일반 감지와 외부 어그로 모두에 대해 범위 밖을 거절하고 가까운 대상은 획득하는 새 사례가 포함된다.
- 격리 Editor Play Mode에서 4.5m 외부 어그로 거절과 정지, 2.1m 감지, 공개 모션 약 1.17초, 전투 대기, 도약 추격과 3종 공격 진입을 확인했다. 1.05m 시나리오에서 깨물기 판정이 0.418초에 열린 프레임을 기록했다. 실제 플레이어의 피해 타이밍과 TPS 전투 감각은 사용자 테스트 대기다. [Play Mode 기록](evidence/mimic/Unity_RuntimeSmoke.txt)
- 제작 중간 FBX와 초기 Blender 사본은 최종 에셋 검증 후 정리했다. 편집용 최종 Blender 원본, ImageGen 원본, Unity 임포트 파일과 각 메타를 보존했다.

## 사용자 플레이 검증

전투 테스트 환경의 평지에 미믹 하나를 배치한다. 플레이어 캐릭터와 카메라가 정상 초기화된 상태에서 각 항목을 별도로 실행한다. 소환 위치와 방향을 제외한 프리팹 설정은 기본값을 사용한다.

| 항목 | 실행과 기대 결과 |
|---|---|
| MI01 위장·공개 | 3m 밖에서 정면과 후면에 잠시 서면 닫힌 상자가 가만히 있다. 2.4m 안으로 들어가면 입을 여는 동작이 한 번 재생된다. 약 1.17초간 공개가 끝날 때까지 추격·공격이 시작되지 않는다. |
| MI02 벽과 추격 | 얇은 벽으로 사이를 가리고 접근한다. 직접 시야가 열릴 때까지 위장한다. 공개 뒤 거리를 벌리면 도약으로 따라오고, 착지할 때 땅을 지나치게 미끄러지거나 파고들지 않는다. |
| MI03 공격 | 가까운 거리의 깨물기, 중거리의 혀 채찍과 몸통박치기를 각각 확인한다. 입·혀·몸이 닿는 순간과 피해 시점이 일치하며 한 공격에 피해가 중복되지 않는다. 몸통박치기는 예비 동작 후 앞쪽으로 나와 착지한다. |

`항목 ID / 통과·실패·미수행 / 실제 결과 / 화면 또는 로그` 형식으로 기록한다. 실제 TPS 시점의 미술과 공격 예비 동작 판정은 사용자 테스트 대기다.
