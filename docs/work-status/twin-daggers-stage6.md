# 월영(Woryeong) 6단계 새 세션 요청문

> 아래는 r07 당시의 요청 기록이다. 현재 작업은 [월영 T14 정본](twin-daggers.md#현재-상태)에서 이어간다.

아래 코드 블록 전체를 새 세션에 붙여 넣는다.

```text
TwinDaggers 사막 부족 쌍단검 암살자의 6단계 리그와 게임 검수를 진행해줘. 계획만 작성하지 말고 실제 제작·비교·수정·재검증까지 이어가줘.

저장소 루트에서 AGENTS.md, docs/wiki/world-art.md의 TwinDaggers 행, docs/work-status/twin-daggers.md를 읽고 $uplayground-character-production을 적용해줘. 저장소의 .claude/skills/uplayground-character-production/SKILL.md와 references/resources.md 6절, references/review.md의 Humanoid 제작과 대상 모션 비교를 따라줘. 외형과 리깅에는 $uplayground-actor-art를 함께 사용해줘.

사용자가 확정한 착의 외형 정본은 ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend야. SHA-256은 9644AD507D43EB4CDA8939A8C49BD1D665AA5AA6D48B480C968C4F69E508E3D6이야. ArtSource/TwinDaggers/Modular/04_review/lite07/index.html 오른쪽 r07과 metrics.json을 대조해줘. Git 추적 밖의 파일도 확인하고 정본과 비교 자료를 보존해줘. finish07.py는 r07을 덮어쓰므로 그대로 재실행하지 말고 별도 Humanoid 작업 사본과 출력 폴더를 사용해줘.

1. r07은 Blender 착의 A 자세 기준 13개 메시, 12개 재질, 무기 포함 79,669삼각형이야. 얼굴 인상·정수리와 귀 주변 모발·땋은 머리·두건·착의 마스크·팔꿈치 보정·양손 파지·칼집 위치를 보존해줘. 원본과 같은 구도로 기준 컷을 남기고 변형 문제가 있는 곳만 수정해줘.
2. 프로젝트의 공용 Humanoid 규격에 맞춰 리깅과 스키닝을 진행해줘. T 자세, 축·스케일, 손가락·발끝, 양손 무기 소켓과 허리 칼집, 모발·의상 보조 본을 확인해줘. Blender 노드의 색상·직물·가죽·금속 표현은 필요한 지도를 베이크하고 프로젝트 재질로 재현해줘. 광원에 따라 바뀌는 음영이 중복되지 않게 해줘.
3. Unity에 FBX를 Humanoid로 임포트하고 유효 Avatar, humanScale, 별도 검수 프리팹과 재질을 확인해줘. 실제 소비 프리팹과 기준 캐릭터를 먼저 조사하고 기존 플레이어를 임의 교체하지 마. 전후 외형과 Unity의 실제 정점·삼각형·재질 비용을 기록해줘.
4. 실제 장비와 플레이어 정의에서 AbilitySetSO → AbilityAttackInfo.motionKey → MotionSet → AnimationClip을 추적해줘. 기준 캐릭터와 TwinDaggers에 같은 공용 클립을 적용하고 물리를 끈 동일 시점 비교 후 IK와 물리를 켠 원속도 연속 재생을 확인해줘. 대기·이동 두 주기 이상·방어·일반 및 강공격·중단과 복귀에서 발 미끄러짐, 무릎, 양손 파지, 검 끝 궤적과 판정, 머리·두건·의상 관통을 점검해줘. 쌍단검 전용 경로가 없으면 사용한 대체 공용 모션과 미검증 항목을 구분해줘. 전용 컨트롤러나 공용 클립 변경으로 오차를 감추지 마.
5. 최악 프레임을 찾아 보정하고 동일 조건으로 재검사해줘. Blender와 Unity 비교 컷, 원속도 영상, 사용 클립과 측정값, 남은 문제를 한국어 HTML로 정리해줘. 정지 화면·실제 모션·인게임·사용자 판정을 구분하고 상태 문서와 위키를 갱신해줘. 기존 변경은 보존하고 별도 지시 없이 커밋이나 Player·Addressables 빌드는 하지 마.
```
