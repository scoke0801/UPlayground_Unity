# 지역별 스켈레톤

기본 일반형·검병·활병 프리팹을 상속한 12종을 [ActorDatabase](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset)에 등록했다. ID는 `Skeleton_{지역}_{Common|Sword|Bow}`다. 기존 모델·리그·공격과 월드 배치를 유지하고 [지역별 능력치와 속성](skeleton-stats.md)을 적용했다.

| 지역과 ID | 장비 원본 | 액터 정의 |
|---|---|---|
| 얼음 · Ice | [서리와 눈 결정](../../Assets/11.Material/NonHumanoidToon/T_Skeleton_Ice_Equipment.png) | [일반](../../Assets/10.Datas/Actor/DataBase/Skeleton_Ice_Common.asset) · [검병](../../Assets/10.Datas/Actor/DataBase/Skeleton_Ice_Sword.asset) · [활병](../../Assets/10.Datas/Actor/DataBase/Skeleton_Ice_Bow.asset) |
| 사막 · Desert | [태양과 금빛 계단무늬](../../Assets/11.Material/NonHumanoidToon/T_Skeleton_Desert_Equipment.png) | [일반](../../Assets/10.Datas/Actor/DataBase/Skeleton_Desert_Common.asset) · [검병](../../Assets/10.Datas/Actor/DataBase/Skeleton_Desert_Sword.asset) · [활병](../../Assets/10.Datas/Actor/DataBase/Skeleton_Desert_Bow.asset) |
| 늪지 · Swamp | [이끼와 가시덩굴](../../Assets/11.Material/NonHumanoidToon/T_Skeleton_Swamp_Equipment.png) | [일반](../../Assets/10.Datas/Actor/DataBase/Skeleton_Swamp_Common.asset) · [검병](../../Assets/10.Datas/Actor/DataBase/Skeleton_Swamp_Sword.asset) · [활병](../../Assets/10.Datas/Actor/DataBase/Skeleton_Swamp_Bow.asset) |
| 강가 · River | [물결과 잉어](../../Assets/11.Material/NonHumanoidToon/T_Skeleton_River_Equipment.png) | [일반](../../Assets/10.Datas/Actor/DataBase/Skeleton_River_Common.asset) · [검병](../../Assets/10.Datas/Actor/DataBase/Skeleton_River_Sword.asset) · [활병](../../Assets/10.Datas/Actor/DataBase/Skeleton_River_Bow.asset) |

## 제작과 확인

- 구매한 Enemy Skeleton Warrior의 T_Equipment_D를 Blender MCP 5.2.2에서 변환해 ImageGen으로 UV를 유지한 장비 텍스처 네 장을 제작했다. 위 PNG가 생성 원본이다. 뼈는 기존 T_Skeleton_1_D 또는 2_D와 2_E를 썼다. [재질](../../Assets/11.Material/NonHumanoidToon)과 [프리팹](../../Assets/03.Prefabs/Actor/Monster)에 지역별 에셋과 .meta를 보존했다.
- [Blender 장면](../../ArtSource/SkeletonRegions/Regions.blend) · [전신](evidence/skeleton-regions/lineup.png) · [상반신](evidence/skeleton-regions/detail.png) · [Unity 프리뷰](evidence/skeleton-regions/unity.png). 검병 기준으로 손 소품과 파티클을 제외했다. 왼쪽부터 얼음·사막·늪지·강가 순이다.
- 정적 검사와 Unity 조회 통과. 불씨 포함 15종 모두 DB 등록 각 1회, 액터 ID와 정의 역참조, 프리팹 상속을 확인했다. 몸체 네 곳의 두 번째 슬롯까지 교체해 몸체 8개와 장비 13개, 검병·활병은 연기 1개가 추가로 연결된다. 기본형과 공격 및 모션을 공유한다.
- 미배치, 사용자 테스트 대기. 각 지역에서 낮과 밤에 일반형·검병·활병을 나란히 보고 TPS 거리에서 얼음과 강가의 구별, 늪지 배경 대비, 연기와 피격 연출 중 공격 예고 가독성을 확인한다.
