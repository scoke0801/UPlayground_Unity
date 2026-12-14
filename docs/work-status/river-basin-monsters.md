# RiverBasin4km 필드 몬스터 배치

[HTML 배치 명세](../../Assets/docs/design/content/RIVER_BASIN_MONSTER_PLACEMENT.html) · [월드 위키](../wiki/world-art.md) · [전역 배치 상태](river-basin-content-placement.md)

## 2026-12-13 배치와 검증

기존 26개체 유지, 47곳 92개체 추가. [본편 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에는 로더 3개만 추가했다. 이전 사용자 변경을 보존하고 씬 저장 과정에서 따라온 조명 컴포넌트·무관한 기본 필드 재직렬화는 제외했다.

- [일반 77](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_FieldEncounters.asset) · [보스 5](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_FieldBosses.asset) · [실내 10](../../Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_Interiors.asset). cellId를 HTML의 조우 번호로 쓴다. 미궁탑의 [옥상 전용 조우](river-basin-labyrinth-tower.md)와 별개로 E05에 숲의 수호자를 넣고 섬 처치 플래그를 따로 뒀다. 신규 보상 저작은 포함하지 않았다.
- [배치 데이터](../../Assets/02.Scripts/Data/World/WorldPlacementDataSO.cs)와 [근접 로더](../../Assets/02.Scripts/Manager/World/RuntimePlacementLoader.Proximity.cs)는 기존 X/Z 영역 검사 뒤 개체별 반경과 높이 차를 확인한다. 0은 기존 동작이다. [생성](../../Assets/02.Scripts/Manager/World/RuntimePlacementLoader.cs) 시 재생성 등록 전에 배치 레벨을 적용한다. 기존 성장식과 보상은 유지한다. 같은 높이의 벽을 구분하지 않는다.
- 지상은 TerrainCollider, 갱도는 Dng_Floor 계열, 설산 본성 전실과 홀은 SnowboundCrownKeep_Collision 기준이다. 주변 8점과 중심 높이 편차 19cm 이하, 높은 지점에서 6cm 여유, 충돌체 하단이 낮은 경우 그만큼 더 올렸다. 거미 여왕은 좁은 묘실 앞에서 서쪽 넓은 접속부로 옮겼다. 섬·설산은 평탄한 지형을 우선해 초안 기준점에서 이동했다.

## 확인 근거

- Codex가 Unity 편집 모드에서 실제 ActorDatabase의 39종 프리팹과 MonsterActor를 조회했다. 신규 92개체의 저장 원점과 회전으로 캡슐 겹침 0건, 개체별 중심과 둘레 16점의 지지면 누락·매몰 0건. 생성 직전 충돌체 하단과 표본 바닥 차이는 5.4~28.7cm였다. 수면 메시 후보 51개와 원점 수직선 대조에서 침수 0건이다. 이 수치는 애니메이션 발끝과 착지 후 접지를 보증하지 않는다.
- 신규 92개체 위치에서 활성 조건 92건 참, 수평 101m 밖 0건, 갱도 8m 위 0건. 전체 118개체의 유효 GUID 중복과 영역 누락 0건. Node로 씬의 SO 연결 6개, HTML과 SO의 액터·좌표·레벨, 필터와 링크를 확인했다. 편집기에서 메시의 서브메시 수보다 재질이 많다는 오류가 관측됐으나 대상과 원인 미확인.

## 격리 플레이와 남은 확인

첫 실행은 타이틀 컴파일 대기로 중단했다. 두 번째 실행(20261213_205850_516)은 새 게임으로 진입해 로더 세 개 준비와 시작 지점 신규 실체 0개를 확인했다. 테스트 캐릭터를 PlaceAtPose로 이동하고 안내 팝업은 가상 패드로 닫았다. 자연 진행 근거로 쓰지 않는다. 두 실행 모두 STOPPED를 확인했다.

- 지표 (3208, 93.87, 2204)에서 실내 생성 0, 묘실 접근 후 검은 골렘 Lv.16 생성. 서부 숲 인간형 2명, 설산 전실 리치와 홀 보스, 섬 수호자, 드라이어드, 서쪽 갱도 거미 여왕도 실제 스폰을 확인했다. 위 표본의 착지 후 캡슐 하단은 중심 지면보다 약 1~2.4cm 높았다.
- 홀에서 야외 F05 일부가 먼저 생성돼 F05 높이 차를 18m, 채석장 Q03·04를 10m로 제한했다. [격리 재검증 47곳](river-basin-encounter-test.md)에서 다른 층 조기 생성은 재현되지 않았다. 신규 92개체 수·레벨·접지 표본과 5곳 재접근, A02 재생성 및 E05 플레이어 마무리 후 영구 처치를 확인했다. 마을로 복귀해도 92개체가 유지돼 장시간 순회 성능 검증이 남았다.
- 별도 오류 1건은 Terrain_1_4의 나무 원본과 ID 표 불일치다. 이번 범위에서 식생은 변경하지 않았다.
- 사용자 테스트 대기. 전체 47곳의 모델 발끝·경사 이동·추격, 접근 중 출현 가독성, 탑·섬 순서별 처치와 저장 복원, 난이도와 재도전 동선을 확인한다. Player·Addressables 빌드는 미수행이다.
