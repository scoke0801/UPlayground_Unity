# WebGame 보스전 구현 기록과 Unity 에디터 이식 지침

2026-12-30 기준　|　WebGame 적용 · 사용자 테스트 대기　|　Unity 본편 이식 전

[수련장 실행](../../WebGame/dist/boss_trials.html) · [14장면 영상](WebGame_BossSignals.mp4) · [보스 도감과 배치도](../../Assets/docs/design/combat/monster/WEBGAME_BOSS_DESIGN.html) · [작업 요청 프롬프트](webgame-boss-unity-prompt.md)

## 먼저 비교할 장면

수련장 `M`에서 바위손, 체력 100%, 첫 수 **저울바위**를 선택한다. 기본 설정인 **보스 공략 끔**을 유지한다. 판에 서서 바위를 되돌리고 주먹 쪽으로 접근해 때린다. `V`로 다시 시작해 이번에는 판을 비운다. 다음에는 자유 대련에서 돌기둥을 등지고 있다가 돌진 직전에 빠진다.

| 비교 대상 | 화면으로 읽혀야 하는 일 | 전투 결과 |
|---|---|---|
| [저울바위 성공](WebGame_BossSignals.mp4#t=10.667) | 판이 차고 바위가 주인에게 날아간다. [약 14초부터](WebGame_BossSignals.mp4#t=13.9) 무릎과 손이 내려가며 등이 굽는다. 때려도 자세가 풀리지 않는다. | 3.2초 반격. 기본 피해 배율 1.0 유지 |
| 저울바위 실패 | 바위가 판 위에서 떨어지고 주변이 깨진다. 잠깐 숙인 뒤 바로 선다. | 반경 6.4m 공격 후 0.84초 빈틈 |
| [돌기둥 충돌](WebGame_BossSignals.mp4#t=71.767) | 돌진이 기둥에서 멎고 파편이 튄다. 몸이 내려갔다가 일어난다. | 기둥 3.5초, 외벽 2초 기절. 피해 배율 1.15와 연계 기회 |

교차검, 머리 위 타이머, 기본 반격 안내를 쓰지 않는다. 피해 숫자와 생명력은 남긴다. 공략을 켠 사용자는 문구와 시간을 추가로 볼 수 있다. 아직 이동해야 하는 목표가 화면 밖에 있으면 길잡이를 유지한다. 예를 들어 드라이어드의 첫 꽃 회수 2초 동안은 목적지가 필요하고, 회수 성공 후의 2.8초 동안은 자세가 신호다.

## 지금 구현된 범위

대련 10종에 주요 18종과 서브 54종이 추가됐다. 흑기사 대련과 여정 5개 전투 구성까지 총 16개 목록을 검사한다. 같은 보스의 대련용 기술과 여정용 기술은 각각의 목록으로 관리한다. 좌우 반전, 강화판, 후속 돌진을 독립 기술로 중복 집계하지 않는다. 대련에서 `M`으로 첫 수를 고르면 해당 기술 뒤에는 자유 전투로 넘어간다. 첫 수 연습과 자유 대련 기록은 별도다. `T`는 상대 변경이다.

| 확인 순서 | WebGame에서 열 파일 | 에디터로 옮길 정보 |
|---|---|---|
| 1. 대상과 기술 | [대련 목록](../../WebGame/src/data/bossTrials.js), [공통 기술 구성](../../WebGame/src/data/patternKit.js), [흑기사](../../WebGame/src/data/knightField.js) | 체력 구간, 첫 수, 거리, 재사용 시간, 선택 조건, 연속 동작의 소유자 |
| 2. 공략과 실패 | [숲·바위·꽃·날개](../../WebGame/src/data/wildPatterns.js), [투기장](../../WebGame/src/data/arenaPatterns.js), [세 용](../../WebGame/src/data/elementPatterns.js) 및 아래 전용 파일 | 위치를 고정하는 순간, 연속 판정 간격, 성공·실패, 임시 대상 회수 |
| 3. 시각 신호 | [경계와 신호](../../WebGame/src/render/signals.js), [전장 오브젝트](../../WebGame/src/render/bossProps.js), [브레스](../../WebGame/src/render/dragonStream.js) | 실제 도형과 같은 경계·방향·높이, 안전한 틈, 충돌과 소멸 |
| 4. 반격과 기절 | [opening](../../WebGame/src/data/moves.js), [Enemy](../../WebGame/src/combat/enemy.js), [HUD](../../WebGame/src/ui/hud.js) | 무너짐과 복귀 시각, 기절 여부, 연계, 피해 배율, 피격·사망 우선순위 |

### 동작과 판정의 계약

- **짧은 빈틈 및 공략 성공**　`opening`은 실행 중인 공격의 남은 시간을 사용한다. `showFatigue`가 자세만 바꾼다. 공격을 취소하거나 기절 누적치를 초기화하거나 추가 피해·연계를 주지 않는다.
- **실제 기절**　`staggerNow`가 공격을 끊고 기존 예약을 취소한다. 기본 보스 기절은 3.4초, 받는 피해는 1.15배다. 개별 기술의 `staggerTime`과 `exposed`가 우선한다. 이어서 `opening`을 호출해도 같은 자세를 두 번 시작하지 않는다.
- **폭주 격파**　`broken`은 별도로 유지한다. 피해 1.35배, 결정타 및 일어나기 흐름을 보존한다. 사망은 그로기와 복귀 모두보다 우선한다.
- **시전 저지**　아직 수행 중인 행동은 계속한다. 때릴 수 있는 부위로 작은 빛 세 개가 모이고 타격·중단·사망 때 사라진다. 뿔마수는 좌우 뿔과 앞발, 흑기사는 검 회수·반격 기한을 유지한다. 정지·구르기·점프 등 별도 대응 신호는 용도에 따라 남아 있다.

빈틈 전체 길이를 `D`초로 놓는다. 진입 혼합은 `min(0.16, 0.2D)`초다. 처음 `min(0.62, 0.42D)`초 동안 클립 시작에서 유지 지점까지 `u²(3−2u)`로 이동한다. 유지 중 루트 이동과 회전은 0이고 시선 추적을 끈다. 호흡은 몸통에만 약하게 준다. 마지막 `min(0.42, 0.26D)`초는 대기 동작과 섞는다. 이 구간에도 기존 피해 판정 종료 시각은 유지한다. 피격 정지나 감속이 걸리면 보스 행동 시계를 따라간다. 다음 동작, 사망, 전장 이탈로 소유권이 바뀐 뒤 이전 복귀가 재생되면 안 된다.

| 대련 상대 | WebGame 클립 | 시작 → 유지 지점(클립 초) | 확인할 실루엣 |
|---|---|---|---|
| 숲의 수호자 | `Humanoid_Common_Stun` | 0.34 → 0.95 | 긴 팔과 어깨가 아래로 떨어진다 |
| 바위손 | `Golem_Humanoid_Common_Stun_Motion` | 0.34 → 0.95 | 한쪽 무릎과 손을 짚고 등을 굽힌다 |
| 용암 뿔마수 | `Kneel` | 0 → 0.18 | 앞발을 짚고 뿔이 내려간다 |
| 그리핀 | `Griffin_Land` | 0.38 → 0.57 | 발이 닿고 양 날개가 처진다 |
| 드라이어드 | `Die` | 0.65 → 1.35 | 줄기가 꺾이는 구간만 쓴다 |
| 거미여왕 | `Die` | 0 → 1.21 | 다리가 접혀 배가 내려온다 |
| 천룡 만앵 | `Death` | 1.05 → 1.83 | 목과 날개가 낮아진다 |
| 화염룡·식혼룡·뇌광룡 | `Rest` | 0 → 0.65 | 머리를 지면에 낮게 둔다 |

흑기사는 기존 `DK_Staggered`를 쓴다. 표의 수치는 웹에서 변환한 클립 기준이다. Unity 원본의 리그·시간·루트 추출 결과를 미리보기로 대조한다. `Die`와 `Death`는 동작 일부만 취한다. 별도 반응용 MotionSet에 구간을 복제하고 사망 이벤트, 전리품, 디스폰, 물리 전환은 가져오지 않는다.

## Unity 에디터에서 재현하기

### 1. 실제 스폰 경로부터 찾기

기준 폴더는 `Assets/10.Datas/`다. 대상 프리팹의 액터 정의에서 실제 로드되는 AbilitySet, Actor MotionSet, 행동 데이터와 BT를 추적한다. 아래 표는 **찾기 시작할 기존 자산**이다. 일반 적과 보스가 같은 SO를 공유하면 공용 참조를 유지할지, 보스용으로 복제할지 결정한다. 필드 적 전체에 대련 규칙을 덮어쓰지 않는다.

| 대련 | 전용 JS (`WebGame/src/data/`) | Unity 후보 | 재현할 대표 조건 |
|---|---|---|---|
| 숲의 수호자 | `wardenTrial.js` | `Ability/Actor/Ent/AbilitySet_Ent` · `EnemyBehavior_Ent_ForestWarden.json` | 40%에서 초록 길로 들어가 6.7초 안에 경직치 120. 성공 시 4초, 피해 1.3배 |
| 용암 뿔마수 | `bruteTrial.js` | `Actor/Enemy/LavaBrute/AbilitySet_LavaBrute`와 `LavaBrute_Motions` | 65%에서 빛나는 쪽 뿔·앞발을 1.8초 안에 치고 반대편까지 성공하면 3초 기절. 같은 공격 중복 금지 |
| 바위손 | `quarryTrial.js` | `Ability/Actor/Golem/AbilitySet_Golem` · `EnemyBehavior_Golem_Juggernaut.json` | 저울바위와 돌기둥은 아래 절차로 각각 검사 |
| 천룡 만앵 | `sakuraTrial.js` | `Actor/Enemy/SakuraDragon/AbilitySet_SakuraDragon`와 `SakuraDragon_Motions` | 40%에서 5초 안에 세 원 중 하나로 피신. 일반 착지 3초, 겹꽃 착지 4초 |
| 그리핀 | `griffinTrial.js` | `AbilitySet_GriffinBoss` · `Boss_Griffin.json` | 회오리로 유도하면 여진 취소 및 3.4초 빈틈. 유도 실패 시 여진 |
| 드라이어드 | `dryadTrial.js` | `AbilitySet_BossDryad` · `Boss_Dryad.json` | 세 번 폭발한 뒤 첫 꽃을 떠났던 조작 캐릭터가 되돌아와야 한다 |
| 거미여왕 | `spiderTrial.js` | `Ability/Actor/Spider_Queen/AbilitySet_Spider_Queen` · `BehaviorData_spider_queen` | 실덫을 돌진에 걸고 독·돌진을 피하면 3.4초 기절. 실패 시 뒤돌아 베기 |
| 세 용 | `dragonTrials.js` | `AbilitySet_BossUsurper`, `AbilitySet_BossSoulEater`, `AbilitySet_BossTerrorBringer` 및 같은 이름의 `Boss_*.json` | 1.4초 들숨 뒤 3.2초 턱을 따라가는 숨결. 화상·침식·감전과 저지 조건을 따로 확인 |
| 흑기사 | `foes.js` · `knightField.js` | `AbilitySet_BossDarkKnight` · `Boss_DarkKnight.json` | 공중검 조준 고정, 검진 회수와 연속 요격. 요격은 60%·25%에 횟수가 바뀐다 |

`Boss_*`의 JSON은 `AI/BehaviorTree/SourceJson/Boss/`, `EnemyBehavior_*`는 그 상위 폴더에 있다. 전용 보스 AbilitySet은 `Ability/Actor/Boss/<종류>/`에서 찾는다. 전용 JSON이 확인되지 않은 대상은 실제 행동 데이터의 참조부터 확인한다.

### 2. 바위손 저울바위 작성 순서

1. Project에서 `Ability/Actor/Golem/AbilitySet_Golem.asset`을 선택한다. `additionalAbilities`에서 `GA_Golem_01_Attack_1`을 따라간다. 기존 `abilityId`는 `Actor.Golem.Attack.1.01`이고 `AbilityAttackInfo.motionKey.value`는 `Golem.Attack.1.01`이다. 둘을 구분한다. 대상 액터의 `Actor/Animation/ActorMotion/MotionSet/Ent/Golem_GroundMotionSet.asset`에서 이 키가 실제 공격 모션으로 풀리는지 확인한다.
2. 같은 모션 목록의 `Motion.Reaction.Stun`이 [Golem_Humanoid_Common_Stun_Motion](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Ent/Golem_Humanoid_Common_Stun_Motion.asset)을 가리킨다. 이 자산의 `Loop` 섹션을 확인한다. 애니메이션 에디터 미리보기에서 0.34초와 0.95초를 비교하고, 반응용 구간의 루트 변위와 회전을 제거한다. 일반 적의 공용 기절을 변경하지 않도록 별도 구간이 필요하면 보스 전용 자산으로 복제한다.
3. 공격 준비용 MotionSet에 손을 드는 준비, 판 소환, 바위 움직임, 접촉·잔해, 종료 이벤트를 배치한다. 판의 성공 시각은 플레이어가 결정한다. 입력을 기다리는 구간과 성공·실패 후속 동작을 분리한다. 바위가 돌아오면 피격 반응 뒤 무릎을 짚는다. 이 구간에는 적의 공격 Collision을 모두 닫고 피격 부위는 유지한다.
4. `UPlayGround → 툴 런처 → 게임플레이 / 전투 → Ability 양산화 Wizard`에서 `Create Ability From Recipe`를 연다. 대상 보스용 AbilitySet, Actor MotionSet, 새 공격 Motion Asset, 실행 경로와 TaskGraph를 지정한다. 미리보기에서 중복 ID·키, 새 파일 경로, 공유 자산 변경 범위를 확인하고 생성한다. 예시 신규 ID `Actor.Golem.Counterweight`, 신규 키 `Golem.Counterweight`는 **제안값**이다. 프로젝트에서 충돌을 검사한 뒤 확정한다.
5. Ability Editor에서 AI 후보로 등록하고 발동 조건, 공격 분류, 재사용 시간과 가중치를 지정한다. 웹의 기본 재사용 시간은 24초, 가중치는 3.6이다. 피해·강인도·리액션은 Payload의 `baseInfo.hitPhases`에 둔다. 각 Collision의 `hitPhaseIndex`와 HitBox 그룹을 대조한다. 장판은 공용 범위 판정 경로 한 곳에서만 피해를 낸다. 판 누르기·무릎 꿇기에는 피해 단계를 만들지 않는다.
6. `Actor/Enemy/BehaviorData/BehaviorData_golem.asset`은 `AI/BehaviorTree/Generated/BT_EnemyBehavior_Golem_Juggernaut.asset`을 참조한다. [원본 JSON](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/EnemyBehavior_Golem_Juggernaut.json)에서 `CanActivateAbility` 조건과 `ExecuteAttack`이 같은 후보를 선택하는지 확인한다. 체력·거리·우선순위는 BT가 판단하고, 시전 도중 분기·판정은 실행 중인 능력이 맡는다. 중복 선택을 피하도록 실행 중 재진입을 막는다.
7. 수정한 원본 JSON 한 개를 선택해 우클릭 `UPlayGround → AI → Import Monster Behavior Json To BT`를 실행한다. 툴 런처의 `비헤이비어 트리 → JSON → 선택 JSON 가져오기`도 같은 목적이다. 임포트 진단을 확인하고 생성된 트리와 실제 스폰 대상의 참조를 다시 대조한다. 생성 자산 직접 편집과 전체 재임포트는 피한다.
8. Ability 선택 검증과 Dashboard 교차 검증을 실행한다. 키 누락, 미연결 슬롯·AI 후보, TaskGraph, HitPhase 인덱스, 이벤트 참조 오류를 해결한다. 저장 후 다시 열고 복제 대상만 바뀌었는지 diff를 확인한다.

### 3. 판 위에 서는 동안의 실행 규칙

아래는 [저울바위 원본](../../WebGame/src/data/wildPatterns.js)의 60Hz 시뮬레이션이다. 수치는 웹 대조용이다. Unity에서는 보스 데이터 SO로 저작하고 기존 난이도·스탯 배율을 적용한다. Inspector에서 대응 기능을 찾지 못하면 공용 Ability Task와 MotionEvent의 지원 범위부터 검사한다. 부족한 경우 공용 위치 판정·게이지·분기·반응 구간 제어를 확장한다. 아래 동작이 프로젝트에 이미 모두 구현됐다고 가정하지 않는다.

| 순서 | 실행 조건 | 판정과 연출 |
|---|---|---|
| 생성 | 기술 시작 시 조작 캐릭터 옆 4.3m, 경기장 안쪽 여유 2.25m | 기준점 고정. 반경 1.95m 돌판과 높이 5.1m의 바위를 함께 만든다 |
| 누적 | 최대 204틱(3.4초). 수평 거리 1.95m 미만이며 지면 위 높이가 0.12m 미만 | 유효한 틱은 +1, 벗어나면 −2, 최소 0. 표시 진행도는 누적값 ÷ 48. 48틱에 즉시 성공 |
| 성공 | 35틱 동안 `k = 진행 틱 / 35` | 판에서 보스 쪽으로 수평 보간. 상대 높이 `5.1 + 3k − 6k²`m. 파편·충돌음과 피격 동작 0.42초 후 3.2초 빈틈. 실패 장판은 만들지 않는다 |
| 실패 | 204틱 안에 48 미달 | 판 중심에 반경 6.4m를 1.12초 예고한 뒤 한 번 타격. 웹 기준 피해 1,580. 0.84초 빈틈 |
| 도중 종료 | 사망·실제 기절·격파·전장 이탈·재시작 | 지연 콜백과 타격 예약을 취소하고 판·바위·조명·카메라·유도 목표를 회수한다. 다음 공격에 이전 타이머를 적용하지 않는다 |

Unity 렌더 프레임마다 1을 더하면 30fps와 120fps에서 성공 시간이 달라진다. 같은 행동 시계로 초 단위 유효 체류를 누적하거나 고정 60Hz로 계산한다. BT의 판단 간격을 판정 간격으로 쓰지 않는다. 경계 바로 안과 밖, 잠깐 이탈한 뒤 복귀, 점프·동료 진입을 각각 대조한다.

### 4. VFX와 카메라

- 공격을 선택할 때 몸이 먼저 방향을 잡는다. 바닥의 경계·부채꼴·통로와 실제 히트 볼륨은 중심, 방향, 폭, 안쪽 반경, 안전 구멍과 판정 시계를 공유한다. 위치 고정 후 플레이어를 계속 따라가지 않는다.
- 위험한 곳은 안쪽으로 차오르는 면과 밝은 경계, 안전한 곳은 비어 있는 공간으로 구분한다. 색을 빼고도 덩굴의 장력, 판의 눌림, 바람을 가리는 바위, 이어지는 전류가 읽혀야 한다. 땅 위 피격선은 지형에 맞춘다.
- 대상이 여럿이면 다음 대상만 강하게 밝힌다. 성공하면 남은 위험 영역과 유도선을 거두고, 충돌 지점에서 짧은 파편·소리 후 보스 자세를 드러낸다. 카메라를 넓혀야 할 때는 보스와 피신처를 한 화면에 담고 종료·중단 시 복구한다.
- 지속 효과는 능력 인스턴스가 소유하고 풀에 반환한다. 한 번 발동하는 접촉 효과는 기존 MotionEvent에서 연결한다. 공격 판정을 VFX의 재생 완료에 의존시키지 않는다. 저사양 설정에서도 경계와 피신처는 유지한다.

### 5. 검수와 인수

| 검사 | 통과 기준 |
|---|---|
| EditMode | 대상 키가 한 번씩 해석된다. HitPhase와 공격 도형이 유효하다. BT 재임포트 후 중복·분실과 누락 참조가 없다 |
| 격리 Play | 실스폰 프리팹, 일반 시야, 공략 끔으로 시작한다. 30·60·120fps에서 같은 성공·실패, 피해 횟수, 복귀 시각을 대조한다 |
| 경합 | 반격 중 실제 기절, 마지막 틱 사망, 감속, 플레이어 교체, 전투 재시작을 재현한다. 사망 뒤 기상하거나 공격이 다시 나가면 실패다 |
| 플레이어 확인 | 첫 플레이에서 안내 문구 없이 위험 방향·안전 위치·때릴 시점을 판별하는지 관찰한다. 진행을 알려 준 뒤 얻은 성공과 구분한다 |

Unity 사용 전 `AGENTS.md`의 Editor 사용권 절차와 [전투 저작 지침](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md)을 따른다. 본 문서는 **WebGame 검증 결과와 Unity 작업 절차**를 담고 있다. 본편의 EditMode·Play 검증과 최종 조작감 평가는 남아 있다.

웹 재현은 `WebGame/`에서 실행한다. 촬영은 보스 상태를 읽고 입력하는 자동 검증이다. 첫 플레이의 이해도를 증명하지 않는다.

```powershell
node tools/media.mjs font
node tools/build.mjs --out=dist/boss_trials.html
node tools/playtest.mjs "^기술 점검|^보스 대련|^수련장|^흑기사" --html=dist/boss_trials.html --jobs=2
node tools/four-boss-film.mjs --cues --preview
```

## 기술별 대조표

제목에 대련의 체력 전환선을 적었다. **굵은 글씨**는 이번 확장 기술 72종이다. 옆의 영문은 WebGame의 `move.id`다. 보스마다 ID 범위가 다르므로 `대련 ID + move.id`로 찾는다. Unity의 실제 Ability ID와 MotionKey는 별도로 결정한다. 개별 공략과 전장 사진은 [보스 도감](../../Assets/docs/design/combat/monster/WEBGAME_BOSS_DESIGN.html)에서 확인한다.

### 바람갈기 `griffin`　70% / 35%

- 주요 6종　급강하 `dive` · 다섯 갈래 돌풍 `squall` · 회오리 흡인 `vortex` · 갈래 돌진 `galeRush` · **바람 그늘** `windbreak` · **매의 눈** `falconEye`
- 서브 8종　발톱 `claw` · 쪼기 `peck` · 깃털 세례 `feathers` · 날개 되치기 `wing` · **가위바람** `scissorGust` · **내리바람** `downdraft` · **되날아온 깃** `quillReturn` · **모래 할퀴기** `sandRake`

### 만개한 드라이어드 `dryad`　70% / 35%

- 주요 5종　갈래 가시 `thornFan` · 쌍꽃 교차 광선 `retreat` · 연쇄 개화 `floralChain` · 꽃시계 `flowerClock` · 만개 `fullBloom`
- 서브 7종　휘두르기 `SweepL` · 꽃술 광선 `beam` · 꽃밭 `flower` · **꽃받침** `calyx` · **민들레 홀씨** `dandelion` · **꽃대 자르기** `shear` · **장미 울타리** `roseThorns`
- 묶어서 세는 동작　`SweepR` → `SweepL`

### 거미여왕 `queen`　80% / 50%

- 주요 5종　새끼 협공 `pincer` · 실덫 사냥 `silkRush` · 빈 둥지 `nestLeap` · 뒤집힌 그물 `webRing` · 독침 연사 `venomFan`
- 서브 7종　앞다리 연격 `forelegs` · 갈라진 그물 `silkVolley` · **턱니 집기** `fangLock` · **고치 묶기** `cocoon` · **실감개** `silkReel` · **여덟 발 구르기** `widowStep` · **독알 부화** `hatchlingEgg`

### 화염룡 우서퍼 `fire`　70% / 35%

- 주요 5종　화염 숨결 `breath` · 용암 질주 `gore` · 잿불 봉쇄 `furnace` · **불붙은 발자국** `fuse` · **불씨 떨구기** `fireBrand`
- 서브 8종　공중 급습 `plunge` · **잿불 물기** `jawEmbers` · **그을린 꼬리** `char` · **들불** `wildfire` · **불덩이 비** `fireRain` · **화산종** `bell` · **용암 갈림길** `lavaFork` · **화구 닫기** `kilnDoor`

### 식혼룡 소울이터 `soul`　70% / 35%

- 주요 5종　침식 숨결 `breath` · 흡입 후 물기 `feast` · 영혼 흡수 `devour` · **거울 속 혼** `lookingGlass` · **혼의 종소리** `toll`
- 서브 8종　공중 급습 `plunge` · **허깨비 턱** `echoFang` · **상여 행렬** `mourner` · **혼불 고리** `specter` · **망각의 낫** `oblivion` · **영혼의 뒤끝** `wake` · **그림자 손** `shadowGrasp` · **혼의 대가** `soulPrice`

### 뇌광룡 테러브링어 `storm`　70% / 35%

- 주요 5종　갈래 번개 숨결 `breath` · 지면 전류 `conduct` · 뇌진파 `thunderWaves` · **피뢰침 잇기** `relay` · **번개 바둑판** `stormGrid`
- 서브 8종　공중 급습 `plunge` · **갈퀴벼락** `forkFlash` · **합선** `shortCircuit` · **마찰 전기** `staticLeap` · **전광 날개** `voltWings` · **엇갈린 섬광** `sparkCross` · **먹구름** `thunderhead` · **수직 방전** `lightningRod`

### 숲의 수호자 `warden`　70% / 40%

- 주요 5종　세 뿌리 `eruption` · 대지의 분노 `grandBlast` · 초록 길과 재생 `regrowth` · **담쟁이 사슬** `tendril` · **잠든 숲** `listen`
- 서브 7종　가지 휘두르기 `swipeL` · **발목 덩굴** `snag` · **껍질 파편** `barkSplinters` · **끈끈이 수액** `sapPool` · **쓰러지는 고목** `timber` · **가지 올려치기** `canopy` · **터지는 꼬투리** `seedPods`
- 묶어서 세는 동작　`swipeLR` → `swipeL` · `trample` → `grandBlast`

### 용암 뿔마수 `brute`　65% / 35%

- 주요 5종　두 뿔 냉각 `horns` · **풀무질** `bellows` · **등불 끄기** `backdraft` · **붉은 주물** `castingMold` · **숯길** `coalTrain`
- 서브 7종　앞발 후리기 `swipe` · 압력 분출 `vent` · **송곳뿔** `spur` · **용재 파편** `slag` · **불기둥** `smokestack` · **튀는 불씨** `cinderSkip` · **집게뿔** `forgeClamp`

### 바위손 `golem`　62% / 32%

- 주요 5종　돌기둥 충돌 `castStone` · 지진 `quake` · 낙석 `rockfall` · **저울바위** `counterweight` · **밀려나는 단층** `faultShift`
- 서브 8종　돌주먹 `hookL` · 주먹 발 연격 `combo` · 발구르기 `stomp` · **손등 밀치기** `knuckle` · **맞물린 맷돌** `grind` · **쐐기돌** `keystone` · **벽 튕기기** `bankShot` · **두 손 압착** `stonePress`
- 묶어서 세는 동작　`quarryRam` → `castStone`

### 천룡 만앵 `sakura`　70% / 40%

- 주요 5종　꽃비 `petals` · 공중 사냥 `sky` · 겹꽃 착지 `twinBloom` · **꽃잎 나루** `silkRoad` · **달맞이 춤** `moonWheel`
- 서브 8종　물기 `bite` · 할퀴기 `claw` · 꼬리 회전 `tail` · 벚꽃 숨결 `breath` · **접힌 부채** `fanFold` · **꽃맥** `petalSpine` · **이슬방울** `dew` · **봉오리 물기** `budBite`

### 흑기사 바르덴 `knight`　60% / 30%

- 주요 5종　균열 `rift` · 낙하검 `plunge` · 검의 왕관 `crown` · 일식 `eclipse` · 공중검 일제 사격 `volley`
- 서브 8종　꿰뚫기 `skewer` · 베어 넘기기 `sweep` · 올려베기 `upper` · 심판 `judge` · 장타 `palm` · 돌진 베기 `dash` · 돌진 폭발 `blast` · 광란 `fury`
