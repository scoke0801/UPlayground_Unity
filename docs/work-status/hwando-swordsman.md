# 청운(Cheongun) · 환도 검사

[동료 등록과 출전 검증](party-seven.md) · ID 15 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)

## 현재 상태

2026-12-28 **청운의 복원용 팔과 몸통을 보정해 정규 모델에 연결했다.** [재생성 도구](../../ArtSource/BodyLayers/ShoulderFit)에 청운과 야월의 어깨 비교 절차가 있다. B05의 기존 피부 원본을 남겨 두고 `Body13_shirt_Fit`과 `Body13_Arms_Fit`을 사용한다. 두 구역을 한 표면으로 편집한 뒤 기존 착탈 구역과 UV를 유지했다. 얼굴·손·의상·뼈대·전투 연결은 유지했다. 검토용 B05 프리팹은 이번 변경 전 상태다.

기준 자세에서 양쪽 팔꿈치의 단면 중심과 회전점 사이 거리가 각각 1mm 미만이다. 기준 자세와 대검 동작 40개 자세 모두 양쪽 회전점이 팔 안에 있고 목·몸통과 팔·몸통 경계의 최대 간격은 0mm였다. 어깨 뒤쪽의 심한 접힘은 같은 측정 기준으로 40자세에서 0자세로 줄었다. 겨드랑이 부근의 짙은 음영은 남아 있다.

플레이어 프리팹의 착탈 표시 검사 768건 통과. 기본 착의 140,209삼각형, 전체 탈의 120,769삼각형, 최대 149,992삼각형이다. RiverBasin4km 격리 새 게임에서 겉옷 렌더러를 직접 전환해 몸통과 팔의 복원·재착의를 확인하고 종료했다. 실제 전투 중의 외형은 사용자 테스트 대기다.

재생성은 기존 B05 및 야월 원본 조립 후 프로젝트 루트에서 진행한다. Unity 편집 모드로 `sample.csx`를 실행하고 Blender 동봉 Python으로 `fit.py`를 실행한다. Unity에서 `install.csx`로 두 프리팹에 반영한다. 야월은 [원형 위에 의상 맞추기](yawol.md#다시-생성할-때)의 3번을 진행한 뒤 `toggle.csx`와 `verify.csx`를 실행한다. Python으로 `validate.py`에서 정점과 자세를 대조하고 `compare.py`로 전후 화면을 묶는다. 청운 착탈 검사는 Fit150의 `toggle.cs.txt`에서 대상을 플레이어 프리팹으로 지정한다.

### 이전 의상 보정

2026-12-27 **남색 B05의 어깨 경계를 보정하고 정규 모델에 적용했다. 외형은 사용자 테스트 대기.** [플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)은 [정규 모델](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/PlayerModel_Cheongun.prefab)을 그대로 상속한다. 실제 착장 에셋은 [B05](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/B05)에 있으며 정규 모델은 검토 폴더를 참조하지 않는다. [검토본](../../Assets/08.Models/Characters/Review/CheongunB05/Cheongun_B05.prefab)에도 같은 어깨 보정을 연결했다.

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

- [기본 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/PlayerModel_Cheongun.prefab)과 플레이어가 같은 HD/InkFace.asset 및 InkFace.mat을 사용한다. 눈을 뜬 얼굴은 유지하고 Eye_Blink에서 속눈썹의 굴곡과 위쪽 주름을 완화했다. 목이 가장 가늘던 부위를 좌우로 각각 최대 3.67mm 넓히고 턱 그림자를 짧고 부드럽게 조정했다. 기존 모발과 가중치는 유지했다.
- Unity 재임포트 후 UV 4세트, 인덱스, 본 가중치와 바인드 포즈, 감기 키를 대조했다. 정규 착장 147,985삼각형, 9자세에서 635,778개 표본이 표시 영역 안에 있었다. 자동 눈 감기 7회, 정면과 사선에서 완전히 감았을 때 안구 노출 0픽셀. Blender 5.2 저장본을 다시 열어 기본형과 눈 감기 각각 24,473개 정점을 대조했다.
- 이번 검증은 Unity 편집 모드에서 진행했다. 전투 중 옷깃과 넓어진 목의 간섭, 목덜미 안쪽 모발의 기존 자체 교차는 필드 확인이 필요하다.
