# 그리핀 보스전 작업 상태

## 현재 상태

중앙축을 따라 세로로 끊겨 보이던 몸통의 난류를 양쪽에서 이어 그리도록 공유 셰이더를 수정했다. [수정 후 두 버전](evidence/griffin-boss/tornado-axis-softened.jpg)을 기존 비교와 같은 카메라·입자 시드·재생 시점(0.86초)으로 렌더링해 중앙을 확인했다.

그리핀 날갯짓에 일반 바람을 연결했다. [바람 재질](../../Assets/03.Prefabs/Effects/Griffin/Griffin_GustWind.mat)은 청회색 음영·옅은 회백색 중심·흰 가장자리를 쓰고 중심 불투명도에 0.62를 곱한다. 소형·대형과 준비 시퀀스는 기존 모래 프리팹의 변형으로 제작했다. 바람 버전은 발치 기류를 밝게 바꾸고 흙조각을 끈다. 모션에서 소형 두 번, 대형 직접 참조와 준비 시퀀스 참조가 모두 새 에셋을 가리키는지 검사했다. 소형 3초·대형 약 3.66초를 공유한다.

## 지속 시간 조정

[두 버전의 Unity 프리뷰](evidence/griffin-boss/tornado-wind-comparison.jpg)는 같은 카메라와 입자 시드로 대형 회오리 발생 후 0.86초를 촬영했다. 왼쪽은 모래, 오른쪽은 일반 바람이다.

회오리 몸통과 바람결의 지속 시간을 소형 1.15초 → 3초, 대형 약 1.4초 → 3.66초로 늘렸다. 처음 약 0.6초에 자란 뒤 최대 크기를 수명의 80%까지 유지하고 마지막 20%에 흐려진다. 발치 먼지와 흙조각도 유지 구간에 계속 방출한다. 소형 회수는 3.25초, 대형 회수는 4초다. 저장 파일에서 두 입자층의 수명·크기 곡선과 회수 여유를 검사했다. 다른 격리 Play가 진행 중이고 Editor가 이전 임포트 값을 사용하고 있어 연장본의 인게임 확인은 대기다.

## 지속 시간 조정 전 외형

[모래 회오리 인게임 영상](evidence/griffin-boss/tornado-sand-gameplay.mp4) · [2.4초 정점 화면](evidence/griffin-boss/tornado-sand-impact.jpg). 사용자 참고 화면에 맞춰 안쪽까지 흙빛 먼지가 차는 기둥, 층마다 길이와 폭이 다른 바람 자국, 발치에서 감겨 오르는 흙조각을 적용했다. 첫 촬영에서 꼭대기 바람 자국이 몸통과 떨어져 보여 반경과 높이를 줄인 뒤 다시 촬영했다. RiverBasin4km 격리 Play에서 날갯짓을 수동 발동했다. 최종 MP4는 1280×720·30fps·154프레임을 디코딩했다. 실제 피격과 AI 자연 발동, 참고 화면 대비 미술 품질은 사용자 테스트 대기다.

## 이전 난류 재질

[재작업 후 RiverBasin4km 인게임 영상](evidence/griffin-boss/tornado-storm-gameplay.mp4). 기존 흰 리본 여섯 줄을 굽은 깔때기 안층과 바깥층으로 교체했다. 프로젝트에 포함된 Anime VFX URP의 난류 텍스처를 높이별로 비틀어 흘리고, 아래에서 먼지가 회전하며 올라오도록 했다. 대형 바닥의 흰 소용돌이는 폭과 밝기를 줄였다. 격리 Play에서 날갯짓 모션을 수동 발동해 소형 → 대형 → 소형을 촬영했다. 1280×720, 30fps, 154프레임을 디코딩하고 준비·정점·소멸 장면을 확인했다. 미술 품질은 사용자 확인 대기다.

## 배치와 리본 형태의 이전 검증

체력 70% 돌풍에 소형(0.32초) → 대형 한 개(1.23초) → 소형(1.94초)을 연결했다. 대형은 준비 시작 시 플레이어 주변 1.2~3m에서 고른 지면에 예고와 접촉 중심을 함께 고정하고, 소형은 각 발화 순간 3.5~5.5m에서 새 위치를 뽑는다. 소형은 시각 연출이다. 대형의 지면 후보를 확보하지 못하면 기존 시전자 위치 예고를 사용한다.

[Unity 회오리 프리뷰 세 장면](evidence/griffin-boss/tornado-sequence.png)은 같은 카메라에서 위치를 고정해 0.78초, 1.69초, 2.49초의 프리팹을 재생한 결과다. 프로젝트에서 제작한 나선 메시와 URP 파티클 재질을 쓰며 대형에는 기존 지면 바람을 함께 표시한다. Unity에서 저장된 모션 이벤트 5개와 예고 참조를 다시 읽었다. 소형·대형 모두 4초에 잔류 입자 0개였고 다시 재생하면 입자가 나왔다.

[그리핀 돌풍 인게임 영상 · 4.8초](evidence/griffin-boss/tornado-gameplay.mp4). RiverBasin4km 격리 Play에서 실제 날갯짓 MotionSet을 수동 발동하고 가상 게임패드로 라온을 오른쪽으로 2.88m 이동시켰다. 촬영용 고정 카메라에서 예고와 첫 소형, 날개 하강과 대형, 마지막 소형을 담았다. 대형의 중심은 68·94프레임에 같은 위치였고 마지막 소형은 이동한 라온으로부터 4.62m에 생성됐다. MP4 960×540, 30fps, 144프레임 디코딩을 확인했다. 체력 70%에서 AI가 직접 발동하는지와 중심 접촉 피해·회피는 **사용자 테스트 대기**다.

## 기존 날갯짓과 지면 예고 검증

[그리핀·드라이어드 원형 AOE 인게임 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Dryad_RedGauge.mp4). 그리핀 돌풍은 준비 시작 때 고정한 반경 7m의 외곽선 안에서 시작부터 바람 텍스처가 반경별로 다른 속도로 흐른다. 빨간 게이지만 중심에서 외곽까지 차오른다. 완충을 유지하다가 날개 하강 때 같은 인스턴스에서 바람기둥이 나온다. 2m 접촉 판정도 예고의 중심 좌표를 참조한다. RiverBasin4km 게임 카메라에서 그리핀 모션을 직접 재생했고 드라이어드는 예고 프리팹의 진행률을 구동했다. 실제 피격과 AI 자연 발동은 사용자 테스트 대기다.

[돌풍 날갯짓 모션](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Griffin/Griffin_GustWingbeat.asset)에 [깃털 표면 재질](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Griffin/Griffin_GustSurface.mat)을 연결했다. 1.1초 예고 동안 가장자리에 진홍빛이 들고 바람결이 위로 흐르다가 완충 직전에 밝은 주홍빛으로 변한다. 완충 때 추가 재질을 제거하며 모션 1.23초에 바람기둥과 2m 접촉 판정이 열린다. [이전 날갯짓 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Gust_Wingbeat.mp4)은 기존 붉은 발광과 하강 타이밍 기록이다.

[돌풍 날갯짓 번개 영상](evidence/griffin-boss/gust-lightning-wingbeat.mp4)은 그리핀 체형에 맞춰 간격 1.25m, 표면 이격 0.18m로 조정한 붉은 번개를 보여준다. Unity 프리뷰에서 실제 클립과 모션에 연결된 재질로 촬영했다. 30fps에서 준비 33프레임 동안 네 렌더러에 번개가 연결됐고 종료 후 모두 원래 한 슬롯으로 돌아왔다.

[돌풍 재질 영상](evidence/griffin-boss/gust-surface-motion.mp4)은 Unity 프리뷰에서 정예 프리팹에 날갯짓 클립과 모션 데이터의 속도를 적용해 30fps로 촬영했다. [Unity 재질 프리뷰](evidence/griffin-boss/gust-surface-preview.png)는 정예 Dark 프리팹의 Attack_2 자세를 고정하고 원본·55%·96%를 같은 조명에서 촬영했다. Unity에서 모션의 재질 의존성, 단일 서브메시 네 개, 셰이더 지원을 확인했다. 액터 C# 컴파일은 오류 0건이다.

**사용자 테스트 대기.** RiverBasin4km에서 정예 그리핀 체력을 70% 이하로 낮추고 돌풍을 유도한다. G1은 평소 교전 거리에서 깃털 무늬와 날개 상승을 읽을 수 있는지, G2는 주홍빛이 걷힌 다음 날개 하강과 바람기둥이 이어지는지, G3은 준비 중 피격·중단과 재발동 뒤 몸에 잔광이 남는지 확인한다. 실패 시 항목과 짧은 영상, Console 오류를 함께 기록한다.

## 이전 검증

[보스전 설계](../../Assets/docs/design/combat/monster/GRIFFIN_BOSS_DESIGN.md)

- 리링크 6장 공략을 조사해 체력 70% 돌풍, 35% 연속 돌진과 착지 후 반격 창을 초안으로 작성했다. 영상 링크는 참고 구간을 색인하며 동작 분석은 공개 공략에 근거한다.
- 기존 Griffin AbilitySet과 MotionSet에서 공용 기본 공격과 비행·착지 매핑을 확인했다. 360도 회전 클립의 FBX 왕복 검사는 [회전 모션 상태](griffin-spin.md)에 기록되어 있다.
- [Blender 전투 프리뷰](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Boss_Fight_Preview.mp4)는 지상 교전, 돌풍 범위와 이탈, 3연속 돌진과 착지 후 반격을 약 20초에 담았다. 파란색 캐릭터는 플레이어의 대응 동선을 보여준다.
- VFX 조사에서 `Yura_Tornado`는 바닥 먼지가 바깥쪽으로 이동했고, 구매 에셋 `vfx_Tornado_01`과 `Smoke vortex`는 흡인용 방사 속도 설정이 없었다. 세 후보의 ParticleSystem을 Unity MCP에서 로드해 확인했다.
- [Griffin_GustPull](../../Assets/03.Prefabs/Effects/Griffin/Griffin_GustPull.prefab)은 바닥 흡인과 안쪽 먼지 층을 추가한 독립 프리팹이다. 기존 프로젝트에서 사용 중인 Cartoon FX Remaster 재질을 참조한다. 초안의 바깥 방출 반경은 7m이며, 1.6초 방출과 0.8초 입자 수명을 사용한다. 이 값은 시각 연출용이다.
- Unity Edit Mode에서 재로드와 재생을 확인했다. 0.42초 동안 확인한 입자는 바닥 층 평균 2.56m, 안쪽 층 평균 1.18m 중심으로 이동했다. 종료 후 양쪽 모두 0개, 재생 후 다시 방출되었다. 프리뷰 카메라 정지 화면은 바람이 희미하게 보여 실제 TPS 가독성 확인이 필요하다.
- [Unity 돌풍 테스트 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_GustPull_Unity_Test.mp4)은 별도 Edit Mode 촬영 환경에서 Brown 그리핀 프리팹, 360도 회전 클립, 돌풍 프리팹을 수동 재생해 만들었다. 1280×720, 24fps, 132프레임을 확인했다. 지면 가까이에서 안쪽으로 흐르는 바람과 소멸 단계가 보이며, 실제 맵의 조명과 카메라에서의 가독성은 플레이 검증 대기다.
- 보스 체력 트리거, 돌풍 외력·타격, VFX 호출, 돌진과 착지 회복 창의 Unity 연결 및 플레이 검증은 대기 중이다.
- [직선 돌진 예고](../../Assets/03.Prefabs/Effects/Griffin/Griffin_ChargeTelegraph.prefab)와 [원형 돌풍 예고](../../Assets/03.Prefabs/Effects/Griffin/Griffin_GustTelegraph.prefab)는 드라이어드의 지면 투영과 진행 표시를 재사용한다. ImageGen으로 제작한 직선 바람결과 흡인 나선을 각각 적용했다. 돌진 예고의 중심은 경로 중점이며 기본 크기는 폭 2m, 길이 12m다. 돌풍 예고는 반경 1m 기준이며, 기존 흡인 프리팹에는 2.38초 동안 회전하며 작아지는 바람층을 추가했다.
- [바람 AOE 인게임 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_WindAOE_PlayMode.mp4)은 RiverBasin4km 격리 Play에서 두 예고와 돌풍 본체를 차례로 직접 호출한 6초 영상이다. 실제 보스 AI 발동·타격 범위와의 일치는 검증 대기다.
- 가독성 수정 후 돌진 예고에는 폭을 나타내는 두꺼운 경계와 전방 꺾쇠를 넣고 진행 표시의 시작점을 출발선으로 옮겼다. 돌풍에는 7m 흡인 범위 안쪽에 2m 접촉 중심을 별도로 표시하고, 발동 때 해당 위치에 높이 약 2.85m의 바람기둥을 세웠다. 프로젝트의 Yura 바람 리본 메시·재질을 재사용했다.
- [수정 후 패턴 시연](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_BossPattern_Readability.mp4)은 RiverBasin4km 게임 카메라에서 그리핀 프리팹과 클립을 수동 재생한 영상이다. 돌풍 예고·발동·착지와 세 회차의 개별 경로 예고·통과를 이어 보도록 구성했다. 자연 발동, 피해 판정, 첫 대면 플레이어의 회피 성공률은 검증 대기다.
- [돌풍 예고·발동 인게임 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Gust_AutoSequence.mp4)에서 [돌풍 시퀀스](../../Assets/03.Prefabs/Effects/Griffin/Griffin_GustSequence.prefab)를 두 번 재생했다. 1.1초간 바람 문양이 209도 회전하고 밝은 원이 7m 경계까지 차오른다. 30fps 촬영에서 두 번 모두 100% 표시 다음 프레임에 바람기둥이 시작됐다. 시퀀스 시작은 수동이며 체력 발동·흡인·피해 판정 연결은 대기 중이다.
