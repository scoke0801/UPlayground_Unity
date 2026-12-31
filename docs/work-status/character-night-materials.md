# 플레이어 저조도 조명 조사 부록 — 재질 경로와 연산량

## Tripo 출전 9인의 안구

2026-12-31 승인된 [출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models) 기준이다. 안구를 재생성할 때 아래 설정과 실제 출전 슬롯을 확인한다.

| 캐릭터 | 눈을 그리는 경로 |
|---|---|
| 월영·야월 | [CharacterToon](../../Assets/06.Shaders/CharacterToon.shader)의 `_PlayerResponse = 3`은 안구 채색을 그대로 출력한다. 천과 모발에만 저조도 보정을 적용한다. |
| 봄 | [Bom_Iris2K](../../Assets/08.Models/Characters/Runtime/Player/Bom/SkinK10/Bom_Iris2K.mat)에만 `_Part = 1`을 지정한다. 피부와 눈꺼풀은 별도 슬롯이다. |
| 청운 | [PlayerSkinRest](../../Assets/06.Shaders/PlayerSkinRest.hlsl)가 UV3.y로 홍채를 읽고 UV0 중심과 정점 알파로 흰자를 구분한다. |
| 단홍·설화 | lilToon 눈 재질의 `_AsUnlit = 1`, `_UseShadow = 0`, `_UseRim = 0`을 유지한다. 단홍은 출전본과 제작본에 각각 적용했다. |
| 은설·묵화 | [Porcelain Eye](../../Assets/06.Shaders/CharacterPorcelain.hlsl)와 [MukhwaEye](../../Assets/06.Shaders/MukhwaEye.shader)의 각막 반사점은 광원 방향과 색을 사용하지 않는다. |
| 금희 | [Geumhwi Skin](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Shaders/GeumhwiSkin.shader)이 좌우 안구의 전용 UV 채색과 기본색을 사용한다. |

봄·단홍·설화의 해당 재질과 금희의 전용 셰이더는 Git 추적 밖에 있다. 작업 환경을 옮길 때 모델과 함께 보존한다.

## 2026-12-27 당시의 연결

아래 조명 설정과 연산량은 안구 조명을 분리하기 전의 기록이다.

최종 대조에서 [Player Models 주소 그룹](../../Assets/AddressableAssetsData/AssetGroups/Player%20Models.asset)의 `Player/Model/{영문명}` 주소 8건과 [스폰 모델](../../Assets/03.Prefabs/Actor/Player/Models)의 메타파일이 일치했다. [ActorLineup](../../Assets/01.Scenes/Tests/Equipment/ActorLineup.unity)은 봄·청운·단홍·은설·금휘·묵화의 스폰 프리팹을 직접 참조한다. 나머지 두 명은 다음과 같다.

- 월령의 [Woryeong_Toon](../../Assets/08.Models/Characters/Production/Player/Woryeong/Woryeong_Toon.prefab)은 얼굴·몸·눈·머리·의상 재질 11개를 스폰 모델과 공유한다. 스폰 모델에만 무기 2개와 채집 도구 재질 3개가 있다.
- 설화의 [PlayerModel_Seolhwa](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Seolhwa.prefab)는 `Player/Model/Seolhwa`로 등록돼 있다. ActorLineup은 [Seolhwa_Greatsword](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_Greatsword.prefab) (`a503a4c7cfca5114989f21a6e6338391`)를 사용한다. 각 경로에서 중첩 프리팹까지 추적해 대조한 재질 GUID 15개가 모두 같다. 주소 등록 여부는 실제 출전 및 교대 검증과 별개다.

| 인물 | 스폰 프리팹 GUID | 공용 피부 수 | 안구 | 머리 | 의상·장식 |
|---|---|---:|---|---|---|
| 봄 Bom | `3ac0a87da22b3f040b824416b78255a3` | 4 | PlayerSkin 투영 채색 | Illustration | Illustration 리본, lilToon |
| 청운 Cheongun | `e9d415dbe948fdc47bafc5bd5d345e7a` | 4 | PlayerSkin RestXZ 먹선 | Silk Shadow 먹선 | lilToon |
| 단홍 Danhong | `6babb3b13af53ec44988c1082e212eea` | 8 | lilToon Outline·눈빛 | lilToon Outline | lilToon·Outline |
| 은설 Eunseol | `60eb7f53fd2946c48bcebad23031a374` | 4 | Porcelain Eye | Porcelain Hair·Fringe | lilToon |
| 금휘 Geumhwi | `14f502893b565974081b229a61f75680` | 2 | Geumhwi Skin 좌우 두 재질 | lilToon | Geumhwi Brocade 상의, lilToon |
| 묵화 Mukhwa | `dd73ccb6e339466588a4e2f3ea2fdc7f` | 3 | MukhwaEye | Silk Shadow | Silk·Organza |
| 설화 Seolhwa | `c26b352de80876e4687e4fb5415b6092` | 2 | lilToon 좌우 두 재질 | lilToon | lilToon·윤곽 |
| 월령 Woryeong | `deaf1c9bf84b50245a939131abf93d49` | 2 | CharacterToon Paint | CharacterToon Paint·Rim | CharacterToon Paint·Rim |

[피부 슬롯 목록](../../Tools/PlayerSkin/slots.json)의 29개 재질과 별도로 옷·눈·무기 등을 포함한 프리팹의 직렬화 참조를 조사했다. 모델 및 중첩 프리팹에 등장한 8인 디렉터리 안의 재질 GUID는 132개다. 비활성 부위와 상위 프리팹에서 교체되는 원본도 포함할 수 있다. 다른 경로의 .prefab, .unity, .mat, .asset에서 이 GUID가 직접 등장한 경우는 청운 B05 검수용 프리팹 하나였다. 대형 바이너리 데이터 27개는 텍스트 검색 범위 밖이다. 이 검사는 중첩되는 모델을 통한 간접 사용과 런타임 로드 결과를 보장하지 않는다.

8인 디렉터리 밖의 Assets 재질에서 CharacterToon 직접 참조는 107개였다. Illustration, Porcelain, Silk, Silk Shadow, Organza, MukhwaEye와 금휘의 두 전용 셰이더는 같은 검사에서 외부 재질 참조가 없었다. [금휘 런타임 셰이더](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Shaders)는 로컬 Git 추적 밖에 있다. Production의 예전 시안과 경로가 다르다.

## 개편 전 원인

봄의 얼굴 색이 남는 비율과 의상 색이 남는 비율이 크게 달랐다. 다음 값은 조명 입력이 모두 0인 가정에서 선형 조명 계수만 계산한 값이다. 최종 화면 휘도에는 원본 채색, 그림자·테두리·광택, 안개와 출력 변환도 반영된다.

| 봄 부위 | 원래 처리 | 입력광이 0일 때의 조명 계수 |
|---|---|---|
| 얼굴 | 부모 재질 반사광 0.29에 채널별 비율과 0.92를 곱함 | R 0.267, G 0.237, B 0.251 |
| 앞머리 | Illustration의 하한 0.12에서 흰색 쪽으로 0.61 보간 | 0.657 |
| 리본 | 같은 하한에서 0.862 보간 | 0.879 |
| 저고리·치마 | lilToon 최소광 0.74, 무조명 혼합 0.31 | 0.821 |
| 비녀 | lilToon 최소광 0.71, 무조명 혼합 0.42 | 0.832 |

- 패키지 `jp.lilxyzw.liltoon`의 `Shader/Includes/lil_common_macro.hlsl`에서 `LIL_CORRECT_LIGHTCOLOR_VS/PS`는 채널별 제한 후 광원 무채색화, 최종 흰색 보간을 한다. 머리의 최소광과 무조명 혼합은 단홍 0.66·0.145, 금휘 0.58·0.27, 설화 0.65·0.27이다. 눈은 단홍 0.76·0.27, 설화 0.65·0.49다. 이미 밝은 눈과 백발은 암부를 일괄 가산하면 피부와 더 멀어진다.
- 청운의 InkHair는 염색 부분을 최소 0.44로 제한하지만 반사 띠와 림은 직접광에 비례한다. 밤에 머리카락의 부피 단서가 먼저 약해진다. 묵화의 Sway_Hair는 정점과 기준 자세로 가닥을 구하며 이와 다른 광택 경로를 쓴다.
- 은설의 Porcelain은 눈과 머리카락의 `_Bounce`가 각각 0.66·0.56이다. 묵화의 눈은 시선과 주광을 따르는 별도 반사점이 있고 조명은 최소 0.42로 제한한다. 금휘 눈·상의의 기존 광원 색은 `0.12 + 0.8 × 주광 + 0.45 × 상향 SH`를 제한한 뒤 제한한 주광 RGB를 다시 섞어 곱하고 제곱근과 보간한다. 이들 경로의 차이가 얼굴과 눈의 시간대별 색 분리를 키울 수 있다.

## 공용 셰이더의 재질별 적용

[CharacterToon](../../Assets/06.Shaders/CharacterToon.shader)의 `_PlayerResponse` 기본값은 0이다. [월령 재질](../../Assets/08.Models/Characters/Runtime/Player/Woryeong) 중 두 프리팹에 공통인 다음 9개에서만 저조도 보정을 켰다. 무기 IB_Wolgwang·IB_Wolsik은 기본값을 유지했다.

| Inspector 선택 | 재질 |
|---|---|
| Fabric (1) | IB_Top, IB_Strap, IB_Boot, IB_Lining, IB_Bracer, IB_Pants |
| Hair (2) | IB_Hair, IB_Locks |
| Eye (3) | IB_Eye |

lilToon은 패키지 코드를 유지하고 재질 7개의 `_LightMinLimit`를 낮췄다. 아래 마지막 열은 위와 같은 무광원 가정에서 `최소광 × (1 − 무조명 혼합) + 무조명 혼합`으로 계산했다. 주광이 강할 때도 건물 그림자 등에서 광원 채널이 기존 하한보다 낮아지면 영향을 받을 수 있다.

| 재질 | 최소광 이전 → 적용 | 무조명 혼합 유지 | 조명 계수 이전 → 적용 |
|---|---:|---:|---:|
| [봄](../../Assets/08.Models/Characters/Runtime/Player/Bom/Materials) jeogori_fit, SkirtUpper, skirt | 0.74 → 0.39 | 0.31 | 0.821 → 0.579 |
| [설화](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Materials) Snow_hair | 0.65 → 0.56 | 0.27 | 0.745 → 0.679 |
| 설화 Snow_robe, Snow_sash | 0.65 → 0.48 | 0.17 | 0.710 → 0.568 |
| 설화 Snow_fur | 0.65 → 0.48 | 0.24 | 0.734 → 0.605 |

## 전용 셰이더 적용

- [공통 조명](../../Assets/06.Shaders/PlayerLowLight.hlsl)의 방향을 [Illustration](../../Assets/06.Shaders/CharacterIllustration.shader) 모발·리본과 [Porcelain](../../Assets/06.Shaders/CharacterPorcelain.shader) 모발·눈의 기존 반사 계산에 넣었다. 앞머리 가림, 모발의 정점 채색과 가닥 계산, 눈꺼풀 그늘, 각막 반사 위치를 유지한다. Porcelain의 윤곽 패스는 제외한다.
- [Silk Shadow](../../Assets/06.Shaders/CharacterSilkShadow.shader)와 [먹선 조명](../../Assets/06.Shaders/CharacterSilkInk.hlsl)은 기존 정점으로 그린 반사 띠와 가닥의 결, 다발 외곽을 이용해 추가 반사 범위를 제한한다. [Silk](../../Assets/06.Shaders/CharacterSilk.shader)는 염색된 바탕만 보정하고 은·보석의 직접 반사는 별도로 합산한다. [Organza](../../Assets/06.Shaders/CharacterOrganza.shader)는 기존 반투명도와 가시성 판정을 그대로 사용한다.
- [MukhwaEye](../../Assets/06.Shaders/MukhwaEye.shader)는 눈꺼풀 그늘을 포함한 채색에 저조도 보정을 적용한 뒤 동적 반사점을 더한다. [Geumhwi Skin](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Shaders/GeumhwiSkin.shader)은 홍채와 공막을 혼합한 위치에서 눈 전용 보정을 적용하고 [Geumhwi Brocade](../../Assets/08.Models/Characters/Runtime/Player/Geumhwi/Shaders/GeumhwiBrocade.shader)는 문양과 실밥을 포함한 직물 채색을 기준으로 광원색을 완화한다.
- 전용 셰이더에는 신규 텍스처, 패스, 키워드, 재질 필드가 없다. SH는 기존 샘플을 재사용한다. 원래 실시간 추가광 루프가 없는 전용 눈·상의·겉감에는 새 광원 루프를 넣지 않았다. 모든 소재가 점광원에 똑같이 반응하지는 않는다. 실내의 등불에서 눈과 얼굴 색을 나란히 확인한다.

## 정적 연산 비용

강한 유색광의 채널 편차 보정을 포함한 최종 소스로 재측정했다. Windows `d3dcompiler_47.dll`의 D3DCompile과 D3DDisassemble을 사용했다. 각각 첫 Forward의 HLSLINCLUDE와 HLSLPROGRAM 소스를 사용하고 Unity의 전처리 전용 pragma를 제외했다. URP·Core는 프로젝트 패키지 캐시를 읽었다. FXC가 인자 없는 매크로 선언을 읽도록 해당 선언에 비어 있는 인자 이름을 허용했다. DX11, `ps_5_0`, 호환성 플래그, SHADER_TARGET 45, 픽셀 단계이며 지원 패스는 `_MAIN_LIGHT_SHADOWS_CASCADE`, `_CLUSTER_LIGHT_LOOP`, `_SHADOWS_SOFT`, `FOG_EXP2`를 켰다.

정적 명령 슬롯은 분기 양쪽을 포함하고 런타임 반복 횟수는 반영하지 않는다. 샘플 열은 역어셈블리에서 `sample`로 시작하는 명령의 수다. 그림자와 추가광용 코드도 포함된다. 분기별 실제 픽셀당 텍스처 읽기 수와 차이가 있다. Unity 자체 컴파일 결과와 GPU 프레임 시간은 본문에서 별도 판단한다.

| 셰이더·기능 | 이전 슬롯 | 적용 슬롯 | 증가 | 샘플 이전 → 적용 |
|---|---:|---:|---:|---:|
| PlayerSkin | 2469 | 2597 | +128 | 44 → 44 |
| Illustration 모발 | 830 | 881 | +51 | 31 → 31 |
| Illustration 리본 | 640 | 691 | +51 | 30 → 30 |
| Porcelain 모발 | 1081 | 1132 | +51 | 31 → 31 |
| Porcelain 눈 | 678 | 725 | +47 | 30 → 30 |
| Silk Shadow 먹선 모발 | 551 | 607 | +56 | 31 → 31 |
| Silk Shadow 모발 | 605 | 660 | +55 | 31 → 31 |
| Silk Portrait | 1576 | 1641 | +65 | 31 → 31 |
| Organza | 193 | 231 | +38 | 0 → 0 |
| Geumhwi Skin | 448 | 492 | +44 | 3 → 3 |
| Geumhwi Brocade | 734 | 771 | +37 | 1 → 1 |
| MukhwaEye | 174 | 219 | +45 | 0 → 0 |
| CharacterToon Paint·Rim | 729 | 806 | +77 | 33 → 33 |
| CharacterToon Paint | 717 | 795 | +78 | 33 → 33 |

이 14개 조합 외에 그림자·추가광·안개 키워드를 끈 전용 셰이더 8종의 로컬 키워드 조합 18개를 같은 방식으로 컴파일했다. 모두 오류 없이 통과했다. 이 확인은 프래그먼트 단계에 한정된다. 콘솔·모바일·Player 빌드의 컴파일과 스트리핑은 수행하지 않았다.
