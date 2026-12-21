# 아이템과 안내 아이콘

## 필드 드롭 조형

[특수 회복물약 비교](field-drops.html#unique) · 육각 금테와 연꽃 부조, 왕관형 마개, 옥 장식과 술을 적용했다. 기존 DropDetail 재질을 사용해 불투명 표면으로 유리와 액면을 표현했다. 최종 8,480삼각형, Unity 세 방향 촬영과 전체 25종 연결 검사 통과. 다른 24종 모델과 공용 재질, 아이콘, 아이템 데이터의 해시를 보존했다.

[Unity에서 촬영한 25종 비교](field-drops.html)에서 ‘이번 4종만 보기’로 중급·고급 회복물약, 어부의 그물추, 소금 자루를 비교한다. ‘개선 13종만 보기’에는 특수 회복물약과 이전 8종도 포함한다. 직전 모델과 현재 모델, 반대편, 최초 모델과 측면을 볼 수 있다. 56px 보기는 비교용 축소이며 실제 플레이 화면은 사용자 테스트 대기다.

- [제작 원본](../../Tools/Art/FieldDrops/craft.py)과 [ImageGen 표면](../../Assets/05.Models/FieldDrops/Craft.png), CraftMask.png, CraftDrops.mat를 사용했다. 중급 4,772삼각형, 고급 4,312삼각형이다. 유리는 불투명 표면의 색과 단면으로 표현했다. 은색으로 보이던 어깨와 액면을 분리하고 사각 병 모서리를 사선에서 확인했다. 그물추 8,942삼각형은 구멍과 교차 결박을 갖췄다. 자루 8,504삼각형은 입구와 밑단을 구분하고 소금 아래의 원판을 없앴다.
- [공통 소품 스킬](../../.claude/skills/uplayground-environment-assets/references/props.md)과 [드롭 스킬](../../.claude/skills/drop-item-world-model/SKILL.md)의 저장소·Codex 설치본 형식 검사 통과. Blender 선택 재생성, Unity 촬영 본문 4종 12장과 전체 25종 참조 검사 통과. 다른 21종 FBX 해시 유지. ‘craft_only=True’로 4종을 선택하며 사용법은 드롭 스킬에 있다.

- 기존 비장비 아이템 25종의 `worldPrefab`을 [전용 프리팹](../../Assets/03.Prefabs/FieldDrops/)으로 연결했다. 구운 고기와 약초 생선구이, 수정과 그물추, 소금 자루와 천 꾸러미를 각각 분리했다. 장비, 안내용 나침반, 획득 판정과 드롭 확률은 변경하지 않았다.
- Astra가 Blender 5.2.2 MCP와 [제작 스크립트](../../Tools/Art/FieldDrops/build.py)로 단일 메시를 만들었다. [세부 조형 9종](../../Tools/Art/FieldDrops/detail.py)은 [전용 ImageGen 원화](../../Assets/05.Models/FieldDrops/Detail.png)와 [재질](../../Assets/05.Models/FieldDrops/DropDetail.mat), 금속성·매끄러움 마스크 DetailMask.png를 사용한다. 기본 12종은 FieldSurfaces.png와 FieldSurfaceMask.png를 유지한다. 9종만 다시 내보낼 때는 Blender에서 build.py의 전역 변수에 `detail_only=True`를 지정한다.
- 전설 물약의 날개와 경험 물약의 사슬을 보완하고 첫 세부 조형 시안 대비 삼각형을 각각 13,676개에서 8,972개, 9,564개에서 6,572개로 줄였다. 다량 드롭 성능은 측정하지 않았다.
- Unity 앞·옆·반대편 촬영으로 고기 단면의 이음매, 송어의 아가미와 꼬리, 눈동자의 중복 홍채를 확인하고 수정 후 재촬영했다. 9종은 최종 654~8,972삼각형이다. 56px에서 작은 장식이 얼마나 읽히는지는 실제 카메라와 조명에서 별도 확인이 필요하다.
- Unity에서 25/25 아이콘 이름, 프리팹과 FBX 경로, 단일 서브메시, UV, 최대 축 30cm, 공용 재질과 텍스처, 별도 콜라이더 없음 확인. [표시 코드](../../Assets/02.Scripts/GameActor/Object/Prop/GroundDropRepresentation.cs)의 기존 최대 축 38cm 정규화와 회전·부유 설정 유지. 진행 중이던 플레이를 중단하지 않았다. 실제 전리품 생성, 밤과 낮의 가독성, 줍기와 저장 복원, EditMode 테스트는 미수행.

## 아이콘

[기존 그림과 교체본 비교](icon-review.html)에는 확대 그림과 40px 그림, 사용처, 교체 이유를 넣었다. 별도 이미지 파일 없이 열 수 있다.

- [마을 밖으로 이어진 길](../../Assets/10.Datas/Guide/GuidePopupData_CityRoadsOpened.asset)의 나침반과 [아이템](../../Assets/10.Datas/Item/) 25종을 [ImageGen 그림](../../Assets/04.Images/UI/FieldIcons/)으로 교체했다. 데이터 26개의 이미지 참조만 한 줄씩 바꿨다. 구매 원본과 기존 가방 시트는 보존했다.
- [사냥 연결 도구](../../Assets/02.Scripts/Tool/Editor/Map/WildlifeAuthoring.Hunting.cs)는 생고기와 구운 고기의 그림을 따로 불러온다. [ItemAtlas](../../Assets/04.Images/ItemAtlas.spriteatlasv2)에 기존 폴더를 유지하고 새 폴더를 추가했다.
- [일반 UI 6종](icon-review.html#hold)을 [전용 스프라이트](../../Assets/04.Images/UI/GeneralIcons/)로 교체했다. 지도 설정 8개와 미니맵·전체 지도 프리팹의 방향표를 통일하고 알림과 대화 진행의 기본 색을 흰색으로 설정했다. 전투·조사의 퀘스트 구분색은 유지하고 체력바 방패도 연결했다. Unity에서 15개 파일의 스프라이트 연결 16건을 확인했다. 실제 축소 표시와 상태별 색상은 사용자 테스트 대기다.
- Unity에서 직렬화된 참조와 새 Sprite 일치 26/26, 아틀라스 대상 폴더 2개 확인. Unity 프로젝트 목록 갱신 후 Editor 보조 컴파일 오류 0개, 경고 77개. HTML 32개 비교 항목의 PNG 128개와 내부 이동 링크 검사 통과.
- 실제 팝업, 가방, 퀵슬롯에서 실루엣과 등급 구분은 사용자 테스트 대기. 사냥 데이터 재생성, Player 및 Addressables 빌드는 실행하지 않았다.
