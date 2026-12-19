# 검은 매화 · 카타나 검객

## 현재 상태

**25번 Adult형 · 얼굴·헤어·저고리 개선본** · [기존 착의본·Arin과 비교](../../ArtSource/BlackPlum/Modular/04_review/portrait25/compare.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Front.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Turn.png) · [뒷머리](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Rear.png) · [필드 전신](../../ArtSource/BlackPlum/Modular/04_review/portrait25/Field.png) · [필드 상체](../../ArtSource/BlackPlum/Modular/04_review/portrait25/FieldPortrait.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/portrait25/GuardDetail.png)

[기준 체형](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend)과 피부 원본, 21~24번 비교본은 유지했다. 25번의 [기존 착의본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_finish25.blend)을 바탕으로 [편집본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait25.blend)과 [검사·내보내기 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/portrait25.py)를 만들었다. 원본 메시 섬 순서를 사용한다. Blender 5.2에서 `-b BlackPlum_finish25.blend --python-exit-code 1 -P portrait25.py -- verify export`로 실행한다.

- 눈꺼풀과 속눈썹 뿌리를 함께 조정하고 홍채의 명암과 반사광을 분리했다. 코끝·입매·턱선과 목 경계 58개 정점의 위치와 가중치를 다듬었다.
- 이마와 눈썹이 보이도록 앞머리를 나누고, 옆머리는 방어할 때 소매를 피하도록 조정했다. 뒷머리는 넓은 다발을 엇갈리게 겹쳤다. 앞머리 아래의 그림자를 얼굴 정점색에 저장했다.
- 어깨선과 겹깃·고름의 위치를 맞추고 동정 옆에 두 줄의 실과 직조 무늬를 넣었다. 머리핀과 고름에 은매화 꽃잎·꽃술과 붉은 보석을 모델링하고 귀걸이 체인과 보석을 연결했다.

[Unity 프리팹](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Portrait.prefab)과 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Portrait.prefab.meta) · [FBX](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumPortrait25.fbx)와 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumPortrait25.fbx.meta) · [URP 셰이더](../../Assets/06.Shaders/CharacterSilk.shader)와 [메타](../../Assets/06.Shaders/CharacterSilk.shader.meta) · [외형 셰이딩](../../Assets/06.Shaders/CharacterPortrait.hlsl)과 [메타](../../Assets/06.Shaders/CharacterPortrait.hlsl.meta). 카타나 프리팹에서 파생했다. `Portrait_` 재질 12개만 `_SILK_PORTRAIT`를 사용한다. 아트 원본·사진·모델 폴더와 관련 메타는 Git 무시 대상이라 로컬에 보관한다.

| 확인 범위 | 결과 |
|---|---|
| Blender | 머리 좌우 최대 38도, 상하 최대 20도와 복합 회전을 포함한 21자세에서 머리카락과 얼굴·겹깃·의상, 겹깃과 얼굴·목의 교차 0건. 턱선 틈 0.001mm 미만. FBX 재수입 결과 본 67개, 메시 40개, 삼각형 141,695개. 기존 177,077개에서 약 20% 감소했다. |
| Unity 프리팹 | 휴머노이드 Avatar와 카타나 컨트롤러, 렌더러 40개의 메시·본 매핑 확인. 누락 스크립트와 해당 셰이더 진단 메시지 0건. Magica Cloth 2의 뒷머리·옆머리·치마·고름·노리개 5개 그룹과 공유 캡슐 7개 확인. 뒷머리 최종 조정 전 같은 리그에서 사전 데이터 생성 성공. |
| 대기→방어→대기 | Unity에서 초당 30장씩 대기 95장과 방어 89장, 실제 컨트롤러의 양방향 전환 구간은 초당 60장씩 44장을 추출했다. 228장의 변형 메시에서 13쌍씩 총 2,964회 검사해 교차 0건. 머리카락과 얼굴·의상·겹깃·목·꽃잎 다섯 묶음·보석, 겹깃과 의상·목, 목과 의상을 비교했다. 머리핀 고정축과 메시 내부의 자기 교차는 검사에서 제외했다. |
| 카타나 | 뒷머리 최종 조정 전 같은 리그의 방어 179회 표본에서 왼손 기준점과 LeftGrip 사이 최대 거리 약 0.0012mm, 축 오차 약 0.020도. 손가락별 표면 접촉은 별도다. |

사진은 천 물리를 끈 Unity 격리 프리뷰다. 필드는 RiverBasin4km의 지형과 주변 배경을 복제했다. Arin은 가독성 비교용으로만 같은 대기 클립과 조명에서 촬영하고 키에 따라 카메라를 조정했다. 개선본에 Arin의 메시·텍스처를 이식하지 않았다. 눈을 더 크게 뜨고 입꼬리가 약간 올라간 표정은 검수용 제안이다. 사용 중인 Play 세션과 스폰 설정은 유지했다. **사용자 테스트 대기** 항목은 실시간 천 물리와 이동·공격 시 관통, 손가락 접촉과 발 접지, 실제 TPS 거리의 가독성과 최종 미술 품질이다.

## 이전 외형 비교본

**25번 Adult형 외형 개선본** · [같은 조명의 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/finish25/compare.html) · [필드 전신](../../ArtSource/BlackPlum/Modular/04_review/finish25/Field.png) · [얼굴과 옷깃](../../ArtSource/BlackPlum/Modular/04_review/finish25/FieldPortrait.png) · [후면](../../ArtSource/BlackPlum/Modular/04_review/finish25/Back.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/finish25/Guard.png) · [양손](../../ArtSource/BlackPlum/Modular/04_review/finish25/Hands.png)

[편집용 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_finish25.blend) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/finish25.py) · [Unity 메시](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumFinish25.fbx)와 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumFinish25.fbx.meta) · [개선 프리팹](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Finish.prefab)과 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Finish.prefab.meta) · [URP 셰이더](../../Assets/06.Shaders/CharacterSilk.shader). 모델 폴더의 프리팹과 Finish_ 재질 12개는 Git 무시 대상이라 로컬에 보관한다.

기준 체형과 피부 원본을 유지했다. 카타나 프리팹에서 파생해 소매·허리·치마의 주름과 고름 굴곡을 조정했다. 원래 UV와 별도로 기준 자세 좌표와 소재 구분을 저장했다. 머리카락 정점색과 결, 목과 턱의 음영, 눈동자 반사, 비단·은사·금속·보석·양말·구두의 광택을 분리했다. 기존 lilToon 프리팹은 비교용으로 보존한다.

Blender 기준 자세에서 의상과 몸·노출부·목·겹깃·머리카락 간 교차는 0건이다. 의상 자체의 겹침과 동작 중 관통은 이 수치에서 제외한다. FBX 재수입 시 본 67개, 메시 40개, 삼각형 177,077개를 확인했다. Unity에서 새 프리팹의 Magica Cloth 2 다섯 그룹 사전 데이터 생성 성공. 방어 179회 표본에서 왼손 기준점 최대 오차 약 0.0012mm, 축 약 0.020도. 손가락별 밀착은 별도 검수 대상이다.

필드 사진은 RiverBasin4km 지형과 주변 배경을 복제한 Unity 격리 프리뷰다. 사진에서는 천 물리를 껐다. 사용 중인 Play 세션과 실제 스폰 설정은 유지했다. 실시간 머리카락·치마·고름 움직임, 공격과 접지, 최종 미술 품질은 사용자 테스트 대기다.

## 카타나 리깅과 의상 물리

**검은 매화 25번 · Magica Cloth 2 설정 및 카타나 파지 적용** · [대기 전신](../../ArtSource/BlackPlum/Modular/04_review/cloth25/Idle.png) · [오른손](../../ArtSource/BlackPlum/Modular/04_review/cloth25/Hand.png) · [방어 전신](../../ArtSource/BlackPlum/Modular/04_review/cloth25/GuardFull.png) · [양손](../../ArtSource/BlackPlum/Modular/04_review/cloth25/Hands.png)

[카타나 변형 프리팹](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Katana.prefab)과 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Katana.prefab.meta) · [전용 컨트롤러](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Katana.controller)와 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Katana.controller.meta) · [대기](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_KatanaIdle.anim)와 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_KatanaIdle.anim.meta) · [방어](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Guard.anim)와 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Guard.anim.meta). 기존 리깅 프리팹의 별도 변형이며 Git 무시 폴더에 로컬 보관한다.

뒷머리·옆머리·치마·고름·노리개에 BoneCloth 5개를 연결했다. 보조 본 15개와 끝점 7개를 사용하고 몸통·상완·허벅지 캡슐 7개를 공유한다. Unity 격리 프리뷰에서 Magica Cloth 2의 사전 빌드 데이터를 메모리에 생성해 다섯 그룹 모두 공용·개별 데이터 성공을 확인했다. 다른 Play 세션은 유지했다. 사진은 물리를 끈 파지 검수용이며 움직일 때의 치맛단 벌어짐과 헤어·장식 관통은 사용자 테스트 대기다.

프로젝트의 [카타나](../../Assets/03.Prefabs/Weapon/Katana/Weapon_Katana_01_Blade.prefab)를 오른손 KatanaGrip에 장착했다. 기존 Anime Katana Combat Pack의 AS_Anime_KC_Idle과 AS_Anime_KC_Block_01에서 전용 클립을 만들고 대기는 오른손, 방어는 양팔과 손가락을 보정했다. 두 손 기준점 간격 123mm. Animator의 Guard 불리언으로 대기→방어→대기 전환을 확인했다. 방어 클립을 초당 60회 간격으로 179회 측정한 왼손 기준점과 LeftGrip 간 최대 오차는 0.002mm 미만, 축 오차는 0.02도 이하다. 손가락 표면 전체의 접촉을 뜻하지 않는다. 공격·장비 교체·게임 입력 연결 및 실제 전투는 미검증이다.

## 기본 리깅본

**25번 겹깃 착의본 · 휴머노이드 리깅 및 Unity 격리 프리뷰 확인** · [일반 대기 보정본](../../ArtSource/BlackPlum/Modular/04_review/rig25/relaxed.png) · [카타나 대기](../../ArtSource/BlackPlum/Modular/04_review/rig25/katana.png) · [방어](../../ArtSource/BlackPlum/Modular/04_review/rig25/block.png)

[편집용 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_rig25.blend) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/rig25.py) · [Blender 변형](../../ArtSource/BlackPlum/Modular/04_review/rig25/pose.png) · [팔 벌림](../../ArtSource/BlackPlum/Modular/04_review/rig25/tpose.png) · [Unity FBX](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumRig25.fbx)와 [임포트 설정](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumRig25.fbx.meta) · [리깅 프리팹](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumRig25.prefab)과 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlumRig25.prefab.meta) · [전용 대기](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Relaxed.anim)와 [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25_Relaxed.anim.meta). 기존 정적 프리팹과 별도이며 Git 무시 대상이라 로컬에 보관한다.

BlackPlum_lapel25 기반으로 Blender 원래 자세와 숨긴 25번 몸체를 유지하고 Unity에는 착의 메시만 T 자세로 내보냈다. 본 67개 중 휴머노이드 52개(손가락 30개 포함)와 머리카락·치마·고름·노리개 보조 본 15개다. FBX 재반입 시 메시 40개, 삼각형 177,077개. 내보내기 전 정점별 영향 본 1~4개, 가중치 합 1을 검사했다. 새로 임포트할 때 옆머리 LeftLock·RightLock을 눈에 연결하지 않는다. 목 메시는 NeckMesh25, 본은 Neck이다.

Unity에서 Avatar isHuman·isValid 참, 스킨 렌더러 40개에 누락 본·재질 없음. PlayableGraph로 Humanoid_Relaxed_Idle과 Anime Katana Combat Pack의 AS_Anime_KC_Idle, AS_Anime_KC_Block_01 자세를 확인했다. [공용 대기](../../ArtSource/BlackPlum/Modular/04_review/rig25/idle.png)에서는 손이 치마에 파고들어 양쪽 Arm Down-Up 곡선에 0.18을 더한 별도 클립을 만들었다. 전용 클립은 자동 연결하지 않았다. 방어 자세의 치맛단이 크게 벌어진다. 무기 파지·옷감과 머리카락 물리·동작 전 구간 관통·실제 플레이는 미검증이며 미술 검수는 사용자 테스트 대기다.

## 이전 정적 프리뷰

**25번 겹깃 착의본 Unity 정적 프리뷰 · 사용자 미술 검수 대기** · [전신](../../ArtSource/BlackPlum/Modular/04_review/unity25/Full.png) · [정면](../../ArtSource/BlackPlum/Modular/04_review/unity25/Portrait.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/unity25/Angle.png)

[GLB 변환 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/unity25.py)로 아래 겹깃 수정본에서 [FBX](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25.fbx)와 텍스처 6장을 추출했다. [프리팹](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25.prefab) · [메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25.prefab.meta) · [FBX 메타](../../Assets/08.Models/Characters/BlackPlum25/BlackPlum25.fbx.meta). 모델 폴더는 Git 무시 대상이므로 로컬 보관한다. 렌더러 40개에 MaehwaDew 재질에서 복제한 전용 lilToon 재질 12개를 연결했다. 얼굴은 경계선 완화를 위해 최대 4096, 무압축, 밉맵 해제로 설정했다. 헤어 색은 재질 색상으로 근사했다. 플레이 용도라면 텍스처 메모리와 원거리 표시를 재검토한다.

다른 작업의 Play 세션을 유지하면서 RiverBasin4km의 Terrain_4_1과 마을 주변 정적 메시를 Unity 격리 프리뷰 씬에서 사용했다. 위치 (2310.8, 36, 960.7) 부근, 촬영용 방향광 2개와 시야각 24도 카메라로 렌더했다. 실제 월드의 시간대별 조명과 후처리, 캐릭터 스폰, 리깅·동작은 미검증이다. 플레이어 교체와 맵 저장은 하지 않았다.

## 겹깃 제작 단계

**25번 겹깃·고름 수정본 · 사용자 미술 검수 대기** · [정면·사선 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/lapel25/index.html) · [전신](../../ArtSource/BlackPlum/Modular/04_review/lapel25/full.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_lapel25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_lapel25.glb) · [제작·검사](../../ArtSource/BlackPlum/Modular/02_blender/lapel25.py)

사용자 제공 원화와 직전 목둘레 수정본을 바탕으로 Blender에서 작업했다. 목 뒤부터 고름까지 이어지는 별도 메시 `Silk lapel 25`에 먹색 겹깃과 아이보리 동정을 재질로 구분하고 두께 0.85mm를 줬다. `outfit`의 `Tailoring 25` 키로 어깨 바깥선을 최대 10mm 높이고 고름 매듭과 매화 장식의 폭을 18% 줄였다. 몸체·피부·얼굴·헤어는 유지했다. 이전 상태 비교에는 아래 목둘레 수정본을 사용한다.

Blender 재개방 시 정지 자세에서 겹깃 자체 교차와 몸·목·얼굴·헤어·의상과의 교차는 0쌍이다. 기존 의상 내부 교차 7,846→7,799쌍, 신규 0쌍. GLB 재반입 시 메시 40개, 삼각형 177,077개, 재질 12개, 폭·깊이·높이 557×395×1,659mm. 겹깃 두 재질 유지, 겹깃 정점 오차 0mm, 의상 정점 오차 0.001mm 미만. 리깅 시 목 회전·팔 들기에서 겹깃과 고름의 밀착을 다시 확인한다. Unity 적용과 동작 검증은 미수행이다.

## 이전 목둘레 수정본

**25번 옷깃 수정본 · 사용자 미술 검수 대기** · [목둘레 전후와 전신](../../ArtSource/BlackPlum/Modular/04_review/collar25/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_collar25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_collar25.glb) · [제작·검사](../../ArtSource/BlackPlum/Modular/02_blender/collar25.py)

기존 착의본에서 몸체·헤어를 유지하고 깃을 최대 19mm 낮췄다. 동정과 겉깃을 안으로 당겨 사선에서 보이던 검은 틈을 좁혔다. `Outfit Fit 25`를 1로 유지하고 의상의 `Collar 25`를 0으로 두면 이전 착의본, 1이면 수정본이다. 목 옆 기준점 (±28, 0, 1382)mm에서 옷까지 거리는 각각 19.83→4.21mm, 23.50→3.83mm다. Blender 재개방 시 의상과 목·얼굴·몸체·노출부·헤어 교차 0쌍, 이전 착의본 대비 의상 내부 교차 추가 0쌍. 기존 내부 교차와 리깅 후 고개 회전·어깨 움직임은 별도 검수 대상이다. GLB 재반입 후 의상 정점 최근접 거리 최대 0.000032mm. Unity 미검증.

## 이전 착의본

**25번 착의본 · 정지 자세 피팅 반영, 사용자 미술 검수 대기** · [전후 및 전신](../../ArtSource/BlackPlum/Modular/04_review/fit25/index.html) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled25.glb) · [제작·검사](../../ArtSource/BlackPlum/Modular/02_blender/fit25.py)

25번 파일에 보관된 기존 의상의 저고리 앞판·겨드랑이·허리·치마 옆선·소매 끝과 고름을 조정하고 앞머리를 옷선에 맞췄다. `outfit`과 `Silk11`의 `Outfit Fit 25`를 함께 0으로 두면 기존 상태, 1이면 피팅 상태다. 착의 시 기존 목·노출부 메시를 표시하며 기준 몸체는 숨겨 보존한다. 기본 모델과 피부 재질은 수정하지 않았다.

Blender 재개방 후 기준 몸체 정점 일치. 정지 자세에서 전체 몸체와 의상 교차는 954→0쌍, 의상과 헤어·목·노출부 교차도 각각 0쌍이다. 원본 정점 위치를 0.01mm 단위로 묶어 접한 면을 제외한 의상 내부 교차는 7,855→7,846쌍이며 이 중 22쌍은 새로 발생했다. 리깅 시 내부 겹침과 팔을 들거나 몸을 비틀 때의 관통을 재검사한다. 화면에 표시한 메시 39개, 삼각형 171,417개, 재질 10개, 폭·깊이·높이 557×395×1,659mm. GLB 재반입 후 의상 정점 최근접 거리 최대 0.000032mm. 리깅과 Unity 적용·플레이 검증은 미수행이다.

## 기본 모델 채택 당시 기록

**2026-12-18 사용자 결정으로 전신 25번 Adult형의 조형과 피부 스킨을 검은 매화의 정식 기본 모델로 채택했다.** 이후 신체 수정·의상 피팅·리깅은 [25번 Blender 원본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend)의 `Contour 25` 값 1과 현재 피부 재질을 기준으로 한다. 22번의 크기를 유지한 형태다.

[채택한 피부 스킨 정면](../../ArtSource/BlackPlum/Modular/04_review/r25/25_skin_front.png) · [22·25 세 각도 비교](../../ArtSource/BlackPlum/Modular/04_review/r25/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy25.glb) · [제작 및 검사](../../ArtSource/BlackPlum/Modular/02_blender/volume25.py)

22번 몸체에 추가한 `Contour 25` 값 0은 22번, 1은 25번이다. 헤어와 모든 정점의 좌우 위치를 유지했다. 상체 앞면 최대 깊이는 두 모델 모두 131.35mm이며 고정 경계 안의 삼각형으로 계산한 체적 차이는 −0.031㎣다. 높이 1,170mm와 1,210mm의 ±2mm 구간에서 앞면 깊이가 각각 112.40→117.25mm, 129.62→127.08mm로 바뀌었다. Blender 재개방 후 정지 자세에서 몸체 자체 교차와 헤어 관통은 0건이다. GLB 재반입 시 메시 37개, 몸체 정점 최근접 거리 최댓값은 0mm다. 의상 피팅·리깅·Unity 검증은 미수행이다.

**24번 비교용 보존** · [세 각도 비교](../../ArtSource/BlackPlum/Modular/04_review/r24/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy24.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy24.glb) · [제작 및 검사](../../ArtSource/BlackPlum/Modular/02_blender/volume24.py)

[Proko의 인체 조형 강의](https://www.proko.com/course-lesson/how-to-draw-breasts-form-and-motion/)에서 대흉근과 겨드랑이로 이어지는 흐름을, [하부 주름 해부 연구](https://pubmed.ncbi.nlm.nih.gov/34998682/)에서 하부 경계의 구조를 참고했다. 23번에서 앞쪽 돌출이 두드러진다는 의견에 따라 22번의 상부 경사와 하부 곡률, 바깥쪽 폭을 각각 조절했다. 수치는 이 모델에서 정한 조형값이다.

22번의 기존 키는 유지하고 몸체 `Contour 24`와 헤어 `Contour Fit 24`를 함께 0으로 두면 22번, 1로 두면 24번이다. 몸체 정점 3,241개를 수정했다. 앞면 최대 깊이는 131.35→133.56mm다. 높이 1,170mm와 1,210mm의 ±2mm 구간에서 가장 앞선 정점 깊이는 각각 112.40→122.64mm, 129.62→128.54mm다. Blender 재개방 후 정지 자세의 몸체 자체 교차와 헤어 관통은 0건이다. GLB 재반입 시 메시 37개, 몸체 정점의 최근접 거리 최댓값은 0mm였다. 의상 피팅·리깅·Unity 검증은 미수행이다.

**23번 비교용 보존** · [22·23 비교](../../ArtSource/BlackPlum/Modular/04_review/r23/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy23.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy23.glb) · [제작 및 검사 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/volume23.py)

21번 기준 앞쪽 최대 19mm, 양옆 각각 최대 6mm 늘렸다. 몸체의 `Bust Volume 23`과 헤어의 `Bust Fit 23`을 함께 1로 설정했다. Blender 재개방 후 정지 자세의 몸체 자체 교차와 헤어 관통은 0건이다. GLB 재반입 시 메시 37개, 몸체 정점의 최근접 거리 최댓값은 0mm였다. 의상 피팅·리깅·Unity 적용은 미수행이다.

**22번 비교용 보존** · [정면·사선 비교](../../ArtSource/BlackPlum/Modular/04_review/r22/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy22.blend) · [정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy22.glb) · [제작 및 검사 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/volume22.py)

21번 Adult형의 몸체에 상대 셰이프 키 `Bust Volume 22`를 추가했다. 0은 기존 형태, 1은 수정본이다. 정점 2,589개를 앞쪽 최대 7mm, 좌우 바깥쪽 각각 최대 2.1mm 이동했다. Blender 재개방 시 목표 위치와 일치했고 정지 자세에서 몸체 자체 교차와 몸체·헤어 교차는 0건이다. GLB 재반입 시 메시 37개, 몸체 정점의 최근접 거리 최댓값은 0mm였다. 비교 화면만 무채색 재질을 썼다. 의상 피팅·리깅·Unity 적용은 미수행이다.

**21번 Adult형은 이전 기준으로 보존한다.** [21번 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy21.blend) · [21번 정적 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy21.glb). 피팅형과 니삭스형은 비교용으로, 20번 착의본은 의상 참조용으로 보존한다.

[월드와 아트 위키](../wiki/world-art.md) · [전신 21 검수 화면](../../ArtSource/BlackPlum/Modular/04_review/r21/index.html)

## 전신 21 · 스킨 연결과 배꼽 조형

[수정 전후와 전신 검수](../../ArtSource/BlackPlum/Modular/04_review/r21/index.html) · [배꼽 비교](../../ArtSource/BlackPlum/Modular/04_review/r21/navel.png) · [전신 비교](../../ArtSource/BlackPlum/Modular/04_review/r21/compare.png) · [피팅형 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting21.blend) · [피팅형 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting21.glb) · [니삭스 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_socks21.glb)

20번의 목둘레, 양팔, 허리, 허벅지 마감선을 제거했다. 내장 ImageGen으로 만든 [피부](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Skin20_Source.png)와 [원단](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Fit20_Source.png)을 한 재질로 연결해 [발목 양말](../../ArtSource/BlackPlum/Modular/02_blender/Textures21/BP21_Ankle.png)과 [니삭스](../../ArtSource/BlackPlum/Modular/02_blender/Textures21/BP21_Knee.png)용 색상 맵을 2,100×4,500으로 구웠다. 기존 마감선 중심과 5단위 안쪽의 RGB 채널별 평균 절대 차이가 부위별 27.14~29.11에서 0.89~0.94로 감소했다. 로퍼 자체에 검은 발목 부분이 포함되어 피팅형에는 짧은 양말을 남겼다.

기존 배꼽의 위치를 유지하고 세 가지 깊이를 정면과 사선으로 비교했다. 피팅형은 정점 126개를 앞뒤로 최대 2.79mm 조절했다. 앞뒤가 같은 UV를 쓰므로 배꼽 안쪽 음영은 앞면 정점색에 넣었다. 당시 채택한 [Adult형 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy21.blend)와 [Adult형 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_anatomy21.glb)에는 가슴과 외음부의 외부 윤곽과 색을 간략하게 더했다. 피팅형과 [20번 착의본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled20.blend)은 해당 조형과 분리했다. Blender에서는 재질 미리보기로 확인한다. 셰이프 키가 형태를 제어하며 `NeckTint`가 음영과 혈색을 보관한다.

Blender 파일 2개를 다시 열고 GLB 3개를 새 씬에 재반입했다. GLB는 각각 메시 37개, 삼각형 161,454개다. 19번과 몸체의 UV와 인덱스가 같고, 나머지 메시 36개의 위치·노멀·UV·인덱스도 같다. 최종 형태와 GLB의 몸체·헤어 정점 위치가 일치했다. 턱·목 접점 58곳에서 최대 간격은 0.001mm 미만, 최대 색 차이는 sRGB 2.51/255 이내다. 몸체 자체 교차와 몸체·헤어 사이 교차는 0건이다. 기존 옷 내부와 헤어 가닥 사이의 교차는 이번 수정 범위에 포함하지 않았다. Chrome에서 수정 전·후·나란히 보기, 접힌 패널과 이미지 로딩을 넓은 화면과 좁은 화면에서 확인했다.

21번에서 채택한 Adult형을 바탕으로 25번에서 상체 조형을 확정했다.

[ImageGen 입력 원문](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/prompts.json) · [재질·조형·내보내기 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/skin21.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r21/audit.json)

## 전신 20 · 피부와 살구색 피팅복

[전신 비교](../../ArtSource/BlackPlum/Modular/04_review/r20/compare.png) · [모델과 검수 화면](../../ArtSource/BlackPlum/Modular/04_review/r20/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting20.blend) · [발목 양말 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting20.glb) · [니삭스 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_socks20.glb) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled20.blend) · [착의 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled20.glb)

내장 ImageGen으로 재질 12의 피부를 참조한 [피부](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Skin20_Source.png)와 [피팅복 원단](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/Fit20_Source.png)을 제작했다. 기존 UV 배치에 맞춰 Blender에서 2,100×4,500 색상 맵 두 장을 구웠다. 턱·목의 58개 접점마다 같은 위치에서 갈라지는 모든 UV의 색 범위를 구해 목 정점색을 보정했다. 노출된 손과 팔꿈치, 무릎에 옅은 혈색을 더했다. 기존 얼굴, 헤어, 겉옷, 로퍼의 텍스처는 유지했다. 피팅복 재질은 `BP20_Fit_Ankle`과 `BP20_Fit_Knee`로 교체할 수 있다.

Blender 저장본 2개와 GLB 3개를 재반입했다. GLB의 정점 위치·노멀·UV·인덱스가 19번과 일치한다. 재반입 후 턱·목의 최대 색 차이는 sRGB 2.84/255 이내였다. **마감선 수정 요청 반영 전 시안**이다. 사용자 미술 검수 통과로 판정하지 않았다. 리깅·Unity 동작 미검증.

[생성 프롬프트](../../ArtSource/BlackPlum/Modular/02_blender/Textures20/prompts.json) · [재질과 내보내기](../../ArtSource/BlackPlum/Modular/02_blender/skin20.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r20/audit.json)

## 전신 19 · 어깨와 흉곽, 소매와 옆머리 조정

[18·19 상체 비교](../../ArtSource/BlackPlum/Modular/04_review/r19/compare.png) · [피팅복과 착의 전신](../../ArtSource/BlackPlum/Modular/04_review/r19/full.png) · [어깨선 겹쳐 보기와 다각도 검수](../../ArtSource/BlackPlum/Modular/04_review/r19/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting19.blend) · [피팅복 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting19.glb) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled19.blend) · [착의 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled19.glb)

18번은 골반에 비해 어깨와 가슴 위쪽이 좁다는 피드백을 받았다. 라온·아린·화린·유라 FBX에서 팔 방향을 18번에 맞추고 어깨 높이를 기준으로 폭을 환산했다. 아린은 골반 폭이 18번과 가까웠다. 이번에는 넓은 골반과 어깨가 균형을 이루는 화린의 어깨 폭과 골반 폭의 비율 1.033을 참고했다. 18번 파일은 그대로 두고 19번을 분리했다.

| 피팅복 정면 단면 | 18번 | 19번 |
|---|---:|---:|
| 각 버전의 위팔 시작점 높이에서 잰 바깥 폭 | 256.8mm | 328.3mm |
| 같은 높이 1,294.2mm에서 잰 바깥 폭 | 256.8mm | 318.8mm |
| 높이 1,170mm에서 팔을 제외한 흉곽 폭 | 193.3mm | 224.0mm |
| 목 중간 폭 | 55.8mm | 55.8mm |
| 허리 폭 | 168.6mm | 168.6mm |
| 골반 최대 폭 | 318.8mm | 318.8mm |
| 위팔 시작점 높이의 바깥 폭 ÷ 골반 최대 폭 | 0.805 | 1.030 |

위팔 시작점을 좌우로 각각 37mm 옮기고 9mm 낮췄다. 쇄골에서 위팔로 이어지는 경사와 겨드랑이를 다듬었다. 팔 전체를 어깨에서 몸 쪽으로 3.25° 돌렸다. 팔꿈치와 손목의 상대 자세를 유지한 회전과 이동 기준으로 양팔 검사 정점 3,176개의 최대 오차는 0.00017mm 미만이다. 저고리와 소매도 맞췄다. 치마와 허리 아래 장식의 검사 정점 33,777개는 같은 좌표다.

얼굴과 헤어 11의 원본 및 재질 12를 보존했다. 19번의 넓은 어깨를 통과하던 가닥은 Blender에서 `Silk11`의 `ShoulderFit19` 셰이프 키로 앞뒤 위치만 조정했다. 값을 0으로 내리면 18번 모양으로 돌아간다. 정면 투영과 높이 1,400mm 이상 정점은 고정했다. 정적 GLB에는 보정한 위치를 반영했다. 두 GLB를 다시 불러온 뒤 피팅복과 머리카락, 겉옷과 머리카락의 면 교차는 각각 0건이다.

피팅복은 메시 37개와 삼각형 161,454개, 착의는 메시 39개와 삼각형 171,417개다. 두 Blender 저장본과 GLB를 다시 열어 형상·텍스처·정점 색과 발바닥 높이를 확인했다. 턱과 목의 경계 오차는 최대 0.001mm 미만이며 몸체 자체, 노출된 팔다리와 겉옷, 목과 깃, 발목과 신발의 교차는 0건이다. Blender에서 겉옷 내부의 비인접 면 교차 7,855쌍과 헤어 가닥 사이의 교차 9,028쌍이 남았다. 새로 생긴 교차는 각각 0쌍이다. **사용자 미술 검수 대기**. 두 모델 모두 정적 메시로 리깅과 Unity 동작은 미검증이다.

[참조 측정 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/measure19.py) · [네 모델 측정값](../../ArtSource/BlackPlum/Modular/04_review/r19/references.json) · [조립과 재반입 검사](../../ArtSource/BlackPlum/Modular/02_blender/assemble19.py) · [헤어 접점 조정](../../ArtSource/BlackPlum/Modular/02_blender/shoulder_hair19.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r19/audit.json)

## 전신 18 · 목과 쇄골 연결, 허리와 골반 윤곽 수정

[17·18 정면과 측면](../../ArtSource/BlackPlum/Modular/04_review/r18/compare.png) · [윤곽 겹쳐 보기와 확대 비교](../../ArtSource/BlackPlum/Modular/04_review/r18/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting18.blend) · [피팅복 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting18.glb) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled18.blend) · [착의 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled18.glb)

17번에서 목이 두껍고 허리와 골반의 구분이 약하다는 피드백을 반영했다. 아린·화린·라온·유라의 원본 FBX에서 어깨와 고관절을 기준으로 단면을 비교했다. 17번의 자세와 승인된 얼굴·헤어를 유지했다. 피팅복에서는 몸체의 목 부분을 위로 연장하고, 착의용 목도 같은 턱·뒷목 경계점 58개에 맞췄다. 목 쪽 정점에 얼굴 경계의 색과 노멀을 반영했다.

| 피팅복 표면에서 잰 길이 | 17번 | 18번 |
|---|---:|---:|
| 지면에서 1,370mm 높이의 목 폭 | 84.0mm | 55.8mm |
| 허리 최소 폭 | 183.0mm | 168.6mm |
| 골반 최대 폭 | 290.5mm | 318.8mm |
| 골반이 가장 넓은 지점의 높이 | 805mm | 855mm |

허리와 골반은 높이 5mm 간격으로 측정했다. 허리에서 골반과 허벅지로 이어지는 선과 옆에서 본 복부·엉덩이 곡선을 다듬고 피팅복의 허리선을 올렸다. 양팔 검사 정점 3,680개와 지면에서 620mm 이하인 기존 정점의 위치 변화는 0mm다. 겉옷은 17번 형상을 유지했다. 착의 GLB에는 옷에 가려진 몸통과 허벅지 윗부분이 없으므로 골반은 피팅복 파일에서 확인한다.

두 Blender 저장본을 다시 열고 GLB도 재반입해 목선·골반·옷깃을 같은 조명에서 렌더링했다. 피팅복은 메시 37개와 삼각형 152,786개, 착의는 메시 39개와 삼각형 171,417개다. 재반입 후 턱과 목의 정점 간격은 최대 0.001mm 미만이다. 몸체 자체 교차, 목과 깃의 교차, 착의용 노출 메시와 겉옷의 교차, 발목과 신발의 교차는 0건이다. 겉옷 자체의 비인접 면 교차는 17번과 같은 7,860쌍이다. **사용자 미술 검수 대기**. 두 모델 모두 정적 메시이며 리깅과 Unity 동작은 미검증이다.

[참조 단면 측정](../../ArtSource/BlackPlum/Modular/02_blender/measure18.py) · [4종 측정값](../../ArtSource/BlackPlum/Modular/04_review/r18/scans.json) · [조립과 재반입 검사](../../ArtSource/BlackPlum/Modular/02_blender/assemble18.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r18/audit.json)

## 전신 17 · 휴머노이드 본 회전과 팔다리 윤곽 수정

[16·17 비교와 관절 표시](../../ArtSource/BlackPlum/Modular/04_review/r17/index.html) · [피팅복 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_fitting17.blend) · [착의 Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled17.blend) · [착의 GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled17.glb) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble17.py) · [네 모델 기준 자세](../../ArtSource/BlackPlum/Modular/04_review/r17/reference.json) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r17/audit.json)

16번에서 정점 높이에 따라 팔다리를 옮긴 변형을 제거했다. 라온·아린·화린·유라의 원본 FBX에서 좌우 어깨·팔꿈치·손목과 고관절·무릎·발목 위치를 측정했다. 아린의 원본 본을 회전해 대칭 자세를 잡고 1.13배로 균일하게 확대했다. 자세 전후 뼈 길이 차이는 확대 후 최대 0.00014mm다. 이 수치는 자세를 만들 때 사용한 본 기준이다. 피팅복의 겨드랑이와 허리, 골반, 무릎과 종아리 표면을 추가로 다듬었다.

피팅복은 몸체를 발목까지 보존한다. 착의용은 같은 몸체에서 옷에 가려지는 부분을 제외했다. 피팅복 몸체의 자체 교차, 착의용 노출 메시와 겉옷의 교차, 발목과 신발 교차는 0건이다. 목과 몸체 65쌍, 목과 깃 64쌍 및 겉옷 자체 교차 7,860쌍은 남아 있다. 두 Blender 저장본을 다시 열고 착의 GLB의 재반입 결과를 확인했다. 착의 GLB는 39개 메시, 168,185삼각형이다. **사용자 미술 검수 대기**. 결과물은 정적 메시이며 리깅과 Unity 동작은 미검증이다.

## 전신 16 · 목과 팔의 자세, 무릎과 발목 연결

[15·16 비교와 전신 4방향](../../ArtSource/BlackPlum/Modular/04_review/r16/index.html) · [피팅복 전신](../../ArtSource/BlackPlum/Modular/04_review/r16/body.png) · [겉옷 전신](../../ArtSource/BlackPlum/Modular/04_review/r16/front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled16.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled16.glb) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble16.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r16/audit.json)

머리와 헤어의 자체 형상을 보존하고 위치를 30mm 낮췄다. 팔을 내리고 팔꿈치와 손가락을 굽혔다. 골반을 옆으로 옮기고 한 발을 내밀었다. 허리와 소매는 자세에 맞췄다. 아린 기본 몸체를 발목까지 사용하고 스타킹은 다리 표면에 채색했다. Tripo 신발은 발목 부근에서 연결했다.

정지 자세에서 몸체 자체 교차와 몸체·겉옷, 발목·신발 교차는 0건이다. 목과 몸체 71쌍, 목과 깃 60쌍의 겹침은 남았다. 겉옷 복제본에서 같은 위치의 정점을 합친 뒤 측정한 겉옷 자체의 비인접 면 교차는 원본 7,865쌍, 수정본 7,885쌍이다. 리깅 전에 치맛단과 소매의 겹침을 재검토해야 한다. Blender 저장본과 GLB 재반입 검사에서 머리 형상, 주요 텍스처 해시와 메시별 삼각형 수를 확인했다. 39개 메시, 175,407삼각형이다. **사용자 미술 검수 대기**. 자세는 정적 메시로 저장했고 리깅과 Unity 동작 검증은 진행하지 않았다.

## 체형 15 · 라온과 아린의 체형 비교 및 기본 몸체 교체

[14·15 비교와 전신 4방향](../../ArtSource/BlackPlum/Modular/04_review/r15/index.html) · [피팅복 전신](../../ArtSource/BlackPlum/Modular/04_review/r15/body.png) · [겉옷 전신](../../ArtSource/BlackPlum/Modular/04_review/r15/front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled15.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled15.glb) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble15.py) · [기준 모델 측정](../../ArtSource/BlackPlum/Modular/04_review/r15/reference.json) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r15/audit.json)

[라온](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Raon.prefab)과 [아린](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Arin.prefab)의 메시 GUID에서 Bokusei의 PlusHead와 MB_Nenmir의 MaruBody_Sotai_Nenmirnew를 확인했다. 양쪽 기준 자세에서 관절 위치를 읽고 어깨 높이 1,300mm로 환산한 단면을 비교했다. 15번은 아린의 기본 몸체에서 팔과 손가락을 회전한 결과를 복사해 상체부터 무릎까지 사용했다. 라온은 비율 비교에만 사용했다. Tripo 스타킹과 신발은 굵기와 방향을 조정했다. 피팅복과 팔·다리의 피부색은 체형 검수용으로 새로 지정했다.

저장본에서 지면 600mm 높이의 양다리 바깥 폭은 14번 296mm에서 15번 249mm로, 1,100mm 높이의 허리 폭은 135mm에서 153mm로 바뀌었다. 아린 환산값은 각각 약 242mm, 172mm다. 승인된 겉옷과 간섭을 피하기 위해 허리는 더 좁게 유지했다.

정지 자세에서 몸통 자체 교차, 겉옷과 몸통, 스타킹과 다리 교차가 각각 0건이다. 목과 다리 절단부를 제외한 몸체의 비다양체 모서리도 0개다. 기존 목과 몸체, 목과 깃의 겹침은 유지했다. Blender 저장본과 GLB 재반입 검사에서 승인 형상과 주요 텍스처, 메시별 삼각형 수를 확인했다. 총 39개 메시, 179,503삼각형이다. **사용자 미술 검수 대기**. 원본 리그는 포함하지 않았다. Unity 적용과 동작 변형은 미검증이다.

## 몸통 14 · 체형과 손목 수정

[13·14 비교 및 전신 검수](../../ArtSource/BlackPlum/Modular/04_review/r14/index.html) · [피팅복 정면](../../ArtSource/BlackPlum/Modular/04_review/r14/fit.png) · [손목 확대](../../ArtSource/BlackPlum/Modular/04_review/r14/wrist_fit.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled14.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled14.glb) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble14.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r14/audit.json)

Tripo 원본에서 다시 시작해 어깨와 위팔의 볼륨을 늘리고 골반 위치를 높여 허리 길이와 허벅지 비율을 조정했다. 손과 팔의 끝을 잘라 양쪽 손목을 연결하고 경계에서 추출한 색을 보간했다. 소매를 숨기고 확대하면 손목에 옅은 색 경계가 보인다. 승인된 헤어 11과 재질 12, 겉옷 형상은 유지했다.

정지 자세에서 몸통의 비인접 면 교차, 몸통과 겉옷, 허벅지와 스타킹 교차가 각각 0건이다. 목 안쪽 중첩은 유지했다. Blender 저장본 좌표와 GLB 재반입 후 메시별 삼각형 수, 승인본의 주요 텍스처 해시를 확인했다. 39개 메시, 201,163삼각형이다.

**사용자 미술 검수 대기**. Tripo 원본에서도 확인된 열린 경계와 세 면이 공유하는 모서리가 남았다. 하단 절단부를 제외한 몸통 검사에서 각각 578개와 34개다. 리깅 전 상체와 손끝의 면 연결을 정리해야 한다. Unity 적용과 관절 변형, 동작 중 관통은 미검증이다.

## 전신 조립 13 · 몸통 결합

[전신 4방향과 접합부 확대](../../ArtSource/BlackPlum/Modular/04_review/r13/index.html) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled13.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_assembled13.glb) · [조립 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/assemble13.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r13/audit.json)

헤어 11과 재질 12가 적용된 승인본에 Tripo 몸통·손·스타킹과 신발을 결합했다. 작업용 몸통의 어깨·겨드랑이·허리·허벅지를 의상에 맞추고 스타킹 안쪽에서 다리를 잘라 중복되는 하퇴와 맨발을 제거했다. 목과 손목은 깃과 소매 안에서 겹치는 별도 메시로 유지했다. 새로 추가한 신체 부위는 Tripo 원본 텍스처를 사용한다.

정지 자세에서 몸통과 겉옷, 양손과 소매, 양쪽 허벅지와 스타킹 사이의 교차는 각각 0건이다. 기존 목과 깃, 목과 몸통, 손목과 팔의 겹침은 남아 있다. Blender 저장본의 메시 좌표와 GLB 재반입 후 메시별 삼각형 수, 얼굴·목·의상·헤어의 텍스처 해시를 확인했다. 총 41개 메시, 201,540삼각형이며 양쪽 신발 밑면은 지면 높이와 일치한다. 전신 13은 **사용자 미술 검수 대기**다. 리깅과 Unity 적용은 진행하지 않았으며 동작 중 관통과 성능은 미검증이다.

## 재질 12 · 얼굴·피부·의상 사용자 미술 검수 통과

[11·12 비교](../../ArtSource/BlackPlum/Modular/04_review/r12/index.html) · [얼굴](../../ArtSource/BlackPlum/Modular/04_review/r12/detail.png) · [깃과 목](../../ArtSource/BlackPlum/Modular/04_review/r12/collar.png) · [의상 전체](../../ArtSource/BlackPlum/Modular/04_review/r12/outfit_front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait12.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait12.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/texture12.py) · [재반입 기록](../../ArtSource/BlackPlum/Modular/04_review/r12/audit.json)

승인된 헤어 11의 흉상에서 재질만 별도 제작했다. 내장 ImageGen으로 [기존 얼굴 정면](../../ArtSource/BlackPlum/Modular/04_review/mouth/front0.png)을 바탕으로 [얼굴 채색](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Face_Source.png)을 생성하고 [피부](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Skin_Source.png)와 [남색 매화 직물](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Silk_Source.png)을 새로 만들었다. 세 원본은 각각 1254×1254다. 얼굴 정면 투영과 피부 혼합, 목 원통형 UV 추가, 기존 깃·고름·치맛단 자수 영역을 유지한 원단 투영 후 [얼굴](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Face12.png)과 [의상](../../ArtSource/BlackPlum/Modular/02_blender/Textures12/Outfit12.png)을 기존 UV에 4096×4096으로 구웠다. 흰 깃의 검은 자국도 보정했다.

사용자가 재질 12의 얼굴·피부·의상 텍스처를 승인했다. 피부 승인 범위는 현재 흉상의 얼굴·귀·목이다. 후속 외형 작업은 헤어 11과 재질 12를 기준으로 한다. Unity 적용·성능·표정 변형은 미검증이다.

정면·사선·측면·뒤와 얼굴·목·의상 확대 비교. Blender 저장본의 표시 메시 36개 정점 좌표 해시 일치. GLB 재반입 시 메시별 삼각형 수와 재질별 내장 이미지·UV, 헤어 정점 색 연결과 첫 정점 색을 확인했다. 헤어 텍스처 해시는 기존 원본과 일치한다. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다.

## 헤어 11 · 사용자 미술 검수 통과

[09·10·11 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r11/index.html) · [측면](../../ArtSource/BlackPlum/Modular/04_review/r11/side.png) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r11/front.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait11.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait11.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair11.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r11/audit.json)

10의 앞머리와 매화핀을 유지하고 뒤통수에서 목으로 이어지는 구간의 가닥을 더 촘촘히 나눠 앞뒤 방향의 급격한 변화를 줄였다. 09처럼 귀 앞에서 턱 아래로 길게 떨어지는 옆머리를 복원했다. 얼굴·카메라를 유지한 채 헤어만 조정했다. 저장본 월드 좌표 기준 09·10·11 헤어 최고점은 각각 1688.54·1708.08·1688.58mm, 높이 1450mm 초과 정점의 최대 폭은 260.39·270.27·259.46mm다.

사용자가 정적 흉상의 헤어 외형을 승인했다. 후속 작업의 헤어 기준본은 11이다. Unity 적용·성능과 긴 가닥의 동작 중 관통은 미검증이다.

정면 확대와 여섯 방향 정적 렌더 확인. 저장본 정점 대조와 GLB 재반입 통과. 36메시, 전체 139,353삼각형, 헤어 70,992삼각형. UV·내장 텍스처·정점 색 연결 및 첫 정점 색 확인. Blender 확장 캐시 경고가 있었으나 저장과 재반입은 성공했다.

## 헤어 10 · 원화의 가르마와 귀 주변

[기준 원화와 09·10 비교](../../ArtSource/BlackPlum/Modular/04_review/r10/index.html) · [정면 확대](../../ArtSource/BlackPlum/Modular/04_review/r10/detail.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait10.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait10.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair10.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r10/audit.json)

첨부 원화에 맞춰 가르마 양쪽의 높이를 다르게 잡고 중앙 앞머리를 화면 왼쪽으로 휘게 했다. 한쪽 겉머리는 바깥으로 뻗고 반대편은 매화핀 뒤로 모이게 했다. 귀 앞 가닥을 짧게 줄여 귀걸이를 드러내고 기존 꽃잎에 홈을 내고 은가지와 봉오리를 추가했다. 08 머릿결과 기존 얼굴·의상 유지. 09 보존.

정면 확대와 여섯 방향 정적 렌더를 확인했다. 사선에서 바깥 잔머리와 볼 사이에 간격이 남는다. 저장본 헤어 정점 대조와 GLB 재반입 검사 통과. 36메시, 전체 129,705삼각형, 헤어 61,344삼각형. UV·내장 텍스처·정점 색 연결과 첫 정점 색 확인. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다. 사용자 미술 검수 대기. Unity 재질·성능·동작 중 관통 미검증.

## 헤어 09 · 측면 윤곽과 눈썹 위 앞머리

[08·09 앞머리와 07~09 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r09/index.html) · [확대](../../ArtSource/BlackPlum/Modular/04_review/r09/detail.png) · [측면](../../ArtSource/BlackPlum/Modular/04_review/r09/side.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait09.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait09.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair09.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r09/audit.json)

07의 측면을 기준으로 08에서 솟은 앞쪽 뿌리를 낮췄다. 눈썹 위 가닥의 길이와 간격을 달리하고 속머리가 이마로 드러나지 않게 조정했다. 08의 ImageGen 머릿결을 유지했다. 07·08 원본 보존. 여섯 방향과 정면 확대에서 비교했으며 가르마의 가는 경계는 남아 있다.

저장본 헤어 정점 대조 및 GLB 재반입 검사 통과. 29메시, 전체 144,085삼각형, 헤어 76,424삼각형으로 08 대비 2,544개 늘었다. UV·내장 텍스처·정점 색 연결과 첫 정점 색을 확인했다. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다. 정적 흉상 사용자 미술 검수 대기. Unity 재질·성능·동작 중 관통 미검증.

## 헤어 08 · 가르마와 앞머리 뿌리

[07과 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r08/index.html) · [텍스처 전](../../ArtSource/BlackPlum/Modular/04_review/r08/plain.png) · [적용 후](../../ArtSource/BlackPlum/Modular/04_review/r08/detail.png) · [ImageGen 원본](../../ArtSource/BlackPlum/Modular/02_blender/Hair08_Fibers.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait08.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait08.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair08.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r08/audit.json)

표시된 세 곳을 확대해 뿌리 구간의 면을 세분화하고 좌우 시작점과 겉가닥을 엇갈리게 배치했다. 앞머리 시작 높이와 매화핀 위치를 조정했다. 같은 형상에서 비교한 결과 ImageGen의 세로 결을 정점 색에 곱했을 때 가는 결이 더 잘 보여 채택했다. UV는 가닥마다 다른 폭과 시작 위치로 겹쳐 쓴다. Blender와 GLB에 텍스처를 내장했다.

여섯 방향과 정면 확대를 확인했다. 저장본 정점 대조와 GLB 재반입 통과. 내보내기에서 흰색으로 채워진 COLOR_0 대신 실제 머리색 채널을 연결하고 재반입 첫 정점 색과 내장 이미지 참조를 검사했다. 29메시, 전체 141,541삼각형, 헤어 73,880삼각형으로 07보다 15,424개 증가했다. Blender 확장 캐시 쓰기 경고가 있었으나 저장과 재반입은 성공했다. 가르마의 얇은 경계는 남는다. 사용자 미술 검수 대기. Unity 재질·성능·동작 관통 미검증.

## 헤어 07 · 정수리에서 뒷머리까지 이어지는 가닥

[06과 여섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r07/index.html) · [매화핀 쪽](../../ArtSource/BlackPlum/Modular/04_review/r07/side.png) · [반대쪽](../../ArtSource/BlackPlum/Modular/04_review/r07/profile.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait07.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait07.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair07.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r07/audit.json)

사용자가 첨부한 06 양쪽 측면에서 정수리의 넓은 가닥 끝이 노출되고 귀 위에서 여러 면이 뭉쳐 보였다. 05 흉상 복제본에서 06 제작 방식을 수정해 가르마부터 뒤로 이어지는 곡면을 따라 가닥을 배치했다. 귀 주변 잔머리와 속머리를 조절하고 매화핀을 바깥으로 옮겼다. 네 차례 시험 렌더 후 900×900 여섯 방향을 확인했다. 측면의 사각 단차와 귀 위의 넓은 면 경계가 보이지 않는다. 뒷머리 아래쪽은 결이 비교적 일정하다.

Blender 저장본 재개봉 시 새 헤어 정점 일치. GLB 재반입 시 29메시, 전체 126,117삼각형, 헤어 58,456삼각형이며 메시별 삼각형 수·헤어 UV와 정점 색 존재·유한 좌표를 확인했다. Blender 확장 캐시 쓰기 경고가 있었으나 저장 및 재반입 검사는 통과했다. 06과 이전 원본은 보존했다. 정적 흉상 사용자 미술 검수 대기. Unity 재질·동작 중 관통·성능 미검증.

## 헤어 06 · Blender 가닥 재제작 시안

[05와 다섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r06/index.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r06/front.png) · [후면](../../ArtSource/BlackPlum/Modular/04_review/r06/back.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait06.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait06.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair06.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r06/audit.json)

사용자가 05의 뭉친 질감을 지적했다. [헤어 원화](../../ArtSource/BlackPlum/Modular/00_reference/hair.png)의 가는 끝과 달리 05에는 둥근 다발이 남았다. [기존 생성](../../ArtSource/BlackPlum/Modular/01_tripo/generation.json)은 이미 4면 입력이었다. 눈썹 사이 틈·가닥 폭·광택을 직접 조절하기 위해 Blender에서 05의 헤어와 옆머리를 숨기고 납작한 양면 가닥을 겹쳤다. Tripo 재생성은 실행하지 않았다. 기존 얼굴과 의상은 유지했다.

저장본 정점 재확인, GLB 재반입 시 메시별 삼각형 수·헤어 정점 색·UV·유한 좌표 확인. 새 헤어 58,768삼각형, 전체 126,429삼각형으로 05보다 21,317개 늘었다. 정면·양쪽 사선·양쪽 측면·뒤에서 흉상 렌더를 확인했다. 뒤쪽 가닥 반복과 정수리 단차가 남아 있다. UV는 가닥별로 겹치며 색은 정점 색에 의존한다. 05의 교차 검사 결과는 승계하지 않는다. Unity 재질·동작 관통·성능 미검증, 사용자 미술 검수 대기.

## 헤어 05 · 앞머리와 보조 옆머리

[04와 다섯 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r05/index.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r05/front.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/r05/angle.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait05.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait05.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/hair05.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r05/audit.json)

04의 얼굴·의상·재질을 유지하고 중앙 앞머리를 내렸다. 눈 위로 지나던 가닥은 바깥으로 옮기고 보조 옆머리 두 개의 뿌리와 굵기를 조정했다. Blender에서 hair와 두 Side lock의 Fringe_05를 0으로 내리고 보조 옆머리의 Soft curve를 끄면 이전 형태를 볼 수 있다. GLB에는 조정 결과를 고정했다.

저장본 재개봉 시 주 헤어의 기본 정점은 04와 동일하다. 최종 형태에서 0.01mm 초과 이동한 정점은 1,571개다. 주 헤어 29,771삼각형에서 새 자체 교차 쌍·얼굴과의 새 교차 쌍·면 뒤집힘은 각각 0건이다. 기존 교차는 남아 있고 보조 옆머리는 이 검사에서 제외했다. GLB 재반입 후 주 헤어 정점의 양방향 최근접 최대 거리는 0.00013mm 미만이다. 다섯 각도에서 정적 렌더 확인. 사선에서 눈꼬리와 가는 가닥이 가깝다. 사용자 미술 검수 대기. Unity와 동작 중 관통은 미검증이다.

## 조립 04 · 원본 보존 흉상

[세 방향 비교](../../ArtSource/BlackPlum/Modular/04_review/r04/index.html) · [정면](../../ArtSource/BlackPlum/Modular/04_review/r04/front.png) · [사선](../../ArtSource/BlackPlum/Modular/04_review/r04/angle.png) · [측면](../../ArtSource/BlackPlum/Modular/04_review/r04/side.png) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait04.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_portrait04.glb) · [제작 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/preserve04.py) · [검사 기록](../../ArtSource/BlackPlum/Modular/04_review/r04/audit.json)

Blender 5.2 독립 실행에서 Tripo 얼굴 r02·hair·outfit을 균일 배율과 회전·이동으로 맞췄다. 헤어를 5도 기울여 앞머리를 내리고 01의 안쪽 머리로 측면 두피 노출을 줄였다. 목·매화핀·귀걸이와 보조 옆머리도 01에서 가져왔다. 보조 옆머리의 뿌리와 끝만 직접 조정했다. 기본 얼굴은 원본이고 입매 01은 비교용으로 Blender에 숨겨 두었다. GLB에는 기본 얼굴만 담았다.

원본 3개 생성 해시 및 저장본 재개봉 시 반입 직후 대비 정점·면 인덱스·UV·내장 이미지 해시 일치. GLB 재반입 후 31메시, 99,352삼각형이며 세 부품의 면 수·UV 존재·좌표 유한성을 확인했다. 정면·사선·측면에서 원본·입매·무채색 렌더를 비교했다. 사선에서 가는 앞머리가 눈에 걸리고 옆머리 뿌리에 각이 남는다. 정적 외형 시안으로 사용자 미술 검수 대기. 전신 조립·리깅·동작 관통 검사·Unity 반입은 미수행이다. ArtSource는 Git 추적 밖이다.

## Tripo 형태 보존 작업 방식 조사

**조사 결과** — [모듈 7종 생성 기록](../../ArtSource/BlackPlum/Modular/01_tripo/generation.json)과 [얼굴 r02 기록](../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.json)에 현재 원본 GLB 8개의 SHA-256이 모두 남아 있다. 원본에서 다시 시작할 수 있다. [입매 전후](../../ArtSource/BlackPlum/Modular/04_review/mouth/index.html)의 두 GLB는 각각 23,634삼각형이다. 같은 면 수만으로 형태 보존을 보증할 수는 없다.

- [조립 02](../../ArtSource/BlackPlum/Modular/02_blender/combined02.py)는 01에서 헤어를 삭제하고 얼굴 정점을 병합한 뒤 최대 연결 덩어리 외의 일부 정점을 높이 기준으로 삭제한다. 몸과 손 등에는 감면을 적용한다. [조립 03](../../ArtSource/BlackPlum/Modular/02_blender/r03/main.py)은 빈 장면에서 시작해 [높이별 단면으로 두상을 생성](../../ArtSource/BlackPlum/Modular/02_blender/r03/head.py)한다. 두 스크립트 모두 백그라운드 실행용이다. MCP 연결 자체의 오류를 뒷받침하는 근거는 확인되지 않았다.
- [02 얼굴](../../ArtSource/BlackPlum/Modular/04_review/combined02/unity_face.png)과 [03 얼굴](../../ArtSource/BlackPlum/Modular/04_review/r03/unity_face.png)은 눈매와 앞머리 윤곽이 다르다. [03 포즈 기록](../../ArtSource/BlackPlum/Modular/04_review/r03/poses.txt)도 존재한다. 촬영 조건과 재질이 달라 외형 변화 중 형상 편집의 기여도는 미확정이다.

**후속 편집 기준** — 02·03은 비교용으로 유지한다. 편집은 대상 부위와 변경 종류를 명시한 복제본에서 한 번에 하나씩 시험한다. 지정 범위 밖의 정점 이동, UV·재질 변경, 실루엣 손실이 확인되면 해당 후보를 제외한다.

**웹 근거** — [Tripo Studio 공식 안내](https://www.tripo3d.ai/blog/tripo-studio-tutorial-english)는 선택 부품만 리토폴로지할 수 있다고 설명한다. [Blender 리메시 설명](https://docs.blender.org/manual/en/5.4/modeling/meshes/retopology.html)은 애니메이션용 면 흐름에 자동 재구성의 한계가 있음을 밝힌다. 눈꺼풀·입술처럼 실제 변형에 실패하는 곳만 별도 메시에서 면 흐름을 설계하고 [Shrinkwrap](https://docs.blender.org/UATEST/manual/en/dev/modeling/modifiers/deform/shrinkwrap.html)의 투영 방향·거리와 정점 그룹을 한정한다. [Data Transfer](https://docs.blender.org/manual/nb/latest/modeling/modifiers/modify/data_transfer.html)는 기존 가중치가 있는 경우 초기값 전사에 사용하고 눈 감기·입 벌리기에서 반대편으로 잘못 옮겨진 가중치를 확인한다.

## 조립 03 · 형태 재구성과 동작 적용 중

[승인 얼굴](../../ArtSource/BlackPlum/00_reference/r003/face.png) · [원화 전신](../../ArtSource/BlackPlum/00_reference/r003/front.png) · [03 정면](../../ArtSource/BlackPlum/Modular/04_review/r03/front.png) · [얼굴](../../ArtSource/BlackPlum/Modular/04_review/r03/face.png) · [손등](../../ArtSource/BlackPlum/Modular/04_review/r03/hand48.png) · [T 자세](../../ArtSource/BlackPlum/Modular/04_review/r03/rest.png) · [제작 원본](../../ArtSource/BlackPlum/Modular/02_blender/r03/main.py)

기존 Tripo 입력과 02 조립본을 보존했다. 03은 원화 비례에 맞춰 얼굴의 눈·입 개구부, 눈썹과 속눈썹, 머리 다발, 저고리와 주름치마, 다리와 손을 다시 구성한다. 손가락 30개 관절을 포함한 51본과 표정 키를 마련했다. 현재 도판은 Blender의 제작 중간 렌더다. UV와 재질, Unity 재입력과 동작, 게임 화면 검증 및 사용자 미술 검수는 남아 있다.

## 조립 02 · Unity 비교 기준

[전신](../../ArtSource/BlackPlum/Modular/04_review/combined02/unity_full.png) · [얼굴](../../ArtSource/BlackPlum/Modular/04_review/combined02/unity_face.png) · [카타나 7동작 기록](../../ArtSource/BlackPlum/Modular/04_review/combined02/poses.txt) · [대기](../../ArtSource/BlackPlum/Modular/04_review/combined02/Katana_Idle.png) · [달리기](../../ArtSource/BlackPlum/Modular/04_review/combined02/Katana_Run.png). Unity 편집기 PreviewRenderUtility에서 프리팹과 실제 모션 클립을 확인했다. 팔꿈치와 손 방향, 어깨와 소매의 접힘을 우선 수정한다. 구르기 프레임은 고정 카메라 범위를 벗어나 전신 판정을 유보했다.

[전후 비교와 4면도](../../ArtSource/BlackPlum/Modular/04_review/combined02/index.html) · [리깅 원본](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined02.blend) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined02.glb) · [FBX](../../ArtSource/BlackPlum/Modular/03_export/BlackPlum02.fbx) · [생성 스크립트](../../ArtSource/BlackPlum/Modular/02_blender/combined02.py)

입매 01의 얼굴을 바탕으로 눈·피부 채색과 앞머리, 옆머리, 뒷머리, 치마 및 자수를 다시 만들었다. 양손과 소매 연결을 조정했다. Blender 기준 삼각형 134,554개, 21본, 22메시, 약 1.685m. FBX와 GLB 모두 다시 열어 22개 메시의 뼈대 연결과 높이를 확인했다. [31개 시험 자세](../../ArtSource/BlackPlum/Modular/04_review/combined02/sweep.json)에서 유한 좌표를 확인했다. 원래 길이가 2mm 미만인 변은 2mm로 나눠 증가율을 계산했다. 가중치 조정 후 최대 변 길이 비율은 안감 2.29→1.34, 저고리 2.23→1.52다. 동작 중 관통과 실제 플레이는 미검증이다.

[Unity 검수 프리팹](../../Assets/05.Models/Player/BlackPlum02/BP02_Review.prefab) · 모델 압축본. 목 메시 이름 충돌을 해결한 뒤 Unity Humanoid Avatar가 유효함을 확인했다. 최신 가중치 FBX와 Unity 사본의 해시가 같으며 프리팹이 CharacterToon 재질 22개를 참조한다. 기존 플레이어와 씬은 교체하지 않았다. 모델 경로와 ArtSource는 Git 추적 밖에 있다.

## 조립 01 · 이전 시안

[전신 4면과 얼굴](../../ArtSource/BlackPlum/Modular/04_review/combined/index.html) · [GLB](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined01.glb) · [Blender](../../ArtSource/BlackPlum/Modular/02_blender/BlackPlum_combined01.blend). 입매 01에 헤어, 의상, 몸체 일부, 좌우 복제한 손과 신발을 배치하고 목, 옆머리, 매화핀, 귀걸이를 추가했다. 라텍스와 검은 제외했다. 두 파일을 다시 열어 메시 오브젝트 36개를 확인했다. 렌더에만 의상과 헤어의 최저 명도를 조정했다. 측면 치맛단과 머리의 검은 얼룩이 남았다. 정적 외형 확인용으로 전신 관통 검사, 리깅 및 Unity 적용은 미수행이다.

## 얼굴 r02 · 입매 01

[입매 전후 비교](../../ArtSource/BlackPlum/Modular/04_review/mouth/index.html) · [Blender 작업본](../../ArtSource/BlackPlum/Modular/02_blender/face_r02_mouth01.blend) · [수정 GLB](../../ArtSource/BlackPlum/Modular/02_blender/face_r02_mouth01.glb). 원본 복사본에서 입 주변 정점과 법선을 조정했다. 눈과 코의 형태 및 원본 텍스처는 유지했다. Blender 재개봉과 GLB 재입력으로 좌표를 검증했고 삼각형 23,634개를 유지했다. 새 면 교차 및 뒤집힘은 검출되지 않았다. 원본의 기존 교차는 남아 있다. 표정 변형과 Unity 검증은 미수행이다.

## 얼굴 단독 재제작 · Tripo r02

기존 Tripo 얼굴은 원화와 인상 차이로 미채택했다. 내장 ImageGen으로 [첨부 원화와 머리카락 제거본 대조](../../ArtSource/BlackPlum/Modular/00_reference/face_r02/compare.html) 및 [승인한 4면도](../../ArtSource/BlackPlum/Modular/00_reference/face_r02/sheet.png)를 제작했다. [생성 지시문](../../ArtSource/BlackPlum/Modular/00_reference/face_r02/sheet_prompt.txt)을 보관했다. 사용자 확인 후 1536×1664 PNG 네 장으로 Smart Mesh P2 얼굴만 1회 생성했다.

[원화·이전 얼굴·새 얼굴 비교](../../ArtSource/BlackPlum/Modular/face_r02.html) · [새 GLB](../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.glb) · [생성 기록](../../ArtSource/BlackPlum/Modular/01_tripo/face_r02.json). GLB 삼각형 23,634개, 메시 1개, UV와 2048×2048 텍스처를 확인했다. 미리보기에서 코의 세로선은 옅어졌으나 두꺼운 윗눈꺼풀과 도드라진 입술은 원화와 차이가 있다. 기존 7종과 ZIP은 그대로 보존했다. 차감액은 미표시이며 Blender 조립 및 Unity 검증은 미수행이다.

## 모듈형 Tripo 초도 생성 · 조립 전

[부품 7종 비교](../../ArtSource/BlackPlum/Modular/review.html) · [생성 기록](../../ArtSource/BlackPlum/Modular/01_tripo/generation.json) · [분리 지시문](../../ArtSource/BlackPlum/Modular/00_reference/submit/prompts.json) · [레이어 지시문](../../ArtSource/BlackPlum/Modular/00_reference/layers/prompts.json) · 전체 압축본

기존 전신 모델을 보존하고 내장 ImageGen으로 머리 없는 몸체와 손목, 피부 없는 니삭스·로퍼, 얼굴과 헤어 4면을 다시 분리했다. 라텍스와 한복 교복은 별도 원화다. 손은 손등 1장, 나머지는 4장씩 총 25개 PNG를 확인하고 Smart Mesh Nexus v2로 각 1회 생성했다. 7회 생성과 7개 GLB 추출 성공, 계정 크레딧 차감액은 미표시다. 각 GLB의 파일 길이·메시 1개·UV·2048×2048 내장 텍스처를 확인했다. 입력 해시와 작업 ID는 생성 기록에 있다.

몸체에는 피팅복이 포함된다. 손과 니삭스·로퍼는 한쪽만 제작했다. 얼굴의 코와 눈가, 가발 내부 공간, 의상 안쪽과 접합부는 실물 점검이 필요하다. Tripo 미리보기만 확인했으며 이 단계에서 Blender 조립과 관통 검사, 리깅, Unity 적용은 하지 않았다. 기존 배치용 Blender 파일은 이번 부품을 포함하지 않는다. 사용자 미술 검수 대기.

## r004 · 독립 두상 검수 대기

[흉상](../../ArtSource/BlackPlum/04_review/hero/face_portrait.png) · [원화와 r002·r004 비교](../../ArtSource/BlackPlum/head.html) · [Blender 파일](../../ArtSource/BlackPlum/02_blender/BlackPlum_head_r004.blend) · [왼쪽](../../ArtSource/BlackPlum/04_review/hero/face_left.png) · [오른쪽](../../ArtSource/BlackPlum/04_review/hero/face_right.png) · [측면](../../ArtSource/BlackPlum/04_review/hero/face_profile.png) · [무채색](../../ArtSource/BlackPlum/04_review/hero/face_front_clay.png)

사용자가 r002의 미술 품질 미달을 지적했다. 앞선 위치 대조만으로 얼굴 인상을 판정할 수 없었다. 원본과 전신 작업 컬렉션을 숨기고 [새 두상과 장식](../../ArtSource/BlackPlum/02_blender/hero_head.py), [독립 헤어](../../ArtSource/BlackPlum/02_blender/hero_hair.py)를 만들었다. 얼굴과 턱을 한 표면에서 조형하고 눈꺼풀, 코와 입술에 굴곡을 넣었다. 선택한 원화로 내장 ImageGen에서 [채색 자료](../../ArtSource/BlackPlum/00_reference/head/albedo.png)를 만들어 UV에 연결했다. [생성 지시문](../../ArtSource/BlackPlum/00_reference/head/prompt.txt)을 보관했다. 추가 Tripo 호출은 없다.

Blender 5.2.2 격리 실행에서 저장본을 다시 열어 [이미지 패킹과 메시](../../ArtSource/BlackPlum/04_review/hero/quality.json)를 검사했다. 각 배열은 오브젝트 수, 평가 후 삼각형 수, 재질 수, 극소 면 또는 세 면 이상 공유 모서리가 검출된 목록, 열린 경계 목록 순이다. 보이는 흉상 136개 오브젝트, 삼각형 244,860개, 재질 12종. 두상과 헤어에서 열린 경계가 검출되지 않았다. 장식 곡선에는 끝단 경계가 있다. r003에서 귀걸이와 동정 위치를 고치고 r004를 촬영했다.

눈동자와 입선은 고정 채색이다. 눈 깜박임·시선 이동·발화 변형은 지원하지 않는다. 사선에서 먼 쪽 눈 폭과 귀 형상, 정수리 실루엣 및 목깃 접합은 추가 검수 대상이다. 옷깃은 흉상 전용이며 기존 몸체에 연결하지 않았다. 전신 통합, 리깅, 게임용 최적화와 Unity 검증은 미수행이다.

## r002 · 미채택

[이전 비교](../../ArtSource/BlackPlum/head_r002.html) · [이전 작업본](../../ArtSource/BlackPlum/02_blender/head_pilot_r002.blend) · [검수 기록](../../ArtSource/BlackPlum/04_review/face_findings.md)

얼굴 인상 검수용 r002에서 앞머리를 올리고 잔머리 11가닥과 별도 얼굴 곡면, 눈·입을 구성했다. r001의 귀 색상 문제를 보정했다. 정면 840px에서 정수리와 턱을 맞춘 원화의 추정 홍채 중심은 (349,443), (490,443)이고 보정본은 약 (350,442), (490,442)이다. 입 중심은 양쪽 모두 약 (420,550)이다. 시각 비교치이며 표정이나 눈꺼풀 변형은 평가하지 않았다.

Blender에서 r002를 다시 열어 초도본과 비교했다. 원본 컬렉션 정점, 작업본 기본 메시의 높이 1.4m 아래 정점, 검수 카메라 위치·회전·배율 및 조명 위치·출력이 동일하다. 작업 메시 30개, 삼각형 527,426개, 재질 10종. 외부 이미지 누락 0개. 전용 qa_check.py가 없어 Blender에서 직접 검사했으며 면적 1e-13㎡ 미만인 면과 세 면 이상이 공유하는 모서리는 없었다. 눈과 입, 잔머리는 열린 경계를 가진 별도 표면이다.

정면 홍채 가림은 개선됐지만 사선 턱 경계와 관자놀이의 거친 가닥, 측면 중복 장식이 남아 이 방식은 중단했다.

## 원화와 초도 모델

[제작 명세](../전달용/Tripo_Blender_MCP_Character_Production_Spec.html) · [브리프와 방향별 파일](../../ArtSource/BlackPlum/00_reference/brief.md) · [월드와 아트](../wiki/world-art.md)

내장 ImageGen 얼굴 수정본과 전신 4면도 제작. 원본에서 정수리 약 13px, 턱 141px, 치마 끝 513px, 양말 상단 530px, 밑창 866px로 육안 대조했다. 왼쪽 매화핀과 노리개 위치가 일치한다. 4개 파일 모두 1024×1792 PNG, 20MiB 미만이다. 손가락 분리와 자수 세부 일치는 모델 검수 시 재확인이 필요하다.

[선택한 얼굴](../../ArtSource/BlackPlum/00_reference/r003/face.png)과 [전신 4면도](../../ArtSource/BlackPlum/00_reference/r003/sheet.png)를 기준으로 전신 4장만 Tripo HD 3.5에 제출했다. 상세 형상·4K 1회 생성과 [GLB](../../ArtSource/BlackPlum/01_tripo/source.glb) 수신에 성공했다. [생성 기록](../../ArtSource/BlackPlum/01_tripo/generation.json)에 해시와 작업 ID를 보존했다. 실제 크레딧은 응답에 없다.

[Blender 초도본](../../ArtSource/BlackPlum/02_blender/BlackPlum_r001.blend) · [반입 수치](../../ArtSource/BlackPlum/02_blender/BlackPlum_r001.json) · [원화와 모델 비교](../../ArtSource/BlackPlum/compare.html). Blender 5.2.2 격리 실행, 임시 신장 1.68m, 삼각형 491,264개, 재질 1개, 4K 컬러맵 1장. ArtSource는 Git 제외 로컬 자료다.

전신 의상과 비례는 초안으로 채택한다. 초도 [정면](../../ArtSource/BlackPlum/04_review/face/face_front.png)과 [무채색](../../ArtSource/BlackPlum/04_review/face/face_front_clay.png)에서 앞머리가 양쪽 눈을 가렸다. [왼쪽](../../ArtSource/BlackPlum/04_review/turnarounds/left.png)에서 매화핀과 노리개가 중복된다.
