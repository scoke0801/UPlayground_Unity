# 월영(Woryeong) · 쌍단검 암살자

[동료 등록과 출전 검증](party-seven.md) · ID 17 · [월영 검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Woryeong/Woryeong_Toon.prefab)

## 현재 상태

**2026-12-31 · 월영 이마와 두피 피부색 보정 · 사용자 승인 완료**

- [수정 전후 비교](../reviews/WoryeongScalp.png)는 위에서부터 헤어를 숨긴 전후, 착용한 전후다. [출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)에 [얼굴 메시 사본](../../Assets/08.Models/Characters/Runtime/Player/Woryeong/Refine/Woryeong_Scalp.asset)을 연결했다. [재생성 스크립트](../../ArtSource/Woryeong/Scalp/create.csx)는 Jaw17에서 이마의 덧칠 좌표와 정수리·귀 뒤의 피부색 혼합값만 조정한다. Skin18 재질과 헤어는 유지한다.
- 저장 후 Unity 편집 모드에서 헤어 표시·숨김 12방향과 눈 감기 정지 자세를 확인했다. 얼굴 형상, 스키닝, 기본 채색 UV와 눈 감기 3종의 위치 변위가 이전과 같다.

**2026-12-31 · 월영 얼굴 18차 출전 적용 · 사용자 테스트 대기**

- [9명 출전 얼굴의 24방향·거리 변화와 강 유역 낮·밤 비교](../reviews/Face18.html) · [월영 재질](../../Assets/08.Models/Characters/Runtime/Player/Woryeong/Refine/Skin18/) · [제작 자료](../../ArtSource/Woryeong/18_skin/).
- 월영은 Jaw17 얼굴 메시와 턱 외곽선 마스크, Light16 눈과 헤어를 유지한다. Skin18에서 기본 맵의 빈 검정 여백에 주변 채색을 확장하고 헤어 거리로 계산한 접촉 그늘과 Cover가 겹치는 강도를 줄였다. 기존 눈매·턱·표정 키와 피부 기본색은 그대로다.
- 봄·청운·단홍·금희·묵화·야월은 새 얼굴 재질에서 MSAA 경계의 UV 보간을 선택한다. 단홍과 금희는 먹선 알파도 조정했다. 은설·설화는 얼굴의 별도 외곽선 재질만 교체했다. 라온·화린은 참고 촬영만 했다.
- 강 유역 격리 Play에서 9명 모두 출전 재질 경로와 낮·밤을 확인했다. 월영은 가상 패드로 실제 카메라도 회전했다. 은설 얼굴 메시에는 눈 감기 키가 없다. 거리 검사는 24개 표본으로, 연속 이동 중의 모든 깜빡임과 전투·대화 표정은 미검증이다.

**2026-12-30 · 월영 턱선과 음영 17차 출전 적용 · 사용자 테스트 대기**

- [강 유역 턱 확대 비교](../reviews/WoryeongJaw17.png)에서 왼쪽이 16차, 오른쪽이 17차다. [월영 전용 메시와 재질](../../Assets/08.Models/Characters/Runtime/Player/Woryeong/Refine/Jaw17/) · [편집 원본과 재생성 스크립트](../../ArtSource/Woryeong/17_jaw/).
- 16차 턱끝 양옆의 꺾임을 줄이고 턱 밑에만 면을 추가했다. 노멀과 외곽선 마스크를 조정해 점처럼 끊기던 선을 완화했다. 턱과 목의 경계는 크게 확대하면 픽셀 단차가 일부 남는다. 얼굴 삼각형은 20,404개에서 23,542개로 늘었다. 16차 눈과 헤어, 공용 셰이더는 유지했다.
- 저장본에서 기존 정점의 UV 4개 채널과 눈 감기 3종의 위치 변위가 일치했다. 강 유역 격리 플레이에서 월영으로 교대한 뒤 검수용 카메라로 낮과 야간을 비교했다. 새 오류 없이 종료했다. 전투·대화 시선은 이번 검사에 포함하지 않았다.

**2026-12-30 · 월영 전용 얼굴 조명 16차 출전 적용 · 사용자 테스트 대기**

- [출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab) · [전용 메시와 재질](../../Assets/08.Models/Characters/Runtime/Player/Woryeong/Refine/Light16/) · [제작 자료](../../ArtSource/Woryeong/16_light/).
- 기존 출전 얼굴의 볼과 관자 노멀을 조정하고, HD02 헤어와의 거리를 이용해 피부 가림과 채광을 구웠다. 홍채와 모발 반사는 월영 전용 재질로 조정했다. 공용 셰이더와 기준광 설정은 유지했다. 얼굴 정점 11,722개의 위치, 삼각형, UV 네 채널, 접선, 양눈·좌우 눈 감기 변위가 이전본과 같다. 아래 15차 속눈썹 후보는 포함하지 않았다.
- 강 유역 격리 플레이에서 월영을 해금해 교대하고 낮과 22시 50분의 조명에서 각각 검수용 카메라로 6방향을 비교했다. 3.5m 이동 후 대기 복귀와 수정본 복원을 확인했고 새 오류는 없었다. 눈 감기는 정지 자세 비교이며 대화 자동 시선은 이번 검사에 포함하지 않았다.

**2026-12-30 · 눈매 복원 및 원화 폴리싱 검수본 완성 · 사용자 테스트 대기**

- [정면 5단계](../../ArtSource/Woryeong/15_eye/Review/Steps.jpg) · [강 유역 플레이 비교](../../ArtSource/Woryeong/15_eye/Review/Field.jpg) · [작업 기록과 검사](../../ArtSource/Woryeong/15_eye/README.md)
- 15차 검수 당시 출전 얼굴은 12차 표정 메시를 바탕으로 입술 보정이 들어간 `Refine/Portrait_IB_Face_Face_Retopo.asset`과 `Portrait_IB_Face_21_0`이다. HD02 피팅용 26차 얼굴과 다르다. 출전 좌표와 표정에서 [Tripo 복원본](../../ArtSource/Woryeong/15_eye/Woryeong_restore.blend)과 [폴리싱본](../../ArtSource/Woryeong/15_eye/Woryeong_polish.blend)을 따로 작업했다.
- 원본 윗다발 10개를 다시 붙이고, 눈꺼풀과 안구 깊이를 조절했다. 두 후보 모두 양눈과 좌우 감기 303자세를 두 가지 삼각형 배열로 검사했다. 강 유역에서 활성 월영의 메모리에만 후보를 연결해 촬영하고 원래 얼굴과 `dialogueFace` 연결 복귀를 확인했다.
- **출전본 미반영.** 승인된 HD02와 실제 프리팹은 유지했다. 승인 후 적용할 때는 추가 속눈썹의 실시간 동기화, 대화 중 자동 시선과 눈 감기가 겹치는 동작을 검증한다.

**2026-12-28 · 월영 HD02 헤어 연결 승인 완료**

- [실제 플레이어](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab) · [출전 6방향](../../ArtSource/Woryeong/14_hairHD02/Field.png) · [Unity 전후](../../ArtSource/Woryeong/14_hairHD02/Unity.png) · [저장본](../../ArtSource/Woryeong/14_hairHD02/Woryeong.png)
- [26차 얼굴 피팅 편집본](../../ArtSource/Woryeong/14_hairHD02/Woryeong_Hair_HD02.blend) · [Blender 전후](../../ArtSource/Woryeong/14_hairHD02/Blender.png) · [검사·재생성·이전 버전 복원](../../ArtSource/Woryeong/14_hairHD02/README.md). Unity는 기존 12차 얼굴에 맞춰 귀 뒤를 따로 조정했다. 얼굴·표정·의상·무기와 MagicaCloth 설정은 유지했다.
- 기존 헤어 4개를 메시 1개로 교체하고 머리와 좌우 옆머리 본에 새 가중치를 적용했다. 헤어 48,394 → 31,778삼각형, 재질 1개, PC 4K BC7이다. 무기 제외 총 190,020삼각형이다. 5동작 45시점과 격리 플레이에서 이동·방향 전환·공격 후 대기 복귀를 확인했다.
- [4면 원화](../../ArtSource/Woryeong/00_reference/hairHD02/sheet.png) · [Tripo HD 원본](../../ArtSource/Woryeong/01_tripo/hairHD02/Woryeong_HairHD02.glb) · [헤어 단독 편집본](../../ArtSource/Woryeong/01_tripo/hairHD02/Retopo/Woryeong_Hair_Retopo.blend) · [GLB](../../ArtSource/Woryeong/01_tripo/hairHD02/Retopo/Woryeong_Hair_Retopo.glb) · [감량 전후](../../ArtSource/Woryeong/01_tripo/hairHD02/Retopo/Compare.png) · [와이어](../../ArtSource/Woryeong/01_tripo/hairHD02/Retopo/Topology.png) · [검사](../../ArtSource/Woryeong/01_tripo/hairHD02/Retopo/validation.json) · [재생성](../../ArtSource/Woryeong/01_tripo/hairHD02/Retopo/Source/README.md)

**2026-12-28 · 월영 26차 Blender 귓불 접점과 귀 둘레 · 사용자 테스트 대기**

- [귀 360° 비교](../reviews/WoryeongEar360_26.html) · [정면·345°·210°·270° 확대](../../CharacterValidation/Woryeong26/Ears.png) · [26차 편집본](../../CharacterValidation/Woryeong26/Final/scene.blend) · [짝이 맞는 4K 얼굴 텍스처](../../CharacterValidation/Woryeong26/Final/Woryeong_Face.png)
- 양쪽 귓불 아래가 볼 뒤로 들어가도록 당겼다. 귀 앞의 세로 음영을 줄이고 오른귀 뒤에서 피부와 귓바퀴가 같은 기본 UV를 쓰던 부분을 분리했다. 26차 PNG는 26차의 UV에 맞는다. 25차 메시에는 단독으로 교체하지 않는다.
- [메시와 UV 검사](../../CharacterValidation/Woryeong26/checks.json)에서 분리한 영역의 UV 겹침은 1,708쌍에서 0쌍이 됐다. 수정 부위 메시의 자체 교차와 새로 뒤집힌 면은 0건이다. [픽셀 검사](../../CharacterValidation/Woryeong26/pixel-check.json)와 [검수 기록](../../CharacterValidation/Woryeong26/review.json)을 남겼다. Unity 프리팹은 변경하지 않았다.
- 눈매, 측면, 귀 앞뒤의 진단과 수정 순서를 [Tripo 얼굴 검수 지침](../../.claude/skills/uplayground-character-production/references/tripo-face.md)에 반영했다.

**2026-12-28 · 월영 25차 Blender 귀 채색 · 귓불과 귀 앞뒤 수정 요청**

- [귀 채색 360° 비교](../reviews/WoryeongEar360_25.html) · [정면과 양쪽 45° 확대](../../CharacterValidation/Woryeong25/Ears.png) · [25차 편집본](../../CharacterValidation/Woryeong25/Final/scene.blend) · [4K 얼굴 텍스처](../../CharacterValidation/Woryeong25/Final/Woryeong_Face.png)
- 24차의 양쪽 귀에만 귓바퀴와 안쪽 연골을 따라 색을 입혔다. 가로로 밝게 보이던 선을 줄이고 귓구멍 옆에 번졌던 음영을 안쪽의 짧은 곡선으로 정리했다.
- [픽셀 검사](../../CharacterValidation/Woryeong25/pixel-check.json)에서 귀 범위 밖과 알파의 변경은 각각 0픽셀이다. [24차 대조](../../CharacterValidation/Woryeong25/texture-check.json)에서 메시, UV, 노멀, 가중치와 형상 키가 일치했다. Unity 프리팹은 변경하지 않았다.

**2026-12-28 · 월영 24차 Blender 귀 윗뿌리와 관자 · 사용자 테스트 대기**

- [정면에서 시작하는 귀 360° 비교](../reviews/WoryeongEar360_24.html) · [정면과 양쪽 45° 클레이 확대](../../CharacterValidation/Woryeong24/Ears.png) · [24차 편집본](../../CharacterValidation/Woryeong24/Final/scene.blend)
- 23차에서 관자에 붙어 보이던 귓바퀴의 시작점을 안쪽으로 낮추고, 비스듬히 봤을 때 귀 위가 움푹 들어가던 부분을 메웠다. 귓바퀴가 시작되는 좁은 곳에는 그늘이 남는다.
- [메시 검사](../../CharacterValidation/Woryeong24/checks.json)에서 지정 범위 밖 정점 이동, 새로 뒤집힌 면, 수정 영역 자체 교차는 모두 0건이었다. [얼굴 텍스처](../../CharacterValidation/Woryeong24/texture-check.json)와 눈 감기 변형을 보존했다. Unity 프리팹은 변경하지 않았다.

**2026-12-28 · 월영 23차 Blender 귀 조형 · 정면 접합부와 사선 관자 재수정 요청**

- [120°에서 시작하는 귀 360° 비교](../reviews/WoryeongEar360_23.html) · [120°·정면·45° 클레이 확대](../../CharacterValidation/Woryeong23/Ears.png) · [23차 편집본](../../CharacterValidation/Woryeong23/Final/scene.blend)
- 22차의 귀 뒤에서 두상 쪽으로 솟은 부분을 낮추고, 정면에서 귓불과 윗바퀴 사이의 사선을 길게 잡았다. Raon과 비교하면 120°에서 귀 뒤가 여전히 넓고 윗부분에 각이 조금 남는다.
- [메시 검사](../../CharacterValidation/Woryeong23/checks.json)에서 귀 영역 밖 정점 이동, 새로 뒤집힌 면, 수정 영역의 자체 교차가 모두 0건이었다. [얼굴 텍스처](../../CharacterValidation/Woryeong23/texture-check.json)와 눈 감기 변형을 유지했다. 21차 사용자 통과본은 보존했고 Unity 프리팹은 변경하지 않았다.

**2026-12-28 · 월영 22차 Blender 귀 조형 · 정면과 120° 재수정 요청**

- [귀 360° 비교](../reviews/WoryeongEar360_22.html) · [120°와 45° 확대](../../CharacterValidation/Woryeong22/Ears.png) · [22차 편집본](../../CharacterValidation/Woryeong22/Final/scene.blend)
- 21차 통과본을 복제해 양쪽 귀만 수정했다. 120°에서 귀 뒤와 머리가 만나는 폭을 좁히고, 45°에서 바깥 테두리와 안쪽 연골이 구분되도록 골을 다듬었다. Raon보다 귓불이 둥글고 귓구멍 안쪽의 음영은 옅다.
- [메시 검사](../../CharacterValidation/Woryeong22/checks.json)에서 귀 범위 밖의 정점 이동, 새로 뒤집힌 면, 수정 부위의 자체 교차는 모두 0건이었다. [기존 4K 채색](../../CharacterValidation/Woryeong22/texture-check.json)과 눈 감기 변형을 유지했다. Unity 프리팹에는 반영하지 않았다.

**2026-12-28 · 월영 21차 Blender 얼굴 조형 사용자 통과**

- 다음 얼굴 편집 기준은 [21차 편집본](../../CharacterValidation/Woryeong21/Final/scene.blend)이다. [사용자 승인 기록](../../CharacterValidation/Woryeong21/study/state.json)의 후보는 `0004`다. 중간 후보와 촬영본을 정리했으므로 다음 검수는 편집본에서 새로 시작한다. [정면](../../CharacterValidation/Woryeong21/Final/clean/hair0.png) · [Raon과 20·21차 클레이 비교](../../CharacterValidation/Woryeong21/ClayCompare.png) · [세 부위 확대](../../CharacterValidation/Woryeong21/Detail.png)
- 정면의 긴 눈매와 홍채 노출을 유지하면서 사선과 측면에서 안구를 덮는 눈꺼풀, 눈 감기를 따라가는 속눈썹 다발을 기준으로 삼는다. 21차에서는 눈꼬리 바깥의 뒤집힌 면과 좁은 삼각형을 바로잡고 귀 위 관자와 입술부터 턱밑까지의 곡면을 정리했다. 20차 얼굴 채색을 유지했다.
- [메시 검사](../../CharacterValidation/Woryeong21/checks.json)에서 수정 영역 자체 교차는 0건이었다. 양눈 감기 7단계와 한쪽씩 감기에서 속눈썹 접점 10곳을 유지했다. 이번 통과 범위는 Blender 외형이다. Unity 프리팹에는 21차를 적용하지 않았고 전체 표정과 게임 내 시선 검증은 남아 있다.

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Woryeong.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 바지와 양쪽 장화에 보정 메시를 연결했다. 전방 회피 0.59444에서 바지 간격의 하위 5%가 1.57 → 2.25mm로 늘었다. 왼쪽 겨드랑이의 각은 원형 몸체에서도 보였으며 해당 피부의 열린 모서리는 발견하지 못했다.

### 12 월영 눈매·입술·얼굴 크기와 Unity 반영 기록

[원화 겹침 HTML](../../ArtSource/Woryeong/12_expression/Review/Woryeong_Expression.html)에서 머리 전체, 눈매, 입, 턱선을 선택해 같은 배율의 11차와 12차를 비교한다. 11차에 맞춘 원화 배율을 12차에도 고정했다. 정면·90°는 첨부 원화이고 나머지는 각도가 근사치인 ImageGen 보완 원화다. [눈매](../../ArtSource/Woryeong/12_expression/Review/Eyes.png) · [얼굴 비교](../../ArtSource/Woryeong/12_expression/Review/Compare.png) · [12방향 회전](../../ArtSource/Woryeong/00_reference/Woryeong360.html)

- [편집 원본](../../ArtSource/Woryeong/12_expression/Woryeong_Expression.blend)에서 윗눈꺼풀을 낮추고 끝을 가늘게 모았다. 입꼬리 간격과 입술 두께를 줄이고 볼부터 턱까지 양옆을 모았다. 턱끝을 약 1.15mm 올렸다. [플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)과 검수 프리팹이 쓰는 런타임 FBX에서 얼굴 메시와 양눈·좌우 눈 감기 키의 변위 및 법선을 갱신했다. UV, 안구, 본, 헤어, 목, 의상과 재질은 유지했다.
- [측정](../../ArtSource/Woryeong/12_expression/check.cjs) 기준 768px 화면 정면 574~591행의 입선 폭은 녹색 채널 140 미만, 적색 198 미만 기준 원화 61px, 11차 68px, 12차 62px였다. 메시 높이 1500~1519mm에서 전폭은 약 3mm 줄었다. 얼굴을 작게 보이도록 조정해 정면 529~648행의 피부 폭이 원화보다 평균 9.08px 좁다. 30° 볼의 한쪽 경계 오차는 1.36→2.47px이다. 사선에서 보완 원화보다 긴 눈꼬리와 입꼬리 위치에 차이가 남는다.
- Blender MCP에서 정면·30°를 확인했다. [검증](../../ArtSource/Woryeong/12_expression/verify.py)에서 편집본과 런타임의 기저 및 표정 정점이 일치했고 안검 바깥쪽의 안구 경계 21단계와 얼굴 자체 교차 6단계를 통과했다. Unity 편집기에서 18방향 촬영과 플레이어의 눈 감기 키 3개·좌우 합 검사를 통과했다. 0°·30°·60°·90°에서 [부분](../../ArtSource/Woryeong/12_expression/Review/Half.png)과 [최대 눈 감기](../../ArtSource/Woryeong/12_expression/Review/Blink.png)를 촬영했고 복귀 화면은 기본 표정과 같았다. 50% 베이크와 직접 렌더링의 차이는 각 3·1·1·0픽셀이다. 필드 플레이와 최종 미술 판정은 사용자 테스트 대기다.
- 재생성은 11차 편집본을 Blender 5.2 백그라운드로 열어 [face.py](../../ArtSource/Woryeong/12_expression/face.py)를 `-- final`로 실행한다. 생성본을 [apply.csx](../../ArtSource/Woryeong/12_expression/apply.csx)로 적용한 뒤 12차 편집본에서 verify.py를 실행한다. 촬영본 갱신 후 12_expression의 pack.cjs, check.cjs, review.cjs, study.cjs 순으로 실행한다.

### 11 눈매와 정면 얼굴형 기록

10차와 11차를 같은 원화에 겹쳐 눈매와 턱선을 비교했다. 정면과 90°는 첨부 원화, 사선은 각도가 근사치인 ImageGen 보완 원화다. [눈매 확대](../../ArtSource/Woryeong/11_gaze/Review/Eyes.png), [얼굴형 비교](../../ArtSource/Woryeong/11_gaze/Review/Compare.png), [중간 각도](../../ArtSource/Woryeong/11_gaze/Review/Oblique.png)도 같은 촬영본이다.

- [편집 원본](../../ArtSource/Woryeong/11_gaze/Woryeong_Gaze.blend)에서 눈썹산과 눈꺼풀을 다듬고 눈을 뜰 때 홍채를 덮던 안검 안쪽 면을 안구 뒤로 옮겼다. 턱끝 높이를 유지하면서 아래 볼과 턱의 폭을 좁혔다. [플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)과 검수 프리팹이 참조하는 런타임 FBX 65개 개체 중 얼굴 `FaceGrid.001`만 갱신했다. 안구, UV, 본, 표정 변위, 재질, 헤어, 목과 의상은 그대로다.
- [화면 측정](../../ArtSource/Woryeong/11_gaze/check.cjs)은 768px 촬영본을 눈높이와 턱끝으로 맞춘 뒤 정면 529~648행의 좌우 피부 경계 간 폭을 읽는다. 원화와의 평균 절대 차이는 4.87→1.07px, 평균 부호 차이는 +4.87→−0.40px이다. 중심선 정렬과 머리카락에 따라 한쪽 외곽선 차이는 남는다. 30° 볼의 왼쪽 경계는 0.89→1.36px, 60° 코 밑은 2.35→2.59px, 90° 코 밑은 2.96→2.11px, 턱은 2.27→2.05px이다. 30°의 눈꼬리가 보완 원화보다 길고 90°에서 눈머리에 흰자가 조금 더 보인다.
- Blender MCP에서 정면·30°·60°를 확인했다. Blender와 런타임 FBX의 얼굴 정점이 일치한다. 눈 감기 6단계의 자체 교차, 21단계 안구 경계 변화, 안검 안쪽 면의 깊이와 좌우 표정 합을 검사했다. Unity 편집기 프리뷰에서 전후 18방향, [부분](../../ArtSource/Woryeong/11_gaze/Review/Half.png)·[최대](../../ArtSource/Woryeong/11_gaze/Review/Blink.png) 눈 감기와 복귀, 좌우 윙크를 확인했다. 0°·30°·60°·90°의 복귀 화면은 기본 표정과 같았다. 50% BakeMesh와 직접 렌더링의 차이는 각 5·4·1·3픽셀이다. FBX 읽기 옵션이 꺼져 있어 Unity의 정점 읽기 검사 도구는 검사 불가로 끝났다. 가져오기 옵션을 보존하고 FBX와 Blender에서 변위를 검증했다. 정면의 좌우 윙크를 양눈 감기 및 기본 표정과 대조해 눈 영역 일치를 확인했다. 필드 플레이와 최종 미술 판정은 사용자 테스트 대기다.
- 재생성은 10차 편집본을 Blender 5.2 백그라운드로 열어 [face.py](../../ArtSource/Woryeong/11_gaze/face.py)를 `-- final`로 실행한다. [apply.csx](../../ArtSource/Woryeong/11_gaze/apply.csx)는 10차 입력 FBX 또는 생성본과 일치할 때만 적용한다. [verify.py](../../ArtSource/Woryeong/11_gaze/verify.py)는 11차 편집본에서 실행한다. 촬영본 갱신 후 11_gaze의 pack.cjs, check.cjs, review.cjs, study.cjs 순으로 실행한다.

### 10 볼·이마·코 밑 조형 기록

09차와 10차를 같은 위치와 비율로 원화에 겹쳐 확인했다. 정면과 90°는 첨부 원화다. 30°, 60°, 300°, 330°는 각도가 근사치인 ImageGen 보완 원화다. [정면·사선 비교표](../../ArtSource/Woryeong/10_profile/Review/Compare.png), [중간 각도](../../ArtSource/Woryeong/10_profile/Review/Oblique.png)도 같은 촬영본을 쓴다.

- [10 편집 원본](../../ArtSource/Woryeong/10_profile/Woryeong_Profile.blend)에서 볼 앞과 옆면, 관자놀이에서 이마로 이어지는 면, 코 밑과 턱끝의 깊이를 조정하고 정면의 볼 명암이 과해지지 않도록 기존 법선을 일부 유지했다. 09와 비교해 정점 10,204개의 정면 좌우·높이 좌표와 UV 전체가 같다. 정면 조명에 따른 명암 차이는 있다. FBX 65개 개체 중 `FaceGrid.001`만 바뀌었다. 얼굴 재질, 안구, 표정 변위, 본, 헤어, 목, 의상은 그대로다.
- [측정 스크립트](../../ArtSource/Woryeong/10_profile/check.cjs)는 눈높이와 턱까지의 거리로 정렬한 768픽셀 화면에서 행마다 왼쪽 피부색 경계의 가로 위치를 읽는다. 09와 10의 평균 절대 차이를 원화에 대조하면 30° 볼은 12.14→0.89픽셀, 60° 이마는 12.47→3.80픽셀, 60° 코 밑은 10.00→2.35픽셀이다. 90° 이마는 3.80→0.58픽셀, 코 밑은 1.87→2.96픽셀, 턱은 2.00→2.27픽셀이다. 머리카락과 원화 정렬의 영향을 받는 구간별 추정값이다. 60°에서는 입술이 원화보다 외곽에 가깝다.
- Unity 편집기에서 같은 카메라와 조명으로 09와 10을 각각 18방향에서 촬영했다. [45°](../../ArtSource/Woryeong/10_profile/Review/45.png), [대기](../../ArtSource/Woryeong/10_profile/Review/Idle.png), [반쯤 감은 눈](../../ArtSource/Woryeong/10_profile/Review/Half.png), [감은 눈](../../ArtSource/Woryeong/10_profile/Review/Blink.png)을 확인했다. 30°와 60°에서 눈을 다시 뜬 모습은 기본 자세와 같았다. 반쯤 감은 표정의 원래 렌더러와 BakeMesh 결과는 60°와 90°에서 같고 30°에서 589,824픽셀 중 7픽셀이 달랐다. Blender에서 눈 감기 6단계의 얼굴 자체 교차와 21단계의 안구 경계를 검사했다. 밉맵 검사와 근접 카메라 EditMode 테스트 10건을 통과했다. 필드 플레이와 최종 미술 판정은 사용자 테스트 대기다.
- 저장소 루트에서 `blender -b --factory-startup ArtSource/Woryeong/09_angles/Woryeong_Angles.blend --python-exit-code 1 -P ArtSource/Woryeong/10_profile/face.py -- final`을 실행한다. Unity 편집 상태에서 [apply.csx](../../ArtSource/Woryeong/10_profile/apply.csx)는 런타임 FBX가 `10_profile/Source/`의 09 입력본 또는 생성본과 같을 때만 적용한다. 10 편집본으로 [verify.py](../../ArtSource/Woryeong/10_profile/verify.py)를 실행해 런타임과 대조한다. 촬영본을 갱신한 뒤 `node ArtSource/Woryeong/10_profile/pack.cjs`로 HTML을 묶는다.

### 09 사선과 옆얼굴 기록

[원화와 08·09 비교표](../../ArtSource/Woryeong/09_angles/Review/Compare.png)는 30°, 60°, 90°, 정면 순이다. 정면과 90°는 첨부 원화이며 30°와 60°는 ImageGen 보완 원화여서 실제 각도와 차이가 있다. [양쪽 사선 6개 각도](../../ArtSource/Woryeong/09_angles/Review/Oblique.png)는 같은 카메라와 조명으로 촬영한 플레이어 프리팹끼리 비교한다. [회전 뷰어](../../ArtSource/Woryeong/00_reference/Woryeong360.html)는 30° 간격으로 12방향을 보여 준다.

- [편집 원본](../../ArtSource/Woryeong/09_angles/Woryeong_Angles.blend)에서 눈머리와 눈꼬리의 깊이, 콧등과 볼, 입술의 단면, 턱 밑과 귓바퀴를 조정했다. `FaceDetail.asset`은 UV1로 코끝, 입술, 볼, 귀와 턱선을 채색한다. `FaceContour.asset`은 기본 UV로 외곽선 강도를 조절한다. 턱 밑 그림자는 UV3에 넣었다.
- [플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)과 제작용 프리팹에서 같은 FBX와 `IB_Face.mat`을 확인했다. FBX 개체 65개 중 `FaceGrid.001`만 변경했다. 기본 UV, 삼각형 연결, 눈 감기 키 3개의 상대 변위, 안구, 헤어, 목과 몸, 의상, 본은 유지했다. 정면 19개 높이에서 원화와 얼굴 반폭의 평균 절대 차이는 08 약 0.22mm, 09 약 0.31mm다. 옆얼굴의 미술 품질은 이 값으로 판단할 수 없다.
- Unity 편집기에서 18방향과 [45° 확대용 원본](../../ArtSource/Woryeong/09_angles/Review/45.png), [대기 자세](../../ArtSource/Woryeong/09_angles/Review/Idle.png), [눈을 반쯤 감은 모습](../../ArtSource/Woryeong/09_angles/Review/Half.png), [눈 감기](../../ArtSource/Woryeong/09_angles/Review/Blink.png)를 확인했다. 눈을 반쯤 감은 표정의 원본과 BakeMesh 촬영본은 60°와 90°에서 동일했다. 30°에서 589,824픽셀 중 7픽셀이 달랐다. 눈을 다시 뜬 모습은 30°와 60°에서 기본 자세와 일치했다. Blender에서는 깜빡임 6단계에서 얼굴 자체 교차가 없었고 21단계에서 새로 안구 내부로 넘어간 정점이 없었다. 얼굴 밉맵 검사와 근접 카메라 EditMode 테스트 10건을 통과했다.
- 60°에서 입술 앞에 보이는 볼의 폭이 원화보다 좁고, 90°에서 턱 밑과 목의 명암 경계가 더 두드러진다. 헤어와 목은 이번 수정에서 제외했다. 09의 필드 플레이와 미술 판정은 사용자 테스트 대기다.
- 저장소 루트에서 `blender -b --factory-startup ArtSource/Woryeong/08_portrait/Woryeong_Portrait.blend --python-exit-code 1 -P ArtSource/Woryeong/09_angles/face.py -- final`로 재생성한다. [apply.csx](../../ArtSource/Woryeong/09_angles/apply.csx)는 런타임 FBX가 `09_angles/Source/`에 보관한 08 입력본 또는 이번 생성본과 같을 때만 Unity 편집 모드에서 적용한다. 09 편집본으로 [verify.py](../../ArtSource/Woryeong/09_angles/verify.py)를 실행해 런타임과 대조한다.

### 08 얼굴 조형과 명암 기록

[원화와 07·08 비교표](../../ArtSource/Woryeong/08_portrait/Review/Compare.png)에서 정면, 30°, 60°, 90°를 비교한다.

- [08 편집본](../../ArtSource/Woryeong/08_portrait/Woryeong_Portrait.blend)에서 아래턱 폭과 볼의 곡률, 콧등부터 입술과 턱끝까지의 깊이, 귓불과 턱의 연결을 조정했다. [플레이 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)과 제작용 프리팹이 같은 `Woryeong.fbx`와 `IB_Face.mat`을 읽는다. 기존 FBX와 비교해 바뀐 개체는 `FaceGrid.001`뿐이다. 눈, 표정 변위, 헤어, 의상, 본과 공용 셰이더는 유지했다.
- 정면 원화에서 턱과 볼 사이 19개 높이를 골라 얼굴 중심부터 좌우 외곽까지의 평균 거리를 쟀다. 원화 중심을 x=402, 턱끝을 y=579로 맞춰 1mm를 약 2.407픽셀로 환산했다. 해당 높이에서 메시와 원화의 평균 절대 차이가 약 5.6픽셀에서 0.5픽셀로 줄었다. 측면과 표정의 일치도는 이 수치에 포함되지 않는다.
- 턱 아래 명암은 얼굴 UV3에 넣었다. `FaceDetail.asset`은 UV1에서 턱선과 기존 이마 가림을 구분하고 `FaceContour.asset`은 기본 UV에서 윤곽선을 제한한다. 07의 이마 가림을 만들었던 `HairlineShadow.asset`은 08 재생성에도 사용한다. `Zone_IB_Face.png`는 07에서 사용한 데이터다.
- 07 편집본을 입력으로 저장소 루트에서 `blender -b --factory-startup ArtSource/Woryeong/07_illustration/Woryeong_Illustration.blend --python-exit-code 1 -P ArtSource/Woryeong/08_portrait/face.py -- final`을 실행한다. Unity 편집 모드에서 [apply.csx](../../ArtSource/Woryeong/08_portrait/apply.csx)를 실행한 뒤 08 편집본을 백그라운드로 열고 [verify.py](../../ArtSource/Woryeong/08_portrait/verify.py)를 실행한다. `08_portrait/Source/`에는 작업 직전 FBX와 재질을 보존했다.
- 얼굴 메시 10,204정점과 20,404삼각형을 검사했다. 눈 깜빡임 여섯 단계에서 교차는 없었다. Unity 편집기에서 [45°](../../ArtSource/Woryeong/08_portrait/Review/45.png)를 포함한 18방향, [눈 감기](../../ArtSource/Woryeong/08_portrait/Review/Blink.png)와 [대기 자세](../../ArtSource/Woryeong/08_portrait/Review/Idle.png)를 확인했다. 30°에서 원화보다 콧등에 짙은 음영이 남고, 측면은 눈꼬리와 입술이 다소 짧다. 08의 필드 플레이와 최종 미술 판정은 사용자 테스트 대기다.
- [프리뷰 촬영](../../ArtSource/Woryeong/07_illustration/capture.csx)으로 `08_portrait/Review/Turn`과 `Before`에 30° 간격 PNG를 둔다. 저장소 루트에서 `node ArtSource/Woryeong/00_reference/Portrait360/portable.cjs`로 뷰어를 만들고 `node ArtSource/Woryeong/08_portrait/review.cjs`로 동작 검사와 비교표 촬영을 한다.

### 07 모발 조형과 색 보정 기록

아래는 얼굴을 고치기 전 [07 비교본](../../ArtSource/Woryeong/07_illustration/Review/Compare.png) 기준이다.

- [편집 원본](../../ArtSource/Woryeong/07_illustration/Woryeong_Illustration.blend)의 헤어는 기존 다발을 길잡이 곡선으로만 쓴다. 어두운 속머리 위에 끝이 뾰족한 얇은 가닥을 겹치고, 이마와 귀 위에는 피부에 붙는 빗결과 모근을 심었다. 법선은 머리 전체 곡면을 주로 따른다. 얼굴 채색은 볼의 분홍 번짐과 관자놀이 얼룩을 걷고 턱 그늘을 턱 아래 면에만 남겼다. 상의·바지·부츠의 남색은 전신 원화의 색 비율로 맞췄다. 무기를 제외한 기본 착장은 166,391삼각형, 이 중 헤어는 48,394삼각형으로 목표 15만보다 많다. 옆모습 앞머리 정상부에 잔 요철이 있고 원화의 밝은 왼쪽 테두리빛은 약하다. 전투복의 목깃과 어깨 형태는 유지했다.
- 런타임은 `Assets/08.Models/Characters/Runtime/Player/Woryeong/`에 있다. 얼굴은 FBX, 헤어는 기존 GUID의 네 가지 `Rig_IB_Hair_*`·`Rig_IB_Locks_*` 메시를 쓴다. `IndigoHairRamp.asset`(1024×768, 밉 있음, 무압축)은 가닥별 반사 면과 외곽선을 그린 채색판, `HairlineShadow.asset`은 얼굴 UV1의 모근 가림을 담는다. 턱 그늘은 월영 얼굴 전용 `Assets/10.Datas/Player/Skin/Zone_IB_Face.png`에 있다. 월영 전용 재질과 텍스처만 조정했다. 다른 캐릭터와 공용 셰이더, 기존 표정 키와 헤어 물리 본은 유지했다.
- 재생성은 저장소 루트에서 Blender 5.2로 `blender -b --factory-startup ArtSource/Woryeong/06_retopo/Woryeong.blend --python-exit-code 1 -P ArtSource/Woryeong/07_illustration/sculpt.py -- final`을 실행한다. 이어서 `blender -b --factory-startup ArtSource/Woryeong/07_illustration/Woryeong_Illustration.blend -P ArtSource/Woryeong/07_illustration/face.py`와 `uv run --no-project --with pillow --with numpy python -X utf8 ArtSource/Woryeong/07_illustration/maps.py`를 차례로 실행한 뒤 Unity 편집 모드에서 [apply.csx](../../ArtSource/Woryeong/07_illustration/apply.csx)를 실행한다. [조형 스크립트](../../ArtSource/Woryeong/07_illustration/sculpt.py)는 `07_illustration/Source/Woryeong.fbx`의 메시 다섯 개만 교체한다. `Source/`의 리그·재질·텍스처는 작업 전 복구 사본이며 `maps.py`의 입력이다. [UnityRig](../../ArtSource/Woryeong/UnityRig/) 01~04는 전체 프리팹을 재구성할 때만 사용하며 이후 헤어와 재질을 다시 적용한다.
- Blender에서 눈 깜빡임 여섯 단계의 얼굴 교차와 FBX 재로드를 검사했다. 제작용·플레이용 네 헤어 메시의 위치와 UV 오차는 0, 얼굴 텍스처의 밉 단계는 1이다. [눈 감기](../../ArtSource/Woryeong/07_illustration/Review/Blink.png)와 [대기](../../ArtSource/Woryeong/07_illustration/Review/Idle.png)는 저장된 프리팹을 [편집기 프리뷰](../../ArtSource/Woryeong/07_illustration/capture.csx)에서 촬영했다. 의상 부위 가림을 켜면 대기 자세에서 상의 앞면이 정상으로 보인다. [강공격](../../ArtSource/Woryeong/07_illustration/Review/Attack.png) 32%에서는 팔을 들 때 겨드랑이의 경계가 늘어지는 문제가 남았다. 이번 메시로 근접 카메라 디더와 플레이어 히트박스 EditMode 검사 17개가 통과했다. 강공격과 대기 컷은 직전 헤어로 촬영한 것이다. 비교 뷰어는 `Review/Turn`과 `Review/Before`(직전 조형)에 도 단위 PNG를 둔 뒤 `node ArtSource/Woryeong/00_reference/Portrait360/portable.cjs`로 갱신한다.
- `RiverBasin4km` 격리 Play에서 묵화로 시작해 테스트 명령으로 월영을 해금하고 교대했다. 가상 패드 이동과 연속 공격 입력 구간의 오류와 경고는 0건이다. 교대 구간에는 비활성 VideoPlayer, 그래픽 링 버퍼 부족, 월영의 무게 프로필 누락 경고가 각 1건 있었다. [필드 근접 화면](../../ArtSource/Woryeong/07_illustration/Review/Field.png)은 모발 반사 면을 밝히기 직전 색이다. 최종 색의 필드 화면, 연속 공격 중 머리와 목깃의 접촉, 조명별 미술 품질은 사용자 테스트 대기다.

### 기존 리깅 및 착장 기록

[플레이 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab)은 `Player/Model/Woryeong`으로 등록했다. [이전 편집 원본](../../ArtSource/Woryeong/06_retopo/Woryeong.blend)은 새 조형의 입력이다. 아래 플레이와 표정 기록은 07 적용 전 결과다.

- AsterMotion의 팔을 70° 내린 자세로 스키닝했다. 릴리의 무기별 모션 목록을 월영 전용으로 복사하고 14번 공용 쌍검 세트와 월영 전용 [월광·월식](../../ArtSource/Woryeong/TwinBlades/)을 연결했다. [대기](../../ArtSource/Woryeong/UnityRig/Idle.png)와 [강공격](../../ArtSource/Woryeong/UnityRig/HeavyAttack_1.png)은 무기 교체 전 각 클립 32% 시점의 베이크 프리뷰다. 눈과 깜빡임 참조를 연결했으며 대화 동작은 미검증이다.
- 승인한 [월광·월식](../../ArtSource/Woryeong/TwinBlades/OptimizedPreview.png)은 오른손 직검 8,474개, 왼손 곡도 10,874개 삼각형으로 구성된다. 칼날의 선과 개별 텍스처를 유지하고 Unity Edit에서 잔상 끝점 일치를 확인했다.
- [최종 편집본](../../ArtSource/Woryeong/TwinBlades/TwinBlades_Optimized.blend)을 보존한다. Tripo GLB부터 다시 만들 때는 별도 Blender 5.2 백그라운드에서 [prepare.py](../../ArtSource/Woryeong/TwinBlades/prepare.py) → [refine_edges.py](../../ArtSource/Woryeong/TwinBlades/refine_edges.py) → [optimize.py](../../ArtSource/Woryeong/TwinBlades/optimize.py) 순서로 실행한다. 프리팹 재생성 시 Unity에서 04_TwinBlades.csx로 연결한다.
- [MagicaCloth2 BoneSpring](https://magicasoft.jp/en/mc2_bonespring_startguide/)과 [각도 제한](https://magicasoft.jp/en/mc2_magicacloth_anglelimit/)을 참고했다. 옆머리·바지 바깥쪽·가슴의 좌우 루트에 각각 9·12·8mm와 9·5·6° 제한을 적용했다. 허리끈과 상의는 스키닝으로 움직인다.
- RiverBasin4km 격리 Play에서 묵화로 시작해 월영을 해금하고 교대했다. 안내창을 닫은 뒤 가상 패드 이동과 공격으로 4.1m 이동, Attack 진입, 해당 입력 구간 오류·경고 0건을 확인했다. 세 팀 모두 실행 중이었다. 6개 표본에서 왼쪽 루트의 정지 기준 최대 변위는 옆머리 8.5mm, 바지 11.1mm, 가슴 6.5mm였다. 표본이 적어 빠른 연속 회전의 관통, 손가락 파지와 잔진동은 사용자 테스트 대기다.

- [97° 측면](../../ArtSource/Woryeong/06_retopo/FaceReview/Profile97.png)에서 입가를 가르던 선은 얼굴 윤곽선 마스크로 정리했다. 턱밑의 빈 채색을 피부 그림자로 이었다. 입은 정적이며 머리카락과 의상은 그대로다.
- [12방향 참고도](../../ArtSource/Woryeong/00_reference/Turnaround.png)와 분리 전후 프리팹을 30° 간격으로 비교했다. 참고도의 중간 각도는 정면·측면 원화에서 추정했다. [측면 비교](../../ArtSource/Woryeong/06_retopo/FaceReview/Side.png)로 조형을 확인할 수 있다.
- `IB_Face_Face_Retopo` 아래 `LeftEyeSocket/LeftEye`와 `RightEyeSocket/RightEye`가 독립된 안구다. 회전축의 부모는 안와에 맞춘 기울기와 배율을 유지하고, 자식의 로컬 회전으로 시선을 바꾼다. 검수 범위는 Y축 좌우 12°, X축 상하 9°다. 좌우는 월영 기준이다.
- 얼굴의 `SkinnedMeshRenderer`에서 `Eye_Blink` 또는 `Eye_Blink_L`·`Eye_Blink_R`을 0~100으로 조절한다. 양눈 키와 좌우 키를 중복 적용하면 같은 변형이 더해진다. [왼눈 윙크](../../ArtSource/Woryeong/06_retopo/FaceReview/Wink.png) 등 표정에는 FBX의 블렌드셰이프 법선을 가져와 반대쪽 음영을 고정했다. 저장한 프리팹에서 정면·38°·90° 직접 렌더와 베이크를 대조했다. 위·아래와 사선을 포함한 15개 시점에서 눈을 완전히 감으면 안구를 숨기거나 회전해도 화면이 같았다.
- [얼굴 재생성](../../ArtSource/Woryeong/refine_face.py)과 [안구·눈꺼풀 생성](../../ArtSource/Woryeong/eyes.py)은 편집 원본, `06_retopo/FaceSource.npz`, `06_retopo/FaceCage.npz`, `00_reference/FaceTarget.png`와 현재 FBX를 사용한다. Blender 5.2에서 다시 생성한 FBX와 `Face.png`, `FaceInk.png`, `Eyes.png`가 Unity 적용본과 일치했다.
- 프리팹에서 `Outfit`을 숨기면 Astera 원본 몸체가 보인다. 상의·바지·각 부츠만 숨기면 `ActorBodyLayer`가 해당 부위만 복원한다. 팔 붕대 아래에는 원래 팔이 있다.
- [몸체 추출 스크립트](../../ArtSource/Woryeong/export_body_regions.py)는 편집 원본의 `AsterPreview`를 네 부위로 나눈다. 출력한 `Woryeong_BodyRegions.fbx`는 검수 프리팹과 같은 폴더에서 사용한다.
- 의상 착탈은 안구 분리 전에 확인했다. 06 당시 Unity 기본 착장의 표시량은 158,486삼각형이다. 얼굴은 20,404삼각형, 안구는 각각 2,592삼각형이다.
- 아래 T14와 이전 단계는 구 모델 작업 기록이다.

## 6단계 Humanoid T14

[검수 보고서와 원자료](evidence/twin-daggers/T14/index.html) · [정본 SHA-256 목록](evidence/twin-daggers/T14/SHA256.txt) · 저장 절차 · 재로드 검사 · 물리 측정 조건

검수 프리팹, 의상 메시, FBX와 각각의 메타 파일을 Canonical에 보존했다. ArtSource와 Assets/08.Models는 Git 추적 밖이다. 저장소 기준 경로로 작성한 해시 목록에는 모델 폴더의 재질·텍스처와 메타 파일도 포함했다. T14/T13 폴더는 적용 전 백업이다.

기존 Unity 재로드 기록에서 Humanoid 51본, MeshCloth 1개, BoneSpring 3개, 충돌체 5개와 의상 선택 위치 오차 0을 확인했다. 기존 281프레임 CSV를 재집계한 결과 바지와 자락 교차는 기본 스키닝 281프레임, 보정 스키닝 83프레임, 초기 물리 구동 216프레임이다. hemTurn은 해당 교차와 양쪽 단검·의상 교차가 검출되지 않았으나 양옆과 뒤 자락은 전 구간 겹쳤다. 이 후보는 정본에서 제외했다. 60fps 첫 시도는 인덱스 오류로 중단됐고 별도 562개 표본의 교차는 미검증이다. 이번 기록에서는 Unity를 다시 실행하지 않았다.

## 6단계 Humanoid T13

[양손 파지 전후 9장과 측정](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/index.html) · [쌍검 영상](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/DualBlade.mp4) · [T13 작업본](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/TwinDaggers_T13.blend) · [현재 플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab). r07 SHA-256 일치. T12 사본에서 작업했고 기존 검수 FBX와 Avatar 설정만 교체했다. 플레이어·장비·공용 클립은 유지했다.

- [Blender 보정](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/grip.py)은 T12 입력, 마지막 인수 100으로 실행한다. 장갑 중심을 손목 쪽으로 최대 19mm 보정하고 팔뚝부터 회전을 분산했다. 왼손 100°와 추가 기울기 −20°, 오른손 78°를 장갑·단검·소켓·칼끝에 함께 적용했다. 손가락별 파지 애니메이션은 없고 쥔 장갑 형태를 사용한다. 임포트 설정은 이 모델의 팔·손목 근육 범위를 조정하므로 다른 무기와 실제 판정은 별도 확인이 필요하다.
- Unity 고정 카메라에서 기존 쌍검 6클립과 중단 혼합을 Foot IK 켬, 천 물리 끔으로 재생했다. 30fps 281프레임 재디코딩과 비교 컷 9쌍 확인. 유효 Humanoid 51본, humanScale 1.022744, 스킨 13개, 정점 92,615개, 79,669삼각형, 재질 10종 14슬롯.
- Unity 본 변환으로 [Blender 스킨 교차 검사](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T13/pose.py)를 재현했다. 인수는 done이다. 왼손 99° 후보에서 두건과 겹치던 163·200·256프레임을 포함해 최종 양쪽 단검과 각 10개 대상의 [교차 검출](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/doneHits.csv)은 0/281이다. [손목과 소켓 거리](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/markers.csv) 변화는 0.002mm 미만이다. 대기 17프레임 칼끝 높이는 소켓 대비 왼쪽 +3mm, 오른쪽 +83mm다.
- 골반·척추·가슴·목·머리 기준 위치를 함께 보정했다. [Yura와 같은 걷기 한 주기](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T13/chain.csv)에서 평균 숙임은 19.86° → 13.71°(Yura 10.84°), 루트 기준 머리 회전 폭은 2.95° → 4.31°(Yura 5.86°)다. 달리기 숙임은 21.44°로 Yura 14.41°보다 크다.
- 앞자락이 양쪽 허벅지를 따라가는 비율을 조정했다. 무릎과 천, 어깨와 두건 간섭은 추가 검수 대상이다. 대기 밑창 높이 +13~43mm, 걷기 최저 −1.6mm다. 공유 Editor에서 별도 Play 세션이 실행 중이라 격리 Play는 미수행했다. KCC·지형 접지, 실제 쌍검 중복과 타격 판정, MagicaCloth, TPS 시점과 사용자 테스트 대기다.

## 6단계 Humanoid T12

[머리 고정감 정밀 검토](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/Rig/index.html) · [Yura와 고정 카메라 비교](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/Rig/Fixed.mp4) · 측정 코드. T12 변경 없이 검토했다. 이전 영상은 머리를 추적하고 1초에서 대기와 별도 걷기를 바로 붙였다. 걷기 한 주기에서 머리의 상하 이동은 37mm, 목 기준 머리 회전 폭은 Yura와 같은 6.93°다. 루트 기준 머리 회전 폭은 Yura 5.86°, T12 2.95°이며 평균 숙임은 10.84°와 19.86°다. 필수 매핑 누락이나 얼굴 스킨 정지는 없었다. 임시 Avatar의 목 위치만 20mm 뒤로 이동하면 걷기 숙임은 줄지만 달리기 회전 폭도 줄어 적용하지 않았다. 골반부터 목까지의 기준 자세와 회전축을 함께 검토할 필요가 있다.

[목과 목도리 전후 비교](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/index.html) · [상반신 영상](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T12/Neck.mp4) · T12 작업본(정리됨) · [보정 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/T12/neck.py) · [현재 플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab). r07 해시와 T11 작업본 보존. 같은 FBX 경로와 GUID를 유지했다.

목 전체가 머리를 따라가던 스킨을 머리·목·가슴에 나눠 연결하고 목 밑동을 넓혔다. 목도리 앞주름을 턱 쪽으로 올리고 땋은 머리 쪽은 보정량을 줄였다. 대기 17프레임에서 턱과 목도리 사이의 세로 간격은 약 60 → 25px다. 640×540 원본의 x=313 기준이다. Unity 동일 조건 7시점의 전후 본 좌표가 일치한다. 첫 빈 프레임은 비교에서 제외하고 영상은 첫 두 프레임을 다시 촬영해 30fps 281프레임 재디코딩을 확인했다. 목 본 길이 86mm, 유효 Avatar 51본, humanScale 1.022744다.

T 자세 정점 가중치 정규화 통과. 두건과 머리·헤어·의상은 각각 교차 0쌍, 기존 몸체 교차 35쌍은 동일하다. 강공격 시 두건 안쪽과 어깨, 무릎·앞자락 간섭, 실전 물리·타격과 TPS는 사용자 테스트 대기다.

## 6단계 Humanoid T11

[Unity 비교 8장과 피부색 전후](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/T11/index.html) · 작업본(정리됨) · [현재 플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab). r07 해시 보존. T10 영상과 좌표는 이전 상태다. FBX·재질 참조 GUID와 프리팹을 유지했다.

- [리그](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/rig11.py)에서 조립 당시 손목의 두 회전을 풀어 장갑과 단검을 함께 정렬했다. 사진에서 아래로 향한 칼끝을 위로 돌리는 것으로 해석했다. FBX 왕복 후 13개 메시 79,669삼각형, T 자세 양 단검과 각각의 장갑·몸체·의상 간 교차 0쌍이다.
- [피부색](../../ArtSource/TwinDaggers/Modular/02_blender/Humanoid/skin11.py)은 첫 이미지 노드에서 누락된 몸체 보정과 목 경계색을 포함해 body0·head0을 다시 구웠다. 방향별 음영은 제외했다. Avatar의 양팔·손·소켓·칼끝 기준 8개를 동기화했다. 유효 Humanoid 51본, humanScale 1.022744다.
- Unity 프리뷰에서 FBX와 검수 프리팹 재질로 공용 쌍검 8시점을 확인했다. 대기 17프레임의 칼끝은 손잡이보다 왼쪽 75mm, 오른쪽 42mm 높다. 무릎 관통은 남았다. 실제 장비·판정·천 물리와 T11 사용자 검수 대기.

## 6단계 Humanoid T10

**검수용 제작본 · 실전 물리와 사용자 테스트 대기.** 사용자 확정 외형은 아래 r07이다. T10 작업본(정리됨) · [전후 비교와 궤적](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/index.html) · [쌍검 30fps 영상](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/DualBlade.mp4) · [좌표](../../ArtSource/TwinDaggers/Modular/04_review/Humanoid/review.csv) · [현재 플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Woryeong.prefab) · 당시 FBX `TwinDaggers.fbx`(현재 해당 경로에 없음). ArtSource와 모델은 로컬 보존 대상이다. 프리팹 GUID는 `e1f1133de183d9841843416fde97a5ca`, FBX는 `7b51ddd4524180a478eb880b1c7ee35a`다. 실제 플레이어와 장비·모션 데이터는 변경하지 않았다.

- 원본과 Source.blend 사본의 SHA-256이 r07과 일치한다. 리그 생성에서 마스크와 팔꿈치 키를 평가하고 부모 분리 전 행렬을 보관했다. 반전된 장화·장갑·단검의 면 방향, 오른쪽 단검의 왼손 중복, 앞자락의 좌우 늘어짐을 수정했다. 베이크는 광원 음영을 제외한 색상 12장과 노멀 6장이다. 실제 Unity 스킨 13개, 정점 92,582개, 79,669삼각형, URP Lit 10종 14슬롯이다. Blender의 절차적 거칠기는 재질별 평균으로 근사했다.
- Avatar 유효, Humanoid 51본, humanScale 1.022771이다. 양 단검과 칼집은 각 소켓 가중치 1을 확인했다. 손가락 본은 매핑했으나 쥔 장갑 형상은 손에 고정했다. 독립 손가락 동작과 장비 교체는 남았다. 머리·스카프·옷자락 BoneSpring 5개는 프리팹에서 참조만 확인했다.
- [Yura 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Yura.asset)의 기본 무기 14와 [쌍검 세트](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_DualBladeAnimationSet.asset)의 [AbilitySet](../../Assets/10.Datas/Ability/Migrated/PlayerDualBladeAttackData/AbilitySet_PlayerDualBladeAttackData.asset)을 대조했다. DualBlade.Light.00 → Attack_1 → Combo01_1, DualBlade.Heavy.00 → HeavyAttack_1 → Combo04_1이다. [Yura 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Yura.prefab)과 동일 시간의 대기·걷기·달리기·방어·일반·강공격·중단 혼합을 Unity 프리뷰에서 비교했다. 걷기는 별도 보조 클립이다. 30fps 281프레임 재디코딩, 양쪽 화면 누락 검사 통과. CSV는 프레임 다음에 Yura와 대상 순으로 좌우 다리 각 4점, 양손·소켓·칼끝 각 2점, 땋은 머리 1점의 XYZ, 마지막에 대상 장화 2개의 최저 Y를 기록한다. 없는 표식은 0이다.
- 일반 공격 169프레임의 안쪽 면 노출은 의상 뒷면 제거로 개선했다. 같은 조건의 전후 좌표 차이는 0이다. 무릎과 앞자락 관통은 남았다. 양손과 소켓 거리 변화는 최대 0.002mm 미만이다. 대기 밑창 높이 +13~29mm, 걷기 최저 −2mm, 달리기 오른발 최저점 전후 2프레임의 설정 속도 대비 후방 이동 추정 67mm다. 실제 지형 접지와 구분한다.
- 공유 Editor에서 다른 캐릭터 임포트·검수가 병행되고 MCP 응답이 간헐적으로 끊겨 Play 진입을 보류했다. 다음은 격리 Play에서 실제 쌍검과 내장 단검 중복을 방지하고 KCC·지형 IK·MagicaCloth 켬/끔, 좌우 급회전·급정지, 판정과 칼끝, 피격 중단·복귀를 대조한다. 두건·땋은 머리와 어깨의 간섭, 팔과 얼굴 색, 무릎 관통과 뒤쪽 면은 실제 TPS에서 재검수한다. 사용자 외형 인수와 플레이어 발급 전이다.

## 표면과 재질 r07

**사용자 확정 정본**은 [TwinDaggers_A_Lite07.blend](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend)다. 착의 A 자세와 Blender 재질을 포함한다. 20구도 비교의 오른쪽이 기준이며 아래 r06 이전 기록은 제작 이력이다. SHA-256은 `9644AD507D43EB4CDA8939A8C49BD1D665AA5AA6D48B480C968C4F69E508E3D6`이다.

6단계 리그와 게임 검수 요청문을 기준으로 진행했다. 정본을 덮어쓰는 `finish07.py`와 비교 렌더 생성기는 원래 출력 경로로 재실행하지 않는다. 별도 사본에서 시작한다.

[20구도 전후 비교](../../ArtSource/TwinDaggers/Modular/04_review/lite07/index.html) · [Blender 수정본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_Lite07.blend) · [부품별 검사와 해시](../../ArtSource/TwinDaggers/Modular/04_review/lite07/metrics.json) · [재질·메시 처리](../../ArtSource/TwinDaggers/Modular/02_blender/finish07.py) · [렌더](../../ArtSource/TwinDaggers/Modular/02_blender/finish07_views.py)

경량 r06을 유지하고 사본에서 13개 평가 메시와 12개 재질을 검사했다. 좌표가 같은 모서리에 두 면이 만날 때 면 사이 각도가 35° 미만이고 양쪽 끝 중 하나에서 법선 차이가 12° 초과인 경계는 2,371 → 94개다. 이 중 45° 초과는 906 → 25개다. 25개는 단검 17개, 헤어 6개, 의상 2개다. 날·재질 경계·법선 방향이 크게 다른 모서리를 일괄 평탄화하지 않았다. 세 면 이상 만나는 모서리는 이 지표에서 제외한다. 이 값은 시각적 결함 수와 다르다.

양팔에 ‘착의 팔꿈치 윤곽’ 셰이프 키를 추가해 장갑에서 8mm 이내는 고정하고 979개 정점을 최대 2.40mm 보정했다. 중심 구간에서 면 사이 각도의 95백분위는 27.25° → 17.77°다. 다른 12개 메시의 정점·삼각형·UV 해시는 동일하다. 저장 후 재검사에서 총 79,669삼각형, 중복·극소 삼각형 각각 0개, 기존 머리·헤어 1,255쌍 외 부품 교차 0건이다.

2K 색상 지도 10장과 1K 복부 명암의 원본은 유지했다. 네 방향의 주변 색과 비교해 대비를 제한적으로 높였다. 두건과 의상은 직물 결, 장화·장갑·칼집은 가죽 잔결, 단검은 금속 반사를 적용했다. 손목 피부는 이미지가 없는 기존 색상 재질을 유지했다. Blender 노드 기반으로 실제 이미지 해상도는 동일하다. 정지 외형은 사용자 확정. Unity용 베이크·리깅·전투 동작·성능은 미검증이다.

## 경량 r06

[수정 전후 5구도](../../ArtSource/TwinDaggers/Modular/04_review/lite06/index.html) · 경량 고정본(정리됨) · [검사값](../../ArtSource/TwinDaggers/Modular/04_review/lite06/metrics.json) · [수정과 검사](../../ArtSource/TwinDaggers/Modular/02_blender/lite06.py) · [렌더](../../ArtSource/TwinDaggers/Modular/02_blender/lite06_views.py)

r05 고정본의 사본에서 헤어 중복 면 6개를 제거했다. 중복을 제외한 삼각형 좌표 집합은 동일하다. 겹침 해소로 한 면만 사용하는 위치 기준 모서리는 2,685 → 2,689개다. 허리 장식은 일직선에 놓인 네 점과 인접 면을 다시 연결하고 UV를 보간했다. 의상의 열린 경계 모서리는 421개로 유지했다. 원본과 r05 편집본은 그대로 두었다.

저장 후 다시 열어 13개 평가 메시에서 좌표 기준 중복 삼각형과 면적 5×10⁻¹³㎡ 미만 삼각형이 각각 0개임을 확인했다. 무기 포함 79,669삼각형, 정점 50,547개다. 머리·헤어의 기존 교차 면 쌍 1,255개 외 다른 부품 교차는 없다. 두건을 숨긴 정수리와 허리 확대 렌더에서 새로운 틈이나 음영 이상은 보이지 않았다. 사용자 외형 검수 대기. 리깅·Unity 동작은 미검증이다.

## 경량 r05

[전후 렌더 16쌍과 면 구성 2쌍](../../ArtSource/TwinDaggers/Modular/04_review/lite05/index.html) · 경량 고정본(정리됨) · 편집본(정리됨) · [측정값과 파일 해시](../../ArtSource/TwinDaggers/Modular/04_review/lite05/metrics.json) · [감량·검사](../../ArtSource/TwinDaggers/Modular/02_blender/lite05.py) · [렌더](../../ArtSource/TwinDaggers/Modular/02_blender/lite05_views.py)

요청한 7만~8만은 Blender 착의 마스크 적용 후 쌍단검·칼집 포함 13개 메시의 삼각형 수로 집계했다. r04 대비 삼각형 201,849 → 79,675개(60.5% 감소), 정점 114,564 → 50,559개다. 헤어 정본과 착의 원본은 보존했다. 얼굴·몸체를 유지하고 나머지 11개 부품의 감량 설정을 편집본에 남겼다. 고정본은 이 11개의 현재 맞춤 형상에 감량을 적용했다. 두 파일을 다시 열어 정점 위치, 삼각형 수, 재질·UV 레이어 이름, 텍스처 내장을 확인했다.

r04 정점에서 대응 표면까지 부품별 거리의 95백분위는 최대 1.074mm, 최댓값은 장화 2.2951mm다. 임시 가중치로 팔꿈치·무릎을 45도와 90도로 굽힌 경우에도 최대 2.2951mm였다. 정지 자세에서 머리·헤어 교차 면 쌍은 1,255개이고 나머지 77개 조합에 교차는 없었다. 양손 장갑과 단검의 최단 거리는 각 약 0.464mm다. 헤어 중복 면 6개와 의상의 면적이 거의 없는 삼각형 2개가 남았다. 두건 음영·장화 윤곽은 사용자 검수 대기. 실제 리깅·전투 동작·Unity 성능은 미검증이다.

## 리토폴로지 r04

[전후 렌더 16쌍과 면 구성 2쌍](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/index.html) · [Blender 후보](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_r04_Retopo.blend) · [집계와 표면 거리](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/metrics.json) · [면·굽힘 검사](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/topology.json) · [원본 정점 대응](../../ArtSource/TwinDaggers/Modular/04_review/retopo04/source_indices.npz)

[조형](../../ArtSource/TwinDaggers/Modular/02_blender/retopo04.py) · [검사와 면 구성도](../../ArtSource/TwinDaggers/Modular/02_blender/retopo04_check.py) · [비교 렌더](../../ArtSource/TwinDaggers/Modular/02_blender/retopo04_views.py). 착의 r03을 보존하고 사본에서 의상·두건·장갑·장화·단검·칼집을 국소 감량했다. 모든 셰이프에서 대응하는 공유 모서리를 연결하고 면 모서리별 UV와 분할 법선을 이관했다. 헤어는 삼각형과 위치를 유지했다. 얼굴·몸체는 교체하지 않았다. 파일 SHA-256은 `55D5DF9A17F5F7C31CE7FB7592D5B5AFBF3EAED70BA0E72826D2876C3988A90B`이다.

Blender의 착의 마스크 적용 후 13개 메시 합계는 정점 205,660 → 114,564개, 삼각형 220,989 → 201,849개, 사각형 0 → 26,849개다. 사각형은 삼각형 환산 합계에 포함된다. UV·법선 분리 전 수치다. 검은 매화 Lite25의 Unity 표시 삼각형 71,567개는 별도 캐릭터의 참고값이며 TwinDaggers 예산은 미확정이다.

재개방 후 원본 정점에서 후보 표면까지 부품별 95백분위 최댓값 0.323mm, 최대 0.647mm는 장화에서 측정했다. 역방향은 후보 삼각형 중심 기준 최대 0.638mm다. 셰이프 0·중간·최대와 착의 조합에서 대응 정점 좌표를 대조했다. 팔꿈치와 무릎의 임시 선형 혼합 45·90도 시험 중 최대 차이는 0.648mm였다. 처음 3mm를 넘던 구간은 보호 범위를 넓혔다. 머리와 헤어의 기존 교차 1,606쌍을 제외한 77개 조합 교차 0건, 양손 파지와 칼집 상단 간격은 각각 1mm 미만이다.

재구성한 11개 메시의 위치 기준 경계·비정상 모서리·퇴화면·중복면 수는 증가하지 않았다. 기존의 면적이 거의 없는 삼각형 18개, 헤어의 같은 위치 중복면 6개와 비정상 모서리는 남아 있다. 얼굴 3방향·전신·장비를 정지 렌더로 대조했고 HTML의 PNG 32장 압축 해제, SVG 4장 포함과 모의 전환 검사를 확인했다. 미술 판정은 사용자 검수 대기. 실제 Humanoid 리깅·공용 모션·물리, Unity 분할 정점과 성능은 미검증이다.

## 착의 r03

[21구도 전후 비교 HTML](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/index.html) · [전신](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/overview.jpg) · [뒤 어깨·파지·칼집 비교](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/compare.jpg) · [Blender A 자세](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_A_r03.blend) · [조형과 검사 코드](../../ArtSource/TwinDaggers/Modular/02_blender/assembly03.py) · [부품별 검사값](../../ArtSource/TwinDaggers/Modular/04_review/assembly03/checks.json)

3단계에서 r02 사본의 목 아래와 상의 깃, 등판 위 목도리 주름, 팔토시와 장화 입구를 맞췄다. 어깨·겨드랑이의 옷 안쪽 피부는 착의 마스크로 가렸다. 땋은 머리를 목도리에 가깝게 놓았다. 목 뒤가 보이던 사선에서 목도리로 틈을 덮은 것을 확인했다. 헤어 r04 정본과 착의 r02 원본은 보존했다.

4단계에서 양손 장갑의 손가락을 손잡이에 감고 손목 각도에 맞춰 칼날을 바깥쪽으로 돌렸다. 칼집 두 개의 고리를 허리띠에 맞췄다. 단검은 각 장갑에, 칼집은 의상에 부모 연결했다. Blender 재개방 후 장갑 정점과 단검 표면 간 최소 거리는 양쪽 0.464mm, 칼집 상단 정점과 의상 표면 간 최소 거리는 0.493mm와 0.560mm다.

착의 마스크와 셰이프 키 적용 후 13개 메시의 서로 다른 조합 78개를 검사했다. 몸체와 상의 734쌍, 장갑과 단검 각각 961쌍, 의상과 칼집 838·1,118쌍을 포함해 의상·장비 관련 교차는 0쌍이다. 두피와 헤어의 기존 1,606쌍은 그대로다. 정면·사선·후면과 부위별 정지 렌더를 대조했다. HTML 내장 PNG 42장 압축 해제, 전환 스크립트 구문과 모의 버튼·방향키 검사 통과. 착의본 SHA-256은 `337B2C8018068F517FD913DA78D401FE23F8F7C061A268C24C7F10B04677C71F`이다.

정지 조형 사용자 검수 대기. 단일 메시 내부 교차, 리깅 후 손가락 변형·발도와 수납·동작 간섭 및 Unity 플레이는 미검증이다.

## 착의 r02

[착의 검토 HTML](../../ArtSource/TwinDaggers/Modular/04_review/assembly02/index.html) · [전신 6방향](../../ArtSource/TwinDaggers/Modular/04_review/assembly02/overview.jpg) · Blender A 자세(정리됨) · [조립 코드](../../ArtSource/TwinDaggers/Modular/02_blender/assembly02.py)

헤어 r04 정본 사본에 착의 r01의 두건·목도리·전투복·장갑·장화·쌍단검·칼집을 결합했다. 몸체 A 자세와 두건 여유, 오른쪽 어깨 앞으로 넘긴 묶음은 셰이프 키로 분리했다. 뒤 어깨와 팔토시 경계를 맞추고 칼집을 허리 쪽으로 이동했다. 두 입력 해시는 그대로이며 착의본 SHA-256은 `D1AB14AAD787EED1CCBA1652C337F77133AEEBC70A390E3E82C75C31F82FBD24`이다.

Blender 재개방 시 메시 13개, 몸체·얼굴·헤어 기본 정점 일치와 파일 텍스처 내장을 확인했다. A 자세에서 헤어와 두건, 헤어와 전투복, 얼굴과 두건, 몸체와 두건 사이 교차는 각 0쌍이다. 몸체와 상의는 어깨·겨드랑이 부근에 교차 734면 쌍이 남았다. 전신 6방향과 세부 6장 렌더, HTML 내장 PNG 12개 및 스크립트 구문 확인. 측면의 묶음과 목도리 사이 여유, 겨드랑이 경계, 파지와 칼집 고정은 사용자 검수 대기. 리깅·동작·Unity 검증 전이다.

## 헤어 r04

**사용자 확정 정본은 헤어 r04다.** 이후 헤어 조정과 두건 피팅은 아래 Blender 정본의 사본에서 시작한다. 기본 몸체 r04의 기존 헤어와 헤어 r02·r03은 비교 이력으로 보존한다.

[정면 중심선과 5방향 비교 HTML](../../ArtSource/TwinDaggers/Modular/04_review/hair04/index.html) · [정면](../../ArtSource/TwinDaggers/Modular/04_review/hair04/front.png) · [Blender 헤어 정본](../../ArtSource/TwinDaggers/Modular/02_blender/TwinDaggers_Adult_Base_TPose_r04_Hair04.blend) · [조형 코드](../../ArtSource/TwinDaggers/Modular/02_blender/hair04.py)

정본 SHA-256은 `75FA3D85AFD8087186E8CE1DE5D8F7EBE5D425088AA95F275D5FFA59AD74C37C`이다.

사용자 정면 표시를 따라 r03 사본에서 정수리와 앞 가르마를 미간 중심에 맞췄다. 윗머리만 수직축 기준 최대 9.6도 회전하고 가르마 위치를 보정했다. 재개방 후 얼굴·몸체 정점과 헤어 부모 연결을 확인했다. 동일 구도 5방향 렌더를 대조하고 HTML 내장 PNG 10장의 크기와 스크립트 구문을 검사했다. 확정 범위는 헤어 정지 조형이다. 두건 피팅·동작·Unity 적용은 미검증이다.

## 헤어 r03

[정면](../../ArtSource/TwinDaggers/Modular/04_review/hair03/front.png) · [사선](../../ArtSource/TwinDaggers/Modular/04_review/hair03/turn.png) · [비교 사진](../../ArtSource/TwinDaggers/Modular/04_review/hair03/compare.jpg) · Blender 사본(정리됨) · [조형 코드](../../ArtSource/TwinDaggers/Modular/02_blender/hair03.py)

r02 사본에서 정면 기준 윗머리를 반시계로 4.5도 돌리고 화면 오른쪽 옆머리를 귀 쪽으로 모았다. 뒷목 아래 묶음은 유지했다. 재개방 후 얼굴·몸체 정점 일치와 머리 연결을 확인했다. 비교 사진 첫 줄은 기존 정면, 수정 정면, 수정 사선 순이며 아래는 수정 양측면과 후면이다. 정지 조형 사용자 검수 대기. 동작 및 Unity 미검증.

## 헤어 r02

[헤어 4면도·연결 전후 6쌍·단독 렌더 3장 HTML](../../ArtSource/TwinDaggers/Modular/04_review/hair02/index.html)

[헤어 단독 4면도](../../ArtSource/TwinDaggers/Modular/00_reference/hair02/sheet.png) · [입력 기록](../../ArtSource/TwinDaggers/Modular/00_reference/hair02/input.json)

r01에서 빠진 왼쪽을 향한 측면의 묶음을 복원하고, 세 곳의 청록 장식과 뒷머리 땋은 결을 강조했다. 후면 원화의 묶음은 중앙으로 치우쳐 있어 피팅은 정면 기준으로 캐릭터 오른쪽을 따른다.

[Tripo GLB](../../ArtSource/TwinDaggers/Modular/01_tripo/hair02/hair.glb) · [해시](../../ArtSource/TwinDaggers/Modular/01_tripo/hair02/sha256.txt) · 연결본(정리됨) · [피팅 코드](../../ArtSource/TwinDaggers/Modular/02_blender/hair02.py) · [전후 비교](../../ArtSource/TwinDaggers/Modular/04_review/hair02/compare.jpg)

Nexus v2 생성과 내보내기 성공. 모델 `01a29699-13da-7190-8d2e-e623596a6c03`, 내보내기 작업 `01a29699-1ea1-7126-8f37-61c68bab8953`, 결과 `01a29699-2f2b-7aba-887a-11d2083f0b38`. 기존 조립기가 읽지 않도록 GLB는 별도 하위 폴더에 보존했다.

r04 사본에서 기존 헤어와 보조 다발을 교체해 head 자식으로 연결했다. 시야를 가리던 앞머리를 올리고 묶음을 오른쪽 등 뒤로 옮겼다. 측면의 청록 번짐은 윗머리 전용 Blender 재질로 보정했다. 동일 조명과 카메라의 비교표는 1·3행이 기존, 2·4행이 변경, 마지막이 헤어 단독이다.

재개방 시 얼굴·몸체 정점 일치, UV와 2048×2048 내장 이미지, 34,828정점과 34,503면 확인. 정지 상태 몸체 교차 0쌍. 두피를 포함한 head 교차 1,187면 쌍이 남아 귀 주변 가닥과 고개 회전 간섭은 후속 검수 대상이다. 착의 r01과 r04 원본 보존. 두건·리깅·물리·Unity 미적용, 사용자 미술 검수 대기.

## 기본 몸체 r04

[모발 조형과 결 전후 6쌍](../../ArtSource/TwinDaggers/Modular/04_review/base04/index.html) · Blender 사본(정리됨) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base04.py)

정면에서 화면 오른쪽 윗머리를 부풀리고 귀 앞뒤의 꺾임을 완화했다. 뒤통수부터 땋은 머리까지 피부가 비치던 틈을 덮고 머리끈 쪽으로 모았다. 새 다발 24개에 전용 1024×1024 결 텍스처를 입혔다. 기존 헤어의 명암 경계만 완화하고 원본 이미지와 얼굴·피부 재질은 유지했다.

r03 해시 보존, 새 메시 유효성 및 좌표 검사 통과. r04 재개방 후 내장 텍스처와 정면·사선·측후면 렌더 확인. 비교 HTML 이미지 12장 디코딩과 자바스크립트 구문 검사 통과. r04 SHA-256은 `51B6ED545CC6F7A088617A7DD5BBC0D3CAA2FA4365A9033D9006484919CD3B90`이다. 정지 조형 사용자 검수 대기. 두건 피팅과 고개 회전 중 귀·뺨·목 간섭, Unity 검증은 미수행이다.

## 기본 몸체 r03

[헤어 전후 5쌍](../../ArtSource/TwinDaggers/Modular/04_review/base03/index.html) · Blender 사본(정리됨) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base03.py)

가르마를 중심 쪽으로 옮기고 정면에서 화면 왼쪽 윗머리를 둥글게 올렸다. 모발 세 다발을 더해 관자놀이까지 연결했다. 얼굴·피부 재질은 유지했으며 기존 헤어의 높이 1.49m 아래 정점은 변경 없음. 정면·양쪽 사선·측면·뒤 사선 렌더와 HTML 내장 PNG 10장을 확인했다. 사용자 검수 대기. 착의·동작은 미검증이다. r03 SHA-256은 `AA3150EA4AA786AD83E368CD61BC1FFA439E147428239B5E186172DA4AB5AC16`이다.

## 기본 몸체 r02

[전후 비교 16장](../../ArtSource/TwinDaggers/Modular/04_review/base02/index.html) · Blender 사본(정리됨) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base02.py)

r01의 체형·피부 원본 이미지와 UV를 유지했다. 이마의 어두운 띠를 줄이고 관자놀이와 가르마 주변에 모발 다발 7개를 추가했다. 피부의 세 단계 명암 경계를 완화하고 목 양쪽 메시의 색을 연결했다. r03 비교 중 r02 제작 스크립트가 재실행되어 r02 SHA-256이 `8F132BEF72DB2D28298541AE65216199653873B03CFAEA73EE547CEE7398A86D`에서 `6E936CBF2DBF1B780C036D0DE86931B7E9C1A0102C538DBA169DD1F0939A4AF4`로 변경됐다. 재생성한 13장의 픽셀은 기존 HTML 내장본과 일치하며 PNG는 기존 내장본으로 복원했다.

정면·사선·측면과 전신·뒷목 정지 렌더를 대조했다. Blender 재개방으로 메시 4개와 내장 텍스처, 몸체 셰이프 키 4개를 확인하고 HTML 이미지 16장을 디코딩했다. 측면의 긴 잔머리, 고개 회전 시 볼과 목의 간섭 및 두건 피팅은 후속 확인 대상이다. 사용자 미술 검수 대기. 착의본·Unity 미반영.

## 기본 몸체 r01

[전신과 부분 확대 10장](../../ArtSource/TwinDaggers/Modular/04_review/base01/index.html) · 성인형 T 자세(정리됨) · [제작 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/base01.py)

착의 보정에 앞서 적발 창술사 Adult_Base_TPose_r08 사본과 착의 r01의 얼굴·헤어를 결합했다. 두건을 제거하고 두피색과 모발의 폭, 땋은 머리 위치, 몸체의 셀 명암과 목 피부색을 조정했다. 착의본 해시는 유지됐다. 기본 몸체 SHA-256은 `CABD427ADD7D546B772A0A85DFE044D043EDD0DE08D20A018E11E8C05CD6A554`이다.

Blender 재개방으로 메시 3개, 내장 텍스처와 몸체 셰이프 키 4개를 확인했다. HTML의 PNG 10장 디코딩 확인. 뒷목 색 경계가 남고 머리와 몸통은 분리 상태다. 체형 사용자 검수 대기. 목 회전과 헤어 간섭, 리깅 및 Unity는 미검증이다.

## Blender 착의 조립 r01

[사진 11장과 원화 2장](../../ArtSource/TwinDaggers/Modular/04_review/assembly/index.html) · A 자세 사본(정리됨) · [재조립 스크립트](../../ArtSource/TwinDaggers/Modular/02_blender/assemble.py). 로컬 ArtSource 보관. 조립본 SHA-256은 `03A313A62B5D8BE2CED536FB9C5C43CB75E629EE01FC579C6C6A9C92FFC90959`이다. 스크립트 재실행은 같은 출력 경로를 사용한다.

적발 창술사 Adult_Base_TPose_r08의 몸체 사본을 사용했다. 팔 각도와 피부색, 착의 가림을 적용하고 Tripo 맨손은 비교용으로 숨겼다. 두건과 머리카락 겹침을 줄이고 장식 위치와 땋은 머리 방향을 조정했다. 장화·장갑·단검은 좌우 배치하고 칼집 두 개는 왼쪽 허리에 뒀다.

Blender 5.2에서 다시 열어 메시 14개와 파일 텍스처 내장을 확인했다. 전신 6방향·얼굴 3방향·장비 2장 정지 렌더 확인, HTML 내장 PNG 13개 디코딩 확인. 사선에서 보이는 뺨의 잔머리와 겨드랑이 안쪽, 손가락과 단검 사이의 틈, 칼집 고정과 수납은 추가 조정 대상이다. 사용자 미술 검수 대기. 리깅·공용 모션·Unity 플레이 검증 전이다.

## Tripo 원본 r01

[원본과 검토 자료 ZIP](../../ArtSource/TwinDaggers/Modular/TwinDaggers-Tripo-r01.zip) · [원화와 GLB 3방향 비교](../../ArtSource/TwinDaggers/Modular/04_review/index.html) · [입력 해시·옵션·작업 ID·출력 해시](../../ArtSource/TwinDaggers/Modular/01_tripo/generation.json)

승인된 24장으로 얼굴·헤어·두건·의상·장화는 4방향, 손·장갑·단검·칼집은 단일 이미지로 생성했다. Smart Mesh Nexus v2, 표준 2K, PBR 끔. 얼굴만 대칭을 사용했다. 생성 9건과 GLB 내보내기 9건 성공. 실제 차감액은 조회 불가다. 파일은 로컬 ArtSource에 있다.

입력 해시와 GLB 2.0 길이, UV, 인덱스 범위, 내장 컬러 이미지 각 2048×2048을 확인했다. Meshopt 압축을 풀어 원본 각 1개씩 총 189,497삼각형을 로컬 렌더로 대조했다. 착의 조립 후의 비용은 별도다. 사선에서 코와 턱이 뾰족해 보이고 두건 안쪽 천이 보인다.

## 부품 원화 r01

원화와 방향별 PNG 묶음(정리됨) · [생성 입력과 지시문](../../ArtSource/TwinDaggers/Modular/00_reference/r01/prompts.json) · [착의 조립 기준](../../ArtSource/TwinDaggers/Modular/00_reference/r01/assembly.png). 조립 기준은 기존 Sheet.png 사본이다. 원본과 분리 자료는 로컬 ArtSource에 있다.

- 얼굴·머리카락·두건과 숄·의상·장화는 정면, 화면 왼쪽을 보는 측면, 후면, 반대 측면 순으로 분리했다. 손·장갑과 팔 보호대·단검·칼집은 단일 시점이다. submit01의 24개 PNG와 분할선 양옆의 여백을 확인했다.
- 머리카락 초안의 측면을 수정했다. 조립 시 땋은 머리는 본인 오른쪽 어깨 앞으로 넘긴다. 칼집은 [단검](../../ArtSource/TwinDaggers/Modular/00_reference/r01/dagger.png)의 곡률을 반영한 [별도 시안](../../ArtSource/TwinDaggers/Modular/00_reference/r01/sheath.png)을 좌측 허리에 두 개 배치할 계획이다. 칼날 수납과 손잡이 파지는 3D에서 대조해야 한다.
- 몸체 단독 생성은 이미지 도구의 안전 필터로 차단돼 조립 단계에서 기존 성인형 몸체를 활용했다.

## 전신과 얼굴 기준

[정면·사선 포트레이트](../../ArtSource/TwinDaggers/00_reference/Portrait.png) · [전신 4면도](../../ArtSource/TwinDaggers/00_reference/Sheet.png). 정면부터 화면 왼쪽을 향한 측면, 후면, 반대 측면 순이다. 본인 왼쪽 두건 장식과 오른쪽 어깨의 땋은 머리를 대조했다. 왼쪽 측면 단검집 입구를 후면과 같은 두 개로 수정했다. 칼집은 칼날보다 짧게 그려져 모델링 전에 길이와 곡률 조정이 필요하다.

포트레이트 입력은 전신 시안, 4면도 입력은 포트레이트와 전신 시안 순이며 단검집 보정에는 첫 4면도를 사용했다.

~~~text
Create a finished horizontal 3:2 dual portrait illustration of the EXACT adult desert assassin from reference. Two equally large chest-up portraits on one continuous pale warm gray neutral background. Left perfectly straight front face, right three-quarter turned toward viewer's left, same head size and eye level. Leave visible space over both hood peaks. Faithful identity: sun-warmed brown skin, piercing narrow amber eyes with tiny light points, angular brows, black side bangs, restrained confident closed lips slight smirk. Fully uncovered nose mouth chin, no mask. Sand linen hood worn up with broken brass sun turquoise pin on HER LEFT temple (viewer right in front, visible near side in 3/4), single low black thick braid with turquoise beads over her RIGHT shoulder, frayed ochre mantle with rusty geometric embroidery below chin and midnight tunic. Match original illustration's exquisite fine tinted lines and crisp cel shadow planes, cool soft bounce, gentle upper left daylight. Highly finished game portrait, natural cloth grain, uncluttered. No labels, no border, no text, no weapons.
Wide landscape 2:1 white background professional orthographic model turnaround, EXACTLY FOUR evenly spaced full-length standing illustrations of the SAME adult woman desert assassin, large and clear, from hood tip to boot soles, same scale, aligned at crown waist and feet. Left to right: perfectly straight FRONT, strict profile looking toward screen LEFT, straight BACK, strict opposite profile looking toward screen RIGHT. No perspective. Neutral standing relaxed A stance, boots planted hip width, arms slightly out. First reference locks exact face, uncovered mouth, warm brown skin, amber eyes, hair, sand hood with single turquoise brass sun pin on HER LEFT temple (visible front viewer right and profile facing screen left ONLY), black braid falling forward over her RIGHT shoulder (visible front viewer left and profile facing screen right). Second reference locks entire costume, proportions, paired curved daggers held tips down at sides, dark gloves, leather bracers, sleeveless indigo tunic with gold edged split tails reaching knees, belts with sun buckle in front, two empty leather scabbards side by side on HER LEFT rear hip, charcoal tapered trousers, embossed brown boots. Same outfit in all views, at rest with no wind. Two frayed ochre scarf ends with rust geometric borders hanging down back, ending near belt. Crisp fine tinted linework, cel shadows, fabric and metal details as references. Clear space between figures, all feet and hood tops inside. Only four figures one row, no scenery, no writing, no panels, no extra objects.
Minimal local correction only to this exact wide 2:1 four view sheet. In the SECOND figure from left, facing screen left, at the rear hip just behind the elbow, there are three small brown leather tubes. Remove the extra uppermost opening. Draw exactly TWO parallel dark brown leather scabbards with exactly TWO open rims at the same height side by side, matching the back view. Preserve the entire rest of the picture as exactly as possible, including every pose, detail, face, sidedness, scale and whitespace, four full figures on white, hood peaks and soles completely inside.
~~~

[전신 시안 1종](../../ArtSource/TwinDaggers/00_reference/Desert.png) · 사용자 미술 검수 대기. 첨부 그림과 프로젝트 화풍으로 얼굴 기준을 잡고 사막 복식과 낮게 땋은 머리로 변경했다. 가리개가 있던 시안과 대조해 코와 입이 드러나고 두건과 쌍단검이 유지됨을 확인했다. 3D·Unity 적용 전이다.

생성 입력은 얼굴 기준 → 사막 시안, 마지막 편집은 사막 시안 → 얼굴 기준 순이다.

~~~text
ONE stunning full-body vertical premium Korean fantasy action RPG character key illustration, one original adult woman twin dagger assassin from a fictional nomadic desert clan. Use reference for finely controlled anime drawing style, sharp determined amber eyes and brows ONLY. Completely redesign hair and costume. Sun-warmed bronze olive skin, windblown raven side bangs and a single LOW thick black braid threaded with small turquoise beads whipping sideways from beneath a loose sand-ochre linen hood. No high ponytail. A deep petrol indigo veil snug across nose and mouth, only piercing golden eyes visible under shadow of hood. A tiny hammered brass broken sun disc set with turquoise fastens the hood at temple, echoed as her clan mark on belt. Lithe, dangerous, silent. Low stalking forward step across a dune crest, both knees bent, weight loaded, body angled three quarter, staring up directly at viewer, arms spread low and wide in ambush. EXACTLY TWO wicked short recurved silver jambiya daggers, one in each gloved hand, distinct handles, antique brass hilts and blackened fullers with bright edges, both blades cleanly silhouetted against empty light sand. Practical fitted sleeveless midnight blue woven tunic, asymmetric weathered tan desert shoulder shawl with a long wind-whipped torn edge and restrained rust red geometric woven border streaming behind. Narrow strip of waist, russet layered leather belt, two empty fitted sheaths at back hip, indigo split hip panels over tapered charcoal trousers, embossed leather forearm guards and soft sandproof knee boots. No harem pants, no ninja wraps, no modern gear. Bold simple masses, sparse jewelry. Warm late afternoon rim light, cool reflected shadows, blowing sand curling past boots, pale sunbleached ivory sky and distant hazy dunes, minimal background. Elegant precise tinted linework and crisp directional cel shadows like reference, high-end hand drawn game illustration. Show entire figure from hood to soles and both blade tips inside frame with breathing room. No text, no panels, no other subjects.
Precisely edit ONLY the first illustration. Remove the dark blue face covering completely from the nose, cheeks, lips, chin and jaw. Reveal her entire naturally warm brown lower face down to her chin, a small cel-shaded nose and a resolute closed mouth with a faint confident smirk like the second reference, in skin color and shadow consistent with her existing forehead and arms under the hood. No mask or veil at all. Keep the sand hood on and the tan scarf around her shoulders below the chin. Preserve the first image's exact amber eyes, expression, gaze, braid, hair, lighting, outfit, daggers, pose, dunes, full body framing, aspect ratio and style. Second reference only for nose, mouth and jaw shape. Single full body illustration, no additional views.
~~~
