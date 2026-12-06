# 거대 달팽이 몬스터 시안

## 액터 데이터 발급

스폰 프리팹과 기본 능력치 프로필을 연결했다. Unity Editor에서 락온 대상 레이어와 몸체 중심을 확인했다. 실제 스폰과 락온 입력은 사용자 테스트 대기다. [락온 검증 기록](slime.md#몬스터-3종-락온-연결)

몬스터 Actor ID `GiantSnail`과 표시 이름 ‘거대 달팽이’를 발급했다. 저장본에서 ID 정의와 데이터베이스의 GUID 참조가 각각 한 건임을 확인했다. [ActorDefinition](../../Assets/10.Datas/Actor/DataBase/GiantSnail.asset) · [ActorDatabase](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset)

ImageGen으로 강변 조우 장면과 모델링 참고용 측면을 한 장에 제작했다. [시안 원본](evidence/giant-snail/concept.png)

풍화된 사암과 이끼로 나선 껍데기를 표현하고, 몸은 무광의 올리브색으로 단순화했다. 인물 실루엣은 크기 비교용이다. 최종 크기와 등장 위치는 미정이다.

## 1차 외형 모델

Astra 아티스트가 Blender MCP로 사암 껍데기의 나선과 올리브색 몸통을 모델링했다. Blender 모델 기준 폭 3.427m, 길이 7.677m, 높이 4.983m다. 메시 18개에 UV가 있으며 1차 모델의 삼각형 수는 58,604개였다. [편집 원본](../../Tools/ArtSource/GiantSnail/GiantSnail.blend) · [Unity 모델](../../Assets/08.Models/Characters/GiantSnail/GiantSnail.fbx) · [ImageGen 껍데기 알베도](../../Assets/08.Models/Characters/GiantSnail/Textures/shell_albedo.png)

Unity Editor의 독립 프리뷰에서 모델을 인스턴스화해 렌더했다. 재질 9종, 껍데기 텍스처 연결, 눈이 +Z 쪽에 있는 것을 확인했다. 시안과 비교하면 몸통이 매끈하고 이끼가 둥근 알갱이처럼 보인다. 월드 조명과 플레이 거리에서의 인상은 사용자 확인 대기다. [Unity 화면](evidence/giant-snail/unity-preview.png) · [Blender 사선](evidence/giant-snail/blender-quarter.png) · [측면](evidence/giant-snail/blender-side.png) · [정면](evidence/giant-snail/blender-front.png) · [월드와 아트 위키](../wiki/world-art.md)

## 2차 외형 모델

나선 골을 깊게 파고 바깥 돌층에 단차를 냈다. ImageGen으로 만든 균열과 성장띠를 껍데기에 입히고 이끼를 표면에 밀착시켰다. 눈꺼풀과 입선을 다듬고 발 가장자리에 체중이 실리는 굴곡을 넣었다. [편집 원본](../../Tools/ArtSource/GiantSnail/GiantSnail.blend) · [Unity FBX](../../Assets/08.Models/Characters/GiantSnail/GiantSnail.fbx) · [2차 사암 알베도](../../Assets/08.Models/Characters/GiantSnail/Textures/shell_albedo_v2.png)

실측 폭 4.023m, 길이 7.663m, 높이 4.905m. 메시 22개, 삼각형 63,036개이며 모든 메시에 UV가 있다. Unity 재임포트 후 이전과 같은 카메라 방향과 조명에서 나선의 안쪽 골과 발의 눌린 윤곽을 비교했다. 옆에서 가까이 보면 눈자루와 머리가 만나는 경계가 일부 보인다. 월드 조명과 TPS 거리에서의 미술 인수는 사용자 확인 대기다. [Unity 전](evidence/giant-snail/unity-preview.png) · [Unity 후](evidence/giant-snail/unity-v2-preview.png) · [Blender 사선](evidence/giant-snail/blender-v2-quarter.png) · [정면](evidence/giant-snail/blender-v2-front.png) · [측면](evidence/giant-snail/blender-v2-side.png)

## 몸체 유체 재질

강변 슬라임의 젤 셰이더를 달팽이의 올리브색 피부와 밝은 발바닥에 적용했다. 몸체, 눈꺼풀, 더듬이에서 얇은 반사 띠가 흐른다. 반사광은 피부와 발바닥에 각각 0.52와 0.42를 적용했고 내부 핵 집광은 0으로 설정했다. Unity Editor에서 몸체 재질 두 슬롯, 사암 껍데기와 이끼 슬롯, 애니메이션 7개와 셰이더 오류 0건을 확인했다. 실제 월드 조명에서의 인상은 사용자 확인 대기다. [사선 프리뷰](evidence/giant-snail/unity-wet-quarter.png) · [측면 프리뷰](evidence/giant-snail/unity-wet-side.png)

## 애니메이션

기존 외형을 스키닝하고 30fps 클립 7개를 제작했다. 눈자루 접합 작업이 반영된 최종 FBX를 재임포트해 Unity Generic 모델의 스킨 메시 20개를 확인하고, 이들이 참조하는 본 11개의 자세를 클립마다 매 프레임 샘플링했다. Move만 반복으로 설정했다. [리그·액션 원본](../../Tools/ArtSource/GiantSnail/GiantSnail.blend) · [클립 포함 FBX](../../Assets/08.Models/Characters/GiantSnail/GiantSnail.fbx)

| 클립 | 길이 | 동작과 타이밍 |
|---|---:|---|
| Move | 1.60초 | 제자리에서 발을 수축·이완하며 기어간다. 처음과 끝의 본 자세가 일치한다. |
| Hit | 0.47초 | 짧게 움찔하고 원래 자세로 돌아온다. |
| Hurt | 1.27초 | 강한 충격에 목을 깊게 움츠렸다가 회복한다. |
| Die | 2.50초 | 앞몸과 눈자루가 처진다. 63~76프레임은 쓰러진 자세를 유지한다. |
| Attack01 | 1.27초 | 목을 당겼다가 머리로 정면을 민다. 접촉 18프레임, 0.57초. |
| Attack02 | 1.80초 | 몸을 한쪽으로 감았다가 껍데기를 옆으로 휘두른다. 접촉 29프레임, 0.93초. |
| Attack03 | 2.13초 | 앞몸을 세운 뒤 지면으로 내려찍는다. 접촉 40프레임, 1.30초. |

프레임은 Blender 시작 프레임 1 기준이며 시간은 클립 시작 기준이다. Blender의 몸통 정점 검사에서 바닥 관통이 없었다. Unity에서는 스킨 메시를 샘플 자세로 구워 공격 3종의 접촉과 사망 자세를 확인했다. 자세표의 행 순서는 Attack01, Attack02, Attack03, Die, Hit, Hurt, Move다. 월드 이동 속도, 전투 상태 전환과 판정 연결은 미검증이다. [연속 재생 영상](evidence/giant-snail/animation-preview.mp4) · [Unity 자세표](evidence/giant-snail/unity-animation-poses.png)

## 눈자루 뿌리와 머리 접합

양쪽 눈자루 아래쪽과 몸통의 겹친 면을 걷어내고 각 둘레를 연결해 뿌리가 머리로 넓어지도록 다듬었다. 국소 접합부에 스킨 웨이트를 보간했다. 최종 몸통의 비다양체 모서리·퇴화면은 0개다. Unity에서 20개 스킨 렌더러와 7개 클립을 확인했다. 각 클립 길이의 45% 지점에서 오른쪽 홍채 위치가 수정 전과 소수점 네 자리까지 일치했다. [Unity 오른쪽 전](evidence/giant-snail/eye-root-rig-before-right.png) · [오른쪽 후](evidence/giant-snail/eye-root-after-right.png) · [왼쪽 후](evidence/giant-snail/eye-root-after-left.png)
