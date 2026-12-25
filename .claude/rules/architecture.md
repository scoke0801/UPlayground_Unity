---
paths:
  - "Assets/02.Scripts/**"
  - "Assets/Tests/**"
---

# 구조 경계와 함정

코드를 읽으면 알 수 있는 매니저 목록, 상태 목록, enum 값은 적지 않는다. 여기에는 어기면 조용히 깨지는 것만 둔다. 모듈 분리의 배경은 [모듈화 계획](../../Assets/docs/Complete/ASMDEF_MODULARIZATION_PLAN.md)에 있다.

## 모듈

- `Core`·`Data`·`Contracts` 위에 `Ability.Core`, `Camera`, `Actor`, `UI`, `FlowGraph`가 있다. Data는 Manager·Actor·Camera·UI 구현을 참조하지 않는다. `Ability.Core`는 프로젝트 타입을 참조하지 않고 `Ability.UPlayGround`가 연결한다.
- 하위 모듈에 `SomeManager.Instance` 의존을 새로 넣지 않는다. Actor와 공용 소비자는 `Svc`/`ActorSvc`, UI는 `UISvc`를 쓴다.
- `GameManager.RegisterManager`가 `IGameService` 계약을 `Services`에 자동 등록한다. `Services.Get<T>()`는 만들지 않고 경고만 낸다. 초기화 전 `Awake` 접근 경고가 나오면 조회를 늦추거나 초기화 순서를 고친다.
- `UnityEditor`를 쓰는 코드는 모듈별 `Editor` asmdef나 `Assets/02.Scripts/Editor/`에 둔다.

## 직렬화와 저장 데이터

- 스크립트를 옮길 때 `.meta`를 함께 옮긴다. 빠뜨리면 프리팹 연결이 끊긴다.
- `[SerializeReference]` 이벤트 클래스(MotionEvent, Ultimate, FlowNode)를 다른 어셈블리로 옮기면 `[MovedFrom(true, sourceAssembly: "이전 어셈블리")]`를 유지한다. 누락하면 에셋의 이벤트와 VFX 참조가 사라진다.
- MotionSet·Ultimate·프리팹에 오류가 있는 상태로 에셋을 저장하지 않는다. 컴파일과 타입 매핑을 먼저 복구한다.
- 캐릭터 enum 이름은 바뀌었지만 옛 이름(`Bokusei`, `Honoka` 등)의 세이브를 `CharacterActorTypeUtility.TryParsePersistentName`이 변환한다. 스킬트리 노드 ID(`Bokusei.*`, `Honoka.*`)는 저장 식별자이므로 바꾸지 않는다.

## 카메라

- Camera 모듈 안에서는 `Svc.*`, `IWorldActor`, 구체 설정·전투 서비스를 쓰지 않는다. 외부 연결은 `ICameraRuntimeAdapter`를 거치고 구현은 `Manager/Camera/UPlayGroundCameraRuntimeAdapter.cs`에 둔다. `GameManager`가 `CameraManager` 초기화 전에 어댑터를 설정한다. Actor의 기존 `CameraManager.Instance` 사용은 의도된 예외다. [이식 가이드](../../Assets/docs/guide/CAMERA_MODULE_PORTABILITY_GUIDE.md)
- 새 환경 오브젝트의 가림 처리는 기본이 Fade다. Solid와 '지붕 제공'은 `Assets/10.Datas/Camera/CameraOccluderNameRules.asset`의 이름 규칙으로 정한다. 프리팹·씬에 `CameraOccluder`를 심지 않는다. [가림 가이드](../../Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md)

## 액터와 상태

- 상태 클래스가 KCC 콜백(`UpdateVelocity`, `UpdateRotation` 등)을 직접 구현한다. `ActorMovementController`는 현재 상태에 위임만 한다.
- `PlayerActor`와 `PlayerCombat`은 여러 partial 파일로 나뉜다. 고치기 전에 관련 partial을 함께 본다.
- 히트스톱, 바이탈 오브, 방어 성공·레벨업 피드백은 매니저가 아니라 `GameCombatManager` 아래 핸들러(`Manager/Handler/Combat/`)다.
- `VitalOrbActor`는 `GameActor`가 아니다.
- `ActorStatSO`가 액터 스탯의 단일 소스다. 제거된 `EnemyStatsSO`를 되살리지 않는다.
