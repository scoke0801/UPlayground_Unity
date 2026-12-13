# Quaternius 에셋 적합성 조사

2026-12-09 기준. [월드와 아트 위키](../wiki/world-art.md)

무료판만 비교하려면 [Quaternius 무료 에셋 사진 비교](quaternius-free/index.html)를 연다. 공식 Standard 이미지에서 Props 94개, Nature 68개, Village 176개, Bestiary의 Imp·Puglin 2종을 확인했다. 물약병·두루마리·농산물 상자·숫돌 등 사진으로 식별되는 후보를 기존 Unity 화면과 짝지었다. 아래 표의 팩 전체 조사에 더한 무료판 확인 결과다.

공식 팩 구성·미리보기·가격을 프로젝트의 기존 에셋과 중앙 성채 저장 화면에 대조했다. 추천 기준은 플레이 카메라에서 소품의 용도가 읽히는지, 기존 재질과 형태가 어울리는지, 보정 작업에 비해 화면이 얼마나 좋아지는지다.

## 프로젝트 포함 및 Unity 확인

사용자가 선택한 세 팩의 공식 무료 Standard에서 Unity용 FBX와 텍스처를 가져왔다. 원본 라이선스는 각 팩의 `License_Standard.txt`에 있다. Unity에는 FBX 형식과 Unity용 노멀 맵을 선택했다.

| 팩 | 위치 | FBX | 텍스처 |
|---|---|---:|---:|
| Bestiary – Dungeon Monsters Kit | [ExternalAssets/Character](../../Assets/ExternalAssets/Character/Quaternius%20Bestiary%20-%20Dungeon%20Monsters%20Kit/) | 2 | 12 |
| Medieval Village MegaKit | [ExternalAssets/Environment](../../Assets/ExternalAssets/Environment/Quaternius%20Medieval%20Village%20MegaKit/) | 176 | 26 |
| Fantasy Props MegaKit | [ExternalAssets/Prop](../../Assets/ExternalAssets/Prop/Quaternius%20Fantasy%20Props%20MegaKit/) | 94 | 13 |

- Unity 6000.3.21f1에서 FBX 272개를 모두 GameObject로 로드했다. 메시 누락과 재질 슬롯 초과는 0건이다. 원본 ZIP과 FBX 해시가 272개 모두 일치했고, 추가 파일의 Unity 메타가 전부 생성됐다. Console의 재질 슬롯 오류 8건은 이번 팩의 첫 임포트 전에 기록됐다.
- Village의 덩굴 6개와 철제 울타리 2개는 기본 임포트에서 색상 텍스처를 가져오지 않았다. 제공 텍스처는 같은 팩에 포함돼 있다. Bestiary 2종은 액터로 연결했다([아래](#bestiary-imppuglin-액터-연결)).
- `ExternalAssets`는 기존 Git 제외 경로다. Bestiary는 QAL, Village와 Props는 CC0이다. [Bestiary](https://quaternius.itch.io/bestiary-dungeon-monsters-kit) · [Village](https://quaternius.itch.io/medieval-village-megakit) · [Props](https://quaternius.itch.io/fantasy-props-megakit)

## Bestiary Imp·Puglin 액터 연결

2026-12-11. 두 FBX를 Humanoid + Bake Axis Conversion으로 전환하고 노멀 맵 2장을 Normal map 유형으로 바꿨다(`ExternalAssets`라 임포트 설정은 Git에 남지 않는다. 다시 반입하면 이 설정을 먼저 맞춘다).

| 액터 ID | 표시 이름 | 비고 |
|---|---|---|
| `Imp` · `ImpGreen` · `ImpBlue` | 붉은·풀빛·푸른 임프 | 키 1.68m. 체력 110, 공격 18·22 |
| `Puglin` · `PuglinRed` · `PuglinBlue` | 풀빛·붉은·푸른 퍼글린 | 키 0.93m. 체력 70, 공격 12·14, 이동·사거리 축소 |

**지역 외형 8종**을 추가해 두 종의 등록 액터는 총 14종이다. [Unity 정면](evidence/external-creature-motions/bestiary-biomes.jpg)은 아래 표 순서, [후면](evidence/external-creature-motions/bestiary-biomes-rear.jpg)은 역순이다.

| 환경 | 액터 ID | 표시 이름과 특징 |
|---|---|---|
| 얼음 | `ImpFrost` · `PuglinFrost` | 서리 임프·서리 퍼글린. 흰 결정과 푸른 균열 |
| 늪지 | `ImpMarsh` · `PuglinMarsh` | 늪지 임프·늪지 퍼글린. 이끼와 주황 반점 |
| 강가 | `ImpRiver` · `PuglinRiver` | 여울 임프·여울 퍼글린. 청록 물결과 주홍 비늘 |
| 사막 | `ImpDune` · `PuglinDune` | 모래 임프·모래 퍼글린. 사암과 적갈색 띠 |

Quaternius Bestiary BaseColor 2를 내장 ImageGen으로 편집했다. [원본 8장과 프롬프트](../../ArtSource/ExternalCreatureMotions/BestiaryVariants/Biomes/prompts.md), [Blender MCP 검수 장면](../../ArtSource/ExternalCreatureMotions/BestiaryVariants/Biomes/Biomes.blend)을 보존했다. 아래 경로의 종별 Materials에 재질과 텍스처, DataBase에 정의, Monster에 Variant와 각 .meta를 추가했다. Git 제외 경로 주의사항은 신규분에도 적용된다.

Unity에서 8건의 ActorDatabase 단일 등록과 프리팹 양방향 연결, 렌더러 32개의 메시와 텍스처를 확인했다. Idle_Sword 0.3초 자세로 촬영했다. 월드 미배치이며 실제 지역 조명과 TPS 거리에서의 구분은 사용자 테스트 대기다.

### 지역형 전투 능력치

기존 6종은 유지했다. 지역형 8종은 약체 등급과 원종의 AbilitySet·모션·드롭·보상을 유지한다. [임프](../../Assets/10.Datas/Actor/Enemy/Imp/)와 [퍼글린](../../Assets/10.Datas/Actor/Enemy/Puglin/)에 각 ID별 MonsterProfile, MonsterScaling, AttributeProfile, BehaviorData, BreakGauge와 .meta를 두고 [액터 정의](../../Assets/10.Datas/Actor/DataBase/)에 연결했다. 이 경로는 Git 제외 대상이다. 전용 성장 곡선은 발급 시점의 기본 곡선을 복제해 약체 배율만 조절했으므로 공통 성장 곡선 변경 시 함께 비교한다.

| 액터 | 속성 | 1레벨 체력 | 공격 배율 | 강인도 | 브레이크 한도 | 예상 처치 시간(초) |
|---|---|---:|---:|---:|---:|---:|
| ImpFrost | 물 | 160 | 1.00 | 24 | 30 | 1.706 |
| ImpMarsh | 자연 | 148 | 1.04 | 18 | 45 | 1.531 |
| ImpRiver | 물 | 126 | 0.95 | 12 | 35 | 1.303 |
| ImpDune | 불 | 138 | 1.20 | 15 | 40 | 1.427 |
| PuglinFrost | 물 | 136 | 1.02 | 18 | 20 | 1.450 |
| PuglinMarsh | 자연 | 130 | 1.08 | 14 | 30 | 1.344 |
| PuglinRiver | 물 | 117 | 0.98 | 9 | 25 | 1.210 |
| PuglinDune | 불 | 122 | 1.24 | 11 | 28 | 1.262 |

- 서리는 방어 3%와 높은 강인도를 주고 추격 배율을 1.06으로 낮췄다. 브레이크 노출 시 받는 피해가 1.4배다. 늪지는 행동 대기 0.42~0.98초로 연속 압박한다. 여울은 추격 1.36배와 낮은 강인도로 선제 견제에 약하다. 모래는 빗나가면 기본 대기 0.85~1.65초에 1~1.6초를 더한다. 독·빙결 효과는 추가하지 않았다.
- Unity에서 MonsterStatBakeService로 산출한 최초 프로필과 MonsterStatCalculator의 1레벨 결과를 대조했다. 1·5·10·15·20·25·30·40·50레벨의 재스폰 공격력·강인도와 동레벨 예상 처치 시간 72건이 기준을 충족했다. ItemEconomyBalanceVerification.Analyze의 라온 기본 카타나 AbilitySet, 1.2초 간격·45초 분석, 강화 0단계, 밴드 1~3 실제 장비와 4~5 제안 장비, 브레이크·속성 상성 제외 조건이다. 약체 목표 1.5초 ±20%를 적용했다. MCP 응답이 끊겨 완료 시점에만 기록하는 계산 결과 파일로 확인했고, 디스크에서 고유 GUID 40개와 참조를 별도 대조했다.
- 사용자 테스트 대기. 동레벨 단독전에서 서리의 브레이크 보상, 늪지의 다음 공격 간격, 여울의 접근 중 경직, 모래의 헛손질 후 반격 가능 여부를 확인한다. 혼합 무리에서는 여울과 늪지가 동시에 접근할 때 회피 여유를 확인한다.

### 기본형과 강화 외형 4종

기본형 `Imp`와 `Puglin`을 유지하고 기존 변형 4종의 재질에서 `_BaseMap`만 교체했다. 풀빛 임프는 검은 줄무늬와 청동 장식, 푸른 임프는 얼음빛 무늬와 금테, 붉은 퍼글린은 불꽃과 화산암, 푸른 퍼글린은 비늘과 마름모 등무늬로 구별한다. 전투 수치와 월드 배치는 그대로다.

- Quaternius Bestiary의 BaseColor 2·3을 내장 ImageGen으로 편집했다. [제작 원본과 프롬프트](../../ArtSource/ExternalCreatureMotions/BestiaryVariants/prompts.md), [Blender MCP 앞뒤 검사 장면](../../ArtSource/ExternalCreatureMotions/BestiaryVariants/BestiaryVariants.blend)은 로컬 보관한다. [임프](../../Assets/10.Datas/Actor/Enemy/Imp/Materials/)와 [퍼글린](../../Assets/10.Datas/Actor/Enemy/Puglin/Materials/)의 `T_*_Champion.png` 4장과 각 .meta, 대응하는 기존 MAT 재질은 Git 제외 경로다.
- Unity 재임포트 후 4종의 스킨 렌더러 16개에서 메시와 1024×1024 텍스처 참조를 확인했다. 같은 조명과 Idle_Sword 0.3초 자세로 [변경 전](evidence/external-creature-motions/bestiary-before.jpg) · [적용 후](evidence/external-creature-motions/bestiary-unity.jpg) · [후면](evidence/external-creature-motions/bestiary-rear.jpg)을 비교했다. 아래 전투 검증은 외형 변경 전 기록이다. 새 외형의 실제 TPS 거리와 야간 가독성은 사용자 테스트 대기다.

- 모션은 스켈레톤 검병의 Humanoid 클립(대기·걷기·달리기·피격·사망·공격 2종)을 리타게팅했다. 전용 클립은 없다. Puglin 사망만 바닥 관통(0.28m)을 보정한 `Puglin_Death.anim`을 쓴다.
- 데이터는 `Assets/10.Datas/Actor/Enemy/{Imp,Puglin}/`, 프리팹은 `Assets/03.Prefabs/Actor/Monster/Monster_*.prefab`(색 변형은 Prefab Variant)이다. 수치는 스켈레톤 검병을 기준으로 한 초기값이다.
- **Git 주의:** 위 데이터·프리팹 경로는 `.gitignore` 대상이라 `git status`에 보이지 않는다. 커밋하려면 Ditch Dog처럼 `git add -f`가 필요하다. 추적되는 `ActorDatabase.asset`만 커밋하면 다른 작업 폴더에서 참조가 끊긴다.
- 확인함: Avatar 유효, +Z 정면, 6종 프리팹 외형과 공격 프레임의 무기 판정 위치(Editor 프리뷰), 액터·Ability 검사기에 새 에셋 오류 없음(아이콘·로컬라이즈 키 안내만), `MonsterAbilitySetIntegrationTests` 8개 통과(MotionKey 해석·AbilitySet 연결 포함), 격리 Play에서 Imp 소환 후 공격·걷기·달리기·피격 클립 재생.
- 격리 Play 재확인: Imp·Puglin 모두 플레이어에게 접근해 피해를 입혔다(Imp 전투 뒤 체력 120→102.2, Puglin 전투 중 85.6→58). 두 종의 사망은 `killNearby` 치트로 처치해 재생을 확인했다.
- 영상(Git 제외, 로컬 보관): `output/imp-puglin-video/imp-puglin-motion-preview.mp4`(6색 정렬과 모션 7종 Editor 렌더), `imp-puglin-gameplay.mp4`(실플레이).
- 미확인: 플레이어 공격으로 처치하는 흐름, 색 변형의 실플레이. 월드 배치, 도감 항목, 전용 드롭은 하지 않았다. 전투감·화면 품질은 `사용자 테스트 대기`.

## 선택한 외부 크리처 반입

| 모델 | 현재 상태 | 원본 위치 |
|---|---|---|
| Rotten Demon | FBX와 Unity용 원본 텍스처 32장, 제작자 README와 라이선스를 [ExternalAssets/Character](../../Assets/ExternalAssets/Character/Leonardo%20Alpire%20Rotten%20Demon/)에 배치했다. 컨트롤 리그가 들어 있는 [Blender 원본](../../ArtSource/RottenDemon/RottenDemon.blend)은 ArtSource에 보관했다. Unity에서 Generic 스킨과 URP Lit 재질 8개, 각막 투명 슬롯을 확인했다. | [itch.io Unity URP 패키지](https://leonardo-alpire.itch.io/rotten-demon) |
| Foe Creature | Unity MCP로 Asset Store 다운로드와 패키지 임포트를 실행했다. [ExternalAssets/Character](../../Assets/ExternalAssets/Character/Nomadic%20UV%20Foe%20Creature/)로 Unity 에셋을 이동해 원본 GUID와 프리팹·URP Lit 재질·Animator Controller 연결을 확인했다. 원본 임포트 설정은 Generic이며 Avatar는 할당돼 있지 않다. Idle·Attack·Run 클립이 포함된다. | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/creatures/foe-creature-355108) |
| Ditch Dog | [ExternalAssets/Character](../../Assets/ExternalAssets/Character/HighPolyDensity%20Ditch%20Dog/)에 Sketchfab 원본 FBX와 텍스처 42장 반입. URP 재질 6개에 BaseColor·Normal·AO를 연결했다. Unity에서 CombatIdle·Idle·Intimidate·SneakyWalk·Stunned 5개 클립을 확인했다. | [전달 ZIP](../전달용/ditch-dog-rigged-and-animated.zip) · [Sketchfab](https://sketchfab.com/3d-models/ditch-dog-rigged-and-animated-d3507ae804604930b1b8534d2ac1c0da) |
| Sakura Dragon | [ExternalAssets/Character](../../Assets/ExternalAssets/Character/DZTFIX%20KATSU%20Sakura%20Dragon/)에 모델·애니메이션 FBX 및 OpenGL 텍스처 20장 반입. 두 FBX에 BaseColor·Normal·Emission을 갖춘 URP 재질 4개를 연결했다. ARKit 포즈 1개를 포함한 클립 17개를 확인했다. | [전달 ZIP](../전달용/dragon_sakura_fbx.zip) · [Fab](https://www.fab.com/listings/4af98b46-6e54-4d22-93dc-0404cc4dc2d2) |

Foe Creature의 원본 클립 세 개를 Unity 격리 프리뷰의 동일 프리팹에 샘플링했다. 대기 22개, 공격 27개, 달리기 29개 트랜스폼에서 시작 자세와 표본 자세의 회전이 달라지는 것을 확인했다. 제작자 Roughness·Metallic 원본은 보관했으며 URP 매끈함 채널로 재패킹하지 않았다. 액터 연결과 배치 검증 결과는 아래에 있다.

### RiverBasin4km 액터 배치

2026-12-09. 현재 배치한 두 액터는 `RiverBasin_ExternalCreatureEncounters`가 별도 배치 데이터에서 읽는다. 플레이어가 수평 100m 이내에 접근하면 액터 ID로 생성한다. [RiverBasin4km 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [배치 데이터](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_ExternalCreatures.asset)

| 액터 | 배치 지점 X, Y, Z | 설정 |
|---|---|---|
| Foe Creature · 가면 파수꾼 | 미궁탑 북서쪽 외곽 `(2085, 82.48, 2688)` | 체력 150. 대기·이동·팔 휘두르기·피격·사망. 손 타격 판정은 공격 클립의 0.93~1.10초에 활성화된다. |
| Ditch Dog · 갈대도롱뇽 | 갈대물 늪 감시초소 동쪽 둔치 `(2024, 83.78, 2714)` | 체력 100. 중립 진영, 대기·배회·피격·경직·사망. 물기 공격을 액터 데이터에서 재생할 수 있다. |

Sakura Dragon은 사용자 결정으로 폐기했다. 세계수 남서쪽 배치 레코드를 없애고 ActorDatabase 등록에서 제외했다. 외부 원본과 제작 자료는 보관한다.

Unity Edit Mode에서 세 배치 지점의 지면·NavMesh·캡슐 공간을 확인했다. 세 프리팹 모두 URP Lit 재질과 Animancer 참조를 확인했고, 연결된 클립 12개를 각각 샘플링해 리그 변형을 확인했다. 공격 2종은 전용 MotionKey와 손·앞발 Hitbox에 연결했다. 접촉 타이밍의 체감, TPS에서의 명암·실루엣과 전투 밸런스는 사용자 테스트 대기다. 벚꽃 용은 지상 조우로 설정했다.

격리 Play에서 플레이어 위치를 보조 이동해 근접 스폰을 검증했다. 접근 전 신규 로더에 생성된 개체는 없었다. 미궁탑 외곽과 늪 사이에 접근하자 Foe Creature와 Ditch Dog가, 세계수 남서쪽에 접근하자 Sakura Dragon이 활성 상태로 생성됐다. 세 개체 모두 런타임 Animator를 확인했다. 세션의 맵 초기화 중 `Terrain_2_4` 나무 원본과 ID 표가 다르다는 오류가 한 건 기록됐고, 크리처 로더의 실패 상태는 비어 있었다.

외부 원본은 프로젝트의 `ExternalAssets` Git 제외 규칙을 따른다. 다른 작업 사본에서 씬을 재현할 때는 위 반입 경로의 Unity 원본과 `.meta`를 함께 복원해야 한다.

### 크리처 전투·이동 모션

2026-12-09. Astra 아티스트가 Blender MCP로 Foe Creature와 Ditch Dog에 전용 비루프 클립 다섯 개를 30fps로 저작했다. 기존 네 종류를 갖춘 Sakura Dragon은 제작사 클립을 사용한다. [Blender 포즈 비교](../../ArtSource/ExternalCreatureMotions/BlenderMotionPreview.jpg) · [편집 원본](../../ArtSource/ExternalCreatureMotions/ExternalCreatureMotions.blend)

| 액터 | 공격 | 피격 | 사망 | 이동 |
|---|---|---|---|---|
| Foe Creature | `Attack` | **`FoeCreature_Hit`** 0.60초 | **`FoeCreature_Die`** 1.53초 | `Run` |
| Ditch Dog | **`DitchDog_Bite`** 1.00초 | **`DitchDog_Hit`** 0.47초 | **`DitchDog_Die`** 1.50초 | `R\|SneakyWalk_Cycle` |
| Sakura Dragon | `Armature\|Claw` | `Armature\|Hit` | `Armature\|Death` | `Armature\|Walk`, `Armature\|Run` |

- Unity는 [Foe Creature 애니메이션](../../Assets/10.Datas/Actor/Enemy/FoeCreature/Animation/)의 `.anim`과 [Ditch Dog 애니메이션](../../Assets/10.Datas/Actor/Enemy/DitchDog/Animation/)의 Generic FBX를 사용한다. Foe Creature는 내보낸 FBX의 `Game_Rig` 배율과 하위 본 위치를 기존 Unity 리그의 단위로 환산했다. Ditch Dog는 FBX의 `R` 루트를 유지해 원본 리그의 Transform 경로를 보존했다.
- 피격은 각 액터의 리액션 슬롯에 연결했다. Ditch Dog의 긴 `R|Stunned`는 경직 슬롯에 남겼다. 새 사망 클립은 마지막 자세에서 종료하므로 기존 사망 상태가 완료 신호를 받고 잔존 처리를 시작할 수 있다.
- Ditch Dog 물기는 `DitchDog.Basic.01`로 연결했다. 14~16프레임(0.467~0.533초)에 턱 본 `DEF-jaw.001`의 판정이 열리며, 발동 거리 1.45m와 피해 기준은 초기값이다. RiverBasin4km에서는 중립 진영과 기존 감지 설정을 유지한다.
- Unity Edit Mode에서 액터 프리팹 세 종의 12개 대표 공격·피격·사망·이동 경로를 실제 스킨 리그로 샘플링했다. 새 클립의 본 변형과 비루프 플래그, 피격 복귀, 사망 끝 자세를 확인했다. TPS 화면에서의 접지·명암과 실제 공격 적중은 사용자 테스트 대기다.
- RiverBasin4km 격리 Play에서 위치 보조로 세 액터를 자연 스폰시켰다. 활성 액터에서 대기 모션의 실행을 확인했고, 실제 AbilitySet의 공격 MotionKey를 비롯해 12개 대표 동작이 각자 의도한 클립으로 해석되는 것을 확인했다. 물기의 턱 판정도 런타임 프리팹에 등록됐다. 맵 로딩 중 나무 데이터 불일치가 1건 기록됐다.
- Play 종료 후 Ditch Dog 사망 FBX의 네 발 접지 보정본을 재임포트했다. 기존 사망 MotionSet 참조가 유지됐고, Unity에서 7,440개 곡선의 본 경로 누락은 0개였다. 턱 높이는 시작 0.167m에서 마지막 자세 0.065m로 내려갔다.
- 촬영 준비 중 디스크에서 다시 읽은 Ditch Dog 공격의 실행 Payload 참조가 비어 있음을 확인했다. `Payload_DitchDog_Basic`을 다시 연결하고 에셋을 저장한 뒤 강제 재임포트로 참조가 유지되는 것을 확인했다.

폐기와 재질 변경 전 Unity 검수 프리뷰에서 13개 구간을 촬영했다. 1280×720·30fps H.264 영상이며, 전체 길이는 32.37초다. 971개 프레임의 파일 메타데이터와 Windows에서의 재생을 확인했다. Foe Creature는 0:00, Ditch Dog는 0:07, Sakura Dragon은 0:21부터 확인할 수 있다. [이전 크리처 모션 비교 영상](evidence/external-creature-motions/creature-motions.mp4)

### 크리처 후속 수정

- Sakura Dragon 폐기 후 `RiverBasin_ExternalCreatureEncounters` 배치와 근접 스폰 구역이 각각 2개로 갱신됐다. ActorDatabase에서 `SakuraDragon`이 조회되지 않는 것을 확인했다.
- Ditch Dog의 몸·눈·이빨·가시·막 재질 6개를 프리팹 전용 `UPlayground/Character/CharacterToon` 재질로 교체했다. BaseColor·Normal·AO 원본을 참조하며 피부의 노멀과 광택 강도를 낮췄다. 기존 텍스처와 제작사 재질은 보관했다. [같은 자세와 조명의 전후 비교](evidence/external-creature-motions/ditch-dog-toon-comparison.jpg)
- Foe Creature의 사망을 무릎 굽힘, 왼쪽 전완 지지, 몸통 착지, 정착 순서로 재저작했다. Astra가 Blender MCP에서 0~46프레임을 30fps로 제작했다. 전완이 28프레임, 몸통이 31프레임에 닿고 37~46프레임은 정착 자세다. [Blender 포즈 표](../../ArtSource/ExternalCreatureMotions/FoeCreature_DeathPolishPreview.jpg) · [Unity 사망 개선 영상](evidence/external-creature-motions/foe-creature-death-polish.mp4)
- Unity에서 기존 `FoeCreature_Die.anim`의 GUID와 MotionSet 참조를 유지한 채 새 키를 적용했다. 310개 곡선의 본 경로를 확인했고 루트 이동은 0이었다. 사망 종료 시 눈 본 높이는 기존 0.79m에서 0.40m로 내려갔다. Unity 촬영본은 720p·30fps이며 Windows 재생을 확인했다. 실제 전투와 TPS 카메라에서의 접촉감·명암은 사용자 테스트 대기다.

### Ditch Dog 얼굴 가독성 보정

Astra와 Unity 주광·약한 역광 프리뷰를 비교했다. 물기 자세에서 입안의 산호색과 밝은 이마막이 눈보다 먼저 보였다. 피부의 붉은 기를 줄이고 눈 반사를 약한 온색으로 옮긴 안에서 눈무리와 막의 경계가 더 잘 드러났다. 피부색을 더 눌러 본 안은 역광에서 옆구리와 뒷다리가 배경에 가까워졌다. [대기·물기 자세의 전후 비교](evidence/external-creature-motions/ditch-dog-palette-polish.jpg)

- 기존 `CharacterToon` 재질 4개를 보정했다. 몸의 기본색 R은 `0.93`, 눈의 기본색 RGB는 `1.00 / 0.98 / 0.94`, 이마·아가미 막의 기본색 RGB는 각각 `0.95`다. 눈의 림 강도는 `0.07`, 그늘 속 주광 유지는 `0.53`으로 조정했다.
- 치열 슬롯을 따로 표시해 Teeth가 이빨에 대응하는 것을 확인했다. 치열 색을 유지해 물기 자세에서 입술 경계와 아래턱이 읽히도록 했다. 기존 BaseColor·Normal·AO 텍스처와 재질 GUID는 재임포트 뒤에도 일치했다.
- 개체 폭 약 140픽셀의 축소 프리뷰에서 주광과 역광 모두 대기의 짧은 입 틈과 물기의 열린 턱을 구분했다. 저장된 프리팹에서 다시 촬영한 대기·물기 4개 프레임은 채택한 비교안과 일치했다. 실제 갈대물 늪의 배경과 TPS 시점에서의 검수는 사용자 테스트 대기다.

### Ditch Dog 원본색 복구

사용자 프리팹 화면에서 피부가 탁해지고 눈과 치열이 그늘에 묻히는 문제가 확인됐다. Astra와 다시 검토해 재질 6개의 기본색 곱을 흰색으로 복구했다. 툰 명암을 유지하면서 재질별로 그늘 속 주광 유지량을 조정했고, 원본 BaseColor를 약하게 더해 조도가 낮을 때도 피부·눈·막의 색이 남게 했다. 눈과 치열은 몸보다 보정량을 높였다. [원본·이전 Toon·복구본 비교](evidence/external-creature-motions/ditch-dog-color-restoration.jpg)

동일한 대기 자세에서 약한 조명과 주광으로 촬영했다. 저장 후 재임포트한 재질의 두 프레임이 비교 후보와 일치했고 원본 BaseColor·Normal·AO 참조를 확인했다. 실제 갈대물 늪에서의 명암은 사용자 테스트 대기다.

### 갈대도롱뇽 색 변종 3종

| 액터 | 외형 | Actor ID |
|---|---|---|
| 갈대도롱뇽 | 원본 장밋빛 몸, 회청색 눈, 연보라색 막 | `DitchDog` |
| 이끼도롱뇽 | 청록 몸, 금빛 눈, 물빛 막 | `DitchDogMoss` |
| 호박도롱뇽 | 호박빛 몸, 푸른 눈, 밝은 금색 막 | `DitchDogAmber` |

이끼와 호박은 [이끼 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_DitchDogMoss.prefab)과 [호박 프리팹](../../Assets/03.Prefabs/Actor/Monster/Monster_DitchDogAmber.prefab)을 기반 프리팹의 Variant로 저작하고 ActorDatabase에 각각 등록했다. 세 액터는 모델·리그·클립과 AbilitySet을 공유하며, 재질 슬롯 6개씩 총 18개를 사용한다. 신규 두 변종은 배치에 사용할 수 있는 상태다. 현재 갈대물 늪 배치에는 갈대도롱뇽이 생성된다.

저장된 액터와 프리팹을 재임포트해 ID, Prefab Variant 상속, 공유 메시·AbilitySet·원본 텍스처 참조를 확인했다. 같은 대기 자세를 주광과 약한 역광에서 촬영했다. 실제 월드 시점에서의 가독성은 사용자 테스트 대기다. [세 종 Unity 비교](evidence/external-creature-motions/ditch-dog-three-variants.jpg)

### 이끼·보석 표면 텍스처

기본 ImageGen으로 이끼 패치와 청록·청색 보석 원본을 각각 생성했다. 이끼도롱뇽은 등과 어깨, 호박도롱뇽은 등과 이마 막의 기존 UV에 패치를 구웠다. 급한 경사에서 색이 늘어나던 부분은 표면 방향에 따라 투영 각도와 경계 투명도를 조정했다. [Unity 적용 화면](evidence/external-creature-motions/ditch-dog-imagegen-surfaces.jpg) · [ImageGen 프롬프트](../../ArtSource/ExternalCreatureMotions/DitchDogSurface/ImageGen-prompts.txt)

- [이끼 원본](../../ArtSource/ExternalCreatureMotions/DitchDogSurface/ImageGen_MossPatch.png)에서 [몸 BaseColor](../../Assets/10.Datas/Actor/Enemy/DitchDog/Materials/Moss/SurfaceTextures/DitchDogMoss_Body_ImageGen_BaseColor.png)와 [몸 Normal](../../Assets/10.Datas/Actor/Enemy/DitchDog/Materials/Moss/SurfaceTextures/DitchDogMoss_Body_ImageGen_Normal.png)을 제작했다.
- [보석 원본](../../ArtSource/ExternalCreatureMotions/DitchDogSurface/ImageGen_GemCluster.png)에서 등과 이마의 BaseColor·Normal을 제작하고, 푸른 보석 면에 집중되는 반사 마스크를 추가했다. [등 BaseColor](../../Assets/10.Datas/Actor/Enemy/DitchDog/Materials/Amber/SurfaceTextures/DitchDogAmber_Body_ImageGen_BaseColor.png) · [이마 BaseColor](../../Assets/10.Datas/Actor/Enemy/DitchDog/Materials/Amber/SurfaceTextures/DitchDogAmber_Crest_ImageGen_BaseColor.png)
- 노멀은 ImageGen 패치의 명암과 알파로 만든 높이를 기존 Normal과 합성했다. Unity에서 1024×1024 BaseColor와 Normal Map 임포트 및 변종 프리팹의 3개 슬롯 연결을 확인했다. 같은 자세를 주광·약한 역광에서 촬영했다. 실제 월드 조명에서의 재질 인수는 사용자 테스트 대기다.

### Rotten Demon 카툰풍 텍스처 검토

**원본 UV를 유지한 카툰풍 재질 변형이 가능하다.** Blender에서 FBX를 열어 단일 스킨 메시, 87,178 삼각형, 8개 재질 슬롯, 0~1 안에 들어가는 UV 채널 1개를 확인했다. 원본 배포본은 피부·뿔·손톱·구강·혀·이빨·눈에 7개 텍스처 세트를 제공한다. 눈동자와 각막은 같은 텍스처를 공유하고, 각막의 BaseColor에서 투명 픽셀을 확인했다. FBX에는 제작자 명세의 변형 본 82개와 별도 루트가 있고 애니메이션은 없다.

- **ImageGen 적용 범위.** 피부 BaseColor 한 장부터 시작한다. 톤을 큰 색면으로 정리하고 모공·반점을 줄일 색·질감 시안을 만든다. UV 가이드를 기준으로 Blender에서 시안을 투영하거나 마스크 안에 합성하고, 얼굴에서 귀·목으로 넘어가는 경계와 팔·몸통의 이음새를 확인한다. 생성 이미지 전체를 원본 UV 위에 바로 덮으면 얼굴과 손가락 무늬가 어긋날 수 있다.
- **현재 카툰 조명과 맞추는 방법.** 원본 뿔·이빨·눈과 각막 알파를 기준으로 두고, 피부 법선과 매끈함을 줄인 뒤 복제 피부 재질을 [CharacterToon](../../Assets/06.Shaders/CharacterToon.shader)의 그림자 경계에 맞춰 비교한다. Normal·MetallicSmoothness·AO는 원본에서 필요한 정보만 사용한다. 이미지 시안에서 방향성 조명을 구워 넣으면 실제 씬에서 그림자가 겹칠 수 있어 BaseColor는 조명 없는 상태로 만든다.
- **판정에 필요한 화면.** 같은 자세와 조명에서 원본과 시안을 TPS 전투 거리 및 얼굴 근접으로 비교한다. 얼굴·뿔·입의 구분, 목·팔 이음새, 눈 투명도, 역광에서의 표면 명암이 기준이다. 이번 단계는 구조와 제작 가능성 검토이며 ImageGen 신규 텍스처 생성과 실제 스타일 적용은 미수행이다.

원본은 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)이며 배포 시 제작자 표시와 변경 여부 기록이 필요하다.

## 외부 사이트 무료 몬스터·크리처 추가 조사

2026-12-09에 Unity Asset Store, Sketchfab, itch.io, Fab의 공개 사진·무료 표시·제작사 사양을 비교했다. [신규 후보 사진 비교](quaternius-free/index.html#new-creatures)

| 모델 | UPlayground 판단 | 리그·모션·사용 조건 |
|---|---|---|
| Foe Creature | **첫 검토 추천.** 발광 가면과 넓은 어깨가 석조 공간에서 읽힌다. [원형 미궁탑](river-basin-labyrinth-tower.md)의 수호자 제안. | 7,310 tris, 2K PBR, Unity 6.3 URP, 휴머노이드. 대기·달리기·공격 3개. 피격·사망 모션은 별도 준비. [Nomadic UV](https://assetstore.unity.com/packages/3d/characters/creatures/foe-creature-355108) |
| Ditch Dog | **비인간형 우선 후보.** 낮은 자세와 턱·아가미가 [갈대물 늪](river-basin-swamp.md)의 물가에서 기존 슬라임·달팽이와 구분된다. 어두운 피부의 게임 내 명암 검수 필요. | 28,300 tris, Blender Rigify, 5개 모션을 Unity에서 확인했다. 공격·사망 클립은 제공 목록에 없다. 무료 CC BY. [HighPolyDensity](https://sketchfab.com/3d-models/ditch-dog-rigged-and-animated-d3507ae804604930b1b8534d2ac1c0da) |
| Sakura Dragon | 세계수 권역 보스 또는 희귀 조우용. 흰 비늘과 연분홍 날개가 기존 드래곤들과 구분된다. | 53,616 tris, LOD 4단계, FBX 제공, 제작사 표기 모션 17개. 공개 시연의 Niagara 효과는 Unity에 별도 구현. 무료 Fab Standard. [DZTFIX KATSU](https://www.fab.com/listings/4af98b46-6e54-4d22-93dc-0404cc4dc2d2) |
| Rotten Demon | 어두운 던전의 단일 보스 후보. 뿔과 몸집은 잘 읽히며 사실적인 피부와 현재 툰 조명의 조합을 확인해야 한다. | 87,178 tris·재질 8개·4K 텍스처, Unity 6.3 URP용 파일과 Blender 리그. 제공 목록에서 전투 클립 미확인. 무료 CC BY 4.0. [Leonardo Alpire Villarroel](https://leonardo-alpire.itch.io/rotten-demon) |
| Crabulb | 전구 몸체를 등롱이나 광물로 변형할 때 물길의 비전투 생물로 검토할 만하다. | 18,500 tris, 리그·베이크된 걷기와 대기. 무료 CC BY. [uosew](https://sketchfab.com/3d-models/crabulb-rigged-eccf00581ba04a68a98a7fd52424c1a8) |

공개 프리뷰로 내린 조사 판정이다. 선택한 모델의 원본 반입 상태는 위 표에 기록했다. 실제 TPS 적용 검수는 미수행이다.

## 이전 몬스터·크리처 조사

**사용자 결정으로 제외한 모델**은 Fantasy Monster 01, Bat, Mushroom King이다. [이전 검토 사진](quaternius-free/index.html#creatures)은 조사 기록으로 보존한다. `Animal pack deluxe`에 Wolf·WildBoar의 리그 및 이동·공격·사망 클립이 있고, 드래곤은 `FourEvilDragonsPBR`을 보유한다.

| 후보 | 사용처와 품질 판단 |
|---|---|
| PixeliusVita Fantasy Monster 01 (Rework) | **채택 제외.** 발광 눈과 긴 더듬이를 가진 곤충형이다. 무료판에 리그·프리팹·URP 재질과 11개 동작이 있다. [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/creatures/free-fantasy-monster-01-rework-game-ready-rig-animation-pixelius-322588) |
| Quaternius Ultimate Monsters · Bat / Mushroom King | **두 모델 모두 채택 제외.** 비행형 소형 크리처와 숲의 정령으로 각각 검토했다. [공식 팩](https://quaternius.com/packs/ultimatemonsters.html) · [모델별 3D 보기](https://poly.pizza/bundle/Ultimate-Monsters-Bundle-5oyGWAmOB6) |
| algumacoisaqq Fantasy Creatures · 지네 / 히드라 | 채석장 굴파기와 늪의 여러 머리 실루엣을 비교할 CC0 프로토타입. 제작자 설명상 메시·리그·동작은 AI 생성 스크립트 기반이며 다리 접지와 다관절 품질의 실제 검수가 필요하다. [제작자 자료](https://algumacoisaqq.itch.io/fantasy-creatures-wolf-giant-rat-spider-wasp-centipede) |

추가 후보는 공개 자료와 기존 보유 파일을 비교한 조사 결과다.

## 초기 후보 선정

| 순위 | 후보 | 적용 위치와 판단 |
|---|---|---|
| 1 | Fantasy Props MegaKit | 중앙 성채 잡화상 계산대 주변의 물약병·상품 상자, 대장간 선반의 작업 도구, 길드 접수대의 장부 역할을 할 책·두루마리. 공식 미리보기에서 목재·금속·천의 구분과 소품의 실루엣이 읽힌다. 잡화상 화면의 간격이 넓은 선반과 대장간의 청회색 재료 사이에 기능을 설명하는 묶음으로 쓰기 좋다. 기존 책·선반과 겹치는 품목은 [보유 카탈로그](../asset-catalog/prop.html)와 비교한다. [공식 구성](https://quaternius.com/packs/fantasypropsmegakit.html) · [공식 배치 예시](https://quaternius.com/assets/images/fullres/fantasypropsmegakit/source.jpg) |
| 2 | Stylized Nature MegaKit | 방앗간 마을의 나무 그늘이나 숲길 가장자리에서 버섯·작은 꽃·낮은 바위 위주로 검토한다. 수관 모양과 잎색이 달라지는 대형 수목은 기존 바이옴과 차이가 커 우선순위가 낮다. 프로젝트는 Idyllic Fantasy Nature와 Toon Golden Valley를 이미 보유한다. [공식 구성](https://quaternius.com/packs/stylizednaturemegakit.html) |
| 3 | Medieval Village MegaKit | 방앗간 마을의 창고나 서양식 외곽 시설에 쓸 계단·창틀·난간 후보. 약 300개 모듈에 실내외 벽과 지붕이 포함되지만, 중앙 성채의 동양풍 지붕선과 목조 기둥이 보이는 구도에서는 완성 건물의 양식 차이가 크다. [공식 구성](https://quaternius.com/packs/medievalvillagemegakit.html) |
| 필요할 때 | Universal Animation Library 2 | 생활 동작의 시작·반복·종료가 기존 클립에서 자연스럽게 이어지지 않을 때 비교할 휴머노이드 모션. 프로젝트에는 농사·낚시 클립이 있고, NPC 제작에서 손과 도구 접촉 및 접지가 품질을 좌우했다. 대상 NPC와 실물 소품 조합이 정해진 뒤 비교한다. [공식 구성과 동작 뷰어](https://quaternius.com/packs/universalanimationlibrary2.html) · [NPC 일상 모션 상태](npc-daily-animation/STATUS.md) |

중앙 성채 비교 화면은 [잡화상점 안](evidence/citadel-shops/CitadelGeneralStore-inside.jpg)과 [대장간 안](evidence/citadel-shops/CitadelSmithy-inside.jpg)을 확인했다. 1차 비교에는 두 상점의 소품만 소량 사용하고, 기존 TPS 구도에서 용도와 통로가 읽히는지, 근접 화면에서 목재·금속의 명암과 크기가 맞는지 보는 것이 적합하다.

## 본편 배치 검토

- **Bestiary – Dungeon Monsters Kit.** Imp·Puglin 외형을 프로젝트에 포함했다. Humanoid 리타게팅용 리그와 색 변형을 제공하며 전용 애니메이션은 별도다. 실제 배치 시 이전 고블린 세 병종에서 지적된 근접 외형과 공격 자세를 우선 검토한다. [공식 구성](https://quaternius.itch.io/bestiary-dungeon-monsters-kit) · [고블린 검수 기록](goblin-art.md)
- **Universal Base Characters, Modular Character Outfits – Fantasy, Characters – Fantasy Races.** 배경 주민의 변형을 만들 수 있으나 현재 NPC와 나란히 있을 때 얼굴 비율, 의상 마감, 셰이딩을 맞춰야 한다. 주요 NPC와 플레이어 외형 채택 우선순위는 낮다. [기본 캐릭터](https://quaternius.com/packs/universalbasecharacters.html) · [판타지 의상](https://quaternius.com/packs/modularcharacteroutfitsfantasy.html) · [판타지 종족](https://quaternius.com/packs/charactersfantasyraces.html)

## 비용과 확인 범위

- Props, Nature, Village는 무료 Standard로 시작할 수 있으며, itch.io 표시 기준 각각 Pro US$9.99, Source US$14.99다. Props Source는 Unity URP 예제와 Blender 원본을 제공한다. [Props 가격](https://quaternius.itch.io/fantasy-props-megakit) · [Nature 가격](https://quaternius.itch.io/stylized-nature-megakit) · [Village 가격](https://quaternius.itch.io/medieval-village-megakit)
- 위 환경 팩과 Animation Library 2는 CC0이다. Bestiary는 상업 게임에 사용할 수 있는 QAL이며, 수정본을 포함한 에셋 자체의 별도 재배포를 금지한다. [라이선스 FAQ](https://quaternius.com/faq.html) · [QAL 원문](https://quaternius.com/license.html)
- 공개 자료·기존 저장 화면 비교와 선택된 세 팩의 Unity 임포트를 확인했다. Unity 6 URP에서의 최종 마감과 가독성은 배치할 때 확인할 사항이다.
