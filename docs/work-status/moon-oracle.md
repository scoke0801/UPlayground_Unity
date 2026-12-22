# 여화(Yeohwa) · 달의 신관 대검사

[동료 등록과 출전 검증](party-seven.md) · ID 19 · [플레이용 Variant](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Yeohwa.prefab)

## 현재 상태

**6단계 진행 중 · r50에서 작업 중단.** 승인 외형 정본은 r43, 재개 기준은 아래 r50 Blender 작업본과 Unity 프리팹이다. 다음 수정은 사본에서 진행한다. 플레이용 Variant는 r50을 상속한다.

[Arin과 턱선 비교](../../ArtSource/MoonOracle/Modular/04_review/r50/ArinCompare.png) · [Unity 프리뷰 측정](../../ArtSource/MoonOracle/Modular/04_review/r50/ArinClips.csv). 같은 클립 0.50초에서 Arin도 목이 앞으로 기울지만 r49처럼 턱 밑이 두 번 접히지는 않았다. r50은 해당 굴곡이 사라졌다. 기본 대기·대검 대기·방어 순으로 목 본의 월드 X 회전은 Arin 22.0°·41.5°·45.1°, r50 8.9°·32.3°·28.3°다. 리그별 본 축이 달라 외형은 측면 윤곽과 함께 판단한다. Arin은 수정하지 않았다.

### 재개 순서 제안

1. 목 좌우 회전과 어깨·겨드랑이 변형을 확인하고 제작 대검 양손 파지, 특히 방어 왼손과 손가락 접촉을 조정한다.
2. 강공 4·7과 반격에서 의상 겹침을 줄인다. 달리기 전환과 대검 대기 복귀 275f를 다시 측정하고 경사·계단에서 접지를 확인한다.
3. 단발·귀걸이·망토·술의 물리 충돌과 급회전 복귀를 확인한다. Blender 대비 Unity의 피부 음영과 금속 반사를 검수한다.
4. 실제 TPS 전투에서 패링·반격까지 확인하고 6단계 인수 여부를 판단한다. 이후 장비 연동, 피격·렉돌, LOD와 성능 검토가 남는다.

## r50 Humanoid · 턱선, 파지, 옷자락과 접지

[Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Humanoid_r50.blend) · [Unity 모델](../../Assets/08.Models/Characters/MoonOracle/R50/Yeohwa.prefab) · [동일 프레임 비교](../../ArtSource/MoonOracle/Modular/04_review/r50/index.html) · [턱선 확대](../../ArtSource/MoonOracle/Modular/04_review/r50/jaw.jpg) · [실제 입력 영상](../../ArtSource/MoonOracle/Modular/04_review/r50/live.mp4) · [세라와 제작 대검 비교](../../ArtSource/MoonOracle/Modular/04_review/r50/preview.mp4)

- 현재 6단계 후보는 r50이다. [r43 대조](../../ArtSource/MoonOracle/Modular/04_review/r50/audit.json)에서 정점·UV·커스텀 법선·텍스처 해시 일치, 70,473삼각형, 미할당 0, 최대 4본. [Unity 얼굴](../../ArtSource/MoonOracle/Modular/04_review/r50/face.json) 61,782 모서리의 UV 차이 0, 위치 최대 0.000383mm 미만, 법선 최대 0.033° 이내. Humanoid 52본, humanScale 1.015843.
- r49의 턱 아래 가중치가 앞뒤 경계에서 끊겼다. 턱 전체에 머리 가중치를 유지하고 목 앞쪽으로 매끄럽게 이행시켰다. 가슴·목·머리의 Humanoid 회전 범위도 조정했다. [0.5초 비교](../../ArtSource/MoonOracle/Modular/04_review/r50/neckclips.csv)에서 기본 목 기울기 12.7→8.9°, 대검 대기 38.4→32.3°, 방어 35.5→28.3°. 머리카락과 옷을 숨긴 상태로 턱선, 실제 착의로 목과 옷깃을 각각 확인했다.
- 제작 대검의 오른손 기준 회전 3.35° 추가 보정. [공용 24클립](../../ArtSource/MoonOracle/Modular/04_review/r50/samples.csv) 각 1,368표본. 방어 36표본에서 왼손 중지 기준점과 손잡이 축 거리 평균 36.1→26.8mm. 손가락별 접촉은 미확정이다.
- [깊은 굽힘 등 8동작](../../ArtSource/MoonOracle/Modular/04_review/r50/cloth.json)에서 각 5프레임씩 바지·부츠와 겉옷·망토·안자락·겹주름 사이 삼각형 교차 쌍을 계산했다. 하체 추종을 강화한 시안과 망토를 다리에 연결한 시안은 일부 강공에서 악화돼 제외했다. 최종 겉옷과 안자락 가중치 분리 후 8동작에서 각각 합계 감소. 내부 겹침 포함, 물리 제외. 완전 무관통 판정은 보류한다.
- 교차 쌍 합계 68,986→59,135. 강공 4의 7~11f는 11,318→9,972, 강공 7의 19~23f는 9,172→8,499다. [가중치](../../ArtSource/MoonOracle/Modular/02_blender/rig50.py) · [교차 계산](../../ArtSource/MoonOracle/Modular/02_blender/cloth50.py).
- [발 IK](../../Assets/02.Scripts/GameActor/Component/Player/FootIKController.cs)는 교체 시 Animator 초기화 이후에 발끝 길이를 확보한다. 모델에 발가락 자식 SoleTip이 있을 때만 최종 혼합 뒤 발목을 회전해 밑창 관통을 줄인다. [기준점 생성](../../ArtSource/MoonOracle/Modular/02_blender/review50/tip50.cs.txt)은 프리팹 생성 뒤 수행한다. r50에서 좌우 기준점과 길이 0.175m 확인. [EditMode](../../ArtSource/MoonOracle/Modular/02_blender/review50/editmode.json) PartyGroundMotionTests 최종 35/35 통과.
- RiverBasin4km 격리 Play, 세라 슬롯에 임시 적용했다. [입력](../../ArtSource/MoonOracle/Modular/02_blender/review50/input.json) · [r49](../../ArtSource/MoonOracle/Modular/04_review/r50/Play49/live.txt) · [리그만 수정](../../ArtSource/MoonOracle/Modular/04_review/r50/Play50/live.txt) · [r50 최종](../../ArtSource/MoonOracle/Modular/04_review/r50/PlayVerified/live.txt) · [세라 대조](../../ArtSource/MoonOracle/Modular/04_review/r50/PlayControl/live.txt). Terrain_4_1 위 양쪽 부츠 최저 정점의 지면 관통을 측정했다. 대검 달리기 최악 94.4→94.6→21.1mm, 같은 모션 0.296초는 94.4→12.6mm. 최종 전력질주 최대 23.3mm, 전체 380프레임 중 [대검 대기 복귀 275f](../../ArtSource/MoonOracle/Modular/04_review/r50/PlayVerified/0275.jpg) 37.5mm 잔여. 같은 15단계 입력이지만 렌더 프레임 수와 이동 거리가 다르다. 세라의 대검 달리기 최저점도 68.1mm 관통했다. 세라에는 신관용 기준점을 추가하지 않았다.
- 중간 맵 로드에서 반응형 환경 설정 100건과 Terrain_0_3 수종 참조 1건 발생. 최종 세션 진입 오류 1건, 모델 검증 중 추가 오류 0건, 세라 무게 대체 경고 1건. 세션 종료 후 Boot 편집 모드 확인. r44 재질과 GreatSword45를 유지한다. 정식 플레이어 등록, 경사·계단 실플레이, 자연 패링과 전체 의상 접촉은 미검증이다. 사용자 테스트 대기.

## 이전 r49 Humanoid · 제작 대검과 목 자세 재검수

[Blender 리그](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Humanoid_r49.blend) · [Unity 플레이어 모델](../../Assets/08.Models/Characters/MoonOracle/R49/PlayerModel_MoonOracle49.prefab) · [제작 대검](../../Assets/08.Models/Characters/MoonOracle/GreatSword45/OracleSword.fbx) · [검수 페이지](../../ArtSource/MoonOracle/Modular/04_review/game45/index.html) · [목 비교](../../ArtSource/MoonOracle/Modular/04_review/game45/neck49.jpg) · [격리 플레이](../../ArtSource/MoonOracle/Modular/04_review/game45/live.mp4) · [세라와 비교](../../ArtSource/MoonOracle/Modular/04_review/game45/preview.mp4)

- r49 검사 기록이다. 외형 정본 r43의 SHA256은 242fad3bb536373ca61821d59e39979376fb4689c6716da12bb34af12071858c로 유지했다. [재개방 검사](../../ArtSource/MoonOracle/Modular/04_review/game45/audit.json)에서 메시·법선·UV·이미지 변경 0, 무기 제외 70,473삼각형, 미할당 0, 최대 4본. [Unity](../../ArtSource/MoonOracle/Modular/04_review/game45/unity.txt) 표준 Humanoid 52본, humanScale 1.016226. [얼굴 61,782 모서리](../../ArtSource/MoonOracle/Modular/04_review/game45/face.json) 최대 위치 차이 0.000383mm 미만, 주 UV 차이 0, 법선 0.033° 이내. [Blender](../../ArtSource/MoonOracle/Modular/04_review/game45/r49_portrait.png) 대비 [Unity](../../ArtSource/MoonOracle/Modular/04_review/game45/unityPortrait.png) 코 음영이 옅고 금속 반사가 다르다.
- 기본 대기에서도 턱이 옷깃 쪽으로 내려왔다. 목 시작점 1.452→1.471m, 머리 위치 유지. 옷깃·목·어깨 가중치와 Neck·Head·UpperChest의 Humanoid 굽힘 한계를 조정했다. [같은 0.50초](../../ArtSource/MoonOracle/Modular/04_review/game45/neckclips.csv)에서 r45→r49 목 월드 X가 기본 22.2→12.7°, 대검 대기 49.4→38.4°, 방어 50.8→35.5°다. 기본 머리 X는 3.09→0.04°다. 목 비교에서만 무기를 가렸다.
- 조립 원본 MoonOracle.blend의 sword를 1.559m, 20,751삼각형으로 추출했다. 손잡이 축 오프셋 66mm, 회전 보정 4.2°, 등 부착점과 검 판정 상자를 맞췄다. [24클립](../../ArtSource/MoonOracle/Modular/04_review/game45/clips.csv)을 세라와 같은 제작 검으로 [각 1,368회](../../ArtSource/MoonOracle/Modular/04_review/game45/samples.csv) 측정했다. actor 0은 세라, 1은 신관이다. 물리와 Foot IK를 끈 30fps 비교에서 일반 2의 14f 목 굽힘, 강공 4의 9f와 강공 7의 21f 무릎, 반격 11f 왼손 이탈과 스킬 1의 12f 망토를 확대했다. 중지 기준점과 손잡이 축 간격은 오른손 31.3mm, 방어 왼손 34~38mm다. 손바닥 접촉 거리와 다르다.
- RiverBasin4km 격리 Play에서 세라 슬롯에 임시 장착했다. [입력 및 결과](../../ArtSource/MoonOracle/Modular/02_blender/review49/input.json) · [게임 기록](../../ArtSource/MoonOracle/Modular/04_review/game45/Game49/live.txt) · [반격 기록](../../ArtSource/MoonOracle/Modular/04_review/game45/Repro49/live.txt). 1차 강공 RightFoot 누락을 양손·양발 판정 추가로 수정했다. 재시험에서 일반 공격 MainWeapon과 강공 RightFoot·MainWeapon 샘플링 확인. 단발·귀걸이·망토·술 MagicaCloth 4개가 일반 입력 606프레임에서 모두 활성화됐다. 반격은 판정 창을 강제로 열고 입력했다. 자연 패링은 미검증이다.
- r48에서 발목·발끝 기준점을 17mm 낮춘 후 반격 0.4초 오른쪽 부츠 하단이 −27.6→−10.6mm, 반격 최저값이 −52.8→−27.2mm로 바뀌었다. [달리기 전환 354f](../../ArtSource/MoonOracle/Modular/04_review/game45/Game49/0354.jpg)는 −63.7mm다. 액터 원점 기준으로 지형 침투량은 미확정이다. 방어 왼손 밀착, 깊은 굽힘에서 옷자락·다리 겹침, 물리 충돌체와 경사 접지는 추가 검수 대상이다.
- 세션 종료 후 Boot 편집 모드 확인. 기존 지형 트리·PlayableOutput 오류 및 세라 무게 프로필 대체 경고는 별도다. 공용 모션, 정식 캐릭터 목록과 기본 장비는 변경하지 않았다. 모델·자료는 로컬 보관하며 R44 재질과 GreatSword45 참조를 유지한다. [제작 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/rig49.py)와 [검사 절차](../../ArtSource/MoonOracle/Modular/02_blender/review49/scan49.cs.txt)를 함께 둔다. 사용자 테스트 대기.

## 이전 r44 Humanoid와 공용 대검 비교

[리그 작업본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Humanoid_r44.blend) · [Unity 공용 대검](../../Assets/08.Models/Characters/MoonOracle/R44/MoonOracle.prefab) · [손잡이 조정 후보](../../Assets/08.Models/Characters/MoonOracle/R44/MoonOracle_Fitted.prefab) · [검수 페이지](../../ArtSource/MoonOracle/Modular/04_review/r44/index.html) · [30fps 영상](../../ArtSource/MoonOracle/Modular/04_review/r44/GreatSword.mp4)

외형 정본은 r43으로 유지한다. r44는 6단계 검수용 사본이다. 사용자 최종 지정 무기는 대검이다. 플레이어 등록·기본 장비·공용 클립은 변경하지 않았다. ArtSource와 모델은 로컬 보관 대상이다.

### 외형 보존과 임포트

- [재개방 검사](../../ArtSource/MoonOracle/Modular/04_review/r44/audit.json)에서 r43과 r44의 20개 메시별 월드 좌표, 루프 정점 번호, 커스텀 법선, 활성 UV, 내장 이미지 합산 해시가 일치했다. 무기 제외 70,473삼각형, 미할당 정점 0개, 정점당 최대 4본이다.
- Unity 표준 Avatar 유효, humanScale 1.016656, 표준 52본에 양손 손가락·발끝 포함. 처음에 단발 보조 본을 눈으로 자동 인식했다. 빈 골격으로 재임포트하면 문제가 재발해 실제 골격을 유지하고 눈 매핑을 제거했다. 본 스케일을 100에서 1로 바로잡았고 얼굴의 균일 배율은 FBX 사본에만 적용했다. Unity에서 83,966정점, 70,473삼각형이다.
- [얼굴·목 비교](../../ArtSource/MoonOracle/Modular/04_review/r44/face.json)는 Unity의 T 자세에서 BakeMesh로 얻은 정점과 r43의 면 모서리 61,782개를 근접 좌표·UV·법선으로 대조했다. 처음에는 UV나 법선 차이가 큰 모서리 16개가 있었다. FBX 보조 UV로 경계를 구분하고 배율 적용 후 원본 법선을 복사했다. 최종 주 UV 최대 차이 0, 위치 최대 0.000383mm 이내, 법선 최대 0.033° 이내다.
- Blender의 목 색상 속성을 정점 알파로 내보냈다. URP 양면 조명과 깊이·법선 패스를 맞춰 얼굴 누락과 양쪽 어깨의 어두운 반점을 수정했다. [Blender](../../ArtSource/MoonOracle/Modular/04_review/r44/r44_portrait.png)와 [Unity](../../ArtSource/MoonOracle/Modular/04_review/r44/unityPortrait.png)는 같은 사선 구도다. Unity에서 코 주변 음영이 약하고 머리카락·금속 하이라이트가 다르다. 사용자 미술 검수 대기.

### 공용 모션과 반복 검사

[세라 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Sera.asset) → [공격 세트](../../Assets/10.Datas/Ability/Migrated/PlayerGreatSwordAttackData/AbilitySet_PlayerGreatSwordAttackData.asset) → 공격별 motionKey → [대검 애니메이션 세트](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_GreatSwordAnimationSet.asset) → [MotionSet 및 클립 식별자](../../ArtSource/MoonOracle/Modular/04_review/r44/motions.csv) · [경로](../../ArtSource/MoonOracle/Modular/04_review/r44/clips.csv).

[세라 소비 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Sera.prefab)과 r44에 같은 클립을 Unity PlayableGraph로 직접 적용했다. 대기·걷기·달리기·방어, 일반 10종·강공격 7종·반격·스킬 2종이다. 걷기와 달리기는 2주기, 클립당 1배속 30Hz와 끝 시점, 각 모델 1,368개 표본이다. [측정표](../../ArtSource/MoonOracle/Modular/04_review/r44/samples.csv)의 actor 0은 세라, 1은 신관이다. 두 모델의 루트 위치와 회전을 고정하고 각자 오른손 제약의 발도 오프셋을 적용했다. 영상은 두 모델 모두 공용 검을 썼고, 주요 6종을 이어 붙였다. 프리뷰에서는 게임 스크립트·물리·입력·판정·루트 이동을 실행하지 않았다.

- 일반 1의 10f에서 망토가 옆으로 뻗었다. 망토 체인을 골반 기준으로 바꾸고 상단은 척추에 섞었다. [수정 전](../../ArtSource/MoonOracle/Modular/04_review/r44/poseAttack_110.png) · [수정 후](../../ArtSource/MoonOracle/Modular/04_review/r44/pairedAttack_1.png). 단발 2단, 귀걸이, 망토 3단을 좌우로 나누고 매듭에 보조 본을 두었다. 관과 뒷띠는 머리 고정이다. 물리 제약·충돌체는 미적용이다.
- 세라의 sword_2hand 손잡이에서 손가락이 묻혔다. [공용 검](../../ArtSource/MoonOracle/Modular/04_review/r44/gripIdle.png)과 [별도 후보](../../ArtSource/MoonOracle/Modular/04_review/r44/fittedIdle.png)를 비교했다. 후보는 양의 로컬 Z 구간 단면을 59%로 줄이고 소켓을 조정했다. 중지 관절 사이 기준점과 검 축 거리로 본 대기 0f 오른손은 38.40→31.10mm, 왼손은 23.58→21.42mm다. [방어 12f](../../ArtSource/MoonOracle/Modular/04_review/r44/fittedGuard.png)에선 왼손이 벌어진다. 반격 11f의 왼손 최대 거리 1.258m는 세라도 1.189m로 손을 놓는 구간이다. 축 거리는 실제 표면 간격과 다르다.
- [머리 회전](../../ArtSource/MoonOracle/Modular/04_review/r44/turns.csv)은 T 자세 대비 UpperChest와 Head의 상대 회전각이다. 반격 38f 99.29°, 스킬 3 55f 96.28°의 앞뒤 1프레임과 세 방향을 추가 확인했다. 이 값은 목 단일 본 회전각과 다르다. 깊이 숙일 때 어깨와 단발·장식이 겹친다. 왼무릎은 강공격 4의 9f 145.24°, 오른무릎은 강공격 7의 21f 144.35°다. 치맛자락과 허벅지·부츠가 겹쳐 보이는 구간이 남는다. 전 구간 무관통 판정은 보류한다.
- [부츠 최저점](../../ArtSource/MoonOracle/Modular/04_review/r44/feet.csv)과 [Unity 클립 Foot IK 비교](../../ArtSource/MoonOracle/Modular/04_review/r44/feetIK.csv)에서 방어 왼발 최저점은 +46.85→+5.64mm, 반격 12f 오른발은 −281.99→−267.97mm였다. 루트 고정 기준이다. 반격 중 세라 오른발목도 −118.68mm까지 내려간다. 현재 측정값으로 전체 리그 높이를 바꾸지 않았다.

### 남은 검증

다른 작업이 사용 중인 Editor에 Play를 추가로 실행하지 않았다. 실제 소비 프리팹 발급 전이다. 격리 세션에서 세라와 임시 교체해 같은 입력으로 이동 2주기, 정지·급회전, 방어 복귀, 공격 중단·회수 시 공용 IK와 지형 접지, 검 끝과 타격 판정, TPS 후면 가림, 천 물리와 관통을 확인해야 한다. Player·Addressables 빌드는 수행하지 않았다. 사용자 테스트 대기.

재현은 [제작 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/rig44.py)와 [검사](../../ArtSource/MoonOracle/Modular/02_blender/audit44.py)를 각각 r43에서 Blender 5.2 백그라운드로 실행한다. 검사는 render 인자를 주면 비교 컷을 만든다. 같은 폴더의 Build44 및 Fit44는 Unity MCP 실행 본문이다. Verify44 후 r43에서 match44.py로 대조한다. Review44, FittedReview44, FootIK44, Turn44, Detail44, Head44의 실행 결과를 sheet44.py와 review44.py로 묶는다. 실행 전에 r44 폴더의 수동 변경을 보존한다.

## r43 턱과 목 연결

**MoonOracle 외형 작업 정본은 [r43 신관복 착의 T포즈](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_TPose_r43.blend)다.** 2026-12-21 사용자 지정. 후속 작업은 이 파일에서 시작하고 얼굴 인상, 창백한 피부톤, 턱과 목의 연결, 단발과 관, 신관복 재질을 이 버전과 비교한다. 무기는 제외했다. r42 이하의 정본 및 검수 표기는 각 단계 당시의 이력이다.

정본 SHA-256 `242fad3bb536373ca61821d59e39979376fb4689c6716da12bb34af12071858c`

[r43 턱·목 비교](../../ArtSource/MoonOracle/Modular/04_review/r43/index.html) · [착의 Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_TPose_r43.blend) · [제작](../../ArtSource/MoonOracle/Modular/02_blender/neck43.py) · [검사](../../ArtSource/MoonOracle/Modular/02_blender/check43.py) · [결과](../../ArtSource/MoonOracle/Modular/04_review/r43/audit.json)

r42 몸체의 목을 분리해 머리와 합치고 내부 중첩을 제거했다. 접합부 주변의 곡면과 법선을 다듬고 정점 속성으로 피부색을 연결했다. 옷깃 안쪽에서 목 하단을 닫았다. 총 70,473삼각형이며 머리와 목은 하나의 메시다. 재개방 후 머리의 비다양체 변·방향 불일치·미소 삼각형은 0개다. 얼굴 앞쪽과 상부 보호 영역 정점 9,307개의 좌표 집합과 얼굴 이미지가 r42와 같다. 정면·좌우 52°·85° 정지 비교를 확인했다. 리깅·천 물리·Unity 적용 전이며 목 회전 시 변형과 옷깃 관통, Unity 재질은 미검증이다.

## r42 착의 표면

[r42 원본 비교 및 세부 확대](../../ArtSource/MoonOracle/Modular/04_review/r42/index.html) · [r42 Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_TPose_r42.blend) · [표면 투영](../../ArtSource/MoonOracle/Modular/02_blender/surface42.py) · [재질 및 검사](../../ArtSource/MoonOracle/Modular/02_blender/finish42.py) · [메시 검사](../../ArtSource/MoonOracle/Modular/04_review/r42/audit.json) · [UV 검사](../../ArtSource/MoonOracle/Modular/04_review/r42/atlas.json)

무기 제외 정지 착의본. RedLancer 64,658개와 StarMage 71,262개를 참고해 부위별 가중 감량을 사용했다. r42는 20개 메시, 70,648삼각형, Blender 정점 39,774개다. 정점과 UV 조합은 82,348개로 Unity 임포트 정점 수는 별도 확인이 필요하다. 수작업 사각 토폴로지나 표정 리그용 루프는 구성하지 않았다.

r40을 Blender 백그라운드로 열어 lite41.py, 다시 r40에서 surface42.py, 생성된 r42에서 finish42.py 순서로 실행한다. 신관복·망토·허리띠·매듭·관을 새 UV로 재투영해 2048² 이미지 5장을 내장했다. 별무늬와 직조, 앞판의 세로선, 은장식 광택을 조정했다. UV 투영 중 신관복 145픽셀, 허리띠 171픽셀에 중복 기록이 있었다. 재개방 후 미소 면적 삼각형 0개, r41과 r42의 얼굴 좌표·루프·법선·UV·내장 이미지 합산 해시 일치를 확인했다. r40과 r42의 얼굴은 동일 조명 아래 정면과 좌우 32°·52°로 비교했다. 사용자 미술 검수 대기. 리깅·동작 중 관통·천 물리·Unity 적용 전이다.

## r41 착의 리토폴로지

[r41 착의 경량본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_TPose_r41.blend) · [제작](../../ArtSource/MoonOracle/Modular/02_blender/lite41.py) · [원본](../../ArtSource/MoonOracle/Modular/04_review/r41/r40_32.png) · [감량 후](../../ArtSource/MoonOracle/Modular/04_review/r41/r41_32.png)

r40에서 일치 정점을 병합하고 부위별 가중치로 삼각형을 줄여 원본 법선을 보간했다. 20개 70,648삼각형 중 얼굴 20,400개다. 머리카락과 관을 숨기고 정면 및 좌우 32°·52°를 비교했다. 눈썹 주변의 면을 더 보존하고 목의 옷깃 관통을 줄였다. 몸체 형태 키와 마스크는 착의 상태로 적용했다. 원본 편집은 r40에서 한다.

## r40 착의 원본

[r40 신관복 T포즈 11컷](../../ArtSource/MoonOracle/Modular/04_review/r40/index.html) · [Blender 착의본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Outfit_TPose_r40.blend) · [제작](../../ArtSource/MoonOracle/Modular/02_blender/outfit_r40.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/04_review/r40/audit.json)

r39의 r38 얼굴·단발·성인형 T포즈를 유지하고 [r03 착의 원본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_r03.blend)에서 의상 11개와 장신구 4개를 가져왔다. 관·뒷띠·귀걸이를 머리 높이에 맞춰 36mm 올렸다. 소매와 보호대를 팔 축에 맞추고 몸체 안쪽은 마스크로 숨겼다. 등판의 벌어진 솔기는 허리 보호대 뒤쪽을 최대 69mm 높여 가렸다. 대검은 제외했다. 재현할 때 r39를 Blender 백그라운드로 열어 위 제작 스크립트를 실행한다.

저장 후 파일을 다시 열어 표시 대상 20개의 평가 메시 좌표 해시와 삼각형 수 일치, UV 레이어 존재, 몸체 형태 키 활성 상태를 확인했다. 총 347,344삼각형이다. 정면·후면·측면·양쪽 32° 및 세부 컷에서 착의 상태를 확인했다. 소매와 보호대의 접합, 망토와 등판의 겹침은 정지 상태 기준이다. 사용자 미술 검수 대기. 리깅·동작 중 관통·천 물리·경량화·Unity 적용 전이다.

## r39 몸체 결합

[r39 의상 없는 T포즈 비교](../../ArtSource/MoonOracle/Modular/04_review/r39/index.html) · [Blender 조립본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_TPose_r39.blend) · [조립 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/assemble_r39.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/04_review/r39/audit.json)

r32 성인형 몸체와 단발에 r38 얼굴을 결합한 정지 비교본이다. 양팔과 손을 수평으로 펴고 어깨 높이와 손목 연결을 보정했다. 기존 흉곽 곡면·가슴 표면·외음부 표면 키를 모두 1로 유지했다. 같은 카메라에서 세 키를 끈 화면과 켠 화면, 같은 T포즈에서 r32 얼굴과 r38 얼굴을 정면·32°로 비교한다. 피부색과 후면 조명을 조절했고 앞머리 아래에 묻히는 얼굴은 약한 발광을 적용했다. 얼굴 위치는 앞쪽 4mm, 아래쪽 3mm 조정했다.

Blender에서 r32를 백그라운드로 열고 조립 스크립트에 `-- compare`를 전달한다. 저장본 검사만 할 때는 `-- verify`를 쓴다. 재로드 후 양쪽 손목 각 48점 일치, 중심 높이 1.404m. 어깨 범위에서 좌표 기준 열린 경계 4개를 0개로 줄였고 몸체 신규 자기 교차와 극소 면은 0개였다. 별도 메시인 얼굴과 목 접촉 삼각형 쌍은 338개다. 목과 턱 아래 피부색 차이, 옆엉덩이의 음영 경계 및 체형은 사용자 미술 검수 대기. 목 회전·리깅·의상 재피팅·Unity 적용 전이다.

## r38 입가 조형

[r37·r38 ±32° 입가 비교](../../ArtSource/MoonOracle/Modular/04_review/r38/focus.png) · [10방향 비교](../../ArtSource/MoonOracle/Modular/04_review/r38/index.html) · [GLB](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r38.glb) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r38.blend) · [제작](../../ArtSource/MoonOracle/Modular/02_blender/skin_r36.py) · [검사](../../ArtSource/MoonOracle/Modular/04_review/r38/audit.json)

r37의 [색상만 본 화면](../../ArtSource/MoonOracle/Modular/04_review/r38/r37_flat_32.png)과 [자체 그림자를 끈 화면](../../ArtSource/MoonOracle/Modular/04_review/r38/r37_shadowless_32.png)을 비교했다. r38은 자체 그림자를 유지한 채 양쪽 콧방울 옆과 윗입술 바깥의 깊이와 법선을 조정했다. 제작 인수는 `-- r38 final`이다. 승인 조형에서 앞쪽 최대 5.45mm, 뒤쪽 최대 2.94mm 이동한 별도 후보이며 코끝 중앙과 입술 중심을 보존했다. 수정부 면 반전·신규 자기 교차 0건. 내보낸 GLB를 다시 열어 수정본과 대조한 결과 위치·UV 오차 0, 법선 최대 방향 오차 0.380°. ±32°에서 입꼬리까지 이어지는 그늘은 줄고 콧방울 바로 아래 짧은 음영은 남는다. 사용자 미술 검수 대기. 몸체 조립·Unity 적용 전.

## r37 입가 음영

[r36·r37 입가 확대](../../ArtSource/MoonOracle/Modular/04_review/r37/focus.png) · [10방향 비교](../../ArtSource/MoonOracle/Modular/04_review/r37/index.html) · [GLB](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r37.glb) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r37.blend) · [제작](../../ArtSource/MoonOracle/Modular/02_blender/skin_r36.py) · [검사](../../ArtSource/MoonOracle/Modular/04_review/r37/audit.json)

r37은 r34 승인 조형과 r36의 코끝·볼 보정을 유지하고 콧방울 옆에서 입꼬리로 내려오는 그늘을 법선과 피부색으로 완화했다. 제작 인수는 `-- r37 final`이다. GLB 재임포트 후 위치·UV·변환 오차 0, 법선 방향 최대 오차 0.380°. 정면과 ±32°에서 입가를 비교했다. 콧방울 바로 아래의 짧은 그림자는 남아 있다. 양쪽 32°에서 추가 보정 요청을 받았다. 몸체 조립과 Unity 적용 전이다.

## r36 코끝과 볼

[r35·r36 코끝과 볼 확대](../../ArtSource/MoonOracle/Modular/04_review/r36/focus.png) · [10방향 비교](../../ArtSource/MoonOracle/Modular/04_review/r36/index.html) · [GLB](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r36.glb) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r36.blend) · [제작](../../ArtSource/MoonOracle/Modular/02_blender/skin_r36.py) · [검사](../../ArtSource/MoonOracle/Modular/04_review/r36/audit.json)

r34 승인 조형을 유지했다. r36에서 코끝 중앙의 세로 색 경계를 주변 피부색으로 잇고 둥근 곡면을 따르도록 법선을 조정했다. 양 볼의 광대 아래에 남은 그늘을 피부색과 법선으로 완화했다. 얼굴 폭과 턱선을 바꾸지 않았다. 재임포트 법선 방향 오차가 0.5°를 넘은 시안은 제외했다. 채택본의 최대 방향 오차는 0.380°, 위치·UV·변환 오차는 0이다. 사선에 광대 아래 그늘이 일부 남는다. 입가 음영 추가 보정 요청을 받았다. 몸체와 목 색 맞춤·조립·리깅·Unity 적용 전이다.

## r35 피부 보정

[r34·r35 피부 비교](../../ArtSource/MoonOracle/Modular/04_review/r35/index.html) · [GLB](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r35.glb) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Face_r35.blend) · [보정과 촬영](../../ArtSource/MoonOracle/Modular/02_blender/skin_r35.py) · [검사](../../ArtSource/MoonOracle/Modular/04_review/r35/audit.json)

r34 얼굴 조형 사용자 통과. 회색 재질과 조명 없는 색을 대조한 뒤 r35에서 눈 밑·볼·입가의 접힌 듯한 명암을 커스텀 법선으로 줄였다. 피부를 창백한 분홍빛 상아색으로 밝히고 반사광을 부드럽게 조정했다. GLB 재임포트 후 118,574삼각형과 2K 텍스처 확인. 위치·UV·변환 오차 0. 법선 성분 최대 차이 0.00465로 첫 기준 0.002를 초과해 방향각도 측정했다. 최대 0.267° 차이이며 재임포트한 모델로 10방향을 촬영했다. 코끝과 볼에 추가 보정 요청을 받았다. 기존 몸체와 목 색 맞춤, 조립·리깅·Unity 적용은 미수행. 법선을 재계산하면 주름 음영이 돌아올 수 있다.

## r34 얼굴 조형

[r34 새 얼굴 4면도](../../ArtSource/MoonOracle/Modular/00_reference/r34/face.png) · [제작 지시문](../../ArtSource/MoonOracle/Modular/00_reference/r34/prompts.json) · [Tripo 원본 GLB](../../ArtSource/MoonOracle/Modular/01_tripo/r34/face.glb) · [생성 기록](../../ArtSource/MoonOracle/Modular/01_tripo/r34/generation.json) · [10방향 프리뷰](../../ArtSource/MoonOracle/Modular/04_review/r34/index.html) · [촬영 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/preview_r34.py)

r32 사선 사용자 반려 후 r33 조형 실험은 중단했다. r001 얼굴 원화를 바탕으로 ImageGen에서 목과 머리카락을 제외한 4면도를 새로 그리고 정면·좌·후·우로 분리해 Tripo HD v3.5에 제출했다. 생성과 GLB 내보내기 성공. 제출 PNG 4장과 GLB 해시 대조, Blender 임포트 확인. 118,574삼각형, UV 1개, 2048×2048 텍스처 1장이다. 정면과 ±52°에서 왼눈 아래 점 위치를 확인했다. 먼 눈 속눈썹이 실루엣 밖으로 돌출하고 원화보다 입술과 코의 명암이 강하다. 얼굴 조형 사용자 통과. 기존 조립본 교체·리깅·Unity 적용 전이다.

## 이전 얼굴 조형

[r32 얼굴 비교](../../ArtSource/MoonOracle/Modular/04_review/r32/index.html) · [±52° 확대](../../ArtSource/MoonOracle/Modular/04_review/r32/focus.png) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r32.blend) · [조형 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/three_quarter.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r32.json)

r31을 보존하고 r32에서 볼 앞면을 뒤로 보내 코끝과 구분했다. 턱 끝을 올리고 입꼬리와 눈 높이를 조정했다. 코 밑 그림자에는 주변 피부색을 섞고 홍채 중심에 보라색을 더했다. [검은 매화](../../ArtSource/MoonOracle/Modular/../../BlackPlum/Modular/04_review/combined02/unity_face.png)와 [적발 창술사](../../ArtSource/MoonOracle/Modular/../../RedLancer/Modular/04_review/fit16/r16face.png)의 눈 대비와 턱선을 정면에서 참고했다. [사선에서 볼과 턱 길이를 다루는 사례](https://gamemakers.jp/article/2025_05_22_103962/?PageSpeed=noscript)와 [눈꼬리 깊이 설명](https://hiroki-online.com/tutorial/CGW_Event_2021/html/Balance.html)을 대조했다.

r31 대비 얼굴 좌표의 축별 최대 변화는 X 8.68, Y 7.10, Z 7.05mm다. 얼굴 이외 메시 좌표와 전체 UV·삼각형 인덱스를 보존했다. 얼굴과 목 수정부의 면 반전·자기 교차는 각각 0건이다. 별도 메시인 머리와 목의 접촉 삼각형 쌍은 434개에서 443개로 늘었다. ±52° 피부·회색과 단발 비교에서 옆머리가 눈꼬리를 가리고 −60°에서 먼 눈은 좁다. r32는 사용자 반려로 비교용으로만 남겼다.

사용자가 선택한 [원화](../../ArtSource/MoonOracle/00_reference/r001/approved.png)를 r001 기준으로 보존했다. 프로젝트 캐릭터 제작 스킬의 illustration.png를 화풍에 참고했다. [입력 순서와 생성 지시 원문](../../ArtSource/MoonOracle/00_reference/r001/prompts.json).

- [정면과 사선](../../ArtSource/MoonOracle/00_reference/r001/face.png)에서 남청색 단발, 옅은 보랏빛 눈과 본인 왼눈 아래 점, 초승달 관과 은방울을 확인했다. 원화보다 고개를 낮췄다.
- [전신 4면도](../../ArtSource/MoonOracle/00_reference/r001/sheet.png)는 바람이 멎은 자세다. 등판과 뒤 여밈은 추정했다. [초안](../../ArtSource/MoonOracle/00_reference/r001/draft.png)에서 허리에 중복된 부적을 제거했다. 작은 측면 얼굴의 점 위치는 조형 시 얼굴 원화를 우선한다.
- [대검](../../ArtSource/MoonOracle/00_reference/r001/greatsword.png)은 검신 안의 수정과 부적 두 장을 보존했다. 무기 비율은 원근을 풀어 그린 추정치다.

## 부위 분리와 Adult형 피부

[부위별 원화 보기](../../ArtSource/MoonOracle/Modular/00_reference/index.html) · [입력 순서와 지시 원문](../../ArtSource/MoonOracle/Modular/00_reference/prompts.json) · [방향별 파일](../../ArtSource/MoonOracle/Modular/00_reference/submit)

- 얼굴·목·팔·손·발, 단발·관·귀걸이, 신관복·망토·하의·허리 보호대·매듭·팔 보호대·장화, 대검 16종을 4면씩 분리했다. 손등과 손바닥의 엄지 방향을 수정했다. 신관복 앞자락을 줄이고 망토 양쪽을 등판으로 연결했다. 등판과 옷 안쪽, 무기 두께는 추정이다.
- 현재 입력은 [r02 갤러리](../../ArtSource/MoonOracle/Modular/00_reference/r02/index.html)의 14종 56장이다. [전체 ZIP](../../ArtSource/MoonOracle/Modular/00_reference/r02/MoonOracle-Adult-r02.zip) · [입력 순서와 지시문](../../ArtSource/MoonOracle/Modular/00_reference/r02/prompts.json). 초기 목·팔·발은 연결 참고용이다.
- [Adult형 몸체](../../ArtSource/MoonOracle/Modular/00_reference/r02/body.png)는 적발 창술사 r02의 조립면과 달의 신관 초기 체형, 얼굴색을 참고해 다시 그렸다. 목과 손목은 평평하게 마감하고 맨발까지 옅은 분홍색과 보랏빛 명암을 적용했다. 피팅복·양말 없이 머리와 손을 별도로 조립한다. 기존 13종을 유지했다.
- r02 갤러리 이미지 74장 디코딩과 ZIP 76개 항목의 원본 해시 대조 통과. 파생 원화 사용자 미술 검수 대기.

## Tripo와 Blender 정지 조립

[조립본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle.blend) · [검토 사진 8장](../../ArtSource/MoonOracle/Modular/04_review/index.html) · [3D 자료 묶음](../../ArtSource/MoonOracle/Modular/MoonOracle-3D-r02.zip)

- [생성 기록](../../ArtSource/MoonOracle/Modular/01_tripo/verified.json) 기준 Nexus v2, 표준 텍스처, PBR 맵 없음. 56장 입력과 14개 GLB를 해시로 대조했다. [조립](../../ArtSource/MoonOracle/Modular/02_blender/assemble.py)과 [착의](../../ArtSource/MoonOracle/Modular/02_blender/fit.py)는 Blender 5.2.2 백그라운드에서 assemble.py 뒤에 -- skin final 인수를 준다. 원형 보관 컬렉션은 숨김 상태다. 사본에서 앞머리·손목·장화·허리와 옷자락을 맞추고 의상 안쪽은 마스크로 숨겼다. 대검은 크기 확인용으로 옆에 세웠다.
- [피부색 측정](../../ArtSource/MoonOracle/Modular/02_blender/skin.json)은 원본 텍스처의 부위별 sRGB 중앙값이다. 선형 공간에서 목을 볼에, 손을 보정된 손목에 맞췄다. 같은 중성광의 [턱과 목](../../ArtSource/MoonOracle/Modular/04_review/skin_neck.png)과 [손목](../../ArtSource/MoonOracle/Modular/04_review/skin_hand.png)을 확인했다. 보호대 아래 손과 팔은 독립 메시여서 확대하면 경계가 남는다.
- [수정 전](../../ArtSource/MoonOracle/Modular/02_blender/before_normals.json) 몸체·검의 퇴화면과 피부 UV 경계의 법선 차이를 조립 사본에서 보정했다. [재검사](../../ArtSource/MoonOracle/Modular/02_blender/audit.py)와 [결과](../../ArtSource/MoonOracle/Modular/02_blender/audit.json)에서 저장 후 보관 14종의 위치·인덱스·UV·내장 이미지 일치. 착의 18개 메시 247,004삼각형. 길이 0.9 미만 또는 비유한 코너 법선 0개. 피부 각 메시 내부에서 같은 좌표의 UV 분리점 중 법선 내적 0.94 미만 0개. 별도 메시 간 연속성은 이 수치로 판정하지 않는다.

## Adult형 조형 검토

[r25·r31 요청 각도 확대](../../ArtSource/MoonOracle/Modular/04_review/r31/focus.png) · [각도별 비교](../../ArtSource/MoonOracle/Modular/04_review/r31/index.html) · [r31 Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r31.blend) · [조형](../../ArtSource/MoonOracle/Modular/02_blender/oblique_neck.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r31.json)

[아크시스템웍스의 사선 조형 사례](https://gamemakers.jp/article/2025_05_15_102922/?PageSpeed=noscript)와 [Scott Eaton의 귀 뒤·목 연결 설명](https://www.scott-eaton.com/outgoing/TDW105_figure_sculpting_tutorial_Zbrush.pdf#page=10)을 참고했다. r25의 +43°·−60°에서 눈 바깥과 볼, 입 주변 깊이를 조정했다. r26은 먼 눈이 좁아져 보정량을 줄였다. r27~r29에서 귀 뒤와 목 윗부분을 이어주고 r30~r31에서 두 면의 피부색과 법선을 섞었다. 목 윗부분은 몸체의 ‘귀 뒤 목선’ 키로 조절한다. 얼굴은 카메라에 관계없이 같은 메시를 쓰며 X·Z 고정, Y 최대 5.62mm 변화. 목은 X·Y·Z 모두 변경했고 높이 1.48m 아래와 기존 형태 키는 보존했다.

정면과 양쪽 32°·43°·60°·90°를 피부와 회색, 헤어 유무로 확인했다. 헤어 없는 피부는 양쪽 52°·75°를 추가 촬영했다. 얼굴과 목 수정부 각각 면 반전·자기 교차 0건. 머리와 몸체는 별도 메시로 맞물리며 두 메시 사이 교차 삼각형 쌍은 434개다. 목을 돌릴 때 접합부 변형은 미확인이다. −60° 먼 눈은 여전히 좁고 옆머리 가림이 남는다. r25 보존, r31 사용자 미술 검수 대기. 리깅과 Unity 미적용.

[r23·r25 사선과 측면 확대](../../ArtSource/MoonOracle/Modular/04_review/r25/profile.png) · [전체 각도](../../ArtSource/MoonOracle/Modular/04_review/r25/index.html) · [r25 Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r25.blend) · [조형](../../ArtSource/MoonOracle/Modular/02_blender/nose_profile.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r25.json)

r23의 낮아 보이는 코를 두 강도로 비교했다. r24보다 사선과 측면에서 콧대부터 코끝까지 이어지는 선이 뚜렷한 r25를 검수 후보로 선택했다. 정중선에서 높이 1586mm의 콧대는 2.10mm, 1576mm의 코끝은 2.91mm 전진했다. 원화의 밝은 면이 읽히도록 코 주변색 혼합 비중만 국소적으로 낮췄다. 코 안 1,710점의 Y만 수정했다. X·Z 및 코 밖 좌표, UV, 내장 이미지, 목 음영 유지. r09·r23 대비 면 반전과 자기 교차 0건.

정면과 양쪽 32°·43°·90°에서 헤어 유무와 피부·회색 재질을 비교했다. [추가 촬영](../../ArtSource/MoonOracle/Modular/02_blender/profile_angles.py)은 헤어를 숨긴 양쪽 60°·75° 피부 재질이다. 60°에서 먼 쪽 속눈썹 끝이 윤곽에 걸리고 90°에서는 옆머리가 코를 일부 가린다. 기존 r23 보존. r25 사용자 미술 검수 대기, Unity 미적용.

[목·코 확대 비교](../../ArtSource/MoonOracle/Modular/04_review/r23/boundary.png) · [전체 각도](../../ArtSource/MoonOracle/Modular/04_review/r23/index.html) · [r23 Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r23.blend) · [재질 조정](../../ArtSource/MoonOracle/Modular/02_blender/boundary.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r23.json)

r21의 90° 턱 밑 얼룩과 사선 코 음영 경계를 수정했다. r22는 코가 밝게 떠서 제외했다. r23은 목 윗부분의 색을 턱 아래 그늘로 이어주고, 코에만 원화 근방 색을 선형 색공간에서 섞었다. 코의 삼각 음영과 턱 아래 윤곽선은 남겼다. r21 대비 평가 메시 20개의 위치·인덱스·법선·UV와 내장 이미지 17개가 일치한다. Blender 재질과 정점 속성에 적용했으며 Unity 이식·인게임 확인은 미수행이다. 사용자 미술 검수 대기.

[r19·r21 코 확대](../../ArtSource/MoonOracle/Modular/04_review/r21/nose.png) · [전체 얼굴 비교](../../ArtSource/MoonOracle/Modular/04_review/r21/index.html) · [Blender 후보](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r21.blend) · [코 조형](../../ArtSource/MoonOracle/Modular/02_blender/nose_pass.py) · [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r21.json)

[r19 광대와 턱](../../ArtSource/MoonOracle/Modular/04_review/r19/jaw.png)의 사선·측면에 대한 사용자 의견을 반영해 코만 수정했다. r17은 턱 앞면의 꺾임, r18은 눈 아래 보존 경계 검사 실패로 제외했다. [r19 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r19.json)에서 눈 아래 경계 위쪽과 목 보존을 확인했다. r20은 r09 기준 면 방향 검사 31건 실패로 제외했다.

r21은 콧방울과 콧구멍의 홈을 완화하고 높이 1575mm의 정중선 깊이를 103.69mm에서 101.97mm로 줄였다. r19 대비 코 안 1,668점의 Y만 최대 4.21mm 변경했다. 코 밖 정점 변화, r09·r19 대비 면 반전, 자기 교차, UV 경계 법선 이상 0건. 원래 삼각 음영과 피부 재질은 유지했다. 정면·좌우 32°·43°·90°에서 피부와 회색, 헤어 유무를 확인했다. Blender 백그라운드에서 제작 인수는 `-- save r21`, [촬영](../../ArtSource/MoonOracle/Modular/02_blender/render_contour.py)과 [검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_nose.py)는 각각 `-- r21`이다. r09 원본 유지. 코 미술 검수 대기, Unity 미적용.

[원화·r15·r16 사선 비교](../../ArtSource/MoonOracle/Modular/04_review/r16/comparison.png) · [각도별 비교](../../ArtSource/MoonOracle/Modular/04_review/r16/index.html) · [r16 사본](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r16.blend) · [조형](../../ArtSource/MoonOracle/Modular/02_blender/relief16.py) · [촬영](../../ArtSource/MoonOracle/Modular/02_blender/review16.py) · [검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r16.json)

r15 양쪽 32°에서 광대가 불룩하고 입 옆에서 턱끝으로 급하게 좁아진다는 피드백을 반영했다. r16에서 광대와 턱 앞면을 뒤로 넣고 아래 볼까지 연속적으로 깊이를 조정했다. 원화 사선은 아래에서 올려다보는 구도라 수평 32°와 별도로 카메라 높이와 기울기를 근사했다. 원화보다 볼과 턱끝이 아직 둥글고 옆머리 가림이 남는다. 정면과 양쪽 32°·43°·90°에서 헤어 유무와 피부·회색 재질 확인. 저장 후 r09 대비 얼굴 X·Z 변화 0mm, 중앙 RGB 평균 절대 차이 0.71/255, 얼굴 반전·자기 교차·UV 경계 법선 이상 0건. r09 정본 유지. r16 사용자 미술 검수 대기, Unity 미적용.

[r15 비교 화면](../../ArtSource/MoonOracle/Modular/04_review/r15/index.html) · [Blender 후보](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r15.blend) · [조형](../../ArtSource/MoonOracle/Modular/02_blender/relief15.py) · [촬영](../../ArtSource/MoonOracle/Modular/02_blender/review15.py) · [검사 결과](../../ArtSource/MoonOracle/Modular/02_blender/audit_r15.json)

r13은 바깥 속눈썹 끝까지 깊이 보정을 넓혔다. r14는 32°에서 남은 돌출과 아랫속눈썹을 다듬었다. r15는 왼눈 아래 점이 볼에서 튀어나오는 정도를 줄였다. 점 보정 강도 0.86은 면 방향 검사 17건 실패로 폐기하고 0.65를 사용했다. [사선 윤곽 측정](../../ArtSource/MoonOracle/Modular/04_review/r15/contour.json)에서 양쪽 43°의 위 속눈썹 높이 구간(1605~1615mm) 외곽은 r12보다 5.4~5.6mm 안쪽으로 들어왔다. 정투영된 정점의 최외곽 차이며 눈의 폭이 아니다.

r09 기준 X·Z 변화 0mm, Y 최대 14.13mm. 저장 후 얼굴 면 반전·자기 교차·UV 경계 법선 이상 0건. 정면 얼굴 중앙 RGB 평균 절대 차이 0.47/255. 정면과 좌우 32°·43°·90°에서 피부와 회색, 헤어 유무를 확인했다. 가까운 눈의 바깥 속눈썹이 길게 보이며 90° 옆머리 가림과 코의 삼각 음영은 남는다. r09 정본 유지, r15 사용자 미술 검수 대기. Unity 미적용.

[r09·r12 비교 56장](../../ArtSource/MoonOracle/Modular/04_review/r12/index.html) · [r12 후보](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r12.blend) · [진단](../../ArtSource/MoonOracle/Modular/04_review/diagnosis/prompt.md) · [4개 머리 비교](../../ArtSource/MoonOracle/Modular/04_review/diagnosis/heads.png)

[단면 측정](../../ArtSource/MoonOracle/Modular/02_blender/probe12.py)에서 적발 창술사 head와 검은 매화 face_r02의 눈꺼풀 아래가 안으로 들어갔다가 볼에서 다시 나오는 흐름을 확인했다. r09는 중심에서 35mm 떨어진 곳의 높이 1594~1610mm에서 전면 깊이가 약 87mm로 거의 일정했다. [r12 조형](../../ArtSource/MoonOracle/Modular/02_blender/relief12.py)은 r09에서 시작해 윗눈꺼풀 아래에 깊이를 주고, 속눈썹 끝 돌출과 눈꼬리 아래 패임, 콧방울·인중·입꼬리의 굴곡을 줄였다. 아랫입술 아래부터 턱으로 이어지는 경사를 정리했다. 두상 일괄 축소와 카메라 연동은 없다.

Blender 백그라운드에서 제작 인수는 `-- save`, [촬영](../../ArtSource/MoonOracle/Modular/02_blender/review12.py)은 `-- r09`, `-- r12` 순서다. [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r12.py)와 [결과](../../ArtSource/MoonOracle/Modular/02_blender/audit_r12.json)에서 얼굴 X·Z 변화 0mm, Y 최대 6.56mm. UV·내장 텍스처와 타 메시 유지. 얼굴 반전·자기 교차·UV 분리점 법선 이상 0건. 정면 헤어 착용 중앙 250×230픽셀 RGB 채널 평균 절대 차이 0.46/255. 정면과 양쪽 32°·43°·90°를 비교했다. 43°에서 먼 눈의 속눈썹 끝은 윤곽에 걸리고, 90°에서 옆머리가 코와 입 일부를 가린다. 실제 재질에서 코 옆 삼각 음영이 남는다. r09 유지, r12 사용자 미술 검수 대기. Unity 미적용.

[r09와 r11 정면·양쪽 사선·측면 비교](../../ArtSource/MoonOracle/Modular/04_review/stable/index.html) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r11.blend)

사용자가 선택한 r09 정면을 기준으로 한다. r10은 사선 인상이 악화되어 제외했다. [r11 제작](../../ArtSource/MoonOracle/Modular/02_blender/stable.py)은 r09에서 눈가·관자놀이·광대와 코·입·턱의 깊이만 조정하고 법선을 갱신했다. 실행 인수는 `-- r11 save`다. 카메라 연동 없이 같은 메시를 사용한다. [재검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r11.json)에서 얼굴의 X·Z 좌표 변화 0mm, Y 최대 약 16.9mm. UV·텍스처·다른 메시 유지. [면과 정면 비교](../../ArtSource/MoonOracle/Modular/04_review/stable/geometry.json)에서 반전·자기 교차 0건, 정면 얼굴 중앙 250×248픽셀의 RGB 채널 평균 절대 차이는 255 기준 0.73이다. 측면은 옆머리가 일부 가린다. 사용자 미술 검수 대기.

[r10 사선 전후 비교](../../ArtSource/MoonOracle/Modular/04_review/oblique/index.html) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r10.blend)

[사선 보정](../../ArtSource/MoonOracle/Modular/02_blender/oblique.py)은 r09를 읽고 좌우 셰이프 키와 눈매 재질, 법선을 비교 카메라 위치에 연동한다. 실행 인수는 `-- r10 save`다. 카메라를 원점 주위로 돌리면 먼 눈의 돌출과 간격, 코와 입술, 턱선이 변한다. 자유 뷰포트 회전에는 반응하지 않는다. [재검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r10.json)에서 정면과 좌우 90도는 기존 얼굴 좌표와 일치하고 17개 각도에서 얼굴 면 반전·자기 교차 0건, 저장된 32도에서 UV 경계 법선 이상 0건. 고정 시선이며 Unity에는 미적용. 사용자 미술 검수 대기.

[r09 피부색과 옆선 비교](../../ArtSource/MoonOracle/Modular/04_review/profile/index.html) · [반대 사선](../../ArtSource/MoonOracle/Modular/04_review/profile/r09_opposite.png) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r09.blend)

r08 정면의 피부색과 사선 인상에 대한 피드백을 반영했다. [제작 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/profile.py)는 r07에서 r08의 원화 매핑을 재구성한 뒤 색상과 볼 홍조, 눈꼬리·코끝·입술·턱선을 조정한다. 인수는 `-- r09 save`다. [같은 조명에서 측정한 정면](../../ArtSource/MoonOracle/Modular/04_review/profile/r09_skin.json)의 두 볼과 목 사이 RGB 채널별 절대 차이 평균은 255 기준 18.5에서 7.2로 줄었다. 각 위치의 20×20픽셀 중앙값을 사용했다. [면 검사](../../ArtSource/MoonOracle/Modular/04_review/profile/geometry.json)에서 얼굴 반전과 자기 교차 0건. [r08 대조](../../ArtSource/MoonOracle/Modular/02_blender/audit_r09.json)에서 얼굴 외 메시 유지, UV 경계 법선 이상 0건. 90도에서 옆머리가 코와 입을 가리며 반대 사선에서는 머리카락 사이 두피가 보인다. 고정 시선이며 사용자 미술 검수 대기.

[r08 원화·r07·r08 비교](../../ArtSource/MoonOracle/Modular/04_review/illustration/index.html) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r08.blend)

r07은 사용자 평가에서 원화의 인상을 살리지 못했다. [얼굴 수정](../../ArtSource/MoonOracle/Modular/02_blender/illustration.py)은 r07의 얼굴에만 적용했다. 얼굴 원화와 머리 분리 원화를 별도 UV에 연결해 연보라색 홍채와 눈매, 코의 삼각 음영과 입술선을 살리고 눈꺼풀·코·입술의 돌출을 줄였다. 올려다본 컷에는 카메라 기울기를 적용했다. [동일 구도 정면](../../ArtSource/MoonOracle/Modular/04_review/illustration/r08_front.png)은 r07과 같은 카메라다. [면 검사](../../ArtSource/MoonOracle/Modular/04_review/illustration/geometry.json)에서 얼굴 반전·자기 교차 0건, [저장본 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r08.json)에서 얼굴 UV 경계 법선 이상 0건. 머리카락·목·몸체 유지. Blender 고정 시선으로 표정 변형 및 Unity 재질 미검증. 사용자 미술 검수 대기.

[r07 얼굴 교체 전후와 생성 직후 비교](../../ArtSource/MoonOracle/Modular/04_review/tripo_face/index.html) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r07.blend) · [Tripo 원본 GLB](../../ArtSource/MoonOracle/Modular/01_tripo/r07/face.glb)

얼굴 단독 4면을 Tripo HD v3.5에 다시 제출했다. [생성 기록](../../ArtSource/MoonOracle/Modular/01_tripo/r07/generation.json)과 입력·출력 해시 대조. [교체 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/replace_face.py)를 r06에서 실행했다. 인수는 `-- r07 save`다. 눈 아래 점과 속눈썹을 유지하고 새 얼굴에 연보라색 고정 홍채를 맞췄다. 코와 입술의 돌출 및 폭을 줄였다. [재검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r07.json)에서 기존 표시 메시 중 얼굴만 변경, 얼굴 116,996삼각형, 전체 269,953삼각형. 얼굴 법선 및 UV 경계 이상 0개. 사용자 미술 검수 대기. 경량화·표정 리깅·Unity 적용 전이다.

[r06 얼굴 전후와 전달본 비교](../../ArtSource/MoonOracle/Modular/04_review/sculpt/index.html) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r06.blend)

[전달본](../전달용/MoonOracle_head_tripo.glb)과 얼굴 원화의 비례를 참고해 눈매를 길게 다듬고 입술 폭과 코 돌출을 줄였다. 볼 앞면과 턱의 연결도 조정했다. [조형](../../ArtSource/MoonOracle/Modular/02_blender/sculpt.py) 후 [저장본 대조](../../ArtSource/MoonOracle/Modular/02_blender/audit_r06.json)에서 r05와 비교한 메시 좌표·변환·인덱스·UV·재질 슬롯 중 얼굴 좌표만 달라졌다. [교차 검사](../../ArtSource/MoonOracle/Modular/04_review/sculpt/geometry.json)에서 주 표면 내부 교차 후보는 149쌍 유지, 신규 0쌍, 면 반전 0개다. 눈썹·속눈썹·입 안 등 분리 부품을 포함하면 1,714쌍에서 1,720쌍으로 증가해 표정 변형 전 검토가 필요하다. 사용자 미술 검수 대기.

[r05 목선과 홍채 전후 비교](../../ArtSource/MoonOracle/Modular/04_review/head/index.html) · [전신](../../ArtSource/MoonOracle/Modular/04_review/head/r05_full.png) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r05.blend)

[조정 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/head.py)에서 r04의 머리와 단발을 36mm 올리고 목 상단을 21mm 연장했다. 턱 뒤의 겹친 목 밑동을 줄였다. 눈 전체에 걸린 발광을 교체하고 별도 UV 좌표에 홍채, 동공과 반사광을 나눠 구성했다. Blender 고정 시선으로 안구 회전 및 Unity 재질은 미구현이다. [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r05.json)에서 원형 14종 일치, 짧거나 비유한 법선 0개. 사용자 미술 검수 대기.

[r04 의상 없는 전신 4방향과 전후 비교](../../ArtSource/MoonOracle/Modular/04_review/adult/index.html) · [Blender](../../ArtSource/MoonOracle/Modular/02_blender/MoonOracle_Adult_r04.blend)

저장 후 보관 원형 14종 일치. 표시 메시 5개 177,472삼각형. 수정 부위 자기 교차, 몸체 극소 면, 짧은 법선, 피부 UV 경계 법선 이상 모두 0개. 양쪽 손목은 각각 48점이 일치한다.

- 검은 매화의 국부 변형과 색조 처리 방식을 달의 신관 체형에 맞췄다. [제작 스크립트](../../ArtSource/MoonOracle/Modular/02_blender/adult.py)는 r03에서 시작하며 인수는 `-- r04 save`다. 몸체에서 곡면 정리, 흉곽 곡면, 가슴 표면, 외음부 표면을 각각 조절한다. 표면 두 항목은 피부색 변화도 연동한다.
- [검사](../../ArtSource/MoonOracle/Modular/04_review/adult/r04.json)는 변형 정점을 포함하는 삼각형과 정점을 공유하지 않는 몸체 면 사이의 교차를 센다. 전신 전체와 다른 물체 사이의 충돌 검사가 아니다. [저장 후 검사](../../ArtSource/MoonOracle/Modular/02_blender/audit_r04.json)와 사용자 미술 검수를 구분한다.
- 이전 [r03 정지 조립 비교](../../ArtSource/MoonOracle/Modular/04_review/r03/index.html)에서는 양쪽 손목 접합부와 관 뒷띠, 후면 주름과 안자락, 무릎 장식을 수정했다. [검사 기록](../../ArtSource/MoonOracle/Modular/02_blender/audit_r03.json). r04는 의상 피팅 전이며 손가락·발가락의 세부 형태와 의상 겹침은 추가 검토 대상이다. 사용자 미술 검수 대기. 리깅·대검 파지·천 물리·Unity 적용과 공용 모션 검증은 미수행이다.
