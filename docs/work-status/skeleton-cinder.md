# 불씨 스켈레톤

기본형을 유지하고 일반·검병·활병의 외형 변종을 [ActorDatabase](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset)에 추가했다. [능력치와 등급](skeleton-stats.md)을 분리하고 기존 모션과 판정을 유지했다. 새 변종은 미배치 상태다.

| 액터 | 기반 프리팹에서 상속한 역할 |
|---|---|
| [Skeleton_Cinder_Common](../../Assets/10.Datas/Actor/DataBase/Skeleton_Cinder_Common.asset) | [일반](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_Skeleton_Cinder_Common.prefab) |
| [Skeleton_Cinder_Sword](../../Assets/10.Datas/Actor/DataBase/Skeleton_Cinder_Sword.asset) | [검병](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_Skeleton_Cinder_Sword.prefab) |
| [Skeleton_Cinder_Bow](../../Assets/10.Datas/Actor/DataBase/Skeleton_Cinder_Bow.asset) | [활병](../../Assets/03.Prefabs/Actor/Monster/MonsterActor_Skeleton_Cinder_Bow.prefab) |

## 제작과 확인

비교용 [Blender 장면](../../ArtSource/SkeletonCinder/CinderPreview.blend)은 로컬 ArtSource에 보존했다.

- 구매 팩 `Enemy Skeleton Warrior`의 Skeleton.fbx, T_Skeleton_2_D와 T_Skeleton_2_E를 사용했다. [몸체](../../Assets/11.Material/NonHumanoidToon/Skeleton_Cinder_Body.mat)의 발광을 주황색으로 바꾸고 검병·활병은 [연기](../../Assets/11.Material/NonHumanoidToon/Skeleton_Cinder_Smoke.mat)도 분리했다.
- Blender MCP 5.2.2에서 T_Equipment_D를 입력용으로 변환하고 ImageGen으로 기존 UV 위치에 흑청색 바탕, 금빛 문양, 진홍색 천을 그렸다. [생성 원본](../../Assets/11.Material/NonHumanoidToon/T_Skeleton_Cinder_Equipment.png)을 [장비 재질](../../Assets/11.Material/NonHumanoidToon/Skeleton_Cinder_Equipment.mat)에 그대로 연결했다. 신규 에셋마다 같은 경로에 .meta가 있다.
- Blender MCP에서 격리한 장면에 원본 FBX와 변종 재질을 배치하고 Cycles로 [전신 비교](evidence/skeleton-cinder/comparison.png)와 [상반신](evidence/skeleton-cinder/detail.png)을 렌더링했다. 검병 장비 기준이며 손에 드는 소품과 파티클은 제외했다. 투구와 견갑의 각인, 벨트, 붕대 위치를 확인했다.
- [지역 변종](skeleton-regions.md)과 함께 몸체 네 곳의 두 번째 슬롯을 수정했다. 정적 검사와 Unity 조회에서 DB 등록 각 1회, 프리팹 루트와 역참조, 몸체 8개·장비 13개 및 검병·활병 연기 각 1개, 기반 공격과 모션 연결을 확인했다.
- 사용자 테스트 대기. 낮과 밤에 TPS 거리에서 금빛 투구와 눈이 구분되는지, 검병·활병의 연기와 피격 연출이 공격 예고를 가리지 않는지 확인한다.
