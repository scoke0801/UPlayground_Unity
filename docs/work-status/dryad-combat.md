# Dryad 전용 전투 적용

사용자가 승인한 모션을 기존 Dryad Ability와 모션 세트에 연결했다. Dryad의 BehaviorData가 전용 지상 BT를 참조한다. [전용 BT JSON](../../Assets/10.Datas/AI/BehaviorTree/SourceJson/Dryad.json) · [전투 위키](../wiki/combat.md) · [승인된 모션](dryad-motion.md)

| 행동 | 선택 조건과 판정 |
|---|---|
| 왼팔 공격 | 근거리 Basic. 접촉 자세 0.867초에 단일 판정. |
| 오른팔 공격 | 근거리 Heavy. 접촉 자세 1.267초에 단일 판정. |
| 양팔 빔 | 중거리 Finisher. 발사 자세 2.000초에 꽃술 위치에서 직선 FX를 표시하고 같은 방향으로 상자 판정. 6초 재사용 대기. |
| 발밑 범위 공격 | 중거리 Signature. 1.15초에 대상 발밑 좌표를 확정하고 2.50초에 해당 좌표에서 1회 타격. 예고와 판정 반경은 2.5m, 재사용 대기는 9초. |
| 회전 후퇴 | 플레이어가 1.25m 이내에서 공격 중일 때 기존 Retreat 상태를 사용한다. 뒤 걷기에 회전 클립을 연결했고 모터가 이동을 처리한다. BT의 간격은 5초다. |

기존 좌우 공격·빔의 피해 45를 사용했고, AOE의 첫 피해 기준도 45로 맞췄다. [AOE 설계](../../Assets/docs/design/combat/AOE_TELEGRAPH_DESIGN.html)

## 꽃밭 폭발 시각 개선

[진홍빛 전신과 주변 번개 영상](evidence/dryad-combat/dryad-lightning-windup.mp4). 대상 발밑을 고정하는 1.15초부터 타격 시점인 2.50초까지 몸통과 양팔, 꽃잎 전체에 진홍빛이 차오른다. 표면 방향에 따라 명암을 남기고 움직이는 결은 주홍빛으로 강조했다. 몸에서 약 12cm 떨어진 곳에 가느다란 적백색 방전이 갈라져 나타나며, 타격 시점에 몸빛과 함께 걷힌다. Unity 프리뷰에서 실제 공격 클립과 모션 이벤트를 30fps로 구동해 125프레임을 촬영했고 종료 후 원래 재질 한 슬롯으로 복귀한 것을 확인했다. 실전 거리 가독성은 사용자 테스트 대기다.

현행 꽃밭 예고는 반경 2.5m 고정 외곽선을 먼저 표시하고 전체 범위의 꽃 문양 위로 빨간 원형 게이지가 중심에서 차오른다. 그리핀과 공용 원형 셰이더를 사용한다. [RiverBasin4km 예고 프리팹 확인 영상](../../ArtSource/ExternalCreatureMotions/Griffin/Griffin_Dryad_RedGauge.mp4)

2026-12-11 ImageGen으로 만든 투명 꽃·덩굴 장식 PNG를 1024×1024 알파 텍스처로 임포트했다. Dryad 전용 프리팹에서 고정 외곽선, 안쪽에 차오르는 진행 표시, 꽃무늬를 각각 URP 데칼로 지면에 투영한다. 반경 2.5m와 1.35초의 예고 시간은 기존 판정 데이터에서 읽는다. [텍스처](../../Assets/03.Prefabs/FX/DryadTelegraph/Dryad_AOE_FloralRing.png) · [프리팹](../../Assets/03.Prefabs/FX/DryadTelegraph/Dryad_TargetAOE_Telegraph.prefab)

기존 평면 방식이 완만한 경사에 묻히는 구간을 확인해 지면 투영으로 전환했다. 투영 초안은 경사 프리뷰에서 경계 전체가 보였고, RiverBasin4km 격리 Play에서 차오르는 예고와 피격을 촬영했다. 밝은 흙 위에서 흐려지는 구간을 보고 외곽과 채움 대비를 높이고 투영 각도 제한을 완화했다. [경사 프리뷰](evidence/dryad-combat/imagegen-aoe/Dryad_AOE_SlopePreview.png) · [투영 초안 실제 플레이](evidence/dryad-combat/projected-aoe/Dryad_AOE_Play.mp4)

최종 재질은 RiverBasin4km의 실제 지형 데이터와 재질을 복제한 Unity 격리 프리뷰에서 경계 표시와 차오른 상태를 확인했다. 프리팹의 투영기 3개와 텍스처 참조, 진행 표시 연결을 재조회했다. 최종 대비 보정 후 실제 교전 영상의 AOE 재현과 다양한 조명의 가독성은 사용자 테스트 대기다. [최종 표시 시작](evidence/dryad-combat/floral-final/Dryad_AOE_Terrain_Start.png) · [최종 진행 표시](evidence/dryad-combat/floral-final/Dryad_AOE_Terrain_Charging.png)

## 검증

- 2026-12-11 RiverBasin4km 격리 Play에서 Dryad를 소환해 발밑 AOE를 촬영했다. 960×540, 30fps 녹화에서 원형 예고의 채움과 피격 반응을 확인했다. 플레이어 체력은 120에서 85.64로 감소했다. 구도상 원의 아래쪽 일부가 화면 밖에 있다. [실제 플레이 영상](evidence/dryad-combat/Dryad_AOE_Play.mp4) · [예고 채움](evidence/dryad-combat/Dryad_AOE_Charging.png) · [피격 프레임](evidence/dryad-combat/Dryad_AOE_Impact.png)

- Unity Rules JSON importer로 트리를 생성하고 연결했다. 생성 그래프 41개 노드에 검증 오류가 없었다. 설치된 오프라인 검사기는 현행 Unity importer가 지원하는 `abilityRole` 두 항목을 인식하지 못했다.
- Unity Ability 전수 검증에서 Dryad 관련 오류는 0개였다. 표시 아이콘과 이름 로컬라이즈 키 안내가 남았다. 저장된 모션 매핑과 모션 이벤트를 재조회했다.
- RiverBasin4km 격리 Play에서 Dryad를 소환했다. 게임이 진행된 뒤 좌측 공격·대상 AOE 키가 선택되고 Retreat 상태에 진입하는 것을 조회했다. 관찰 구간에서 새 오류와 경고는 0건이었다. 우측 공격과 빔 실행, AOE 경계 안팎 피해, 실제 회전 후퇴 화면은 사용자 테스트 대기다.

## 사용자 테스트

Editor 테스트 세션에서 Dryad와 교전한다. 키보드·마우스 또는 게임패드를 사용하고 테스트 저장을 분리한다.

1. **DRY-01** 근접과 중거리를 오가며 팔 공격과 빔이 선택되는지, 빔이 꽃술에서 시작하는지 확인한다.
2. **DRY-02** 원형 예고가 뜨면 한 번은 안에 남고, 다음에는 경계 밖으로 걸어 나가 피해 유무를 비교한다.
3. **DRY-03** 바짝 붙어 공격하면서 회전 후퇴를 유도한다. 플레이어와 거리가 벌어지고 다시 공격으로 이어지는지 확인한다.

결과는 항목, 입력 장치, 실제 동작과 영상으로 기록한다.
