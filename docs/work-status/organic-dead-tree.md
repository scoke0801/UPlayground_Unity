# 유기체 고사목 교체 (LakeVillageWorld)

## 현재 상태

- 판정: 새 모델 `Terrain_DeadTree_Organic` 제작·Unity 임포트 완료. LakeVillageWorld 고사목 3개 제자리 교체는 **씬 미저장** 상태로 남겼다(2026-11-15 기준). 미술 품질과 Play 반응(피격·연소·비·채집·LOD)은 `사용자 테스트 대기`.
- 함정:
  - 재생성 계획 JSON(`empty-space-plan.json`, `marked-infill-plan.json`)은 기존 프리팹 경로를 참조한다. 재생성 스크립트를 돌리면 기존 고사목으로 돌아간다.
  - `dead-tree-destruction-apply.csx`는 새 구조와 맞지 않아 파괴 연결 전에 수정해야 한다.
  - 새 모델은 기존보다 24% 커서 교체 시 약 ×0.81 보정이 필요하다. 원 피벗이 지형 아래라 축소와 겹치면 뿌리가 묻힌다.
- 다음 행동: 씬 저장 여부를 사용자와 확인하고, 재생성 계획 JSON의 프리팹 경로를 갱신한 뒤 파괴 연결 스크립트를 고친다.
- 정본: [organic-modeling-quality 스킬](../../.claude/skills/organic-modeling-quality/SKILL.md) · [공용 Blender 함수](../../.claude/skills/organic-modeling-quality/templates/organic_lib.py) · 분야 위키 [월드와 아트](../wiki/world-art.md)

## 단계 기록

이 기록은 2026-12-11 위키 정리 때 `docs/wiki/world-art.md`(커밋 `fcb56f6a`)의 「유기체 모델링 품질 스킬」 절에서 옮겼다. 당시 비교 렌더가 있던 `output/PoorVillage/`는 2026-12-11 정리로 삭제됐다.

### 스킬 작성 (2026-11-15)

- 구매 팩 FBX 20개 실측: 전부 스무스 셰이딩 100%·커스텀 노멀. 각져 보이는 원인은 셰이딩이 아니라 형태다. LOD0 삼각형 수는 활엽수 줄기 약 1,400~3,000, 고사목 1,810~24,826, 그루터기 890, 통나무 744~860, 바위 소 160~433/중 252~1,334/대 5,150. LOD1은 55~75%, LOD2는 30~55%.
- 검증: Blender 5.2.2 백그라운드 CLI에서 레시피 5종(나무·고사목·바위·통나무·그루터기)이 수치 기준 통과, FBX 왕복에서 tris·스무딩·노멀 보존.

### 첫 적용 비교 (Blender CLI 임시 씬, 저장·Unity 변경 없음)

기존 `Terrain_DeadTree`(844 tris, 스무스 69%, 90° 직각 에지, 막대형 뿌리·가지 15조각)와 새 레시피 고사목(3,996 tris, 스무스 100%, 중앙 에지각 13°, 한 덩어리)을 4구도로 렌더 비교했다. 새 쪽은 뿌리·가지가 줄기에서 이어져 나오고 실루엣이 유기적이다. 뿌리 굴곡은 아직 약하다.

### Unity 첫 적용 (A안 별도 에셋)

`ArtSource/PoorVillage/build_deadtree_organic.py`(seed 37, base_r 0.55)로 `Assets/08.Models/PoorVillage/Terrain_DeadTree_Organic.fbx`(LOD0/1/2 3,990/2,592/1,596 tris, 기존 meta 설정 동일)와 같은 이름의 프리팹(PoorHouse_Wood_Weathered 재질, LOD2 MeshCollider)을 만들었다. 프리뷰 씬 비교 렌더에서 Y-up·스케일 1·밑동 접지를 확인했다. 새 쪽이 높이 6.54m로 기존 5.28m보다 24% 크다. LOD2 p90 에지각이 45.9°로 기준을 조금 넘는다.

### 고사목 3개 교체

사용자 승인 후 LakeVillageWorld의 empty-space-0031·marked-0018·marked-0024를 `Terrain_DeadTree_Organic`으로 제자리 교체했다(Undo 1그룹, **씬 미저장**). 이름·경로·회전·SceneEntityId·placementGuid를 보존했다. 배율 ×0.8075로 높이를 기존과 같게(6.60/7.92/7.13m) 맞췄고 marked-0024만 접지를 위해 0.133m 내렸다. 반응 바인딩은 LOD 렌더러 3개와 루트 MeshCollider·입력 Box로 다시 연결하고 입력 범위·샘플을 새 형태에 맞췄다. `_sourceId`는 새 프리팹 GUID로 갱신했다. 교체로 생긴 null 참조·Console 오류 0. 한계: 뿌리 노출 부족, "부러진 고목" 인상 약화.

### 미수행

대화형 Blender MCP 실행, lilToon 화면 확인, 석조 소품 실증, 버텍스 컬러·AO 베이크. 렌더는 셰이딩·실루엣 확인일 뿐 미술 인수가 아니다.
