# 설화 · 대검

## 현재 상태

2026-12-29 [장화와 도포 수정 전후](../reviews/TripoOutfitTexture.html#fit4) · [원단과 재생성 순서](../../ArtSource/BodyLayers/OutfitFinish/README.md) · **사용자 테스트 대기**

- 장화 앞코의 각진 색 차이와 발등 반점을 줄였다. 양쪽 장화에 출전용 재질 사본을 연결했다. 도포는 겉깃·구름 레이어를 유지하고 설산 위의 검은 삼각형을 주변 바탕색으로 이었다.
- 강 유역 격리 플레이에서 해금 후 교대·이동하고 대기 중 장화 2개와 도포의 새 텍스처, 천 물리 5개를 확인했다. 밑창 위 가는 흰 선은 남는다. 무게 프로필이 없어 표준 배율을 사용한다는 경고 1건은 의상 수정 범위에서 제외했다.

2026-12-29 **맨손 대기 10명 사용자 승인** · [최종 전신 영상](../../ArtSource/IdleStudy/WeightShift/Player_Shoulders.mp4) · [편집 원본과 재생성 도구](../../ArtSource/IdleStudy/WeightShift/) · [초기 C안 정면 기록](../../ArtSource/IdleStudy/WeightShift/Players.jpg)

- 설화·리리·묵화·봄·청운·단홍·은설·금희·월영·야월의 9.6초 맨손 대기에 인물별 체중 이동을 적용했다. 쇄골과 위팔을 내리고 의상 폭에 맞춰 양손의 경로를 조정했다. 단홍은 6.5초에 화면 오른쪽 위팔이 수직선과 이루는 각도가 24.5도에서 12.8도로 줄었다.
- Unity 편집 모드에서 10명 모두 루프 양 끝이 일치했다. 발목과 발끝의 축별 최대 이동은 모델 좌표 기준 0.191mm였다. 인물당 48시점에서 손과 검사한 몸판·허리·치마가 교차하지 않았다. 팔에 묶인 소매와 실시간 천 물리는 제외했다. 설화의 대검 공격 후 맨손 복귀는 초기 C안에서 플레이로 확인했고, 최종 어깨 수정 후에는 재검사하지 않았다.
- 출전 클립 GUID와 무기별 모션 연결을 유지했다. 프로젝트 루트에서 `python ArtSource/IdleStudy/WeightShift/rebuild.py`를 실행하면 압축한 서식과 인물별 곡선으로 `output/IdleApply/staged/`에 클립을 생성한다. 정리 시 10개 모두 출전 파일과 바이트 단위로 일치했다.

2026-12-29 [양쪽 눈머리 20차·21차 비교](../../ArtSource/Seolhwa/06_face/Review/InnerCorners.jpg) · [Unity 출전본 비교](../../ArtSource/Seolhwa/06_face/Review/CornerUnity.jpg) · **사용자 테스트 대기**.

- 양쪽 눈머리에서 콧등 쪽으로 뻗던 사선을 줄였다. 주변 306개 정점의 굴곡과 눈두덩 음영이 끝나는 위치를 조정했다. 20차의 개안 윤곽, 아이라인, 눈썹과 홍채는 유지했다. 정면 눈 감기 8단계에서 안구 노출 면적은 20차와 같았다.
- Unity에서 Snow_Face.asset과 Seolhwa_Lid.png만 갱신했다. 출전 프리팹의 양눈·좌우 감기, 자동 감기, 대상 주시 후 복원과 대검 모션 35시점을 확인했다. 이후 강 유역 격리 플레이에서 청운으로 시작해 설화를 해금하고 교대했다. 실제 출전본에서 얼굴 17,342정점, 눈꺼풀과 피부 텍스처, 자동 깜빡임(0~100%)을 확인했다.
- [21차 인게임 사진](../../ArtSource/Seolhwa/06_face/Review/InGame21.jpg) · [물리 기록](../../ArtSource/Seolhwa/06_face/Review/Play21.tsv). 대기·이동·일반 공격·모으기·가드·대시를 포함한 약 40초간 233개 표본에서 Magica Cloth 2 다섯 구성이 모두 활성 상태로 동작했다. 머리·리본과 도포·허리끈은 기존 스킨 본과 MeshCloth, 소매는 보조 본 6개와 BoneCloth, 상체는 BoneSpring을 유지했다. 플레이 오류 0건. 설화의 무게 프로필이 없어 표준 배율을 사용한다는 경고 1건은 별도 확인 대상이다.
- 중간 편집본·시험 렌더·중복 보고서와 캐시 3,934개(4.22GB)를 정리한 뒤, 원화 회전표와 비교 HTML, 이전 검수 영상과 임시 데이터 149개(325.9MB)를 추가로 정리했다. 원화, 편집본, 승인본, 대표 사진과 재생성 스크립트를 보존했다.

2026-12-29 [눈머리와 눈꼬리 아래 19차·20차](../../ArtSource/Seolhwa/06_face/Review/Corners.jpg)

- 양쪽 눈머리와 화면 오른쪽 눈꼬리 아래에 표시한 피부 정점 310개를 최대 0.93mm 이내로 다듬었다. 19차의 눈 윤곽, 속눈썹과 전체 UV를 유지했다. Unity에서 Snow_Face.asset만 갱신했다. 정면과 사선, 양눈·단독 감기 8단계, 주시와 복원, 대검 모션 35시점을 편집기에서 확인했다. 실게임은 다시 실행하지 않았다.

2026-12-29 [제공 원화와 Unity 15차·21차](../../ArtSource/Seolhwa/06_face/Review/UnityArt.jpg) · [원화에 겹친 눈선](../../ArtSource/Seolhwa/06_face/Review/EyeContour.jpg) · [헤어 유무 확대](../../ArtSource/Seolhwa/06_face/Review/ArtEyes.jpg) · [개안과 감기](../../ArtSource/Seolhwa/06_face/Review/UnityEyes.jpg) · **사용자 테스트 대기**.

- 19차에서는 최초 정면 원화를 따라 윗눈선의 곡률과 아래 눈선이 꺾이는 위치를 바꾸고 홍채의 폭, 동공과 윗부분의 음영을 조정했다. 눈꼬리 상승각은 15차 8.5°에서 11.7°로 바뀌었다. 원화는 약 11.3°다. 기본 감기 가중치는 0이다. 원화보다 눈의 세로 폭이 조금 좁다.
- Unity는 Snow_Face.asset, Seolhwa_Lid.png, Seolhwa_Ice.png만 변경했다. 헤어, 눈썹, 피부, 방향별 SDF, 안구 회전축과 프리팹은 유지했다. 외형 부모, 대검 정본과 출전본을 다시 열어 메시 상속, 8단계 감기와 좌우 단독 감기, 자동 감기, 주시와 복원을 확인했다. 대검 모션 5종의 35시점에서 표시 범위 이탈은 없었다. 19차는 편집기에서 검수했고 월드 사진은 5차와 11차 기록이다.

2026-12-29 기존 맨손 대기 · [오른손이 보이는 측면](../../ArtSource/Seolhwa/08_idle/Seolhwa_Idle_Side.jpg) · [정면](../../ArtSource/Seolhwa/08_idle/Seolhwa_Idle_Front.jpg) · [대기 재생성](../../ArtSource/Seolhwa/08_idle/RegenerateIdle.csx) · **사용자 테스트 대기**.

- 설화 출전 프리팹의 맨손 대기만 전용 클립으로 교체했다. 공용 대기의 호흡과 체중 이동을 유지하고 위팔, 아래팔, 손목 각도를 조정했다. 양손 무기를 놓고 대기로 돌아올 때는 마지막으로 검을 쥔 위치에서 손목을 몸 둘레로 풀어 준다.
- 격리 플레이에서 의상 물리를 켜고 공격 전과 전투 해제 후에 대기를 한 주기씩 검사했다. 총 216프레임에서 양손이 도포, 소매, 허리끈과 교차하지 않았다. 전투 해제 시작부터 검사한 130프레임 중 첫 프레임에만 왼손과 소매가 일부 겹쳤다. 관련 EditMode 테스트 18개를 통과했다.

2026-12-29 윗속눈썹 15차 기록 · [원본·15차·19차](../../ArtSource/Seolhwa/06_face/Review/Lashes.jpg) · [Unity 15차·19차](../../ArtSource/Seolhwa/06_face/Review/LashUnity.jpg)

- 15차에서는 설화 원본의 윗속눈썹을 양쪽 아홉 다발씩 새 눈꺼풀에 맞추고 눈꼬리를 두 갈래로 다듬었다. 11차의 눈매, 아래 속눈썹, 눈썹, 안구와 채색은 유지했다. Unity는 Snow_Face.asset만 갱신했다.
- 출전 프리팹을 Unity 편집기에서 다시 불러와 같은 조명으로 비교했다. 양눈·한쪽 감기 8단계, 자동 감기·주시와 복원, 5개 모션의 35시점을 확인했다. 15차로 게임 플레이는 다시 실행하지 않았다.

2026-12-29 도포와 소매 · [직물 전후](../../ArtSource/Seolhwa/07_sleeves/Silk_Comparison.jpg) · [플레이 후면 전후](../../ArtSource/Seolhwa/07_sleeves/Back_Play.jpg) · [소매 재생성과 검사](../../ArtSource/Seolhwa/07_sleeves/README.md) · **사용자 테스트 대기**.

- 출전용 설화의 양 소매에 보조 본 6개와 MagicaCloth 2의 BoneCloth를 연결했다. 직물은 프로젝트의 구름무늬 비단을 사용했다. 도포 밑단, 허리끈, 헤어, 상체 물리를 유지했다. 격리 플레이에서 200프레임 동안 5개 물리가 유효했다.
- 몸체를 유지하면서 소매 뒷부분을 재단했다. 대검 공용 모션 6종과 기본 자세를 합친 31개 표본에서 보정 부위와 몸체의 교차 쌍이 늘어난 자세는 없었다. 실제 맨손 대기를 뒤에서 보면 왼쪽 소매 안쪽에 팔이 일부 드러난다.

2026-12-29 [피부와 눈의 색](../../ArtSource/Seolhwa/06_face/Review/Tones.jpg) · [원본과 눈썹·속눈썹 확대](../../ArtSource/Seolhwa/06_face/Review/Tripo.jpg) · [눈 감기](../../ArtSource/Seolhwa/06_face/Review/Blink.jpg) · [편집본과 재현 방법](../../ArtSource/Seolhwa/06_face/README.md) · **사용자 테스트 대기**.

- 11차에서 설화 Tripo 원본의 개안 윤곽과 피부·눈 색에 맞췄다. 원본의 눈썹과 한쪽당 다섯 다발의 아래 속눈썹을 새 눈꺼풀에 맞춰 배치했다. 동일 조명의 Unity 사진에서 원본과의 채널당 평균 절대 차이는 8차 대비 피부 8곳에서 2.79 → 1.20, 눈 5곳에서 26.90 → 2.64로 줄었다. 측면 홍채 폭은 원본보다 좁고 코끝 그림자는 더 또렷하다.
- 재조정한 얼굴과 양눈을 Unity에 적용하고 외형 부모, 대검 정본과 출전 프리팹을 다시 열어 검사했다. 의상 작업에서 연결한 SleeveFit_Snow_robe와 천 구성 5개를 유지했다. 11차 [월드 얼굴](../../ArtSource/Seolhwa/06_face/Review/EyeWorld.jpg)은 격리 플레이에서 해금 치트로 설화에 교대한 뒤 촬영했다. 대기 중 자동 감기와 복귀, [이동·일반 공격·모으기·가드·대시](../../ArtSource/Seolhwa/06_face/Review/PlayMotion.txt)를 확인했다. [교대와 대검 사진](../../ArtSource/Seolhwa/06_face/Review/Game.jpg)과 [실제 월드 원거리 보정](../../ArtSource/Seolhwa/06_face/Review/Distance.jpg)은 첫 개선본의 기록이다.

- 05_fit 복제본에서 안와·눈꺼풀·속눈썹과 양쪽 독립 안구, 눈썹, 코·입술·턱·귀를 다듬었다. 턱밑에 열려 있던 면을 복원했다. 피부와 영역 맵, 16방향 RestXY 얼굴 거리장, 원거리 조명 보정을 설화 전용 재질에 연결했다. 기존 03_dressed의 고정 가림 제작 기록은 이전 버전 자료다.
- 외형 부모의 새 얼굴과 눈이 대검 정본과 출전 프리팹에 상속된다. 출전본의 dialogueFace를 연결하고 자동 감기와 주시 복귀, 양눈·한쪽 감기 8단계와 상하좌우 시선을 검사했다. 머리 회전 5자세의 목 경계 32점 최대 차이는 0.00038mm 미만이었다. 대기·달리기·가드·일반 공격·전방 회피 클립 35시점에서 표시 범위 이탈이 없었다.
- 첫 개선본으로 격리 RiverBasin4km에서 해금 치트로 설화에 교대했다. 이동, 일반 공격, 모으기, 가드, 대시와 자동 감기를 확인했다. 당시 도포·허리끈·헤어 등 천 구성 4개가 유효했다. 패드에 Dodge 단독 바인딩이 없고 NPC 상호작용으로 대화가 열리지 않았다. 실제 대화 주시·회피·시간대별 월드 조명과 전 자세의 의상 관통은 미확인이다.
- 원화보다 눈이 가늘고 홍채를 맞춘 측면에서 코와 턱이 덜 나온다. 최초 원화·승인 착장·원형 몸체와 헤어, 작업 전 사본을 보존했다.

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Seolhwa.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 출전본 도포를 별도 메시로 연결하고 천 초기화 참조를 맞췄다. [팔 내림](../../ArtSource/BodyLayers/CombatFit/arm.csv)에서 첫 교차가 70° → 75°로 늦어졌다. 78°에서는 몸체 자체도 겹친다. 공격에서 안쪽 옷이 보이는 자세가 남고 도포 자체 교차는 늘었다.

2026-12-28 원형 몸체와 교체 의상을 [착장 FBX](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa_Fit.fbx)로 분리했다. 외형 부모와 대검 장착본에 연결했고 본편 출전본이 상속한다. 이전 Worn.asset과 도포·허리끈의 복제 메시는 현재 착장에 쓰지 않는다.

- [Unity 변경 전](../../ArtSource/Seolhwa/05_fit/before0.png) · [변경 후](../../ArtSource/Seolhwa/05_fit/after0.png) · [격리 Play 공격](../../ArtSource/Seolhwa/05_fit/live.png). 편집기 비교는 대기 클립 중간 시점으로 무기 제약과 천 물리를 평가하지 않았다. Play 사진은 별도 대검 확인용 인스턴스에서 찍었다.
- [Blender 정면](../../ArtSource/Seolhwa/05_fit/front.png) · [사선](../../ArtSource/Seolhwa/05_fit/side.png) · [후면](../../ArtSource/Seolhwa/05_fit/back.png) · [장화](../../ArtSource/Seolhwa/05_fit/shoe.png). 원본 피부 34,550정점과 36,306면을 보존하고 승인 얼굴의 목 경계 32점을 맞췄다. 기준 자세에서 피부와 다섯 의상 메시의 면 교차는 0건이다. 최소 정점 간격은 도포 4.3mm, 털깃 9.1mm, 허리띠 10.4mm, 장화 0.3mm다. 밑창 최저점은 기준면 아래 약 3mm다.
- 출전본의 대기·달리기·가드·일반 공격 1·전방 회피 각 7시점에서 오브젝트와 렌더러 착탈 비교 200건을 통과했다. 첫 시점에서만 32조합을 모두 확인했다. 격리 Play에서 도포·허리끈·헤어 물리 실행을 확인했다. 팔을 수평에서 78도 내리면 도포와 몸체가 교차하고 깊게 앉거나 공격할 때 앞섶과 옆선 사이로 안쪽 옷이 일부 보인다. 실제 출전 중 전 프레임 관통과 접지, 외형은 사용자 테스트 대기다.

2026-12-26 사용자 지정으로 [Seolhwa_Greatsword.prefab](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_Greatsword.prefab)을 설화의 정본으로 확정했다. 이후 작업은 이 프리팹을 기준으로 한다. 허리띠 보정, Humanoid 리깅, 대검 양손 파지와 손가락 자세, 도포 밑단·허리끈 끝·땋은 머리와 리본의 Magica Cloth 2 설정을 포함한다.

- [PlayerModel_Seolhwa.prefab](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Seolhwa.prefab)은 출전 정본이다. 대검 검수본은 독립 프리팹이며 스윙 검수본이 이를 상속한다.
- [Seolhwa_SwingPreview.prefab](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_SwingPreview.prefab)은 정본을 상속해 일반 공격 1·3과 강공격 1·2를 반복하는 확인용이다.
- 격리 Play에서 위 동작을 확인했다. 127개 표본에서 세 물리 설정이 모두 실행됐다. 이 127개 표본은 격리 프리팹 측정값이다.
- 2026-12-27 [웹 무기 전투 이식](weapon-web-port.md)에서 [본편 출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Seolhwa.prefab)을 위 정본의 변형으로 등록했다. 모델 주소는 Player/Model/Seolhwa이고 캐릭터 ID는 22다. 릴리의 성장 설정을 기반으로 독립 데이터를 만들었다.
- RiverBasin4km 격리 새 게임과 기존 저장 사본에서 검증용 해금 뒤 본편 전투 순서로 출전했다. 대검 장비, 약공격·3단 모으기·돌파참 후 2단 이어 모으기·가드·대시·등록 기술 6개와 오의 진입을 확인했다. 자연 합류 경로 및 이동·회피 중 천 관통, 양손 접촉 전 프레임 판정은 남았다.
- 여화는 출전 등록을 해제했고 ID 19의 성장 및 스킬 트리 데이터는 유지했다.

## 대표 자료

[대검 4면도](../../ArtSource/Seolhwa/00_reference/Seolhwa_Greatsword_4View.png) · [양손 파지](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Grip.png) · [물리 적용 사진](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Cloth.jpg) · [물리 적용 영상](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Cloth.mp4)

양손 파지 자료는 물리 적용 전 촬영본이다. 의상과 헤어 움직임은 물리 적용 영상을 기준으로 본다.

## 제작 원본과 재생성

현재 편집본은 [Seolhwa_Fit.blend](../../ArtSource/Seolhwa/05_fit/Seolhwa_Fit.blend)다. 이전 착장과 허리띠 보정 FBX는 입력으로 보존한다. 아래 기존 제작 단계만으로는 원형 몸체가 복원되지 않는다.

1. Blender 5.2 백그라운드에서 `-b --factory-startup --disable-autoexec --python-exit-code 1 -P ArtSource/Seolhwa/05_fit/fit.py -- export`로 재생성한다. 02_blender의 원형 몸체와 03_dressed의 승인 외형, Unity의 기존 Seolhwa.fbx 허리띠를 사용한다.
2. `output/SeolhwaFit/Seolhwa_Fit.fbx`를 제작 폴더의 동명 FBX에 반영한다. 기존 메타와 읽기 허용을 유지한다. Unity 편집 모드에서 [install.csx](../../ArtSource/Seolhwa/05_fit/install.csx)를 실행해 부모와 장착본의 본·메시, 천 물리 선택을 갱신한다. 대검 자체를 다시 조립할 때만 그 뒤에 Build와 Cloth를 순서대로 실행한다.
3. [verify.csx](../../ArtSource/Seolhwa/05_fit/verify.csx)로 저장한 출전본을 검사한다. Blender 검사는 편집본에서 [review.py](../../ArtSource/Seolhwa/05_fit/review.py)를 백그라운드로 실행한다.

- [착장 Blender 원본](../../ArtSource/Seolhwa/03_dressed/Seolhwa_Dressed.blend)과 [Unity 적용 FBX](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa.fbx)를 구분한다. 제작 폴더의 `Seolhwa.fbx`는 [얼굴 음영 재생성](../../ArtSource/Seolhwa/03_dressed/FaceSdf.md) 입력이다.
- 초기 착장용 추출 데이터는 정리했다. 원본 GLB에서 다시 시작할 때는 `03_dressed/decode.py`로 `output/snow-review`에 JPEG와 NPZ를 먼저 추출한다.
- 허리띠 보정 전 외형은 `03_dressed/Seolhwa_Approved.fbx`에 보관한다. 저장소 루트에서 `node ArtSource/Seolhwa/03_dressed/fitSash.cjs`를 실행하면 `output/SeolhwaBelt/`에 보정본을 만든다.
- [대검 생성 원본](../../ArtSource/Seolhwa/01_tripo/greatsword.glb)과 [생성 설정](../../ArtSource/Seolhwa/01_tripo/greatsword.json)을 보존한다. 장착본 재제작 시 `04_greatsword/decode.cjs`로 대검을 변환한 뒤 Unity 편집 모드에서 [장착본 제작](../../ArtSource/Seolhwa/04_greatsword/Build.cs.txt), [물리 적용](../../ArtSource/Seolhwa/04_greatsword/Cloth.cs.txt) 순으로 실행한다.

## 확정 시점 SHA-256

- 대검 장착 프리팹 `3B1AD74B65F3E7F74B8BCB00B40DA969D9CFD98871AA49D68B41E69EC9A3423E`
- 외형 프리팹 `90FA94E06A51982225BC3B13731B52BC93F1482E30DD7B080B2DC839599DCF09`
- 허리띠 보정 FBX `FF3EF2A2B0A4A9ABE335404A867A0DF2911883F7F903FEB0448532C3CBEB9456`
- 승인 당시 FBX `84D43022AED6BE62BF67D0776462006563326A59582B12D8F96C4A326AC9D09F`
