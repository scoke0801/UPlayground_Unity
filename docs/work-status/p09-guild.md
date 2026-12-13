# P09 직업별 장비 12종

[착용 사진 비교](../P09Guild/index.html) · [문장 원단](../../Assets/08.Models/Equipment/P09Guild/GuildFabric.png) · [Blender 앞뒤 비교](../../ArtSource/P09Guild/Preview.png)

## 불러오기

- P09Builder의 **프리셋 불러오기**에서 [P09Guild](../../Assets/10.Datas/Actor/P09Guild/)의 `P09_BuildPreset_<ID>.asset`을 선택한다. 사진 아래에 ID를 표기했다. 기존 NPC와 월드 배치는 유지했다.
- 외부 모델 장비 빌더에서 [P09_Guild.asset](../../Assets/10.Datas/Actor/P09Guild/P09_Guild.asset)을 열면 `Guild` 슬롯에서 전사·궁수·마법사·도적·귀족·상인 각 두 착장을 선택할 수 있다. [공통 모델과 개별 프리팹](../../Assets/03.Prefabs/Characters/ExternalModels/P09Guild/)은 같은 슬롯을 공유한다.
- 남성 표준 체형과 남성 NPC 모션 세트를 사용한다. 역할은 외형 구분이다. 전투 능력·무기·인벤토리 아이템은 추가하지 않았다.

## 제작 및 검증

기존 P09 r02 장비 라이브러리의 얼굴·머리·상의·팔·허리·하의·신발에 신규 상체 장비를 결합했다. [Astra 제작 원본](../../ArtSource/P09Guild/Guild.blend)과 [모델링 스크립트](../../ArtSource/P09Guild/build.py), [내장 ImageGen 프롬프트](../../ArtSource/P09Guild/prompt.txt)를 보존했다. Blender MCP에서 모델링과 형태 확인 후 저장 API 호출 도중 Blender가 종료돼 동일 스크립트를 백그라운드로 실행해 저장했다. 작업 전 디스크 원본은 유지했으며 종료 전 메모리 상태는 확인하지 못했다.

- [FBX 재임포트](../../ArtSource/P09Guild/roundtrip.json)에서 12개 메시, 109본 리그, 재질 4슬롯, UV·웨이트와 크기를 확인했다. 개별 신규 장비는 4,512~7,608삼각형이다.
- [Unity 연결](../../ArtSource/P09Guild/assemble.csx)에서 장비용 본을 5개로 줄이고 원본 모델의 바인드 포즈에 맞췄다. [프리셋 생성](../../ArtSource/P09Guild/presets.csx)과 [촬영](../../ArtSource/P09Guild/capture.csx)에서 프리셋 유효성, 슬롯 선택, 활성 렌더러 8개와 재질을 확인했다.
- 대기·달리기·웅크리기 클립 진행률 20·50·80%에서 신규 장비 정점의 로컬 표시 범위를 검사했다. 12종 108표본 통과. 이 검사는 피부 관통이나 움직임의 자연스러움을 판정하지 않는다.
- 실제 TPS 거리에서 앞뒤 실루엣, 달릴 때 어깨·목·망토 관통 및 미술 품질은 **사용자 테스트 대기**다. Player·Addressables 빌드는 미수행이다.

기존 Git 제외 설정이 제작 원본과 Unity 에셋 경로에 적용된다. 다른 작업 환경에 옮길 때 위 세 Unity 폴더와 동명 폴더 메타, ArtSource/P09Guild 및 원본 P09 r02 의존성이 필요하다.
