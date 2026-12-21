# P09 상위 창병

[레벨·등급 정책](../../Assets/docs/LEVEL_GRADE_COMBAT_BALANCE_POLICY.md)과 [제작표](../../Assets/10.Datas/Actor/P09Progression/P09Progression.json)를 따른다. [일반 창병](../../Assets/10.Datas/Actor/HumanoidSpear/Enemy_Field_Spear_001.asset)은 레벨 3으로 유지한다. 기존 상위 창병은 제작표와 생성 폴더 양쪽에서 발견되지 않았다.

| 방어구 | 레벨 | 등급 | 무기 단계와 재질 |
|---|---|---|---|
| 06 | 10 | 일반 | 2 동색 |
| 07 | 15 | 일반 | 3 은청색 |
| 08 | 20 | 정예 | 3 은청색 |
| 09 | 25 | 정예 | 4 청색 |
| 10 | 30 | 정예 | 4 청색 |
| 11 | 40 | 정예 | 5 금색 |
| 12 | 50 | 정예 | 5 금색 |

일반 창병은 1단계 철제 창을 쓴다. 일반과 정예는 공격 8개를 공유한다. 월드 배치와 드롭 아이템은 변경하지 않았다.

## 창 모델과 리그

Astra가 Blender 5.2.2 MCP와 ImageGen으로 제작한 [원본·스크립트](../../ArtSource/P09Spears/)와 [Unity 모델](../../Assets/08.Models/P09Spears/)을 보존한다. [정면](../../ArtSource/P09Spears/Front.png) · [측면](../../ArtSource/P09Spears/Side.png) · [후면](../../ArtSource/P09Spears/Back.png). 1,384~2,512삼각형, 단계별 단일 메시와 URP Lit 재질, 공통 알베도와 선형 금속·매끄러움 마스크를 쓴다. 별도 LOD는 제작하지 않았다.

[Unity 스킨 생성 본문](../../ArtSource/P09Spears/BindSkin.cs.txt)은 2m FBX의 길이를 기존 창의 양 끝에 맞추고 원본 본 3개의 바인드 포즈와 축별 가중치를 이식한다. 기존 MainWeapon 판정을 보존해 날개 장식이 공격 범위를 늘리지 않는다. 원본에 없는 상위 갑옷은 동급 대검병에서 그룹 단위로 가져와 하위 망토까지 본 경로를 재연결한다.

## 발급과 확인

[P09ProgressionBuilder](../../Assets/02.Scripts/Editor/P09Builder/P09ProgressionBuilder.cs)의 `BuildRole("Spear")`와 `CaptureRolePortraits("Spear")`를 사용한다. 전체 검사는 변경 전부터 Armor06 궁수의 Vital.MaxPoise 계산값 불일치로 중단됐다. 기존 병종은 재베이크하지 않는다.

정의 저장 전에 원본 참조를 분리하고 복제본을 먼저 만든 뒤 정의를 생성한다. Unity 편집 모드에서 창병 7종 발급과 장비 교체 후 재실행 검사 통과. 스탯·강인도·무기 메시·재질·갑옷·모션·DB를 검사했다. 원본 창병 능력치 변경 없음. 별도 파일 검사에서도 정의·프리팹 양방향 참조와 DB·도감·초상화·무기 메시·재질 GUID 49건 일치.

실제 프리팹의 Unity 미리보기 [달리기](evidence/p09-spear/equippedoverview.png) · [방어](evidence/p09-spear/guardoverview.png). 비교용 교체 전 임시 착장 [달리기](evidence/p09-spear/roverview.png) · [방어](evidence/p09-spear/overview.png)는 별도 망토를 제외했다. 도감은 달리기 포즈를 고정해 촬영했다.

8프리팹 × 공격 8클립 × 클립당 9시점에서 스킨을 평가했다. 창끝 중심과 기존 끝 판정의 최대 차이는 0.04mm다. 원본 대비 중지 첫 마디에서 무기 표면까지 거리가 오른손 최대 10.45mm, 왼손 최대 12.35mm 증가했다. 실제 접촉과 타격 성공은 판정하지 않았다.

발급 후 [전투 테스트 창](../../Assets/02.Scripts/Tool/Editor/CombatTestSessionWindow.cs)을 다시 열고 레벨별 P09 적용 후 단일 적 Spear를 선택한다. 근거리 횡베기와 원거리 찌르기에서 양손과 창의 위치, 타격 시점, 장비 구분을 확인한다. 혼합 그룹 7명이 겹치지 않고 등장하는지 확인한다. 플레이와 미술 품질은 사용자 테스트 대기.
