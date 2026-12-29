# 단홍(Danhong) · 적발 창술사

[동료 등록과 출전 검증](party-seven.md) · ID 18 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Danhong.prefab)

## 현재 작업 정본

2026-12-29 **사용자 외형 확정**. [단홍 얼굴 13차](../../ArtSource/RedLancer/Modular/02_blender/Face360/Danhong_Face360.blend)에 귀밑 경계, 피부 채색과 얼굴 SDF를 반영한 [런타임 Variant](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_Danhong.prefab)를 정본으로 한다. [제작 원본과 재생성 절차](../../ArtSource/RedLancer/Modular/02_blender/Face360/README.md) · [얼굴 원화 360°](../../ArtSource/RedLancer/00_reference/Portrait360/B.html) · [헤어 포함 원화 360°](../../ArtSource/RedLancer/00_reference/Portrait360/H.html)

- [귀밑 경계와 얼굴 피부 보정 전후](../../ArtSource/RedLancer/Modular/04_review/DanhongSkin.jpg). 양쪽 귀 아래에서 재질이 바뀌는 곳의 피부색과 목 음영을 맞추고 단홍 전용 가림 맵의 UV 여백을 정리했다. 광대·눈 아래·관자·코끝·귓바퀴를 2K 피부와 눈가 텍스처에 반영했다. [변경 전 원본](../../ArtSource/RedLancer/Modular/04_review/Archive/Face360/BeforeJaw/)을 보관했다.
- 얼굴과 눈가에 [단홍 전용 16방향 SDF](../../Assets/08.Models/Characters/Runtime/Player/Danhong/Danhong_PortraitSDF.png)를 연결했다. PlayerSkin의 RestXY 모드와 선형 R8을 쓰며 기존 고정 가림은 껐다. 저장한 플레이어 프리팹을 편집 모드에서 15° 간격 24방향, HD 헤어 착용 9방향, 광원 7방향으로 확인했다. 양눈·단독 감기 8단계와 상하좌우 시선, 자동 감기·복원을 재검사했다. 피부 변경 후 게임 내 조명과 대화 장면은 별도로 검증하지 않았다.
- 눈매와 관자 색 경계를 고치고 양쪽 안구 회전축, 눈꺼풀과 속눈썹을 연결했다. 얼굴·눈썹 14,120삼각형, 각 안구 12,096삼각형이다. 기존 메시 세 개와 눈 재질, 프리팹 GUID를 유지했다. Portrait25의 입꼬리와 아랫입술, HD 헤어, 의상, 무기 연결은 보존했다.
- Unity에서 저장된 플레이어 프리팹을 다시 열어 좌우 감기와 양눈 감기 각 8단계, 상하좌우 주시, 자동 깜빡임과 복원, 스킨과 표시 범위를 확인했다. 기본·중간·완전 감기와 윙크, 시선 이동을 직접 렌더와 BakeMesh로 확인했다. 완전 측면에서 홍채가 가늘게 보이며 코와 입 안쪽의 기존 자체 교차는 남는다.
- 피부 보정 전 RiverBasin4km 격리 새 게임에서 청운으로 시작해 개발 치트로 단홍을 해금했다. 동료와 교대 후 리더 양쪽에서 새 얼굴과 안구, HD 헤어가 로드됐다. 대기 403프레임에서 자동 감기 최대 97.69와 열린 상태 복귀를 확인했다. 새 오류 0건, 격리 Play 종료. 자연 영입과 실제 대화 연출은 검증하지 않았다. 단홍 무게 프로필의 표준 배율 대체, 비활성 VideoPlayer와 그래픽 링 버퍼 경고가 있었다.

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Danhong.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 안감을 포함한 상하의와 장화를 보정했다. 기준 자세에서 의상 교차는 57 → 12쌍, 장화는 2,178 → 1,800쌍이다. 밑창과 손 마감 안쪽 접촉은 남는다.

2026-12-27 [단홍 얼굴 원화](../../ArtSource/RedLancer/00_reference/portrait.png)에 맞춰 HD 헤어의 착용 위치를 조정했다. [원화와 Unity 수정 전후 비교](../../ArtSource/RedLancer/Modular/04_review/HairFit/index.html) · [정면](../../ArtSource/RedLancer/Modular/04_review/HairFit/front.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/HairFit/portrait.png) · [편집본](../../ArtSource/RedLancer/Modular/02_blender/Danhong_HairFit.blend) · [검사 결과](../../ArtSource/RedLancer/Modular/04_review/HairFit/checks.json)

- 정수리 높이를 유지하고 가르마를 낮췄다. 중앙 앞머리 끝은 정면 기준 왼쪽으로 약 13픽셀, 아래로 약 33픽셀 옮겼다. 화면 왼쪽의 큰 다발은 눈썹을 덮고 가는 가닥은 동공 위를 지난다. 땋은 머리는 어깨 바깥쪽으로 기울였다. 픽셀은 720×720 정면 촬영 기준이다.
- 기존 `Danhong_HairHD.asset`의 GUID, 정점 순서, 삼각형, UV, 가중치와 바인드 포즈를 유지했다. Blender에서 기본 자세의 옷·몸체·귀걸이 교차와 땋은 머리 24자세의 자체 교차가 없었다. Unity에서 저장된 플레이어 프리팹을 여섯 방향으로 촬영했고 모션 6종 72자세에서 표시 경계 초과가 없었다. 위치 조정 후 Play는 실행하지 않았다. 외형과 실시간 물리는 사용자 테스트 대기.
- [재생성 스크립트](../../ArtSource/RedLancer/Modular/02_blender/HairHD/) 중 `fit_portrait.py`를 Blender 배경 모드에서 보관한 `Danhong_HairHD.blend`에 `-- save`로 실행한다. 출력한 `output/danhong-hair-fit/fit.bin`은 `Fit.cs.txt`로 **위치 보정 전** HD 메시에 한 번만 반영한다. `rig_check.py`는 새 편집본에서, `Verify.cs.txt`는 Unity에서 실행한다.

### 이전 HD 헤어 최초 연결

2026-12-27 단홍의 [런타임 Variant](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_Danhong.prefab)에 HD 헤어를 연결했다. [Unity 교체 전후와 플레이 화면](../../ArtSource/RedLancer/Modular/04_review/HairHD/index.html) · [검사 결과](../../ArtSource/RedLancer/Modular/04_review/HairHD/checks.json). 외형과 전투 중 흔들림의 최종 판정은 사용자 테스트 대기.

- [헤어 4면도](../../ArtSource/RedLancer/Modular/00_reference/hair_hd/sheet.png)와 [생성 기록](../../ArtSource/RedLancer/Modular/01_tripo/hair_hd.json)을 기준으로 [Tripo HD 3.5 원본](../../ArtSource/RedLancer/Modular/01_tripo/hair_hd.glb)을 보관했다. [편집본](../../ArtSource/RedLancer/Modular/02_blender/Danhong_HairHD.blend)은 Palm23 사본에서 헤어를 맞춘 파일이다. 현재 얼굴과 의상은 Unity Variant를 기준으로 한다.
- 원본 4,943,722삼각형에서 UV와 접힌 모양을 유지하며 감량하고, 겹친 면과 비다양체 모서리를 정리했다. 37,732삼각형 후보는 앞머리에서 최대 10.20mm 차이가 났다. 51,712삼각형을 선택했다. 원본을 두상에 맞춘 뒤 196,362점을 뽑아 최종 표면까지 측정한 거리는 95백분위 0.30mm, 최대 3.51mm다. 기본 자세에서 두상과 맞물리는 부분은 남아 있고, 헤어 자체·옷·몸체·귀걸이 교차는 없었다.
- `Danhong_HairHD.asset`은 Unity 정점 35,310개에 재질 한 개를 쓴다. 기존 본과 바인드 포즈 83개를 유지하고 Head와 Braid0~4에 가중치를 줬다. 머리의 렌더링 경계는 Head를 따른다. 기존 `Cloth_Braid`와 부모 `PlayerModel_RedLancer.prefab`은 그대로다. 창과 기본 착장 합계는 133,534삼각형이다.
- 창 대기·달리기·일반 공격·방어·좌측 회피·강공격을 12자세씩 검사했다. 72자세 모두 헤어가 표시 범위 안에 있었다. RiverBasin4km 격리 Play에서 청운으로 시작해 단홍을 해금하고 교체한 뒤 27.2m 이동했다. 땋은 머리와 허리 천 물리가 동작했고 새 오류 없이 종료했다. 전투 중 실시간 물리와 의상 간섭은 별도 확인이 필요하다.
- [재생성 스크립트](../../ArtSource/RedLancer/Modular/02_blender/HairHD/)는 저장소 루트에서 `decode.mjs`(meshoptimizer 1.3.0), `fit.py low52000`(NumPy, SciPy), Palm23을 연 Blender 5.2 배경 모드의 `assemble.py -- qa save` 순서로 실행한다. `Import.cs.txt`는 Unity에서 처음 에셋을 만들 때만 쓴다. 이미 연결된 에셋은 메타와 GUID를 유지한다. `Preview.cs.txt`와 `Verify.cs.txt`는 저장한 프리팹의 비교와 모션 검사에 쓴다.

### 이전 Portrait25

2026-12-26 입꼬리와 아랫입술을 보정한 Portrait25가 사용자 외형 검수를 통과했다. [정면](../../ArtSource/RedLancer/Modular/04_review/Portrait25/passF0.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/Portrait25/passF1.png) · [목깃과 버클](../../ArtSource/RedLancer/Modular/04_review/Portrait25/passF2.png) · [측광 A](../../ArtSource/RedLancer/Modular/04_review/Portrait25/passF3.png) · [측광 B](../../ArtSource/RedLancer/Modular/04_review/Portrait25/passF4.png) · [얼굴 보정 전](../../ArtSource/RedLancer/Modular/04_review/Portrait25/passA0.png).

- `PlayerModel_Danhong.prefab`은 `Danhong_Tailored.asset`과 `RL_outfit0.mat`의 `Danhong_Trim.png`를 쓴다. [의상 재생성 스크립트](../../ArtSource/RedLancer/Modular/02_blender/tailored25.cjs)는 `Sash22.asset`, `RL_outfit0.png`, [가죽 결 원본](../../ArtSource/RedLancer/Modular/00_reference/LeatherGrain.png)에서 자수 중간본을 메모리에만 만들고 최종 메시와 색상 맵을 저장한다. 중간 파일 없이 재생성한 두 파일과 각 `.meta`가 검수본과 바이트 단위로 일치했다.
- 피부는 Danhong_Portrait와 Danhong_Neck, 눈은 원래 RL_head0 색상 맵을 쓴다. 얼굴과 눈은 밉맵 1단계다. 목 그늘은 색상 맵에 구웠다.
- [얼굴 메시](../../Assets/08.Models/Characters/Runtime/Player/Danhong/Danhong_Face.asset)의 화면 오른쪽 입꼬리 위로 입안이 비치던 틈 두 곳을 메우고 아랫입술의 갈라진 UV 경계 정점 두 개를 같은 위치에 맞췄다. 원본 FBX에서 얼굴을 다시 분리하면 이 수정이 빠진다. UV와 스킨 가중치는 유지했다. Unity 프리뷰 [수정 전](../../ArtSource/RedLancer/Modular/04_review/Portrait25/MouthBefore.png) · [수정 후](../../ArtSource/RedLancer/Modular/04_review/Portrait25/MouthAfter.png) · [위에서 본 입술](../../ArtSource/RedLancer/Modular/04_review/Portrait25/MouthHigh.png).
- 플레이어 프리팹 착용 상태에서 의상 39,130, 몸체 4,846, 장화 5,296, 손목 장갑 2,640, 머리카락 14,799, 얼굴과 눈 15,903, 손바닥 2,300, 귀침·눈빛·귀걸이·소매 안감 1,884, 창 9,823으로 총 96,621삼각형이다. 창 방어 보행 3방향 24자세에서 의상 정점 수와 좌표 범위를 검사했다. 정리 전후 플레이어 프리팹의 Unity 의존성 해시가 일치했다.

### 이전 Fit24

2026-12-26 단홍의 Unity 착용본은 아래 spear23을 바탕으로 `PlayerModel_Danhong.prefab`에서 장화와 얼굴을 교체했다. 원본 FBX와 Palm23에는 이 변경이 없다.

- `Danhong_BootFit.asset`에서 입구 폭과 발끝 위치를 조정했다. [장화 정면](../../ArtSource/RedLancer/Modular/04_review/Fit24/lit3.png). 창 방어 전진·좌측·후진 각 8자세에서 발 본 기준 하단 좌우 중심 차이는 원본 평균 24.6mm에서 7.5mm로 감소했다.
- `RL_outfit0.mat`에 4096² `Danhong_Embroidery.png`를 연결했다. [허리 천](../../ArtSource/RedLancer/Modular/04_review/Fit24/lit0.png), [갑주 앞](../../ArtSource/RedLancer/Modular/04_review/Fit24/lit1.png), [갑주 뒤](../../ArtSource/RedLancer/Modular/04_review/Fit24/lit2.png). 갑주와 버클 형상은 유지했다.
- 얼굴 14,404면, 왼눈 744면, 오른눈 752면으로 원본 15,900면을 분할했다. 눈은 기존 표면을 분리한 스킨 메시로 독립 회전용 구체가 아니다. Head 본 기준 lilToon SDF에 좌우 경계, 기존 노멀 혼합률, 음영 강도를 RGBA 순서로 기록했다. [측광 A](../../ArtSource/RedLancer/Modular/04_review/Fit24/view0.png), [측광 B](../../ArtSource/RedLancer/Modular/04_review/Fit24/view1.png).
- Unity 프리뷰로 확인했다. 실제 맵 조명과 전투 중 착장 품질은 사용자 테스트 대기.

2026-12-21 사용자 지정으로 **창 플레이어 검수본 spear23**을 후속 제작 기준으로 확정했다. 수정은 아래 용도에 맞는 파일의 사본에서 시작한다.

| 용도 | 기준 파일과 적용 범위 |
|---|---|
| Unity 플레이어 | [PlayerModel_Danhong.prefab](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_Danhong.prefab) · [Sash22 의상](../../Assets/08.Models/Characters/Runtime/Player/Danhong/Sash22.asset)과 [Palm23 반장갑](../../Assets/08.Models/Characters/Runtime/Player/Danhong/Palm23.asset)을 재정의한 Variant. 공용 창 모션, 전용 창의 손·등 소켓과 조준 보정, [툰 재질 13개](../../ArtSource/RedLancer/Modular/04_review/spear23/Toon.txt)를 유지한다. |
| Blender 구동 | [RedLancer_Palm23.blend](../../ArtSource/RedLancer/Modular/02_blender/RedLancer_Palm23.blend) · [Sash22](../../ArtSource/RedLancer/Modular/02_blender/RedLancer_Sash22.blend)의 허리 천과 Palm23 장갑을 모두 포함한다. |
| Blender 외형 | [착의 r18](../../ArtSource/RedLancer/Modular/02_blender/Adult_TPose_r18.blend)과 [기본 몸체 r08](../../ArtSource/RedLancer/Modular/02_blender/Adult_Base_TPose_r08.blend)을 각각 보존한다. |
| Unity 부모 | [PlayerModel_RedLancer.prefab](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_RedLancer.prefab)과 [RedLancer.fbx](../../Assets/08.Models/Characters/Runtime/Player/Danhong/RedLancer.fbx)는 Sash21이다. 플레이어 검수 시 위 Variant를 사용한다. |

[SHA-256 목록](red-lancer-spear23.sha256)에 저장소 루트 기준 70개 파일을 기록했다. Unity 모델 폴더와 메타, Blender 5종, 적용 스크립트 3개, 검수 HTML·확인 기록 2개·영상 4개를 포함한다. `04_review/spear23/PlayerModel_RedLancer.prefab`은 현재본과 GUID가 같은 **수정 전 보관본**이다. 재생성 순서는 Player22 → Apply23 → Adopt23다.

**검증 범위** · [격리 플레이와 영상](../../ArtSource/RedLancer/Modular/04_review/spear23/index.html)에서 임시 교체한 모델의 창 공격·이동·실시간 물리를 확인했다. Sash22는 실행 중 적용해 촬영했고 같은 보정을 저장한 뒤 [재로드 검사](../../ArtSource/RedLancer/Modular/04_review/spear23/Saved.txt)까지 마쳤다. 저장본 재스폰과 실제 적 상대 판정은 남아 있다.

**다음 검수** · 공격 2의 허리 천 교차, 왼손 이탈과 장갑 노출, 땋은 머리와 목 접촉, 달리기 접지부터 확인한다. 야간·실내·원거리 화면, 렌더링·물리 비용과 기존 캐릭터 회귀도 미검증이다. 사용자 미술 검수 및 정식 캐릭터 등록은 별도 대기 상태다. 이름·ID·전투 콘셉트는 확정하지 않았다.

## 창 모션 검수

[현재 작업 정본](#현재-작업-정본)의 채택 근거는 9번에 있다. 1~8번은 각 단계 당시의 기록이다.

1. [Sash21 재임포트](../../ArtSource/RedLancer/Modular/04_review/spear22/fbx.json)에서 r18·기본 r08 해시 일치 확인 후 83본 부모, 메시 11개 좌표(최대 차이 0.0003 mm 미만), 천 438정점 합산 가중치를 대조했다. Sash21 SHA-256 `21F2B3CD9E2617EE143CB1A3CAE2A6A294D0ED5897692EBF215976600AD821BA`, FBX `AE00849BB356F6186E86E88B6C2AF712A9F855A5190CAD0A0E33444020042F46`. [Unity 검사](../../ArtSource/RedLancer/Modular/04_review/spear22/audit.txt)에서 Avatar 유효, 스킨 본·재질 누락 0, 바인드 원점 오차 최대 0.0004 mm 미만. 재촬영 후 check21.py -- Latest로 검사한다.

2. [Sash21 Unity](../../ArtSource/RedLancer/Modular/04_review/sash21/Latest.csv) → [Sash22 프리뷰](../../ArtSource/RedLancer/Modular/04_review/sash21/Sash22.csv)에서 동일 667면·105시점 의상 교차 4,925→2,490쌍, 발생 105→52시점, 장화 양쪽 0. 공격 2의 40%가 최악(486→435). [Blender 사본](../../ArtSource/RedLancer/Modular/02_blender/RedLancer_Sash22.blend)과 Unity 임시 메시는 허벅지 옆만 최대 26 mm 옮겼고 고정 웨이트·밑단·물리는 유지했다. 대퇴골 가중치를 앞당긴 Fit은 총 7,983쌍으로 기각했다. 다른 캐릭터 임포트가 이어져 Play 보류. 이 단계에서는 Sash21을 유지했다.

3. [Arin](../../ArtSource/RedLancer/Modular/04_review/spear22/Arin.csv)과 [RedLancer](../../ArtSource/RedLancer/Modular/04_review/spear22/Red.csv)에 [Player/Spear](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Spear/) 12종을 41시점씩 적용. 클립 경로·시각 492행 일치. 손목 간격 차이 최대 30.8 cm(전방 회피 7/40), 왼 무릎 내각 차이 최대 4.82°(걷기 30/40). 체형 차이 포함. 한 주기 정적 샘플로 KCC 접지·전환·판정은 미검증.

4. 전용 창 전장 1.960 m. [플레이어 창 11종 231표본](../../ArtSource/RedLancer/Modular/04_review/spear22/Grip.csv) 중 대기·공격에서 왼손이 창 앞쪽 축 75 mm 이내인 26표본을 [분석](../../ArtSource/RedLancer/Modular/02_blender/measure22.py)했다. 파지점 8 mm 이동 시 [관절 중심과 축 거리](../../ArtSource/RedLancer/Modular/04_review/spear22/Contact.csv) 중앙값 오른손 19.9→14.0 mm, 왼손 37.9→38.4 mm. 왼손은 악화되어 채택 보류. 손가락 표면·판정 접촉을 뜻하지 않는다.

5. [미등록 플레이어 검수 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_Danhong.prefab)은 Sash21 부모의 Variant다. 생성기는 기존 상시 파지 렌더러를 숨겨 회전 원본으로 사용하고, Weapon/Spear에서 오른손·등 소스 두 개와 WeaponSocketBinding, 창 앞쪽 1.064 m 길이의 MainWeapon 상자를 연결한다. 8 mm 파지 후보는 이 사본에만 적용했다. CharacterModelData, Animancer, PlayerEquipment 등은 [저장 결과](../../ArtSource/RedLancer/Modular/04_review/spear22/Player.txt) 참조. 캐릭터 정의·ID·선택 등록 없음. KCC·IK·장비 교체·공격 판정은 실제 스폰에서 재검증한다.

6. [편집 모드 재검사](../../ArtSource/RedLancer/Modular/04_review/spear22/Socket.txt)에서 손·등 소스 2개와 공용 Resolver, 실제 골반 본·Avatar·Animancer 연결 확인. [공격 자세](../../ArtSource/RedLancer/Modular/04_review/spear22/PlayerAttack.png)는 제약 소스 위치를 수동 적용했다. T포즈 의상 뒷면을 측정해 등 소켓을 몸쪽으로 72 mm 옮겼다. 기존 툰 13종 보존. 다른 작업의 격리 Arin 세션은 사용하지 않았다. 실제 TPS 및 실내외 광원 재검수 대기.

7. [사진 확대·동작별 수치 검수](../../ArtSource/RedLancer/Modular/04_review/spear22/index.html)에서 사진·데이터 51개 경로와 스크립트 문법을 확인했다. [Sash22 검수용 FBX 재임포트](../../ArtSource/RedLancer/Modular/04_review/spear22/fbx22.json)도 일치. Sash21 스킨 73,410정점·64,658삼각형·12슬롯(창 제외). 실제 드로우콜·물리 비용·LOD·회귀·원속도 영상 미수행. 다음에는 Editor 단독 사용 가능 시 격리 READY 확인 후 물리 계측 후보를 검사한다. 모델 단독 고정 위치용으로 실제 KCC 이동과 구분하며 실행 전후 물리 꺼짐·켜짐과 실제 스폰을 별도 기록한다.

8. [반장갑 구동 사본](../../ArtSource/RedLancer/Modular/02_blender/RedLancer_Palm23.blend)은 Sash22에서 [장갑 외피](../../ArtSource/RedLancer/Modular/02_blender/palm23.py)만 손목부터 최대 2 mm 확장했다. Blender T포즈의 피부·장갑 교차 삼각형 쌍은 2,953→563. [기존 플레이어 사본](../../ArtSource/RedLancer/Modular/04_review/spear23/PlayerModel_RedLancer.prefab)과 메타 보관. Unity 동작 검수와 분리한다.

9. [실시간 물리·TPS 검수와 30fps 영상 4개](../../ArtSource/RedLancer/Modular/04_review/spear23/index.html) · 공용 창 조준과 반장갑 적용 · 천 채택. **플레이어 검수 정본은 [Danhong](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_Danhong.prefab)**. 부모 PlayerModel_RedLancer.prefab과 FBX는 Sash21 유지. Variant만 [Sash22](../../Assets/08.Models/Characters/Runtime/Player/Danhong/Sash22.asset)·[Palm23](../../Assets/08.Models/Characters/Runtime/Player/Danhong/Palm23.asset) 메시로 재정의했다. [재로드](../../ArtSource/RedLancer/Modular/04_review/spear23/Saved.txt)에서 Avatar 유효, 스킨 11개와 누락 본 0개 확인. 1~8번은 적용 전 과정을 기록한 것이다.

- [셰이더](../../ArtSource/RedLancer/Modular/04_review/spear23/Toon.txt) 13개 지원, lilToon 8개·외곽선 5개 기존값 유지. [손](../../ArtSource/RedLancer/Modular/04_review/spear23/Hands.csv) 210시점 총 교차 637,970→178,142쌍. 중지 노출이 일부 남고 피부를 줄이는 시안은 총 교차가 늘어 기각했다. Arin 전용 맵을 공용 Humanoid_Player_AnimationSet으로 교체했다. 창 조준 +Z·손 소켓 회전 약 0.6도·보조 손 인식 거리 16cm를 적용했다. 기존 Arin 맵도 창 슬롯 자체는 같은 공용 세트를 참조했다.
- 동시 실행과 [집계](../../ArtSource/RedLancer/Modular/04_review/spear23/Summary.csv)에서 원본 켬·Sash22 켬·Sash22 끔 의상 교차 9,064·4,543·4,237쌍, 장화 모두 0. 고정 위치 134시점, Sash22 켬 최악은 공격 2의 37.3%에서 453쌍. 영상 비교는 별도 재생으로 마찬가지로 기본 모델에 천만 바꾼다. 검수용 데이터는 손·천·본·판정 형상이고 실제 적 피해·관통 깊이는 미검증이다.
- 격리 세션 20261221_190042_105 READY 후 Raon 슬롯 임시 교체. Reine은 타이틀 직접 선택 불가. 인스턴스 전용 정의에 공용 창 기술과 장비를 연결했다. 임시 모델 교체와 입력 검증이며 정식 등록·진행 근거로 쓰지 않는다. RiverBasin4km에서 FootIK·KCC 연결, 머리와 천 실제 실행, 창 공격 1~3·강공격·스텝·중단 복귀 확인. 첫 TPS는 Sash21, 두 번째는 런타임 Sash22로 촬영 후 같은 정점 보정을 저장했다. 저장본 재스폰은 미수행. [계측](../../ArtSource/RedLancer/Modular/04_review/spear23/Trace.csv) 419개 전부 물리 두 개 실행. [판정 시작](../../ArtSource/RedLancer/Modular/04_review/spear23/RL23New-events.csv) 5시점 모두 창 표시. 세션 시작 중 기존 오류가 있었고 기록 기준 logMark 55 이후 추가 오류 0, 경고 1. STOPPED 확인.
- [이동 검사](../../ArtSource/RedLancer/Modular/04_review/spear23/RL23New.json)에서 일반 보행 오른발 최대 37.9mm(6표본), [측면](../../ArtSource/RedLancer/Modular/04_review/spear23/RL23Foot.json)에서 창 달리기 45프레임의 지지 표본 없음. 속도·접지 튜닝 보류. 다음 검수는 공격 2 허리 고정부, 왼손 이탈, 땋은 머리와 목의 접촉, 스폰 후 적 상대 판정, 야간·실내·원거리, 물리 비용과 드로우콜·회귀다. 사용자 미술 검수 대기.

## Blender 작업 정본

착의 제작 정본은 오른쪽 귀 위 옆머리까지 수정한 r18이다. 6단계 구동 사본(정리됨)과 [Unity 모델 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_RedLancer.prefab)을 분리했다. 기본 몸체는 r08을 유지한다. r17은 이전 착의 정본, r16은 경량 비교본, r15는 셰이프 키가 있는 조형본으로 보존한다.

| 용도 | 채택 시 SHA-256 |
|---|---|
| [착의 r18](../../ArtSource/RedLancer/Modular/02_blender/Adult_TPose_r18.blend) | `655B90029B8CA5B3BA4A1C876332EA0BD8897DCAB00EA259F7A801FE9D339181` |
| 이전 착의 r17(정리됨) | `21E9496E3FA42BBF3A6B31DDE847DD7EC264F079E902454B1A049505574536AB` |
| 이전 착의 r15(정리됨) | `1C026CBBDC049E0769D27ABA43C413279D55D40C4173CBFEECAD64EF0B0079B6` |
| 이전 착의 r09(정리됨) | `F84C6B0F617E11B7CD09EE5AB8768B0B8FE86C20AE2C1FE9B9E3A0712BA574A2` |
| [기본 몸체 r08](../../ArtSource/RedLancer/Modular/02_blender/Adult_Base_TPose_r08.blend) | `DEEB557F2FFB9EA0E82024B525C44E2C8194B84A4488C9401ACCB1192C95F070` |

[정본과 이전 버전 비교](../../ArtSource/RedLancer/Modular/04_review/index.html)에서 전신과 상체를 확인한다. 아래 버전별 검수 상태는 당시 기록이다.

## 장비 착용 T포즈

[사진 8장과 원본 저장](../../ArtSource/RedLancer/Modular/04_review/equipped/RedLancer_TPose.html) · [촬영 스크립트](../../ArtSource/RedLancer/Modular/02_blender/equipped.py) · [HTML 묶기](../../ArtSource/RedLancer/Modular/02_blender/packEquipped.cjs)

RedLancer_Sash21.blend의 장비 착용 모델과 전용 창으로 정면·사선·좌우·후면, 상의·허리 장식·창과 장갑을 촬영했다. 창을 세워 들도록 촬영 사본에서만 오른손과 창 위치를 조정했다. 좌우는 얼굴과 창의 겹침을 피하도록 비스듬히 본다. Blender 정지 렌더로 실제 Unity 파지·툰 재질·천 시뮬레이션 검증과 구분한다.

## 허리 천 충돌

- [Sash21 구동 사본](../../ArtSource/RedLancer/Modular/02_blender/RedLancer_Sash21.blend)과 [부모 프리팹](../../Assets/08.Models/Characters/Runtime/Player/Danhong/PlayerModel_RedLancer.prefab)을 기준으로 작업했다. 이전 구동 사본과 [수정 전 Unity 파일](../../ArtSource/RedLancer/Modular/04_review/sash21/base/)은 보존했다. 아래 6단계 설정은 이전 버전이다.
- 골반에 매달린 6본 한 줄을 왼쪽 대퇴골 기준 앞·중앙·뒤 9본씩 총 27본으로 바꿨다. 허리 매듭은 골반과 대퇴골 사이에서 가중치를 보간한다. Magica Cloth의 연속된 세 줄을 면으로 연결하고 가장자리 충돌을 사용한다. 골반·양쪽 허벅지·양쪽 종아리 캡슐 5개를 연결했다. 땋은 머리 설정은 유지했다.
- 재생성은 [Blender 스크립트](../../ArtSource/RedLancer/Modular/02_blender/sash21.py)를 이전 RedLancer_Humanoid.blend에서 실행하고 -- 뒤에 내보낼 폴더를 준다. 기존 FBX의 메타와 재질을 보존해 임포트와 빌드를 적용한다. Unity 편집 모드에서 유효한 Avatar 51본, 누락 스킨 본 0개, 천 루트 3개와 충돌체 5개를 확인했다.
- [수정 전 공격](../../ArtSource/RedLancer/Modular/04_review/sash21/BeforeDetail.png) · [1차 수정 공격](../../ArtSource/RedLancer/Modular/04_review/sash21/AfterDetail.png) · [1차 바깥쪽](../../ArtSource/RedLancer/Modular/04_review/sash21/AfterOuter.png). 정적 촬영에서 대기·걷기·달리기·공격 1·공격 2 순으로 각 21시점을 기록하고 [교차 검사](../../ArtSource/RedLancer/Modular/02_blender/check21.py)로 천 가중치가 세 꼭짓점 모두 0.2를 초과하는 삼각형과 나머지 의상 중 천 가중치가 없는 삼각형, 장화를 비교한다. 가중치에 따라 검사 면 수가 달라지며 삼각형 쌍 수는 관통 깊이나 화면상 면적이 아니다.
- [수정 전](../../ArtSource/RedLancer/Modular/04_review/sash21/Before.csv)과 [1차](../../ArtSource/RedLancer/Modular/04_review/sash21/After.csv) 비교 후 허리 고정부와 밑단 여유를 추가 조정했다. [최종 가중치의 오프라인 추정](../../ArtSource/RedLancer/Modular/04_review/sash21/Estimate.csv)은 1차 Unity BakeMesh 결과와 기준 자세에서 대퇴골·골반 변환을 최소제곱으로 복원해 새 정점에 적용했다. 창 공격 1의 45%에서 의상 교차는 286쌍에서 22쌍으로 줄었고 남은 쌍은 기준 자세 높이 90cm 이상 고정부에 모였다. 105시점 중 장화 교차는 7시점에서 0으로 감소했다. 다른 자세에서 의상 교차가 남는다.
- 최신 FBX 재촬영과 Sash22 실시간 비교는 [창 모션 검수](#창-모션-검수) 9번에 기록했다. 두 번째 찌르기에서 남은 교차와 급회전 중 걸림을 재검수한다.

## 툰 재질

[원화](../../ArtSource/RedLancer/Modular/00_reference/r02/assembly.png) · [5개 구도 전후 비교](../../ArtSource/RedLancer/Modular/04_review/toon20/index.html) · 촬영 스크립트 · [조정 전 재질 보관본](../../ArtSource/RedLancer/Modular/04_review/toon20/base/)

- [모델 폴더](../../Assets/08.Models/Characters/Runtime/Player/Danhong/)의 전용 재질 13개를 수정했다. 얼굴은 따뜻한 그림자와 부드러운 경계, 머리는 구리빛 하이라이트와 림라이트, 천은 무광, 가죽과 창 장식은 서로 다른 반사 강도로 조정했다. 의상 한 장에 포함된 갑옷과 자수는 기존 색 지도를 공유한다. 원본 텍스처 참조와 프리팹은 유지했다.
- Unity 편집 모드에서 저장본을 다시 읽어 lilToon 8개와 외곽선 변형 5개 모두 지원 확인. 외곽선 대상은 얼굴·머리·의상·장화·창이다. 첫 시안에서 과한 머리 채도와 역광 암부를 낮췄다. 정면·사선·역광·창 공격·후면을 각 1280×1280으로 비교했다. 아래 리깅 단계 이미지는 재질 변경 전이다.
- 사용자 테스트 대기. 실제 TPS의 순광과 역광에서 눈매·턱선, 카메라 회전 중 가는 잔머리의 깜빡임, 달릴 때 자수와 창 장식의 반사 강도를 확인한다. 편집 모드 촬영은 실제 맵 조명과 물리 실행을 포함하지 않는다.

## 6단계 Humanoid와 창

- 리깅과 FBX 추출은 저장소 루트에서 Blender 백그라운드로 r18을 열어 실행한다. 원본 해시 일치 확인. 공용 축을 사용한 51본과 땋은 머리 5본, 왼쪽 허리 천 6본을 구성했다. 창은 r18에 숨겨진 전용 메시를 분리했다. 파지점 단면의 지름은 약 34mm다.
- Unity 편집 모드에서 Avatar, 프리팹 구성, 검사와 촬영 순으로 MCP execute_code에서 실행한다. 재생성 시 기존 프리팹 수동 조정을 먼저 대조한다. 모델과 제작 자료는 로컬 Git 제외 경로다.
- Unity에서 유효한 Humanoid Avatar 51본, 스킨 11개와 창 렌더러 1개, Magica Cloth 2개를 확인했다. 머리는 가슴·왼팔, 허리 천은 양쪽 허벅지·왼쪽 종아리 캡슐과 충돌하도록 설정했다. [정지 프리뷰](../../ArtSource/RedLancer/Modular/04_review/rig19/Rest.png).
- 오른손 ParentConstraint가 기존 창병의 추가 본 경로를 구동한다. 무기 곡선이 포함된 [창병 모션](../../Assets/10.Datas/Actor/HumanoidSpear/Motions/)을 사용한다. 전용 창은 오른손에 고정하고 RotationConstraint로 Spear_Root 회전만 받는다. 걷기 클립에서 창이 축소되던 현상을 수정했다. 상시 파지 모델이므로 장착 해제나 손 안에서 창대가 미끄러지는 이동 키는 반영하지 않는다. 실제 액터나 장비 등록, 전투 판정 변경은 하지 않았다.
- 편집 모드 재검사에서 스킨 정점 73,410개, 렌더러 12개의 재질 수와 서브메시 수 일치. 허리 천은 바지와 겹친 부분까지 연결 성분 510정점으로 분리해 가중치를 지정했다. 창병 클립 49개에서 검색한 무기 경로 4개가 프리팹과 일치했다.
- [대기](../../ArtSource/RedLancer/Modular/04_review/rig19/Idle.png) · [걷기](../../ArtSource/RedLancer/Modular/04_review/rig19/Walk.png) · [달리기](../../ArtSource/RedLancer/Modular/04_review/rig19/Run.png) · [공격 1](../../ArtSource/RedLancer/Modular/04_review/rig19/Attack_1.png) · [공격 2](../../ArtSource/RedLancer/Modular/04_review/rig19/Attack_2.png) · [오른손 확대](../../ArtSource/RedLancer/Modular/04_review/rig19/IdleGrip.png). 5개 클립 각 21시점에서 제약 변환을 직접 계산하고 BakeMesh로 자세를 확인했다. 창 배율 1, 설정한 파지점에서 축까지 0.0mm. 실제 손 접촉 오차와 구분한다. 반지름 약 17mm인 창대 축에 가장 가까운 오른손 부근 몸체 정점 거리는 0.9~10.9mm로 일부 파고듦이 남는다. 실시간 제약 순서와 Magica Cloth 실행은 미검증이다.
- 사용자 테스트 대기. 실제 TPS에서 달리기와 급정지 중 땋은 머리와 천의 복귀, 다리 관통, 공격 전환에서 양손과 창대의 접촉을 확인한다.

## 오른쪽 귀 위 옆머리 r18

**사용자 지정으로 Blender 착의 정본 채택.** [표시 부위 확대와 측면 50%·100% 비교](../../ArtSource/RedLancer/Modular/04_review/fit18/index.html) · [r18 착의 정본](../../ArtSource/RedLancer/Modular/02_blender/Adult_TPose_r18.blend) · [수정 스크립트](../../ArtSource/RedLancer/Modular/02_blender/fit18.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/fit18/audit.json) · [시험 자세](../../ArtSource/RedLancer/Modular/02_blender/skin18.py)

r17 사본에서 오른쪽 관자와 귀 위 모발 정점 395개를 조정했다. 귀 위 748개 지점에 측면으로 광선을 쏴 피부가 먼저 보이는 곳을 세면 717개에서 13개로 줄었다. 귀·눈썹 검사 영역 교차와 면 뒤집힘은 0건이다. 헤어의 면 구성·UV와 나머지 메시 11개의 정점 위치를 대조했다. 전체 머리와 모발 교차는 573쌍 남았다. r18 SHA-256은 `655B90029B8CA5B3BA4A1C876332EA0BD8897DCAB00EA259F7A801FE9D339181`이다.

## 5단계 윤곽과 텍스처 수정 r17

**이전 Blender 착의 정본.** [21개 구도와 시험 자세 비교](../../ArtSource/RedLancer/Modular/04_review/fit17/index.html) · r17 착의본(정리됨) · [부위별 비용과 베이크](../../ArtSource/RedLancer/Modular/04_review/fit17/audit.json) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/fit17/r17check.json)

r15와 r16은 해시를 대조해 보존을 확인했다. r17 SHA-256은 `21E9496E3FA42BBF3A6B31DDE847DD7EC264F079E902454B1A049505574536AB`이다. 창을 제외한 착의 기준으로 실루엣과 명암을 우선해 r16보다 삼각형을 8,918개 더 사용했다. 표시 메시 11개, 삼각형 64,658개, Blender 정점 38,007개, UV·법선 분리 조합 72,939개다. Unity 임포트 정점과 성능은 미측정이다.

1. [형상 재구성](../../ArtSource/RedLancer/Modular/02_blender/lite17.py)에서 r15의 표시 상태를 기준으로 리토폴로지를 다시 적용했다. 정수리·옆머리·땋은 머리, 팔과 소매, 장갑·손가락, 무릎 주름과 장화 곡선에 면을 더 배분했다. 여섯 주요 메시에 가까운 원형의 법선을 보간하고 표시 면 전체에 부드러운 음영을 적용했다. 귀와 눈썹 교차 0쌍, 모발 자체 3,046쌍, 머리와 모발 584쌍, 몸체와 의상 227쌍이다. 내부 교차는 남아 있다.
2. [UV 재배치와 색 전사](../../ArtSource/RedLancer/Modular/02_blender/surface17.py)에서 모발·의상 2048², 장화·몸체 1536², 손목 장갑 1024²로 색을 다시 구웠다. 겹치는 UV를 분리하고 가장자리에 7픽셀까지 색을 확장했다. 다섯 맵의 중복 기록 픽셀은 0개다. 얼굴은 기존 눈과 입의 UV 및 색을 유지하고 보간을 바꿨다. 손가락에는 기존 피부색을 혼합해 색이 사각형으로 끊기는 현상을 줄였다. 손톱 대비도 낮아졌다.
3. [재개방 검사](../../ArtSource/RedLancer/Modular/02_blender/check17.py)에서 고립 정점·극소 면·평면 음영 면·검증 수정 0건이다. 세 면 이상이 공유하는 변 253개는 남았다. [시험 스킨](../../ArtSource/RedLancer/Modular/02_blender/skin17.py)의 어깨 영향 범위를 보정했다. [최대 굽힘](../../ArtSource/RedLancer/Modular/04_review/fit17/skin.json)에서 의상 최대 길이 비율은 허벅지 뒤쪽(39, 100, 695mm) 1.819배다. 원래 길이 하한은 2mm다.
4. [비교 촬영](../../ArtSource/RedLancer/Modular/02_blender/review17.py)에서 r16과 21쌍, r15와 기존 11쌍을 제공한다. 정수리 잔가닥, 귀 위와 땋은 머리, 손끝, 등 자수, 허리 장식과 장화 주름을 확대 확인한다. 극단적인 확대와 움직임에서 남는 각짐, Unity 셰이더에서의 색·법선 재현과 공용 모션은 별도 확인 대상이다.

## 5단계 경량 후보 r16

[동일 구도 11쌍과 시험 자세](../../ArtSource/RedLancer/Modular/04_review/fit16/index.html) · 착의 사본(정리됨) · [부위별 집계](../../ArtSource/RedLancer/Modular/04_review/fit16/audit.json) · [원본 검사](../../ArtSource/RedLancer/Modular/04_review/fit16/r15check.json) · [경량본 검사](../../ArtSource/RedLancer/Modular/04_review/fit16/r16check.json)

**이전 경량 비교본.** r15의 표시 상태를 고정한 착의 전용 사본이다. 편집용 셰이프 키는 r15, 기본 몸체는 r08에서 관리한다. r16 SHA-256은 `f4f135415e36fe2c6f0a5adab2592f0adb8d007e75d4d51ed821601e532bf1bc`다.

| 창 제외 | r15 | r16 |
|---|---:|---:|
| 삼각형 | 183,064 | 55,740 |
| Blender 정점 | 99,364 | 35,730 |
| 정점·UV·법선 조합 | 159,731 | 62,860 |
| 표시 메시와 재질 슬롯 | 29 | 11 |
| 고유 재질 | 11 | 11 |

- [제작](../../ArtSource/RedLancer/Modular/02_blender/lite16.py)에서 두피 951면과 모발 601면을 가림 검사로 제외했다. 몸체는 기존 마스크 이후 추가 삭제 조건을 충족한 면이 없었다. 소매와 목 접합부를 유지했다. 같은 검사에서 모발 자체 교차 5,084→2,887쌍, 머리와 모발 788→577쌍, 몸체와 의상 358→216쌍이다. 면 수가 달라 교차 면적 감소율로 해석할 수 없다. 귀와 눈썹은 0쌍이다.
- 눈매와 얼굴 앞쪽 UV 경계를 보호하고 고정 채색된 입과 눈은 절개하지 않았다. 어깨·팔꿈치·골반·무릎에 단면을 추가했다. 장화와 장갑 색상 맵만 2048²에서 1024²로 줄였다. [저장본 검사](../../ArtSource/RedLancer/Modular/02_blender/check16.py)에서 고립 정점·극소 면·Blender 검증 수정은 0건이나 세 면 이상이 연결된 변은 256→254개로 남았다.
- [촬영](../../ArtSource/RedLancer/Modular/02_blender/review16.py)에서 눈꼬리와 턱의 얼룩이 보이는 중간 후보를 제외했다. 가르마와 잔가닥, 땋은 머리의 각짐과 상의 격자 무늬 차이는 확대 비교가 필요하다. [시험 스킨](../../ArtSource/RedLancer/Modular/02_blender/skin16.py)은 임시 골격으로 중간·최대 굽힘을 비교했다. [모서리 길이 비율](../../ArtSource/RedLancer/Modular/04_review/fit16/skin.json)은 원래 길이에 2mm 하한을 적용했다. 좌우 다리 가중치를 골반 중앙에서 혼합한 후 최대 굽힘의 의상 최대치는 6.576배에서 1.972배로 줄었다. 최종 최대 위치는 무릎 뒤쪽(43, 68, 530mm)이다.
- Unity Editor가 Play 중이라 임포트·Unity 정점 실측은 보류했다. 6단계에서 Humanoid, 공용 모션, 천과 장비, 실제 카메라 및 성능을 확인한다.

## 4단계 귀 위 헤어라인 r15

**2026-12-21 사용자 검수 완료.** 귀 위 헤어라인 수정까지 반영한 착의 r15의 Blender 정지 T포즈 외형이 검수 범위다. 후속 착의 제작 기준으로 등록했다.

검수 완료본 r15(정리됨) · [귀 확대와 7개 구도 비교](../../ArtSource/RedLancer/Modular/04_review/fit15/index.html) · [조립 스크립트](../../ArtSource/RedLancer/Modular/02_blender/fit15.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/fit15/audit.json)

r14 사본에서 사용자가 표시한 귀 위 피부가 덮이도록 연결된 옆머리 정점 174개를 최대 14mm 아래로, 2mm 바깥으로 옮겼다. `귀 위 헤어라인` 셰이프 키를 0으로 되돌리면 r14 위치가 복원된다. SHA-256은 `1C026CBBDC049E0769D27ABA43C413279D55D40C4173CBFEECAD64EF0B0079B6`이다.

저장본 재개방 후 정수리 높이와 헤어 외 28개 메시 정점 위치 유지, 면 뒤집힘 0건, 귀와 눈썹 검사 영역 교차 0쌍을 확인했다. 모발 내부 5,085쌍과 머리·모발 사이 788쌍의 교차는 남는다. 가르마는 r14와 같으며 리깅·동작·Unity는 미검증이다.

## 4단계 헤어 높이 조정 r14

착의 후보(정리됨) · [r13과 9개 시점 비교](../../ArtSource/RedLancer/Modular/04_review/fit14/index.html) · [조립 스크립트](../../ArtSource/RedLancer/Modular/02_blender/fit14.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/fit14/audit.json)

r13에서 머리가 위로 뜬 인상을 줄이기 위해 배율을 유지하고 귀 기준 X축 −1° 회전과 8mm 하향 이동을 적용했다. 관자와 가르마를 국소 조정하고 땋은 머리 하단을 유지했다. 최고점은 8.06mm 내려갔다. SHA-256은 `849FAAC49DDACEDF8BC45CF167A6C1AEF3875FB73ACEBE6F3783E8D33EC625E8`이다.

재개방 후 헤어 외 28개 메시의 정점 위치 일치, 헤어 면 뒤집힘 0건, 귀 양쪽과 눈썹 검사 영역 교차 0쌍을 확인했다. 모발 내부 교차는 5,077쌍에서 5,088쌍으로, 머리와 모발 교차는 680쌍에서 788쌍으로 늘었다. 확대하면 가르마 안쪽에 각진 경계가 일부 남는다. 정지 T포즈 후보로 유지하며 리깅·동작·Unity는 미검증이다.

## 4단계 원본 헤어 재조립 r13

착의 후보(정리됨) · [r12와 8쌍 비교 및 원형 분리 화면](../../ArtSource/RedLancer/Modular/04_review/fit13/index.html) · [원형 촬영](../../ArtSource/RedLancer/Modular/02_blender/inspect13.py) · [재조립](../../ArtSource/RedLancer/Modular/02_blender/fit13.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/fit13/audit.json)

사용자가 지적한 r12의 눌린 앞머리와 뾰족한 가르마를 다시 조립했다. r12는 비교용으로 보존한다. 원형 보존본의 얼굴과 헤어를 분리해 관자·귀·두피와 헤어 안쪽을 대조했다. r02의 높이 1,524mm 위 헤어 정점 14,870개는 조립 전 원형과 최대 0.00025mm 이내로 일치했다.

r09에서 파생한 r10 착의 사본에서 얼굴과 의상을 유지했다. 원형 헤어의 배율을 유지하고 X축 −7.5°, Y축 −2° 회전과 후방 이동으로 맞췄다. 관자와 귀 뒤 접촉부를 보정하고 독립된 잔머리는 뿌리에서 회전했다. 아래쪽 땋은 머리는 기존 옷깃 위치에 이었다. r13 SHA-256은 `D0F4AE185514305267ECDC29649BD5F064377C46B2229F2DD03FEB896DB50141`이다.

저장본 재개방 후 얼굴 정점 유지, 귀 양쪽과 눈썹 검사 영역의 모발 교차 0쌍, 조립 기준 대비 면 뒤집힘 0건을 확인했다. 모발 내부 5,077쌍과 머리·모발 사이 680쌍의 교차가 남는다. 정지 T포즈에서 정면·양쪽 사선·측면·후면과 옷깃 연결을 확인했다. 리깅·동작·Unity 적용 미수행. r09·r08 정본 유지.

## 4단계 앞머리 깊이와 귀 위 옆선 r12

착의 후보(정리됨) · [r11과 8쌍 비교](../../ArtSource/RedLancer/Modular/04_review/hair12/index.html) · [생성기](../../ArtSource/RedLancer/Modular/02_blender/hair12.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/hair12/audit.json)

사용자가 표시한 사선·측면·귀 위를 기준으로 r11 사본의 모발에 ‘앞머리 뿌리와 옆선’ 셰이프 키를 추가했다. 이마 위(높이 1.64~1.70m)와 가르마 쪽(1.70~1.76m)의 가장 앞선 지점이 각각 25.06mm와 36.98mm 뒤로 이동했다. 땋은 머리 쪽 귀 위 다발도 뒤로 넘겼다. r12 SHA-256은 `EE53F89B1B5EDF8BCCD355DC761DAA2B6C6ECF52DAACB355DB24630574297E3E`이다.

재개방 후 정면·사선·양 측면·후면·전신을 확인했다. 모발 자체 교차 면 쌍은 5,103에서 5,048로 줄고 머리와 모발 사이의 751쌍은 유지됐다. 신규 교차와 면 뒤집힘은 0건이다. 기존 교차는 남아 있다. 정본 r09·r08과 r11의 해시를 재확인했다. 정지 T포즈 후보이며 리깅과 Unity 적용은 미검증이다.

## 4단계 앞머리와 관자 보정 r11

착의 후보(정리됨) · [사선·측면 등 8쌍](../../ArtSource/RedLancer/Modular/04_review/hair11/index.html) · [생성기](../../ArtSource/RedLancer/Modular/02_blender/hair11.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/hair11/audit.json)

r10의 사선과 오른쪽을 보는 측면에서 눈과 뺨을 가로지르던 잔머리를 귀 쪽으로 돌렸다. 앞머리 셰이프 키로 높이 1.59~1.68m 구간에서 가장 앞선 정점을 기준으로 돌출량을 23.5mm 줄였다. 가닥 사이 두피에는 모근 색을 적용하고 공중에 분리된 정점 20개는 마스크로 숨겼다. r11 SHA-256은 `85C3F7A8F2F04B87D583742FBFD71D6B05E43F14FB0D8047071D7307CC35B982`이다.

저장본을 다시 열어 정면·양쪽 사선·측면과 전신을 확인했다. r10 대비 모발 내부와 머리 메시 사이에 새 교차 면 쌍과 모발 면 뒤집힘은 0건이다. 기존 겹침은 남아 있다. r08·r09 정본과 r10 파일 해시 유지. 정지 T포즈 후보이며 동작과 Unity에서의 마스크·재질 재현은 미검증이다.

## 4단계 부위별 세분화 r10

착의 후보(정리됨) · [r09와 14개 시점 비교](../../ArtSource/RedLancer/Modular/04_review/detail10/index.html) · [생성기](../../ArtSource/RedLancer/Modular/02_blender/detail10.py) · [저장본 검사](../../ArtSource/RedLancer/Modular/04_review/detail10/audit.json)

r09를 Blender 5.2.2에서 읽고 사본으로 저장했다. 후보 SHA-256은 `85E9D7B58E833B84427D8FD9C3169C33E6497E2609563A307FC6223B2C378D00`이다. r09와 r08의 정본 지정은 유지한다.

- 눈 안쪽을 가리던 앞머리 끝과 미소를 별도 셰이프 키로 조정했다. 얼굴은 최대 0.82mm, 모발은 최대 17.99mm 이동했다. 홍채와 코끝·입술, 금사와 황동은 재질 노드에서 조정하고 흰 소맷단은 금색 처리에서 제외했다.
- 사선에서 양팔이 톱니 모양으로 끊겨 보였다. 기존 가림 그룹을 보존하고 새 그룹으로 팔 앞쪽의 가림 경계를 소매 안으로 옮겼다. 뒤쪽의 가림은 유지해 재킷을 뚫고 나오는 피부를 막았다. 두 소매의 열린 가장자리를 따라 각각 23개 사각면으로 안감을 덧댔다. 기존 몸체와 의상 정점은 유지했다.
- 재개방 검사에서 기존 메시 27개의 면 인덱스·UV와 내장 이미지 8장의 해시가 일치했다. 머리와 모발에 새로 교차한 비인접 면 쌍·뒤집힌 면·새 퇴화면은 0건이다. 안감 자체 교차와 퇴화 삼각형은 없고 가장자리 정점 오차는 0.001mm 미만이다. 기존 메시 내부의 겹침까지 제거한 것은 아니다.
- 정지 T포즈의 양쪽 사선·소매 안쪽·전신 4면을 확인했다. 사용자 미술 판정 대기. 5단계에서 기존 교차 부위와 안감 연결을 점검한다. 리깅·동작·Unity 재질 이식·소비 프리팹 적용은 미수행이다.

## 기준 원화

사용자가 다시 첨부한 [전신 일러스트](../../ArtSource/RedLancer/00_reference/approved.png)를 기준 원화로 채택했다. 적발 창술사는 작업용 명칭이다.

붉은 단발과 한쪽으로 길게 땋은 머리, 금빛 눈과 자신감 있는 미소를 유지한다. 짧은 붉은 재킷 아래 검은 비늘 갑옷을 입고 금빛 맹금 장식으로 긴 허리띠를 고정한다. 창은 붉은 자루와 수술, 금색 능선이 있는 검은 마름모꼴 창날이 특징이다.

첨부본과 보관본의 SHA-256 일치를 확인했다.

## 파생 시안 1차

세 파일 모두 생성본과 보관본의 SHA-256이 일치한다. ArtSource는 Git 추적 밖이다. 새 시안은 사용자 미술 검수 대기다.

- [창 수정안](../../ArtSource/RedLancer/00_reference/falcon.png)은 같은 자세에서 창날을 길게 좁히고 매의 날개를 붙였다. 창끝 반대쪽은 장화와 겹친다.
- [초상화](../../ArtSource/RedLancer/00_reference/portrait.png)는 중성광에서 정면과 사선의 눈매와 왼쪽 땋은 머리를 비교했다. 원화보다 귀걸이가 크다.
- [전신 4면도](../../ArtSource/RedLancer/00_reference/sheet.png)는 무기 없이 같은 높이로 정렬했다. 왼쪽 허리띠와 오른쪽 갑주를 유지했다. 원화에 없던 후면 매 자수는 제안이며 오른쪽 옆모습에서 반대편 허리띠 끝이 생략됐다.

## 가슴 의상 균형 r09

[전신 및 상체 비교](../../ArtSource/RedLancer/Modular/04_review/index.html) · 착의 정본(정리됨)

머리와 목은 유지하고 의상 셰이프 키 ‘재킷 앞섶과 가슴 중심’으로 가슴 중앙과 양옆을 각각 최대 5.8mm, 9.6mm 화면 오른쪽으로 옮겼다. 재개방 후 1,240~1,320mm의 다섯 단면에서 의상 외곽 중심의 최대 절대 편차는 14.72mm에서 5.12mm로 줄었다. 가장 아래 단면은 왼쪽 5.19mm에서 오른쪽 4.15mm로 바뀌었다. 착의 정본으로 채택했다. 동작과 Unity 미검증.

## 구레나룻과 앞깃 r08

[전신 비교 HTML](../../ArtSource/RedLancer/Modular/04_review/r08.html) · 착의본(정리됨) · [기본 몸체](../../ArtSource/RedLancer/Modular/02_blender/Adult_Base_TPose_r08.blend)

왼쪽 구레나룻을 귀 앞으로 옮기고 관자놀이 쪽으로 붙였다. 두 파일 재개방 후 왼쪽 귀 검사 영역에서 헤어와 교차한 얼굴 면은 0개다. 앞깃 여밈 중심 편차는 1,480±3mm 높이의 안쪽 정점 기준 3.64mm에서 0.39mm로 줄었다. 착의본 목 아래 단면은 오른쪽으로 1.31mm, 위 세 단면은 0mm다. 두 눈 하이라이트 높이는 1,598mm로 같다. 머리 회전과 목 위치, 비대칭 장식은 유지했다. 정지 자세 미술 검수 대기. 리깅·Unity 미검증.

## 귀 주변과 전신 정렬 r07

[전신 검토 HTML](../../ArtSource/RedLancer/Modular/04_review/r07.html)에서 옷깃 수정 전과 현재 정면, 후면을 같은 배율로 전환하고 중심선을 켜거나 끌 수 있다. 목과 얼굴 위치는 유지했다.

착의본(정리됨)과 기본 몸체(정리됨)에 헤어 셰이프 키 ‘왼쪽 귀 뒤 정리’를 적용했다. 두 파일을 다시 열어 머리와 몸체 메시가 유지되고 왼쪽 귀 검사 범위에서 헤어와 교차하는 얼굴 면이 137개에서 0개로 줄었음을 확인했다. 정지 자세 미술 검수 대기. 리깅과 모발 물리, Unity 표시는 미검증이다.

## T포즈 r06

- 기본 몸체(정리됨)에서 상복부의 과도한 함몰 두 점을 보정했다. UVMap을 유지하고 Abdomen UV와 1024² 내장 명암 맵을 추가했다. 피부 재질의 ‘복근 명암 강도’ 곱셈 노드 기본값은 0.79다. [이전](../../ArtSource/RedLancer/Modular/04_review/abs06/before.png) · [정면](../../ArtSource/RedLancer/Modular/04_review/abs06/after.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/abs06/after-angle.png). 재개방 후 내장 이미지와 기존 조형 키 3종을 확인했다.
- 착의본(정리됨)은 목과 얼굴을 유지하고 옷깃 위쪽을 화면 오른쪽으로 6.37mm 옮겼다. 분리된 견장 장식도 소매에 맞췄다. [이전](../../ArtSource/RedLancer/Modular/04_review/collar06/before.png) · [정면](../../ArtSource/RedLancer/Modular/04_review/collar06/after.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/collar06/after-angle.png). [옷깃 외곽 6개 단면](../../ArtSource/RedLancer/Modular/04_review/collar06/audit.json)의 최대 중심 오차는 6.595mm에서 0.225mm로 감소했다.

각각 대응하는 r05를 보존한 별도 사본이다. 복근 재질은 기본 몸체에서만 확인했다. Blender 정지 화면 미술 검수 대기. Unity 재질 변환과 동작은 미검증이다.

## T포즈 r05

기본 몸체(정리됨)는 r04의 조형 키 3종을 유지하고 착의본(정리됨)은 r03에서 별도로 만들었다. [변환 스크립트](../../ArtSource/RedLancer/Modular/02_blender/tpose05.py)에서 어깨·팔꿈치·손목 기준으로 팔을 펴고 전완 회전을 분산했다. 손등은 위, 손바닥은 아래, 엄지는 앞을 향한다. 창은 착의본에서 숨겼다.

[기본형 정면](../../ArtSource/RedLancer/Modular/04_review/tpose05/base-front.png) · [손등](../../ArtSource/RedLancer/Modular/04_review/tpose05/base-top.png) · [손바닥](../../ArtSource/RedLancer/Modular/04_review/tpose05/base-bottom.png) · [착의 정면](../../ArtSource/RedLancer/Modular/04_review/tpose05/front.png) · [후면](../../ArtSource/RedLancer/Modular/04_review/tpose05/rear.png). [기본형 검사](../../ArtSource/RedLancer/Modular/04_review/tpose05/base-audit.json)와 [착의 검사](../../ArtSource/RedLancer/Modular/04_review/tpose05/audit.json)에서 양 손목 구역의 비다양체 모서리와 인접 면 방향 불일치는 모두 0개다. 정지 메시 검수 대기. 리깅과 Humanoid 동작 검사는 미수행이다.

## Adult형 기본 몸체 r04

의상 미착용 Blender r04(정리됨)는 r03 기본 몸체의 흉부와 골반만 국소 분할했다. 검은 매화 Contour 25의 하부 곡률과 흉곽 연결 방식을 참고하고 적발 창술사의 실측 단면에 맞췄다. 외음부는 독립적으로 단순화한 외부 윤곽이다. body의 흉곽과 가슴 윤곽·가슴 표면·외음부 윤곽 키는 기본값 1이며 모두 0이면 보정 전 형태다. 표면색은 뒤의 두 키를 따라간다.

[정면](../../ArtSource/RedLancer/Modular/04_review/adult_r04/front.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/adult_r04/angle.png) · [측면](../../ArtSource/RedLancer/Modular/04_review/adult_r04/profile.png) · [검사 결과](../../ArtSource/RedLancer/Modular/04_review/adult_r04/audit.json). 기본형 대비 7개 활성 조합 모두 방향 반전 및 변형부 퇴화 삼각형 0개. 저장본 재개방 후 정점 좌표와 재질 드라이버 2개 확인. 원본 r03 해시 동일. 미술 검수 대기. 착의 재피팅·리깅·Unity 적용은 미수행이다.

## 조형 보정 r03

의상 미착용 기본 몸체(정리됨)는 의상·반장갑·장화·귀걸이·창과 피부 가림 마스크를 제거한 별도 사본이다. [정면](../../ArtSource/RedLancer/Modular/04_review/base_r03/front.png) · [측면](../../ArtSource/RedLancer/Modular/04_review/base_r03/side.png) · [후면](../../ArtSource/RedLancer/Modular/04_review/base_r03/rear.png) 확인. [재검사](../../ArtSource/RedLancer/Modular/04_review/base_r03/audit.json)에서 착의 원본 파일과 몸체·얼굴·헤어 정점 좌표의 해시가 각각 제작 전과 일치했다. 땋은 머리는 착의 자세를 유지해 측면에서 몸과 간격이 있다.

r03 단계의 비교 대상은 Blender 조형 수정본(정리됨)이다. 승인 전신 원화와 초상화에 맞춰 r02 사본에서 수정했다. [6방향 전후 비교](../../ArtSource/RedLancer/Modular/04_review/r03/index.html) · [정면](../../ArtSource/RedLancer/Modular/04_review/r03/face.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/r03/left.png) · [전신](../../ArtSource/RedLancer/Modular/04_review/r03/front.png) · [후면](../../ArtSource/RedLancer/Modular/04_review/r03/rear.png). r02와 입력 GLB는 보존했다.

- 얼굴은 눈꺼풀 주변과 코끝, 입꼬리를 국소 조정했다. 앞머리와 홍채 간격을 바꾸고 귀 위치에 맞춰 붉은 귀걸이를 추가했다. [측면](../../ArtSource/RedLancer/Modular/04_review/r03/profile.png)에서 납작하던 땋은 머리의 기존 무늬를 유지하고 단면과 길이를 보정했다. 카메라는 전후 동일하며 Cycles 수정본은 모발 그림자 투사를 끄고 재질과 노출을 바꿨다.
- 팔과 손을 각각 절단한 뒤 양쪽 연결면을 만들고 피부색을 보간했다. [손등](../../ArtSource/RedLancer/Modular/04_review/r03/wrist.png) · [손바닥](../../ArtSource/RedLancer/Modular/04_review/r03/palm.png) · [장갑](../../ArtSource/RedLancer/Modular/04_review/r03/glove.png). 반장갑 엄지의 피부 관통을 절단선으로 수정하고 손등에 금속 징을 더했다. 손목의 색 보정은 Blender 정점 속성 WristBlend를 사용하므로 Unity에서 재현하려면 별도 확인이 필요하다.
- [보정 스크립트](../../ArtSource/RedLancer/Modular/02_blender/refine.py)는 r02를 열어 실행한다. [저장본 검사](../../ArtSource/RedLancer/Modular/02_blender/check_r03.py)는 r03에서 실행한다. [검사 결과](../../ArtSource/RedLancer/Modular/04_review/r03/audit.json)의 몸체 -1과 1 배열은 손목별 반경 5cm 안의 검사 모서리 수, 비다양체 모서리 수, 면 방향 불일치 수 순이다. 전신 리깅이나 변형 검사는 포함하지 않는다.

미술 검수 대기. 원화의 동작과 휘날리는 허리띠는 재현하지 않은 정지 자세이며 귀걸이와 땋은 머리의 동작 중 접촉, 손목 변형, Unity 음영은 미검증이다.

## Adult형 Tripo와 Blender 조립 r02

착의 조립본(정리됨)과 [원형 보존 비교본](../../ArtSource/RedLancer/Modular/02_blender/RedLancer_Original.blend)을 분리했다. [전신과 장창](../../ArtSource/RedLancer/Modular/04_review/front.png) · [사선](../../ArtSource/RedLancer/Modular/04_review/threequarter.png) · [후면](../../ArtSource/RedLancer/Modular/04_review/rear.png) · [얼굴](../../ArtSource/RedLancer/Modular/04_review/portrait.png) · [사선 얼굴](../../ArtSource/RedLancer/Modular/04_review/angle.png) · [측면](../../ArtSource/RedLancer/Modular/04_review/profile.png). 창은 별도 오브젝트다.

1. [입력 23장](../../ArtSource/RedLancer/Modular/00_reference/submit02)에서 Nexus v2의 기본 2K 텍스처로 [GLB 8종](../../ArtSource/RedLancer/Modular/01_tripo)을 생성했다. [작업 ID 및 설정](../../ArtSource/RedLancer/Modular/01_tripo/generation.json)의 입력 파일명은 submit02 기준이다. 실제 크레딧은 미확인이다.
2. [원본 검사](../../ArtSource/RedLancer/Modular/04_review/raw.json)와 [저장본 재검사](../../ArtSource/RedLancer/Modular/04_review/verify.json)에서 입력과 GLB 해시, 원형 보존본의 정점·면·UV 레이어 수, 내장 텍스처를 확인했다. 길이 0.9 미만 정점 법선은 원본 92개, 조립본 0개다. 조립본은 13개 메시 오브젝트 210,645면으로 모디파이어 적용 전 수치다.
3. Blender 5.2.2 Cycles 중성광에서 [목](../../ArtSource/RedLancer/Modular/04_review/skin-neck.png) · [손목](../../ArtSource/RedLancer/Modular/04_review/skin-arm.png) · [발목](../../ArtSource/RedLancer/Modular/04_review/skin-ankle.png)을 대조했다. [UV 경계 표본](../../ArtSource/RedLancer/Modular/04_review/skin.json)은 재질 노드 보정 전 텍스처 값이다. 얼굴·몸체·손의 경계 법선 각도 95백분위는 각각 0.03도다. RGB 최대 채널 차이의 95백분위는 49·20·26이다. 손의 붉은 기를 줄이고 얼굴과 몸체 밝기를 조정했다. 맨손의 손목 단차와 색 경계가 남아 있어 연속 스킨 판정은 보류한다.
4. [조립 스크립트](../../ArtSource/RedLancer/Modular/02_blender/assemble.py)는 [가져오기](../../ArtSource/RedLancer/Modular/02_blender/inspect_parts.py) 후 원형을 저장하고 작업 사본에 목·머리·옷·장화 피팅과 가림 마스크를 적용한다. [반장갑](../../ArtSource/RedLancer/Modular/04_review/wrist.png)은 손가락 구멍이 맞지 않아 손 메시로 가죽을 만들고 원본 손목 보호대와 버클을 살렸다. 재실행하면 같은 경로에 산출물을 다시 쓰므로 수작업 수정본은 별도 보관한다. [재검사](../../ArtSource/RedLancer/Modular/02_blender/verify.py)는 두 저장본을 다시 읽는다.

정지 조립본 사용자 미술 검수 대기. 원화 귀걸이는 미포함이고 측면 땋은 머리 두께와 옷깃 간격은 추가 조정 대상이다. 리깅·창 파지·동작 관통과 Unity 적용은 미수행이다.

## Adult형 피부 원화 r02

현재 제작 입력은 r02 묶음(정리됨)의 부품 8종이다. 상반신 비교본은 조립 대조용이다. [입력 순서와 지시문](../../ArtSource/RedLancer/Modular/00_reference/r02/prompts.json)을 함께 보관했다.

기존 A자 자세와 목·손목 경계를 유지한 [Adult형 몸체](../../ArtSource/RedLancer/Modular/00_reference/r02/body.png)에는 피팅복과 양말을 넣지 않았다. 얼굴의 따뜻한 피부색을 참고한 단순화된 셀 채색이다. [맨손](../../ArtSource/RedLancer/Modular/00_reference/r02/hand.png)과 [반장갑](../../ArtSource/RedLancer/Modular/00_reference/r02/glove.png)은 분리했다. 얼굴·헤어·의상·장화·창·상반신은 r01을 유지한다.

신규 3장의 생성본과 저장본 해시, 압축본 9개 항목을 확인했다. 미술 검수 대기.

## 3단계 조립용 일러스트 r01 (이전 비교본)

[상반신 비교본](../../ArtSource/RedLancer/Modular/00_reference/r01/assembly.png)은 정면·사선·측면에서 눈매와 앞머리, 땋은 머리와 옷깃의 겹침을 확인하는 그림이다. 중성광과 흰 배경을 사용했다. [입력 순서와 지시문](../../ArtSource/RedLancer/Modular/00_reference/r01/prompts.json)은 같은 폴더 기준이다.

- 4면도는 정면, 화면 왼쪽을 보는 측면, 후면, 반대 측면 순이다. [얼굴](../../ArtSource/RedLancer/Modular/00_reference/r01/head.png)과 [헤어](../../ArtSource/RedLancer/Modular/00_reference/r01/hair.png)를 따로 맞춘다. 땋은 머리는 왼쪽 한 가닥이다. [수정 전](../../ArtSource/RedLancer/Modular/00_reference/r01/draft/hair.png) 마지막 측면의 누락과 얼굴선을 보완했다.
- [피팅복 몸체](../../ArtSource/RedLancer/Modular/00_reference/r01/body.png)와 [의상](../../ArtSource/RedLancer/Modular/00_reference/r01/outfit.png)은 어깨·허리·무릎에 맞춘다. [수정 전](../../ArtSource/RedLancer/Modular/00_reference/r01/draft/outfit.png) 마지막 측면에 빠진 허리띠를 추가했다. [상반신 초안](../../ArtSource/RedLancer/Modular/00_reference/r01/draft/assembly.png)의 왼쪽 갑주를 줄였으나 정면 매듭 뒤에 테두리가 남았다. 갑주는 의상 정면과 후면대로 본인 오른쪽에만 둔다.
- [반장갑 착용 손](../../ArtSource/RedLancer/Modular/00_reference/r01/hand.png)은 손등 한 컷, [장화](../../ArtSource/RedLancer/Modular/00_reference/r01/boot.png)는 바깥쪽 버클이 있는 한 짝 4면도다. [장창](../../ArtSource/RedLancer/Modular/00_reference/r01/spear.png)은 매 장식 수정안을 사용했다.

생성본과 저장본 11장의 SHA-256 일치 확인. 각 시트 배율은 독립적이다. 미술 검수 대기. Tripo 생성과 Blender 조립·피팅은 미수행이다.

## 입력 순서와 생성 지시

창 수정안은 승인 원화 한 장을 사용했다. 지시문 번역은 다음과 같다.

> 원화의 인물과 구도, 화풍을 보존하고 창만 편집한다. 허리 버클의 금빛 매를 반영해 검은 강철 창날을 길고 뾰족하게 하고 금빛 능선을 넣는다. 창날 아래 3분의 1을 감싸는 금빛 매의 날개와 작은 석류석, 붉은 말총과 매듭, 곧은 적색 자루의 황동 띠, 장화와 구분되는 금테 강철 끝장식을 그린다. 글자 없음.

초상화 입력은 승인 원화, 캐릭터 제작 스킬의 illustration.png 순이다.

> 첫 이미지의 성인 여성 창술사 본인을 두 번째 이미지의 화풍과 구도로 그린 가로 3:2 고해상도 초상화 한 쌍. 왼쪽 정확한 정면 오른쪽 코가 화면 왼쪽을 향한 3/4 사선. 두 얼굴의 크기와 눈높이 동일, 정수리 전체와 쇄골 아래까지, 서늘한 밝은 회색 배경. 첫 원화의 뾰족하고 날렵한 황금 호박색 눈, 자신만만한 옅은 미소, 따뜻한 피부, 구릿빛 적갈색의 바람결이 살아있는 층진 단발과 이마 위 비대칭 가르마, 본인 왼쪽 귀 뒤에서만 시작해 왼쪽 가슴 앞으로 늘어지는 한 가닥 긴 땋은 머리(두 컷 모두 화면 오른쪽), 붉은 드롭 귀걸이, 금색 테두리 적색 재킷과 검은 비늘 갑옷의 높은 깃, 가죽 사선 벨트와 황동 버클을 그대로 유지. 두 번째 이미지의 섬세한 유색 윤곽선, 얇은 무광 입선, 명확한 윗눈꺼풀과 작은 눈 반사점, 큰 겹다발과 끊어진 머리 반사광, 턱 아래와 앞머리의 절제된 셀 명암을 적용. 흑발 캐릭터의 장식은 가져오지 말 것. 무기, 글자, 구분선 없음.

4면도 입력은 초상화, 승인 원화, 같은 스킬의 sheet.png 순이다.

> 가로 2:1 고해상도 정투영 캐릭터 전신 4면도. 첫 번째 이미지의 적발 성인 여성 얼굴과 머리, 두 번째 이미지의 적발 여성 전신 의상과 길고 날씬한 체형을 정확히 결합한다. 세 번째는 배치와 자세만 참조. 순백색 배경에 동일 인물 네 명을 한 줄로 정확히 정면, 코가 왼쪽을 향한 90도 옆모습, 완전 후면, 코가 오른쪽을 향한 90도 옆모습 순서로 전신을 같은 크기로 나열. 머리와 부츠 바닥을 맞추고 위아래에 여백. 팔을 몸에서 조금 벌린 편안한 A포즈, 손 펴기, 양발 약간 벌리기. 창과 소품, 글자, 칸 구분선, 그림자 없음. 첫 초상화의 호박색 날카로운 눈과 미소, 적갈색 단발, 한 가닥 땋은 머리는 본인 왼쪽 귀 뒤에서 왼쪽 가슴 앞으로만 드리움(정면 화면 오른쪽과 두번째 컷에 보이고 반대쪽에서는 가림). 짧은 붉은 금장 재킷, 금빛 맹금 자수, 팔꿈치까지 접은 흰 안감, 검은 비늘 갑옷과 사선 가죽띠, 갈색 반장갑, 황금 매 버클, 본인 오른쪽 골반 가죽 갑주, 본인 왼쪽 옆구리에 매듭지은 긴 붉은 금실 자수 허리띠 두 자락은 바람 없이 중력대로 왼쪽 허벅지 뒤쪽에서 종아리까지 늘어진다. 짙은 회갈색 바지, 버클 달린 무릎 아래 가죽 장화. 후면은 짧은 재킷에 금색 매 문양. 일관된 섬세한 유색선과 셀 명암, 중성 조명.
