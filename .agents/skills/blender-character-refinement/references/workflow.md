# 실행과 복구

저장소 루트에서 실행한다. Python 3.11 이상, Pillow, scipy와 numpy, Blender 5.2.2에서 검증했다. 아래 예시에서 파일과 식별자를 대상에 맞게 바꾼다. 스킬 호출 예시는 “$blender-character-refinement 원화처럼 더 예쁘게 개선해줘. 눈매는 보존해줘”다.

```powershell
$s = '.agents/skills/blender-character-refinement'
$job = 'CharacterValidation/MyActor'
function Invoke-CharacterStudy { uv run --with pillow --with scipy python -X utf8 "$s/scripts/run.py" @args }
Invoke-CharacterStudy inspect output/actor-inspect --file ArtSource/actor.blend
Invoke-CharacterStudy init $job --file ArtSource/actor.blend --profile profile.json --config config.json
Invoke-CharacterStudy run $job --base baseline --plan edit.json
Invoke-CharacterStudy compare $job --base 'baseline,0001,0002'
Invoke-CharacterStudy review $job --base 0001
Invoke-CharacterStudy restore $job --base baseline
Invoke-CharacterStudy resume $job
Invoke-CharacterStudy report $job
```

경로 탐색에 실패하면 환경 변수 BLENDER를 실행 파일로 지정한다. inspect는 새 폴더의 scene.json에 파일, 단위, 카메라, 조명, 장치, 메시, 의존성과 백업을 기록한다. MCP는 세션에서 직접 조회한 상태를 config.mcp에 기록한다. 버전 변경 시 RNA와 실제 시험 촬영으로 호환성을 확인한다. 사용 중인 씬에 스크립트를 주입하지 않는다.

## Raon 얼굴 참고

저장소 루트에서 아래 명령으로 [Raon 비교 문서](../../../../docs/reviews/RaonFace360.html)의 내장 이미지를 꺼낸다. 출력은 작업별 새 임시 폴더를 쓴다. 원본 FBX와 Blender 실행은 필요 없다.

```powershell
uv run --with pillow python -X utf8 .agents/skills/blender-character-refinement/references/raon.py output/raon-face-reference
```

1. 대상 원화와 프로필을 본 다음, 출력된 `front.jpg`와 `orbit.jpg`를 view_image로 직접 연다. 각 묶음에서 위부터 얼굴 채색, 클레이, 헤어 포함 순이다. 정면과 양쪽 30·45·60·90°를 대조하고 수정 부위는 해당 각도의 단독 JPEG도 연다. 90°는 라온의 왼쪽, 270°는 오른쪽이다.
2. 눈꺼풀과 돌출된 속눈썹, 사선에서 먼 쪽 눈을 가리는 콧등과 앞머리, 코끝·입·턱의 옆선을 구분한다. 헤어 아래 열린 두피는 두상 기준에서 제외한다. 클레이는 얼굴의 사용자 지정 노멀을 해제한 컷이다. 대상의 같은 각도와 비교하고 다른 캐릭터에 라온의 비율을 그대로 적용하지 않는다.
3. `review.json`의 `reason`에 실제로 본 Raon 컷의 각도·표시 방식과 참고한 점, 대상 고유의 차이를 기록한다. 대상의 `originals`와 `viewed`에는 섞지 않는다. 파일 추출은 열람 완료가 아니다. 추출 실패 시 HTML에서 직접 확인하고, 보지 못한 항목은 Pending으로 남긴다.

## 눈 검수

- **기준 촬영 전** 안구와 부모의 배율, 회전축, 눈꺼풀 및 속눈썹의 키·드라이버를 확인한다. 부모의 비균일 배율과 자식 회전이 겹치면 변환 행렬을 위치·회전·배율로 다시 나눌 때 홍채 위치가 달라질 수 있다. 촬영 복제본은 평가된 월드 행렬 전체를 보존한다. 별도 촬영기를 쓸 때도 안구 기준점의 투영을 원본과 대조한다.
- **각도**는 quick의 `extraAngles`에 `[-60,60,-75,75]`를 추가하거나 standard 이상을 쓴다. 양쪽 눈을 완전히 뜬 정면과 양쪽 30·45·60·75·90°를 같은 배율로 비교한다. 회전표에서 −75°와 −90°는 285°와 270°다. Raon의 75°와 285°는 추출 폴더의 개별 컷에서 확인한다.
- **곡면**은 채색과 헤어 포함 컷, 헤어를 숨긴 클레이를 분리해 본다. 기본 `clay`는 분할 노멀을 쓴다. 눈꼬리 옆에 얼룩이나 날카로운 선이 남으면 촬영 복사본에서만 사용자 지정 노멀을 해제하고 매끈한 단색 면으로 다시 확인한다. `geometric`과 `wire`로 같은 위치의 삼각형 방향과 간격을 찾는다. 무조명에서도 남는 색과 곡면이 만드는 그늘을 구분한다.
- **눈 감기**는 양눈 0·50·100%와 좌우 단독 감기, 중립 복귀를 확인한다. 속눈썹이나 접촉선을 바꾼 경우 중간 단계도 검사한다. 월영에서는 양눈 0·15·35·50·75·95·100%와 좌우 단독 100%에서 각 다발의 뿌리 접촉, 다발끼리의 교차와 드라이버 오차를 확인했다. [속눈썹 검사](../../../../CharacterValidation/Woryeong21/validate.py)와 [안구·얼굴 검사](../../../../CharacterValidation/Woryeong21/check.py)는 월영 전용이다. 대상별 안구 형상과 키 구성을 사용해 기준 대비 새로 생긴 관통, 자체 교차, UV와 가중치의 변화를 확인한다.
- **기록**은 `review.json`에 각도별 가림, 눈꼬리의 면 변화, 감기·시선 검사 범위와 증거를 남긴다. 상하좌우 시선이나 Unity를 확인하지 않았다면 미수행으로 표시한다. 사용자가 외형을 통과시키면 채택 후보에 `approve`로 범위를 기록하고 Unity 검증 상태는 별도로 유지한다.

## 입력

templates의 config와 profile을 복사한다. front는 캐릭터가 보는 수평 월드 방향, center는 회전 중심, span은 수직 정투영 폭, distance는 거리다. perspective는 PERSP, 수직 fov와 센서 높이로 초점을 계산한다. 수평 화각은 2 atan(tan(수직 화각/2) × 가로세로비)다. 모르면 정투영과 2가지 원근 거리의 같은 크기 촬영을 먼저 비교하고 채택 이유를 프로필에 남긴다. Unity 탐색·전투 SO 수치를 초기화 시 고정한다. 피벗과 전신은 미터 단위 Z-up 기준이다. objects가 비면 렌더 가시 오브젝트 전부를 쓴다. 바닥과 배경은 명시적으로 제외한다. regions 값은 오브젝트명이나 mat:재질명 배열이다. masks에 해당 키를 넣으면 full에 가시 마스크가 추가된다. passes로 명시해도 된다. scalp와 hair 배열을 지정하면 두피 표면 최근거리의 5/50/95 백분위를 기록한다.

quick은 7컷, standard는 13방향 3패스, full은 수평 24컷과 상하 18컷, 게임 9컷 및 표정이다. expressions 예시는 {"blink":{"Face":{"Blink":1}}}이다. full 예산은 시점 수 × 패스 수 × 버전 수 이상으로 조정한다. 새 해상도나 조명은 새 작업 공간에서 기준과 후보를 모두 다시 찍는다. GPU 사용 시 gpu를 true로 설정한다. 실루엣은 알파, ID는 palette.json의 선형 RGB, depth는 카메라 깊이에서 촬영 거리를 빼고 span으로 나눈 뒤 0.5를 더한 16비트 PNG다. 범위 밖은 포화된다. geometric은 면 노멀, clay는 분할 노멀을 이용한 고정 방향광이다. wire는 렌더 삼각화를 포함한다. 복잡한 노드 그룹·투명 카드·SDF는 근사치다.

profile.references 항목 예시

```json
{"priority":"P0","file":"art.png","view":"+000_+00","pass":"toon","confidence":"수동 중간","anchors":[[120,200],[280,200]],"canvas":[[180,240],[332,240]],"length":260,"points":{"chin":[200,400,0.9]},"masks":{"Face":"face-mask.png"},"crops":[[100,150,400,300]]}
```

픽셀 원점은 좌상단이다. anchors는 원화의 두 개 이상 독립 기준점, canvas는 기준 렌더에서 대응하는 고정 위치다. length는 캔버스 기준 얼굴 높이 등이다. 마스크는 원화 크기의 흰 전경과 검은 배경이다. 실루엣 비교는 전체가 보이는 같은 부분끼리 한다. 단일 이미지의 다른 각도는 먼저 분리한다. config.landmarks 예시는 {"chin":{"object":"Face","vertex":42,"visible":["+000_+00"],"confidence":0.8}}이다. vertex 대신 group, 또는 object와 vertex 대신 world 좌표를 쓴다. 보이는 시점만 명시한다. 원화와 모델 측정값이 모두 0.7 이상일 때만 사용한다. 정합은 회전·이동·균일 배율만 허용한다.

편집 계획 예시

```json
{"target":"볼","hypothesis":"사선에서 관자 아래 꺼짐을 줄인다","ops":[{"object":"Face","center":[0.04,-0.05,1.52],"radius":[0.02,0.01,0.015],"delta":[0,-0.001,0],"mirror":true,"group":"Cheek","protect":["Lid"],"locked":[5]}]}
```

오브젝트 로컬 좌표다. indices로 허용 마스크를 좁힌다. mirror는 X 중심면 대칭이고 비대칭은 보호 그룹으로 잠근다. 외부에서 수정한 독립 사본은 run --file candidate.blend와 계획의 allow 오브젝트별 인덱스 배열로 검사한다. 토폴로지 변경은 별도 기준으로 재검수한다. 저장 실패, 누락된 텍스처, 링크 의존성은 먼저 독립 파일로 수집한다. 원본에 다시 저장하지 않는다.

## 판정

review.json에 직접 본 이미지의 상대 경로만 viewed에 적고 originals에는 열어본 원화의 보존 경로를 적는다. 모든 필수 화면을 보기 전까지 Pending이다. 각 게이트는 통과 true, 미확인 null, 결함 false다. 항목별 [정수,관찰 근거]와 방향별 정수를 기록한다. 0은 재작업, 1은 명확한 결함, 2는 미달, 3은 기본 충족, 4는 높은 일치, 5는 목표 달성이다. 방향별 3점 미만 또는 기존 채택본보다 퇴보하면 보류한다. status를 Reviewed로 바꾸고 reason과 decision에 Accept, Reject, Partial Accept, Rework 중 하나를 적는다. best는 명시적으로만 지정한다. approve --base 0001 --approval "사용자 승인 근거"는 실제 사용자 지시가 있을 때만 실행한다.

작업 공간 하나에 작성자를 한 명만 둔다. status로 포인터를 보고 중단 후 프로세스 종료를 확인한 다음 resume한다. 미등록 폴더는 격리된다. 오류가 나면 worker.log와 failure.json을 확인하고 마지막 정상본을 restore한 뒤 recovery.json과 재촬영 이미지를 연다. 복원은 새 경로에만 쓴다. 스냅샷 해시가 다르면 사용자 변경을 보존하고 새 기준을 만든다. 3회 무개선이면 Needs New Approach, 다른 구조도 효과가 없으면 Converged, 원화 간 결론을 낼 수 없으면 Reference Conflict로 기록한다. Budget Reached와 Blocked는 품질 완료가 아니다. HTML은 작업 폴더의 report.html을 연다.

수동점은 {"+000_+00":{"chin":[255,406,0.85]}} 형식으로 저장한다. measure $job --base 0001 --file points.json은 미판정 반복에서만 쓰며 비교를 다시 생성하고 검토 양식을 초기화한다. Completed에는 review.unity에 tps, combat, dialogue별 실제 캡처 경로를 넣어야 한다. 조기 종료는 stop $job --approval 'Reference Conflict'처럼 상태를 명시한다. Reject 또는 재작업은 결정적 결함을 직접 확인한 화면만 기록해도 가능하며 미확인 항목의 점수는 비워 둔다.

테스트는 저장소에서 `uv run --with pillow --with scipy python .agents/skills/blender-character-refinement/tests/test_pipeline.py -v`로 재현한다. 테스트는 임시 폴더에서 독립 실행한다.

## 보호 설정과 운영 범위

config.protected는 {"Hair":"all","Face":[1,2,3]}처럼 오브젝트 전체 또는 인덱스를 잠근다. 외부 후보의 allow보다 먼저 적용된다. border는 좌하단 기준으로 정규화한 [최소X,최소Y,최대X,최대Y]다. 국소 촬영은 비교용이며 채택하려면 전체 화면을 재검증한다. 코드가 바뀌면 같은 카메라라도 렌더 방식이 바뀔 수 있으므로 새 기준을 촬영한다. 한 작업을 이어갈 때는 기존 실행기와 설정을 유지한다.

원본이 없는 Create는 기존 제작 스킬에서 베이스를 구축한 시점에 init한다. 서로 다른 토폴로지의 Compare는 같은 설정으로 각각 init한 후 두 보고서를 대조한다. 새 파일을 덮는 자동 복구 작업은 없으며, 오류 시 실패 폴더를 격리하고 정상 스냅샷을 가리킨다. 이 상태에서 restore로 물리 복제와 재촬영을 검증한다. 측정 실패나 미열람은 미검증으로 남긴다. Python의 열람 기록 검사는 증거 경로와 누락을 확인하며 실제로 보았는지는 세션의 책임이다.

Unity 검증은 프로젝트의 uplayground-playtest를 사용한다. agent_bridge 사용권과 실제 상태를 확인하고 격리 저장으로 uplay_session을 시작한다. uplay_state의 snapshot과 logMark를 기록하고 실제 플레이어 모델을 확인한 뒤 capture의 이미지 파일을 직접 연다. 대화와 전투는 실제 해당 상태에서 촬영한다. 새 오류를 확인하고 자신이 시작한 세션만 정리하고 사용권을 반환한다. Blender 보고서에 캡처를 연결해도 Unity 임포트나 플레이가 자동 실행되지는 않는다.
