---
name: uplayground-character-production
description: "UPlayground 휴머노이드 캐릭터의 원화, 몸체·헤어·의상 레이어, 리깅, 리토폴로지, LOD, Humanoid, 물리, 플레이어 연결을 제작하거나 검수할 때 사용한다. 캐릭터별 편집 원본과 Unity 기준 프리팹 표가 있다."
---

# 캐릭터 제작과 검수

Tripo 얼굴을 제작하거나 수정할 때 [눈매·귀·옆얼굴 검수](references/tripo-face.md)를 적용한다. 원본을 복제한 뒤 양쪽 사선과 측면을 기록하고, 조형과 채색을 구분해 수정한다.

근접 대화·시선 연기가 필요한 캐릭터는 [분리 안구와 눈꺼풀 제작](references/eyes.md)을 따른다. 얼굴과 좌우 안구를 별도 메시로 구성하고, 눈꺼풀 변형과 안구 회전을 따로 검수한다.

캐릭터를 Unity에 처음 연결하거나 모델·재질·텍스처를 교체, 복원, 재임포트할 때는 [얼굴 UV 경계 검사](references/review.md#얼굴-uv-경계-검사)를 수행한다. 실제 얼굴 기본 색상 맵의 `Generate Mip Maps`를 끄고 재임포트 후 `mipmapCount == 1`과 얼굴 확대·축소 화면을 확인한다.

대상 캐릭터의 상태 문서에서 「현재 상태」를 먼저 본다(아래 [캐릭터별 시작점](#캐릭터별-시작점)). 이동 문제는 `uplayground-locomotion`, 플레이 확인은 `uplayground-playtest`가 맡는다. 경로는 저장소 루트 기준이다.

P09Builder에서 Tripo로 교체 얼굴을 만들거나 목 접합·피부톤·프리팹·프리셋을 검수할 때는 [P09Builder Tripo 제작](../uplayground-p09-builder-tripo/SKILL.md)을 함께 사용한다.

## 일러스트 화풍 유지

캐릭터 외형을 만들거나 바꿀 때 [사용자 지정 화풍 원본](assets/illustration.png)을 직접 열고 [화풍 유지와 단계별 비교](references/style.md)를 따른다. 정면·사선의 같은 인상을 전신 4면도, Tripo 입력, Blender 조형과 채색, Unity 조명과 실제 TPS, 초상화까지 유지한다. 사용자 지정 원화가 있는 캐릭터는 그 인상과 고유 디자인을 보존한다. 기존 원화와 프로젝트 화풍이 충돌하면 차이를 기록하고 최신 사용자 지시를 우선한다.

신규 캐릭터는 원화와 비교할 기준 컷을 먼저 만든다. 기존 수정은 변경 전 정본을 함께 놓는다. 단계마다 최초로 어긋난 항목을 찾아 해당 단계에서 수정한다. 파일 검사 결과와 화면의 화풍 판정을 따로 기록한다.

## Tripo 플레이어블 캐릭터의 삼각형 수

기본 착장 한 벌을 입은 캐릭터 한 명의 **헤어·얼굴·신체·의상·장식 합계 15만 삼각형 전후**를 목표로 한다. 고해상도 편집 원본과 옷 아래 신체를 보존하고, 의상 내부 중복 면과 안감부터 검토한다. 얼굴 표정, 헤어 실루엣, 관절 변형과 의상 경계가 유지되는지 비교한다.

저장한 Unity 프리팹을 다시 열어 동시에 표시되는 MeshRenderer와 SkinnedMeshRenderer의 삼각형을 모든 서브메시에 걸쳐 합산한다. 같은 메시를 양쪽에 착용하면 두 번 세고, 비활성 교체 파츠는 제외한다. 부위별 수와 총합을 기록한다. 거리별 LOD와 Unity Generate Mesh LODs, LODGroup은 사용하지 않는다.

## 헤어 전용 4면도

헤어를 새로 만들거나 형태를 바꿀 때는 Tripo 생성이나 Blender 조형에 앞서 **헤어만 따로 정면·왼쪽·후면·오른쪽 4면도**를 그린다. 전신이나 얼굴 4면도에서 머리 부분을 잘라 대신하지 않는다.

1. 대상 원화의 정면·사선과 전신 비례를 기준으로 같은 헤어를 같은 축척과 높이에서 그린다. 캐릭터 본인의 왼쪽과 오른쪽을 구분하고 양쪽 옆모습을 각각 그린다. 정수리부터 가장 긴 머리끝까지 한 화면에 담는다.
2. 네 면을 나란히 놓고 가르마와 앞머리 방향, 귀 옆 다발, 뒤통수 볼륨, 묶음과 장식 위치, 머리끝 길이가 이어지는지 확인한다. 비대칭이 뒤집히거나 다발이 사라지면 해당 면을 고친 뒤 진행한다.
3. 원화 폴더에 4면도와 방향별 이미지 4장을 보관한다. Tripo에는 각 방향에 맞춰 헤어 단독 이미지 4장을 입력하고, Blender에서는 같은 네 방향으로 조형을 대조한다.

## 성인용 스킨 제작

성인 캐릭터는 첫 몸체부터 대상 원화의 성인 체형과 최종 피부 재질을 갖춘 Adult형으로 직접 제작한다. 피팅복이나 니삭스가 포함된 임시 스킨을 먼저 만드는 단계를 생략한다. 기존 Adult형이 있으면 해당 원본에서 시작한다. [몸체와 의상 분리 기준](references/production.md#성인용-스킨과-의상-분리)을 원화 분리와 Tripo 입력 준비부터 적용한다.

## 기본 몸체와 의상 레이어

Astra로 단순 소품은 바로 생성해도 된다. 움직이는 신규 캐릭터는 아래 순서로 제작한다. 기존 캐릭터는 사본에서 변경 부위와 그 영향을 받는 단계만 다시 확인한다.

1. **T포즈 몸체**에 뼈대를 맞추고 스킨 가중치를 설정한다. 팔 들기·팔꿈치 굽히기·쪼그리기·몸통 비틀기를 연속 재생한다. 관절이 꺼지거나 피부가 따라오지 않으면 본 위치·면 흐름·가중치를 고치고 같은 동작을 다시 본다.
2. **두상과 헤어**는 몸체 동작을 확인한 뒤 각각 따로 생성한다. 두상을 목에 맞추고 헤어를 두상에 얹는다. 고개를 돌리고 숙일 때 목 경계가 벌어지거나 모발이 두피에서 뜨지 않는지 확인한다.
3. 착의 순서는 **맨몸 → 속옷 → 의상 한 겹 이상 → 필요 시 장비**다. 먼저 맨몸에 [캐릭터별 속옷](references/production.md#캐릭터별-속옷-제작)을 맞춘다. 원화에 어울리는 속옷 단독 시안을 ImageGen으로 만들고 Tripo로 모델을 생성해 같은 리그에 연결한다.
4. [의상 구조와 겹 순서](references/production.md#의상-구조와-겹-순서)를 부위별로 정한다. [원형 몸체에 의상 맞추기](../uplayground-outfit-fitting/SKILL.md)에 따라 몸체를 계속 유지하면서 안쪽부터 옷의 형태와 가중치를 맞춘다. 한 겹을 추가하거나 교체할 때마다 [레이어별 착탈 검수](references/production.md#레이어별-착탈-검수)와 착의 상태의 외형 검사를 따로 수행한다.

## 제작 단계 선택

[단계별 아트 자료와 판정 기준](references/resources.md)을 열어 해당 단계의 입력과 결과를 실제로 대조한다. 설치본에서 프로젝트 링크를 열 때는 저장소의 `.claude/skills/uplayground-character-production/references/resources.md`를 기준으로 해석한다.

1. 원화 분리 단계에서 캐릭터 인상과 비율을 정하고 부품별 입력 이미지를 준비한다. 헤어 제작 시 [헤어 전용 4면도](#헤어-전용-4면도)를 먼저 그려 검수한다.
2. [기본 몸체와 의상 레이어](#기본-몸체와-의상-레이어) 순서대로 파츠마다 생성과 조립을 반복한다. Tripo 사용 시 원본 GLB를 확보하고 입력 기록과 대조한다. 기존 원본이 있으면 재사용한다.
3. Blender 조립 단계에서 원형을 보존한 비교본을 만든다.
4. 세분화 단계에서 얼굴·모발·재질·체형·착의를 개별 수정하고 원형과 비교한다. 전신 일괄 세분할을 기본으로 삼지 않는다.
5. [리토폴로지와 최적화](references/topology.md)에서 변형 문제와 비용을 따로 진단한다. 필요한 부위의 면 흐름을 먼저 고치고, 감량 후보는 원형·화풍·동작과 실제 비용을 비교해 고른다.
6. [기본 몸체 리그 재사용과 의상 스키닝](references/production.md#기본-몸체-리그-재사용과-의상-스키닝)을 먼저 검토한다. 새 골격이 필요하면 사본에서 [Tripo 리깅과 필드 검수](references/review.md#tripo-리깅과-필드-검수)를 따른다. Unity 표준 Humanoid로 제작해 [프로젝트 대상 모션 비교](references/review.md#humanoid-제작과-대상-모션-비교)를 수행한다. 기존 모델 수정은 해당 단계에서 시작하고 영향을 받는 후속 단계만 다시 확인한다.

신규 캐릭터와 리깅 수정은 프로젝트 공용 모션을 그대로 재생하는 Humanoid Avatar가 기준이다. 캐릭터 전용 구동 리그·전용 클립·전용 컨트롤러로 비교를 대체하지 않는다. 기준 캐릭터와 대상에 프로젝트의 같은 모션을 실제 적용해 비교한 뒤 결과를 남긴다. 매핑 검사나 정지 화면만 있으면 모션 비교는 미수행이다.

승인된 원화와 자체 체형·기존 리그·장비·실제 소비 프리팹을 먼저 확정한다. 아래의 동일 조건 비교와 수정 순서를 쓰되 매화의 본 수·좌표·정점 목록·식별자·거리 수치는 이식하지 않는다.

## 캐릭터별 시작점

플레이어 프리팹은 `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_{이름}.prefab`에서만 만들고 수정한다. `Assets/08.Models/Characters/Runtime/Player/`는 메시·재질 등 부품 전용이다. 이전 문서의 제작본과 검수본은 수정 대상으로 사용하지 않는다.

수정은 아래 파일의 **사본**에서 시작한다. 판정, 해시, 남은 일은 상태 문서가 원본이며 이 표와 다르면 상태 문서를 따른다.

| 캐릭터 | 상태 문서 | 편집 원본 (`ArtSource/`) | Unity 프리팹 정본 | 함께 보존할 것 |
|---|---|---|---|---|
| 야월 · 도끼 | [yawol](../../../docs/work-status/yawol.md) | `Danya/Yawol/09_drape/Yawol_Drape.blend` | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Yawol.prefab` | `Runtime/Player/Yawol/Model/`의 원본 FBX, `AsterBody_Fit.asset`, 의상 5개 `*_Drape.asset` |
| 청운 · 환도 | [hwando-swordsman](../../../docs/work-status/hwando-swordsman.md) | 의상 `ArtSource/Cheongun/Equipment/Cloud_B_05/`의 `Fit150/`과 `Shoulder/`. 머리 `Cheongun/12_tips/Canonical/`과 `Cheongun/12_tips/tips.py`. 리깅 원본 `Characters/HwandoSwordsman/Modular/02_blender/Hwando_Rig12.blend` | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab` | `CheongunRig.asset`, `HD/`, `B05/`와 공유 몸체·무기 부품. 착탈 시 표시 삼각형 최대 149,564개 |
| 금희 · 검방패 | [kingfisher-guard](../../../docs/work-status/kingfisher-guard.md) | `Geumhwi/10_player/Geumhwi.blend` | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Geumhwi.prefab` | `Geumhwi/09_wardrobe/Geumhwi_HairHD.blend`, Astera 공용 몸체와 `Geumhwi/02_blender/player_*.py` |
| 월영 · 쌍단검 | [twin-daggers](../../../docs/work-status/twin-daggers.md) | `Woryeong/12_expression/Woryeong_Expression.blend`와 `face.py`, 입력 `11_gaze/Woryeong_Gaze.blend`와 `12_expression/Source/` | [실제 플레이어](../../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab) · `Runtime/Player/Woryeong/` | `Rig_IB_*.asset`, 얼굴·헤어 채색 데이터, 재질, 메타와 `UnityRig/`을 함께 보존. 11 얼굴을 입력으로 `12_expression/apply.csx`로 갱신 |
| 단홍 · 창 | [red-lancer](../../../docs/work-status/red-lancer.md) | `RedLancer/Modular/02_blender/RedLancer_Palm23.blend`. 착의 `Adult_TPose_r18.blend`, 몸체 `Adult_Base_TPose_r08.blend` | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Danhong.prefab` | Sash22·Palm23 |
| 설화 · 대검 | [seolhwa](../../../docs/work-status/seolhwa.md) | 외형 승인 | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Seolhwa.prefab` | 독립 대검 검수본은 `Production/Player/Seolhwa/Greatsword/Seolhwa_Greatsword.prefab` |
| 봄 · 지팡이 | [star-mage](../../../docs/work-status/star-mage.md) | `StarMage/02_blender/StarMage_Silk_Humanoid.blend`(몸체·리깅만) | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab` | 한복 메시, 손목 재질, 치마 물리는 Unity 쪽이 원본 |
| 연화 · 지팡이 | [연화 제작 기록](../../../ArtSource/Yeonhwa/README.md) | `Yeonhwa/05_player/Yeonhwa.blend` | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_YeonHoa.prefab` | `03_blender`의 HD 원본, `Runtime/Player/YeonHoa/` 부품과 기존 지팡이·도구 소켓 |
| 은설 · 활 | [archer-concepts](../../../docs/work-status/archer-concepts.md) | 얼굴·눈·입술은 [Orbit08 편집 정본](../../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit08/Eunseol_Lip.blend). 활 리그는 `SilverArcher_Humanoid_r02.blend`, 정지 전신은 `SilverArcher_Retopo_r02.blend` | `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab` | 안구 회전은 `Head/EyeSpace` 기준 |
| 묵화 · 카타나 | [black-plum](../../../docs/work-status/black-plum.md) | 얼굴 `Meshes/face_r02.asset`과 `Materials/Sway_Face.mat`, 몸체 `Refine/Mukhwa_Contour_Body25.asset` | [얼굴·신체 통합 정본](../../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab) | 얼굴과 신체 부품은 `Runtime/Player/Mukhwa/`에 둔다. Sway25와 Under25는 과거 제작 검수용이다. |

실제 플레이용 프리팹은 Addressables의 `Player Models` 그룹에서 GUID로 확인한다. 묵화는 정본 프리팹 하나에서 얼굴과 신체를 함께 수정한다. 등록 정보는 [동료 7명](../../../docs/work-status/party-seven.md)에 있다.

## 공통 작업 순서

1. `git status --short`와 로컬 원본·메타·생성기·입력 자료를 확인한다. ArtSource와 모델 일부는 Git 추적 밖이다. 수정 전 원본과 복구용 사본을 구분한다. 누락 시 해당 재생성만 보류하고 누락 경로와 가능한 검사를 기록한다.
2. 변경 전후에 대상 캐릭터의 기존 검사를 실행한다. 아래 명령은 검은 매화 전용이다. `--replay`는 헤어 재현이 필요할 때 쓴다. 로컬 `rear_tips.py`의 입출력을 확인한 뒤 실행한다. 임시 폴더에 공유 메시를 복사해 새로 만든 결과와 저장본을 줄바꿈 통일 후 비교한다.

~~~powershell
uv run --no-project python -X utf8 .claude/skills/uplayground-character-production/scripts/check.py
uv run --no-project python -X utf8 .claude/skills/uplayground-character-production/scripts/check.py --sources
uv run --no-project --with numpy python -X utf8 .claude/skills/uplayground-character-production/scripts/check.py --replay
~~~

3. [부위별 제작과 실패 진단](references/production.md)의 검은 매화 사례를 참고해 대상 캐릭터의 원본과 소비자를 찾는다. 변경 전 같은 조명·시각·거리·클립 시간으로 기준 컷을 찍고, 사본에서 원인 하나씩 바꾼다. 생성기가 덮어쓰는 결과물은 생성 입력과 함께 관리한다.
4. [Unity와 인게임 대조](references/review.md)에서 대상에 맞는 비교 방법을 골라 같은 조건으로 반복한다. 검사기의 불일치는 기존 기준에서 달라진 위치다. 의도한 변경이면 원인·보존 영역·새 비교 증거를 남기고 정본 채택 시 기대값을 갱신한다. 검사 통과를 위해 수치를 먼저 바꾸지 않는다.
5. 작업이 끝나면 상태 문서의 「현재 상태」에 새 편집 원본과 소비 프리팹, 남은 문제, 다음 행동을 고쳐 쓴다. 기준 파일이 바뀌면 위 표도 맞춘다. 대체된 리비전과 비교 촬영은 지운다.
