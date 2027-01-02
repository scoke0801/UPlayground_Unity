# 야월 · 의상 리깅과 편집용 프리팹

## 현재 상태

2027-01-01 [귀 옆 잔머리와 물리 개선](../../ArtSource/Danya/YawolHairMotion/README.md) · [플레이 비교](../../ArtSource/Danya/YawolHairMotion/Yawol.mp4) · **사용자 테스트 대기**

출전 프리팹의 Yawol_HairRetopo에 [전용 메시](../../Assets/08.Models/Characters/Runtime/Player/Yawol/Yawol_Drape.asset)를 연결했다. 쪽머리와 비녀는 유지하고 귀 옆 1,055개 정점에 Yawol_Loose 체인 6본을 적용했다. 기존 편집본을 재조립할 때는 위 기록의 apply.csx를 함께 확인한다.

2026-12-31 목과 어깨 피부색 · [수정 전](evidence/yawol/skin-before.png) · [수정 후](evidence/yawol/skin-after.png) · **사용자 테스트 대기**

- 출전용과 편집용이 공유하는 [YW_Body.mat](../../Assets/08.Models/Characters/Runtime/Player/Yawol/Materials/YW_Body.mat)의 `_SourceTone`을 목 연결부의 정점색에서 쇄골과 어깨 텍스처의 중간색으로 바꿨다. [재조립 스크립트](../../ArtSource/Danya/Yawol/06_unity/assemble.csx)에도 같은 sRGB 값 `Color32(248, 229, 212, 255)`를 적용했다. 두 파일 모두 Git 추적 밖에 있다. 얼굴 재질과 공용 셰이더, 메시, 텍스처는 유지했다.
- 강 유역 격리 플레이에서 야월을 해금해 교대하고 5.5m 이동한 뒤 대기 한 프레임에서 몸 재질의 기준색만 바꿔 촬영했다. 화면 왼쪽 어깨의 RGB 중앙값은 (213, 192, 192)에서 (219, 180, 175)로 바뀌었다. 목은 (234, 195, 189)로 같았다. 두 표본은 864×576 화면의 좌상단 기준 (185, 346), (382, 273) 주변 11×11픽셀이다.
- 얼굴과 거리장 밉맵은 각각 1단계였다. 근접 카메라 EditMode 검사는 10개 중 9개 통과했고 은설의 `arrowhead`에서 1개 실패했다. 야월만 같은 방식으로 검사해 렌더러 14개 모두 숨김과 복원을 확인했다. 플레이 오류 0건, 양손도끼의 Weapon 루트 경고 4건과 그래픽 링 버퍼 경고 1건이 있었다.

2026-12-29 [양쪽 흰 깃 수정과 나머지 8명 검수](../reviews/TripoShoulderFit.html) · [상의 재생성](../../ArtSource/BodyLayers/ShoulderPass/README.md) · **사용자 테스트 대기**

- 출전 상의와 Cloth_Sleeves가 같은 `CollarFit_Yawol_Top.asset`을 쓴다. 기존 상의에서 어깨의 깃과 몸판 간격, 깃의 노멀과 UV만 조정했다. 재질은 최신 출전본의 `Dress_YW_Top_13_0`을 유지했다.
- 맨손 대기 0.80초에서 어깨의 깃과 몸판·소매 교차가 1,279쌍에서 0쌍으로 줄었다. 46시점의 교차 합계는 64,207쌍에서 1,356쌍으로 줄었다. 강공격에 1,107쌍이 남고, 아주 가까이에서는 접힌 깃의 옅은 색 경계가 보인다.
- 강 유역 격리 플레이에서 캐릭터 DB의 60초 로드 제한으로 첫 부팅이 중단됐다. 재시도 후 해금·교대·4.7m 이동을 마치고 대기 중 수정 상의와 천 물리 3개를 확인했다. 해당 구간 오류 0건, 오른손 양손도끼의 Weapon 루트 탐색 경고 4건. 아래 기록은 어깨와 재질을 갱신하기 전의 결과다.

2026-12-29 [의상 수정 전후](../reviews/TripoOutfitTexture.html#fit1) · [원단과 재생성 순서](../../ArtSource/BodyLayers/OutfitFinish/README.md) · **사용자 테스트 대기**

- 출전 상의와 소매의 회색 반점을 줄이고 상의·치마에 잎무늬 비단을 입혔다. 치마 뒷단은 겉감 158개 정점을 최대 2.41mm 옮겨 비치던 안감을 가렸다. 렌더러와 Cloth_Hem 모두 `Dusk_Yawol_Skirt.asset`을 쓴다.
- 강 유역 격리 플레이에서 해금 후 교대·이동하고 대기 중 텍스처 2장과 천 물리 3개가 유효함을 확인했다. 흰 깃 아래의 작은 점, 소맷단과 치마 앞쪽의 가는 선은 일부 남는다. 양손도끼의 무기 루트 탐색 경고 6건은 별도 확인이 필요하다.

2026-12-28 [소매 전후](../../ArtSource/BodyLayers/PlayerSpring/Sleeve.jpg) · [출전 물리와 재조립 순서](../../ArtSource/BodyLayers/PlayerSpring/README.md) · [수정 전 필드 화면](../../ArtSource/BodyLayers/PlayerSpring/Yawol.jpg). 달릴 때 소매가 팔 밖으로 뻗는 현상을 줄이기 위해 상의 사본에 위팔·아래팔 가중치를 나눠 주고 늘어지는 안팎 두 겹과 천 고정 영역을 조정했다. 같은 이동 26개 자세에서 손목과 소매 끝 거리의 중앙값은 기존 스키닝 58.37cm, 보정 후 실제 천 36.07cm였다. 격리 Play에서 이동·공격·대시·모으기·대기 63개 시점에 MeshCloth 2개와 BoneSpring 1개가 모두 유효했다. 사용자 테스트 대기.

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Yawol.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 상의·치마·안감을 보정했다. [흰 깃](../../ArtSource/BodyLayers/CombatFit/YawolCollar.jpg) 26점의 기준 자세 평균 간격은 1차 5.65 → 현재 6.02mm다. 사선에서 짙은 경계가 일부 남는다.

야월(ID 23)을 [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Yawol.prefab)와 [캐릭터 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Yawol.asset)로 등록했다. 양손도끼는 대검 전투 설정과 모션을 공유한다. 성장과 스킬 노드는 야월 전용이다. [Tripo 원화](../../ArtSource/Danya/00_reference/Yawol/Yawol.png)를 기준으로 [전신](../../Assets/04.Images/UI/Portrait/Player_Yawol_Full.png), [얼굴](../../Assets/04.Images/UI/Portrait/Player_Yawol_SmallIcon.png), [궁극기 컷인](../../Assets/04.Images/SkillCutIn/CutIn_Yawol.png)을 연결했다.

RiverBasin4km 격리 새 게임에서 파티 치트로 야월 해금 후 동료 모델과 도끼 활성화, 스킨 렌더러 13개, 타격 판정 5개를 확인했다. 새 오류 0건으로 종료했다. 시작 선택과 스토리 합류 경로는 유지했다. 전투 조작감과 실제 컷인 연출은 사용자 테스트 대기다.

### 편집용 모델

[PlayerModel_Yawol.prefab](../../Assets/08.Models/Characters/Production/Player/Yawol/PlayerModel_Yawol.prefab)에 원래 몸의 크기와 어깨선을 유지한 채 저고리, 치마와 안감, 양쪽 장화를 맞췄다. 어깨선과 장화의 전후 비교는 [재생성 절차](#다시-생성할-때) 4번에 따라 다시 촬영할 수 있다. [현재 Blender 편집본](../../ArtSource/Danya/Yawol/09_drape/Yawol_Drape.blend)에 수정한 옷과 가중치를 저장했다. [이전 리깅 원본](../../ArtSource/Danya/Yawol/08_rig/Yawol_Rig.blend)과 [이전 착장 촬영본](../../ArtSource/Danya/Yawol/08_rig/review/index.html)도 보존했다. 편집본의 무기와 의상은 플레이용 Variant가 상속한다.

- 기존 휴머노이드와 Animator 하나를 유지했다. [Yawol_Outfit.fbx](../../Assets/08.Models/Characters/Runtime/Player/Yawol/Model/Yawol_Outfit.fbx)의 몸체와 의상은 공용 71본과 소매 4본, 치마 2본을 공유한다. 소매는 상체, 치마는 골반에 회전을 맞춘다. 장화는 종아리·발·발가락을 따른다. 의상과 도끼는 기존 공용 CharacterToon을 사용한다. 제작용 원본에는 천 물리가 없고, 출전 프리팹에 추가했다.
- [AsterBody_Fit.asset](../../Assets/08.Models/Characters/Runtime/Player/Yawol/Model/AsterBody_Fit.asset)의 기존 어깨 가중치와 몸의 전체 면을 유지한다. 체형 조절 키 4개는 프리팹에서 모두 0이고 자동 연결을 비웠다. `ActorBodyLayer`는 치마와 안감의 표시만 연동한다. 몸체는 옷을 입고 벗을 때 같은 메시를 계속 표시한다. Blender 편집본에서는 의상용 체형 키를 제거하고 기존 보정 키 12개를 유지했다.
- `Yawol_Outfit` 아래 5개 렌더러는 [모델 폴더](../../Assets/08.Models/Characters/Runtime/Player/Yawol/Model/)의 `Yawol_*_Drape.asset`을 쓴다. 흰 깃의 겉면과 안쪽을 함께 내려 쇄골과 위팔을 따라가게 했다. 원래 발 모양을 수용하도록 장화 굽을 낮췄다. 기준 자세에서 깃 윗선의 좌우 각 13개 정점과 같은 원형 피부 사이의 평균 거리는 28.4mm에서 5.8mm로 줄었다. 사선에서 보면 흰 깃 양 끝의 짙은 경계가 남아 있다.
- 오브젝트 표시와 렌더러 사용 여부를 각각 16조합씩 검사하고 전체 탈의와 재착의를 확인했다. 기준 자세에서 원본 FBX의 몸체 정점 47,301개와 비교한 최대 오차는 0.001mm 미만이다.
- `RightHand/Yawol_Axe`의 AimConstraint는 `LeftHand/Yawol_Axe_Palm` 방향으로 자루를 맞춘다. 왼손은 양손 간격에 따라 자루 위에서 이동한다. 무기에 달린 `Yawol_Axe_LeftGrip`은 17cm 지점의 참고 위치다. 한 손으로 세워 든 사진에서는 미리보기 인스턴스의 양손 제약만 껐다.
- 저장한 프리팹을 다시 읽어 스킨드 메시 13개와 도끼 1개, 총 319,310삼각형을 확인했다. 본 참조와 웨이트 합을 검사했고, 기준 자세 행렬의 최대 성분 오차는 0.000005292였다. 자동 LOD와 LODGroup은 꺼져 있다.
- 대기·달리기·방어·일반 공격·강공격·앞 구르기에서 각 8개 자세를 수동 샘플링해 의상 5개 메시의 변형을 확인했다. 두 손 간격은 13.4~31.7cm였다. 사진에서는 에디터의 프레임 갱신 전 제약과 같은 회전을 직접 적용했다. 저장한 Blender 원본을 다시 열어 팔다리를 돌렸을 때 보조 본 6개의 기준축 오차가 0이었다.
- 깃 가장자리의 26개 정점을 기준 자세와 대검 동작 40개 자세에서 추적했다. 일부 공격과 구르기에서 최근접 신체 삼각형의 법선 기준으로 안쪽에 놓인 표본이 1,066개 중 31개다. 피부가 접힌 곳과 다른 부위에 닿은 곳도 포함하므로 화면에서 보이는 관통 횟수와는 다르다. 빠른 동작에서 소매, 치맛단과 팔다리도 일부 교차한다. 미리보기에서는 보조 본 회전을 직접 적용했다. 실제 Play에서의 제약 평가와 미술 판정은 사용자 테스트 대기다.
- 공용 카메라 디더 EditMode 10개와 야월 얼굴·거리장 밉맵 검사 2개가 통과했다. [얼굴 비교 화면](../../ArtSource/Danya/Yawol/06_unity/review/index.html)과 [턱 수정 전후](../../ArtSource/Danya/Yawol/05_facial/review/index.html)도 로컬에서 볼 수 있다.

## 얼굴과 헤어

- 얼굴과 몸체는 공용 `Player Skin`과 [Skin_Yawol.mat](../../Assets/10.Datas/Player/Skin/Skin_Yawol.mat)을 상속하는 재질을 쓴다. 얼굴은 기준 자세의 UV1·2와 머리 본 방향으로 4×4 거리장을 읽는다. 얼굴에만 명암 강도 1을 적용하고 표정 중복 시 나타나는 국소 반사와 투과광을 껐다. 안구, 머리카락, 장신구는 공용 `CharacterToon`을 쓴다.
- 휴머노이드 리그, 눈 본 2개, 표정 36개, 몸체 보정 12개, 자동 깜빡임 참조를 확인했다. 턱 끝 하강은 화남 86%에서 9.39 mm에서 1.76 mm로 줄었고 입술 간격은 13.79 mm다. 최대 하강은 2.04 mm이며 중립 복귀 오차는 0.00 mm다.
- [양쪽 귀와 옆머리 비교](../../ArtSource/Danya/Yawol/06_unity/review/index.html#hair)에서 같은 구도의 수정 전후와 앞뒤 사선을 볼 수 있다. 귀 안으로 튀어나오던 옆머리만 위와 뒤로 정돈했다. 편집본과 단독 헤어 GLB, Unity FBX에 반영했다. 고개를 돌리거나 숙이는 7개 자세에서 귓바퀴 바깥 영역과 머리카락의 교차가 없었고 저장된 프리팹의 양쪽 귀를 68°, 90°, 108°로 확인했다.

## 다시 생성할 때

1. 기존 편집용 프리팹에서 착장만 갱신할 때는 프로젝트 루트에서 Blender를 백그라운드로 실행해 [Yawol_Facial.blend](../../ArtSource/Danya/Yawol/05_facial/Yawol_Facial.blend)에 [rig.py](../../ArtSource/Danya/Yawol/08_rig/rig.py)를 적용한다.
2. Unity MCP execute_code에서 [08_rig](../../ArtSource/Danya/Yawol/08_rig/)의 `import.csx`와 `assemble.csx`를 차례대로 실행한다. [청운·야월 어깨 보정 절차](hwando-swordsman.md#현재-상태)의 `install.csx`까지 적용한다. 이미 어깨를 보정한 야월에 옷만 다시 맞출 때는 아래 3번부터 진행한다.
3. [09_drape](../../ArtSource/Danya/Yawol/09_drape/)의 `read.csx`로 원본 FBX 의상과 프리팹 몸체를 추출하고 프로젝트 루트에서 Blender 백그라운드로 `drape.py`를 실행한다. `08_rig/Yawol_Rig.blend`를 열어 `edit.py`를 실행하면 편집본이 생성된다. `collar.py`로 깃 표본을 측정한다. Unity에서 `09_drape/install.csx`로 의상 메시를 연결한다.
4. [착탈 검사](../../ArtSource/BodyLayers/ShoulderFit/toggle.csx)와 `08_rig/verify.csx`, `08_rig/motions.csx`를 실행한다. `09_drape/preview.csx`로 비교 화면을 촬영하고 Python에서 `09_drape/review.py`로 묶는다. 임시 경로는 `output/YawolDrape`와 `output/YawolRig/shots`다.
5. 얼굴과 몸체를 포함해 처음부터 재구성할 경우에만 [06_unity](../../ArtSource/Danya/Yawol/06_unity/)의 `export.py`, `import.csx`, `assemble.csx`로 먼저 기본 프리팹을 만든 뒤 위 착장 단계를 진행한다. 06_unity의 조립 스크립트만 실행하면 의상과 도끼가 빠진다.

[이전 촬영본](../../ArtSource/Danya/Yawol/07_costume/index.html)은 [look.py](../../ArtSource/Danya/Yawol/07_costume/look.py)가 한 자세에 맞춰 만든 정적 비교 자료다.
