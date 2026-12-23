# 동료 7종의 Adult 몸체 비교

## 현재 상태

[수정 전·후와 팔꿈치 굽힘 21장](evidence/adult-arms.html) · [보정 입력과 제작 스크립트](../../ArtSource/BodyLayers/ArmReview/)

P09Builder의 성인 여성 모델에 쓰인 [피부 텍스처](../../Assets/04.Images/Character/P09Silk/Face/P09_Female_Body_Bright_Diff.png)의 색과 경계를 참고했다. 7종의 가슴과 외음부는 각 모델의 기존 몸체에서 돌출과 주름을 낮추고 색을 부드럽게 조정했다. 원본 FBX와 리그는 유지했다.

| 모델 | 의상을 숨겼을 때의 보정 |
|---|---|
| 묵화 | 겹치던 착의용 목을 의상과 함께 숨기고 몸체 색을 얼굴에 맞춤 |
| 금휘 | 본 중심보다 낮고 가늘었던 위팔과 어깨 형태, 가중치와 음영 보정 |
| 월영·단홍 | 팔꿈치 두께와 아래팔 노멀 조정. 손 메시까지 이어진 사선 음영을 다시 구움 |
| 여화 | 아래팔에서 손목으로 이어지는 축과 가슴 곡면, 노멀 보정 |
| 봄 | 어깨 높이와 가중치 조정. 기존 [손목 피부색 보정](../../ArtSource/BodyLayers/bake_bom.py) 유지 |
| 은설 | 위팔 앞쪽으로 늘어난 정점의 깊이, 어깨와 겨드랑이 가중치 및 음영 보정 |

Unity 프리뷰에서 양쪽 아래팔을 62° 돌린 정지 자세를 추가로 확인했다. 7종의 저장된 몸체 정점은 보정본과 일치했다. PC와 모바일 폭에서 비교 문서 두 개의 사진 로드와 확대를 확인했다. 실제 TPS 조명과 연속 동작은 사용자 테스트 대기다.

[Unity 착의·Adult 몸체 비교 사진 42장](evidence/adult-body-layers.html) · [검은 매화 Sway25 Humanoid](black-plum.md) 포함 7종을 정면·사선 40°·후면에서 촬영했다. 주 의상 렌더러 전환과 각도별 사진 21쌍을 확인했다. 원본 PNG를 HTML에 내장했다.

촬영용 Unity 프리뷰에서 무기와 화살통을 숨기고 팔을 수평에서 24° 내렸다. 금휘는 빈손용 FreeBody를 선택했고 월영은 착의 시 양쪽 장갑에 맞춰 아래팔과 손목 각도를 따로 조정했다. 검은 매화는 구두를 유지하고 체격에 맞춰 화면을 조정했다. 촬영용 자세는 프리팹에 저장하지 않았다. PC와 모바일 폭에서 42장 로드와 방향 선택, 확대 상태의 착의 전환을 확인했다.

## 기존 6종의 적용 기록

기존 제작 프리팹에 [몸체 전환 컴포넌트](../../Assets/02.Scripts/GameActor/Component/Common/ActorBodyLayer.cs)를 추가했다. 주 의상을 숨기면 착의용 피부와 연결된 의상 부속도 그리기를 멈추고 기존 Adult 몸체가 보인다. 다시 켜면 원래 착의가 복원된다. 무기와 머리 장식은 별도다. 단홍과 여화는 기존 루트 비활성 상태를 보존했다. 검은 매화의 제작 기록은 [별도 문서](black-plum.md)에 있다.

| 제작 프리팹 | 숨길 오브젝트 | 기존 몸체와 리그 적용 사본 | Unity 프리뷰 |
|---|---|---|---|
| [금휘](../../Assets/08.Models/Characters/KingfisherGuard/R16/Geumhwi.prefab) | `outfit` | [r16 FreeBody의 마스크 해제](../../ArtSource/KingfisherGuard/Modular/02_blender/BodyLayer/Geumhwi_Body.blend) | [착의](../../ArtSource/BodyLayers/Review/Geumhwi0.png) · [숨김](../../ArtSource/BodyLayers/Review/Geumhwi1.png) · [관절](../../ArtSource/BodyLayers/Review/GeumhwiPose.png) |
| [월영](../../Assets/08.Models/Characters/TwinDaggers/Woryeong.prefab) | `outfit` | [Adult Base T포즈 r04](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T14/BodyLayer/Woryeong_Body.blend) | [착의](../../ArtSource/BodyLayers/Review/Woryeong0.png) · [숨김](../../ArtSource/BodyLayers/Review/Woryeong1.png) · [관절](../../ArtSource/BodyLayers/Review/WoryeongPose.png) |
| [단홍](../../Assets/08.Models/Characters/RedLancer/Danhong.prefab) | `outfit` | [Adult Base T포즈 r08](../../ArtSource/RedLancer/Modular/02_blender/BodyLayer/Danhong_Body.blend) | [착의](../../ArtSource/BodyLayers/Review/Danhong0.png) · [숨김](../../ArtSource/BodyLayers/Review/Danhong1.png) · [관절](../../ArtSource/BodyLayers/Review/DanhongPose.png) |
| [여화](../../Assets/08.Models/Characters/MoonOracle/R50/Yeohwa.prefab) | `robe` | [Adult T포즈 r39](../../ArtSource/MoonOracle/Modular/02_blender/BodyLayer/Yeohwa_Body.blend) | [착의](../../ArtSource/BodyLayers/Review/Yeohwa0.png) · [숨김](../../ArtSource/BodyLayers/Review/Yeohwa1.png) · [관절](../../ArtSource/BodyLayers/Review/YeohwaPose.png) |
| [봄](../../Assets/08.Models/Characters/StarMage/Silk/Toon/Hanbok/Finish/Bom.prefab) | `jeogori_fit` | [Silk Humanoid의 StarMage_Adult](../../ArtSource/StarMage/02_blender/BodyLayer/Bom_Body.blend) | [착의](../../ArtSource/BodyLayers/Review/Bom0.png) · [숨김](../../ArtSource/BodyLayers/Review/Bom1.png) · [관절](../../ArtSource/BodyLayers/Review/BomPose.png) |
| [은설](../../Assets/08.Models/Characters/ArcherConcepts/Revision02/Eunseol.prefab) | `outfit` | [Adult r03을 유지한 Dressed r01의 마스크 해제 및 팔 정렬](../../ArtSource/ArcherConcepts/Modular/02_blender/BodyLayer/Eunseol_Body.blend) | [착의](../../ArtSource/BodyLayers/Review/Eunseol0.png) · [숨김](../../ArtSource/BodyLayers/Review/Eunseol1.png) · [관절](../../ArtSource/BodyLayers/Review/EunseolPose.png) |

## 제작과 검증

- [레이어 검수 기준](../../.claude/skills/uplayground-character-production/references/production.md#레이어별-착탈-검수)에 따라 [원본 백업](../../ArtSource/BodyLayers/Before)과 [Blender 작업 스크립트](../../ArtSource/BodyLayers/build.py)를 분리했다. 6종의 현재 뼈대에 맞춰 가중치를 다시 설정했다. 금휘·월영·단홍은 몸 전체의 피부색을 다시 구웠고 여화·은설은 경량화했다. Blender 사본은 몸체 표시 작업본이며 자동 전환은 Unity에서 동작한다.
- [현재 프리팹·FBX·피부 재질과 메타 해시 120건](adult-body-layers.sha256). 기존 제작 단계의 해시 목록은 적용 전 기록이다. 기존 파일 ID 누락 0건, 프리팹 메타 동일, 플레이어용 Variant 6종에서 BodyLayer 상속 확인. 아트 파일은 로컬 Git 제외 대상이다.
- Unity 격리 프리뷰에서 주 의상 렌더러 끄기와 오브젝트 비활성화 결과가 6종 모두 같은 PNG로 저장됐다. 재착의 결과도 최초 착의와 해시가 일치했다. 씬 눈 아이콘 숨김·복구에서 피부와 몸통 렌더러의 표시 전환을 별도로 확인했다.
- 팔 들기·팔꿈치 및 무릎 굽힘을 함께 적용한 정지 자세에서 은설 겨드랑이 늘어짐을 보정했다. 월영·여화 골반 경계, 손과 무기 파지, 금휘 방패 위치는 추가 검토 대상이다. 개별 하의만 숨기는 전환과 공용 클립 연속 재생, 게임 내 물리·TPS 및 미술 품질은 사용자 테스트 대기다.
