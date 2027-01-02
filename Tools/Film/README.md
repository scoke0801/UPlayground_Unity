# 개발용 자동 촬영

## 12월 30일 개발 일지

[촬영 대본](../../docs/전달용/devlog-20261230.md)에 맞춘 [41장면 계획](Devlog-20261230.json)이다. Revision4는 격리 저장으로 실행한 Unity Editor에서 바뀐 전투만 촬영했다. 1920×1080 Game View에서 대상 장면만 남긴 별도 계획을 새 폴더에 두고 `FilmSession.RecordEditor(계획 절대 경로, FFmpeg 절대 경로)`를 호출한다. Game View 음소거 상태에서는 AudioRenderer가 0으로 채워진 파일을 만들 수 있다. 촬영본의 두 채널을 확인하고 종료 후 음소거와 해상도를 복원한다. 아래 Player 명령은 기존 개발용 실행 파일이 있을 때만 쓰는 별도 경로다.

| 파일명 | 촬영 내용 |
|---|---|
| Village_* | 시작 마을 전경과 골목, 기와집 정면을 각 5초씩 촬영한다. |
| Portrait_*, Face_* | 정오에 고정한 상태에서 9인 전신과 얼굴을 따로 찍는다. |
| Basic_*, Skill_* | 구름첨탑 옥상에서 기본 공격과 8종 × 6개 기술을 보여준다. 금희의 첫 검병만 공격한다. `guardDemo`는 공격 예고를 읽어 되치기를 입력하고 실제 방어 판정과 반격을 기다린다. 심판의 검 이후 다시 막아 방벽을 펼치고 재입력으로 날린다. |
| PartySwap, Link_* | 일반·흑색·화염 골렘을 상대로 교대하고 청운과 단홍·은설의 협공을 촬영한다. 협공은 표적의 방어 게이지를 5%로 준비하고 실제 동료가 무너뜨리면 호출과 마무리를 입력한다. |
| DarkKnight_Fight | 구름첨탑 옥상에서 50레벨 은설을 조작하고 청운·설화·봄이 동행한다. 대련용 바르덴의 기본 레벨을 사용한다. 각자 기술 4개를 장착하고 오의가 준비된 동료만 연계한다. 전투 전 체력을 채우고 무적을 끈다. 흑기사 또는 조작 인물이 쓰러진 뒤 3초까지 기록한다. 6분은 안전 상한이며 승부가 나지 않으면 실패로 남긴다. |

기술 연속 시연과 보스전은 parts 하위의 frames.txt에 실제 길이를 기록한다. 편집할 때 9인 분할 화면 뒤에 두 방향 원화와 모델을 좌우로 배치한다. 소개에는 타이틀 곡만 사용하고 전투 구간은 현장음만 사용한다. 자막은 별도 파일로 보관한다. 기술 발동과 적중, 실제 구도는 구분해서 검토한다. 일부 실패 시 Take 폴더의 failed.txt와 Player.log를 확인한다. 명령행에서 한 장면만 다시 찍을 수 있다.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record-Devlog.ps1 -CheckOnly
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record-Devlog.ps1 -PlayerPath ..\BuildOuptut_BuildManager\UPlayground.exe -Only 'DarkKnight_Fight'
```

명령행 결과는 Builds/Film/Devlog/Take-*에 남는다. `-Only 'Village_*'`로 시작 마을 3장면을, `-Only 'Basic_*'`로 기본 공격 8장면을, `-Only 'Skill_*'`로 기술 8장면을 고른다.

### 구름첨탑 옥상 전투

촬영 계획의 `arenaFlag`는 조우 지점을 찾는 식별자다. 보스 처치나 봉인 진행 상태를 기록하지 않는다. 촬영 중 해당 조우 컴포넌트만 잠시 끄고 플레이어를 옥상 중앙에 배치한다. 장면 종료나 실패 시 소환한 적을 정리하고 플레이어와 조우 상태를 복원한다. 이미 보스가 등장한 경우에는 해당 장면을 중단한다.

| 기본 공격 | 상대 | 배치 |
|---|---|---|
| 월영 · 쌍검 | 여울 임프 3마리 | 전방 부채꼴 |
| 야월 · 양날도끼 / 설화 · 대검 | 강가 스켈레톤 / 강가 스켈레톤 검병 각 5마리 | 양옆까지 넓힌 반원 |
| 청운 · 카타나 | 스켈레톤 검병 3마리 | 점프 공격과 착지 연격 |
| 단홍 · 창 | 스켈레톤 3마리 | 앞뒤로 긴 대형 |
| 금희 · 검과 방패 | 강가 스켈레톤 검병 1마리 | 기술 시연에서는 되치기로 넘길 위치에 순찰병 5마리를 추가한다. |
| 은설 · 활 | 강가 스켈레톤 활병 1마리 | 표식 세 개와 완전 차지. 기술 시연은 활병 6마리 |
| 봄 · 지팡이 | 여울 퍼글린 3마리 | 근접 폭발 범위로 접근하는 대형 |

`formation`은 카메라 기준 [오른쪽, 앞쪽] 거리(m)다. `targetHealth`는 시연 적 소환 때만 적용한다. `approach`는 다음 기술을 준비할 때 가장 가까운 적까지 좁힐 거리, `afterSkill`은 후속 입력의 기준 기술 번호(1부터)다. `startHealth`는 회복을 보여줄 때 쓰는 시작 체력 비율이다. 시연과 보스전은 훈련 무적을 끈다. `audit`를 켜면 각 장면의 combat.tsv에 입력·발동·충돌·체력·방어·강화·화면 좌표를 남긴다. 시전과 양수 피해, 대상별 체력 감소 및 실제 화면을 대조한다. 직접 피해가 없는 기술은 효과와 후속 동작을 확인한다.

## QHD 개발일지

툴 런처 → 빌드 → **QHD 전체 연속 촬영**을 선택한다. 빌드 매니저의 현재 Windows 개발 프로필과 일치하는 실행 파일이 필요하다. 실행기에서 전체 계획을 합치고 게임과 격리 새 게임을 각각 한 번 시작한다. 기존 단일 장면 촬영기만 들어 있는 실행 파일은 사전 검사에서 거부한다.

촬영 실행기는 처음부터 Windows 독점 전체화면 2560×1440으로 시작한다. 촬영 중에는 저장된 창 모드나 해상도를 다시 적용하지 않으며 Alt+Enter를 사용하지 않는다. 시작 시 독점 전체화면·QHD·포커스를 확인한다. 실패하면 전체 창 화면으로 대체하지 않고 중단한다. 녹화 중 다른 창으로 전환하면 해당 촬영이 중단될 수 있다.

### 자유 카메라

툴 런처에서 **시나리오 자동 촬영**을 열고 [FreeCamera.json](FreeCamera.json)을 선택한다. 길드 바깥에서 준비 3초 뒤 영상 기준 60초를 녹화한다. 이동은 WASD, 상승은 E, 하강은 Q, 가속은 왼쪽 Shift, 시점 회전은 마우스다. 시작 위치와 방향은 `from`과 `look`, 녹화 길이는 `frames`에서 바꾼다. 수동 예시는 일괄 촬영 목록에서 제외한다.

`freeCamera: true`는 플레이어를 이동시키지 않고 카메라 위치로 주변 몬스터 생성과 지역 날씨를 판정한다. `teleport`와 `inputs`는 함께 쓸 수 없다. `manual: true`를 추가하면 직접 조작하며 경로 이동·회전·대상 추적은 사용하지 않는다. 자동 추적 장면의 `look`은 대상이 처음 나타날 위치이고 `from`은 그 대상 기준 카메라 오프셋이다.

빌드 매니저에서 새 촬영 코드를 포함한 Windows Mono Development Player를 만든 뒤 사용한다. Unity Editor에서 녹화하지 않는다. 실제 렌더링 화면이 2560×1440이 아니면 중단한다. 기존 사진이나 영상을 삽입하지 않는다.

```powershell
# 실행 파일 없이 전체 촬영 계획 12개를 검사한다.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record-QHD.ps1 -CheckOnly
# 빌드 매니저에서 만든 실행 파일로만 촬영한다.
$exe = 'C:\UsingProject\UnityProject\BuildOuptut_BuildManager\UPlayground.exe'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record-QHD.ps1 -PlayerPath $exe
```

기본 실행은 [QHD](QHD/)의 전체 12개 계획을 지역·하늘 → UI → 보스 인트로 → 전투 순으로 촬영한다. 준비 구간을 제외한 34장면의 합계는 4분 21.5초다. 지역과 하늘만 재촬영할 때는 `-Only '0[1-3]-*'`를 지정한다.

명령행 전체 촬영은 `Builds/Film/QHD/<실행 ID>/Take-<ID>`, 툴 런처는 `Builds/Film/<실행 ID>/Take-<ID>`에 저장한다. 일부 계획을 다시 찍을 때는 `-Only '03-Sky'`처럼 파일명 패턴을 지정한다.

### 연속 촬영과 편집 결과

- 준비와 장면 전환 동안은 영상을 저장하지 않는다. 장면마다 FFmpeg를 별도로 열고 닫아 성공한 장면을 보존한다. 파티는 각 장면의 편성 지시에 맞춰 변경한다. 촬영용 적, 카메라, 날씨·시각, 수주용 퀘스트 상태와 메뉴를 정리한다. 같은 월드를 사용하므로 자연 배회와 물리 결과는 달라질 수 있다.
- 실패한 장면은 같은 게임에서 한 번 더 시도한다. 두 번 모두 실패하면 `failed.txt`에 이름을 남기고 다음 장면으로 넘어간다. 부팅·월드 진입 실패나 게임 종료는 자동 재시작하지 않는다.
- 완료한 장면은 `parts/<순번>/`에 저장한다. 실패한 시도는 `parts/<순번>-try<회차>/`로 분리한다. 장면별 MP4와 [자동 편집기](Edit-Take.ps1)가 만든 `master.mp4`에는 준비 구간이 없다. 영상은 원본 프레임을 그대로 연결하고 게임 음향·음악의 경계에 짧은 페이드를 적용한다. [한글 제목](Captions.json)은 각 장의 시작 2초 동안 표시하는 선택형 자막과 탐색 목차로 제공한다. 개발 일지 계획은 자막을 MP4에 넣지 않고 titles.srt에 따로 쓴다.
- 빠진 장면이 있으면 성공한 장면만 `partial.mp4`로 편집하고 실패를 반환한다. 모든 장면이 실패하면 영상은 생성되지 않는다. 후처리 재실행은 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record.ps1 -Root $take -EncodeTake $take`로 한다. `$take`는 해당 Take 디렉터리다.

| 계획 | 장면과 확인할 내용 |
|---|---|
| 01 | 길드홀에서 접수대까지 이어지는 한 편의 영상. 메인 보고를 마친 상태를 준비하고 접수원 대화에서 의뢰 보기를 선택한다. 게시판의 실제 수락 결과를 검사한다. |
| 02 | 늪지 수면과 갈대, 배치된 DitchDog·ImpGreen·PuglinRiver 추적. 촬영 중 수평 이동이 40cm를 넘어야 한다. 배회인지 전투 이동인지는 영상으로 구분한다. |
| 03-Landmarks | 미궁 외관, 탑 원경, 오후 2시 눈 내리는 설산 외부를 18초 동안 360도 회전. 성 내부로 진입하지 않는다. |
| 03-Sky | 늪지 고정 구도에서 05시부터 다음 날 05시까지 12초로 압축한다. 이어서 8초 동안 비구름과 비를 늘리고 4초와 6초에 카메라 앞에서 게임의 번개 효과를 재생한다. 실제 월드 피해는 발생시키지 않는다. |
| 04 | 체력·스킬 HUD 4초와 지도·가방·제작·임무·동료·펫·도감·게임·설정 각 3.5초. |
| 05·07 | 식혼룡과 드라이어드의 인트로를 촬영한다. 이번 편에서 제외한 [흑기사 계획](Optional/06-Boss_DarkKnight.json)은 별도로 보관한다. |
| 08~09 | 동료 자동전투 26초, 라온·레이네 2인 연계 20초, 라온·레이네·설아(활)·묘령(검과 방패) 4인 연계 30초. |
| 10~11 | 임프와 초록 임프의 사망 렉돌 3회 총 12초. 걷기·달리기·방향 전환·정지와 정상 체력 임프의 국소 피격 반응 18초. |

전투 9장면은 길드 거리에서 떨어진 초지에서 진행한다. 장면 준비 중 시작 위치 기준 `clearRadius`(52m) 안의 주변 몬스터를 비활성화하고 장면 정리 때 복구한다. 종료 시 다른 몬스터가 들어오면 재시도한다. 자동전투·궁극기용 골렘에만 치명 피해를 제한하고 종료 시 해제한다. 궁극기는 대상 생존, 전원 참여, 연계 종료와 원래 캐릭터 복귀를 확인한다. 렉돌은 실제 사망을 확인한다.

도롱뇽 프리팹의 내장 카메라를 비활성화한 변경을 반영하려면 빌드 매니저에서 **전체(번들 + exe)** 를 실행한다.

모든 계획은 30fps다. `action`은 장면별 동작, `subject`는 배치 ID·메뉴 키·전투 상대 ID다. `roam`의 `from`은 대상 기준 오프셋이고 `orbit`은 `look`을 중심으로 한 회전 각도다. 촬영 중 플레이어는 무적이며 연계 장면은 게이지 충전과 적 체력 보충을 사용한다. 밸런스 검증용 영상으로 쓰지 않는다.

## 개별 실행

1. 툴 런처 → 빌드 → **빌드 매니저**에서 Windows Development 프로필과 씬 목록을 확인한다. 촬영 코드가 포함된 실행 파일이 없으면 **선택한 폴더에 전체 (번들 + exe) 실행**으로 빌드한다.
2. 빌드 성공 후 툴 런처 → 빌드 → **시나리오 자동 촬영**에서 [RiverBasin.json](RiverBasin.json)을 선택한다. FFmpeg와 같은 폴더에 ffprobe가 필요하다. PATH에서 찾지 못하면 ffmpeg.exe를 한 번 선택한다.
3. 촬영 도구는 빌드 매니저의 현재 프로필(창이 닫혔으면 마지막 선택)을 읽고 실행 파일 이름, 대상, 프로필명, 씬 순서를 빌드 기록과 비교한다. Windows Mono Player의 촬영 코드 표시도 검사한다. 직접 빌드하거나 빌드 폴더에 녹화 파일을 쓰지 않는다.
4. 촬영은 별도 저장 폴더의 새 게임으로 시작한다. 월드 준비 후 게임 화면과 Unity 오디오를 수집한다. 시스템 소리와 마이크는 수집하지 않는다.
5. `Builds/Film/<실행 ID>/Take-<ID>/status.txt`가 `Complete`이면 `master.mp4`와 장면별 MP4를 확인한다. 실패하면 같은 폴더의 `Player.log`, `plan.json`, `parts`의 실패 기록을 확인한다.

## 빌드 후 외부 JSON으로 촬영하기

Windows Mono 개발 빌드에서 동작한다. 촬영 코드 변경을 적용하려면 Player를 한 번 다시 빌드한다. 카메라 경로, 시야각, 장면 순서, 시간, 입력은 JSON만 고치고 다시 실행한다. [자동 카메라 예시](Camera.json)는 시작 마을을 5초간 촬영한다. 파일을 원하는 폴더에 복사해서 편집할 수 있다.

```powershell
$exe = 'C:\UsingProject\UnityProject\BuildOuptut_BuildManager\UPlayground.exe'
$plan = 'C:\UsingProject\UnityProject\UPlayground\Builds\Film\Scenarios\Camera.json'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record.ps1 -Scenario $plan -PlayerPath $exe -CheckOnly
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Record.ps1 -Scenario $plan -PlayerPath $exe
```

프로젝트 루트에서 실행한다. 첫 명령은 검사만 하고 두 번째가 녹화한다. `-Scenario`는 프로젝트 밖의 절대 경로도 받는다. `-Root`를 생략하면 `Builds/Film/External/Take-*/`에 계획 사본과 원본, 로그, `master.mp4`가 남는다. 실행기는 계획을 복사한 뒤 사본의 절대 경로를 Player의 `-filmPlan`에 넘긴다. 실행 중 수정은 다음 촬영부터 적용된다. JSON 파일을 빌드에 넣거나 Addressables로 등록할 필요가 없다.

개발 일지도 `Record-Devlog.ps1 -Scenario <경로> -PlayerPath <실행파일> -Only 'Village_*'`로 같은 JSON에서 장면을 선택할 수 있다. 기본 제한 시간은 Record.ps1에서 1200초, 개발 일지에서는 7200초다. 긴 촬영은 `-TimeoutSeconds`를 조정한다.

### 녹화 성능과 호환성

- FFmpeg와 ffprobe가 같은 폴더에 있어야 한다. PATH에서 찾지 못하면 `-FFmpeg "전체 경로\ffmpeg.exe"`를 지정한다. 실시간 녹화용 인코더만 따로 지정하려면 `-CaptureFFmpeg`를 쓴다. 생략하면 `Builds/Film/Encoder/ffmpeg.exe`가 있을 때 이 파일을 사용하고 없으면 후처리용 FFmpeg를 사용한다.
- 시작 시 QHD 한 프레임으로 NVENC를 시험한다. 드라이버와 맞지 않거나 사용할 수 없으면 libx264로 전환한다. 실제 선택은 Player.log의 `[Film] 인코더=`에서 확인한다. 이 PC에서는 imageio-ffmpeg 0.6.0의 Windows용 FFmpeg 7.1로 NVENC를 확인했다. 로컬 인코더는 Git에 포함되지 않는다.
- GPU 비동기 읽기가 지원되면 화면을 최대 4프레임까지 대기시키고 별도 스레드가 순서대로 전송한다. 밀리면 빈 버퍼가 생길 때까지 기다린다. 비동기 읽기를 지원하지 않는 장치에서는 동기 읽기를 사용한다. 녹화 파일의 fps와 실제 촬영 속도는 다를 수 있다.

## 장면 작성

첫 장면 이름이 `_preroll`이면 도입 연출을 기다리는 준비 구간으로 처리하고 최종 영상과 음원에서 제외한다. RiverBasin 예시는 도입부가 끝나고 HUD가 켜진 뒤 첫 전경 촬영을 시작한다. 실제 게임 출력은 2560×1440, 30fps 기준이다.

- 최상위 `character`는 CharacterActorType 이름이다. `width`는 2560, `height`는 1440으로 고정한다. `fps`는 1~120이다. 스테레오 또는 모노 출력을 사용한다.
- `shots`의 순서대로 같은 게임에서 진행한다. 각 `name`은 중복 없는 영문·숫자·밑줄·하이픈으로 쓴다. `frames`는 녹화 길이, `settle`은 녹화 전 준비 프레임이다. 30fps에서 150프레임은 5초다.
- `from`과 `look`은 카메라 위치와 바라볼 지점이다. `to`와 `endLook`으로 부드럽게 이동한다. 좌표는 월드 [X,Y,Z]이며 `fov`는 수직 화각이다. 카메라 좌표를 생략하면 게임 카메라가 따라간다. 수주·전투 등 실제 플레이어가 필요한 일반 장면에만 `teleport`를 사용한다. 카메라 경로는 충돌을 자동으로 피하지 않는다.
- `hideUI`는 장면 시작 시 활성 루트 Canvas를 가린다. 이후 생성된 팝업이나 개발 빌드 워터마크는 남을 수 있다.
- `inputs`에 `start`와 `frames`, 왼쪽 스틱 `x,y`, 오른쪽 스틱 `pan,tilt`, 또는 GamepadButton 이름 `button`을 넣는다. 예를 들어 `{"start":15,"frames":3,"button":"South"}`는 16번째 프레임부터 세 프레임 동안 패드 아래 버튼을 누른다. 준비 구간은 음수로 지정한다. 동시에 누르는 입력은 구간을 겹친다. 버튼 동작은 프로젝트 바인딩을 따른다.
- 촬영은 오프라인 방식이다. 실시간 시계에 의존하는 동작, AI 반응과 로딩은 매번 다를 수 있다. 프레임 수와 오디오 스트림 통과 후에도 검은 화면, 가림, 실제 입력 결과, 음량 및 동기를 검토한다.

## 자동 검사

`powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Test-Film.ps1`으로 잘못된 계획 거부와 합성 영상·음원 후처리를 검사한다. 이 검사는 Unity를 실행하지 않는다.
