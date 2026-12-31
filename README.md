# ⚔️ UPlayground

Unity 6 기반 싱글플레이 TPS 액션 게임 개인 개발 프로젝트입니다. 4인 파티를 교대하며 싸우는 전투와 오픈월드 탐험을 만들고 있습니다.

> 개발 중인 프로젝트이며, 기능과 콘텐츠는 계속 바뀝니다.

![동료와 함께 골렘을 상대하는 파티 전투](docs/images/readme/party-battle.jpg)

<br>

## 📷 인게임 화면

### 무기별 전투

| 카타나 | 대검 |
|:---:|:---:|
| ![카타나 전투](docs/images/readme/weapon-katana.jpg) | ![대검 전투](docs/images/readme/weapon-greatsword.jpg) |
| **검과 방패** | **쌍검** |
| ![검과 방패 전투](docs/images/readme/weapon-sword-shield.jpg) | ![쌍검 전투](docs/images/readme/weapon-dual-blades.jpg) |
| **양날도끼** | **창** |
| ![양날도끼 전투](docs/images/readme/weapon-double-axe.jpg) | ![창 전투](docs/images/readme/weapon-spear.jpg) |
| **활** | **지팡이** |
| ![활 전투](docs/images/readme/weapon-bow.jpg) | ![지팡이 전투](docs/images/readme/weapon-staff.jpg) |

### 마을

| 전경 | 기와집 |
|:---:|:---:|
| ![시작 마을 전경](docs/images/readme/village.jpg) | ![마을의 기와집](docs/images/readme/village-hanok.jpg) |

<br>

## 📌 프로젝트 개요

| 항목 | 내용 |
|------|------|
| **엔진** | Unity 6 (6000.3.21f1) |
| **렌더 파이프라인** | URP 17.3 |
| **장르** | 싱글플레이 3인칭 액션 |
| **본편 월드** | RiverBasin4km (강 유역을 배경으로 한 4km 오픈월드) |

<br>

## 🎮 주요 기능

### 전투
- **무기 9종**: 검과 방패, 대검, 카타나, 쌍검, 양날도끼, 창, 채찍, 활, 지팡이
- 무기별 기본·강공격 콤보, 모으기 공격, 점프·대시 공격, 고유 기술과 자원
- 스킬 4슬롯과 궁극기(오의), 전용 카메라·컷인 연출
- 회피, 대시, 가드·패리, 록온, 브레이크와 마무리 연계
- 히트스톱, 카메라 셰이크, 피격 반응, 무기 궤적과 타격 VFX·사운드
- 범위 공격 바닥 예고, 투사체 시스템

### 파티
- 청운·묵화 중 주인공을 골라 시작
- 조작 캐릭터 1명과 동료 3명이 함께 싸우며, 전투 중 교대
- 동료는 상황에 따라 장판 회피, 구조, 시전 저지, 치유·보호를 판단
- 브레이크 상태에서 동료를 불러 협공

### 적과 보스
- Behavior Tree 기반 AI (지상·비행)
- 감지, 조사, 순찰, 추격, 견제, 반격, 복귀 행동
- 흑기사, 그리핀, 드래곤, 드라이어드, 샌드웜, 미믹 등 전용 보스 패턴

### 월드와 탐험
- 마을, 성채, 항구, 숲, 호수, 늪, 설산, 사막 지역
- 달리기, 점프, 활공, 수영, 낙하 피해
- 낮밤과 날씨, 지도 탐험 안개, 퀘스트 길안내
- 퍼즐, 미궁, 채집, 휴식 지점, 몬스터 재출현

### 성장과 콘텐츠
- 캐릭터 성장과 스킬 트리
- 퀘스트, 분기 대화, 스토리 진행
- 인벤토리, 장비, 제작, 상점, 드롭 아이템
- 펫, 몬스터 도감, NPC 생활 행동
- 저장과 불러오기, 키보드·마우스 및 게임패드 지원

<br>

## 🛠️ 사용 기술

| 플러그인 | 용도 |
|----------|------|
| **Animancer Pro V8** | 코드 기반 애니메이션 제어, MotionSet 타임라인 |
| **Kinematic Character Controller** | Kinematic 방식 캐릭터 이동 |
| **MagicaCloth2** | 의상·머리카락 시뮬레이션 |
| **Addressables** | 런타임 에셋 로딩 |
| **lilToon** | 캐릭터 툰 셰이더 |
| **Input System** | 입력 처리 |
| **UniTask** | 비동기 처리 |

<br>

## 🏗️ 아키텍처

### 모듈 구성

asmdef로 모듈 경계를 나눕니다. `Core`·`Data`·`Contracts` 위에 `Ability`, `MotionSet`, `Camera`, `Actor`, `UI`, `FlowGraph`, `WorldBuilder`가 올라갑니다.

- `Data`는 매니저·액터·카메라·UI 구현을 참조하지 않습니다.
- 하위 모듈은 매니저 싱글톤 대신 서비스 계약(`Svc`, `ActorSvc`, `UISvc`)을 사용합니다.
- 카메라 모듈은 `ICameraRuntimeAdapter`를 통해서만 게임과 연결됩니다.

### 매니저 시스템

`GameManager`가 서브 매니저를 정해진 순서로 등록하고 초기화합니다. 각 매니저는 `IManager` 생명주기를 따릅니다.

| 분류 | 예 |
|------|----|
| 기반 | Save, Input, Asset, Settings, Sound, Scene, Event |
| 화면과 연출 | UI, Camera, CinematicStage |
| 액터와 전투 | GameObject, ActorSpawn, ActorSimulation, AgentTick, Projectile, GameCombat, Party, Pet |
| 콘텐츠 | Item, Inventory, Merchant, Reward, Recipe, Quest, Dialogue, Story, FlowGraph |
| 월드 | GameTime, WorldState, WorldLighting, MapExploration, MonsterRespawn |

### 액터 계층

```
GameActor
├── PlayerActor          // 조작 캐릭터 (partial 클래스로 역할 분리)
├── CompanionActor       // 동료
├── MonsterActor         // 적
├── NpcActor             // NPC
├── PetActor             // 펫
└── GatheringActor · ItemActor · DropItemActor · RestPointActor 등
```

### 상태 머신

KCC의 `ICharacterController`와 결합한 상태 머신입니다. 각 상태가 `UpdateVelocity`, `UpdateRotation` 콜백을 구현해 이동과 회전을 직접 제어합니다.

```
GameActorState
├── PlayerActorState     // 이동, 공격, 회피, 가드, 피격, 활공, 수영, 대화 등
├── EnemyActorState      // 순찰, 추격, 공격, 회피, 비행, 경직, 넘어짐 등
└── NpcActorState
```

### 전투 데이터

전투는 세 가지 역할로 나눕니다.

| 역할 | 담당 |
|------|------|
| **판단** | Behavior Tree |
| **수치** | Gameplay Ability System (`AbilitySetSO`, `GameplayAbilitySO`, `GameplayEffectSO`) |
| **타이밍** | MotionSet 타임라인과 MotionEvent (타격 판정, VFX, 사운드, 카메라) |

밸런스와 연출 수치는 `Assets/10.Datas/`의 ScriptableObject에서 관리합니다.

<br>

## 🧰 자체 제작 도구

- MotionSet 타임라인 에디터 (히트박스 표시, 프레임 데이터)
- Behavior Tree 에디터와 런타임 디버그 표시
- 밸런스 도구 (일괄 검증, 시뮬레이션, CSV 왕복)
- FlowGraph 노드 에디터
- WorldBuilder (지형, 수계, 식생, 자동 배치, 스트리밍)
- 빌드 매니저, Play 중 코드 재적용(Hot Reload)

<br>

## 📁 폴더 구조

```
Assets/
├── 01.Scenes/              # 씬
├── 02.Scripts/             # 소스 코드
│   ├── Ability/            # Gameplay Ability System
│   ├── Camera/             # 카메라 모듈
│   ├── Contracts/          # 모듈 간 서비스 계약
│   ├── Core/               # 공통 기반
│   ├── Data/               # ScriptableObject 정의, Enum
│   ├── FlowGraph/          # 게임 흐름 노드 그래프
│   ├── GameActor/          # 액터, 상태, 전투, AI
│   ├── Gameplay/           # 조우, 상호작용, 트리거, 월드
│   ├── Manager/            # 매니저
│   ├── MotionSet/          # 모션 타임라인
│   ├── Story/              # 대화
│   ├── UI/                 # UI
│   └── WorldBuilder/       # 월드 제작 도구
├── 03.Prefabs/             # 프리팹
├── 10.Datas/               # ScriptableObject 데이터
├── Tests/                  # EditMode · PlayMode 테스트
├── WorldBuilder/           # 월드 데이터와 본편 씬
└── ExternalAssets/         # 외부 에셋
docs/                       # 작업 현황과 설계 문서
Tools/                      # 제작·검증 도구
```

문서는 [작업 위키](docs/wiki/README.md)에서 주제별로 찾을 수 있습니다.

<br>

## ⚙️ 실행 환경

- Unity 6000.3.21f1
- 시작 씬: `Assets/01.Scenes/GameLogic/Boot.unity`

외부 에셋과 일부 아트 파일은 Git에 포함되지 않으므로, 이 저장소만 받아서는 게임이 온전히 실행되지 않습니다.

<br>

## 📜 라이선스

사용된 외부 에셋은 각 에셋의 라이선스를 따릅니다. 에셋은 별도 private 저장소에서 관리합니다.
