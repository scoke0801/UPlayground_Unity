# 설산 성채 도시

[설산 성채 필드 설계서](../전달용/snow_design/snow_fortress_design.html) · [월드와 아트 위키](../wiki/world-art.md)

## 현재 상태

RiverBasin4km에 주택 15종 43채, 공동 마당 7곳, 주요 건물 6동과 장터 가판 8곳을 적용했다. 지붕·석축·재질·모델 검사를 통과했다. 실제 TPS 이동, 카메라 가림, 성능과 미술 인수는 사용자 테스트 대기다.

## 설산 도시 개선 시안

사용자 조감과 ImageGen 시안, [얼음](../../Tools/SnowCrown/Textures/Ice.png)·[백색 석재](../../Tools/SnowCrown/Textures/Ivory.png) 원본을 사용했다. [Unity 에셋과 메타](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/)를 [도시 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab)에 연결했다. 마을 건물은 외관용이다. 본성의 중앙 홀, 서재와 상층 회랑은 유지했다.

### 시장과 생활 소품

[장터 가판](../../Tools/SnowCrown/Village/Stalls.py)은 상품에 따라 지붕, 간판과 차양까지 구분했다. 서쪽에는 빵·사과·도기·직물, 동쪽에는 송어·물약·방한용품·치즈를 진열했다. 성벽과 바위에 겹친 초록 전나무는 원본을 보존하고 10곳에서 각 3개씩 비활성화했다. 눈 덮인 전나무 63그루는 유지했다.

[빵](evidence/snow-crown/winter-bread.jpg) · [송어](evidence/snow-crown/merchant-fish.jpg) · [사과](evidence/snow-crown/trade-fruit.jpg) · [물약](evidence/snow-crown/merchant-potion.jpg) · [도기](evidence/snow-crown/trade-pots.jpg) · [방울 모자와 벙어리장갑](evidence/snow-crown/winter-wool.jpg) · [직물](evidence/snow-crown/merchant-weave.jpg) · [치즈](evidence/snow-crown/trade-cheese.jpg)

[송어 제작](../../Tools/SnowCrown/Village/Trout.py)에서 9마리의 굽힘과 길이, 방향을 달리하고 눈·아가미·입을 조형했다. [비늘·지느러미·직물·유리](../../Tools/SnowCrown/Textures/Merchants.png)와 [약초 라벨·코르크·밀랍·금박](../../Tools/SnowCrown/Textures/Apothecary.png)으로 [재질 13종](../../Tools/SnowCrown/MerchantMaterials.csx)을 구성했다. 직물은 나선형으로 감았다. 병은 불투명 색유리로 표현했다. 밀랍 봉인을 차양에서 분리한 직후 일부 병이 누락돼 MarketD를 재임포트했다. 메시 최적화 설정을 원복한 뒤 세 가지 병 색상과 봉인을 Editor에서 다시 확인했다.

| 상품 | 이전 | 근접 확인 |
|---|---|---|
| 직물 | [이전](evidence/snow-crown/trade-weave.jpg) | [눈꽃 문양과 단면](evidence/snow-crown/merchant-weaveDetail.jpg) |
| 송어 | [이전](evidence/snow-crown/trade-fish.jpg) | [비늘과 지느러미](evidence/snow-crown/merchant-fishDetail.jpg) |
| 물약 | [이전](evidence/snow-crown/trade-potion.jpg) | [약초 문양과 봉인](evidence/snow-crown/merchant-potionDetail.jpg) |

[겨울 장터와 서재 표면 원본](../../Tools/SnowCrown/Textures/Winter.png)에서 구운 빵 껍질, 니트, 제본 가죽, 종이 단면의 기본색과 노멀 맵을 만들었다. [이전 빵](evidence/snow-crown/trade-bread.jpg)의 흰 띠는 사선 칼집으로 바꾸고 둥근 빵을 더했다. [이전 양초](evidence/snow-crown/trade-candles.jpg)는 간판과 진열대에서 모두 제거했다. [이전 책장](evidence/snow-crown/trade-reading.jpg)과 비교해 [책등 근접 화면](evidence/snow-crown/winter-spines.jpg)에서 가죽 결, 금박 띠와 종이 층을 확인했다. 가죽은 35cm, 종이 단면은 두께 방향 15cm마다 반복한다. Blender 재임포트에서 책 304권의 UV 면적이 0인 삼각형과 비매니폴드 모서리는 각각 0개였다.

[표면 원본](../../Tools/SnowCrown/Textures/Trades.png)에서 나무껍질·절단면·포대 천·통널을 분리하고 [높이에서 만든 노멀 맵](../../Tools/SnowCrown/TradeSurfaces.csx)을 [재질](../../Tools/SnowCrown/TradeMaterials.csx)에 연결했다. 장작과 통널에 결 방향을 맞추고 테와 고정쇠를 보강했다. [문루와 서재](../../Tools/SnowCrown/Library/build.py)에는 아치에 맞물리는 철창과 장식이 다른 책 304권을 적용했다. 새 철창의 비매니폴드 모서리는 0개다. 기존 문루의 철창 외 부분에는 40개가 남아 있다. [홀의 수정등](../../Tools/SnowCrown/Palace/build.py) 6개와 가판 등롱에는 [발광 재질](../../Tools/SnowCrown/TradeLights.csx)을 쓰고 실시간 광원은 추가하지 않았다.

[도시 적용](../../Tools/SnowCrown/Trades.csx) 후 [Unity 검사](../../Tools/SnowCrown/VerifyTrades.csx)에서 교체 대상 19종 35개 배치, 시장 지붕 8종, 문루 상자 충돌체 3개와 재질 연결을 확인했다. 오류 0건이며 아래 사진은 Editor에서 비교한 결과다.

| 대상 | 이전 | 적용 후 |
|---|---|---|
| 서쪽 시장 | [이전](evidence/snow-crown/old-westTrade.jpg) | [적용 후](evidence/snow-crown/merchant-westTrade.jpg) |
| 동쪽 시장 | [이전](evidence/snow-crown/old-eastTrade.jpg) | [적용 후](evidence/snow-crown/merchant-eastTrade.jpg) |
| 문루 철창 | [이전](evidence/snow-crown/old-ironwork.jpg) | [적용 후](evidence/snow-crown/trade-ironwork.jpg) |
| 책장 | [이전](evidence/snow-crown/old-books.jpg) | [적용 후](evidence/snow-crown/winter-books.jpg) |
| 서재 | [이전](evidence/snow-crown/old-library.jpg) | [적용 후](evidence/snow-crown/winter-library.jpg) |
| 성벽 | [이전](evidence/snow-crown/old-firWall.jpg) | [적용 후](evidence/snow-crown/trade-firWall.jpg) |
| 바위 | [이전](evidence/snow-crown/old-firStone.jpg) | [적용 후](evidence/snow-crown/trade-firStone.jpg) |
| 중앙 홀 | [이전](evidence/snow-crown/old-lampRow.jpg) | [적용 후](evidence/snow-crown/trade-lampRow.jpg) |
| 장작 창고 | [이전](evidence/snow-crown/old-woodpile.jpg) | [적용 후](evidence/snow-crown/trade-woodpile.jpg) |
| 썰매 | [이전](evidence/snow-crown/old-sled.jpg) | [적용 후](evidence/snow-crown/trade-sled.jpg) |
| 나무통 | [이전](evidence/snow-crown/old-kegs.jpg) | [적용 후](evidence/snow-crown/trade-kegs.jpg) |
| 진열대 | [이전](evidence/snow-crown/old-goods.jpg) | [적용 후](evidence/snow-crown/winter-goods.jpg) |
| 수정등 | [이전](evidence/snow-crown/old-lampClose.jpg) | [적용 후](evidence/snow-crown/trade-lampClose.jpg) |
| 책등 | [이전](evidence/snow-crown/old-reading.jpg) | [적용 후](evidence/snow-crown/winter-reading.jpg) |

### 주택과 눈 비탈

[최종 배치표](../../Tools/SnowCrown/Layout/hillside.json)의 주택 43채를 높이와 방향이 다른 무리로 나눴다. [기본형](../../Tools/SnowCrown/Village/build.py)과 [세부 장식](../../Tools/SnowCrown/Village/Details.py), [상점과 원형집 등 7종](../../Tools/SnowCrown/Village/Quarters.py), [염색집·여행자 숙소·제빵소·빙유리 온실·별 예배당](../../Tools/SnowCrown/Village/NewHomes.py)을 제작했다. [공동 마당](../../Tools/SnowCrown/Yards/build.py)에는 장작 창고, 빨래터, 썰매, 울타리와 장작 선반을 조합했다. 여관·온천·종탑 각 1동과 공방 3동은 기존 위치를 유지하고 바닥 높이를 조정했다. 기존 광장 별 문양과 [전나무 63그루](../../Tools/SnowCrown/Layout/firs.json), 온천 수증기도 유지했다.

[집터 조정](../../Tools/SnowCrown/Hillside.csx)에서 Terrain_6_6의 도로·광장 아래 격자를 제외하고 56개 집터와 석축을 맞췄다. [사면 완화](../../Tools/SnowCrown/Slopes.csx)와 [계단 끝 보정](../../Tools/SnowCrown/Landings.csx)을 거쳐 높은 수직 받침을 제거했다. 공방 3동은 2.15~3.20m, 온천은 3.51m 낮췄다. 차양 아래 가판에는 별도 기단을 달았다. 나무와 석등, [상자와 광차](../../Tools/SnowCrown/Props.csx)도 설면에 맞췄다.

[Editor 검사](../../Tools/SnowCrown/VerifyHillside.csx)에서 주택과 주요 건물 49동 모두 위에서 쏜 광선이 지붕에 닿았다. 건물 바닥 기준점과 현관 계단 끝 중앙의 지형 높이 차이는 7.9~10.7cm, 석축 56곳의 각 49개 표본에서 최대 노출 높이는 44.8cm였다. 마당을 포함한 메시·충돌·재질 참조 오류는 0개였다. 독립 검토에서 배치 ID 56개와 프리팹의 모델·평면 위치·회전·배율을 대조했다. 석축 평면 중첩은 없고 같은 주택 모델 간 최소 거리는 40.705m다.

### 마을 곡면과 근접 소품

가판 병의 전후 화면을 [환경 에셋 스킬의 소품 검수 기준](../../.claude/skills/uplayground-environment-assets/references/production.md#소품시설물)에 반영했다. 저장소와 Codex 설치본의 두 파일이 일치하고 스킬 형식 검사를 통과했다.

마을 모델 20종을 Blender에서 다시 내보냈다. 지붕과 현관 아치는 곡선을 따라 단면을 연결하고, 완만한 면은 노멀을 공유한다. 사각 골조와 별 장식의 모서리는 유지했다. 원형집은 외벽 72분할·지붕 80분할, 제빵소의 반원 지붕은 64분할이다. 차양 아래 병은 몸통과 목을 잇는 곡선을 32분할 단면으로 돌렸다. A~C형 주택의 외곽 기둥과 장작 받침을 아래로 연장했다. 원형집 처마 외곽은 최대 4.82cm 늘었다.

| Unity Editor 동일 구도 | 변경 전 | 변경 후 |
|---|---|---|
| 유리병과 금속병 | [이전](evidence/snow-crown/facet-flasks.jpg) | [적용](evidence/snow-crown/smooth-flasks.jpg) |
| 원형집 | [이전](evidence/snow-crown/facet-rotunda.jpg) | [적용](evidence/snow-crown/smooth-rotunda.jpg) |
| 제빵소 | [이전](evidence/snow-crown/facet-bakery.jpg) | [적용](evidence/snow-crown/smooth-bakery.jpg) |
| 장작과 기둥 | [이전](evidence/snow-crown/facet-timberSide.jpg) | [적용](evidence/snow-crown/smooth-timberSide.jpg) |
| 처마와 아치 | [이전](evidence/snow-crown/facet-lodge.jpg) | [적용](evidence/snow-crown/smooth-lodge.jpg) |
| 부벽과 등 | [이전](evidence/snow-crown/facet-logs.jpg) | [적용](evidence/snow-crown/smooth-logs.jpg) |

Blender 재임포트에서 UV, 커스텀 노멀, 닫힌 메시와 재질 순서를 확인했다. [Unity 검사](../../Tools/SnowCrown/VerifyCurves.csx)에서 배치 57개, 모델 27종의 노멀 임포트와 탄젠트, 재질 및 메시 충돌 참조 오류 0건을 확인했다. 표본 유리병 몸통의 32개 단면 정점에서 같은 위치의 노멀 편차는 0도였다. 지붕 검사도 49동 모두 통과했다. 아래 도시 전경은 곡면 교체 전 배치 자료다.

### 본성과 내외성

[Blender 성곽·본성](../../Tools/SnowCrown/Palace/build.py)의 기둥과 아치, 망루 지붕 곡면을 다듬고 본성 측면 기둥 10개와 바깥 절벽 망루 3곳의 기단을 연장했다. 왕좌 뒤 별 문장과 금속 창살, [왕좌](../../Tools/SnowCrown/Throne/Throne.py), 등과 벤치를 다시 제작했다. [표면 제작](../../Tools/SnowCrown/Textures/Relief.py)으로 금속·석재·얼음·목재·벨벳에 1024² 노멀과 높이 맵 5쌍을 만들었다. [빙하 셰이더](../../Assets/06.Shaders/Environment/GlacierIce.shader)는 전용 키워드를 켠 재질에만 굴곡을 적용한다. [Editor 검사](../../Tools/SnowCrown/VerifyRoyal.csx)에서 성채 렌더러 133개의 7개 전용 재질과 텍스처, 탄젠트, 셰이더와 메시 참조 오류는 0개였다.

하네스 자체 검사 44개를 통과했다. 재생성 가능한 중간 석축 QuarterBands·QuarterPlinths와 메타, 임시 캡처, 검증 준비표와 높이 샘플을 정리했다. 최종 HillsideBands·HillsidePlinths와 제작 원본, 전후 비교 자료는 보존했다.

### Unity 적용 화면과 남은 검증

| 위치 | 변경 전 | 변경 후 |
|---|---|---|
| 서쪽 성벽 | [반복 배치](evidence/snow-crown/base-quarter.jpg) | [같은 시점](evidence/snow-crown/final-quarter.jpg) · [골목](evidence/snow-crown/final-street.jpg) |
| 동쪽 주택과 도시 | [동쪽](evidence/snow-crown/base-eastSide.jpg) · [초기 도시](evidence/snow-crown/before-city.jpg) | [동쪽](evidence/snow-crown/final-eastSide.jpg) · [전체](evidence/snow-crown/final-city.jpg) |
| 가판과 경사면 | [가판](evidence/snow-crown/gradeBefore-stall.jpg) · [공방 옆면](evidence/snow-crown/gradeBefore-highStone.jpg) | [가판](evidence/snow-crown/final-stall.jpg) · [공방 옆면](evidence/snow-crown/final-highStone.jpg) · [공방 정면](evidence/snow-crown/final-slope.jpg) · [온천](evidence/snow-crown/final-spa.jpg) |
| 본성 외관 | [외장](evidence/snow-crown/base-outer.jpg) · [문루](evidence/snow-crown/base-tower.jpg) | [외장](evidence/snow-crown/final-outer.jpg) · [문루](evidence/snow-crown/final-tower.jpg) · [기단](evidence/snow-crown/final-underside.jpg) |
| 왕좌 홀 | [별 문장](evidence/snow-crown/base-star.jpg) · [왕좌](evidence/snow-crown/base-chair.jpg) | [홀](evidence/snow-crown/final-royalHigh.jpg) · [세공](evidence/snow-crown/final-star.jpg) · [왕좌](evidence/snow-crown/final-chair.jpg) |

위 화면은 RiverBasin4km의 Editor 카메라로 촬영했다. [제작 도구](../../Tools/SnowCrown/)의 FBX 47개와 Unity 복사본의 SHA-256이 일치하고 메타 누락이 없다. csx는 Unity MCP에서 실행한 일회성 저작 기록이며 적용된 월드에서 이관 단계를 반복하지 않는다. layout.json과 quarters.json은 이관 전과 중간 배치다.

주택과 가판 등 57개 배치의 삼각형 합은 1,053,410개에서 1,083,954개로, 활성 SnowCrown 메시 277개의 합은 1,905,701개에서 1,936,245개로 증가했다. 실제 프레임 렌더링 수치는 아니다. Unity가 프리팹 빈 필드에 쓴 줄 끝 공백은 일반 git diff --check에 남는다. 다른 플레이 세션에서는 Terrain_1_4 나무 원본 불일치와 회전값 오류가 기록됐다. 이 도시와의 관련성은 확인되지 않았다.

**사용자 테스트 대기.** 남문 통과 후 광장에서 본성까지 시야가 유지되는지, 여관·가판 사이와 비탈길 계단에서 접지와 카메라 가림이 자연스러운지, 홀 양쪽 계단에서 벤치·받침등을 피해 회랑까지 왕복할 수 있는지 확인한다. 실제 TPS 플레이와 미술 인수, 거리별 성능·LOD, 최종 NavMesh 재검증은 미수행이다. Player·Addressables 빌드는 실행하지 않았다.

1. [주요 건물 배치도](evidence/snow-fortress-concept/layout.png)에서 남문과 장터 사이에 서면 내성 너머로 본성의 얼음 첨탑이 보인다. 서쪽 여관과 온천, 동쪽 공방과 종탑을 잇는 길은 광장으로 돌아온다. 협곡 끝의 다리와 단차는 구도 제안이며 실제 지형과 맞춰야 한다.
2. [일반 건물 6종](evidence/snow-fortress-concept/village.png)은 주택·여관·시장·온천·빙하 가공소·종탑이다. 주택은 현관과 장작칸 방향을 바꾸고 공방은 운반 마당을 향해 열어 같은 정면이 이어지지 않게 한다.
3. [성채와 중앙 홀](evidence/snow-fortress-concept/fortress.png)의 팔각 망루와 얼음 난간을 내외성에 함께 쓴다. 본성은 백색 아치 사이의 큰 빙하로 식별한다. 홀에는 광장의 별 문양을 새긴 석재 타일과 얼음 상감, 황동 받침등, 얼음 벤치를 쓴다.

기존 협곡과 도로, 경사진 부지를 유지했다. 시안의 새 다리와 평탄한 계단식 대지는 추가하지 않았다.

## 현재 상태

남문 진입 협곡의 굽이 여섯 곳에 갈라진 암반을 사면 속으로 묻고 그 아래에 크기가 다른 낙석을 배치했다. 사면에는 완만한 단차와 암석·자갈층을 더했다. 입구는 노출된 회색 암반, 도시 쪽은 눈이 남는 암반으로 이어진다. Idyllic Fantasy Nature의 Cliff 프리팹 다섯 종과 알베도·노멀을 사용했다. 입구 수정 전 · 같은 구도 수정 후 · 길 위 수정 전 · 길 위 수정 후

참고한 제작 사례는 큰 암반으로 벽의 실루엣을 만들고 작은 파편으로 길 가장자리를 잇는 구성, 침식과 주변 환경에 따라 표면을 달리하는 방법이다. [Bram Zwikker의 UE4 협곡](https://80.lv/articles/creating-rocky-environments-in-ue4) · [Horizon Forbidden West의 암석 표현](https://www.gamesradar.com/heres-why-horizon-forbidden-wests-rocks-look-so-dang-real-straight-from-one-of-the-devs/) · [Uncharted 4 마다가스카르 협곡 동선](https://davidshaver.net/DShaver_Invisible_Intuition_DirectorsCut.pdf#page=169)

최종 씬의 충돌체로 만든 0.2m 복셀 임시 NavMesh에서는 남문 접근 4개 경로가 연결되고 채석장 직행 6개 단면이 차단됐다. 0.4m에서는 남문 안쪽 두 경로가 문 앞에서 끊겼다. 같은 조건에서 이전 지형을 사용하고 이번 암반을 제외하면 네 경로가 연결됐다. 실제 TPS 왕복은 사용자 테스트 대기다. [0.2m 검사](evidence/snow-fortress-approach/rock-fine-check.txt) · [0.4m 검사](evidence/snow-fortress-approach/rock-check.txt) · [이전 지형 비교](evidence/snow-fortress-approach/rock-gate-control.txt)

### 이전 협곡 조형

남문 접근 협곡은 표시된 굽이에 맞춰 바닥과 양쪽 사면을 함께 옮겼다. 중앙 굽이 바깥은 암반 턱으로 좁히고 안쪽은 눈 쌓인 사면으로 열었다. 남문 앞은 기존 포석 높이에 맞췄다. 새 지형 두 장은 기본 씬에서 렌더링과 충돌에 함께 사용한다. 바위와 전나무는 새 경사에 맞춰 다시 배치했다. 같은 구도 수정 전 · 수정 후 · 굽이 안쪽

최종 배치의 임시 NavMesh에서 남문 접근 4곳은 연결되고 채석장 직행 6개 단면은 차단됐다. 두 타일 공유 경계 높이 차이는 0m였다. 실제 TPS 왕복과 미술 인수는 사용자 테스트 대기다. [검사 결과](evidence/snow-fortress-approach/bends-check.txt)

Glacier Ice의 SRP Batcher 수정 반영 및 Unity Editor 검사 통과. 설산 성채와 채석장에서 GPU Resident Drawer 오류 재발 여부와 실제 화면은 사용자 테스트 대기다. [검증 절차](#glacier-ice-srp-batcher)

설산 성채와 채석장 사이에서 둑처럼 보이던 약 500m 사면을 다시 조형해 기본 `RiverBasin4km` 씬에 반영했다. 남쪽 끝은 초지로 낮추고 중앙은 넓은 산등성이로 이었다. 골과 완사면에는 눈을 남기고, 가파른 면의 암반이 드러나도록 도색을 조정했다. 사면의 나무와 바위도 새 지형에 맞춰 다시 안착시켰다. 수정 전 조감 · 수정 후 조감 · 수정 전 진입로 · 수정 후 진입로

두 타일의 지형·충돌 에셋이 일치했고 경계 높이 오차는 0m였다. 협곡길·남문·본성 보호 표본 10점의 높이 변화는 최대 0.073m였다. 임시 NavMesh에서 남문 접근 경로 4개가 연결됐고 채석장 직행 단면 6개가 모두 차단됐다. 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다. [검증 기록](evidence/snow-fortress-approach/spur-check.txt) · [권역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#설산-성채-도시의-눈과-본성) · [지형 재현 스크립트](../../Tools/RiverBasinWorld/SnowFortress/eroded-spurs.unity-mcp.json)

## Glacier Ice SRP Batcher

- `BUG-SNOW-FORTRESS-01` · S3 렌더링 결함. 제보 원문은 “UnityPerMaterial CBuffer inconsistent size inside a SubShader” (DepthNormals). 한 로그에서 여러 메시와 머티리얼 조합에 반복됐으며 실행 간 빈도와 회귀 시점은 미확인이다. 기대 결과는 설산 성채와 채석장 메시가 배치 오류 없이 렌더링되는 것이다.
- 구현 반영. URP Lit의 `UsePass` 세 개를 Glacier Ice의 패스로 선언하고 기존 URP 패스 함수와 공통 `UnityPerMaterial`을 사용한다. 셰이더 GUID로 얼음·적설 머티리얼 6종의 연결을 확인했다. [GlacierIce.shader](../../Assets/06.Shaders/Environment/GlacierIce.shader)
- AI Editor 검사 통과. Unity 6000.3.21f1에서 재임포트 후 SRP Batcher 호환 판정 코드 0을 확인했다. Direct3D11에서 현재 머티리얼 키워드 구성으로 `GlacierForward`, `ShadowCaster`, `DepthOnly`, `DepthNormals` 4개 패스가 컴파일됐고 셰이더 진단과 검사 구간의 새 Console 오류·경고는 0건이었다. Editor Play, Player 및 Addressables 빌드는 미수행이다.
- `BUG-SNOW-FORTRESS-01` 재검증 · 사용자 테스트 대기. 기존 GPU Resident Drawer 설정으로 `RiverBasin4km`를 열고 Console의 기존 기록과 확인 중 새로 발생한 항목을 구분한다. 이전에 문제를 본 설산 성채와 채석장을 같은 입력 장치로 돌아보며 얼음과 적설 표면, 그림자가 표시되는지 확인한다. 새 `Glacier Ice` BatchDrawCommand 오류, 메시 누락, 그림자 이상이 보이면 실패다. `항목 ID / 통과·실패·미수행 / 실제 결과 / Console 원문 또는 화면`으로 기록한다.
- 검증 준비표는 이 문서로 결과를 옮긴 뒤 정리한다. 추가 보관 산출물은 없다.

## 협곡 산자락 재조형

직전 조형에서 평행하게 솟은 둑을 제거하고 기존 서쪽 사면을 복원했다. 동쪽은 협곡과 채석장 사이를 넓게 채워 하나의 산자락으로 연결했다. 눈이 바위 위와 사면으로 이어지도록 다시 칠하고 길 가장자리의 노두와 전나무를 모아 배치했다. [이전 조감](evidence/snow-fortress-approach/after-approach.jpg) · 현재 조감 · 현재 탑뷰 · 협곡 안

최종 배치 후 임시 NavMesh에서 남문까지 4개 경로 연결, 채석장 직행 4개 단면 차단을 확인했다. 나머지 2개 단면은 급사면 쪽 검사 끝점을 잡지 못해 미판정이다. 타일 경계 높이 차이는 0m였다. 실제 TPS 점프와 미술 인수는 사용자 테스트 대기다. [현재 검사 기록](evidence/snow-fortress-approach/foothills-check.txt)

## 설산 진입 협곡과 외곽 적설

- 성 안과 외곽 사면을 알파인 눈으로 덮고, 남문 앞을 지나 협곡으로 내려가며 바위와 자갈이 점차 드러나게 했다. [수정 전 탑뷰](evidence/snow-fortress-approach/before-top.jpg) · [수정 후 탑뷰](evidence/snow-fortress-approach/after-top.jpg)
- 채석장 방향 동사면의 암릉을 기존 설산 능선에 붙였다. 그 서쪽에는 굽은 협곡을 조형해 남문 앞 포석으로 연결했다. [채석장 방향 암벽](evidence/snow-fortress-approach/after-quarry.jpg) · [조감](evidence/snow-fortress-approach/after-approach.jpg) · [협곡 바닥](evidence/snow-fortress-approach/after-ground-3005.jpg) · [남문 노출 지점](evidence/snow-fortress-approach/after-ground-3085.jpg)
- [기본 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 남쪽과 도시 쪽 지형 타일을 복제해 Terrain과 TerrainCollider에 같은 에셋을 연결했다. 기존 지형의 Snow, NorthCliff, WeatheredRock 레이어를 썼다. [남쪽 지형](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_6_5_SnowFortressApproach.asset) · [도시 쪽 지형](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowFortressCitadelTerrain_SnowApproach.asset)
- 공유 경계의 높이 차이는 0m였고, 지형 홀 변경은 없었다. 협곡의 지면 레이 8곳이 지형에 닿았다. 임시 NavMesh에서 협곡 시작점부터 남문 앞·안쪽까지 4개 경로가 모두 연결됐으며, 채석장 방향 횡단 6곳은 모두 막혔다. 횡단 표본의 급사면은 72.4–77.2°이고 현행 플레이어 KCC의 안정 보행 한계는 60°다. 작업 중 새 콘솔 오류 및 경고는 각각 0개였다. [Unity 검사 결과](evidence/snow-fortress-approach/terrain-check.txt)
- **사용자 테스트 대기.** 기본 씬에서 협곡 초입 `(3130, 111, 2815)`부터 남문 안쪽 `(3240, 173, 3190)`까지 왕복하면서 포석 접점의 단차와 카메라를 확인한다. 채석장 방향에서 동쪽 절벽을 달리기와 점프로 직접 넘을 수 있는지 확인한다. 수정 전부터 본성 외관이 분홍색으로 보였으며 수정 후 캡처에도 남아 있다. WorldBuilder 재생성·발행과 Player·Addressables 빌드는 미수행이다.
- 하네스 자체 검사 44개를 통과했다. 근거 파일 7개(약 679KB)는 이 문서에 연결했다. 블록아웃 캡처·작업용 중복 캡처·준비표를 정리했다. 기존 미커밋 변경이 들어 있는 작업 전 씬과 지형 사본(약 44.7MB)은 로컬에 보존했다.

## 서쪽 골목 옛 폐성 제거

기본 `RiverBasin4km`에서 서쪽 골목의 옛 폐성 전용 배치 28개를 제거했다. 파손 성벽 12개와 버팀벽, 잔해 등 유적에 속한 오브젝트가 대상이다. 오르막과 돌 표식은 유지했다. Unity에서 저장본을 별도로 열어 이 위치에 활성 파손벽이 0개이며 설산 도시와 지형 64개가 로드되는 것을 확인했다. 실제 TPS 조작은 미수행이다. 제거 후 Unity 화면

## 본성 실내 소품과 깃발

**FEEL-RB-SNOW-01 · 실내 미술.** 사용자 제보 원문은 “이것들도 너무 로우 폴리곤이다. 그리고 천은 Magica를 적용해서 자연스럽게 처리되도록 해라”이며, 첨부 화면은 본성 중앙 홀과 서쪽 서가 쪽 계단이다.

기본 `RiverBasin4km` 씬에 연결된 성채 도시 프리팹에서 깃발 6개, 등화대 6개, 책장 6개와 양쪽 계단을 보강했다. 깃발에는 직물과 눈꽃 문양, 철제 가로봉을 넣었다. 각 깃발은 MagicaCloth2 MeshCloth와 고정 마스크를 사용한다. 윗단 두 줄을 고정하고, 중앙 홀 범위의 약한 방향성 기류로 아래쪽을 움직인다. 책에는 책등, 표지, 종이 면을 만들었고 목재 장식장에 배치했다. 등화대는 철제 프레임과 호박색 유리로 제작했다. 양쪽 계단은 석조 아치와 받침을 넣고 기존 이동 경사면에 디딤판을 맞췄다. [Blender 원본](../../ArtSource/WorldCities/SnowFortressCity/SnowboundCrownKeep_Interior.blend) · [실내 FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowboundCrownKeep_Interior.fbx) · [깃발 FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowboundCrownKeep_Banners.fbx)

계단과 석조 아치 · 깃발과 가로봉 · 책장 · 등화대

Editor Play에서 깃발 6개가 초기화됐다. 3.5초간 측정한 깃발별 고정 정점 34개는 위치 변동이 없었고, 아랫단의 최대 움직임은 깃발별 1.7~2.7cm였다. 양쪽 디딤판 중앙 64곳의 지지면과 캡슐 여유를 확인했고, 디딤판 중앙의 표시 높이와 충돌 높이는 mm 단위까지 일치했다. 문루·홀·양쪽 방·상층을 잇는 임시 NavMesh 4경로는 모두 `PathComplete`였다. [Magica 실측](snow-fortress-citadel-evidence/interior-magica-play.txt) · [계단과 동선 검사](snow-fortress-citadel-evidence/interior-navigation.txt)

**사용자 테스트 대기.** `RB-SNOW-05` 기본 씬을 Play하고 본성 중앙 홀 `(3304, 233, 3359)`에서 깃발을 두세 초 본다. 윗단이 걸쇠에 붙은 채 아랫단이 약하게 흔들려야 한다. 좌우 계단을 왕복하며 발이 깊게 묻히거나 공중에 뜨는지와 카메라 가림을 확인하고, 서가와 등화대에 가까이 다가가 재질과 실루엣을 확인한다. [권역 아트 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#설산-성채-도시의-눈과-본성)

### 상층 의전 의자

상층 석조 단 위의 기존 의자를 목재 프레임, 청동 몰딩, 적색 쿠션과 자수 등받이를 갖춘 모델로 교체했다. 등받이는 홀 깃발의 눈꽃 문장을 재사용한다. 의자에 단순 충돌체 2개를 붙였고 Unity 저장본에서 문루·홀·양쪽 방·상층을 잇는 임시 NavMesh 4경로를 확인했다. 상층 경로는 의자 앞 `(3304, 241, 3378)`까지 연결된다. 실제 TPS와 미술 확인은 사용자 테스트 대기다. [Unity 화면](snow-fortress-citadel-evidence/interior-throne.jpg) · [동선 검사](snow-fortress-citadel-evidence/interior-throne-checks.txt) · [Blender 원본](../../ArtSource/WorldCities/SnowFortressCity/SnowboundCrownKeep_Throne.blend) · [Unity FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowboundCrownKeep_Throne.fbx)

## 건축 적설과 본성 확대

기본 `RiverBasin4km` 씬에 반영했다. 주거와 장터의 기와, 문루의 슬레이트, 성벽 윗면은 표면 경사와 월드 좌표의 마스크를 사용하는 [적설 셰이더](../../Assets/06.Shaders/Environment/SettledSnowLit.shader)로 렌더링한다. 지역 프리팹에서 지붕 위 적설 오브젝트 3개를 제거했고 본성 모델의 적설 폴리곤도 제거했다. 프로젝트의 알파인 눈 텍스처를 재사용하고, 이 지역의 복제 재질로 적용 범위를 지정했다.

본성은 폭 × 깊이 × 높이 약 68 × 47 × 53m다. 기존 문턱 좌표를 기준점으로 삼아 폭과 깊이를 늘리고, 첨탑과 홀의 높이를 올렸다. 외벽에 층을 이룬 버트레스, 표면에 석재 줄눈과 노멀을 넣고 망루와 첨탑의 곡면 음영을 보강했다. 본성의 전용 충돌체도 같은 비율로 확대했다. `Terrain_6_6`의 본성 부지는 복제 지형에서 사면으로 이어지도록 조형했다. [지역 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab) · [Blender 원본](../../ArtSource/WorldCities/SnowFortressCity/SnowboundCrownKeep_Masonry.blend) · [Unity FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowboundCrownKeep_Masonry.fbx)

Unity에서 디스크 저장본을 별도 Preview로 열어 적설 재질 슬롯 268개, 적설 메시 0개, 셰이더 오류 0개를 확인했다. Terrain과 TerrainCollider가 같은 데이터를 사용하며 본성 부지 밖 높이 및 알파맵 차이는 0이다. 기존 문루 바깥에서 홀로 들어가는 경로와 홀에서 양쪽 방, 상층 갤러리로 이어지는 경로가 임시 NavMesh에서 모두 `PathComplete`였다. 가림 이름 규칙 EditMode 테스트는 8/8 통과했다. [저장본 검사](snow-fortress-citadel-evidence/masonry-editor-checks.txt)

시장 적설 · 본성 정면 · 권역 조감 · 문루 진입 · 본성 내부

실제 TPS와 미술 확인은 사용자 테스트 대기다. `RB-SNOW-03` 장터 `(3247, 181, 3225)`에서 처마와 기와에 적설이 이어지는지 확인한다. `RB-SNOW-04` 본성 문루 밖 `(3291, 219, 3322)`에서 중앙 홀로 들어가 양쪽 방과 상층을 왕복하며 계단과 카메라를 확인한다. LOD, 프레임 비용, Player·Addressables 빌드는 미수행이다. [권역 아트 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md#설산-성채-도시의-눈과-본성)

## 기본 RiverBasin4km 씬 연결

[RiverBasin4km.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)만 열면 설산 성채 도시와 탐색 가능한 본성이 함께 로드된다. 검토용 도시 루트를 [지역 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab)으로 저장해 씬에 한 번 배치하고, 포석과 석축 데이터를 [제작 폴더](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCitySurfaces.asset)에 연결했다. 이 씬의 `Terrain_6_6` 렌더링과 충돌은 동일한 본성 지형 데이터를 사용한다. 기존 지형과 비교한 높이 변경 2,308개는 본성 부지 주변에만 있고, 부지 밖 높이와 알파맵의 차이는 0개다.

Unity Editor에서 씬을 단독으로 다시 열어 지형 64개와 도시·본성 각 1개를 확인했다. 진입부와 중앙 홀 91/91, 좌우 계단 각 62/62, 상층 갤러리 48/48 보행 표본에서 지지면과 캡슐 여유를 확인했다. 양쪽 방의 아치를 지나는 경로를 포함한 임시 NavMesh 4개는 모두 `PathComplete`였다. [기본 씬 검사 기록](snow-fortress-citadel-evidence/regular-scene-checks.txt)

기본 씬을 단독으로 실행한 Editor Play에서 도시가 활성화되고 본성 홀 바닥이 전용 충돌체에 적중하는 것을 확인했다. 이 4km 월드의 P5 발행 등록은 아직 준비되지 않았다. Player·Addressables 빌드와 실제 TPS 왕복은 미수행이다.

건축 배치 조사에서 공방을 여관과 분리하고 새 자리로 석축을 옮겼다. 본성 앞 동·서쪽 성벽 끝단과 동쪽에 남은 옛 석축을 정리하고, 본성 바닥에 경사로와 옹벽을 다시 이었다. 변경 저장본에서 공방 옆 골목 150개와 본성 진입 180개 보행 표본 및 본성 임시 NavMesh 4경로를 확인했다. 실제 TPS 왕복은 사용자 테스트 대기다. [전후 화면과 검사](river-basin-world.md#건축-배치-전수-조사)

## 바위 관통과 경사 장터 보정

**BUG-RB-BUILDING-02 · S3 · Unity Editor 재현.** 건축 교차 검사에서 바위를 제외해 설산 성채 중앙 여관 옆의 암반 관통을 놓쳤다. 후속 화면에서 같은 장터의 가판이 경사에 묻히고 표지대가 지붕을 관통하는 것도 확인했다. 현재 기본 저장본에서 재현됐고 회귀 시점과 플레이 시작 상태는 미상이다. 기대 결과는 가옥·성벽의 실루엣과 보행로가 드러나고, 경사에 따라 가판의 바닥과 접근 높이가 자연스럽게 이어지는 배치다.

- **바위 배치 반영.** 중앙 여관 및 서쪽 공방 주변을 포함해 설산 성채 전역에서 건축·길·기단에 걸린 바위 21개를 지면에 다시 배치했다. 좁은 두 필지의 큰 바위는 각각 기존 크기의 60%로 조정했다. 같은 위치·회전 경계로 겹치던 중복 44개는 지역 프리팹에서 비활성화했다. [여관 앞 수정 전](river-basin-snow-market-evidence/inn-rock-before.jpg) · [수정 후](river-basin-snow-market-evidence/inn-rock-after.jpg) · [서쪽 공방 수정 전](river-basin-snow-market-evidence/workshop-rock-before.jpg) · [수정 후](river-basin-snow-market-evidence/workshop-rock-after.jpg)
- **장터 배치 반영.** 양쪽 가판 8개를 넓혀 벌리고, 가판마다 수평 석재 디딤단과 광장에 접하는 짧은 경사로를 뒀다. 가판 뒤 기단이 처마나 받침 기둥을 가리지 않게 높이를 잡았다. 차양을 관통하던 표지대, 석등, 화로를 옮기고 중복 화로 4개를 비활성화했다. 서쪽 끝 가판의 진입을 막던 우물을 광장 북서 모서리로 옮기고 낮은 원형 석단을 받쳤다. [동쪽 가판 수정 전](river-basin-snow-market-evidence/market-east-before.jpg) · [수정 후](river-basin-snow-market-evidence/market-east-after.jpg) · [서쪽 가판 수정 전](river-basin-snow-market-evidence/market-west-before.jpg) · [수정 후](river-basin-snow-market-evidence/market-west-after.jpg) · [장터 조감](river-basin-snow-market-evidence/market-overview.jpg)
- **Editor 검사 통과.** 기본 씬 재개방 후 활성 바위 43개, 동일 위치·경계 중복 0개, 길·기단 점유 0개를 확인했다. 건축과 회전 경계가 교차하는 후보 9쌍의 실제 삼각형 교차는 0쌍이었다. 가판 받침 72/72, 진입부 480/480, 중앙 통로 240/240에서 지지면과 캡슐 여유를 확인했다. 앞선 건축 보정 경로 924개와 본성 임시 NavMesh 4경로도 재검사했다. [바위 검사](river-basin-snow-market-evidence/editor-rocks.txt) · [가판 검사](river-basin-snow-market-evidence/editor-market.txt) · [기존 경로 재검사](river-basin-snow-market-evidence/editor-regression.txt)
- **사용자 테스트 대기.** 기본 `RiverBasin4km` 씬에서 평소 입력 장치로 `RB-SNOW-01` 여관 앞 `(3263, 192, 3259)`과 서쪽 공방 `(3216, 182, 3232)`의 처마·기단과 바위 간격을 본다. `RB-SNOW-02` 장터 `(3247, 181, 3225)`의 양쪽 가판과 우물을 오가며 진입면의 걸림과 카메라 끼임을 확인한다. 실패 시 항목 ID·위치·화면을 남긴다. Player·Addressables 빌드는 미수행이다. [월드 작업 위키](../wiki/world-art.md)

## 내성 본성과 실내 탐색

내성 문루의 두 측면을 기존 석조 성벽 모듈로 망루에 연결했다. 북쪽 외곽 성벽과 바위는 새 본성 외벽 밖으로 옮겨 실내에 돌출되던 부분을 정리했다. 기존 본채·예배당·병영이 놓였던 구역에는 약 53 × 39m, 최고 높이 약 39m의 고딕 본성을 배치했다. 문루에서 석재 오르막을 지나 중앙 홀에 도착하며, 좌우 아치로 두 방에 들어가고 양쪽 계단에서 6m 높이의 갤러리로 오를 수 있다.

열려 있던 씬에 미저장 변경이 있어 디스크 저장본을 기준으로 검토용 씬 두 개에 통합했다. [RiverBasin4kmSnowFortress.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4kmSnowFortress.unity)를 연 뒤 [SnowFortressCitadelReview.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/SnowFortressCitadelReview.unity)를 Additive로 연다. 검토용 월드는 복제 지형의 본성 부지만 조형했고 기존 적설 알파맵을 옮겼다.

Astra가 Blender MCP로 제작한 모델은 시각 메시 243,588삼각형과 전용 충돌 메시 7,700삼각형으로 구성됐다. 프리팹에 출입구와 천장 충돌, 실내 조명을 연결했다. [Blender 원본](../../ArtSource/WorldCities/SnowFortressCity/SnowboundCrownKeep_Traversal.blend) · [Unity 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowboundCrownKeep.prefab)

Editor 물리 검사에서 진입부와 홀 중앙 91/91, 양쪽 계단 각 62/62, 상층 갤러리 48/48의 지지면과 캡슐 여유를 확인했다. 양쪽 방 사이의 수동 직선 표본 일부는 기둥과 아치 벽을 만났다. 아치를 따라 우회하는 임시 NavMesh는 문루 밖–홀, 홀–서쪽 방, 홀–동쪽 방, 홀–상층 갤러리 4개 모두 `PathComplete`였다. 실내 천장 5곳에서 충돌을 확인했다. [Editor 검사 기록](snow-fortress-citadel-evidence/editor-checks.txt)

문루와 양쪽 성벽 · 내성 조감 · 중앙 홀 · 방 · 상층 갤러리

카메라 가림 규칙 EditMode 테스트는 8/8을 통과했다. 실제 TPS 입력과 카메라 체감, 미술 인수는 사용자 테스트 대기다. LOD, 런타임 NavMesh 베이크, 프레임 비용 측정, 정규 월드 등록은 미수행이다.

## 성곽 도시 재구성

사용자가 이전 블록아웃의 규모와 미술 품질을 불합격으로 판정했다. 새 버전은 설산 아래 사면 약 187 × 207m를 하나의 성곽으로 감싸고, 남문과 북동 내성 사이에 시가지 건물 56동을 배치했다. 남문 대로는 시장 광장과 서쪽 주거가, 동쪽 작업 구역을 지나 내성 문루로 오른다. 당시 보존했던 폐성은 이후 기본 씬에서 제거했다. [현재 상태](#서쪽-골목-옛-폐성-제거)

[RiverBasin4km.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 [SnowFortressCity.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/SnowFortressCity.unity)를 Additive로 열면 확인할 수 있다. [SnowFortressCityRegion.asset](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/SnowFortressCityRegion.asset)에 도시의 포석·석축·적설 메시와 미리보기 지역 정보를 저장했다.

ShadeCastle의 기와지붕과 석재 외곽 성벽, 던전 키트의 고딕 내성 모듈을 사용했다. 남문과 내성 문루의 좌우를 석축으로 받치고, 건물마다 터의 지면 높이에 맞춰 개별 석축을 설치했다. 시장 두 줄에 가판대·우물·화로를 놓고 작업 구역에 수레·목재·통을 배치했다. 지붕·망루에는 적설을 얹고 성벽 주변에 바위와 침엽수를 두었다.

Unity Editor에서 대로·골목·광장 7곳의 중앙 보행 표본 276개를 확인했다. 지지면 누락과 캡슐 겹침은 각각 0개였다. 남문·내성 문루의 통과 높이에서 가로 표본 17개씩이 열려 있었고, 임시 NavMesh에서 남문 접근–시장, 시장–서쪽 골목·동쪽 골목·내성 마당 4개 경로가 연결됐다. 주요 길의 최대 표본 경사는 36.7°다. [Editor 검사 기록](snow-fortress-city-evidence/editor-checks.txt)

문루·주거·작업장·성벽 부품의 가림 규칙을 보강했다. `CameraOccluderNameRulesTests` EditMode 8/8을 통과했다.

Unity 조감 · 남문 · 시장 · 주거 골목 · 내성

실제 라온 조작, 카메라 체감, 미술 인수는 사용자 테스트 대기다. 건물 내부·NPC·전투 콘텐츠와 정규 월드 등록·성능 계측은 미수행이다.

## 이전 블록아웃 기록

아래 씬과 검사 결과는 사용자 지적을 받았던 이전 버전의 비교 자료다.

### 이전 씬을 Unity에서 열기

[RiverBasin4km.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)를 열고 [SnowFortressBlockout.unity](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/SnowFortressBlockout.unity)를 Additive로 연다. RiverBasin4km를 활성 씬으로 두면 기존 플레이어, 지형, 조명, 안개 설정을 함께 사용한다. [SnowFortressRegion.asset](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/SnowFortressRegion.asset)은 기존 MapRegionInfoSO를 사용한 미리보기 지역 설명과 동선 메시다. 정규 월드 스트리밍과 지도 등록은 후속 단계에 해당한다.

기존 폐성은 첫 전망대로 두고, 북동쪽 사면에 석교와 두 층의 성채를 놓았다. 설계서의 180 × 220m는 초기 제안이다. 기존 사면의 높이와 폐성에서의 시야를 기준으로 안뜰 발판 62 × 28m, 정상 발판 45 × 51.4m를 사용했다. 정상은 쉼터보다 약 108m 높다. 교량은 경사면 길이 64.2m, 폭 7m, 기울기 약 37.4°다. 교량은 폭을 확보했지만 경사가 가파르므로 실제 플레이에서 감속과 카메라 시야를 확인해야 한다.

| 지점 | Unity 좌표 X / Y / Z | 구성 |
|---|---|---|
| 산기슭 쉼터 | 3240 / 173.2 / 3190 | 경비소·병영과 성채 조망 |
| 숲 전투 터 | 3227 / 185.8 / 3248 | 침엽수 사이 주 경로와 동쪽 갈림길 |
| 폐성 전망대 | 3215 / 196.5 / 3303 | 선택 경로가 주 경로에 합류하고 교량이 드러나는 지점 |
| 교량 시작 | 3215 / 201 / 3311 | 석재 상판·난간 |
| 성문 | 3250 / 240 / 3348 | 개방 아치, 망루 두 개, 안뜰과 병영 |
| 정상 광장 | 3257 / 281 / 3409 | 주탑과 측면 하산로 |

던전 키트의 기존 문루·성벽·망루·본채·병영·예배당과 Idyllic Fantasy Nature 침엽수 프리팹을 재사용했다. 보행 구조의 이름은 기존 카메라의 `WB_P04_Road_`와 `WB_P04_Bridge_` Solid 규칙을 따른다. 기존 RiverBasin 지형, Toon Fog World, 카메라와 플레이어를 함께 사용한다. AI 점검에는 충돌체 기반의 임시 Unity NavMesh를 사용했다.

### 이전 검증

- Unity Editor에서 앵커 6개 접지 확인. 정상 경사로 356/356 지지면·중앙 캡슐 여유 확인. 교량과 하산 경사로 두 구간 각각 19/19 지지면, 캡슐 겹침 0개. 성문 개구부 가로 21개 표본에서 차단 0개.
- 임시 NavMesh에서 교량 시작–성문 안쪽, 성문 안쪽–정상 경사로 시작, 경사로 시작–정상 광장의 경로가 모두 `PathComplete`였다. 첫 구간의 전체 도달성 확인과 교량 상판의 물리 표본 검사를 수행했다. NavMesh가 교량을 끝까지 밟는 경로와 런타임 베이크는 별도 확인이 필요하다. [Editor 검사 기록](snow-fortress-evidence/editor-checks.txt)
- 55° 고정 카메라로 조감과 각 접근 지점의 실루엣을 확인했다. 화면은 블록아웃 기준이다. [조감](snow-fortress-evidence/overview.jpg) · [쉼터](snow-fortress-evidence/village.jpg) · [폐성](snow-fortress-evidence/ruins.jpg) · [교량](snow-fortress-evidence/bridge.jpg) · [정상](snow-fortress-evidence/summit.jpg)
- Editor Play 진입 전 검사에서 열려 있는 RiverBasin4km의 미저장 변경을 확인했다. 실제 입력으로 교량·성문·정상을 왕복하는 검증, 전투 카메라, 미술 인수는 사용자 테스트 대기다.

### 이전 계획에서 남은 제작

산기슭 마을의 NPC·보급, 숲 전투와 동굴 우회로, 안뜰 전투, 보스, 귀환 숏컷의 개방 조건을 구현해야 한다. 현재 동쪽 선택로와 하산 경사로는 공간 연결을 먼저 확인하기 위한 배치다. 지형 접합과 성채 외벽·적설·조명·날씨 아트 패스, LOD와 청크 등록, 60fps 목표 측정은 미수행이다. Player·Addressables 빌드는 미수행이다.

## 얼음 궁전과 노천 얼음 광산

RiverBasin4km의 성채 도시 프리팹에 본성 외벽·장미창·지붕·첨탑용 얼음 재질과 성 양옆의 채굴터 6곳을 적용했다. 채굴터마다 기존 Crystal1 메시를 사용한 빙정 5개와 Farmlands 광차 및 궤도 한 조를 배치했다. 광산은 경관용이다. Unity에서 저장된 프리팹과 열린 월드의 빙정 메시·외벽 재질 연결을 대조했다. [변경 전](snow-fortress-citadel-evidence/ice-before.jpg) · [궁전 정면](snow-fortress-citadel-evidence/ice-palace.jpg) · [채굴장](snow-fortress-citadel-evidence/ice-mine.jpg). 실제 TPS 이동·카메라와 미술 인수는 사용자 테스트 대기다.

## 얼음 궁전 외관 모델 교체

직전 색상 패스에서 지적된 박공 틈과 앞 문루의 재질 차이를 기준으로 본성 외관을 교체했다. Blender MCP에서 기존 출입구와 실내 치수를 기준으로 새 접힌 지붕, 첨탑 7기, 결정 부벽, 장미창과 뾰족아치 창을 제작했다. 기존 외관 렌더러를 끄고 새 FBX를 연결했다. 기존 보행 충돌·계단·가구는 기존 인스턴스를 사용한다. [Blender 원본](../../ArtSource/WorldCities/SnowFortressCity/GlacierCrownKeep.blend) · [외관 작업 화면](../../ArtSource/WorldCities/SnowFortressCity/GlacierCrownKeep_Exterior.png)

ImageGen 얼음 텍스처의 균열·기포에서 색, 노멀, 높이 맵을 구성했다. 몸체, 서리 낀 모서리, 창의 광택과 표면 무늬 크기를 달리했다. 앞 문루와 망루를 포함한 성벽 렌더러 45곳에 서리 낀 석재와 얼음 마감을 적용하고 결정 장식 6개를 추가했다. [Unity 모델](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/GlacierCrownKeep.fbx) · [ImageGen 표면 원본](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/GlacierInterior.png)

Blender 재임포트 검사에서 두께 0.72m의 지붕을 1m 격자 1,053곳 모두에서 검출했다. 비매니폴드 모서리는 0개였다. Unity 편집 화면에서 동일 정면 구도, 비스듬한 지붕, 문루 전면과 홀 천장을 촬영했다. [직전 정면](snow-fortress-citadel-evidence/ice-palace.jpg) · [교체 후 정면](snow-fortress-citadel-evidence/ice-rebuilt-front.jpg) · [지붕](snow-fortress-citadel-evidence/ice-rebuilt-roof.jpg) · [앞 문루](snow-fortress-citadel-evidence/ice-rebuilt-door.jpg) · [홀 천장](snow-fortress-citadel-evidence/ice-rebuilt-ceiling.jpg). 실제 TPS 조작과 광량·반사에 대한 미술 인수 및 성능 계측은 사용자 테스트 대기다.

## 얼음 광학 셰이더

본성 몸체·서리 결정·흰 모서리·창과 앞 성벽 석재 2종에 [궁전 전용 URP 셰이더](../../Assets/06.Shaders/Environment/GlacierIce.shader)를 연결했다. 월드 좌표에서 얕은 균열과 깊은 기포층을 서로 다른 방향으로 읽고 굴절 방향에 따라 샘플 위치를 이동한다. 표면에서는 시선각에 따른 환경 반사와 태양광 하이라이트를 계산한다. 벽은 불투명 깊이를 기록한다. 창 너머 배경의 실시간 굴절은 구현 범위에 포함하지 않았다.

Unity PC 렌더러의 GPU Resident Drawer용 DOTS 인스턴싱 변형을 적용한 뒤 정면과 문루, 첨탑 측면을 촬영했다. [직전 정면](snow-fortress-citadel-evidence/ice-rebuilt-front.jpg) · [셰이더 교체 후 정면](snow-fortress-citadel-evidence/ice-optics-front.jpg) · [문루 근접](snow-fortress-citadel-evidence/ice-optics-gate.jpg) · [장미창 사선](snow-fortress-citadel-evidence/ice-optics-facet.jpg). 실제 TPS 이동 중 반사 품질과 프레임 시간은 사용자 테스트 대기다.

## 반복 빙정과 첨탑 조형 교체

채굴터 여섯 곳의 기존 송곳형 빙정 30개를 제거하고 Blender MCP로 제작한 층상 판빙, 전단 절벽, 계단식 채굴면, 밑이 파인 얼음턱을 배치했다. 각 지점에서 설면 높이와 기울기를 측정하고 광차 주변 충돌체와 겹치는 후보를 제외했다. 같은 전단 절벽을 쓴 두 곳은 크기와 방향이 다르다. 앞 성벽의 기존 부채꼴 결정 장식 6개는 비활성화했다. 본성 첨탑 7기에서는 바깥 뿔을 없애고 높이와 상부 단면을 달리했다. 정문 왼편에는 갈라진 날개벽을, 오른편에는 낮게 내려오는 층상 빙폭을 연결했다.

[Blender 원본](../../ArtSource/WorldCities/SnowFortressCity/Glacier_FractureWorkshop.blend) · [노두 네 종류](../../ArtSource/WorldCities/SnowFortressCity/Glacier_QuarrySet_Review.png) · [본성 조형](../../ArtSource/WorldCities/SnowFortressCity/Glacier_FractureKeep_Review.png). Blender에서 FBX 5개를 재임포트해 신규 메시 6개의 UV와 비매니폴드 모서리 0개를 확인했다. Unity에서 FBX 임포트 배율을 보정한 뒤 저장본의 월드 크기와 기존 송곳 비활성·제거 여부를 확인했다. [이전 접근 구도](snow-fortress-citadel-evidence/ice-outcrops-before.jpg) · [같은 카메라에서 본 저장 월드](snow-fortress-citadel-evidence/ice-outcrops-after.jpg). 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다.

## 무료 눈더미와 빙폭 배치

성문 오른쪽 망루 기단 앞에 Vinish.dev의 Snowdrift를 놓고, 채굴터 2의 얼음턱을 같은 제작자의 Frozen Waterfall로 교체했다. Blender에서 원본 GLB를 FBX로 변환했다. Unity에서 해당 사면의 높이와 경사에 맞춰 밑동을 낮추고, 눈과 얼음 재질을 설산 팔레트에 맞췄다. 망루 기단과 눈 사이의 직선은 일부 남아 있다. [GLB 원본과 크레딧](../../ArtSource/WorldCities/SnowFortressCity/Vinish/CREDITS.md)

Unity에서 모델 두 개의 활성 상태와 재질을 확인하고 동일한 사선에서 촬영했다. 두 모델은 경관용이다. [배치 전](snow-fortress-citadel-evidence/ice-vinish-before.jpg) · [배치 후](snow-fortress-citadel-evidence/ice-vinish-after.jpg). 실제 TPS 이동과 미술 인수는 사용자 테스트 대기다.
