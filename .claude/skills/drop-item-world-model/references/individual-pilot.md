# 개별 타일 방식 파일럿 기록

2026년 11월 개별 모델 재현용이다. 현행 제작·플레이는 상위 SKILL.md를 따른다. 아래 templates 경로는 스킬 루트 기준이다.

## 1. 사전 점검 (세션마다)

| 확인 | 방법 |
|---|---|
| Blender | `mcp__blender__get_blendfile_summary_path_info`로 열린 파일을 본다. 사용자 작업이 열려 있으면 **대화형 세션은 건드리지 않고** 백그라운드 CLI `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe -b --factory-startup -P <script>`로 작업한다. |
| Codex | `codex exec`로 실제 PNG가 생성되는지 확인한다. 실패하면 절차 텍스처로 대체하지 말고 중단·보고한다. |
| Unity | `read_console` error 0, Play Mode 아님. 다른 작업의 미완성 코드로 컴파일 에러가 나면 **고치지 말고** 기다린 뒤 강제 refresh한다. |
| 진행 상태 | MANIFEST의 상태표와 "다음 작업"을 읽는다. |

## 2. 텍스처 (Codex CLI)

출력은 `ArtSource/DropItems/<ItemId>/codex/`로 제한한다.

```bash
mkdir -p "ArtSource/DropItems/<ItemId>/codex" && codex exec --skip-git-repo-check --sandbox workspace-write \
  -C "C:/UsingProject/UnityProject/UPlayground/ArtSource/DropItems/<ItemId>/codex" "<프롬프트>" 2>&1 | tail -5
```

프롬프트는 지침 §6 템플릿에 아래 두 줄을 앞에 붙인다(파일럿에서 검증된 형태):

```text
이미지 생성 도구로 이미지를 1장 생성하고, 512x512 PNG로 리사이즈해 현재 작업 디렉터리에 <ItemId>_Tile.png 이름으로 저장하라. 다른 파일은 만들지 마라.
표면: <재질>. 손그림 느낌의 스타일라이즈드 게임 아트, 사실적 사진 아님.
```

- 결과는 Read로 직접 보고 판정한다(평평한 알베도인지, 하이라이트·글자 없는지).
- 실제 사용한 프롬프트 전문을 MANIFEST에 붙인다.

## 3. 모델 (Blender CLI 스크립트)

> 2차 세션부터는 공용 라이브러리 `ArtSource/DropItems/_lib/dropitem_lib.py`를 쓴다(아이템 스크립트는 `build_shape`·영역·칠하기만, 예: `Feather/build_Feather.py`). 일괄 실행 `bash ArtSource/DropItems/_lib/build_all.sh <ItemId>...`, Codex는 `bash ArtSource/DropItems/_prompts/run_codex.sh <ItemId>`. 라이브러리에는 섬별 법선 자동 반전, `solidify_apply(even=False)`, 납작한 물체용 `tilt_parts`(45° 세우기 — 눕힌 판은 플레이 카메라에서 선으로만 보임), `make_slab`·`make_tube`·`make_sheet`·`uv_caps_and_sides`가 있다. 아래 템플릿은 라이브러리 이전 방식이다.

`templates/build_template.py`를 `ArtSource/DropItems/<ItemId>/build_<ItemId>.py`로 복사하고 `build_shape()`와 아틀라스 영역만 아이템에 맞게 바꾼다. 실제 사례는 `ArtSource/DropItems/AnimalMeat/build_AnimalMeat.py`다.

- **단일 머티리얼 + 512² 아틀라스**: Codex 타일은 큰 영역(예: 좌 3/4)에 1회 매핑한다. 뼈·단면·라벨 같은 색 구획은 Blender에서 numpy로 단색 또는 절차 생성해 별도 영역에 넣는다. 부품마다 `smart_project` 후 영역 사각형에 맞춰 축소하므로 UV가 겹치지 않는다.
- 부품을 따로 만든 뒤 join하고, 피벗은 **바닥 중심**으로 정점을 옮긴다(+Z 위, 긴 변 X).
- 스크립트는 기존 FBX·텍스처가 있으면 종료한다. 내가 만든 파일을 다시 만들 때만 `DROPITEM_ALLOW_REBUILD=1`을 쓴다.
- 출력 `DROPITEM_RESULT {json}`의 기준: tris 500~1,500 / uv_out_of_range 0 / non_manifold_edges 0 / zero_area_faces 0 / inward_faces 0 / material_slots 1 / scale 1.
- 법선 검사는 **섬별 부호 부피**로 한다. 전체 중심 기준 휴리스틱은 여러 부품 메시에서 오탐한다(파일럿에서 뼈 마디 60면 오탐).
- `_preview.png`(EEVEE)는 실루엣 확인용일 뿐 검수 근거가 아니다.

실행:

```bash
"/c/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup \
  -P "C:/UsingProject/UnityProject/UPlayground/ArtSource/DropItems/<ItemId>/build_<ItemId>.py" 2>&1 \
  | grep -E "DROPITEM_RESULT|Error|Traceback|EXISTS"
```

## 4. Unity 연결

`templates/unity_connect.cs`의 본문을 `mcp__UnityMCP__execute_code`로 실행한다. 상단의 `item`과 `soPath`만 바꾼다.

- 하는 일: 텍스처 sRGB·Mip·max 512·압축 / ModelImporter scale 1·애니·카메라·라이트·콜라이더 끔·머티리얼 임포트 None / `Materials/<ItemId>.mat`(URP/Lit, Smoothness 0.25) 생성 / `Assets/03.Prefabs/Item/World/WorldItem_<ItemId>.prefab` 저장 / `SerializedObject`로 `worldPrefab`만 설정.
- 머티리얼이나 프리팹이 이미 있으면 `EXISTS`를 반환하고 아무것도 하지 않는다(덮어쓰기 금지).
- 임포트 직후 MCP 연결이 끊기거나 에디터가 무응답이 될 수 있다. 다시 실행하지 말고 응답 복귀를 기다린 뒤 **결과만 조회**한다. 생성 여부는 `File.Exists`와 `LoadAssetAtPath`로 확인한다.
- 데이터 보존은 `git diff -- <ItemSO 경로>`로 확인한다. 추가된 줄이 `worldPrefab` 한 줄뿐이어야 한다.
- 변형군(HP 포션 등)은 FBX·메시를 공유하고 머티리얼(`_BaseColor` 또는 텍스처)만 나눈다. 프리팹은 아이템마다 만든다.
