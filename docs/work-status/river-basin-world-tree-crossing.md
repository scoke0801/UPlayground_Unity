# RiverBasin 세계수 계곡 횡단

[동선 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_TREE_CROSSING.md) · [월드와 아트 위키](../wiki/world-art.md)

## 현장 실측

Unity MCP에서 `RiverBasin4km` 프리뷰가 열린 Edit Mode 상태를 확인했다. 광장 세계수의 배치점은 `(1252, 58.92, 2308)`이다. 북쪽 골은 `Z=2332`에서 지면 높이 약 `58.5m`, `Z=2356`에서 `56.7m`다. 기존 상부 회랑은 `Z=2328`에서 높이 약 `69.5m`에 놓여 있어 갈림에서 뻗는 새 가지길의 상판을 그 아래에 설계했다. 새 길의 전후 접속점, 회랑과의 여유, 다리와 저장 상태는 제작 후 검증한다.

작업 전 프리뷰 씬 복사본은 `output/harness/20261208-215323-b89a2e1a/RiverBasin4km.before.unity`다. Astra 아티스트가 모델 원본과 ImageGen 재질을 제작하고 리드가 지형과 Unity 통합을 맡는다.

## 모델과 지형 제작

Astra가 Blender MCP 백그라운드 엔드포인트에서 세계수 보행 가지, 수문 차양·조작 바퀴, 경첩식 정비 다리를 제작했다. Blender에서 최종 가지의 시각 메시 22,024 tris, 보행 메시 696 tris와 UV를 확인했다. 차양과 조작 바퀴는 25,160 tris, 정비 다리는 16,524 tris다. ImageGen으로 생성한 수피 알베도를 Blender와 Unity 수피 재질에 연결했다. [Blender 원본과 제작 스크립트](../../Tools/RiverBasinWorld/WorldTreeCrossing) · [Unity 가져오기 폴더](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/WorldTreeCrossing)

북쪽 골은 기존 지형 타일 `Terrain_2_4_WorldTreeBasin`에서 복제한 타일에 조형했다. 높이 표본 982개를 바꾸고 새 수면 아래 수목 8그루와 가지길 시야를 가리던 수목 11그루를 복제 타일에서 정리했다. 고정 카메라로 갈림에 걸리는 잎을 확인하고, 세계수의 새 파생 수관 메시에서 해당 범위만 네 LOD에 맞춰 정리했다. 물가에 기존 EastLands 바위를 배치했고 석축 면은 마을의 돌 부재와 재질을 사용했다. [Unity 저작 스크립트](../../Tools/RiverBasinWorld/WorldTreeCrossingUnity)

## Unity 프리뷰 반영과 검증

광장 뿌리에서 출발해 본길 또는 짧은 낙하 가지를 거쳐 맞은편 수문 마루로 건너간다. 수문 조작대는 기존 조사 입력을 통해 저장 플래그를 기록하고, 회전이 끝나면 다리 상판 충돌을 켜고 양안 차단막을 해제한다. 불러오기에서는 플래그에 맞는 회전과 충돌 상태를 복원하도록 연결했다. [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) · [조작대 코드](../../Assets/02.Scripts/Gameplay/World/DrawbridgeInteractable.cs)

Editor 검사에서 본길 657, 낮은 가지 117, 석단 195, 내려온 다리 198개 표본의 지지면 누락과 보행 캡슐 겹침이 각각 0건이다. 수면 높이 판정은 54.65m이며 누락 스크립트·빈 메시·셰이더 오류는 0건이다. 이 검사는 다리 자세와 충돌체를 직접 전환했다. 정규 WorldBuilder 재생성과 출시 빌드는 미수행이다. [Editor 검사 원본](river-basin-world-tree-crossing/editor-checks.txt) · [조감 전](river-basin-world-tree-crossing/overview-before.jpg) · [조감 후](river-basin-world-tree-crossing/overview-after.jpg) · [광장](river-basin-world-tree-crossing/plaza.jpg) · [갈림길](river-basin-world-tree-crossing/fork.jpg) · [맞은편 수문](river-basin-world-tree-crossing/bough.jpg) · [귀환 다리](river-basin-world-tree-crossing/return.jpg)

## 사용자 테스트 대기

`RiverBasin4km`에서 세계수 광장 `(1259, 59, 2302)` 부근부터 사용하는 입력 장치로 확인한다. 저장 항목은 테스트용 저장에 기록한다.

| ID | 실행과 기대 결과 |
|---|---|
| WT-C01 | 광장에서 노란 깃발과 접힌 다리를 찾고 뿌리로 진입한다. 안내 없이 오르는 길이 보이고, 줄기를 오를 때 카메라가 회랑이나 기존 가지에 밀려도 다음 발판을 읽을 수 있다. |
| WT-C02 | 본길을 한 번, 낮은 가지로 내려서는 길을 한 번 진행한다. 두 경로에서 건넘 가지에 도달하고 다리 없이 맞은편 마루에 닿는다. |
| WT-C03 | 수문 바퀴를 조사한다. 다리가 내려가고 광장까지 걸어서 돌아온다. 닫힌 상태는 양쪽에서 진입할 수 없어야 한다. |
| WT-C04 | 다리를 연 뒤 저장하고 불러온다. 상판 자세가 열림 상태이고 귀환 보행과 충돌이 유지된다. |

결과는 `ID / 통과·실패·미수행 / 입력 장치와 위치 / 증상 또는 화면`으로 남긴다. 실제 조작, 저장·불러오기, 미술 인수는 사용자 테스트 대기다.

## 수문 기단 재작업

사용자가 지적한 수문 아래의 수직 직육면체와 넓은 평판이 마을의 축척에서 과하게 두드러졌다. 상자 렌더를 걷어낸 자리에 마을에서 쓰는 EastLands 암벽·이끼 바위·판석을 맞물려 배치했다. 수문 아래에는 작은 돌마루만 보이게 하고 계단 중간참과 디딤판 아래에도 받침 암반을 댔다. 수문과 다리, 석단의 접속 높이에 쓰던 보행 충돌은 유지했다.

Unity의 GPU Resident Drawer에 이전 기단이 남아 있어 렌더 캐시를 재초기화한 뒤 검수했다. 파이프라인 설정 변경 없이 저장한 씬을 확인했다. [재작업 전](river-basin-world-tree-crossing/sluice-bank-before.jpg) · [재작업 후 같은 각도](river-basin-world-tree-crossing/sluice-bank-after.jpg) · [수문과 석단 조감](river-basin-world-tree-crossing/sluice-bank-detail.jpg) · [가지 위 접근](river-basin-world-tree-crossing/sluice-approach-after.jpg) · [배치 스크립트](../../Tools/RiverBasinWorld/WorldTreeCrossingUnity/refine-sluice-bank.cs.txt)

## 나무 사이 회랑과 석단 지지대

사용자 이미지에 표시된 수관 동선을 동쪽의 차양 마루, 높은 회관, 염색 작업장으로 계획했다. 기존 북쪽 전망대의 상판은 70.00m, 중앙 회관 전망대의 상판은 69.00m다. 두 전망대 동쪽의 난간과 세로 살이 신규 연결부를 막는 것을 Play Mode의 읽기 전용 충돌 조회에서 확인했다. 새 회랑과 통하는 폭만 열고 나머지 난간은 기존 잎무늬 모듈로 재구성한다. 가장 높은 회관 마루는 80.3m로 설정했다.

Astra가 Blender MCP에서 뿌리 달린 나무 지지대를 만들었다. 폭 2.473m, 높이 5.001m, 2,650 tris, 밑동 피벗을 확인했으며 이전 ImageGen 수피를 다시 사용했다. 계단참과 계단 하부에 지지대 세 개를 넣고 계단참 상면은 기존 마을의 목재 널판을 적용했다. [Blender 원본](../../Tools/RiverBasinWorld/ElfCanopyRevision/ElfCanopyFork.blend) · [지지대 미리보기](../../Tools/RiverBasinWorld/ElfCanopyRevision/Blender-Front.jpg) · [Unity 배치 스크립트](../../Tools/RiverBasinWorld/WorldTreeCrossingUnity/elf-canopy.cs.txt)

Edit Mode에서 북쪽 전망대 → 솔잎 차양 → 수관 회관 → 염색 작업장 → 중앙 회관 전망대가 이어지도록 배치했다. 기존 마을의 청록 지붕·잎무늬 난간·등불을 재사용했다. 회랑이나 마루에 깊게 걸린 수목 11그루를 파생 지형 타일에서 길 바깥으로 옮겼다. 기존 높이맵과 수목 개체 수는 같다. [수관 정리 스크립트](../../Tools/RiverBasinWorld/WorldTreeCrossingUnity/clear-elf-canopy.cs.txt)

수관 순환로와 각 마루 사이 통행 표본 1,161개에서 지지면 누락과 보행 캡슐 간섭은 각각 0건이다. 앞서 제작한 세계수 횡단·석단·도개교의 1,167개 표본도 다시 검사했다. Unity 고정 카메라에서 계단참 하부와 수관 회관의 시야를 확인했다. 실제 TPS 순환·가림과 미술 인수는 사용자 테스트 대기다. [새 수관 회랑 검사](river-basin-world-tree-crossing/elf-canopy-checks.txt) · [계단참 목재 구조](river-basin-world-tree-crossing/stair-timber-final.jpg) · [수관 마을 조감](river-basin-world-tree-crossing/canopy-east-final.jpg) · [높은 회관 접근](river-basin-world-tree-crossing/canopy-eye-final.jpg)

### 회랑 굽이 이음새

사용자 화면처럼 회랑이 꺾이는 곳에서 직사각형 널판과 난간 끝이 제각각 벌어졌다. 네 연결 구간의 각 이음에서 앞뒤 널판과 난간이 동일한 모서리 좌표를 사용하게 다시 배치했다. 기존 마루에 들어가는 곳은 발밑 판이 조금 물리게 했고 통행 입구는 비웠다. 기존 충돌면으로 보행 1,161표본을 다시 검사했고, 렌더 바닥의 다섯 가로 위치를 별도로 확인해 4,355표본에서 단절이 0건이었다. [같은 각도 수정 전](river-basin-world-tree-crossing/canopy-joint-2-before.jpg) · [수정 후](river-basin-world-tree-crossing/canopy-joint-2-final.jpg) · [시각 바닥 검사](river-basin-world-tree-crossing/elf-canopy-joinery-checks.txt) · [이음새 저작 스크립트](../../Tools/RiverBasinWorld/WorldTreeCrossingUnity/join-elf-canopy.cs.txt)

### 엘프 마을 생활 시설

수관 회랑 접점의 지면과 기존 난간을 실측하고, 상층에는 촌장의 집, 의뢰소, 아이템샵, 주민 집을, 개울 가까운 지상에는 대장간을 배치하는 구성을 잡았다. Astra가 Blender MCP에서 건물 5채의 껍질·지붕·바닥·가구를 나눠 저작했다. 이전 ImageGen 수피와 마을의 목재·청록 지붕 재질을 재사용한다. [Blender 원본 및 제작 코드](../../Tools/RiverBasinWorld/ElfCivicBuildings) · [Unity 배치 스크립트](../../Tools/RiverBasinWorld/ElfCivicBuildings/place.cs.txt)

RiverBasin4km 프리뷰에 생활 시설 5채를 저장했다. 촌장의 집은 의전석과 긴 탁자, 의뢰소는 게시판과 접수대, 아이템샵은 진열 선반과 판매대, 대장간은 화덕과 모루, 주민 집은 침상과 식탁을 배치했다. 상층 건물은 회랑에서 마루를 건너 들어가며 증축 마루 아래에 갈래나무 지지대를 댔다. 기존 오르막과 겹친 마루 돌출부를 줄였고 실내를 가린 수목과 대장간 바닥의 잔풀을 정리했다. [현장 배치 보정](../../Tools/RiverBasinWorld/ElfCivicBuildings/refine.cs.txt) · [기존 경사로 여유 높이 보정](../../Tools/RiverBasinWorld/ElfCivicBuildings/clear-ramp-headroom.cs.txt)

Unity Edit Mode에서 건물 진입 표본 492개와 기존 회랑 표본 1,161개를 확인했다. 지지면 누락과 보행 캡슐 간섭은 모두 0건이다. 실제 TPS 통행과 미술 인수는 사용자 확인 대기다. 이번 배치는 공간과 소품까지이며 거래와 의뢰 기능은 미연동이다. [건물 진입 검사](river-basin-world-tree-crossing/elf-civic-checks.txt) · [기존 회랑 회귀 검사](river-basin-world-tree-crossing/elf-civic-canopy-checks.txt)

**메시 파일 분리.** Git의 100MB 제한 때문에 `ElfCivicDecks`·`ElfCanopyDecks`·`ElfCanopyJoinery` 메시를 파일 하나에 메시 하나씩으로 나눴다. 주 메시는 원래 파일에, 나머지는 같은 이름의 하위 폴더에 있다. 씬이 참조하지 않던 `ElfCanopyJoined_Rail_LOD0~2`는 삭제했다. 메시 본문 일치와 씬 참조 23건은 파일 검사로 확인했고, Unity 화면 확인은 미수행이다. `ElfCanopyDecks`의 원본 난간·널판 LOD0~2(약 113MB)는 비활성 오브젝트에만 연결돼 있으며, 합친 메시를 다시 만드는 원본이라 보존했다. 위 `place`·`elf-canopy`·`join-elf-canopy` 스크립트를 다시 실행하면 합친 대용량 파일이 다시 생기므로 재분리가 필요하다.

[마을 조감](river-basin-world-tree-crossing/civic-placed-overview.jpg) · [촌장의 집](river-basin-world-tree-crossing/civic-placed-chief-front.jpg) · [의뢰소 실내](river-basin-world-tree-crossing/civic-placed-commission-inside.jpg) · [아이템샵 실내](river-basin-world-tree-crossing/civic-placed-shop-inside.jpg) · [대장간 실내](river-basin-world-tree-crossing/civic-placed-smithy-inside.jpg) · [주민 집 실내](river-basin-world-tree-crossing/civic-placed-home-inside.jpg)
