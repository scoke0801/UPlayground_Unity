# 중앙 성채 군수 시설

## 군중 생활

- `Motion/VerifyStation.csx`는 저장한 편집 씬에서 주민 복제본을 별도 미리보기 씬에 두고 시작·종료 포즈 경계와 보정 전후 양발 위치를 비교한다. 원본 모션 자체의 발 미끄러짐을 측정한 값은 아니다.

- `Motion/observations.mjs`는 구매 클립과 저작한 클립을 묶는다. 기존 모션 세트는 덮어쓰지 않는다. 낮은 식탁과 책상은 `Motion/BakeObservation.csx`에서 머리, 목, 가슴, 허리 순으로 시차를 두어 보정했다. 재생성 시 기존 애니메이션 메타와 GUID를 보존한다.
- `Motion/ObserveStation.csx`는 직접 시작한 격리 Play에서만 실행한다. 지휘 정자 예시는 `string key="WatchGarden"; int slot=0; var localEye=new Vector3(1.84f,1.79f,.2f); var localTarget=new Vector3(0,1.05f,.5f);`이다. 결과는 output/CitadelPose의 보조 카메라 영상 프레임이다. 외부 조작이나 시간 변경은 별도로 기록한다.
- 진열대 확인·판독·경계에는 작업 소품을 생성하지 않는다. 물건을 잡아야 하는 모션은 승인된 현장 소품과 정렬, 인계·반환을 연결한 뒤 사용한다. 접촉 없는 관찰을 세탁·반죽·운반 완료로 세지 않는다. `Motion/audit.mjs --strict`로 포즈와 손 작업의 재도입, 책상·포목의 메시와 재질 참조를 검사한다.
- 지휘 지도와 포목은 `Tools/CitadelSupply/DeskUpgrade`에서 제작했다. 기존 FBX의 건물과 충돌체를 보존하고 프리팹의 VIS LOD0·1만 바꾼다. 슬롯 순서는 Supply, Desk다. Git 추적 밖 에셋을 이식할 때는 `Assets/Art/CitadelDeskUpgrade`, `Assets/07.Animations/LivingWorld/NPC/LW_ReadSurface.anim`, `LW_CheckLowTable.anim`과 각 메타도 함께 전달한다.

- 저장소 루트에서 `uv run --offline --no-project python -X utf8 Tools/RiverBasinWorld/CitadelLife/population.py`로 주민 지도를 갱신한다. `node Tools/RiverBasinWorld/CitadelLife/Motion/audit.mjs`는 구매 후보와 곡선, 손 소품의 저장 참조를 검사한다. 변경을 확인한 뒤에만 `--write`로 표를 갱신한다. `--strict`는 미연결도 실패 처리한다.
- `CheckProgress.cs`는 Unity 내장 Mono와 csc로 실행한다. Library/ScriptAssemblies의 UPlayGround.Data.dll, Mono의 Facades/netstandard.dll 및 프로젝트 Newtonsoft.Json.dll을 참조한다. UnityEngine 모듈과 Actor 어셈블리도 MONO_PATH에 포함한다. 실제 세이브 슬롯을 열지 않는다.
- 아래 씬 선언을 붙여 C# 6 본문으로 실행한다. `Motion/InstallRepair.csx`는 깨끗한 편집 씬에서만 수선대와 실물 망치를 연결한다. 사용자 편집이 있거나 이미 연결된 경우 중단한다. 캡슐·접근 검사 실패 시 Undo 전체를 되돌린다. 저장은 별도다.
- `Motion/ObserveRepair.csx`는 직접 시작한 격리 Play에서만 사용한다. 플레이어를 입구에 옮겨 카메라를 돌리고 120게임초 동안 작업자 이동, 손 거리와 게임 카메라 사진을 기록한다. `ProfileCrowd.csx`는 촬영과 동시에 실행하지 않는다. 최대 300개 관측 프레임의 Editor 카운터를 수집한다. -1은 미수집이며 Renderer.isVisible은 다른 카메라도 포함한다. 두 도구는 output/CitadelProgress 아래에 기록한다.
- `node Tools/RiverBasinWorld/CitadelLife/verify-crowd.mjs`로 보고서 링크를 검사한다. 기존 생활권 사진은 living.html에 내장돼 있다. 개별 집계 CSV에 의존하는 이전 배치 스크립트로 보고서를 덮어쓰지 않는다.

## 현재 생활권 검증

현재 배치 원본은 저장된 RiverBasin4km 프리뷰다. 아래 저작 파일은 최초 적용 기록이다. 기존 배치 위에 다시 실행하지 않는다.

- 교체용 FBX와 검사 자료는 `Tools/CitadelSupply/remainder`에 있다. `ReplaceCourts.csx`는 우물·망루·누마루 농가를 교체하고, `ShopDetails.csx`는 상점·농가의 기존 집기 메시를 3단계 LOD로 바꾼다. 기존 프리팹과 주소는 유지한다.
- `Furnish.tsv`의 x·z는 회전 적용 후 렌더러 경계 중심, y는 접지 위치다. `Furnish.csx`가 배치한 57개는 `실내와 툇마루 살림`에 속한다. `Lanes.csx`는 13개 필지별로 샛길과 식생을 만들며 `MarketShoulder.csx`는 진입 경사로 상부로 나온 두 표면을 정리한다.
- `Underfloor.csx`와 `UnderfloorEdge.csx`는 기존 지형 격자에서 마루를 관통하던 부분을 두 차례 정리한 이력이다. 새 지역에 적용할 때는 좌표, 고도, 지형 자산, 연결로를 다시 실측한다.
- 소품 변경 후에는 이동하는 주민을 베이크에서 제외하고 `RefreshDistricts.csx`로 보행을 갱신한다. `DistrictResidents.csx`는 최초 배치용이다. 기존 주민의 좌표 보정은 ID와 프리팹 연결을 유지한다. NPC 검사는 반경 0.5m, 높이 2m, 바닥 여유 2cm이며 작업점 점유와 경유점 왕복을 확인한다.
- `VisitResidents.csx`와 `ResidentCycle.csx`는 격리 Play에서만 한 번에 하나씩 사용한다. 플레이어 위치와 시점을 강제로 바꾸고 기존 TSV와 사진을 갱신하므로 다른 조작이 없는지 확인하고 이전 결과를 보존한다. 첫 방문의 moving 파일은 작업 전 사진이다. 실제 보행은 연속 기록에서 Npc_Walk와 좌표 변화를 확인한다. 두 번째 순회는 보조 카메라로 촬영한다.
- 씬을 저장한 후 CitadelAssetAudit.Write로 living.csv를 갱신한다. 저장소 루트에서 `node Tools/RiverBasinWorld/CitadelLife/living-report.mjs`와 `node Tools/RiverBasinWorld/CitadelLife/verify-living.mjs`를 순서대로 실행한다. 기존 verify.mjs와 verify-districts.mjs는 이전 조사표도 검사하므로 별도로 유지한다.

[설계](../../../Assets/docs/design/world-art/open-world/CITADEL_LIFE.md) · [상태](../../../docs/work-status/citadel-life.md) · [사진](../../../docs/work-status/evidence/citadel/index.html)

저장된 RiverBasin4km 프리뷰가 배치 원본이다. Unity MCP의 execute_code에서 C# 6 본문 앞에 다음 선언을 둔다.

```cs
var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
```

## 조사

- 편집기에서 UPlayGround.Tool.Editor.Map.CitadelAssetAudit.Write(GameObject.Find("성채 삼중 성곽"), "docs/work-status/evidence/citadel/final.csv")로 배치를 조사한다. WriteCatalog는 Environment, Prop, FX, 프로젝트 환경, WorldBuilder 다섯 폴더를 나눠 catalog0.csv부터 catalog4.csv까지 작성한다. catalog.mjs는 압축본을 만들고 해시로 재확인한다. 총 행은 비활성·하위 LOD 포함이다.
- 저장 이후 저장소 루트에서 `node Tools/RiverBasinWorld/CitadelLife/verify.mjs`를 실행한다. 기존 조사표만으로 새로운 씬 변경을 탐지할 수 없으므로 다시 조사한다.
- Check.csx는 플레이어 캡슐과 정적 충돌을 검사한다. NPC의 작업점 점유와 대화는 실제 플레이에서 확인한다.

## 최초 제작 순서

WeighHouse는 Blender FBX와 아틀라스 반입 후 사용한다. Place는 교체 전 화물 상자 7개가 있는 필지에만 적용한다. Ground는 교체한 상자를 정렬한다. Trail과 Lights는 다짐마당과 등잔, Fit은 길드와 상점의 기본 메시 5개 교체용이다. Nav로 남문 보행을 만들고 ClearRoofs로 문루를 제외한 다음 Residents로 성곽 직속에 주민을 배치한다. RouteFix로 복귀점을 연결한다. 회전된 건물 하위에 KCC를 두면 좌표 변환 오차가 쌓인다. 일괄 재실행하지 않는다. 기존 NavMesh와 작업점, 사용자 수정이 있는 씬에서는 대상 변경을 대조하고 별개로 검증한다.

## 남문 보강과 보급 시설 교체

이미 저장한 씬에는 Check와 Entries로 경로를 재검사한다. verify.mjs는 세 구형 프리팹 GUID와 수치표, 보고서 링크를 확인한다. 원본 복구나 새 배치가 필요할 때만 아래 제작 순서를 참고한다.

1. Footings는 기단 하단을 측정한다. StoneUV는 생성한 기단 두 메시의 줄눈 폭을 맞춘다. LevelYard는 검량소 지형을 다진다. 수정 후 Trail로 길을 다시 투영한다.
2. Tools/CitadelSupply 아래 granary와 renew에서 검증한 FBX 세 개를 Assets/Art/CitadelSupply에 반입한다. Granary와 Renew로 옛 건물을 교체하고 MatchLights로 등잔을 건물에 묶는다.
3. DepotNav는 동쪽 물류창고에 한 번 적용한다. ClearRoofs는 남문 보행 데이터를 다시 굽는다. Reground로 주민 높이를 맞춘 다음 일과와 출입구를 재검사한다. 남문과 물류창고 사이의 전역 경로를 검증하는 절차는 별도로 필요하다.

## 내성·중성·외성 교체 작업

저장 씬에서 DistrictPaths와 verify-districts.mjs로 재검사한다. Districts에는 교체할 이름의 문자열 배열 selection을 전달한다. 교체 전 원본이 남아 있는 필지에서만 쓴다. north, east, west, terraces의 FBX는 Tools/CitadelSupply 아래에 있으며 Unity 반입 폴더는 Assets/Art/CitadelDistricts다.

Masonry는 높이와 충돌을 유지한 채 기단 측면을 나눈다. GardenPads는 두 정자만 대상으로 한다. JarShelves는 활성 장독대 교체, DailyYards는 작업용 짐, DistrictLife는 조명·식생·세척조 수면용이다. 최초 보행 생성은 DistrictNav와 WestApproach다. 기존 데이터는 RefreshDistricts로 다시 굽는다. 서쪽은 B3 복제본을 사용하며 별도 표면을 중첩하지 않는다. B3 원본 보존 여부와 필지 밖 경로는 별도로 확인한다.

## 촬영

중앙 성채의 수선 모션은 LW_TimberRepair와 LW_TimberEnd다. 호수마을 원본의 repair.json 및 repair.svg는 성채 기준으로 쓰지 않는다. 이전 성채 수선대를 변환할 때만 Motion/UpgradeTimber.csx를 사용한다. 저장 씬에서 Motion/VerifyTimber.csx로 실측한 뒤 직접 시작한 격리 Play에서 Motion/ObserveTimber.csx로 42장까지 촬영한다. 보조 카메라의 contact.tsv는 작업점 로컬 좌표와 손가락 끝마디 중점에서 손잡이까지의 거리(m)를 기록한다. 촬영 중 성능은 측정하지 않는다.

이식 시 Git 추적 밖의 Assets/07.Animations/LivingWorld/NPC/LW_Timber{Reach,DoubleTap,Release}.anim과 Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/LW_Timber{Repair,End}.asset 및 각각의 .meta를 함께 옮긴다. Motion/BakeTimber.csx는 기존 파일이 없는 환경에서 구매 원본으로 재생성할 때만 쓴다. 새 GUID를 발급하면 씬과 설치 스크립트의 참조를 다시 확인한다.

Capture 앞에 문자열 prefix를 지정한다. Editor 보조 카메라로 촬영한다. GameCamera와 Frame은 격리 Play에서만 실행한다. 각각 파일명 문자열 id와 file을 선언한다. Frame은 60프레임 후 자동 종료한다. 실제 TPS 검수에서는 시작점 이동과 보조 입력을 구분한다. 야간 기준 카메라 (2445.70, 62.50, 1721.57), 각도 (14, 90.45, 0), 품질 0. 렌더 비용은 같은 조건을 맞춘 뒤에만 비교한다.
