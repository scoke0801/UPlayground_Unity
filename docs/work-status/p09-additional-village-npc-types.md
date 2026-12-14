# P09Builder 신규 조형 NPC 타입 작업 상태

## 현재 상태

- 엘프 포함 6종의 Blender 조형과 FBX 왕복 검사를 마쳤다. [설계](../../Assets/docs/design/npc/P09_ADDITIONAL_VILLAGE_NPC_TYPES.md) · [NPC 위키](../wiki/npc.md)
- [정면 비교](evidence/p09-village/Blender.jpg) · [후면 비교](evidence/p09-village/BlenderBack.jpg) · [얼굴과 자수](evidence/p09-village/Faces.jpg) · [엘프 귀 근접](evidence/p09-village/Elf.jpg)
- [어린이·고령 주민·엘프 근접 비교](evidence/p09-village/Trio.jpg) · [눈 감기·발음·웃는 표정](evidence/p09-village/Expression.jpg). Blender에서 표정 키를 확인하고 마을에서 [어린이](evidence/p09-village/GameChild.jpg) · [고령 주민](evidence/p09-village/GameElder.jpg) · [엘프](evidence/p09-village/GameElf.jpg)를 다시 촬영했다.
- [P09Builder 프리셋](../../Assets/10.Datas/Actor/P09Village/) 6개와 [외형 프리팹](../../Assets/03.Prefabs/Characters/ExternalModels/P09Village/) 6개를 연결했다. 얼굴 보정 후 Unity에서 `config.Validate()`와 `ExternalCharacterAssembler.ValidateSource()`를 모두 통과했다. 최종 미술은 사용자 테스트 대기다. 마을에 상시 등장하는 주민이나 일과는 추가하지 않았다.

## 설계 근거와 검증 범위

- 기존 P09 외형 설계에 기록된 노년 조형과 미아 NPC 데이터를 대조했다. `CharacterBuildConfig`, `ExternalCharacterAssembler`, `P09FaceMeshProfileSO`, `NpcActorTemplate`에서 외부 Humanoid 입력과 기본 캡슐 조건을 확인했다.

## 조형과 내보내기

P09 구매 원본을 불러온 [기준 리그](../../ArtSource/P09JunWorkwear/SourceReference.blend)를 Blender MCP 5.2.2의 별도 장면에서 복제했다. [조형 스크립트](../../ArtSource/P09Village/sculpt.py)에서 관절·몸통·얼굴·의상의 비율을 함께 바꾸고 어깨 천과 귀고리를 조형했다. 머리카락은 Head에 고정했다. Astra 아티스트가 제작한 ImageGen [원단](../../ArtSource/P09Village/Weave.png)과 [생성 지시문](../../ArtSource/P09Village/prompt.txt)을 보관했다. 여섯 자수 무늬는 3열 2행 UV로 나눈다.

- 어린이는 기본 얼굴에 섞어 둔 미소를 제거하고 볼과 코의 굴곡을 완화했다. 눈을 감거나 웃을 때 속눈썹이 뭉치지 않도록 위아래 폭과 눈꼬리 곡률을 조정했다. [FBX 검사](../../ArtSource/P09Village/check.py)에서 한쪽 눈을 감을 때 반대쪽 정점이 제자리를 유지하고 양쪽 변형의 합이 동시 눈 감기와 일치하는지 확인했다.
- [FBX 표정 비교](evidence/p09-village/ChildBlink.jpg)와 [마을 인게임 비교](evidence/p09-village/GameBlink.jpg)는 기본, 눈 감기 55%, 눈 감기 100%와 미소 72%, 웃는 눈 100%와 미소 72% 순이다. 격리 Play에서 같은 대화 자세의 프리팹 네 개에 각각 표정 키를 지정해 촬영했다. 자동 눈 깜박임의 주기나 대사와의 동기화는 검수하지 않았다.
- 고령 주민은 덧붙인 긴 수염을 제거했다. P09의 `Male_FacialHair_06`과 원본 베이스 맵을 사용하고 입·턱에 맞춰 간격을 조절했다. 얼굴과 수염의 `Lip_aa`를 동시에 82%로 지정해 발음할 때의 윤곽을 확인했다.
- 엘프는 별도 귀 메시를 제거했다. `Female_Face_02` 안에서 양쪽 귓바퀴 끝만 늘리고 귀고리를 귓불로 옮겼다. 귀와 얼굴은 동일한 피부 재질을 쓴다. 엘프 스킨 수는 9개에서 8개로 줄었다.

| 체형과 Blender 원본 | FBX | 높이(m) | 삼각형 |
|---|---|---:|---:|
| [어린이](../../ArtSource/P09Village/Child.blend) | [Child](../../Assets/08.Models/P09Village/Child.fbx) | 1.112 | 27,559 |
| [중년](../../ArtSource/P09Village/Baker.blend) | [Baker](../../Assets/08.Models/P09Village/Baker.fbx) | 1.614 | 29,843 |
| [다부진 성인](../../ArtSource/P09Village/Stocky.blend) | [Stocky](../../Assets/08.Models/P09Village/Stocky.fbx) | 1.396 | 31,715 |
| [장신 성인](../../ArtSource/P09Village/Tall.blend) | [Tall](../../Assets/08.Models/P09Village/Tall.fbx) | 1.851 | 31,189 |
| [고령 주민](../../ArtSource/P09Village/Elder.blend) | [Elder](../../Assets/08.Models/P09Village/Elder.fbx) | 1.470 | 29,220 |
| [엘프](../../ArtSource/P09Village/Elf.blend) | [Elf](../../Assets/08.Models/P09Village/Elf.fbx) | 1.688 | 30,528 |

[FBX 검사](../../ArtSource/P09Village/check.py)에서 Unity 폴더 파일과 제작본의 바이트 일치, 체형별 본 109개, UV와 정점 웨이트, 기본형 포함 얼굴 키 37개를 확인했다. [검사 결과](../../ArtSource/P09Village/roundtrip.json)에서 떠 있는 정점과 퇴화면은 각각 0개다. 일부 머리와 상의에 세 면 이상이 공유하는 모서리가 남는다. [높이·메시·재질 수](../../ArtSource/P09Village/inspection.json)는 Blender 재임포트 기준이다. 최종 원본과 FBX·텍스처·메타는 로컬 Git 제외 경로에 있다.

Blender에서는 팔을 내린 자세를 사용했다. 중년·다부진 주민의 어깨 보호대와 숄이 겹치는 부분, 고령 주민의 얼굴 나이 표현은 근접 검수 대상이다. 열려 있던 Blender에서 제작용 임시 장면을 정리하고 기존 Scene의 카메라·조명·큐브를 보존했다.

Unity 편집 모드에서 [임포트](../../ArtSource/P09Village/import.csx)와 [외형·프리셋 생성](../../ArtSource/P09Village/assemble.csx)을 실행했다. 원단은 1536×1024 크기를 유지했다. 원단과 귀고리에 별도 재질을 쓰며 피부·머리·수염·눈·옷은 P09 재질을 사용한다.

## 인게임 검수 방식

RiverBasin4km에서 라온으로 격리 저장을 사용했다. [촬영](../../ArtSource/P09Village/game.csx)과 [동작 측정](../../ArtSource/P09Village/motion.csx)에는 직접 시작한 Ready 상태 세션의 ID를 넣는다. 프리셋의 외형을 마을 바닥에 임시로 세우고 연결된 MotionSet 슬롯의 첫 클립을 PlayableGraph로 평가한다. TPS 정면은 플레이 카메라의 현재 구도를 사용한다. 나머지 화면은 같은 카메라를 촬영 동안만 이동한다. 촬영 후 인스턴스와 그래프를 제거하고 원래 카메라로 복귀한다.

- [실제 TPS 거리](evidence/p09-village/GameFront.jpg) · [후면](evidence/p09-village/GameBack.jpg) · [걷기](evidence/p09-village/GameWalk.jpg) · [착석 자세](evidence/p09-village/GameSit.jpg)
- [대화 동작 앞 세 명](evidence/p09-village/GameClose.jpg) · [뒤 세 명](evidence/p09-village/GameCloseB.jpg) · [엘프 근접](evidence/p09-village/GameElf.jpg)
- [편집 모드 정면](evidence/p09-village/Unity.jpg) · [후면](evidence/p09-village/UnityBack.jpg) · [엘프](evidence/p09-village/UnityElf.jpg) · [프리뷰 검사](../../ArtSource/P09Village/capture.csx)

## 발견과 수정

- [수정 전 손](evidence/p09-village/BeforeHands.jpg)에서 어린이의 손가락이 늘어졌다. 부모 본의 끝점을 옮기면 자식 본의 시작점도 따라갔다. 전체 관절의 원래 좌표를 먼저 복사해 각 본에 한 번씩만 비율을 적용했다. 어린이 검지 첫 관절 간격은 29.8cm에서 2.2cm로 줄었다. FBX 재임포트 검사에 양팔과 검지 관절 길이 검사를 추가했다.
- [발 길이 수정 전 측정](../../ArtSource/P09Village/before-sole.log)에서 중년 주민의 걷기 도중 장화가 기준면을 41.2mm 침범했다. 몸통에 적용한 두께 비율이 장화에도 적용됐다. 발목 아래의 앞뒤 길이를 다리 비율에 맞추고 종아리에서 몸통 비율로 부드럽게 연결했다.

## 수정 후 판정

어린이 표정 보정 후 격리 Play `20261213_144627_857`에서 [눈을 감을 때 코와 볼에 밝은 띠가 나타나는 현상](evidence/p09-village/BeforeNormals.jpg)을 발견했다. 어린이 FBX만 P09 원본처럼 표정 키별 노멀 계산을 끄고 기본 얼굴 노멀을 유지했다. Unity에서 표정 키 36개와 Humanoid 연결을 다시 확인했다. 격리 Play `20261213_145023_314`에서 [같은 구도로 재촬영](evidence/p09-village/GameBlink.jpg)해 밝은 띠가 사라진 것을 확인했다. 두 촬영의 날씨는 서로 다르다. 최종 촬영 표식 29 이후 오류와 경고는 0건이었다. 월드 로딩 중에는 기존 지형 오류가 다시 발생했다.

얼굴 수정 후 격리 Play `20261213_134700_852`에서 대기·걷기·대화·의자 앉기 4개 슬롯을 체형마다 두 주기씩 재검사했다. 주기당 12회씩 총 576개 자세를 평가했다. 다리 스킨은 매번, 전체 스킨은 세 번에 한 번씩 메시를 구워 검사했다. 아래 값은 [최종 측정 로그](../../ArtSource/P09Village/motion.log)에서 다리 스킨의 가장 낮은 정점을 모델 원점 높이와 비교한 값이다. 음수는 기준면 아래를 뜻한다.

| 체형 | 수정 전 걷기(mm) | 수정 후 걷기(mm) |
|---|---:|---:|
| 어린이 | 0.5~8.1 | 0.5~8.1 |
| 중년 | -41.2~1.0 | -0.1~10.0 |
| 다부진 성인 | -6.9~5.6 | -0.1~8.7 |
| 장신 성인 | 0.1~28.4 | 0.1~19.5 |
| 고령 주민 | 0.0~14.2 | 0.0~14.2 |
| 엘프 | 0.1~24.6 | 0.1~17.5 |

- 대기 시 기준면과 차이는 최대 0.5mm다. 대화·착석에서는 최대 12.5mm 아래로 내려간다. 실제 지면 높이에 맞춘 발 보정과 의자 접촉은 측정하지 않았다.
- 얼굴 수정 전 `20261213_131329_251` [실시간 걷기](../../ArtSource/P09Village/realtime.csx)에서 6명을 함께 3.015초 재생했다. [54프레임 기록](../../ArtSource/P09Village/realtime.log)에서 왼발 본의 앞뒤 이동 범위는 어린이 0.460m, 장신 성인 0.859m였다. 루트는 고정했다. 경로 이동이나 보행 속도는 검사 범위에 포함되지 않는다.
- TPS 거리에서 어린이와 다부진 성인은 머리 비율과 어깨 폭으로 구분된다. 근접 화면에서 고령 주민의 원본 수염은 흰 머리보다 짙은 갈색이다. 엘프 귀는 얼굴 피부색과 이어지며 땋은 머리 옆에 끝이 살짝 드러난다. 촬영한 화면에서 팔과 손가락의 비정상적인 늘어짐, 귀 분리, 누락된 재질은 보이지 않았다. 어깨 장식의 일부는 숄에 가려진다.
- 월드 로딩 중 이전에도 발생한 오류 1건(`Terrain_1_4의 나무 원본이 ID 표와 다릅니다.`)이 있었다. 표식 8 이후 촬영과 동작 검사 구간에는 새 오류 0건, 경고 1건이 있었다. 콘솔에 그래픽 버퍼 부족과 출처 미상의 스크립트 누락 등이 남았으나 해당 경고 한 건과의 대응은 확정하지 못했다. 6종의 외형 프리팹 검사에서는 누락 스크립트가 없었다. 지형은 수정하지 않았다. 격리 세션 종료와 편집 모드 복귀를 확인했다.
- 지정한 Unity 파일 23개와 메타, 가이드의 준비표 해시가 일치했다. 로컬 제작 파일은 약 26.7MB, Unity 에셋과 메타는 약 18.7MB, 비교 화면 22장은 약 3.29MB다. 준비표·진단 스크립트·축소 검수용 사본은 삭제했다. Git 제외 외형을 복원할 수 있도록 수정 전 백업 2개 약 39.8MB를 보존했다. Player·Addressables 빌드는 실행하지 않았다.

## 사용자 테스트 대기

1. V1. Unity 편집 모드에서 P09Builder로 각 프리셋을 불러와 기본 자세와 후면, 귀·목·손목 연결을 확인한다. 보라색 재질, 누락된 신체 부위, 머리와 귀의 분리가 있으면 실패다.
2. V2. 별도 프리뷰에서 기본 대기·걷기·앉기를 확인한다. 장신 주민과 중년 주민의 숄 관통, 고령 주민의 수염, 엘프 귀고리와 어깨 접촉을 살핀다.
3. V3. 월드 연결 후 RiverBasin4km에서 키보드와 마우스로 지나치고 돌아본다. 키 차이에 맞는 시선·발 접지·통행 캡슐과 거리별 식별성을 확인한다. 결과는 항목·체형·동작·실제 증상과 화면으로 기록한다.
