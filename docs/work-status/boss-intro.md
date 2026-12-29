# 필드 보스 첫 조우

[전투 위키](../wiki/combat.md) · [배치 원본](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_FieldBosses.asset)

RiverBasin4km 프리뷰 씬을 별도로 열어 배치 위치와 회전으로 프리팹을 놓고 원본 클립을 표본 촬영했다. ImageGen 시안은 해당 화면을 참조했다. 조명과 그림자는 실제 플레이와 다를 수 있다.

| 배치 | Unity 참조 | 시안과 카메라 |
|---|---|---|
| F07 흑기사 | [검을 드는 순간](evidence/boss-intro/BossDarkKnight1.png) | [도약 추가 전 시안](evidence/boss-intro/BossDarkKnight-board.png) |
| D05 그리핀 | [모래 위 날개](evidence/boss-intro/GriffinBoss1.png) | [그림자에서 시작해 날개를 따라 하강](evidence/boss-intro/GriffinBoss-board.png) |
| W08 만개한 드라이어드 | [이동 전 나무 겹침](evidence/boss-intro/BossDryadAngle0.png) · [새 위치](river-basin-monsters.md#w08-고목-분지) | [꽃잎 위로 상승 후 정면 복귀](evidence/boss-intro/BossDryad-board.png) |
| N05 소울이터 | [포효](evidence/boss-intro/BossSoulEater2.png) | [비탈 옆 전신에서 입 안으로 접근](evidence/boss-intro/BossSoulEater-board.png) |
| 우서퍼 | N05 촬영용 대역 위치 | [공중 측면에서 그림자를 따라 착지](evidence/boss-intro/BossUsurper-board.png) |
| 테러브링어 | N05 촬영용 대역 위치 | [초기 포효 시안](evidence/boss-intro/BossTerrorBringer-board.png) |

촬영 당시에는 우서퍼와 테러브링어의 고정 위치가 없어 N05에서 두 종을 촬영했다. 현재 배치 원본에는 우서퍼가 Dx02, 테러브링어가 Fx01, 소울이터가 N05에 있다. 우서퍼의 기존 등급 1과 체력바 정책은 유지하고, 조우 영상은 프로필의 클립 유무로 선택한다.

## 등장 영상

[흑기사](evidence/boss-intro/BossDarkKnight.mp4) · [그리핀](evidence/boss-intro/GriffinBoss.mp4) · [만개한 드라이어드](evidence/boss-intro/BossDryad.mp4) · [소울이터](evidence/boss-intro/BossSoulEater.mp4) · [우서퍼](evidence/boss-intro/BossUsurper.mp4) · [테러브링어](evidence/boss-intro/BossTerrorBringer.mp4)

Unity 프리뷰에서 각 프레임마다 배치 프리팹에 클립을 적용하고 프로필의 카메라 경로로 렌더링했다. H.264 1280×720이며 흑기사는 30fps에 프로필의 효과음을 같은 시각에 합성했고, 나머지는 60fps 무음이다. W08의 꽃잎 하단에는 풀이 일부 겹치지만 나무와 떨어져 있다.

[흑기사 검의 빛](evidence/boss-intro/BossDarkKnight-vfx.mp4)(도약 추가 전 자료)과 [소울이터 포효](evidence/boss-intro/BossSoulEater-vfx.mp4)는 왼쪽이 수정 전, 오른쪽이 수정 후다. 왼손의 접촉점을 검 축에 투영해 반짝임을 붙였다. 소울이터는 머리 본에서 입 안 발광점을 추적한다. 기존 영상의 32개 표본에서 측정한 발광 중심과 보정한 파동 중심의 평균 거리는 640×360 기준 약 1.6픽셀이다.

### 흑기사: 도약 → 칼 갈기 → 내려찍기

| 연출 시작 후 | 장면 | 수치 원본 |
|---|---|---|
| 0~2.6초 | 12m 뒤에서 웅크렸다가 도약해 정점에서 머문 뒤 급히 떨어진다. 1.76초에 낮은 자세로 착지하며 칼끝으로 바닥을 짚는다. 돌조각과 흔들림이 따른다. | 프로필 `intro.leap` |
| 2.6~4.95초 | 칼날을 왼손으로 천천히 한 번 훑는다. 접점에서 불꽃과 긴 쇳소리가 이어진다. | `clipCurve`, `effects` |
| 4.95~9.0초 | 칼을 크게 돌려 한 발 내디디며 6.32초에 바닥을 찍는다. 칼끝이 박힌 채 버티는 동안 충격파 고리와 균열이 퍼지고, 이후 일어선다. | `finaleCurve`, `strikeDepth`, `effects` |
| 9.0~11.7초 | 이름을 띄우고 대기 자세를 유지한 뒤 암전한다. | `holdSeconds`, `returnSeconds` |

- [도약 경로](../../Assets/02.Scripts/GameActor/Object/Monster/MonsterIntroLeapPath.cs)는 시작할 때 뒤쪽 벽과 천장을 검사해 출발 거리와 정점을 줄인다. F07에서는 12m와 3.6m가 그대로 확보됐다.
- [효과](../../Assets/02.Scripts/GameActor/Object/Monster/MonsterIntroEffects.cs)는 게임 시간이 거의 멈춘 동안에도 연출 시계로 입자·충격파·효과음을 진행한다. 화면 흔들림은 설정의 배율을 따른다. 전투 판정은 만들지 않는다.
- 도약 클립은 몸을 깊게 숙여 투구가 가려지므로 목과 머리를 최대 55도 들어 올린다. 발·발가락·무릎 중 가장 낮은 곳을 바닥에 붙인다.
- 사용자 의견(무게감 부족, 칼 갈기는 느리게 한 번, 칼이 바닥에 닿지 않음)을 반영한 두 번째 판이다. F07 프리뷰 352프레임을 디코딩했다. 착지 때 칼끝은 바닥 아래 0.06m, 내려찍기 때는 0.14m이며 약 1.2초 동안 박혀 있다. 내려찍는 동안 골반은 0.98m에서 0.69m로 내려간다. 칼 갈기까지는 두 발이 고정되고 내려찍기부터는 클립의 발놀림을 쓴다. [내려찍기 순간](evidence/boss-intro/BossDarkKnight-impact.png)
- 두 번째 판은 프리뷰만 확인했다. 격리 Play는 미수행이며, 아래 세 항목의 Play 결과는 첫 판 기준이다.
- 격리 Play의 F07 자연 인지에서 카메라가 보스 뒤에 서는 기존 결함을 확인하고 고쳤다. 준비 과정의 자세 표본이 배치 회전을 0도로 덮은 뒤 방향을 읽던 것이 원인이다. 수정 후 기준 방향과 보스 방향이 모두 180도였고, 연출 중 이동은 0.000m, 종료 후 시간 배율·입력 억제는 원래대로 돌아왔으며 남은 효과는 없었다.
- 망토는 게임 시간으로만 움직이는 Unity Cloth라 연출 중에 얼어붙어 투구를 덮었다. 연출 동안 끄고 끝나면 다시 켠다. 수정 후 격리 Play에서 착지·칼 갈기·이름 장면의 투구가 가려지지 않았고, 종료 뒤 Cloth 두 개가 다시 켜졌다.
- 첫 판을 실시간으로 재생해 10.90초가 걸렸다. 착지음은 1.49초, 내려찍기 충격음은 5.44초에 시작했다. 캡처 직후를 뺀 최대 프레임 간격은 도약 전 0.26초였다. 순간이동으로 접근했으므로 진행 검증 근거는 아니다.
- 도약이 없는 나머지 5종은 길이·재생 시각·마지막 카메라 위치가 이전 계산식과 같다.

[여섯 보스의 대기 전환 영상](evidence/boss-intro/Idle.mp4)은 동작이 끝나기 0.75초 전부터 암전까지 나란히 보여준다. 흑기사는 0.48초, 그리핀은 0.50초, 드라이어드는 0.62초, 우서퍼와 테러브링어는 0.65초, 소울이터는 0.72초에 걸쳐 각자의 지상 대기 클립으로 전환한다. 대기 클립은 비배율 시간으로 재생되며 암전 중에도 이어진다.

## Unity 연출 프리뷰

카메라와 애니메이션은 공통 비배율 시간에서 평가한다. 표의 비율은 영상의 재생 시간 기준이다.

| 프로필 | 길이 | 10% | 37% | 68% | 82% |
|---|---|---|---|---|---|
| [F07 흑기사](../../Assets/10.Datas/Actor/Boss/DarkKnight/MonsterProfile_BossDarkKnight.asset) | 11.72초 | ![10%](evidence/boss-intro/BossDarkKnight-shot0.png) | ![37%](evidence/boss-intro/BossDarkKnight-shot1.png) | ![68%](evidence/boss-intro/BossDarkKnight-shot2.png) | ![82%](evidence/boss-intro/BossDarkKnight-shot3.png) |
| [D05 그리핀](../../Assets/10.Datas/Actor/Boss/Griffin/MonsterProfile_GriffinBoss.asset) | 6.27초 | ![10%](evidence/boss-intro/GriffinBoss-shot0.png) | ![37%](evidence/boss-intro/GriffinBoss-shot1.png) | ![68%](evidence/boss-intro/GriffinBoss-shot2.png) | ![82%](evidence/boss-intro/GriffinBoss-shot3.png) |
| [W08 드라이어드](../../Assets/10.Datas/Actor/Boss/Dryad/MonsterProfile_BossDryad.asset) | 7.62초 | ![10%](evidence/boss-intro/BossDryad-shot0.png) | ![37%](evidence/boss-intro/BossDryad-shot1.png) | ![68%](evidence/boss-intro/BossDryad-shot2.png) | ![82%](evidence/boss-intro/BossDryad-shot3.png) |
| [N05 소울이터](../../Assets/10.Datas/Actor/Boss/SoulEater/MonsterProfile_BossSoulEater.asset) | 7.02초 | ![10%](evidence/boss-intro/BossSoulEater-shot0.png) | ![37%](evidence/boss-intro/BossSoulEater-shot1.png) | ![68%](evidence/boss-intro/BossSoulEater-shot2.png) | ![82%](evidence/boss-intro/BossSoulEater-shot3.png) |
| [우서퍼](../../Assets/10.Datas/Actor/Boss/Usurper/MonsterProfile_BossUsurper.asset) | 7.47초 | ![10%](evidence/boss-intro/BossUsurper-shot0.png) | ![37%](evidence/boss-intro/BossUsurper-shot1.png) | ![68%](evidence/boss-intro/BossUsurper-shot2.png) | ![82%](evidence/boss-intro/BossUsurper-shot3.png) |
| [테러브링어](../../Assets/10.Datas/Actor/Boss/TerrorBringer/MonsterProfile_BossTerrorBringer.asset) | 6.62초 | ![10%](evidence/boss-intro/BossTerrorBringer-shot0.png) | ![37%](evidence/boss-intro/BossTerrorBringer-shot1.png) | ![68%](evidence/boss-intro/BossTerrorBringer-shot2.png) | ![82%](evidence/boss-intro/BossTerrorBringer-shot3.png) |

## 동작과 검증 범위

- 흑기사는 칼을 가는 동안 골반과 다리를 고정하고, 내려찍기에서는 클립의 하체를 바닥에 맞춰 쓴다. 도약 추가 전 격리 Play에서 낮은 쪽 발의 최대 간격은 0.67cm였다.

- [첫 타깃 획득](../../Assets/02.Scripts/GameActor/Object/Monster/MonsterActor.cs) 때 적대 보스의 [연출](../../Assets/02.Scripts/GameActor/Object/Monster/MonsterIntroPlayer.cs)을 개체당 한 번 시작한다. 스폰만으로 재생하지 않는다. 재생 시점의 방향 기준이며 별도 소환에도 같은 프로필이 적용된다. 메뉴·입력 억제 상태에서는 시작하지 않는다.
- 전투 입력 억제와 게임 시간 서비스 최저 배율 0.001을 요청한다. 전투 이벤트를 발화하지 않고 애니메이션 자세만 평가한다. 메뉴 진입·사망·비활성화 시 중단한다.
- [이름 패널](../../Assets/04.Images/UI/BossIntroPanel.png)은 [기존 먹선](../../Assets/04.Images/UI/Img_HudInkStrip.png)과 [전투 HUD](combat-input-hud.md)를 참조해 ImageGen으로 제작했다. [UIBossIntro](../../Assets/02.Scripts/UI/HUD/UIBossIntro.cs)는 액터 정의의 한국어 표시 이름과 기존 NotoSansKR-Bold를 사용한다. 최종 구도에 도달하기 0.36초 전부터 이름이 나타난다. 6종 모두 카메라와 이름 위치를 2초(60fps에서 120프레임) 유지하면서 대기 모션을 재생하고 0.36초 동안 어두워진 뒤 게임 카메라에서 0.36초 동안 밝아진다. 프리뷰는 전투 카메라로 복귀하기 직전까지다.
- 흑기사는 칼을 가는 동안 척추와 목에 기준 자세를 86% 섞는다. [양손 확대](evidence/boss-intro/BossDarkKnight-grip.png)는 도약 추가 전 자료다. 내려찍기는 SwingAndSlam 루트 모션의 45~93%를 쓰고 손목을 돌려 검 끝을 바닥에 맞춘다.
- W08은 나무에서 약 6m 떨어진 새 위치에서 개화 후 전신을 다시 잡는다. 테러브링어는 날개를 모아 몸을 가렸다가 펼치는 Defend를 쓴다. 소울이터는 입안까지 접근했다가 포효가 끝나며 뒤로 빠진다.
- [화면 효과](../../Assets/03.Prefabs/UI/HUD/BossIntro.shader)는 흑기사의 검 소켓을 잇는 빛, 우서퍼 착지 지점의 먼지와 충격파, 소울이터 포효 중심의 굴절 파동을 처리한다. 불투명 텍스처가 없는 렌더 설정에서는 파동 색만 표시한다. 흑기사만 전용 효과음을 쓴다.
- Data·Actor·UI 모듈의 Editor용 컴파일 확인. Player·Addressables 빌드 미수행.
- 프리뷰 MP4 6편을 FFmpeg로 끝까지 디코딩해 프레임 수를 대조했고 각 영상의 대표 구도를 확인했다. 촬영 중 `Terrain_1_4의 나무 원본이 ID 표와 다릅니다` 예외가 기록됐다. W08은 Terrain_2_5에 있으며 연출과의 관련성은 확인되지 않았다.

## 사용자 테스트 대기

Unity Boot에서 별도 테스트 저장으로 RiverBasin4km에 진입한다. 키보드 또는 패드로 각 배치에 접근한다.

1. F07·D05·W08·N05 각각에서 최초 인지 시 위 동작과 구도가 나오는지, 보스가 가려지거나 피해가 먼저 들어오지 않는지 확인한다. 우서퍼와 테러브링어는 별도로 소환한다. 흑기사의 도약 거리감·착지 무게감·칼 가는 소리와 불꽃의 일치·충격파 크기와 흔들림·12초 길이·전투 복귀 시 위치, 드라이어드의 꽃잎과 나무 사이 간격을 확인한다.
2. 복귀 직후 이동·회피·시점 회전을 확인한다. 같은 개체가 추적을 포기한 뒤 재접근해 반복 재생 여부를 확인한다.
3. 다른 개체의 연출 중 메뉴를 열고 닫는다. 시간 배율·입력·카메라가 정상으로 돌아오는지 확인한다. Console 오류는 별도 기록한다.

회신 형식은 배치와 단계 / 통과·실패·미수행 / 입력 장치와 실제 결과 / 영상 또는 로그다.
