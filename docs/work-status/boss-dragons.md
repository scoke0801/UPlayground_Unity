# 보스 후보 드래곤 외형 3종

## 현재 상태

Unity에서 [드래곤 3종의 프리팹과 근접 메시](../../Assets/08.Models/Characters/Production/Monster/BossDragons)를 확인했다. 미술 품질은 사용자 확인 대기. 전투 액터 등록과 월드 배치는 포함하지 않았다.

## TerrorBringer 표면 수정

[Unity 같은 자세 비교](evidence/boss-dragons/TerrorBringerContour.jpg)는 왼쪽이 겹비늘 버전, 오른쪽이 현재 적용본이다. [포효 프리뷰](evidence/boss-dragons/TerrorBringerContour.mp4)는 Unity 분리 씬에서 1920×1080, 30fps로 촬영한 90프레임이다. [편집용 Blender 메시](evidence/boss-dragons/source/TerrorBringerSurface.blend)의 Contour 그룹은 추가한 정점이다.

금색 무늬가 반복되며 눈썹과 앞가슴의 흐름을 끊던 별도 비늘 70장을 제거했다. 기존 피부의 머리·목·가슴 주변에 정점 18,500개를 추가하고 원래 UV의 비늘 경계를 따라 굴곡을 조정했다. 근접 메시 81,500정점, 158,022삼각형이다. 기존 재질, 노멀·범프와 전환 설정을 유지했다. Unity 18개 클립에서 90개 자세의 정점 수와 좌표 유효성을 확인했다. 월드 플레이와 성능은 미검증이다.

## 근접 표면 조형

아래 겹비늘 기록은 Usurper와 SoulEater의 현재 버전 및 TerrorBringer의 이전 버전이다.

[Blender 무재질 비교](evidence/boss-dragons/SculptClay.jpg)와 [Unity 포효 자세 비교](evidence/boss-dragons/SculptUnity.jpg)는 왼쪽이 직전 63,000정점 버전, 오른쪽이 입체 비늘을 올린 버전이다. 위부터 Usurper, TerrorBringer, SoulEater 순이다.

| 대상 | 추가한 비늘 | 근접 정점 | 근접 삼각형 |
|---|---:|---:|---:|
| Usurper | 110 | 76,860 | 145,186 |
| TerrorBringer | 70 | 71,820 | 138,692 |
| SoulEater | 68 | 71,568 | 134,964 |

Blender에서 눈썹·볼·턱과 목에 겹비늘을 만들어 피부의 본 가중치를 옮겼다. 목 아래와 날개막은 기존 정점 위치를 조정했다. 비늘은 각각 닫힌 입체이며 피부와 한 메시 안에서 겹친다. 기존 알베도의 각질과 갑각 영역에 UV를 맞췄다. Unity에서 근접 메시의 인덱스를 32비트로 바꾸고 기존 GUID, 리그, lilToon 재질, 노멀·범프와 거리 전환 설정을 유지했다.

Unity에서 클립 53개의 시작부터 끝까지 각각 5개 시점에 BakeMesh를 실행했다. 265개 자세에서 정점 수와 좌표 유효성, 본과 바인드 포즈 수 일치를 확인했다. 모든 프레임의 비늘 간 관통과 실전 전투 성능은 검증하지 않았다.

[편집용 Blender 파일](evidence/boss-dragons/source/DragonSurface.blend)에는 세 메시와 UV, 본별 가중치 그룹과 추가 비늘을 선택하는 Scutes 그룹을 담았다. 리그와 재질은 Unity 프리팹에서 사용한다. Blender에서 파일을 다시 열어 정점 수와 UV, 그룹 수를 대조했다.

비늘 단면과 피부 삼각형의 교차를 21,980건 검사했다. Usurper의 Sleep 5개 자세에서 비늘 하나가 중심선 검사에서 빠져 단면 둘레까지 추가 검사했고, 모든 표본에서 접촉을 확인했다.

[Unity 근접 프리뷰 영상](evidence/boss-dragons/SculptPreview.mp4)은 분리한 프리뷰 씬에서 Scream을 30fps로 샘플링하고 양 눈을 추적해 촬영했다. 1920×1080 무음 260프레임이다. 격리 Play 세션 20261213_172011_106과 20261213_172442_014 모두 타이틀에서 컴파일 대기 상태가 지속되어 종료했다. 첫 세션에 입력 이벤트 DREM 관련 예외가 있었다. 새 메시의 월드 촬영과 일반 TPS 조작은 미검증이다.

## 이전 근접 비교

[이전 근접 포효 영상](evidence/boss-dragons/DragonCloseUp.mp4)과 [얼굴 비교](evidence/boss-dragons/FaceBeforeAfter.jpg)는 겹비늘과 두 번째 범프 적용 전 기록이다.

## 노멀과 범프

세 드래곤 모두 lilToon의 첫 번째 노멀 슬롯에 기존 2K `*_Fine.png`를 강도 1.04로 유지했다. 두 번째 슬롯에는 [Usurper](../../Assets/08.Models/Characters/Production/Monster/BossDragons/Usurper/Usurper_Height.png), [TerrorBringer](../../Assets/08.Models/Characters/Production/Monster/BossDragons/TerrorBringer/TerrorBringer_Height.png), [SoulEater](../../Assets/08.Models/Characters/Production/Monster/BossDragons/SoulEater/SoulEater_Height.png) 전용 높이 맵을 강도 0.48로 연결했다. 4K 알베도의 국소 명암 차이를 2K 흑백 높이로 추출하고 홍채 주변의 굴곡을 줄였다. Unity에서 sRGB를 끄고 Sobel 필터와 높이 0.018로 노멀 변환한 뒤 UV0에서 합성한다. 메시와 전환 설정은 유지했다.

세 재질의 활성 속성, 텍스처 GUID, 임포터와 각 프리팹의 공용 재질 참조를 대조했다. Unity에서 BC7 2048×2048 로드와 변환 후 법선 변화를 확인했다. 위 포효 영상과 얼굴 비교는 두 번째 범프를 추가하기 전 기록이다.

[Unity 근접 프리뷰](evidence/boss-dragons/NormalBump.jpg)는 왼쪽부터 두 맵 끔, 기본 노멀만 켬, 기본 노멀과 범프 모두 켬 순이다. 같은 포효 자세와 조명, 카메라에서 단계별로 프레임을 비교했다. 범프를 켜면서 RGB 채널별 절댓값 차이의 합이 9 이상인 픽셀은 1920×1080에서 각각 262,514개, 244,817개, 312,748개였다. 두 맵이 모두 화면에 반영됐다. 실전 이동 중의 반짝임과 성능은 미검증이다.

## 근접 화면 보강

기존 1,254px 전신 알베도에서 얼굴 UV 영역을 잘라 각각 ImageGen으로 다시 그렸다. [얼굴 원본 3장](evidence/boss-dragons/source)을 원래 위치에 맞춰 경계를 혼합했다. 전신 전체의 세부 묘사를 새로 그리지는 않았다.

| 대상 | 원본 영역 왼쪽 위와 가로×세로(px) | 근접 삼각형 | 주요 변경 |
|---|---|---:|---|
| Usurper | (834, 944) 420×310 | 117,906 | 홍채, 눈썹 비늘, 콧구멍, 잇몸 |
| TerrorBringer | (0, 0) 432×540 | 121,332 | 눈 주변 금색 문양, 턱 비늘, 치아와 입안 |
| SoulEater | (182, 426) 640×480 | 118,100 | 보랏빛 눈, 푸른 볼과 어깨의 겹비늘 |

Blender MCP에서 얼굴·목·날개 관절의 본 가중치와 곡률에 따라 필요한 변만 분할했다. 홍채 위치를 기준으로 눈꺼풀과 눈썹 능선의 높이를 조정했다. 원본 정점의 UV 변화 0, 위치를 소수 셋째 자리로 맞춰 검사한 열린 변 0개, 세 메시의 정점 수는 각각 63,000개다. 근접 메시의 기존 GUID와 본·클립, 전환 설정은 유지했다.

Unity가 불러온 공용 lilToon 재질에 4K 알베도 `*_Portrait.png`(BC7), 2K 노멀 `*_Fine.png`(BC7), 2K 발광 `*_Glow.png`(DXT1)를 연결했다. 홍채의 명암에서 발광량을 구하고 눈 주변의 범프를 약화했다. 공용 재질이므로 다른 거리에서도 새 텍스처를 사용한다. 근접 삼각형 수와 텍스처 메모리가 늘었으며 최신 버전의 전투 FPS는 측정하지 않았다.

RiverBasin4km 격리 세션 `20261213_163707_129`에서 Scream을 30fps로 샘플링하고 BakeMesh로 양 눈을 추적해 1920×1080 무음 260프레임을 촬영했다. 같은 카메라로 직전 메시와 재질을 복원해 비교했다. 일반 전투 카메라 검증은 미수행이다. 월드 진입 중 하단과 같은 지형 나무 ID 불일치가 1건 기록됐다.

격리 Play 종료 후 Unity Edit Mode에서 53클립의 각 5개 시점을 확인했다. 모두 63,000개 정점의 좌표가 유한했다. 개별 클립의 시각적 교차나 접지 판정은 포함하지 않았다.

## 형태 보정과 거리별 메시

[이전 포효 영상](evidence/boss-dragons/BossDragonsLOD.mp4)과 아래 수치·검증은 근접 화면 보강 전 기록이다.

Blender MCP에서 본 가중치로 목·가슴·턱·날개 관절을 구분해 곡면과 볼륨을 조정했다. 기존 `*_Curved.asset`의 GUID를 유지했다. UV 경계의 정점 변위를 맞추고 면이 뒤집히는 곳은 보정량을 줄였다. 중거리와 원거리에는 각각 `*_LOD1.asset`, `*_LOD2.asset`을 쓴다. 세 단계가 같은 본·재질을 공유한다.

| 대상 | 근거리 삼각형 | 중거리 삼각형 | 원거리 삼각형 | CPU BakeMesh 평균 ms (근·중·원) |
|---|---:|---:|---:|---|
| Usurper | 77,312 | 19,328 | 4,832 | 0.324 / 0.113 / 0.054 |
| TerrorBringer | 74,976 | 18,744 | 4,686 | 0.309 / 0.099 / 0.035 |
| SoulEater | 61,824 | 15,456 | 3,864 | 0.274 / 0.074 / 0.028 |

Unity Editor에서 각 단계 100회 BakeMesh를 측정했다. 53클립의 각 5개 시점에서 인접 단계의 공통 정점을 비교해 최대 차이 3.8cm를 확인했다. 기준 높이 8.2 / 8.5 / 5.4m, LOD Bias 1에서 화면 높이 비율 39%와 13%에 전환한다. 정지 메시의 정점·변 중점 차이를 720p 기준으로 환산한 최댓값은 약 1px다. 모든 애니메이션에서 측정한 화면 오차는 아니다.

RiverBasin4km 격리 Play 세션 `20261213_160638_947`에서 프리팹의 단계별 재질을 임시로 빨강·초록·파랑으로 구분했다. [전환 사진](evidence/boss-dragons/LODSwitch.jpg)은 왼쪽부터 65%, 40.5%, 37.5%, 25%, 13.5%, 12.5%, 9.5% 순이다. 세 모델 모두 빨강 2회, 초록 3회, 파랑 2회로 각 구도에서 한 단계만 표시됐다. 포효 영상은 같은 세션에서 촬영용 렌더러에 단계별 BakeMesh를 적용해 화각을 좁혀 가며 기록했다. 1280×720 무음 30fps, 360프레임이다. 진입 중 아래의 지형 오류 1건이 다시 기록됐다.

같은 크기에서 한 마리만 렌더하고 화면을 읽은 시간의 중앙값은 근·중·원 순으로 Usurper 5.08 / 5.20 / 5.00ms, TerrorBringer 5.81 / 5.94 / 5.95ms, SoulEater 5.54 / 5.24 / 5.26ms였다. 단계별 예열 2회 후 9회씩 번갈아 측정했다. 범위가 겹쳐 렌더링 속도 향상은 확인하지 못했다. GPU 단독 비용과 다수 전투 FPS는 미측정이다.

## 곡면과 노멀 보강

[이전 영상](evidence/boss-dragons/BossDragonsCurved.mp4)과 [얼굴·목](evidence/boss-dragons/Relief.jpg), [턱·어깨](evidence/boss-dragons/Contours.jpg)는 LOD 도입 전 기록이다. 왼쪽은 1차 Toon 적용본, 오른쪽은 곡면 및 노멀 보강본이다.

Unity에서 읽은 원본 메시를 Blender MCP로 전달해 삼각형 변을 법선 방향에 맞춰 두 차례 세분화했다. UV 경계 양쪽에 같은 변위를 적용하고 새 정점의 본 가중치를 보간했다. 원본 FBX와 리그는 유지했다. 새 메시를 `*_Curved.asset`으로 저장했다.

| 대상 | 기존 삼각형 | 적용 삼각형 | 정점 | 본 |
|---|---:|---:|---:|---:|
| Usurper | 4,832 | 77,312 | 42,182 | 119 |
| TerrorBringer | 4,686 | 74,976 | 39,584 | 83 |
| SoulEater | 3,864 | 61,824 | 33,899 | 57 |

기존 노멀과 ImageGen 알베도의 명도 기울기를 합성해 2048×2048 접선 공간 노멀 `*_Relief.png` 3장을 만들었다. lilToon의 노멀 강도를 0.38에서 1.15로 조정하고 반사광과 그림자 경계를 조율했다. 저장 후 Unity에서 세 재질과 메시 연결을 다시 확인했다.

53클립에서 각 5개 시점을 BakeMesh로 비교했다. 기존 정점의 위치 차이는 최대 0.08mm 미만이었다. 새 정점의 모든 자세에서 교차 여부를 검사하지는 않았다. 격리 세션 `20261213_155413_845`에서 포효 260프레임을 같은 방식으로 촬영하고 종료를 확인했다. 이전과 동일한 지형 오류가 진입 중 1건 발생했다. 전신 거리에서는 차이가 작다. 삼각형 수는 16배이며 LOD와 다수 동시 렌더링 비용은 미검증이다.

## 제작과 검증

[액터 아트 지침](../../.claude/skills/uplayground-actor-art/SKILL.md)에 따라 로컬 구매본 `Assets/ExternalAssets/Character/FourEvilDragonsPBR`의 프리팹을 복제했다. 이 패키지의 메시·Avatar·Animator Controller·클립·노멀·발광 맵을 참조하므로 동일한 GUID의 구매본이 필요하다.

| 프리팹 | 원본 색상 | ImageGen 알베도 | Unity 컨트롤러 클립 수 |
|---|---|---|---|
| [Usurper](../../Assets/08.Models/Characters/Production/Monster/BossDragons/Usurper/Usurper.prefab) | Red | 붉은 비늘과 불씨가 흐르는 날개 | 18 |
| [TerrorBringer](../../Assets/08.Models/Characters/Production/Monster/BossDragons/TerrorBringer/TerrorBringer.prefab) | Grey | 청록 비늘, 금빛 흉갑과 날개 | 18 |
| [SoulEater](../../Assets/08.Models/Characters/Production/Monster/BossDragons/SoulEater/SoulEater.prefab) | Blue | 남색 등과 청록 불꽃 무늬 | 17 |

기존 알베도 UV 배치를 참조해 ImageGen으로 각각 다시 그렸다. Unity에서 세 장 모두 폭 1,254px로 로드되고 lilToon 재질에서 새 주 텍스처, 원본 노멀과 발광 맵을 읽는 것을 확인했다. 그림자 경계와 종별 림 색을 조정했다.

Blender MCP 격리 씬에서 각 메시의 UV 세트 1개와 면적 1e-10 미만 면 0개를 확인했다. FBX를 불러온 상태에서는 세 리그의 변형이 깨져 Armature 변형을 끄고 원형의 눈·날개·가슴 무늬를 확인했다. 리그와 메시를 재수출하지 않았다.

## 1차 Toon 적용 검증

[첫 영상](evidence/boss-dragons/BossDragons.mp4)과 [구매 원본 대비 비교](evidence/boss-dragons/Comparison.jpg)는 곡면 보강 이전 기록이다.

Raon 격리 세션 `20261213_153600_530`에서 임시로 배치했다. 같은 게임 프레임에서 여러 번 렌더할 때 스킨 자세가 갱신되지 않아 원본 Scream 클립을 30fps로 샘플링하고 매 프레임 BakeMesh로 변형된 표면을 촬영했다. 1280×720 무음 영상 260프레임에서 대표 프레임을 비교해 날개와 입 동작을 확인했다. 촬영용 오브젝트를 제거하고 Play 종료를 확인했다. 일반 TPS 조작과 AI 전투, 다른 클립의 접지는 미검증이다.

촬영 전 월드 진입 중 `InvalidOperationException: Terrain_1_4의 나무 원본이 ID 표와 다릅니다.`가 1건 기록됐다. 지형 데이터는 변경하지 않았다.
