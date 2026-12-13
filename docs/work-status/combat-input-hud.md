# 공격과 스킬 HUD

## 구현 반영

[UI 저작 지침](../../Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md)과 [기본 키맵](../../Assets/Resources/Input/PlayerInputActions.inputactions)을 따른다. 평소에는 공격·강공격·회피·점프 네 칸만 표시한다. Ctrl 또는 LT를 누르는 동안 같은 네 위치에 장착 기술을 표시한다. 프레임과 이름표 크기, 버튼 중심은 고정한다. 키 그림에는 모양을 따라 얇은 외곽선을 두고, 빈 칸은 흐리게 표시한다. 궁극기와 속성 부여는 전용 조합으로 사용하며 이 HUD에 별도 칸을 만들지 않는다. 숨긴 쪽과 빈 칸은 클릭을 받지 않고 재사용 시간과 자원 상태는 계속 갱신한다.

| 동작 | 키보드 | 패드 |
|---|---|---|
| 장착 기술 1·2·3·4 | Ctrl + 좌클릭·우클릭·Shift·Space | LT + X·Y·B·A |
| 궁극기 | Ctrl + R | LT + RT |
| 속성 부여 | Ctrl + T | LT + RB |
| 별도 회피(Dodge) | Q | LB + RB |

조합은 전환키를 먼저 누른 상태에서 사용한다. 기존 Ctrl 단독 회피는 Q로 옮겼다. 기본 HUD의 회피 칸은 기존과 같은 Shift 또는 B 대시다. 기술 키를 재지정한 프로필에도 전환키를 적용한다.

- [프리팹 생성 도구](../../Assets/02.Scripts/UI/Editor/UIHudCombatWidgetsPrefabBuilder.cs)가 이미지와 키 조합, 이름표, 잠금, 충전과 재사용 대기 표시를 연결한다. 전용 그림이 없는 기술은 공통 문양을 쓴다.
- [HUD](../../Assets/02.Scripts/UI/InputPrompt/UI_HUD_Skill.cs)는 장착 정보가 늦게 도착하거나 교체되면 기술 ID를 기준으로 표시를 갱신한다. [슬롯](../../Assets/02.Scripts/UI/InputPrompt/UISkillSlot.cs)은 입력과 회복 시 강조한다.
- 로컬 에셋은 `Assets/03.Prefabs/UI/HUD/Skill/UI_HUD_Skill.prefab`과 `Assets/04.Images/UI/SkillIcon/Hud*.png` 및 각 메타 파일이다. Git 추적 밖이므로 다른 환경으로 전달할 때 함께 복사한다.

## 검증

- Unity 격리 플레이에서 가상 패드·키보드·마우스로 녹화했다. [전체 영상](media/combat-input-hud/Gameplay.mp4)과 [HUD 확대 영상](media/combat-input-hud/HUD.mp4)은 11초, 30fps, 무음이다. 두 영상 모두 330프레임을 디코딩했다. [기본 화면](media/combat-input-hud/Gameplay.jpg)과 [기본·LT·Ctrl 비교](media/combat-input-hud/Controls.jpg)를 함께 확인할 수 있다.
- 기본 네 칸 164프레임, 스킬 네 칸 166프레임, 동시 표시 0프레임. 각 쌍의 중심과 프레임 크기(94×94), 키 중심 오프셋(0, 45)이 일치했다. 라온의 파도베기와 질풍 이연은 LT+X와 Ctrl+우클릭으로 사용했고 전환 뒤에도 남은 재사용 시간이 표시됐다.
- 조합 입력 검사에서 중복 실행을 방지하고 단일 실행으로 재측정했다. 입력 중재 후 패드와 키보드·마우스의 조합 12개에서 해당 기술만 전달됐다. Ctrl 없이 좌클릭·우클릭·Shift·Space·Q를 누르면 각각 공격·강공격·대시·점프·회피만 전달됐다. 미장착 기술은 입력 전달까지만 확인했다.
- Unity EditMode 입력 계약·조합 중재·입력 표시·슬롯 테스트 42건 통과, 실패·건너뜀 0건. 순수 C# 입력 중재 17건과 게임·UI·입력 테스트 코드의 보조 컴파일도 통과했다. Player·Addressables 빌드는 실행하지 않았다.
- 실물 패드와 네 기술을 모두 장착했을 때의 조작감은 사용자 테스트 대기다. 플레이 진입 시 기존 지형 나무 ID와 메시 재질 수 불일치 로그가 있었다.
