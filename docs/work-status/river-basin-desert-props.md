# RiverBasin4km 짐꾼 그늘터와 사막길 표식

2026-11-28 · Unity 프리뷰 씬에 구현 반영. 실제 조작과 미술 인수는 사용자 테스트 대기.

- 첫 번째 화면의 대상은 사암 단애 앞 ‘낮은 암벽 · 짐꾼 그늘터’다. X3689–3709, Z1357–1446 일대의 흙집 2동, 차양 2곳, 나무 상자 6개, 통 3개, 돌담 38개와 윗단 10개를 손봤다. 인접 낙석의 LOD 렌더러 95개와 낮은 암벽의 사암 재질 5개 슬롯도 갱신했다.
- 두 번째 화면에 흩어진 사각형 물체는 ‘옛 수로와 길 표식’의 모랫길 표식이다. 해당 그룹의 표식 15개를 층이 있는 석재 이정표로 바꿨고, 기존 주요 표식 4개의 청동색을 살렸다. 표식의 위치와 높이, 밑단 방향은 원본 합본과 BoxCollider에서 구했다. 주변 수로·포장 삼각형은 원래 재질 슬롯과 함께 파생 메시로 옮겼다.
- 차양 기둥과 판벽은 원래 충돌 메시의 부재 위치를 대조해 만들었다. 지붕은 가볍게 처진 천과 가로대, 돌담은 엇갈린 석재 단과 속채움, 흙집은 모서리와 창호·석재·미장 표면을 적용했다. 낙석은 기존 외곽을 기준으로 작은 표면 굴곡과 연속 UV를 적용했고, 낮은 암벽에는 저채도 사암 층리를 넣었다.

## 제작 및 적용 경로

- Astra가 Unity 배치·원본 참조를 조사했다. Blender 5.2.2 LTS MCP에서 파생 모델과 UV를 만들었다. [Blender 원본](../../Tools/RiverBasinWorld/DesertPorterRefinement/DesertPorterRefinement.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/DesertPorterRefinement/build_porter_kit.py) · [Blender 모델 모음](river-basin-desert-props-evidence/blender-kit.jpg) · [Blender 차양](river-basin-desert-props-evidence/blender-stall.jpg)
- 내장 ImageGen을 사용했다. 아틀라스에는 “경계선, 여백, 그림자 없는 2×2 정면 알베도. 좌상 사막 황토 미장, 우상 회갈색 사암, 좌하 세로 결이 있는 삼나무, 우하 바랜 청회색 천. 스타일라이즈드 TPS용 균일한 조명과 자연스러운 결”을 요청했다. 암벽에는 “낮은 대비와 채도의 밝은 황갈색 사암, 얇은 수평 퇴적층, 가는 균열, 상하좌우 반복용 그림자 없는 정면 알베도”를 요청했다. Unity에서는 두 텍스처를 1024×1024로 임포트한다. [소품 알베도](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/DesertPorterRefinement/DesertPorterAlbedo.png) · [사암 알베도](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/DesertPorterRefinement/PorterBluffAlbedo.png)
- Unity 적용은 월드의 전용 FBX·재질·파생 메시와 프리뷰 씬의 렌더러 참조에 저장했다. 사막 탐험 거점이나 취수장 표식을 재배치한 경우 모두 생성된 다음 전용 연동 스크립트를 다시 실행한다. [Unity 에셋](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/DesertPorterRefinement) · [저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [재연결 스크립트](../../Tools/RiverBasinWorld/Rebuild/desert-porter-art.cs.txt)

<details>
<summary>ImageGen에 입력한 프롬프트</summary>

```text
Generate one square flat game material texture atlas, an orthographic scan, edge-to-edge, four precisely equal square quadrants with the division exactly at image center, no borders, no labels, no margins. Upper left: pale ochre dusty compact adobe plaster with tiny pitting, matte, subtle worn warm sand color variation, no full bricks. Upper right: gray-taupe desert sandstone with subtle fine sedimentary strands with some muted buff, low contrast, matte. Lower left: worn dark warm cedar plank straight vertical grain, hairline cracks, subdued warm brown, no nail marks. Lower right: weathered tightly woven muted blue-gray canvas, subtle vertical weave and dust, matte. Uniform unlit albedo, no directional shadows or shine, no objects, no UV outlines, no artificial gradients, no highlights. Keep distinct surfaces constrained to quadrants. Cohesive painterly realism for stylized third-person adventure environment art, small-scale restrained details that read in Unity. 1024x1024 or larger.
```

```text
Produce a single square seamless repeating base-color material texture tile for a weathered sandstone bluff in a stylized Unity desert game. Strictly flat orthographic close surface scan, fills the whole square, no shadows, no shading gradients, no directional highlights, no objects, no backdrop, no text. Muted pale sandy buff with restrained dusty cinnamon and beige-gray, about #BDA17E average, low contrast and warm. Natural physically plausible sediment layers that run horizontally with gentle erosion, broken fine parallel layers with occasional fine vertical hairline fractures. Fine-to-medium scale, avoid one dominant band, avoid saturated orange, large painterly zigzags, noisy pebbles, wet effects or waves. Aim for seamless left-to-right and top-to-bottom tiling, with equal color near all edges. Keep tonal differences subtle so geometry and stylized lighting remain readable.
```

</details>

## 검증

- Unity 동일 구도 비교. [그늘터 전](river-basin-desert-props-evidence/before.jpg) · [그늘터 후](river-basin-desert-props-evidence/after.jpg) · [차양 전](river-basin-desert-props-evidence/before-entrance.jpg) · [차양 후](river-basin-desert-props-evidence/after-entrance.jpg) · [흙집 전](river-basin-desert-props-evidence/before-houses.jpg) · [흙집 후](river-basin-desert-props-evidence/after-houses.jpg) · [탑뷰 전](river-basin-desert-props-evidence/before-top.jpg) · [탑뷰 후](river-basin-desert-props-evidence/after-top.jpg)
- 길 표식 비교. [모랫길 전](river-basin-desert-props-evidence/before-waystones.jpg) · [모랫길 후](river-basin-desert-props-evidence/after-waystones.jpg) · [청동 표식 근접](river-basin-desert-props-evidence/after-waystone-detail.jpg)
- Blender에서 모델의 면적 0에 가까운 면과 열린 모서리를 검사했다. 납작한 낙석 4개 LOD의 열린 모서리 수는 구매 원본과 같다.
- Unity에서 기존 충돌체 192개의 ID·상태·경계·메시를 비교해 일치함을 확인했다. 길 표식의 BoxCollider 15개와 낙석 LOD 참조 95개를 대조했다. 차양 기둥 8곳의 발끝은 지면 표본 아래 0.02–0.52m에 있다. 씬 직렬화 변경은 메시·재질 참조에 해당한다.
- 낙석의 모든 LOD는 아틀라스의 사암 영역 안에서 동일한 축으로 투영한다. Unity 편집 카메라에서 보였던 알베도 띠는 이 배치로 정리됐으며 근접과 조감에서 다시 확인했다.
- 사용자 테스트 대기. RiverBasin4km Editor Play에서 키보드·마우스 또는 평소 패드로 아래 항목을 확인한다.
  - 그늘터 1 · 차양과 낮은 돌담 사이를 왕복하고 카메라를 돌린다. 기둥과 판벽 충돌이 화면과 맞고 천을 아래에서도 볼 수 있어야 한다.
  - 그늘터 2 · 두 흙집의 문턱과 모서리, 인접 낙석을 걸어서 돌아본다. 기초가 지면에 닿고 바위의 이음과 가까운 LOD 변화가 튀지 않아야 한다.
  - 사막길 1 · X3722/Z1373과 X3748/Z1348의 청동 이정표를 찾아 다음 표식까지 이동한다. 멀리서 표식의 위치가 모래와 구분되고, 가까이서 돌 기단과 앞판의 형태가 읽혀야 한다.
  - 회신 형식은 `항목 ID / 통과·실패·미수행 / 실제 증상 / 화면 또는 로그`다. Player·Addressables 빌드는 미수행이다.
