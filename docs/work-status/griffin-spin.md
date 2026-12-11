# Griffin 날개 회전 공격

[Blender 원본](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Attack_Spin360.blend) · [Unity용 FBX](../../Assets/07.Animations/Griffin/Griffin_Attack_Spin360.fbx)

30fps 기준 1~49프레임이다. 지상 대기에서 몸을 낮추고 짧게 뛰어 양 날개를 펼친다. 12~35프레임(0.37~1.13초)에 한 바퀴 돌고 착지해 대기로 돌아간다. 이 시간은 모션상의 회전 구간이다.

날개·깃·쇄골 본 20개를 준비, 전개, 활공, 회수 자세 사이에서 부드럽게 이어지도록 다시 키잉했다. Blender 로컬 회전에서 연속 두 프레임 구간의 회전 증분 차이 최댓값은 29.10도에서 4.82도로 줄었다. 이전 FBX 왕복 검사에서 확인한 한 바퀴 회전과 49프레임 구성은 유지했다.

39프레임에서 양쪽 바깥 날개 본(Wing3)에 1.57m 높이 차이가 발생해 척추와 날개의 좌우 자세를 수평으로 맞췄다. 수정 FBX를 다시 가져와 49프레임과 순회전 360도를 확인했다.

[수평 보정 후 인게임 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Spin360_Level_PlayMode.mp4)은 RiverBasin4km 격리 Play에서 Brown 그리핀에 수정 클립을 직접 재생해 촬영했다. 1280×720, 30fps, 156프레임이다. 촬영 중 좌우 Wing3의 최대 높이 차이는 0.000011m였다. AI 발동 및 판정 검증은 대기 중이다.