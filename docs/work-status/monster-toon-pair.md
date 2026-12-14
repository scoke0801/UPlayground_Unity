# GolemMonster와 Fantasy Monster 09

## 액터 등록

[용암 뿔마수](lava-brute.md)는 기존 ID를 유지했다. [액터 DB](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset)에 월식나방 기본형 `MoonMoth`, 늪지 `MoonMothSwamp`, 숲 `MoonMothForest`, 서리 `MoonMothIce`, 사막 `MoonMothDesert`를 한 번씩 추가했다. 지역별 프리팹과 능력치·행동·몬스터 프로필을 분리했다.

[월식나방 전투 데이터](../../Assets/10.Datas/Actor/Enemy/MoonMoth/)는 지상 근접형이다. 임프 계열의 지역별 수치를 초깃값으로 사용했다. 5종이 공격 2종을 공유한다. 손끝 궤적을 샘플링해 첫 공격 판정은 0.57~0.67초, 두 번째는 0.51~0.62초로 설정했다. 대기·걷기·달리기는 전용 복사본에서 반복을 켰다.

Unity에서 6종의 정의와 프리팹 상호 참조, AI와 공격 세트, 누락 스크립트를 검사했다. 월식나방 5종의 클립 8개씩 경로 누락 0건. AbilityDataValidator 전수 검사에서 해당 공격 4종의 오류 0건, 아이콘 경고 4건, 이름 현지화 키 안내 4건. 다른 플레이 세션이 진행 중이라 EditMode 통합 테스트는 미실행했다. 월드 배치는 변경하지 않았다. 실제 조우·타격·지역별 밸런스는 사용자 테스트 대기.

각 액터의 실제 AbilitySet에서 AI 선택 공격을 읽고 해당 프리팹의 MotionSet으로 조회했다. 용암 뿔마수 2건과 월식나방 10건 모두 모션이 연결됐다.

## Monster09 몸통 채색

[기본형과 지역형 4종의 개선 전후 25장](monster09-torso.html) · [사막형 이전](evidence/monster09-torso/Monster09_DesertTorso2.png) · [사막형 적용](evidence/monster09-torso/Monster09_DesertTorso3.png)

가슴·허리·골반에 걸친 UV 조각마다 장식과 어두운 여백이 엇갈렸다. Blender에서 원본 메시의 7,400개 삼각형과 UV를 대조했다. 정면 형태를 기준으로 ImageGen으로 그린 갑각을 모델 좌표에 맞춰 기존 UV에 투영하고, 등과 허벅지는 별도 보정했다. 다섯 종 각각의 기본색과 발광 맵을 교체했다. 메시·리그·재질 연결·골렘은 유지했다.

Unity 앞뒤 프리뷰와 RiverBasin4km 마을에서 임시 모델을 같은 프레임에 재질 전환해 비교했다. 첫 촬영은 기본형 경로 오류로 중단됐고 경로를 수정한 뒤 다섯 종을 다시 촬영했다. 로딩 중 기존 Terrain_1_4 나무 원본 불일치 1건. 실제 전투 중 변형과 지역별 조명은 사용자 테스트 대기. 아래 기본형·지역별 비교 화면은 몸통 수정 전 기록이다.

## Fantasy Monster 09 지역별 외형

기본 변이형은 사용자 통과. [네 지역 외형 비교 13장](monster09-biomes.html) · [같은 장소에서 본 네 종](evidence/monster09-biomes/Quartet.png) · [에셋 폴더](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_Biomes)

| 지역 | 기본형을 상속한 외형 프리팹 | 구분 |
|---|---|---|
| 늪지 | [Monster09_Swamp_Toon](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_Biomes/Monster09_Swamp_Toon.prefab) | 짙은 청록과 황록색 발광 |
| 숲속 | [Monster09_Forest_Toon](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_Biomes/Monster09_Forest_Toon.prefab) | 연두색 잎맥과 호박색 눈 |
| 얼음 | [Monster09_Ice_Toon](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_Biomes/Monster09_Ice_Toon.prefab) | 코발트색 결정과 하얀 서리 |
| 사막 | [Monster09_Desert_Toon](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_Biomes/Monster09_Desert_Toon.prefab) | 적갈색 사암과 금빛 햇살 |

합격한 Monster09_01 채색을 ImageGen으로 재해석한 기본색 4장과 각 눈·초승달의 발광 맵 4장을 CharacterToon 재질 4개에 연결했다. 저장본에서 각각의 텍스처 참조, 발광 활성화, 동일 메시와 뼈 93개를 확인했다. 기본형과 골렘의 기존 파일 해시는 동일하다.

Unity 고정 조명 앞뒤와 RiverBasin4km 격리 Play 마을 임시 배치로 외형을 확인했다. 로딩 중 기존 Terrain_1_4 나무 원본 불일치 오류 1건. 기본형과 같이 애니메이터가 없는 외형 프리팹이다. 지역별 자동 스폰이나 전투 데이터는 변경하지 않았다. 실제 지역별 조명과 최종 미술은 사용자 테스트 대기.

[Monster09 변이 전후 6장](monster09-moon.html) · [골렘과 Monster09 이전 도자기 가면 비교 12장](monster-toon-pair.html)

## Fantasy Monster 09 기본형

사진 속 모델은 `Monster09_01`이다. 월식나방은 외형 검토용 가칭이다. [툰 프리팹](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_01_Toon.prefab)의 재질과 기본색만 갱신하고 [발광 맵](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_01_Emission.png)을 추가했다. 기존 도자기 가면을 ImageGen으로 다시 그려 이마의 금장과 가면의 흔적을 남겼다. Blender에서 좌우가 공유하는 얼굴 UV를 확인하고 눈과 발광 무늬를 함께 정렬했다. 모델·리그·스폰·이름 데이터와 골렘은 변경하지 않았다.

Unity에서 발광 맵 참조 및 셰이더 키워드, [앞](evidence/monster-toon-pair/Monster09_01Fae0.png)·[뒤](evidence/monster-toon-pair/Monster09_01Fae1.png)를 확인했다. RiverBasin4km 격리 Play에서 임시 모델의 재질을 같은 프레임에 전환해 [라온 시점](evidence/monster-toon-pair/Monster09_01Moon1.png)과 [정면](evidence/monster-toon-pair/Monster09_01Moon3.png)을 촬영했다. 로딩 중 기존 Terrain_1_4 나무 원본 불일치 오류 1건. 실제 전투와 미술 판정은 사용자 테스트 대기.

## 이전 재질 비교

RiverBasin4km 격리 Play에서 라온 앞에 시각 프리팹을 한 종씩 임시 배치했다. 게임 카메라 방향과 화각을 조정해 HUD 없이 촬영했다. [골렘](evidence/monster-toon-pair/GolemMonsterSculptPlay1.png) · [곤충](evidence/monster-toon-pair/Monster09_01NewPlay.png). 촬영 후 복제본을 제거하고 카메라를 복구했다. 자연 스폰과 전투 동작은 검증하지 않았다. 배치 전 로딩 중 Terrain_1_4 나무 원본과 ID 표 불일치 오류 1건이 있었다.

구매 원본은 `Assets/ExternalAssets/Character` 아래의 `SiuniaevCharacters/02_Golem`과 `Stylized3DMonster/Monster09`다. Golem.png와 Monster09_01.png를 각각 ImageGen에 입력해 초안을 만들고 그 초안을 ImageGen으로 다시 그렸다. 골렘은 청회색 석재와 금장, 곤충은 도자기 가면과 민트색 날개를 적용했다. [제작 폴더](../../Assets/11.Material/NonHumanoidToon/ImageGen)에 생성 PNG 두 장과 골렘용 노멀·광택·발광 맵 세 장, CharacterToon 재질 두 개, 원본을 상속하는 프리팹 두 개와 각 meta를 저장했다. 원본 모델·리그·클립 및 02~09 색상은 유지했다.

| Unity 격리 프리뷰(재질 단계) | 원본 | 적용 |
|---|---|---|
| [GolemMonster](../../Assets/11.Material/NonHumanoidToon/ImageGen/GolemMonster_Toon.prefab) | [앞](evidence/monster-toon-pair/originalGolemMonster0.png) · [뒤](evidence/monster-toon-pair/originalGolemMonster1.png) | [앞](evidence/monster-toon-pair/GolemMonsterNew0.png) · [뒤](evidence/monster-toon-pair/GolemMonsterNew1.png) |
| [Monster09 기본형](../../Assets/11.Material/NonHumanoidToon/ImageGen/Monster09_01_Toon.prefab) | [앞](evidence/monster-toon-pair/originalMonster09_010.png) · [뒤](evidence/monster-toon-pair/originalMonster09_011.png) | [앞](evidence/monster-toon-pair/Monster09_01New0.png) · [뒤](evidence/monster-toon-pair/Monster09_01New1.png) |

재질 단계의 저장본을 다시 읽어 각 스킨드 메시의 단일 재질과 기본 텍스처 참조, 정점별 UV 수(2,325개와 5,912개)를 확인했다. 같은 구도에서 골렘의 손·등 균열, 곤충의 가면과 날개를 대조했다. 앞에서 한쪽 날개가 좁게 보이는 자세는 원본과 같다. 액터·스폰 연결은 변경하지 않았다. 실제 TPS 거리의 낮·밤 가독성, 움직일 때의 이음새와 최종 미술은 사용자 테스트 대기.

골렘은 새 채색의 밝기 차이와 금장·청록색 영역으로 요철을 추정해 접선 공간 노멀을 구웠다. 금장 광택과 균열 발광은 별도 맵이다. 접선 2,325개를 확인했고 고정 조명 프리뷰에서 노멀 강도 0과 0.66을 비교했다. 노멀 비교는 메시 교체 전의 기록이다. 인게임 전후는 같은 프레임에서 개선 전 텍스처와 재질 설정을 임시 복제본에 재현해 촬영했다.

## 골렘 실루엣

[Blender 작업본](../../ArtSource/NonHumanoidToon/GolemSculpt.blend)은 로컬 Git 제외 경로다. 원본 FBX의 뿔·엄니와 손가락에 걸친 8개 UV 영역에서 모서리 1,234개를 나눠 양끝 법선으로 중간점의 곡률을 보정했다. Blender 정점 1,662→2,896개, 비다양체 모서리 0개. Unity의 UV 경계별 분할을 유지해 [파생 메시](../../Assets/11.Material/NonHumanoidToon/ImageGen/GolemMonster_Sculpt.asset) 정점은 2,325→3,707개, 삼각형은 3,320→5,788개다. 툰 변형의 스킨드 메시 참조만 교체했다.

Unity에서 원본 바인드 포즈와 뼈 12개를 유지하고 새 정점의 UV와 웨이트를 보간했다. 14개 클립을 초당 30회 기준으로 양 끝을 포함해 총 439개 시점에서 BakeMesh로 대조했다. 기존 정점의 최대 위치 오차는 0이다. 새 정점과 양 끝점 중간의 최대 거리는 0.0587 Unity 단위였다. 단일 렌더러에 메시를 연속 교체한 초기 프리뷰에서 정점 버퍼 크기 불일치 오류 4건이 발생했다. 별도 인스턴스로 다시 촬영해 [뿔·엄니](evidence/monster-toon-pair/GolemMonsterSculpt1.png)와 [손끝](evidence/monster-toon-pair/GolemMonsterSculpt3.png)을 확인했다. RiverBasin4km 임시 배치 [전](evidence/monster-toon-pair/GolemMonsterSculptPlay0.png)·[후](evidence/monster-toon-pair/GolemMonsterSculptPlay1.png) 촬영 중 새 오류 0건. 실제 전투와 최종 미술은 사용자 테스트 대기.
