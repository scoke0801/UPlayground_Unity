# 월드와 아트

[동양풍 쌍검 암살자](../work-status/twin-swords.md) · Tripo 4종 생성 후 [기본형과 헤어 조립 r003 검수본](../../ArtSource/Characters/TwinSwords/Modular/04_review/r003/index.html) 작성까지 진행하고 중단. 사용자 미술 검수 대기. 의상 제작·리깅·Unity 적용 전.

작업별 **현재 판정 한 줄**과 상태 문서 링크만 둔다. 단계별 경과·수치·전후 화면·재현 절차는 상태 문서에 있다. 2026-12-11까지 이 페이지에 누적된 작업 기록 원문은 커밋 `fcb56f6a`의 이 파일에서 볼 수 있으며 현재 지시로 쓰지 않는다.

**공통 판정:** 아래 대부분의 항목은 저장본 정적 검사(보행 표본·NavMesh·충돌·참조)까지 확인했고, 실제 TPS 통행·카메라·미술 인수는 `사용자 테스트 대기`다. 정적 검사 통과를 미술·플레이 인수로 승격하지 않는다.

## 정본과 지침

| 주제 | 문서 |
|---|---|
| 소품과 드롭 모델 | [소품 제작과 다각도 촬영](../../.claude/skills/uplayground-environment-assets/references/props.md) · [드롭 선택 재생성](../../.claude/skills/drop-item-world-model/SKILL.md) · [물약·그물추·자루 검증](../work-status/icon-review.md) |
| 맵 설계·환경 배치 검수 | [오픈월드 맵](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md) · [환경 배치 검수 기준](../../Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md#환경-배치-검수-기준) · [NPC·적·포털 배치 도구](../../Assets/docs/guide/MAP_PLACEMENT_TOOL_GUIDE.md) |
| 지형·수계 | [지형 저작](../../Assets/docs/guide/WORLDBUILDER_TERRAIN_AUTHORING_GUIDE.md) · [수계 저작](../../Assets/docs/guide/WORLDBUILDER_WATER_AUTHORING_GUIDE.md) · [지형·물 아트 교훈](../../Assets/docs/guide/TERRAIN_WATER_ART_LESSONS.md) |
| 거점·도로·교량 | [월드 계획 저작](../../Assets/docs/guide/WORLDBUILDER_PLANNING_AUTHORING_GUIDE.md) · [도로 제작·품질 검증](../전달용/world_road/world_road_generation_guidelines.html) · [카메라 가림 체크리스트](../../Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md) · [건물 충돌과 캐릭터 근접 페이드](../work-status/camera-proximity.md) EditMode 32개 통과, 프리팹 5종·GPU 평면 확인. TPS 사용자 테스트 대기 |
| 식생·소품 배치 | [바이옴·식생·동굴](../../Assets/docs/guide/WORLDBUILDER_ECOLOGY_AUTHORING_GUIDE.md) · [자동 배치와 Override](../../Assets/docs/guide/WORLDBUILDER_PLACEMENT_AUTHORING_GUIDE.md) |
| 발행·스트리밍 | [Bake·발행](../../Assets/docs/guide/WORLDBUILDER_BAKE_AUTHORING_GUIDE.md) · [청크 스트리밍](../../Assets/docs/guide/WORLDBUILDER_STREAMING_AUTHORING_GUIDE.md) |
| 신규 3D 오브젝트·건물 | [3D 오브젝트 제작](../../Assets/docs/guide/WORLD_OBJECT_PRODUCTION_GUIDE.md) · [환경 에셋 스킬](../../.claude/skills/uplayground-environment-assets/SKILL.md) · [소품 곡면 검수](../../.claude/skills/uplayground-environment-assets/references/production.md#소품시설물) · [건물 근접 검수](../../.claude/skills/uplayground-environment-assets/references/buildings.md) · [유기체 모델링](../../.claude/skills/organic-modeling-quality/SKILL.md) |
| 액터 외형·애니메이션 | [액터 아트 스킬](../../.claude/skills/uplayground-actor-art/SKILL.md) ([근거](../work-status/actor-art-skill.md)) · [T포즈 몸체 동작 검사와 의상 레이어](../../.claude/skills/uplayground-character-production/SKILL.md#기본-몸체와-의상-레이어) 절차 반영 · [헤어 전용 4면도](../../.claude/skills/uplayground-character-production/SKILL.md#헤어-전용-4면도) 절차 반영 · [리토폴로지 시 얼굴 외형과 인상 보존](../../.claude/skills/uplayground-character-production/references/topology.md#얼굴-외형과-인상-보존) · [Humanoid 제작과 모션 비교](../../.claude/skills/uplayground-character-production/references/review.md#humanoid-제작과-대상-모션-비교) |
| FX | [uplayground-vfx 스킬](../../.claude/skills/uplayground-vfx/SKILL.md) ([설치·검증](../work-status/uplayground-vfx-skill.md)) |
| 기존 에셋 찾기 | [환경 에셋 카탈로그](../asset-catalog/index.html) 3,176개(LOD0·고정 조명 캡처라 미술 판단 근거 아님) · [범위·한계](../work-status/asset-catalog.md) · [재생성](../../Tools/AssetCatalog/README.md) |
| 월드 툰 셰이더 | [통합 계약](../../Assets/docs/design/world-art/environment/WORLDTOON_EXISTING_INTEGRATION.md) · [상태](../work-status/worldtoon.md) — G0~G6 Editor 범위만 구현, 실제 월드 적용 없음, Player 항목 `사용자 지시 대기` |
| 툰 안개 | [통합 계약](../../Assets/docs/design/world-art/environment/TOON_FOG_INTEGRATION.md) · [상태](../work-status/toon-fog/TaskStatus.md) — RiverBasin4km 적용, 실제 가독성·GPU·Player 검증 남음 |

## RiverBasin4km 본편 월드

설계 정본은 [월드 재구성](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_WORLD_REBUILD_DESIGN.md)과 [지역 콘셉트](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)다. 종합 상태는 [river-basin-world.md](../work-status/river-basin-world.md)에 있다.

| 영역 | 현재 판정 | 상태 문서 |
|---|---|---|
| 성능 | 4K 출력·4인 근접 정지·논리 CPU 12개에서 F12 318/318회 32~37FPS, 중앙값 35. 원경 4,500m·탑과 지형 유지. EditMode 38/38 통과. CPU 4개 제한 시 미달, 별도 구간 순간 정지와 이동 중 시각 품질 확인 남음 | [성능 조사](../work-status/river-basin-world.md#심리스-월드-성능-조사) · [4K 계측](../work-status/river-basin-world.md#4k-editor-후속) |
| 지형·수계·날씨 | [호수 섬 조형](../work-status/river-basin-world.md#호수-섬-조형-시안) 적용. 암릉 사면·보상실과 육각 석등을 재조형하고 암벽 반사를 줄였다. Editor 통로·계단 검사 통과. 산정호와 숲속 마을 외곽 지표 전이 9장 보정 및 Editor 조감 확인. 실제 TPS 이동·수영·Player 셰이더 확인 대기. 4km 눈·모래바람 가시성 조정: Editor 정지 화면 확인, 사막 줄기 모양·원경 안개 경계선 보정 여지와 움직임은 사용자 테스트 대기 | [권역 외곽 전이](../work-status/river-basin-world.md#산정호와-숲속-마을-권역-외곽-전이) · [월드 상태](../work-status/river-basin-world.md) · [지역별 날씨](../work-status/river-basin-world.md#4km-지역별-날씨) · [북부 설산](../work-status/river-basin-north-alpine.md) · [사막 발자국](../work-status/river-basin-sand-footprints.md) |
| 탐험 범위·지도 | 첨부 지도 범위 확장, 섬·발견 보상, 미니맵 재촬영(12-11). 폭포 동굴 타일(5_6) 지면 칠 복원, 섬 타일(2_1) 경계 색 끊김 남음. 획득·재방문·HUD 확인 대기 | [표시 범위](../work-status/river-basin-marked-regions.md) · [탐험](../work-status/river-basin-exploration.md) · [미니맵](../work-status/river-basin-world.md#4km-미니맵-재촬영과-ctrl-이동) |
| 시작 마을·호수 마을·초지 | 시작 필드 재설계, 초지 잔디 재작업, 파괴 식생 연결, 시작 골짜기 조감 보강. [장터와 마을 각등](../work-status/river-basin-world.md#장터와-마을의-각등) 20개 교체, 실제 야간 이동 확인 대기 | [호수 마을 시작 필드](../work-status/river-basin-world.md#호수-마을-시작-필드-재설계) · [협곡·사면](../work-status/river-basin-gorge-relief.md) · [R1 숲길](../work-status/river-basin-r1-relief.md) · [거목 숲길](../work-status/river-basin-giant-grove.md) |
| 시작 땅굴·석조 미궁 | 바닥 석재 상감과 벽등 62개 교체 반영. 서문 보급함 앞 Unity 프리뷰 확인. 이동 중 가독성과 공격 예고 사용자 테스트 대기 | [벽등 비교](../work-status/river-basin-starter-cave.md#석조-미궁-벽등) · [바닥 석재 상감](../work-status/river-basin-starter-cave.md#바닥-석재-상감) |
| 산정호·북부 폭포 뒤 동굴 | 동굴 두 곳에 보물상자 각 1개 배치·저장. 진입 왕복과 보상 획득·복원 사용자 테스트 대기 | [river-basin-waterfall-caves.md](../work-status/river-basin-waterfall-caves.md) |
| 첫 여정 온보딩 | 동굴 흔적·행글라이더 표지·수영 부표·쉼터 조명 반영. 평소 시선 가독성 확인 대기 | [river-basin-onboarding-flow.md](../work-status/river-basin-onboarding-flow.md) |
| 중앙 성채 | 삼중 성곽·본채 실내·생활 시설 11종·상점·모험가 길드·감옥 배치, 사용자 지정 위치로 이동. 무기점 진열 5종과 곡물창고·찻집 층계 4곳 및 [본채 계단 회전 공간](../work-status/river-basin-world.md#중앙-본채-북문과-최상층-개방) 반영, TPS 인수 대기 | [성채 이동](../work-status/river-basin-world.md#중앙-성채와-원형-미궁탑-이동) · [상점](../work-status/citadel-shops.md) · [길드](../work-status/citadel-guild-hall.md) · [감옥](../work-status/watch-prison.md) · [전망실 지도대](../work-status/river-basin-lookout-map.md) · [배치 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md) |
| 성채 접근 사면 | 미궁탑 갈림길 남쪽의 눌림과 길가 홈 보정 저장. 실제 보행 확인 대기 | [전후 화면과 검사](../work-status/river-basin-citadel-approach-terrain.md) |
| 원형 미궁탑 | [경사로 난간 접합과 카메라 충돌](../work-status/river-basin-labyrinth-tower.md#경사로-난간과-카메라) 반영, 이동 중 시점 복귀 확인 대기. [도보 등반 실측](../work-status/river-basin-labyrinth-tower.md#초반-등반-시간) 정문 수조→1층 1분 44초, 16층까지 시련 도입 전 누적 4분 41초. 1·16층 재방문 전환 확인. [정규 등반 설계](../../Assets/docs/design/content/CLOUDSPIRE_DUNGEON_DESIGN.md#초반-등반-개선안) 옥상 연결. [등반 시련](../work-status/river-basin-labyrinth-tower.md#등반-시련) 발판 규칙 8종 각 1곳, 전투 11곳, 순찰 6곳, 보급 8곳. [46층 도약 수정과 61층 관측 고리](../work-status/river-basin-labyrinth-tower.md#도약-수정과-관측-고리) 배치·발광 검사 통과. 격리 플레이에서 기본 점프와 오른쪽 스틱 조준으로 두 문 개방 확인. 유리 수조 12곳·[삼중 고리 천구의 66개·관문 7곳](../work-status/river-basin-labyrinth-tower.md#천구의와-관문) 반영, 1층 해제 연속 촬영. 65층 자동 정렬 및 옛 기록 복원 확인. [기단 돌출 지형과 중정 보정](../work-status/river-basin-labyrinth-tower.md#현재-상태), 기둥 4곳 하단 틈 8cm 남음. 장치 88개에 모션 7종 연결. 수조 3회·승강기 2회 회전, 프리팹 13개 × 7종 검사. 12명 격리 플레이 24회에서 파지·양발 최대 편차 각각 0.45mm. 소매 등 의상 간섭 후보 잔존. 64층 접근 공간 확보. 32층 난간 보강. 정문~옥상 구간별 보조 검증, 66층 낙하 복귀 확인. 전체 등정·보스 직접 처치·파일 복원 사용자 테스트 대기 | [전체 등반 도감 · 77개 지점과 사진 45장](../work-status/evidence/cloudspire-field-guide/cloudspire-66.html) · [퍼즐 10곳의 평가](../cloudspire-puzzles.html)와 [단서와 애니메이션 6곳 반영](../cloudspire-puzzles.html#improvements) · [첫 플레이 확인 대기](../work-status/river-basin-labyrinth-tower.md#퍼즐-단서와-별-장치-애니메이션) · [몬스터 4종과 전투표](../work-status/evidence/cloudspire-field-guide/cloudspire-66.html#monsters) · [12명 화면 비교](../work-status/river-basin-labyrinth-tower-evidence/gesture-players.html) · [조작 모션과 탑 검증](../work-status/river-basin-labyrinth-tower.md) · [던전 설계](../../Assets/docs/design/content/CLOUDSPIRE_DUNGEON_DESIGN.md) · [정문 앞 정리](../work-status/river-basin-world.md#원형-미궁탑-마을) · [제작 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_LABYRINTH_TOWER_DESIGN.md) |
| 깊은 숲·세계수(R1) | 산정호 양안 재배치와 절벽 수면 관통 수정·고정 화면 확인, 수영·동굴 왕복 사용자 테스트 대기. 마을 건물 4종·계곡 횡단·회랑·생활 시설 반영. 수관 메시 파일 분리, Unity 확인 대기 | [폭포 양안](../work-status/river-basin-world.md#깊은-숲-산정호-폭포-양안) · [세계수 계곡 횡단](../work-status/river-basin-world-tree-crossing.md) · [근접 재제작](../work-status/river-basin-world.md#깊은-숲-건물-근접-재제작) |
| 채석장·갱도 | 지상 재구성·권역 갱구 네 곳·카메라 관통 보수(`QCAM-01` 대기) | [채석장 지상 재구성](../work-status/river-basin-world.md#채석장-지상-재구성) · [갱도 카메라](../work-status/river-basin-world.md#채석장-갱도-카메라-관통과-디더링) |
| 동부·남부 사막 | 정착지·우물 교역소·사암 단애·취수장 아트 마감, 샌드웜 배치 | [사막 마감](../work-status/river-basin-world.md#동부-사막-실게임-아트-마감) · [취수장](../work-status/river-basin-desert-waterworks.md) · [우물 쉼터](../work-status/river-basin-desert-well-art.md) · [짐꾼 그늘터](../work-status/river-basin-desert-props.md) · [탐험 거점](../work-status/river-basin-desert-discovery.md) |
| 항구 | 건물 6종 교체·방파제·등대·상선 근거리 외관 | [항구 개선](../work-status/river-basin-world.md#항구-건축과-주변-환경-개선) |
| 설산 성채 | [주택 15종 43채·공동 마당 7곳·주요 건물 6동](../work-status/snow-fortress.md#주택과-눈-비탈), [시장 8종·송어와 직물 및 물약·서재 가죽 제본](../work-status/snow-fortress.md#시장과-생활-소품), [마을 모델 20종 근접 전후 비교](../work-status/snow-fortress.md#마을-곡면과-근접-소품), [본성 곡면과 왕좌·표면 세공](../work-status/snow-fortress.md#본성과-내외성) 적용. [Editor 화면·49동 지붕과 접지 검사](../work-status/snow-fortress.md#unity-적용-화면과-남은-검증) 확인. 남문 NavMesh 해상도 차이, TPS 이동·성능·미술 인수 대기 | [snow-fortress.md](../work-status/snow-fortress.md) |
| 갈대물 늪(B2) | 샛물길·이동속도 감소 반영. 강둑의 반복 고사목을 줄이고 낮은 파편 배치. 이동 시야는 사용자 테스트 대기 | [river-basin-swamp.md](../work-status/river-basin-swamp.md) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SWAMP_DESIGN.md) |
| 빈 공간 퍼즐 | B 구역 구현·석조 마감, 꺼진 피난등은 설계만 | [river-basin-puzzle.md](../work-status/river-basin-puzzle.md) · [설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_PUZZLE_DESIGN.md) |
| 전역 콘텐츠 배치 | 필드 몬스터 118→383(P09 그룹 35곳), 런타임 그룹. 자동 검사 통과, 격리 Play·성능 대기 | [전역 상태](../work-status/river-basin-content-placement.md) · [몬스터 상태](../work-status/river-basin-monsters.md) · [조우 테스트](../work-status/river-basin-encounter-test.md) |
| 벌목·반응형 식생 | 지형 수목 승격·낙하 방향·장작 드롭 연결. 실제 공격 연출 확인 대기 | [벌목](../work-status/river-basin-world.md#벌목-낙하와-장작-드롭) · [승격 설계](../../Assets/docs/design/world-art/environment/TERRAIN_TREE_PROMOTION_DESIGN.md) |

## 액터·캐릭터 아트

[묵화·금휘·월영·단홍·여화·봄·은설 Adult 몸체](../work-status/adult-body-layers.md) · 7종의 피부와 몸체 세부 형태, 묵화 목 경계, 어깨와 팔 변형 보정. [Unity 착의 비교 42장](../work-status/evidence/adult-body-layers.html) · [수정 전후와 굽힘 21장](../work-status/evidence/adult-arms.html) 확인. 연속 모션과 TPS 검수 대기.

[청운·금휘·월영·단홍·여화·봄·은설 동료 등록과 출전 검증](../work-status/party-seven.md) · ID 15~21. 플레이용 Variant와 투명 얼굴·전신 연결. 격리 플레이에서 7명 합류·필드 스폰·HUD 확인. 전투와 저장 복원은 사용자 테스트 대기.

[청운(Cheongun) · 환도 검사](../work-status/hwando-swordsman.md#현재-작업-정본) · **6단계 작업 정본 Rig12 채택**. 착의 외형 기준은 07, 후속 수정은 Rig13 사본에서 진행한다. 카타나 3타 재파지와 장비 전환 등 실전 투입 검증은 남아 있다.

[월영(Woryeong) · 사막 부족 쌍단검 암살자 TwinDaggers](../work-status/twin-daggers.md#현재-상태) · [T14 작업 정본과 검수 보고서](../work-status/evidence/twin-daggers/T14/index.html) 등록. 착의 r07 유지, 의상 물리 반영. 강공격 시 자락 관통 보정과 실전 사용자 테스트 대기.

[여화(Yeohwa) · 달의 신관 대검사](../work-status/moon-oracle.md) 외형 [r43](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_TPose_r43.blend) 보존. 6단계 진행 중, [r50 Humanoid](../../Assets/08.Models/Characters/MoonOracle/R50/Yeohwa.prefab)에서 재개. 70,473삼각형·52본. [턱선 교정](../../ArtSource/MoonOracle/Modular/04_review/r50/jaw.jpg) · [Arin 목 비교](../../ArtSource/MoonOracle/Modular/04_review/r50/ArinCompare.png) · [제작 검 파지·의상·24클립](../../ArtSource/MoonOracle/Modular/04_review/r50/index.html) · [격리 플레이](../../ArtSource/MoonOracle/Modular/04_review/r50/live.mp4). 대검 달리기 관통 최대 94.4→21.1mm. 이동 검사 35개 통과. 목 회전·양손 파지부터 재검수. 의상·접지·물리·자연 패링 잔여. 정식 목록 미등록, 사용자 테스트 대기.

[단홍 · 적발 창술사 작업 정본](../work-status/red-lancer.md#현재-작업-정본) · Unity `Danhong` Variant와 Blender `RedLancer_Palm23.blend`를 사용한다. 허리 천 Sash22·장갑 Palm23·창 조준·툰 재질 13개 유지. [격리 플레이·TPS 영상](../../ArtSource/RedLancer/Modular/04_review/spear23/index.html) · 저장본 재스폰, 공격 2 교차·양손 파지·접지, 정식 등록·사용자 미술 검수 남음.

[P09 정예 경갑](../work-status/p09-arsenal.md#정예-경갑) Lv.20 비스태프 6종의 강철과 면직물 질감을 구분하고 견갑·허리판·옷자락을 곡선으로 다듬었다. 132시점 스킨 검사 통과. [상세](../work-status/evidence/p09-elite/ShapeAfter.png) · [Unity 착용 사진](../work-status/evidence/p09-elite/Guard.png) · [후면](../work-status/evidence/p09-elite/Rear.png). [가죽 개선안](../work-status/evidence/p09-elite/LeatherCompare.png)은 Blender 비교까지 진행하고 빌드 중 사용자 지시로 중단했다. Unity 미적용. 필드 조명·관통·미술 품질 사용자 테스트 대기.

| 대상 | 현재 판정 | 상태 문서 |
|---|---|---|
| 은설(Eunseol) · 은백발·적안 궁수 | 기본 몸체 r03·헤어 r03·착의본 r01 정본 승인. 장비 포함 경량화 r02 정지 외형 정본 승인(89,037삼각형). 6단계 활 모션 정본은 Humanoid r02와 Unity Revision02(90,012삼각형). 실제 목표점·투사체 명중 미검증 | [활 모션 r02](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/index.html) · [r02 표면 비교](../../ArtSource/ArcherConcepts/Modular/04_review/polish02/compare.html) · [장비 결합·경량화 전후](../../ArtSource/ArcherConcepts/Modular/04_review/armed01/compare.html) · [작업 상태](../work-status/archer-concepts.md) · [착의본 11장](../../ArtSource/ArcherConcepts/Modular/04_review/dressed01/SilverArcher_Dressed_r01.html) · [헤어 비교](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/compare.html) |
| 봄(Bom) · 지팡이 마법사 | Bom.prefab 제작 정본 확정. 플레이용 Variant 등록, 최종 착용 상태의 연속 동작은 사용자 테스트 대기. | [제작 정본](../../Assets/08.Models/Characters/StarMage/Silk/Toon/Hanbok/Finish/Bom.prefab) · [제작 기록](../work-status/star-mage.md) |
| 숲의 궁수 | 포트레이트와 전신 시안 폐기 | [폐기 기록](../work-status/falcon-archer.md) |
| 해월 · 한국풍 한복 캐릭터 | 사용자 지시로 폐기. Unity 미반영 | [폐기 기록](../work-status/haewol.md) |
| 묵화(墨花) · 검은 매화 · 카타나 검객 | [Adult 25 스킨](../../.claude/skills/uplayground-character-production/references/production.md#성인용-스킨과-의상-분리) 사용. [속옷 시범 착용 비교](../work-status/evidence/mukhwa-under25.html) · 별도 검수본의 3단계 전환과 정지 자세 확인, 디자인·연속 동작은 사용자 테스트 대기. `outfit` 숨김·복귀와 몸체 전환 확인. 겉옷 삭제 처리와 원본 피부 정점색 적용 후 Unity 재검증 대기. 작업 정본은 Sway25 Humanoid, 조형 비교본은 Lite25. 플레이어 Mukhwa(14)와 초상화 반영. 이전 저장 이름 BlackPlum 복원 확인. [화풍](../../.claude/skills/uplayground-character-production/references/style.md)·모션·교대·TPS 물리는 사용자 테스트 대기. | [진행 상태](../work-status/black-plum.md) · [부위별 의상 레이어](../../.claude/skills/uplayground-character-production/references/production.md#의상-구조와-겹-순서) · [캐릭터 제작 스킬](../../.claude/skills/uplayground-character-production/SKILL.md) · [단계별 자료](../../.claude/skills/uplayground-character-production/references/resources.md) |
| 나루 · Tripo 다중 시점 | [원화와 모델 비교](../../ArtSource/Naru/04_review/compare.html) · 초도 반입과 촬영 통과. 얼굴·손 재제작 필요, Unity 미검증 | [검수 상태](../work-status/naru-tripo.md) |
| 매화 · 한국풍 여성 캐릭터 | [홍매 검객 4면도](../../ArtSource/Hanbok/FaceLab/Concepts/RedPlumViews.png) 조형 참고용 · 기존 Dew 50차 · [26차와 비교](../../ArtSource/Hanbok/FaceLab/Dew/Revision.png) · [Unity 전후](../../ArtSource/Hanbok/FaceLab/Dew/UnityRevision.png) · [회전과 표정](../../ArtSource/Hanbok/FaceLab/Dew/Compare.html). 볼과 눈 폭, 코·입·턱선, 앞머리와 비녀를 조정했다. Unity 격리 프리뷰와 전달 ZIP 검증 통과. 실제 플레이와 최종 미술 인수는 사용자 테스트 대기 | [얼굴 검증](../work-status/maehwa-face.md) · [기존 전신](../work-status/maehwa.md) |
| Usurper·TerrorBringer·SoulEater | TerrorBringer 눈썹·목의 겹비늘을 제거하고 피부 굴곡으로 통합. 18개 클립 표본 확인. 나머지 두 종은 겹비늘 유지. 미술 품질 사용자 확인 대기 | [작업 상태](../work-status/boss-dragons.md#terrorbringer-표면-수정) · [Unity 비교](../work-status/evidence/boss-dragons/TerrorBringerContour.jpg) · [포효 프리뷰](../work-status/evidence/boss-dragons/TerrorBringerContour.mp4) |
| BossyEnemy·SwordAnimsetPro | ExternalAssets/AnimationOnly에 BossyEnemy 36개 유지·SwordAnimsetPro 123개 이동. 기존 1개 로드 실패. Raon·P09 Armor06·다크나이트 남녀 8개 동작 촬영. 실전 접지·의상 사용자 테스트 대기 | [검증 결과와 영상](../work-status/bossy-sword-humanoid.md) |
| P09 Builder 얼굴·피부·헤어·홍채 | [어린이 얼굴 원화](../work-status/p09-silk.md#어린이-얼굴-원화) Tripo 남아·여아를 Child·V25~27에 적용. 목 피부색·노멀 보정 후 빌더 4종과 목 회전 확인. 눈썹·입 변형과 Play 검토 대기. [여성 02 두 안](../work-status/p09-silk.md#여성-02-얼굴-원화) Tripo 두상·빌더 프리셋·궁수 파생 프리팹 적용. 1안 코끝 세로선 제거 후 [Unity 비교](../work-status/evidence/p09-silk/female02/Unity.png) 촬영. 여성 01 r03 선택형 얼굴·프리셋·파생 프리팹 적용. 미리보기 2종과 상의 24건 연결 확인. 얼굴색·표정 고정, 기존 스폰 유지. Play·미술 확인 대기 | [P09Builder Tripo 제작 스킬](../../.claude/skills/uplayground-p09-builder-tripo/SKILL.md) · [적용·프리팹·사진](../work-status/p09-silk.md#여성-01-r03-적용) · [기본 재질 목록](../work-status/evidence/p09-silk/applied.csv) · [인게임 비교](../work-status/evidence/p09-silk/game/index.html) |
| P09 모자와 머리 장식 | 02~12 및 06 전용 강철 재질을 [기존 68개](../P09Millinery/applied.txt)와 Builder에 적용. 남녀·물리·해제 48건 통과, 실제 플레이 대기 | [착용 전후 352장](../P09Millinery/index.html) · [제작 및 검증](../work-status/p09-millinery.md) |
| P09 직업별 장비 | 6직업 12벌의 파생 프리팹에 MagicaCloth 2 적용. 프리셋·계산 메시 12개 대조. 실제 플레이 물리·군중 비용·미술 품질 사용자 테스트 대기 | [제작·검증](../work-status/p09-atelier.md) · [재사용 스킬](../../.claude/skills/uplayground-p09-outfits/SKILL.md) · [물리 적용 전 착장 84장](../P09Atelier/index.html) · [구판(에셋 삭제)](../work-status/p09-guild.md) |
| P09 마을 생활 의상 | 주민 30명 홍채 6색·헤어 13종, [남성 얼굴 17명 코 아래 선 보정](../../ArtSource/P09VillageOutfits/Revisions/NoseReview.png), [18벌 재단](../work-status/p09-village-outfits.md#18벌-재단과-노인-자세), [전원 대기 목선 검사·16명 보정](../work-status/p09-village-outfits.md#주민-30명-대기-목선), 천 33팀 재검사. 전체 59팀, 변경 전 Play 의상 렌더러 118→자동 38. 외형 변경 후 Play 재촬영·겹천 6벌·최종 미술 확인 남음 | [진행 상태](../work-status/p09-village-outfits.md) · [비교 갤러리](../P09VillageOutfits/index.html) · [V09 대기 8종 정면 전신·동시 재생](../P09VillageOutfits/idle.html) V09 추천안 적용 · 대기 비교본 유지 |
| Dryad | 전용 공격·빔·회전 후퇴 클립 재제작, Unity 격리 재생 확인. 실제 TPS 검수 미수행 | [dryad-motion.md](../work-status/dryad-motion.md) |
| 불씨·얼음·사막·늪지·강가 스켈레톤 | 일반·검병·활병 15종 Unity 연결 확인. 신규 4지역 검병 프리뷰 확인. 미배치, TPS 확인 대기 | [지역별 사진과 작업 상태](../work-status/skeleton-regions.md) · [불씨](../work-status/skeleton-cinder.md) · [능력치](../work-status/skeleton-stats.md) |
| 용암 뿔마수(거대 몬스터) | 기존 LavaBrute 유지. 프리팹 ID와 AI 참조 수정, 승인한 툰 메시·배율 적용. 공격 2종 모션 조회 통과. 미배치, 플레이 확인 대기 | [lava-brute.md](../work-status/lava-brute.md) |
| 강변 슬라임 · 거대 달팽이 · 그루터기 트렌트 | 모델·클립 7종 완료, 시작 마을 북서쪽에 액터 배치. 실제 스폰·락온 확인 대기 | [slime.md](../work-status/slime.md) · [giant-snail.md](../work-status/giant-snail.md) · [stump-treant.md](../work-status/stump-treant.md) |
| 보물상자 미믹 · 구조된 릴리 | 모델·리그·클립 7종, 릴리 기절·회복 연출 배치 | [mimic.md](../work-status/mimic.md) |
| 외부 크리처(가면 파수꾼·갈대도롱뇽 3변종) | 반입·배치·재질 복구 완료. 벚꽃 용은 폐기 | [quaternius-asset-survey.md](../work-status/quaternius-asset-survey.md) |
| Imp·Puglin 기본 2종·강화 4종·지역 8종 | 렌더러 32개 확인, [지역형 전투 능력치](../work-status/quaternius-asset-survey.md#지역형-전투-능력치) 분리. 미배치, TPS 가독성과 전투감은 사용자 테스트 대기 | [Bestiary 액터 연결](../work-status/quaternius-asset-survey.md#bestiary-imppuglin-액터-연결) · [지역 비교](../work-status/evidence/external-creature-motions/bestiary-biomes.jpg) · [강화 비교](../work-status/evidence/external-creature-motions/bestiary-unity.jpg) |
| 금휘(Geumhwi) · 중앙마을 검방패 검사 | 사용자 채택 정본은 [r16 Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Rig_r16.blend)와 [Unity 모델](../../Assets/08.Models/Characters/KingfisherGuard/R16/Geumhwi.prefab). [얼굴의 가는 선](../work-status/kingfisher-guard.md#얼굴의-가는-선-검증)보정으로 제작 캐릭터 8명의 얼굴 기본 색상 밉맵 해제. [재임포트 전후](../work-status/evidence/face-seams/party.png) 확인, TPS 검수 대기. 장비 포함 76,766삼각형, Humanoid·lilToon 적용. [242프레임 비교](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/index.html)와 [격리 TPS 영상](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/TPS16.mp4)에서 검방패 이동·방어·공격, 물리와 중단 복귀 확인. r17 사본에서 소매·치맛단과 접지 개선, 맨손 전환과 적 접촉·피해 검증 예정 | [정본과 해시](../work-status/kingfisher-guard.md#현재-작업-정본) · [다음 세션 요청문](../work-status/kingfisher-guard.md#다음-세션-요청문) |
| 고블린 3병종·도토리 방패 전사 | 미술 품질 실패로 **폐기** | [goblin-art.md](../work-status/goblin-art.md) |
| GolemMonster·Fantasy Monster 09 툰 외형 | 골렘 승인. 월식나방 기본·늪지·숲·서리·사막 5종 몸통 보정 후 액터 DB 등록. 클립 경로 누락 0건, 공격 모션 10건 조회 통과. 최종 미술·전투 확인 대기 | [09 몸통 전후](../work-status/monster09-torso.html) · [골렘 비교](../work-status/monster-toon-pair.html) · [작업 기록](../work-status/monster-toon-pair.md) |
| Armored Stone Golem·Dark Knight 툰 외형 | ImageGen 9장과 추천 재질을 툰 프리팹 4개에 반영. Unity 저장본 정면 확인, 인게임·미술 판정은 사용자 테스트 대기 | [non-humanoid-toon-migration.md](../work-status/non-humanoid-toon-migration.md) |
| Ent 잎 배경 | 툰·오픈월드 Ent 재질에 알파 컷 적용, 프리뷰 확인. 인게임 근접·디졸브는 사용자 테스트 대기 | [non-humanoid-toon-migration.md](../work-status/non-humanoid-toon-migration.md) |
| 액터 사망·등퇴장 디졸브 | DB 534개와 플레이어 모델 13개 조사. 격리 프리뷰 9종에서 탈색·면 소실·발광·장비 잔류 개선. 실제 TPS의 장비·그림자·렉돌 검수 전 인수 보류 | [비교 영상](../work-status/evidence/actor-dissolve-recheck.mp4) · [검증 상태](../work-status/non-humanoid-toon-migration.md#전체-액터-디졸브-색상-보존) · [전수 목록](../work-status/evidence/actor-dissolve.csv) |
| 라온 캐릭터 툰 | **원본 A(lilToon) 유지**가 사용자 결정. 얼굴은 "재질 + 코·턱 노멀"(F) 조합 선호, 실제 모델 미반영. 원형 경계를 없애는 전신 합성 구현, 오프라인 컴파일 통과. Unity 재촬영·DITHER-01 대기 | [character-toon.md](../work-status/character-toon.md) |

## WorldBuilder 도구 파이프라인

P00~P08 구현·자동 검사 통과, P09 v1 마감(잔여 검증은 후속), P10-A~D Editor 검증 완료·T35 사용자 테스트 대기. 별도 2km/4km 검증 월드 기준이다. [WORLDBUILDER.md](../work-status/open-world/WORLDBUILDER.md) · [P09](../work-status/open-world/WORLDBUILDER_P09.md) · [P10](../work-status/open-world/WORLDBUILDER_P10.md) · [P10 스트리밍](../work-status/open-world/WORLDBUILDER_P10_STREAMING.md) · [지역형 HeightMap 설계](../../Assets/docs/design/world-art/open-world/WORLDBUILDER_REGIONAL_HEIGHTMAP_DESIGN.md)

## LakeVillageWorld (이전 본편 월드)

| 주제 | 현재 판정 | 상태 문서 |
|---|---|---|
| 반응형 환경·식생 전수 전환 | 식생 15,396개 연결·자동 검증 통과. LV-V01~06 사용자 인수 대기, 강수 tick 성능 인수 보류 | [reactive-environment.md](../work-status/reactive-environment.md) · [인수 명세](../work-status/reactive-environment-tests.md) |
| 나무 파괴 | 일반 수목 4,767그루 파괴·잔해·보상 연결, 상호작용 수목 19종. 실제 입력·FX·성능 인수 대기 | [tree-destruction.md](../work-status/tree-destruction.md) · [설계](../../Assets/docs/design/world-art/environment/TREE_DESTRUCTION_COMPLETION_DESIGN.md) |
| 북동 폭포·숨은 동굴 | R4 저장본이 현재. 실제 이동·보상 왕복 대기 | [lake-waterfall.md](../work-status/lake-waterfall.md) |
| 대기 프레임 저하 | Editor Debug 대기 기준 통과, 단일 프레임 최대 88ms 잔존 | [lake-village-idle-performance.md](../work-status/lake-village-idle-performance.md) |
| 빌드 식생 검정 출력 | 원인(Quality RP 사전 필터) 수정. 새 Player 화면 확인 대기 | [vegetation-build-black.md](../work-status/vegetation-build-black.md) |
| 유기체 고사목 교체 | 새 모델 제작, 3개 교체는 **씬 미저장**. 재생성 시 기존 고사목으로 되돌아가는 함정 있음 | [organic-dead-tree.md](../work-status/organic-dead-tree.md) |

[위키 시작](README.md)
