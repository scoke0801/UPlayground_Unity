# 전체 액터 이동 보폭

## 대형 몬스터의 이동 속도와 재생 배율 · 2026-12-22

**대형 11셋의 속도와 재생 배율을 함께 제한했다.** 이 셋들은 보폭과 배율 상한만 있고 걸음 전환·가감속 값이 0이라 `UsesStrideLimits`가 꺼져 있었다. 공통 속도(순찰·배회 3.25, 추격 6.5~7.8m/s)가 그대로 나가고 재생 배율이 그 속도를 따라갔다. 추격은 최고 1.71배까지 허용됐고, 엔트·골렘·우서퍼의 순찰은 달리기를 0.7~0.8배로 늦춰 재생했다. 출발도 약 0.2초 안에 세 걸음을 지나갔다.

같은 규칙을 데이터에만 적용했다. 코드, 스탯, 행동 트리, 공격, 회피는 바꾸지 않았다. 상한 1.2배, 걷기 복귀 = 걷기 보폭 속도, 달리기 시작 = 그 1.15배, 질주 복귀·시작 = 달리기 보폭 속도의 1.05·1.15배, 가속 9m/s², 제동 12m/s².

| 셋 | 순찰·배회 m/s | 추격 m/s | 추격 배율 | 이전 상한 |
|---|---|---|---|---|
| 엔트 · 숲의 수호자 | 3.25→2.04 | 7.8→7.18 | 1.30→1.20 | 1.49 |
| 골렘 · 스톤골렘 | 3.25→2.08 · 2.12 | 6.5 유지 | 1.11 유지 | 1.48 |
| 루시아 | 3.25→2.08 | 7.8→7.02 | 1.33→1.20 | 1.48 |
| 그리핀 일반 · 보스 | 3.25→1.52 | 7.8→6.58 | 1.42→1.20 | 1.44 |
| 거미여왕 | 3.25→1.69 | 7.8→6.54 | 1.43→1.20 | 1.44 |
| 소울이터 · 테러브링어 | 3.25→1.40 · 1.45 | 7.8→5.74 | 1.63→1.20 | 1.71 |
| 우서퍼 | 3.25→1.94 | 7.8→6.34 | 1.48→1.20 | 1.52 |

- [상태별 전후 계산](evidence/locomotion/heavy-pace/calculated.txt). 런타임 식을 옮긴 60fps 평지 계산이며 실제 교전 기록이 아니다.
- 되돌리려면 위 이전 상한을 넣고 `gaitThresholds`·`sprintThresholds`·`strideAcceleration`·`strideBraking`을 0으로 둔다. 골렘·스톤골렘·숲의 수호자·그리핀 보스 셋은 Git 제외 경로다.
- 비행 상태의 속도 제한은 지상 추격·배회·순찰·후퇴에서만 호출된다. 공중 이동은 그대로다.
- **남은 판단**. 소울이터·테러브링어의 지상 추격이 플레이어 달리기 6.5m/s보다 느려졌다. 압박을 되찾으려면 배율이 아니라 보폭이 더 긴 질주 클립이 필요하다. 그리핀·거미여왕·두 용의 후퇴 4.2m/s는 질주 0.77~0.88배로 재생된다.
- 흑기사는 인간 크기라 제외했다. 같은 구조이며 추격 1.36배다.
- 자동 검사: EditMode `CompanionMovementTests`·`StrideQualityTests`·`EnemyCombatMovementTests` 163/163 통과. 작업 ID `9bbe348a7ba14633bbd1d63185bbfda6`.
- 실제 교전: RiverBasin4km 격리 Play `20261222_223355_658`, 30fps, 치트 소환. [엔트 순찰](evidence/locomotion/heavy-pace/ent-patrol.csv) 2.04m/s 걷기 최고 1.00배. [소울이터 추격](evidence/locomotion/heavy-pace/souleater-chase.csv) 최고 5.74m/s·1.20배. [골렘 추격](evidence/locomotion/heavy-pace/golem-chase.csv) 최고 6.45m/s, 질주 1.10배·걷기 전환 직전 1.20배. 나머지 8셋은 Play 미확인. 체감은 사용자 테스트 대기.
- **실전에서 확인한 남은 문제**. 걷기에서 달리기로 바꾸기 전 확인 지연 약 4프레임 동안 몸이 먼저 가속한다. 소울이터 출발 3회에서 배율은 1.20배에 묶이고 발보다 82~119mm 더 나아갔다(속도와 배율로 계산). 기존 공용 전환 지연의 동작이라 이번에는 바꾸지 않았다. 멈추기 직전 달리기는 0.46배까지 느려진다. 전투 거리에서 제자리 회전 모션이 1~4프레임 만에 걷기로 넘어간다.

## 몬스터 후퇴와 전체 이동 검증 · 2026-12-18

**일반 몬스터의 후방 구르기와 전진 전용 12셋의 회전을 수정했다. 남은 최우선 문제는 대형 몬스터의 짧은 후퇴와 흑기사의 자기 충돌이다.** 후속 접지 반영 전 [판정표](evidence/locomotion/coverage8/progress.csv) 기준 134셋 중 44셋은 사용자 테스트 대기, 69셋은 적용 불필요, 21셋은 기술 보류다. [등록 액터](evidence/locomotion/coverage8/registered.csv) 534개 중 452개에 설정이 연결된다. 양발 설정 446개, 거미 하수인 속도 전용 6개다. Player·Addressables 빌드와 커밋을 하지 않았다.

인계 당시 원본 해시 9개와 후보 해시 12개를 대조했다. 보폭과 진행 방향 회전을 분리하고 실제 재생 슬롯을 기준으로 이동 재시작과 AI 벽 접촉 하한을 판단한다. 맨손 프리뷰에서 제약이 걸린 장착 렌더러를 제외한다. 신규 필드와 테스트를 포함해 정상 컴파일했다.

| 구분 | 저장된 상태 | 다음 확인 |
|---|---|---|
| 벽 충돌 | 사선 0.39배 달리기에서 1배 걷기로 전환. 정면은 대기. [실전 전후 영상](evidence/locomotion/wall-first/wall-first.mp4) | [26·35번 비교 영상](evidence/locomotion/facing/wall.mp4) · [프레임](evidence/locomotion/facing/wall.csv). [맨손 재측정·재출발 영상](evidence/locomotion/wall-restart/wall.mp4) · [재출발 기록](evidence/locomotion/wall-restart/restart.csv) |
| 접지 | 38셋 발끝 95백분위 86.55→44.20mm. 대검·검방패 4셋 87.62→46.44mm. 운반 4셋 80.95→0.59mm | 각기 다른 프리뷰 표본이다. 경사·계단·전투 중 전환과 실제 발바닥 높이 확인 |
| 전진 전용 12셋 | SoulEater·TerrorBringer·Usurper의 전진 별칭·회전 적용 후 보행을 교체. [후속 프리뷰](evidence/locomotion/gaits/creatures/unity-mesh.csv)에서 보스 3종의 지지 구간 확인 | [회전 12셋과 신규 보행 4셋](evidence/locomotion/gaits/facing.csv). 보스 3종 추격 78표본 최대 4.13°. 거미 하수인·새끼 식물 저속 선회와 장애물 재검 |
| 자동 검사 | Python 102/102 통과. [계단 보정 전 Unity 413/413](evidence/locomotion/pace/hero-retest.csv). [확대 검사 426/436](evidence/locomotion/pace/turn-overlap.csv)에서 펫 1건과 NPC 9건 실패 | 다른 Play와 겹친 회차다. 모터 누락 로그 9건과 일상 계약 1건을 에디터 유휴 시 재검한다. 전체 통과 판정 보류 |
| 영상 | [후방 회피 등 9장면](evidence/locomotion/monster-roll/retake/roll-extended.mp4) · [경사·계단 8장면](evidence/locomotion/terrain/surface-field.mp4) · [벽 재출발](evidence/locomotion/wall-restart/wall.mp4) | [이전 종합본](evidence/locomotion/summary.mp4)에는 후속 작업이 빠졌다. 대형 회피와 교전까지 포함한 최신 종합본은 제작 전이다 |

### 몬스터 후퇴와 공격 회피

- [등록 95개 경로](evidence/locomotion/monster-roll/registered.csv)와 [앞·뒤·좌·우 60슬롯](evidence/locomotion/monster-roll/directions.csv)을 대조했다. 일반 회피가 앞을 향한 15셋 중 4셋 19개는 전용 점프를 우선한다. 나머지 11셋 76개는 근접 후퇴 시 강제 이륙을 제거하고 실제 진행축에 맞는 구르기를 선택한다. 지팡이 14개에는 기존 공용 4방향 회피를 연결했다. 중복을 뺀 방향별 모션은 32개다.
- [격리 Play 1차 정속·반속](evidence/locomotion/monster-roll/pilot/directions.mp4) · [방향·진행률](evidence/locomotion/monster-roll/pilot/metrics.csv). 라온을 기준으로 몬스터를 생성해 판단을 멈추고 실제 상태와 모터를 사용했다. 근접 후퇴는 1.4m, 공격 반응은 3.5~3.75m에서 시작했다. 전후 각 6건의 30fps 기록이다. 검방패 후퇴의 수평 루트 누적량과 실제 이동 방향 오차 170.42→0.14°, 지팡이 176.48→0.21°. 지면에서 떨어진 프레임은 각각 8→0, 7→0. 지팡이 골반 최저 높이(액터 기준) −82→133mm.
- 골반에서 가슴으로 향하는 축을 진행 방향과 수직축에 투영한 누적 회전각(`torso_turn_deg`)은 진행 쪽으로 넘을 때 양수다. 검방패 후퇴 −361.52→357.87°, 지팡이 후퇴 −723.53→351.71°, 지팡이 공격 회피 −732.25→347.43°. 투영 길이가 너무 작거나 표본 사이 회전이 135° 이상인 경우는 비워 둔다. 활 옆구르기 79·88은 안전 경로 선택으로 좌우가 달라 각자 진행축과의 오차만 비교한다.
- 1차에서는 검방패 후퇴 중 클립 진행량이 1% 이상인 20프레임 중 모터 속도 0이 13프레임이다. 렌더와 물리 주기가 달라져도 이동량을 분산할 수 있게 클립별 곡선을 준비했다. Python 96/96. [Unity에서 재계산한 64개 진행률](evidence/locomotion/monster-roll/unity-travel.csv)은 임포트된 클립을 기준으로 121점을 다시 맞췄다. 1차 곡선은 [저작 비교표](evidence/locomotion/monster-roll/travel.csv)에 남겼다. 구르기 32개는 원본 대비 최대 0.497%p 차이다. 저장할 때 자동 추가된 블렌드·이벤트 기본값을 제거한 뒤 기존 파일과 곡선 바깥의 내용이 같음을 확인했다. 여유가 캡슐 높이보다 좁으면 같은 방향의 스텝이나 실제 후진 클립을 고른다. 진행 방향 전용 리그만 몸을 돌린다. 정지형의 스텝과 구르기는 막고, 늦게 생긴 벽에서는 미지급 거리를 누적하지 않는다. 프로젝트 소스 8개 어셈블리의 오프라인 Roslyn 컴파일 통과. Editor 재연결 후 실제 곡선까지 반영했다. 새로운 회귀 검사 실행이 남았다. 기존 무적 프레임은 계측되지 않아 빈칸이다. 직접 조작과 겹친 86·89번은 비교에서 제외했다. 자연 교전과 조작감은 사용자 테스트 대기.
- [격리 Play 2차 영상](evidence/locomotion/monster-roll/motor/roll.mp4) · [전후 원본과 후속 34건](evidence/locomotion/monster-roll/motor/metrics.csv). `20261218_184031_526`에서 라온과 몬스터를 같은 시험 위치에 두고, 생성한 적의 판단만 멈춘 채 실제 회피 상태를 호출했다. 후속 구르기 10셋 18건 중 후방 16건은 진행 프레임 312개에서 속도 0이 0개, 이륙 0개, 방향 오차 최대 5.24°였다. 30fps와 검방패 60fps 한 건의 합계다. 공격 반응 12건은 모두 무적 5프레임, 근접 후퇴는 0이었다. 카타나 전방은 17번 프레임에서 모터 속도 0, 화면 위치 변화 33mm로 기록됐다.
- 검방패 후퇴의 시작 거리 1.4m에서 클립과 이동의 방향 차이는 170.42→0.05°, 진행률 평균 차이는 23.51→2.08%p. 지팡이는 176.48→1.78°, 몸통 회전 −723.53→351.51°. 지팡이의 모델과 무기 착장은 구분한다. [공간별 시나리오](evidence/locomotion/monster-roll/clearance/room.csv)에서 벽까지 1.76m가 남으면 후방 스텝으로 1.144m 이동하고 0.68m에서는 대기했다. 같은 평지에서 추적 가능 거리도 따로 확인했다.
- [활 전용과 대체 후보 비교](evidence/locomotion/monster-roll/bow/metrics.csv) · [발끝 저점](evidence/locomotion/monster-roll/bow/low-feet.csv) · [연속 구간](evidence/locomotion/monster-roll/bow/toe-spans.csv). 발끝 본의 높이가 액터 기준 60mm 이하인 연속 두 표본 이상에서 수평 위치의 최대 차이를 구했다. 시작 직전 한 프레임을 포함하고 구간 끝이 전체 시간의 절반을 넘으면 회복으로 분류했다. 발이 지면을 밀며 움직이는 구간도 들어가므로 순수한 미끄러짐으로 해석하지 않는다. 공격 반응 후방에서 기존 활 401mm, 공용 148mm, 쌍검 67mm, 검방패 73mm, 활 스텝 100mm, 무거운 구르기 732mm였다. 재생 초기에 활을 쥔 자세와 발의 전환도 비교하고 있다. 이 비교 당시 후보 교체는 플레이 중 사본에서만 했으며 종료 전에 참조를 돌려놓았다. 이후 몬스터용 활 셋의 기본·방향별 구르기 5개를 쌍검에서 사용하던 짧은 클립으로 교체했다. 플레이어용 활과 회피 무적 시간, 회피 조건은 유지했다.
- [회피 9장면 정속·반속](evidence/locomotion/monster-roll/retake/roll-extended.mp4) · [교체 후 실측](evidence/locomotion/monster-roll/retake/metrics.csv). `20261218_201236_612`에서 활 후퇴 2.614m, 방향차 1.13°, 공격 회피 후방 2.142m, 1.27°. 활 네 방향 모두 이륙과 진행 중 정지 0, 무적 5프레임. 오른쪽 회피 29.90→2.57°. 리리 후퇴는 뒷걸음 1.144m, 공격 회피는 뒤구르기 2.149m, 1.72°로 11번째 셋 확인. 생성한 몬스터의 행동 트리를 멈춘 상태에서 검사했다. 장착물이 안 보이는 검증 모델이 있어 무기와 몸의 간섭은 따로 확인한다.
- 카타나 전방 [148번 모터와 타격 정지](evidence/locomotion/monster-roll/retake/motor-148.csv)에서 16번 프레임은 양쪽 타격 정지와 재생률 0.001이 겹친다. 같은 회피에서 공격이 닿지 않으면 [30fps](evidence/locomotion/monster-roll/retake/motor-149.csv) 18개, [60fps](evidence/locomotion/monster-roll/retake/motor-150.csv) 26개 진행 프레임 전체가 이동. 무적 5·10프레임, 총 2.149m. 대각선 입력도 후방·왼쪽으로 나뉠 때 각각 0.76°·0.00°였다.

### 대형 몬스터의 지상 회피와 보행

- [실제 발 IK 적용 전후](evidence/locomotion/monster-roll/heavy/body.csv). 261~264번에서 발이 골반으로 당겨졌다. 진단용 270·271번만 IK를 껐다. 이후 42개 클립에 몸통 기준 양발 목표 위치와 회전을 넣고 IK를 켠 채 다시 불러왔다. 루시아 시작 발끝 본 높이는 261번 1.45~1.46m에서 311번 0.22~0.24m로 돌아왔다. 이 수치는 발바닥과 지면의 간격이 아니다.
- [격리 Play 10건](evidence/locomotion/monster-roll/heavy/after/metrics.csv). 루시아·숲의 수호자·신전의 수호자 후방과 신전의 수호자 좌·우·전방 공격 회피 6건에서 2.148~2.149m 이동, 방향 오차 0.00°, 이륙·진행 중 정지 0, 무적 5프레임. 근접 후퇴 4건은 1.144m 스텝 3건과 2.149m 후퇴 1건, 무적 0. 상태를 직접 호출한 결과다.
- **남은 문제**. 같은 시험에서 짧게 물러나야 하는 숲의 수호자 313번과 신전의 수호자 315번은 앞으로 걷기를 선택해 165.7°·166.1° 돌았다. 이 두 실패도 위 몸체 기록에 포함했다. [스텝 거리 조절 84조합](evidence/locomotion/gaits/bipeds/step-length.csv)은 프리뷰다. 거리를 맞춘 짧은 후퇴와 제자리 대기 코드는 아직 프로젝트에 적용하지 않았다.

- [적용 전 이동·동작 경로](evidence/locomotion/monster-roll/heavy/before/metrics.csv). 숲의 수호자의 공격 회피는 몸 전체가 347.77° 굴러 클립 4.953m, 모터 2.129m. 루시아·신전의 수호자는 각각 4.474·4.479m, 모터 2.135·2.132m. 같은 휴머노이드 동작이 체격에 따라 멀리 구르므로 전투 거리와 무적 구간을 유지한 채 낮은 회피와 짧은 스텝을 나눴다. `groundRetreat`가 켜진 설정은 후퇴할 때 일반 점프 대신 실제 동작의 전체 착지 거리가 확보되는지 차례로 검사한다. 다른 점프와 공격은 기존 설정을 쓴다.
- [클립 42개](evidence/locomotion/gaits/bipeds/clips.csv) · [지지 구간 132개](evidence/locomotion/gaits/bipeds/windows.csv) · [모션 셋 7개](evidence/locomotion/gaits/bipeds/tables.csv) · [프리팹 6개](evidence/locomotion/gaits/bipeds/prefabs.csv). 다크나이트·엔트·골렘 두 체형·푸글린의 걷기·달리기·질주 15개. 큰 세 체형은 대기 3개와 앞·뒤·양옆으로 각각 2.149m 물러나는 동작과 1.144m 짧은 동작 24개를 더했다. 엔트와 지면 높이가 5cm, −16cm 다른 골렘은 전용 설정 2개에서 엔트의 기존 전투 동작을 상속한다. 6개 프리팹은 모션 셋 참조 한 곳 외 바이트 동일.
- 원본 포즈와 이동 궤적을 분리해 Humanoid 근육으로 다시 기록했다. 실제 Unity 재생을 97개 시점에서 샘플링하고 해당 리그 가중치로 스킨을 변형했다. 지지 면이 지면에서 20mm 이내일 때 같은 접촉 정점의 프레임별 수평 변화를 누적했다. 발 IK를 켠 프리뷰에서 보행 최대 8.051mm, 회피 최대 9.6mm. 반복 경계는 같은 자세다. 이 수치는 일정 속도 또는 기록한 진행률로 재생한 프리뷰다. 실제 모터 이동량, 회피 중 피격, 상태 전환과 구분한다.
- Unity에서 클립 42개와 프리팹 6개, 모션 셋 7개를 다시 읽어 누락 0. 등록 몬스터의 방향별 지상 회피 자산 76개 재기록 대상 0. 생성기에서 새 파일·모션 참조·기존 설정 183개를 재대조해 변경 0. [확대 검사 중간 결과](evidence/locomotion/pace/ground-pre-assets.csv)에서 433/436. 회전을 끝낸 다음에 가속하던 버전은 30·60·120fps 추격 가속에서 실패해 전방 부채꼴 안쪽으로 선회하며 가속하도록 조정했다.

### 전진 이동과 다족 보행

[진행축 연결](evidence/locomotion/gaits/facing.csv). 기존 4셋과 원본 해시를 대조한 8셋까지 전진 전용 12셋에 진행 방향 회전을 적용했다. 이번 9개 파일에는 기존 거미 하수인의 보폭 갱신이 포함된다. [파생 클립 11개](evidence/locomotion/gaits/clips.csv)는 기존 리그를 사용하며 스탯, 공격, 행동 트리와 피격 동작을 바꾸지 않는다. 거미 하수인과 여왕, 새끼 식물은 걷기·달리기·질주를 나누고 나무 몬스터는 달리기를 질주와 공유한다.

- [저장 후 다시 읽은 메시](evidence/locomotion/gaits/meshes.csv) · [발별 지지](evidence/locomotion/gaits/contacts.csv) · [속도 상한에서 한 프레임 관절 회전](evidence/locomotion/gaits/joints.csv). Blender에서 96개 자세의 피부와 지면, 인접한 다리의 교차를 확인했다. 원본 변위는 원본을 1배로 재생하고 새 보폭의 속도로 이동시킨 분석값이다. 하수인은 원본에도 있는 몸통 쪽 첫 관절의 겹침이 남는다. 30fps 최고 각변화는 새끼 식물 질주의 55.87°다.
- Unity 프리뷰 4개 프리팹·11개 조합을 두 바퀴 샘플링했다. 나무 몬스터는 모델 아래 Animator 기준으로 경로를 고쳤다. [관절·표면 대조](evidence/locomotion/gaits/unity-mesh.csv) · [발별 결과](evidence/locomotion/gaits/unity-feet.csv). 64개 말단의 좌표를 두 주기 추적한 뒤 지면 20mm 안에서 다시 구간을 검출했다. 예상 88구간 중 88개가 검출됐다. 지지 시작점부터 최대 수평 변위는 하수인 17.28mm, 여왕 14.26mm, 새끼 식물 23.22mm, 나무 몬스터 11.47mm다. 첫 프레임과 다음 주기 같은 시점의 일치만으로 루프 경계의 매끄러움을 판정하지 않는다. 경사와 교전·선회는 별도 실전 항목이다.

### 늑대·보스·다족 7셋의 후속 접지

[셋별 속도·상한](evidence/locomotion/gaits/creatures/tables.csv) · [클립과 원본](evidence/locomotion/gaits/creatures/clips.csv) · [Unity 스킨 대조](evidence/locomotion/gaits/creatures/unity-mesh.csv) · [발별 결과](evidence/locomotion/gaits/creatures/unity-paws.csv). 전투 늑대, 소울이터, 테러브링거, 어서퍼, 디치독 3개 외형, FoeCreature, LavaBrute의 9개 프리팹과 파생 클립 17개를 합쳐 21조합을 확인했다. 보스들의 기존 전진 별칭도 같은 이동 슬롯으로 연결했다. 테러브링거의 기존 달리기에서 손이 땅을 통과하고 길게 뜨는 구간은 기존 걷기의 지상 동작에서 달리기와 질주를 파생해 대체했다. 디치독은 꼬리가 과하게 내려오지 않는 가운데 걸음에서 반복 구간을 만들었다. 공격·피격 동작과 이동 스탯은 유지했다.

- Unity에서 한 주기를 96등분해 반복 끝점까지 추출했다. 본·스킨으로 계산한 정점과 1/4주기마다 직접 구한 BakeMesh의 차이는 최대 0.81mm 이내다. 매 프레임 간격에 해당 발의 두 표본에서 평균 높이가 가장 낮은 한 정점을 고른다. 두 시점의 같은 정점 변위에 직선 이동량을 더하고 지면 20mm 안에서 누적해 시작점 대비 최대 길이를 구했다. 뒤꿈치에서 발끝으로 접촉이 바뀌어도 두 점의 위치를 서로 빼지 않는다.
- [접촉점 쌍](evidence/locomotion/gaits/creatures/pairs.csv)을 [재계산 도구](../../Tools/Locomotion/sole.py)로 재생하면 92/92구간, 최대 11.71mm, 구간별 최대치 평균 2.74mm로 일치한다. [관절 회전](evidence/locomotion/gaits/creatures/unity-angles.csv)은 상한 속도에서 30·60·120fps로 보간한 값이다. 기준 보폭의 평지 프리뷰다. 장애물·교전 중의 실제 이동 및 사용자의 체감과 구분한다.

### 그리핀과 원숭이

일반형·보스 그리핀 세 프리팹에는 [지상 보행 3클립](evidence/locomotion/gaits/griffin/clips.csv)을 함께 연결했다. 공격·비행 참조는 유지했다. 원숭이 펫은 [기존 휴머노이드 아바타에서 읽는 3클립](evidence/locomotion/gaits/monkey/clips.csv)으로 변환했다. 첫 내보내기에서 발이 움직이지 않아 휴머노이드 관절을 근육 곡선으로 옮기고 꼬리 등 나머지 경로만 트랜스폼 곡선으로 유지했다. 원본 대기와 글라이더 탑승은 건드리지 않았다. 보행 속도 설정은 2.5·8m/s 그대로다.

[임포트 후 Unity의 두 주기 발 궤적](evidence/locomotion/gaits/unity-animal.csv)과 저작 좌표의 최대 차이는 그리핀 0.002mm 미만, 원숭이 0.758mm 미만이다. [스킨 변형](evidence/locomotion/gaits/unity-skin.csv)은 Unity 복제본의 96자세와 스킨 가중치로 재구성했다. 시작부터 끝까지 균등하게 뽑은 5자세의 BakeMesh 정점과 대조했다. [지지 구간 18개](evidence/locomotion/gaits/unity-paws.csv)의 중앙에서 발바닥 최저점을 선택해 같은 정점을 추적했다. 구간 내 최대 변위는 그리핀 5.58mm 이하, 원숭이 0.19mm 이하다. 원숭이 질주는 접촉 시간이 아주 짧아 이 값만으로 실제 착지를 판정할 수 없다. 1배속에서 32개 시작 시점을 비교하면 지지 구간에 2개 이상 표본이 들어오는 경우가 30·60fps에서 없고 120fps에서는 29개다. 실전 추적·경사와 빠른 방향 전환은 따로 확인한다.

### 야생동물의 회피·도주 파생 동작

기존 목표 속도·가속·반응 반경을 유지하고 짧은 회피와 도주를 각각 다른 자세로 만들었다. 거위는 넓적다리부터 발까지 뼈 길이를 고정한 채 원본 회전과의 차이와 각가속도를 최소화했다. 토끼는 앞·뒷발 지지 시간을 따로 맞추고 골반·꼬리의 반복 경계를 이었다. 개구리는 원본 관절을 굽힌 자세에서 뻗고 실제 체공 시간에 맞춰 높이를 정했다.

[원본 곡선으로 계산한 후보](evidence/locomotion/wildlife-gaits/independent.csv)의 한 주기 96표본 기준 전체 발 중 최대 수평 변위는 회피·도주 순으로 거위 0.24·8.66mm, 토끼 10.17·9.24mm, 개구리 13.03·20.81mm다. [30·60·120fps 시점별 재표본](evidence/locomotion/wildlife-gaits/lowrate.csv)은 한 주기 480점의 지지 구간에서 목표 배율과 32가지 시작 시점을 적용했다. [발별 대조](evidence/locomotion/wildlife-gaits/times.csv)에서 30fps 토끼 도주는 128개 중 44개만 두 표본 이상이어서 누락을 0으로 판정하지 않는다. 60·120fps에서는 각각 640개 모두 두 표본 이상이다. [저장한 클립 6개](evidence/locomotion/wildlife-gaits/import.csv)를 세 프로필에 연결하고 파생 클립에서 직접 [30·60·120fps](evidence/locomotion/wildlife-gaits/saved-lowrate.csv)·[발별 결과](evidence/locomotion/wildlife-gaits/saved-times.csv)를 다시 계산했다. 도주 목표 배율은 거위 1.793, 토끼 1.778, 개구리 0.920이다. 기존 상한은 1.8. 480점 기준 최대 변위는 각각 11.73·12.76·22.04mm다. 파일 재적용 0건. 이 값은 파일 곡선을 계산한 결과다.

Unity에 임포트한 뒤 [지상 24개체 54슬롯의 회피](evidence/locomotion/wildlife-gaits/unity-avoidance.csv)를 재조사했다. 회피 속도가 재생 상한을 초과하는 종은 처음 9종, 중간 3종, 현재 0종이다. [파생 6클립·12슬롯](evidence/locomotion/wildlife-gaits/unity-clips.csv)에서 기대한 44발을 모두 검출했고, 한 주기 96표본의 최대 지지 변위는 여섯 후보와 소수점 둘째 자리까지 일치했다. 본 궤적 프리뷰 수치다. 거위·개구리·토끼의 피부 접지와 실제 지형 회피는 구분한다.

### 플레이어 걷기 상한 재측정

- [변경 전 16셋과 후보](evidence/locomotion/pace/thresholds.csv). 장비표에 걷기와 달리기가 모두 있는 셋이다. Tools/Locomotion/plan.py는 달리기·질주 요구치에 걷기 전환에 필요한 배율 √(달리기 보폭 속도 / 걷기 보폭 속도)를 포함하고 1.26~1.58로 제한한다. 기존 설정 잠금은 유지했다. Python 82/82.
- [1.58배 시험 집계](evidence/locomotion/pace/high-summary.json) · [라온과 미측정 행](evidence/locomotion/pace/high-preview.csv). Unity에서 16셋의 상한을 임시로 맞춰 394조합 검사 후 원래 값과 미저장 변경 없음 확인. 발끝 2,013행·IK 목표 1,990행에서 동일 배율의 보정 전 대비 증가 0. 36조합은 속도만 검사, 24조합은 보폭 미설정. 30fps 채찍 질주·레이네 달리기 5행은 지지 후속 표본이 없어 미판정. 상한 변경 전후의 실전 비교와 구분한다.
- 라온 카타나의 기존 상한 1.365에서 걷기 한계는 2.375m/s다. [라온 장비 셋](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Raon_WeaponMotions.asset)의 상한만 1.58로 시범 조정했다. 새 경계 2.749m/s. 이 파일은 Git 제외 경로다. 공격과 장비 참조는 보존했다. 후보 6셋 중 나머지 5셋은 미적용.

- [격리 Play 전후 영상과 반속](evidence/locomotion/pace/katana.mp4) · [요약](evidence/locomotion/pace/steady.csv) · [프레임](evidence/locomotion/pace/katana-frames.csv). 40·47번은 공격 후 입력 크기 0.46, 게임 시간 30fps. 카타나 GroundMove 중 충돌 없는 정상 접지, 2.60~2.74m/s, 회전·가속 이후 시작한 지지만 비교했다. 속도 중앙값 2.721→2.722m/s, 달리기 0.572배→걷기 1.565배. 왼발 최대 192.30→88.30mm(18→22표본), 오른발 101.76→25.33mm(8→13표본). 경사 중앙값 1.40°→0°로 다르며 이동 중 무기 교체 28번과 별개다.

- [Unity EditMode 4그룹 140/140](evidence/locomotion/pace/editmode.csv). 작업 8c3edb819dd743948e5ca19db7b01bd1. 추격 회귀 2개 포함, 제외 0. 앞선 15그룹 실행 f889023e78544ac6a1e1b74e7c7a1326은 다른 Play 진입과 겹쳐 초기화 중단, 0건.

### 다족과 추격 전환

- [독립 다리 재분석](evidence/locomotion/pace/rigs.tsv) 35조합·구간표 456행. 대응하는 DEF 본이 있을 때 중복 MCH 본을 제외한다. [거미 하수인 적용값](evidence/locomotion/pace/spider.json)은 6프리팹 18슬롯이 같은 클립을 쓴다. 8다리 16구간, 1.744012m/s, 상한 1.57배. 적용 1건, 재적용 0건. 이족 발 고정과 이동 속도 제한은 미사용.
- 순찰 중 접지된 걷기 3.2m/s 이상에서 [이전 97프레임](evidence/locomotion/pace/play33.csv) 평균 0.997배, [이후 104프레임](evidence/locomotion/pace/play48.csv) 1.57배. [스킨 궤적 추정](evidence/locomotion/pace/multi.csv)에서 3.25m/s 최대 변위 326.68→78.45mm. Play 발 좌표는 없으며 저속 표본 추정 오차가 남는다. 새끼 식인 식물은 상한에서도 약 957mm라 보류했다.
- [소울이터 충돌 추격](evidence/locomotion/pace/play50.csv) 0~83프레임에서 Walk와 Run 클립이 각각 17회 0초로 돌아갔다. 전진 전용이고 보폭 제한이 없는 적의 충돌 중 이동 유지 경계를 출발 0.5m/s보다 낮추고 느린 접선 이동은 걷기를 우선한다. [동일 입력 판정 재계산](evidence/locomotion/pace/replay.csv) 6~92프레임에 기존 KCC 속도와 충돌 플래그를 대입하면 6에서 걷기, 89에서 3.85m/s로 달리기 진입. 0~5는 시간 증가가 없어 제외. 물리·자세를 다시 시뮬레이션한 결과와 구분한다. 49번은 안내창 일시정지, 51번은 파티 회복 뒤에도 라온 Death로 테러브링거 추격 미판정.

- 격리 Play 20261218_144521_461에서 자동 패리를 켜고 보스 3종을 각각 소환했다. [소울이터 일반 추격](evidence/locomotion/pace/play54.csv) 57프레임. [소울이터 충돌](evidence/locomotion/pace/play58.csv) 43~48 걷기 후 공격, [테러브링거](evidence/locomotion/pace/play63.csv) 57~85 걷기 후 대기. [Usurper](evidence/locomotion/pace/play66.csv)는 임시 벽 제거 뒤 111~174 충돌 중 Walk 클립, 175에서 3.135m/s로 Run. 151은 루프 경계에서 슬롯과 시간 미검출. 공격·기절·안내창·저속 연출은 추격 통계에서 제외했다. 임시 벽 제거, 자동 패리 해제, 세션 종료.
- 63번에서 보행 전환은 줄었으나 몸 방향이 0.35m/s 부근에서 흔들렸다. 후속 SlideFacing에서 정지에 가까워질수록 목표와 접선의 수평각을 부드럽게 보간한다. 위 실전 기록은 이 보간 적용 전이다. [실측 속도 29개로 90° 조건 재계산](evidence/locomotion/pace/angle.csv)에서 프레임 간 목표 방향 최대 변화 90°→5.78°. 실제 몸의 회전량이 아니며 최신 Play 확인은 남았다.

### 벽·장비·교대와 교전 재검

- 격리 Play `20261218_201236_612`의 [발 지지](evidence/locomotion/field-recheck/first-support.csv) · [전환](evidence/locomotion/field-recheck/motions.csv) · [프레임](evidence/locomotion/field-recheck/ground.csv). 맨손 26번 첫 오른발 11프레임 전체의 최대 변위는 329.19mm. 181~184번은 이전 왼발 한 표본을 제외하고 새로 지지한 첫 오른발에서 26.27·25.95·26.71·22.84mm. 185번은 첫 왼발 28.50mm. 180번은 NPC와 접촉해 뺐다. 194번은 정면에서 중립·사선 재출발을 반복했을 때 60fps에서 이탈 전까지 대기·걷기만 나왔다. 벽에서 3cm 떨어져 시작한 193번은 시작 2번 프레임에 달리기 1장이 남았다. 195번 급반전은 가상 입력이 풀린 3프레임이 있어 연속 반전과 구분한다.
- 28번 카타나 전환 시 달리기 최저 0.548배. 190·191번은 이동 중 같은 장착 경로를 호출해 전환한 뒤 30·60fps에서 첫 프레임 걷기 1.487·1.495배, 36·50프레임의 중앙값은 각 1.518배였다. 세 표본 모두 모터 속도 중앙값 약 2.64m/s. 192번은 검을 넣는 시점 이전부터 발 변위가 커서 첫 출발·회전과 전환을 분리해 추적한다.
- [화린 추종 185프레임](evidence/locomotion/field-recheck/follow.csv) 최대 1.562배. 214번은 게임 카메라와 같은 시점으로 154프레임을 녹화해 라온에서 화린(32), 다시 라온(94) 교대를 확인했다. 이전 212·213번은 모델에 고정한 녹화가 끊겨 뺐다. 215번은 검방패병과 197프레임 중 락온 182개, 후방·측면 입력, 대시, 공격. 락온 중에도 몸은 입력 방향으로 돌아가는 자유 이동 방식이다. 216번은 쌍검병 두 명이 가세해 화린과 검방패병·쌍검병이 싸우는 201프레임에서 피격·반격·사망을 확인했다. 이 구간은 적과 동료 판단을 멈추지 않았다. [전투 요약](evidence/locomotion/field-recheck/combat.csv) · [재생 순서](evidence/locomotion/field-recheck/playback.csv) · [액터별 원본](evidence/locomotion/field-recheck/crew.csv). 217번 소울이터는 게임 시간 0.001배와 라온 사망이 이어져 정상 추격 검증에서 제외했다.
- [경사와 계단 기준선](evidence/locomotion/terrain/summary.csv) · [발별 높이](evidence/locomotion/terrain/foot-height.csv). 14.93° 경사와 높이 18cm·깊이 50cm의 8단 계단을 오르내린 201~208번에서 모터가 지면을 잃은 프레임은 없었다. 맨손 계단 오르기 203번은 오른발 끝 본이 최대 203.03mm, 발목이 146.97mm 잠겼다. 보행 지지 52개 중 발끝 본이 40mm 넘게 잠긴 표본 19개. 보이게 될 위치에서 발목·발끝 높이를 함께 재는 보정 전이다.
- 격리 Play `20261218_212051_365`에서 벽 앞 3cm·중립·사선 출발을 재검했다. 243·244번은 30·60fps 모두 벽 이탈 전에 달리기 0회, 걷기 1배. 243번은 세 번째 출발 뒤 지지 변위가 138.95mm로 첫 출발 51.40mm보다 컸다. [248 맨손 30fps](evidence/locomotion/field-recheck/pad-248.csv) · [249 카타나 60fps](evidence/locomotion/field-recheck/pad-249.csv)는 중립을 거치지 않고 방향을 전환했다. 달리기는 각각 102·180프레임 연속. 급반전 중 지지 발 최대 변위는 각각 45.52·578.00mm라 카타나 보정이 남았다.
- [급반전 재측정](evidence/locomotion/field-recheck/turn-review.csv). 6.5m/s 카타나 60fps에서 249→326번의 지지 중 최대 변위는 578.00→455.68mm. 327~329번은 런타임 한정 설정으로 589.38·355.90·380.83mm라 채택하지 않았다. 맨손 30fps는 45.52→81.58mm로 커졌다. 248·325번의 표본 길이가 달라 같은 반전 구간끼리 재검한다.
- 같은 지형에서 표시 위치와 발끝을 함께 검사했다. 맨손 경사 상·하행 231·232번에서 발끝 본이 지면 아래인 표본 0. 계단 오르기 233번은 40mm 넘게 묻힌 지지 표본 1/53, 4cm 더 앞을 본 실험 242번은 0/53. 카타나 계단 상행 237번은 최저 −127.94→+19.98mm. 하행 238번은 오른발을 떼는 24프레임에 −63.39mm가 남았다. 235·239~241번은 중단과 잘못된 출발 자세로 제외했다.
- [경사·계단 정속과 0.5배속 영상 8장면](evidence/locomotion/terrain/surface-field.mp4) · [구간과 출처](evidence/locomotion/terrain/surface-field.json). 라온을 맨손·카타나로 같은 두 경로에서 격리 Play 재검. 지면을 잃은 프레임은 전후 모두 0. 발끝 본이 디딤면보다 40mm 넘게 낮은 지지 표본은 25/283→0/284. 맨손 경사 상·하행 281·289번과 계단 283·284번의 지지 중 최저 발끝은 +42.87·+45.49·+44.04·+33.17mm. 카타나 285·286·287·290번은 −0.39·+3.09·+19.55·+12.57mm. 맨손 하행에서 비지지 중 발끝 −3.38mm, 발목 −10.03mm가 한 번 남았다. 신발 외곽과 본은 다르다. 282번은 경사 전 입력 중단, 288번은 마지막 단에서 정지해 재촬영했다. 288번은 표에 남기고 합산에서 뺐다.
- [고정 식물 18종 저체력 시험](evidence/locomotion/field-recheck/planted.csv). 301~303번은 체력 32%와 목표 인지를 직접 설정하고 AI 판단을 재개했다. 2,700개 표본은 대기·공격뿐이고 수평 속도는 0이었다. 2개체에서 실제 위치는 최대 399.56·32.49mm 바뀌었다. 간격을 바꾼 304번에서 각각 0·116.53mm. 플레이어 사망 후 305번은 대상 인지 없음. 306번은 단독 위치 유지, 사망이 끝나지 않은 대상이라 정상 교전 근거에서 제외한다. 살아 있는 대상과 단독 재검한 309·310번은 각각 110프레임 동안 두 식물의 위치 변화가 0이었다.
- [정상 속도 추격·순찰](evidence/locomotion/field-recheck/pursuit.csv) · [이동 프레임](evidence/locomotion/field-recheck/pursuit-frames.csv). 등장 시 감속, 안내창, 피격 정지, 비연속 프레임, 3mm 미만 이동은 뺐다. 보스 세 종(251~255번) 78표본에서 실제 평면 변위와 몸 정면의 각이 최대 4.13°. 250번은 안내창으로 제외. 256~260번은 거미와 여왕이 선회 초기에 47.97°·52.82°, 그리핀 지상 순찰 102.26°, 그루터기 44.16°, 포크리처 경로 변경 때 153.99° 차이가 났다. 이 다섯 건은 선회 보정 전 기준선이다.
- 같은 표의 291~298·300·307번은 선회 보정 후 추가 표본이다. 진행축과 몸의 최대 차이는 그리핀 7.56°, 여왕 거미 12.06°, 그루터기 5.79°, 포크리처 10.27°였다. 거미 하수인은 저속에서 85.60°, 새끼 식물은 27.52° 차이가 남았다. 순찰과 추격·선회가 섞여 있고 경로가 같지 않다. 모터 방향과 프레임 간 실제 변위도 구분한다.
- [흑기사 자체 충돌 시험](evidence/locomotion/field-recheck/knight-collision.csv). 308번 대기 35프레임 동안 모터 속도 0인데 시작점에서 최대 17.136m 이탈했다. 330번에서 골반·척추·양 허벅지의 자기 몸 충돌체 7개를 본인 모터만 임시로 제외하자 163프레임 동안 변위 0. 331번은 같은 임시 조건에서 추격 88프레임, 복귀 92프레임이 나타났다. **영구 수정 전**이며 다른 액터와의 충돌·피격을 보존해야 한다.

### 벽 재출발

- 최종 격리 Play 20261218_135933_747에서 라온 맨손, 임시 벽과 가상 입력을 사용했다. [입력 직후 슬롯·속도](evidence/locomotion/wall-restart/restart.csv) 기준 45번(게임 시간 60fps) 123~173·220~274, 46번(30fps) 98~122·154~182 모두 Walk 연속. 44번 101과 같은 잔속 0.687m/s의 정면 재입력인 45번 177에서 Idle 유지, 46번 126도 Idle. 이탈 시 45번 278·46번 186은 Run. 실제 렌더링 프레임률과 구분한다. 임시 벽 제거. Terrain_1_4 나무 ID 오류 1회 재현. 사용자 조작감 확인 대기.
- ActorMovementController의 정지 시각·법선 캐시를 제거했다. PlayerMovementController에서 재사용하는 KCC 충돌 배열과 PlayerGroundMoveState의 출발 응답 구간을 사용한다. PartyGroundMotionTests에 정면·사선·경사·이탈 투영 검사를 추가했다.

- 20261218_134818_247의 43번(30fps)에서 54~65, 85~98은 바로 걷기, 69는 정면 대기다. 44번(60fps) 101프레임은 옆으로 걷다 정면을 밀 때 0.687m/s 잔속으로 Run이 들어갔다. 출발 시 속도 제한을 제거했다. 영상은 26·42번 진입과 39·46번 재입력을 맞춘 정속·0.5배속 비교다.

- [진입 표본](evidence/locomotion/wall-restart/entry.csv). 26·38·42번은 라온 Set_NoWeapon에서 6.5m/s 달리기로 진입했다. 26·42번은 접촉 시 평지다. 42번 84프레임부터 1.689m/s 걷기 1배. 첫 왼발 지지 중 최대 24.02mm, 이어진 오른발 최대 4.59mm. 38번은 1.4도, 각각 24.00mm와 4.36mm. 26번 첫 지지는 오른발이어서 동일 발의 개선율로 해석하지 않는다.
- 20261218_133143_518의 39번은 6프레임 중립 뒤 32·92프레임에 Run이 끼었다. 20261218_134152_512의 41번에서는 출발 시 KCC 캡슐로 접촉을 확인해 Run을 피했지만 121·187프레임에 접선 속도가 정지 기준보다 작아 Idle이 끼었다. 151프레임에는 잔속 때문에 정면에서 Run이 끼었다. 출발 응답 구간에서만 벽을 재확인한다. 이동량과 외력에는 관여하지 않는다.
- Unity EditMode PartyGroundMotionTests·StrideQualityTests·ActorState 69/69 통과, 실패·제외 0. 최종 작업 ed95e5e06419487a82caa4623b5268d1, 중간 작업 c7684358d88246ff9f854b8f036aee97. 이전 352건 확대 검사와 범위가 다르다.
- [카타나 40번](evidence/locomotion/wall-restart/katana.csv). 공격 후 입력 0.46, 40~90프레임 약 2.72m/s에서 달리기 0.57배. 지지 구간 발끝 변위 최대 좌 192.30mm, 우 183.79mm. 교체 순간 외에도 느린 달리기가 지속된다. 28번과 입력이 다르므로 별도 표본이다. 걷기 상한 변경 전 중간 속도 클립과 접지 구간을 비교한다.

### 사선 벽 재측정

- 격리 세션 20261218_130504_187, RiverBasin4km. 임시 벽과 가상 입력 사용. 35번 51~74프레임은 KCC 1.689m/s, Walk_F 1배였고 첫 왼발 지지 최대 변위는 18.04mm였다. 오른발 지지는 끝까지 관측하지 못했다. 75~214는 시간 정지로 제외했다. 튜토리얼 교대가 섞여 26번 Set_NoWeapon 달리기와 35번 Raon_Traversal_CommonAnimationSet 질주를 같은 조건으로 볼 수 없다. 26번 오른발은 132프레임 307.32mm, 139프레임 최대 329.19mm다.
- 임시 벽 제거 후 해당 세션 STOPPED 확인. 다른 세션은 제어하지 않았다. 별건 Terrain_1_4 나무 ID 오류 1회. 다음에는 튜토리얼 교대와 안내창이 끝난 뒤 라온과 실제 슬롯을 확인한다.
- 기존 28번 317프레임은 차단이 없고 카타나 달리기 보폭 4.76097m/s에 2.61129m/s라 0.548배다. 걷기 상한 1.73964 × 1.365 ≈ 2.37m/s를 넘는다. 벽 하한과 분리해 장비 전환 직후 발 변위를 측정한다. 배율과 보폭 수치는 유지했다.
- 테스트 후 보스 에셋의 자동 직렬화 기본값만 정리했다. 원본 대비 각 파일에 faceTravel 한 줄만 추가됐다. 정리 후 Editor 재로드 확인 대기.

### 조사 기준과 적용 범위

- [AssetDatabase](evidence/locomotion/survey-43/catalog.tsv)와 [607개 프리팹](evidence/locomotion/survey-43/survey.txt)을 대조했다. 일반 116개와 무기표 18개, [참조 892건·이동 연결 4,359건](evidence/locomotion/survey-43/bindings.tsv), [본 조사 기준 54체형](evidence/locomotion/survey-43/bones.tsv), [리그·클립 796조합](evidence/locomotion/survey-43/fits.tsv)이다. 교대 모델과 등록 외 참조를 포함한다. [셋별](evidence/locomotion/coverage7/progress.csv) · [등록별](evidence/locomotion/coverage7/registered.csv) · [수량](evidence/locomotion/coverage7/totals.csv) · [판정 입력](evidence/locomotion/exemptions.csv)
- [현재 Unity 목록](evidence/locomotion/coverage8/catalog.tsv)과 디스크 참조를 새로 추출해 기존 프리팹 측정에 대조했다. [입력 해시](evidence/locomotion/coverage8/inputs.sha256). [직전 판정표](evidence/locomotion/coverage7/progress.csv) 대비 거미 하수인 1셋 6개만 대기로 변경됐다. 이족 기준 추정 0.632m/s와 다족 스킨 분석 1.744m/s가 달라 속도 검토 표시를 유지했다. 임프 수동값 유지. 설정 집계와 실전 등장·접지 통과를 구분한다.
- 보폭, 양발 독립 위상과 복수 주기, 체형 배율, 장비별 대체, 접지·해제와 무릎 보정 한도를 반영했다. 적 추격·배회·순찰·후퇴, 플레이어·동료·주민·펫의 이동 상태를 수정했다. 검병·일반 스켈레톤·궁수에 별도 달리기 또는 질주를 연결했다.
- RiverBasin4km 라온 맨손 격리 Play `20261217_203711_556`에서 임시 벽을 제거하고 세션을 종료했다. [벽 전후 영상](evidence/locomotion/wall-first/wall-first.mp4) · [12·13과 22·23·24 기록](evidence/locomotion/wall-first/capture.csv) · [동작](evidence/locomotion/wall-first/category.csv) · [조건](evidence/locomotion/wall-first/condition.csv) · [프레임](evidence/locomotion/wall-first/samples.csv). 녹화는 1280×720, 게임 시간 30fps다. 같은 벽 크기·상대 배치와 입력 시간을 사용했다. 시작 좌표·방위와 입력이 처리된 프레임은 다르다.
- 정면 접촉 22번 81~115프레임은 대기, 사선 23번 59~111프레임은 1.69m/s에서 걷기 1배다. 이전 13번은 같은 속도에서 달리기 0.39배였다. 23번 안정 보행의 지지 중 수평 변위 95백분위는 좌 11.7mm·우 13.6mm다. 전환 포함 왼발 최대 281mm와 출발 직전 0.1배가 남아 있다. 24번 약입력 0.38은 걷기, 강입력은 6.5m/s다. 별건 오류 `Terrain_1_4의 나무 원본이 ID 표와 다릅니다`가 한 번 기록됐다.
- 아바타별 확장·정지형·주민·귀환·벽·발소리·KCC 보간 변경 후 Unity EditMode 175/175 통과. 작업 ID `459b77d336e842eb9f43f51d1cf90d7a`, 이전 174/174는 `6e668b35b3894420a8e5f91ffb084c00`이다. 플레이 검증과 분리한다.
- [38셋 재생 검사](evidence/locomotion/preview-38/summary.json) · [셋별](evidence/locomotion/preview-38/sets.csv) · [실측](evidence/locomotion/preview-38/wave2.tsv) · [보폭 미설정](evidence/locomotion/preview-38/wave2.skipped.tsv). 921조합 중 발끝 438과 IK 목표 186을 각각 30·60·120fps, 1배·해당 상한, 좌우 2발로 비교했다. 지지 구간별 최대 수평 변위의 95백분위는 발끝 86.55→44.20mm, IK 목표 132.73→26.06mm다. 7,488행에서 증가 0건. 실제 발끝 최대 91.77mm 잔류, 속도 전용 151조합과 미설정 146조합은 접지 통과에서 제외했다.
- [스킨 끝점 검사](evidence/locomotion/preview-38/surface-summary.csv) · [다리별](evidence/locomotion/preview-38/surface-feet.csv). 특수 리그 30개 표본에서 보행 속도의 프리뷰 시험 후보는 두 표본이다. 낮은 신뢰도의 지지 위상을 강제로 붙이지 않는다.

### 체형별 확장

- [화린 및 공용 시범](evidence/locomotion/rig-preview/rig-pilot-apply.txt) · [후속 다섯 셋](evidence/locomotion/rig-preview/rig-extend-apply.txt)에서 Avatar와 클립이 일치하는 68개 조합을 추가하고 재적용 변경 0건을 확인했다. [시범 프리뷰](evidence/locomotion/rig-preview/summary.json) · [셋별](evidence/locomotion/rig-preview/sets.csv). 222조합 중 실제 발끝 158조합의 95백분위는 84.37→37.24mm, IK 목표 33조합은 98.2→0mm다. IK 목표 오차로 실제 관절 변위를 판단하지 않는다.
- [질주 연결](evidence/locomotion/rig-preview/enemy-sprint.txt) 뒤 607개 프리팹의 이동 연결 4,359건, 796조합을 다시 측정했다. [P09 대검 적용](evidence/locomotion/blade-pilot/blade-pilot-apply.txt)과 [재생 검사](evidence/locomotion/blade-pilot/summary.json)에서 25동작 300행, 95백분위 86.54→68.40mm, 후진 최대 78.35mm다. 증가 0건, 무릎 각도 차이 최대 25.001°, 뼈 길이 오차 최대 0.0028mm다.
- 조사에서 상속한 질주 슬롯을 적용 시 누락하는 문제를 수정했다. 실패한 세 셋의 원본 바이트와 Unity 메모리 복구를 확인 후 [다시 적용](evidence/locomotion/blade-preview/blade-all-v3-apply.txt)했다. [대검·검방패 네 셋](evidence/locomotion/blade-preview/summary.json) · [셋별](evidence/locomotion/blade-preview/sets.csv) · [재생 원시값](evidence/locomotion/blade-preview/blade-4.tsv). 175조합 중 173조합 2,076행의 발끝 변위 95백분위는 87.62→60.43mm다. 증가 0행, 최대 78.35mm, 속도 전용 2조합은 별도다. 뒤꿈치 구름 조정 전의 기준이다.
- 등록 액터와 분리한 [야생동물 조사](evidence/locomotion/wildlife-first/summary.json) · [프리팹](evidence/locomotion/wildlife-first/wildlife.csv) · [종별 속도](evidence/locomotion/wildlife-first/profiles.csv) · [클립](evidence/locomotion/wildlife-first/clips.csv). 지상 16종·24프리팹, 비행 5종·5프리팹, 지상 9종·15프리팹의 회피 속도가 걷기 상한을 초과한다. 출현과 실제 발 미끄러짐은 별도 확인한다.
- [스킨 30개 표본](evidence/locomotion/skin-space/surface.txt) · [정점 172개](evidence/locomotion/skin-space/surface-markers.tsv) · [특수 다리별](evidence/locomotion/skin-space/points.tsv) · [셋·슬롯별](evidence/locomotion/skin-space/rigs.tsv). 스킨에 포함된 배율을 바인드 좌표에서 확인했다. 행렬을 선택한 검증점 최대 차이 0.0033mm. 직접 후보 54, 검토 112, 누락 6. 새로 찾은 상위 본 정점 14개는 검토 대상으로 남겼다. 거미 하수인 8발 2회 지지 1.744m/s, 새끼 식인 식물 달리기 4발 1회 지지 1.549m/s는 속도 전용 시험 후보이고 접지 통과에서 제외했다.

- [발끝을 축으로 뒤꿈치를 드는 보정](evidence/locomotion/heel-pilot/summary.json) · [4셋 비교](evidence/locomotion/heel-pilot/sets.csv) · [원시값](evidence/locomotion/heel-pilot/heel-pilot.tsv). 같은 대검·검방패 셋의 발끝 변위 95백분위는 87.62→60.43→46.44mm, 최대 119.25→78.35→73.18mm다. 발목 각도 변화 최대 8°, 뒤꿈치 13.46mm, 발끝 높이 변화 0.53mm, 무릎 25.216°, 다리 길이 변화 0.133mm다. 속도만 측정한 2조합은 제외했다. Unity EditMode 179/179, 건너뜀 0. 작업 ID `80a3b4f298744139bdee88843220cd5e`이다.
- [운반 보행 4셋·14조합](evidence/locomotion/carry/edges.tsv) · [발별 분석](evidence/locomotion/carry/compare.json). 전용 걷기 루트 속도 0, 실측 1.63~2.18m/s. 기존 일과가 따로 지정한 동작과 일치하는 경우만 보정한다. [독립 야생동물 48슬롯 추출](evidence/locomotion/wildlife-first/survey.txt) 후 [16종·48동작](evidence/locomotion/wildlife-before/species.csv) · [체형별](evidence/locomotion/wildlife-before/samples.csv) · [발별](evidence/locomotion/wildlife-before/contacts.csv) · [회피 전환](evidence/locomotion/wildlife-before/avoidance.csv)을 분석했다. 160발 중 148발의 지지 후보 156구간을 검출했다. 기존 평상·회피 양쪽에서 측정한 발이 하나도 악화하지 않는 걷기 시범 후보는 멧돼지·닭·사슴·염소·늑대 8체형 26발이다. 기어가기·도약·비행을 분리했다.

### 벽·교전과 전환

- RiverBasin4km 격리 Play `20261217_231057_748`를 종료했다. [녹화별](evidence/locomotion/field-4/capture.csv) · [조건별](evidence/locomotion/field-4/condition.csv) · [프레임별](evidence/locomotion/field-4/samples.csv) · [세션 25~30](evidence/locomotion/field-4/summary.json) · [슬롯·벽](evidence/locomotion/field-4/segments.csv) · [반복](evidence/locomotion/field-4/loops.csv). 같은 파일의 12·13과 22~24는 이전 세션이다.
- 25번 정면 차단 112~188은 KCC 0m/s에 실제 Idle, 26번 사선 128~304는 1.69m/s에 Walk 1배였다. 25~27번 차단 중 이동 244프레임은 모두 1배 이상이다. 26번 착지부터 정속인 표본에서만 발끝 XZ 변위의 95백분위가 좌 1.70mm·우 4.42mm다. 진입 선회 중 첫 착지는 우 307mm 이상 밀린다. 25번 중립 직후 192에서만 Run이 한 프레임 끼었다. 27번 출발 1배, 최고 1.50배, 전력 6.5m/s다.
- 28번은 시간 정지 0~303 제외, 무기 전환 뒤 317의 Run 0.548배를 확인했다. 피격 21프레임은 이동 배율 1이다. 30번은 사망 520프레임이라 락온 통과가 아니다. 치트 회복 후 HP 120/120인데 Death에 머물렀다. 사망 복귀는 별건으로 남기고 새 세션에서 재시험한다. 이 맵에서 지형 나무 ID 오류 1건도 재현됐다.
- 29번은 [시작 체력 32%](evidence/locomotion/field-4/plant29start.txt)에서 [끝](evidence/locomotion/field-4/plant29end.txt)까지 소환과 투사체 공격 163프레임 이동 배율 1, 유효 위치 차분 315표본의 수평 이동 합계 0m다. 원본 추격 배율 1.2·실효 0이다. 32~34번은 치트 회복 후 공격 대상의 상태가 Death인 조건이다. 몬스터 자체 동작만 확인했다. 월식나방 32번의 루프 경계에서 루트를 뺀 왼발 변위가 달리기 5.02m·걷기 2.46m였다. 거미 하수인 33번 순찰 최대 3.25m/s, 새끼 식인 식물 34번 측면 접근 7.04m/s다.
- 이후 중립 직후 첫걸음·차단 선회 시 새 착지 위상, AI의 짧은 걸음 전환, 운반 걷기와 동물 보정 필드를 반영했다. Unity EditMode 227/227 통과 `66e524f47a3448f8afbd39779af87635`. 운반·작업점 검사 확대 후 351건 중 350건 통과 `bec00bf1d67d4d4e8edaa0c83c25744a`. 신규 운반 테스트가 NPC를 생성할 때 구체 콜라이더가 없어 실패했다. 테스트용 CapsuleCollider를 추가해 NpcGroundMotionTests와 NpcWorkAlignmentTests 18/18 통과 `5ca85ccf126449329a9c9f0dbb179239`. 351건 전체 재실행은 남았다. 반복 경계와 야생동물 전환 검사를 포함한 Python 회귀 77건 통과.

### 운반·야생동물·미등록 참조

- 운반용 이동 태그 누락 때 저장 전 실패를 재현하고 원래 파일과 메모리가 유지됨을 확인했다. 레지스트리 보완 후 [시범 적용](evidence/locomotion/cargo/carry-new-apply.txt), [두 셋 추가](evidence/locomotion/cargo/carry-group-apply.txt), [같은 모션을 상속하는 셋의 실측값 추가](evidence/locomotion/cargo/carry-inherit-apply.txt). 재적용 변경 0건. 공용 모션을 상속한 셋의 보폭은 실제 체형에서 별도로 계산한다. 일과에 명시한 운반 모션이 정확히 같은 경우에만 보폭을 사용한다.
- [운반 전용 재생](evidence/locomotion/cargo/carry-combined.tsv)에서 4셋 11체형의 14조합을 양발·30/60/120fps·1배와 개별 상한에서 평가했다. 지지 중 발끝 최대 수평 변위 168행의 95백분위 80.949→0.593mm, 최대 84.572→7.567mm, 악화 0, 무릎 변화 최대 24.38°, 다리 길이 오차 최대 0.0415mm. 일반 보행 포함 [시범](evidence/locomotion/cargo/pilot.json)과 [확대](evidence/locomotion/cargo/extra.json) 집계는 구분한다. [모건 화물 작업점](npc-work-alignment.md)의 잘못된 33자리 GUID와 두 참조를 함께 고쳤다.
- 야생동물은 [시범 닭](evidence/locomotion/wildlife-nine/birdpilot-apply.txt)과 [후속 8종](evidence/locomotion/wildlife-nine/wild8-apply.txt)을 별도로 적용했다. [29개체](evidence/locomotion/wildlife-nine/inventory.json) 중 [지상 24개체의 48조합](evidence/locomotion/wildlife-nine/survey.txt)을 다시 추출했다. [회피 시 상한 초과](evidence/locomotion/wildlife-nine/avoidance.csv)는 9종에서 3종으로 감소했다. 개구리·거위·토끼는 별도 보행 검토가 필요하다. [다리별](evidence/locomotion/wildlife-nine/contacts.csv) · [종별](evidence/locomotion/wildlife-nine/species.csv) · [정속 계산](evidence/locomotion/wildlife-nine/summary.json). 실제 교차 전환과 조향은 포함하지 않았다.
- [파생본 세 개](evidence/locomotion/wildlife-nine/planes-pre-apply.txt)로 [월식나방 달리기](evidence/locomotion/wildlife-nine/moon-run-apply.txt)와 [걷기·개구리 도주](evidence/locomotion/wildlife-nine/moon-walk-frog-apply.txt)의 자식 본 전진 중복을 제거했다. 원본과 지상 속도는 보존했다. 월식나방 달리기 96등분에서 양손의 경계 한 간격 이동량이 5.27m에서 약 8mm로 줄었다.
- 월식나방 파생본에서 보조 날개 회전의 반복 횟수를 맞췄다. [달리기](evidence/locomotion/moon-loop/repeat-pilot-apply.txt)와 [걷기](evidence/locomotion/moon-loop/repeat-walk-apply.txt)는 각각 재적용 변경 0건. [원본 5체형](evidence/locomotion/moon-loop/before.csv) 중 [대표 한 리그](evidence/locomotion/moon-loop/bindings.tsv)를 대조했다. 달리기 보조 날개의 경계 한 간격 이동량은 [제자리화 직후](evidence/locomotion/moon-loop/moon-pilot.csv) 최대 779.28mm에서 [주기 조정 후](evidence/locomotion/moon-loop/moon-closed.csv) 73.37mm다. 양손과 날개는 주기 내부 최대치와 비슷하거나 그 이하다. 왼발 걷기와 양발 달리기 3행은 19.12~25.43mm로 남았다. 지면 미끄러짐과 구분한다.
- [전체 반복 경계 검사](../../Tools/Locomotion/loopcheck.py)를 일괄 분석에 연결했다. 기존 원본 추출의 1,704행 중 424행이 검토 대상이다. 경계에서 한 간격 이동량이 주기 내부 최대의 1.5배를 넘고 차이도 5mm를 넘는 경우다. 한 클립을 공유하는 체형을 포함하며 최신 전수 재추출 전 수치다.
- 개구리까지 [야생동물 보폭 10종](evidence/locomotion/wildlife-ten/inventory.json)을 적용했다. 도주만 2.021355m/s 기준으로 [재적용 변경 0건](evidence/locomotion/wildlife-ten/frog-paced-apply.txt). 목표 1m/s와 기존 수동값은 유지했다. 같은 제자리 파생본에서 [3개 외형 각 4발](evidence/locomotion/wildlife-ten/points.csv)의 정속 추정 최대 변위가 수동 기준 320.53mm에서 41.59mm로 줄었다. [회피](evidence/locomotion/wildlife-ten/avoidance.csv)의 상한 초과는 여전히 개구리·거위·토끼 3종 6개체다. [전환 검토](evidence/locomotion/wildlife-ten/transitions.csv) · [도약 모의 계산](evidence/locomotion/wildlife-ten/dynamics.csv) · [보정 한계](evidence/locomotion/wildlife-ten/bounded.csv). 회피에 도주 동작을 일괄 적용하지 않았다.
- [현행 등록 외 경로](evidence/locomotion/exemptions.md) 9셋 중 8셋은 제작 입력·구 씬·실험 프리팹·현재 미연결이다. 예외표에 등록 수·프리팹 표본 수·설정 유무 검사를 추가했다. 나머지 전투 늑대는 원본 FBX가 있으나 스폰 프리팹 GUID가 해석되지 않는다.

### 다음 순서

1. 대형 두 보스의 313·315번과 같은 거리에서 짧은 후퇴를 재현한다. 몸을 상대에게 유지하고 여유에 맞춰 짧게 물러나거나 멈추도록 한다. 좁은 벽·늦게 막힌 경로·무적 시간·착지를 별도로 확인한다. 일반 몬스터도 스스로 판단하는 교전에서 장비 간섭과 후퇴를 재검한다.
2. 흑기사의 자기 충돌을 해결하고 다른 액터·지형·장비·피격은 유지되는지 확인한다. 거미 하수인과 새끼 식물의 저속 선회, 디치독 순찰과 보스 추격을 다시 측정한다.
3. 카타나·맨손 급반전, 사선 세 번째 재출발과 발소리를 재검한다. 전투 늑대의 참조 복구 후 스폰, 펫 원숭이의 짧은 착지, 야생동물의 회피·도주, 손 자세와 장거리 이동을 Play에서 확인한다.
4. Unity 확대 검사를 단독 재실행한다. 최신 프리팹·모션 설정을 다시 추출해 134셋과 등록 액터의 보류 사유를 갱신하고 30·60·120fps 및 재적용 변화량을 확인한다. [이동 스킬](../../.claude/skills/uplayground-locomotion/SKILL.md)과 최신 전후 종합본을 갱신한다. 실제 조작감과 미술 품질은 사용자 테스트 대기다.
5. Git에서 무시되는 에셋이 있다. 일반 셋 116개 작업용 백업은 1차 6개 적용 뒤의 상태다. 최초 원본으로 일괄 복원하지 않는다. 기존 미커밋 변경과 다른 작업자의 Editor 세션을 보존한다.

## 조사 경과

AssetDatabase 일반 116개와 무기표 18개. 디스크 [셋별 조사](evidence/locomotion/inventory.csv)와 [액터별 조사](evidence/locomotion/inventory-actors.csv)를 대조한다. 등록 정의 534개, 고유 프리팹 519개, 등록 경로에서 도달 가능한 셋 89개. NPC 336, 일반 73, 약체 50, 엘리트 43, 보스 30, 플레이어 1, 펫 1. 미등록 4개와 교대 모델 13개를 별도 기록했다. 런타임 출현 수는 집계하지 않았다.

### 경로 재검사

[사용처 분류](evidence/locomotion/links.csv) · [오브젝트 연결](evidence/locomotion/links-bindings.csv) · [슬롯별 공급자](evidence/locomotion/links-slots.csv). 등록 경로 89개 중 본체 직접 62개, 무기·폴백으로 공급 13개, 슬롯 위임 13개, 보조 1개다. 나머지는 빌더용 30개, 등록 밖 프리팹·씬 3개, 등록 밖 간접 2개, 코드 문자열만 5개, 사용 근거 미확인 5개다. V01~30은 빌더가 쓰는 프리셋이고 WhipMotionSet은 별도 무기 오브젝트에 연결된다. 정적 참조가 없는 셋은 임의로 제거하지 않는다.

전 방향·장비 조사에서 액터 프리팹 597개와 연결 844건, 지상 이동 슬롯 4,086건, 고유 리그·클립 조합 764개를 확인했다. [보정 전 측정](evidence/locomotion/original-fits.tsv)은 체형·슬롯별 1,174행이다. 런타임과 같이 복제본의 applyRootMotion을 켜고 모델 원점과 회전을 제외한 두 바퀴를 측정했다. 플레이어는 활성 장비 표와 맨손 대체를 우선하고 편집용 모델의 고정 셋을 중복 계산하지 않는다.

리안 적·라온·여성 월드 주민 [시범 적용](evidence/locomotion/pilot.txt), [장비 6개](evidence/locomotion/pilot-expanded.txt), [확대 22개](evidence/locomotion/expand.txt)에서 각 회차 재적용은 0건이었다. [복제본 실패 주입](evidence/locomotion/rollback.txt)으로 두 번째 항목의 잘못된 주기를 거부하고 원본 파일과 메모리 복원, 성공 후 Undo도 확인했다. 선행 6개와 임프를 포함해 설정 보유 38개다. 장거리 추격용 클립을 추가해 리그·클립 조합은 769개로 늘었다. 급회전, 약입력, 교대, 펫 및 공격 회귀 EditMode 169건 통과. 확대 적용 후 재검사 중이다.

### 벽 충돌 보정 전 격리 Play

RiverBasin4km의 격리 저장에서 라온·아린·검병·임프·주민·펫의 [녹화별 측정](evidence/locomotion/play-initial/capture.csv) · [동작별 측정](evidence/locomotion/play-initial/category.csv) · [상황별 측정](evidence/locomotion/play-initial/condition.csv) · [연속 구간](evidence/locomotion/play-initial/segment.csv)을 수집했다. 6~21번 총 5,594프레임 중 안내창 정지(9·10), 교대 중단(16·19), 사망 및 회복(17)이 있어 유효 구간을 구별한다. 게임 시간은 30·60·120Hz로 설정했다. 렌더 처리량과 구분한다. 동료는 KCC 없이 이동하고 펫의 발 지지 구간은 미설정이다. 진입 중 Terrain_1_4 나무 원본·ID 표 불일치 오류 1건을 확인했다.

스틱 0.38 입력 시 라온 달리기 최대 0.48배. 임시 벽을 사선으로 미는 13번은 달리기 106프레임 중 97프레임이 0.55배 미만이고, 속도 1.69m/s에서 이동 방향 오차가 74.78도까지 벌어졌다. 검병 7·8번 정속 지지는 좌우 각 95백분위 0.51mm 이내이나, 급선회와 재출발 직후 큰 이탈이 남았다. 임프 14번 달리기 최고 1.30배. 11·14·16·19·20번에서 관측한 공격·회피의 이동 보정 배율은 1.00이었다. 약입력과 벽, 선회, 보간 후 접지 재검사 중이다.

## 1차 검증 기록

이하의 수치와 영상은 초기 6개 적용 단계의 기록이다. 최신 범위와 할 일은 문서 상단을 따른다.

기존 임프 3개 영상에서 프리뷰와 교전, 정속과 반속 표기를 확인했다. 신규 검증과 구분한다. Unity 프리뷰에서 고유 프리팹 596개, 셋 연결 848건, 걷기·달리기·질주 2544행(누락 포함)을 수집했다. [클립](evidence/locomotion/slots.tsv) · [양발 표본](evidence/locomotion/poses.tsv) · [초기 판정](evidence/locomotion/sets.tsv) · [진행표](evidence/locomotion/progress.csv). 일반 스켈레톤과 검병의 수동 보정 및 [프리뷰](evidence/locomotion/preview.mp4) 반영. 격리 교전에서 급회전 중 잔여 미끄러짐을 확인했다. 전체 완료 보류.

## 1차 적용 범위

[등록 ID별 대조](evidence/locomotion/registered.csv) 기준이다. 일반 셋 116개 중 75개에서 직접 연결을 찾았다. 나머지 41개에는 폴백·교체 전용이 포함된다. 무기표 18개는 개별 접지 설정 대상에서 제외하고 참조한 셋을 검사했다. [직접 슬롯과 클립 식별자](evidence/locomotion/inventory-clips.csv) 333행에서 대기를 제외한 고유 클립은 120개다. 실제 플레이에서 전부 실행했다는 의미는 아니다.

| 분류 | 등록 | 신규 접지 | 속도·전환만 | 기존 임프 | 개별 확인 남음 |
|---|---:|---:|---:|---:|---:|
| NPC | 336 | 318 | 0 | 0 | 18 |
| 일반 | 73 | 10 | 8 | 0 | 55 |
| 약체 | 50 | 5 | 0 | 7 | 38 |
| 엘리트 | 43 | 0 | 15 | 0 | 28 |
| 보스 | 30 | 0 | 1 | 0 | 29 |
| 플레이어 | 1 | 0 | 0 | 0 | 1 |
| 펫 | 1 | 0 | 0 | 0 | 1 |

- 일반 스켈레톤·검병은 원속도 걷기 1.671, 달리기 3.553m/s다. 96등분한 주기에서 양발이 함께 낮고 수평 변위가 일정한 구간을 걷기 7~49, 달리기 3~29로 좁혔다. 두 셋 모두 7개 프리팹에서 본 경로와 다리 길이가 일치한다. 재생 상한 1.45, 추격 상한 5.152m/s다. 지역별 추격 요청 7.19~9.08m/s가 상한에 걸려 속도 차이가 줄어든다. 궁수는 달리기까지 Walk_Bow를 쓰고 같은 원본에 Run_Bow가 없어 별도 동작 검토가 필요하다.
- 주민 남녀는 같은 걷기 클립이다. P09 양발 경로가 일치하는 프리팹 356개에서 추정값이 일치했다. 96분할 중 오른발 55~84와 반 주기 뒤 왼발이 모두 지지하는 구간으로 좁혀 1.94m/s를 사용했다. 별도 발 IK, 다른 본 경로, 전용 일과 클립에는 적용하지 않는다. 월드 배회·일과 이동·작업 위치 접근 시 기본 걷기에만 적용한다. 미등록 RB_Camper와 RB_Carrier는 등록 수에서 뺐다.
- 활·지팡이는 루트 이동 곡선이 있는 클립의 평균속도로 걸음 전환과 상한만 설정했다. 활은 7.8m/s 추격 시 달리기 기준 요구 배율 1.846에서 질주 기준 1.388로 낮아지는 계산이다. 지팡이는 질주가 없어 기존 7.8에서 최대 6.45m/s로 제한한다. 리타게팅 후 실측과 공격 도달은 미확인이다.
- 플레이어는 스틱 부분 입력과 출발에서 KCC 자체 속도로 재생을 조절하고 없는 지상 슬롯은 보유 동작으로 대체한다. 입력·이동 속도는 유지한다. 동료와 적의 방향 선택은 가장 가까운 보유 방향에 경계 여유를 둔다. 특수 이동과 동작별 공격·회피에는 접지 수치를 넣지 않았다.

## 프리뷰 기록

같은 프리팹과 이동 속도로 양쪽을 이동시키고 지지 구간 첫 표본에서 가장 멀어진 발끝 XZ 거리를 `measure.py feet`로 비교했다. 1280×720, 30fps, 무음, 정속 뒤 반속 확대다. 왼쪽은 고정 해제와 기존 재생 배율을 재현하고 오른쪽은 실측 보폭과 런타임 발 보정기를 쓴다. 임프는 기존 보정의 회귀 대조다. 스킨을 프레임마다 구워 그렸고 무기 등 일부 부착물과 게임 조명은 생략했다. 실제 교전·수직 관통·발바닥 회전·무릎 품질의 증거로 쓰지 않는다.

| 영상 | 속도 m/s | 보정 전후 이동 배율 | 왼발 mm | 오른발 mm | 원시 기록 |
|---|---:|---|---|---|---|
| [임프 걷기](evidence/locomotion/imp.mp4) | 1.5 | 1 → 1 | 161.93 → 0 | 183.46 → 3.46 | [표본](evidence/locomotion/film-Monster_Imp-walk.txt) |
| [스켈레톤 걷기](evidence/locomotion/skeleton.mp4) | 2.1 | 0.70 → 1.26 | 584.98 → 0.53 | 585.05 → 0.03 | [표본](evidence/locomotion/film-MonsterActor_Skeleton_Common-walk.txt) |
| 스켈레톤 달리기 | 5.15 | 0.79 → 1.45 | 545.41 → 0.48 | 623.05 → 0.40 | [표본](evidence/locomotion/film-MonsterActor_Skeleton_Common-run.txt) |
| 검병 달리기 | 5.15 | 0.79 → 1.45 | 545.41 → 0.50 | 623.04 → 0.41 | [표본](evidence/locomotion/film-MonsterActor_Skeleton_Sword-run.txt) |
| [주민 걷기](evidence/locomotion/resident.mp4) | 1.5 | 1 → 0.77 | 125.10 → 0.32 | 115.42 → 0.37 | [표본](evidence/locomotion/film-Resident-walk.txt) |

## 재검사

[종합 영상](evidence/locomotion/summary.mp4)은 77.63초다. 0초부터 프리뷰, 34.4초부터 [실전](evidence/locomotion/play.mp4), 약 65.2초부터 [급회전 확대](evidence/locomotion/turn.mp4)를 담았다.

격리 Play `20261216_214016_593`, RiverBasin4km, 라온, 검병 2명과 활 계열 1명을 소환했다. HUD를 제외하고 게임 카메라를 복제하거나 소환된 개체를 추적했다. 로딩 중 오류 1건이 있었고 스냅샷의 오류 수는 촬영 중 1건을 유지했다. 세션 종료 후 편집 모드 복귀를 확인했다. 다른 작업의 입력 `214143_921`이 함께 기록돼 첫 교전은 동일 조건 비교에 쓸 수 없다. 애니메이터의 이동 배율과 게임 전체 재생 속도를 구분한다.

- [검병 추적](evidence/locomotion/play1-trace.txt) 360프레임 중 걷기 238, 달리기 25, 대기 18, 공격 79. 214프레임은 timeScale 0.03의 히트스톱이므로 이동 시간 비교에서 제외한다. 걸음 간 전환 3회(171, 318, 321). 최고 이동 배율 1.45, 공격 1.0. [발끝](evidence/locomotion/play1-feet.txt)에서 10~84프레임 걷기 왼발 65.44mm, 오른발 355.93mm. 171~192프레임 달리기 왼발 0.06mm, 오른발 69mm. [회전 기록](evidence/locomotion/play1-bones.csv)상 14~21프레임에 약 70°에서 22°로 선회한다. 320프레임 순간 변위 환산 10.74m/s, 321프레임 속력 변화율 −148.3m/s². 위치 보정·캐릭터 충돌·회전·보간의 기여는 분리하지 못했다. 다리를 더 늘려 가리지 않았다.
- [게임 카메라](evidence/locomotion/play2-trace.txt)와 [활 계열](evidence/locomotion/play4-trace.txt)은 구간 발췌. 활 계열 180프레임은 걷기 44, 대기 136으로 질주 검증은 남는다. [입력 중 검병](evidence/locomotion/play5-trace.txt)은 300프레임 중 걸음 전환 2회, 최대 1.422배. 라온 가상 입력 `214430_872` 후진·전진·약한 좌측·우측 4단계 완료, 시작과 끝 간 수평 거리 4.4m. 기록 대상은 검병이다.
- 촬영 뒤 이동 방향 후보의 반복 할당을 없애고 발 고정 중에만 Animancer 발 IK를 끄도록 조정했다. 이 마지막 변경은 실전 재촬영 전이다. 최종 편집 모드 `e821282b52924098b1b90ffb5e8d7dde`에서 CompanionMovementTests, ActorState 계열, MotionTimelineResolverTests, ProjectileAttackDataTests 합계 142건 통과, 실패·건너뜀 0건. 보폭 상한 사용 셋 5개에 재적용 0건. 최초 검사 작업은 초기화 시간 초과 후 재시도했다. 하네스 자체 검사 44건 통과. Undo 실패 주입과 주민 2셋 재적용은 미수행이다.

### 1차 당시 남았던 검증

1. 평지에서 검병의 약 150° 급반전과 공격 직전 3프레임 전환을 재현한다. 목표에 비해 몸이 늦게 돌아가는 구간과 KCC의 외부 변위를 분리해 기록한다. 허용 반경과 무릎이 펴지는 시점을 함께 본다.
2. 경사면과 계단에서 발바닥 높이와 무릎 방향을 확인한다. 주민의 작업 도착, 동료 추격·복귀·교대, 락온과 공격·회피 전환은 개별 확인이 필요하다. 활과 지팡이는 실제 추격과 원거리 공격 거리 유지 여부를 검사한다.
3. 초기 보류 109개는 이후 분류를 다시 했다. 발끝 미확정을 비행 판정으로 사용하지 않는다.

최초 검사 TSV는 적용 전 원본이다. 초기에 전진 3슬롯을 검사한 뒤 방향과 장비별 궤적 분석을 추가했다.
