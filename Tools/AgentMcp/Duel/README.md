# 일대일 자동 전투

가상 게임패드로 접근, 락온, 공격, 가드, 회피를 반복한다. 프로젝트의 AgentVirtualPad와 Unity Recorder를 사용한다. 소스는 Tools에 두고 현재 Editor의 컴파일 결과를 참조하므로 Assets를 갱신하지 않는다.

## 실행

1. 프로젝트 루트에서 아래 명령을 실행한다. 현재 버전의 Unity에서 프로젝트 컴파일을 한 번 이상 마친 환경이 필요하다. Hub 기본 경로가 다르면 Build.ps1에 `-Editor`로 Editor 디렉터리를 넘긴다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/AgentMcp/Duel/Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/AgentMcp/Duel/Test-Policy.ps1
```

2. [격리 Play 절차](../../../.claude/skills/uplayground-playtest/SKILL.md#격리-play)에 따라 Unity 사용권을 play로 받고 새 격리 세션을 시작한다. READY 뒤 플레이어 조작 가능 여부와 다른 입력·녹화가 없는지 확인한다. 평지와 NavMesh가 있는 야외에서 실행한다.
3. 아래 명령은 각각 Unity MCP `execute_code`에 넣을 C# 코드를 출력한다. 필요한 동작만 골라 출력된 코드를 실행한다. 시작할 때 ActorDefinition 에셋 파일명을 확장자 없이 쉼표로 구분한다. 기본값은 DitchDog 한 편, baseline, 시드 7411, 24초, 로그만 저장이다.

```powershell
./Tools/AgentMcp/Duel/Command.ps1 -Actors DitchDog,Slime -Profile normal -Seed 7411 -Seconds 24 -Record
./Tools/AgentMcp/Duel/Command.ps1 -Action status
./Tools/AgentMcp/Duel/Command.ps1 -Action stop
```

4. 시작 응답의 `output/AgentMcp/Duel/<프로필>-<실행 ID>/`에서 arena.txt와 몬스터별 TSV를 확인한다. 녹화 선택 시 기존 비교 조건에 맞춰 720p 30fps 무음 MP4를 저장한다. 상태가 완료이고 각 TSV에 끝 행이 있어야 정상 종료다. 실패 시 error.txt도 확인한다. 대응은 시도한 행동이다. 실제 성공 여부는 나, 판정, 피격 행과 영상으로 확인한다.
5. 진행 중 중단은 stop 코드로 처리한다. 종료 후 녹화와 패드 정리, Game View 크기를 확인한다. 이 도구는 런타임에 전투 개체와 체력을 변경하므로 격리 Play를 종료하고 사용권을 반환한다. 다른 세션에 이 Play를 넘기지 않는다.

## 입력 설정

| 프로필 | 방어 반응 지연 | 방어를 생략할 확률 |
|---|---:|---:|
| baseline (기존 촬영) | 300ms | 0% |
| beginner (초보) | 480ms | 30% |
| normal (일반) | 320ms | 15% |
| expert (숙련) | 180ms | 4% |

회피, 가드, 맞공, 회피, 가드, 회피, 맞공, 가드 순서로 반복한다. 방어 차례에만 공격당 한 번 실수를 추첨한다. 실수하면 방어와 사전 횡이동을 건너뛰고 접근과 공격을 계속한다. 같은 시드는 동일한 대응 순서를 재현한다. 물리와 AI를 포함한 전체 전투 결과는 달라질 수 있다.

시작 거리는 7m다. 플레이어는 매 프레임 회복하고 상대는 최대 체력 6000, 강인도가 있으면 5배로 보정한다. 전반에는 체력 하한 56%, 후반에는 45%에서 시작해 하한 20%를 적용한다. 주변 몬스터는 일시 비활성화한다. 공격 판정 또는 투사체 생성 시점을 내부에서 읽으므로 이 기록은 패턴과 입력 처리 비교에 쓴다. 숙련도 수치는 테스트용 가정이며 실제 난이도와 가독성은 사용자 테스트 대기다.
