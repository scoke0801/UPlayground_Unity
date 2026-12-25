# 단계별 아트 자료와 판정 기준

검은 매화의 실제 사례다. 필요한 행의 입력과 결과를 열고 형태가 달라진 최초 단계를 찾는다. 다른 캐릭터는 같은 역할의 자료로 대체한다. 링크는 저장소 사본 기준이다. 로컬 아트가 빠졌다면 누락 경로를 기록한다.

## 1. 원화 분리와 입력 준비

먼저 [공통 화풍 기준](style.md)을 적용한다. [정면·사선](../assets/illustration.png), [전신 4면도](../assets/sheet.png), [사용자 제공 원문](../assets/prompts.txt)은 스킬에 포함했다. 아래 프로젝트 원본이 없는 환경에서도 이 세 파일로 원화 비교를 시작할 수 있다.

[얼굴](../../../../ArtSource/BlackPlum/00_reference/r003/face.png)과 [전신](../../../../ArtSource/BlackPlum/00_reference/r003/sheet.png)을 함께 본다. 얼굴은 눈매와 가르마, 전신은 체형과 의상 비율을 우선한다. [레이어 지시문](../../../../ArtSource/BlackPlum/Modular/00_reference/layers/prompts.json)과 [부품 분리 지시문](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/prompts.json)으로 겹친 요소를 분리한다. 정면·후면·좌우의 장식 방향과 한쪽만 만든 부품의 좌우를 확인한다. 이 단계 산출물은 이미지다.

## 2. Tripo 생성과 원본 검사

[초도 생성 기록](../../../../ArtSource/BlackPlum/Modular/01_tripo/generation.json)에서 부품별 inputs 전체와 옵션·작업 ID·출력 해시를 읽는다. 아래 입력은 대표 컷이다. 당시 Smart Mesh Nexus v2에 손 1장과 나머지 각 4장, 총 25장을 사용했다. [7종 비교](../../../../ArtSource/BlackPlum/Modular/review.html)에서 누락을 확인한다.

| 입력 예시 | 원본 GLB | 확인할 부분 |
|---|---|---|
| [얼굴](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/face-back.png) | [face](../../../../ArtSource/BlackPlum/Modular/01_tripo/face.glb) | 눈가와 코. 첫 얼굴은 미채택 |
| [헤어](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/hair-back.png) | [hair](../../../../ArtSource/BlackPlum/Modular/01_tripo/hair.glb) | 내부 공간과 앞머리 방향 |
| [초도 몸체](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/body-back.png) | [body](../../../../ArtSource/BlackPlum/Modular/01_tripo/body.glb) | 피팅복 포함 과거 자료. 신규 성인 스킨은 [Adult형으로 바로 제작](production.md#성인용-스킨과-의상-분리)한다. |
| [손](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/hand-front.png) | [hand](../../../../ArtSource/BlackPlum/Modular/01_tripo/hand.glb) | 한쪽 손가락 분리와 손등 방향 |
| [니삭스·로퍼](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/footwear-back.png) | [footwear](../../../../ArtSource/BlackPlum/Modular/01_tripo/footwear.glb) | 한쪽 발목과 신발 입구 |
| [한복](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/outfit-back.png) | [outfit](../../../../ArtSource/BlackPlum/Modular/01_tripo/outfit.glb) | 혼입된 피부와 옷 안쪽 |
| [별도 의상](../../../../ArtSource/BlackPlum/Modular/00_reference/submit/latex-back.png) | [latex](../../../../ArtSource/BlackPlum/Modular/01_tripo/latex.glb) | 한복과 구분하고 조립 대상 확인 |

**얼굴만 다시 생성한 사례**. [얼굴 4면도](../../../../ArtSource/BlackPlum/Modular/00_reference/face_r02/sheet.png)와 [지시문](../../../../ArtSource/BlackPlum/Modular/00_reference/face_r02/sheet_prompt.txt)에서 [P2 생성 기록](../../../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.json)의 4장을 추적한다. [얼굴 r02](../../../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.glb)를 [원화 및 첫 얼굴](../../../../ArtSource/BlackPlum/Modular/face_r02.html)과 비교한다. 눈꺼풀·입술 인상이 다르면 차이를 기록한다. 나머지 부품은 유지한다.

**종료 기준**. `check.py --sources`로 생성 당시 입력과 GLB 해시를 대조한다. 실제 반입 시 메시·UV·내장 이미지와 방향을 확인한다. 해시 일치는 원본 식별만 증명한다. 착의·변형·미술 판정은 뒤에서 한다.

## 3. Blender 원형 보존 조립

[조립 04](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait04.blend)와 [조립 스크립트](../../../../ArtSource/BlackPlum/Modular/02_blender/preserve04.py)를 연다. 얼굴 r02·hair·outfit을 복제해 균일 배율과 회전·이동으로 맞춘다. [정면](../../../../ArtSource/BlackPlum/Modular/04_review/r04/front.png)·[사선](../../../../ArtSource/BlackPlum/Modular/04_review/r04/angle.png)·[측면](../../../../ArtSource/BlackPlum/Modular/04_review/r04/side.png)에서 홍채와 두피 노출을 확인한다. [재반입 기록](../../../../ArtSource/BlackPlum/Modular/04_review/r04/audit.json)을 기준으로 정점·면 인덱스·UV·이미지를 대조한다. 원형이 달라졌다면 병합·감면·재구성을 분리하고 이 단계의 비교본부터 복구한다.

## 4. Blender 부위별 세분화

각 행은 독립적인 수정 사례다. 같은 이름의 부품도 버전에 따라 출처가 달라진다. 한 번에 한 부위만 수정하고 보존 영역과 전후 차이를 남긴다.

| 대상 | 편집 원본과 근거 | 다음 단계로 넘길 조건 |
|---|---|---|
| 입매 | [입매 01](../../../../ArtSource/BlackPlum/Modular/02_blender/face_r02_mouth01.blend) · [전후](../../../../ArtSource/BlackPlum/Modular/04_review/mouth/index.html) | 입 주변만 바꾸고 눈·코·텍스처를 유지한다. 조립 04에서는 비교용이다. |
| 헤어 | [헤어 11](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait11.blend) · [11과 12 비교](../../../../ArtSource/BlackPlum/Modular/04_review/r12/index.html) | 가르마·관자·귀 뒤 흐름과 홍채 여백을 유지한다. |
| 재질 | [얼굴](../../../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Face_Source.png) · [피부](../../../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Skin_Source.png) · [직물](../../../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Silk_Source.png) → [재질 12](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait12.blend) | [얼굴](../../../../ArtSource/BlackPlum/Modular/04_review/r12/detail.png)과 [동정](../../../../ArtSource/BlackPlum/Modular/04_review/r12/collar.png)의 번짐을 확인한다. |
| 체형·착의 | [Adult 25](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend) → [피팅](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled25.blend) → [겹깃](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_lapel25.blend) | [착의 전후](../../../../ArtSource/BlackPlum/Modular/04_review/fit25/index.html)와 [겹깃 전후](../../../../ArtSource/BlackPlum/Modular/04_review/lapel25/index.html)에서 체형 보존과 옷 사이 여유를 본다. |
| 채택 얼굴·윗머리 | 별도 [사용자 제공 흉상](../../../../docs/전달용/anime%20girl%203d%20model.glb) → [재토폴로지 편집본](../../../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_retopo25.blend) | [광대와 턱](../../../../ArtSource/BlackPlum/Modular/04_review/retopo25/LowerFace.png)과 [아래 시점](../../../../ArtSource/BlackPlum/Modular/04_review/retopo25/Cheek-70.png)을 본다. 이 표면의 출처를 초도 얼굴이나 r02로 기록하지 않는다. |
| 감량·후면 연결 | [감량 입력](../../../../ArtSource/BlackPlum/Modular/02_blender/lite25/Mist25.zip) · [Lite25 비교](../../../../ArtSource/BlackPlum/Modular/04_review/lite25/Overview.jpg) · [후면 생성기](../../../../ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/rear_tips.py) | [후면](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/RearJoin.png)과 [사선](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/RearJoinSide.png) 오른쪽을 기준으로 하단과 연결부를 따로 본다. |

상세 교정은 [부위별 제작 지침](production.md)을 따른다.

## 5. 리토폴로지와 최적화

[공통 절차](topology.md)를 먼저 읽는다. 검은 매화는 [얼굴 면 배치 전후](../../../../ArtSource/BlackPlum/Modular/04_review/retopo25/compare.html)와 [재구축 스크립트](../../../../ArtSource/BlackPlum/Modular/02_blender/retopo25/build.py)로 조형을 대조한다. 감량은 [Lite25 재현 절차](../../../../ArtSource/BlackPlum/Modular/02_blender/lite25/README.md)와 [부위별 집계](../../../../ArtSource/BlackPlum/Modular/04_review/lite25/Budget.csv)·[표면 오차](../../../../ArtSource/BlackPlum/Modular/04_review/lite25/Surface.txt)·[회전 영상](../../../../ArtSource/BlackPlum/Modular/04_review/lite25/Idle360.mp4)을 함께 본다. pack.py는 기존 메시와 프리팹을 갱신하므로 분석만 할 때는 실행하지 않는다.

## 6. 리그와 게임 검수

[구동 골격](../../../../ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/Sway25_Humanoid.blend)과 [재구축 순서](../../../../ArtSource/BlackPlum/Modular/02_blender/sway25/Humanoid/README.md)를 확인한다. [Lite25 비교본](../../../../Assets/08.Models/Characters/Production/Player/Mukhwa/Lite25/BlackPlum25_Lite.prefab), [작업 정본](../../../../Assets/08.Models/Characters/Runtime/Player/Mukhwa/PlayerModel_BlackPlum25.prefab), [실제 플레이어](../../../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab)를 구분한다. [광원 비교](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/FaceLight.jpg)와 [의상 단면](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Tailoring.jpg)은 부위 진단용이다. [수정 전 영상](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/Game.mp4)과 [측정표](../../../../ArtSource/BlackPlum/Modular/04_review/sway25/Humanoid/InGamePairs.csv)는 촬영 조건 참고용이다. [게임 검수 절차](review.md)로 현행본을 다시 측정한다.
