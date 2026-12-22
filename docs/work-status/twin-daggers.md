# 월영(Woryeong) · 사막 부족 쌍단검 암살자

[동료 등록과 출전 검증](party-seven.md) · ID 17 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)

## 현재 상태

**6단계 Humanoid T14 작업 정본 등록 · 의상 물리 반영 · 사용자 테스트 대기.** [월드와 아트 위키](../wiki/world-art.md) · [제작 기준](../../.claude/skills/uplayground-character-production/references/resources.md) · [T14 검수 보고서](evidence/twin-daggers/T14/index.html)

- 확정 이름은 **월영(Woryeong)**이다. Unity 검수 프리팹과 T14 보존본의 파일명은 Woryeong.prefab, 루트 이름은 Woryeong이다. 기존 GUID e1f1133de183d9841843416fde97a5ca를 유지했다. TwinDaggers는 제작 폴더와 원본 파일의 식별자로 유지한다.
- 외형 기준은 사용자 확정 [착의 r07](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend)과 [20구도 비교](../../ArtSource/TwinDaggers/Modular/04_review/lite07/index.html)다. [헤어 단독 r04](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r04_Hair04.blend)도 유지한다.
- 다음 작업은 [T14 Blender 작업본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T14/TwinDaggers_T14.blend)과 [Unity 보존본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T14/Canonical/)의 사본에서 시작한다. [검수 프리팹](../../Assets/08.Models/Characters/TwinDaggers/Woryeong.prefab)은 T13과 같은 FBX에 [별도 의상 메시](../../Assets/08.Models/Characters/TwinDaggers/Outfit_Hem.asset)를 연결한다. FBX만으로는 T14가 복원되지 않는다. 실제 플레이어 교체는 미수행이다.
- 강공격 F204~212의 오른쪽 자락과 허리띠, 달리기 무릎을 우선 보정한다. 후속 후보 hemTurn의 자락 간 겹침을 같은 구도에서 확인한 뒤 물리 켬·끔을 재측정한다. TPS에서 어깨·두건 간섭, 접지, 장비 중복과 타격 판정, 중단 복귀 및 사용자 외형 확인이 남았다.

## 6단계 Humanoid T14

[검수 보고서와 원자료](evidence/twin-daggers/T14/index.html) · [정본 SHA-256 목록](evidence/twin-daggers/T14/SHA256.txt) · [저장 절차](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T14/Install.cs.txt) · [재로드 검사](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T14/Verify.cs.txt) · [물리 측정 조건](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T14/Capture.cs.txt)

검수 프리팹, 의상 메시, FBX와 각각의 메타 파일을 Canonical에 보존했다. ArtSource와 Assets/08.Models는 Git 추적 밖이다. 저장소 기준 경로로 작성한 해시 목록에는 모델 폴더의 재질·텍스처와 메타 파일도 포함했다. T14/T13 폴더는 적용 전 백업이다.

기존 Unity 재로드 기록에서 Humanoid 51본, MeshCloth 1개, BoneSpring 3개, 충돌체 5개와 의상 선택 위치 오차 0을 확인했다. 기존 281프레임 CSV를 재집계한 결과 바지와 자락 교차는 기본 스키닝 281프레임, 보정 스키닝 83프레임, 초기 물리 구동 216프레임이다. hemTurn은 해당 교차와 양쪽 단검·의상 교차가 검출되지 않았으나 양옆과 뒤 자락은 전 구간 겹쳤다. 이 후보는 정본에서 제외했다. 60fps 첫 시도는 인덱스 오류로 중단됐고 별도 562개 표본의 교차는 미검증이다. 이번 기록에서는 Unity를 다시 실행하지 않았다.

## 6단계 Humanoid T13

[양손 파지 전후 9장과 측정](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/index.html) · [쌍검 영상](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/DualBlade.mp4) · [T13 작업본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/TwinDaggers_T13.blend) · [검수 프리팹](../../Assets/08.Models/Characters/TwinDaggers/Woryeong.prefab). r07 SHA-256 일치. T12 사본에서 작업했고 기존 검수 FBX와 Avatar 설정만 교체했다. 플레이어·장비·공용 클립은 유지했다.

- [Blender 보정](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/grip.py)은 T12 입력, 마지막 인수 100으로 실행한다. 장갑 중심을 손목 쪽으로 최대 19mm 보정하고 팔뚝부터 회전을 분산했다. 왼손 100°와 추가 기울기 −20°, 오른손 78°를 장갑·단검·소켓·칼끝에 함께 적용했다. 손가락별 파지 애니메이션은 없고 쥔 장갑 형태를 사용한다. [임포트 설정](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/Import.cs.txt)은 이 모델의 팔·손목 근육 범위를 조정하므로 다른 무기와 실제 판정은 별도 확인이 필요하다.
- [Unity 고정 카메라](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/Capture.cs.txt)에서 기존 쌍검 6클립과 중단 혼합을 Foot IK 켬, 천 물리 끔으로 재생했다. 30fps 281프레임 재디코딩과 비교 컷 9쌍 확인. 유효 Humanoid 51본, humanScale 1.022744, 스킨 13개, 정점 92,615개, 79,669삼각형, 재질 10종 14슬롯.
- [Unity 본 변환](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/Markers.cs.txt)으로 [Blender 스킨 교차 검사](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/pose.py)를 재현했다. 인수는 done이다. 왼손 99° 후보에서 두건과 겹치던 163·200·256프레임을 포함해 최종 양쪽 단검과 각 10개 대상의 [교차 검출](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/doneHits.csv)은 0/281이다. [손목과 소켓 거리](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/markers.csv) 변화는 0.002mm 미만이다. 대기 17프레임 칼끝 높이는 소켓 대비 왼쪽 +3mm, 오른쪽 +83mm다.
- 골반·척추·가슴·목·머리 기준 위치를 함께 보정했다. [Yura와 같은 걷기 한 주기](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/chain.csv)에서 평균 숙임은 19.86° → 13.71°(Yura 10.84°), 루트 기준 머리 회전 폭은 2.95° → 4.31°(Yura 5.86°)다. 달리기 숙임은 21.44°로 Yura 14.41°보다 크다.
- 앞자락이 양쪽 허벅지를 따라가는 비율을 조정했다. 무릎과 천, 어깨와 두건 간섭은 추가 검수 대상이다. 대기 밑창 높이 +13~43mm, 걷기 최저 −1.6mm다. 공유 Editor에서 별도 Play 세션이 실행 중이라 격리 Play는 미수행했다. KCC·지형 접지, 실제 쌍검 중복과 타격 판정, MagicaCloth, TPS 시점과 사용자 테스트 대기다.

## 6단계 Humanoid T12

[머리 고정감 정밀 검토](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/Rig/index.html) · [Yura와 고정 카메라 비교](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/Rig/Fixed.mp4) · [측정 코드](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T12/Chain.cs.txt). T12 변경 없이 검토했다. 이전 영상은 머리를 추적하고 1초에서 대기와 별도 걷기를 바로 붙였다. 걷기 한 주기에서 머리의 상하 이동은 37mm, 목 기준 머리 회전 폭은 Yura와 같은 6.93°다. 루트 기준 머리 회전 폭은 Yura 5.86°, T12 2.95°이며 평균 숙임은 10.84°와 19.86°다. 필수 매핑 누락이나 얼굴 스킨 정지는 없었다. 임시 Avatar의 목 위치만 20mm 뒤로 이동하면 걷기 숙임은 줄지만 달리기 회전 폭도 줄어 적용하지 않았다. 골반부터 목까지의 기준 자세와 회전축을 함께 검토할 필요가 있다.

[목과 목도리 전후 비교](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/index.html) · [상반신 영상](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/Neck.mp4) · [T12 작업본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T12/TwinDaggers_T12.blend) · [보정 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T12/neck.py) · [검수 프리팹](../../Assets/08.Models/Characters/TwinDaggers/Woryeong.prefab). r07 해시와 T11 작업본 보존. 같은 FBX 경로와 GUID를 유지했다.

목 전체가 머리를 따라가던 스킨을 머리·목·가슴에 나눠 연결하고 목 밑동을 넓혔다. 목도리 앞주름을 턱 쪽으로 올리고 땋은 머리 쪽은 보정량을 줄였다. 대기 17프레임에서 턱과 목도리 사이의 세로 간격은 약 60 → 25px다. 640×540 원본의 x=313 기준이다. Unity 동일 조건 7시점의 전후 본 좌표가 일치한다. 첫 빈 프레임은 비교에서 제외하고 영상은 첫 두 프레임을 다시 촬영해 30fps 281프레임 재디코딩을 확인했다. 목 본 길이 86mm, 유효 Avatar 51본, humanScale 1.022744다.

T 자세 정점 가중치 정규화 통과. 두건과 머리·헤어·의상은 각각 교차 0쌍, 기존 몸체 교차 35쌍은 동일하다. 강공격 시 두건 안쪽과 어깨, 무릎·앞자락 간섭, 실전 물리·타격과 TPS는 사용자 테스트 대기다.

## 6단계 Humanoid T11

[Unity 비교 8장과 피부색 전후](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T11/index.html) · [작업본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/TwinDaggers_T11.blend) · [검수 프리팹](../../Assets/08.Models/Characters/TwinDaggers/Woryeong.prefab). r07 해시 보존. T10 영상과 좌표는 이전 상태다. FBX·재질 참조 GUID와 프리팹을 유지했다.

- [리그](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/rig11.py)에서 조립 당시 손목의 두 회전을 풀어 장갑과 단검을 함께 정렬했다. 사진에서 아래로 향한 칼끝을 위로 돌리는 것으로 해석했다. FBX 왕복 후 13개 메시 79,669삼각형, T 자세 양 단검과 각각의 장갑·몸체·의상 간 교차 0쌍이다.
- [피부색](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/skin11.py)은 첫 이미지 노드에서 누락된 몸체 보정과 목 경계색을 포함해 body0·head0을 다시 구웠다. 방향별 음영은 제외했다. [Avatar](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/Avatar11.cs.txt)의 양팔·손·소켓·칼끝 기준 8개를 동기화했다. 유효 Humanoid 51본, humanScale 1.022744다.
- [Unity 프리뷰](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/Review11.cs.txt)에서 FBX와 검수 프리팹 재질로 공용 쌍검 8시점을 확인했다. 대기 17프레임의 칼끝은 손잡이보다 왼쪽 75mm, 오른쪽 42mm 높다. 무릎 관통은 남았다. 실제 장비·판정·천 물리와 T11 사용자 검수 대기.

## 6단계 Humanoid T10

**검수용 제작본 · 실전 물리와 사용자 테스트 대기.** 사용자 확정 외형은 아래 r07이다. [T10 작업본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/TwinDaggers_T10.blend) · [전후 비교와 궤적](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/index.html) · [쌍검 30fps 영상](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/DualBlade.mp4) · [좌표](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/review.csv) · [검수 프리팹](../../Assets/08.Models/Characters/TwinDaggers/Woryeong.prefab) · [FBX](../../Assets/08.Models/Characters/TwinDaggers/TwinDaggers.fbx). ArtSource와 모델은 로컬 보존 대상이다. 프리팹 GUID는 `e1f1133de183d9841843416fde97a5ca`, FBX는 `7b51ddd4524180a478eb880b1c7ee35a`다. 실제 플레이어와 장비·모션 데이터는 변경하지 않았다.

- 원본과 Source.blend 사본의 SHA-256이 r07과 일치한다. [리그 생성](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/rig10.py)에서 마스크와 팔꿈치 키를 평가하고 부모 분리 전 행렬을 보관했다. 반전된 장화·장갑·단검의 면 방향, 오른쪽 단검의 왼손 중복, 앞자락의 좌우 늘어짐을 수정했다. [베이크](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/bake.py)는 광원 음영을 제외한 색상 12장과 노멀 6장이다. 실제 Unity 스킨 13개, 정점 92,582개, 79,669삼각형, URP Lit 10종 14슬롯이다. Blender의 절차적 거칠기는 재질별 평균으로 근사했다.
- Avatar 유효, Humanoid 51본, humanScale 1.022771이다. 양 단검과 칼집은 각 소켓 가중치 1을 확인했다. 손가락 본은 매핑했으나 쥔 장갑 형상은 손에 고정했다. 독립 손가락 동작과 장비 교체는 남았다. 머리·스카프·옷자락 BoneSpring 5개는 프리팹에서 참조만 확인했다.
- [Yura 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Yura.asset)의 기본 무기 14와 [쌍검 세트](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_DualBladeAnimationSet.asset)의 [AbilitySet](../../Assets/10.Datas/Ability/Migrated/PlayerDualBladeAttackData/AbilitySet_PlayerDualBladeAttackData.asset)을 대조했다. DualBlade.Light.00 → Attack_1 → Combo01_1, DualBlade.Heavy.00 → HeavyAttack_1 → Combo04_1이다. [Yura 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Yura.prefab)과 동일 시간의 대기·걷기·달리기·방어·일반·강공격·중단 혼합을 [Unity 프리뷰](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/Capture.cs.txt)에서 비교했다. 걷기는 별도 보조 클립이다. 30fps 281프레임 재디코딩, 양쪽 화면 누락 검사 통과. CSV는 프레임 다음에 Yura와 대상 순으로 좌우 다리 각 4점, 양손·소켓·칼끝 각 2점, 땋은 머리 1점의 XYZ, 마지막에 대상 장화 2개의 최저 Y를 기록한다. 없는 표식은 0이다.
- 일반 공격 169프레임의 안쪽 면 노출은 의상 뒷면 제거로 개선했다. 같은 조건의 전후 좌표 차이는 0이다. 무릎과 앞자락 관통은 남았다. 양손과 소켓 거리 변화는 최대 0.002mm 미만이다. 대기 밑창 높이 +13~29mm, 걷기 최저 −2mm, 달리기 오른발 최저점 전후 2프레임의 설정 속도 대비 후방 이동 추정 67mm다. 실제 지형 접지와 구분한다.
- 공유 Editor에서 다른 캐릭터 임포트·검수가 병행되고 MCP 응답이 간헐적으로 끊겨 Play 진입을 보류했다. 다음은 격리 Play에서 실제 쌍검과 내장 단검 중복을 방지하고 KCC·지형 IK·MagicaCloth 켬/끔, 좌우 급회전·급정지, 판정과 칼끝, 피격 중단·복귀를 대조한다. 두건·땋은 머리와 어깨의 간섭, 팔과 얼굴 색, 무릎 관통과 뒤쪽 면은 실제 TPS에서 재검수한다. 사용자 외형 인수와 플레이어 발급 전이다.

## 표면과 재질 r07

**사용자 확정 정본**은 [TwinDaggers_A_Lite07.blend](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend)다. 착의 A 자세와 Blender 재질을 포함한다. 20구도 비교의 오른쪽이 기준이며 아래 r06 이전 기록은 제작 이력이다. SHA-256은 `9644AD507D43EB4CDA8939A8C49BD1D665AA5AA6D48B480C968C4F69E508E3D6`이다.

[6단계 리그와 게임 검수 요청문](twin-daggers-stage6.md)을 기준으로 진행했다. 정본을 덮어쓰는 `finish07.py`와 비교 렌더 생성기는 원래 출력 경로로 재실행하지 않는다. 별도 사본에서 시작한다.

[20구도 전후 비교](../../ArtSource/TwinDaggers/Modular/04_review/lite07/index.html) · [Blender 수정본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend) · [부품별 검사와 해시](../../ArtSource/TwinDaggers/Modular/04_review/lite07/metrics.json) · [재질·메시 처리](../../ArtSource/TwinDaggers/Modular/02_blender/finish07.py) · [렌더](../../ArtSource/TwinDaggers/Modular/02_blender/finish07_views.py)

경량 r06을 유지하고 사본에서 13개 평가 메시와 12개 재질을 검사했다. 좌표가 같은 모서리에 두 면이 만날 때 면 사이 각도가 35° 미만이고 양쪽 끝 중 하나에서 법선 차이가 12° 초과인 경계는 2,371 → 94개다. 이 중 45° 초과는 906 → 25개다. 25개는 단검 17개, 헤어 6개, 의상 2개다. 날·재질 경계·법선 방향이 크게 다른 모서리를 일괄 평탄화하지 않았다. 세 면 이상 만나는 모서리는 이 지표에서 제외한다. 이 값은 시각적 결함 수와 다르다.

양팔에 ‘착의 팔꿈치 윤곽’ 셰이프 키를 추가해 장갑에서 8mm 이내는 고정하고 979개 정점을 최대 2.40mm 보정했다. 중심 구간에서 면 사이 각도의 95백분위는 27.25° → 17.77°다. 다른 12개 메시의 정점·삼각형·UV 해시는 동일하다. 저장 후 재검사에서 총 79,669삼각형, 중복·극소 삼각형 각각 0개, 기존 머리·헤어 1,255쌍 외 부품 교차 0건이다.

2K 색상 지도 10장과 1K 복부 명암의 원본은 유지했다. 네 방향의 주변 색과 비교해 대비를 제한적으로 높였다. 두건과 의상은 직물 결, 장화·장갑·칼집은 가죽 잔결, 단검은 금속 반사를 적용했다. 손목 피부는 이미지가 없는 기존 색상 재질을 유지했다. Blender 노드 기반으로 실제 이미지 해상도는 동일하다. 정지 외형은 사용자 확정. Unity용 베이크·리깅·전투 동작·성능은 미검증이다.

## 경량 r06

[수정 전후 5구도](../../ArtSource/TwinDaggers/Modular/04_review/lite06/index.html) · [경량 고정본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite06.blend) · [검사값](../../ArtSource/TwinDaggers/Modular/04_review/lite06/metrics.json) · [수정과 검사](../../ArtSource/TwinDaggers/Modular/02_blender/lite06.py) · [렌더](../../ArtSource/TwinDaggers/Modular/02_blender/lite06_views.py)

r05 고정본의 사본에서 헤어 중복 면 6개를 제거했다. 중복을 제외한 삼각형 좌표 집합은 동일하다. 겹침 해소로 한 면만 사용하는 위치 기준 모서리는 2,685 → 2,689개다. 허리 장식은 일직선에 놓인 네 점과 인접 면을 다시 연결하고 UV를 보간했다. 의상의 열린 경계 모서리는 421개로 유지했다. 원본과 r05 편집본은 그대로 두었다.

저장 후 다시 열어 13개 평가 메시에서 좌표 기준 중복 삼각형과 면적 5×10⁻¹³㎡ 미만 삼각형이 각각 0개임을 확인했다. 무기 포함 79,669삼각형, 정점 50,547개다. 머리·헤어의 기존 교차 면 쌍 1,255개 외 다른 부품 교차는 없다. 두건을 숨긴 정수리와 허리 확대 렌더에서 새로운 틈이나 음영 이상은 보이지 않았다. 사용자 외형 검수 대기. 리깅·Unity 동작은 미검증이다.

## 경량 r05

[전후 렌더 16쌍과 면 구성 2쌍](../../ArtSource/TwinDaggers/Modular/04_review/lite05/index.html) · [경량 고정본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite05.blend) · [편집본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite05_Edit.blend) · [측정값과 파일 해시](../../ArtSource/TwinDaggers/Modular/04_review/lite05/metrics.json) · [감량·검사](../../ArtSource/TwinDaggers/Modular/02_blender/lite05.py) · [렌더](../../ArtSource/TwinDaggers/Modular/02_blender/lite05_views.py)

요청한 7만~8만은 Blender 착의 마스크 적용 후 쌍단검·칼집 포함 13개 메시의 삼각형 수로 집계했다. r04 대비 삼각형 201,849 → 79,675개(60.5% 감소), 정점 114,564 → 50,559개다. 헤어 정본과 착의 원본은 보존했다. 얼굴·몸체를 유지하고 나머지 11개 부품의 감량 설정을 편집본에 남겼다. 고정본은 이 11개의 현재 맞춤 형상에 감량을 적용했다. 두 파일을 다시 열어 정점 위치, 삼각형 수, 재질·UV 레이어 이름, 텍스처 내장을 확인했다.

r04 정점에서 대응 표면까지 부품별 거리의 95백분위는 최대 1.074mm, 최댓값은 장화 2.2951mm다. 임시 가중치로 팔꿈치·무릎을 45도와 90도로 굽힌 경우에도 최대 2.2951mm였다. 정지 자세에서 머리·헤어 교차 면 쌍은 1,255개이고 나머지 77개 조합에 교차는 없었다. 양손 장갑과 단검의 최단 거리는 각 약 0.464mm다. 헤어 중복 면 6개와 의상의 면적이 거의 없는 삼각형 2개가 남았다. 두건 음영·장화 윤곽은 사용자 검수 대기. 실제 리깅·전투 동작·Unity 성능은 미검증이다.

## 리토폴로지 r04

[전후 렌더 16쌍과 면 구성 2쌍](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/index.html) · [Blender 후보](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_r04_Retopo.blend) · [집계와 표면 거리](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/metrics.json) · [면·굽힘 검사](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/topology.json) · [원본 정점 대응](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/source_indices.npz)

[조형](../../ArtSource/TwinDaggers/Modular/02_blender/retopo04.py) · [검사와 면 구성도](../../ArtSource/TwinDaggers/Modular/02_blender/retopo04_check.py) · [비교 렌더](../../ArtSource/TwinDaggers/Modular/02_blender/retopo04_views.py). 착의 r03을 보존하고 사본에서 의상·두건·장갑·장화·단검·칼집을 국소 감량했다. 모든 셰이프에서 대응하는 공유 모서리를 연결하고 면 모서리별 UV와 분할 법선을 이관했다. 헤어는 삼각형과 위치를 유지했다. 얼굴·몸체는 교체하지 않았다. 파일 SHA-256은 `55D5DF9A17F5F7C31CE7FB7592D5B5AFBF3EAED70BA0E72826D2876C3988A90B`이다.

Blender의 착의 마스크 적용 후 13개 메시 합계는 정점 205,660 → 114,564개, 삼각형 220,989 → 201,849개, 사각형 0 → 26,849개다. 사각형은 삼각형 환산 합계에 포함된다. UV·법선 분리 전 수치다. 검은 매화 Lite25의 Unity 표시 삼각형 71,567개는 별도 캐릭터의 참고값이며 TwinDaggers 예산은 미확정이다.

재개방 후 원본 정점에서 후보 표면까지 부품별 95백분위 최댓값 0.323mm, 최대 0.647mm는 장화에서 측정했다. 역방향은 후보 삼각형 중심 기준 최대 0.638mm다. 셰이프 0·중간·최대와 착의 조합에서 대응 정점 좌표를 대조했다. 팔꿈치와 무릎의 임시 선형 혼합 45·90도 시험 중 최대 차이는 0.648mm였다. 처음 3mm를 넘던 구간은 보호 범위를 넓혔다. 머리와 헤어의 기존 교차 1,606쌍을 제외한 77개 조합 교차 0건, 양손 파지와 칼집 상단 간격은 각각 1mm 미만이다.

재구성한 11개 메시의 위치 기준 경계·비정상 모서리·퇴화면·중복면 수는 증가하지 않았다. 기존의 면적이 거의 없는 삼각형 18개, 헤어의 같은 위치 중복면 6개와 비정상 모서리는 남아 있다. 얼굴 3방향·전신·장비를 정지 렌더로 대조했고 HTML의 PNG 32장 압축 해제, SVG 4장 포함과 모의 전환 검사를 확인했다. 미술 판정은 사용자 검수 대기. 실제 Humanoid 리깅·공용 모션·물리, Unity 분할 정점과 성능은 미검증이다.

## 착의 r03

[21구도 전후 비교 HTML](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/index.html) · [전신](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/overview.jpg) · [뒤 어깨·파지·칼집 비교](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/compare.jpg) · [Blender A 자세](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_r03.blend) · [조형과 검사 코드](../../ArtSource/TwinDaggers/Modular/02_blender/assembly03.py) · [부품별 검사값](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/checks.json)

3단계에서 r02 사본의 목 아래와 상의 깃, 등판 위 목도리 주름, 팔토시와 장화 입구를 맞췄다. 어깨·겨드랑이의 옷 안쪽 피부는 착의 마스크로 가렸다. 땋은 머리를 목도리에 가깝게 놓았다. 목 뒤가 보이던 사선에서 목도리로 틈을 덮은 것을 확인했다. 헤어 r04 정본과 착의 r02 원본은 보존했다.

4단계에서 양손 장갑의 손가락을 손잡이에 감고 손목 각도에 맞춰 칼날을 바깥쪽으로 돌렸다. 칼집 두 개의 고리를 허리띠에 맞췄다. 단검은 각 장갑에, 칼집은 의상에 부모 연결했다. Blender 재개방 후 장갑 정점과 단검 표면 간 최소 거리는 양쪽 0.464mm, 칼집 상단 정점과 의상 표면 간 최소 거리는 0.493mm와 0.560mm다.

착의 마스크와 셰이프 키 적용 후 13개 메시의 서로 다른 조합 78개를 검사했다. 몸체와 상의 734쌍, 장갑과 단검 각각 961쌍, 의상과 칼집 838·1,118쌍을 포함해 의상·장비 관련 교차는 0쌍이다. 두피와 헤어의 기존 1,606쌍은 그대로다. 정면·사선·후면과 부위별 정지 렌더를 대조했다. HTML 내장 PNG 42장 압축 해제, 전환 스크립트 구문과 모의 버튼·방향키 검사 통과. 착의본 SHA-256은 `337B2C8018068F517FD913DA78D401FE23F8F7C061A268C24C7F10B04677C71F`이다.

정지 조형 사용자 검수 대기. 단일 메시 내부 교차, 리깅 후 손가락 변형·발도와 수납·동작 간섭 및 Unity 플레이는 미검증이다.

## 착의 r02

[착의 검토 HTML](../../ArtSource/TwinDaggers/Modular/04_review/assembly02/index.html) · [전신 6방향](../../ArtSource/TwinDaggers/Modular/04_review/assembly02/overview.jpg) · [Blender A 자세](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_r02.blend) · [조립 코드](../../ArtSource/TwinDaggers/Modular/02_blender/assembly02.py)

헤어 r04 정본 사본에 착의 r01의 두건·목도리·전투복·장갑·장화·쌍단검·칼집을 결합했다. 몸체 A 자세와 두건 여유, 오른쪽 어깨 앞으로 넘긴 묶음은 셰이프 키로 분리했다. 뒤 어깨와 팔토시 경계를 맞추고 칼집을 허리 쪽으로 이동했다. 두 입력 해시는 그대로이며 착의본 SHA-256은 `D1AB14AAD787EED1CCBA1652C337F77133AEEBC70A390E3E82C75C31F82FBD24`이다.

Blender 재개방 시 메시 13개, 몸체·얼굴·헤어 기본 정점 일치와 파일 텍스처 내장을 확인했다. A 자세에서 헤어와 두건, 헤어와 전투복, 얼굴과 두건, 몸체와 두건 사이 교차는 각 0쌍이다. 몸체와 상의는 어깨·겨드랑이 부근에 교차 734면 쌍이 남았다. 전신 6방향과 세부 6장 렌더, HTML 내장 PNG 12개 및 스크립트 구문 확인. 측면의 묶음과 목도리 사이 여유, 겨드랑이 경계, 파지와 칼집 고정은 사용자 검수 대기. 리깅·동작·Unity 검증 전이다.

## 헤어 r04

**사용자 확정 정본은 헤어 r04다.** 이후 헤어 조정과 두건 피팅은 아래 Blender 정본의 사본에서 시작한다. 기본 몸체 r04의 기존 헤어와 헤어 r02·r03은 비교 이력으로 보존한다.

[정면 중심선과 5방향 비교 HTML](../../ArtSource/TwinDaggers/Modular/04_review/hair04/index.html) · [정면](../../ArtSource/TwinDaggers/Modular/04_review/hair04/front.png) · [Blender 헤어 정본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r04_Hair04.blend) · [조형 코드](../../ArtSource/TwinDaggers/Modular/02_blender/hair04.py)

정본 SHA-256은 `75FA3D85AFD8087186E8CE1DE5D8F7EBE5D425088AA95F275D5FFA59AD74C37C`이다.

사용자 정면 표시를 따라 r03 사본에서 정수리와 앞 가르마를 미간 중심에 맞췄다. 윗머리만 수직축 기준 최대 9.6도 회전하고 가르마 위치를 보정했다. 재개방 후 얼굴·몸체 정점과 헤어 부모 연결을 확인했다. 동일 구도 5방향 렌더를 대조하고 HTML 내장 PNG 10장의 크기와 스크립트 구문을 검사했다. 확정 범위는 헤어 정지 조형이다. 두건 피팅·동작·Unity 적용은 미검증이다.

## 헤어 r03

[정면](../../ArtSource/TwinDaggers/Modular/04_review/hair03/front.png) · [사선](../../ArtSource/TwinDaggers/Modular/04_review/hair03/turn.png) · [비교 사진](../../ArtSource/TwinDaggers/Modular/04_review/hair03/compare.jpg) · [Blender 사본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r04_Hair03.blend) · [조형 코드](../../ArtSource/TwinDaggers/Modular/02_blender/hair03.py)

r02 사본에서 정면 기준 윗머리를 반시계로 4.5도 돌리고 화면 오른쪽 옆머리를 귀 쪽으로 모았다. 뒷목 아래 묶음은 유지했다. 재개방 후 얼굴·몸체 정점 일치와 머리 연결을 확인했다. 비교 사진 첫 줄은 기존 정면, 수정 정면, 수정 사선 순이며 아래는 수정 양측면과 후면이다. 정지 조형 사용자 검수 대기. 동작 및 Unity 미검증.

## 헤어 r02

[헤어 4면도·연결 전후 6쌍·단독 렌더 3장 HTML](../../ArtSource/TwinDaggers/Modular/04_review/hair02/index.html)

[헤어 단독 4면도](../../ArtSource/TwinDaggers/Modular/00_reference/hair02/sheet.png) · [입력 기록](../../ArtSource/TwinDaggers/Modular/00_reference/hair02/input.json)

r01에서 빠진 왼쪽을 향한 측면의 묶음을 복원하고, 세 곳의 청록 장식과 뒷머리 땋은 결을 강조했다. 후면 원화의 묶음은 중앙으로 치우쳐 있어 피팅은 정면 기준으로 캐릭터 오른쪽을 따른다.

[Tripo GLB](../../ArtSource/TwinDaggers/Modular/01_tripo/hair02/hair.glb) · [해시](../../ArtSource/TwinDaggers/Modular/01_tripo/hair02/sha256.txt) · [연결본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r04_Hair02.blend) · [피팅 코드](../../ArtSource/TwinDaggers/Modular/02_blender/hair02.py) · [전후 비교](../../ArtSource/TwinDaggers/Modular/04_review/hair02/compare.jpg)

Nexus v2 생성과 내보내기 성공. 모델 `01a29699-13da-7190-8d2e-e623596a6c03`, 내보내기 작업 `01a29699-1ea1-7126-8f37-61c68bab8953`, 결과 `01a29699-2f2b-7aba-887a-11d2083f0b38`. 기존 조립기가 읽지 않도록 GLB는 별도 하위 폴더에 보존했다.

r04 사본에서 기존 헤어와 보조 다발을 교체해 head 자식으로 연결했다. 시야를 가리던 앞머리를 올리고 묶음을 오른쪽 등 뒤로 옮겼다. 측면의 청록 번짐은 윗머리 전용 Blender 재질로 보정했다. 동일 조명과 카메라의 비교표는 1·3행이 기존, 2·4행이 변경, 마지막이 헤어 단독이다.

재개방 시 얼굴·몸체 정점 일치, UV와 2048×2048 내장 이미지, 34,828정점과 34,503면 확인. 정지 상태 몸체 교차 0쌍. 두피를 포함한 head 교차 1,187면 쌍이 남아 귀 주변 가닥과 고개 회전 간섭은 후속 검수 대상이다. 착의 r01과 r04 원본 보존. 두건·리깅·물리·Unity 미적용, 사용자 미술 검수 대기.

## 기본 몸체 r04

[모발 조형과 결 전후 6쌍](../../ArtSource/TwinDaggers/Modular/04_review/base04/index.html) · [Blender 사본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r04.blend) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base04.py)

정면에서 화면 오른쪽 윗머리를 부풀리고 귀 앞뒤의 꺾임을 완화했다. 뒤통수부터 땋은 머리까지 피부가 비치던 틈을 덮고 머리끈 쪽으로 모았다. 새 다발 24개에 전용 1024×1024 결 텍스처를 입혔다. 기존 헤어의 명암 경계만 완화하고 원본 이미지와 얼굴·피부 재질은 유지했다.

r03 해시 보존, 새 메시 유효성 및 좌표 검사 통과. r04 재개방 후 내장 텍스처와 정면·사선·측후면 렌더 확인. 비교 HTML 이미지 12장 디코딩과 자바스크립트 구문 검사 통과. r04 SHA-256은 `51B6ED545CC6F7A088617A7DD5BBC0D3CAA2FA4365A9033D9006484919CD3B90`이다. 정지 조형 사용자 검수 대기. 두건 피팅과 고개 회전 중 귀·뺨·목 간섭, Unity 검증은 미수행이다.

## 기본 몸체 r03

[헤어 전후 5쌍](../../ArtSource/TwinDaggers/Modular/04_review/base03/index.html) · [Blender 사본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r03.blend) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base03.py)

가르마를 중심 쪽으로 옮기고 정면에서 화면 왼쪽 윗머리를 둥글게 올렸다. 모발 세 다발을 더해 관자놀이까지 연결했다. 얼굴·피부 재질은 유지했으며 기존 헤어의 높이 1.49m 아래 정점은 변경 없음. 정면·양쪽 사선·측면·뒤 사선 렌더와 HTML 내장 PNG 10장을 확인했다. 사용자 검수 대기. 착의·동작은 미검증이다. r03 SHA-256은 `AA3150EA4AA786AD83E368CD61BC1FFA439E147428239B5E186172DA4AB5AC16`이다.

## 기본 몸체 r02

[전후 비교 16장](../../ArtSource/TwinDaggers/Modular/04_review/base02/index.html) · [Blender 사본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r02.blend) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base02.py)

r01의 체형·피부 원본 이미지와 UV를 유지했다. 이마의 어두운 띠를 줄이고 관자놀이와 가르마 주변에 모발 다발 7개를 추가했다. 피부의 세 단계 명암 경계를 완화하고 목 양쪽 메시의 색을 연결했다. r03 비교 중 r02 제작 스크립트가 재실행되어 r02 SHA-256이 `8F132BEF72DB2D28298541AE65216199653873B03CFAEA73EE547CEE7398A86D`에서 `6E936CBF2DBF1B780C036D0DE86931B7E9C1A0102C538DBA169DD1F0939A4AF4`로 변경됐다. 재생성한 13장의 픽셀은 기존 HTML 내장본과 일치하며 PNG는 기존 내장본으로 복원했다.

정면·사선·측면과 전신·뒷목 정지 렌더를 대조했다. Blender 재개방으로 메시 4개와 내장 텍스처, 몸체 셰이프 키 4개를 확인하고 HTML 이미지 16장을 디코딩했다. 측면의 긴 잔머리, 고개 회전 시 볼과 목의 간섭 및 두건 피팅은 후속 확인 대상이다. 사용자 미술 검수 대기. 착의본·Unity 미반영.

## 기본 몸체 r01

[전신과 부분 확대 10장](../../ArtSource/TwinDaggers/Modular/04_review/base01/index.html) · [성인형 T 자세](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r01.blend) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base01.py)

착의 보정에 앞서 적발 창술사 Adult_Base_TPose_r08 사본과 착의 r01의 얼굴·헤어를 결합했다. 두건을 제거하고 두피색과 모발의 폭, 땋은 머리 위치, 몸체의 셀 명암과 목 피부색을 조정했다. 착의본 해시는 유지됐다. 기본 몸체 SHA-256은 `CABD427ADD7D546B772A0A85DFE044D043EDD0DE08D20A018E11E8C05CD6A554`이다.

Blender 재개방으로 메시 3개, 내장 텍스처와 몸체 셰이프 키 4개를 확인했다. HTML의 PNG 10장 디코딩 확인. 뒷목 색 경계가 남고 머리와 몸통은 분리 상태다. 체형 사용자 검수 대기. 목 회전과 헤어 간섭, 리깅 및 Unity는 미검증이다.

## Blender 착의 조립 r01

[사진 11장과 원화 2장](../../ArtSource/TwinDaggers/Modular/04_review/assembly/index.html) · [A 자세 사본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_r01.blend) · [재조립 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/assemble.py). 로컬 ArtSource 보관. 조립본 SHA-256은 `03A313A62B5D8BE2CED536FB9C5C43CB75E629EE01FC579C6C6A9C92FFC90959`이다. 스크립트 재실행은 같은 출력 경로를 사용한다.

적발 창술사 Adult_Base_TPose_r08의 몸체 사본을 사용했다. 팔 각도와 피부색, 착의 가림을 적용하고 Tripo 맨손은 비교용으로 숨겼다. 두건과 머리카락 겹침을 줄이고 장식 위치와 땋은 머리 방향을 조정했다. 장화·장갑·단검은 좌우 배치하고 칼집 두 개는 왼쪽 허리에 뒀다.

Blender 5.2에서 다시 열어 메시 14개와 파일 텍스처 내장을 확인했다. 전신 6방향·얼굴 3방향·장비 2장 정지 렌더 확인, HTML 내장 PNG 13개 디코딩 확인. 사선에서 보이는 뺨의 잔머리와 겨드랑이 안쪽, 손가락과 단검 사이의 틈, 칼집 고정과 수납은 추가 조정 대상이다. 사용자 미술 검수 대기. 리깅·공용 모션·Unity 플레이 검증 전이다.

## Tripo 원본 r01

[원본과 검토 자료 ZIP](../../ArtSource/TwinDaggers/Modular/TwinDaggers-Tripo-r01.zip) · [원화와 GLB 3방향 비교](../../ArtSource/TwinDaggers/Modular/04_review/index.html) · [입력 해시·옵션·작업 ID·출력 해시](../../ArtSource/TwinDaggers/Modular/01_tripo/generation.json)

승인된 24장으로 얼굴·헤어·두건·의상·장화는 4방향, 손·장갑·단검·칼집은 단일 이미지로 생성했다. Smart Mesh Nexus v2, 표준 2K, PBR 끔. 얼굴만 대칭을 사용했다. 생성 9건과 GLB 내보내기 9건 성공. 실제 차감액은 조회 불가다. 파일은 로컬 ArtSource에 있다.

입력 해시와 GLB 2.0 길이, UV, 인덱스 범위, 내장 컬러 이미지 각 2048×2048을 확인했다. Meshopt 압축을 풀어 원본 각 1개씩 총 189,497삼각형을 로컬 렌더로 대조했다. 착의 조립 후의 비용은 별도다. 사선에서 코와 턱이 뾰족해 보이고 두건 안쪽 천이 보인다.

## 부품 원화 r01

[원화와 방향별 PNG 묶음](../../ArtSource/TwinDaggers/Modular/00_reference/TwinDaggers-r01.zip) · [생성 입력과 지시문](../../ArtSource/TwinDaggers/Modular/00_reference/r01/prompts.json) · [착의 조립 기준](../../ArtSource/TwinDaggers/Modular/00_reference/r01/assembly.png). 조립 기준은 기존 Sheet.png 사본이다. 원본과 분리 자료는 로컬 ArtSource에 있다.

- 얼굴·머리카락·두건과 숄·의상·장화는 정면, 화면 왼쪽을 보는 측면, 후면, 반대 측면 순으로 분리했다. 손·장갑과 팔 보호대·단검·칼집은 단일 시점이다. submit01의 24개 PNG와 분할선 양옆의 여백을 확인했다.
- 머리카락 초안의 측면을 수정했다. 조립 시 땋은 머리는 본인 오른쪽 어깨 앞으로 넘긴다. 칼집은 [단검](../../ArtSource/TwinDaggers/Modular/00_reference/r01/dagger.png)의 곡률을 반영한 [별도 시안](../../ArtSource/TwinDaggers/Modular/00_reference/r01/sheath.png)을 좌측 허리에 두 개 배치할 계획이다. 칼날 수납과 손잡이 파지는 3D에서 대조해야 한다.
- 몸체 단독 생성은 이미지 도구의 안전 필터로 차단돼 조립 단계에서 기존 성인형 몸체를 활용했다.

## 전신과 얼굴 기준

[정면·사선 포트레이트](../../ArtSource/TwinDaggers/00_reference/Portrait.png) · [전신 4면도](../../ArtSource/TwinDaggers/00_reference/Sheet.png). 정면부터 화면 왼쪽을 향한 측면, 후면, 반대 측면 순이다. 본인 왼쪽 두건 장식과 오른쪽 어깨의 땋은 머리를 대조했다. 왼쪽 측면 단검집 입구를 후면과 같은 두 개로 수정했다. 칼집은 칼날보다 짧게 그려져 모델링 전에 길이와 곡률 조정이 필요하다.

포트레이트 입력은 전신 시안, 4면도 입력은 포트레이트와 전신 시안 순이며 단검집 보정에는 첫 4면도를 사용했다.

~~~text
Create a finished horizontal 3:2 dual portrait illustration of the EXACT adult desert assassin from reference. Two equally large chest-up portraits on one continuous pale warm gray neutral background. Left perfectly straight front face, right three-quarter turned toward viewer's left, same head size and eye level. Leave visible space over both hood peaks. Faithful identity: sun-warmed brown skin, piercing narrow amber eyes with tiny light points, angular brows, black side bangs, restrained confident closed lips slight smirk. Fully uncovered nose mouth chin, no mask. Sand linen hood worn up with broken brass sun turquoise pin on HER LEFT temple (viewer right in front, visible near side in 3/4), single low black thick braid with turquoise beads over her RIGHT shoulder, frayed ochre mantle with rusty geometric embroidery below chin and midnight tunic. Match original illustration's exquisite fine tinted lines and crisp cel shadow planes, cool soft bounce, gentle upper left daylight. Highly finished game portrait, natural cloth grain, uncluttered. No labels, no border, no text, no weapons.
Wide landscape 2:1 white background professional orthographic model turnaround, EXACTLY FOUR evenly spaced full-length standing illustrations of the SAME adult woman desert assassin, large and clear, from hood tip to boot soles, same scale, aligned at crown waist and feet. Left to right: perfectly straight FRONT, strict profile looking toward screen LEFT, straight BACK, strict opposite profile looking toward screen RIGHT. No perspective. Neutral standing relaxed A stance, boots planted hip width, arms slightly out. First reference locks exact face, uncovered mouth, warm brown skin, amber eyes, hair, sand hood with single turquoise brass sun pin on HER LEFT temple (visible front viewer right and profile facing screen left ONLY), black braid falling forward over her RIGHT shoulder (visible front viewer left and profile facing screen right). Second reference locks entire costume, proportions, paired curved daggers held tips down at sides, dark gloves, leather bracers, sleeveless indigo tunic with gold edged split tails reaching knees, belts with sun buckle in front, two empty leather scabbards side by side on HER LEFT rear hip, charcoal tapered trousers, embossed brown boots. Same outfit in all views, at rest with no wind. Two frayed ochre scarf ends with rust geometric borders hanging down back, ending near belt. Crisp fine tinted linework, cel shadows, fabric and metal details as references. Clear space between figures, all feet and hood tops inside. Only four figures one row, no scenery, no writing, no panels, no extra objects.
Minimal local correction only to this exact wide 2:1 four view sheet. In the SECOND figure from left, facing screen left, at the rear hip just behind the elbow, there are three small brown leather tubes. Remove the extra uppermost opening. Draw exactly TWO parallel dark brown leather scabbards with exactly TWO open rims at the same height side by side, matching the back view. Preserve the entire rest of the picture as exactly as possible, including every pose, detail, face, sidedness, scale and whitespace, four full figures on white, hood peaks and soles completely inside.
~~~

[전신 시안 1종](../../ArtSource/TwinDaggers/00_reference/Desert.png) · 사용자 미술 검수 대기. 첨부 그림과 프로젝트 화풍으로 얼굴 기준을 잡고 사막 복식과 낮게 땋은 머리로 변경했다. 가리개가 있던 시안과 대조해 코와 입이 드러나고 두건과 쌍단검이 유지됨을 확인했다. 3D·Unity 적용 전이다.

생성 입력은 얼굴 기준 → 사막 시안, 마지막 편집은 사막 시안 → 얼굴 기준 순이다.

~~~text
ONE stunning full-body vertical premium Korean fantasy action RPG character key illustration, one original adult woman twin dagger assassin from a fictional nomadic desert clan. Use reference for finely controlled anime drawing style, sharp determined amber eyes and brows ONLY. Completely redesign hair and costume. Sun-warmed bronze olive skin, windblown raven side bangs and a single LOW thick black braid threaded with small turquoise beads whipping sideways from beneath a loose sand-ochre linen hood. No high ponytail. A deep petrol indigo veil snug across nose and mouth, only piercing golden eyes visible under shadow of hood. A tiny hammered brass broken sun disc set with turquoise fastens the hood at temple, echoed as her clan mark on belt. Lithe, dangerous, silent. Low stalking forward step across a dune crest, both knees bent, weight loaded, body angled three quarter, staring up directly at viewer, arms spread low and wide in ambush. EXACTLY TWO wicked short recurved silver jambiya daggers, one in each gloved hand, distinct handles, antique brass hilts and blackened fullers with bright edges, both blades cleanly silhouetted against empty light sand. Practical fitted sleeveless midnight blue woven tunic, asymmetric weathered tan desert shoulder shawl with a long wind-whipped torn edge and restrained rust red geometric woven border streaming behind. Narrow strip of waist, russet layered leather belt, two empty fitted sheaths at back hip, indigo split hip panels over tapered charcoal trousers, embossed leather forearm guards and soft sandproof knee boots. No harem pants, no ninja wraps, no modern gear. Bold simple masses, sparse jewelry. Warm late afternoon rim light, cool reflected shadows, blowing sand curling past boots, pale sunbleached ivory sky and distant hazy dunes, minimal background. Elegant precise tinted linework and crisp directional cel shadows like reference, high-end hand drawn game illustration. Show entire figure from hood to soles and both blade tips inside frame with breathing room. No text, no panels, no other subjects.
Precisely edit ONLY the first illustration. Remove the dark blue face covering completely from the nose, cheeks, lips, chin and jaw. Reveal her entire naturally warm brown lower face down to her chin, a small cel-shaded nose and a resolute closed mouth with a faint confident smirk like the second reference, in skin color and shadow consistent with her existing forehead and arms under the hood. No mask or veil at all. Keep the sand hood on and the tan scarf around her shoulders below the chin. Preserve the first image's exact amber eyes, expression, gaze, braid, hair, lighting, outfit, daggers, pose, dunes, full body framing, aspect ratio and style. Second reference only for nose, mouth and jaw shape. Single full body illustration, no additional views.
~~~
