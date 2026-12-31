# Unity 보스 대련 적용 및 검증

[격리 Play 영상](Unity_BossTrials.mp4) · [구현 지침](webgame-boss-unity-guide.md) · [웹 기술 도감](../../Assets/docs/design/combat/monster/WEBGAME_BOSS_DESIGN.html)

훈련장 준비 화면에서 보스 모드와 상대를 선택한다. 자유 대련은 체력 단계·거리·재사용 조건에 맞춰 행동을 고른다. 첫 수를 지정하면 그 한 번은 체력 단계와 이미 사용한 횟수의 제한을 풀고, 이후에는 자유 선택으로 돌아간다. 검증용 영상은 청운을 사용했다. 시작 거리와 첫 수, 일부 이동과 무적을 제어하고 별도 카메라로 촬영했다. 소리는 실제 재생 프레임을 기록해 같은 파일을 편집 단계에서 다시 섞었다.

## 영상에서 바로 보기

[화염](Unity_BossTrials.mp4#t=0) · [침식](Unity_BossTrials.mp4#t=5.92) · [갈래 번개](Unity_BossTrials.mp4#t=12.04) · [저울바위 성공과 실패](Unity_BossTrials.mp4#t=18) · [기둥과 외벽 충돌](Unity_BossTrials.mp4#t=29.74) · [다른 보스의 대응 장면](Unity_BossTrials.mp4#t=48.18) · [흑기사 검진과 연속 요격](Unity_BossTrials.mp4#t=89.7)

전체 1분 55초, 1280×720, H.264, 스테레오 AAC로 저장했다. 19개 장면, 3,439프레임을 디코딩하고 음량을 검사했다. 훈련장 바닥 격자는 거리와 판정을 보기 위해 그대로 뒀다.

## 적용 범위

독립 기술은 주요 56개와 서브 84개다. 좌우 변형과 흑기사의 후속 동작 3개는 독립 기술 수에서 제외했다. 아래는 실스폰에서 기록한 대표 기술이다. 각 기술은 Ability ID에서 맨 앞의 `Boss.`를 뺀 문자열을 MotionKey로 쓴다.

| 상대 | 주요 | 서브 | Ability ID | MotionKey |
| --- | ---: | ---: | --- | --- |
| 바위손 | 5 | 8 | `Boss.Trial.Golem.Counterweight` | `Trial.Golem.Counterweight` |
| 숲의 수호자 | 5 | 7 | `Boss.Trial.ForestWarden.Tendril` | `Trial.ForestWarden.Tendril` |
| 용암 뿔마수 | 5 | 7 | `Boss.Trial.LavaBrute.CastingMold` | `Trial.LavaBrute.CastingMold` |
| 천룡 만앵 | 5 | 8 | `Boss.Trial.SakuraDragon.TwinBloom` | `Trial.SakuraDragon.TwinBloom` |
| 바람갈기 | 6 | 8 | `Boss.Trial.Griffin.Windbreak` | `Trial.Griffin.Windbreak` |
| 만개한 드라이어드 | 5 | 7 | `Boss.Trial.Dryad.RoseThorns` | `Trial.Dryad.RoseThorns` |
| 거미여왕 | 5 | 7 | `Boss.Trial.SpiderQueen.WebRing` | `Trial.SpiderQueen.WebRing` |
| 화염룡 우서퍼 | 5 | 8 | `Boss.Trial.Usurper.Breath` | `Trial.Usurper.Breath` |
| 식혼룡 소울이터 | 5 | 8 | `Boss.Trial.SoulEater.Breath` | `Trial.SoulEater.Breath` |
| 뇌광룡 테러브링어 | 5 | 8 | `Boss.Trial.TerrorBringer.Breath` | `Trial.TerrorBringer.Breath` |
| 흑기사 바르덴 | 5 | 8 | `Boss.Trial.DarkKnight.Volley` | `Trial.DarkKnight.Volley` |

바위손의 돌기둥 충돌은 `Boss.Trial.Golem.CastStone`과 `Trial.Golem.CastStone`이다. 흑기사의 후속 기술은 `DarkKnight.SwordField`, `DarkKnight.Intercept2`, `DarkKnight.Intercept3`에 같은 접두어를 붙인다.

## 작업 경로

- `Assets/03.Prefabs/Actor/Monster/Trials` 아래의 전용 프리팹과 `Assets/10.Datas/Actor/Boss/Trial/<종류>` 아래의 정의·AbilitySet·MotionSet·행동 데이터를 연결했다. 기존 일반 몬스터와 흑기사의 원본은 유지했다. `ActorDatabase.asset`과 `TrainingGroundConfig.asset`에 각 11건을 추가했다.
- `Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_Trial_*.json`과 생성한 BT 11개가 대련 상대의 행동을 결정한다. `Assets/02.Scripts` 아래 `Scene/TrainingGroundSession.cs`, `UI/Scene/UI_Scene_TrainingGround.cs`와 `GameActor/Component/Enemy/EnemyCombat*.cs`가 첫 수와 대련 진행을 맡는다.
- `Data/Combat/CombatData.cs`와 `BossPatternSO.cs`에서 공격 데이터를 연결하고, `GameActor/Combat/Boss`에서 공격과 반격, 피신 지점, 판정과 이펙트를 진행한다. 브레스의 부채꼴 폭과 이동은 같은 바닥 좌표를 쓴다. `BossField.shader`와 `BossFieldView.Breath.cs`가 분출을 그리고 `PlayerActor.ContactAilment.cs`가 화상·침식·감전을 적용한다.
- Blender MCP로 바위손의 네 동작과 돌 조각, 가속·감속 곡선을 제작했다. 그 외 몬스터는 기존 클립에 구간 편집과 타이밍 보정을 적용했다. 흑기사의 승인 클립은 유지했다. 편집 원본과 재생성용 파일은 `Tools/BossPort/Impact.blend`, `Motion.py`, `Golem.py`, `Curves.json`, `Golem.json`이다.
- [Breviceps의 용 소리](https://freesound.org/people/Breviceps/sounds/479380/)와 [rubberduck의 괴물 효과음](https://goodgamesounds.com/sound-effects/creatures-and-monsters/)에서 받은 CC0 음원 10개는 `Tools/BossPort/Audio`에 보존했다. `Sound.ps1`로 가공하는 울음·피격음 13개와 프로젝트의 Basic RPG Sounds에서 조합한 세 가지 분사음은 `Assets/06.Sounds/SFX/BossTrial`에 둔다.

## 확인한 범위

| 검사 | 확인 결과 |
| --- | --- |
| Unity 컴파일과 연결 | 오류 0건. `BossTrialAuthoring.Check()`에서 후속 기술 포함 143쌍과 참조, 공격 단계, 이벤트를 확인했다. 대상 BT 11개를 임포트하고 저장소의 엄격 검사에서 오류와 경고가 없었다. |
| 기술 대조 | `Validate.mjs`로 Unity에 저장된 143쌍의 체력 범위, 사거리, 가중치, 재사용 시간, 예고 시각과 판정 도형을 변환 입력과 대조했다. 오류 0건. 지침의 확장 72종은 규칙과 도형, 시각 조합이 모두 달랐다. 기존 기술 중 천룡과 그리핀의 할퀴기, 세 용의 공중 급습은 각각 판정을 공유한다. |
| EditMode | `UPlayGround.Combat.Tests.BossTrialTests` 10개 통과. 접지·거리·높이 경계, 점프에 해당하는 비접지, 이탈 후 복귀, 정지와 감속, 시간 경계, 갈래 번개와 요격을 검사했다. |
| 저울바위 | 격리 Play에서 30·60·120fps로 각각 성공과 실패를 확인했다. 0.8초를 채우면 세 조건에서 모두 약 2.20초에 반격이 열리고 5.40초에 끝났다. 실패하면 한 번만 맞고 돌은 되돌아가지 않았다. |
| 돌기둥 충돌 | 기둥은 5.50~9.03초, 외벽은 6.47~8.50초 동안 실제 기절이었다. 측정값에는 프레임 경계가 포함된다. |
| 브레스 | 무적을 해제한 별도 실험에서 화상 틱당 3, 침식 2.75와 시전자 회복, 감전 2.25와 이동 속도 75%를 확인했다. 강제 회피 뒤 범위 밖으로 이동하면 화상 피해가 사라졌고 범위로 돌아가면 재적용됐다. |
| 자유 대련과 중단 | 자유 선택으로 바위손의 연속 공격이 나왔다. 기절과 체력 0을 강제해 사망 후 기상하지 않는 것을 확인했다. 재시작 후 상대·위험 표시와 무적이 남지 않았다. |

## 남은 차이와 사용자 테스트 대기

- 이번 영상은 대표 기술의 검증용이다. 전 기술을 모든 체력·거리·재사용 조합에서 플레이하거나, 추가 72종 각각의 대응이 서로 다른지 전수 확인하지 않았다. 일부 웹 소환·파생 동작은 공용 판정으로 옮겼고 검진의 배치는 고정형이다.
- 동료를 교체하는 순간과 판정 마지막 프레임의 사망, 검 회수 뒤 다음 일격이 격파 게이지에 주는 35% 효과은 독립적인 실플레이로 확인하지 못했다. 재시작 때 기존 `LayaTrainingHost.cs` 84행의 요약 표시에서 null 참조가 한 차례 발생했다. 대련 진입 전 메시와 재질 수 불일치 로그도 관찰했다. 두 항목은 이번 작업에서 수정하지 않았다.
- **사용자 테스트 대기** — 기본 TPS 카메라에서 설명을 끈 채 피신 지점과 반격 시작을 읽을 수 있는지, 모션의 무게감과 조작 난이도, 효과음 크기를 확인한다. Player와 Addressables 빌드는 실행하지 않았다.

## 재현 방법

1. 프로젝트 루트에서 `node Tools/BossPort/Port.mjs`를 실행하면 웹 정의로부터 임시 입력과 대상 BT 원본이 생성된다. 데이터 재저작이 필요할 때만 Unity Editor의 `Combat.AuthorBossTrials`를 실행한다. 검사는 `UPlayGround.Tool.Editor.Combat.BossTrialAuthoring.Check()`와 `node Tools/BossPort/Validate.mjs`를 쓴다.
2. 격리 Play에서 청운으로 시작한 다음 같은 네임스페이스의 `BossTrialFilm.Travel()`로 대련장에 들어간다. 아래 폴더명에서 끝의 30을 제거하고 쉼표로 이어 `BossTrialFilm.Start("Usurper.Breath,SoulEater.Breath,TerrorBringer.Breath",30,true)`와 같이 촬영한다. 다음 묶음 전에는 시작 위치와 방향을 복원한다.
3. 촬영을 모두 마친 후 FFmpeg 경로를 환경 변수 `FFMPEG`에 지정하고 아래 명령으로 영상과 소리를 합친다. 중간 프레임과 컷은 `output/BossPort` 아래에만 생성된다.

```powershell
node Tools/BossPort/Film.mjs Usurper.Breath30 SoulEater.Breath30 TerrorBringer.Breath30 Golem.Counterweight.pad30 Golem.Counterweight30 Golem.CastStone.pillar30 Golem.CastStone.wall30 ForestWarden.Tendril.escape30 LavaBrute.CastingMold30 SakuraDragon.TwinBloom.goal30 Griffin.Windbreak.goal30 Dryad.RoseThorns30 SpiderQueen.WebRing30 SoulEater.LookingGlass30 TerrorBringer.Relay.goal30 DarkKnight.Volley30 DarkKnight.SwordField.pick30 DarkKnight.Intercept2.align30 DarkKnight.Intercept330
```
