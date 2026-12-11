# 그리핀 보스전 작업 상태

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
