# WebGame 전투의 타격감·VFX·사운드 개선 요청문

WebGame에서는 공격이 맞는 순간과 힘을 모아 터뜨리는 순간이 즐겁다. Unity 본편에 이식된 전투에서도 그 차이를 손과 눈과 귀로 느낄 수 있게 개선해 줘. **쌍검으로 연달아 긋다가 손을 떼면 마지막 교차 베기 한 번에 힘이 실리고, 같은 동작을 허공에 쓰면 맞히지 못했다는 걸 바로 알 수 있어야 한다.** 피해 숫자를 가려도 이 차이가 남아야 한다.

현재 작업 트리에서 WebGame과 본편을 직접 비교하고, 원인을 확인한 뒤 코드·SO·MotionSet·프리팹·효과음을 필요한 만큼 수정해서 실제 본편 플레이까지 검증해 줘. 조사나 제안으로 끝내지 마. 웹은 비교 기준으로 보존하고, 별도 체험 모드 없이 평소 플레이에 적용해 줘.

## 1. 먼저 쌍검 한 연계에서 원인을 분리해 줘

1. 저장소의 `AGENTS.md`를 따르고 [웹 무기 이식 현황](../work-status/weapon-web-port.md), [전투 저작 가이드](../../Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md), [전투 피드백 작업 기록](../work-status/combat-feel.md), [VFX 스킬](../../.claude/skills/uplayground-vfx/SKILL.md), [사운드 셋업](../SOUND_SYSTEM_SETUP_GUIDE.md)을 필요한 부분부터 확인해 줘. 기존 미커밋 작업을 보존하고 현재 출전 캐릭터가 참조하는 데이터를 기준으로 삼아 줘.
2. [WebGame 실행 방법](../../WebGame/README.md)을 보고 해당 무기의 새 규칙이 켜진 수련장과 Unity 본편에서 월영을 선택해 줘. **약공격 적중 → 기세 3칸에서 강공격을 유지해 난무 → 3칸을 소모한 교차 베기**를 재현해 줘. 같은 공격을 헛치기, 단일 적, 여러 적, 방패에 막히는 상황으로 나눠 봐. Unity 수정 전부터 같은 적·거리·TPS 구도·음량으로 소리가 담긴 짧은 영상을 남겨 줘.
3. [battle.js](../../WebGame/src/combat/battle.js)의 `heroHit`·`warded`·`pricked`, [dual.js](../../WebGame/src/data/dual.js), [weights.js](../../WebGame/src/data/weights.js), [enemy.js](../../WebGame/src/combat/enemy.js), [fx.js](../../WebGame/src/render/fx.js), [camera.js](../../WebGame/src/render/camera.js), [audio.js](../../WebGame/src/core/audio.js)의 `GameAudio.hit`을 함께 봐. 웹의 `grade`, `weight`, `freeze/hold`, `lead`, `mine`이 타격의 경중, 가해자와 피격자의 반응, 다수전에서 내 공격의 우선순위를 어떻게 만드는지 추적해 줘.
4. 실제 피해 확정 시각을 0으로 두고 무기가 닿아 보이는 순간, 충돌음이 들리기 시작한 시점, 접점 섬광, 적의 첫 움찔, 양쪽 정지와 해제, 카메라 반동, 다음 입력이 반영된 시점을 비교해 줘. 기록은 프레임 또는 비감속 시간 기준 ms로 남겨 줘. 재생 호출과 녹음에서 들리는 첫 소리를 구분해 줘. 무음 영상과 화면 없이 듣는 소리도 비교해서 가장 큰 문제부터 고쳐 줘.

### 현 작업 트리에서 먼저 검증할 단서

아래는 2026-12-28 기준 파일에 저장된 값이다. 상속·오버라이드·미사용 자산이 섞일 수 있으니 실제 실행 횟수나 원인 확정으로 해석하지 말고 작업 시작 시 다시 확인해 줘.

| 관찰 | 확인할 내용 |
|---|---|
| 웹 난무 중간 타격의 공격자 정지 설정은 10ms, 3칸 교차 베기는 90ms다. 본편 [Flurry0](../../Assets/10.Datas/Ability/Player/Signature/GA_DualBlade_Move_Flurry0.asset)와 [Cross3](../../Assets/10.Datas/Ability/Player/Signature/GA_DualBlade_Move_Cross3.asset)에도 같은 수치가 있지만 둘 다 `useManualOverride=0`이다. | `AttackReactionProfile.Resolve()`는 이 수동값을 건너뛴다. [ContinueFlurry](../../Assets/02.Scripts/GameActor/Component/Player/PlayerCombat.Attack.cs)는 두 동작을 모두 `HeavyAttack`으로 만든다. 일반 적중에서 두 동작 모두 공통 강타 정책인 100ms로 처리되는지 `HasExplicitHitStop`, `ResolveContact`, 최종 정지 요청과 실제 해제 시각으로 확인해 줘. |
| `Assets/10.Datas/Ability/Player/Signature/GA_*.asset`에서 `overrideHitStop=1`이면서 `useManualOverride=0`인 반응 설정이 266개다. 명시된 `impactRole` 309개는 모두 `Default`다. | 역할을 지정하면 정지 상한과 카메라·진동·사운드 선택도 달라진다. 예를 들어 현 정책의 `Flurry` 상한은 16ms, `Heavy` 상한은 90ms다. 수동값 전체 활성화나 공통 정책 일괄 상향은 피하고, 의도한 0과 연타·막타 차이를 보존해 줘. |
| 같은 범위의 `hitParticleName` 369개 중 367개가 `LiteHit`다. 현재 [FXPrefabDatabase](../../Assets/10.Datas/Path/FXPrefabDatabase.asset)에서 [CombatHit_Enemy_LightAttack](../../Assets/03.Prefabs/FX/CombatHit_Enemy_LightAttack.prefab)으로 연결된다. | 공격 전용 모션 효과와 실제 접점 효과를 따로 확인해 줘. 약타용 공용 프리팹을 바꾸면 영향받는 다른 전투도 확인해 줘. |
| 플레이어 `MotionSet/Player/Signature`의 창 `PlaySoundEvent` 50개가 모두 `SFX_Slash_Generic.wav`를 직접 참조한다. 본편 공통 약·강 충돌음은 각각 `blade_hit_07.wav`, `blade_hit_08.wav`다. | 웹에서는 이 두 소리가 모두 `hitFlesh` 후보에 들어간다. 찌르기와 베기의 차이, 강타에서 저음이 더해지는 방식, 같은 샘플의 반복을 직접 들어 봐. 빈 `soundKey`도 `audioClip`이 있으면 재생된다. |

## 2. 기존 전투 구조에서 고쳐 줘

- **대상 선정** — `Assets/10.Datas/Party/PlayerCharacters`에서 실제 `AbilitySetSO`와 부모·교체 항목을 따라가. `GameplayAbilitySO.Variant → UPlayGroundMotionAbilityPayloadSO.attackInfo → AbilityAttackInfo.motionKey → 액터의 무기별 MotionSet`을 역추적해 줘. `baseInfo.hitPhases`와 `BeginCollisionEvent.hitPhaseIndex`를 맞춰 보고 투사체·지연타·`WeaponTechniqueEvent` 등 별도 진입점도 확인해 줘. 무기나 캐릭터 이름으로 런타임 예외를 만들지 마.
- **타격감** — `PlayerAttackController.ApplyHitPhase`에서 `AttackData`로 넘어가는 값과 `MotionImpactResolver`, [PlayerExecutionPolicy](../../Assets/10.Datas/Combat/Policy/PlayerExecutionPolicy.asset), `CombatFeedbackDispatcher`, `GameHitStopHandler`가 최종 적용한 값을 대조해 줘. `Light / Flurry / Accent / Heavy`와 노출 보상을 타격 단계별로 구분해 줘. 공격자의 짧은 걸림, 적의 방향성 반동과 빛, 카메라 반동, 패드 진동이 한 접촉을 가리키게 해 줘. `MonsterActor.HitRecoil`과 등급별 정책을 살려 보스의 버티는 동작과 공격 예고를 유지해 줘.
- **중복 방지** — [PlayerCombat.HitDetection.cs](../../Assets/02.Scripts/GameActor/Component/Player/PlayerCombat.HitDetection.cs)의 `PlayerImpactWindow`를 유지해 줘. 각 대상의 피격 반응과 접점은 남기고, 한 판정 창의 공통 충격은 대표 적중 한 번에 실어 줘. 다음 독립 타격이나 별도 붕괴 신호까지 지워지면 안 돼. 원거리·지연 착탄은 교대 후 조작자를 멈추거나 카메라를 빼앗지 않게 해 줘.
- **VFX** — 휘두름·발사·모으기는 기존 `PlaySoundEvent`, `BeginParticleEvent`, `SlashVFXEvent`, `ActorWeaponTrailController`와 무기별 동작에 맞춰 줘. 실제 접점은 `CombatResult → PlayerCombatPresenter.ShowHit → CombatFeedbackDispatcher.ShowHitFx`에서 타격점과 방향을 확인해 줘. 헛치면 궤적과 바람만 남기고, 가드·저스트 가드·무적·실피해·가드 파괴는 실제 방어 결과에 맞춰 구분해 줘. 가드 잔여 피해에 일반 적중이 겹치는지도 봐 줘.
- **가독성과 비용** — 짧은 섬광으로 닿은 곳을, 베인 선이나 튀는 파편으로 힘의 방향을 보여 줘. 난무 중간은 작고 빨리 지우고 마무리에만 실루엣이 달라지는 강세를 줘. 기존 `Assets/03.Prefabs/FX`, `VFX`, `Effects`와 구매 자산부터 확인하고 수정은 파생본에 해 줘. 현재 `GameObjectManager.ShowFX`는 매번 생성하므로 고빈도 효과는 수명과 비용을 재고, 호환되는 입자에 기존 `IParticleEffectService` 대여·반환을 활용해 줘. 취소·교대·재사용 시 잔광과 이전 방향이 남지 않게 해 줘.
- **변경 경계** — 연출 수치는 `Assets/10.Datas/`의 SO가 소유하고 타이밍은 MotionSet이 소유한다. 실제 데이터로 해결되지 않는 부분만 기존 서비스 안에서 작게 확장해 줘. 피해량·공격 범위·판정 시각·캔슬 창·경직 규칙·자원 수급·적 AI·저장 데이터는 유지해 줘. 연출 조정 중 콤보나 회피 입력을 잃으면 원인을 찾아 고쳐 줘.

## 3. 전투 효과음을 실제로 확보하고 연결해 줘

1. **보유 음원부터 청취해 줘.** [media.mjs](../../WebGame/tools/media.mjs)의 소스 목록과 편집 길이, `Assets/ExternalAssets/SFX`, `Assets/ExternalAssets/FX`의 사운드 폴더, `Assets/06.Sounds/SFX`, [SoundDatabase](../../Assets/10.Datas/Sound/SoundDatabase.asset), 모션의 직접 참조를 대조해 줘. 사용할 수 있는 기존 클립은 재사용하고 원본과 GUID를 보존해 줘.
2. **웹에서 이미 만든 효과음도 확인해 줘.** 현재 로컬 `WebGame/raw/media/`에 WAV 71개가 있다. `daggerhit`, `daggercross`, `thrust`, `pierce`, `hafthit`, `iaido`, `riposte`, `axespin`, `axeslam`, `nock`, `loose`, `markpop`, `starbang`부터 원래 쓰임에 맞춰 들어 봐. 파일이 없으면 `WebGame/tools/*sound.py`와 `media.mjs`의 입력 원본·가공법을 확인해 줘. 원본의 사용 조건을 지키고 채택한 파생본만 본편에 넣어 줘. 웹 폴더에 런타임 의존성을 두지 마.
3. **적절한 소리가 없는 역할은 웹에서 직접 보충해 줘.** 상용 게임에 무료로 쓸 수 있는 전투 효과음을 제작자나 배포처의 원본 페이지에서 검색해 줘. 파일별로 상업 이용·편집·게임 내 배포가 명시된 것을 고르고 CC0를 우선해 줘. 표시 조건이 있으면 실제 크레딧에도 반영해 줘. 무료 다운로드 문구만 있거나 비상업 전용·출처 불명인 자료는 제외해 줘. 적합한 파일이나 팩을 **실제로 다운로드하고 압축을 풀어 필요한 소리만 추출·편집·임포트한 뒤 전투에 연결**해 줘. 후보 링크만 남기지 마. 제작자, 원본 URL, 라이선스와 확인일, 원본 파일·추출 구간, 가공 내역, 최종 경로·키를 기록해 줘. 외부 확보가 막힌 항목은 이유와 남은 소리를 구분해 줘.
4. **접촉에 맞게 섞어 줘.** 휘두름·발사음은 동작에, 충돌음은 피해가 확정된 피격자 경로인 `MonsterActor.PlayGroupedImpact → CombatFeedbackDispatcher.PlayDamageImpact` 등에 맡겨 줘. 공격자에서 같은 음을 다시 틀지 마. 날이 스치는 고음, 몸에 박히는 짧은 충격, 무거운 마무리의 저음을 필요한 타격에만 조합해 줘. 앞 무음과 긴 꼬리를 정리하고 겹쳤을 때 클리핑과 반복 피로를 확인해 줘.
5. **본편 믹서를 유지해 줘.** `SoundEntrySO`는 현재 단일 클립이다. 기존 `SoundManager`의 SFX 버스, 거리 감쇠, 피치 범위, 쿨다운, 동시 재생 수, 우선순위를 먼저 써 줘. 여러 샘플이 필요하면 기존 키와 직접 참조를 보존하면서 연속 중복을 피하게 해 줘. 적의 위험 신호와 내 타격이 동료·다단히트에 묻히지 않고, 연타 제한 때문에 마지막 한 방이 사라지지 않아야 해. 모으기·회전 루프는 해제·취소·피격·교대 때 끊어 줘.

## 4. 무기별로 다른 손맛을 확인해 줘

쌍검에서 원인이 확인되면 대검과 창으로 반대 성격의 공격을 시험하고, 현재 이식이 연결된 나머지 무기의 기본기·강공격·기술·오의까지 점검하고 개선해 줘. 아래는 우선 비교 장면이다. 이식 진행 중인 무기는 현재 실행되는 범위에서 다뤄 줘.

| 무기 | 플레이어가 구분할 순간 |
|---|---|
| 쌍검 | [flurry.js의 pitch](../../WebGame/src/combat/flurry.js)처럼 소모한 기세에 따라 음이 높아지고 한 타씩 번갈아 약해진다. 교차 베기에서만 화면과 저음이 짧게 눌린다. 중간에 회피하면 마무리음이 없다. |
| 대검 | 모으는 동안 단계가 들리고, 내려찍는 접촉과 뒤따르는 지면 울림이 분리된다. 허공에서도 나오는 지면 효과와 적 명중은 구별된다. |
| 창 | 찌르기는 진행 방향으로 맑게 뚫리고 휩쓸기는 옆으로 길게 흐른다. 창끝과 창대의 판정이 실제로 구분되는 경로에만 다른 소리를 쓴다. |
| 카타나 | 칼집에 들어가는 소리, 발도 순간의 짧은 파열, 정확한 받아치기 성공의 여운이 순서대로 들린다. |
| 검과 방패 | 검날, 방패 밀치기, 막힘, 저스트 가드와 반격의 재질과 박자가 다르다. |
| 양날도끼 | 회전 중에는 바람과 날의 주기가 살아 있고 카메라는 안정적이다. 놓아 찍을 때 한 번 크게 터진다. |
| 활 | 시위 걸기·당김·놓기와 먼 표적의 착탄이 분리된다. 표식이 깨지는 순간이 연사 속에서도 들린다. |
| 지팡이 | 가벼운 마력탄, 별 축적, 소비와 지연 폭발이 구분된다. 잔광 사이로 다음 위험 범위가 보인다. |

## 5. 완료 조건과 보고

- Unity 조작은 저장소의 `agent_bridge` 절차와 [플레이 검증 스킬](../../.claude/skills/uplayground-playtest/SKILL.md)을 따라 열린 Editor 하나와 격리 저장을 사용해 줘. Player·Addressables 빌드, 커밋, 푸시는 하지 마.
- 수정 범위에 맞춰 컴파일, SO·모션·FX·사운드 참조 검증과 관련 테스트를 실행해 줘. `CombatTuningPolicyTests`, `CombatSoundDataTests`, `MotionImpactTests`, `HitRecoilTests`, `SignatureAbilityDataTests`, `SignatureMotionEventTests`를 우선 확인해 줘. 역할별 최종 정지값, 명시한 0, 다수 적중 중복, 지연 착탄, 전용음 누락 시 대체 경로가 다시 깨지지 않게 검사해 줘.
- 본편에서 소형 적·방패병·보스·동료가 섞인 다수전과 교대 직후를 확인해 줘. 키보드·마우스와 패드로 연계·회피·취소를 확인하고, 실제 패드 진동과 가상 입력 검증을 구분해 줘. 난무와 광역기 반복 시 프레임 시간, GC 할당, 동시 FX·재생 음원 수와 종료 후 잔류를 전후 비교해 줘.
- 최종 보고에는 **어떤 공격에서 무엇이 달라졌는지**, 대표 장면의 웹·본편 수정 전·수정 후 비교, 실제 적용 수치와 확인 가능한 영상·음원 근거, 변경 파일과 음원 출처, 실행한 검사와 미검증 범위를 남겨 줘. 측정과 체감 판정을 구분하고, 마지막에 사용자가 바로 따라 할 수 있는 짧은 입력 순서와 기대 차이를 **사용자 테스트 대기**로 적어 줘.
