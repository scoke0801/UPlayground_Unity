# AsterBase 공용 몸체 후보

## 현재 Unity 적용본

[팔꿈치 전후 확대 비교](../../ArtSource/AsterBase/Elbow/index.html) · [동기화 영상](../../ArtSource/AsterBase/Elbow/Elbow.mp4) · [윤곽·관절 비교](../../ArtSource/AsterBase/Contour/index.html) · [목과 체형 비교](../../ArtSource/AsterBase/Form/index.html) · [현재 패키지](../../ArtSource/AsterBase/Elbow/AsterElbow.zip) · [사용법](../../ArtSource/AsterBase/Form/README.md)

가슴과 팔꿈치를 세분화한 뒤 방어 0.22초에서 남은 V자 파임을 보정했다. 양팔 단면을 정리하고 팔꿈치 안쪽에 본 영향을 넓게 분산했다. 이전 세분화본과 같은 83,566 삼각형이다. 팔 이외의 정점 좌표와 표정·체형 키 변위는 동일하다. Unity 프리팹 7종의 Humanoid, 본 71개, 키 17개와 물리 루트 2개를 확인했다. 5개 모션 120자세에서 팔꿈치 주변 2mm 초과 모서리의 최단 비율은 방어 36%, 달리기 26%로 일부 압축이 남는다. 4개 동작을 같은 카메라에서 30fps 172프레임으로 비교했다. 실제 플레이와 성능은 미검증이다.

축소 키의 국소 음영 오류를 막기 위해 FBX의 Blend Shape Normals는 Import로 유지한다. 기본 자세와 대기 0.22초에서 상체 본과 목 본 사이 각도는 각각 23.7°, 33.5°다. 대기 중 숙이는 동작은 유지했다.

Unity의 AsterMotion.fbx는 기존 GUID를 유지하고 목 웨이트를 보정했다. 기본 좌표와 얼굴 키 15개의 좌표는 원본과 동일하다. 체형 키 ReducedBust와 DefinedAbs는 각각 가슴 돌출과 복부 굴곡을 조절한다. [축소](../../Assets/08.Models/Characters/AsterMotion/AsterMotion_Reduced.prefab) · [복근](../../Assets/08.Models/Characters/AsterMotion/AsterMotion_Athletic.prefab) · [동시 적용](../../Assets/08.Models/Characters/AsterMotion/AsterMotion_ReducedAthletic.prefab). 복근 음영은 피부색별 별도 재질이다.

대기 0.22초 목 주변 최대 모서리 길이 비율은 4.39배에서 1.49배로 감소했다. Unity 공용 5클립 각 24자세에서 목 주변 2mm 초과 모서리의 최대치는 1.96배 미만이다. 달리기 중 목 뒤 일부가 0.468배까지 압축된다. 새 프리팹의 체형 값·재질과 물리 본 참조, 밉맵 17종, 브라우저 사진 20장과 윤곽 비교 12장 확인. 새 체형 물리·의상·실제 TPS 미검증, 사용자 품질 검수 대기.

## 목 보정 이전 AsterMotion 보관본

[고해상도 비교실](../../ArtSource/AsterBase/Review/index.html) · [오프라인 ZIP](../../ArtSource/AsterBase/AsterReview.zip) · [분리 안구 제작 지침](../../.claude/skills/uplayground-character-production/references/eyes.md)

Unity 프리뷰에서 1.5배 해상도로 렌더링 후 PNG 39장을 저장했다. 전신 3방향은 2160×3840, 상반신·표정·관절은 2304×2304다. 브라우저에서 이미지 크기와 겹쳐 보기 정렬을 확인했다. 원본 2K 텍스처의 한계는 남는다. Tripo P2의 안구 생성 사례는 제작 지침에 반영했으며 AsterMotion의 시선 구조는 변경하지 않았다.

[패키지](../../ArtSource/AsterBase/Motion/AsterMotion.zip) · [사용법](../../ArtSource/AsterBase/Motion/README.md) · [기본 프리팹](../../Assets/08.Models/Characters/AsterMotion/AsterMotion_Natural.prefab) · [물리와 표정 영상](../../ArtSource/AsterBase/Motion/AsterMotion.mp4) · [표정 비교](../../ArtSource/AsterBase/Motion/Expressions.jpg) · [피부 비교](../../ArtSource/AsterBase/Motion/Skins.jpg)

원본에서 분리해 피부의 국소 형태·채색과 광택을 조정했다. 색상 4종, 블렌드셰이프 15개와 얼굴 클립 15개를 제공한다. 시선과 입은 메시 변형이며 안구 회전이나 구강 내부는 없다. 프리팹의 자동 표정 재생과 실제 플레이어 연결은 하지 않았다.

- Unity Humanoid 71본, 좌우 가슴 MagicaCloth 2 BoneSpring. 빈 씬 Play에서 진폭 39mm, 3Hz 상하 이동 시험 두 번. 최대 변위 약 16~17mm, 정지 후 잔차 0.001mm 미만. 영상 30fps 240프레임 확인.
- Blender 기본 굽힘 41자세에서 2mm 초과 모서리의 길이가 절반 미만인 최대 개수는 기존 262개에서 0개로 줄었고 두 배 초과도 0개다. 무릎 80도·팔꿈치 82도 등 시험 각도를 1.22배로 올리면 최대 26개가 절반 미만이다. 짧은 모서리나 자가 관통까지 보장하는 지표는 아니다.
- Unity 프리뷰 공용 모션 60자세 정점 수·경계 크기와 얼굴 밉맵 13종 통과. 의상 관통·무기 파지·실제 TPS는 미검증이며 미술 품질은 사용자 테스트 대기.

## AsterBase 원본

[패키지](../../ArtSource/AsterBase/AsterBase-Package.zip) · [신규 4면도](../../ArtSource/AsterBase/Reference/Sheet.png) · [Unity 프리팹](../../Assets/08.Models/Characters/AsterBase/AsterBase.prefab) · [영상](../../ArtSource/AsterBase/AsterBase.mp4) · [비교 화면](../../ArtSource/AsterBase/UnityReview.jpg)

성인 여성형 1종을 168cm로 설정했다. 가슴은 둥글고 위로 받쳐진 형태로 원화에서 조정했다. 헤어·의상·표정 리그·가슴 물리는 포함하지 않았다. 로컬 아트 경로는 Git 추적 대상에서 제외되어 있다.

Tripo 생성 작업 `01a2a340-0673-70ab-8165-c5deace66e1f`, 리깅 작업 `01a2a341-833f-785f-a717-1ef16b3be06a`. 원본 메시로 스킨을 전사하고 손발과 종아리 등의 틈을 메운 뒤 팔꿈치와 무릎 웨이트를 보정했다.

- Blender 굽힘 41개 자세에서 원래 2mm보다 긴 모서리 중 두 배 이상 늘어난 곳은 없었다. 깊은 굽힘에서 절반 미만으로 압축되는 모서리는 최대 262개였다. 눈·입 장식에 열린 경계가 남고 면적이 매우 작은 삼각형도 있어 폐곡면 용도로는 부적합하다.
- Unity Humanoid Avatar 유효, 본 67개 중 손가락 30개 포함 52개 매핑, 참조 누락 0개. 54,122 삼각형. 얼굴 포함 2K 텍스처의 밉맵 비활성화 검사 9종 통과.
- Unity 프리뷰에서 대기·걷기·달리기·방어·베기 각 12개 자세의 정점 수와 경계값 확인. 영상은 회전과 대기 외 네 동작을 무기 없이 담았다.

기존 플레이어는 교체하지 않았다. 체형과 변형 품질은 사용자 테스트 대기. 실제 TPS 접지와 무기 파지, 개별 의상 스키닝과 관통은 미검증이다.
