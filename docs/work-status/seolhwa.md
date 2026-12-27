# 설화 · 대검

## 현재 상태

2026-12-26 사용자 지정으로 [Seolhwa_Greatsword.prefab](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_Greatsword.prefab)을 설화의 정본으로 확정했다. 이후 작업은 이 프리팹을 기준으로 한다. 허리띠 보정, Humanoid 리깅, 대검 양손 파지와 손가락 자세, 도포 밑단·허리끈 끝·땋은 머리와 리본의 Magica Cloth 2 설정을 포함한다.

- [PlayerModel_Seolhwa.prefab](../../Assets/08.Models/Characters/Runtime/Player/Seolhwa/PlayerModel_Seolhwa.prefab)은 외형 승인본이자 장착본의 부모다.
- [Seolhwa_SwingPreview.prefab](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Greatsword/Seolhwa_SwingPreview.prefab)은 정본을 상속해 일반 공격 1·3과 강공격 1·2를 반복하는 확인용이다.
- 격리 Play에서 위 동작을 확인했다. 127개 표본에서 세 물리 설정이 모두 실행됐다. 실제 출전 연결과 이동·회피 중 관통 여부는 이번 확인 범위에 포함되지 않았다.
- 여화는 출전 등록을 해제했고 ID 19의 성장 및 스킬 트리 데이터는 유지했다.

## 대표 자료

[대검 4면도](../../ArtSource/Seolhwa/00_reference/Seolhwa_Greatsword_4View.png) · [양손 파지](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Grip.png) · [전신과 양손 동시 재생](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Swing.mp4) · [물리 적용 사진](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Cloth.jpg) · [물리 적용 영상](../../ArtSource/Seolhwa/04_greatsword/Seolhwa_Cloth.mp4)

양손 파지 자료는 물리 적용 전 촬영본이다. 의상과 헤어 움직임은 물리 적용 영상을 기준으로 본다.

## 제작 원본과 재생성

- [착장 Blender 원본](../../ArtSource/Seolhwa/03_dressed/Seolhwa_Dressed.blend)과 [Unity 적용 FBX](../../Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa.fbx)를 구분한다. 제작 폴더의 `Seolhwa.fbx`는 [얼굴 음영 재생성](../../ArtSource/Seolhwa/03_dressed/FaceSdf.md) 입력이다.
- 허리띠 보정 전 외형은 `03_dressed/Seolhwa_Approved.fbx`에 보관한다. 저장소 루트에서 `node ArtSource/Seolhwa/03_dressed/fitSash.cjs`를 실행하면 `output/SeolhwaBelt/`에 보정본을 만든다.
- [대검 생성 원본](../../ArtSource/Seolhwa/01_tripo/greatsword.glb)과 [생성 설정](../../ArtSource/Seolhwa/01_tripo/greatsword.json)을 보존한다. 장착본 재제작 시 `04_greatsword/decode.cjs`로 대검을 변환한 뒤 Unity 편집 모드에서 [장착본 제작](../../ArtSource/Seolhwa/04_greatsword/Build.cs.txt), [물리 적용](../../ArtSource/Seolhwa/04_greatsword/Cloth.cs.txt) 순으로 실행한다.

## 확정 시점 SHA-256

- 대검 장착 프리팹 `3B1AD74B65F3E7F74B8BCB00B40DA969D9CFD98871AA49D68B41E69EC9A3423E`
- 외형 프리팹 `90FA94E06A51982225BC3B13731B52BC93F1482E30DD7B080B2DC839599DCF09`
- 허리띠 보정 FBX `FF3EF2A2B0A4A9ABE335404A867A0DF2911883F7F903FEB0448532C3CBEB9456`
- 승인 당시 FBX `84D43022AED6BE62BF67D0776462006563326A59582B12D8F96C4A326AC9D09F`
