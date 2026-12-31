# 금희(Geumhwi) · 중앙마을 출신 검방패 검사

## 현재 상태

2026-12-30 · 73차 얼굴 조형 승인 · 74차 피부톤과 75차 얼굴 음영 Unity 반영 · 사용자 테스트 대기

[동일 조명 전후](../../ArtSource/Geumhwi/04_review/Face360/Surface75.png) · [강 유역 사선](../../ArtSource/Geumhwi/04_review/Face360/FieldAngle75.png) · [강 유역 정면](../../ArtSource/Geumhwi/04_review/Face360/Field75.png) · [라온·원화·전후 24방향](../../ArtSource/Geumhwi/04_review/Face360/Geumhwi75_hair.html) · [편집본](../../ArtSource/Geumhwi/10_player/Face360/Surface75/Geumhwi_Face75.blend)

금희 얼굴 메시의 조명 기준 좌표를 현재 조형에 맞춰 눈 밑과 입 옆에 각지게 나타나던 그늘을 줄였다. 콧등의 법선과 접선을 조정해 외곽선이 점처럼 찍히는 현상을 줄이고 입술 안쪽의 틈을 좁혔다. 눈매, 볼·턱 윤곽, 피부 재질과 공용 셰이더는 유지했다. 입 주변에 추가된 면 교차나 뒤집힘은 없다. 강 유역 격리 플레이에서 금희로 교대해 정면과 좌우 29°·35°를 확인했다. 플레이 시작 응답은 시간 초과됐으나 같은 세션에 재연결했고 새 오류 없이 종료했다. 고배율에서 입꼬리에 작은 밝은 점이 남을 수 있다.

### 74차 피부톤

[피부색 비교](../../ArtSource/Geumhwi/04_review/Face360/Tone74.png) · [정면](../../ArtSource/Geumhwi/04_review/Face360/Front74.png) · [강 유역 정면](../../ArtSource/Geumhwi/04_review/Face360/Field74.png) · [강 유역 사선](../../ArtSource/Geumhwi/04_review/Face360/FieldAngle74.png)

얼굴과 목이 이어지도록 [금희 피부 재질](../../Assets/10.Datas/Player/Skin/Skin_Geumhwi.mat)의 기본색만 `#FAE1E2`에서 `#FBD4D1`로 조정했다. 이 재질을 공유하는 몸과 손에도 적용된다. 조형과 텍스처, 공용 셰이더, 밝기와 암부 보정은 유지했다. 같은 정면 조명에서 양볼 평균 sRGB가 239·217·218에서 239·204·201이 됐다. 원화의 대응 부위는 238·203·200이다. 강 유역에서 처음에는 ActorDatabase 로딩 시간이 초과됐고 재시도 후 금희로 교대해 정면과 좌우 35°를 확인했다. 재시도 중 새 오류는 없었다.

### 승인한 얼굴 조형

[승인 편집본](../../ArtSource/Geumhwi/10_player/Face360/Correction73/Geumhwi_Face73.blend) · [원화와 전후 비교](../../ArtSource/Geumhwi/04_review/Face360/Compare73.jpg) · [정면](../../ArtSource/Geumhwi/04_review/Face360/Front73.png) · [강 유역](../../ArtSource/Geumhwi/04_review/Face360/Field73.png) · [편집과 재생성](../../ArtSource/Geumhwi/10_player/Face360/README.md)

볼·턱선을 다듬고 Tripo 윗속눈썹을 적용했다. 안구와 눈꺼풀을 약 2.44mm 뒤로 옮긴 뒤 윗눈선 중앙과 윗속눈썹을 최대 1.42mm 올렸다. 눈 감기 195개 자세에서 면 반전과 추가 퇴화가 없었다. 강 유역에서 교대 후 정면과 좌우 35°를 확인했다.

승인 후 중간 편집본과 검수 보고서를 정리했다. 보관한 소스로 69~73차 얼굴과 안구의 정점, 면, UV, 표정과 내장 이미지가 재현되는지 확인했다.

### 출전 의상과 기본 모델

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Geumhwi.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 복원 체형을 유지한 채 출전본의 저고리와 치마를 보정했다. 검방패 동작을 포함한 46표본에서 교차 합계가 31,646 → 7,483쌍으로 줄었다.

[정규 플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Geumhwi.prefab) · [동료 등록](party-seven.md) · [캐릭터 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Geumhwi.asset) · [편집과 재생성](../../ArtSource/Geumhwi/10_player/README.md)

[원화와 전신 비교](../../ArtSource/Geumhwi/04_review/Tailoring/comparison.png) · [얼굴과 T 자세](../../ArtSource/Geumhwi/04_review/Tailoring/shoulders.png) · [각도별 전후 비교와 필드](../../ArtSource/Geumhwi/04_review/Tailoring/index.html)

2026-12-27 기준으로 ID 16의 캐릭터는 **금희**다. 에셋과 코드 식별자는 `Geumhwi`, 주소는 `Player/Model/Geumhwi`다. 기존 검방패 설정, 묘령 공용 모션과 능력 데이터를 유지했다. 파티와 개인 퀘스트 3개의 표시명을 수정하고 [얼굴](../../Assets/04.Images/UI/Portrait/Player_Geumhwi_SmallIcon.png)과 [전신](../../Assets/04.Images/UI/Portrait/Player_Geumhwi_Full.png)을 원화에 맞춰 교체했다.

| 구분 | 기준 파일 | 연결 |
|---|---|---|
| HD 외형 | [착장 편집 원본](../../ArtSource/Geumhwi/09_wardrobe/Geumhwi_HairHD.blend) · [정지 프리팹](../../Assets/08.Models/Characters/Production/Player/Geumhwi/Toon/Geumhwi_HairHD.prefab) | 헤어·원단·자수와 원화 인상 비교 |
| 플레이용 스킨 | [Blender](../../ArtSource/Geumhwi/10_player/Geumhwi.blend) · [FBX](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Model/Geumhwi.fbx) | 공용 Astera 몸체와 모션 리그, Humanoid 52개 매핑 |
| 런타임 외형 | [Geumhwi](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Model/PlayerModel_Geumhwi.prefab) | GUID `3775c63528b00c3409ed67f7dded182b` |
| 출전용 Variant | [PlayerModel_Geumhwi](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Geumhwi.prefab) | GUID `14f502893b565974081b229a61f75680` |

두 프리팹의 기존 GUID와 루트 GameObject·Transform 파일 ID를 유지했다. 초기 변환 시 전용 재질 12개, 이미지 13개, 피부·저고리 셰이더 2개를 사용했다. 현재 얼굴과 몸체는 공용 PlayerSkin의 금희 전용 재질을 사용한다. HD 외형 폴더와 독립적으로 연결된다. 구형 KingfisherGuard 메시·재질, R15·R16, Tripo 비교본, 임시 프리팹과 구형 프리팹 보관본은 제거했다.

### 금희 기본 체형 복원 · 2026-12-28

[최종 정면](../../ArtSource/Geumhwi/04_review/OriginFit/slimfront.png) · [팔 내림](../../ArtSource/Geumhwi/04_review/OriginFit/slimdown.png) · [검사와 재생성](../../ArtSource/Geumhwi/10_player/README.md)

온전한 몸체에 이전 금희의 체형을 적용하고 착탈 시 동일하게 유지한다. Unity 정면 6개 높이에서 이전 착장의 폭과 일치했다. 최종본의 격리 Play는 20261228_132419_094에서 금희 교대 전 RiverBasin4km 로딩 시간 초과로 중단했다. Ring의 CanvasRenderer 누락도 기록됐다. 아래 방어 화면은 공용 체형 시험본이다. 최종 착장 외형과 동작은 사용자 테스트 대기.

### 공용 체형 시험본 기록 · 2026-12-28

[Unity 이전](../../ArtSource/Geumhwi/04_review/OriginFit/oldfront.png) · [현재](../../ArtSource/Geumhwi/04_review/OriginFit/afterfront.png) · [실제 방어](../../ArtSource/Geumhwi/04_review/OriginFit/guard.png) · [착탈 검사와 재생성](../../ArtSource/Geumhwi/10_player/README.md)

공용 몸체를 T 자세로 복원하고 의상에 맞춘 체형 축소와 가중치 전사를 제거했다. 옷을 원형 몸체에 맞춰 허리와 다리 폭이 이전보다 넓어졌다. 아래 체형 수치와 동작 전수 검사는 이전 버전의 기록이다. 격리 Play 20261228_124742_501에서 금희 해금 후 교대해 이동, 공격 입력, 방어 상태와 천 물리 활성 상태를 확인했다. 새 오류 없이 종료했다. 사용자 테스트 대기 항목은 깃과 소매의 실루엣, 깊은 회피 시 치맛단이다.

### 금희의 체형과 한복 · 2026-12-27

원화와 같은 높이로 맞춰 보니 저고리 어깨가 목 옆에서 솟고, 허리띠 아래로 치마가 바로 부풀었다. [플레이용 사본](../../ArtSource/Geumhwi/02_blender/player_silhouette.py)에서 몸체와 소매를 함께 다듬고, 허리띠는 세로로 넓혀 저고리와 주름치마를 겹쳤다. 종아리와 꽃신도 맞췄다. 동전무늬의 간격을 다시 잡고 매화 자수 덧자락을 보존했다. 원본 HD 착장, 머리와 얼굴, 손의 위치와 가중치, 키와 공용 리그는 유지했다.

| 기준 | 수정 전 | 수정 후 |
|---|---:|---:|
| 팔을 73° 내린 자세에서 바닥 위 1,400mm의 저고리 폭 | 396.5mm | 307.0mm |
| 허리띠 원단의 가로폭 | 264.4mm | 199.1mm |
| 치마 최대 폭 | 509.8mm | 421.9mm |
| 바닥 위 391mm의 종아리 한쪽 폭 | 101.4mm | 88.1mm |

위 값은 프리팹 축척 적용 전 키 1,755mm를 기준으로 쟀다. Unity에서 같은 카메라와 조명으로 비교했다. 두 모델의 검방패 공용 클립 12개를 초당 30회씩 뽑은 550자세와 기준 2자세의 본 변환이 일치했다. 천 물리를 끄고 각 자세를 8방향에서 검사했다. 노리개 술 끝과 치마 앞주름 또는 사선 자락의 삼각형이 교차한 자세는 71개에서 34개로 줄었다. 이는 화면에 보인 횟수와 다르다.

격리 필드 `20261227_012109_569`에서 이동과 전투를 확인하고 어깨 안쪽과 허리 뒤, 노리개를 보정했다. 최종본은 `20261227_015254_286`에서 금희로 교대해 이동·점프·착지·방어·연속 공격 후 지상 대기로 복귀했다. 입력 `015441_895`에서 오류와 경고는 0건이었다. 관찰한 1,383프레임에서 착장 메시 14개와 천 물리 3개가 유효했고, 방어 181프레임과 공격 46프레임에서 검과 방패가 표시됐다. 세션을 종료하고 Boot 편집 상태를 확인했다.

맵 로딩을 포함한 로그에 들꽃의 중복 LOD 등록 경고가 있었고, 준비 후에는 비활성 VideoPlayer와 금희 무게 프로필 기본 배율 사용 경고가 각각 1건 있었다. 금희 얼굴 밉맵은 통과했다. 전체 검사에서는 기존 경로 `Cheongun/face.png`, `Woryeong/head0.png`, `Yeohwa/Base/MO_16_0.png`의 이미지를 찾지 못했다.

**사용자 테스트 대기** — 원화와 비교한 실루엣, 실제 전투 거리의 동작. 몸을 크게 접으면 노리개와 앞자락, 뒤 치맛단과 종아리가 일부 겹칠 수 있다.

### 메시와 장비

| 표시 부위 | 삼각형 |
|---|---:|
| Astera 기반 금희 몸체 | 39,712 |
| 얼굴과 좌우 눈 | 24,652 + 1,370 × 2 |
| 헤어 | 39,000 |
| 저고리와 치마 | 21,100 + 8,750 |
| 허리띠·장식·리본·귀걸이 | 4,300 + 5,202 + 2,341 + 281 × 2 |
| 꽃신 | 3,350 × 2 |
| **기본 착장 14개 메시** | **155,059** |
| 검과 방패 | 746 + 908 |
| **무기 표시 시 합계** | **156,713** |

- 몸체를 새로 만들지 않았다. 목 경계 46점은 얼굴과 동일한 위치·가중치를 쓴다. `GH_Face`, `GH_Eye_L`, `GH_Eye_R`를 분리하고 [Face.png](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Textures/Face.png)의 밉을 1단계로 유지했다. UV에 변형 전 좌표를 기록해 스키닝 이후에도 얼굴 음영과 저고리 자수의 기준을 유지한다. 거리별 LOD는 없다.
- 저장한 Variant를 다시 열어 부모 연결, 누락 참조, 조인트, 재질, 물리 3개와 캡슐 4개, 무기 소켓 2개를 검사했다. 검과 방패는 `Sword_005`와 `Shield_005`다. 판정 그룹은 `MainWeapon`, `SubWeapon`, 좌우 손과 발 등 6개다.

### 체형 보정 전 검증 기록

[당시 얼굴과 전신](../../ArtSource/Geumhwi/04_review/Geumhwi_Player_Preview.png) · [필드 동작](../../ArtSource/Geumhwi/04_review/Geumhwi_Player_Actions.png) · [당시 HUD](../../ArtSource/Geumhwi/04_review/Geumhwi_Player_Field.png)

- 대기·걷기·달리기·방어·일반 공격·강공격·스킬·회피의 공용 모션에서 163개 자세를 뽑아 기준 자세와 합쳐 164개를 비교했다. 이 비교에서는 천 물리를 껐다. 렌더링 전 치마의 정점과 삼각형 중심이 몸체 안으로 4mm 넘게 들어가는 표본을 집계했다. 앞주름과 뒤주름을 분리해 가중치를 바꾼 뒤 앞쪽 7,380개가 396개, 뒤쪽 1,936개가 1,298개로 줄었다. 이 수치는 같은 지점을 여러 자세에서 집계한 값이다. 실제 플레이에서 보이는 프레임 수와는 구별한다.

#### 당시 필드 검증

격리 세션 `20261227_000419_464`에서 묵화로 시작했다. RiverBasin4km에서 금희를 임시 해금한 뒤 게임패드의 두 번째 슬롯으로 교대했다. 실제 저장에 반영하지 않았으며 일반 영입 경로는 검사하지 않았다.

- 이동·방어·베기 입력 `000610_699`와 표적 공방 `000648_130`이 완료됐다. 1,253프레임을 기록했다. 방어 147프레임과 공격 108프레임에서 검과 방패가 모두 표시됐다. 손 본 기준 소켓의 설정 위치와 관측 위치 차이는 방패 최대 약 0.3mm, 검 최대 약 0.4mm였다. 이 수치는 손가락과 손잡이 표면 사이의 거리 측정에는 쓰지 않는다.
- 훈련용 표적의 체력이 3,088프레임과 3,139프레임의 `MainWeapon` 구간에 917.1097 → 876.5508 → 819.3568로 감소했다. 공격 후 방어와 지상 대기로 복귀했다. 포니테일·옷자락·매듭의 MagicaCloth 3개가 전투 전후 모두 유효했다.
- 해당 구간 오류 0건. 비활성 VideoPlayer와 무게 프로필 기본 배율 사용 경고가 각각 1건이었다. `Dodge`에 게임패드 바인딩이 없어 추가 회피 입력은 실행되지 않았다. 회피 자세는 Unity의 공용 클립 프리뷰에서 확인했다. Play 종료와 Boot 편집 상태를 확인했다.
- **사용자 테스트 대기** — 미술 품질과 조작감. 무릎을 최대한 접는 달리기·구르기에서 뒤 치맛단과 종아리가 닿거나 겹치며 상체를 깊이 숙이면 고름 끝이 저고리 안쪽으로 들어가는 구간이 남는다.

## 이전 모델의 검사 기록

아래는 교체 전 금휘(r16)의 기록이다. 현재 금희의 몸체와 파지·접지 수치에는 적용하지 않는다. 구형 모델을 지정하던 제작 경로와 다음 작업 지시는 폐기했다.

## Tripo 리깅 비교

[제작 스킬의 몸체 리그 재사용과 의상 스키닝](../../.claude/skills/uplayground-character-production/references/production.md#기본-몸체-리그-재사용과-의상-스키닝) 및 [Tripo 리깅과 필드 검수](../../.claude/skills/uplayground-character-production/references/review.md#tripo-리깅과-필드-검수)에 반영했다. Unity 플레이용 프리팹의 기본 자세에서 왼쪽 상완 본부터 아래팔 본을 거쳐 손 본까지의 거리 합은 금휘 44.4, 단홍 45.5, 월영 41.2, 여화 42.6, 봄 48.3, 은설 50.0, 묵화 39.0cm였다. 체형에 따라 소매 길이와 바인딩을 다시 확인한다. 이번 대조는 본 위치를 측정한 것으로 7명의 의상 교환 실험은 미수행이다.

r16 FreeBody(31,800삼각형)의 Tripo Unity 이족 리깅 작업 `01a2a2ba-d188-7c30-afea-a1bb85d1ebb4`에서 받은 67본을 사용했다. 원점 이동 후 최근접 정점 거리 최대 0.119mm로 가중치를 전사했다. r16의 장비 쥔 손 형태, 원래 재질·의상 가중치와 소켓·보조 본 18개를 재사용했다.

Unity 프리뷰에서 A는 기존 r16, B는 Tripo 몸체, C는 같은 Tripo 몸체에서 반대 다리 가중치가 있던 정점 74개를 바로잡고 손 정점 2,667개를 장비 파지 자세로 고정했다. 세 버전 모두 착의 렌더러 24개만 표시하고 추가 피부 레이어와 물리를 제외했다. Avatar 3개 유효, 각각 52본 매핑, 메시·재질·본 누락 0건. humanScale은 A 0.9458, B·C 0.9580이다. 같은 시점 400장씩 촬영하고 확대 재생을 붙인 1920×920, 30fps 영상의 590프레임을 디코딩해 세 칸의 빈 화면 0건을 확인했다.

B는 종아리가 반대 다리 쪽으로 늘어나며 방어 시 오른손이 손잡이에서 벌어졌다. C에서는 두 증상이 해소됐지만 손가락 독립 동작이 제한됐다.

### 필드 비교

격리 세션 `20261223_225252_500`에서 아린으로 시작해 금휘를 임시 등록했다. C는 정식 플레이용 모델의 런타임 사본에 보정본 Avatar·본·메시를 연결했다. 검방패를 든 두 실행의 동작 시작을 맞췄다. 출발 위치와 카메라 거리는 다르다. A 273장, C 270장의 이동 시작부터 전투 대기 종료까지 발 IK와 물리 3개가 활성 상태였다. 원본 평균 13.6·13.5fps, 편집본 30fps 726장으로 마지막 두 구간은 절반 속도다.

급회전과 방어 복귀에서 종아리 늘어짐은 재현되지 않았다. 옷자락과 머리카락이 방향 전환을 따라온다. 매 프레임 양쪽 신발 최저점 아래로 쏜 광선에서 더 낮은 쪽의 지면 차이를 집계했다. 밑창이 지면 아래에 들어간 깊이의 중앙값은 A/C 순으로 걷기 9.6/22.3mm, 방어 4.8/25.2mm, 공격 10.1/31.1mm다. 발끝 측정에서 전진 첫 걸음의 오른발 지지 추정 3프레임 수평 변위는 14.8/18.8cm다. 이후 C의 표본은 0.6~3.5cm로 진입 구간 확인이 필요하다. 저프레임 촬영과 모션 위상 추정 때문에 정확한 미끄러짐 거리로 확정하지 않는다.

당시 두 실행에서 각각 두 번의 공격이 `MainWeapon` 누락으로 중단됐다. 묘령을 사용한 검사용 프리팹에는 판정 상자가 있었으나 당시 출전용 모델에는 없었다. 새 모델의 판정과 피해 검증은 [필드 검증](#필드-검증)에 기록했다.

## 얼굴의 가는 선 검증

[Unity 프리뷰 6조건 비교](evidence/face-seams/geumhwi.png)에서 r16 `Body`의 얼굴 부분만 직교 정면 160×160으로 렌더링했다. 헤어를 제외하고 2배로 확대해 표시했다. `Fabric01.mat`이 읽는 R15 `Fabric01.png`는 2048×2048, DXT1, 밉 12단계다. 압축된 최상위 레벨만 복사해 밉맵을 없애자 코와 볼을 가로지르는 선이 사라졌다. 압축을 풀고 밉맵을 만들면 다시 나타났다. 외곽선을 끈 결과는 원본과 PNG 해시가 같았다. 검은 여백을 인접 색으로 채워도 일부 선이 남았다.

[단홍의 같은 조건 비교](evidence/face-seams/danhong.png)에서도 `RL_head0`의 밉맵을 끄면 코와 턱을 따라 보이던 선이 사라졌다.

신규 제작·복원·재임포트 절차에 [얼굴 UV 경계 검사](../../.claude/skills/uplayground-character-production/references/review.md#얼굴-uv-경계-검사)를 연결했다. [정적 검사기](../../.claude/skills/uplayground-character-production/scripts/check_face_mips.py)로 당시 8명의 설정을 확인했다. 임시 파일로 이미지·메타·설정 누락, 밉맵 켜짐, 정상 설정의 5가지 판정도 확인했다. 프리팹 연결 여부와 화면 품질은 Unity에서 따로 확인한다.

축소 단계에서 UV 조각 경계에 주변 색이 섞이는 현상과 일치한다. [제작 캐릭터 8명 적용 전후](evidence/face-seams/party.png)에서 각 인물의 왼쪽은 기존 설정, 오른쪽은 실제 재임포트 결과다. 아래는 2배 확대다. 플레이용 프리팹의 얼굴 메시와 재질을 분리해 같은 구도로 촬영했다. 금휘·청운·은설 등에서 코와 볼을 가로지르던 선이 사라졌다. 봄과 묵화는 차이가 작다.

현재 금희의 얼굴 원본은 [런타임 Face.png](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Textures/Face.png)다. 얼굴을 다시 가져올 때는 [얼굴 UV 경계 검사](../../.claude/skills/uplayground-character-production/references/review.md#얼굴-uv-경계-검사)를 따른다.

### 이전 변형 검사 수치

r14에서는 표시 메시를 76,766삼각형으로 줄였다. r15와 r16의 공용 모션 비교에서는 같은 242프레임을 사용했다. 검방패 공용 모션을 다시 검토할 때 참고할 교차 지점은 다음과 같다.

- r15의 F120 머리와 의상 2,327쌍, F160 검날과 몸체 432쌍, F196 검날과 방패 27쌍은 각각 0쌍까지 줄었다. F193은 당시 공격 판정 구간(0.4216763~0.5058083초) 안에서 검 끝 속도가 최대인 표본이었다.
- r16에서는 부츠와 뒤 옷자락의 교차가 좌우 60·55쌍에서 모두 0쌍으로 줄었다. 몸체와 의상은 평균 370쌍에서 209쌍, 최대 770쌍에서 619쌍이 됐다. F195 공격 회수 시 소매와 치맛단의 교차가 남았다. 내부 면과 경계를 포함한 값이다.
