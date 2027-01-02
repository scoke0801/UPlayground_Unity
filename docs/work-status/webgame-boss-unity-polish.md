# 훈련장 보스 11종 전투 수정과 검증

[최종 기본 TPS 영상](../전달용/Unity_BossEffects_TPS.mp4) · [직전 영상](../전달용/Unity_BossPolish_TPS.mp4) · [작업 요청](../전달용/webgame-boss-unity-polish-prompt.md) · [이전 영상과 검증](../전달용/Unity_BossTrials.md)

## 현재 상태

### 흑기사 바르덴의 검술과 공중검

[기본 TPS 대련 38초](evidence/knight-duel/Duel-TPS.mp4) · [왼손 요격 전조](evidence/knight-duel/Clench.jpg) · [검으로 지휘](evidence/knight-duel/Command.jpg) · [심판](evidence/knight-duel/Judgment.jpg) · [일식](evidence/knight-duel/Eclipse.jpg) · [초기 개편안과 적용 차이](../전달용/DarkKnight_Combat.html)

훈련장 `Trial_DarkKnight`의 공격 17개를 조정했다. 검을 직접 휘두를 때는 검날 소켓이 지난 구간을 검사한다. 심판은 원 전체, 일식 첫 타는 안쪽 2m를 비운 고리로 그린다. 검진은 벽 근처를 제외하면 보스 쪽에 길을 남기고 두 자루, 두 자루, 한 자루 순으로 떨어뜨린 뒤 마지막 회수검을 겨눈다. 정면 평타 세 번에 장타 반격을 우선하며 준비 중 강공격·차지·카운터로 끊으면 1.6초간 빈틈이 생긴다. 연타 사이 허용 시간은 1.35초, 반격 재사용 시간은 8초다.

요격과 공중검 사격 중에는 대상을 보며 짧게 전진한다. 하체만 실제 이동 방향과 속도를 따라간다. 요격은 왼손을 한 번 쥐어 0.65초에 첫 핵을 열고 1.2초까지 팔을 내린다. 이후에는 시전 당시의 피해 정보와 별도 표시를 유지하며 핵이 움직인다. 공중검 사격은 0.54초에 어깨 높이로 검을 뻗고 0.78초부터 한 자루씩 0.44초 간격으로 발사한다. 각 검은 출발 0.24초 전에 방향을 고정한다. 충전은 전용 뒷걸음으로 0.75초에 70cm 물러난다. 블렌더 타이밍 원본은 `Tools/BossPort/Duel.py`, 클립을 굽는 코드는 `BossTrialAuthoring.Duel.cs`에 있다.

[전진 시전 근접 영상과 0.5배속](evidence/knight-duel/CastAdvance-Close.mp4) · [기본 TPS와 후속 돌진](evidence/knight-duel/CastAdvance-TPS.mp4). 위 38초 영상과 사진은 변경 전 기록이다. 격리 훈련장에서 첫 공격을 지정하고 청운을 정지시켜 초당 30프레임으로 촬영했다. 2회 요격의 37번째 프레임에 핵이 독립했고 53프레임에 다음 돌진이 선택됐다. 3회 요격은 클립 검사까지 진행했다. 회피 난이도는 사용자 테스트 대기다.

격리 훈련장에서 청운으로 첫 수를 지정했고 마지막 8초는 자유 선택과 연타 입력이다. 영상은 1280×720, 초당 30프레임 무음 로컬 파일로 Git에서 제외된다. 0초 요격, 4초 근거리 사격, 7초 중거리 사격, 10초 충전, 14초 돌진, 17초 3연격, 20초 심판, 22초 일식, 26초 검진, 30초 자유 대련 순이다. 요격 구체 재질은 별도 작업에서도 조정 중이어서 영상과 최신 작업본에 차이가 있을 수 있다.

- 첫 사격 때 3m와 8m에서 모두 검날과 전방 사이 각도는 4.2도였다. 두 경우 모두 검 두 자루를 소모하고 두 번 명중했다. 요격과 사격은 0.44~1.43초 사이 발 위치가 1mm 단위에서 유지됐다.
- 충전 후퇴의 발목은 클립 단독 재생보다 실제 이동에서 더 많이 움직였다. 지지 구간의 월드 좌표 변동은 오른발 약 3.4cm, 왼발 약 6.5cm였다. 충전 뒤 다음 선택까지 이동을 포함하면 이 촬영에서는 약 0.77초가 걸렸다. 전체 간격은 초기안의 0.3초 목표보다 길다.
- 접지 수정까지 `BossTrialTests` 29개가 통과했다. 이후 선회 시간을 2.5초에서 0.8초로 바꿔 다시 대련했다. 같은 연타 입력에서 횡베기 선택이 226프레임에서 175프레임으로 앞당겨졌다. 한 차례 ActorDatabase 초기화 시간 초과 후 재시도했고, 최종 Play에서 새 오류는 없었다.
- 사용자 테스트 대기. 정면 연타 후 장타를 실제로 끊는 공방, 장기전 난이도, 후퇴 접지와 표식의 가독성은 추가 확인할 항목이다.

### 흑기사 바르덴의 연속 요격

**사용자 승인 완료.** [EclipsePlasma](../../Assets/10.Datas/Actor/Boss/Trial/Effects/EclipsePlasma.shader)에서 구체 안쪽과 표면의 불길이 서로 다른 속도로 솟는다. 요격에 성공하면 청록색 핵이 공중에서 깨지고 배경이 굴절된다. 실패한 핵은 지면에서 폭발한다. 굴절 강도와 반경은 `Effects/Trials.asset`에서 조절한다.

격리 훈련장에서 청운으로 두 발 모두 요격했고 다음 핵과 사선의 가독성을 확인했다. 승인 후 촬영 자료를 정리했다.

### 흑기사 바르덴의 공중검

**공중검 외형 승인 완료.** [Trials.asset](../../Assets/10.Datas/Actor/Boss/Trial/Effects/Trials.asset)은 `EclipseEdge.asset`과 `EclipseSteel.mat`을 사용한다. 가드 폭은 66.6cm이고 검끝은 가드 중심에서 +Z로 1.82m다. 한 자루는 2,760삼각형이며 재질 슬롯은 하나다.

재생성은 Blender 5.2에서 [EclipseEdge.py](../../Tools/BossPort/EclipseEdge.py)를 실행해 [JSON](../../Tools/BossPort/EclipseEdge.json)을 갱신한 뒤 `node Tools/BossPort/Port.mjs`와 Unity 편집 모드의 `BossTrialAuthoring.Polish(0,0)`을 차례로 실행한다.

### 공중검 교체 전 11종 대련 기록

새 영상은 청운으로 11종을 대련한 [기본 TPS 재촬영본](../전달용/Unity_BossEffects_TPS.mp4)이다. 아래의 직전 영상과 기존 검증 기록을 비교용으로 남겼다. **미술 품질과 조작감은 사용자 테스트 대기**다.

영상은 2분 31.7초, 1280×720, 30fps로 직전 영상의 비교 구간 3개와 이번에 촬영한 19개 장면을 이어 붙였다. FFmpeg로 H.264 4,551프레임과 48kHz 스테레오 AAC를 끝까지 디코딩했다. 평균 음량은 −20.3dB, 피크는 −0.7dB였다. 본편 주 카메라를 사용하고 HUD는 제외했다. 장면 사이에 시작 위치와 체력을 복원했고 패드 입력을 자동화했다. 보스 효과음 재생 시각을 기록해 편집할 때 다시 섞었다. 전체 게임 소리와 플레이어 음성은 포함하지 않았다.

| 시작 | 비교 장면 |
| --- | --- |
| [00:00](../전달용/Unity_BossEffects_TPS.mp4#t=0) | 식혼룡 침식 숨결 전후와 정면 피격 |
| [00:18](../전달용/Unity_BossEffects_TPS.mp4#t=18) | 화염룡 숨결 전후와 3m 근접 후퇴 |
| [00:36](../전달용/Unity_BossEffects_TPS.mp4#t=36) | 뇌광룡 갈래 번개 전후와 정면 분출 |
| [00:54](../전달용/Unity_BossEffects_TPS.mp4#t=54) | 흑기사 검 충전과 이동 |
| [01:01](../전달용/Unity_BossEffects_TPS.mp4#t=61) | 그리핀 돌풍 유도와 실패 |
| [01:14](../전달용/Unity_BossEffects_TPS.mp4#t=74) | 거미여왕 실덫 유도와 실패 |
| [01:29](../전달용/Unity_BossEffects_TPS.mp4#t=89) | 바위손 투척, 발판에서 대기, 공격으로 되받아치기 |
| [01:48](../전달용/Unity_BossEffects_TPS.mp4#t=108) | 뿔마수, 천룡, 숲의 수호자, 드라이어드 |
| [02:09.7](../전달용/Unity_BossEffects_TPS.mp4#t=129.7) | 흑기사 자유 대련 22초 |

### 이번에 바꾼 동작과 판정

- 화염룡·식혼룡·뇌광룡·천룡의 `Breath`는 턱을 기준으로 Shuriken 입자를 배치한다. 지면에는 깊이 기반 데칼과 별도 불씨·잔광을 사용한다. 분출의 전진 거리, 갈래와 폭은 판정과 공유한다. 직격 시 조작 캐릭터 앞의 입자에만 투명도를 적용한다.
- `DarkKnight.Muster`, `SwordField`, `Volley`와 검 회수에 Blender의 736삼각형 공중검을 사용한다. 흑철, 은색 날, 금색 가드, 홈과 보석에 서로 다른 반사와 발광을 적용했다. 두 자루씩 비축하며 이동 중에도 남는다. `LavaBrute.Horns`와 검 소환에 쓰던 네모와 연결선을 없앴다.
- `Griffin.Dive`의 비행 골반 높이를 복원하고 기존 `Griffin_SmallTornado`를 연결했다. `SpiderQueen.SilkRush`의 거미줄은 ImageGen의 색상 맵과 노멀 맵을 투영한다. 두 공격에서 플레이어를 잇는 선을 없애고 실제 지면 높이에 돌진 예고를 표시한다.
- `Golem.CastStone`과 `Golem.Counterweight`는 대기 자세의 하체를 바탕으로 편집한 `RockCast`를 공유한다. 오른손에 생긴 돌이 날아가면서 커진다. 저울바위는 발판을 0.8초 채우고, 돌 도착 후 시작한 공격의 타격 구간이 발판 안에서 열릴 때 돌아간다. 판에 발을 디딘 현재 조작 캐릭터만 해당한다. 검날과 돌의 메시 접촉을 검사하지 않는다. 3.4초 안에 반격이 없으면 낙하한다.

전체 기술 ID는 아래 기술 목록에 적힌 이름에 `Boss.Trial.<보스>.`를 붙이고 실행 키에는 `Trial.<보스>.`를 붙인다. 예를 들어 `Boss.Trial.Golem.Counterweight`의 MotionKey는 `Trial.Golem.Counterweight`다. 기존 ID와 키는 보존했다.

### 재현과 검사

- 첫 수를 지정한 장면에서는 다음 행동부터 AI가 선택했다. 자유 대련은 처음부터 선택을 맡겼다. 이번 22초 흑기사 자유 대련에서 `Skewer → Judge → Muster → SwordField`로 이어졌다. 약 12초에 6자루 충전을 마치고 이동했다가 약 17초에 모두 사용했다.
- 저울바위의 같은 발판에서 일반 공격과 대기를 비교했다. 30·60·120fps 시뮬레이션에서 대기하면 각각 3.367·3.383·3.392초에 낙하로 전환했다. 공격하면 2.700·2.650·2.467초에 되받고 3.2초의 반격 기회가 열렸다. 패드 입력을 13프레임 간격으로 보냈으므로 최초 공격 시각도 달라진다. 60·120fps는 프레임을 저장하지 않고 로그로 확인했다.
- 격리 훈련장 재현 명령은 `BossTrialFilm.Tps("Golem.Counterweight.pad.6,Golem.Counterweight.strike.7",30,true)`다. `node Tools/BossPort/Port.mjs`와 `BossTrialAuthoring.Polish(시작,개수)`가 데이터와 클립을 갱신한다. 검의 편집 원본은 `Tools/BossPort/AstralEdge.py`와 `AstralEdge.json`, 효과와 거미줄은 `Assets/10.Datas/Actor/Boss/Trial/Effects/`에 있다. 영상 편집은 `node Tools/BossPort/Film.mjs --effects` 뒤에 촬영 폴더명을 순서대로 전달한다.

- Unity 컴파일 후 EditMode `BossTrialTests` 20건 통과, `Check` 144개 연결 오류 0건, `CheckTrees` 11개 오류·경고 0건. `Validate.mjs`에서 151개 자세 채널, 검 메시와 재질, 거미줄 노멀, 투척 설정과 전체 효과 연결을 검사했다. `CheckConditions.mjs`의 조건 대조 3,888건을 통과했다.
- 실전에서 그리핀은 3.367초, 거미여왕은 3.767초에 기절했다. 후속 반격으로 각각 체력이 96.1%, 93.4%까지 줄었다. 같은 첫 수에서 가만히 서면 각각 3.701초와 4.100초에 후속 공격에 들어갔다. 식혼룡 정면 대기는 분출 중 네 차례 피격이 기록됐고 촬영 종료 직전 체력은 25.6이었다.
- 20건 검사 이후, 돌풍 원본의 일부 입자에서 궤도 축의 모드가 달라 생기는 오류를 대련용 복제본에서만 수정했다. 다시 컴파일하고 315틱 반복 시 최대 입자 29개, 종료 뒤 활성 0개를 확인했다. 마지막 두 그리핀 대련에서 궤도 오류는 0건이었고 종료 뒤 두 BossField 모두 비활성이었다.
- 이전부터 관측된 Unity GPU 인스턴스 처리 중의 메시 대비 재질 개수 오류는 계속 기록됐다. 대련이 끝난 시점에 활성 MeshRenderer와 MeshFilter가 함께 있는 객체를 검사했을 때 재질 초과는 0개였다. 원인 객체는 특정하지 못했다. 이번 보완에서 동료 교대와 사망 경계, 모든 확장 패턴의 성패를 각각 다시 플레이하지는 않았다. 무적 없는 기본 TPS에서 옆으로 멀리 피하면 분출이 화면 밖으로 나가므로 정면과 근접 장면도 함께 실었다.

## 직전 영상의 검증 기록

아래 기록은 입자, 검, 돌풍, 거미줄과 저울바위를 다시 수정하기 전의 결과다. 현재 발판의 공격 조건과 표시 방식은 위의 재촬영 기록을 따른다.

2026년 12월 31일. 11종 대련 자산을 갱신하고 기본 카메라로 24개 장면을 촬영했다. 최종본은 2분 50.86초, 1280×720, 30fps, H.264 및 스테레오 AAC 48kHz다. FFmpeg로 5,125프레임과 오디오를 끝까지 디코딩했다. 평균 음량은 −21.0dB, 피크는 −0.7dB였다. 편집본의 앞·중간·마지막 화면과 주요 장면의 연속 표본을 열어 확인했다. 공략 전체의 난이도, 조작감과 미술 품질은 **사용자 테스트 대기**다.

## 촬영과 비교 조건

Unity 훈련장에서 청운을 사용했다. 공략 표시와 무적을 끄고 매 대련 시작 전에 체력과 시작점을 복구했다. 화면은 본편 주 카메라의 3D 렌더링으로, HUD와 메뉴 합성은 제외했다. 패드 자동 입력을 사용했다. 자유 대련 중에는 위치, 적의 선택, 피격, 기절을 강제하지 않았다. 첫 수 지정 장면은 해당 공격을 한 번 요청하고 다음 판단부터 풀었다. 소리는 보스 효과음의 재생 프레임에 맞춰 기존 음원을 후반에 다시 섞었다. 플레이어 음성이나 전체 게임 믹스는 포함하지 않았다.

| 시작 | 장면 | 조건 |
| --- | --- | --- |
| [00:00](../전달용/Unity_BossPolish_TPS.mp4#t=0) | 우서퍼, 소울이터, 테러브링어 순으로 각 6초씩 전후 비교 | 같은 8m, 같은 옆걸음 입력. 피격에 따라 이동 결과는 달라진다. |
| [00:36](../전달용/Unity_BossPolish_TPS.mp4#t=36) | 갈래 번개의 움직이는 경계와 화염룡 근접 후퇴 | 정지, 3m 시작 |
| [00:48](../전달용/Unity_BossPolish_TPS.mp4#t=48) | 흑기사 22초와 그리핀 14초 | 보스마다 한 대련을 끊지 않고 자유 선택으로 촬영 |
| [01:24](../전달용/Unity_BossPolish_TPS.mp4#t=84) | 그리핀의 급강하 | 수정 전 정지, 수정 후 정지, 유도와 반격 |
| [01:43](../전달용/Unity_BossPolish_TPS.mp4#t=103) | 거미여왕의 실덫 사냥 | 수정 전 정지, 수정 후 정지, 유도와 반격 |
| [02:02](../전달용/Unity_BossPolish_TPS.mp4#t=122) | 저울바위 | 되받아치기와 실패 |
| [02:14](../전달용/Unity_BossPolish_TPS.mp4#t=134) | 숲의 수호자, 뿔마수, 천룡, 드라이어드 | 근접 피격, 일반 꽃 착지, 옆걸음만 한 실패 사례 |
| [02:37.7](../전달용/Unity_BossPolish_TPS.mp4#t=157.7) | 일제 사격 및 3연속 요격 | 사격은 검 두 자루 사전 지급, 요격은 첫 수 지정. 둘 다 별도 대련이다. |

## 구현 범위

아래의 상대 키와 기술 키를 조합한다. 예를 들어 그리핀 급강하의 Ability ID는 `Boss.Trial.Griffin.Dive`, MotionKey는 `Trial.Griffin.Dive`다. 전체 기술 목록은 아래에 별도로 적었다.

| 상대 키 | 중요한 변경과 공략 |
| --- | --- |
| Golem | Counterweight의 발판 유지와 이탈을 비교했다. FaultShift는 다섯 줄 사이에서 안전한 줄이 세 차례 바뀐다. BankShot의 첫 충돌점과 반사 방향은 대련 범위에서 구한다. |
| ForestWarden | Regrowth는 길 위에서 6.7초 동안 경직치 120을 요구한다. 성공 시 4초간 1.3배, 실패 시 20% 회복이다. Tendril의 절단과 Listen의 정지 조건을 구분한다. |
| LavaBrute | Horns의 두 접촉 뒤 각각 1.8초 동안 서로 반대쪽을 새 공격으로 치면 3초 기절한다. 실패가 두 번 쌓이면 Vent가 우선한다. CoalTrain은 식은 길로 복귀하는 조건을 둔다. |
| SakuraDragon | Breath는 1.62초 예고 뒤 휩쓰고 1.6초 회복한다. 네 공격으로 중단 시 기존 기절을 유지한다. TwinBloom은 착지할 꽃에 따라 3초와 4초, SilkRoad는 움직이는 꽃 안에서 머문 시간으로 판정한다. |
| Griffin | Dive는 실제 돌진 궤적이 회오리를 지나야 한다. 피격 없이 유도하면 여진을 취소하고 3.4초 기절한다. Vortex와 GaleRush에 체력 조건을 적용했다. |
| Dryad | FloralChain은 첫 꽃에서 나갔던 캐릭터의 귀환을 본다. FullBloom은 꽃가루를 얻은 당사자의 타격을 요구한다. |
| SpiderQueen | SilkRush는 실덫과 실제 이동 경로를 비교한다. 성공하면 3.4초 기절하고 실패하면 뒤돌아 벤다. 살아 있는 새끼 거미에 따라 NestLeap과 돌진 후보가 달라진다. |
| Usurper | Breath에 발광 중심부와 지면 불씨를 분리했다. Fuse는 네 위치를 역순으로 폭발시킨다. FireBrand는 회피할 때 남긴 불씨 위치로 반격 보상을 나눈다. |
| SoulEater | Breath의 추적과 귀환 효과를 조정했다. LookingGlass는 반사된 위치와의 거리를, Devour는 혼 회수와 받은 피해를 본다. |
| TerrorBringer | Breath는 두 갈래를 같은 대상에 대해 한 차례 판정한다. Relay는 연결한 피뢰침을 제외한다. ThunderWaves는 전하 획득을 저지에 반영한다. |
| DarkKnight | 빗나간 횟수와 보유량으로 Muster, Volley, SwordField를 고른다. 최대 여섯 자루다. 검진의 마지막 검을 회수한 프레임보다 뒤에 시작한 공격만 격파치 35%를 준다. Intercept2와 Intercept3의 체력선은 60%와 25%다. 승인된 동작 원본은 유지했다. |

세 용은 1.4초 들숨과 3.2초 분출을 사용한다. 머리와 위아래 턱으로 시작점과 방향을 얻는다. 입에서 지면으로 내려가는 높이, 도달 거리와 좌우 폭을 반영하고 조작 캐릭터마다 재피격 시간을 따로 둔다. 세 용의 원본 FBX와 나머지 일곱 종의 자세 작업은 [Poses.py](../../Tools/BossPort/Poses.py), [편집 원본](../../Tools/BossPort/Poses.blend)과 Poses.json에 보존했다. 몸통과 머리, 부속지에 시간차가 있는 보정 곡선을 적용했고 휴머노이드는 Unity 근육 채널을 사용했다. 무너짐에는 사망 이벤트가 섞이지 않도록 검사했다.

## 검증

- Unity 재컴파일 후 `BossTrialAuthoring.Check()`에서 11종 144개 연결 오류 0건, `CheckTrees()`에서 행동 트리 11개 경고와 오류 0건을 확인했다. 독립 기술 140개 중 확장 72개, 후속 4개다. 기존 후속 3개에 검 충전을 추가했다.
- EditMode `UPlayGround.Combat.Tests.BossTrialTests` 19개 통과. 발판과 이탈, 시간 감속, 경로의 선분 접촉, 발사 높이, 갈래 사이의 틈, 요격 중첩, 소환물과 검 보유량, 기절과 격파 이력, 타격 시점과 사망 이벤트를 검사했다.
- `node Tools/BossPort/CheckConditions.mjs`는 웹의 조건 함수 18개 중 전용 발동 6개를 제외한 12개에 3,888가지 상태를 대입해 변환한 조건과 비교했다. 6개는 추첨 가중치 0과 전용 우선순위를 검사했다. `node Tools/BossPort/Validate.mjs`는 저장된 선택 범위, 연계, 조건, 판정, 자세와 타이밍을 입력과 대조했다. 오류 0건이다. 이 검사는 모든 웹 기술의 결과가 Unity에서 동일하다는 보증까지 제공하지 않는다.

- 확장 72개의 저장 시각을 기본 방어 규칙의 무적 시간 0.36초와 대조했다. 일반 회피 규칙 35개는 전체 타격 간격이 그 안에 들어오고 21개는 더 길다. 16개는 별도 대응 규칙이 있다. 이 분류만으로 위험 구역 안에서 모든 타격을 실제로 피할 수 있는지까지 판단할 수 없다.
- Blender MCP에서 복제한 리그를 열고 턱 축을 측정했다. 우서퍼의 Jaw01과 소울이터의 Jaw, 테러브링어의 Jaw1은 열리는 방향이 서로 달랐다. 발사 직전 약 6.8도까지 열고 반동을 줄이는 보정을 추가했다. 재생성한 20개 동작 151채널과 MCP가 만든 값이 일치했다. 최종 Unity 애니메이션에서 151개 보정 채널을 각각 확인했다. 영상의 그리핀은 꼬리 끝의 오일러 Z축 두 곡선을 추가로 반영하기 전이다. 해당 곡선은 급강하와 무너짐에만 적용했으며 판정과 이동에는 변화가 없다.

### 자유 대련 기록

전후 각 한 차례씩 관찰했다. 입력 경로와 첫 수를 구분했고, 난수 시드를 고정하지 않아 선택 빈도 통계로 쓸 수는 없다.

| 조작과 상대 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 정지, 그리핀 | 체력 100%에서 GaleRush, Wing | Dive, 여진, Squall. 최대 체력에서 후반 기술을 쓰지 않았다. |
| 정지, 거미여왕 | WebRing, Forelegs | 새끼 둘이 살아 있는 상태에서 SilkVolley, Pincer, WebRing. 첫 페이즈에 실덫을 바로 쓰지 않았다. |
| 근접, 화염룡 | KilnDoor, FireRain | Breath, Gore. 별도 근접 촬영에서는 3m에서 물러나 약 8m에 착지했다. |
| 계속 후퇴, 식혼룡 | Feast | Breath 이후 50m 이상 멀어지면 대기했다. 대련 범위를 이탈한 상태에서 계속 추격하지는 않았다. |
| 옆으로 돌기, 뇌광룡 | ShortCircuit, Breath | Breath, 추격, Conduct |
| 외곽에서 후퇴, 바위손 | CastStone | Quake 뒤 순찰로 전환했다. 물리 벽에 붙은 상태는 재현하지 못했다. |
| 근거리 공격 반복, 뿔마수 | ForgeClamp, Slag | Horns 이후 회복. 상대 체력은 94.3%까지 줄었다. |

- 흑기사는 Skewer, Plunge가 빗나가고 대련 11.67초에 Muster를 선택했다. 2→4→6자루를 채워 17.97초에 SwordField를 시작했고 19.13초에 0자루가 됐다. 이 대련에서 청운은 체력 120을 유지하고 상대 체력을 94.1%까지 줄였다. 별도 검증에서는 8자루를 요청해도 6자루로 제한됐고, 정지한 청운은 사격 중 전투 불능이 됐다. 2자루 사전 지급 장면에서는 2→1→0을 확인했다. 종료 시 그대로 0이었고 이후 Upper가 명중해 1이 됐다.
- 정지한 상태에서 수정 전 그리핀은 1.53초에 긴 빈틈, 거미여왕은 1.87초에 기절을 스스로 열었다. 수정 후에는 두 공격 모두 후속타가 이어졌다. 의도적으로 이동한 경우에는 각각 3.37초와 3.80초에 기절했고 피해 배율 1.15와 실제 체력 감소를 확인했다. 기절 설정은 3.4초다. 히트스톱을 포함해 로그상 다음 대기 진입은 7.07초와 7.37초였다.
- 저울바위 성공은 2.30초부터 약 3.2초 동안 열렸고 실패는 4.50초에 낙하해 청운 체력이 79.4로 줄었다. 같은 옆걸음 입력에서 소울이터전의 종료 직전 체력은 20.7에서 49.2가 됐다. 테러브링어의 두 줄기 사이 통로는 턱과 함께 움직여 시작 위치에서 가만히 서 있는 내내 안전하지는 않다.

| 캡처 시계 | 그리핀 돌진 시작 | 거미여왕 돌진 시작 | 저울바위 되받아치기 시작 |
| --- | ---: | ---: | ---: |
| 30fps | 2.533초 | 2.933초 | 1.233초 |
| 60fps | 2.550초 | 2.935초 | 1.250초 |
| 120fps | 2.550초 | 2.942초 | 1.233초 |

세 설정에서 정지는 모두 유도 실패였고 저울바위는 모두 성공했다. 이 수치는 Unity의 시간 간격을 지정한 실험이다. 실제 기기 프레임률을 의미하지 않는다. 충돌과 피격으로 여왕의 후속타 진입은 3.98∼4.17초 사이였다. 별도 새 대련 세 번에서 화염 숨결은 프레임당 실제 시간으로 72.6, 69.4, 60.8ms가 걸렸다. 렌더링과 에디터 부하가 포함된 값이다. 촬영 도구가 상대를 끌 때 BossField 비활성 객체가 34개 남았고 활성 표시와 광원은 0이었다. 훈련장 재시작 후 0개가 됐다. 같은 보스를 세 번 더 스폰한 뒤에도 활성 표시는 0이었다.

## 남은 검증과 재현 순서

1. 우선 같은 훈련장에서 청운으로 공략과 무적을 끄고 8m에서 그리핀과 거미여왕을 상대한다. 정지 대조 후 회오리나 실덫 뒤쪽에 맞춰 서서 붉은 돌진 경로가 고정되면 옆으로 빠진다. 별도 회귀 촬영은 격리 Play에서 `BossTrialFilm.Travel()`로 입장한 뒤 `BossTrialFilm.Tps("Griffin.Dive.miss.6,Griffin.Dive.guide.8,SpiderQueen.SilkRush.miss.6,SpiderQueen.SilkRush.guide.8",30,true)`를 사용한다. 고정된 조준선과 실제 이동 둘 다 표식을 지나야 한다.
2. 흑기사의 검진 마지막 검을 줍기 전 시작한 연타와 회수 후 새 타격을 대조하고, 실제 격파치 35%와 60%·25% 경계 전환을 한 자유 대련에서 확인하는 검증이 남았다. 이번에는 검 충전 및 검진, 사격, 요격을 나눠 확인했다. 검진의 벽 배치, 기절 도중 사망, 정확한 마지막 피해 틱에서 사망, 동료 교체와 감속 중의 실제 플레이도 미검증이다.
3. 훈련장은 개방 평지다. BankShot은 반경 16m의 대련 원을 사용한다. 물리 벽 반사, 모든 잔류 실덫과 새끼의 웹 원본 행동, 확장 72개의 개별 성공·실패와 보상, 모든 기술의 연계 판단이 웹과 동일한 수준까지는 구현하거나 확인하지 못했다. 화면 가장자리에서 빠른 돌진이 한동안 보이지 않고, 식혼룡의 근거리 분출이 조작 캐릭터를 가리는 구간이 있다. 지지발 고정과 반동, 낮은 그래픽 품질에서의 가독성, 동일 개체 연속 시전 비용, 카메라 충격과 음향의 체감은 추가 검수가 필요하다.
4. 재시작 시 [LayaTrainingHost.cs](../../Assets/02.Scripts/Debugging/Laya/LayaTrainingHost.cs#L84)의 `OnDestroy → ShowSummary`에서 NullReferenceException이 한 차례 발생했다. 월드 진입 시 기존 재질과 서브메시 개수 불일치 로그도 있었다. 별도 기능이라 이번 수정에서 제외했다.

재생성은 `node Tools/BossPort/Port.mjs`로 입력과 대상 BT를 만든 뒤 Unity 편집 모드에서 `BossTrialAuthoring.Polish(first,count)`로 해당 범위만 적용한다. `first`는 위 목록의 0부터 시작하는 순번이다. 임시 입력이 있는 동안 `Check()`, `CheckTrees()`, `node Tools/BossPort/Validate.mjs --timing`, `node Tools/BossPort/CheckConditions.mjs`를 실행한다. 촬영 프레임과 변환용 임시 입력은 납품본 확인 후 정리한다.

## 기술 목록

각 행의 기술 키 앞에 `Boss.Trial.상대키.`를 붙이면 Ability ID, `Trial.상대키.`를 붙이면 MotionKey다. 기존 프리팹과 구매 원본, 웹 승인본은 유지했다.

| 상대 키 | 기술 키 |
| --- | --- |
| Golem | HookL, Combo, Stomp, CastStone, Quake, Rockfall, Counterweight, FaultShift, Knuckle, Grind, Keystone, BankShot, StonePress |
| ForestWarden | SwipeL, Eruption, GrandBlast, Regrowth, Tendril, Listen, Snag, BarkSplinters, SapPool, Timber, Canopy, SeedPods |
| LavaBrute | Swipe, Horns, Vent, Bellows, Backdraft, CastingMold, CoalTrain, Spur, Slag, Smokestack, CinderSkip, ForgeClamp |
| SakuraDragon | Bite, Claw, Tail, Breath, Petals, Sky, TwinBloom, SilkRoad, MoonWheel, FanFold, PetalSpine, Dew, BudBite |
| Griffin | Claw, Peck, Feathers, Wing, Dive, Squall, Vortex, GaleRush, Windbreak, FalconEye, ScissorGust, Downdraft, QuillReturn, SandRake |
| Dryad | SweepL, Beam, Flower, ThornFan, Retreat, FloralChain, FlowerClock, FullBloom, Calyx, Dandelion, Shear, RoseThorns |
| SpiderQueen | Forelegs, SilkVolley, Pincer, SilkRush, NestLeap, WebRing, VenomFan, FangLock, Cocoon, SilkReel, WidowStep, HatchlingEgg |
| Usurper | Breath, Gore, Plunge, Furnace, Fuse, FireBrand, JawEmbers, Char, Wildfire, FireRain, Bell, LavaFork, KilnDoor |
| SoulEater | Breath, Feast, Plunge, Devour, LookingGlass, Toll, EchoFang, Mourner, Specter, Oblivion, Wake, ShadowGrasp, SoulPrice |
| TerrorBringer | Breath, Conduct, Plunge, ThunderWaves, Relay, StormGrid, ForkFlash, ShortCircuit, StaticLeap, VoltWings, SparkCross, Thunderhead, LightningRod |
| DarkKnight | Skewer, Rift, Plunge, Crown, Eclipse, Volley, Sweep, Upper, Judge, Palm, Dash, Blast, Fury, Intercept2, Intercept3, Muster, SwordField |
