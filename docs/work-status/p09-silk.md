# P09 Builder 피부와 머리카락

## 현재 기본 외형

P09 Builder의 미리보기와 생성은 [Silk Face](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_Face_ToonLook.asset)를 기본으로 쓴다. 전용 프로파일과 교체 얼굴을 먼저 적용하고 남은 P09 공용 재질을 개선본으로 바꾼다. 외부 모델도 P09 공용 재질만 교체한다.

기본 얼굴과 기존 프리팹은 유지한다. 예전에 폐기한 조형 시제품과 별개로 여성 01 r03은 선택형 프로파일과 파생 프리팹으로 제공한다.

## 어린이 얼굴 원화

기존 마을 어린이 얼굴 교체용 1차 시안이다. 로컬 `ArtSource/P09Silk/Face/`에 [남아](../../ArtSource/P09Silk/Face/ChildBoy01_Concept_r01.png)와 [여아](../../ArtSource/P09Silk/Face/ChildGirl01_Concept_r01.png)를 저장했다. 각 PNG는 1536×1024이며 생성 원본과 SHA-256이 일치한다. 정면과 사선에서 짧은 코와 둥근 볼, 다문 입을 비교했다. 남아는 V27 금발과 갈색 눈, 여아는 V26 적갈색 머리와 녹색 눈을 기준으로 삼았다.

Tripo HD v3.5로 [남아](evidence/p09-silk/child/Boy.png)와 [여아](evidence/p09-silk/child/Girl.png) 각각 543×724 PNG 4장을 제출했다. 목표 24,000면, 표준 2K, PBR 끔. 원본 GLB는 각각 23,140·23,594 삼각형이다. 로컬 `ArtSource/P09Silk/Face/ChildBoy01_Tripo_r01/`과 `ChildGirl01_Tripo_r01/` 아래 views.json, tripo.json, Face.glb, Joined.blend에 입력 해시와 작업 ID, 원본, 접합 사본을 보관했다. Unity용 귀·헤어 보정과 표정은 남아 폴더의 create.csx 단계에서 적용했다.

기존 외부 모델 프리팹의 GUID와 빌더 프리셋 참조를 유지했다. [V27](evidence/p09-silk/child/V27Unity0.jpg)·[V25](evidence/p09-silk/child/V25Unity0.jpg)·[Child](evidence/p09-silk/child/ChildUnity0.jpg)는 남아 13,260정점, [V26](evidence/p09-silk/child/V26Unity0.jpg)은 여아 13,946정점이다. V25와 Child의 청색 눈도 남아 원화의 갈색으로 바뀌었다. 교체 전 프리팹 4개는 남아 폴더 Before에 보관했다. 외부 모델·메시·프로파일이 Git 제외 경로라 변경 에셋 19개와 meta를 로컬 `ArtSource/P09Silk/ChildFaces_r01.zip`에 함께 보관했다.

목 피부 보정 r02는 네 프리팹에서 턱 아래부터 옷깃까지 같은 목 재질을 쓰고 경계 양쪽의 노멀을 맞췄다. 남아 턱 아래 돌출부를 최대 4 mm 다듬었다. 원본 몸통은 보존하고 각 프리팹에 `*_NeckFit.asset`을 연결했다. Child는 다른 피부 부위 보호를 위해 재질 슬롯이 하나 늘었다. 남아 작업 폴더의 nsave.csx, npref.csx, nverify.csx는 r01 이후 적용 순서다. 현재 적용본은 로컬 `ArtSource/P09Silk/ChildFaces_r02.zip`에 에셋 23개와 meta로 보관했다.

그림자를 끈 Unity 정면 비교에서 목을 가로지르던 색 띠와 삼각형 자국이 사라졌다. [남아 전](evidence/p09-silk/child/V25NeckBefore0.jpg) · [남아 후](evidence/p09-silk/child/V25NeckAfter360.jpg) · [여아 전](evidence/p09-silk/child/V26NeckBefore0.jpg) · [여아 후](evidence/p09-silk/child/V26NeckAfter360.jpg) · [V27](evidence/p09-silk/child/V27NeckAfter0.jpg) · [Child](evidence/p09-silk/child/ChildNeckAfter0.jpg). 두상 하단 자체 교차 검사 0건. 저장 프리팹을 다시 읽어 기본·반대 조명과 사선에서 확인했다.

Unity 편집 모드에서 프로파일·외부 모델·설정 유효성, 프리셋 4개 미리보기 재생성 통과. 저장 프리팹을 다시 읽어 [남아 사선](evidence/p09-silk/child/V27NeckAfter47.jpg)과 [여아 사선](evidence/p09-silk/child/V26NeckAfter47.jpg)을 촬영했다. 기본 자세와 Head 로컬 좌우 35도·상향 20도에서 목 16점 최대 간격은 0.001 mm 미만이다. 기존 36개 표정 이름과 순서를 유지한 새 변형이다. 저장 전 [눈 감기](evidence/p09-silk/child/V27Expression0.jpg)·[발음](evidence/p09-silk/child/V26Expression1.jpg)·[미소](evidence/p09-silk/child/V27Expression2.jpg)를 샘플링했다. 남아 눈썹 안쪽이 함께 늘어나고 입은 표면 변형으로만 움직인다. 36종 전체의 표현 동등성, 실제 스폰·대화·Play 성능과 미술 품질은 사용자 테스트 대기.

## 여성 02 얼굴 원화

[제작 절차](../../.claude/skills/uplayground-p09-builder-tripo/SKILL.md)에 따라 두 안을 모두 제작했다. [Unity 비교 사진](evidence/p09-silk/female02/Unity.png)은 왼쪽이 긴 눈매의 1안, 오른쪽이 [사용자 참고](../../ArtSource/P09Silk/Face/Female02_Reference.png)에 가까운 짧은 턱의 2안이다. 위는 정면, 아래는 32도 사선이다. [갑옷 06 궁수](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow.prefab) 원본과 스폰은 유지하고 두 파생본에 갈색 헤어 02와 갑옷 06을 적용해 투구를 숨겼다.

| 구분 | 로컬 원본 | Unity | 편집 모드 사진 |
|---|---|---|---|
| 1안 | [원화](../../ArtSource/P09Silk/Face/Female02_Concept_r01.png) · [4면도](../../ArtSource/P09Silk/Face/Female02_1/sheet.png) · [GLB](../../ArtSource/P09Silk/Face/Female02_1/Face.glb) · [생성 기록](../../ArtSource/P09Silk/Face/Female02_1/tripo.json) | [프리셋](../../Assets/10.Datas/Actor/P09Silk/Female02_V01/P09_Female02_V01_BuildPreset.asset) · [프로파일](../../Assets/10.Datas/Actor/P09Silk/Female02_V01/P09_Female02_V01_Face.asset) · [파생 프리팹](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V01.prefab) · [meta](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V01.prefab.meta) | [정면](evidence/p09-silk/female02/V01-Prefab.png) · [사선](evidence/p09-silk/female02/V01-Angle.png) · [반대편](evidence/p09-silk/female02/V01-Reverse.png) · [회전](evidence/p09-silk/female02/V01-Turn.png) · [위 보기](evidence/p09-silk/female02/V01-Up.png) · [활 대기](evidence/p09-silk/female02/V01-Idle.png) · [빌더](evidence/p09-silk/female02/V01-Builder.png) |
| 2안 | [원화](../../ArtSource/P09Silk/Face/Female02_Concept_r02.png) · [4면도](../../ArtSource/P09Silk/Face/Female02_2/sheet.png) · [GLB](../../ArtSource/P09Silk/Face/Female02_2/Face.glb) · [생성 기록](../../ArtSource/P09Silk/Face/Female02_2/tripo.json) | [프리셋](../../Assets/10.Datas/Actor/P09Silk/Female02_V02/P09_Female02_V02_BuildPreset.asset) · [프로파일](../../Assets/10.Datas/Actor/P09Silk/Female02_V02/P09_Female02_V02_Face.asset) · [파생 프리팹](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V02.prefab) · [meta](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V02.prefab.meta) | [정면](evidence/p09-silk/female02/V02-Prefab.png) · [사선](evidence/p09-silk/female02/V02-Angle.png) · [반대편](evidence/p09-silk/female02/V02-Reverse.png) · [회전](evidence/p09-silk/female02/V02-Turn.png) · [위 보기](evidence/p09-silk/female02/V02-Up.png) · [활 대기](evidence/p09-silk/female02/V02-Idle.png) · [빌더](evidence/p09-silk/female02/V02-Builder.png) |

- [ImageGen 지시문](../../ArtSource/P09Silk/Face/Female02_prompts.txt)과 각 안의 입력 PNG 4장, 해시(views.json), Tripo HD 3.5 2K 원본과 Blender 접합본, 재현 스크립트를 로컬 ArtSource에 보존했다. 각 폴더 약 55 MB와 49 MB다. 방향·잘림 육안 대조와 Test-Views 통과. Blender 5.2에서 1안의 턱 밑 돌출부까지 다시 잘라 접합했다. 두 안 모두 접합 가장자리 연결·방향 확인, 목 주변 검사 영역의 교차 0건이다.
- Unity 편집 모드에서 77본을 유지한 1안 16,406정점·22,870삼각형, 2안 15,793정점·22,638삼각형을 저장했다. 두 프리셋의 설정과 프로파일 검사, 파생본·빌더 외형·목 회전·활 대기 0.5초·조명 비교에서 각 활성 교체 메시 1개를 확인했다. 2안 촬영은 MCP 연결 복구 후 성공했다. 얼굴색과 눈·입은 고정이다. 전체 장비 호환과 Play는 미검증이며 미술 판정은 사용자 테스트 대기다.
- 1안 [피부 텍스처](../../Assets/04.Images/Character/P09Silk/Face/Female02_V01/P09_Female02_V01.png)에 남아 있던 코끝 세로선을 제거했다. ImageGen 보정본에서 해당 획만 합성해 2048×2048 중 228픽셀이 바뀌었다. [meta](../../Assets/04.Images/Character/P09Silk/Face/Female02_V01/P09_Female02_V01.png.meta)와 메시, 2안은 유지했다. Unity에서 빌더·프리팹 정면, 사선, 그림자 끔으로 확인했다. [왼쪽 수정 전과 오른쪽 수정 후](evidence/p09-silk/female02/V01-NoseCompare.png) · [빌더 확대](evidence/p09-silk/female02/V01-Nose.png). 로컬 `Female02_1/skin.png`가 보정본이며 Blender에서 다시 구우면 `Nose/`에 보존한 보정 자료를 재적용한다.

## 여성 01 r03 적용

[P09Builder Tripo 제작 스킬](../../.claude/skills/uplayground-p09-builder-tripo/SKILL.md)에서 요청별 시작점과 결과물을 찾는다. [여성 01 제작 사례](../../.claude/skills/uplayground-p09-builder-tripo/references/female01.md)에 로컬 원본, 입력 검사 명령, Unity 연결과 남은 검증을 정리했다.

- P09Builder의 **프리셋** 탭에서 [P09_Female01_R03_BuildPreset.asset](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_BuildPreset.asset)을 열면 갈색 헤어 09·갑옷 06·투구 없음·지팡이 01 조합을 사용한다. 기존 여성 설정을 유지할 때는 **외형 → 얼굴 / 피부 → 교체 얼굴 메시**에 [P09_Female01_R03_Face.asset](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_Face.asset)을 지정한다. 얼굴 01~03 중 활성 슬롯에 같은 얼굴을 표시한다. 기본 얼굴로 돌아가려면 이 필드를 비운다.
- [지팡이 병사 파생 프리팹](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Staff_F/Enemy_P09_Armor06_Staff_F_SilkR03.prefab)은 원본의 전투 설정을 상속한다. 기존 스폰과 원본은 그대로다. [프리팹](evidence/p09-silk/r03/Prefab.png) · [프리셋 외형](evidence/p09-silk/r03/Builder.png) · [목 회전](evidence/p09-silk/r03/Turn.png) · [위 보기](evidence/p09-silk/r03/Up.png) · [지팡이 대기 0.5초](evidence/p09-silk/r03/Idle.png).
- [두상](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_Head.asset)은 20,360정점·23,865삼각형이다. 기존 77본의 바인드 포즈와 목 하단 웨이트를 사용하고 목과 머리 사이를 혼합했다. 헤어 09와 상체 14개에 피팅 메시를 적용한다. [재질](../../Assets/04.Images/Character/P09Silk/Face/Female01_R03/P09_Female01_R03.mat)은 얼굴 피부색과 청록색 홍채가 고정이다. 몸의 피부색을 바꾸면 차이가 날 수 있다. 기존 얼굴의 표정 36종과 눈 감기·발음은 이식하지 않았다.
- Unity 편집 모드에서 프리셋 유효성, 물리 설정 2종의 실제 빌더 미리보기 대기 자세 베이크와 ApplyAppearanceStep, 상의 12종씩 24건의 피팅 참조와 활성 얼굴 1개를 확인했다. 사진은 별도 미리보기 씬에서 촬영했다. 상의 전체의 시각 품질, 전체 생성·덮어쓰기, Play 전투와 천 물리, 군중 비용은 미검증이다. 사용자 미술 확인 대기.

## 얼굴 조형 검토

여성 01 [목 접합 r03](../../ArtSource/P09Silk/Face/Female01_Neck_r03/P09_Female01_Neck_r03.blend) · [왼쪽 r02, 오른쪽 r03](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Compare.png) · [아래 시점](../../ArtSource/P09Silk/Face/Female01_Neck_r03/up.png) · [재현 스크립트](../../ArtSource/P09Silk/Face/Female01_Neck_r03/join_neck.py). r02 사본에서 두상 65점과 목 16점 사이에 65점 고리를 추가했다. 갑옷에서 분리한 목을 얼굴 메시와 같은 재질로 연결하고 접합부 노멀과 턱 아래 음영을 정리했다. 저장 후 다시 열어 146점에 연결된 모서리의 양면 연결과 방향을 확인했다. 검사 영역의 접합부 교차는 없었고 접합부 밖에서 면 교차 후보 15쌍이 남았다. Head 본을 따르는 고정 자세 검토본이며 목 하단 웨이트 이식과 Unity 동작 검증은 미수행이다. 사용자 미술 확인 대기.

Unity 6 편집 모드의 별도 미리보기 씬에서 r03 고정 상반신을 촬영했다. [정면](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Front.png) · [32도](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Angle.png) · [반대 사선](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Opposite.png) · [아래](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Low.png) · [목 확대](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Neck.png). [변환](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/prepare.py)에서 피부색과 목 음영을 구워 [촬영](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/capture.csx) 시 Silk Face lilToon 사본에 적용했다. 기존 UV 전용 마스크·범프와 반사·림·피부 외곽선은 제외했다. 확대 왼쪽부터 방향광 (30°,28°), (22°,-38°), 두 번째 광원에서 피부 그림자 끔. 틈은 관찰되지 않았고 턱 아래의 진한 띠는 광원에 따라 이동하고 그림자를 끄면 약해진다. 기본색에도 턱과 목의 명도 차이가 남는다. 런타임 프리팹 미적용, 플레이와 목 회전 미검증.

여성 01 [피부톤 r02](../../ArtSource/P09Silk/Face/Female01_Tone_r02/P09_Female01_Tone_r02.blend) · [왼쪽 r01, 오른쪽 r02](../../ArtSource/P09Silk/Face/Female01_Tone_r02/Compare.png) · [조정 스크립트](../../ArtSource/P09Silk/Face/Female01_Tone_r02/tone.py). r01 사본의 얼굴과 목에 공통 바탕색을 적용하고 코끝 명암과 목 위쪽 그림자를 완화했다. 같은 카메라의 정면 1000px 렌더에서 볼(458,519)과 목(458,687)의 RGB 차이는 (39,16,14)에서 (21,11,10)으로 줄었다. 정면·32도 비교와 재개방 후 피부 속성·텍스처 내장·Head 연결을 확인했다. Blender 재질 단계이며 Unity 미적용, 사용자 미술 확인 대기다.

여성 01의 [Tripo 얼굴 단독 4면도](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/sheet.png)에서 [입력 PNG 4장](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/Female01_Tripo.zip)을 분리했다. 각 600×600으로 머리카락·목·갑옷을 제외했다. 정면 front, 코가 화면 왼쪽을 향하는 left, 후면 back, 코가 화면 오른쪽을 향하는 right 순이다. 방향과 잘림 여부를 확인했다. Tripo Smart Mesh P2로 생성했다.

[조립본](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/P09_Female01_Review.blend) · [두상 GLB](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/Face.glb) · [왼쪽 기존, 오른쪽 후보](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/Compare.png) · [측면](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/side.png) · [조립 스크립트](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/assemble.py). Tripo 작업 `01a29867-4ff6-7c19-8b8a-739a0d4b7e2a`. GLB를 Blender로 읽은 결과 23,518삼각형이다. P09 원본 사본의 Hair_09와 여성 갑옷 006에 맞춰 앞머리를 올리고 목을 연장했다. Head 본에 별도 두상을 연결하고 저장 후 재개방해 본과 텍스처 내장을 확인했다. 정면에서 코 음영과 얼굴·목 색차가 남는다. 고정 표정 검토본으로 표정 36종 이식, Unity 적용과 동작 검증은 미수행이다. 사용자 미술 확인 대기.

[여성 01 제작 요청용 원화 r01](../../ArtSource/P09Silk/Face/Female01_Concept_r01.png)은 기존 정면과 사선 사진을 바탕으로 갈색 긴 머리와 청록색 홍채를 유지하고 가로로 긴 눈매와 옅은 미소를 제안한다. 정면과 사선의 눈꺼풀·코끝·턱선을 함께 참고한다. 사용자 미술 확인 대기이며 3D 모델에는 적용하지 않았다.

[캐릭터 제작 화풍](../../.claude/skills/uplayground-character-production/assets/illustration.png)과 [여성 32도](evidence/p09-silk/game/Staff_F_32_2.jpg)를 대조했다. 눈이 세로로 크게 열려 홍채 아래 흰자가 보이고 앞머리가 윗눈꺼풀 선을 가린다. 여성 01 사본에서 앞머리를 보인 상태와 숨긴 상태를 먼저 비교한다. 눈 간격과 홍채색을 유지한 채 눈꺼풀 곡선과 홍채 노출만 바꾼 후보를 현행과 같은 조명으로 정면·32도·60도에서 비교한다. 코끝과 입술의 색은 별도 후보로 분리한다. [쌍검 캐릭터](evidence/p09-silk/game/DualSword_32_2.jpg)는 눈이 이미 가로로 길어 같은 조정을 일괄 적용하지 않는다.

기존 사진과 빌더 코드에 근거한 제안이다. 이전 시제품 폐기 사유는 확인되지 않았고 아래 주민 조형 README는 로컬에 없다. 조립본은 위 Blender 비교까지 진행했다. 채택 전 36개 표정의 대응과 눈 감기·발음, 피부색과 홍채 선택 유지, 대화 거리에서의 인상을 확인한다.

Unity에서 [P09 원본](../../Assets/ExternalAssets/Character/P09_Modular_Humanoid/Model_DATA/FBX/P09_250802.fbx)의 얼굴을 조회했다. 남녀 01~03은 각각 2,287~2,354정점, 3,416~3,460삼각형이며 모두 본 77개, 재질 슬롯 2개, 블렌드셰이프 36개다. [Raon](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Raon.prefab)과 [Arin](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Arin.prefab)의 입 모양이 들어 있는 Body는 각각 13,128·5,734삼각형이다. 렌더러 구성과 포함 부위가 달라 얼굴만의 밀도 비교나 목표치로 쓰지 않는다.

여성 01 사본에서 눈꺼풀 곡선, 콧대에서 코끝까지의 옆선, 볼에서 턱으로 이어지는 윤곽을 먼저 다듬는 안을 권장한다. 목 경계와 헤어 접점, UV, 웨이트, 바인드 포즈를 유지한다. [기존 주민 조형 방식](../../ArtSource/P09NpcFaces/r02/README.txt)처럼 표정별 변형과 툰 노멀도 함께 보정한다. 측면에 각이 남는 부분만 추가 분할을 검토한다.

[얼굴 프로파일](../../Assets/02.Scripts/Editor/P09Builder/Model/P09FaceMeshProfileSO.cs)은 재질과 메시를 함께 교체하고 표정 값을 초기화한다. 공용 개선본은 원본 메시별로 대응하는 사본을 연결하고 기존 피부·홍채와 전용 얼굴을 보존하는 방식이 적합하다. 남성은 수염 8종도 확인한다.

## 기존 에셋 일괄 적용

[적용 목록과 SHA256](evidence/p09-silk/applied.csv)에 프리팹 578개, 씬 18개, 파생 재질 36개, 전용 피부 텍스처 2개를 기록했다. 기존 프리팹을 유지하면서 프리팹 19,401곳과 씬 10,818곳의 재질 참조를 바꿨다. 이 중 피부 성별이 맞지 않던 806곳은 색을 유지하고 성별을 맞췄다. 구매본에서 상속받던 검수용 프리팹 3개의 헤어 36곳도 포함한다. 다온 등 주민이 공유하는 4K 피부에는 여성 기본색 개선본을 연결했고 소담 전용 피부는 코끝만 보정했다.

634개 파일의 적용 후 해시와 적용 전후 메타가 모두 일치한다. 상속 프리팹의 재질 지정 46곳은 Unity에서 확인한 원본 객체 ID 및 슬롯과 저장 파일을 대조했다. 구매 원본은 변경하지 않았다. [로컬 백업 및 대조 스크립트](../../ArtSource/P09Silk/Migration/)와 적용 대상 중 일부는 Git 제외 경로에 있다. 아래 전달 ZIP에는 일괄 적용한 씬과 프리팹이 들어 있지 않다.

일괄 적용 후 Editor 어셈블리 빌드가 통과했다. 다른 Play 세션이 진행 중이어서 최신 코드의 EditMode 재실행과 재임포트 후 화면 검증은 미수행이다. 기존 NPC와 신규 생성 외형의 최종 미술은 사용자 테스트 대기다.

## 피부색과 기본 등록 검사

외형 탭의 **흰색(02) · 덜 흰색(01) · 갈색(03)** 버튼으로 피부색을 선택한다. 남녀 피부 목록은 구매본의 성별별 컨테이너를 읽는다. 성별을 바꾸거나 구형 설정이 반대 성별의 피부를 가리킬 때도 같은 색 ID에 해당하는 재질을 얼굴과 몸에 적용한다. [남녀 6종 비교](evidence/p09-silk/tones/index.html)는 Blender 확산색 렌더다. [인게임 사진](evidence/p09-silk/game/index.html)은 덜 흰색만 촬영했다.

기본 프로파일, 재질 29개, 주 텍스처 29개와 메타 파일을 Git 제외 목록에서 해제했다. 구매 원본은 해당 프로젝트에 설치되어 있어야 한다. 아래 전달 ZIP은 제작 당시 아트 보관본이며 빌더 코드는 저장소에서 관리한다.

기본 등록 검증에서 Editor 어셈블리 빌드와 주 텍스처 29개 연결 대조가 통과했다. 다온 전용 얼굴·눈의 실제 구성에 맞춰 검사 3건을 수정한 뒤 Unity EditMode 9건이 모두 통과했다. 버튼 조작과 최종 미술 품질은 사용자 테스트 대기다.

## 전신 비교와 여성 코끝

[별도 전신 비교 문서](../P09SkinComparison/index.html)에서 남녀와 세 가지 피부색, 정면·40도·후면, 구매 원본과 Silk Face를 전환한다. 총 36장은 [Blender 툰 렌더](../../ArtSource/P09Silk/Face/body.py)다. 의상 없는 구매본 신체 메시와 얼굴 02를 사용했다.

[여성 코끝 수정 전후](../P09SkinComparison/nose.html)는 RiverBasin4km 격리 Play의 얼굴 01이다. 여성 얼굴 01~03의 코끝 네 면이 사용하는 별도 UV 섬을 확인했다. 세 피부색의 해당 섬에 코끝 색을 옮기고 그림자와 림 음영에 [전용 마스크](../../Assets/04.Images/Character/P09Silk/Face/P09_Female_Tip_ShadowMask.png)를 연결했다. 남성·구매 원본·메시·공용 셰이더는 유지했다. 정면과 사선에서 세 피부색을 재촬영했고 기존 비교 페이지의 여성 사진도 갱신했다. 두 세션의 광원은 다르다.

## 2차 눈·코·입 및 인게임 비교

[RiverBasin4km 인게임 18장](evidence/p09-silk/game/index.html) · [2차 프로파일](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_Face_ToonLook.asset) · [코끝 수정 포함 전달 ZIP](../../ArtSource/P09Silk-Face-Final.zip)

1차 헤어 18종을 공유하고 피부 6종과 홍채 5색을 교체한다. 원본 프리팹 및 1차 프로파일은 유지했다. [ImageGen 입력](../../ArtSource/P09Silk/Face/prompt.txt) · [합성 및 영역 검사](../../ArtSource/P09Silk/Face/face.ps1) · [추가 재질과 메타](../../Assets/04.Images/Character/P09Silk/Face/) · [촬영 코드](../../ArtSource/P09Silk/Face/game.csx)

Unity ValidateBindings 및 주 텍스처 연결 29개 통과. 합성 중 발견한 이마 띠는 비트맵 행 간격을 반영해 수정했고 피부 6장 모두 얼굴 사각형 밖 RGB가 1차와 일치했다. 다시 임포트하고 재촬영했다. 홍채는 구매본의 알파를 유지했다.

격리 Play에서 Raon 새 게임 진입 후 Terrain_4_1에 Armor06 Staff_F와 DualSword 외형 사본을 배치했다. 투구를 숨기고 남녀 기본 피부, 갈색 머리, 청록·보라 홍채를 지정했다. Humanoid_Relaxed_Idle 자세와 머리 제약을 맞추고 게임 카메라를 촬영용으로 이동했다. 1440×1080 정면·사선·상반신 각각 구매본·1차·2차를 촬영하고 카메라 복원과 사본 제거를 수행했다. 일반 플레이 시점이나 NPC 자율 행동 검증은 포함하지 않는다.

월드 진입 중 Terrain_1_4의 나무 원본과 ID 표 불일치 오류 1건이 발생했다. 촬영 구간에는 신규 오류 0건, 경고 1건이었다. 나머지 홍채 3색 실착, 표정 변화와 최종 미술은 사용자 테스트 대기.

## 1차 피부·헤어 기록

[같은 시점의 전후 비교](evidence/p09-silk/index.html) · [텍스처 부분 확대](evidence/p09-silk/maps.jpg)

## 적용 범위

1차본과 비교하려면 외형 → 셰이딩 → 톤 프로파일에서 [P09_Silk_ToonLook](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_ToonLook.asset)을 선택한다. 비우면 현재 기본 외형으로 돌아간다.

- 남녀 기본·밝은색·어두운색의 얼굴과 바디 6장. 4096px 원본과 최대 2048px 임포트 설정 유지. 눈 주위와 볼·입술의 색 차이를 키우고 몸에는 기존 명암에 복숭앗빛 색감을 섞었다. 바디 전체 재생성은 ImageGen에서 차단되어 얼굴 부분과 별도 피부 샘플로 나누었다.
- 공용과 10번 헤어 각 9색, 1024px. 갈색 기준으로 그린 결·광택의 차이를 원본 색에 이식했다. 메시·눈·수염·의상·노멀·셰이더는 기존 자산을 사용한다.
- [텍스처·재질과 메타](../../Assets/04.Images/Character/P09Silk/) · [ImageGen 원본과 프롬프트](../../ArtSource/P09Silk/prompt.txt) · [색상 변환](../../ArtSource/P09Silk/bake.ps1) · [로컬 전달본](../../ArtSource/P09Silk.zip). 아트와 데이터는 Git 제외 경로에 있어 별도 보관한다. ZIP은 구매본이 있는 같은 프로젝트용이다.

## 검사

원본 재질과 복제본의 차이가 이름 및 해당 확산색 참조뿐인지 24쌍 대조했다. Unity 편집기에서 ValidateBindings 통과, 주 텍스처 경로와 이름 24개 일치, 두 복제본에 두 번째 Apply 시 추가 교체 0건. Blender 5.2에서는 구매 FBX의 얼굴 02와 01·10 헤어를 확산색으로 비교했다.

Unity는 Armor06 Staff_F와 DualSword의 원래 착장으로 정면·38도·155도를 촬영했다. DualSword 원본의 Male_Face_02가 P09_Female_Skin을 참조한다. 원본과 기존 생성 데이터는 보존했다. 남성 피부와 투구 없는 모습의 [추가 촬영](../../ArtSource/P09Silk/preview.csx)은 다른 Play 세션으로 미수행했다. 남성 전용 피부는 Blender에서 확인했다.

**사용자 테스트 대기** — 목과 손목의 색 경계, 밝은 맵의 피부 백색 날림, 역광에서 머리 광택과 이동 중 반짝임을 확인한다. Player·Addressables 빌드는 수행하지 않았다.
