---
name: uplayground-ragdoll
description: "UPlayground에서 몬스터·액터 프리팹에 렉돌(래그돌, ragdoll)을 배치·재배치·제거하고 부위 피격, 사망 시 구겨짐과 착지 후 덜렁거림, 부활 시 복원을 검증한다. 사망 물리의 다방향 비교 촬영에도 사용한다."
---

# UPlayground 액터 렉돌

저장소 루트의 [작업 규칙](../../../AGENTS.md), [전투 위키](../../../docs/wiki/combat.md), [렉돌 현황](../../../docs/work-status/actor-ragdoll.md)을 실제 프리팹과 대조한다. 진단·촬영만 요청받으면 저장된 프리팹과 공통 설정을 보존한다.

## 대상과 변경 범위

1. `Assets/10.Datas/Actor/DataBase/*.asset`에서 정확한 `actorId`와 `prefab` GUID를 찾고 `AssetDatabase.GUIDToAssetPath` 또는 대상 `.prefab.meta`와 대조한다. 같은 모델을 쓰는 다른 변형이나 구매 원본에 일괄 적용하지 않는다.
2. [몬스터 연동](../../../Assets/02.Scripts/GameActor/Object/Monster/MonsterActor.Ragdoll.cs)은 같은 오브젝트에서 `ActorRagdoll`을 찾는다. [호출부](../../../Assets/02.Scripts/GameActor/Object/Monster/MonsterActor.cs)의 일반 피격·마무리 공격·사망·부활 경로를 확인한다. 다른 액터는 동등한 호출부가 있는지 먼저 조사한다. 컴포넌트만 붙이고 게임 연동 완료로 판단하지 않는다.
3. 기존 컴포넌트, 직접 자식 `RagdollProxy`, 프리팹 상속·오버라이드, Animator와 Avatar, 모델 스케일을 확인한다. 정상 배치된 대상의 잔동작만 조정할 때는 재배치가 필요 없다. 리그·본 참조가 바뀌었거나 물리 형상을 새로 만들 때 재배치한다.

## 프리팹 적용

- Git에서 제외된 프리팹도 있다. 저장 전 원본과 `.meta`를 식별하고 복구 가능한 사본을 Assets 밖 작업 폴더에 둔다. 기존 루트 튜닝과 본별 값, 수동 조정한 조인트·콜라이더를 기록한다. [빌더](../../../Assets/02.Scripts/GameActor/Editor/Ragdoll/ActorRagdollBuilder.cs)는 루트 컴포넌트를 재사용하지만 같은 이름의 직접 자식을 지우고 본 목록을 교체한다. 재배치 후 필요한 수동 값을 실제 본 경로와 대응시킨다.
- [Unity MCP 절차](../uplayground-playtest/SKILL.md)에 따라 대상 프로젝트와 유휴 상태를 확인한다. Edit Mode에서 툴 런처 → 캐릭터 → 액터 → 렉돌 빌더로 대상만 배치하거나 아래 API를 사용한다. 첫 배치 때 `Ragdoll` 레이어 추가로 `ProjectSettings/TagManager.asset`이 바뀔 수 있다. 기존 레이어 번호를 가정하지 않는다.
- 아래는 신규 배치용 MCP `execute_code` 본문 예시다. 확인한 GUID로 바꾸고 프리팹별로 결과를 확인한다. 재배치 시 `totalMass`, `limitScale`, `radiusScale`은 해당 리그에 맞춘 값을 사용한다.

```csharp
var path = AssetDatabase.GUIDToAssetPath("확인한 프리팹 GUID");
if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
    EditorApplication.isUpdating || string.IsNullOrEmpty(path) || !path.EndsWith(".prefab"))
    return "대상 경로 또는 Editor 상태 확인 필요";
var result = UPlayGround.Actor.Editor.ActorRagdollBuilder.Build(
    path, new UPlayGround.Actor.Editor.ActorRagdollBuilder.Settings());
return new { path, result.Success, result.Message, result.BoneCount };
```

- 제거 요청에만 `ActorRagdollBuilder.Remove(path)`를 사용한다. 프록시와 루트 컴포넌트가 함께 사라진다. 제거 후 다른 컴포넌트와 원본 리그, GUID가 유지됐는지 확인한다.
- 저장 후 다시 읽어 검사한다. 실패한 대상에서 자동 일괄 처리를 멈추고 실제 저장 여부를 확인한다. 이번 작업으로 훼손된 부분만 복구하며 다른 변경은 보존한다.

## 검사와 인계

직접 직렬화된 프리팹은 저장소 루트에서 Python 3 표준 라이브러리로 [연결 검사](scripts/check_prefab.py)를 실행한다. 예시의 경로와 ID를 함께 바꾼다.

```powershell
python .claude/skills/uplayground-ragdoll/scripts/check_prefab.py Assets/03.Prefabs/Actor/Monster/Monster_Imp.prefab --actor-id Imp
```

- 이 검사는 DB GUID, 로컬 본 참조, 부모 순서, 물리 본·콜라이더와 조인트 연결을 확인한다. 종료 코드 1이면 원인을 읽는다. 상속·중첩 프리팹은 Unity에서 최종 인스턴스를 확인한다. 상속된 프록시를 미배치로 오인해 다시 만들지 않는다.
- Humanoid는 실제 매핑된 본, Generic은 스킨에서 선택한 본을 확인한다. 루트와 몸통을 지지하는지, 꼬리·소품이 과도하게 선택됐는지, 바인드 자세에서 충돌체가 맞는지 본다. 빌더 하한은 3본이다. Imp의 17본은 다른 리그의 합격 기준이 아니다.
- [검증 지침](../../../Assets/docs/guide/TEST_VALIDATION_GUIDE.md)에 맞춰 [피격·사망·부활 검증과 비교 촬영](references/validation.md)을 수행한다. [런타임](../../../Assets/02.Scripts/GameActor/Component/Common/Ragdoll/ActorRagdoll.cs)이나 [공통 사망 설정](../../../Assets/10.Datas/Combat/Resources/RagdollDeathSettings.asset)을 바꾸면 다른 적용 액터의 영향도 확인한다.
- 대상별 ID·프리팹 경로·본 수·실제 변경·검증한 범위·미확인 항목을 구분한다. 상태 문서와 전투 위키에 반영하고 영상 품질과 타격감은 사용자 확인으로 남긴다.
