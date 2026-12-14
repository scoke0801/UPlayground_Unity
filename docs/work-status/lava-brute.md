# 용암 뿔마수 (LavaBrute)

기존 `LavaBrute` 등록과 GUID를 유지했다. 프리팹의 잘못된 ID `SakuraDragon`을 수정하고 프로필의 행동 데이터·트리·공격 세트를 연결했다. 승인된 골렘의 스컬프 메시와 툰 재질, 모델 배율 5와 렌더러 회전을 적용했다. Unity에서 뼈 순서와 메시, 회전, 렌더러 범위가 승인본과 일치했다. **씬 배치·스폰·전투 플레이는 사용자 테스트 대기.**

## 원본

Asset Store 무료 패키지 GolemMonster(Siuniaev). `Assets/ExternalAssets/Character/SiuniaevCharacters/02_Golem/`. 기본 자세 높이 약 5.4m, 폭 약 6m.

임포트하면서 제작자 재질 `Golem.mat`을 URP/Lit으로 덮어썼다(원본은 `Mobile/Unlit`, URP에서 분홍색). 원본 복구는 Asset Store 캐시의 패키지에서 다시 푼다.

같은 날 받은 Fantasy Monster 09는 [월식나방 5종](monster-toon-pair.md)으로 등록했다. 최초 임포트 시 패키지에 이름 없는 항목 2개가 있어 그 2개와 `Tool` 스크립트를 빼고 직접 풀었다. 재질 9개도 URP/Lit으로 덮어썼다.

## 클립 판별

자세표로 판별했다. [1](evidence/lava-brute/golem_poses0.png)(위부터 damage, die, fly, hit, hit2, idle, idle_action) · [2](evidence/lava-brute/golem_poses1.png)(jump, land, rage, sleep, sleep_end, sleep_start, walk)

| 용도 | 클립 | 재생 |
|---|---|---|
| 대기 | idle | 1.0배 |
| 걷기·달리기 | walk | 0.8배 |
| 피격·넉백·스턴 | damage | 1.0배 |
| 사망 | die | 0.6배 |
| 조우 포효 | rage | 1.0배 |
| 뿔 들이받기 | hit | 0~0.2초 0.3배, 이후 0.8배 |
| 팔 휘두르기 | hit2 | 0~0.133초 0.22배, 이후 0.8배 |

원본 공격은 0.2~0.3초 만에 닿아 피할 수 없으므로 예비 동작 구간만 느리게 했다.

## 전투 수치 (초안)

| 항목 | 뿔 들이받기 | 팔 휘두르기 |
|---|---|---|
| 판정 시각 | 0.71~0.88초 | 0.69~0.86초 |
| 판정 상자(폭·높이·깊이) | 3×3×4 | 6.4×3×3.6 |
| 피해 / 반응 | 30 / 넉백 | 20 / 강경직 |
| 최대 거리 / 쿨다운 | 5.0m / 5초 | 4.0m / 2.5초 |
| 전조 | 원형 | 없음 |

보스 등급, 체력 3000, 포이즈 90, 경험치 240. 브레이크 게이지는 숲지기 값을 복사했다. BT는 시작 지역 근접 몬스터용을 함께 쓴다.

## 에셋

- `Assets/10.Datas/Actor/DataBase/LavaBrute.asset` (ActorDatabase 등록)
- `Assets/10.Datas/Actor/Enemy/LavaBrute/` (모션 7종, MotionSet 매핑, Ability·Payload 2종, AbilitySet, BehaviorData, 능력치, 브레이크 게이지, 프로필)
- `Assets/03.Prefabs/Actor/Monster/Monster_LavaBrute.prefab`

`.gitignore`에 용암 뿔마수·월식나방의 정의와 전투 데이터, 프리팹 및 메타 파일 예외를 추가했다.

## 남은 일

- `AbilityDataValidator` 전수 검증: 용암 뿔마수 항목 오류 0, 경고 2(표시 아이콘 없음), 정보 2(이름 현지화 키 없음)
- `MonsterAbilitySetIntegrationTests`, `AbilityDataIntegrityTests`: 미실행(Editor가 Play Mode여서 시작하지 못함)
- 스폰, BT 공격 선택, 판정과 외형의 일치, 걷기 발 미끄러짐, 카메라 구도: 사용자 테스트 대기
- 도약 내려찍기(jump·fly·land) 공격, 페이즈 전환: 미구현
- 월드 배치와 조우 설계: 미정
