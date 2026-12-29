# 동료 7명 등록과 출전 검증

2026-12-28 [상체 보조 본과 야월의 천 물리](../../ArtSource/BodyLayers/PlayerSpring/README.md). 변경을 반영한 17명의 이동·공격을 격리 Play에서 관찰했다. 사용자 테스트 대기.

기존 저장 ID 1~14를 보존하고 [캐릭터 목록](../../Assets/10.Datas/Party/PlayerCharacterCatalog.asset)에 15~18, 20~22를 등록했다. 이후 [여화](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Yeohwa.asset)를 기존 ID 19로 다시 등록했다. [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Yeohwa.prefab)는 화린의 모델을 상속하며 쌍도끼 전투 설정과 표시 이미지를 공유한다. 여화의 성장 데이터와 스킬 노드 ID는 별도로 관리한다. [파티 설정](../../Assets/10.Datas/Party/PartyConfig.asset)에 성장과 스킬 트리를 각각 연결했다. 스킬 노드 ID는 개인별로 분리했다. 기존 같은 무기의 공격·모션과 게이지를 공유한다.

| ID | 캐릭터와 제작 기록 | 무기 | 전투 기준 | 정의와 플레이용 프리팹 | 원화 기반 투명 스프라이트 |
|---|---|---|---|---|---|
| 15 | [청운](hwando-swordsman.md) | 환도 | Arin | [Cheongun](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Cheongun.asset) · [Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Cheongun_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Cheongun_Full.png) |
| 16 | [금희](kingfisher-guard.md) | 검방패 | MyoRyeong | [Geumhwi](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Geumhwi.asset) · [Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Geumhwi.prefab) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Geumhwi_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Geumhwi_Full.png) |
| 17 | [월영](twin-daggers.md) | 쌍단검 | Yura | [Woryeong](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Woryeong.asset) · [Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Woryeong_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Woryeong_Full.png) |
| 18 | [단홍](red-lancer.md) | 창 | Reine | [Danhong](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Danhong.asset) · [Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Danhong.prefab) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Danhong_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Danhong_Full.png) |
| 22 | [설화](seolhwa.md) | 대검 | Sera | [Seolhwa](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Seolhwa.asset) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Seolhwa_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Seolhwa_Full.png) · [컷인](../../Assets/04.Images/SkillCutIn/CutIn_Seolhwa.png) |
| 20 | [봄](star-mage.md) | 지팡이 | YeonHoa | [Bom](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Bom.asset) · [Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Bom_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Bom_Full.png) |
| 21 | [은설](archer-concepts.md) | 활 | SeolA | [Eunseol](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Eunseol.asset) · [Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab) | [얼굴](../../Assets/04.Images/UI/Portrait/Player_Eunseol_SmallIcon.png) · [전신](../../Assets/04.Images/UI/Portrait/Player_Eunseol_Full.png) |

## 합류 경로

- 개발 치트의 파티 탭에서 해금하거나 기존 영입 노드에 위 캐릭터를 지정한다. 출전 자리가 남으면 동료로 생성되고, 가득 차면 보유 목록에서 편성할 수 있다. 시작 캐릭터 선택, 기존 퀘스트와 필드 배치는 유지했다.
- 원본 외형은 제작 폴더에 보존한다. 플레이용 Variant가 모델을 상속한다. 정의 주소는 `Player/Definition/{이름}`, 모델 주소는 `Player/Model/{이름}`이며 이름은 표의 영문 식별자다.
- [파티 표시 데이터](../../Assets/10.Datas/Party/PartyMemberData.asset)는 제작 원화의 그림체를 따른 초상화와 현재 착장의 전신을 사용한다. 묵화와 표의 출전 등록 캐릭터는 정의의 `ultimateFaceSprite`에 [전용 컷인](../../Assets/04.Images/SkillCutIn/) `CutIn_{이름}.png`를 연결한다. 모델·이미지와 메타는 Git 제외 대상이므로 다른 작업 공간으로 옮길 때 함께 전달한다.

## 확인 범위

- Unity 격리 프리뷰 7명 모두 휴머노이드, 발·골반 본, 정의와 모델 주소, 공격 세트, 모션, 얼굴과 전신 참조 확인. 누락 스크립트와 스킬 트리 검사 오류 0건.
- RiverBasin4km 격리 새 게임에서 해금 치트와 파티 편성 API로 7명 모두 보유 및 필드 동료 활성화, 청운 리더 전환을 확인했다. 자연 진행 영입 검증은 하지 않았다. 첫 영입 전 지형 Terrain_1_4 나무 원본과 ID 표 불일치 오류가 발생했다.
- 첫 출전 때 금휘·월영·은설의 무기 매핑 경고가 발생했다. 플레이용 Variant에 기존 무기 스킨과 본을 참조하는 장비 슬롯을 연결하고 기존 표시를 껐다. 재검사에서 매핑 경고 0건, 합류 이후 오류 0건. 비활성 VideoPlayer 경고와 청운의 무게 프로필 기본값 사용 경고가 남았다.
- 투명 배경 적용 후 [단홍·여화·봄 HUD](evidence/party-seven/hud-1.png)와 [청운·금휘·월영·은설 HUD](evidence/party-seven/hud-2.png)에서 사각 배경이 사라진 것을 확인했다.
- 사용자 테스트 대기. 편성 후 저장·불러오기, 장비 변경, 공격·방어·납도 시 손과 무기 정렬, 전투 중 교대, 전신과 얼굴의 원화 일치도 및 미술 품질을 확인한다.
