# 화린과 야월의 양날도끼 이식

## 현재 상태

2026-12-28 본편에 적용했다. 실제 플레이 검증은 야월로 진행했다. 손맛, 두 손 파지와 발 접지, 소리, 어지러움, 난이도는 사용자 테스트 대기다. 모든 인수 조건을 통과한 상태는 아니다.

- 변경 전에는 PlayerActor 입력이 Attack·Charge·Guard를 거쳐 AbilitySet의 공격과 motionKey를 찾고 모델의 MotionSet에서 충돌, 연계 창과 다음 입력을 처리했다. 옛 약공격 9타의 원본 피해 합 709와 클립 길이 8.13234초로 계산한 기준은 초당 87.18이다. 방어·경직·배속과 조기 연계를 포함한 실측값은 없다.
- 이 경로를 유지하고 두 정의에서 AbilitySet_AxeArts, PlayerGuard_Axe, AxeWeight를 참조한다. 모델에서 Axe_PlayerMotions와 Axe_WeaponMotions를 쓴다. 여화가 사용하는 옛 세트와 몬스터의 구매 클립은 유지했다. 웹의 dress 최종값을 사용했다. 클립 구간과 속도 곡선은 모션에, 피해와 반응은 Ability에 둔다.
- 세 번 베기, 공중 찍기, 방어 반격, 휩쓸기, 걸으며 돌기와 세 단계 내려찍기, 탈진을 연결했다. 한 바퀴에 한 번씩 적을 기록한다. 낮은 프레임에서도 주기 경계를 나눠 반경 전체를 검사하므로 실제 날이 닿는 각도보다 먼저 맞을 수 있다. 자세 진입 0.18초와 준비 0.235294초 뒤부터 숨을 쓴다. 다른 무기의 스태미나를 쓰지 않는다.
- 화린과 야월은 낙일에 동일한 Hwarin_SolarFall 클립과 UltimateSequence_Hwarin을 쓴다. 두 캐릭터 모두 [원래 전투 장소에서 시전한다](../reviews/WebGameCombatFeedback.md). 원래의 카메라와 자루 불길을 살리기 위해 웹의 앞부분 생략을 적용하지 않았다. 네 번 회전 타격 후 8m 충격을 준다. Hwarin_SolarImpact에 불기둥 11개가 들어 있다.
- 반달 가르기는 실제 무기 소켓의 부모·조준 제약을 잠시 풀고 복귀 때 복원한다. 쌍아는 이동 방향과 표적을 구분한다. 갑옷 부수기는 날 끝으로 당기고 8초간 15% 추가 피해를 적용한다. 대지 가르기는 시전 지점을 보관한다. 끌어걸기에는 지형 검사와 KCC 밀림을 사용한다. 수레바퀴는 이동 중 조향을 허용한다.
- 기존 MotionEvent와 풀, 선 렌더러를 결합했다. 바람의 음높이는 단에 따라 바뀐다. 웹의 음원별 다중 합성과 갑옷 파편·균열의 시각적 재현은 미완이다. 작은 적을 당기는 동안 날 끝 고정과 보스 앞 충돌 여유는 추가 확인이 필요하다.

## 튕김 판정

방어 불가가 우선한다. 아래 예는 Assets/10.Datas/Ability/Actor의 공격 단계에 설정된 반응이다. 한 공격 안에서도 단계가 다를 수 있다.

| AttackReactionType | 처리 | 실제 단계 예 |
| --- | --- | --- |
| None, Light, Hit | 2단 이상, 숨 +0.12 | GriffinBoss_Claw의 Light, Humanoid_DoubleAxeAttackData_01_Attack_1과 Monster_Hwarin_04_Attack_4의 Hit |
| Heavy, KnockBack | 근접은 3단에서 숨이 0.4보다 클 때 0.4 소비 | ForestWarden_Eruption의 Heavy, Monster_Hwarin_01_Attack_1의 KnockBack |
| 위 두 행의 투사체 | 2단 이상, 숨 +0.12, 근접 보복 제외 | IsProjectile로 판단 |
| Stun, Pull, Airborne, Knockdown, Grab | 튕기지 않음 | Monster_Hwarin_03_Attack_3의 Airborne, BossDarkKnight_Slam의 Knockdown, Monster_Hwarin_12_Skill_3의 Grab |

성공하면 무적 처리로 가드·완벽 회피 보상 경로를 건너뛴다. 웹처럼 게이지 4를 주며 벽 너머가 아닌 4m 미만 근접 공격자에게는 일반 40 또는 강한 70의 반격 단계가 있다.

## 저장과 성장

화린의 Honoka 노드 ID와 기술 ID를 보존했다. 무료 노드 FourthCrash와 FinalCollapse는 2단·3단 내려찍기 안내로 바꿔 회수할 유료 점수가 없다. ⑨의 장착·이행 경로와 일반 기술의 게이지 무소모 방식을 사용하며 기술별 대기 시간은 웹을 따랐다.

| 기존 ID | 표시 | 초 | 성장 |
| --- | --- | --- | --- |
| Player.DoubleAxe.Cleave | 반달 가르기 | 6 | 숙련 |
| Player.DoubleAxe.TwinFang | 쌍아 | 8 | 피해 |
| Player.DoubleAxe.Crush | 갑옷 부수기 | 9 | 무력화와 대기 시간 |
| Player.DoubleAxe.Sundering | 대지 가르기 | 14 | 피해 |
| Player.DoubleAxe.Ability | 끌어걸기 | 10 | 기본 해금 |
| Player.Hwarin.Inferno | 수레바퀴 | 15 | 기본 해금 |
| Player.DoubleAxe.Ultimate | 낙일 | 오의 | 기존 오의 연결 |

야월은 종전 대검의 Moon, Cross, Fracture, Ruin, Plough, Roar와 FinalArt를 위 순서로 이행한다. 저장 파일을 직접 편집하지 않는다.

## 검증 기록

- Unity EditMode 세 묶음 142개 중 138개 통과. SignatureAbilityDataTests에서 대검·채찍 조회, 리안 단계 수, 세라 컷인 수, 공용 Default 오의 해시 네 검사가 실패했다. 대상 밖 원본과 기대값은 수정하지 않았다. 회전 시간 분할 30·60·2fps, 튕김 경계, 네 칸 조합 15가지와 합성 저장 반복 이행, 출전 모델의 실제 모션 연결을 검사했다.
- RiverBasin4km 격리 새 게임과 기존 슬롯 복사본에서 야월을 해금해 교대했다. 실제 장착 후 약공격, 짧은 강공격, 1·2·3단과 탈진, 기술 여섯과 낙일을 실행했다. 방패 적 무리와 BossShrineGuardian을 배치했다. 반달 가르기에서 손과 무기 사이 최대 4.30m, 복귀 0m, 도중 대시에서도 조준 제약 복구를 확인했다. 야월의 낙일은 위치를 유지하며 약 7.7초 후 끝났다.
- 플레이어 피격 경로에 Hit와 Heavy를 주입해 2단 숨 +0.12, 3단 −0.4와 피해 무효를 확인했다. 실제 날아오는 화살을 맞아 본 결과는 없다. 가상 패드 진단 중 장치 획득 누락으로 난 예외는 진단 코드 수정 뒤 재실행 시 사라졌다.
- 웹 전체 검사와 영상 대조, 공격별 실제 DPS 순위, 비탈·절벽·벽·계단, 적 사망·빗나감과 모든 중단 조합, 동료 실전, 실제 강화가 투자된 옛 야월 세이브, 물리 입력 장치와 재지정, 모든 기술의 측면 프레임 검수는 남아 있다. 웹의 상대 목표는 약공격 1, 1단 1.06, 2단 1.16, 3단 1.23, 기술 1.41, 탈진 반복 0.69다.


### 마지막 수정 검증

수레바퀴가 끌어걸기와 같은 재사용 그룹을 참조하던 문제를 수정하고, 패드 조합 입력에서 강공격 액션만 취소될 때 원래 버튼의 해제까지 추적했다. 쌍아로 1단을 유지할 때 2단으로 상승하던 계산도 고쳤다. 이빨과 사슬 충격, 균열의 범위 안에서도 벽이 가로막은 대상을 제외한다.

- 최종 Unity 컴파일 오류 0건. CharacterSkillProgressionServiceTests와 PlayerCombatAbilityDataViewTests 두 묶음은 새 검사 포함 112/112 통과했다. 앞서 실패한 SignatureAbilityDataTests 네 건은 재실행하지 않았다.
- RiverBasin4km 야월 가상 패드에서 3단 진입 4.94초, 쌍아 5.15초, 3단 재개 6.19초, 해제 후 Release.02 7.91초를 확인했다. 별도 실행에서 쌍아 도중 5.78초에 놓으면 6.51초에 대기로 돌아왔다. 기본 장착의 끌어걸기와 수레바퀴는 2.6초 간격으로 둘 다 발동했다. 마지막 격리 플레이에서 새 오류 0건, 들꽃 렌더러의 LODGroup 중복 등 경고가 있었다.
- 공용 코드에서 입력 유지, 공격·차지 전환, 자세 데이터 조회, 동료 판단, MotionEvent, 피해 증폭, 소켓 조회, 오의의 현장 시전 허용을 연결했다. 저장은 기존 이행 서비스를 쓴다. 플레이를 종료하고 Unity 사용권을 반납했다.

