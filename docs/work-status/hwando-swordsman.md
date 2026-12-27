# 청운(Cheongun) · 환도 검사

[동료 등록과 출전 검증](party-seven.md) · ID 15 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)

## 현재 상태

2026-12-27 **백색 무복 F-1 2차 의상 교체 원화 승인 대기.** [기준 원화](../../ArtSource/Cheongun/drafts/Cheongun_F1_Refined_02.png) · [착장 4면도](../../ArtSource/Cheongun/Equipment/Cloud_F1_02/Wear_4Views.png) · [의상 단독 4면도](../../ArtSource/Cheongun/Equipment/Cloud_F1_02/Outfit_4Views.png) · [입력 순서와 지시문](../../ArtSource/Cheongun/Equipment/Cloud_F1_02/prompts.json)

기존 머리·몸체·손·리그와 환도·칼집은 유지한다. 허리와 옆트임을 보이기 위해 무기와 패용끈은 두 시트에서 생략했다. 착용자 왼쪽 가슴에 구름, 오른쪽에 고름과 옥 장식을 둔다. 승인 후 부품별 Tripo 입력을 준비하고 기존 몸체에 맞춘다. 신규 의상 3D 생성과 Unity 적용은 아직 진행하지 않았다.

2026-12-27 **눈 감기와 목 수정본 Unity 반영. 사용자 테스트 대기.**

[정면 착장](../../ArtSource/Cheongun/Closed1.png) · [사선 착장](../../ArtSource/Cheongun/Closed4.png) · [눈 감기](../../ArtSource/Cheongun/Blink_sheet.png) · [헤드 편집본](../../ArtSource/Cheongun/Cheongun.blend) · [원화](../../ArtSource/Cheongun/00_reference/source.png)

- [기본 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/PlayerModel_Cheongun.prefab)과 플레이어가 같은 HD/InkFace.asset 및 InkFace.mat을 사용한다. 눈을 뜬 얼굴은 유지하고 Eye_Blink에서 속눈썹의 굴곡과 위쪽 주름을 완화했다. 목이 가장 가늘던 부위를 좌우로 각각 최대 3.67mm 넓히고 턱 그림자를 짧고 부드럽게 조정했다. 기존 모발과 가중치는 유지했다.
- Unity 재임포트 후 UV 4세트, 인덱스, 본 가중치와 바인드 포즈, 감기 키를 대조했다. 정규 착장 147,985삼각형, 9자세에서 635,778개 표본이 표시 영역 안에 있었다. 자동 눈 감기 7회, 정면과 사선에서 완전히 감았을 때 안구 노출 0픽셀. Blender 5.2 저장본을 다시 열어 기본형과 눈 감기 각각 24,473개 정점을 대조했다.
- 이번 검증은 Unity 편집 모드에서 진행했다. 전투 중 옷깃과 넓어진 목의 간섭, 목덜미 안쪽 모발의 기존 자체 교차는 필드 확인이 필요하다.
