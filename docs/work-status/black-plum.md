# 검은 매화 · 카타나 검객 얼굴과 앞머리

## r004 · 독립 두상 검수 대기

[흉상](../../ArtSource/BlackPlum/04_review/hero/face_portrait.png) · [원화와 r002·r004 비교](../../ArtSource/BlackPlum/head.html) · [Blender 파일](../../ArtSource/BlackPlum/02_blender/BlackPlum_head_r004.blend) · [왼쪽](../../ArtSource/BlackPlum/04_review/hero/face_left.png) · [오른쪽](../../ArtSource/BlackPlum/04_review/hero/face_right.png) · [측면](../../ArtSource/BlackPlum/04_review/hero/face_profile.png) · [무채색](../../ArtSource/BlackPlum/04_review/hero/face_front_clay.png)

사용자가 r002의 미술 품질 미달을 지적했다. 앞선 위치 대조만으로 얼굴 인상을 판정할 수 없었다. 원본과 전신 작업 컬렉션을 숨기고 [새 두상과 장식](../../ArtSource/BlackPlum/02_blender/hero_head.py), [독립 헤어](../../ArtSource/BlackPlum/02_blender/hero_hair.py)를 만들었다. 얼굴과 턱을 한 표면에서 조형하고 눈꺼풀, 코와 입술에 굴곡을 넣었다. 선택한 원화로 내장 ImageGen에서 [채색 자료](../../ArtSource/BlackPlum/00_reference/head/albedo.png)를 만들어 UV에 연결했다. [생성 지시문](../../ArtSource/BlackPlum/00_reference/head/prompt.txt)을 보관했다. 추가 Tripo 호출은 없다.

Blender 5.2.2 격리 실행에서 저장본을 다시 열어 [이미지 패킹과 메시](../../ArtSource/BlackPlum/04_review/hero/quality.json)를 검사했다. 각 배열은 오브젝트 수, 평가 후 삼각형 수, 재질 수, 극소 면 또는 세 면 이상 공유 모서리가 검출된 목록, 열린 경계 목록 순이다. 보이는 흉상 136개 오브젝트, 삼각형 244,860개, 재질 12종. 두상과 헤어에서 열린 경계가 검출되지 않았다. 장식 곡선에는 끝단 경계가 있다. r003에서 귀걸이와 동정 위치를 고치고 r004를 촬영했다.

눈동자와 입선은 고정 채색이다. 눈 깜박임·시선 이동·발화 변형은 지원하지 않는다. 사선에서 먼 쪽 눈 폭과 귀 형상, 정수리 실루엣 및 목깃 접합은 추가 검수 대상이다. 옷깃은 흉상 전용이며 기존 몸체에 연결하지 않았다. 전신 통합, 리깅, 게임용 최적화와 Unity 검증은 미수행이다.

## r002 · 미채택

[이전 비교](../../ArtSource/BlackPlum/head_r002.html) · [이전 작업본](../../ArtSource/BlackPlum/02_blender/head_pilot_r002.blend) · [검수 기록](../../ArtSource/BlackPlum/04_review/face_findings.md)

얼굴 인상 검수용 r002에서 앞머리를 올리고 잔머리 11가닥과 별도 얼굴 곡면, 눈·입을 구성했다. r001의 귀 색상 문제를 보정했다. 정면 840px에서 정수리와 턱을 맞춘 원화의 추정 홍채 중심은 (349,443), (490,443)이고 보정본은 약 (350,442), (490,442)이다. 입 중심은 양쪽 모두 약 (420,550)이다. 시각 비교치이며 표정이나 눈꺼풀 변형은 평가하지 않았다.

Blender에서 r002를 다시 열어 초도본과 비교했다. 원본 컬렉션 정점, 작업본 기본 메시의 높이 1.4m 아래 정점, 검수 카메라 위치·회전·배율 및 조명 위치·출력이 동일하다. 작업 메시 30개, 삼각형 527,426개, 재질 10종. 외부 이미지 누락 0개. 전용 qa_check.py가 없어 Blender에서 직접 검사했으며 면적 1e-13㎡ 미만인 면과 세 면 이상이 공유하는 모서리는 없었다. 눈과 입, 잔머리는 열린 경계를 가진 별도 표면이다.

정면 홍채 가림은 개선됐지만 사선 턱 경계와 관자놀이의 거친 가닥, 측면 중복 장식이 남아 이 방식은 중단했다.

## 원화와 초도 모델

[제작 명세](../전달용/Tripo_Blender_MCP_Character_Production_Spec.html) · [브리프와 방향별 파일](../../ArtSource/BlackPlum/00_reference/brief.md) · [월드와 아트](../wiki/world-art.md)

내장 ImageGen 얼굴 수정본과 전신 4면도 제작. 원본에서 정수리 약 13px, 턱 141px, 치마 끝 513px, 양말 상단 530px, 밑창 866px로 육안 대조했다. 왼쪽 매화핀과 노리개 위치가 일치한다. 4개 파일 모두 1024×1792 PNG, 20MiB 미만이다. 손가락 분리와 자수 세부 일치는 모델 검수 시 재확인이 필요하다.

[선택한 얼굴](../../ArtSource/BlackPlum/00_reference/r003/face.png)과 [전신 4면도](../../ArtSource/BlackPlum/00_reference/r003/sheet.png)를 기준으로 전신 4장만 Tripo HD 3.5에 제출했다. 상세 형상·4K 1회 생성과 [GLB](../../ArtSource/BlackPlum/01_tripo/source.glb) 수신에 성공했다. [생성 기록](../../ArtSource/BlackPlum/01_tripo/generation.json)에 해시와 작업 ID를 보존했다. 실제 크레딧은 응답에 없다.

[Blender 초도본](../../ArtSource/BlackPlum/02_blender/BlackPlum_r001.blend) · [반입 수치](../../ArtSource/BlackPlum/02_blender/BlackPlum_r001.json) · [원화와 모델 비교](../../ArtSource/BlackPlum/compare.html). Blender 5.2.2 격리 실행, 임시 신장 1.68m, 삼각형 491,264개, 재질 1개, 4K 컬러맵 1장. ArtSource는 Git 제외 로컬 자료다.

전신 의상과 비례는 초안으로 채택한다. 초도 [정면](../../ArtSource/BlackPlum/04_review/face/face_front.png)과 [무채색](../../ArtSource/BlackPlum/04_review/face/face_front_clay.png)에서 앞머리가 양쪽 눈을 가렸다. [왼쪽](../../ArtSource/BlackPlum/04_review/turnarounds/left.png)에서 매화핀과 노리개가 중복된다.
