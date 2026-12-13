# P09 직업별 의상과 천의 주름

## 현재 상태

전사·궁수·마법사·도적·귀족·상인 각 두 벌, 남성 표준 체형용이다. [초기 제작본](p09-guild.md) 이후 직업마다 다른 기본 재단을 골랐고 이번에는 사용자가 표시한 부분의 두께, 당김과 늘어짐을 다시 조형했다. 몸에 밀착되는 주름은 스키닝으로 움직인다. 실시간 천 시뮬레이션은 사용하지 않았다. 전투 능력, 장비 수치, NPC 배치는 그대로다.

[Unity 정면·상세 전후 비교와 후면·달리기·무채색](../P09Atelier/index.html)에서 사진을 누르면 확대된다. 이번 사진은 60장이다. 정면과 상세는 같은 화각으로 찍은 이전 사진 24장을 함께 실었다. 확대 상태에서 화살표로 착장을 바꿀 수 있다.

| 직업 | A | B |
|---|---|---|
| 전사 | 잠금핀에서 바깥팔로 처지는 망토 | 털끝의 길이와 결이 엇갈리는 모피 |
| 궁수 | 목 뒤로 접히는 두건과 턱 아래로 늘어지는 숄 | 어깨 위에서 두 겹으로 퍼지는 반망토 |
| 마법사 | 휘어진 펠트 모자, 늘어진 스톨과 사슬 | 낮게 접은 숄과 양옆으로 흐르는 안감 |
| 도적 | 얼굴선을 감싼 두건과 턱 주름 | 목 뒤에서 묶어 등으로 내린 머플러 |
| 귀족 | 눌린 삼각모와 가는 챙 장식 | 겹주름 깃과 옆구리에 모인 허리띠 |
| 상인 | 어깨를 따라 굽은 멜빵과 처진 앞치마 가슴판 | 폭이 다른 띠를 비스듬히 감은 터번 |

## 모델과 재질

- Astra가 Blender MCP의 임시 장면에서 조형하고 백그라운드에서 [착장](../../ArtSource/P09Atelier/Atelier.blend)과 [모자](../../ArtSource/P09Atelier/Headwear.blend)를 저장했다. [모델링](../../ArtSource/P09Atelier/build.py)과 [모자 제작](../../ArtSource/P09Atelier/Headwear.py)을 다시 실행하려면 프로젝트의 P09 남성 피팅 기준 파일 `ArtSource/P09JunWorkwear/SourceReference.blend`가 필요하다.
- [Blender 정면](../../ArtSource/P09Atelier/Front.png) · [후면](../../ArtSource/P09Atelier/Back.png) · [보폭](../../ArtSource/P09Atelier/Stride.png) · [모자 네 방향](../../ArtSource/P09Atelier/Headwear.png)은 기본 의상을 단색으로 둔 피팅이다. [FBX 재임포트](../../ArtSource/P09Atelier/roundtrip.json) · [모자 검사](../../ArtSource/P09Atelier/Headwear.json)에서 본과 원단 UV를 확인했다. 두 FBX는 각각 109본이다. 의상 12개는 175,840삼각형이며 개별 9,096~20,032삼각형이다. 마법사 모자는 9,372, 삼각모는 9,188삼각형이다. 모자를 포함하면 마법사 A가 24,120삼각형으로 가장 많다. 머리와 기본 복장의 비용은 별도다.
- [ImageGen 지시문](../../ArtSource/P09Atelier/prompt.txt)으로 [16칸 원단](../../Assets/08.Models/Equipment/P09Atelier/Atelier.png)의 넓은 광택과 강한 명암을 줄였다. [겹침 검사](../../ArtSource/P09Atelier/fold_light.py)는 정점마다 반경 5.8cm 안의 표면을 24방향으로 검사하고 두 번째 UV에 가림 정도를 저장한다. Unity에서 원단의 기본 자세를 기준으로 위를 향한 곳에 밝기를 더하고 아래로 접힌 곳에 그늘을 넣었다. [공유 재질](../../Assets/08.Models/Equipment/P09Atelier/Atelier.mat)이 이를 [밝기 표](../../Assets/08.Models/Equipment/P09Atelier/FoldLight.asset)로 읽어 가까운 겹의 안쪽을 어둡게 한다. 새 런타임 스크립트나 별도 재질 슬롯은 없다.

## P09Builder 연결과 검사

1. **프리셋 불러오기**에서 [P09Atelier](../../Assets/10.Datas/Actor/P09Atelier/)의 `P09_BuildPreset_<ID>.asset`을 고른다. 외부 모델 장비 빌더에서는 [P09_Atelier.asset](../../Assets/10.Datas/Actor/P09Atelier/P09_Atelier.asset)의 `Atelier` 슬롯에서 바꾼다. [공통 원본과 12개 파생 프리팹](../../Assets/03.Prefabs/Characters/ExternalModels/P09Atelier/)을 유지했다.
2. 기존 프로젝트에서 다시 적용할 때는 두 FBX를 모델 경로에 복사한 후 [메시 갱신](../../ArtSource/P09Atelier/refresh_cloth.csx) → [동작 범위 측정](../../ArtSource/P09Atelier/measure_cloth.csx) → [표시 범위 보정](../../ArtSource/P09Atelier/fit_cloth.csx) → [촬영](../../ArtSource/P09Atelier/capture.csx) 순으로 편집기에서 실행한다. 최초 생성용 assemble, presets는 재실행하지 않는다.
3. 첫 촬영에서 메시와 궁수 B의 본 정보가 즉시 반영되지 않았다. 기존 메시의 정점과 인덱스를 직접 갱신하고 파생 프리팹을 다시 임포트했다. 터번과 삼각모의 윗면에서 각각 누락되던 34삼각형도 Blender에서 미리 나눠 내보냈다. 최종 14개 메시 모두 Blender와 Unity의 삼각형 수가 일치한다. 이전 전달본의 59개 메타 파일과 프리셋, 파생 프리팹은 그대로다.
4. 공통 원본 두 곳에서 메시 14개와 재질을 대조했다. 프리셋 12개에서 외형, 모션, 선택 인덱스와 활성 렌더러가 일치한다. 모자는 마법사 A와 귀족 A에만 연결된다. 대기·달리기·웅크리기 진행률 20·50·80%에서 새 장비의 정점이 표시 범위 안에 드는지 108표본을 확인했다. 사진은 프리셋의 모델을 960×1280으로 촬영한 Unity 편집기 프리뷰다. [실측 범위](../../ArtSource/P09Atelier/bounds.txt) · [Unity 검사 기록](../../ArtSource/P09Atelier/drape.log)

## 사용자 테스트 대기

| ID | 시작 위치와 조작 | 기대 결과와 실패 기준 |
|---|---|---|
| 01 | HTML에서 정면과 상세를 선택하고 각 사진을 클릭한다. | 목, 어깨, 허리, 모자와 멜빵의 당김과 처짐이 자연스럽게 보이는지 확인한다. 관이나 판처럼 뻣뻣하게 보이면 해당 착장과 위치를 기록한다. |
| 02 | 사용 중인 TPS 테스트 씬에서 해당 외형을 입힌 NPC를 배치한 뒤 키보드와 마우스로 주변을 돌며 대기·달리기·웅크리기를 살핀다. | 뒤에서도 직업이 구별되고 머리·팔·허리와 자락이 눈에 띄게 관통하거나 사라지지 않아야 한다. |

궁수 B의 반망토는 자락 길이에 60~68mm 차이를 두고 겉감을 띄웠다. Blender에서 팔을 수평보다 82도 내린 자세부터 60도 올린 자세까지 13개 표본에서 두 겹의 교차가 없었다. 수평보다 70도 올리는 극단 자세에서는 어깨에 고정된 부분이 일부 겹쳤다. 실제 플레이에서 팔을 크게 드는 장면을 확인해야 한다.

공통 모델의 렌더러 67개 중 7~8개가 켜진다. 여러 NPC의 동시 생성 비용, 실제 플레이의 연속 동작과 미술 품질은 미판정이다. Player·Addressables 빌드는 실행하지 않았다. Git에서 제외되는 경로가 있어 전달본에는 같은 P09 구매 에셋과 빌더가 있는 환경에서 쓸 Unity 세 폴더와 메타, 제작 원본, 사진과 상대 경로 HTML을 함께 담았다.
