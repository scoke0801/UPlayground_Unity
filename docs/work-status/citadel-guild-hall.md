# 중앙 성채 모험가 길드 건물

[성채 배치 설계 02번](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md) · [월드와 아트](../wiki/world-art.md)

길드 제작 중 수정한 처마와 박공 접합, 접수대 시야, 계단 회전부 충돌을 [건물 제작 스킬](../../.claude/skills/uplayground-environment-assets/references/buildings.md)에 반영했다. 다음 건물에서도 저장한 프리팹을 다시 열어 외관과 왕복 동선을 확인하도록 검수 절차를 정리했다.

남서쪽 길드에 쓸 단독 배치용 건물이다. 접수원 앞에 서 있는 사람과 실내를 지나가는 길드원이 마주칠 수 있도록 중앙에 진입 공간을 두고 가구를 양옆으로 나눈다.

목재 알베도는 ImageGen으로 생성했다. 세로로 흐르는 따뜻한 밤나무 결, 강한 그림자 없는 한옥 목재 표면을 요청했다. [목재 원본](../../Assets/08.Models/Environment/CitadelGuildHall/GuildTimber.png)

## 길드마스터 집무실 증축

### 성채 배치도 02번 월드 배치

[RiverBasin4km 저장 씬](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity)의 `성채 삼중 성곽 / 중성 남서쪽 · 모험가 길드 부지 / CitadelGuildHall`에 원본 프리팹을 1배 크기로 배치했다. 건물 원점 (2271.60, 95.45, 2051.10), Y 회전 211°. 기존 첫 의뢰 접수원을 같은 오브젝트로 유지하고 1층 카운터 안쪽 발판 (2273.94, 96.01, 2054.99)에 세웠다. 2층은 집무실과 배치 지점까지 구현돼 있다. [성채 탑뷰](evidence/citadel-guild/World02Overview.jpg) · [월드 외관](evidence/citadel-guild/World02Guild.jpg) · [접근](evidence/citadel-guild/World02Approach.jpg) · [접수원](evidence/citadel-guild/World02Reception.jpg)

성벽을 따라 건물을 돌리고 경사면에 석축과 현관 앞 보행로를 연결했다. 기존 여관과 차 가판대를 남쪽으로 옮기고, 길드 자리에 있던 농산물·도자기 가판대와 주변 나무 두 그루의 위치를 조정했다. [부지 메시](../../Assets/08.Models/Environment/CitadelGuildHall/CitadelGuildSite.asset)

저장 씬을 다시 열어 프리팹 연결과 접수원 위치를 확인했다. 1층 실내 검사 영역에 외부 충돌체는 0개였다. 주변 지형과 충돌체 476개로 임시 NavMesh를 구워 순환로 양쪽·현관·접수대·2층 집무실을 지나는 11구간이 모두 연결됨을 확인했다. 실제 플레이 조작과 첫 의뢰 보고 대화는 사용자 테스트 대기다.

기존 접수대·공용 탁자·의뢰판과 1층 현관을 보존하고 2층을 증축했다. 건물 외곽은 Unity 기준 23.38×17.45m이며 용마루까지 높이는 12.91m다. 홀 동쪽의 24단 목조 계단과 중간참을 지나 회랑으로 올라간다. ‘길드마스터 집무실’ 현판 아래 양개문을 열어 두었다. 책상 뒤에는 마스터 자리, 맞은편에는 방문객 의자 두 개를 뒀다. [두 층의 역할](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md#모험가-길드의-두-층) · [Unity 외관](evidence/citadel-guild/UnityTwoStoreyExterior.jpg) · [1층 접수 홀](evidence/citadel-guild/UnityTwoStoreyReception.jpg) · [계단](evidence/citadel-guild/UnityTwoStoreyStairs.jpg) · [2층 회랑](evidence/citadel-guild/UnityTwoStoreyGallery.jpg) · [집무실](evidence/citadel-guild/UnityTwoStoreyStudy.jpg)

프리팹에 NPC 배치용 빈 Transform 두 개를 두었다. Unity 로컬 좌표 기준 `Receptionist`는 (0, 0.19, −4.54)에서 +Z, `GuildMaster`는 (5.55, 4.352, −2.00)에서 −X를 바라본다. 방문객이 마주 서는 지점은 (2.65, 4.352, −2.00)이다. 이번 건축 작업에서 캐릭터 생성·대화·퀘스트와 월드 배치는 연결하지 않았다.

첫 임시 NavMesh에서는 홀에서 계단으로 꺾는 길이 끊겼다. 계단 초입을 벽에서 물리고 홀 쪽 난간 시작부를 열어 2.15m 회전 공간을 확보했다. 수정본의 충돌 메시 15개로 다시 구운 Unity Humanoid NavMesh(반지름 0.5m, 높이 2m)에서 정문·접수대·계단참·회랑·집무실·마스터 자리·접수원 자리·정문으로 이어지는 17구간이 모두 PathComplete였다. 집무실 문 중앙의 바닥~문틀 충돌 여유는 2.60m다. 실제 플레이어 입력, NPC 동시 교행과 월드 성능은 사용자 테스트 대기다.

최종본에서는 집무실 후면 회벽을 지붕 경사에 맞춘 연속면으로 마감했다. FBX SHA-256은 D48C667B20D16C3EF91180BB72DE0C24178B4375766A2FB9D799F15B9D2D5106이다. [Blender 외관](evidence/citadel-guild/BlenderTwoStoreyExterior.png) · [집무실 마감](evidence/citadel-guild/BlenderTwoStoreyStudy.png)

## 증축 전 단층 건물의 근접 아트 재작업

초안의 외관·실내에 대해 사용자가 로우폴리 인상이 강하다고 평가했다. 아래 67,156삼각형 버전은 초기 검증 기준이다. 재작업에는 건물용 `environment-artist`와 화면 검토용 `qa-review`를 적용했다. ImageGen으로 길드 직물·유역 지도·가죽 책표지·단청의 [문양 아틀라스](../../Assets/08.Models/Environment/CitadelGuildHall/GuildHeritageAtlas.png)와 기와·회벽·화강암·청동의 [재질 원본](../../Tools/RiverBasinWorld/Source/CitadelGuildHall/GuildSurfaceSources.png)을 만들었다.

Blender MCP에서 현관의 겹지붕과 공포, 꽃무늬 막새, 초석, 등롱과 폭 2.78m의 상아색 양각 현판을 제작했다. 접수대에는 단청·목재 판을 번갈아 끼우고 장부·붓·먹·지도와 길드기를 배치했다. 플레이어 접근 거리에서 현판을 키우고, 벽걸이 지도를 기둥 사이로 옮기고, 지붕면을 뚫던 서까래 끝을 정리했다. 목리 방향과 가구 모서리도 수정했다. [Blender 외관](evidence/citadel-guild/BlenderReworkExterior.png) · [현관](evidence/citadel-guild/BlenderReworkEntrance.png) · [접수대](evidence/citadel-guild/BlenderReworkReception.png)

저장된 Unity 프리팹을 프리뷰 씬에 다시 불러와 네 시점으로 촬영했다. 처마 포함 폭 23.38m, 깊이 17.45m, 높이 9.19m다. 가시 렌더러 90개를 확인했다. 최고 상세도는 315,730삼각형이며 62개 메시에 Unity Mesh LOD가 생성됐다. 각 메시의 최저 단계 합계는 6,275삼각형이다. 재질 14종 모두 URP Lit이고 누락은 0개다. 목재·기와·회벽·화강암·청동에는 알베도와 노멀맵을 연결했다. [Unity 외관](evidence/citadel-guild/UnityReworkExterior.jpg) · [현관 눈높이](evidence/citadel-guild/UnityReworkEntrance.jpg) · [홀](evidence/citadel-guild/UnityReworkInterior.jpg) · [접수대 근접](evidence/citadel-guild/UnityReworkCounter.jpg)

재작업본의 충돌 메시 7개로 임시 NavMesh를 구웠다. 반지름 0.5m, 높이 2m의 Humanoid 설정에서 정문·접수대·양측 통로 13구간 모두 경로를 찾았고 실내 지붕 레이 3개 모두 충돌했다. 월드 실배치, NPC 동시 보행, 성채 조명 아래 미술 인수와 원거리 렌더링 비용은 미검증이다.

독립 검토에서 지적된 책장 반복을 수정했다. 둥근 가죽 책등, 금박 제본, 눕힌 장부, 호리병·뚜껑 단지·보관함으로 각 단을 다르게 배치했다. 모델·재질·프리팹과 해당 meta는 Git 무시 예외에 포함했다. 최종 FBX SHA-256은 85A7A52D488018060201AEFC649F1740D9EBD2DED0580B8D59F3748C2B4FCBC8이다. [책장 근접](evidence/citadel-guild/BlenderReworkArchive.png)

## 원본과 초안 기록

[Unity 프리팹](../../Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelGuildHall.prefab) · [FBX](../../Assets/08.Models/Environment/CitadelGuildHall/CitadelGuildHall.fbx) · [편집용 Blender 원본](../../Tools/RiverBasinWorld/Source/CitadelGuildHall/CitadelGuildHall.blend) · [제작 스크립트](../../Tools/RiverBasinWorld/Source/CitadelGuildHall/build_guild.py)

Astra 아티스트가 Blender MCP로 외관과 실내를 제작했다. 실내는 약 20×12m이고, Unity 프리팹의 처마 포함 외곽은 폭 23.38m, 깊이 17.45m, 높이 8.80m다. 정문 경사로, 접수대, 실내외 의뢰판, 양쪽 공용 탁자 네 개와 책장을 갖췄다. Unity 원점 기준 입구는 로컬 +Z 쪽이다.

- Blender에서 서까래와 측벽 상단의 돌출을 수정하고 외관과 접수대 시야를 확인했다. [외관](evidence/citadel-guild/BlenderExterior.png) · [실내](evidence/citadel-guild/BlenderInterior.png)
- Unity에서 저장 프리팹을 프리뷰 씬에 다시 불러왔다. 가시 메시 53개, 67,156삼각형, 물리 메시 7개이고 가시 메시의 재질 누락은 0개였다. URP Lit 재질과 목재 알베도를 적용했다. [Unity 외관](evidence/citadel-guild/UnityExterior.jpg) · [Unity 실내](evidence/citadel-guild/UnityInterior.jpg)
- 프리팹의 물리 메시로 임시 NavMesh를 생성했다. 프로젝트 Humanoid 설정(반지름 0.5m, 높이 2m)에서 정문 경사로, 접수대 앞, 양측 탁자 사이와 외곽 통로를 잇는 연속 13구간 모두 PathComplete였다. 실내 3곳에서 위쪽으로 쏜 레이가 지붕 충돌면에 모두 닿았다. [카메라 가림 규칙](../../Assets/10.Datas/Camera/CameraOccluderNameRules.asset)
- 실제 성채 필지 배치, 월드 NavMesh 및 길드원 AI 연결은 후속 작업이다. 실제 TPS 카메라, 여러 길드원의 동시 교행과 미술 품질은 사용자 테스트 대기다.
