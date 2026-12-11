# 환경 에셋 카탈로그

환경 오브젝트를 배치·교체할 때 프리팹 경로와 외형을 찾아보는 시각 목록이다. 2026-11-21 작성.

- 진입점: [카탈로그 목차](../asset-catalog/index.html)
- 재생성 도구·절차: [Tools/AssetCatalog](../../Tools/AssetCatalog/README.md)
- 위키: [월드와 아트](../wiki/world-art.md#정본과-지침)

## 구성

| 페이지 | 개수 | 내용 |
|---|---|---|
| [tree.html](../asset-catalog/tree.html) | 270 | 나무·고사목·그루터기·통나무·줄기·가지·묘목, 베인 나무 상태(`TreeRemnant_*`) |
| [plant.html](../asset-catalog/plant.html) | 349 | 덤불·꽃·풀·작물 |
| [rock.html](../asset-catalog/rock.html) | 167 | 바위·돌·절벽·결정·지형 조각 |
| [structure.html](../asset-catalog/structure.html) | 326 | 건물·벽·울타리·다리·사당·계단 |
| [prop.html](../asset-catalog/prop.html) | 859 | 소품·기타 |
| [dungeon.html](../asset-catalog/dungeon.html) | 1,205 | Fantastic Dungeon Pack·Underworld·프로젝트 던전 키트 |

합계 3,176개. 항목마다 외형 캡처·이름·프리팹 경로·크기(m)·LOD0 삼각형 수가 있고 경로를 클릭하면 복사된다. 팩별로 묶여 있으며 검색창으로 이름·경로를 거른다. 카테고리는 이름·경로 기반 자동 분류라 일부 오분류가 있다.

## 범위와 한계

- 대상은 `Assets/` 아래 환경·소품·자연물·건물 계열 프리팹이다. 캐릭터·UI·VFX·무기·FX·임포스터·빌보드·콜리전은 제외했다.
- 제외: 레거시 외형으로 판단된 PoorVillage `Terrain_DeadTree`(사용자 지시). 후속 `Terrain_DeadTree_Organic`은 별도 모델이며([작업 상태](organic-dead-tree.md)) 이 카탈로그에는 들어 있지 않다.
- 캡처하지 못한 44개: 렌더러 없음(카메라·파티클·컨트롤러), 수백 m 크기(배경 산·강), 통짜 씬 프리팹(던전·농가 `FarmHouse` 등). 목록은 [skipped.txt](../asset-catalog/skipped.txt).
- 빈 캡처 7개: 던전 `Stairs_01_BotCap_3`·`_3_half`·`_4`·`_4 1`·`_4_half`, 농장 `PumpkinMedium_01_Growth`·`PumpkinYellow_01_Growth`. 앞뒤 어느 방향에서도 그려지지 않는다. 앞면 culling이나 런타임 전용 셰이더로 추정하며 원인은 확인하지 않았다.
- 캡처는 LOD0만, 동일 각도·조명으로 찍었다. 조명은 인게임 낮 시간대를 복제했다(아래). 실제 플레이 화면과 같지는 않다. 시각·날씨·지역 보정, 지형 위 그림자, 월드 툰 셰이더의 전역 값은 반영하지 않았다. 색감·미술 판단의 근거로 쓰지 않는다.

## 조명 (2026-11-21 재촬영)

초기 캡처는 에디터 미리보기 기본 조명이라 어두웠다(사용자 지적). 임시 additive 씬에 인게임 값을 복제해 실제 URP 카메라로 다시 찍었다.

- 태양: `WorldLightingController`의 `time01=0.38` 키프레임(세기 1.05, 색 1/0.92/0.82, 고도 46.8°, 방위 30°), 소프트 섀도.
- 하늘·앰비언트: `LakeVillageWorld` 씬의 Skybox 모드와 `DaySky_Clear.mat`, 앰비언트 세기 0.95.
- 포스트프로세싱: 같은 씬이 쓰는 `LakeAtmosphere.asset`(Bloom·ColorAdjustments).
- 안개는 껐다. 켜면 수백 m짜리 절벽·산이 안개에 묻혀 빈 이미지가 된다.
- 정오(`0.5`)는 태양이 머리 위라 옆면이 어두워 쓰지 않았다. 다른 시간대가 필요하면 [재생성 절차](../../Tools/AssetCatalog/README.md#인게임-조명-기준)의 값을 바꿔 다시 찍는다.
- 이 목록은 2026-11-21 시점 에셋 기준이다. 팩 추가·삭제·프리팹 교체 후에는 재생성한다.

## 검증

- 수행: 렌더링 3,176건 완료 후 인게임 조명으로 전량 재촬영, 파일 크기(2.6KB 미만)로 빈 캡처 검출, 재촬영에서 새로 빈 61건 중 54건을 안개 해제·반대 방향 촬영으로 복구, 시험 4건과 던전 벽·절벽·베인 나무·그루터기 등 일부를 눈으로 확인. 촬영 후 Editor는 원래 씬·미변경(dirty=false) 상태로 복구된 것을 확인.
- 실패한 방법: 전경 픽셀 비율로 빈 이미지를 걸러내려 했으나 빈 이미지를 놓쳤다(포스트프로세싱 때문으로 추정). 파일 크기 기준으로 대체했다.
- 미수행: 나머지 캡처의 개별 육안 확인, 카테고리 오분류 전수 점검, 링크 클릭 동작의 브라우저 확인.
- 발견된 원인(재생성 시 주의): 비동기 셰이더 컴파일 중 첫 렌더가 빈 이미지가 된다. 루트가 비활성인 프리팹(`TreeRemnant_*`)은 활성화해야 보인다. 한쪽 면만 그려지는 벽은 반대 방향에서 찍어야 한다.

## 보존 결정

`output/`은 임시 폴더라 정리될 수 있어 결과물을 `docs/asset-catalog/`에 두었다. 이미지 약 18MB(JPG 3,176장)이므로 Git에 올릴지는 사용자 결정이며 커밋하지 않았다.
