# 액터 렉돌 (시체 처리·피격 부위 임팩트)

## 현재 판정

**Imp 8방향 촬영 및 사망 후 잔동작 감쇠 반영.** 사용자가 11° 제한을 적용한 Imp Play 영상의 쓰러지는 동작에 만족했고 비교 영상에서 시체가 덜렁거린다고 피드백했다. 초기 충격과 척추 제한을 유지하고 몸통이 느려질 때 손발을 포함한 전신의 각감쇠를 높인다. 8방향 결과의 시각 품질과 타격감은 `사용자 테스트 대기`.

## 방식 (PuppetMaster 참조, 자체 경량 구현)

- 애니메이션 스켈레톤과 분리된 **프록시 물리 본**(Rigidbody·콜라이더·ConfigurableJoint)을 둔다. 프록시는 런타임에 액터에서 분리해 월드 공간에서 시뮬레이션한다.
- 프록시는 Slerp 드라이브(조인트 `targetRotation`)로 **애니메이션 포즈를 추종**한다(PuppetMaster의 muscle weight에 해당).
- 최종 본 회전은 본마다 **애니메이션과 물리를 가중치로 섞는다**(mapping weight에 해당).
- 사망: 물리 전환 직전의 상대 회전을 한 번 기록한다. `_deathDriveFadeSeconds`(0.3초) 동안 회전 스프링을 기존의 10%까지 낮춘다. 위치 고정은 없으며 `_freezeAfterSeconds`(6초) 뒤 키네마틱으로 고정한다. 피격 중에는 계속 모션을 추종한다.
- 피격: 맞은 본에서 그래프 거리마다 `_impactFalloff`를 곱한 가중치를 주고 그 부위만 `_impactDuration` 동안 물리에 넘겼다 되돌린다.
- 참조: 공식 레퍼런스(root-motion.com/puppetmasterdox)의 검색 요약으로 weight 3종(mapping·pin·muscle)과 Kill(`killDuration`·`deadMuscleWeight`)/Freeze 개념을 대조했다. 본문 전체는 읽지 않았다. 차이: PuppetMaster의 pinWeight는 목표 위치로 AddForce를 주는 별도 핀이고, 이 구현은 조인트 구동 하나로 포즈를 추종한다.

## 구성

배치·재배치·제거는 [액터 렉돌 스킬](../../.claude/skills/uplayground-ragdoll/SKILL.md)을 따른다. 정적 검사기는 Imp·Skeleton_Sword·Skeleton_Bow에서 각각 본 17개와 조인트 16개의 연결 및 DB 프리팹 GUID를 확인했다. Slime 직접 배치 없음, DB GUID 불일치, 메모리에서 잘못 지정한 부모·연결 강체·원본 본을 구분했다. 프리팹 상속과 실제 Play 판정은 별도 확인한다.

| 구분 | 위치 |
|---|---|
| 런타임 | `Assets/02.Scripts/GameActor/Component/Common/Ragdoll/ActorRagdoll.cs` |
| 사망 추종력 | [공통 설정](../../Assets/10.Datas/Combat/Resources/RagdollDeathSettings.asset) · [SO](../../Assets/02.Scripts/Data/Combat/RagdollDeathSettingsSO.cs) · 기존 프리팹 재배치 불필요 |
| 회귀 검사 | [ActorRagdollDeathTests](../../Assets/Tests/EditMode/Combat/ActorRagdollDeathTests.cs) · 목표 회전 유지, 설정 로드, 사망·동결 후 원래 제한 복원, 몸통 감속과 부활 시 감쇠 복원 |
| 몬스터 연동 | `GameActor/Object/Monster/MonsterActor.Ragdoll.cs` + `MonsterActor.cs`의 호출 지점(`RecordRagdollHit`, `PlayRagdollHitImpact`, `BeginRagdollDeath`, `RecordRagdollFinishHit`, `ResetRagdollForRevive`) |
| 빌더 | `GameActor/Editor/Ragdoll/ActorRagdollBuilder.cs`, `ActorRagdollBuilderWindow.cs` (툴 런처 "렉돌 빌더") |
| 배치 데이터 | 프리팹의 `RagdollProxy` 자식(`RB_<본>`)과 `ActorRagdoll`(본 목록·튜닝). 몬스터 프리팹은 `.gitignore` 대상이라 Git에 잡히지 않는다 |
| 레이어 | `Ragdoll`(20번). 환경 레이어(Default·Ground)와만 충돌하고 KCC 대상에서 제외 |

사용: 툴 런처 → 렉돌 빌더 → 프리팹 추가 → "렉돌 배치". 재배치는 프록시를 다시 만들고 `ActorRagdoll`의 기존 튜닝 값은 유지한다. 제거는 "렉돌 제거".

## 배치 현황과 검증 (개선 전)

| 프리팹 | 상태 |
|---|---|
| MonsterActor_Skeleton_Sword | 17본. Play에서 헤드·팔·가슴 타격→치명타, 경사면 붕괴·디졸브 촬영 확인 |
| Monster_Imp | 17본. 최종 코드로 Play 촬영 확인 |
| MonsterActor_Skeleton_Bow | 17본. Play에서 `Impact`→`Off`→`Dead` 전환, 콘솔 오류·경고 0건 확인(촬영 없음) |
| Monster_Slime | 비-Humanoid 시험용으로 4본 빌드는 성공했으나 Play 확인 전이라 제거함 |

- 영상(작업 공간, 임시): `output/ragdoll/ragdoll_showcase.mp4`(Skeleton_Sword, 키네마틱 순서 수정 전 코드), `output/ragdoll/ragdoll_imp_final.mp4`(Imp, 최종 코드).
- 키네마틱 속도 설정 순서 수정 후 재생에서 "kinematic body" 경고 0건.
- 비-Humanoid 본 선택(메모리 시험): Slime 4본, Griffin_Brown 22본(상한)·꼬리 본 포함. 콜라이더·조인트 생성은 Slime에서 오류 없이 성공. 비-Humanoid의 Play 동작은 미확인.
- 무기는 `hand_r` 자식이라 시체와 함께 움직인다. 촬영에서 시체 옆에 서 있던 얇은 검 모양 물체는 몬스터 무기가 아니며 정체(드롭 아이템 추정)는 미확인.

## 사망 후 잔동작과 8방향 검증

- Humanoid 척추가 있는 액터만 적용한다. 사망 물리 전환 뒤 0.66초는 초기 감쇠를 유지한다. 골반과 모든 척추의 속력이 각각 1.2m/s 미만인 시간이 누적 0.3초가 될 때까지 각감쇠를 원본에서 18로 올린다. 몸통이 다시 빨라지면 증가를 보류한다. 지면 접촉 자체를 판정하지는 않는다. 부활 시 감쇠와 진행률을 원복한다. 조절값은 [공통 설정](../../Assets/10.Datas/Combat/Resources/RagdollDeathSettings.asset)에 있다.
- 독립 PhysicsScene에서 앞선 Imp 17본 시작 자세와 8방향 충격을 사용했다. 방향별 150스텝(스텝당 0.02초) 중 마지막 100스텝에 양손·양발 Rigidbody의 각속도 크기를 평균했다. 기본 2.5 유지 시 1.089rad/s, 몸통 감속 후 18까지 올렸을 때 0.608rad/s(약 44% 감소). 같은 구간 평균 선속력은 0.068 → 0.045m/s. 수치는 평지 물리 실험값이며 사람의 시각 판정과 구분한다.
- 격리 Play `20261216_232953_759`에서 Imp를 소환하고 Guide를 닫았다. 카메라와 시작 자세를 고정한 뒤 가슴을 기준으로 `BeginDeath`를 직접 호출했다. 정면에서 45° 간격으로 8회씩 기존과 개선을 촬영했다. 16회 모두 Dead 전환과 척추 11°를 확인했다. 비교판 왼쪽은 기존, 오른쪽은 개선이다. 각 영상은 30fps 816프레임(27.2초)이며 1배속이다. 비교 촬영 때는 세션에서 감쇠를 프레임별로 조절했고 런타임 코드는 FixedUpdate에서 갱신한다. AI·공격 판정·디졸브는 비교에서 제외했다. 별도 `Terrain_1_4` 나무 ID 오류가 1건 있었다.
- Data·Actor·신규 검사 소스 오프라인 컴파일과 Unity 재컴파일 통과. 콘솔 오류 0건, SO의 최종 감쇠 18 로드 확인. EditMode 검사는 다른 Play 진입과 겹쳐 시작 실패(실행 0건). 공중 촬영 후에는 다른 보행 작업이 Editor를 사용해 재실행하지 못했다.

## 공중 사망과 강한 밀림

격리 Play `20261217_000504_136`(RiverBasin4km)에서 최종 렉돌 코드로 Imp를 촬영했다. 저장된 프리팹·공통 SO는 변경하지 않았다. [검증 절차](../../.claude/skills/uplayground-ragdoll/references/validation.md)에 따라 측정한 값은 골반 시작점 대비 최고 상승량과 마지막 프레임의 진행 방향 수평 변위다. 착지 뒤 미끄러짐을 포함한다.

| 같은 위치에서 BeginDeath 직접 호출 | 최고 상승 | 수평 이동 |
|---|---:|---:|
| 일반 | 0.00m | 0.95m |
| 아래로 충격 후 위로 반동 | 3.14m | 5.24m |
| 위로 쳐올리기 | 2.81m | 5.43m |
| 강한 수평 밀림 | 0.99m | 11.55m |

- 임시 속도 변화량은 내려찍기에서 아래로 5.2m/s를 더하고 0.24초 뒤 전방 3.3·상향 8.4m/s, 쳐올리기에서 전방 2.6·상향 6.5m/s, 강한 밀림에서 전방 8·상향 4.4m/s다. 지면 자체 반발력이나 통상 공격의 수치로 해석하지 않는다. 네 경우 모두 척추 11°와 마지막 각감쇠 18을 확인했다.
- 별도 두 개체에서 `ReceiveHit` 치명타와 초기 추가 속도·회전을 조합해 Dead 전환과 착지를 촬영했다. 내려찍기 후 반동은 2.61m 상승·6.21m 이동, 강한 밀림은 1.06m 상승·9.20m 이동이었다. 촬영 개체만 시체 유지 시간을 1.5초로 조절했다. 실제 공격 모션이나 판정으로 재현한 결과는 아니다.
- 장거리 시험에서 추적 카메라에 그림자만 남는 프레임이 있었다. 촬영 중 스킨 표시 범위를 프록시 주위로 조정해 재촬영했다. 일반 게임 카메라에서의 재현과 원인 확인은 남아 있다. 세션 중 기존 Terrain_1_4 나무 ID 불일치 오류가 1건 있었다.

## 구겨짐 개선과 남은 검증

기존 Imp 영상에서 착지 직후 몸통과 다리가 겹쳐 보였다. 사망 전환 시 관절 목표를 한 번만 기록하고 `deadMuscleWeight`를 0.1로 둔다. Humanoid의 Spine 부위는 사망 중에만 `spineLimitDegrees`(11°)로 각 축의 회전 범위를 제한한다. 더 좁은 원본 제한은 유지하며 부활하면 원래 값을 복원한다. 0이면 제한을 추가하지 않는다. 기존 세 프리팹은 Spine·Chest·UpperChest가 각각 22°이므로 여러 관절이 같은 방향으로 굽을 때 몸통이 크게 접힐 수 있다.

### 확인 근거와 범위

- 격리 Play `20261216_230336_050`(Raon, RiverBasin4km). Imp를 소환해 Guide를 닫고 가슴에 `ReceiveHit` 치명타를 주었다. 22°와 11° 모두 Off → Dead 전환을 확인했다. 실제 두 촬영은 서로 다른 위치와 방향이므로 정량 비교에 쓰지 않았다. 11° 영상은 코드 반영 전 프록시 제한을 세션에서 설정한 30fps 90프레임이다. 시작 시 `Terrain_1_4` 나무 원본과 ID 표 불일치 예외 1건이 있었다.
- 같은 Imp 타격 직전 17본 자세를 복사해 독립 PhysicsScene의 평지에서 0.02초씩 100회 진행했다. 충격 방향은 (-0.14, 0.15, 1)을 정규화한 뒤 수직축 기준 45°씩 회전했다. 가슴에 3.6m/s, 나머지 본에 1.26m/s를 주고 목표 회전·잔여 추종력 10%를 유지했다. 아래는 각 시행 중 머리와 골반 프록시 원점 사이의 최소 직선거리(m)다. 비교 영상은 0°의 22°·11° 조건을 0.5배속으로 두 번 재생한다. 물리 결과를 스킨에 적용한 영상이라 실제 피격 연출·드롭·디졸브는 포함하지 않는다.

| 관절 제한 | 0° | 45° | 90° | 135° | 180° | 225° | 270° | 315° |
|---|---|---|---|---|---|---|---|---|
| 22° | 0.310 | 0.297 | 0.380 | 0.554 | 0.550 | 0.527 | 0.480 | 0.277 |
| 15° | 0.431 | 0.378 | 0.430 | 0.541 | 0.577 | 0.521 | 0.506 | 0.387 |
| 11° | 0.455 | 0.371 | 0.436 | 0.523 | 0.549 | 0.534 | 0.520 | 0.427 |
| 8° | 0.495 | 0.404 | 0.453 | 0.523 | 0.564 | 0.540 | 0.533 | 0.444 |

11°에서 가장 짧은 거리가 0.277m에서 0.371m로 늘었다. 8°는 더 곧게 유지되지만 굽힘 여유를 남기기 위해 11°를 택했다. 일부 방향은 거리가 줄었으며 거리만으로 관절 역꺾임이나 자연스러움을 판정할 수 없다. 팔꿈치·무릎 축을 좁힌 시험에서 발이 교차했고 비인접 충돌을 추가해도 해소되지 않아 둘 다 반영하지 않았다. 세 프리팹의 바인드 자세에서 잔여 추종력 0·10·20%만 바꾼 평지 시험은 착지 후 머리와 골반 사이 거리에 뚜렷한 차이가 없었다.

척추 제한 반영 당시 세 프리팹 모두 Humanoid, 각 척추의 원본 제한 22°와 SO 11°를 확인했다. EditMode `ActorRagdollDeathTests` 4/4 통과(작업 `d09be10f151742c8b8fccf04abd6fd2c`). 이후 Imp 8방향 Play에서 척추 11° 자동 적용을 확인했다.

**현상.** 사망 후 시체가 뼈대가 접히듯 납작하게 구겨진다(촬영 `ragdoll_imp_final.mp4` 후반, Skeleton_Sword 후반 참조). 사람이 쓰러진 자세가 아니라 천이 흘러내리는 모양이다.

**변경 전 원인 가설(우선순위 순, 인과관계 미검증).**

1. **관절 제한이 느슨하고 축이 맞지 않는다.** 빌더는 부위별 대칭 제한각(팔 80°·다리 75°·팔꿈치/무릎 90~95°)을 본 로컬 축에 그대로 건다. 팔꿈치·무릎은 한 방향으로만 꺾여야 하는데 어느 축이 굽힘 축인지 계산하지 않아 양방향·비틀림이 열려 있다. `ActorRagdollBuilder.GetLimits`, `ConfigureJoint`.
2. **추종력이 0으로 빠진다.** 사망 시 `ComputeDriveStrength`가 0.3초 만에 0까지 떨어지고 댐퍼도 `max(strength, 0.25)` 비율만 남는다. PuppetMaster는 `deadMuscleWeight`로 잔여 근육 강도를 남긴다. 완전히 힘이 빠지면 사지가 축 늘어져 접힌다. `ActorRagdoll.BuildDrive`, `_deathDriveFadeSeconds`.
3. **본끼리 충돌하지 않는다.** `ConfigureLayerMatrix`가 Ragdoll 레이어 자체 충돌을 끈다. 팔·다리가 몸통을 통과해 겹쳐 눌린다. 비인접 본 쌍(팔-몸통, 다리-다리)만 충돌시키는 선택 충돌이 필요하다.
4. **콜라이더가 얇고 짧다.** 반지름은 `RadiusRatio × 키`, 길이는 다음 본까지 거리다. 몸통은 척추 구간마다 별도 캡슐이라 서로 겹쳐 접히기 쉽다.
5. **감쇠와 질량.** 각 감쇠 2.5, 선형 감쇠 0.15, 질량 비율이 대략값이다. 착지 후 계속 움직이거나 비정상적으로 가볍게 구르는 원인일 수 있다.
6. **사망 애니메이션과의 충돌.** Die 모션이 재생되는 동안 추종 목표가 이미 쓰러진 포즈라 드라이브가 약해질 때 그 포즈로 빨려 들어가 접힌다. `_deathDelaySeconds`로 모션 후반에 전환하는 방안도 검토.

**남은 검증.**

1. 최종 코드로 스켈레톤 2종의 경사면 사망과 연속 피격 직후 사망을 확인한다. 목표 고정 이전 버전과의 동일 조건 비교는 미수행이다.
2. 몸통 접힘·관절 역꺾임·착지 후 반동을 구분하고 필요하면 몸통 콜라이더 조정과 전환 지연을 개별 시험한다.
3. 몬스터별로 다르게 나오면 제한각·굵기를 `Settings`나 본 목록 데이터로 분리한다. 코드에 이름 분기를 넣지 않는다.
4. Humanoid 외 몬스터(Slime·Griffin 등)는 위 개선 후에 Play 시험한다.

**완료 기준 제안.** 같은 촬영 조건에서 시체가 사람 형태를 유지한 채 쓰러지고(몸통 비접힘, 관절이 한 방향으로만 꺾임), 촬영 영상으로 사용자 확인.

## 촬영·검증 절차(재사용)

- Play 진입: `uplay_session start(Raon)` 후 `status`가 READY일 때까지 대기(1~3분). 적 첫 등장 시 **Guide 팝업이 게임을 일시정지**시키므로 `uplay_input run`으로 `{press:"Cancel", map:"UI"}`를 보내 닫고 `uplay_state snapshot`의 `paused:false`를 확인한 뒤 촬영한다.
- 소환: `uplay_cheat run spawnActor {actorId, count, distance}`. 액터 ID는 `Assets/10.Datas/Actor/DataBase/*.asset`의 `actorId`.
- 촬영: `execute_code`(codedom, C# 6)에서 `Time.captureFramerate=30`, 별도 Camera+RenderTexture로 프레임마다 JPG 저장 후 ffmpeg로 mp4 인코딩. 타격은 `HitRequest` 생성자를 리플렉션으로 채워 `MonsterActor.ReceiveHit`을 호출한다(`in` 인자는 codedom에서 직접 호출 불가). AI는 컴포넌트 이름에 `AIController`·`BehaviorTreeRunner`·`Detection`이 들어간 것을 끈다. 몬스터가 파괴된 뒤 콜백이 예외를 내지 않게 null 검사로 종료한다.
- 제약: `execute_code` 안전 검사가 `AssetDatabase.DeleteAsset`·`File.Delete`를 막는다. 다른 사람의 스크립트 수정으로 Editor가 "컴파일 중"에서 멈추면 세션이 시작되지 않는다. 이때는 Editor 재시작이나 잠금 파일 삭제 없이 안정될 때까지 기다린다.

## 알려진 한계

- 관절 축·제한각은 부위별 기본값이다(위 가설 1).
- 피격 임팩트는 기존 피격 연출(색 플래시·Hit 모션) 위에 얹히므로 과하면 `_impactVelocity`를 낮춘다. 기본값은 7, 폴오프 0.72, 최소 추종 0.05, 추종 주파수 5Hz.
- 무기 외 소품(방어구·망토 등)은 렉돌 본의 자식인 만큼만 따라간다.
- 사용자 플레이 체감과 다수 동시 사망 성능은 미확인.
