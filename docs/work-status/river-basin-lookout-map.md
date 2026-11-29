# RiverBasin4km 전망실 지도대

[지도 탐험 안개 설계](../../Assets/docs/design/ui-player/MAP_EXPLORATION_FOG_DESIGN.md) · [월드와 아트 위키](../wiki/world-art.md) · [플레이어와 화면 위키](../wiki/player-ui.md)

## 2026-11-28 제작 및 연결

- Astra와 Blender MCP로 지도대를 재제작했다. 기존 1.64 × 0.98m 바닥 면적과 위치에 다듬은 목재 몰딩, 황동 장석, 비취 표식과 방위반을 배치했다. River Basin 원본 높이와 수계로 부조와 12m 등고선을 만들고, 내장 ImageGen의 종이결을 합성했다. [Blender 원본 및 생성 원화](../../Tools/RiverBasinWorld/Source/LookoutMapTable) · [Blender 화면](../../Tools/RiverBasinWorld/Source/LookoutMapTable/BlenderPreview.png) · [Unity 에셋과 메타 파일](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/CentralKeep/UpperRooms/LookoutMapTable)
- 프리뷰 씬의 기존 지도대 오브젝트에 실측 외형을 연결했다. 가져온 방향을 Y축으로 180° 돌려 동쪽과 북쪽을 월드 +X와 +Z에 맞췄다. 기존 물리 충돌 상자에 별도 조사 트리거를 겹쳐 붙였다. [씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [같은 구도 전](river-basin-lookout-map-evidence/before-0.jpg) · [같은 구도 후](river-basin-lookout-map-evidence/after-0.jpg) · [반대쪽 구도](river-basin-lookout-map-evidence/after-1.jpg)
- 조사 입력은 탐험 매니저의 기존 전체 지도 밝히기를 실행하고 즉시 알림을 표시한다. 재조사는 이미 옮긴 지형이라고 표시한다. [조사 컴포넌트](../../Assets/02.Scripts/Manager/World/MapTableInteractable.cs) · [탐험 매니저](../../Assets/02.Scripts/Manager/World/MapExplorationManager.cs)

## 검증

- Blender에서 16,548 삼각형, 면적이 0인 면 0개, 재질 슬롯 5개, 바닥 중앙 피벗을 확인했다. Unity에서 메시 외곽 1.640 × 1.076 × 0.980m, 재질 참조 5개, 기존 충돌 범위 및 지도의 방위를 확인했다.
- Unity 정상 컴파일과 기존 탐험 안개 EditMode 테스트 13건이 통과했다.
- Editor Play Mode에서 전망실 근처에 플레이어를 배치한 뒤 기존 근접 탐색이 지도대를 선택하는 것을 확인했다. 실제 조사 핸들러를 호출하자 공개 영역이 225칸에서 148,996칸으로 늘어 촬영 범위 전체를 채웠다. 지도 마스크 중앙 알파는 0에서 255로 바뀌었다. 두 번 조사한 뒤 기존 저장 데이터를 메모리에서 JSON으로 내보내고 다시 읽었을 때 `world:RiverBasin4km`의 148,996칸이 모두 유지됐다. [조사 후 전체 지도 화면](river-basin-lookout-map-evidence/unlocked-map.png)
- Play Mode 콘솔에 기존 검증에서 보고된 `Terrain_0_3` 나무 원본 ID 불일치 1건이 다시 나타났다. 조사 경로에서 추가 오류는 없었다. 물리 입력과 실제 슬롯 저장·불러오기는 사용자 테스트 대기다.

## 사용자 테스트 대기

`RB-MAP-TABLE-01` RiverBasin4km 새 게임 또는 별도 슬롯에서 중앙 성채 최상층 전망실로 올라간다. 먼저 전체 지도에서 안개를 확인한다. 지도대 앞에서 평소 키보드나 게임패드 조사 입력을 누른 뒤 알림과 전체 지도를 확인한다. 화면 가장자리까지 밝아지고, 저장 후 타이틀에서 다시 불러와도 밝기가 유지되어야 한다. 다시 조사하면 이미 옮긴 지형이라는 알림이 떠야 한다. 평소 카메라 거리에서 지형·수계와 조사 표식도 확인한다.

## ImageGen 원문

> Game environment prop texture, a full-bleed flat orthographic 3:2 rectangular antique hand-painted topographic map on lightly aged warm parchment, for a stylized high quality East Asian fantasy cartographer's table. Clearly legible cream snowy mountains along upper right, olive and sage forests, deeply muted blue winding river from upper left to lower right, ochre lowlands, subtle engraved contour lines and small ink trails. Painterly hand-drawn ink and watercolor, nuanced paper fibers, restrained color, low contrast aging. Geographic land fills every pixel including the corners. No text, no pseudo lettering, no frame, no margin, no furniture or objects, no hard cast shadows, no folds, no lens or perspective. This is directly the flat diffuse texture for the rectangular table map surface, viewed from directly overhead.
