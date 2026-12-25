# 여성 01 r03 사례

저장소 루트 기준이다. 현재 선택형 에셋과 사진은 `docs/work-status/p09-silk.md`의 **여성 01 r03 적용**에서 연다. 실제 스폰에는 기존 병사가 유지됐다. 아래 수치·경로는 예시이며 새 대상에서 다시 측정한다.

## 원화와 생성

- 기존 인게임 정면과 사선은 `docs/work-status/evidence/p09-silk/game/index.html#media=Staff_F_0_2.jpg`, `docs/work-status/evidence/p09-silk/game/index.html#media=Staff_F_32_2.jpg`다. 갈색 머리와 청록색 홍채는 촬영용 설정이다. 실제 원본 병사는 초록 머리에 투구를 착용한다.
- 로컬 `ArtSource/P09Silk/Face/`의 `Female01_Concept_r01.png`가 원화다. `Female01_Tripo_r01/sheet.png`는 비교용이고 실제 입력은 같은 폴더의 개별 4장이다.

~~~powershell
& .claude/skills/uplayground-p09-builder-tripo/scripts/Test-Views.ps1 -Folder ArtSource/P09Silk/Face/Female01_Tripo_r01
~~~

- 당시 Tripo Smart Mesh P2에서 사각형 12,000개 목표와 표준 텍스처를 요청했다. 작업 ID는 `01a29867-4ff6-7c19-8b8a-739a0d4b7e2a`다. 원본 Face.glb는 Blender에서 23,518삼각형, 목을 연결한 Unity 메시는 20,360정점·23,865삼각형이었다. 입력 목표와 실측을 구분한다.

## 로컬 사본과 Unity 정본

| 단계 | ArtSource/P09Silk/Face 아래 | 확인점 |
|---|---|---|
| 첫 조립 | Female01_Tripo_r01/assemble.py | Hair_09, Fem_Armor_006, 앞머리와 목 높이 |
| 톤 | Female01_Tone_r02/tone.py | 얼굴과 목의 색 차이를 줄였으나 경계가 남음 |
| 목 접합 | Female01_Neck_r03/join_neck.py | 두상 65점과 목 16점 사이에 65점 고리 추가 |
| 정적 검수 | Female01_Neck_r03/Unity/prepare.py, capture.csx | 피부색과 목 UV, 임시 메시로 조명 대조 |
| 프리팹 | Female01_Neck_r03/Production/create.csx, validate.csx, capture.csx | 에셋 생성, 빌더 확인, 실제 프리팹 촬영 |

ArtSource는 Git 제외 경로다. 이 스크립트들은 여성 01 경로와 생성 조건을 담은 기록이다. 재실행 전 대상·출력 경로와 기존 파일을 확인한다. 원본이 없으면 해당 재생성만 보류하고 다음 Unity 에셋으로 확인한다.

- `Assets/10.Datas/Actor/P09Silk/Female01_R03/`의 `P09_Female01_R03_Face.asset`, `P09_Female01_R03_BuildPreset.asset`, `P09_Female01_R03_Head.asset` 및 피팅 메시 15개. 얼굴 슬롯 3개를 같은 얼굴로 교체한다. 얼굴 피부·홍채·표정 고정, 기존 표정 36종 미이식.
- `Assets/04.Images/Character/P09Silk/Face/Female01_R03/`의 PNG와 lilToon 재질. 기존 피부 UV 전용 마스크와 범프를 그대로 이식하지 않았다.
- `Assets/03.Prefabs/Characters/Enemy/Armor_06/Enemy_P09_Armor06_Staff_F/Enemy_P09_Armor06_Staff_F_SilkR03.prefab`가 파생 프리팹이다. `docs/work-status/evidence/p09-silk/r03/index.html`의 Prefab, Builder, Turn, Up, Idle 사진을 비교한다. 물리 설정 2종별 상의 12종 검사는 참조 확인이다. 전 조합의 시각·Play 검증과 구분한다.
