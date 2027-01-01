# P09 Builder 피부와 머리카락

## 청년 남성 얼굴 2종 · 2026-12-26

[빌더와 조립 사진](../../ArtSource/P09Silk/Face/YouthPair/index.html) · [프리셋과 프로파일](../../Assets/10.Datas/Actor/P09Silk/YouthPair/) · [전용 재질](../../Assets/04.Images/Character/P09Silk/Face/YouthPair/)

- `P09_Youth_01`은 청운 Look26 얼굴과 두 안구를 사용한다. 피부 3색과 홍채 5색을 연결했다.
- `P09_Youth_02`는 Look26 적용 직전의 Look15 얼굴이다. 피부 3색과 원본 고정 갈색 눈을 사용한다. 적용을 취소한 Look16은 제외했다.
- 각각 해당 버전에서 추출한 메시와 눈 감기 데이터를 Source에 보관했다. fit.py로 목을 P09 경계 16점에 연결하고 install.csx로 설치한다. 플레이어 모델에는 의존하지 않는다. 두 프리셋의 기본 헤어는 13번이다.
- 저장본을 다시 열어 프로파일 및 설정 검사, 빌더 미리보기와 생성 단계 조립, 각 상의 13종의 재질 연결을 확인했다. 양쪽과 좌우 눈 감기 키 3종을 사용한다. 청년 01의 턱선과 목 연결부 보정본은 2026-12-26 사용자 승인을 받았다. 필드 스폰과 발음은 미검증이다.

## 주민 얼굴과 색상 선택

사진과 영상은 각 검수 HTML에 원본 그대로 포함했다. [남성 주민](evidence/p09-silk/npc-male/index.html) · [여성 주민](evidence/p09-silk/npc-r04/index.html) · [목 접합](evidence/p09-silk/npc-r04/fit/index.html) · [여성 표정과 발음 영상](evidence/p09-silk/facial/index.html). 개별 사진과 영상 링크는 해당 페이지의 확대 보기로 연결된다. 제작 중 임시 백업 압축본은 삭제했다.

프리셋에서 여성 `P09_NpcR04_01~10`, 남성 `P09_NpcMale_01~10`을 검색한다. 모두 기존 등록을 유지했다. 외형 → 색상에서 피부 3종과 눈 5종을 고르고 기본 → 홍채 색상에서도 눈 색을 바꿀 수 있다. [Unity 300개 조합 검사](evidence/p09-silk/npc-male/builder-colors.txt)에서 20개 프리셋별 활성 얼굴의 피부·홍채 재질 일치를 확인했다. UI 직접 클릭과 실제 대화는 미확인이다.

## 남성 주민 얼굴 10종

- 01~09는 각 턱 깊이를 기준으로 피부색과 법선을 목까지 연결했고 10은 공용 피팅을 유지했다. 턱·목 보정은 사용자 미술 검수를 통과했다. [저장 후 위 보기와 회전](evidence/p09-silk/npc-male/index.html)에서 확인한다.

- 이전 단계의 목 UV2 복구 기록이다. 눈 마스크를 전체 UV2로 덮어써서 남성 피팅 시 더한 턱 아래 음영이 사라졌다. 01~09 저장 파일에서 높이 1.329~1.395m 구간의 UV2만 변경됐고 10은 유지했다. 눈 보정은 원본 대비 눈 영역 차이만 적용하도록 제작 절차를 수정했다. Unity 빌더에서 위 보기와 양방향 회전을 대조했다. 이후 턱·목 보정 결과는 위 항목에 기록했다.

- 기하학적으로 다시 그린 눈은 사용자 미술 검수에서 반려됐다. 변경 전 정점·표정과 원래 속눈썹을 유지한 복원본을 미리보기에서 확인했다. 01~09는 UV2의 흰자·피부 보정 마스크 범위를 조정하고 03은 흰자에서 빠진 면 한 개를 기존 정점으로 복구한다. 10은 여성 R04 08을 기반으로 한 원래 남성 피팅을 사용한다.
- 남성 프로필 10개에 별도 `_Restored_Facial.asset`을 연결했다. [저장 후 Unity 280장](evidence/p09-silk/npc-male/index.html)과 [검사 기록](evidence/p09-silk/npc-male/validation.txt)에서 확인한다. 04는 원래 눈매와 눈 본 가중치를 유지한 채 고정 홍채 그림을 UV2 마스크로 가렸다. [시선 A](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_04eye_look.jpg)와 [시선 B](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_04eye_right.jpg) 사이의 홍채색 중심 이동은 12/10px에서 20/19px로 늘었다. 10은 남성 사본의 감기·윙크 홍채 이동만 보정했다. [감기](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_10eye_Eye_Blink.jpg) 잔류는 78/77px에서 0/0px로 줄었다. 10종 모두 검수용 홍채색에서 기존 기준을 통과했다. 아래 Play는 이전 검사다. 이번에는 RiverBasin4km의 미저장 변경으로 빌더에서만 검증했다.

[Unity 검수 사진과 4면도](evidence/p09-silk/npc-male/index.html) · [승인 시안](evidence/p09-silk/npc-male/index.html#media=concept-v02.png) · [Tripo 작업·모델·내보내기 ID, SHA-256과 Unity GUID](evidence/p09-silk/npc-male/sources.json) · [빌더 프리셋](../../Assets/10.Datas/Actor/P09Silk/NpcMale/) · [전용 재질](../../Assets/04.Images/Character/P09Silk/Face/NpcMale/). 빌더에서 `P09_NpcMale_01`~`10`을 검색한다. 기존 월드 배치는 유지했다.

- 01~09는 각자의 4면도로 생성한 Tripo GLB를 Blender 5.2에서 읽어 원본 메시와 UV를 가공했다. 로컬 원본은 `ArtSource/P09Silk/Face/NpcMale_번호/`, 후처리·Unity 적용·검사 도구는 같은 상위 폴더의 `TripoMale/`에 있다. 재작업 시 source.json과 원본 해시를 대조하고 성공한 생성을 반복하지 않는다.
- 10은 [여성 R04 08](evidence/p09-silk/npc-r04/index.html#media=P09_NpcR04_08rest.jpg)의 얼굴·표정 데이터를 남성 리그용 메시로 복사하고 목 아래를 피팅했다. 원본 GLB, 피부·홍채 재질, 텍스처와 깜빡임 프로파일을 공유한다. 남녀 왼쪽 눈 바인드 위치는 각각 (-30.3, -25.6, 1415.1)mm로 일치했다. 남성 본 배열·바인드 포즈·피부 선택·의상 피팅·성별 프로파일을 따로 저장했다.
- 남성 몸체와 상의 12종의 중복 목 피부를 피팅 사본에서 제거했다. 04·08의 작은 열린 경계를 닫고 목 상단을 평활화했다. 03 턱 깊이 계산에서 구강 내부를 제외하고 콧등과 코끝의 국소 음영을 조정했다. [제작 지침](../../.claude/skills/uplayground-p09-builder-tripo/references/integration.md#남성-주민과-공용-얼굴)과 [여성 통과 기준](evidence/p09-silk/npc-r04/fit/index.html)을 함께 본다.
- [Unity 검사 기록](evidence/p09-silk/npc-male/validation.txt)에서 남녀 20종의 36키, 프리셋 25개, 상의 130조합, 피부·홍채 150조합과 회전 시 목 연결 587쌍을 확인했다. 최대 이격은 0mm다. 신규 얼굴은 감긴 눈 선과 윗눈꺼풀 음영을 조정했다. [03 측면](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_03side.jpg)의 턱선, [05 눈 감기](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_05Eye_Blink.jpg)의 눈 안쪽, [06 위 보기](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_06up.jpg)의 각진 띠와 [07 코 주변](evidence/p09-silk/npc-male/index.html#media=P09_NpcMale_07nose.jpg)의 얼룩을 수정하고 비교했다.
- 검수 사진은 빌더 미리보기다. 머리 회전은 본을 직접 움직이고 시선은 끝각으로 촬영했다. 별도 격리 Play에서 NPC_Gen_S01_M_01을 스폰하고 임시 자식 모델 10종에 대화 무대 타깃을 지정했다. LateUpdate 반복 호출로 양안 +12°·−12°·해제 0°와 대화 무대 해제를 확인했다. 자연 대화 연속 재생, 헤어·장비 전 조합의 육안 관통과 프레임 비용은 미검증이다. 사용자 미술 인수 대기.

## 여성 얼굴 시안 10종

[Unity 얼굴 비교 50장](evidence/p09-silk/npc-r04/index.html) · [번호별 Tripo 모델 ID와 Unity GUID, SHA-256](evidence/p09-silk/npc-r04/sources.json) · [빌더 프리셋과 메시](../../Assets/10.Datas/Actor/P09Silk/NpcR04/) · [전용 텍스처와 재질](../../Assets/04.Images/Character/P09Silk/Face/NpcR04/). P09 Builder에서 `P09_NpcR04`를 검색한다. 기존 스폰 배치는 유지했다.

- 01은 사용자가 확인한 Tripo 원본을 유지했고 02~10은 각 번호의 4면도로 별도 생성했다. 이전 공용 얼굴 변형본을 10개 모두 교체했다. 원본의 메시와 UV, 텍스처를 사용하며 목과 입 안쪽을 다시 만들고 표정과 시선 제어를 연결했다. 08은 중립 입매다. 원본은 로컬 `ArtSource/P09Silk/Face/NpcFemale_R04_번호/Face.glb`와 `source.json`에 보관한다. 변환과 검증 절차는 로컬 `ArtSource/P09Silk/Face/TripoR04/`에 있다.
- 각 6,942~8,277삼각형. 저장한 메시 10개의 표정 360키 순서·변형·좌우 깜빡임 합, 피부 3종 × 홍채 5종 × 10개 프리셋의 재질 조합, 감기·발음·미소·눈썹의 중간·최대·복귀를 검사했다. 자동 깜빡임은 모의 시간으로 감기·복귀·수동 윙크 우선 처리를 검사했다. 시선은 목표를 지정하고 두 눈 본의 회전량을 비교했다.
- 옷깃까지 연장한 목 하단은 각 16개 정점을 공유한다. Hair_09와 갑옷 06을 사용한 Unity 격리 미리보기에서 좌우 40도와 위 24도로 회전한 뒤 BakeMesh로 대조한 목 상단 615쌍의 최대 이격은 0mm였다. 실제 스폰과 대화 중 시선·헤어 가림, 다른 의상과의 조합, 프레임 비용은 미검증이다. R04 10종의 목 접합 외형은 사용자 검수 통과. 재작업 시 [제작 기준](../../.claude/skills/uplayground-p09-builder-tripo/references/integration.md#r04-사용자-통과-기준)과 아래 비교 사진을 따른다.
- [목·입·코 13종 비교](evidence/p09-silk/npc-r04/fit/index.html). R04 10종과 Female01_R03, Female02_V01·V02의 측면에서 아랫입술 아래 돌출을 줄이고 입술과 턱 사이의 곡면을 조정했다. 03·07은 단색 재질에서도 코 음영이 깨지는 것을 확인한 뒤 콧등과 코끝의 정점, 노멀과 음영을 다듬었다. 주근깨와 점은 유지했다. 13종의 표정 468키 검사 통과.
- R04는 얼굴과 옷깃까지의 목을 한 피부 재질로 그린다. Female01_R03의 의상별 가슴 피팅 14종을 연결하고 기존 헤어 피팅과 Tripo 두상을 유지했다. 목 아래로 피부색을 점진적으로 밝히고 두상 쪽의 노멀을 부드럽게 연결했다. [검수 화면](evidence/p09-silk/npc-r04/fit/index.html)의 ‘표시된 수정 전 목’과 ‘수정 후 목’에서 같은 구도를 비교한다. 기존 3종의 목 구조는 유지했다. 02·05·06·07·08·10은 흰자 표면을 보강했다. 03·09의 눈을 감을 때 안쪽 선, 10의 옆 시선에서 홍채 가장자리 각짐과 고개를 크게 들 때 턱 아래의 미세한 음영 차이가 남는다. 정면·측면·아래 사선·반대 조명·회전·발음은 Unity 미리보기 기준이다.

**원화와 01 고해상도 비교 기록**

[두상 정면 비교 r04](../../ArtSource/P09Silk/Face/FemaleVariants10_r04.png) · [ImageGen 입력문](../../ArtSource/P09Silk/Face/FemaleVariants10_r04.prompt.txt). r03, 여성 01 Tripo 4면도, r02 순으로 참조했다. 헤어와 목을 빼고 눈꺼풀·코끝·볼·턱의 입체감을 비교한다. 08은 수평 입매를 유지했다. 01만 [4면도](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/sheet.png)로 분리해 543×724 PNG 네 장과 방향을 확인했다. [Tripo 기록](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/source.json) · [원본 GLB](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/Face.glb) · [Blender 검수본](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/NpcFemale_R04_01_Review.blend). P2 12,000 사각형 목표, GLB 18,831정점·23,979삼각형, UV·재질 각 1개. Blender 5.2에서 Hair_09 갈색과 Fem_Armor_006, 고정 자세로 [기존](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/old.png)과 [01 정면](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/frontFit.png)·[사선](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/turnFit.png)·[헤어 제외](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/bare.png)를 비교했다. 앞머리 높이와 피부·홍채 채도 조정, 저장 후 텍스처 재확인 통과. [아래 시점](../../ArtSource/P09Silk/Face/NpcFemale_R04_01/under.png)에서 목 경계가 남고 검사 사본에서 근접 정점 병합 후에도 경계 모서리 870개가 남았다. 고해상도 원본에는 표정 키가 없다. 01의 외형은 사용자 확인을 받았다. [마을 NPC 카툰 시안 r03](../../ArtSource/P09Silk/Face/FemaleVariants10_r03.png) · [ImageGen 입력문](../../ArtSource/P09Silk/Face/FemaleVariants10_r03.prompt.txt). r02의 10종을 셀 채색으로 다시 그려 눈매와 윤곽을 강조했다. 08은 수평 입매를 유지했다. 입력문의 직업은 인상 참고용이다. [수정안 r02](../../ArtSource/P09Silk/Face/FemaleVariants10_r02.png) · [ImageGen 수정 입력문](../../ArtSource/P09Silk/Face/FemaleVariants10_r02.prompt.txt). 01 기준으로 04는 긴 얼굴과 가는 눈, 09는 둥근 얼굴과 큰 눈으로 구분하고 05의 눈썹과 턱선을 부드럽게 조정했다. 08 모델 제작 시 양쪽 입꼬리는 같은 높이의 중립 상태로 두고 초안의 한쪽 미소를 기본 메시와 텍스처에 반영하지 않는다. [초안 r01](../../ArtSource/P09Silk/Face/FemaleVariants10_r01.png) · [ImageGen 입력문](../../ArtSource/P09Silk/Face/FemaleVariants10_r01.prompt.txt). 프로젝트 일러스트와 여성 01 원화를 참고해 같은 헤어와 조명으로 01~10을 비교했다. 번호는 빌더 프리셋의 끝 번호와 대응한다.

## 노인 얼굴 원화

여성 r04·남성 r05 외형은 사용자 통과. P09 Builder → 프리셋에서 `P09Silk Elder`를 검색하면 [ElderFemale01](evidence/p09-silk/elder/index.html#media=Builder-ElderFemale01.png)과 [ElderMale01](evidence/p09-silk/elder/index.html#media=Builder-ElderMale01.png) 두 카드가 나온다. 기존 외부 모델 프리셋으로 두 조합의 헤드 메시와 미리보기를 확인했다. 얼굴·전신 썸네일 4장 생성 오류 0건. 썸네일은 로컬 캐시에 저장되며 얼굴 확대를 끄면 전신이 보인다.

[제작 스킬](../../.claude/skills/uplayground-p09-builder-tripo/SKILL.md)에 따라 노년 여성·남성 각 1종을 제작했다. 사용자 요청으로 웃는 시안은 제외했다. r03은 수평에 가까운 입선과 이완된 눈꺼풀, 아래쪽에 살집이 있는 볼을 기준으로 한다. 여성은 호박색 눈과 짧은 턱, 남성은 회청색 눈과 굵은 은빛 눈썹을 유지한다.

로컬 ArtSource/P09Silk/Face 아래 ElderFemale01과 ElderMale01의 각 `_Concept_r03.png`가 정면·사선 원화이고 `_Tripo_r03/`에 sheet.png와 방향별 입력, 생성 순서와 지시문(prompts.txt)을 보관했다. Codex가 두 세트의 Test-Views.ps1 통과(627×627 PNG 8장, 방향별 해시 중복 없음)와 분리본의 코 방향·잘림·무표정을 확인했다.

[Unity 비교](evidence/p09-silk/elder/index.html) · [사진과 영상을 포함한 단일 HTML](evidence/p09-silk/elder/P09-Elders.html). Edge에서 두 파일의 시점 교체, 영상 2개 로드와 첫 감김 정지, ¼배속 재생, 폭 390px을 확인했다.

| 조합 | Tripo 작업 / 모델 / 내보내기 | Unity 결과 |
|---|---|---|
| V05 여성, Hair_08 가르마와 Hair_06 쪽머리 | 01a2a7ed-c8e4-777f-b1dd-55a95c6b364c / 01a2a7ef-a55e-74cf-b345-b6e95db12a71 / 01a2a7f0-bdb8-7246-8994-b7ef944a377e | [프리팹](../../Assets/03.Prefabs/Characters/ExternalModels/P09VillageOutfits/ElderFemale01.prefab) · [프리셋](../../Assets/10.Datas/Actor/P09Silk/ElderFemale01_BuildPreset.asset) · 20,689정점 |
| V06 남성, Hair_13 은발 피팅·수염 끔 | 01a2a7f0-67b9-7239-afd4-960ac89c5e1f / 01a2a7f1-5fde-7cad-930c-ed7c3a6436c5 / 01a2a7f2-48a5-73d3-8bd9-f6c54d7f01ed | [프리팹](../../Assets/03.Prefabs/Characters/ExternalModels/P09VillageOutfits/ElderMale01.prefab) · [프리셋](../../Assets/10.Datas/Actor/P09Silk/ElderMale01_BuildPreset.asset) · 22,652정점 |

Tripo P2 사각형 목표 12,000, 대칭·표준 2K. 로컬 각 입력 폴더에 Face.glb, tripo.json, hashes.json, Joined.blend 보존. Blender에서 여성 25,208·남성 25,663삼각형을 확인했다. Elders/join.py로 목 16점을 연결하고 목 교차 0건 확인. 목 바깥까지 폐곡면은 아니며 열린 경계가 남는다. 원본 얼굴 메시 GUID는 여성 f8842b90c403e504cbd98cbb88dc3d5f, 남성 240edffdcfd08544eae076bec4118eee. 기존 프리팹과 필드 스폰 유지. 외부 프리셋은 조합 프리팹을 참조하며 별도 _Face.asset을 중복 지정하지 않는다. 에셋과 메타 일부는 저장소 제외 경로에 있어 로컬 보존이 필요하다.

Codex가 Unity에서 재로드 후 config.Validate와 ValidateProfile, [Facial 검사](../../.claude/skills/uplayground-facial/scripts/check_face.csx)를 두 모델의 깜빡임 키 3개에 실행해 통과했다. 본 109개, FaceAutoBlink 1개, 기본 텍스처 밉 1단. 편집 모드에서 DialogueFaceBinding 중단 시 0 복귀·수동 윙크 65 보존, 목 회전 시 접합점 최대 거리 0.001mm 미만. 원래 렌더러의 감김과 BakeMesh 0·50·100 및 복귀 확인. 실제 구동 코드와 PlayerDefault 프로파일의 0.16초 깜빡임을 고정 시드로 촬영해 25fps 6초씩 인코딩하고 26·125프레임 감김과 전환을 재확인했다.

[남성 r05 전후 비교](evidence/p09-silk/elder/index.html#silver) · [현재 정면](evidence/p09-silk/elder/index.html#media=ElderMale01Front.jpg) · [반대 조명](evidence/p09-silk/elder/index.html#media=ElderMale01Opposite.jpg) · [깜빡임](evidence/p09-silk/elder/index.html#media=ElderMale01.mp4). 여성은 r04 유지. 남성은 기존 Hair_13의 외곽을 정리하고 곡면을 세분화해 이마와 관자놀이에 모근 층을 추가했다. 헤어는 4,116→12,372정점, 15,640삼각형이다. [전용 은회색 결](../../Assets/04.Images/Character/P09Silk/Face/ElderMale01_Ash.png)과 얼굴·헤어의 두 번째 UV로 ElderMale01_RootShade를 적용했다. 기존 얼굴 위치와 표정은 유지했다. 전용 헤어 재질에서 반사·매트캡·림을 끄고 얼굴·목·가슴 색을 맞췄다. 로컬 Elders/Before05, hair5.py, apply5.csx, review5.txt에 이전 사본과 작업 근거가 있다.

Codex가 Unity에서 저장본의 양방향 조명과 목 회전을 확인했다. 남성 프리셋 검사 오류 0건, 본 109개, 자동 깜빡임 1개, 키 3개 통과. 목 경계 최대 오차 0.00027mm 미만. 영상 150프레임 중 26·125번에서 완전히 감겼고 복귀했다. Edge에서 두 HTML의 이미지 로드, 시점 전환, 영상 정지와 ¼배속을 확인했다. 반대 조명에서 남성 턱 옆의 작은 색 차이가 남는다. 헤어 비용과 실제 필드 조명은 미검증이다.

[노년 헤어와 목선 비교](evidence/p09-silk/elder/index.html#fit)에서 이전 모델과 수정 모델을 같은 측면·사선·정면으로 확인한다. r04는 기존 프리팹과 헤드·헤어 GUID를 유지한다. 여성은 낮게 묶은 쪽머리(3,643정점), 남성은 귀가 보이는 짧은 은발(4,116정점)이다. 전용 머리와 얼굴 상단을 여성 21mm 후방·6mm 아래, 남성 40mm 후방·7mm 아래로 옮기고 목에서 가슴까지 점진적으로 감쇠했다. 공용 본·모션은 변경하지 않았다. 얼굴 아래에서 목 색을 이어 주고 두 전용 _Chest.asset의 UV에 [목주름 텍스처](../../Assets/04.Images/Character/P09Silk/Face/ElderNeckFolds.png)를 적용했다. 팔은 전용 재질로 색을 맞췄다. 남성 턱의 UV 경계 9면을 분리해 27정점을 추가했다. 로컬 Elders/Before04에 수정 전 사본을 보관했다.

저장 직후 화면의 이전 정점 잔류를 확인해 헤어 버퍼를 다시 구성하고 재촬영했다. Codex가 두 프리셋과 표정 키를 재검사하고 저장본의 목 회전·깜빡임·복귀 및 6초 영상 2편을 확인했다. 회전 시 목 접합 최대 오차는 양쪽 모두 0.001mm 미만이었다. 실제 필드 조명에서 주름 강도·목색·헤어 겹침, [남성 회전 사진](evidence/p09-silk/elder/index.html#media=ElderMale01Turn.jpg)의 턱 옆 미세한 색 차이, 감김의 가는 색 선은 근접 미술 확인 대기. 피부·홍채 고정, 기존 36개 표정·발음 미이식. 실전 Play·대화·스폰·다른 의상과 조명은 미검증이다.

## 현재 기본 외형

P09 Builder의 미리보기와 생성은 [Silk Face](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_Face_ToonLook.asset)를 기본으로 쓴다. 전용 프로파일과 교체 얼굴을 먼저 적용하고 남은 P09 공용 재질을 개선본으로 바꾼다. 외부 모델도 P09 공용 재질만 교체한다.

기본 얼굴과 기존 프리팹은 유지한다. 예전에 폐기한 조형 시제품과 별개로 여성 01 r03은 선택형 프로파일과 파생 프리팹으로 제공한다.

## 빌더 홍채 색상 선택

[빌더](../../Assets/02.Scripts/Editor/P09Builder/Window/P09CharacterPrefabBuilderWindow.cs)의 프리셋·기본 탭에서 여성 01 R03, 여성 02 V01·V02, V25~27의 홍채 원색과 추가 5색을 고른다. 여성은 기존 눈 색상과 연동한다. 외부 모델은 메시와 렌더러 경로가 일치하는 프로파일이 하나일 때만 표시한다. 프리팹 원본을 선택하면 외부 모델의 지정 재질을 그대로 쓴다. 변경한 색은 프리셋 저장으로 유지하며 모델을 교체하면 외부 홍채 지정이 해제된다.

Unity EditMode CharacterBuildConfigEditingTests 8건 통과. 빌더 창에서 여성 18건과 외부 모델 21건(원본 복귀 포함)의 드롭다운 동기화와 미리보기 얼굴 재질 참조를 확인했다. 신규 프리팹 저장과 인게임 외형은 미확인, 미술 품질은 사용자 테스트 대기.

## 여성 교체 얼굴 표정과 경량화

[Facial 제작과 검수](../../.claude/skills/uplayground-facial/SKILL.md)에 입술 v3를 후속 작업의 참고 예시로 정리했다. Unity [읽기 전용 검사](../../.claude/skills/uplayground-facial/scripts/check_face.csx)에서 V01·V02·R03 각각 36개 키의 정점 변형을 확인했다. 실제 플레이 검수는 별도다.

[입술 움직임 영상](evidence/p09-silk/facial/index.html#media=P09-Lip-Motion.mp4) · [이전 버전과 입 주변 비교](evidence/p09-silk/facial/index.html#media=P09-Lip-Compare.mp4). Unity 편집 모드에서 1080p 30fps로 촬영했다. 왼쪽부터 V01·V02·R03 순이다. 6초 영상은 모음 5개를 정면과 사선에서 연속으로 재생한다. 6.5초 영상은 위가 이전 단색 입, 아래가 새 입술이며 모음별 정점에서 잠시 멈춘다. 두 영상 모두 무음이고 180·195프레임 전체 디코딩을 확인했다. [최신 입술만 확대](evidence/p09-silk/facial/index.html#media=P09-Lips-v3-Closeup.mp4)와 [아 발음](evidence/p09-silk/facial/index.html#media=P09-Lip-Ah.png)은 비교 영상 하단에서 추출했다.

세 얼굴에서 입 앞을 덮던 단색 면과 기존 입 내부의 겹침을 제거했다. 윗입술·아랫입술·입꼬리와 턱을 함께 변형하고 입 안쪽에 윗니와 혀의 면을 만들었다. 발음에 따라 입술 돌출과 윗니 노출을 조절한다. 세 번째 UV와 [입술 색상표](../../Assets/04.Images/Character/P09Silk/Face/P09_LipRamp.asset)를 기본색 및 홍채 5종에 적용했다. 피부와 입술이 만나는 곳은 조명에 따라 약한 색 차이가 남는다. 로컬 생성기는 ArtSource/P09Silk/Face/Facial/lips.py와 import_lips.csx다. 메시 직렬화 복사 후 직접 렌더링 시 얼굴이 사라지는 현상은 정점·인덱스·표정 데이터를 다시 지정하고 업로드한 뒤 재임포트해 확인했다.

여성 02 V01·V02와 여성 01 R03의 빌더 프로파일과 기존 갑옷 06 파생 프리팹에 적용했다. 원본 `_Head.asset`과 기본 스폰은 유지했다. 아래 사진은 Unity 편집 모드에서 위부터 V01, V02, R03 순으로 같은 조명과 거리에서 촬영했다.

| 얼굴 메시 | 삼각형 전 → 후 | 정점 전 → 후 |
|---|---:|---:|
| [V01](../../Assets/10.Datas/Actor/P09Silk/Female02_V01/P09_Female02_V01_Facial.asset) | 22,870 → 8,770 | 16,406 → 9,028 |
| [V02](../../Assets/10.Datas/Actor/P09Silk/Female02_V02/P09_Female02_V02_Facial.asset) | 22,638 → 8,365 | 15,793 → 8,438 |
| [R03](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_Facial.asset) | 23,865 → 10,140 | 20,360 → 11,287 |

- [정면 전후·32도 전후·눈 감기](evidence/p09-silk/facial/index.html#media=Lip-Compare.png). 목 하단과 입 주변을 제외한 얼굴의 UV 경계를 보호했다. R03 볼의 점과 턱 아래 색 번짐을 교정했다. 로컬 ArtSource/P09Silk/Face/Facial에 정점 입력과 meshoptimizer 감량·표정 생성 스크립트, Unity 비교 코드를 보존했다. 단일 경량 메시이며 표정 데이터가 추가돼 파일 크기는 증가했다.
- [표정](evidence/p09-silk/facial/index.html#media=Lip-Expressions.png)은 기본·55%·100% 눈 감기·미소·아 발음, [추가 표정](evidence/p09-silk/facial/index.html#media=Lip-Wink.png)은 좌우 윙크·눈썹·웃는 눈·오 발음이다. 눈 13개, 눈썹 11개, 입 7개, 모음 5개를 각각 변형한다. 채색된 눈을 압축하고 입 안쪽 면을 변형한다. 독립 안구 회전이나 치아·혀 리그, 음성 동기화는 포함하지 않는다.
- [홍채](evidence/p09-silk/facial/index.html#media=Lip-Colors.png)는 빌더의 눈 색상 01~05 순으로 금색·회녹색·보라·청록·빨강이다. 기존 프리셋의 04를 유지했다. 전용 얼굴 재질의 두 번째 UV와 공용 감쇠 텍스처로 색을 입힌다. 피부색은 전용 재질에 고정된다.
- Unity 편집 모드에서 설정 유효성, 빌더 외형 적용 15조합, 파생 프리팹 활성 얼굴 각 1개, 77본 바인드 포즈 일치, 36키의 유효 변형, 좌우 윙크 합과 양눈 감기 오차 0을 확인했다. [자동 깜빡임](../../Assets/02.Scripts/GameActor/Component/Player/FaceAutoBlink.cs)은 기존 대화 얼굴 설정을 사용한다. 저장 프리팹 사본에서 바인딩을 60Hz로 15초 모의 실행해 각각 3회, 최대 99.79를 기록했다.
- EditMode P09FaceMeshProfileTests·DialogueFaceBindingTests 32건 중 31건 통과. 대상 밖 PlayerModel_Sera의 dialogueFace.profile이 비어 1건 실패했다. 공유 Editor 콘솔에 GPU 인스턴싱 재질 수 초과 오류도 있었다. 세 파생본의 얼굴은 각 재질 1개·서브메시 1개이며 하위 렌더러에서도 초과가 발견되지 않았다. 오류 원인은 미확정이다.
- 사용자 테스트 대기. 실제 Play에서 각 파생본의 평상시 깜빡임과 수동 표정 전환, 대화 거리와 사선에서 눈꺼풀·입 모양을 확인한다. 다른 작업과 공유 중인 Editor에서 Play 진입과 전체 발급·빌드는 수행하지 않았다.

## 어린이 얼굴 원화

기존 마을 어린이 얼굴 교체용 1차 시안이다. 로컬 `ArtSource/P09Silk/Face/`에 [남아](../../ArtSource/P09Silk/Face/ChildBoy01_Concept_r01.png)와 [여아](../../ArtSource/P09Silk/Face/ChildGirl01_Concept_r01.png)를 저장했다. 각 PNG는 1536×1024이며 생성 원본과 SHA-256이 일치한다. 정면과 사선에서 짧은 코와 둥근 볼, 다문 입을 비교했다. 남아는 V27 금발과 갈색 눈, 여아는 V26 적갈색 머리와 녹색 눈을 기준으로 삼았다.

Tripo HD v3.5로 [남아](evidence/p09-silk/child/index.html#media=Boy.png)와 [여아](evidence/p09-silk/child/index.html#media=Girl.png) 각각 543×724 PNG 4장을 제출했다. 목표 24,000면, 표준 2K, PBR 끔. 원본 GLB는 각각 23,140·23,594 삼각형이다. 로컬 `ArtSource/P09Silk/Face/ChildBoy01_Tripo_r01/`과 `ChildGirl01_Tripo_r01/` 아래 views.json, tripo.json, Face.glb, Joined.blend에 입력 해시와 작업 ID, 원본, 접합 사본을 보관했다. Unity용 귀·헤어 보정과 표정은 남아 폴더의 create.csx 단계에서 적용했다.

기존 외부 모델 프리팹의 GUID와 빌더 프리셋 참조를 유지했다. [V27](evidence/p09-silk/child/index.html#media=V27Unity0.jpg)·[V25](evidence/p09-silk/child/index.html#media=V25Unity0.jpg)·[Child](evidence/p09-silk/child/index.html#media=ChildUnity0.jpg)는 남아 13,260정점, [V26](evidence/p09-silk/child/index.html#media=V26Unity0.jpg)은 여아 13,946정점이다. V25와 Child의 청색 눈도 남아 원화의 갈색으로 바뀌었다. 교체 전 프리팹 4개는 남아 폴더 Before에 보관했다. 외부 모델·메시·프로파일이 Git 제외 경로라 변경 에셋 19개와 meta를 로컬 `ArtSource/P09Silk/ChildFaces_r01.zip`에 함께 보관했다.

목 피부 보정 r02는 네 프리팹에서 턱 아래부터 옷깃까지 같은 목 재질을 쓰고 경계 양쪽의 노멀을 맞췄다. 남아 턱 아래 돌출부를 최대 4 mm 다듬었다. 원본 몸통은 보존하고 각 프리팹에 `*_NeckFit.asset`을 연결했다. Child는 다른 피부 부위 보호를 위해 재질 슬롯이 하나 늘었다. 남아 작업 폴더의 nsave.csx, npref.csx, nverify.csx는 r01 이후 적용 순서다. 현재 적용본은 로컬 `ArtSource/P09Silk/ChildFaces_r02.zip`에 에셋 23개와 meta로 보관했다.

그림자를 끈 Unity 정면 비교에서 목을 가로지르던 색 띠와 삼각형 자국이 사라졌다. [남아 전](evidence/p09-silk/child/index.html#media=V25NeckBefore0.jpg) · [남아 후](evidence/p09-silk/child/index.html#media=V25NeckAfter360.jpg) · [여아 전](evidence/p09-silk/child/index.html#media=V26NeckBefore0.jpg) · [여아 후](evidence/p09-silk/child/index.html#media=V26NeckAfter360.jpg) · [V27](evidence/p09-silk/child/index.html#media=V27NeckAfter0.jpg) · [Child](evidence/p09-silk/child/index.html#media=ChildNeckAfter0.jpg). 두상 하단 자체 교차 검사 0건. 저장 프리팹을 다시 읽어 기본·반대 조명과 사선에서 확인했다.

Unity 편집 모드에서 프로파일·외부 모델·설정 유효성, 프리셋 4개 미리보기 재생성 통과. 저장 프리팹을 다시 읽어 [남아 사선](evidence/p09-silk/child/index.html#media=V27NeckAfter47.jpg)과 [여아 사선](evidence/p09-silk/child/index.html#media=V26NeckAfter47.jpg)을 촬영했다. 기본 자세와 Head 로컬 좌우 35도·상향 20도에서 목 16점 최대 간격은 0.001 mm 미만이다. 기존 36개 표정 이름과 순서를 유지한 새 변형이다. 저장 전 [눈 감기](evidence/p09-silk/child/index.html#media=V27Expression0.jpg)·[발음](evidence/p09-silk/child/index.html#media=V26Expression1.jpg)·[미소](evidence/p09-silk/child/index.html#media=V27Expression2.jpg)를 샘플링했다. 남아 눈썹 안쪽이 함께 늘어나고 입은 표면 변형으로만 움직인다. 36종 전체의 표현 동등성, 실제 스폰·대화·Play 성능과 미술 품질은 사용자 테스트 대기.

## 어린이 표정과 홍채

[기본 얼굴](evidence/p09-silk/child/facial/index.html#media=Faces.png) · [전후와 홍채·표정 비교](evidence/p09-silk/child/facial/index.html). 외부 모델 V25는 청록(Cyan), V26은 원래 연녹색(Natural), V27은 호박색(Yellow)으로 저장했다. V25·V27은 ChildBoy01_Facial 13,962정점, V26은 ChildGirl01_Facial 14,646정점이다. 원형과 별도 Child는 유지했다. 기존 목 슬롯과 바인드 포즈를 보존하고 피부·홍채·입술을 UV1~3으로 나눴다. 눈은 피부와 함께 변형되므로 중간 감김에서 홍채도 세로로 압축된다. V26은 확대 시 입 주변 피부 경계가 희미하게 남는다.

Assets/10.Datas/Actor/P09Silk 아래 ChildBoy01_Face와 ChildGirl01_Face 프로파일에 원색과 추가 5색, 자동 깜빡임을 연결했다. 외부 모델은 기본적으로 프리팹의 얼굴 재질을 유지한다. 빌더에서 변경할 때는 [홍채 색상 선택](#빌더-홍채-색상-선택)을 사용한다. Git 제외 파일이 있어 변경 에셋 19개와 meta 19개를 로컬 ArtSource/P09Silk/ChildFaces_r03.zip에 보관했다. 해당 프로젝트용 변경분이며 기존 공용 홍채·입술 재질 리소스와 FaceAutoBlink가 필요하다. 원본 프리팹 백업과 생성기는 ArtSource/P09Silk/Face/Children에 있다.

Unity 편집 모드에서 저장 후 빌더 3종 재생성, 표정 36키 순서·유효 변형·좌우 윙크 합, 색상 교체와 복귀, 윙크 77% 수동 제어와 비활성화 모의 검사 통과. 머리 좌우 35도·상향 20도 목 16점 최대 간격 0.001mm 미만. 원래 렌더러로 기본·부분·최대·복귀를 촬영했다. 아→이→우→에→오 전환 61단계 BakeMesh에서 최대 단계 이동 남아 1.134mm, 여아 0.990mm 이내, 마지막 정점은 기본값과 일치했다. 실제 스폰과 대화 음성 동기화, Play 중 깜빡임 주기 및 미술 판정은 사용자 테스트 대기.

## 여성 02 얼굴 원화

[제작 절차](../../.claude/skills/uplayground-p09-builder-tripo/SKILL.md)에 따라 두 안을 모두 제작했다. [Unity 비교 사진](evidence/p09-silk/female02/index.html#media=Unity.png)은 왼쪽이 긴 눈매의 1안, 오른쪽이 [사용자 참고](../../ArtSource/P09Silk/Face/Female02_Reference.png)에 가까운 짧은 턱의 2안이다. 위는 정면, 아래는 32도 사선이다. [갑옷 06 궁수](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow.prefab) 원본과 스폰은 유지하고 두 파생본에 갈색 헤어 02와 갑옷 06을 적용해 투구를 숨겼다.

| 구분 | 로컬 원본 | Unity | 편집 모드 사진 |
|---|---|---|---|
| 1안 | [원화](../../ArtSource/P09Silk/Face/Female02_Concept_r01.png) · [4면도](../../ArtSource/P09Silk/Face/Female02_1/sheet.png) · [GLB](../../ArtSource/P09Silk/Face/Female02_1/Face.glb) · [생성 기록](../../ArtSource/P09Silk/Face/Female02_1/tripo.json) | [프리셋](../../Assets/10.Datas/Actor/P09Silk/Female02_V01/P09_Female02_V01_BuildPreset.asset) · [프로파일](../../Assets/10.Datas/Actor/P09Silk/Female02_V01/P09_Female02_V01_Face.asset) · [파생 프리팹](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V01.prefab) · [meta](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V01.prefab.meta) | [정면](evidence/p09-silk/female02/index.html#media=V01-Prefab.png) · [사선](evidence/p09-silk/female02/index.html#media=V01-Angle.png) · [반대편](evidence/p09-silk/female02/index.html#media=V01-Reverse.png) · [회전](evidence/p09-silk/female02/index.html#media=V01-Turn.png) · [위 보기](evidence/p09-silk/female02/index.html#media=V01-Up.png) · [활 대기](evidence/p09-silk/female02/index.html#media=V01-Idle.png) · [빌더](evidence/p09-silk/female02/index.html#media=V01-Builder.png) |
| 2안 | [원화](../../ArtSource/P09Silk/Face/Female02_Concept_r02.png) · [4면도](../../ArtSource/P09Silk/Face/Female02_2/sheet.png) · [GLB](../../ArtSource/P09Silk/Face/Female02_2/Face.glb) · [생성 기록](../../ArtSource/P09Silk/Face/Female02_2/tripo.json) | [프리셋](../../Assets/10.Datas/Actor/P09Silk/Female02_V02/P09_Female02_V02_BuildPreset.asset) · [프로파일](../../Assets/10.Datas/Actor/P09Silk/Female02_V02/P09_Female02_V02_Face.asset) · [파생 프리팹](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V02.prefab) · [meta](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Bow/Enemy_P09_Armor06_Bow_SilkF02V02.prefab.meta) | [정면](evidence/p09-silk/female02/index.html#media=V02-Prefab.png) · [사선](evidence/p09-silk/female02/index.html#media=V02-Angle.png) · [반대편](evidence/p09-silk/female02/index.html#media=V02-Reverse.png) · [회전](evidence/p09-silk/female02/index.html#media=V02-Turn.png) · [위 보기](evidence/p09-silk/female02/index.html#media=V02-Up.png) · [활 대기](evidence/p09-silk/female02/index.html#media=V02-Idle.png) · [빌더](evidence/p09-silk/female02/index.html#media=V02-Builder.png) |

- [ImageGen 지시문](../../ArtSource/P09Silk/Face/Female02_prompts.txt)과 각 안의 입력 PNG 4장, 해시(views.json), Tripo HD 3.5 2K 원본과 Blender 접합본, 재현 스크립트를 로컬 ArtSource에 보존했다. 각 폴더 약 55 MB와 49 MB다. 방향·잘림 육안 대조와 Test-Views 통과. Blender 5.2에서 1안의 턱 밑 돌출부까지 다시 잘라 접합했다. 두 안 모두 접합 가장자리 연결·방향 확인, 목 주변 검사 영역의 교차 0건이다.
- Unity 편집 모드에서 77본을 유지한 1안 16,406정점·22,870삼각형, 2안 15,793정점·22,638삼각형을 저장했다. 두 프리셋의 설정과 프로파일 검사, 파생본·빌더 외형·목 회전·활 대기 0.5초·조명 비교에서 각 활성 교체 메시 1개를 확인했다. 2안 촬영은 MCP 연결 복구 후 성공했다. 이 수치는 표정 적용 전 원본 기준이다. 전체 장비 호환과 Play는 미검증이며 미술 판정은 사용자 테스트 대기다.
- 1안 [피부 텍스처](../../Assets/04.Images/Character/P09Silk/Face/Female02_V01/P09_Female02_V01.png)에 남아 있던 코끝 세로선을 제거했다. ImageGen 보정본에서 해당 획만 합성해 2048×2048 중 228픽셀이 바뀌었다. [meta](../../Assets/04.Images/Character/P09Silk/Face/Female02_V01/P09_Female02_V01.png.meta)와 메시, 2안은 유지했다. Unity에서 빌더·프리팹 정면, 사선, 그림자 끔으로 확인했다. [왼쪽 수정 전과 오른쪽 수정 후](evidence/p09-silk/female02/index.html#media=V01-NoseCompare.png) · [빌더 확대](evidence/p09-silk/female02/index.html#media=V01-Nose.png). 로컬 `Female02_1/skin.png`가 보정본이며 Blender에서 다시 구우면 `Nose/`에 보존한 보정 자료를 재적용한다.

## 여성 01 r03 적용

[P09Builder Tripo 제작 스킬](../../.claude/skills/uplayground-p09-builder-tripo/SKILL.md)에서 요청별 시작점과 결과물을 찾는다. [여성 01 제작 사례](../../.claude/skills/uplayground-p09-builder-tripo/references/female01.md)에 로컬 원본, 입력 검사 명령, Unity 연결과 남은 검증을 정리했다.

- P09Builder의 **프리셋** 탭에서 [P09_Female01_R03_BuildPreset.asset](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_BuildPreset.asset)을 열면 갈색 헤어 09·갑옷 06·투구 없음·지팡이 01 조합을 사용한다. 기존 여성 설정을 유지할 때는 **외형 → 얼굴 / 피부 → 교체 얼굴 메시**에 [P09_Female01_R03_Face.asset](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_Face.asset)을 지정한다. 얼굴 01~03 중 활성 슬롯에 같은 얼굴을 표시한다. 기본 얼굴로 돌아가려면 이 필드를 비운다.
- [지팡이 병사 파생 프리팹](../../Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Staff_F/Enemy_P09_Armor06_Staff_F_SilkR03.prefab)은 원본의 전투 설정을 상속한다. 기존 스폰과 원본은 그대로다. [프리팹](evidence/p09-silk/r03/index.html#media=Prefab.png) · [프리셋 외형](evidence/p09-silk/r03/index.html#media=Builder.png) · [목 회전](evidence/p09-silk/r03/index.html#media=Turn.png) · [위 보기](evidence/p09-silk/r03/index.html#media=Up.png) · [지팡이 대기 0.5초](evidence/p09-silk/r03/index.html#media=Idle.png).
- [두상](../../Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_Head.asset)은 20,360정점·23,865삼각형이다. 기존 77본의 바인드 포즈와 목 하단 웨이트를 사용하고 목과 머리 사이를 혼합했다. 헤어 09와 상체 14개에 피팅 메시를 적용한다. [재질](../../Assets/04.Images/Character/P09Silk/Face/Female01_R03/P09_Female01_R03.mat)은 얼굴 피부색과 청록색 홍채가 고정이다. 몸의 피부색을 바꾸면 차이가 날 수 있다. 현재 프리셋에는 위 경량본과 홍채 선택을 적용한다.
- Unity 편집 모드에서 프리셋 유효성, 물리 설정 2종의 실제 빌더 미리보기 대기 자세 베이크와 ApplyAppearanceStep, 상의 12종씩 24건의 피팅 참조와 활성 얼굴 1개를 확인했다. 사진은 별도 미리보기 씬에서 촬영했다. 상의 전체의 시각 품질, 전체 생성·덮어쓰기, Play 전투와 천 물리, 군중 비용은 미검증이다. 사용자 미술 확인 대기.

## 얼굴 조형 검토

여성 01 [목 접합 r03](../../ArtSource/P09Silk/Face/Female01_Neck_r03/P09_Female01_Neck_r03.blend) · [왼쪽 r02, 오른쪽 r03](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Compare.png) · [아래 시점](../../ArtSource/P09Silk/Face/Female01_Neck_r03/up.png) · [재현 스크립트](../../ArtSource/P09Silk/Face/Female01_Neck_r03/join_neck.py). r02 사본에서 두상 65점과 목 16점 사이에 65점 고리를 추가했다. 갑옷에서 분리한 목을 얼굴 메시와 같은 재질로 연결하고 접합부 노멀과 턱 아래 음영을 정리했다. 저장 후 다시 열어 146점에 연결된 모서리의 양면 연결과 방향을 확인했다. 검사 영역의 접합부 교차는 없었고 접합부 밖에서 면 교차 후보 15쌍이 남았다. Head 본을 따르는 고정 자세 검토본이며 목 하단 웨이트 이식과 Unity 동작 검증은 미수행이다. 사용자 미술 확인 대기.

Unity 6 편집 모드의 별도 미리보기 씬에서 r03 고정 상반신을 촬영했다. [정면](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Front.png) · [32도](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Angle.png) · [반대 사선](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Opposite.png) · [아래](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Low.png) · [목 확대](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/Neck.png). [변환](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/prepare.py)에서 피부색과 목 음영을 구워 [촬영](../../ArtSource/P09Silk/Face/Female01_Neck_r03/Unity/capture.csx) 시 Silk Face lilToon 사본에 적용했다. 기존 UV 전용 마스크·범프와 반사·림·피부 외곽선은 제외했다. 확대 왼쪽부터 방향광 (30°,28°), (22°,-38°), 두 번째 광원에서 피부 그림자 끔. 틈은 관찰되지 않았고 턱 아래의 진한 띠는 광원에 따라 이동하고 그림자를 끄면 약해진다. 기본색에도 턱과 목의 명도 차이가 남는다. 런타임 프리팹 미적용, 플레이와 목 회전 미검증.

여성 01 [피부톤 r02](../../ArtSource/P09Silk/Face/Female01_Tone_r02/P09_Female01_Tone_r02.blend) · [왼쪽 r01, 오른쪽 r02](../../ArtSource/P09Silk/Face/Female01_Tone_r02/Compare.png) · [조정 스크립트](../../ArtSource/P09Silk/Face/Female01_Tone_r02/tone.py). r01 사본의 얼굴과 목에 공통 바탕색을 적용하고 코끝 명암과 목 위쪽 그림자를 완화했다. 같은 카메라의 정면 1000px 렌더에서 볼(458,519)과 목(458,687)의 RGB 차이는 (39,16,14)에서 (21,11,10)으로 줄었다. 정면·32도 비교와 재개방 후 피부 속성·텍스처 내장·Head 연결을 확인했다. Blender 재질 단계이며 Unity 미적용, 사용자 미술 확인 대기다.

여성 01의 [Tripo 얼굴 단독 4면도](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/sheet.png)에서 [입력 PNG 4장](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/Female01_Tripo.zip)을 분리했다. 각 600×600으로 머리카락·목·갑옷을 제외했다. 정면 front, 코가 화면 왼쪽을 향하는 left, 후면 back, 코가 화면 오른쪽을 향하는 right 순이다. 방향과 잘림 여부를 확인했다. Tripo Smart Mesh P2로 생성했다.

[조립본](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/P09_Female01_Review.blend) · [두상 GLB](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/Face.glb) · [왼쪽 기존, 오른쪽 후보](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/Compare.png) · [측면](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/side.png) · [조립 스크립트](../../ArtSource/P09Silk/Face/Female01_Tripo_r01/assemble.py). Tripo 작업 `01a29867-4ff6-7c19-8b8a-739a0d4b7e2a`. GLB를 Blender로 읽은 결과 23,518삼각형이다. P09 원본 사본의 Hair_09와 여성 갑옷 006에 맞춰 앞머리를 올리고 목을 연장했다. Head 본에 별도 두상을 연결하고 저장 후 재개방해 본과 텍스처 내장을 확인했다. 정면에서 코 음영과 얼굴·목 색차가 남는다. 고정 표정 검토본으로 표정 36종 이식, Unity 적용과 동작 검증은 미수행이다. 사용자 미술 확인 대기.

[여성 01 제작 요청용 원화 r01](../../ArtSource/P09Silk/Face/Female01_Concept_r01.png)은 기존 정면과 사선 사진을 바탕으로 갈색 긴 머리와 청록색 홍채를 유지하고 가로로 긴 눈매와 옅은 미소를 제안한다. 정면과 사선의 눈꺼풀·코끝·턱선을 함께 참고한다. 사용자 미술 확인 대기이며 3D 모델에는 적용하지 않았다.

[캐릭터 제작 화풍](../../.claude/skills/uplayground-character-production/assets/illustration.png)과 [여성 32도](evidence/p09-silk/game/index.html#media=Staff_F_32_2.jpg)를 대조했다. 눈이 세로로 크게 열려 홍채 아래 흰자가 보이고 앞머리가 윗눈꺼풀 선을 가린다. 여성 01 사본에서 앞머리를 보인 상태와 숨긴 상태를 먼저 비교한다. 눈 간격과 홍채색을 유지한 채 눈꺼풀 곡선과 홍채 노출만 바꾼 후보를 현행과 같은 조명으로 정면·32도·60도에서 비교한다. 코끝과 입술의 색은 별도 후보로 분리한다. [쌍검 캐릭터](evidence/p09-silk/game/index.html#media=DualSword_32_2.jpg)는 눈이 이미 가로로 길어 같은 조정을 일괄 적용하지 않는다.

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

[RiverBasin4km 인게임 18장](evidence/p09-silk/game/index.html) · [2차 프로파일](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_Face_ToonLook.asset) · [코끝 수정 포함 전달 ZIP](../../ArtSource/P09Silk/Archive/P09Silk-Face-Final.zip)

1차 헤어 18종을 공유하고 피부 6종과 홍채 5색을 교체한다. 원본 프리팹 및 1차 프로파일은 유지했다. [ImageGen 입력](../../ArtSource/P09Silk/Face/prompt.txt) · [합성 및 영역 검사](../../ArtSource/P09Silk/Face/face.ps1) · [추가 재질과 메타](../../Assets/04.Images/Character/P09Silk/Face/) · [촬영 코드](../../ArtSource/P09Silk/Face/game.csx)

Unity ValidateBindings 및 주 텍스처 연결 29개 통과. 합성 중 발견한 이마 띠는 비트맵 행 간격을 반영해 수정했고 피부 6장 모두 얼굴 사각형 밖 RGB가 1차와 일치했다. 다시 임포트하고 재촬영했다. 홍채는 구매본의 알파를 유지했다.

격리 Play에서 Raon 새 게임 진입 후 Terrain_4_1에 Armor06 Staff_F와 DualSword 외형 사본을 배치했다. 투구를 숨기고 남녀 기본 피부, 갈색 머리, 청록·보라 홍채를 지정했다. Humanoid_Relaxed_Idle 자세와 머리 제약을 맞추고 게임 카메라를 촬영용으로 이동했다. 1440×1080 정면·사선·상반신 각각 구매본·1차·2차를 촬영하고 카메라 복원과 사본 제거를 수행했다. 일반 플레이 시점이나 NPC 자율 행동 검증은 포함하지 않는다.

월드 진입 중 Terrain_1_4의 나무 원본과 ID 표 불일치 오류 1건이 발생했다. 촬영 구간에는 신규 오류 0건, 경고 1건이었다. 나머지 홍채 3색 실착, 표정 변화와 최종 미술은 사용자 테스트 대기.

## 1차 피부·헤어 기록

[같은 시점의 전후 비교](evidence/p09-silk/index.html) · [텍스처 부분 확대](evidence/p09-silk/index.html#media=maps.jpg)

## 적용 범위

1차본과 비교하려면 외형 → 셰이딩 → 톤 프로파일에서 [P09_Silk_ToonLook](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_ToonLook.asset)을 선택한다. 비우면 현재 기본 외형으로 돌아간다.

- 남녀 기본·밝은색·어두운색의 얼굴과 바디 6장. 4096px 원본과 최대 2048px 임포트 설정 유지. 눈 주위와 볼·입술의 색 차이를 키우고 몸에는 기존 명암에 복숭앗빛 색감을 섞었다. 바디 전체 재생성은 ImageGen에서 차단되어 얼굴 부분과 별도 피부 샘플로 나누었다.
- 공용과 10번 헤어 각 9색, 1024px. 갈색 기준으로 그린 결·광택의 차이를 원본 색에 이식했다. 메시·눈·수염·의상·노멀·셰이더는 기존 자산을 사용한다.
- [텍스처·재질과 메타](../../Assets/04.Images/Character/P09Silk/) · [ImageGen 원본과 프롬프트](../../ArtSource/P09Silk/prompt.txt) · [색상 변환](../../ArtSource/P09Silk/bake.ps1) · [로컬 전달본](../../ArtSource/P09Silk/Archive/P09Silk.zip). 아트와 데이터는 Git 제외 경로에 있어 별도 보관한다. ZIP은 구매본이 있는 같은 프로젝트용이다.

## 검사

원본 재질과 복제본의 차이가 이름 및 해당 확산색 참조뿐인지 24쌍 대조했다. Unity 편집기에서 ValidateBindings 통과, 주 텍스처 경로와 이름 24개 일치, 두 복제본에 두 번째 Apply 시 추가 교체 0건. Blender 5.2에서는 구매 FBX의 얼굴 02와 01·10 헤어를 확산색으로 비교했다.

Unity는 Armor06 Staff_F와 DualSword의 원래 착장으로 정면·38도·155도를 촬영했다. DualSword 원본의 Male_Face_02가 P09_Female_Skin을 참조한다. 원본과 기존 생성 데이터는 보존했다. 남성 피부와 투구 없는 모습의 [추가 촬영](../../ArtSource/P09Silk/preview.csx)은 다른 Play 세션으로 미수행했다. 남성 전용 피부는 Blender에서 확인했다.

**사용자 테스트 대기** — 목과 손목의 색 경계, 밝은 맵의 피부 백색 날림, 역광에서 머리 광택과 이동 중 반짝임을 확인한다. Player·Addressables 빌드는 수행하지 않았다.
