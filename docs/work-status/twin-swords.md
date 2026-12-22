# 동양풍 쌍검 암살자

## Tripo 의상 미착용 조립본 r003

**작업 중단 지점**은 r003 기본형과 헤어 조립 및 HTML 검수본 작성까지다. 재개 시 r003을 기준으로 삼고 r002는 이전 외형 비교용으로만 사용한다.

[HTML 검수본](../../ArtSource/Characters/TwinSwords/Modular/04_review/r003/index.html) · [Blender 장면](../../ArtSource/Characters/TwinSwords/Modular/02_blender/TwinSwords_Adult_Hair_r003.blend) · [생성 기록](../../ArtSource/Characters/TwinSwords/Modular/01_tripo/generation.json) · [조립 절차](../../ArtSource/Characters/TwinSwords/Modular/02_blender/assemble_r003.py)

개인 Tripo Studio에서 Nexus v2로 헤어·얼굴·몸체 각 4장과 손 1장을 입력해 4개 모델을 생성하고 GLB로 내보냈다. 원본 해시를 조립 전에 대조한다. 목 뒤 연장, 손 복제와 양쪽 손목 접합, 앞머리 끝과 묶음머리 안쪽 색상 보정, 몸체의 표면 키와 색상 제어를 적용했다. 검은 매화와 적발 창술사의 표현 방식을 참고했고 기존 캐릭터 메시는 사용하지 않았다.

정지 외형의 사용자 미술 검수 대기. 원화보다 홍채가 어둡고 붉은 끈 끝과 머리 다발 사이에 틈이 있다. 머리와 몸은 별개 메시다. 의상·장비·귀걸이 생성과 리깅·물리·Unity 검증은 미수행이다.

## 이전 비교본 r002

[Blender 장면](../../ArtSource/Characters/TwinSwords/Modular/02_blender/TwinSwords_Adult_Hair_r002.blend) · [독립 HTML 검수본](../../ArtSource/Characters/TwinSwords/Modular/04_review/r002/index.html). 적발 창술사 Adult_Base_r04의 몸체와 얼굴 사본을 조정하고 묶음머리와 장식을 새로 만들었다. Tripo 외부 전송 없음. 원화와 눈매·머리 다발 차이, 측면 목선과 어깨 연결을 검토해야 한다.

전신 5방향, 얼굴 3방향과 가슴 표면·외음부 윤곽 키 0/1 비교 촬영. 재질 제어값 0/1과 저장 후 키 1, 외부 이미지 의존성 없음을 확인했다. 사용자 미술 검수 대기. 물리·리깅·Unity 미수행.

## 원화 분리

[시안 2](evidence/twin-swords/v2/README.md)의 착의 본체에는 의복이 포함되어 있었다. 1단계 [r003 미리보기](../../ArtSource/Characters/TwinSwords/Modular/00_reference/r003/index.html)와 [자료 묶음](../../ArtSource/Characters/TwinSwords/Modular/00_reference/r003/../TwinSwords-r003.zip)에서 부품을 분리했다. 로컬 ArtSource에 보관한다.

얼굴은 정면·사선의 녹색 눈과 옅은 미소, 의상은 전신의 매듭 둘과 구름 자수를 우선한다. 헤어와 검은 재사용했다. submit의 폴더별로 따로 입력한다. layers는 원판, reference는 비교용이다. prompts.json은 생성 입력과 지시문, inputs.csv는 파일별 해시다.

몸체는 목과 손목에서 나눈 무봉제 A자세로 발끝을 단순화했다. 손등은 왼손, 행전과 신발은 왼발 기준이다. 반대편과 쌍검·귀걸이의 짝은 조립할 때 맞춘다. 단독 귀걸이의 연결 고리는 초상보다 길어 착용 길이는 초상을 따른다. 몸체와 얼굴의 피부 명암, 종아리 끈 위치와 허리 자락 안쪽은 입체 조립 후 확인해야 한다.

4면도 7종과 단독 3장으로 총 31장을 준비했다. 이 중 헤어·얼굴·몸체·손 13장을 Tripo에 제출했고 나머지 18장은 미제출 상태다.
