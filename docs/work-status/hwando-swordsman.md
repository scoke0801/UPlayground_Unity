# 청운(Cheongun) · 환도 검사

[동료 등록과 출전 검증](party-seven.md) · ID 15 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab)

## 현재 상태

2026-12-26 [초상화와 사선 셰이딩](../전달용/cheongun/청운_초상화와_셰이딩.html)을 갱신했다. 청운 15번의 HUD와 궁극기에는 `Player_Cheongun_SmallIcon`, 파티 전신에는 `Player_Cheongun_Full`을 쓴다. 두 스프라이트의 GUID는 유지했다. 얼굴, 눈, 머리카락의 그림자를 조정하고 Unity 대기 자세에서 좌측 49도와 62도, 정면을 비교했다. 실제 필드 조명에서의 외형은 사용자 테스트 대기 중이다.

게임 진입점은 상단의 플레이용 Variant다. `Runtime/Player/Cheongun/Cheongun.prefab`과 `Hwando12.fbx`는 골격과 장비를 상속하는 기반 원본이다. Look14와 Look15에는 현재 쓰는 재질, 의상, 마스크가 남아 있다. 미사용 검수본과 구형 파생 에셋 45개는 메타와 함께 [Unity 외부 보관 폴더](../../ArtSource/Characters/HwandoSwordsman/_Archive/Pre26/)로 이동했다.

2026-12-26 [청운 26 편집본](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo26/Cheongun26.blend)을 기존 플레이용 Variant에 적용했다. 기존 골격과 무기, 의상을 유지하고 얼굴과 머리카락, 양쪽 안구, 목과 옷깃을 갱신했다. [Unity 비교 사진](../전달용/cheongun/청운_Unity26.html) · [변환 및 검증 스크립트](../../ArtSource/Characters/HwandoSwordsman/Modular/Look26/)

RiverBasin4km에서 플레이어와 동료의 새 메시 참조를 확인했다. 프리팹의 본과 재질, 눈꺼풀과 안구 연결을 검사했다. 수집한 자세 한 장에 목 가중치 보정을 적용한 결과 셔츠, 안감, 겉옷과의 삼각형 교차는 0쌍이었다. 최종 보정 후 전투 전 구간은 미검증이며 외형은 사용자 테스트 대기 중이다.

2026-12-25 청운·라온·아린·묵화의 카타나 궁극기에서 돌진이 끝난 뒤 자세에 남던 전진 거리를 제거했다. MotionT와 판정, 납도 대기는 유지한다. 발도 클립을 재생성하면 [이동 보정](../../ArtSource/Animation/RaonLightDraw/align_dash.py)을 먼저 실행하고 [청운 파생본](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/drawFlow.mjs)을 갱신한다.

RiverBasin4km에서 허수아비 배치와 게이지 충전 후 가상 패드로 청운을 두 번 촬영했다. [기립 전후 고정 카메라 비교](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_DashEnd.mp4)와 [진행 방향 좌표](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/DashEnd.csv)에서 기립 시작점 대비 골반 최대 후퇴가 기존 still30의 1.322m에서 dash31과 front31의 0.021m로 줄었다. [14명 골격별 클립 재생](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/KatanaEnd.csv)은 프리팹 골격과 아바타로 60Hz 재생한 로컬 골반 좌표다. 공용 10명은 추가 이동이 없어 기존 클립을 유지했다. 청운의 기립 동작은 사용자 검수를 통과했다. 청운 외 13명의 실제 전투 전환은 미검증이다.

[청운 26](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo26/Cheongun26.blend)은 25에서 목의 좌우 폭만 조절해 턱 아래에서 깃까지 완만하게 좁혔다. 저장한 정지 자세에서 목과 셔츠·안단·겉옷 간 교차 0건.

[청운 25](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo25/Cheongun25.blend)는 24의 헤어 위치와 최적화를 유지하며 눈가·볼·입술에 추가한 색조를 제거했다. 목 아래 중복 메시를 제거하고 목 밑동과 흰 깃을 맞췄다. 사선에서 겉옷이 비치던 부분에 안단을 추가했다.

2026-12-25 청운 얼굴의 승인 형상은 [Cheongun23.blend](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo23/Cheongun23.blend)로 보존한다. [형상 해시와 거리 측정값](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo24/metrics.json)을 기록했다. 이마만 압축한 헤어는 기준에서 제외한다. [청운 24](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo24/Cheongun24.blend)는 해당 보정을 해제하고 헤어 전체를 귀에 맞춰 재배치했다. 눈꺼풀과 안구를 부분 리토폴로지하고 얼굴과 헤어를 경량화했다. 목과 의상은 유지했다. 얼굴 4096×2048, 헤어 2048×2048 기본색 지도를 내장했다. 얼굴·헤어·양쪽 안구 합계 440,082 → 131,926삼각형.

2026-12-25 청운 궁극기 납도 후 마지막 자세를 0.2초 연장했다. 클립 길이는 3.4초이며 전환 가능 시점도 0.2초 늦췄다. 타격과 무적 시간은 유지했다. RiverBasin4km에서 훈련용 허수아비와 게이지 충전, 가상 패드 입력으로 재검증했다. 납도 완료부터 Idle 진입까지 기존 약 4프레임에서 두 촬영 모두 10프레임으로 늘었다. [30fps 비교 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_Hold.mp4) · [검집 쪽](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/hold30.csv) · [고정 시점](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/still30.csv). 체감은 사용자 테스트 대기다.

[청운 23](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo23/Cheongun23.blend)은 22의 앞머리를 이마에 맞춰 셰이프 키로 조정하고 안구를 3mm 전진시켰다. 눈꺼풀 안쪽 면과 광대 굴곡, 볼의 채색 경계를 다듬었다. 저장본에서 양쪽 측면 눈 주변을 0.25mm 간격으로 검사해 배경으로 통과한 광선이 없음을 확인했다.

2026-12-25 [청운 22](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo22/Cheongun22.blend)는 Tripo19 얼굴 원본에서 기존 얼굴 4면도의 눈꺼풀 윤곽과 눈썹 채색을 살리고 Tripo21의 안구 원본을 좌우에 따로 조립한 Blender 검수본이다. 4면도 재전송이 차단되어 새 Tripo 생성은 하지 않았다.

2026-12-25 후속 수정으로 베기 후 복귀부터 납도까지 84개 곡선의 접선을 키 간격에 맞춰 다시 계산했다. 자세 키와 타격·돌진·납도 시점은 유지했다. 30fps 클립 표본에서 2.3~2.83초 골반 역회전이 4회에서 0회로 줄었다. RiverBasin4km에서 훈련용 허수아비와 게이지 충전, 가상 패드 입력으로 검집 쪽과 돌진 후 고정 시점을 각각 촬영했다. [비교 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_ReturnFlow.mp4) · [골반과 가슴 회전](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/ReturnYaw.csv) · [납도 측정](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/return29.csv). 동작 체감은 사용자 테스트 대기다.

2026-12-25 [Tripo21 얼굴 검수본](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo21/Cheongun21.blend)은 얼굴과 안구를 Tripo Smart Mesh P2에서 각각 새로 생성했다. Blender에서 눈꺼풀과 안와를 재구성하고 좌우 안구를 개별 메시로 배치했다. Tripo19의 짧은 헤어와 기존 의상을 유지했다.

2026-12-25 청운 카타나 궁극기는 전용 Cheongun_LightDraw를 사용한다. [재생성 스크립트](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/drawFlow.mjs)로 발도와 첫 베기, 베기 후 팔 회수 및 골반 전진을 조정했다. 공유 클립과 돌진 경로, 1.10초 타격 시작, 납도 키는 유지했다.

RiverBasin4km 격리 플레이에서 허수아비 배치 및 게이지 충전 후 가상 패드로 발동했다. [30fps 전후 비교 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_DrawFlow.mp4)과 [진행 방향 좌표 기록](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/DrawTravel.csv)을 보관했다. 좌표는 시작점 기준 미터 단위다. 회전만 조정한 중간본 vector27에서 돌진 직전 골반이 14cm 밀렸고 최종 draw28과 side28에서는 약 1cm 밀렸다. 46~57프레임의 반복 역행도 최종본에서는 관측되지 않았다. 동작 체감은 사용자 테스트 대기다.

## 이전 조형 검토

[Look20](../../ArtSource/Characters/HwandoSwordsman/Modular/Look20/)은 Tripo19 복사본에서 눈꺼풀과 볼을 조정한 이전 시안이다.

## Tripo19 조합 기록

청운 v18의 짧은 머리와 얼굴을 [얼굴 4면도](../../ArtSource/Characters/HwandoSwordsman/Concept/Cheongun_Mukhwa_Short_v18_FaceTripo4.png)와 [헤어 4면도](../../ArtSource/Characters/HwandoSwordsman/Concept/Cheongun_Mukhwa_Short_v18_HairTripo4.png)로 따로 제작했다. Tripo HD 3.5에 각각 제출한 [원본과 조합 파일](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo19/)을 보관했다. 기존 Look15 의상을 유지하며 v18 검은 의상 시안은 사용하지 않는다. 목과 귀 주변은 정지 화면용으로 맞췄다. 게임에는 적용하지 않았다. 외형은 사용자 테스트 대기다.

## 원화 기록

Tripo17과 장발 시안은 제작 후보에서 제외했다. [청운 정면·사선 원화 v18](../../ArtSource/Characters/HwandoSwordsman/Concept/Cheongun_Mukhwa_Short_v18.png)은 묵화의 눈매와 적안을 닮은 짧은 흑발의 남성으로, 갓 성인식을 치른 인상을 목표로 했다. 현재 원화 검토 단계이며 게임은 Look15를 유지한다.

## 폐기한 Tripo17 기록

2026-12-25. Look16 외형 적용을 되돌렸다. Unity에서 얼굴·헤어·도포·소매의 Look15 참조와 얼굴 밉맵 1단계를 확인했다. [Tripo17](../../ArtSource/Characters/HwandoSwordsman/Modular/Tripo17/)의 새 얼굴과 헤어를 청운 기본 몸체에 조합해 정면·사선·측면·전신 사진만 남겼다. 의상 모델 생성 및 새 원형의 게임 적용은 진행하지 않았다. 목 접합은 임시 맞춤이다. 사용자 테스트 대기.

## 적용을 취소한 Look16 기록

2026-12-25. 당시 Look16에서 얼굴, Hair02, 도포와 소매를 시험했다. 어깨 은색 테두리와 소매의 간격, 입술의 돌출과 혈색을 조정하고 눈 표면과 눈꺼풀, 머리 다발 45개를 추가했다. Eye_Blink에는 중간 형태 네 개를 추가했다. [편집 원본과 재생성 도구](../../ArtSource/Characters/HwandoSwordsman/Modular/Look16/)는 shape.py, materials.cs.txt, meshes.cs.txt, apply.cs.txt 순으로 적용한다. compare.cs.txt의 14는 라온, 15와 16은 청운이다.

저장본의 네 메시 모두 본과 바인드 포즈가 각 71개로 일치했다. 격리 실행 20261225_200956_570에서 얼굴 16,544정점, 헤어 51,960정점과 재질 각 두 개를 확인했다. Terrain_1_4 나무 원본과 ID 표 불일치 오류 1건이 있었다. GPU 비용과 모든 전투 동작에서의 관통은 확인하지 않았다. 라온 대비 인상과 전투 중 어깨는 사용자 테스트 대기다.

## 이전 외형 기록

2026-12-25. [카타나 납도 전후 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_Sheathe.mp4) · [양손 확대](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_Sheathe.png). 청운이 실제 실행하는 Arin_LightDraw에서 마지막 타격이 끝나는 2.283초부터 3.08초까지 검집에 방향을 맞춘 뒤 밀어 넣는다. 발도와 납도의 이동 거리는 SheathTravel로 나눴다. WeaponIKController가 칼날 축의 회전을 손목에 그대로 전달하지 않고 파지점을 중심으로 손등과 전완의 각도를 보정한다. 기존 타격 이벤트와 3.2초 길이는 유지했다.

격리 실행 20261225_200659_740에서 훈련용 허수아비 소환과 게이지 충전 후 가상 패드로 두 번 발동했다. [검집 쪽](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/hip23.csv)과 [반대쪽](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/right23.csv)의 30fps 기록에서 납도 중 칼 본의 프레임 간 최대 회전은 17.1도 이하였다. 납도 완료 시 팔꿈치→손목과 손목→중지 첫 관절 방향 사이 각도는 오른손 약 11도, 왼손 약 9도였다. 대기 자세로 돌아가는 전신 전환은 여전히 빠르다. 동작의 자연스러움은 사용자 테스트 대기다.

2026-12-25. [플레이어 전용 Look15](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Look15/)가 착의 기준이다. 목 보정은 두 번째 채색 채널에 유지하고 눈과 입의 색은 세 번째 채널로 분리했다. 앞머리와 소매, 도포와 바지, 양쪽 장화를 조정했다. 자동 깜빡임은 FaceAutoBlink와 기본 프로필을 사용한다. [청운 전용 납도 대기](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Cheongun/)는 공용 대기에서 가슴·목·고개 곡선만 바꿨다.

격리 실행 20261225_184800_150에서 낮·밤 22시, 납도 대기와 7.1m 이동, 환도 공격을 확인했다. 수정 메시 7개는 목과 밑창 보정본을 포함한 이전 플레이어 기준 94,599정점, 77,465삼각형이다. 본 가중치와 바인드 포즈가 같고 삼각형 순서 변경과 면 방향 반전은 0건이다. GPU 비용과 모든 동작의 관통은 검증하지 않았다. 잔머리 계단 현상, 달릴 때 도포 안감 노출, 야간 피부색과 외형은 사용자 테스트 대기다.

[조형 편집본과 재생성 스크립트](../../ArtSource/Characters/HwandoSwordsman/Modular/Look15/)는 기존 Rig12·13 및 Look14/Neck, Sole13 원본을 사용한다. 프로젝트 루트에서 Unity 편집 모드의 snapshot.cs.txt, Blender 5.2의 sculpt.py, Unity의 meshes.cs.txt, materials.cs.txt, idle.cs.txt, apply.cs.txt, audit.cs.txt 순으로 실행한다. Blender 편집본은 수정 부위의 정점·UV와 눈꺼풀 조형을 담는다. 리깅과 물리는 Unity 기존 모델에서 이어받는다. 아래 기록은 단계별 이력이다.

2026-12-25. [목 경계 전후 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_NeckBlend.mp4) · [측면 확대](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_NeckBlend.png). 플레이용 Variant의 얼굴·착의 피부·맨몸 상체에 [목 전용 메시와 재질](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Look14/Neck/)을 연결했다. [재생성 코드](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/neckBlend.cs.txt)는 원본의 UV와 본 가중치를 유지하고 접합부의 법선과 피부색을 맞춘다. 격리 실행 20261225_180111_648에서 같은 프레임을 두 번 그려 상의 해제와 도포 착용을 각각 100프레임 비교했다. 정면과 양 측면 확대에서 목을 가로지르던 색 경계가 사라졌다. 얼굴 mipmapCount는 1이다. 미술 품질은 사용자 테스트 대기다.

2026-12-25. [목 연결과 카타나 궁극기 수정 전후 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_Neck_Katana.mp4)에서 목은 20261225_173947_306, 궁극기는 20261225_175033_856의 RiverBasin4km 격리 실행으로 확인했다. 상의를 벗을 때 쓰는 Body13_shirt의 목 769정점과 머리 본 가중치를 [보정](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/neck.cs.txt)하고 Look14/Body13의 피부색을 조정했다. 이 단계에서 남은 색 경계는 위의 후속 보정으로 처리했다.

실제 재생된 Arin_LightDraw의 납도 곡선과 플레이어 Variant의 검집 받침점·발도 거리를 연결했다. 타격 이벤트는 유지했다. 훈련용 허수아비를 소환하고 게이지 충전 후 가상 패드로 발동했다. [측면](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/side18.csv)과 [검집 쪽](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/hip18.csv)에서 각각 4~34, 76~100프레임의 평상시 납도 대비 손잡이 본 위치 차이는 0.26mm 미만, 각도 차이는 0도였다. 실제 칼날과 검집 표면의 간격은 영상으로 검수했다. 발도·납도가 매우 빠르며 자연스러움은 사용자 테스트 대기다.

2026-12-25. 플레이용 Variant의 렌더러 23개에 [청운 전용 재질 13종](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Look14/)을 연결했다. 얼굴·목·손의 두 단계 그림자와 환경광 영향을 조정했다. 모발·남색 도포·가죽·환도에 서로 다른 강도의 반사광을 적용했다. Rig12·13 메시, 원본 재질과 부모 프리팹은 유지했다. 원래 외형으로 돌아가려면 플레이용 Variant에서 해당 23개의 재질 오버라이드만 해제한다.

격리 실행 20261225_171118_909의 RiverBasin4km에서 검수 카메라로 같은 프레임을 두 번 그렸다. 런타임 연결 23/23, 부모와 Variant의 얼굴 mipmapCount 1을 확인했다. 야간 피부 밝기와 미술 품질은 사용자 테스트 대기다. 가는 앞머리의 계단 현상과 후면 도포의 어두운 자국은 기존과 적용본에 모두 남아 있다.

2026-12-25. 청운(ID 15)의 착의 정본은 Rig12다. 플레이어는 `Cheongun.prefab`을 상속한다. 기존 `body`는 손·목만 남은 5,690정점이다. [Rig13 몸체 작업 폴더](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/)의 전신을 상의·바지·좌우 장화에 연결했다. [인게임 검증 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/Rig13/Cheongun_Play.mp4)은 30fps 무음으로 촬영했다.

- 기존 4면도와 `generation.json`의 몸체 모델을 재사용했다. Tripo Unity 이족 리깅 작업 `01a2abe8-c5a5-729e-893c-e38fd734b265`의 결과가 `Body13.glb`다. `Body13_Retopo.glb`는 Tripo 관절 67개와 가중치를 보존한 37,808삼각형 비교본이다.
- Unity용 `body.bin`은 33,290정점, 37,841삼각형이다. Rig12의 T 자세에 맞추고 양손과 목의 가중치를 기존 피부와 맞췄다. 양손 각 마디를 0·20·40·60도 굽힌 정적 검사에서 새 정점과 기존 최근접 정점 간 최대 거리는 왼손 4.42mm, 오른손 4.05mm다. 손가락의 개별 접촉은 영상으로 확인한다.
- 재생성은 프로젝트 루트에서 `npm install --prefix output/cheongun13 meshoptimizer@1.3.0 --ignore-scripts` 후 Rig13 폴더에서 `node decode.mjs`, NumPy·SciPy 환경으로 `python fit.py`, `python hands.py` 순이다. 본과 손의 입력은 Unity MCP의 `snapshot.cs.txt`로 추출한다.
- 새 게임의 남성은 청운, 여성은 묵화다. RiverBasin4km에서 각각 조작 캐릭터와 서사 주인공이 일치했다. 청운의 격리 실행은 20261225_162352_526, 저장 후 재실행은 20261225_165201_463이다. 허수아비 소환과 궁극기 게이지 충전, 의상 전환, 시각 변경을 사용했다. 영상은 동작 재현용이다.
- 납도 시 왼손이 몸을 가로지르던 문제는 장착 상태에 맞춰 보조 손 보정을 끄고 칼집 제약을 복원해 고쳤다. 손잡이 쪽 제약의 오프셋은 유지했다. 칼날에 MainWeapon 판정을 연결했다. 공격 후 양손 대기에서 왼손 본과 보조 손잡이 기준점의 최대 거리 0.11mm 이내를 확인했다. 한 손으로 베는 구간은 제외한다.
- Rig13 폴더의 CSV는 프레임, 게임 시각, 상태, 왼손과 손잡이 기준점 거리(m), 양손 간격(m), 발도 여부, 왼손 IK 가중치 순이다. 발 검사는 부위명과 지면 간격(m)을 추가했다. 길 표면이 지형보다 48~78mm 높아 발목까지 가려졌다. 마당과 북서 출구의 길 메시 위에서 발을 맞췄다. 맨발 최저점은 정지 시 지면에서 1mm 이내, 장화는 처음에 약 9mm 떠 있었다. 장화 사본의 밑창을 낮추고 길 표면의 투명도에 따라 메시와 충돌면의 경계를 지형에 맞췄다. 20261225_165608_180에서 풀밭과 마당 경계를 옆에서 촬영했다. 장화의 마지막 정지 프레임에서 밑창은 지면에 약 1~2mm 들어갔다. 발을 떼는 순간 왼발이 약 24mm 잠기는 프레임이 있어 양쪽 발끝에 SoleTip을 연결했다. 저장 후 출발 마당에서 다시 촬영한 soleReload.csv의 85프레임 중 지면 아래 최대 깊이는 왼발 3.3mm, 오른발 4.7mm였다. 다른 지형과 경사는 미검증이다.
- 원본에서 새로 조립할 때는 install.cs.txt, finish.cs.txt, contact.cs.txt, tips.cs.txt, boots.cs.txt 순이다. Body13.jpg는 Tripo GLB에 내장된 원본이다. check.cs.txt는 클립 검사 전용이라 실시간 무기 보정을 포함하지 않는다. 아래 표는 몸체 추가 전 Rig12의 기록이다. 현행 Cheongun.prefab 해시는 9DA105254A050F9302197516A5F1A847FA8985F89DA85C4552D02B322DE0C13B다. 미술 품질과 조작감은 사용자 테스트 대기다.

## 현재 작업 정본

2026-12-21 사용자 지정. **환도 검사(HwandoSwordsman)의 6단계 작업 정본은 Rig12**다. 소매를 한 겹으로 다시 연결한 리깅, Unity Humanoid, lilToon 재질, MagicaCloth2 구성과 공용 무기 IK의 제약 평가 후 보정을 포함한다. [카타나 검수 문서](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig12/index.html)에서 같은 자세의 사진과 격리 재생 영상을 확인한다.

| 기준 파일 | SHA-256 |
|---|---|
| [Blender 리깅 정본](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Rig12.blend) | `43977C6B83AD2FBF8A111AA17BDD3E0892889B59FFDFEE85ADEB3A3A0B0DD24A` |
| [Unity FBX · 내장 Humanoid Avatar](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Hwando12.fbx) | `7AC59A988D6B90AA19D2D1F134846BB919BECE26CB43736937F0D154FA924C7D` |
| [FBX 임포트 및 본 매핑](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Hwando12.fbx.meta) | `5ABCDB4EFB958320D87893FBCDA4BA20E59C03B458FBD9EA1AEFBF0FFBFE534D` |
| [Unity 검수 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Cheongun.prefab) | `E915E584BAA1D92AA86EDB382CF01FD5CC8DB964A6B4873BFB0630F7C589D534` |
| [셔츠 색상 맵](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/shirt.png) | `33BEB7EB45A9A589EAEDF87ECE18B5E287330BBD7A41172DFB283F40B2DB39B1` |
| [셔츠 lilToon 재질](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/shirt.mat) | `43B6EF9AF54B25FA11CE986352231C329C02B6DD4FBA91B7F58E83F354B5D6DD` |
| [공용 무기 IK · 검수 당시 코드](../../Assets/02.Scripts/GameActor/Component/Player/WeaponIKController.cs) | `A6EF7696C4CDA642097F6DCAA0A776EAEBD8274B96A42938C3F2AD95535571C0` |

- **다음 작업은 Rig12의 해시를 확인한 뒤 Rig13 사본에서 시작한다.** [착의 외형 정본 07](#착의-외형-정본-07)은 얼굴·모발·체형·복식·무기 디자인 비교 기준으로 보존한다. 기존 제작·베이크 스크립트의 출력 경로도 사본으로 바꾼다.
- [Blender에서 내보낸 FBX](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando12.fbx)와 Unity FBX의 해시는 같다. [청운](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/) 폴더에 Rig12와 Rig08에서 이어 쓴 재질 11개, 색상 맵 8장을 모았다. [이전 리그](../../Assets/08.Models/Characters/Production/Player/Cheongun/)의 검토용 프리팹도 이 재질을 참조한다.
- **정본 채택과 실전 투입 판정은 구분한다.** 기존 플레이어는 유지한다. 후속 검수는 [3타 0.213초 전후](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig12/front/172.jpg)의 왼손 재파지 오차 58.05mm부터 확인한다. 도포·칼집 간섭, 실제 장비 전환, 이동 접지와 플레이 품질은 별도 검증 대상이다.

## 착의 외형 정본 07

2026-12-21 사용자 지정. [환도 포함 Blender 정본](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Fringe07.blend) · [정면 기준 컷](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/fringe07/bface.png) · [06과 07 비교](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/fringe07/index.html)

SHA-256 `58B9248D8AC3ABBE3D270B1CAFD949B2730A0F96CEF7AE3C393F1BE31FD0BB1E`

07은 사용자 확정 외형 기준이다. 05 최적화, 06 모발 보수와 텍스처 9장, 07 앞머리 안쪽 덮개 보정을 포함한다. 납도 89,886삼각형, 칼날 전체 표시 89,962삼각형. 08은 위 해시와 일치하는 사본에서 제작했고 종료 시 원본 해시를 다시 확인했다.

## 6단계 · 12 소매 안쪽 겹침 제거

[비교 사진과 확대 검수](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig12/index.html) · [Blender](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Rig12.blend) · [FBX](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Hwando12.fbx) · [검수 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Cheongun/Cheongun.prefab)

11에서 별도로 덧댄 천과 소매 뿌리를 제거하고 진동선에서 기존 위팔 단면까지 한 겹으로 연결했다. fit12.py로 양쪽 소매의 주름과 본 가중치를 다시 구성하고 bake12.py로 셔츠 색상을 구웠다. Blender에서 베이크한 텍스처를 다시 불러와 같은 굽힘 자세의 삼각형 얼룩과 안감 단차가 사라진 것을 확인했다. T 자세와 양팔을 들고 내린 앞뒤 사진도 남겼다. 기존 팔꿈치 쪽의 작은 각진 주름은 남는다. FBX 재임포트 결과 71본, 89,839삼각형, 셔츠 정점 4,382개 중 미할당 0개, 최대 4본이다.

Unity 검수 프리팹에서 lilToon 재질 12개 모두 _UseShadow 1, _ShadowStrength 1로 확인했다. Humanoid 유효, humanScale 1.0504, 정점 108,590개, 89,839삼각형, MagicaCloth2 5개다. 누락된 스크립트·본·재질은 없다. 동일 자세의 Unity 확대 컷에서 안감 단차와 삼각형 얼룩이 사라졌다. 스킨 렌더러 19개의 재질과 서브메시 개수가 각각 일치한다.

[전면 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig12/front.mp4) · [후면 영상](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig12/final.mp4) · [공용 무기 IK](../../Assets/02.Scripts/GameActor/Component/Player/WeaponIKController.cs)

12개 클립을 물리 없이 중간 시점에서 비교했다. Arin 검은 대기에서 방향을 맞췄으며 강공격에서 방향 차이가 남는다. RiverBasin4km 격리 세션에서 발 IK와 물리를 켜고 두 사본의 독립 믹서를 1배속 재생했다. Rig12만 제약 평가 후 보정을 켜고 손목 거리 27~44cm에서 보정을 줄인다. 대기 손목 목표점 오차 평균 174.96mm에서 후면 0.30mm, 전면 0.47mm로 감소했다. 2타 보조손 해제 후 3타 0.213초에 가중치 1에서도 58.05mm 남는다. 물리 5팀은 각 초기 2표본 이후 전면 320개와 후면 319개 모두 유효했다. 전면 322장 23.01초, 후면 321장 23.22초이며 최대 간격 97·187ms다.

컴파일에 막힌 세션 두 건을 종료하고 재시도했다. 최종 세션 종료 후 Boot 편집 모드를 확인했다. 콘솔의 Terrain_1_4 나무 ID 불일치와 출처 미확정 재질 수 경고는 별도 문제다. 도포·칼집 간섭, 손가락 접촉, 실제 장비 전환과 발 미끄러짐은 미확인이다. Rig12를 작업 정본으로 채택했다. 실제 플레이어 투입은 보류한다.

## 6단계 · 11 소매 주름과 조끼 경계

[비교 사진과 확대 검수](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig11/index.html) · Blender(정리됨) · [FBX](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig11/Hwando11.fbx) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig11/HwandoReview11.prefab)

10의 넓은 단색 보정을 줄였다. 09 사본에서 조끼 진동선 안쪽으로 셔츠를 넣고 양쪽에 천 47삼각형을 덧댔다. fit11.py로 가장자리 가중치를 이어받고 bake11.py로 안쪽 그늘을 셔츠 한 장에 구웠다. 왼팔 54°·108°·42°에서 사선 주름과 조끼를 따라 이어지는 곡선을 확인했다. 확대하면 천끼리 겹치는 곳의 각진 음영이 일부 남는다. 최종 FBX 재임포트 결과 71본, 89,982삼각형, 셔츠 정점 4,469개 중 미할당 0개, 최대 4본이다.

Unity Humanoid 유효, humanScale 1.0504, 정점 109,950개, 재질 12개, MagicaCloth2 5개, 누락 스크립트·본·재질 0개. 최종본을 Unity에서 재임포트하고 동일 자세와 진동선 확대를 재촬영했다. 주름 아래 작은 삼각 음영이 남는다. 11의 카타나 연속 재생, 파지와 칼날 방향, IK·물리, 인게임 및 사용자 미술 판정 대기.

## 6단계 · 10 소매 안쪽 색상 보정

[Blender·Unity 전후 비교](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig10/index.html) · Blender 작업본(정리됨) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig10/HwandoReview10.prefab) · [소매 텍스처](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig10/shirt.png)

왼쪽 어깨 54°, 팔꿈치 108°, 손목 42°에서 검은 삼각형을 재현했다. 단색 검사로 색상 원인을 분리한 뒤 shade10.py에서 양 소매 안쪽의 색상 보정 범위를 넓혔다. bake10.py로 2048×2048 색상 텍스처를 베이크하고 다시 불러왔다. Blender와 Unity lilToon 프리뷰 모두 같은 자세에서 검은 얼룩이 사라졌다. 접힌 면의 잔주름은 남는다.

09 FBX를 공유하고 10 검수 프리팹에 전용 shirt.mat만 연결했다. 두 프리팹 모두 Unity에서 유효한 Humanoid, 정점 109,899개, 89,935삼각형, 재질 12개, MagicaCloth2 5개, 누락 스크립트·본·재질 0개를 확인했다. 이번 검사는 정지 자세에 한정했다. 실제 IK·물리 재생과 사용자 미술 판정 대기.

## 6단계 · 09 소매와 양손 파지 검수

[비교 사진과 검사표](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig09/index.html) · T 자세 작업본(정리됨) · 파지 참고 자세(정리됨) · [FBX](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig09/Hwando09.fbx) · [양손 검수용 프리팹](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig09/HwandoReview09.prefab)

08에서 분리한 수정본이다. 양 소매 아래 143개 열린 변을 따라 139개 삼각형을 잇고 팔꿈치·소매·손목 변형과 소맷단 폭을 다듬었다. 같은 굽힘 자세로 재촬영했다. 중심선에서 19~52cm인 소매 구간의 열린 변은 좌우 72·71개에서 각각 0개다. Blender 재임포트로 71본과 칼날 전체 89,935삼각형을 확인했다. 납도 89,859삼각형이다. 겨드랑이 겹침과 기존 도포·칼집 간섭은 남아 있다.

오른손 장착값은 손잡이 축으로 180° 돌렸다. 골반 납도값과 무기 형상은 보존했다. 손바닥 기준점은 손잡이 축에서 길이 방향으로 99mm 떨어뜨리고 오른손 본 아래에 공용 WeaponGripPoint를 두었다. WeaponIKController의 검수용 오버라이드로 왼손을 연결했다. Blender 사진은 카타나 대기 원본 FBX의 손 방향을 참고해 팔과 손목을 맞춘 자세다. 새 전용 클립은 만들지 않았다.

**Unity 재생 및 사용자 미술 판정 대기.** 10 비교 시 09 임포트와 Avatar를 확인했다. 대기·방어·일반 첫 타에서 실제 IK 재생과 손바닥 접촉, 날 방향을 확인해야 한다. 양손 고정 검수용 설정이므로 한 손 공격·이동과 납도에서는 보조손 해제 처리가 필요하다. 아래 08 동영상은 수정 전 기록이다.

## 6단계 · Humanoid 08 기준 기록

[한국어 사진·영상 검수](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig08/index.html) · 리깅 Blender(정리됨) · [FBX와 내장 Avatar](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig08/Hwando08.fbx) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Cheongun/Rig08/HwandoReview.prefab)

**실전 투입 보류 · 사용자 미술 판정 대기.** 08은 독립 검수본이다. 실제 플레이어 정의, 장비, 카탈로그와 기존 프리팹은 유지했다. ArtSource와 Unity 모델은 로컬 자료라 Git 상태만으로 존재 여부를 판단하지 않는다.

- Blender에서 목·앞머리·착의 보정을 고정하고 팔을 수평으로 폈다. 손바닥 방향과 소매 웨이트를 보정했다. 납도 마스크는 변형 그룹과 분리했다. 전체 71본, 정점당 최대 4개 변형 본이다. [정점 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig08/audit.txt)에서 얼굴과 모발의 최대 이동은 0.001mm 미만이다. 극단 자세 도포·바지 교차 면 쌍은 1,156개에서 539개로 줄었고 도포·칼집은 268개에서 269개가 됐다.
- Unity에서 자동 매핑의 앞머리→눈 오인과 가슴 누락을 수정했다. 표준 51본, 유효 Humanoid, humanScale 1.050406, 정점 109,808개, 89,962삼각형, 스킨 렌더러 19개, lilToon 재질 12개다. 텍스처 9장 중 7장은 색상 출력을 베이크했다. GPU 시간과 실제 드로 콜은 미측정이다.
- [Arin 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Arin.asset)의 [AbilitySet](../../Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/AbilitySet_PlayerKatanaAttackData.asset)에서 Katana.Light.00~02와 Katana.Heavy.00을 확인했다. [Arin 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Arin.prefab)의 [공용 세트](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_KatanaAnimationSet.asset)와 [클립 식별자](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig08/motion.txt)를 대조했다. Katana_Equip은 연결이 확인되지 않은 장착 후보로만 재생했다.
- 물리 끔 12종 499시점 [표면 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig08/intersections.csv)에서 도포·바지 최대 1,025쌍(180도 전환 2번), 도포·칼집 503쌍(강공격 0번), 모델 원점 대비 오른발 밑창 최저 −109.2mm(전방 회피 1번)다. 0부터 센다. 전환·회피 영상 중 기준 모델이 화면을 벗어나 골반 기준 정지 컷도 남겼다.
- [격리 플레이](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/rig08/twins.mp4)에서 RiverBasin4km의 실제 Arin 양옆에 환도 검사와 기준 사본을 두고 같은 클립을 독립 믹서로 1배속 재생했다. 공용 발 IK와 MagicaCloth2를 실행했다. 모발 회전 제한 후 최대 로컬각 112.6° → 36.3°. 586표본 중 초기 2개를 제외한 584개에서 환도 검사 5팀 유효. 게임 시각 기준 22.35초, 캡처 339장, 최대 간격 0.333초. 중단과 복귀는 0.35초에 직접 전환했다. 세션 종료와 Boot 편집 모드를 확인했다.
- 환경 문제도 있었다. 일괄 프리뷰 렌더 후 D3D11 장치 리셋으로 Editor 종료가 기록됐다. Hub에서 같은 프로젝트가 다시 열린 뒤 재연결했다. 격리 플레이 준비 중 Terrain_1_4 나무 원본과 ID 표 불일치가 발생했다. 첫 동시 비교는 단일 출력 포트를 공유해 오류가 났고 독립 믹서로 재촬영했다.
- 다음 검수는 위 최악 프레임의 옷자락 면 흐름과 칼집 충돌, 양손 그립과 발도·납도 소켓 전환부터 진행한다. 보조손 IK, 물리 켠 전 프레임 교차, 실제 이동·발 미끄러짐, 공격 판정·중단 입력과 카메라 추종은 미검증이다. 장비와 이동 모터가 있는 실제 조작 캐릭터로 채택하기 전 같은 조건으로 재검사한다.

아래 기록은 단계별 이력이다. 이전 버전의 검토 대기 표시는 당시 상태다.

## 앞머리 07

[정면과 양쪽 사선 비교](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/fringe07/index.html) · [07 조립본](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Fringe07.blend)

06에서 앞머리 사이에 보인 가로선은 안쪽 덮개(Crown)와 이마의 교차 경계였다. fringe07.py로 덮개 앞쪽 정점만 두피 안으로 옮겼다. 덮개 열린 변·방향 오류·극소면 0개. 삼각형 수와 앞머리·얼굴은 유지했다. Blender 정면 확대와 좌우 36도에서 가로선이 보이지 않는다.

## 모발과 표면 06

06 조립본(정리됨) · [전수 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/polish06/verified.json) · [텍스처](../../ArtSource/Characters/HwandoSwordsman/Modular/03_textures/polish06)

05 착의 최적화본을 유지하고 06 별도 저장. 납도 89,886·칼날 전체 89,962삼각형. Hair02의 열린 모서리는 정점 번호 기준 8,794개, 동일 좌표 기준 3,281개에서 모두 0개로 감소. 가닥별로 막고 얇은 겹면을 분리해 중복 삼각형 0개. 앞머리 키 0·0.5·1에서 열린 변·다중 연결 변·방향 오류·극소면 0개. 목덜미 7가닥 추가. 05 모발 정점에서 06 Hair02 표면까지 P95 0.2062mm, 최대 8.5918mm. 기존 부위 사이에 새로 교차하는 조합은 검출되지 않았다.

착의 19개 메시의 평면 음영 면·극소면·중복 삼각형·UV 범위 이탈 0개. 얼굴 형상과 칼날은 유지하고 천과 가죽의 형상과 음영을 다듬었다. 얼굴·모발·겉옷은 기존 2K를 확대 보정한 4K, 나머지 6장은 2K. 소매·장화의 일부 명암은 Blender 재질에 의존한다. 확대 시 뒤통수와 주름에 일부 각짐이 남는다. 모발 외 메시의 열린 경계와 연결 오류는 검사표 참조. 가닥 자체 교차·실제 리깅·Unity 미검증, 사용자 외형 검토 대기.

모듈 폴더에서 hair06.py, textures06.py, polish06.py, validate06.py, views06.py를 Blender로 실행한 뒤 report06.py로 비교 문서를 만든다.

## 리토폴로지 05

[착의 메시 적용본](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Retopo05.blend) · [감량 편집본](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Edit05.blend) · [양방향 표면 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/retopo05/audit.json) · [메시 적용 기록](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/retopo05/bake.json) · [굽힘 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/retopo05/bend.json)

착의 04 파일 해시 유지. Blender 납도·장식 포함 201,519 → 89,524삼각형, 표시 정점 191,178 → 51,603. 칼날을 모두 표시하면 89,600삼각형. 편집본은 가려진 몸체와 조정용 모디파이어가 남아 있다. 적용본은 착의 전용으로 몸체 가림을 적용하고 칼날 마스크를 유지했다. UV와 셰이프 좌표가 대응하는 반대 방향 모서리를 연결하고 부위별 보호 감량 후 평탄한 곳을 사각형으로 묶었다. 1,453사각형을 포함하는 삼각형 위주 메시다. 목·앞머리·겹깃 키를 재전사하고 저장본에서 0·0.5·1 유한 좌표와 이미지 9개를 확인했다.

정면·사선·측면과 전신·와이어 비교. 원본 면 소속 정점에서 후보 표면까지 얼굴 P95 0.249mm·최대 0.525mm, 헤어 P95 0.408mm·최대 2.298mm. 전체 최대는 바지 장화 입구 부근 2.744mm. 마스크 고립 정점 포함 값은 allPeak로 분리했다. 원본에 없던 부위 간 교차 조합은 없었다. 피부와 헤어 일부 열린 경계 증가, 헤어 반대 방향의 겹면 32개와 얼굴의 극소면 2개가 남는다. 근접한 반대면이 있어 최근접 법선 불일치만으로 뒤집힘을 판정할 수 없다. 머리끝과 소매 주름에 미세한 변화가 있다.

임시 관절로 팔꿈치 95도와 무릎 105도를 비교했다. 무릎의 각짐을 줄이기 위해 바지를 3,999 → 5,700삼각형으로 수정해 굽힘 P95 5.40 → 0.64mm. 팔꿈치 P95 0.90mm. 실제 리깅·전투 동작·천 물리·Unity 성능은 미검증, 사용자 외형 검토 대기. 재현 순서는 retopo05.py, bake05.py, audit05.py, views05.py, wire05.py, bend05.py, report05.py다.

## 깃과 어깨 04

[상반신](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/outfit04/chest.png) · [전신](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/outfit04/hero.png) · 조립본 04(정리됨) · [보정 스크립트](../../ArtSource/Characters/HwandoSwordsman/Modular/layers04.py) · [재개방 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/outfit04/audit.json)

착의 03에서 목 마스크가 만든 회색 틈과 양쪽 어깨에서 저고리가 전복 자수를 가리던 문제를 확인했다. 몸체와 저고리의 표시 범위를 조절하고 저고리·전복에 LayerFit 셰이프 키를 넣었다. 제비와 구름 무늬 원본, 얼굴·헤어 02·무기 배치는 유지했다. 정면과 양 사선, 측면과 뒤 사선을 비교했다. 겨드랑이 밑 일부 경계와 자수 해상도는 한계가 남는다. 사용자 미술 검토 대기. 리깅과 동작 중 관통, Unity 미검증.

## 착의와 환도 03

[대표 사진](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/outfit03/hero.png) · 조립본 03(정리됨) · [재개방 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/outfit03/audit.json) · [조립 과정](../../ArtSource/Characters/HwandoSwordsman/Modular/outfit03.py)

사용자가 통과시킨 헤어 02와 몸체를 유지했다. 저고리와 토시, 전복과 요대, 바지, 왼발 장화와 반전 복제본, 왼쪽 허리의 환도와 칼집을 A 자세로 배치했다. 요대 고정끈 두 개를 추가했다. 최초 가슴과 등 관통을 조절했고 가려진 피부와 안쪽 의상에는 마스크를 썼다. 원본 GLB 해시 대조, 저장본 재개방, 내장 이미지 10개와 표시 기준 198,696삼각형 확인. 전신 7각도와 가슴·허리·후방, 칼 분리 촬영. 정지 외형 사용자 검토 대기.

칼날과 칼집의 곡률 차이로 납도 시 sword의 Sheathed 마스크가 내부 날을 가린다. 분리 촬영 때만 해제했다. 발도 전에 축과 곡률, 고정끈과 손 간격을 맞춰야 한다. 손 교체·파지, 리깅·물리·Unity 검증 미수행.

## 헤어 02 조립

[조립본 02](../../ArtSource/Characters/HwandoSwordsman/Modular/02_blender/Hwando_Base02.blend) · [새 4면도](../../ArtSource/Characters/HwandoSwordsman/Concept/Tripo_v06/hair02.png) · [생성 기록](../../ArtSource/Characters/HwandoSwordsman/Modular/hair02.json) · [검사](../../ArtSource/Characters/HwandoSwordsman/Modular/04_review/hair02/audit.json)

사용자 제공 정면과 얼굴 03에서 앞머리 교차와 귀 앞 길이를 다시 그려 Nexus v2로 재생성했다. 조립 01의 몸체와 얼굴을 유지하고 FringeFit 키와 정수리·후두부 보강 크기를 조절했다. 홍채 가림이 줄고 귀 앞 다발이 길어졌다. 중앙 끝은 원화보다 굵다. 헤어 54,125삼각형, 2K 내장 텍스처, 전체 136,658삼각형. 헤어 02 사용자 통과. 리깅·Unity 미수행.

## 착의 전 조립 01

Blender 조립본(정리됨) · [생성 기록](../../ArtSource/Characters/HwandoSwordsman/Modular/generation.json) · [GLB 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/audit.json) · [재개방 검사](../../ArtSource/Characters/HwandoSwordsman/Modular/assembly.json)

분리 원화 31장으로 Nexus v2 생성과 GLB 내보내기 10건씩 성공. 10종의 해시와 UV, 2K 내장 이미지를 대조했다. 몸체·얼굴·헤어에 목 보정 셰이프 키와 머리 안쪽 보강 메시 두 개를 적용했다. 총 127,281삼각형. 별도 왼손은 미교체, 복식·무기는 원본 보관. HTML은 전신 5각도와 얼굴 6각도, 3차 얼굴 원화, 최초 배치와 보정 후를 담았다. 전후 조명도 다르다.

사용자 미술 검토 대기. 원화보다 가는 눈과 굵은 모발, 귀 위 틈과 목 단차가 남았다. [검사 사본](../../ArtSource/Characters/HwandoSwordsman/Modular/seams.json)에서 0.000001 로컬 단위 이내 중복 정점 병합 후 열린 경계와 전체 비다양체 모서리 수를 순서대로 기록했다. 손가락·목·헤어 연결 정리 후 변형 검증 필요. 착의·리깅·Unity 미수행.

[사용자 참고 그림](../../ArtSource/Characters/HwandoSwordsman/Concept/Reference.png)과 [라온 모델 시트](../../Assets/Screenshots/Raon.png)를 참고한 신규 남성 검사. 라온 모델 변경 없음.

[첫 얼굴 쌍](../../ArtSource/Characters/HwandoSwordsman/Concept/Face_v01.png)의 헤어는 사용자 의견으로 제외했다. [두 번째 상반신 시안](../../ArtSource/Characters/HwandoSwordsman/Concept/Hair_v02.png)은 흰 동정과 은회색 저고리, 먹색 전복, 자주색 고름을 함께 적용했다. 왼쪽 단발은 콧등의 앞머리 겹침이 일부 남았다. 오른쪽 낮은 묶음은 이마와 눈썹이 드러난다. 회녹색 눈과 비취 귀걸이는 양쪽 공통이다. 사용자 미술 판단 대기. 다음은 선택한 머리로 정면과 사선 재비교, 환도 착용 전신. 3D·Unity 미진행.

## 얼굴 기준

2차 두 안은 제외했다. 사용자가 선호한 [3차 화풍](../../ArtSource/Characters/HwandoSwordsman/Concept/Face_v03.png)을 얼굴과 머리의 비교 기준으로 유지한다.

## Tripo 분리 원화 06

[방향별 원화](../../ArtSource/Characters/HwandoSwordsman/Concept/Tripo_v06/index.html) · [입력 순서와 지시문](../../ArtSource/Characters/HwandoSwordsman/Concept/Tripo_v06/prompts.json) · [전신 비교](../../ArtSource/Characters/HwandoSwordsman/Concept/Tripo_v06/full.png) · [헤어 단독](../../ArtSource/Characters/HwandoSwordsman/Concept/Tripo_v06/hair.png). 입력 이름은 Concept 기준이며 확장자는 PNG다.

3차 얼굴과 5차 전신에서 무기를 뺀 착의 4면도를 만들었다. 제비는 본인 왼쪽, 고름 긴 자락은 오른쪽이다. 헤어의 귀 자리와 목덜미, 전복의 옆트임과 뒷트임을 대조했다. 가려진 등과 속옷 구조는 추정했다. 저고리와 토시, 전복과 요대·고름은 각 한 묶음이다.

submit의 얼굴·헤어·몸체·전복·저고리·바지·왼발 장화는 각각 front, left, back, right 순으로 착용자 기준이다. 왼손은 손등 단면이며 몸체 손 교체용이다. 환도와 칼집은 각각 별도 단면이다. 31장과 compare 4장 PNG 개방 및 외곽 잘림 검사 통과. 얼굴과 몸체의 목 중복, 손 교체, 반대편 장화와 손, 칼집 길이와 곡률은 조립 때 확인한다. 조립 01의 입력으로 사용했다.

## 전신 시안

[4차 의상](../../ArtSource/Characters/HwandoSwordsman/Concept/Outfit_v04.png)의 은빛 제비 자수와 청옥 고름을 [5차 전신](../../ArtSource/Characters/HwandoSwordsman/Concept/Full_v05.png)에 유지했다. 트인 전복 자락과 흑칠 환도, 검은 목화까지 확인했다. 분리 원화 06의 기준이다.

## 생성 입력과 지시문

5차는 4차 의상 한 장을 입력했다.

첨부한 4차 원화 속 동일한 한국인 남성 환도 검사 한 명의 전신 캐릭터 일러스트. 세로 2:3. 단 한 명만 중앙에, 정수리부터 양쪽 신발 밑창까지 절대 자르지 않고 위아래 각각 5% 여백. 환도 칼집 끝까지 화면 안에. 거의 정면으로 선 자연스러운 3/4 자세, 얼굴은 참고 그림 오른쪽처럼 살짝 화면 왼쪽을 향하고 본인 왼쪽 어깨가 가까이 보인다. 눈높이의 단정한 게임 원화, 옅은 회색 스튜디오 배경에 발밑만 부드러운 그림자. 글자나 다른 뷰 없음.
첨부 그림의 얼굴 비율, 담백하고 중성적인 젊은 성인 남성의 표정, 부드러운 갈색 눈동자, 가벼운 짧은 흑발, 유색 가는 윤곽과 절제된 셀 명암을 정확하게 그대로 유지. 7.5등신의 늘씬하고 유연한 검객. 상체 디자인을 그대로 연장한다. 흰 동정, 은회색 저고리, 은색 가는 선을 두른 먹남색 전복, 본인 왼쪽 가슴(화면 오른쪽)에 은빛 제비 한 마리와 구름 자수, 쪽빛 고름에 작은 청옥과 붉은 매듭. 
허리 아래는 한국 조선 무관의 전복을 재해석한다. 허리를 단정히 감싼 좁은 쪽빛 전대와 검은 가죽 요대, 작은 은제 장석. 먹남색 민소매 전복의 앞자락은 무릎 아래까지 길게 내리고 양옆 깊은 트임 사이로 진한 쪽빛 안감이 살짝 보인다. 아래 옷자락 한쪽에 은실로 흐르는 가는 전통 운문. 흰 저고리 소매는 팔꿈치 아래부터 짙은 남색 토시로 단정히 조인다. 은회색 한복 바지는 여유 있게 주름지고 종아리에서 모아 매고 검정 가죽 목화 장화에 넣는다. 두 발은 살짝 벌리고 한 발 앞으로. 
본인 왼쪽 허리(화면 오른쪽)에 패용한 단 한 자루의 조선 환도. 흑칠 칼집에 은제 띠 두 개와 한 줄의 붉은 옻칠, 작고 둥근 투각 코등이, 짙은 남색 감은 손잡이가 배 앞쪽을 향하며 칼집은 같은 축으로 화면 오른쪽 아래 뒤로 비스듬히 뻗는다. 칼집에 완전히 꽂혀 있다. 왼손은 코등이 바로 아래 칼집을 가볍게 잡고 오른손은 옆으로 자연스럽게 내린다. 손가락 정확하게. 단정하고 맑은 여백과 섬세한 재질. 갑옷 망토 일본식 하카마 과한 장식 추가 금지.

4차는 3차 정면과 사선 한 장을 입력했다.

첨부된 정면·사선 한 쌍의 원화를 정밀하게 부분 편집. 인물의 옷 부분만 바꾼다. 두 얼굴, 눈 코 입, 피부, 표정, 귀, 목, 머리 전체의 픽셀과 실루엣을 그대로 보존. 동일한 두 구도, 원본 크롭과 배경, 밝기, 얇고 정갈한 선과 담백한 셀 채색을 정확히 유지. 장신구를 얼굴이나 머리에 추가하지 않는다.
한국 판타지 액션 게임 주인공 환도 검사의 한복 무복. 원본의 희고 반듯한 동정, 연회색 저고리와 먹남색 민소매 전복, 청색 고름이라는 배색과 구조를 유지하면서 옷에 고유한 상징과 겹침을 디자인한다. 핵심은 '구름을 가르는 제비'. 인물 본인의 왼쪽 어깨(두 그림 모두 화면 오른쪽, 사선에서 가까운 어깨)의 먹남색 비단 위에만 은백색 실로 수놓은 한 마리의 날렵한 제비가 긴 갈래꼬리를 뒤로 끌고 가슴 안쪽을 향해 비스듬히 날아든다. 날개와 이어지는 가늘고 긴 한국 전통 운문 자수가 어깨선을 휘감는다. 간결한 붓질 같은 자수 실루엣, 넓은 여백. 반대편은 무지로 비운다. 전복의 여밈과 어깨 단에 짙은 쪽빛 겹선과 섬세한 은색 실 한 줄을 두르고 먹색 천에는 빛이 닿을 때만 보이는 은은한 물결 문직. 가슴의 기존 고름을 깊은 쪽빛 견사 고름으로, 매듭 중심에 작은 은제 테의 청옥 원형 장식과 아래로 짧게 내려오는 한 가닥의 가는 진홍색 매듭 끈. 왼쪽 정면과 오른쪽 사선에서 같은 옷, 동일한 자수 위치와 각도에 맞는 원근. 은실과 옥은 빛을 절제하고 얼굴이 가장 먼저 읽히도록. 한국적인 단아함과 경쾌한 검사의 품격. 갑옷, 견갑, 금장, 왕실 예복, 과한 장식, 높은 깃, 일본풍, 무기, 글자 금지.

3차는 라온 모델 시트, 사용자 그림, 캐릭터 제작 스킬의 assets/illustration.png 순서.

가로 3:2 게임 원화. 한 명의 젊은 성인 남성 환도 검사, 성별의 경계가 흐릿한 깨끗하고 담백한 중성미. 라온의 성별을 바로 짐작하기 힘든 맑고 조용한 얼굴이 중요하다. 첫 이미지 라온의 작고 부드러운 얼굴 골격과 맑은 홍채, 짧은 중안부, 무심하고 솔직한 표정을 70%, 두번째 이미지 검사의 가늘고 차분한 눈과 흑발 질감 30%. 세 번째는 오직 선과 셀 채색 참고. 동일 인물의 정면을 왼쪽, 화면 왼쪽으로 35도 돌린 사선을 오른쪽에. 머리 전체부터 가슴까지 같은 높이 같은 크기, 옅은 회색 배경. 
외모에 힘을 빼고 수수한 공기를 담을 것. 눈높이 카메라에 고개 반듯하게, 맑게 뜬 편안한 가로 타원형 눈, 양끝이 수평이고 눈꼬리만 아주 조금 내려감. 짙은 밤색의 투명한 홍채, 얇고 가벼운 일자 눈썹. 눈 밑 깨끗한 맨살. 볼에 살짝 둥근 양감, 짧고 매끄러운 턱, 콧대 선 없이 작은 코끝 그림자 하나, 색과 광택이 없는 아주 얇은 한 줄의 다문 입. 웃거나 유혹하지 않는 고요한 무표정. 화장기 제로. 진한 속눈썹, 아이라인, 붉은 눈가, 반쯤 감긴 눈, 각진 긴 턱, 도톰한 입술, 긴 목 금지.
헤어는 새로 디자인. 먹색 짧은 쇼트 크롭에 손으로 흐트러뜨린 듯 얇고 불규칙한 여러 가닥의 눈썹 길이 시스루 앞머리, 검은 결 사이 이마가 조금씩 비침. 가르마 없이 앞으로 가볍게 내려옴. 귀가 드러나는 짧은 옆머리와 목덜미에 닿는 가벼운 잔머리. 자연스러운 납작한 두상. 코까지 오는 앞머리, 가운데 가르마, 커튼 머리, 둥근 바가지, 더듬이, 묶음, 장발 금지. 양 귀 장신구 전혀 없음. 한국 조선 한복의 깨끗한 흰 동정, 옅은 잿빛 저고리, 그 위에 짙은 먹남색 민소매 전복, 쪽빛 고름. 절제된 색면, 가느다란 유색 윤곽, 서늘한 자연광, 섬세하고 선명한 2D 애니 셀 채색. 글자 무기 장식 없음.

1차는 사용자 그림, 라온 모델 시트, 캐릭터 제작 스킬의 assets/illustration.png 순서.

가로 3:2 게임 캐릭터 얼굴 원화 한 장. 동일한 24세 성인 남성 환도 검사의 가슴 위 초상 두 개만 좌우로 크게 그린다. 첫 이미지의 매혹적인 중성적 남자 검사 얼굴과 헤어를 주 기준으로 두 번째 라온의 짧은 머리 실루엣과 한쪽 옥 장식을 조합한 독창적인 인물. 세 번째 이미지는 오직 선과 셀 채색, 화면 구성의 화풍 기준. 왼쪽 완전 정면, 오른쪽은 코가 화면 오른쪽을 향한 40도 3/4으로 본인의 오른쪽 귀가 가까이 보인다. 두 그림의 정수리 전체와 어깨, 눈높이, 축척 동일. 균일한 밝은 회회색 배경, 구분선 글씨 무기 손 없음.
첫 이미지의 나른하고 예리한 눈빛이 핵심. 고요하고 서늘한 미남, 섬세하고 길게 빠진 얼굴에 곧은 턱선, 깨끗한 밝은 살빛, 길고 가는 짙은 눈썹, 가로로 길고 바깥 끝이 살짝 올라간 반쯤 뜬 눈과 깊은 먹빛 회녹색 홍채 아래 은은한 옥빛 한 줄, 작은 반사점. 은근히 붉은 눈가, 작은 코 그림자, 다문 가는 무광 입선. 단단한 남성 목과 반듯한 어깨. 윤기 있는 먹흑색 짧은 레이어드 컷, 무게감 있는 비대칭 가르마, 콧등으로 떨어지는 길고 유려한 하나의 S자 앞머리 사이로 양 눈동자 보임. 귀 옆에서 뺨 쪽으로 휘는 끝과 목덜미에 가볍게 뻗친 층. 본인 오른쪽 귀에만 작은 고금색 고리와 짙은 비취 한 알, 검붉은 짧은 견사 술 하나. 검정 동양 무복의 넓은 교차 깃, 백색 속깃과 아주 가는 진홍색 안감 선. 먹색 비단에 빛을 받으면 드러나는 잔 물결 문직. 옷은 간결하게. 세 번째 화풍처럼 가는 유색 윤곽, 부드러운 피부와 정교한 셀 명암, 좌상단 자연광, 겹친 검은 머리 다발 위에 끊어지는 서늘한 회청색 반사광. 여성 장식, 꽃핀, 리본, 긴 머리, 과장된 눈, 미소 금지.

2차는 사용자 그림, 첫 얼굴 쌍 순서.

가로 3:2 한 장에 동일한 24세 남성 검사의 헤어 디자인 두 가지를 좌우로 나란히 비교하는 정교한 게임 일러스트. 첫 그림의 고요하고 퇴폐적인 중성적 미남 얼굴과 자연스러운 흑발이 핵심. 두 번째 그림에서는 서늘한 회녹색 눈과 오른쪽 귀의 비취 술 하나, 그림체만 사용. 두 번째 그림의 둥근 버섯형 보브컷, 정수리 더듬이, 양뺨 감싸는 고양이 수염 같은 끝, X자 교차 앞머리는 완전히 없앤다. 둘 다 정수리 전체부터 허리까지, 거의 정면에서 화면 오른쪽으로 15도 돌아본 동일한 각도 동일한 크기 동일한 의상. 밝은 회색 배경. 글씨 없음.
왼쪽은 첫 이미지처럼 차분하게 가라앉은 실키한 직모의 짧은 흑발. 두상에 밀착된 슬림한 옆머리, 귀와 목선 노출, 7:3 비대칭 가르마에서 한쪽 눈썹 위로 길게 사선으로 쏟아지는 무게감 있는 검은 앞머리와 그 사이 섬세한 잔가닥, 얇은 구레나룻. 매끈한 정수리. 오른쪽은 완전히 다른 한국 사극 미남의 장발, 긴 생머리를 목 뒤 낮게 검붉은 댕기로 단정하게 하나로 묶고 긴 검은 꼬리가 어깨 뒤로 흘러 보인다. 이마가 트이는 자연스러운 흑발 가운데 가르마, 관자에서 턱까지 내려오는 가는 옆머리 두어 가닥. 두 인물 모두 길고 가는 눈매와 매끈한 턱, 무표정한 다문 입, 가늘고 긴 남성 목과 반듯한 어깨.
의상은 조선시대 한국 무관의 군복을 세련되게 재해석. 흰 동정을 정갈하게 댄 옅은 은회색 한복 저고리와 풍성한 소매 위에 깃이 없고 앞이 트인 먹빛 남색 민소매 전복을 겹친다. 옆가슴에 짧은 자주색 한복 고름, 허리에 감아 묶은 짙은 청록색 전대와 매듭, 작은 옥 장식. 검은 비단에 은은하게 짠 한국 구름 문직. 일본풍 기모노 깃과 오비 금지. 절제된 세련미. 섬세한 유색 윤곽, 큰 면으로 흐르는 차가운 머리 반사광, 부드러운 피부와 선명한 셀 명암.
