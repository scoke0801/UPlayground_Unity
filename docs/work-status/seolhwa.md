# 설화 · 대검

## 현재 상태

2026-12-28 원형 몸체와 교체 의상을 [착장 FBX](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa_Fit.fbx)로 분리했다. 외형 부모와 대검 장착본에 연결했고 본편 출전본이 상속한다. 이전 Worn.asset과 도포·허리끈의 복제 메시는 현재 착장에 쓰지 않는다.

- [Unity 변경 전](../../ArtSource/Seolhwa/05_fit/before0.png) · [변경 후](../../ArtSource/Seolhwa/05_fit/after0.png) · [격리 Play 공격](../../ArtSource/Seolhwa/05_fit/live.png). 편집기 비교는 대기 클립 중간 시점으로 무기 제약과 천 물리를 평가하지 않았다. Play 사진은 별도 대검 확인용 인스턴스에서 찍었다.
- [Blender 정면](../../ArtSource/Seolhwa/05_fit/front.png) · [사선](../../ArtSource/Seolhwa/05_fit/side.png) · [후면](../../ArtSource/Seolhwa/05_fit/back.png) · [장화](../../ArtSource/Seolhwa/05_fit/shoe.png). 원본 피부 34,550정점과 36,306면을 보존하고 승인 얼굴의 목 경계 32점을 맞췄다. 기준 자세에서 피부와 다섯 의상 메시의 면 교차는 0건이다. 최소 정점 간격은 도포 4.3mm, 털깃 9.1mm, 허리띠 10.4mm, 장화 0.3mm다. 밑창 최저점은 기준면 아래 약 3mm다.
- 출전본의 대기·달리기·가드·일반 공격 1·전방 회피 각 7시점에서 오브젝트와 렌더러 착탈 비교 200건을 통과했다. 첫 시점에서만 32조합을 모두 확인했다. 격리 Play에서 도포·허리끈·헤어 물리 실행을 확인했다. 팔을 수평에서 78도 내리면 도포와 몸체가 교차하고 깊게 앉거나 공격할 때 앞섶과 옆선 사이로 안쪽 옷이 일부 보인다. 실제 출전 중 전 프레임 관통과 접지, 외형은 사용자 테스트 대기다.

2026-12-26 사용자 지정으로 [Seolhwa_Greatsword.prefab](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_Greatsword.prefab)을 설화의 정본으로 확정했다. 이후 작업은 이 프리팹을 기준으로 한다. 허리띠 보정, Humanoid 리깅, 대검 양손 파지와 손가락 자세, 도포 밑단·허리끈 끝·땋은 머리와 리본의 Magica Cloth 2 설정을 포함한다.

- [PlayerModel_Seolhwa.prefab](../../Assets/08.Models/Characters/Runtime/Player/Seolhwa/PlayerModel_Seolhwa.prefab)은 외형 승인본이자 장착본의 부모다.
- [Seolhwa_SwingPreview.prefab](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_SwingPreview.prefab)은 정본을 상속해 일반 공격 1·3과 강공격 1·2를 반복하는 확인용이다.
- 격리 Play에서 위 동작을 확인했다. 127개 표본에서 세 물리 설정이 모두 실행됐다. 이 127개 표본은 격리 프리팹 측정값이다.
- 2026-12-27 [웹 무기 전투 이식](weapon-web-port.md)에서 [본편 출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Seolhwa.prefab)을 위 정본의 변형으로 등록했다. 모델 주소는 Player/Model/Seolhwa이고 캐릭터 ID는 22다. 릴리의 성장 설정을 기반으로 독립 데이터를 만들었다.
- RiverBasin4km 격리 새 게임과 기존 저장 사본에서 검증용 해금 뒤 본편 전투 순서로 출전했다. 대검 장비, 약공격·3단 모으기·돌파참 후 2단 이어 모으기·가드·대시·등록 기술 6개와 오의 진입을 확인했다. 자연 합류 경로 및 이동·회피 중 천 관통, 양손 접촉 전 프레임 판정은 남았다.
- 여화는 출전 등록을 해제했고 ID 19의 성장 및 스킬 트리 데이터는 유지했다.

## 대표 자료

[대검 4면도](../../ArtSource/Seolhwa/00_reference/Seolhwa_Greatsword_4View.png) · [양손 파지](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Grip.png) · [전신과 양손 동시 재생](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Swing.mp4) · [물리 적용 사진](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Cloth.jpg) · [물리 적용 영상](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Cloth.mp4)

양손 파지 자료는 물리 적용 전 촬영본이다. 의상과 헤어 움직임은 물리 적용 영상을 기준으로 본다.

## 제작 원본과 재생성

현재 편집본은 [Seolhwa_Fit.blend](../../ArtSource/Seolhwa/05_fit/Seolhwa_Fit.blend)다. 이전 착장과 허리띠 보정 FBX는 입력으로 보존한다. 아래 기존 제작 단계만으로는 원형 몸체가 복원되지 않는다.

1. Blender 5.2 백그라운드에서 `-b --factory-startup --disable-autoexec --python-exit-code 1 -P ArtSource/Seolhwa/05_fit/fit.py -- export`로 재생성한다. 02_blender의 원형 몸체와 03_dressed의 승인 외형, Unity의 기존 Seolhwa.fbx 허리띠를 사용한다.
2. `output/SeolhwaFit/Seolhwa_Fit.fbx`를 제작 폴더의 동명 FBX에 반영한다. 기존 메타와 읽기 허용을 유지한다. Unity 편집 모드에서 [install.csx](../../ArtSource/Seolhwa/05_fit/install.csx)를 실행해 부모와 장착본의 본·메시, 천 물리 선택을 갱신한다. 대검 자체를 다시 조립할 때만 그 뒤에 Build와 Cloth를 순서대로 실행한다.
3. [verify.csx](../../ArtSource/Seolhwa/05_fit/verify.csx)로 저장한 출전본을 검사한다. Blender 검사는 편집본에서 [review.py](../../ArtSource/Seolhwa/05_fit/review.py)를 백그라운드로 실행한다.

- [착장 Blender 원본](../../ArtSource/Seolhwa/03_dressed/Seolhwa_Dressed.blend)과 [Unity 적용 FBX](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa.fbx)를 구분한다. 제작 폴더의 `Seolhwa.fbx`는 [얼굴 음영 재생성](../../ArtSource/Seolhwa/03_dressed/FaceSdf.md) 입력이다.
- 허리띠 보정 전 외형은 `03_dressed/Seolhwa_Approved.fbx`에 보관한다. 저장소 루트에서 `node ArtSource/Seolhwa/03_dressed/fitSash.cjs`를 실행하면 `output/SeolhwaBelt/`에 보정본을 만든다.
- [대검 생성 원본](../../ArtSource/Seolhwa/01_tripo/greatsword.glb)과 [생성 설정](../../ArtSource/Seolhwa/01_tripo/greatsword.json)을 보존한다. 장착본 재제작 시 `04_greatsword/decode.cjs`로 대검을 변환한 뒤 Unity 편집 모드에서 [장착본 제작](../../ArtSource/Seolhwa/04_greatsword/Build.cs.txt), [물리 적용](../../ArtSource/Seolhwa/04_greatsword/Cloth.cs.txt) 순으로 실행한다.

## 확정 시점 SHA-256

- 대검 장착 프리팹 `3B1AD74B65F3E7F74B8BCB00B40DA969D9CFD98871AA49D68B41E69EC9A3423E`
- 외형 프리팹 `90FA94E06A51982225BC3B13731B52BC93F1482E30DD7B080B2DC839599DCF09`
- 허리띠 보정 FBX `FF3EF2A2B0A4A9ABE335404A867A0DF2911883F7F903FEB0448532C3CBEB9456`
- 승인 당시 FBX `84D43022AED6BE62BF67D0776462006563326A59582B12D8F96C4A326AC9D09F`
