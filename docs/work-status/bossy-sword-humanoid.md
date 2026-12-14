# BossyEnemy와 SwordAnimsetPro Humanoid 임포트

원본은 `C:/UsingProject/UnrealProject/UPlayground/Content/ExternalAssets/Animations/` 아래 두 팩이다. 기존 이름이 있으면 건너뛰고 원본과 기존 Unity 파일을 보존했다.

| 팩 | 결과 |
|---|---|
| BossyEnemy | [신규 FBX 36개](../../Assets/ExternalAssets/AnimationOnly/BossyEnemy/)와 각 파일·폴더의 [.meta](../../Assets/ExternalAssets/AnimationOnly/BossyEnemy.meta)를 로컬에 생성했다. ExternalAssets는 Git 제외 경로다. UE 5.8에서 복사본의 AnimSequence만 내보냈다. 공통 6개, InPlace 15개, RootMotion 15개다. Boss_Idle에서 생성한 Avatar를 나머지 35개가 참조한다. 대기·걷기·달리기 11개에 반복을 켰다. |
| SwordAnimsetPro | Animations 110개와 Retargeted 123개에서 AS_ElfSelena 접두사를 제외해 대조한 123개를 AnimTest에서 [AnimationOnly/SwordAnimsetPro](../../Assets/ExternalAssets/AnimationOnly/SwordAnimsetPro/)로 이동했다. FBX와 .meta 246개의 SHA-256이 이동 전과 같다. WoodCut은 기존 위치에 유지했다. 이동 전 122개에서 Humanoid 클립을 확인했고 Air_Attack_06_Anim.FBX는 AnimationClip이 로드되지 않았다. |

## 검증

- 자동 검사 통과. BossyEnemy 36개에서 유효한 Humanoid Avatar, 클립 이름·길이·곡선, 30fps를 확인했다. 원본 대비 피격 4개의 재생 시간 차이는 2ms 미만이다.
- Unity 임시 프리뷰 씬에서 ElfSelena에 36개를 적용해 각 한 주기를 평가했다. 제자리 이동 5종의 수평 변위는 0이고 루트 모션 걷기 4방향과 전진 달리기 방향을 확인했다. 달리기는 한 주기에 전방 2.293m 이동했다.

## 캐릭터 비교

[전신 비교 영상](evidence/humanoid-retarget/comparison.mp4) · [발 접지 확대 영상](evidence/humanoid-retarget/footwork.mp4)

Unity PreviewScene에서 왼쪽부터 PlayerModel_Raon, P09Builder의 Enemy_P09_Armor06_GreatSword, SKM_DKM_Full_Toon, SKM_DKF_Full_Toon을 촬영했다. 다크나이트 남녀 원본은 Generic이라 같은 FBX 복사본에서 만든 임시 Humanoid Avatar를 썼다. 각 클립마다 시각 복제본을 새로 만들고 30fps로 평가했다. 화면과 본 위치가 어긋난 초기 촬영은 제외하고 매 프레임 BakeMesh로 변형을 반영했다. P09의 별도 헤어는 프리뷰에서 머리 본에 연결했다.

| 시작 | 팩 | 클립 |
|---|---|---|
| 0.00초 | BossyEnemy | Boss_Idle 앞 2.5초 |
| 2.50초 | BossyEnemy | Boss_Walk_F_RM 2주기 |
| 4.90초 | BossyEnemy | Boss_Run_F_RM 2주기 |
| 6.77초 | BossyEnemy | Boss_Attack_SwingAndSlam_InP |
| 13.50초 | BossyEnemy | Boss_ReactionHit_F |
| 14.80초 | SwordAnimsetPro | Idle_Anim |
| 16.97초 | SwordAnimsetPro | Attack_Combo_01_Anim |
| 20.00초 | SwordAnimsetPro | Attack_Combo_01_04_Anim |

각 발목이 동작 중 최저점에서 2.5cm 이내인 연속 3프레임 이상 구간의 시작과 끝을 비교했다. 관측한 최대 수평 변위는 걷기 6.4cm, 달리기 7.9cm다. 뒤꿈치가 들리는 구간을 포함할 수 있어 발바닥 미끄러짐의 직접 측정값으로 쓰지 않는다.

전신 영상 657프레임과 접지 영상 128프레임의 디코딩을 확인했다. 네 모델 모두 대표 8개 동작에서 뚜렷한 관절 반전은 보이지 않았다. 18.7초 부근 깊은 돌진에서 Raon 옷자락과 다크나이트 허리 장식이 바닥에 닿아 보이고 P09는 허리 갑옷과 허벅지가 가까워진다. 실제 플레이 연결과 빌드는 수행하지 않았다. 장비 부착, 손잡이 접촉, 의상 물리, 클립 간 전환과 실제 지형 접지는 사용자 테스트 대기다.
