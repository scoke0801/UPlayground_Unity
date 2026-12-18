# 보행 기록 검사

저장소 루트에서 Python 3.9 이상으로 실행한다. 별도 패키지는 필요 없다. 아래 파일명과 수치는 형식 예시다. 입력은 UTF-8, 소수점은 점, 거리 단위는 m다. 헤더 없이 공백으로 구분한다. 각 표본은 렌더 프레임 한 장과 일대일로 대응해야 한다.

## 프레임별 플레이 계측

[LocCapture](../../../../Assets/02.Scripts/Editor/LocCapture.cs)의 같은 세션에서 나온 `frames.csv`와 `bones.csv`를 사용한다. 이 모드는 헤더가 필요하며 FPS를 가정하지 않는다. 양쪽 발의 위상과 지지 길이를 각각 기록하는 버전으로 촬영한다. 예전 양발 공통 위상 기록은 아래 `feet`로 검사한다.

```powershell
uv run --offline --no-project python .claude/skills/uplayground-locomotion/scripts/measure.py frames output/run01 --json output/run01/full.json
uv run --offline --no-project python .claude/skills/uplayground-locomotion/scripts/measure.py frames output/run01/frames.csv --bones output/run01/bones.csv --walk Walk --run Run --start 2 --end 90 --short 0.15 --still 0.03 --json output/run01/part.json
```

- 폴더를 주면 두 파일을 자동 선택한다. 파일명을 바꾸면 두 번째 예처럼 각각 지정한다. 기존 JSON 경로는 덮어쓰며 생략하면 표준 출력으로 보낸다. 기본 0부터 끝까지, `--start` 포함, `--end` 제외다. 원본 프레임 번호를 유지한다. 첫 표본의 이전 구간 변위는 제외한다. Unity 프레임 누락, 중복, 발끝 좌표 불일치는 오류다. 본이 없으면 해당 프레임을 `ranges`에 남긴다.
- `metrics`는 최소·최대와 발생 프레임, 평균, 오름차순에서 표본 수의 95%를 올림한 순위의 값이다. 누락된 측정이나 `count=0`은 미측정이다. `ranges`는 양 끝을 포함한 원본 프레임 쌍이다. `segments`는 모션 식별자별 시작 프레임, 끝 제외 프레임, 구간 내 게임 시간·비배율 시간 및 최고 배율을 기록한다.
- `rootMps`는 화면 루트 XZ 변위를 게임 시간 `dt`로 나눈 값이고 `unscaledRootMps`는 `unscaledDt` 기준이다. 고정 녹화 시간은 실제 기기 소요 시간과 다르다. `speedErrorMps`는 KCC BaseVelocity와 속력의 절댓값 차이, `velocityErrorMps`는 방향까지 포함한 벡터 오차다. 보간과 워프의 영향이 있다. `accelMps2`는 두 연속 속력의 차이를 두 구간 중앙 시점 간 거리로 나눈 값이다. 게임 시간 정지 구간을 가로질러 차분하지 않는다.
- `yawStepDeg`는 루트 회전의 최단 각도다. `travelFacingDeg`는 루트 정면과 이동 방향의 차이다. 눈이나 카메라의 시선은 측정하지 않는다. `stationaryTurn`은 속력이 `--still` 이하이고 회전이 0.01도보다 큰 프레임이다. 후진·락온·공격 회전은 동작별로 검토한다.
- `--walk`와 `--run`은 실제 `motion` 열의 값으로 반복 지정한다. `gaitTransitions`는 인접한 걷기와 달리기의 전환 프레임이다. `shortGaits`는 양쪽 경계가 보인 단일 모션 구간 중 `--short` 게임 초 미만인 보행의 시작이다. 이름을 지정하지 않으면 전환 집계가 비어 있다. `gaitStrideRate`는 지정한 보행만 집계한다. `strideRate`는 이동 채널, `stateRate`는 Animancer 상태, `graphRate`는 그래프의 값이다. 수동 포즈 평가 중 상태 속도가 0일 수 있다. 세 값을 곱해 공격이나 히트스톱의 체감 배율로 해석하지 않는다. `scaled`, `paused`, `graphStopped`, 원본의 `clipTime`과 영상을 함께 확인한다.
- `bones.csv`의 `clipCycles`는 클립 정규화 시각에 보행 주기 수를 곱한 값이다. `normalized`는 발마다 직전 착지에서 다음 착지까지를 1로 환산한 시각이다. 구형 자료는 `normalized`가 원본 주기이며 `contact`에 착지 위상이 있다. 발별로 `(normalized - contact) % 1 < duration`인 구간의 첫 XZ를 기준으로 이후 각 표본의 변위를 mm로 집계한다. `leftSlipMm`, `rightSlipMm`의 p95는 비교 프레임 기준이다. 주기·동작·클립·무기·세트·지지 설정 변경, 역재생, 누락, 지지 이탈 때 기준을 해제한다. `Release`는 이 기준의 종료이며 실제 IK 가중치가 0이 되었다는 뜻은 아니다. 구간 중간에 기록이 시작하면 변위를 과소평가할 수 있다.
- `ThighM`·`ShinM`은 대퇴와 하퇴 길이, `KneeDeg`는 무릎 내각, `Extension`은 대퇴 시작에서 발목까지의 직선 거리를 두 길이 합으로 나눈 값이다. 길이가 0인 경우 `Collapsed`에 남긴다. 스케일과 극값 프레임의 메시를 대조해 변형 여부를 판단한다. 일반 리그의 부모 체인은 관절과 다를 수 있다. `slope`와 `groundY`는 KCC 접점의 각도와 높이이므로 경사면의 발별 관통 증거로 쓰지 않는다.

## 실제 교전

[격리 Play 계측기](../../../../Assets/02.Scripts/Editor/LocCapture.cs)는 이미 Editor에 있다. 같은 클래스를 복사하거나 삭제하지 않는다. 이번 작업이 시작한 세션의 `runId`·`READY`·`sandbox`와 팝업 해제를 확인한다. 빈 폴더를 지정하고 `LocCapture.Start("output/loc-unique", "Skeleton_Sword_MotionAsset", 360, "side", 30)`처럼 호출한다. `side`는 시작 측면, `feet`는 발 확대, `game`은 게임 카메라, `data`는 영상 없는 기록이다. 첫 반환의 액터·셋·양발 이름을 대조한다. 짧은 부분 문자열은 다른 액터와 겹칠 수 있다. `LocCapture.Status`로 완주를 확인한다. 중단 시 `LocCapture.Stop()`으로 캡처 설정을 복구한다. 작업 중 만든 임시 충돌체를 정리하고 자신이 시작한 격리 세션을 종료한다.

- `control.csv`의 상태, 벽 접촉 판정과 실제 슬롯을 같은 `frame`의 속도·배율과 대조한다. 정면 차단, 사선으로 벽을 따라 걷기, 평지 약입력, 빠른 반전을 나누어 본다. 벽에 막혀 멈춘 뒤 제자리에서 느린 달리기를 계속하지 않아야 한다. 벽에서 멀어질 때 첫 프레임의 재가속과 걸음 복귀도 검사한다.
- `events.csv`는 실행한 모션 이벤트다. 클립이 반복될 때 발소리가 계속 실행되는지 보고, 발소리가 없는 원본과 구별한다. 가감속·상태 전환 중 첫 타격 시각은 공격의 원래 데이터와 비교한다.
- [직선 재생 촬영](../../../../Assets/02.Scripts/Editor/StrideFilm.cs)은 프리뷰다. [비교 영상 도구](../../../../Tools/Locomotion/film.py)에서 실제 플레이와 프리뷰, 게임 시간 기준 정속과 반속을 구분하고 원본 프레임 범위를 함께 보관한다.

급반전은 회전각과 발끝을 같은 프레임에서 확인한다. 직선 프리뷰에서 1mm 미만이어도 실전에서 지지 중 48° 회전하면 35cm 이상 밀릴 수 있다. 이 경우 보정 거리만 높이면 무릎 한계를 넘는다. 첫 착지, 클립 전환, 방향 변화, KCC 변위와 공격 워핑을 구분한다. 원본 기록의 `timeScale`과 실제 프레임 간격을 먼저 확인한다.

격리 Play에서 한 액터를 고정해 추적한다. 포즈 평가 후 화면을 저장하는 같은 시점에 아래 값을 기록한다. 이전에 얻은 진단 로그가 있으면 재사용한다. 매 프레임 액터를 재검색하지 않는다.

```text
136 Imp_Walk (2311.391, 36.007, 964.105) 0.1 0
137 Imp_Walk (2311.400, 36.007, 964.101) 0.3199999 0.003333334
```

열 순서는 원본 프레임, 공백 없는 모션 식별자, 월드 위치 (x, y, z), 이동 배율, 모션 시각(초)이다. 현행 임프의 경우 `CurrentMotionAsset.name`, `ActorAnimator._strideRate`, `CurrentMotionSetTime`이다. 비공개 필드 조회는 임시 Editor 계측에 한정한다. 배율은 클립 고유 속도·그래프 속도·시간 정지까지 곱한 최종 재생 배율과 구분한다. 다른 시간 배율이 개입했다면 구간을 나눠 설명한다.

```powershell
uv run --offline --no-project python .claude/skills/uplayground-locomotion/scripts/measure.py trace trace.txt --fps 30 --start 2 --limit 1.3
```

- `--start`는 포함, `--end`는 제외한다. 기본 시작은 0이다. 2프레임을 잘라낸 정속 영상은 `--start 2`로 맞춘다. 일부 구간만 자르면 시작초는 선택한 첫 프레임부터 계산한다. 비교본의 슬로모션 구간은 정속 원본과 따로 매핑한다.
- 모션이 연속된 구간별 최고 배율과 원본 프레임 번호를 확인한다. 최대 수평 속도는 이전 표본과 현재 표본의 XZ 변위 × fps다. 전환 첫 표본에는 직전 동작의 이동이 포함될 수 있다. 위치 반올림과 KCC 보간으로 순간값은 설정 속도와 다를 수 있다.
- 고정 간격이 아닌 자료는 타임스탬프로 먼저 재구성한다. 누락된 프레임을 복사해 메우지 않는다. 선택한 모든 행에 같은 이동 배율 상한을 적용할 수 있을 때만 `--limit`을 준다. 이 검사는 공격 속도와 보행 속도가 다른 채널로 기록된다는 전제다.

걷기와 달리기의 실제 식별자를 확인한 뒤 `--walk Skeleton_Common_Walk --run Skeleton_Common_Run`처럼 지정하면 서로 인접한 걸음 전환의 횟수와 프레임을 출력한다. 방향별 식별자가 여러 개면 옵션을 반복한다. 공격·대기 등 다른 동작이 끼면 연속 전환으로 세지 않는다. 속력 변화율은 연속 변위의 차분이라 KCC 보간·스폰·워프에 민감하다. 극값 프레임과 직전 두 장을 함께 확인한다.

## 발 접지

```text
A 0 0 0.41667 -0.2664162 -0.2553882
A 0 1 0.91667 0.09765479 0.4694699
```

열 순서는 조건, 프레임, 발 식별자, 착지 기준 위상, 발끝 월드 x와 z다. A와 B는 보정 전후, 0과 1은 왼발과 오른발로 쓸 수 있다. 각 조건과 발에 대해 정지·스윙 구간까지 모든 프레임을 기록한다. 같은 시점에 각 발을 한 번씩 기록하고, 비교하려는 조건과 양발이 모두 있는지 확인한다.

- 좌우 반 주기를 실제로 확인한 대칭 보행의 위상은 `Repeat(정규화 재생 시각 - 오른발 착지 위상 - 왼발이면 0.5, 1)`이다. 지지 길이는 `stance.y`다. 보정 전후의 위상은 각자의 실제 재생 시각으로 구한다. 좌우 착지와 주기마다 길이가 다르면 `Stride.Contact`가 반환하는 발별 위상과 길이를 쓴다. 사족·다족은 각 다리를 독립해서 기록한다. 보정 후에는 발 보정을 마친 후 좌표를 읽는다.
- 프리뷰에서 제자리 클립을 샘플링할 때 월드 루트를 일정 속도로 이동시킨다. 원점에 고정된 모델의 로컬 발 이동량은 보폭 측정용이다. 모델이 멈춘 영상이 생기면 스킨 갱신을 확인하고 필요시 프레임마다 `BakeMesh`로 변형을 반영한다.
- 걷기와 달리기처럼 지지 길이가 다른 구간은 분리한다. 다음은 0~127프레임과 128프레임 이후를 구분한 임프 사례다.

```powershell
uv run --offline --no-project python .claude/skills/uplayground-locomotion/scripts/measure.py feet feet.txt --end 128 --stance 0.46
uv run --offline --no-project python .claude/skills/uplayground-locomotion/scripts/measure.py feet feet.txt --start 128 --stance 0.29
```

각 지지 구간에서 처음 관측한 발끝의 XZ를 기준으로 가장 멀리 이동한 거리(mm)를 보고한다. 첫 표본이 이미 지지 중이면 그 이전 움직임은 포함되지 않는다. 비교는 동일한 속도와 지면에서 한다. 발바닥 전체, 수직 관통, 무릎 변형은 별도로 확인한다.

두 모드 모두 정상 계산은 종료 코드 0, 지정 배율 초과는 1, 잘못된 입력은 2다. 종료 코드 0만으로 동작의 자연스러움이나 실전 품질을 판정하지 않는다.
