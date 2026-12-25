# 호수 마을 프리뷰 도구

기준 씬은 `RiverBasin4km`다. 저장된 씬이 배치 원본이며 아래 파일은 해당 작업의 검사 및 저작 기록이다. 실행 전 편집기 상태·저장되지 않은 변경·기존 배치부터 확인한다. 다른 마을에서 건물 이름이나 좌표를 복사하지 않는다.

Unity MCP의 `execute_code`에서 C# 6 본문 앞에 다음 선언을 붙인다. `../LakeLifeAudit.cs`는 선언 없이 실행한다.

```cs
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var root=GameObject.Find("RiverBasin · 호수 마을 나루와 장터").transform;
```

## 검사

저장 후 `node Tools/RiverBasinWorld/LakeLife/check-craft.mjs`로 구형 용기 재사용과 신규 메시, 부두, 사진 링크를 검사한다. `ImportCraft`와 `SwapCraft`, `FinishCraft`는 최초 제작과 구형 배치를 옮긴 기록이다. 재배치할 때는 Workshop 프리팹을 사용한다. 과거 부두를 `Harbor`부터 재구축할 경우 하역등 설치 후 `Wharf`까지 적용해야 한다. `Capture`의 vessels는 촬영 중 주민 렌더러를 잠시 숨기고 복구한다.

- 편집 상태에서 `Doors.csx`는 문별로 닫힘부터 개방까지 13개 위치에서 새 소품과의 관통을 검사한다. 중앙 반경 39cm와 문짝의 거리 판정이며 통과 입력이나 실제 점유 차단 코루틴까지 확인하지 않는다.
- `Measure.csx`는 활성 일과, 대피점, 경유점, 외부 메시와 시작점에서의 경로를 기록한다. 외부 CSV의 충돌체와 LOD 그룹 수는 소품 묶음 단위로 반복되므로 행별로 합산하지 않는다.
- `Capture.csx`에는 예를 들어 `var prefix="inspection";var ids="03_01,08_01";var overview=true;`를 추가한다. 촬영 이름이 같으면 기존 사진을 교체한다. clock은 임시 광원을 사용하는 편집 모드 검수로 한정한다.
- 격리 플레이에서만 `FrameCost.csx`와 `LodCost.csx`를 사용한다. 제자리에서 72프레임을 확보하고 복원 구간까지 파일이 생성된 뒤 판정한다. 첫 검사는 추가 렌더러 표시, 두 번째는 주민 원거리 컬링을 비교한다. 프레임 통계에 다른 에디터 렌더링도 포함된다.

## 배치 기록

1. `Rack`과 `ArchiveRack`으로 건어대 모델을 이관하고 메시 자산을 분리했다. `Yards`의 정수 pass 1·2·3은 육상 마당, 누락분 보완, 정원 순서다. 보완 목록은 해당 시점의 누락분 전용이다.
2. `Harbor`는 북쪽 수리소를 조정하며 `Moor`는 고정된 어선의 실제 위치에 맞춘다. 배나 말뚝 이동 시 `../LakeLifeArt/MooringLine.py`의 접점을 다시 계산한다. `Lights`, `InnLight`, `Details`는 기본 조명, 주막 받침, 하역등 및 식기 순서다.
3. `Npcs`와 `Routes`는 새 일반 주민을 연결하고 통행 불가 분기를 비활성 상태로 남긴다. `ResidentLod`는 격리 실험이면 `bool preview=true;`, 편집 배치면 `bool preview=false;`를 추가한다. `EastNav`는 동쪽 데이터를 처음 생성할 때 사용한 도구다. 지형과 장애물 변경 후에는 별도 재검사가 필요하다.
4. `Save`는 현재 프리뷰 씬 전체를 저장한다. 검사만 수행할 때는 사용하지 않는다.

추가 배치에서 `Wash`는 합숙소 빨랫줄을 배치하고 `WorkSurfaces`와 `CrateTops`는 순서대로 작업 소품과 받침을 놓는다. 열린 상자에는 받침이 필요하므로 두 본문을 연이어 실행하고 jobs 사진에서 지지점을 확인한다. `Capture`의 detail은 계류줄과 식기, people은 동작을 재생하기 전의 작업점 배치 사진이다.

저장 후 저장소 루트에서 `node Tools/RiverBasinWorld/LakeLife/check.mjs`와 `node Tools/RiverBasinWorld/LakeLifeSchedules/check.mjs`를 실행해 문서·씬·일정 참조를 확인한다. 이전 촬영본을 현재 플레이 판정에 재사용하지 않는다.
