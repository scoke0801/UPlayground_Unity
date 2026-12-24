---
name: uplayground-character-production
description: UPlayground 휴머노이드 캐릭터의 일러스트 화풍을 유지하며 원화·성인용 스킨(Adult형)·T포즈 리깅·헤어·레이어 의상·리토폴로지·메시 최적화·LOD·Humanoid·물리·플레이어 연결을 제작하거나 검수할 때 사용한다. 검은 매화(BlackPlum, Sway25 Humanoid) 재현 절차도 포함한다.
---

# 캐릭터 제작과 검수

근접 대화·시선 연기가 필요한 캐릭터는 [분리 안구와 눈꺼풀 제작](references/eyes.md)을 따른다. 얼굴과 좌우 안구를 별도 메시로 구성하고, 눈꺼풀 변형과 안구 회전을 따로 검수한다.

캐릭터를 Unity에 처음 연결하거나 모델·재질·텍스처를 교체, 복원, 재임포트할 때는 [얼굴 UV 경계 검사](references/review.md#얼굴-uv-경계-검사)를 수행한다. 실제 얼굴 기본 색상 맵의 `Generate Mip Maps`를 끄고 재임포트 후 `mipmapCount == 1`과 얼굴 확대·축소 화면을 확인한다.

저장소 루트에서 `AGENTS.md`, `docs/wiki/world-art.md`의 대상 캐릭터 행과 연결된 상태 문서를 먼저 읽는다. 외형은 `uplayground-actor-art`, 이동은 `uplayground-locomotion`, 플레이는 프로젝트의 `uplayground-playtest`를 함께 따른다. 아래 경로는 저장소 기준이다.

P09Builder에서 Tripo로 교체 얼굴을 만들거나 목 접합·피부톤·프리팹·프리셋을 검수할 때는 [P09Builder Tripo 제작](../uplayground-p09-builder-tripo/SKILL.md)을 함께 사용한다.

## 일러스트 화풍 유지

캐릭터 외형을 만들거나 바꿀 때 [사용자 지정 화풍 원본](assets/illustration.png)을 직접 열고 [화풍 유지와 단계별 비교](references/style.md)를 따른다. 정면·사선의 같은 인상을 전신 4면도, Tripo 입력, Blender 조형과 채색, Unity 조명과 실제 TPS, 초상화까지 유지한다. 사용자 지정 원화가 있는 캐릭터는 그 인상과 고유 디자인을 보존한다. 기존 원화와 프로젝트 화풍이 충돌하면 차이를 기록하고 최신 사용자 지시를 우선한다.

신규 캐릭터는 원화와 비교할 기준 컷을 먼저 만든다. 기존 수정은 변경 전 정본을 함께 놓는다. 단계마다 최초로 어긋난 항목을 찾아 해당 단계에서 수정한다. 파일 검사 결과와 화면의 화풍 판정을 따로 기록한다.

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
4. [의상 구조와 겹 순서](references/production.md#의상-구조와-겹-순서)를 부위별로 정하고 안쪽부터 한 겹씩 맞춘다. 의상 수와 순서는 복식에 따라 달라진다. 한 겹을 추가하거나 교체할 때마다 [레이어별 착탈 검수](references/production.md#레이어별-착탈-검수)를 수행한다. 의상만 모두 벗기면 속옷이, 속옷까지 벗기면 온전한 맨몸이 복원되어야 한다.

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

## 청운(Cheongun) · 환도 검사 전용 시작점

HwandoSwordsman의 6단계 정본은 [Blender Rig12](../../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Rig12.blend)와 [Unity 검수 프리팹](../../../Assets/08.Models/Characters/HwandoSwordsman/Rig12/Cheongun.prefab)이다. [현재 작업 정본](../../../docs/work-status/hwando-swordsman.md#현재-작업-정본)의 해시를 대조하고 Rig13 사본에서 시작한다. 착의 외형 정본 07과 Rig12가 참조하는 Rig08 재질·색상 맵 및 `.meta`를 보존한다. [카타나 검수](../../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig12/index.html)를 비교 기준으로 삼는다.

## 여화(Yeohwa) · 달의 신관 대검사 전용 시작점

[작업 상태](../../../docs/work-status/moon-oracle.md)에서 승인 외형 r43과 작업 재개 기준 r50을 구분한다. [Unity 검수 프리팹](../../../Assets/08.Models/Characters/MoonOracle/R50/Yeohwa.prefab)과 r50 Blender 작업본의 사본에서 이어간다.

## 중앙마을 검방패 검사 전용 시작점

금휘(KingfisherGuard)의 사용자 채택 정본은 [Humanoid r16](../../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Rig_r16.blend)과 [Unity 모델](../../../Assets/08.Models/Characters/KingfisherGuard/R16/Geumhwi.prefab)이다. [작업 상태](../../../docs/work-status/kingfisher-guard.md#현재-작업-정본)의 해시와 대조하고 r17 사본에서 시작한다. r16 툰 재질이 참조하는 R15 색상 맵과 `.meta`를 보존한다. `Review_MyoRyeong_R16.prefab`은 묘령 정의를 사용한 격리 TPS 검사용이다. [검방패 동작 비교](../../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/index.html)를 기준으로 삼는다.

## 사막 부족 쌍단검 암살자 전용 시작점

TwinDaggers는 [작업 상태](../../../docs/work-status/twin-daggers.md#표면과-재질-r07)의 해시와 대조한 [착의 외형 정본 r07](../../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend)의 사본에서 시작한다. [20구도 비교](../../../ArtSource/TwinDaggers/Modular/04_review/lite07/index.html)의 오른쪽이 사용자 확정 외형이다. 헤어 단독 r04와 경량 r06은 이전 자료다. [6단계 요청문](../../../docs/work-status/twin-daggers-stage6.md)에 따라 Unity Humanoid와 공용 모션을 검증한다.

## 은설(Eunseol) · 은백발·적안 궁수 전용 시작점

은설(ArcherConcepts)의 6단계 활 모션 정본은 Humanoid r02다. `ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Humanoid_r02.blend`와 `Assets/08.Models/Characters/ArcherConcepts/Revision02/Eunseol.prefab`을 함께 사용한다. [작업 상태](../../../docs/work-status/archer-concepts.md)의 해시를 대조하고 사본에서 시작한다. [관절·파지·발사축·TPS](../../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/index.html)를 비교 기준으로 삼는다. Humanoid r01은 이전 비교본이다.

ArcherConcepts의 `ArtSource/ArcherConcepts/Modular/02_blender/` 아래 기본 몸체 정본은 `SilverArcher_Adult_r03.blend`, 헤어 정본은 `SilverArcher_Hair_r03.blend`다. 착의 정본은 같은 경로의 `SilverArcher_Dressed_r01.blend`다. 장비 포함 정지 외형·텍스처 정본은 `SilverArcher_Retopo_r02.blend`다. 얼굴 원형, 목 접합 재질과 양손 각도를 유지한다.

## 단홍(Danhong) · 적발 창술사 전용 시작점

단홍(RedLancer)은 `docs/work-status/red-lancer.md`의 ‘현재 작업 정본’과 `docs/work-status/red-lancer-spear23.sha256`을 먼저 확인한다. 창 플레이어 검수는 `Assets/08.Models/Characters/RedLancer/Danhong.prefab`에서 시작한다. 이 Variant가 부모 Sash21 위에 Sash22 의상과 Palm23 장갑을 적용한다. `ArtSource/RedLancer/Modular/04_review/spear23/index.html`에서 검수 결과를 본다. 그 폴더의 `PlayerModel_RedLancer.prefab`은 수정 전 보관본이다.

Blender는 `ArtSource/RedLancer/Modular/02_blender/` 아래 구동 정본 `RedLancer_Palm23.blend`, 착의 정본 `Adult_TPose_r18.blend`, 기본 몸체 정본 `Adult_Base_TPose_r08.blend` 중 작업에 맞는 파일을 복사해 사용한다. r17은 이전 착의 정본, r16은 경량 비교본, r15는 이전 조형본이다. 외형 비교 화면은 `ArtSource/RedLancer/Modular/04_review/index.html`에 있다.

## 동양풍 지팡이 마법사 전용 시작점

봄(StarMage)은 `docs/work-status/star-mage.md`의 현재 상태와 해시 목록을 확인하고 제작 정본 `Assets/08.Models/Characters/StarMage/Silk/Toon/Hanbok/Finish/Bom.prefab`과 수정 대상 에셋의 사본에서 시작한다. `ArtSource/StarMage/02_blender/StarMage_Silk_Humanoid.blend`는 몸체·리깅 원본이다. 이후 수정한 한복 메시와 손목 재질, 치마 물리와 지팡이 연결은 Unity 정본을 기준으로 보존한다. `StarMage_TPose_Dressed.blend`는 3단계 의상 조립 당시의 정본이며 같은 이름의 GLB는 외형 비교용이다.

## 묵화(검은 매화) 전용 시작점

검은 매화 작업에서는 `docs/work-status/black-plum.md`의 현재 상태·인게임 액터 발급·여성형 Humanoid 기준을 확인한다. 다른 캐릭터는 공통 작업 순서로 이동한다.

- 조형과 동작은 `Assets/08.Models/Characters/BlackPlum25/Sway25/Humanoid/PlayerModel_BlackPlum25.prefab`에서 시작한다. Arin 체격과 전용 `Silk11_Rear.asset` 연결부 수정까지 포함한다. Tall은 기존 체격 사본이고 상위 `BlackPlum25_Sway.prefab`은 재조립 입력이다. 초기 전달 프롬프트와 파일 수정 시각으로 정본을 바꾸지 않는다.
- 외형 비교에는 같은 모델 폴더의 `Lite25/BlackPlum25_Lite.prefab`을 쓴다. 전신과 헤어 조형은 사용자 검수를 통과했다. 변경 전 현행본도 나란히 둔다. 후면은 `ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/RearJoin.png`와 `RearJoinSide.png` **오른쪽**을 기준으로 한다.
- 실제 플레이어는 `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab`이다. 부모 정본과 전용 정의를 유지한다. Arin 임시 교체 실험과 ID 14 해금 검증을 분리한다.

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
5. 상태 문서에 사용 원본·소비 프리팹·바꾼 것·보존한 것·비교 컷·최악 프레임·미검증·다음 행동을 기록하고 위키 해당 행을 갱신한다. Blender, Unity 정지, 실제 물리, 사용자 미술 판정을 구분한다. 새 정본이 지정되면 이 스킬의 시작 경로도 맞춘다.
