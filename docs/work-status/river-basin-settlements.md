# River Basin 정착지 기획

## 현재 상태

두 어가의 통·옹기에 [방향성 파편](../../Assets/02.Scripts/Gameplay/World/ReactiveEnvironment/EnvironmentFragmentBurst.cs)을 적용했다. [비산](evidence/river-basin-settlements/debris-scatter.jpg) · [착지](evidence/river-basin-settlements/debris-rest.jpg) · [정리](evidence/river-basin-settlements/debris-cleared.jpg). [실내 파괴 설정](../../Assets/10.Datas/Environment/Household/Shatter.asset)에서 최대 수평 이동 1.65m, 좌우 62도, 프리뷰 격자 크기와 보관 상한를 조정한다. 실내 평지 기준으로 장애물까지의 이동을 제한한다. 파편은 임시 표현이며 기존 파괴·보상 저장 상태를 복원할 때 다시 만들지 않는다.

[착지 잔해 관리](../../Assets/02.Scripts/Core/Environment/SettledDebris.cs)는 착지 시 코루틴을 종료하고 파괴물 하나를 한 묶음으로 등록한다. 발행 청크는 해제 이벤트로 정리한다. 청크가 없는 씬은 잔해가 있을 때만 환경 틱에서 플레이어의 18m 격자 좌표를 확인한다. 새 등록 또는 칸 이동 시 주변 3×3칸 밖을 정리한다. 구역당 20묶음, 전체 100묶음 초과 시 오래된 것부터 회수한다. 비활성화, 저장 복원, 월드 종료에도 등록을 해제한다.

- 파손 메시 UV3의 x는 조각 번호, y는 조각 수다. 재제작 시 각 통 17개, 옹기 10개 그룹과 읽기 가능 설정을 보존한다. 조각별 렌더러나 충돌체를 추가하지 않았다.
- Editor에서 6개 대상의 양방향 운동과 정착을 12회 검사했다. 파편 최저점은 바닥 위 3mm, 연출 시간은 0.86~0.99초였다.
- [잔해 관리 검사](../../Assets/Tests/EditMode/SettledDebrisTests.cs) 4개와 환경 반응 검사 19개가 Unity EditMode에서 통과했다. 두 어가 소품 복제본 6개로 코루틴 시간을 직접 진행해 착지 종료, 대각선 이웃 유지, 두 칸 이탈 시 숨김과 원본 메시 복구를 확인했다. 임시 메시는 에디터에서 직접 해제했다. 실제 공격, 발행 청크 왕복, 저장 파일 복원과 프레임 비용은 사용자 테스트 대기다.

## 호수 마을 나루와 장터

[생활 마당과 수변 검수](evidence/river-basin-settlements/life/index.html) · RiverBasin4km 프리뷰 저장, 최종 인수 보류. [제작 도구](../../Tools/RiverBasinWorld/LakeLife/) · [일정 원본](../../Tools/RiverBasinWorld/LakeLifeSchedules/routines.json)

플레이 후 보완분은 편집 검수까지 진행했다. [외부 메시 437건](evidence/river-basin-settlements/life/outside.csv)에 열린 상자 네 곳의 [손질판](evidence/river-basin-settlements/life/jobs-07_04.jpg)과 옷가지가 포함된다. 07_03은 채반 위치가 기록됐지만 [근접 사진](evidence/river-basin-settlements/life/jobs-07_03.jpg)에서 보이지 않아 컬링과 접지를 재확인해야 한다. 추가 작업등과 소품을 포함한 재플레이는 다른 작업이 Editor를 사용해 보류했다. 동시 작업 중 P09Builder에서 FaceEyeGaze 누락 오류가 있었으나 해당 파일이 추가된 뒤 오류 0건을 확인했다.

| 단계 | 씬 반영 및 검사 | 남은 검증·개선 |
|---|---|---|
| 1 외부 | 육지 28동 88점과 수리소 2동 5점에 주막 식기 7점과 작업 도구 12점 추가. 건어대 두 대는 Blender 제작본을 사용하고 메시 3단계를 Unity asset으로 보존. [생활 소품 105점 교체](evidence/river-basin-settlements/life/craft.html) 및 구형 로컬 통·양동이 원본 분리. 문 61곳과 경로 7개 재검사 통과 | 화덕·의료·제례 소품, 손 접촉과 교체 후 TPS 검증 |
| 2 마당 | 텃밭·경계 13곳 33점. 관목에 가린 합숙소 옹기를 이동. 합숙소 2곳에 빨랫줄 설치 | 기존 샛길 폭, 배수와 개별 마당 밀도, 전수 접지 |
| 3 수변 | 북쪽 수리소 침수 보정. 육지 방향 5m, 높이 +0.925m. 공동 부두와 어선 추가. [TPS 부두](evidence/river-basin-settlements/life/tps-boat.png) 촬영 후 [계류줄](evidence/river-basin-settlements/life/detail-line.jpg) 보완 후 부두·어선 목재와 기둥 13점 석재 교체. 부두 아래 목선 간섭과 갈대 관통 수정, 중앙 103지점 검사 | 선대 진수, 기둥 접지와 수생식물 |
| 4 조명 | 시각 연동 처마등 12곳과 무그림자 점광 6개. 후면 벽에 가린 주막 등불을 앞 기둥으로 이전. 격리 플레이 06·12·19·22시 촬영 후 [부두 작업등](evidence/river-basin-settlements/life/detail-pier.jpg)과 점광 한 곳 추가 | 변경 후 실제 야간 조도와 날씨, 창호 발광, 시인성 |
| 5 일과 | [27명·81점](evidence/river-basin-settlements/life/residents.csv) 중 24명 활성. 경유 5명 35점에 현재 위치 합류 적용. 기존 어부·촌장 두 명은 원래 역할 유지, 장터 그물 수리공 연결 보류. 활성 대피점 2곳 | 대피·작업 자세·전투·저장 및 청크 복귀. 배포용 주민 확정 전 |
| 6 검증 | NpcRoutineContractTests 16/16 통과. 동쪽 보행 영역과 연결 5곳 추가 후 [시작점 경로](evidence/river-basin-settlements/life/nav.csv) 5/7 → 7/7. [문 61곳](evidence/river-basin-settlements/life/doors.csv) 기하 검사 통과. [주민 거리 컬링 비교](evidence/river-basin-settlements/life/distance.csv) | 문 실입력·지붕·끼임·LOD·카메라 전수 재검사 및 사용자 테스트 대기 |

격리 새 게임 `20261224_224441_379`에서 Raon으로 우물부터 장터까지 입력 이동, 주택가부터 부두까지 보조 이동 139.5m를 확인했다. 시각 치트·이동 보조·렌더링 비교가 포함되어 정상 진행의 증거로 사용하지 않는다. 세션은 종료했다. 시작 지점 주변에서 일과 실행 가능 15명, 예약 7~8개와 생선 상인의 작업점 이동을 관찰했다. 플레이 중 마을 밖 `Terrain_1_4`의 지형 원본 LakeIslandRelief와 나무 ID 원본 WorldTreeBasin 불일치 오류 1건이 있었다. 원본과 저장 키는 변경하지 않았다.

[Unity 배치 사진·좌표·프리팹별 삼각형 수와 Tripo 기록](evidence/river-basin-settlements/lake-next/index.html) · [ImageGen 4면도](../전달용/river-basin-settlements/lake-next/index.html) · [프리팹 31개](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/) · [RiverBasin4km 프리뷰](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)

- 03~13 건물 11종 30동과 14 우물을 `RiverBasin · 호수 마을 나루와 장터` 아래에 배치했다. 기존 우물과 구형 건물 6동, 옛 문턱 계단과 가게 차양을 비활성화했다. 각 건물의 배치 수는 합숙소 6, 수리소 2, 건어고 5, 그물 공방 4, 생선 가게 5, 주막 2, 관리소 1, 회관 1, 공동 부엌 2, 물신당 1, 구호소 1이다. 초가·누마루 어가는 유지했다. 건어고·그물 공방·생선 가게를 두 채씩 기존 건물 자리로 옮기고 등불 두 개와 장작·손수레 위치를 조정했다.
- [샛길과 조경 전후 사진](evidence/river-basin-settlements/lake-next/index.html#lanes) · [조경 프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/VillageGarden.prefab) · [흙길 메시](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/VillageTrails.asset). 기존 마당의 흙 재질로 갈림길과 문 앞을 연결했다. 50,496삼각형이며 지형 높이와 기존 도로는 유지했다. 북쪽 지형의 길 위 식생 디테일 293칸을 정리했다. 그늘목 24주, 관목 85개, 강돌 57개, 풀 225무리와 들꽃 225무리를 배치했다. 들꽃은 56구역으로 묶어 원거리에서 숨긴다.
- 1m 격자에서 우물과 출입구 36곳·매대 5곳의 도로 연결을 확인했다. 중심선 표본 852곳 중 2곳은 촌장이 서 있어 옆으로 비켜 검사했다. 반경 39cm 캡슐의 통행 방해 0건, 표본 최대 지형 경사 20.32도다. B3 보행 데이터를 다시 굽고 마을 안 5개 경로를 확인했다. B3 범위 밖 동쪽 수리소까지 NPC 경로를 검증한 것은 아니다. 실제 TPS 이동과 프레임 비용은 사용자 테스트 대기다.
- Tripo HD 3.1 표준 2K로 12종을 생성했다. 원본과 제작 스크립트는 Git 추적 밖 `ArtSource/LakeNext/`에 보존했다. Astra 작업은 응답 지연으로 중단하고 리드가 Blender 5.2 백그라운드로 직접 처리했다. 지붕과 처마는 원본 UV를 유지해 감면하고 벽·입구·바닥·문을 재구축했다. 목재·회벽·석재·금속은 Guild 재질 원본과 전용 재질을 쓰고 창호와 차양은 4면도 일부를 사용한다. Blender MCP에서 지붕 및 우물 36개 메시의 유효성 검사를 통과했다.
- 30동에 실내 소품 438개를 배치했다. TGV와 FarmLand 가구에 Blender에서 둥글게 만든 생활 용기와 ImageGen 재질을 조합했다. [매대 전후 비교](evidence/river-basin-settlements/lake-next/index.html)에서 양념 단지와 병을 한쪽으로 모으고 생선 채반 옆은 비웠다. 주막은 인원에 맞춰 식기 수를 달리했다. 배치명과 로컬 좌표 조합 30개가 모두 다르다. 근거리에서만 실내 가구를 표시하고 원거리에서는 문을 닫힌 형태로 통합했다. 건물별 34,848~80,519 → 10,526~14,612 → 3,538~5,636삼각형이다. 우물은 10,500 → 3,900 → 920개다. 화면 상대 높이 0.54 / 0.22 / 0.019를 적용했다. 카메라 가림은 기존 LakeHouse_ 규칙을 따른다.
- Editor에서 프리팹 연결 31개, 재질 슬롯 불일치 0개를 확인했다. 문 61곳을 수동으로 열고 재닫아 차단을 확인하고 개방 상태에서 지점 671곳을 검사했다. 진입 지점 36곳은 지면 차이 19cm 이내다. B3 보행 데이터 갱신 시 새 지붕 충돌체 22개를 보행 불가로 지정했다. 이 지정은 이번 베이크에만 적용되므로 다시 구울 때 재적용해야 한다. 출발점에서 주변 5곳으로 경로가 연결됐다. 건물 박스와 외부 충돌체의 중첩은 없었다. 가구 박스와 다른 내부 충돌체가 4.5cm를 넘게 관통한 사례는 없었다. 수리소는 육지 쪽 뒷문을 기준으로 측정했다. 실제 조작·저장 왕복·TPS 카메라·LOD 전환·성능과 미술 판정은 사용자 테스트 대기다.
- 판매창과 접수창은 열린 고정 형태이고 우물과 권양기 작동, 실내 소품 획득·파괴, 길과 조경 추가는 적용하지 않았다. Tripo 우물의 양쪽 손잡이와 일부 처마 틈은 원본에 남은 형태다.

초가와 누마루 어가에 [파괴 보상](../../Assets/10.Datas/Environment/Household/)과 [배치 음식 획득](../../Assets/02.Scripts/Gameplay/World/PlacedFoodPickup.cs)을 연결했다. [저장통](evidence/river-basin-settlements/loot-full.jpg) · [파편](evidence/river-basin-settlements/loot-broken.jpg) · [상차림](evidence/river-basin-settlements/loot-served.jpg) · [빈 그릇](evidence/river-basin-settlements/loot-empty.jpg).

- 각 집의 큰 통·작은 통·옹기는 타격 파괴 시 각각 8·5·3골드다. 기존 환경 저장의 rewardCommitted로 중복을 막는다. 쌀밥 200009, 감 200010, 보리차 200011은 [아이템 DB](../../Assets/10.Datas/Path/ItemDatabase.asset)에 등록했다. 집마다 2·3·2개, 체력 회복 15·8·5%로 설정했다. 음식별 SceneEntityId를 저장 플래그에 사용한다.
- Editor에서 임시 인벤토리로 파괴물 6개의 보상 처리를 각각 두 번 호출해 한 번씩만 지급됨을 확인했다. 음식 14개는 DB 미연결 시 모두 남았고 연결 후 쌀밥 4·감 6·차 4개가 들어왔다. 플래그 초기화와 복원 후 상호작용 가능 수는 14개와 0개다. 씬 재개방 후 ID 20개가 고유하다. 사진은 Editor에서 파손 상태와 음식 표시를 전환해 재현했다. 실제 공격, 입력, 저장 파일 왕복과 성능은 사용자 테스트 대기다.
- 우물 주변 Fisher 3,044, Small 3,112, CottageL 5,220, Shop 8,120삼각형. 새 어가는 근거리 메시를 유지하고 LOD 경계를 0.84와 0.46으로 조정했다. 초가 53,438 → 23,242 → 9,338, 누마루 75,001 → 44,805 → 22,133삼각형이다. 두 집 모두 중거리에서 실내 소품 30,196개가 제외된다.

02 누마루 어가를 계획 12동 중 한 채 [RiverBasin4km 프리뷰](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity) 나루 진입로 언덕에 배치했다. 위치 (2402, 38.72, 1036), Y 회전 -42도. [시안](../전달용/river-basin-settlements/02-maru-lakeside.png) · [4면도](../전달용/river-basin-settlements/tripo/02-maru.png) · [Unity 외관](evidence/river-basin-settlements/maru-angle.jpg) · [현관](evidence/river-basin-settlements/maru-open.jpg) · [대청](evidence/river-basin-settlements/maru-hall.jpg) · [누마루 전망](evidence/river-basin-settlements/maru-lake.jpg).

## 누마루 어가 제작과 검사

- Tripo HD 3.1 표준 2K. 작업 `01a2a790-f286-7363-b723-74e9af4c318e`, 모델 `01a2a792-93c7-7494-adbf-ff0bb758cc3e`, GLB 내보내기 `01a2a792-972b-7b6d-8525-b8d63b3c42f4`. 원본 78,521삼각형. 제작 원본과 Build.py는 Git 추적 제외 경로 `ArtSource/LakeMaru/`에 보존했다.
- 원본의 기와지붕과 두 굴뚝, 입면 질감을 살리고 막힌 출입구와 누마루, 난간을 재구축했다. Blender 5.2 백그라운드 가공 후 MCP 재연결로 검토 씬에 가져왔다. 처마 틈을 보수하고 초가 어가용 어망과 식탁, 저장통을 재사용했다. [프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeMaru/LakeHouse_Maru.prefab)은 화면 상대 높이 0.84와 0.46에서 전환하며 가구 포함 근거리 75,001개, 원거리 22,133삼각형이다.
- [미닫이문](../../Assets/02.Scripts/Gameplay/World/SlidingDoorInteractable.cs)은 좌우 각각 1.10m 이동한다. Editor에서 이동 코루틴을 직접 실행해 개방과 재닫힘, 사람 크기 충돌체가 있을 때 정지를 확인했다. 씬 재개방 후에는 시간 증분이 0이어서 문을 수동으로 열어 계단부터 누마루까지 반경 0.35m 캡슐로 95지점 모두 바닥 감지와 통과를 재확인했다. 메시 9개 슬롯 일치, 누락 스크립트 0. 기존 엘프 마을 LOD2 네 곳의 재질 슬롯 초과는 별도 문제다.
- 실제 TPS 상호작용, 카메라 가림, 이동 중 LOD 전환과 미술 판정은 사용자 테스트 대기다. 아래 초가 어가 기록의 수량은 해당 작업 당시 기준이다.

[Tripo 건물 제작 스킬](../../.claude/skills/uplayground-tripo-building/SKILL.md)을 저장소와 Codex 사용자 스킬 폴더에 설치했다. 공식 형식 검사와 두 사본의 해시 비교를 통과했다. 신규 제작과 기존 건물 보수 절차를 분리했다. 스킬 작성 후 신규 Tripo 제출은 수행하지 않았다.

[초가 어가](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeHouse_Choga.prefab)의 뒷마루와 창살을 보수하고 실내 가구를 교체했다. Unity Editor에서 [방 전경](evidence/river-basin-settlements/room-after.jpg), [상차림](evidence/river-basin-settlements/meal-after.jpg), [저장통과 옹기](evidence/river-basin-settlements/pots-after.jpg), [뒷마루](evidence/river-basin-settlements/rear-after.jpg)를 확인했다. 실제 TPS 왕복과 이동 중 전환, 성능과 미술 품질은 사용자 테스트 대기다.

## 어가 실내와 뒷마루

- Blender MCP 연결이 끊겨 Blender 5.2 백그라운드로 [소품](../../ArtSource/LakeChoga/InteriorProps.py)을 제작했다. 기존 목재와 회벽 텍스처를 재사용했다. [식탁과 벤치](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/FisherTable.asset) 17,016삼각형과 [저장통과 옹기](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/FisherStorage.asset) 13,180삼각형을 근거리 단계에만 연결했다. 공용 식탁과 통 프리팹의 SHA-256은 변경 전과 같다.
- 후면 마루와 창살의 감면을 줄여 삼각형 자국을 완화했다. 외피는 근거리 17,414개, 원거리 5,850개다. 문·내벽·그물을 포함해 가구 제외 23,242개와 9,338개, 가구 포함 53,438개와 9,338개다. 이전 수치는 아래 작업 당시 기록이다.
- 두 소품의 바닥과 바닥 충돌면 높이 차이는 0이다. 박스 충돌체 17개를 유지하고 가구 두 곳의 범위를 수정했다. 반경 0.35m 캡슐로 닫힘과 재닫힘 차단, 90도 개방 시 중앙 59지점의 바닥 감지와 통과를 확인했다. 렌더링 캐시 갱신 후 이전 가구 중복이 사라졌다.

## 현관 그물 교체 당시

호수 마을 초가 어가 현관 우측 그물 교체 반영. [이전](evidence/river-basin-settlements/net-before.jpg) · [교체 후](evidence/river-basin-settlements/net-after.jpg) · [걸이와 부표](evidence/river-basin-settlements/net-angle.jpg) · [전경](evidence/river-basin-settlements/net-house.jpg). Unity Editor 고정 카메라 확인, 움직이는 TPS 시점의 가는 줄 가독성과 LOD 전환은 사용자 테스트 대기다.

## 현관 그물

- Tripo 외피에 붙은 기존 그물과 부표를 제거하고 해당 부위의 벽과 지지목을 보수했다. Blender MCP 연결 실패 후 Blender 5.2 백그라운드로 [어망 원본](../../ArtSource/LakeChoga/FishingNet.py)을 제작했다. [Unity 부착 기록](../../ArtSource/LakeChoga/AttachFishingNet.cs.txt)과 교체 전 외피 사본은 ArtSource 아래 Git 추적 제외 대상이다. 기존 목재와 회벽 텍스처를 사용했다.
- [근거리](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/FishingNet_LOD0.asset) 3,392삼각형, [원거리](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/FishingNet_LOD1.asset) 1,052삼각형은 보수부 포함 수치다. 외피는 각각 12,008개와 4,109개다. 가구 제외 총 17,836개와 7,597개다. 저장 프리팹에서 각 단계 외피와 어망 연결, 재질 슬롯, 기존 LOD 경계 0.24와 박스 충돌체 17개를 확인했다.

## 그물 교체 전 기록

호수 마을 초가 어가 한 채에 저폴리 메시와 외피 LOD 2단계를 적용했다. [교체 전](evidence/river-basin-settlements/low-before.jpg) · [교체 후](evidence/river-basin-settlements/low-final.jpg) · [열린 현관](evidence/river-basin-settlements/low-opened.jpg) · [실내](evidence/river-basin-settlements/low-inside.jpg) · [원경](evidence/river-basin-settlements/low-distant.jpg). 실제 이동 중 전환과 TPS 출입은 사용자 테스트 대기다.

## 저폴리 적용

- Blender 5.2 백그라운드에서 Build.py의 low 모드로 원본을 보존하고 창살·그물·문틀을 보호했다. [근거리 외피](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/ChogaShell0_Low.asset) 13,129, [원거리 외피](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/ChogaShell1_Low.asset) 4,439삼각형. 두 단계에 공통으로 [실내](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeChoga_Interior_Low.asset) 1,692, [문](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeChoga_Door_Low.asset) 744삼각형. 외피 전환 기준은 화면 상대 높이 0.24다. 기존 가구 2,116삼각형을 더하면 근거리 17,681, 원거리 8,991이다.
- Unity Editor에서 프리팹의 메시와 재질 슬롯 수 일치, 충돌체 17개 유지, 닫힘 차단과 개방 시 59곳 캡슐 검사 통과. 문 각도를 직접 설정해 검사했다. 재생 입력·프레임 성능·빌드는 미검증이다. 콘솔에 Terrain_1_4 나무 원본 ID 불일치와 재질 슬롯 초과 오류도 관찰돼 별도 확인이 필요하다.

## 최초 배치

호수 마을 초가 어가 1종을 [프리뷰 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)에 한 채 배치했다. [저장 후 외관](evidence/river-basin-settlements/saved.jpg) · [마을 배치](evidence/river-basin-settlements/village.jpg) · [현관](evidence/river-basin-settlements/open-door.jpg) · [실내](evidence/river-basin-settlements/interior.jpg). 사용자 테스트 대기. 나머지 건물 12종과 우물은 시안 단계다.

## 초가 어가 적용

- [ImageGen 4면 합본 14장과 요청문](../전달용/river-basin-settlements/lake-tripo-briefs.zip) 중 초가 어가만 4방향으로 나눠 Tripo HD 3.1에 제출했다. 모델 ID `01a2a37f-3363-747c-8e86-d2db7cc96834`. [원본 GLB](../../ArtSource/LakeChoga/house.glb) 39,060삼각형, [가공 스크립트](../../ArtSource/LakeChoga/Build.py)와 원본은 ArtSource의 Git 추적 제외 대상이다. Blender MCP 연결 실패 후 5.2 백그라운드로 문을 절단하고 내벽과 바닥, 경첩 문짝, 계단을 보완했다. 시안과 달리 양쪽에 굴뚝이 있다.
- [FBX](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeChoga.fbx) 54,731삼각형, [외피](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeChoga.png)와 CitadelGuildHall 목재·회벽·청동·화강암 재사용. [프리팹](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeChoga/LakeHouse_Choga.prefab)과 .meta, [문 상호작용](../../Assets/02.Scripts/Gameplay/World/HingedDoorInteractable.cs) 연결. 별도 LOD 미제작. 기존 LakeHouse_ 카메라 규칙을 사용한다.
- 저장 후 재개방해 프리팹 연결을 확인했다. Editor에서 실제 회전 코루틴을 직접 검사했다. 닫힘 차단, 개방 90도, 장애물 접촉 전 30도에서 닫힘 정지, 재개방과 재닫힘 통과. 반경 0.35m 캡슐로 계단 앞부터 실내까지 0.1m 간격 59개 지점 검사, 막힘과 바닥 누락 0. HTML 링크와 이미지 참조 192개 유효. ZIP 15개 항목은 원본 해시와 일치한다.
- 실제 플레이에서는 X 2332 / Z 983.55 남쪽에서 문을 열고 식탁 옆에 들어간 뒤 실내에서 닫고 다시 나간다. 양방향 입력, 카메라 가림과 계단 접지, 문짝 간섭 및 재방문 품질 확인이 남았다. Player·Addressables 빌드는 미수행이다.

## 조감과 확장 기획

[호수 마을 조감 시안 01](../전달용/river-basin-settlements/lake-village-01.png)을 ImageGen으로 제작해 기획안에 연결했다. HTML 참조 134개 확인. 우물과 호안 사이를 압축한 구도이며 실제 배치와 미술 인수는 미정이다.

[지도와 정착지 기획안](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_SETTLEMENT_PLAN.html) 검토 대기. 기존 8개 생활권과 신규 8곳에 더해 사용자 표시 구역 11곳의 활용안을 정리했다. 호수 마을 앞 중앙섬과 남부 항구 갈림의 첫 시야·접지·기존 콘텐츠 중첩 확인이 남았다.

## 표시 구역 활용안

- 사용자 첨부 지도상의 붉은 윤곽을 정북 미니맵에 근사 투영했다. 서남 군도·동쪽 중앙섬·산정호는 기존 작업을 활용하며 남해 봉화길은 동서 세 구간으로 나눴다.
- HTML 참조 132개, 표식 31개, 구역 11곳의 윤곽·번호·목록 연결을 정적 검사했다. 최소 지도 폭 620px에서 표식 중심 간 최단 거리는 약 37px이다. 브라우저 시각 확인, 현장 실측과 플레이 검증은 미수행이다.

## 지도와 신규 지역

- [미니맵](../../Assets/10.Datas/Map/RiverBasin4km/Minimap.png)과 [촬영 설정](../../Assets/10.Datas/Map/RiverBasin4km/MinimapConfig.asset), [시작 필드](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_STARTER_FIELD_DESIGN.md)와 프리뷰 씬의 시작 좌표를 대조했다.
- 링크·이미지 참조 83개 유효, 표식 20개, 신규 상세 8건, 용도별 소계 24개 확인. 신규 두 마을은 74동과 68동으로 합산 시 1,098동이다. 브라우저 조작·현장 실측·사용자 플레이는 미수행이다.

## 기획 검증

- [월드 현황](river-basin-world.md)과 [설산 현황](snow-fortress.md), 프리뷰 씬과 RegionArt 에셋을 참조했다. 기존 건물 전수 집계와 확장 면적 검증은 남았다.
- HTML 링크 24개와 용도별 소계 24개를 검사했다. 총 956동은 기존 건물을 포함한 확장 가정이다.
- 기획 우선으로 전환하기 전 생성한 ImageGen 탐색 시안은 채택하지 않았다.
