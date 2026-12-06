# 그루터기 트렌트 작업 상태

## 액터 ID 발급

- `StumpTreant`를 몬스터 타입으로 생성하고 `ActorDatabase`에 등록했다. Unity에서 `TryGetDefinition` 조회 결과와 동일 ID 등록 1건을 확인했다. [액터 정의](../../Assets/10.Datas/Actor/DataBase/StumpTreant.asset) · [액터 데이터베이스](../../Assets/10.Datas/Actor/DataBase/ActorDatabase.asset)
- 스폰 프리팹과 기본 능력치 프로필을 연결했다. Unity Editor에서 락온 대상 레이어와 몸체 중심을 확인했다. 실제 스폰과 락온 입력은 사용자 테스트 대기다. [락온 검증 기록](slime.md#몬스터-3종-락온-연결)

## 2026-12-05 외형 시안

- 내장 ImageGen으로 전면 사선·정면·후면 사선을 한 장에 담았다. [시안 원본](evidence/stump-treant/stump-treant-concept-v1.png) · [생성 프롬프트](evidence/stump-treant/imagegen-prompt.txt)
- 숲의 수호자 전투 화면의 어두운 나무껍질과 붉은 잎을 참고했다. 트렌트는 밝은 나이테가 드러난 낮고 넓은 몸통, 짧은 뿌리 팔과 발, 작은 호박색 눈을 제안한다. 크기는 성인 캐릭터의 무릎에서 허벅지 사이를 상정했다. [외형 참고 캡처](forest-warden-boss-evidence/zone-impact.png)
- 생성 이미지에서 세 방향의 몸통과 팔다리 형태를 확인했다. 시안은 사용자 확인 대기다. 모델링과 Unity 적용, Ent와 함께 등장하는 TPS 화면의 크기와 실루엣 확인은 미수행이다.

## 2026-12-05 Blender 외형 제작

- Astra 아티스트가 Blender MCP의 격리 장면에서 그루터기, 뿌리 팔과 발, 눈, 이끼, 붉은 잎을 모델링했다. 내장 ImageGen에서 만든 껍질과 절단면 알베도 두 장을 적용하고 원본에 패킹했다. [편집용 Blender 원본](../../Tools/CreatureArt/StumpTreant/StumpTreant.blend) · [껍질](../../Tools/CreatureArt/StumpTreant/T_StumpTreant_Bark.png) · [절단면](../../Tools/CreatureArt/StumpTreant/T_StumpTreant_Cut.png) · [텍스처 생성 프롬프트](evidence/stump-treant/imagegen-material-prompts.txt)
- Blender에서 원본을 다시 열고 FBX를 재임포트했다. 파츠 63개에 UV 누락·비다양체 모서리·퇴화면이 없었다. 최종 FBX는 메시 1개, 재질 7개, 삼각형 19,070개다. 폭 1.181m, 깊이 0.544m, 높이 1.048m로, 폭은 최초 예상 상한보다 약 3cm 넓다. Blender 정면은 -Y이며 발바닥 최저점은 Z=0이다. [전면](evidence/stump-treant/blender-front.png) · [후면](evidence/stump-treant/blender-rear.png) · [메시 검사](evidence/stump-treant/blender-mesh-check.json) · [내보내기 스크립트](../../Tools/CreatureArt/StumpTreant/export_preview.py)

## 2026-12-05 Unity 외형 임포트와 비교

- 첫 임포트에서 자기 교차 폴리곤 8개가 폐기됐다. Blender에서 절단면을 하나의 경사 평면으로 정리하고 전체 메시를 삼각화한 다음 같은 FBX GUID로 재임포트했다. 최종 Unity 삼각형 수는 Blender와 같은 19,070개이며, 재임포트 이후 새 오류와 경고는 0건이다. lilToon 재질 7개, 1024×1024 sRGB 텍스처 2개, UV0·노멀, +Z 정면, Y=0 접지를 확인했다. [Unity 외형 프리팹](../../Assets/08.Models/Characters/StumpTreant/StumpTreant_Visual.prefab) · [FBX](../../Assets/08.Models/Characters/StumpTreant/StumpTreant.fbx) · [임포트 검사](evidence/stump-treant/unity-import-check.json)
- Unity 격리 프리뷰에서 앞뒤와 일반 Ent를 함께 촬영했다. 새싹까지 포함한 트렌트 높이는 1.048m로, 같은 프리뷰의 일반 Ent 3.337m 대비 약 31%다. 밝은 나이테와 뿌리 발이 두 캐릭터의 높이 차이를 드러낸다. 실제 월드 배치와 TPS 플레이는 미수행이며, 필드 조명 아래서 눈과 나이테가 읽히는지는 사용자 테스트 대기다. 리깅·애니메이션·콜라이더·전투 데이터 저작은 미수행이다. [전면](evidence/stump-treant/unity-front.png) · [후면](evidence/stump-treant/unity-rear.png) · [Ent 비교](evidence/stump-treant/unity-ent-comparison.png)
- 외형 폴더와 `.meta`를 Git에서 추적할 수 있게 폴더 예외를 추가했다. Unity용 FBX와 해시가 일치하는 임시 전달 FBX를 정리했다. 제작 원본, 텍스처와 화면 근거를 보존했다.

## 전용 리그와 애니메이션 7종

기존 Blender 원본에 전용 리그를 넣고 30fps로 저작했다. Unity에서는 기존 외형 프리팹의 Generic Animator와 SkinnedMeshRenderer를 사용한다. 이동은 제자리 루프이며 나머지 클립은 한 번씩 재생한다. 공격 박자는 애니메이션의 접촉 자세를 기준으로 한 값이다.

| 클립 | 길이 | 동작 |
|---|---:|---|
| [Move](evidence/stump-treant/blender-animation-Move.mp4) | 0.93초 | 뿌리 발을 번갈아 들고 몸통과 팔을 흔든다. |
| [Hit](evidence/stump-treant/blender-animation-Hit.mp4) | 0.43초 | 짧게 뒤로 튕긴 뒤 중심을 되찾는다. |
| [Hurt](evidence/stump-treant/blender-animation-Hurt.mp4) | 1.07초 | 옆으로 크게 휘청이고 몸을 숙였다가 일어선다. |
| [Die](evidence/stump-treant/blender-animation-Die.mp4) | 1.87초 | 옆으로 쓰러져 마지막 자세를 유지한다. |
| [Attack01](evidence/stump-treant/blender-animation-Attack01.mp4) | 1.10초 | 몸을 비틀었다가 한 팔로 후려친다. 접촉 자세는 0.53초다. |
| [Attack02](evidence/stump-treant/blender-animation-Attack02.mp4) | 1.53초 | 양팔을 높이 들었다가 내려찍는다. 접촉 자세는 0.83초다. |
| [Attack03](evidence/stump-treant/blender-animation-Attack03.mp4) | 1.27초 | 몸통을 뒤로 당겼다가 앞으로 들이받는다. 접촉 자세는 0.53초다. |

Unity 격리 프리뷰에 같은 프리팹을 배치해 일곱 클립을 샘플링했다. 위쪽 왼쪽부터 이동·짧은 피격·큰 피격·사망, 아래쪽 왼쪽부터 공격 1·2·3이다. 실제 전투에서의 발동·타격 판정과 TPS 플레이는 미수행이다. [Unity 대표 자세](evidence/stump-treant/unity-animation-poses.png)

최종 FBX를 Blender에 다시 불러온 뒤 모든 프레임의 루트 이동이 0이고 사망 마지막 10프레임 구간의 정점 변위가 0임을 확인했다. Unity 프리팹에서도 본 12개, 재질 슬롯 7개를 확인했다. 모든 프레임에서 스킨 메시를 샘플링한 결과 최저점의 지면 침투량은 0.001mm 미만이었고, 이동 루프 시작·끝 자세의 최대 정점 차이도 0.001mm 미만이었다. [Blender 왕복 검사](evidence/stump-treant/blender-animation-check.json) · [Unity 클립별 검사](evidence/stump-treant/unity-animation-check.tsv)
