# 전체 액터 이동 보폭

## 작업 중단 · 2026-12-18 00시 18분 KST

**사용자 요청으로 중단했다. 전체 개선 완료 전이다.** [판정표](evidence/locomotion/coverage7/progress.csv) 기준 134셋 중 43셋은 사용자 테스트 대기, 69셋은 적용 불필요, 22셋은 기술 보류다. 아래 수량은 마지막 전체 조사 시점 기준이다. 이후 운반·동물·월식나방 변경은 별도 검증했고 전체 표 재생성은 남았다. Player·Addressables 빌드와 커밋을 하지 않았다.

**재개 첫 순서**는 단일 Editor의 사용 여부와 기존 변경을 확인하고, 전진 전용 회전 정책 초안 9개 파일의 차이를 검토한 뒤 벽과 급반전을 새 격리 Play에서 재현하는 것이다. 인계용 로컬 작업 폴더는 `output/stride/handoff-1218`이다. 소스 비교용 해시, 검토 전용 패치, EditMode 그룹 필터를 보관했다. 이전 코드 파일을 통째로 덮어쓰지 않는다. 기존 격리 세션 2개는 종료했고 다른 작업자의 Play는 종료하지 않았다.

| 구분 | 저장된 상태 | 다음 확인 |
|---|---|---|
| 벽 충돌 | 사선 0.39배 달리기에서 1배 걷기로 전환. 정면은 대기. [실전 전후 영상](evidence/locomotion/wall-first/wall-first.mp4) | 첫 착지 우측 307mm와 중립 직후 1프레임 달리기에 대한 후속 보정은 Play 재촬영 전 |
| 접지 | 38셋 발끝 95백분위 86.55→44.20mm. 대검·검방패 4셋 87.62→46.44mm. 운반 4셋 80.95→0.59mm | 각기 다른 프리뷰 표본이다. 경사·계단·전투 중 전환과 실제 발바닥 높이 확인 |
| 전진 전용 12셋 | 12개 모두 조사 당시 해시와 일치. 회전 정책 변경과 추가 벽 하한 보정은 **미적용 초안**이다. 별도 복사본에서 Roslyn 7개 어셈블리만 통과 | 방향별 별칭을 쓰는 보스 3셋 시범, 참조·타이밍·기존 속도 보존과 재적용 0건 검증 후 확대 |
| 검증 | Python 77건 통과. Unity 확대 350/351 후 생성 환경 수정, 관련 18/18 통과 | 동일 범위 전체 재검사, 신규 테스트와 최신 SO 반영 후 전수표 재작성 |
| 영상 | [이전 종합본](evidence/locomotion/summary.mp4)과 위 벽 영상까지 제작 | 운반·야생동물·날개 보정과 후속 벽 수정은 이 영상에 포함되지 않는다 |

### 조사 기준과 적용 범위

- [AssetDatabase](evidence/locomotion/survey-43/catalog.tsv)와 [607개 프리팹](evidence/locomotion/survey-43/survey.txt)을 대조했다. 일반 116개와 무기표 18개, [참조 892건·이동 연결 4,359건](evidence/locomotion/survey-43/bindings.tsv), [본 조사 기준 54체형](evidence/locomotion/survey-43/bones.tsv), [리그·클립 796조합](evidence/locomotion/survey-43/fits.tsv)이다. 교대 모델과 등록 외 참조를 포함한다. [셋별](evidence/locomotion/coverage7/progress.csv) · [등록별](evidence/locomotion/coverage7/registered.csv) · [수량](evidence/locomotion/coverage7/totals.csv) · [판정 입력](evidence/locomotion/exemptions.csv)
- 43셋에 보폭 설정이 있다. 임프는 수동값을 유지했다. 사용자 테스트 대기 43셋, 기술 보류 22셋, 해당 이동 방식에 적용 불필요 69셋이다. 등록 534개 중 446개가 설정된 셋과 연결된다. 이 수량은 운반 전 조사에 미등록 판정을 갱신한 것이며 등장·플레이 통과 수와 구분한다.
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

1. `face9` 초안의 변경분을 현재 소스와 대조한다. `StrideCalibration.ApplyFacing`은 미반영이다. 임시 계획 `audit/facing9/plan.json`에서 SoulEater·TerrorBringer·Usurper의 후진 별칭을 다시 확인하고 시범 적용한다. 후속 후보는 ChildPlant·SpiderMinion·SpiderQueen·DitchDog·FoeCreature·LavaBrute·MoonMoth·Puglin·StumpTreant다. 전진 전용 회전만으로 실측 보폭이 해결됐다고 판정하지 않는다.
2. 전체 EditMode 재실행 후 새 격리 Play에서 라온 정면·사선 벽과 약입력·급반전부터 25~27번과 대조한다. 첫 착지와 중립 재입력, 무기 전환 0.548배, 락온 후진·측면·공격·회피, 경사·계단, 교대·동료 접근·복귀·다수 교전, AI 벽 대응·발소리를 확인한다. 정지와 사망 표본은 분리한다. 녹화 35번부터 빈 번호를 확인한다.
3. 다족 7셋 9개 리그·클립 조합의 입력을 별도로 보존했다. 33·34번은 발 좌표 표본이 없어 실전 속도만 유효하다. 기존 스킨 속도 후보는 거미 하수인 1.744m/s와 새끼 식인 식물 1.549m/s다. 중복 본을 제거해 다시 추출하고 각 발의 지지 순서·보폭·변형을 비교한다. 그리핀, 펫 원숭이, 늑대 누락 참조와 별도 후보, 보스·푸글린·화린과 맨손 리그의 장거리 후보·손 자세, 고정 식물의 나머지 저체력 상태도 남았다.
4. 최신 AssetDatabase와 스킨 끝점을 전수 재추출하고 보정 재적용 0건, 30·60·120fps, 발끝·IK 목표 구분, 제외 사유와 등록별 수량을 갱신한다. [이동 스킬](../../.claude/skills/uplayground-locomotion/SKILL.md)에 추가 검사와 최종 절차를 반영한다. 현재 종합본과 별도로 최신 전후 정속·0.5배속, 측면 확대와 교전 영상을 제작한다.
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
