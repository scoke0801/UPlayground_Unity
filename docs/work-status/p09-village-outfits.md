# P09 마을 생활 의상

[비교 갤러리](../P09VillageOutfits/index.html) · [30종 재단표](../../ArtSource/P09VillageOutfits/design.psv) · [제작 폴더](../../ArtSource/P09VillageOutfits/)

## 주민 30명 대기 목선

[측면 비교 갤러리](../P09VillageOutfits/index.html) 상단의 목선 탭에서 전원을 비교한다. [보정 전](../../ArtSource/P09VillageOutfits/Revisions/Neckline/before.tsv)과 [현재](../../ArtSource/P09VillageOutfits/Revisions/Neckline/after.tsv)는 Unity 편집기에서 전용 대기 한 주기를 초당 약 20회 측정한 각 1,956개 표본이다.

- V01·03·06·07·08·12·14·15·16·19·21·22·23·25·26·27 전용 클립의 목과 머리 회전을 조정했다. 성인과 노인은 가슴과 골반도 펴고 양발의 상대 높이를 맞췄다. 아동은 기존 다리 보정을 유지했다. V09와 나머지 13명의 기존 클립 및 공용 모션은 유지했다.
- 옆에서 본 목 본과 머리 본 사이 축의 수직 대비 최대 전방 기울기는 V07·14·16에서 53.0°에서 16.6°로 줄었다. 현재 전원 최대 22.8°, 양쪽 위팔 본 중점 대비 머리의 최대 전방 거리 27.6mm 이내다. 동일 시점의 발 본 높이 변화는 최대 0.18mm다.
- [체형별 보정값](../../ArtSource/P09VillageOutfits/neck-profile.psv)을 [대기 생성기](../../ArtSource/P09VillageOutfits/idle.csx)에 적용했다. 재생성 시 [전원 측정](../../ArtSource/P09VillageOutfits/neck-check.csx), 측면 재촬영, 갤러리 갱신 순서로 확인한다. 아래 초기 재단 수치와 기존 Play 자료는 이번 보정 전 기록이다. 실제 이동·착석 전환과 천 가동 중 옷깃 간섭은 사용자 테스트 대기다.

## 18벌 재단과 노인 자세

[갤러리의 수정 전후](../P09VillageOutfits/index.html) · [의상 번호별 변경표](../../ArtSource/P09VillageOutfits/fitting.psv) · [천 재검사](../../ArtSource/P09VillageOutfits/Physics/refine-check.txt)

- V03·04·06·07·09·11~23을 수정했다. 착장별로 깃과 어깨 덮개, 여밈, 공구집, 앞치마, 무릎 덧댐과 신발 입구를 조정했다. V17·18은 치마 앞 중심을 모으고 양쪽 다리 가중치를 나눴다. V22의 허리 아래로 나온 안감은 안쪽으로 좁혔다. 의상 메시의 정점 수와 천 선택용 UV 채널은 유지했다.
- V06·21은 머리 본과 얼굴·머리카락·수염을 뒤로 83mm, 위로 42mm 옮기고 목 뿌리와 깃을 함께 맞췄다. 상체와 팔은 원래 리그를 유지한다. 두 전용 대기 클립에서 목과 머리의 상대 회전을 반대로 보정했다. V06의 0.35초 표본에서 목이 수직선과 이루는 각도는 기존 67.7°에서 23.6°로 줄었다. 전 구간 평균이 아니다.
- 근거리·원거리 FBX 각 18개를 다시 내보내고 Unity에서 메시별 본 순서와 재질 슬롯을 대조했다. 천 33팀의 선택 좌표를 갱신하고 프리팹을 다시 열어 가동점·고정점, 초기화 데이터와 연결성을 검사했다. 고정점 없는 가동 섬은 0개다. 30벌의 verify.mjs 검사 통과. Unity 대기 126장과 걷기·달리기 각 18장은 편집기 표본이다.
- 바닥 착석 첫 촬영은 프리뷰에서 얼굴과 손 일부가 표시되지 않아 인수 근거에서 제외했다. V03·21은 미리보기의 렌더러 갱신과 카메라 범위를 조정했을 때 다시 표시됐다. 게임에서 같은 현상이 발생하는지는 미확인이다. 기존 Play 기록은 이번 수정 전 자료다. 걷기·달리기·착석 시 자락 겹침, V21 어깨와 소매 경계, V17·18 안감과 트임, 최종 미술은 사용자 테스트 대기다.
- 재생성은 [기준 사본](../../ArtSource/P09VillageOutfits/Revisions/Fitting01/Tailor/)에서 [재단](../../ArtSource/P09VillageOutfits/Tailor/refine.py)과 [원거리 제작 및 촬영](../../ArtSource/P09VillageOutfits/Tailor/refine_views.py)에 대상 ID를 전달한다. Unity 편집기에서 refine-import.csx, refine-neck.csx, Physics/refine.csx, Physics/refine-check.csx 순으로 실행하고 비동기 단계마다 PASS를 확인한다. 전용 대기 생성은 idle.csx의 V06·21만 해당한다. 갤러리는 capture-portraits.csx와 refine-poses.csx 촬영 후 node gallery.mjs로 갱신한다. 신규 구매 원본이나 씬 변경은 없다.

## V09 목수 대기 비교

[대기 자세 8종 비교](../P09VillageOutfits/idle.html)에서 현재 대기, 프로젝트 클립 5개, P09 데모 정지 자세, V09 복제본 보정 시안을 확인할 수 있다. Unity 편집기에서 같은 모델을 4시점으로 촬영하고 동작 7개를 초당 10회 한 주기씩 측정했다. 보정 시안에서 머리 전방 거리 평균은 4.09→1.38cm, 양쪽 무릎 굽힘 평균은 29.52→11.92°다. 정면 전신은 초당 20장씩 450장을 추가 촬영했다. Chrome에서 정면 프레임 디코딩, 재생 중 후보 7개 전환, 8종 정면 동시 보기, 재생·정지와 모바일 전신 구도를 검사했다. P09 기본 포즈는 정지 상태로 표시한다.

V09 전용 V09_Idle.anim에 추천 보정 6개 곡선을 적용했다. 프리셋 연결과 공용 원본을 유지했다. Unity에서 다시 읽어 72표본 평균 머리 전방 1.38cm, 무릎 굽힘 11.92°를 확인했다. 대기 비교 HTML은 당시 상태를 유지한다. 이후 의상 재단에서 갤러리 사진을 갱신했고 원거리 FBX 불일치도 해소해 V09 검사가 통과했다. 실제 플레이의 발 접지·보행 전환·의상 간섭은 사용자 테스트 대기다.

## 주민 30명 외형

[얼굴 비교](../P09VillageOutfits/index.html) · [외형 배정표](../../ArtSource/P09VillageOutfits/portraits.psv)

- 기존 청록 27명·금색 3명에서 갈색 8명, 청록 7명, 녹색 6명, 보라와 금색 각 4명, 은빛 1명으로 변경했다. 갈색과 녹색은 기존 금색·청록 재질을 복제해 색을 조정했다. 은빛은 엘프 장로에게만 쓴다.
- P09 헤어 6종에서 13종으로 확대했다. 22명의 메시를 바꾸고 기존 머리 본과 두상 변형을 유지했다. 02는 머릿수건 위로 삐져나온 묶음 머리를 기존 머리로 되돌렸다. 21은 시야를 가리던 앞머리를 뒤로 넘겼다.
- Unity 편집기에서 프리셋 30개의 대기 자세를 7시점씩 촬영했다. 프로필 30개를 재조립해 헤어 메시·모발색·홍채·머리 본·LOD 2단을 확인했다. 당시 프리팹 변경은 헤어 메시·경계와 재질 참조로 한정된다. 눈과 헤어를 변경한 단계에서는 의상 FBX와 천 설정을 유지했다.
- 외형 갱신은 제작 폴더의 hair-source.csx로 구매 원본 좌표를 읽고 Blender에서 Fit/hair.py를 실행한 뒤 apply-portraits.csx → check-portraits.csx → capture-portraits.csx → node gallery.mjs 순서다. csx는 Unity 편집기에서 실행한다. 기존 프리팹에 최초 생성용 assemble.csx를 재실행하지 않는다.
- [코 아래 확대 비교](../../ArtSource/P09VillageOutfits/Revisions/NoseReview.png)에서 각 쌍은 왼쪽이 수정 전, 오른쪽이 수정 후다. 남성 얼굴 01·02·03을 쓰는 17명의 얼굴 메시를 체형별 5개로 복제하고 코 아래 선 전용 UV 섬의 삼각형 8개만 표시에서 제외했다. 원본 FBX와 표정 36개, 본 가중치는 유지했다. [보정 스크립트](../../ArtSource/P09VillageOutfits/clean-nose.csx)는 외형 조립 후 촬영 전에 실행한다. 17명 × 7시점을 Unity 편집기에서 다시 촬영하고 17명 모두 정면에서 점이 사라진 것을 대조했다. 기존 프리팹 대비 변경은 각각 얼굴 메시 참조 한 곳이다. 실제 플레이의 표정 변화와 조명별 확인은 남았다.
- 30벌의 정적 검사와 링크 검사는 통과했다. 기존 Play 입력과 프리팹 해시가 달라 30벌 모두 재촬영 대상이며 validate-play.mjs는 V01에서 실패한다. 아래 수치는 외형 변경 전 기록이다. 새 머리의 움직임 중 옷깃·후드 간섭과 최종 미술은 사용자 테스트 대기다.

## 외형 변경 전 의상 검증


**변경 전 대조**　당시 30종의 의상별 완료 회차는 각각 20개 입력 파일과 일치했다. [당시 검사표](../../ArtSource/P09VillageOutfits/Revisions/BeforePortraits/quality.psv) 기준 13,385프레임, 유효 물리 표본 25,566 / 25,566, 사진 2,328장이다. 30벌 모두 대기·보행·달리기·회전·급정지·앉기·착석·기립·대화·생활 동작·안정화를 확인했다. 지정한 [하의 표면](../../ArtSource/P09VillageOutfits/Physics/underlayer.psv)과 가동 천의 삼각형 교차는 기본 스킨과 물리 적용 후 모두 0프레임이다. 전체 신체, 옷 속에 완전히 포함된 부분, 모든 모션 조합의 무관통을 보증하지 않는다. 최종 미술은 사용자 확인 대기다.

- 02는 [적갈색 뒷판](../../ArtSource/P09VillageOutfits/Tailor/LayerCheck/V02_panel_192925.json)을 골반 위로 걷어 올렸다. 05·17은 앞치마와 안감 사이에 겹침이 남고 17은 앉을 때 비대칭으로 당긴다. 28은 허리의 잎 모양 겉장과 속천이 겹친다.
- 18·24는 무릎을 가로지르던 안감을 접었다. [18 착석](../../ArtSource/P09VillageOutfits/Play/20261213_195055_576-Visible/V18/Seated.jpg)과 [24 착석](../../ArtSource/P09VillageOutfits/Play/20261213_200319_380-Visible/V24/Seated.jpg)에서 가로 조각이 줄었다. 정면 안감 옆 1~2cm의 좁은 틈과 옆주름 겹침은 남았다. 24는 [보간 검사](../../ArtSource/P09VillageOutfits/Tailor/LayerCheck/V24_fold_motion.json) 후 무릎 아래 속단을 최대 40mm 좁히고 31mm 접어 올려 정면 트임이 조금 길어졌다.
- 위 여섯 벌의 겹천 검사는 봉제 부근과 가려진 면도 포함한다. 02는 두 쌍 모두 445/445프레임, 05는 209/391, 17은 181/392, 18은 357/361, 24는 56/250, 28은 119/439에서 각 쌍의 삼각형이 교차했다. 이 수치는 화면에 보이는 결함의 횟수와 다르다. 다른 의상까지 포함한 모든 겹천 쌍을 전수 측정한 것은 아니다.
- [최종 군중 측정](../../ArtSource/P09VillageOutfits/Play/20261213_200319_380/Crowd/summary.tsv)은 TPS 카메라를 매 프레임 960×540에 추가로 그려 가시성을 유지했다. 30명 근거리 고정 → [자동 LOD](../../ArtSource/P09VillageOutfits/Play/20261213_200319_380/Crowd/NearAuto.jpg)에서 의상 렌더러 118→38, 추정 의상 삼각형 404,388→171,968, 천 쓰기 후보 18→6, 먼 거리에서 0이었다. 각 60프레임 누락 0, 전체 중앙값 49.710→69.290ms, p95 54.492→77.480ms로 이 회차는 느려졌다. 앞선 측정과 방향이 달라 실행 시간 개선은 미확인이다. UnityStats의 씬 배치 수가 고정돼 드로콜 추정에는 사용하지 않았다.
- 18·24의 마지막 회차는 Game 뷰 가시성 중단을 피하기 위해 원래 TPS 시야를 480×270에도 렌더링했다. 카메라 제한을 끄지 않았다. 이전 회차에서 UnityEditor.SceneView.OpenActionMenu 단축키 예외가 한 번 기록됐다. 프리팹 자체의 LOD 검증과 NPC 자동 직업 배치·스케줄 검증은 별개다.
- 제작 폴더에서 `node gallery.mjs` 후 `node validate-play.mjs`로 입력과 동작을 대조한다. `node verify.mjs`에 V01부터 V30까지 전달해 시안·재질·메시·프리셋·프록시·링크를 검사했다. 세부 근거는 각 카드에 보존했다.

개별 시안 30종과 그룹 5장, 직물 원본 6장, Blender 착장과 LOD 각 30종, Unity 프리팹·BuildPreset·재조립 슬롯 각 30개를 만들었다. [최신 촬영 검사표](../../ArtSource/P09VillageOutfits/quality.psv)와 아래의 최종 대조 결과를 우선한다. 중간 회차 수치와 남은 문제는 수정 이력이다. 갤러리는 제작 폴더에서 `node gallery.mjs`로 다시 만든다. V01~V30은 재단표 데이터 행 순서다. 장소는 [지역 설계](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_REGION_CONCEPT_DESIGN.md)와 [성채](../../Assets/docs/design/world-art/open-world/RIVER_BASIN_CITADEL_PLACEMENT_DESIGN.md)를 참고한 생활 장면 제안이며 영구 배치 변경은 없다.

- [마을 체형 6종](evidence/p09-village/Unity.jpg)과 Astra가 Blender MCP에서 촬영한 [기본 남녀](../../ArtSource/P09VillageOutfits/References/)를 기준으로 한다. 표시된 체형 한 종류를 기준으로 검증하며 다른 체형과의 호환성은 미확인이다. P09Village의 기존 의상에 노출 신체가 포함되어 기준 리그에서 체형별로 복원했다.
- [개별 시안과 지시문](../../ArtSource/P09VillageOutfits/Concept/)은 같은 이름의 png와 txt로 보존한다. B 초안은 착용자 오류, 30 초안은 수염 오류. 07은 그림보다 복부가 넓은 Baker 원형을 유지한다.
- [마을 조립](../../ArtSource/P09Village/assemble.csx)의 ExternalModelPrefab과 성별 NPC MotionSet 연결을 따른다. [Atelier 물리](../../ArtSource/P09Atelier/physics.csx)는 구조 참고용이다. ToggleMagicaClothStep은 컴포넌트를 생성하지 않는다. 착장마다 고정·가동 정점, 콜라이더, 계산 메시와 실제 움직임을 다시 확인한다.

## 시안 검토

개별 30종의 앞·옆·뒤와 확대도를 검토했다. 30은 여성 엘프 수정본 30r2를 사용한다. 그룹 그림은 색 구성용이며 B·D의 순서와 키가 다르다. 갤러리의 정면 비교는 [8체형 피팅 원본](../../ArtSource/P09VillageOutfits/Fit/)의 머리 높이에 맞춰 정렬했다. [단면과 본](../../ArtSource/P09VillageOutfits/Fit/measurements.json), [합성 자세](../../ArtSource/P09VillageOutfits/Fit/pose.json)에서 109본과 목·팔·허리 접합부 최대 간격 0.00026mm를 확인했다. 의상 검사와 별개다.

01과 09는 무릎선과 조끼 길이, 02와 05는 걷은 겹치마와 등 교차끈, 07·13·16·17·27은 앞치마 길이와 옆 절개, 21·22·30은 어깨선과 뒤판으로 구별한다. 08 뒤 교차끈의 반대편 끈은 요크 안쪽에 고정한다. 23 뒤트임은 그림보다 깊게 나눈다. 25는 셔츠가 바지에 들어가므로 가동부를 접은 바짓단에서 검토한다. 28~30은 짧은 겹잎, 편측 긴 잎, 발목까지 이어진 겉섶 순이다.

## 대표 착장

[Astra 제작 원본](../../ArtSource/P09VillageOutfits/Tailor/)과 [원단](../../ArtSource/P09VillageOutfits/Fabric/)은 Git 제외 경로다. Workshop의 직조가 굵어서 Fine으로 수정했다. [재질](../../ArtSource/P09VillageOutfits/materials.csx) → [Humanoid](../../ArtSource/P09VillageOutfits/import.csx) → [최초 조립](../../ArtSource/P09VillageOutfits/assemble.csx) → [물리 적용·재검사](../../ArtSource/P09VillageOutfits/Physics/README.md) → [편집기 촬영](../../ArtSource/P09VillageOutfits/preview.csx) 순이다. 기존 에셋은 최초 조립을 반복하지 않는다. 갱신은 원본·메타·프리팹·프리셋을 백업한 뒤 동일 경로 FBX와 정점 선택을 갱신한다.

| ID | 체형 | 본체 포함 삼각형 | 스킨 메시 | 물리 대상 |
|---|---|---:|---:|---|
| V07 제빵사 | Baker | 25,923 | 10 | 앞치마, 접은 천, 매듭 |
| V08 대장장이 | Stocky | 29,242 | 8 | 분리형 가죽판 |
| V30 엘프 장로 | Elf | 32,292 | 11 | 안감, 겉섶, 소매, 베일, 허리끈 |

수정한 근거리 원본은 Blender에서 각 17개 자세의 지정 하의와 천 교차 0쌍. [07](../../ArtSource/P09VillageOutfits/Tailor/V07_overlap.json) · [08](../../ArtSource/P09VillageOutfits/Tailor/V08_overlap.json) · [30](../../ArtSource/P09VillageOutfits/Tailor/V30_overlap.json). 신체와의 접촉, 원단끼리의 겹침과 실시간 관통은 별도 확인한다. [원거리 후보](../../ArtSource/P09VillageOutfits/Distance/)는 의상만 한 렌더러에 합쳤다. 07은 13,828→4,663, 08은 16,336→4,067, 30은 19,692→9,227삼각형이다. 이 수치는 초기 후보 기준이다. 최신 거리별 수치는 갤러리와 아래 군중 표에서 확인한다.

[기존 6체형 Unity 측정](../../ArtSource/P09VillageOutfits/baseline.psv)은 27,559~31,715삼각형, 렌더러 7~8개다. 신규 3벌은 [독립 경로 프리셋과 장비 슬롯](../../Assets/10.Datas/Actor/P09VillageOutfits/)을 만들고 [외형](../../Assets/03.Prefabs/Characters/ExternalModels/P09VillageOutfits/)에서 첫 프록시 생성을 확인했다. 07 어깨 피부와 트임, 08 버클과 바지 직조, 30 등판과 겉섶을 보정했다. [장로 수정본 측면](../../ArtSource/P09VillageOutfits/Preview/V30Side.jpg)에서 실제 HumanF@Idle01 대기 자세로 손과 등판을 확인했다. 07·08은 공용 대기에서 손이 원본 허벅지에 들어가 [전용 대기 커브](../../ArtSource/P09VillageOutfits/idle.csx)를 사용했다. 나머지 동작은 원래 MotionSet을 참조한다. [정적 검사](../../ArtSource/P09VillageOutfits/verify.mjs)는 갤러리 재생성 후 제작 폴더에서 `node verify.mjs V07 V08 V30`으로 실행한다.

## 마을 Play

[첫 격리 세션 20261213_161818_537](../../ArtSource/P09VillageOutfits/Play/20261213_161818_537/)에서 RiverBasin4km 마을 우물 옆 지면에 프리셋별 임시 인스턴스를 놓았다. [촬영·측정 코드](../../ArtSource/P09VillageOutfits/play.csx)가 애니메이션을 재생한다. 플레이 입력이나 실제 NPC 일과의 검증은 아니다. 세션 종료 확인. 로딩 중 오류 1건이 집계됐다.

대기·걷기·달리기·회전·정지·바닥 착석·기립·대화·조리/수리/건네기·안정화를 촬영했다. 07은 627표본, 08은 651표본, 30은 597표본으로 9개 팀의 실행과 교체된 메시를 확인했다. 총 268장이다. 모션 전환 시 비물리 스킨 대비 정점 차이가 최대 402mm까지 커졌다. 프레임 지연과 즉시 자세 전환이 포함돼 원단의 변위로 단정하지 않는다. 대기 중에도 9개 모두 차이가 관찰됐다.

07 무릎 관통과 30 기립 시 다리 공백을 수정 중이다. 08 가죽판은 앉을 때 간섭을 확인한다. [6개 자세와 달리기 10시점의 스킨 행렬](../../ArtSource/P09VillageOutfits/Pose/)을 Unity에서 추출해 Blender에 적용한다.

[07 두 번째 촬영](../../ArtSource/P09VillageOutfits/Play/20261213_163412_747/V07/)은 앞치마를 두 폭으로 재단하고 허벅지 139mm, 무릎 120mm 반경으로 확장했다. 종아리 캡슐과 모서리 충돌을 추가하고 최대 이동량은 29mm로 줄였다. [교차 검사](../../ArtSource/P09VillageOutfits/Physics/intersections.mjs)에서 472프레임 중 156프레임에 교차가 남았다. 달리기 앞치마 9/21, 급정지 2/22, 바닥 착석 50/50. [급정지 관통](../../ArtSource/P09VillageOutfits/Play/20261213_163412_747/V07/Stop02.jpg)과 [검사 결과](../../ArtSource/P09VillageOutfits/Play/20261213_163412_747/V07/crossings.json)를 보존한다. 3차는 앞치마 길이와 안쪽 여유를 수정하고 프록시 축소와 블렌드 비율을 조정한다.

## 대표 의상 재검사와 성능

[격리 세션 20261213_164941_191](../../ArtSource/P09VillageOutfits/Play/20261213_164941_191/)에서 고정점과 천 위치의 혼합 비율을 조정한 세 벌을 재검사했다. 07은 바지와 가동부의 교차 65/480프레임, 08은 32/529, 30은 8/463이었다. 07 앞치마는 달리기 1/23, 회전 1/12, 급정지 0/26이다. 08 이동은 통과했으나 앉고 일어설 때 가죽판 간섭이 남았다. 30은 종아리와 천의 검사 외에 안감과 겉섶을 비교한다. 세션은 종료했다.

[기본 스킨 07·08](../../ArtSource/P09VillageOutfits/Play/20261213_164941_191/Raw/)은 다른 시간에 별도로 재생해 자세를 기록했고, [30](../../ArtSource/P09VillageOutfits/Play/20261213_164941_191/Paired/V30/)부터 같은 프레임의 스킨과 물리 결과를 저장한다. Blender에서 [프레임별 재단 검사](../../ArtSource/P09VillageOutfits/Tailor/raw_bvh.py)를 거친 뒤 새 프리팹으로 재촬영한다.

[12명 군중 측정](../../ArtSource/P09VillageOutfits/Play/20261213_164941_191/Crowd/summary.tsv)은 36프레임 준비 후 각 60프레임, 누락 0. Editor 3840×2160에서 근거리 고정과 원거리 고정의 중앙값은 36.675→36.375ms, p95는 41.673→42.133ms였다. 의상 렌더러 56→12, 삼각형 199,424→71,828. 14m 바깥은 36팀 모두 거리 제외, 가까운 자동 LOD는 36팀 전체가 여전히 계산되어 8.5m 설정과 비교할 예정이다. 이 수치로 Player 성능을 판정하지 않는다.

## 반영한 수정과 재검사

[의상별 진행표](../../ArtSource/P09VillageOutfits/ledger.psv)는 제작 폴더에서 `node ledger.mjs`로 갱신한다. 촬영·프록시 기록은 해당 시점의 결과이며 메시가 바뀌면 다시 검사한다. [프로필 연결](../../ArtSource/P09VillageOutfits/profile.csx)은 물리와 LOD가 적용된 프리팹을 원본으로 삼아 실제로 재조립해 본다. 07·08·30 모두 두 거리의 렌더러가 한 슬롯으로 연결됐다.

[마을 재검사](../../ArtSource/P09VillageOutfits/Play/20261213_170941_305/)에서 07은 441프레임 교차 0, [반대쪽 촬영](../../ArtSource/P09VillageOutfits/Play/20261213_170941_305-B/V07/) 385프레임 교차 0이다. 08은 3/480프레임에서 물리 적용 후에만 교차했다. 혼합 비율을 0.10으로 줄인 [런타임 시험](../../ArtSource/P09VillageOutfits/Play/20261213_170941_305-B/V08/)은 0/186. 30은 종아리와 천 교차 0/364이며 바닥 착석 시 천끼리의 간섭은 별도 항목이다. [8.5m 군중 측정](../../ArtSource/P09VillageOutfits/Play/20261213_170941_305/Crowd/summary.tsv)에서 자동 단계도 36팀이 쓰기 후보로 남아 근거리 렌더러 기준의 가시성 재검사를 준비했다.

엘프 장로의 전용 대기 V30_Idle은 HumanF@Idle01에서 목과 머리의 상하 회전 곡선만 각각 +0.56, −0.56만큼 보정했다. [수정 전](../../ArtSource/P09VillageOutfits/Revisions/Posture/V30Side.jpg) · [수정 후](../../ArtSource/P09VillageOutfits/Preview/V30Side.jpg) · [2.7초 163시점 비교](../../ArtSource/P09VillageOutfits/Pose/V30_posture.tsv). 목에서 머리로 향하는 축의 평균 전방 기울기 34.63→12.47도, 양쪽 위팔 본 중점보다 머리 본이 앞으로 나온 평균 거리 40.30→15.98mm, 머리 전방축의 고도 차이 최대 0.21도다. 시선은 눈동자가 아닌 머리 방향을 기준으로 측정했다. 공용 모션은 그대로다. [보정 후 마을 측면](../../ArtSource/P09VillageOutfits/Play/20261213_182313_906/V30/Side.jpg)에서 같은 전용 클립을 확인했다.

## 묶음별 검수

[20벌 첫 합동 Play](../../ArtSource/P09VillageOutfits/Play/20261213_180006_749/)에서 01~19·30 각각 11구간을 같은 프레임의 기본 스킨과 물리 적용본으로 기록했다. 제빵사 달리기 1/324, 대장장이 걷기 1/397, 장로 4/302에서 다리 교차. [장로 속로브와 겉섶](../../ArtSource/P09VillageOutfits/Play/20261213_180006_749/V30/layers.json)은 77/302 교차. 무릎·허벅지 재단과 물리 반영 비율을 수정 중이다. 09는 안쪽 표면 교차 0/380이지만 뒤 허리띠가 가려진다. 관찰 기록과 표면별 정량 결과는 갤러리에서 구분한다. 이 단계의 파일을 최종 검사로 사용하지 않는다.

[20명 군중](../../ArtSource/P09VillageOutfits/Play/20261213_180006_749/Crowd/20261213_091103_653/summary.tsv)은 시점 이동으로 2회 중단 후 다시 측정했다. 3840×2160 Editor, 단계별 60표본, 누락 0. 근거리 고정 → 자동 → 원거리 고정 순으로 의상 렌더러 80 → 45 → 20, 추정 삼각형 259,788 → 155,530 → 95,910, 천 쓰기 후보 39 → 19 → 0. 전체 장면 중앙값 68.872 → 60.275 → 47.249ms, p95 130.279 → 89.043 → 60.348ms. 먼 거리 자동은 41개 천 모두 거리 제외. 원거리 렌더러의 가시성에 맞춘 천 제외를 확인했으나 느린 프레임은 남는다.

09~14는 6벌의 Unity 프리셋과 프로필, 원거리 슬롯, 천 12개를 확인했다. 장화 뒤 바지 노출과 원통형 치마를 수정했고, 09 뒤 허리띠와 12 외투 끝, 13 뒤축을 추가 확인한다. 15~19도 백그라운드 Blender에서 근거리와 원거리 모델을 제작했다.

01·02·04·05·07·30은 뒤축과 허리, 무릎 부근을 다시 피팅했다. 07의 수정 후보는 기존 530자세에서 바지 교차 0, 30은 392자세에서 다리 교차 0이지만 겉섶과 안쪽 로브는 바닥 착석 전후 87자세에서 교차한다. 이 수치는 Blender 스킨 검사이며 새 물리 결과는 마을에서 별도로 검사한다. 174734_015 세션은 컴파일 대기로 종료하여 표본에서 제외했다.

[동작별 검토 도구](../../ArtSource/P09VillageOutfits/Physics/motionReview.mjs)는 프레임 누락과 지정 표면 교차, 정지 중 연속 반전 후보를 검사한다. [진행표](../../ArtSource/P09VillageOutfits/ledger.psv)의 촬영 당시 원본 대조는 근거리와 원거리 FBX, 프리팹, 프리셋, 전용 클립의 해시를 기준으로 한다. 해시 도입 전 촬영은 대조란이 비어 있다.

20~29는 Blender 원본과 거리별 FBX, Unity 프리셋·물리·재조립까지 확인했다. Blender 5.2 별도 실행과 같은 저작기로 제작했다. 어린이 3벌은 기본 클립에서 옆구리에 손이 묻히고 무릎이 과하게 굽었다. 전용 대기에서 팔과 다리 곡선을 조절하고, 몸통 높이와 발의 상대 높이를 반대로 바꾸어 발이 뜨는 문제를 줄였다. [측면 25](../../ArtSource/P09VillageOutfits/Preview/V25Side.jpg) · [26](../../ArtSource/P09VillageOutfits/Preview/V26Side.jpg) · [27](../../ArtSource/P09VillageOutfits/Preview/V27Side.jpg).

[바닥 착석 비교](../../ArtSource/P09VillageOutfits/Pose/Seat/Match/top3.tsv)는 3체형 각 48개 조합이다. 1번 앉기·기립에서 무릎이 어깨 천으로 들어가는 착장은 2번 진입·기립과 기존 대기 조합을 비교한다. 노인 기준 무릎과 팔 뼈 사이 최소 거리 13.5→117.9mm이며 손의 전환 거리와 실제 천 교차도 함께 본다.

[두 번째 묶음 Play](../../ArtSource/P09VillageOutfits/Play/20261213_182313_906/)에서 20~29와 대표 3벌을 확인했다. 30은 다리 0/347, [속로브와 겉섶](../../ArtSource/P09VillageOutfits/Play/20261213_182313_906/V30/layers.json) 2/347. 07·08은 거리 제한이, 20·23은 가시성 처리가 일부 가동 표본에 영향을 주어 재검사한다. 30종 모두 실제 마을 촬영 이력이 있다. [검사표](../../ArtSource/P09VillageOutfits/quality.psv)는 각 의상의 최신 자료를 대조한다.

10~16·19·20·23·28·29의 전용 모션셋은 [착석 설정](../../ArtSource/P09VillageOutfits/seat.csx)으로 고쳐 공용 대기를 유지하고 앉기와 기립을 2번 클립에 연결했다. 공용 프리셋과 구매 자산은 그대로다. 가시성 기준을 근거리 착장 전체로 바꾸고 짧은 천과 무릎 주변 관성, 겹천의 물리 반영 비율을 수정했다.

## 연속 동작 재검사

[같은 마을에서 재촬영](../../ArtSource/P09VillageOutfits/Play/20261213_184432_527/)한 07은 물리 1,254표본이 모두 유효했고 걷기 한 프레임에서 접힌 앞판과 바지가 교차했다. 접힌 앞판을 올리고 다시 재단한 뒤 Astra가 이전 세 회차의 기본 스킨 1,272프레임에서 바지와 두 앞판 사이 교차가 사라진 것을 확인했다. 30은 372프레임에서 하의 교차 0, 안팎 로브 교차는 착석과 기립에 하나씩 남았다. 11~16·19·23·28·29는 바닥 동작 전환을 교체한 뒤에도 무릎을 굽힐 때 스킨 자체가 겹쳐 다시 재단한다.

[이동 검사](../../ArtSource/P09VillageOutfits/Play/20261213_184432_527-T/)부터 검수 대상을 전진시킨 뒤 125도 원호의 접선 방향에서 멈춘다. 이전 회차는 회전 시작 전에 이동을 멈춘다. 같은 Play 세션의 전용 외형과 클립으로 재현하는 검사로 생활 일정을 따라가는 NPC의 자동 직업 선택과는 별개다. 회전 카메라를 플레이어 반대쪽으로 옮겼다. 촬영 당시 입력은 두 FBX와 프리팹, 프리셋, 대기 클립, 전용 모션셋 6개가 모두 있어야 대조하며 이후 회차는 재생 슬롯과 직업 동작 원본도 기록한다. 06의 어깨 천에서 비정상 좌표가 반복되어 프록시 축약을 끄고 재검사한다.

## 재단을 반영한 마을 검증

[물리 재촬영](../../ArtSource/P09VillageOutfits/Play/20261213_190201_754/)에서 07은 [보행](../../ArtSource/P09VillageOutfits/Play/20261213_190201_754/V07/Walk.jpg)·달리기·회전·정지·착석·기립 등을 합쳐 444프레임, 3팀 1,332표본 모두 가동했다. 바지 교차와 앞판끼리의 교차 모두 0이다. 판을 두 폭으로 재단하고 앞섶 끝을 올려 다리를 들었을 때 사선 트임 아래 바지가 보인다. 원래의 통 앞치마와 외곽선이 달라졌다.

11~16·19·23·28·29는 대체 착석 전환과 수선 후 지정한 하의 교차 0. 28은 두 잎장 사이의 간섭이 남았다. 10과 20은 전용 전환을 [해제](../../ArtSource/P09VillageOutfits/seat-parent.csx)했다. 20은 500프레임 교차 0이다. 01의 허벅지 옆트임은 물리 설정 변경 후 459프레임 교차 0이다. 25는 이동 경로를 수정한 뒤 471표본 모두 가동했다.

06은 기본 스킨이 유한한데도 가동 천에 비정상 좌표가 검출돼 중단했다. 축약을 해제해도 재현돼 어깨 천의 좁은 삼각형과 겹침을 수정했다. 02·04·05·10·17·18·21·22·24·26은 치마·심지 간격과 고정점을 다시 조정한다. 27은 겹침, 30은 소매와 겉섶의 지연을 줄인다. [갤러리](../P09VillageOutfits/index.html) 상단의 동작 검사표는 최신 완료 회차와 제작본 대조를 포함한다.

## 어깨 천과 엘프 장로 재검사

06에서 고정 영역만 바꾸자 [좌표 발산](../../ArtSource/P09VillageOutfits/Play/20261213_191611_826-Trial/V06/motionReview.json)이 남았다. FBX를 교체한 뒤 MagicaCloth 초기화 목록에 종전 팔 본 12가 남고 실제 스킨의 42가 빠져 있었다. [연결을 다시 생성한 진단](../../ArtSource/P09VillageOutfits/Play/20261213_191611_826-Rebind/V06/motionReview.json)은 488프레임 정상이다. 기존 가동 영역을 유지하고 [물리 저작 도구](../../ArtSource/P09VillageOutfits/Physics/physics.csx)에서 초기화 목록을 비운 다음 새 프록시와 같이 저장한다. [저장 후 검사](../../ArtSource/P09VillageOutfits/Physics/check.csx)에 실제 웨이트가 있는 본 대조를 추가했다. 30개 프리팹의 59팀 모두 해당 본 누락 없음. [06 최종 프리팹](../../ArtSource/P09VillageOutfits/Play/20261213_192925_934/V06/motionReview.json) 551프레임 최대 차이 23.187mm, [27의 작업복과 앞치마](../../ArtSource/P09VillageOutfits/Play/20261213_192925_934/V27/layers.json)는 494프레임 지정 표면 교차 0이다.

30은 [옆모습](../../ArtSource/P09VillageOutfits/Play/20261213_191611_826/V30/Side.jpg)과 [겉섶](../../ArtSource/P09VillageOutfits/Play/20261213_191611_826/V30/layers.json)을 재검사했다. 383프레임에서 5팀 1,915표본이 유효하고 지정한 하의 및 로브 안팎 교차는 없다. 넓은 소매의 기본 스킨과 물리 메시 사이 최대 차이가 이전 회차 348.482mm에서 96.226mm로 줄었다. 재생 시점과 프레임 간격이 서로 다른 회차다.

## 30명 군중과 남은 검토

[군중 측정](../../ArtSource/P09VillageOutfits/Play/20261213_192925_934/Crowd/summary.tsv)은 30명 전부 서로 다른 의상이다. RiverBasin4km에서 동일한 TPS 시야 안에 임시 배치해 단계마다 36프레임 예열 후 60프레임을 측정했다. 프레임 누락은 없다. 의상 렌더러·삼각형은 LOD에 따른 추정치이고, 시간은 Editor의 씬 전체 값이다. 02·18·24의 마지막 보완 전 측정이다.

| 단계 | 시간 중앙값 / p95 (ms) | 의상 렌더러 | 의상 삼각형 | 천 쓰기 후보 |
| --- | --- | --- | --- | --- |
| 배치 전 | 25.526 / 28.703 | 0 | 0 | 0 |
| 근거리 고정 | 46.869 / 60.460 | 118 | 403,988 | 18 |
| 원거리 고정 | 37.270 / 46.765 | 30 | 154,230 | 0 |
| [자동](../../ArtSource/P09VillageOutfits/Play/20261213_192925_934/Crowd/NearAuto.jpg) | 39.229 / 45.755 | 38 | 171,568 | 6 |
| 먼 거리 자동 | 39.426 / 46.505 | 30 | 154,230 | 0 |

원거리 59팀은 모두 거리 제한이 걸렸으나 팀 자체는 유지된다. 천 단독 실행 비용과 실제 기기 성능은 측정하지 않았다. 로딩 중 별도 오류 한 건은 Terrain_1_4의 나무 원본과 ID 표 불일치다. 월드 데이터는 변경하지 않았다.

## 제작과 검증 순서

전체 시안 대조 후 07·08·30부터 피팅한다. 대표작 검증 후 01~06, 09~14, 15~19, 20~24, 25~29 순서다. 모델과 프리팹, 프리셋은 각각 Equipment, ExternalModels, Actor 아래 P09VillageOutfits로 분리한다.

01~08·30 프리셋과 재조립 슬롯 연결, 03·05·06 조끼와 허리 매듭, 어깨 천의 간격을 줄여 다시 임포트했다. 02·04·05도 공용 대기에서 목이 숙여져 전용 클립으로 보정했다. 초기 피팅과 대표 착장은 Blender MCP에서 진행했다. 접속이 끊긴 뒤 05 수정, 일부 원거리 모델, 09 이후 후속 제작과 재단 수정은 같은 제작 스크립트를 격리된 백그라운드 Blender에서 실행했다. ArtSource와 전용 Assets 경로는 Git 제외 대상이다. 갤러리에는 상대경로를 사용하므로 원본 폴더를 함께 보관한다. Player·Addressables 빌드는 실행하지 않는다. 최종 미술은 사용자 확인 대기.
