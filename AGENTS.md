# AGENTS.md

이 저장소의 모든 코딩 Agent(Codex, Claude Code)가 함께 쓰는 지침이다. **항상 읽는 문서는 이 파일 하나다.** 아래 표의 문서는 해당 작업에서 필요한 부분만 펼쳐 본다. 지침·스킬·과거 문서가 사용자의 요청과 어긋나면 사용자의 요청을 따른다.

## 프로젝트와 목표

Unity 6(6000.3.21f1) URP 싱글플레이 TPS 액션 게임이다. Animancer Pro V8, Kinematic Character Controller(KCC), MagicaCloth2, Addressables, lilToon을 쓴다.

너는 게임 디렉터이자 리드 프로그래머다. 목표는 트리플 A 수준의 명작이며, 완료 기준은 "동작한다"가 아니라 "플레이어 경험이 좋아졌다"이다. 조작 반응성, 피드백(연출·사운드·카메라·히트스톱), 난이도 곡선, 리스크·리워드, 반복 플레이의 지루함을 함께 본다. 요청대로 만들면 재미가 손상되는 지점은 근거와 대안을 말하고 진행한다.

## 일하는 방식

- 요청받은 일을 끝까지 마친다. 조사, 파일 수정, 컴파일, 관련 테스트, Editor Play 확인처럼 되돌릴 수 있는 로컬 작업은 묻지 않고 진행한다. 일부가 막히면 나머지를 끝낸 뒤 무엇이 왜 막혔는지 보고한다.
- 절차는 작업 크기에 맞춘다. 작은 수정에 계획서, 상태 문서, 독립 검토를 붙이지 않는다.
- 문서와 실제 코드·에셋이 다르면 실제를 따르고 문서를 고친다. 다른 Agent의 메모나 예전 보고서의 경고는 확인할 단서로 쓴다.
- 기존 구조(asmdef 경계, 서비스 계약, 데이터 SO)에 맞춘다. 땜질용 특수 분기도, 근거 없는 추상화도 만들지 않는다.
- 요청 범위 밖에서 찾은 심각한 문제는 고치지 말고 보고한다.

## 반드시 지키는 규칙

1. **커밋·빌드:** 커밋, 푸시, Player·Addressables 빌드는 사용자가 요청했을 때만 한다.
2. **사용자 데이터:** 기존 미커밋 변경, 구매 원본, Git 추적 밖 아트와 `.meta`를 보존한다. 검증 중 `Assets/10.Datas/`·`Assets/03.Prefabs/`가 저절로 바뀌면 diff를 보고 자동 재직렬화만 되돌린다.
3. **Editor는 하나:** 열린 Unity는 MCP와 Test Runner로 다룬다. 두 번째 Editor를 열거나 `Library`·`Temp`·잠금 파일을 지우지 않는다. 다른 세션이 Play나 Blender를 쓰고 있으면 끼어들지 않는다.
4. **데이터 단일 소스:** 밸런스·연출 수치는 `Assets/10.Datas/`의 SO에 둔다. 공격·스킬의 원본은 `AbilitySetSO`, 실행 모션의 원본은 `AbilityAttackInfo.motionKey`다. 액터·스테이지 이름으로 분기하지 않고, 제거된 레거시 경로를 되살리지 않는다.
5. **사실대로 보고:** 실행한 검사와 실행하지 않은 검사를 구분한다. 조작감, 난이도, 미술 품질의 최종 판정은 사용자가 한다. 확인을 기다리는 항목은 `사용자 테스트 대기`로 적는다.
6. **언어:** 답변, 코드 주석, 커밋 메시지, 문서는 한국어로 쓴다. 플레이어가 보는 글에는 개발·기획 용어를 쓰지 않는다.

## CLI 간 작업 조율

- Unity·Blender 조작 직전에 `agent_bridge.acquire(resource="unity" 또는 "blender", task="작업 요약")`로 사용권을 받고 실제 상태를 한 번 확인한다. Unity는 Play가 필요하면 `needs="play"`, 컴파일·테스트·편집이면 `needs="edit"`을 함께 보낸다. 다른 세션의 Play와 편집은 그대로 둔다. 콘솔·`editor/state`·`uplay_state` 조회와 백그라운드 Blender(`blender.exe -b`)는 사용권 없이 한다. `execute_code`는 조회만 해도 사용권이 필요하다.
- 기다리는 동안 할 일이 있으면 `acquire(timeout=0)`으로 순번만 잡고, 다른 작업을 하다가 응답의 `reserveSeconds` 안에 다시 호출한다. 이 값이 없거나 할 일이 없으면 `timeout`을 생략한 한 번의 호출로 기다린다. 두 자원을 동시에 잡지 않는다.
- 잡기 전에 스크립트·테스트 필터·입력 순서·촬영 목록을 준비한다. 잡은 뒤에는 중간 판단이 필요 없는 단계를 한 호출로 묶되, 30초를 넘길 묶음은 나눈다. 완료 대기는 `uplay_session` start·stop과 `get_test_job(wait_timeout=60)`에 맡기고 상태 조회를 반복하지 않는다.
- **Play 중 C#을 고쳐도 Play를 끄지 않는다.** 자신이 시작했거나 넘겨받은 uplay Play에서 저장한 뒤 `uplay_session(action="reload", files=[내가 고친 .cs])`로 적용한다. `NEEDS_COMPILE`이 올 때만 `stop`하고 정상 컴파일한다.
- 컴파일·테스트, Play, 촬영 단계가 끝나거나 분석·코드 수정으로 넘어갈 때, 그리고 턴을 끝내기 전에 성공·실패 모두 본인이 시작했거나 넘겨받은 Play를 정리하고 `release(resource, note="결과와 주의사항")`한다. uplay로 시작해 치트·주입 없이 쓴 Play는 끄기 전에 `release(resource="unity", keepPlay=true, note=...)`를 먼저 부른다. 다음 세션이 Play를 원하면 켠 채 넘어가고, `stop_play_first`가 오면 `stop`한 뒤 다시 반환한다. `playKept=true`로 받았으면 `start`를 불러 `REUSED`로 이어 쓰고, 조건이 다르면 `stop` 후 새로 시작한다. 연결이 끊기면 멈추고, 다시 받은 뒤 상태를 확인한다.
- Codex의 [호출 방법](Tools/AgentBridge/README.md#codex-호출), 대기 취소, 세션 간 메시지는 [사용법](Tools/AgentBridge/README.md)을 따른다.

## 기록과 정리

작업을 마칠 때 한 번만 한다. 단계마다 반복하지 않는다.

- 여러 세션에 걸치는 작업은 `docs/work-status/<작업명>.md`의 「현재 상태」를 고쳐 쓴다. 새 문서를 만들었을 때만 [위키](docs/wiki/README.md)에 링크를 추가한다. 한 번에 끝난 수정은 최종 보고로 충분하다.
- 임시 파일은 `output/<작업명>/`에 두고 작업이 끝나면 직접 지운다. 결과가 Unity에 반영되면 촬영 프레임, 시험 렌더, 이전 리비전, 중복 zip도 지운다. 최종 편집 원본, 구매·생성 원본, 재생성 스크립트, 문서가 인용하는 대표 이미지는 남긴다.
- `docs/_archive/`와 `output/`은 현재 지시나 완료 근거가 아니다.

세부 기준은 [작업 하네스](Tools/Harness/README.md)에 있다. 일을 나눠 맡길 때는 [역할 분담](Tools/Harness/ROLES.md)을 본다.

## 작업별 참고

규칙(`.claude/rules/`)과 스킬(`.claude/skills/`)은 Codex도 직접 열어 쓴다.

### 코드·데이터

| 작업 | 문서 | 놓치기 쉬운 점 |
|---|---|---|
| C# 코드 | [구조 경계](.claude/rules/architecture.md), [컨벤션](.claude/rules/code-conventions.md), [판단 기준](Assets/docs/guide/CODE_AUTHORING_GUIDE.md) | 핫패스 할당 금지. 하위 모듈에서 매니저 싱글톤을 새로 참조하지 않음. 스크립트 이동 시 `.meta` 동반 |
| C# 컴파일(Unity MCP) | [Hot Reload](Assets/docs/guide/HOT_RELOAD_USAGE_GUIDE.md) | 지원되는 변경은 Hot Reload, 아니면 정상 컴파일. 재시작을 기본 해법으로 쓰지 않음 |
| 플레이 확인·입력·치트·맵 검증 | [playtest 스킬](.claude/skills/uplayground-playtest/SKILL.md) | `uplay_*` 도구와 격리 저장 사용 |
| 몬스터 AI·공격 패턴 수정 전후 비교 | [일대일 자동 전투 도구](Tools/AgentMcp/Duel/README.md) | 격리 Play에서 같은 프로필·시드로 전투 로그와 영상을 비교한다. 체력·강인도 보정과 내부 판정 시점 조회를 사용하므로 체감 난이도는 사용자 테스트로 확인한다. |
| 테스트 범위·버그 제보 | [테스트 지침](Assets/docs/guide/TEST_VALIDATION_GUIDE.md), [qa-intake 스킬](.claude/skills/qa-intake/SKILL.md), [품질 검수](Assets/docs/guide/INGAME_QUALITY_REVIEW_GUIDE.md) | 품질 검수는 큰 기능을 인수할 때만 사용 |
| 전투(BT·Ability·MotionSet) | [전투 저작](Assets/docs/guide/COMBAT_SYSTEM_AUTHORING_GUIDE.md), [Ability 계약](.claude/rules/gameplay-ability.md), [GAS 스킬](.claude/skills/generate-gas-ability/SKILL.md), [BT 스킬](.claude/skills/generate-bt-json/SKILL.md) | 판단은 BT, 수치는 GAS, 타이밍은 MotionSet |
| 카메라 | [이식 경계](Assets/docs/guide/CAMERA_MODULE_PORTABILITY_GUIDE.md), [가림](Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md) | Camera 내부에서 `Svc`·`IWorldActor`를 직접 쓰지 않음 |
| UI | [UI/UX 규약](Assets/docs/guide/UI_UX_AUTHORING_GUIDE.md) | 모든 트윈에 `SetUpdate(true)`. 키보드·패드 모두 확인. 이미지는 `Assets/04.Images/`, `Assets/ExternalAssets/UI/`에서 조달 |
| Editor 데이터 도구 | [안전 규칙](.claude/rules/editor-data-tools.md) | GUID→path 순 식별, 실패하면 Undo 전체 롤백 |

### 이야기·콘텐츠

| 작업 | 문서 | 놓치기 쉬운 점 |
|---|---|---|
| 스토리 | [스토리 스킬](.claude/skills/uplayground-story-writing/SKILL.md), [플롯 지침](Assets/docs/guide/STORY_PLOT_AUTHORING_GUIDE.md) | 장면마다 플레이어의 행동과 발견 순서를 정함 |
| 대사 작성·개선 | [대화 작성 스킬](.claude/skills/uplayground-dialogue-writing/SKILL.md) · [한국어 대사](Assets/docs/guide/game_dialogue_natural_korean_guide.md) | 화면에서 읽는 텍스트로 완성. 상대의 앞말과 관계에 따라 반응을 구분 |
| 대사 검수 | [대화 검수 스킬](.claude/skills/uplayground-dialogue-review/SKILL.md) | 실제 분기, 공유 대사, 주인공 교체, 재방문을 대조하고 이름을 가려 읽기 |
| 퀘스트·아이템·제작·FlowGraph | [컨텐츠 저작](Assets/docs/guide/CONTENT_SYSTEM_AUTHORING_GUIDE.md) | ID·GUID 보존. 역순 진행과 저장/로드에서 막히지 않게 함 |
| 월드 이벤트·대사 Bake | [계약](docs/dialogue-bake/CONTRACT.md), [절차](docs/dialogue-bake/PIPELINE.md) | 잠금과 수동 편집 보존. 배포는 사용자 검수 후 |

### 캐릭터·모션

플레이어 모델 프리팹은 `Assets/03.Prefabs/Actor/Player/Models/PlayerModel_{이름}.prefab`만 생성·수정한다. Addressables의 `Player Models`에서 GUID를 대조한다. `Assets/08.Models/Characters/Runtime/Player/` 아래에는 메시·재질 등 부품만 두며 프리팹과 사본을 만들지 않는다.

Tripo 기반 플레이어블 캐릭터는 원본 메시 품질을 유지한다. 거리별 LOD 메시를 만들거나 연결하지 않고 Unity Generate Mesh LODs와 LODGroup도 사용하지 않는다.

| 작업 | 문서 | 놓치기 쉬운 점 |
|---|---|---|
| 휴머노이드 캐릭터 | [캐릭터 제작 스킬](.claude/skills/uplayground-character-production/SKILL.md) | 편집 원본, 외형 비교본, 실제 플레이어 프리팹을 구분 |
| Blender 캐릭터 제작·원화처럼 개선·얼굴과 헤어 조형·다각도 검수 | [캐릭터 조형과 시각 검증](.agents/skills/blender-character-refinement/SKILL.md) | 복제본에서 국소 수정하고 원화·이전·후보 이미지를 직접 열어 판정 |
| 기존 Tripo 얼굴을 원화에 맞춰 퀄업 | [Tripo 얼굴 360° 개선](.agents/skills/tripo-face-360/SKILL.md) | ImageGen으로 원화 360°를 먼저 완성하고 그 형태를 따라 조형한다. 보고서에 라온과 원화 비교 사진을 함께 넣는다. |
| 교체 의상 제작·착탈·관통 | [원형 몸체에 의상 맞추기](.claude/skills/uplayground-outfit-fitting/SKILL.md) | 몸을 유지하고 옷의 형태와 가중치를 맞춘다. 착탈과 착의 중 외형을 따로 확인 |
| 몬스터·NPC·펫 외형과 전용 모션 | [액터 아트 스킬](.claude/skills/uplayground-actor-art/SKILL.md) | TPS 거리의 실루엣, 접지, 공격 접촉 확인 |
| 표정·발음·홍채 | [Facial 스킬](.claude/skills/uplayground-facial/SKILL.md) | 저장한 프리팹 화면과 베이크 영상을 따로 확인 |
| P09 교체 얼굴 | [P09 Tripo 스킬](.claude/skills/uplayground-p09-builder-tripo/SKILL.md) | 대상마다 독립된 Tripo 원본 메시를 가공. 공용 얼굴 변형이나 깊이 전사로 대체 금지 |
| P09 의상 | [P09 의상 스킬](.claude/skills/uplayground-p09-outfits/SKILL.md) | 착용 상태에서 천 물리와 관통 확인 |
| 궁극기 모션 | [궁극기 스킬](.claude/skills/uplayground-ultimate-animation/SKILL.md) | 구매 모캡을 편집. 무기 궤적은 30fps 연속 영상으로 확인 |
| 이동·발 접지 | [이동 스킬](.claude/skills/uplayground-locomotion/SKILL.md) | 한 액터에서 맞춘 수치를 다른 액터에 일괄 적용하지 않음 |
| 렉돌 | [렉돌 스킬](.claude/skills/uplayground-ragdoll/SKILL.md) | 스폰 프리팹 GUID와 기존 본별 조정 확인 |
| 무기 모션 이식 | [리타게팅](Assets/docs/guide/WEAPON_MOTION_RETARGETING_GUIDE.md) | Constraint 오차만으로 정렬 완료를 판정하지 않음 |
| NPC 일상 모션 | [NPC 모션](Assets/docs/guide/NPC_DAILY_ANIMATION_AUTHORING_GUIDE.md) | 기존 클립 재사용 우선 |
| FX | [VFX 스킬](.claude/skills/uplayground-vfx/SKILL.md) · [타격 VFX 스킬](.agents/skills/uplayground-impact-vfx/SKILL.md) | 휘두름과 기술은 MotionEvent, 명중은 ContactFeedbackSO로 구분하고 기존 입자 풀 사용 |

### 월드·환경

| 작업 | 문서 | 놓치기 쉬운 점 |
|---|---|---|
| 맵·지형·물·배치 | [맵 저작](Assets/docs/guide/OPENWORLD_MAP_AUTHORING_GUIDE.md), [배치 도구](Assets/docs/guide/MAP_PLACEMENT_TOOL_GUIDE.md), [지형·물 교훈](Assets/docs/guide/TERRAIN_WATER_ART_LESSONS.md) | 치수는 프로젝트에서 직접 측정. 겹침, 경사면 접지, 건물 반복 확인 |
| 소품·건물 | [환경 에셋 스킬](.claude/skills/uplayground-environment-assets/SKILL.md), [Tripo 건물 스킬](.claude/skills/uplayground-tripo-building/SKILL.md), [자연물 스킬](.claude/skills/organic-modeling-quality/SKILL.md), [드롭 아이템 스킬](.claude/skills/drop-item-world-model/SKILL.md) | 신규 모델은 Blender MCP, 텍스처는 ImageGen. [제작 경로](Assets/docs/guide/WORLD_OBJECT_PRODUCTION_GUIDE.md) |
| 구조물의 카메라 가림 | [배치 점검표](Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md#신규-건물구조물-배치-체크리스트) | 지정 원본은 `Assets/10.Datas/Camera/CameraOccluderNameRules.asset`. 프리팹·씬에 `CameraOccluder`를 심지 않음 |
| 월드 도로 | [도로 지침](docs/전달용/world_road/world_road_generation_guidelines.html) | 노견 포함 전체 폭 검사, TPS 카메라 확인 |
| WorldToon 셰이더 | [통합 계약](Assets/docs/design/world-art/environment/WORLDTOON_EXISTING_INTEGRATION.md) | 기존 lilToon·반응형 환경 재질을 덮어쓰지 않고 복제본에 적용 |
