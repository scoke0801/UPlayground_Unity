# 경비대 감옥

[월드와 아트](../wiki/world-art.md) · [건물 제작 지침](../../Assets/docs/guide/WORLD_OBJECT_PRODUCTION_GUIDE.md)

독립형 감방 한 칸이다. [PF_WatchPrison](../../Assets/03.Prefabs/Environment/Dungeon/PF_WatchPrison.prefab)을 1배 크기로 놓고 NPC의 발 위치를 자식 `PrisonerAnchor`에 맞춘다. 정문은 로컬 +Z를 향한다. 바닥은 원점보다 0.12m 높다. 실내 벽 사이 유효 폭은 약 4.36m, 깊이는 약 3.3m이고 침대와 식탁이 양옆을 차지한다. 기본 철문은 닫혀 있다. 모델의 `Gate`를 로컬 Y축 +90°로 돌리면 경첩을 중심으로 바깥으로 열린다. 열쇠 상호작용과 NPC는 배치하는 씬에서 연결한다.

## 제작 원본

Astra 아티스트가 Blender MCP로 석재 줄눈, 박공 목구조, 슬레이트 지붕, 철문 경첩과 잠금쇠, 침구·식기·양동이·등롱을 제작했다. 메시 5개에 삼각형 24,784개다. 석회암, 가로결 참나무, 산화된 단조 철, 황마 직물을 정면 무광 조명으로 2×2 사분면에 배치한 알베도를 내장 ImageGen으로 생성했다. [Blender 원본](../../ArtSource/WatchPrison/WatchPrison.blend) · [제작 스크립트](../../ArtSource/WatchPrison/build.py) · [Unity FBX](../../Assets/08.Models/Environment/WatchPrison/WatchPrison.fbx) · [텍스처 아틀라스](../../Assets/08.Models/Environment/WatchPrison/PrisonSurfaces.png)

[Blender 외관](../../ArtSource/WatchPrison/BlenderExterior.png) · [Blender 실내](../../ArtSource/WatchPrison/BlenderInterior.png)

## Unity 검증

저장한 프리팹을 격리된 미리보기 씬에 로드했다. 렌더러 5개의 재질이 유효했고, 정면에서 철창 사이로 릴리 모델의 얼굴이 보이는 것을 확인했다. 릴리는 촬영에만 사용했다. [외관](evidence/watch-prison/UnityExterior.png) · [감방 내부](evidence/watch-prison/UnityInterior.png) · [철창 너머 NPC](evidence/watch-prison/UnityPrisoner.png)

프로젝트 NPC의 지름 1m, 높이 2m 캡슐로 출입구를 검사했다. 닫힌 문에서 중앙 경로 31개 표본 중 12개가 철문과 겹쳤다. 문을 연 뒤 중앙과 좌우 0.12m를 따라 검사한 93개 표본은 모두 통과했다. 수감자 위치에서 실내 안쪽까지 13개 표본도 충돌이 없었다. 문 밖 눈높이에서 수감자 위치까지의 시선은 철창 사이를 통과했다.

월드 배치 후 실제 NPC 이동·NavMesh, 지붕의 카메라 가림 규칙과 TPS 조작, 주야간 미술 품질은 사용자 테스트 대기다.
