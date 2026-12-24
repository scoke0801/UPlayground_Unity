# 금휘(Geumhwi) · 중앙마을 출신 검방패 검사

[동료 등록과 출전 검증](party-seven.md) · ID 16 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Geumhwi.prefab)

## Tripo 리깅 비교

[제작 스킬의 몸체 리그 재사용과 의상 스키닝](../../.claude/skills/uplayground-character-production/references/production.md#기본-몸체-리그-재사용과-의상-스키닝) 및 [Tripo 리깅과 필드 검수](../../.claude/skills/uplayground-character-production/references/review.md#tripo-리깅과-필드-검수)에 반영했다. Unity 플레이용 프리팹의 기본 자세에서 왼쪽 상완 본부터 아래팔 본을 거쳐 손 본까지의 거리 합은 금휘 44.4, 단홍 45.5, 월영 41.2, 여화 42.6, 봄 48.3, 은설 50.0, 묵화 39.0cm였다. 체형에 따라 소매 길이와 바인딩을 다시 확인한다. 이번 대조는 본 위치를 측정한 것으로 7명의 의상 교환 실험은 미수행이다.

[세 리그 비교 영상](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/Geumhwi-Tripo-Comparison.mp4) · [종아리와 손 확대](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/Details.jpg) · [자동 리깅 프리팹](../../Assets/08.Models/Characters/KingfisherGuard/TripoReview/GeumhwiTripo.prefab) · [파지 보정 프리팹](../../Assets/08.Models/Characters/KingfisherGuard/TripoReview/GeumhwiTripoGrip.prefab)

승인된 r16 FreeBody 사본(31,800삼각형, 1,535,788바이트)만 전송했다. Tripo Unity 이족 리깅 작업 `01a2a2ba-d188-7c30-afea-a1bb85d1ebb4`에서 받은 [원본 GLB](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/Rig.glb)의 67본을 사용했다. 원점 이동 후 최근접 정점 거리 최대 0.119mm로 가중치를 전사했다. r16의 장비 쥔 손 형태, 원래 재질·의상 가중치와 소켓·보조 본 18개를 재사용했다. [조립](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/assemble.py) · [보정](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/correct.py)

Unity 프리뷰에서 A는 기존 r16, B는 Tripo 몸체, C는 같은 Tripo 몸체에서 반대 다리 가중치가 있던 정점 74개를 바로잡고 손 정점 2,667개를 장비 파지 자세로 고정했다. 세 버전 모두 착의 렌더러 24개만 표시하고 추가 피부 레이어와 물리를 제외했다. Avatar 3개 유효, 각각 52본 매핑, 메시·재질·본 누락 0건. humanScale은 A 0.9458, B·C 0.9580이다. 같은 시점 400장씩 촬영하고 확대 재생을 붙인 1920×920, 30fps 영상의 590프레임을 디코딩해 세 칸의 빈 화면 0건을 확인했다.

B는 종아리가 반대 다리 쪽으로 늘어나며 방어 시 오른손이 손잡이에서 벌어진다. C에서 두 증상은 해소됐지만 손가락 독립 동작은 제한된다. 자동 리깅은 초벌 후보로 두고 금휘 플레이용 r16을 유지한다. 장비 해제와 제작 시간 절감률은 미검증이다.

### 필드 비교

[RiverBasin4km 플레이 영상](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/Geumhwi-Field.mp4) · [입력](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/inputs.json) · [C 연결](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/FieldRigC.cs.txt) · [촬영](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/FieldCapture.cs.txt) · [A 기록](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/FieldAR/frames.txt) · [C 기록](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/FieldC/frames.txt)

격리 세션 `20261223_225252_500`에서 아린으로 시작해 금휘를 임시 등록했다. C는 정식 플레이용 모델의 런타임 사본에 보정본 Avatar·본·메시를 연결했다. 검방패를 든 두 실행의 동작 시작을 맞췄다. 출발 위치와 카메라 거리는 다르다. A 273장, C 270장의 이동 시작부터 전투 대기 종료까지 발 IK와 물리 3개가 활성 상태였다. 원본 평균 13.6·13.5fps, 편집본 30fps 726장으로 마지막 두 구간은 절반 속도다.

급회전과 방어 복귀에서 종아리 늘어짐은 재현되지 않았다. 옷자락과 머리카락이 방향 전환을 따라온다. 매 프레임 양쪽 신발 최저점 아래로 쏜 광선에서 더 낮은 쪽의 지면 차이를 집계했다. 밑창이 지면 아래에 들어간 깊이의 중앙값은 A/C 순으로 걷기 9.6/22.3mm, 방어 4.8/25.2mm, 공격 10.1/31.1mm다. [발끝 측정](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/measure.py)에서 전진 첫 걸음의 오른발 지지 추정 3프레임 수평 변위는 14.8/18.8cm다. 이후 C의 표본은 0.6~3.5cm로 진입 구간 확인이 필요하다. 저프레임 촬영과 모션 위상 추정 때문에 정확한 미끄러짐 거리로 확정하지 않는다.

두 실행에서 각각 공격 두 번 모두 `MainWeapon` 그룹 누락으로 판정이 중단됐다. 정식 모델 프리팹 하위 CombatHitbox 0개, 과거 묘령 검사용은 2개다. 정상 영입 경로 재현과 적 접촉·피해 미확인. 시작 시 Terrain_1_4 나무 ID 오류도 기록됐다. 격리 Play 종료 확인. 다른 작업의 발 보정 코드 변경 이후 재검증 및 조작감은 사용자 테스트 대기다.

[기존 r16 기준 영상](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/Geumhwi-r16.mp4) · [동작별 화면](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/frames.jpg) · [Unity 촬영 조건](../../ArtSource/KingfisherGuard/Modular/04_review/tripo-r16/CaptureA.cs.txt)

Unity 프리뷰에서 r16의 대기·걷기·달리기·방어·베기를 촬영했다. 좌측 전신과 우측 상체 확대는 같은 기존 리그다. 의상 물리를 끄고 베기와 방어의 절반 속도 구간을 포함했다. 1600×1000, 30fps, 400프레임을 재디코딩했다.

## 얼굴의 가는 선 검증

[Unity 프리뷰 6조건 비교](evidence/face-seams/geumhwi.png)에서 r16 `Body`의 얼굴 부분만 직교 정면 160×160으로 렌더링했다. 헤어를 제외하고 2배로 확대해 표시했다. `Fabric01.mat`이 읽는 R15 `Fabric01.png`는 2048×2048, DXT1, 밉 12단계다. 압축된 최상위 레벨만 복사해 밉맵을 없애자 코와 볼을 가로지르는 선이 사라졌다. 압축을 풀고 밉맵을 만들면 다시 나타났다. 외곽선을 끈 결과는 원본과 PNG 해시가 같았다. 검은 여백을 인접 색으로 채워도 일부 선이 남았다.

[단홍의 같은 조건 비교](evidence/face-seams/danhong.png)에서도 `RL_head0`의 밉맵을 끄면 코와 턱을 따라 보이던 선이 사라졌다.

신규 제작·복원·재임포트 절차에 [얼굴 UV 경계 검사](../../.claude/skills/uplayground-character-production/references/review.md#얼굴-uv-경계-검사)를 연결했다. [정적 검사기](../../.claude/skills/uplayground-character-production/scripts/check_face_mips.py)로 아래 8개 설정을 확인했다. 임시 파일로 이미지·메타·설정 누락, 밉맵 켜짐, 정상 설정의 5가지 판정도 확인했다. 실제 프리팹 연결과 화면 검수는 별도로 진행한다.

축소 단계에서 UV 조각 경계에 주변 색이 섞이는 현상과 일치한다. [제작 캐릭터 8명 적용 전후](evidence/face-seams/party.png)에서 각 인물의 왼쪽은 기존 설정, 오른쪽은 실제 재임포트 결과다. 아래는 2배 확대다. 플레이용 프리팹의 얼굴 메시와 재질을 분리해 같은 구도로 촬영했다. 금휘·청운·은설 등에서 코와 볼을 가로지르던 선이 사라졌다. 봄과 묵화는 차이가 작다.

아래 경로는 Git 추적 밖인 `Assets/08.Models/Characters/` 기준이다. 복원하거나 다시 만들 때 해당 이미지의 Texture Importer에서 Generate Mip Maps를 끈다. 8개 모두 `.meta`의 `enableMipMap`만 0으로 바꾸고 Unity에서 `mipmapCount=1`을 확인했다.

| 플레이용 모델 | 얼굴 기본 색상 이미지 |
|---|---|
| Cheongun | `HwandoSwordsman/Rig08/face.png` |
| Geumhwi | `KingfisherGuard/R15/Fabric01.png` |
| Woryeong | `TwinDaggers/head0.png` |
| Danhong | `RedLancer/RL_head0.png` |
| Yeohwa | `MoonOracle/R44/MO_16_0.png` |
| Bom | `StarMage/Fine/9037a37e2e1a.jpg` |
| Eunseol | `ArcherConcepts/T1.png` |
| Mukhwa | `BlackPlum25/Polish25/BlackPlumHead25.png` |

봄의 별도 얼굴 그림, 묵화의 음영 마스크, 의상·장비 텍스처는 유지했다. 임시 복사 비교는 실행 중인 품질 설정의 밉 제한이 달라 실패해 폐기했다. 실제 TPS에서 이동 중 눈과 속눈썹의 깜박임, 원거리 품질과 메모리 영향은 사용자 테스트 대기다.

## 현재 작업 정본

2026-12-21 사용자가 **KingfisherGuard r16**을 채택했다. 장비 포함 표시 76,766삼각형, Humanoid 52본 매핑과 스키닝, 검·방패 파지와 소켓, 의상·헤어 보조 본, MagicaCloth 3개, 외곽선 적용 6개를 포함한 lilToon 재질 20개까지가 채택 범위다. 다음 수정은 아래 해시를 확인한 뒤 **r17 사본**에서 시작한다.

| 용도 | SHA-256 |
|---|---|
| [Blender 작업 정본](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Rig_r16.blend) | `cb3615bdb50b69b20a64f2f1a824f93196c5dfa4fac1371e68c573d814e5d57b` |
| [Unity Humanoid FBX](../../Assets/08.Models/Characters/KingfisherGuard/R16/Guard.fbx) | `24a88407449c3a7154971237b4ede81abac89ac103d666db55b35af57747fa3f` |
| [Unity 모델 정본](../../Assets/08.Models/Characters/KingfisherGuard/R16/Geumhwi.prefab) | `fa491b9dd8f835acc6d534d1820ee1cb130cc6328f1ac7ba3d0146ca39e9fa57` |
| [묘령 정의의 격리 TPS 검사용 프리팹](../../Assets/08.Models/Characters/KingfisherGuard/R16/Review_MyoRyeong_R16.prefab) | `5032dc4352e305192069461748eb70e7d5be8d1ee25d8e76c321bc51651a27a0` |

[R16 재질](../../Assets/08.Models/Characters/KingfisherGuard/R16/)은 [R15의 베이크 색상 맵 10장](../../Assets/08.Models/Characters/KingfisherGuard/R15/)을 참조한다. 두 폴더와 Unity `.meta`를 함께 보존한다. r14는 정지 외형·재질 기준, r15는 첫 Humanoid 비교본이다. 기존 생성·베이크 스크립트는 원래 경로에 덮어쓰므로 재사용 전에 출력 경로를 새 사본으로 바꾼다.

[비교 사진과 측정표](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/index.html) · [검방패 공용 모션 영상](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/Guard16.mp4) · [격리 TPS 영상](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/TPS16.mp4)

검사용 프리팹에는 검과 방패의 `MainWeapon`·`SubWeapon` 판정 상자를 저장했다. 정식 캐릭터 발급이나 플레이어 모델 주소 교체는 하지 않았다. 공격 회수 시 소매와 치맛단 교차, 걷기 접지, 장비 해제 시 맨손 자동 전환, 적 접촉과 피해 검증은 [후속 작업](#다음-세션-요청문)으로 남긴다.

## 전신 원화 r002

[사용자 채택 전신 정본 r002](../../ArtSource/KingfisherGuard/00_reference/r002/full.png)는 사용자 첨부 1번만 참조해 외곽선과 셀 명암을 강화했다. 부유한 중앙마을 출신을 비단 상인 가문의 딸로 해석했다. 붉은 비단과 옥 장신구, 검 가드와 원형 방패의 은행잎 문양은 정본의 특징이다. [생성 지시문](../../ArtSource/KingfisherGuard/00_reference/r002/prompt.txt)
정본 SHA-256은 507337866CA33C8775F37F2D6CC6140918E0AAC4EA3F0370C3F2DE67938FAF0A.

## 장비 포함 최적화·재질 r14 · 이전 정지 외형 정본

2026-12-21 사용자가 Blender 외형과 재질을 채택했다. r15 리깅과 Unity 작업은 아래 r14 Blender 파일의 사본에서 시작했다. 전신 원화 r002, 몸체 r09, 감량 전 장비 조립 r12는 각 단계의 정본으로 보존한다. r13은 경량화 비교본이다.

[같은 구도 비교 18쌍과 부위별 검사표](../../ArtSource/KingfisherGuard/Modular/04_review/finish-r14/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Finish_r14.blend) · [검사 기록](../../ArtSource/KingfisherGuard/Modular/04_review/finish-r14/audit.json) · [맵 베이크](../../ArtSource/KingfisherGuard/Modular/02_blender/bake14.py) · [법선과 재질 적용 및 재개방 검사](../../ArtSource/KingfisherGuard/Modular/02_blender/finish14.py)

r13의 24개 메시를 그대로 사용했다. 표시 76,766삼각형, 가려진 부분 포함 79,743삼각형이다. 재개방 뒤 정점과 삼각형 순서, 배치, UV, 손 셰이프 키 일치. 정지 자세의 몸체·의상·장비 간 검사와 검·방패 간 검사에서 교차 0건, 양쪽 신발 바닥 높이 0이다. SHA-256은 `55700ab877b559f107d9c28dc631c81cfe23e83223c1dbec5c2aaafa1ebf4645`이다.

면 사이 각도 45° 미만에서 끝점 법선 차이가 15°를 넘는 쌍을 집계했다. 두 면 공유 모서리는 724→24건으로 남은 것은 모두 검날이다. 평면 음영을 쓰는 폴리곤은 1,237→34개다. 세 면 이상이 만나는 모서리는 모든 면 쌍을 따로 계산해 525→457건이다. 머리카락 328, 의상 80, 양쪽 부츠 합계 12, 검 37쌍은 서로 다른 층까지 섞이지 않도록 보존했다. 원본 열린 경계와 좌표 기준 다중 접합 모서리 523개, UV 면적이 거의 없는 몸체 1,387면·머리 20면·의상 5면은 남아 있다. 퇴화·중복 삼각형은 0건이다.

얼굴·머리·의상·부츠·검·방패의 2,048² 색상 맵 6장을 원래 해상도에서 국소 대비를 조정해 다시 베이크하고 파일에 내장했다. 재질 20개에 걸쳐 피부와 눈동자, 비단 능화문, 허리 옥 장식, 금속, 가죽 결 및 박음질 등을 Blender 노드로 조정했다. 근접 시 리본과 금장에 기존 색 번짐이 일부 보인다. 절차적 재질의 Unity용 변환과 최종 베이크, 리깅·동작 확인은 r15에서 진행했다.

## r16 툰 셰이딩과 변형 개선 기록

r14와 r15를 보존했다. 장비 포함 표시 76,766삼각형, humanScale 0.9458019다. [리그 생성기](../../ArtSource/KingfisherGuard/Modular/02_blender/rig16.py)는 r15 사본을 재구성하고 편 손을 r14에서 읽는다.

- [재질과 보조 본 물리 설정](../../ArtSource/KingfisherGuard/Modular/02_blender/Toon16.cs.txt)은 r15 베이크 맵을 공유한다. lilToon 14개, 외곽선 적용 6개다. 피부, 머리와 옷, 금속의 명암 경계와 가장자리 빛을 달리했다. 머리·옷자락·소매에 MagicaCloth 3개와 가슴·양쪽 다리 충돌체 5개를 구성했다. 기본 Body는 파지 고정이고 FreeBody는 맨손용으로 비활성이다. 대체 몸체가 포함돼 파일과 메모리 비용은 늘었다.
- [프리뷰 촬영](../../ArtSource/KingfisherGuard/Modular/02_blender/Capture16.cs.txt)과 [변형면 검사](../../ArtSource/KingfisherGuard/Modular/02_blender/audit16.py)를 순서대로 실행했다. 묘령과 동일한 5클립, 242프레임, 물리와 IK 끔. [교차 검사](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/intersection.csv)에서 부츠와 뒤 옷자락 최대 좌우 60·55→0·0쌍, 머리와 몸체 880→694쌍이다. 694쌍은 r14 정지 자세에서도 확인한 앞머리와 두피 부근의 교차다. 몸체와 의상은 평균 370→209쌍, 최대 770→619쌍이다. F195 공격 회수에서 팔·소매와 치맛단의 교차가 남았다. 검날과 몸체·방패, 양손 손잡이와 몸체, 머리와 의상의 교차는 0쌍을 유지했다.

### r16 격리 TPS 검증

[실제 플레이 영상](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/TPS16.mp4) · [이동 로그](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/armed/frames.txt) · [공격·중단 로그](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/active/frames.txt) · [맨손 변형](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r16/digits.csv)

격리 세션 `20261221_184353_155`의 RiverBasin4km에서 아린으로 시작했다. [검사용 조립](../../ArtSource/KingfisherGuard/Modular/02_blender/Bind16.cs.txt)과 [임시 등록](../../ArtSource/KingfisherGuard/Modular/02_blender/Wear16.cs.txt)으로 묘령의 정의를 사용했다. 시작 파티와 HUD 초상화, 정식 모델 주소, 무기 및 캐릭터 데이터는 변경하지 않았다. 검사용 모델에는 채집 도구·글라이더·전용 잔상이나 VFX를 이식하지 않았다.

- 첫 입력에서 MainWeapon 그룹 누락으로 공격 2회 판정이 중단됐다. 검날과 방패를 기준으로 소켓 좌표계의 BoxCollider를 생성하고 CombatHitboxSet을 갱신했다. 일반 공격, 공격 중 방어 전환과 복귀, 검방패 달리기 2.63초·걷기 2.43초 재검사에서 새 오류·경고 0건이다. 공격 F248·249와 F288에 판정 활성, F290 방어, F302 대기 전환을 관측했다. 적 접촉과 피해량은 미검증이다.
- TPS 영상은 원본 370프레임의 시각을 따라 재생 시간을 맞춘 두 구간이다. 평균 17.7·20.3fps를 30fps로 인코딩했다. 세 MagicaCloth의 실행과 유효성, FootIK 활성 및 강제 중지 해제를 확인했다. 걷기 F197 한쪽 신발 최저점은 모델 원점 아래 56.7mm다. 지면 침투 깊이와 발 미끄러짐은 추가 측정이 필요하다. 비활성 FreeBody에서 손가락 30본을 각각 12도 회전해 변형을 확인했다. 장비 해제와 맨손 메시 자동 교체는 미연결이다. 실제 조작감은 사용자 테스트 대기다.

## r15 Humanoid 동작 비교본

[비교 사진과 판정표](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r15/index.html) · [30fps 영상](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r15/Guard15.mp4) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Rig_r15.blend) · [Unity 프리팹](../../Assets/08.Models/Characters/KingfisherGuard/R15/PlayerModel_KingfisherGuard.prefab) · [FBX](../../Assets/08.Models/Characters/KingfisherGuard/R15/Guard.fbx)

r15 제작 당시 r14 원본의 SHA-256을 대조했다. r15 Blender SHA-256은 `830e70f58f10807e0db58729c32bbfdc5b1027228ce543e7439a7dfdbb6aeef2`, FBX는 `778c52d751f786a2fa7af2e9016896bd99331ef5d6ff348788694a24d3de7ee4`다. ArtSource와 Assets/08.Models는 로컬 Git 제외 경로다.

- r14 마스크와 손 키를 보존한 사본에서 T 자세로 변경했다. FBX에는 마스크와 파지를 적용했다. Unity 프리팹에서 76,766삼각형, Avatar 유효, humanScale 0.9458019, 52본 매핑을 확인했다. 눈과 턱은 제외했다. 손가락은 양손 30본을 매핑했고 장비 파지를 유지하도록 손에 고정 스키닝했다. 개별 손가락 변형과 장비 해제는 미지원이다. 머리·뒤 옷자락·소매 보조 본 10개, SwordSocket과 ShieldSocket을 포함한다. 베이크한 색상 맵 10개와 URP Lit 20개를 적용했다. 광택과 금속도는 근사했다.
- 실제 플레이어는 `Assets/03.Prefabs/Actor/Player/Player.prefab`, 검방패 기준은 `Models/PlayerModel_MyoRyeong.prefab`과 Sword_005·Shield_005다. 묘령 정의의 무기 2, AbilitySet_PlayerSwordShieldAttackData, GA_PlayerSwordShieldAttackData_Light_00, SwordShield.Light.00, Humanoid_SwordShield_Attack_1, Frank_RPG_Warrior_Combo01_1 순서다. 프리뷰에서만 묘령에게 같은 r15 장비를 맞췄다. 기존 모델과 무기, 공용 클립과 데이터는 보존했다.
- Unity 프리뷰에서 대기, 걷기·달리기 각 2주기, 방어, 일반 1타, 대기 순으로 242프레임을 캡처했다. [변형면 교차](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r15/intersection.csv) 검사에서 F120 머리와 의상 2,327→0쌍, F160 검날과 몸체 432→0쌍, F196 검날과 방패 27→0쌍이다. 몸체와 의상 F195 최대 770쌍, 머리와 몸체 F113·135 최대 880쌍, 왼쪽 부츠와 옷자락 F187 최대 60쌍이 남는다. 내부 면과 경계 포함 수치다. [관절과 궤적](../../ArtSource/KingfisherGuard/Modular/04_review/rig-r15/metrics.json)에서 스케일 보정 후 검 손 위치 차이는 F194 최대 145.4mm다. 판정 구간 0.4216763~0.5058083초 안에 F193 검 끝 최고 속도 표본이 있다.
- 재현은 [베이크](../../ArtSource/KingfisherGuard/Modular/02_blender/bake15.py)를 r15 초기 사본에 실행한 뒤 [리그 생성](../../ArtSource/KingfisherGuard/Modular/02_blender/rig15.py), 새 FBX의 Humanoid 임포트와 Avatar15.cs.txt, Prefab15.cs.txt, [Capture15.cs.txt](../../ArtSource/KingfisherGuard/Modular/02_blender/Capture15.cs.txt), audit15.py, metrics15.py, report15.py 순서다. 리그 생성 시 r14에서 사본을 다시 쓰므로 추가 수정본을 보존한다. 촬영 중간 메시 파일은 정리했다.

## 다음 세션 요청문

중앙마을 검방패 검사 KingfisherGuard의 [사용자 채택 정본 r16](#현재-작업-정본)과 SHA-256을 대조하고 r17 사본에서 시작해. r14·r15·r16과 공유 텍스처, 기존 플레이어·장비와 검방패 공용 모션을 보존해. 프리뷰 공격 회수 F195에서 소매와 치맛단의 교차를 줄이고, 격리 TPS 걷기 F197에서 지면과 신발의 실제 거리와 미끄러짐을 측정해 접지를 개선해. 장비 해제 시 맨손 전환과 적 접촉·피해를 검증해. 묘령 정의를 사용하는 검사용 프리팹과 정식 모델을 구분하고, 같은 구도의 비교 사진과 연속 영상으로 r16과 대조해.

## 과거 요청 보관 · r15 시작 시 전달받은 요청

```text
$uplayground-character-production

중앙마을 검방패 검사 금휘(KingfisherGuard)의 사용자 채택 정본 r14에서 스킬 6단계인 Unity 표준 Humanoid 제작과 프로젝트 대상 모션 비교를 진행해줘. 계획에 그치지 말고 실제 제작과 검증까지 진행해.

AGENTS.md, docs/wiki/world-art.md, docs/work-status/kingfisher-guard.md와 제작 스킬의 references/resources.md, references/review.md 중 Humanoid 제작과 대상 모션 비교 절을 먼저 확인해.

입력은 ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Finish_r14.blend야. 상태 문서의 SHA-256과 대조하고 r15 사본에서 작업해. 원화 r002와 r14의 외형, 장비 포함 76,766삼각형 수준, 손 포즈와 착의 마스크를 보존해. 다중 접합부와 UV 문제는 스키닝·베이크에 실제 영향을 주는 부위부터 확인해.

1. 실제 플레이어 프리팹과 검·방패 장비, 기준 캐릭터를 확인해. 공격은 AbilitySetSO → AbilityAttackInfo.motionKey → 실행 MotionSet → AnimationClip으로 추적하고 이동·방어도 실제 사용 클립을 찾아.
2. 리깅과 스키닝, 검·방패 소켓, 의상·모발 보조 본을 구성하고 Blender 절차적 재질을 Unity용으로 베이크·변환해. FBX를 Humanoid로 임포트하고 본 매핑, T 자세, 손가락·발끝, Avatar 유효성과 humanScale을 확인해. r14와 Unity 외형을 같은 구도에서 비교해.
3. 기존 플레이어 연결은 보존하고 기준과 대상 프리팹에 동일한 공용 모션을 적용해. 물리를 끄고 같은 시점의 자세를 대조한 뒤 공용 IK와 물리를 켜고 실제 TPS 시점에서 원속도로 촬영해. 이동 두 주기 이상, 방어, 공격 진입·접촉·회수와 중단 후 복귀를 확인해.
4. 발 미끄러짐, 무릎·손목 변형, 양손 파지, 검 끝 궤적과 판정 시점, 방패·의상·헤어 관통을 점검해. 문제가 있으면 매핑·기준 자세, 스케일·바인드, 소켓·제약, IK·물리 순으로 원인을 찾아 수정하고 같은 클립으로 재검사해. 기존 공용 모션은 유지해.
5. 비교 HTML과 연속 영상, 클립 경로와 최대 오차 프레임, 작업 파일을 제시해. Blender 검사, Unity 프리뷰, 실제 플레이 검증, 미수행 항목을 구분하고 상태 문서와 위키를 갱신해.
```

## 장비 포함 경량본 r13 · 기준 비교본

[정본과 경량본 10쌍 및 와이어 2장](../../ArtSource/KingfisherGuard/Modular/04_review/lite-r13/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Lite_r13.blend) · [감량 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/lite13.py) · [기준 촬영](../../ArtSource/KingfisherGuard/Modular/02_blender/reference13.py) · [재개방 및 부위별 양방향 표면 검사](../../ArtSource/KingfisherGuard/Modular/04_review/lite-r13/audit.json)

r12 사본에서 얼굴·목 접합부와 착의 마스크 경계, 손잡이 근접부, 치맛단과 소매 일부를 보호하고 부위별로 면을 줄였다. 속머리 세분화를 줄이고 편 손과 파지 셰이프 키를 유지했다. Blender 표시 기준 24개 메시 합계 306,787→76,766삼각형, 224,103→41,496정점이다. 마스크로 가린 몸체까지 포함하면 79,743삼각형이다. r13 SHA-256은 `b31d881e02dc0593e787c36ba4e853360fd2f7a4d16778b7fcf9820d27f807c5`이다.

재개방 후 얼굴 앞쪽 정점 6,911개 위치 일치. 정지 자세에서 장비와 몸체·착의 부품, 몸체와 의상, 검과 방패 간 교차 0건. 퇴화·중복 삼각형 0건. 좌표 기준으로 면이 3개 이상 모이는 모서리 523개와 열린 경계가 남는다. 머리카락 끝과 금장·옷 무늬에 근접 차이가 있다. 편 손 최대 편차 1.99mm. 동일 가중치의 90도 간이 굽힘 최대 편차는 왼쪽 화면 무릎 부근 3.28mm, 팔꿈치 1.79mm다. 전신 쿼드 재구성, 최종 UV 베이크, 리깅·실제 동작 및 Unity 성능 검증은 미수행이다.

## 검과 방패 장착 r12 · 감량 전 조립 정본

착의와 장비 및 파지 자세를 포함한 정본이다. SHA-256은 `499c1aebdd38a0f5619aac7152443f94b755ea1def4fceda9bf9a62fa9c02f26`이다. 경량화는 별도 사본에서 진행한다.

[전신 정본과 장착 렌더 10장](../../ArtSource/KingfisherGuard/Modular/04_review/equipped-r12/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Equipped_r12.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/equip12.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/equipped-r12/audit.json)

r11 파일과 기본 정점을 보존했다. 오른손은 [검](../../ArtSource/KingfisherGuard/Modular/01_tripo/sword.glb)의 은행잎 가드와 손잡이 장식을 살리고 중심에서 벗어난 검날을 교체했다. 왼손은 [원형 방패](../../ArtSource/KingfisherGuard/Modular/01_tripo/shield.glb)에 내피와 손잡이, 금속 고정대를 추가했다. Body의 Equipment grip 셰이프 키 1이 양손 파지 자세이고 0은 장비를 그대로 둔 채 손을 편 자세다.

저장 후 정지 자세 검사에서 장비와 몸체, 장비와 착의 부품, 몸체와 의상, 검과 방패의 교차는 각각 0건이다. 손 정점과 원통 손잡이의 최소 반경 차이는 오른손 0.50mm, 왼손 0.55mm다. 리깅과 손 본에 장비 연결, 공격·방어 동작 중 소매와 장비 간섭 및 Unity 검증은 미진행이다.

## 착의 보완 r11 · 이전 비교본

[전후 비교와 착의 렌더 15장](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r11/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Dressed_r11.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/dress11.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r11/audit.json)

몸체 r09와 착의 r10 파일의 해시를 유지했다. 허리와 겨드랑이 안쪽 면을 정리하고 의상·안감의 여유를 조정했다. 금테 목깃과 매듭을 다시 만들고 금화 술 귀걸이를 추가했다. 재개방 후 기존 Boots·Skirt 마스크를 적용한 정지 자세에서 몸체와 의상 8개 부품의 교차 면 쌍이 2,144건에서 0건으로 줄었다. 귀걸이의 귓불 접촉과 매듭의 목깃 접촉은 별도다. 검·방패 조립, 리깅 후 관통과 Unity 동작 검증은 남아 있다.

## 첫 착의 r10 · 이전 비교본

[정본 원화와 착의 렌더 11장](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r10/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Dressed_r10.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/dress10.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r10/audit.json)

몸체 정본 r09를 별도로 보존했다. Tripo 의상과 부츠를 맞추고 목끈 두 개와 치마 안감을 만들었다. 착의본의 Boots·Skirt 마스크는 해제할 수 있다. 재개방 후 몸체·헤어·속머리 정점 일치, 두 밑창 높이 0, 외부 헤어와 의상 본체 교차 0건을 확인했다. 마스크 적용 후 몸체와 의상 본체 교차 2,125면 쌍, 안감 19면 쌍이 남았다. 목깃·소매 등 교차 정리와 귀걸이·검·방패 조립, 리깅·Unity 동작 검증은 남아 있다.

## 몸체 r09 · 사용자 채택 정본

얼굴·헤어·속머리·양손을 포함한 조립본을 몸체 정본으로 보존한다. SHA-256은 `35c33866602597f6bc1bdb4cab318d1b3c42d28c5d37cb4c4b1d1c2eeba0fd74`이다. 착의본은 별도 파일로 관리한다.

[전후 비교 5쌍](../../ArtSource/KingfisherGuard/Modular/04_review/base-r09/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r09.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit09.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r09/audit.json)

r08의 속머리만 수정했다. 최하단이 13mm 내려갔고 양쪽에 굵은 머리와 잔머리를 겹쳤다. 재개방 후 몸체와 기존 외부 헤어의 정점 및 변환 행렬 일치를 검사했다. 정지 렌더로 귀 뒤와 측면 확인. 리깅 후 목 회전은 미검증.

## 귀 뒤 속머리 r08 · 이전 비교본

[전후 비교 5쌍](../../ArtSource/KingfisherGuard/Modular/04_review/base-r08/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r08.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit08.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r08/audit.json)

양쪽 귀 뒤에서 목덜미까지 두피를 따라 속머리 Nape를 추가해 hair에 연결했다. 재개방 후 r07 몸체와 헤어의 정점 및 변환 행렬이 그대로임을 확인했다. 정지 자세에서 측면과 사선을 확인했다. 기존 장식과 리본은 유지했다. 리깅 후 동작은 미검증.

## 헤어 재생성 r07 · 이전 비교본

[헤어 4면도](../../ArtSource/KingfisherGuard/Modular/00_reference/hair-r07/sheet.png) · [Tripo 기록](../../ArtSource/KingfisherGuard/Modular/01_tripo/hairb-generation.json) · [헤어 GLB](../../ArtSource/KingfisherGuard/Modular/01_tripo/hairb.glb) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit07.py) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r07.blend) · [전후 비교 10쌍](../../ArtSource/KingfisherGuard/Modular/04_review/base-r07/index.html) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r07/audit.json)

새 4방향 입력으로 Tripo Nexus에서 헤어 1종을 다시 생성했다. r06 몸체에 균일 배율과 회전·이동만 적용한 헤어를 조립했다. 재개방 후 몸체 50,553개와 헤어 47,545개 정점이 각각 입력과 일치했다. 정지 자세에서 높이 1.37m 아래 몸체와 머리카락 교차 0건. 측면 금화가 두 줄이며 리본 안쪽에 검은 얼룩이 남았다. 착의·리깅·Unity 동작은 미검증.

## 양손 방향 r06 · 이전 비교본

[수정 전후 18장](../../ArtSource/KingfisherGuard/Modular/04_review/base-r06/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r06.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit06.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r06/audit.json)

r05의 뒤바뀐 좌우 손을 교환했다. 엄지가 앞쪽을 향하고 손바닥은 허벅지를 바라보도록 전완에 맞춰 양쪽 손목을 다시 연결했다. 양손 손날에서 벌어진 경계를 용접했다. 후면과 측면 정지 렌더, 손목 연결면과 손날 경계 검사 통과. 리깅 후 손목 회전과 검·방패 파지는 미검증.

## 헤어 원본 재결합과 몸체 r05 · 이전 비교본

[수정 전후 20장](../../ArtSource/KingfisherGuard/Modular/04_review/base-r05/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r05.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit05.py) · [검사 기록](../../ArtSource/KingfisherGuard/Modular/04_review/base-r05/audit.json)

r04 헤어 국소 보정은 미채택. r03 몸체에 Tripo 헤어 원본을 최초 균일 축척으로 다시 붙이고 위치와 회전만 조정했다. 저장 후 원본 정점 41,129개 좌표 일치. 양쪽 손목 끝을 절단해 여섯 줄의 면으로 잇고 연결부 모서리 검사를 통과했다. 몸통 잔굴곡을 국소 완화하고 기존 분할 법선을 초기화했다. 목과 손목 UV 정리, 어깨 주변 헤어 접촉과 손목 동작 검증은 남아 있다.

## 앞머리 위치 r04 · 이전 비교본

[수정 전후 7방향](../../ArtSource/KingfisherGuard/Modular/04_review/base-r04/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r04.blend) · [조정 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit04.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r04/audit.json)

r03의 오른쪽으로 치우친 앞머리를 정면 콧대에 맞추고, 양쪽 측면에서 이마 곡선을 따르도록 안으로 당겼다. 얼굴 중앙 폭 80mm, 높이 1490~1538mm 구간에서 앞머리 최전단이 12.8mm 뒤로 이동했다. 머리·몸통 통합 메시 정점 위치 동일. 화면 오른쪽으로 뻗는 옆머리 형태는 유지했다. 정지 비교만 수행했다.

## 두상·헤어·목 r03 · 이전 비교본

[수정 전후 20장](../../ArtSource/KingfisherGuard/Modular/04_review/base-r03/index.html) · [r03 조립본](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r03.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit03.py) · [재개방 기록](../../ArtSource/KingfisherGuard/Modular/04_review/base-r03/audit.json)

r02에서 과도하게 축소한 윗머리를 원래 비율로 복원하고 두상을 기준으로 앞머리와 관자놀이를 조정했다. 후면에서 보이던 목 틈을 여섯 줄의 면으로 잇고 피부 바탕색을 맞췄다. 귀 앞 구멍 보정 후 재개방과 9점 표면 검사, 연결부와 피부 정점색 검사 통과. 정지 렌더에서 확인했다. 손목 이음과 목의 변형·UV 정리, 리깅·착의·Unity 검증은 남아 있다.

## 의상 전 조립 r02 · 이전 비교본

[사진 14장과 부위별 검토](../../ArtSource/KingfisherGuard/Modular/04_review/base-r02/index.html) · [Blender 조립본](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r02.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/assemble.py) · [검사 기록](../../ArtSource/KingfisherGuard/Modular/04_review/base-r02/audit.json)

같은 원본을 보정한 StarMage_Refined_Base.blend의 StarMage_Adult 몸체만 복사했다. 허리·가슴·외음부의 곡면과 정점색, 피부 명도, 손목 폭을 조정하고 전용 머리·헤어·손을 조립했다. 정면 눈과 어깨의 헤어 관통을 수정했다. 손목 접합선, 목 경계, 앞머리 틈과 일부 비매니폴드 모서리가 남아 있다. Blender 5.2.2 재개방과 메시 5개, 내장 이미지 4개 및 사진 14장 확인. 귀걸이·의상·무기와 리깅·Unity는 미진행.

## 파생 원화 · 사용자 미술 검수 대기

- [얼굴 정면과 사선](../../ArtSource/KingfisherGuard/00_reference/r002/face.png)과 [단독 포트레이트](../../ArtSource/KingfisherGuard/00_reference/r002/portrait.png)에서 초록 눈과 미소, 인물 오른쪽 옥빗과 엽전 세 개를 비교했다.
- [착의 4면도](../../ArtSource/KingfisherGuard/00_reference/r002/sheet.png)는 정면, 화면 왼쪽을 보는 측면, 후면, 화면 오른쪽을 보는 측면 순서다. 무기를 제외하고 뒤 옷자락은 두 폭으로 해석했다. 마지막 측면에서 빠졌던 머리 장식과 주머니를 복원했다. 검과 방패는 전신 정본을 따른다.
- [입력 순서와 생성 지시문](../../ArtSource/KingfisherGuard/00_reference/r002/derivatives.txt). PNG 열기와 크기 확인. Unity 적용은 진행하지 않았다.

## Tripo 생성 및 GLB 저장 완료

[GLB 8종 묶음](../../ArtSource/KingfisherGuard/Modular/01_tripo/KingfisherGuard-r002-GLB.zip) · [생성 설정·작업 ID·파일 해시](../../ArtSource/KingfisherGuard/Modular/01_tripo/generation.json)

Nexus v2 표준 2K 텍스처로 머리·헤어·의상·부츠는 4방향, 손·검·방패는 단일 이미지로 생성했다. 신규 7건과 내보내기 7건 성공. 재사용 몸체 포함 8개 GLB에서 헤더·메시·UV·내장 기본 색상 텍스처 참조를 확인했다. 신규 원본 합계 153,687삼각형은 조립 전 수치다. 사용 크레딧은 미확인.

[검토 화면](../../ArtSource/KingfisherGuard/Modular/00_reference/index.html) · [입력 묶음](../../ArtSource/KingfisherGuard/Modular/00_reference/Tripo-r002.zip) · [파일과 해시](../../ArtSource/KingfisherGuard/Modular/00_reference/manifest.json) · [입력 순서와 지시문](../../ArtSource/KingfisherGuard/Modular/00_reference/layers/prompts.json)

- r002의 face와 sheet에서 머리·헤어·의상·부츠를 분리했다. front, left, back, right 순이며 left는 화면 왼쪽을 본다. 머리 장식과 주머니는 인물 오른쪽이다. 얼굴 윤곽이 남은 hair 대신 hair02를 분할했다. 손은 sheet, 검과 방패는 full을 기준으로 단일 입력을 만들었다.
- PNG 19장 열기·가장자리·해시 중복 검사 통과. 제출 ZIP은 신규 7종 19장만 포함한다.
- 사용자 결정으로 StarMage와 동일한 적발 창술사 [몸체 GLB 사본](../../ArtSource/KingfisherGuard/Modular/01_tripo/body.glb)을 조립용으로 채택했다. [생성 이력](../../ArtSource/KingfisherGuard/Modular/01_tripo/body-source.json)과 원본·사본 해시 일치. 몸체 재제출 없이 검방패 원화에 맞춰 체형과 피부색을 조정한다. 적발 창술사의 [이전 지시문과 이번 요청문](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/prompts.json)을 대조했다. r01 문장에 이 캐릭터의 착의 4면도만 넣은 [신규 체형 비교본](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/sheet.png)을 4방향으로 분리했다. 청회색 피팅복이 있어 제출 ZIP에는 넣지 않았다. 착의 원화 기반 요청과 [검방패 A자 몸체·얼굴 기반 요청](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/guardian-request.json) 및 [영문 요청](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/guardian-request-en.json)은 모두 이미지 생성 도구의 출력 안전 검사에서 차단됐다.
- 원화의 귀걸이는 별도 조립 대상이다. 방패 뒷면 손잡이와 검의 길이, 소매와 옷자락 분리는 모델 단계에서 확인한다. 사용자 미술 검수 대기. 착의 조립과 Unity 검증은 미실행.

## 이전 시안 · 화풍과 의상 재작업으로 미채택

검과 방패를 사용하는 신규 캐릭터의 [전신 시안 r001](../../ArtSource/KingfisherGuard/00_reference/r001/full.png). 사용자 첨부 1번의 셀 채색과 동세, [프로젝트 얼굴 기준](../../.claude/skills/uplayground-character-production/assets/illustration.png)의 선과 명암 순으로 참조했다. [생성 지시문](../../ArtSource/KingfisherGuard/00_reference/r001/prompt.txt)

은청색 묶음머리와 주황 스카프, 물총새 방패와 날개 모양 검 가드로 구분했다. 사선 전신에서 두 무기의 외곽을 확인했다.
