# P09 모자와 머리 장식 11종

[Unity 착용 전후 352장](../P09Millinery/index.html) · [제작 원본과 Unity 에셋, 사진을 포함한 ZIP](../P09Millinery/P09Millinery.zip)

**기존 착용 프리팹 68개와 P09Builder 반영 완료. 실제 플레이는 사용자 테스트 대기.**

[적용 목록](../P09Millinery/applied.txt)에는 일반 적 66개, 필드 창병 1개, 비활성 루트에 03번을 착용한 플레이어 모델 1개가 있다. 선택된 머리 슬롯의 메시·재질만 교체했다. 08 착용 8개는 이전 정점에 연결된 Physics_Pend를 껐다. 새 끈은 고정형이다. 미착용 슬롯과 구매 원본은 유지했다. 기존 Git 제외 대상인 04·05 적 10개와 PlayerModel_H09도 로컬에서 반영했다. ZIP에 68개 변경 필드 기록을 넣었다.

## 제작과 재사용

- Astra가 Blender MCP 5.2.2와 ImageGen으로 02~12를 제작했다. [제작 원본](../../ArtSource/P09Millinery/)에 build.py, guard.py, 텍스처와 프롬프트, 렌더, FBX 재임포트 결과가 있다. 장비당 1,724~9,298 삼각형, UV 1세트, 재질 1개다. [06 투구](../P09Millinery/index.html#06)는 전용 Silver06 재질을 쓴다.
- [Unity 장비](../../Assets/08.Models/Equipment/P09Millinery/)에 Guard·Millinery FBX, 소품 11개, 재질과 텍스처 각 3개, 남녀 스킨 메시 22개와 메타를 보존한다. 형상 변경 시 bake.csx로 착용 위치와 원본 77본 배열을 유지한 채 머리 본에 고정한다.
- [AppearanceApplier](../../Assets/02.Scripts/Editor/P09Builder/Customization/AppearanceApplier.cs)가 표준 P09 외형 적용 마지막에 활성화된 원본 머리 슬롯 또는 이미 변환된 슬롯을 연결한다. 외부 모델과 별도 커스텀 메시는 보존한다.

## 확인 결과

- Unity 편집기에서 남녀 × 물리 유무 × 11종 및 해제 48건 통과. 저장한 68개를 다시 읽어 재질과 머리 본을 확인했다. 검수본과 머리 기준 정점 차이는 최대 0.007mm 미만이다. Editor 프로젝트 컴파일 오류 0건, 경고 57건. Unity 콘솔 오류 0건.
- 06~12는 저장된 지팡이 액터 14개에서 112장을 다시 촬영했다. 02~05는 기존 시착 사진이다. 일부 MCP 응답이 끊겨 실제 파일을 확인했고 Edge에서 사진 352장을 모두 디코딩했다. ZIP 110개 항목 해시 일치.
- 09 여성 후면에서 기존 옷깃이 긴 머리와 겹친다. 실제 전투와 머리 회전, 다른 헤어 조합, 천 물리 및 군중 성능은 미검증이다.