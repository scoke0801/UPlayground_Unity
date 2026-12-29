# Tripo 플레이어의 피부와 손 점검

[9인 피부와 손 승인 기록](../../../docs/reviews/TripoPlayerSkinHandsFix.html)

출전 프리팹과 `ArtSource/BodyLayers/CombatFit/models.txt`에 등록된 9인의 2026년 12월 몸체 기준이다. Unity 6의 텍스트 메시 포맷, 본 이름, 정점 순서, 손 크기와 T 자세에 맞춘 일회성 제작 스크립트다. 다시 적용하면 보정이 누적되므로 현재 출전본에는 적용하지 않는다.

수정 전 파일 35개와 각각의 메타는 로컬 `ArtSource/BodyLayers/HandFit/Before.tar.xz`에 보관했다. 설화와 금희의 새 메시 두 개는 수정 직전 FBX에서 복제한 상태다. 프로젝트 루트에서 `tar -tf ArtSource/BodyLayers/HandFit/Before.tar.xz`로 목록을 볼 수 있다. 복원할 때는 빈 폴더에 먼저 풀어 현재 작업과 대조한다.

## 동작 비교

프로젝트 루트에서 실행한다. Unity 스크립트는 Editor의 격리 프리뷰에서 Unity MCP의 `execute_code`와 CodeDOM으로 실행한다. 실행 전 Agent Bridge로 편집 사용권을 받고 실제 모드를 확인한다. `TARGETS`는 공백으로 구분한 영문 캐릭터 이름으로 바꾼다. 한 번에 한두 명씩 처리한다.

1. 수정 전과 후에 각각 `Sample.csx`의 `STAGE`를 `base`, `after`로 바꿔 실행한다. 기준 자세와 여섯 클립의 10%, 30%, 50%, 70%, 90% 지점을 저장한다. 설화의 기준 자세는 제작 FBX의 본 변환을 사용한다.
2. `Arms.csx`는 양팔을 잘라 출전 재질과 목 가림을 제거한 대조군을 촬영한다. 두 번째 사진의 마스크만 끈다. 자료는 `output/skin-hands`에 쓴다.
3. Python 패키지는 numpy, scipy, pillow를 사용한다. 예를 들어 `uv run --offline --with numpy --with scipy --with pillow python -B Tools/CharacterSkinRefinement/Hands/measure.py`로 검사한다. 결과의 각 행은 머리에서 먼 곳과 가까운 곳의 목 마스크 삼각형 수, 다른 손가락의 중간·끝마디가 양끝을 당기는 모서리 수, 과하게 늘거나 줄어든 표본 수, 그중 최적화에 직접 쓰지 않은 짝수 번째 자세의 수, 총 표본 수 순이다. 야월의 좌표 기반 가림은 양팔 사진으로 검사한다.
4. `frame.py` 다음 `Hands.csx`를 실행한다. 손목을 기준으로 대기와 무기 동작을 각각 전후로 촬영한다. 단홍은 반장갑을 숨긴 사진도 만든다. 회색은 형태 검사용 재질이다.

## 원본에서 후보 다시 만들기

기존 작업과 섞이지 않도록 초기 제작본의 별도 작업 공간과 비어 있는 출력 폴더를 쓴다. 아래 스크립트는 파일 형식과 적용 대상을 검사하므로 Python의 단언문 비활성화 옵션을 쓰지 않는다.

1. 수정 전 `Sample.csx` 자료를 준비한다. 금희·설화의 몸체가 FBX에만 있으면 `Derive.csx`로 복제한다. 이미 보관한 사본이 있으면 기존 GUID를 유지한다.
2. `fit.py`가 손가락별 본 가중치를 최대 네 개로 정리한다. `palms.py`와 백그라운드 Blender의 `glove.py`로 반장갑의 여유 폭을 비교한다. 손목의 기존 접합부는 유지한다.
3. `stage.py`는 수정 후보와 원본을 별도로 저장한다. `paths.txt`와 후보를 확인한다. `stage.py apply`는 원본 검증, 백업 후에만 파일을 쓴다. 사용권을 확보한 Unity에서 해당 파일들을 임포트하고 동작 비교를 다시 실행한다. 월영과 묵화의 비활성 몸체도 같은 피부 재질을 사용하므로 해당 UV3 채널을 함께 유지한다.
4. 얼굴·의상·신규 체형의 최종 외형은 따로 확인한다. 관절의 길이 변화와 교차 삼각형 수는 손 모양이나 무기 접촉의 합격 판정이 아니다.
