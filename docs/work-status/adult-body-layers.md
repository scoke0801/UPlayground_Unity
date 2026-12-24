# 동료 7종의 Adult 몸체 비교

## 현재 상태

[묵화 양손·카타나 비교 14장과 클립별 측정표](evidence/adult-grip.html) · [로컬 입력과 검증 도구](../../ArtSource/BodyLayers/ArmReview/Grip/). 묵화의 Body25에서 손목부터 손끝까지 양쪽의 정점·노멀·가중치를 조정하고 제작 프리팹의 몸체 표시 범위를 넓혔다. 플레이어 Mukhwa가 상속한다. 착의용 메시, Avatar, 무기 제약, 모션, 원본 FBX는 유지했다.

- Unity 격리 프리뷰에서 Player/Katana의 대기·방어·연속 공격 1~3타·강공격·달리기를 각각 12회 샘플링했다. 양손과 아래팔 끝에서 기본 길이 1mm 초과인 모서리의 1.6배 초과는 2,801 → 365건, 절반 미만은 13,992 → 3,855건이었다. 최적화에 사용하지 않은 2타도 각각 562 → 77건, 1,424 → 551건으로 줄었다. 모션별 중복을 포함한 Unity BakeMesh 집계다. 별도 NumPy 계산의 수정 전 눌림은 13,983건으로 9건 차이가 있다.
- 프리뷰에서 클립만 바꾸면 무기 제약이 갱신되지 않고 일부 스킨에 직전 자세가 찍혔다. 전신 비교는 촬영용 인스턴스에서 매번 행렬을 갱신하고 저장된 오른손 ParentConstraint 오프셋을 적용했다. 확대 컷은 손과 아래팔을 BakeMesh로 분리했다. 이전 동작 사진으로 무기 파지를 판정하지 않는다.
- 저장 전 시안에서 7개 클립을 각 48회 측정해 표시 범위를 정했다. 저장본은 디스크에서 시안과 22,449개 정점·노멀·가중치 일치, UV·색상·삼각형·바인드 행렬 보존, 해시 120건 확인. 84개 자세를 저장된 메시와 본 행렬로 다시 계산해 범위 밖 정점 누적 11,816 → 0건을 확인했다.
- 저장 직후 다른 Play 세션 전환 중 MCP 연결이 끊겨 재임포트 후 Unity 재촬영은 미수행이다. 손끝과 손잡이 간격 및 일부 왼손 마디 겹침이 남는다. 실제 TPS 장착·공격·회피·재착의는 사용자 테스트 대기다.

## 이전 7종 관절 보정

[공격 중 손과 어깨 전후 18장과 측정표](evidence/adult-flex.html) · [저장본 착의·몸체 42장](evidence/adult-body-layers.html) · [로컬 입력과 도구](../../ArtSource/BodyLayers/ArmReview/Flex/). 7종의 몸체 메시와 월영·단홍의 별도 손 메시 등 10개를 수정했다. 제작 프리팹 7개에서 몸체와 손발의 표시 범위를 갱신했다. 원본 FBX와 Avatar, 의상은 유지했다.

- 달리기와 카타나 1타에서 각각 12개 자세를 사용해 어깨와 손가락 가중치를 조정했다. 묵화는 현재 중립 자세를 기준으로 손 본의 바인드 행렬과 정점·법선을 맞췄다. 월영의 양손은 손끝까지 남은 손바닥·이웃 손가락의 영향을 메시 연결을 따라 분리했다. 여화의 별도 손은 표시 범위만 수정했다.
- Unity 격리 프리뷰에서 별도 카타나 3타 12개 자세를 검사했다. 기본 길이 1mm 초과인 메시 모서리 중 1.6배 초과로 늘어난 누적 건수는 159,183 → 58,718, 절반 미만으로 눌린 건수는 44,691 → 30,666이었다. 중립 자세 정점 오차는 0.1mm 이내였다. 10개 메시의 합계이며 같은 모서리가 다른 자세에서 다시 집계된다.
- 월영·여화의 손이 근접 화면에서 사라지던 증상을 기존 설정으로 재현하고 저장 후 같은 화면에서 복구를 확인했다. 실시간 범위 갱신을 강제하지 않았다. 기본 자세와 달리기·카타나 1타·3타 각 24개 자세에서 렌더러 26개의 실제 변형 범위가 저장 범위에 들어왔다. 착의 전환 7종, 얼굴 밉맵 설정 8건, 파일 해시 120건 확인.
- 묵화는 손을 모을 때 일부 마디 겹침이 남는다. 제작 프리팹에 라온 공용 클립만 직접 적용한 프리뷰에서 카타나가 손을 따라오지 않았다. 실제 무기 추적과 전투 파지는 미판정이다. 실제 TPS에서 무기 장착 후 공격·회피·복귀, 연속 재생 중 어깨와 손목, 재착의는 사용자 테스트 대기다. 별도 가슴 반동 물리는 추가하지 않았다.

## 앞선 목과 몸체 보정

[묵화의 목·어깨·손 전후와 7종 달리기](evidence/adult-fit.html) · [정면·사선·후면 42장](evidence/adult-body-layers.html). Unity 제작 프리팹이 참조하는 몸체 메시 7개를 갱신했다. 실제 TPS에서 대기·질주·공격·무기 파지와 재착의는 사용자 테스트 대기다.

- 묵화의 얼굴과 몸체를 분리 렌더링해 턱 아래 수평선이 얼굴 메시 하단임을 확인했다. 목의 앞면과 옆면을 조정해 경계를 가리고 쇄골부터 위팔까지 곡면과 가중치를 정리했다. 양손의 엄지 위치와 손끝 굽힘, 마디 가중치를 보정했다. 새 사진에는 묵화의 촬영용 손목 회전을 쓰지 않았다.
- 7종의 가슴 중심과 깊이에 맞춰 곡면을 위로 최대 약 7.5mm 조정하고 앞가슴의 어깨·위팔·목 영향을 줄였다. 메시 좌표 기준이며 별도 반동 물리는 추가하지 않았다. 기존 본과 Avatar를 유지했다.
- Unity 격리 프리뷰에서 `Spear_Run_B_InPlace_d8417bc0` 계열 후진 달리기 한 주기를 모델당 24회 샘플링했다. 168회 모두 몸체 정점 수가 유지되고 경계 크기가 유한했다. 4시점씩 촬영했다. 손을 꽉 쥘 때의 손끝 접촉이나 연속 재생 품질을 보장하는 검사는 아니다. 얼굴 밉맵 설정 8/8, 묵화 얼굴 런타임 텍스처 1단계 확인. 기존 해시 목록에서 바뀐 7개 항목만 갱신했다.
- 로컬 제작 경로는 아래 ArmReview의 FitInput → fit.py → FitSave → FitCapture·FitRun이다. 보정 전 입력을 사용하며 최종 메시 위로 중복 적용하지 않는다.

## 이전 팔 보정 기록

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
