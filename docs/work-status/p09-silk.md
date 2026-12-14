# P09 Builder 피부와 머리카락

## 현재 기본 외형

P09 Builder의 미리보기와 생성은 [Silk Face](../../Assets/10.Datas/Actor/P09Silk/P09_Silk_Face_ToonLook.asset)를 기본으로 쓴다. 전용 프로파일과 교체 얼굴을 먼저 적용하고 남은 P09 공용 재질을 개선본으로 바꾼다. 외부 모델도 P09 공용 재질만 교체한다.

여성 01 얼굴 조형 시제품은 폐기했다. 제작툴과 기존 프리팹은 원래 얼굴 메시와 Silk Face 재질을 유지한다.

## 얼굴 조형 검토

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
