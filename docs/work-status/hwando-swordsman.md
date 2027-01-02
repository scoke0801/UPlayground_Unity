# 청운(Cheongun) · 환도 검사

[동료 등록과 출전 검증](party-seven.md) · ID 15 · [출전 정본](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)

## 현재 상태

2027-01-01 청운 환도 파지 보정 승인 완료.

2026-12-31 **청운 대기 자세의 목과 옷깃을 보정했다. 사용자 테스트 대기.** [강 유역 대기](evidence/cheongun-neck/Idle.png) · [측면](evidence/cheongun-neck/Side.png) · [이동 중](evidence/cheongun-neck/Moving.png) · 편집기 사선 [수정 전](evidence/cheongun-neck/Before.png)과 [수정 후](evidence/cheongun-neck/After.png)

현재 [출전용 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)은 공용 AsterMotion 골격과 체형 조정본을 쓴다. 목 아랫부분은 가슴에 고정된 채 턱 바로 아래에서만 머리 회전을 따라가며 접혔다. 목 전체에 회전을 나누고, 안쪽 목 피부와 안감이 흰 깃 앞으로 나오지 않도록 조정했다. 원본을 유지하고 출전용 얼굴·목·겉옷 메시 참조 세 개만 교체했다. 표정, 얼굴 윤곽, 머리카락, 골격과 모션은 유지했다.

[재생성 스크립트](../../Tools/CharacterSkinRefinement/CheongunNeck.csx)는 Unity 편집 모드의 `execute_code`에서 실행한다. [원본과 보정본 목록](../../ArtSource/TripoRefine/NeckFit/Sources/Cheongun/links.json)과 수정 전 프리팹을 함께 보관했다. 출전 프리팹, `Refine/Cheongun_NeckFit_*.asset` 세 개와 메타 파일은 Git 추적 밖이므로 프로젝트를 옮길 때 포함한다.

저장본에서 속옷 접점 88개와 옷깃 이음매 113쌍의 위치·가중치가 일치했다. 편집기에서 12클립 795개 자세의 목 변형을 계산하고 [달리기](evidence/cheongun-neck/Run.png)와 [베기](evidence/cheongun-neck/Slash.png) 등을 촬영했다. 몸을 크게 트는 베기에서는 뒷깃 위로 목 피부가 조금 보인다. 강 유역 격리 플레이에서 대화와 대기, 16.7m 이동 뒤 대기 복귀를 확인했다. 입력 중 오류·경고는 없었다. 촬영을 포함한 구간에는 그래픽 링 버퍼 경고 1건이 있었다. 공용 골격과 청운 얼굴 밉맵 검사는 통과했다. 전체 체형 검사는 수정 전후 모두 봄의 기존 참조 불일치에서 중단됐고 전체 얼굴 밉맵 검사에는 여화의 이미지 누락이 있다.

### 이전 적용 기록

2026-12-29 **청운 얼굴 86차 출전 적용 · 사용자 승인.** [헤어 정면](../../ArtSource/Cheongun/Face360/PortraitFront.png) · [두 눈 확대](../../ArtSource/Cheongun/Face360/PortraitEyes.png) · [측면과 턱끝](../../ArtSource/Cheongun/Face360/ProfileChin.png) · [감기 9개 상태](../../ArtSource/Cheongun/Face360/PortraitBlink.png) · [360° 보고서](../../ArtSource/Cheongun/Face360/Cheongun360.html) · [Blender 편집본](../../ArtSource/Cheongun/Face360/Cheongun_Face360.blend) · [검증과 복구](../../ArtSource/Cheongun/Face360/README.md)

승인 후 재생성 입력 123개를 [Rebuild86](../../ArtSource/Cheongun/Face360/Rebuild86)에 보관하고 임시 촬영본, 중간 편집본, 보고서 생성 파일과 중복 사본 등 3,339개를 정리했다. 보존 입력을 뺀 파일별 디스크 사용량 기준 약 1.47GiB를 확보했다. 81차 독립 렌더 보고서는 [당시 승인본 폴더](../../ArtSource/Cheongun/Face360/Revision81/Edit360.html)로 옮겼다.

헤어가 있는 정면 원화에 맞춰 위 눈꺼풀 곡률과 눈두덩, 눈썹의 굵기와 꼬리를 조정했다. 원본 Tripo 속눈썹은 형태를 보존하고 윗선의 방향과 위치를 바꿨다. 홍채 위쪽과 흰자 그늘, 쌍꺼풀, 눈꼬리, 코끝의 짧은 색면, 입선과 입술 아래를 다듬었다. 광대와 턱끝 좌표를 지키고 아래 볼을 한쪽 약 1mm까지 채웠다. 옆얼굴에서 턱끝 위의 돌출부를 최대 3.77mm 줄였다. 21개 높이에서 정면 원화와의 평균 반폭 차이는 0.28mm에서 0.47mm가 됐다.

기존 GUID로 HD/InkFace.asset·InkFace.mat·face.png·CheongunSDF.png를 갱신했다. PlayerSkinRest.hlsl의 추가 채색 옵션은 청운 얼굴에만 켰다. 출전 프리팹을 다시 불러 양눈과 좌우 감기, 자동 깜빡임, 주시와 복원을 확인했다. 정면과 좌우 45°·75° 완전 감기에서 안구 노출은 0픽셀이었다. 완전 감기 확대에서 화면 왼쪽 눈두덩에 옅은 세로 음영이 남는다. 실플레이 전투·대화는 이번에 다시 실행하지 않았다.

2026-12-29 **청운 얼굴 360° 81차 출전 적용 · 사용자 승인.** [정면 속눈썹](../../ArtSource/Cheongun/Face360/Revision81/LashPair.png) · [Tripo와 정면](../../ArtSource/Cheongun/Face360/Revision81/LashFront.png) · [감기 9개 상태](../../ArtSource/Cheongun/Face360/Revision81/LashBlink.png) · [360° 보고서](../../ArtSource/Cheongun/Face360/Revision81/Cheongun360.html) · [Blender 편집본](../../ArtSource/Cheongun/Face360/Revision81/Cheongun_Face360.blend) · [검증과 복구](../../ArtSource/Cheongun/Face360/Revision81/README.md)

81차 외형을 승인한 뒤 청운 임시 보고서, 시험 렌더, 보존본과 해시가 같은 임시 사본 등 9,316개를 정리했다. 파일별 디스크 할당량 기준 약 5.26GB를 확보했다. 이전 작업 기록이 참조하는 보고서와 복구 자료는 기존 경로로 보존했다.

66차에서 청운의 Tripo 속눈썹 12개 묶음만 회전하고 옮겼다. 헤어 정면 원화에 맞춰 홍채 위의 선을 도톰하게 하고 눈머리 쪽을 가늘게 이었다. 원화에서 두 갈래로 보이는 눈머리는 원본 Tripo 한 줄 구조를 유지했다. HD/InkFace.asset의 1,526개 속눈썹 정점과 감기 변형을 바꾸고 나머지 23,380개 정점, 눈꺼풀·눈썹·홍채·헤어·재질·프리팹을 보존했다. 완전 감기 끝점은 66차와 같다.

렌더 데이터를 갱신한 뒤 저장된 출전 프리팹을 다시 촬영했다. Unity 편집기에서 좌우 단독 감기, 자동 깜빡임, 주시 후 복원과 정면·좌우 45° 및 75° 완전 감기 노출 0픽셀을 확인했다. 이번 수정에서는 실플레이 전투 검사를 다시 실행하지 않았다.

2026-12-29 **청운 얼굴 360° 66차 출전 적용 · 이전 기록.** [요청한 네 곳 전후](../../ArtSource/Cheongun/Face360/Revision66/Contact.png) · [양쪽 귀 10방향](../../ArtSource/Cheongun/Face360/Revision66/ContactSides.jpg) · [원화와 정면](../../ArtSource/Cheongun/Face360/Revision66/HairFront.png) · [360° 보고서](../../ArtSource/Cheongun/Face360/Revision66/Cheongun360.html) · [Blender 편집본](../../ArtSource/Cheongun/Face360/Revision66/Cheongun_Face360.blend) · [검증과 복구](../../ArtSource/Cheongun/Face360/Revision66/README.md)

61차의 왼쪽 관자에서 끊겨 보이는 가닥, 양쪽 귀 위의 교차와 미간 앞머리 끝을 고쳤다. HD 헤어의 접점 정점 위치만 바꿨다. 기준 자세에서 미간 앞머리 455개 정점 중 피부 안에 있는 점은 74개에서 0개가 됐다. 두피 안쪽을 포함한 귀 주변 교차 삼각형은 213개에서 128개로 줄었다. 아래턱 755개 정점을 조정해 헤어 원화 정면 21단면의 반폭 평균 절대 차이가 0.57mm에서 0.28mm로 줄었다. 30°·330° 볼 윤곽의 최대 굴곡은 0.071·0.078mm다. 귀 위 안쪽에 겹침이 남고, 클레이에서 귀 아래와 목이 만나는 단차가 조금 보인다.

출전용 CombatFit_Hair02.asset과 HD의 InkFace.asset, face.png, CheongunSDF.png를 갱신했다. 외형 부모와 출전 프리팹, 모발 텍스처·가중치·물리, Tripo 눈썹과 속눈썹, 안구, 목 아바타와 B05 장비를 유지했다. 전후 24방향씩 2304px로 촬영하고 66차의 표정·조명·착장 등 162장을 추가 촬영했다. 정면과 좌우 45°·75° 완전 감기는 노출 0픽셀이다. 12클립 890프레임에서 옷깃 이음매 최대 간격은 0mm다. [실제 필드](../../ArtSource/Cheongun/Face360/Revision66/FieldAngles.jpg)에서 대기 자세와 대화 대상 3명 주시 후 머리·양눈 복원 오차 0°를 확인했다. [동작별 접점](../../ArtSource/Cheongun/Face360/Revision66/ContactPose.jpg)은 편집기 자료다. 차지 26프레임에서 목 하단과 깃 사이에 단차가 보인다. 실플레이에서는 활성 캐릭터 변경과 외부 개입 표시로 전투 구간을 제외했다. 첫 실행의 InputSystem TEXT 이벤트 오류 4건은 [검사 기록](../../ArtSource/Cheongun/Face360/Revision66/field_checks.json)에 남겼다.

2026-12-29 **청운 얼굴 360° 61차 출전 적용 · 이전 기록.** [75° 클레이 전후](../../ArtSource/Cheongun/Face360/Revision61/Clay75.jpg) · [원화와 옆얼굴](../../ArtSource/Cheongun/Face360/Revision61/ReferenceSide.jpg) · [정면과 턱선](../../ArtSource/Cheongun/Face360/Revision61/HairFront.png) · [360° 보고서](../../ArtSource/Cheongun/Face360/Revision61/Cheongun360.html) · [Blender 편집본](../../ArtSource/Cheongun/Face360/Revision61/Cheongun_Face360.blend) · [검사와 복구](../../ArtSource/Cheongun/Face360/Revision61/README.md)

52차에서 이마, 귀 위와 관자, 볼, 입가, 아래턱의 곡면과 노멀을 정리했다. 코끝부터 턱까지 옆선을 맞추고 눈꼬리 쪽 안와를 조정했다. 헤어 정면 원화의 눈매와 Tripo 눈썹·속눈썹 가닥을 기준으로 했다. 30°·330°의 최대 볼 굴곡은 0.085→0.070mm와 0.064→0.058mm다. 턱끝을 더 둥글게 이으면서 정면 21단면의 원화 반폭 평균 절대 차이는 0.40→0.57mm로 늘었다. 75°·90°에서 눈머리의 여백과 윗속눈썹 굴곡이 원화보다 크다. 클레이를 확대하면 귀밑과 목 접점에 단차가 조금 남는다.

출전 경로에서는 HD/InkFace.asset, face.png와 CheongunSDF.png만 바뀌었다. 목, 안구, 본 가중치, 아바타, 두 프리팹, 헤어, B05와 환도는 보존했다. 출전용 프리팹을 다시 열어 162장을 촬영했다. 완전 감기 정면과 좌우 45°·75°는 노출 0픽셀이다. 좌우 단독 감기와 자동 감기, 주시 복원을 확인했다. 편집기 모션 12클립 890프레임을 확인했다. [61차 강 유역](../../ArtSource/Cheongun/Face360/Revision61/Field61.png)에서 도입 대화 후 주시와 복원을 확인했고, 달리기·대시·연속 공격·차지·가드·대기 복귀까지 [1,026표본](../../ArtSource/Cheongun/Face360/Revision61/Run61.csv) 모두 얼굴이 표시됐다. 자동 감기는 최대 99.99%다. 별도 걷기·수동 납도·실플레이 회피·스킬과 오의 각각의 발동·필드 야간은 미확인이다.

2026-12-29 **청운 얼굴 360° 52차 출전 적용 · 이전 기록.** [헤어 정면](../../ArtSource/Cheongun/Face360/Revision52/HairFront.png) · [눈매 확대](../../ArtSource/Cheongun/Face360/Revision52/LashFront.png) · [볼과 옆선 30°·75°](../../ArtSource/Cheongun/Face360/Revision52/Cheek.jpg) · [반대쪽](../../ArtSource/Cheongun/Face360/Revision52/CheekReverse.jpg) · [360° 보고서](../../ArtSource/Cheongun/Face360/Revision52/Cheongun360.html) · [Blender 편집본](../../ArtSource/Cheongun/Face360/Revision52/Cheongun_Face360.blend) · [필드 사진](../../ArtSource/Cheongun/Face360/Revision52/Field52.png) · [검증과 복구](../../ArtSource/Cheongun/Face360/Revision52/README.md)

정면 눈매 기준은 모든 표시 모드에서 헤어가 있는 source다. 47차의 Tripo 눈썹은 고정하고 윗속눈썹 끝을 약 3.3mm 낮춰 눈꺼풀과 아래 가닥을 연결했다. 흰자 위쪽의 밝기와 홍채의 금빛을 줄였다. 30°에서 볼과 입가에 보이던 최대 굴곡은 0.274→0.085mm, 반대쪽은 0.204→0.064mm다. 정면 턱선 21곳에서 잰 원화와 반폭 차이의 평균은 0.34→0.40mm다. 턱끝 높이를 유지하고 입선을 2.4mm 올려 측면을 다듬었다. 청운 HD의 얼굴, 두 안구의 흰자 색, 재질, 피부와 전용 SDF를 갱신했다. 프리팹 두 개, 목 아바타, 헤어, B05와 환도 연결은 유지했다.

저장 프리팹의 완전 감기 정면과 좌우 45°·75°는 노출 0픽셀이다. 편집기 12클립 890프레임과 강 유역 격리 플레이를 확인했다. [실행 기록](../../ArtSource/Cheongun/Face360/Revision52/play52.json)과 [498표본](../../ArtSource/Cheongun/Face360/Revision52/Run52.csv)에서 달리기, 연속 공격, 차지, 가드, 발도 상태 변화와 얼굴 표시를 확인했다. NPC 3명을 검수용 호출로 지정한 뒤 머리와 양눈 복원 오차는 모두 0°다. 75° 눈머리와 턱 밑 음영은 원화와 차이가 남는다. 걷기 단독, 회피 실플레이, 납도 방식별 동작, 스킬과 오의의 개별 발동은 확정하지 못했다. 직접 회피 버퍼 주입은 자동 승인 검토가 거부해 실행하지 않았다.

2026-12-29 **청운 얼굴 360° 47차 출전 적용 · 이전 기록.** [제공 원화와 헤어 정면](../../ArtSource/Cheongun/Face360/Revision47/HairFront.png) · [턱선 겹침](../../ArtSource/Cheongun/Face360/Revision47/Jaw.png) · [Tripo와 Unity 눈매](../../ArtSource/Cheongun/Face360/Revision47/LashFront.png) · [속눈썹과 감기](../../ArtSource/Cheongun/Face360/Revision47/BlenderEyes.png) · [360° 보고서](../../ArtSource/Cheongun/Face360/Revision47/Cheongun360.html) · [편집본](../../ArtSource/Cheongun/Face360/Revision47/Cheongun_Face360.blend) · [검증과 복구](../../ArtSource/Cheongun/Face360/Revision47/README.md)

헤어 원화 source의 홍채 간격을 기준으로 정면 턱선 21곳을 대조했다. 한쪽 폭의 평균 절대 차이가 4.34→0.34mm로 줄었고, 홍채 중심의 개안 높이는 양쪽 모두 8.88→11.03mm로 커졌다. 각 속눈썹 묶음은 원본 Tripo 형태를 유지한 채 뿌리 위치를 바꾸고, 눈꼬리와 아랫선의 채색 및 감기 키를 다듬었다. 39차와 비교해 출전 자산은 HD/InkFace.asset, face.png, CheongunSDF.png만 바뀌었다. 목, 안구, 헤어, B05 의상, 무기와 두 프리팹 참조는 유지했다.

저장된 실제 출전본에서 완전 감기 정면과 양쪽 45°·75°의 안구 노출은 모두 0픽셀이었다. 자동 감기와 좌우 단독 감기, 주시 복원, 편집기 12클립 710프레임을 확인했다. 첫 강 유역 실행은 ActorDatabase 로드 시간 초과로 종료했다. 재실행해 [필드 얼굴](../../ArtSource/Cheongun/Face360/Revision47/Field47.png)을 촬영하고 NPC 세 명 주시와 복원을 확인했다. 22.82m를 이동했고 공격·차지·가드와 대기 복귀를 포함한 210표본에서 얼굴은 모두 표시됐다. 47차 플레이의 회피·발도·납도·개별 연계·스킬·오의 확인은 남아 있다. 반쯤 감을 때 눈꼬리의 가는 밝은 선과 측면 홍채, 귀 위치, 턱 아래 음영은 원화와 차이가 있다.

2026-12-29 **청운 얼굴 360° 39차 출전 적용 · 이전 기록.** [라온·원화·전후 비교와 단홍 전환](../../ArtSource/Cheongun/Face360/Revision39/Cheongun360.html) · [두상 원화](../../ArtSource/Cheongun/00_reference/Portrait360/B.html) · [헤어 원화](../../ArtSource/Cheongun/00_reference/Portrait360/H.html) · [편집본](../../ArtSource/Cheongun/Face360/Revision39/Cheongun_Face360.blend) · [강 유역 얼굴](../../ArtSource/Cheongun/Face360/Revision39/Field39.png) · [검수 기록과 복구](../../ArtSource/Cheongun/Face360/Revision39/README.md).

[원화·7차·39차 정면과 측면](../../ArtSource/Cheongun/Face360/Revision39/FrontSide.png) · [Tripo 눈썹과 속눈썹](../../ArtSource/Cheongun/Face360/Revision39/LashUnity.png) · [37차와 39차 감기](../../ArtSource/Cheongun/Face360/Revision39/BlinkDetail.jpg) · [HD 헤어](../../ArtSource/Cheongun/Face360/Revision39/Look.jpg)

눈높이에서 정수리까지 94.57→115.37mm로 조정하고 이마, 관자와 후두부를 넓혔다. 콧대·코끝과 입선을 정리하고 아래턱의 폭을 보강했다. 원본 청운 face.glb의 눈썹 4묶음과 속눈썹 12묶음을 맞추고 뿌리와 닿는 피부와 감기 키를 수정했다. 저장한 Unity 메시에서 원본 배율과 위치를 제외한 최대 편차는 0.00011mm 미만이다. 각막, 홍채, 2K 피부와 16방향 R8 거리장을 조정했다. 목 위치와 가중치, 모발, B05, 환도, 부모와 출전 프리팹을 유지했다.

저장한 출전본에서 완전 감기 정면·좌우 45°·75° 안구 노출 0픽셀, 12클립 710프레임의 깃 이음매 최대 차이 0mm를 확인했다. 강 유역에서 26단계 입력 후 24.5m 이동과 대기 복귀를 기록했다. 이동 전후 NPC를 직접 지정해 주시와 머리·양눈 복원을 확인했다. 걷기, 스킬 2종, 자동 납도, 자원 충전·적 소환을 사용한 오의를 추가 확인했다. 39차는 회피 콜백 호출 후 상태 전환과 일반 연계 단계별 재검증이 남아 있다. [필드 시간대별 비교](../../ArtSource/Cheongun/Face360/Revision39/Sky39.jpg).

측면의 귀 위치와 뒤통수 깊이, 홍채 노출은 원화와 차이가 남는다. 수동 납도와 모든 머리카락·옷깃의 동적 간섭은 미확인이다.

2026-12-29 **청운 얼굴 360° 7차 출전 적용 · 이전 기록.** [라온·원화·전후 비교와 단홍 전환](../../ArtSource/Cheongun/Face360/Revision7/Cheongun360.html) · [두상 원화](../../ArtSource/Cheongun/00_reference/Portrait360/B.html) · [헤어 원화](../../ArtSource/Cheongun/00_reference/Portrait360/H.html) · [편집본](../../ArtSource/Cheongun/Face360/Revision7/Cheongun_Face360.blend) · [강 유역 얼굴](../../ArtSource/Cheongun/Face360/Revision7/Field7.png) · [검수 기록과 복구](../../ArtSource/Cheongun/Face360/Revision7/README.md).

원본을 복제해 눈꺼풀과 눈썹, 미간, 코끝, 광대와 턱, 귀 뿌리와 뒤통수를 보정했다. 기존 턱 축소를 반복하지 않았다. 좌우 피벗에 구형 안구를 맞추고 양쪽 감기와 좌우 단독 감기를 연결했다. 자동 감기는 기존 프로필을 대화 표정과 공유해 한 번만 갱신한다. 청운에만 대화 상대의 머리 소켓이 없을 때 휴머노이드 머리 본을 찾는 옵션을 켰다. 2K 피부, 청운 전용 16방향 R8 거리장, 앞머리 가림을 적용했다. 기존 목 5,896정점과 원형 몸체, HD 모발, B05, 아바타와 환도 연결을 보존했다.

출전 프리팹을 다시 불러와 감기 8단계와 주시 복원을 확인했다. 완전 감기에서 정면·좌우 45°·75°의 안구 노출은 모두 0픽셀이었다. 12클립 710프레임의 깃 이음매 최대 간격은 0mm였다. 7차 격리 플레이는 23단계 입력과 13.9m 이동 후 대기 복귀, 입력 중 오류·경고 0건이다. 수동 납도와 모든 자세의 모발 관통 여부는 미확인이다. 완전 측면 홍채 폭과 귀 뒤 클레이 경계는 비교표에서 확인한다. 승인 전에는 중간 자료도 보존한다.

2026-12-29 **청운의 일체형 소매와 목·옷깃 보정본을 사용자가 승인했다.** [어깨 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape/JoinedShoulder.png) · [연속 베기 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape/Neck/BeforeAfter.png) · [후면 확대](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape/Neck/Back.png) · [출전 동작 6종](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape/Neck/FieldMotions.png) · [필드 공격](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape/Neck/Play.png). 두 전후 사진 모두 아래가 해당 단계의 수정본이다.

어깨 덮개를 없애고 등판과 소매를 이었다. 등 구름은 원본에서 옮기고 은선과 물결 자수는 소맷단에만 두었다. 겉옷의 뒷깃과 안감, 쇄골선, 겨드랑이와 목덜미 잔머리를 조정했다. [출전 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)에 `CheongunNeck.asset`과 `CombatFit_Hair02.asset`을 연결했다. 목과 머리의 좌우 기울기 범위는 각각 ±13도, ±22도다. 고개를 들고 숙이는 범위와 좌우로 돌리는 범위는 그대로 뒀다. 검토용 아바타와 원본 모발, 공용 모션을 보존했다.

Unity에서 같은 연속 베기 클립의 60프레임을 비교했다. 가슴의 위쪽 방향을 기준으로 목이 45.51도에서 16.04도, 머리가 59.71도에서 24.14도로 바뀌었다. 이 수치는 해당 자세의 값이다. 12개 클립 총 710프레임에서 깃 이음매 113쌍 최대 간격은 0mm였다. 오른손 위치 차이는 월드 기준 최대 1.85mm 이내, 골반 기준 0.001mm 미만이었다. 착탈 표시 768건 통과. RiverBasin4km 격리 게임에서 8.5m 이동과 공격 후 대기 복귀를 확인했다. 입력 중 오류·경고 0건, 입력 전 그래픽 링 버퍼 경고 1건. 모든 방향에서 모발과 의상의 관통을 검사한 것은 아니다.

### 승인본 재생성

1. 아래 CombatFit 단계를 마치고 [Drape](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape)의 `drape.py`를 프로젝트 루트에서 Blender 5.2 백그라운드로 실행한다. Unity 편집 모드에서 `apply.cs.txt`를 적용한다. `source.npz`는 어깨와 소매의 보정 전 표본이다.
2. 같은 방식으로 `join.py`를 실행하고 Unity에서 `weave.cs.txt` → `join.cs.txt` → `verify.cs.txt` 순서로 적용한다. `pattern.npz`는 재단 전 표본이고 `River.blend`는 겉옷과 안소매 편집본이다. `B05/01_Coat_Ink.png` 원본을 유지하고 겉옷 재질에 `CombatFit_CloudWeave.png`를 연결한다.
3. [Neck](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Drape/Neck)의 `tailor.py`를 실행한 뒤 Unity에서 `fit.cs.txt` → `nape.cs.txt` → `verify.cs.txt` → `wear.cs.txt` 순서로 실행한다. `coat.npz`는 일체형 소매 단계의 겉옷 표본이다. 정점 순서와 본 배열이 달라졌다면 각 단계의 입력 표본을 다시 대조한다.

### 이전 몸체와 의상 작업 기록

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Cheongun.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 런타임 부모에서 피부 7구역의 의상 종속 전환을 없애고 의상 메시 9개를 교체했다. 원형 피부 표시 시 완전 착의 172,113삼각형이다. 55개 자세의 몸체·의상 교차 합계는 303,034 → 91,534쌍이다. 무릎과 허벅지 노출이 줄었지만 사선에서 작은 노출 가능성이 남는다.

2026-12-28 **청운의 복원용 팔과 몸통을 보정해 정규 모델에 연결했다.** [재생성 도구](../../ArtSource/BodyLayers/ShoulderFit)에 청운과 야월의 어깨 비교 절차가 있다. B05의 기존 피부 원본을 남겨 두고 `Body13_shirt_Fit`과 `Body13_Arms_Fit`을 사용한다. 두 구역을 한 표면으로 편집한 뒤 기존 착탈 구역과 UV를 유지했다. 얼굴·손·의상·뼈대·전투 연결은 유지했다. 검토용 B05 프리팹은 이번 변경 전 상태다.

기준 자세에서 양쪽 팔꿈치의 단면 중심과 회전점 사이 거리가 각각 1mm 미만이다. 기준 자세와 대검 동작 40개 자세 모두 양쪽 회전점이 팔 안에 있고 목·몸통과 팔·몸통 경계의 최대 간격은 0mm였다. 어깨 뒤쪽의 심한 접힘은 같은 측정 기준으로 40자세에서 0자세로 줄었다. 겨드랑이 부근의 짙은 음영은 남아 있다.

플레이어 프리팹의 착탈 표시 검사 768건 통과. 기본 착의 140,209삼각형, 전체 탈의 120,769삼각형, 최대 149,992삼각형이다. RiverBasin4km 격리 새 게임에서 겉옷 렌더러를 직접 전환해 몸통과 팔의 복원·재착의를 확인하고 종료했다. 실제 전투 중의 외형은 사용자 테스트 대기다.

재생성은 기존 B05 및 야월 원본 조립 후 프로젝트 루트에서 진행한다. Unity 편집 모드로 `sample.csx`를 실행하고 Blender 동봉 Python으로 `fit.py`를 실행한다. Unity에서 `install.csx`로 두 프리팹에 반영한다. 야월은 [원형 위에 의상 맞추기](yawol.md#다시-생성할-때)의 3번을 진행한 뒤 `toggle.csx`와 `verify.csx`를 실행한다. Python으로 `validate.py`에서 정점과 자세를 대조하고 `compare.py`로 전후 화면을 묶는다. 청운 착탈 검사는 Fit150의 `toggle.cs.txt`에서 대상을 플레이어 프리팹으로 지정한다.

### 이전 의상 보정

2026-12-27 **남색 B05의 어깨 경계를 보정하고 정규 모델에 적용했다. 외형은 사용자 테스트 대기.** [플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)에서 현재 착장을 확인한다. 실제 착장 에셋은 [B05](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/B05)에 있으며 정규 모델은 검토 폴더를 참조하지 않는다. [검토본](../../Assets/08.Models/Characters/Review/CheongunB05/Cheongun_B05.prefab)에도 같은 어깨 보정을 연결했다.

[어깨 전후 비교](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Shoulder/Shoulder.png)에서 위는 보정 전, 아래는 플레이어 프리팹이다. [사선과 팔 내린 자세](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Shoulder/Side.png) · [전신](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Shoulder/Player.png) · [연속 베기](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Shoulder/Action.png) · [필드 화면](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Shoulder/Field.png)

몸판과 덧깃이 교차하는 곳의 법선·탄젠트 400개를 맞추고 덧깃의 직조를 몸판에 이어 붙였다. 정점 위치, 스킨 가중치, 은색 테두리, 겹깃과 등 자수는 유지했다. 정규 모델에서 이전 상하의·안감·부츠와 그 옷 전용 천 설정을 제거했다. 기존 아바타·뼈대·손잡이·소켓과 눈·표정 연결은 유지했다. 플레이어 프리팹의 피격 판정 5개, 주무기 판정과 파지 제약, 눈 깜빡임 및 얼굴 기본 맵의 밉 레벨 1개를 확인했다.

플레이어 프리팹으로 착탈 32조합 768건, 정지 및 변형 9자세, 착의·탈의 각각 연속 베기 93프레임을 검사했다. 착탈 표시 실패는 0건이고 깃과 목 접합부 최대 간격은 0mm다. 카메라 근접 가림 EditMode 검사 10건이 통과했다. RiverBasin4km 격리 새 게임 시작 시 청운의 상의와 스킨 렌더러 25개, 삼각형 140,209개를 확인하고 종료했다. 필드에서 벽 밀착과 실제 전투 중 판정은 따로 시험하지 않았다.

재생성은 [어깨 작업 폴더](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Shoulder)에서 관리한다. 프로젝트 루트에서 Blender 동봉 Python으로 projection.py를 실행한 뒤 Unity 편집 모드에서 bake.cs.txt와 publishAssets.cs.txt로 정규 부품을 준비한다. install.cs.txt는 정본의 기존 식별자를 유지하며 부품과 착탈 연결을 바꾼다. checkFormal.cs.txt로 저장된 세 프리팹을 다시 검사한다.

### 정규 적용 전 감량 기준본

2026-12-27 **청운 남색 B05의 착탈 32조합 모두 표시 삼각형 15만 개 이하. 사용자 테스트 대기.** [검토용 프리팹](../../Assets/08.Models/Characters/Review/CheongunB05/Cheongun_B05.prefab)만 변경했다. 원본 메시와 플레이어용 프리팹은 유지했다. 같은 구도에서 위가 감량 전, 아래가 적용 후다. [전신](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/Full.png) · [얼굴 3방향](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/Face.png) · [옷깃과 장식](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/Coat.png) · [부츠와 맨발](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/Feet.png) · [연속 베기](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/Slash.png) · [달리기와 급정지](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/Run.png)

Unity 편집 모드에서 검과 칼집을 포함한 기본 착의의 삼각형 수는 179,119개에서 140,209개로, 정점 수는 126,864개에서 107,409개로 줄었다. 양쪽 부츠만 끈 조합에서 삼각형이 192,575개에서 149,564개로 줄었고, 모두 벗었을 때는 138,366개에서 114,665개로 줄었다. 기본 착의에서 가려지는 몸체의 삼각형 25,800개는 표시 수에 더하지 않았다. 스킨 렌더러 25개, 서브메시와 재질 슬롯 각 28개, 연결 본 73개, 참조 텍스처 34개는 같다. 텍스처 메모리는 서로 다른 시점에 약 475MiB와 405MiB로 측정됐다. 텍스처와 재질 참조는 동일하며 이 차이를 메시 감량 효과로 해석하지 않는다.

[부위별 측정](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/surface.json) · [감량 스크립트](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/reduce_mesh.py) · [Unity 적용](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Fit150/apply.cs.txt)

얼굴·눈·목·가슴 장식·손·무기·뼈대는 원본을 사용한다. 열린 경계와 UV 이음새를 고정하고 형상과 스킨 오차가 작은 변을 줄였다. 부위별 삼각형 수는 모발 64,500 → 44,900, 겉옷 22,536 → 12,366, 소매 4,992 → 4,192, 보호대 양쪽 합계 7,592 → 3,812, 허리띠 3,584 → 1,864, 허리 장식 4,168 → 2,728, 검 걸이와 끈 4,896 → 3,496, 맨발 17,402 → 13,301개다. 맨발 원본의 중복 면 한 장은 사본에서 정리했다. 정지 자세에서 원본 정점과 삼각형 중심을 후보 표면에 대조한 최대 거리는 모발 0.623mm, 겉옷 0.380mm다. 측정 파일의 거리 배열은 mm 단위로 정점 95백분위·최대, 정점과 면 중심 합산 95백분위·최대 순이다.

저장 후 교체한 메시 13개의 정점 66,406개와 면 순서, UV, 법선·탄젠트, 정점색, 본 가중치와 바인드를 대조했다. 착탈 검사 768건에서 실패가 없었다. 정지 9자세와 30fps 연속 베기 93프레임, 달리기 16프레임, 급정지 48프레임에서 스킨을 확인했다. 세 클립에서 겉깃과 안감 113쌍의 최대 간격은 0mm이고 탈의 후 연속 베기에서 목과 몸체 경계도 0mm다. 팔을 높이 들 때 어깨의 각진 윤곽은 이전과 같다. 실제 플레이와 천 물리, 프레임 시간은 미검증이다.

재생성은 프로젝트 루트에서 Fit150 폴더의 export.cs.txt를 Unity에서 실행하고 Blender 동봉 Python으로 reduce_mesh.py, 백그라운드 Blender로 measure.py를 실행한다. Unity의 apply.cs.txt로 검토본에 연결하고 verify.cs.txt, toggle.cs.txt, poses.cs.txt, portraits.cs.txt, motion.cs.txt, run.cs.txt로 검증한다. 원본과 후보 비교에는 각 시점 사진을 output/Cheongun150의 Before와 After 폴더에 나눠 저장한 뒤 compare.ps1을 사용한다.

### 감량 전 겹깃과 착탈 기준본

2026-12-27 **청운 남색 B05 겹깃과 착탈용 몸체 복원. 사용자 테스트 대기.** [검토용 복제본](../../Assets/08.Models/Characters/Review/CheongunB05/Cheongun_B05.prefab) · [깃 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Collar.png) · [상의를 끈 상태 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Torso.png) · [고개 회전](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Angles.png) · [착의 전신](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Full.png) · [맨몸 앞뒤](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Body.png) · [연속 베기](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Slash.png)

흰 동정 두 장이 앞에서 교차하고 겉섶 아래로 들어가게 했다. 무광 직조와 박음질, 안쪽 접힘을 따로 표현했다. 기존 몸체의 열린 경계 87점을 쇄골에서 목으로 연결하고 피부와 깃을 분리했다. 얼굴, 리그, 플레이어 프리팹과 공용 몸체 원본은 유지했다.

검토본에서 `01_Coat`를 끄면 소매와 보호대, 가슴 장식, 허리띠와 패용 장비가 함께 숨고 상체와 팔이 드러난다. `02_Shirt`만 끄면 소매 아래 피부가 보인다. `03_Pants`, `04_Boot`, `04_Boot_R`를 각각 끄면 하체, 종아리와 발이 드러난다. [ActorBodyLayer](../../Assets/02.Scripts/GameActor/Component/Common/ActorBodyLayer.cs)는 겉옷과 함께 숨기는 목록에 포함된 옷이 가리던 피부도 복원한다.

Unity 편집 모드에서 오브젝트와 렌더러를 각각 껐다 켜며 32조합의 표시 상태 768건을 검사했다. 실패는 0건이었다. 착의 9자세 및 착의·탈의 각각 30fps 연속 베기 93프레임을 확인했다. 탈의 시 목과 몸체 경계, 착의 시 겉깃과 안감 경계의 최대 간격은 0mm였다. 연속 촬영은 프레임마다 새 인스턴스에 자세를 복사한 결과와 별도 베이크를 대조했다. 검술 사진은 위가 착의, 아래가 탈의다. 착의 시 표시 삼각형 179,119개, 스킨 렌더러 25개, 재질 슬롯 28개다. 팔을 크게 들어 올리면 어깨의 윤곽이 각져 보이는 구간이 있다. 실제 필드 착탈과 천 물리는 검증하지 않았다.

아래 Harness 적용 상태에서 [sew.py](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/sew.py)를 프로젝트 루트 기준으로 별도 Blender 백그라운드에서 실행한다. 원래 몸체의 기준 자세를 담은 Body13_shirt.raw를 사용한다. [편집 원본](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/Neckline.blend)과 부품 데이터를 생성한 뒤 Unity 편집 모드에서 [apply.cs.txt](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Neckline/apply.cs.txt)를 실행한다. 같은 폴더의 toggle.cs.txt는 착탈 검사, details.cs.txt와 poses.cs.txt는 근접·전신 촬영, motion.cs.txt는 프레임별 비교와 경계 측정에 쓴다.

### 이전 단계

2026-12-27 **청운 남색 B05 목과 속깃, 허리띠와 칼집 패용끈 수정. 사용자 테스트 대기.** [Unity 검토용 복제본](../../Assets/08.Models/Characters/Review/CheongunB05/Cheongun_B05.prefab) · [목 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Neck.png) · [고개 회전](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Collar.png) · [패용끈 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Straps.png) · [허리띠 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Belt.png) · [허리 굽힘과 뒷모습](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Poses.png) · [전신](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Full.png) · [검술 동작](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Slash.png)

위에서 볼 때 목 아래로 등판이 보이던 자리에 쇄골까지 이어지는 피부와 속깃을 만들었다. 이 부분은 B05 상의에 속하며 목과 가슴 본을 따라 움직인다. 얼굴과 실제 플레이어 원본은 유지했다. 허리띠의 좌우 폭을 기준 자세에서 약 239mm에서 227mm로 줄이고 위쪽 가장자리를 안으로 접었다. 칼집을 지지하는 두 줄은 가죽끈과 박음질, 은제 고리, 옥을 박은 고정핀과 칼집을 감싸는 은장으로 바꿨다. 전후 비교는 왼쪽이 이전 모습이다.

Unity 편집 모드에서 저장한 복제본의 9자세에서 본과 재질 누락, 비정상 정점이 없었다. 연속 베기 93프레임을 30fps로 검사한 결과 겉깃과 안감이 맞닿는 정점 113쌍의 최대 간격은 0mm였다. 표시 삼각형은 161,058개에서 172,538개로, 재질 슬롯은 25개에서 27개로 늘었다. 스킨 렌더러는 24개다. 고개를 크게 돌린 근접 화면에서는 턱 아래 음영 경계가 조금 보인다. 필드 전투와 실제 발도, 천 물리는 확인하지 않았다.

아래 Ink 단계를 적용한 상태에서 프로젝트 루트 기준으로 [fitting.py](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/fitting.py)를 별도 Blender 백그라운드 세션에서 실행하면 [편집 원본](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/Harness.blend)과 부품 데이터, 색상·노멀맵을 만든다. Unity 편집 모드에서 [apply.cs.txt](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Harness/apply.cs.txt)를 실행한다. 같은 폴더의 details.cs.txt와 capture.cs.txt는 근접과 전신 촬영용이며 motion.cs.txt는 검술 동작 및 깃 경계 측정용이다.

**이전 단계인 청운 남색 B05 수묵 구름과 장비 마감** [근접 사진](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/InkReview.png) · [전신](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Full.png) · [옆트임과 팔 굽힘](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Detail.png) · [검술 동작](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Slash.png)

검토본의 기존 메시와 재질 참조를 유지했다. [등 구름](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Cloud.png)은 은사 테두리와 돌출을 없애고 청회색과 미색의 수묵 담채로 그렸다. [허리띠](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Belt.png)는 천과 음각 은장을, [팔 보호대](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Arm.png)는 가죽 통과 고정띠, 은판을 따로 만들었다. [앞자락](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Slit.png)은 네 폭 아래에 청색 안감을 넣었다. 노리개의 매듭, 옥환, 구슬과 술도 다시 만들었다. 각 비교 사진의 왼쪽이 이전 B05, 오른쪽이 현 검토본이다.

다섯 부품의 정점과 UV, 중복 면과 퇴화 면을 검사했다. Unity 편집 모드에서 9자세를 검사하고 원본과 검토본에 같은 연속 베기 클립을 각각 30fps로 93프레임 재생했다. 표시 삼각형은 154,062개에서 161,058개가 됐다. 스킨 렌더러 24개와 재질 슬롯 25개는 유지했다. 실제 필드 전투와 천 물리는 확인하지 않았다.

이전 Brocade 적용 상태를 기준으로 프로젝트 루트에서 [ink.py](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/ink.py)를 독립된 Blender 백그라운드 세션으로 실행하면 [편집 원본](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Ink/Ink.blend)과 부품 데이터, 색상·노멀맵을 만든다. Unity 편집 모드에서 같은 폴더의 apply.cs.txt를 실행한다. details.cs.txt는 근접, capture.cs.txt는 전신과 자세 검사, motion.cs.txt는 동작 대조용이다.

**이전 단계인 남색 B05 상의와 구름 장식 수정** [T자 정면 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/Front.png) · [T자 후면 전후](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/Rear.png) · [전신](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/Views.png) · [어깨 각도](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/Angles.png) · [연속 베기 비교](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/Slash.png)

이전 착장 보정에서 팔을 내린 자세를 기준으로 어깨 정점을 역회전시켜 T자 자세에서 덧깃이 말리고 등판이 소매에 가렸다. 상의와 소매를 다시 만들고 덧깃에 쇄골과 위팔 가중치를 나눴다. 몸통은 팔에 끌리지 않게 했다. 상의에 4096×2048 색상 맵과 별도 노멀맵을 쓰며 등 구름은 은실 윤곽, 청색 층과 얕은 높이 차로 구분했다. 바지 주름, 장화 가죽, 보호대와 허리띠 은장, 옥과 술의 질감도 조정했다. 플레이어 원본은 유지했다.

Unity 편집 모드에서 저장된 복제본의 팔 각도와 몸통 비틀기 등 9자세를 검사했다. 본과 재질 누락, 비정상 정점은 발견하지 않았다. 표시 삼각형은 149,625개에서 154,062개로 늘었고 활성 스킨 렌더러 24개와 재질 슬롯 25개를 쓴다. 원본과 검토본에 AS_Anime_KC_Double_Slash를 각각 30fps로 93프레임 재생했다. 오른손의 시작점 대비 최대 이동 거리는 두 쪽 모두 약 0.610m다. 비교 사진은 위가 플레이어 원본, 아래가 수정본이다. 근접 사선에서 어깨 덧깃 이음선이 보인다. 필드 Play와 천 물리, 실제 발도 연동은 검증하지 않았다.

재생성은 기존 B05 부품과 Tailored 보정 데이터를 유지한 채 [Brocade](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/)에서 작업한다. 프로젝트 루트 기준 별도 Blender 백그라운드 세션으로 jacket.py와 accessories.py를 실행한다. [상의와 소매 편집본](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Brocade/Jacket.blend)을 확인하고 Unity 편집 모드에서 같은 폴더의 apply.cs.txt를 적용한다. capture.cs.txt와 motion.cs.txt로 자세와 검술 동작을 다시 촬영할 수 있다.

**이전 단계인 청운 남색 B05 착장 보정본** [보정 전후와 뒷모습](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Tailored/Compare.png) · [상체 비교](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Tailored/Detail.png) · [장화 입구 비교](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Tailored/Boots.png) · [굽힘 자세와 측면](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Tailored/Poses.png)

보호대의 좌우 회전 방향을 바로잡았다. 허리띠 폭을 좌우 약 294mm에서 240mm로 줄이고 그 안쪽으로 상의를 맞췄다. 목과 머리 위치는 유지하고 깃을 높였다. 소매와 바지통을 줄이고 장화 입구를 올렸다. 가슴 여밈을 별도 입체 장식으로 만들고 은사, 옥, 버클의 색과 명암을 보정했다. 기존 플레이어 프리팹과 리그는 유지했다.

Unity 편집 모드에서 저장한 복제본의 표시 삼각형은 149,625개다. 기준 자세에서 양팔 보호대의 좌우 대칭 오차는 0mm이고 장화 윗단과 바짓단이 높이 기준 약 39mm 겹친다. 본 누락과 비정상 정점 검사, 팔과 무릎을 굽힌 정지 자세 촬영을 마쳤다. 팔을 들 때 어깨 뒤 은사 일부가 끊겨 보인다. 실제 발도·회피와 천 물리는 검증하지 않았다.

보정본을 재생성할 때는 아래 B05 원본 데이터와 [Tailored](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Tailored/)의 스크립트를 쓴다. 프로젝트 루트에서 별도 Blender 백그라운드 세션으로 material.py를 실행하고 Unity 편집 모드에서 Tailored/apply.cs.txt를 적용한다. 같은 폴더의 capture.cs.txt와 pose.cs.txt로 촬영한다.

**보정 전 남색 B안 개선 6차** [착장 기준](../../ArtSource/Cheongun/drafts/Cheongun_B_Fusion_05.png) · [8종 비교](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Review.png) · [방향별 PNG](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Tripo/) · [지시문](../../ArtSource/Cheongun/Equipment/Cloud_B_05/prompts.json)

[기존 착장과 비교](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Compare.png) · [4방향](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Views.png) · [상체](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Detail.png) · [팔·다리 굽힘](../../ArtSource/Cheongun/Equipment/Cloud_B_05/Poses.png)

Tripo HD 3.1 8종을 GLB로 보관했다. [작업 ID](../../ArtSource/Cheongun/Equipment/Cloud_B_05/tripo.json) · [면 수](../../ArtSource/Cheongun/Equipment/Cloud_B_05/topology.json). source.py로 Source.blend를 만들고 fit.py로 겹치는 면을 정리하고 부품별로 감량해 Fitted.blend와 2K 색상 맵을 만들었다. normal.ps1은 원본 노멀맵을 추출한다. 최종 피팅 보정과 71개 본 연결은 apply.cs.txt에서 하므로 Unity 복제본이 최종 비교 기준이다. 장화와 보호대는 좌우로 복제했다. 원래 머리·피부·환도·칼집과 플레이어 연결은 유지했다.

capture.cs.txt와 pose.cs.txt로 Unity 편집 모드에서 촬영했다. 실제 표시 삼각형은 기존 147,985개, 복제본 147,893개다. 노리개와 밑단은 하체 가중치로 움직이고 기존 긴 옷 전용 물리는 껐다. 굽힘 자세에서 노리개가 허벅지에 묻히던 현상을 줄였다. 어깨와 은색 테두리의 근접 마감, 실제 발도·회피 시 간섭 및 천 움직임은 추가 검수 대상이다. 필드 Play는 하지 않았다.

**이전 후보인 백색 무복 F-1 2차** [기준 원화](../../ArtSource/Cheongun/drafts/Cheongun_F1_Refined_02.png) · [착장 4면도](../../ArtSource/Cheongun/Equipment/Cloud_F1_02/Wear_4Views.png) · [의상 단독 4면도](../../ArtSource/Cheongun/Equipment/Cloud_F1_02/Outfit_4Views.png) · [입력 순서와 지시문](../../ArtSource/Cheongun/Equipment/Cloud_F1_02/prompts.json)

기존 머리·몸체·손·리그와 환도·칼집은 유지한다. 허리와 옆트임을 보이기 위해 무기와 패용끈은 두 시트에서 생략했다. 착용자 왼쪽 가슴에 구름, 오른쪽에 고름과 옥 장식을 둔다. 승인 후 부품별 Tripo 입력을 준비하고 기존 몸체에 맞춘다. 신규 의상 3D 생성과 Unity 적용은 아직 진행하지 않았다.

2026-12-27 **눈 감기와 목 수정본 Unity 반영. 사용자 테스트 대기.**

[정면 착장](../../ArtSource/Cheongun/Closed1.png) · [사선 착장](../../ArtSource/Cheongun/Closed4.png) · [눈 감기](../../ArtSource/Cheongun/Blink_sheet.png) · [헤드 편집본](../../ArtSource/Cheongun/Cheongun.blend) · [원화](../../ArtSource/Cheongun/00_reference/source.png)

- [기본 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)은 HD/InkFace.asset 및 InkFace.mat을 사용한다. 눈을 뜬 얼굴은 유지하고 Eye_Blink에서 속눈썹의 굴곡과 위쪽 주름을 완화했다. 목이 가장 가늘던 부위를 좌우로 각각 최대 3.67mm 넓히고 턱 그림자를 짧고 부드럽게 조정했다. 기존 모발과 가중치는 유지했다.
- Unity 재임포트 후 UV 4세트, 인덱스, 본 가중치와 바인드 포즈, 감기 키를 대조했다. 정규 착장 147,985삼각형, 9자세에서 635,778개 표본이 표시 영역 안에 있었다. 자동 눈 감기 7회, 정면과 사선에서 완전히 감았을 때 안구 노출 0픽셀. Blender 5.2 저장본을 다시 열어 기본형과 눈 감기 각각 24,473개 정점을 대조했다.
- 이번 검증은 Unity 편집 모드에서 진행했다. 전투 중 옷깃과 넓어진 목의 간섭, 목덜미 안쪽 모발의 기존 자체 교차는 필드 확인이 필요하다.
