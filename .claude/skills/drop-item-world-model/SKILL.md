---
name: drop-item-world-model
description: "UPlayground 바닥 드롭 아이템의 3D 소품 제작과 품질 개선, 아이콘과 모델 대조, ItemSO.worldPrefab 연결, Blender 선택 재생성, Unity 사진 검수에 사용한다. 장비 장착과 일반 환경 배치는 별도 지침을 따른다."
---

# 드롭 아이템 월드 모델

프로젝트 루트 기준으로 `Assets/docs/guide/DROP_ITEM_WORLD_MODEL_AUTHORING_GUIDE.md`, `.claude/skills/uplayground-environment-assets/references/props.md`, `docs/work-status/icon-review.md`를 먼저 읽는다. 세부 조형 기준과 재사용 촬영 코드는 공통 소품 스킬에서 관리한다.

## 원본 확인

- 아이템 이름과 ID로 SO를 찾고 `icon`의 GUID와 fileID, `worldPrefab`, FBX, 재질과 텍스처를 차례로 확인한다. 프리팹이 없는 경우 장비의 장착 모델과 메달 대체 경로를 확인한다. 장비 변경은 별도 범위다.
- 원본과 대상을 구분한다. 구매 팩과 다른 아이템이 함께 쓰는 원본은 보존하고 전용 프리팹을 만든다. 기존 프로젝트 제작 모델을 수정하면 해당 FBX와 프리팹 GUID, SO의 다른 필드, 공용 드롭 연출과 획득 판정을 유지한다.
- `GroundDropRepresentation`은 메시 바운드 중심을 회전축에 두고 최대 축을 활성 `GroundDropSettingsSO.tokenSize`에 맞춘다. 원본 크기와 표시 크기를 따로 기록한다. FieldDrops는 제작 최대 축 0.30m, 본편 설정 0.38m였으므로 현재 데이터로 다시 확인한다.

## FieldDrops 제작과 연결

Astra가 Blender MCP에서 제작하고 ImageGen 표면을 연결한다. 공통 소품 지침에 따라 수정 전 사진과 비대상 해시를 확보한다. 도형을 공유할지는 실루엣으로 결정한다. 같은 계열의 물약도 병 모양이나 등급 장식이 다르면 메시를 구분한다.

| 제작 원본 | 선택 실행 변수 | Unity 재질 |
|---|---|---|
| Tools/Art/FieldDrops/craft.py | craft_only=True, craft_targets에 대상 이름 집합 | CraftDrops.mat |
| Tools/Art/FieldDrops/detail.py | detail_only=True, detail_targets에 대상 이름 집합 | DropDetail.mat |
| Tools/Art/FieldDrops/build.py 기본 모델 | 전체 재생성 전용. 일부만 바꾸면 별도 임시 출력에서 대상만 가져온다 | FieldDrops.mat |

Blender에서 프로젝트 절대 경로로 다음 예시를 실행한다. 단독 파일의 생성 함수는 공용 좌표·UV 함수를 사용하므로 build.py를 진입점으로 쓴다. 선택 변수 없이 실행하면 전체 25종이 다시 생성된다.

```python
import runpy
from pathlib import Path
root = Path("C:/UsingProject/UnityProject/UPlayground")  # 현재 작업 루트로 교체
runpy.run_path(str(root / "Tools/Art/FieldDrops/build.py"),
               init_globals={"craft_only": True, "craft_targets": {"SaltSack"}})
```

- 새 종류는 기존 대상 집합에 자동으로 들어가지 않는다. 신규 생성 함수와 명시적 대상 집합, 개수 검사, 전용 UV와 재질, 프리팹과 SO 연결을 함께 갱신한다. 기존 표면 칸을 바꾸면 그 칸을 참조하는 모델도 재검수한다.
- `Assets/05.Models/FieldDrops/`에서 애니메이션·카메라·빛·자동 재질 임포트를 끄고 UV, 노멀과 축척을 확인한다. `Assets/03.Prefabs/FieldDrops/`에 표시용 메시와 대응 재질만 연결한다. 스크립트·물리 컴포넌트는 붙이지 않는다. 새 연결은 Unity SerializedObject로 worldPrefab만 교체하고 저장 후 다시 읽는다. 기존 연결은 재사용한다.
- 기존 개별 모델은 `ArtSource/DropItems/MANIFEST.md`와 [개별 타일 파일럿](references/individual-pilot.md)을 참조한다. 그 경로의 생성 템플릿을 FieldDrops에 일괄 적용하지 않는다.

## 검증

1. 저장된 SO에서 프리팹·메시·재질·색상 맵·선형 마스크를 역추적한다. 프리뷰에서 같은 카메라로 전후를 비교하고 측면과 반대편도 살핀다. 임포트 타임아웃 후에는 먼저 저장본을 읽어 중복 생성을 막는다.
2. 실제 플레이 검증은 프로젝트 테스트 지침과 `.claude/skills/uplayground-playtest/SKILL.md`의 격리 세션 절차를 따른다. 활성 맵과 고유 sourceId, 자동 수거 여부를 확인한다. Visual/Token/WorldModel의 최대 축·회전 중심·충돌, 근거리와 이동 중 식별, 어두운 장소와 풀숲, 획득과 저장 복원을 구분한다. 임시로 바꾼 시간·펫·씬 상태는 원래대로 복원한다.
3. 표시 경로를 바꾼 경우 GroundDropPresentationTests를 확인하고 드롭 결정이나 저장 동작에 영향이 있으면 ItemDropResolverTests와 GroundDropLedgerTests도 확인한다. 사용자 플레이 및 미술 판정과 기술 검사를 분리한다.
4. 사진, 삼각형 수, 미검증 항목과 원본 경로를 작업 상태와 위키에 반영한다. 출력 폴더의 임시 사진 경로를 최종 근거로 쓰지 않는다.
