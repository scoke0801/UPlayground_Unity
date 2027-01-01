# 독립 촬영과 게임 연결

## 같은 조건으로 시안을 찍기

1. 저장한 단발 프리팹과 [촬영 본문](../scripts/preview.cs.txt)을 준비한다. Unity를 조작하기 전 `AGENTS.md`에 따라 agent_bridge에서 편집 사용권을 받고 상태를 확인한다. 다른 Play나 컴파일에 끼어들지 않는다.
2. 본문의 `prefabPath`, `center`, `view`, `halfHeight`를 복사본에서 정하고 Unity MCP `execute_code`의 codedom 본문으로 실행한다. Assets에 스크립트를 임포트할 필요가 없다. 촬영 후 사용권을 반환한다.
3. 기본값은 AxeSunder다. EarthBreak는 중심 y를 약 0.29로, 일반 공중 효과는 중심을 원점, 시점을 (1.25, 1.65, -9)로 잡는다. 관통은 x를 4.6으로 옮겨 깊이도 확인한다. 전후 비교에는 시점·크기·시드·조명을 고정한다.
4. 매번 새 `output/impact-preview/<id>`에 1280×720 JPG 44장이 저장된다. 60fps로 시뮬레이션하며 첫 프레임은 버스트를 위한 1ms다. 003·006·010·015번에서 약 50·100·167·250ms의 모양을 직접 본다. 출력된 `peak`가 양수인지, 1초 시점 `tail`과 이동 후 78ms `restart`가 설계에 맞는지, 강제 종료 후 `clear=True`인지 확인한다. 지연이나 긴 수명이 있으면 관측 시점을 늘린다.
5. 아래 PowerShell에서 `$dir`은 결과 폴더, `$ffmpeg`는 로컬 실행 파일 경로다. 원속도 다음에 ¼배속을 이어 붙인다. 경로가 겹치면 새 출력 이름을 쓴다.

```powershell
& $ffmpeg -hide_banner -loglevel error -n -framerate 60 -i "$dir/%03d.jpg" -framerate 15 -i "$dir/%03d.jpg" -filter_complex "[0:v]fps=60[a];[1:v]fps=60[b];[a][b]concat=n=2:v=1:a=0,format=yuv420p[out]" -map "[out]" -an -c:v libx264 -crf 16 -movflags +faststart "$dir/preview.mp4"
```

격리 촬영은 입자 시간 기준이다. 전역 셰이더 시간, 풀에서 빌릴 때 적용되는 색과 배속, 카메라와 지면 가림은 게임에서 다시 확인한다. 최종 영상과 문서에 인용한 사진을 보존하고 직접 생성한 임시 프레임만 정리한다.

## 연결을 검증하기

- `Assets/10.Datas/Combat/Contact`의 `particles`와 `haftParticles`는 루트 GameObject를 가리킨다. `HitContext.IsHaftContact`가 정해진 뒤 `ParticlesAt`과 `SoundAt`이 같은 판정을 사용한다. 창끝과 창대를 따로 시험한다.
- `CombatFeedbackDispatcher.ShowHitFx`는 입자 풀에서 빌려 프리팹 스케일에 `particleScale × ContactGain`을 곱한다. `faceCamera`는 카메라 전방을 사용한다. `groundImpact`는 방향을 수평으로 만들고 지상 피격일 때 적의 발 높이를 쓴다. 지형 투영 여부를 구별한다.
- 명중 경로는 `Simulate(0.001f, true, true, false)` 후 `Play(true)`, `ReturnParticles(fx, false)`로 잔여 입자를 소멸시킨다. 기술이 위치와 반경을 정하면 기존 `PlayLanding` 경로를 확인한다. 풀 상한에서 별도 생성하지 않는다.
- 격리 Play는 [플레이 검증 절차](../../../../.claude/skills/uplayground-playtest/SKILL.md)를 따른다. 입력과 촬영 구간을 준비하고 play 사용권을 받는다. 정면·측면, 헛치기·다중 명중, 이동·중단·재시전 중 변경 영향에 맞춰 고른다. 사용한 치트와 녹화 배속, 실제로 확인한 장면을 명시한다.
- 접촉 직전·접촉·다음 프레임에서 체력 변화, 적의 어깨와 골반, 배경 기준점을 대조한다. `MonsterActor.HitRecoil.cs`와 `HitRecoilPose`의 탄성·떨림, 피격 상태 블렌드, `CombatCameraEventRouter`와 `CameraEffectManager`의 카메라 변화를 분리한다. 절차적 반동 각도 하나로 전신 동작을 판정하지 않는다.
- 관련 변경에 따라 Unity Test Runner에서 WeaponCueTests, SignatureAbilityDataTests, HitRecoilTests, ContactFocusTests를 선택한다. 콘솔, 참조, 재발화, 원래 판정 보존을 따로 기록한다. 프레임 수만으로 실시간 성능을 판정하지 않는다.
- 기존 비교 사례는 `docs/전달용/WebGame_타격감_VFX_진단.html`의 `#labCompare`, `#reel`, `#live`, `#reaction`을 브라우저에서 본다. 이전 영상은 현재 변경의 실행 증거와 구분한다.
