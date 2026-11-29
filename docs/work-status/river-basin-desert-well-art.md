# RiverBasin4km 바람그늘 우물 쉼터

2026-11-28 · 남쪽 사구의 우물 쉼터에 시각 에셋을 반영했다. 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다.

- 우물은 X3713, Z902에 있다. 사암을 세 단으로 엇물려 쌓고 갈대 지붕, 감개, 줄과 두레박을 만들었다. 지붕과 기둥, 우물 둘레 석재는 기존 우물 프리팹의 부재 위치를 기준으로 제작했다.
- 흙집 6채는 미장과 창호·통풍구를 보강하고 여섯 기단을 줄눈이 있는 사암 기단으로 바꿨다. 주변에 돌담 43개와 윗단 11개, 차양 2개, 나무 상자 6개와 통 3개를 갱신했다. 낙석 7곳에는 24개 LOD 렌더러를 연결했다.
- 야자 4그루는 줄기 곡선과 말린 잎자루를 조형하고 길이와 방향이 다른 작은 잎을 붙였다. 현재 배치의 로컬 Z축과 인스턴스 스케일을 따랐다. 차양 두 곳은 경사면용 메시로 기둥을 연장했다.

## 출처와 적용

- Astra로 배치와 원본 프리팹을 조사하고 Blender MCP에서 파생 모델을 제작했다. 주택·석재·차양은 짐꾼 그늘터의 모델과 미장·목재·천 알베도를 함께 사용한다. [Blender 원본](../../Tools/RiverBasinWorld/DesertWellRefinement/DesertWellRefinement.blend) · [Blender 모델 모음](river-basin-desert-well-evidence/blender-models.jpg) · [Blender 우물](river-basin-desert-well-evidence/blender-well.jpg) · [제작 스크립트](../../Tools/RiverBasinWorld/DesertWellRefinement/build_well_kit.py)
- 사암, 야자 목질, 갈대, 잎의 전용 알베도는 내장 ImageGen에서 생성해 Unity에서 1024×1024로 임포트했다. [알베도 원본](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/DesertWellRefinement/DesertWellAlbedo.png) · [기존 사막 텍스처 출처](river-basin-desert-props.md)
- 사막 탐험 거점을 재배치하면 쉼터의 렌더러 참조를 아래 스크립트로 다시 연결할 수 있다. [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [연결 스크립트](../../Tools/RiverBasinWorld/Rebuild/desert-windbreak-well-art.cs.txt)

<details>
<summary>ImageGen에 입력한 프롬프트</summary>

```text
A perfectly square flat 2 by 2 game albedo material atlas, exactly four equal square quadrants separated only by their hard content transition at the exact vertical and horizontal center lines. No borders, labels, letters, lighting gradients, shadows, objects or logos. Top left: weathered buff gray sandstone close surface, light ochre aged stone with small erosion and low contrast streaks. Top right: sun aged date-palm wood, gray brown longitudinal wood grain with slight resin, warm gray and muted ochre. Bottom left: woven pale dry straw and date-palm reed mat, fine straws running vertically, small tightly woven horizontal lashings, muted straw tan. Bottom right: green date-palm leaflet surface, fine straight parallel veins running vertically, with natural subtly desaturated olive and dusty sage variation. Each quadrant an unlit straight-on texture scan across its full tile including edges, cohesive painterly realism for a stylized third-person desert town, suitable for low specular game materials. High clean detail, true RGB color.
```

</details>

## 확인

- Unity의 동일 카메라로 세 구도를 비교했다. [조감 전](river-basin-desert-well-evidence/before-overview.jpg) · [조감 후](river-basin-desert-well-evidence/after-overview.jpg) · [우물 전](river-basin-desert-well-evidence/before-well.jpg) · [우물 후](river-basin-desert-well-evidence/after-well.jpg) · [흙집 전](river-basin-desert-well-evidence/before-house.jpg) · [흙집 후](river-basin-desert-well-evidence/after-house.jpg)
- Blender의 닫힌 구조물은 열린 모서리와 퇴화면이 0개다. 야자 잎은 양면 렌더링을 사용하는 열린 얇은 면이다.
- Unity에서 교체 렌더러 106개와 기존 충돌체 89개의 ID·활성 상태·경계·메시 참조를 대조했다. 기단·차양·우물·야자에 찍은 지면 접점 68개를 확인했다. 차양 기둥 8개는 지면 아래 0.04m 이상 닿는다.
- Editor에 남은 이전 렌더링 데이터는 GPU Resident Drawer를 다시 초기화해 갱신했다. 프로젝트 렌더 설정은 그대로인 상태에서 최종 비교 화면을 다시 찍었다. 함께 진행 중이던 해안 도로 작업은 열린 씬의 검사 스냅샷으로 보존하고, 저장본에서는 쉼터의 메시와 재질 참조를 검증했다.
- 사용자 테스트 대기. RiverBasin4km Editor Play에서 우물 X3713/Z902를 중심으로 기존 순환로를 평소 입력 장치로 돌아본다.
  - 남쪽 사구 1 · 두 차양 사이를 걸으며 카메라를 회전한다. 기둥과 판벽이 충돌과 맞고 경사진 바닥에서 기둥이 떠 보이지 않아야 한다.
  - 남쪽 사구 2 · 우물과 인접한 야자 둘레를 돌아 두레박, 처마, 그늘을 확인한다. 우물과 목재 부재를 카메라로 봤을 때 재질이 도드라지거나 두 겹으로 보이면 실패다.
  - 남쪽 사구 3 · 흙집 두 채와 돌담 끝을 돌아 기단·모래 접지와 기존 보행 폭을 확인한다.
  - 회신은 `항목 ID / 통과·실패·미수행 / 실제 증상 / 화면이나 로그` 형식이다. Player·Addressables 빌드는 미수행이다.
