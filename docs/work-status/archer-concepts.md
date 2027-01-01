# 은설(Eunseol) · 은백발·적안 궁수

[동료 등록과 출전 검증](party-seven.md) · ID 21 · [출전 정본](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab)

## 현재 상태

**2026-12-31 은설 출전 의상 자수·앞섶 사용자 승인**　[승인본 소매와 옷깃](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/AfterDetail.png)

출전 주소 `Player/Model/Eunseol`은 [플레이어 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab)을 가리킨다. 현재 이 프리팹은 [OutfitFit 의상](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Refine/Eunseol_OutfitFit_outfit.asset)과 [NeckFit 얼굴](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Refine/Eunseol_NeckFit_face.asset)을 직접 참조한다. 아래의 Drape·Orbit08 기록은 당시 제작 단계다. 이번에는 소매 둘레 UV와 접선만 다시 만들고 소매·치마·깃·상의의 lilToon 재질 4개에 색상 맵 4장, 노멀 맵 4장, 광택 맵 3장을 연결했다. 이전 재질과 메시 사본은 [Source](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Source/)에 있다. 프리팹, 신체, 장비, 본과 가중치는 그대로다.

- [의상 원화](../../ArtSource/ArcherConcepts/Modular/00_reference/outfit.png)에서 학 두 자세와 물결을 투명한 [자수 도안](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Embroidery.png)으로 분리해 새로 그렸다. 재생성은 저장소 루트에서 `dotnet run --project ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Silk.csproj --configuration Release --artifacts-path output/EunseolSilk/dotnet`을 실행한 뒤 Unity 편집 모드에서 [임포트](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Import.csx) → [적용](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Apply.csx) → [검사](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Verify.csx) → [촬영](../../ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Capture.csx) 순으로 진행한다. OutfitRepair 재조립 뒤에도 적용과 검사를 다시 한다. 모델과 제작 자료는 로컬 Git 제외 경로다.
- 앞섶의 둥근 흰 부분과 깃 안의 짙은 사선을 없앴다. 흰색은 겹깃에만 남기고 몸판과 깃에는 기존 구름무늬의 간격을 복원했다. 필드 사선 근접에서는 허리띠 바로 위에 깃 끝이 일부 가려진다. 승인 후 비교 페이지와 촬영본 10장을 정리하고 복구용 사본 5개는 기존 경로에서 NTFS로 압축했다.
- 저장본에서 `node ArtSource/ArcherConcepts/Modular/02_blender/Embroidery/Compare.cjs --renderers`로 메시 필터와 렌더러 34개를 대조하고 14,680정점 중 소매 4,508정점의 UV와 접선 외에 변경이 없음을 확인했다. 전체 프리팹 비교는 별도 활 장비 작업의 NockPin과 BowEquipmentPose 변경으로 불일치한다. 예전 OutfitRepair 검사도 Face18 재질 교체를 허용하지 않는다. 편집기에서 대기·달리기·활 공격·회피·방어 각 세 시점의 착탈 전후 피부 정점이 일치했다.
- 강 유역 격리 Play에서 해금 후 교대하고 이동·활 입력 후 대기 복귀를 확인했다. 카메라 가림 EditMode 9/10 통과. 의상은 숨김·복원이 됐지만 별도 화살촉 `arrowhead`는 숨김에 실패했다. 무게 프로필 누락으로 표준 배율을 썼다는 경고가 한 번 있었다. 기본 거리에서는 작은 자수의 세부가 흐려진다.

**2026-12-29 은설 얼굴·눈·입술 Orbit08 사용자 승인 · 출전 프리팹 반영 완료**　[입술 전후](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit08/Lips.png) · [Unity 촬영](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit08/Unity.png) · [얼굴 편집 정본](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit08/Eunseol_Lip.blend) · [검수와 재생성](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit08/review.json)

후속 얼굴·눈 작업은 `Orbit08/Eunseol_Lip.blend`의 사본에서 시작한다. 은설의 출전 주소 `Player/Model/Eunseol`은 [출전 정본](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab)를 가리킨다. 정본은 [Orbit08 얼굴 메시](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Model/Eunseol_Portrait_face.asset)를 사용한다.

Orbit07 승인본을 복제해 입꼬리와 아랫입술 밑에 생기던 회색 얼룩을 줄였다. 좌우 조명에서 얼룩이 사라졌으며 입술 무조명·와이어 촬영본은 전후 픽셀이 일치했다. 입 주변 노멀과 이에 맞물린 접선·UV2의 z값만 갱신했다. 재임포트 후 실제 Variant의 좌우 조명과 머리 회전, 대기·활 자세를 편집기에서 확인했다. 아래에서 확대하면 기존 입꼬리 틈이 보인다. 발음과 필드 플레이는 검증하지 않았다. 승인 후 360° 비교 HTML을 정리했다. 이전 승인본 Orbit07은 입술 보정 재생성에 필요하다.

**2026-12-29 은설 눈썹·위아래 속눈썹 사용자 승인 · Unity 반영 완료**　[이전 승인본](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit07/Eunseol_Lashes.blend) · [Tripo 원본과 수정 전후](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit07/Tripo.png) · [Unity 근접](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit07/Unity.png) · [착장 비교](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit07/Portrait.png) · [검수와 재생성](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit07/review.json)

Orbit06 승인본의 사본에 [은설 Tripo 얼굴](../../ArtSource/ArcherConcepts/Modular/01_tripo/face.glb)의 양쪽 눈썹과 속눈썹을 옮겼다. 눈썹의 도톰한 앞부분과 가는 꼬리를 살리고 은회색으로 조정했다. 한쪽 눈마다 윗가닥 8개와 짧게 복제한 5개, 아랫가닥 8개를 눈꺼풀에 맞췄다. 눈매와 홍채는 유지했다. Unity 착장 비교에는 HD 헤어가 적용돼 있다.

Unity는 [얼굴 메시](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Model/Eunseol_Portrait_face.asset)만 교체했다. 얼굴은 16,026정점이며 본 133개와 홍채를 유지했다. 플레이용 Variant를 다시 불러와 리그와 양안 연결, 네 방향 시선, 머리 회전, 대기와 활 자세를 편집기에서 확인했다. 측면에서는 아래 가닥이 얇아진다. 기존 얼굴에 눈 감기 키가 없으며 이번 검수에 필드 Play는 포함하지 않았다.

승인 후 360° 비교 HTML과 이전 얼굴 조명·안구 분리 시험 촬영 10장을 정리했다. 총 11개, 63,159,345바이트다. [원화 회전표](../../ArtSource/ArcherConcepts/00_reference/EunseolTurnaround/index.html)와 대표 비교 사진은 보존했다. 이전 얼굴 Orbit06은 속눈썹 이식과 HD 헤어 제작의 입력으로 유지한다.

**2026-12-29 은설 HD 헤어 리깅·MagicaCloth 2 연결 · 사용자 테스트 대기**　[편집본](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Rig/Eunseol_HairRig.blend) · [실제 필드 본의 전후면 재생](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Rig/HairMotion.mp4) · [검수 기록](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Rig/README.md)

후속 헤어 리깅은 HairHD/Rig에서 시작한다. 기존 긴 머리 4개 체인의 본 16개를 다발에 맞추고 UpperChest에 연결했다. 잔머리 6개 체인은 Head를 따른다. 양 소매에 헤어 전용 충돌체 4개를 추가했다. 삼각형과 UV는 유지했다. 격리 필드의 354프레임에서 두 팀 모두 유효했다. 같은 본 기록에 최종 가중치를 적용해 16개 시점을 검사했다. 몸통과 매듭에는 교차가 없었고 8개 시점에서 옷과 일부 겹쳤다.

**2026-12-28 은설 HD 헤어 연결 · 사용자 테스트 대기**　[헤어 편집본](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Eunseol_HairHD.blend) · [근접 전후](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Compare.png) · [길이와 뒷면](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Length.png) · [필드](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/Field.png) · [제작·검수 기록](../../ArtSource/ArcherConcepts/Modular/02_blender/HairHD/README.md)

얼굴 정본의 사본에서 [Tripo HD 원본](../../ArtSource/ArcherConcepts/Modular/01_tripo/hair03_hd.glb)을 리토폴로지하고 뒷머리 중심과 잔머리를 보강했다. Unity 모델 원본의 헤어 두 메시와 주 재질, 렌더링 경계를 교체했다. 플레이용 Variant는 이 변경을 상속한다. 두 메시 합계는 55,710 → 43,076삼각형이다. 2K BC7 주 텍스처의 에디터 메모리는 약 5.3MiB 늘었다. 얼굴·안구, 몸체·의상, 본과 물리 설정은 그대로다.

RiverBasin4km 격리 세션에서 은설을 해금하고 교대해 이동·활 공격 입력 후 대기 복귀와 헤어 물리 활성 상태를 확인했다. 물리 없는 13개 자세에서 몸통과 매듭 교차는 없었다. 일부 동작의 소매 쪽 겹침과 실제 흔들림은 사용자 확인이 남았다.

**2026-12-28 은설 얼굴·홍채 승인 이력**　[이전 편집본](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit06/Eunseol_Ruby.blend) · [Unity 모델 원본](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab) · [원화와 Unity 적용 전후](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit06/Iris.webp) · [정본 해시와 검수 기록](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit06/review.json)

Orbit06에서 홍채까지 승인받았다. [은설 원화](../../ArtSource/ArcherConcepts/00_reference/EunseolTurnaround/Source.png)에 맞춘 눈 크기와 측면 깊이, 귀 앞과 볼, 하관 조형을 포함한다. [홍채 맵](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Model/Eunseol_Ruby.png)은 두 눈이 공유한다. [눈 재질](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Model/Eunseol_Portrait_Eye.mat)에서 `_IRIS_MAP`을 켜고 각막 반사는 [셰이더](../../Assets/06.Shaders/CharacterPorcelain.hlsl)에서 처리한다. Blender에 내장한 [얼굴과 목 텍스처](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit04/Textures/)의 원본 경로는 유지한다. Unity의 피부·의상·헤어 재질과 별도 승인된 몸체·리그 정본은 그대로다.

Unity에서는 `Head/EyeSpace` 아래 두 안구가 회전한다. 안쪽 눈꺼풀 경계를 최대 0.75mm 연장해 시선을 옮길 때도 안구가 볼을 뚫지 않도록 했다. 양안 각각 좌우 ±5도와 상하 ±3도의 77개 조합에서 안와 안쪽에만 접촉했다. 당시 얼굴 14,593정점, 각 눈 1,219정점과 133개 본 연결을 재임포트 후 확인했다. 플레이용 Variant의 화살에 남은 끊어진 참조 두 개도 정리했다.

에디터에서 네 방향 수동 시선, 머리 회전, 대기와 활 자세를 확인했다. 최종 재검사 중 새 오류와 경고는 없었다. 자동 시선과 눈 감기 키는 연결되어 있지 않다. 이번 얼굴의 필드 플레이와 발음은 미검증이다. 기존 구강 내부의 교차와 목 접합선은 남아 있다.

### 얼굴 정본에서 Unity용 메시 재생성

[Orbit08 재생성 절차](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit08/review.json)에서 현재 얼굴을 내보내고 검증한다. 눈썹·속눈썹 승인본은 [Orbit07 재생성 절차](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit07/review.json)를 따른다. 아래는 [Orbit06 제작 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/Orbit06/Source/)로 홍채 작업을 재현하는 절차다. 저장소 루트에서 실행하며 작업 폴더는 `output/eunseol-iris/`다.

1. Blender 백그라운드에서 정본을 열어 `export.py`에 작업 폴더를 넘긴다. 내장 홍채와 연결된 원본이 일치해야 한다. 홍채 원본을 교체할 때만 `iris.py`에 새 이미지와 새 편집본 경로를 넘겨 사본을 만든다.
2. NumPy와 SciPy 환경에서 `eye_socket.py`에 같은 폴더를 넘기고 Blender 백그라운드에서 `check.py`로 새 교차와 시선 범위를 검사한다.
3. Unity 편집 모드에서 홍채를 새로 가져올 때는 `import.cs.txt`를 사용한다. `apply.cs.txt`의 `previewOnly=true`로 대상을 확인한 뒤 저장할 때만 `false`로 바꾼다. `verify.cs.txt`로 재임포트 후 대조하고 [촬영 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/Refine/shoot.cs.txt)로 실제 Variant를 확인한다.

### 의상 검수

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Eunseol.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 상의와 나머지 7부품의 연동을 유지했다. 기준 자세에서 바지 교차는 443 → 0쌍, 상의 안쪽은 1,023 → 706쌍이다.

**2026-12-28 의상 · 사용자 테스트 대기**　[변경 전](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/before.png) · [몸체 전환만 해제](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/neutral.png) · [저장 후](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/saved.png) · [필드 정면](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/Play0.png) · [사선](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/Play42.png) · [뒤](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/Play180.png)

은설의 런타임 원본 프리팹에 Aster 몸체 네 부분을 계속 표시하고 의상 여덟 부분에 새 메시를 연결했다. [재생성과 검증](../../ArtSource/ArcherConcepts/Modular/02_blender/Drape/README.md)을 따른다. 의상 검수 당시 격리 플레이에서 출전과 천 물리 활성을 확인했다.

### 이전 얼굴 조형 기록

[Refine 편집본](../../ArtSource/ArcherConcepts/Modular/02_blender/Refine/Eunseol_Refined.blend)은 첫 Orbit 생성기가 해시로 확인하는 입력이다. 당시 눈꺼풀과 속눈썹, 사선의 안구 노출과 앞머리를 조정하고 얼굴의 방향별 그림자와 턱 아래 가림을 적용했다. 이전 검수용 HTML과 촬영본은 정리했다. [당시 제작 폴더](../../ArtSource/ArcherConcepts/Modular/02_blender/Refine/)의 조형·적용 스크립트는 과거 메시와 재질 구성을 사용한다.

## 이전 초상 검수 및 활 동작 기록

**2026-12-27 사용자 검수 통과** · 당시 얼굴 조형·셰이딩과 설아 기준 Humanoid 활 모션 11종을 승인했다. `Eunseol_Portrait.blend`와 아래 영상은 당시의 검수 기록이다. 얼굴 승인본과 Unity 적용본은 문서 상단에서 확인한다.

[원화와 수정 전후 비교](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/index.html) · [정면](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/Front.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/Angle.png) · [필드 근접](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/FieldAngle.png) · [게임 시점](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/Game.png)

[은백발·적안 원화](../../ArtSource/ArcherConcepts/00_reference/r001/colors/silver.png)에 맞춰 눈꺼풀과 눈꼬리, 안구, 볼에서 턱까지의 곡선, 콧날, 목선과 앞머리를 다듬었다. [플레이용 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab)에 `Eunseol_Portrait_*` 메시 6개와 재질 6개를 연결했다. [셰이더](../../Assets/06.Shaders/CharacterPorcelain.shader)는 [부위별 채색](../../Assets/06.Shaders/CharacterPorcelain.hlsl)에서 홍채와 입술의 반사광, 코와 턱의 그림자, 은발의 결을 처리한다. 원래 FBX와 플레이용 Variant, 본 133개와 프리팹 내부 식별자 413개를 유지했다. 착의 상태에서 그리는 삼각형은 145,424개에서 154,922개로 늘었다. 이 중 턱 윤곽 2,336개는 피부 정점을 함께 쓴다. [프리팹 변경분](../../ArtSource/ArcherConcepts/Modular/02_blender/Portrait/Eunseol_Portrait.patch)은 Git 추적 밖인 모델에서 이번에 바뀐 참조와 위치, 경계만 담는다. 수정 전 프리팹과 같은 바이트로 복원되는지 메모리에서 검산했다.

[Blender 편집본](../../ArtSource/ArcherConcepts/Modular/02_blender/Portrait/Eunseol_Portrait.blend)을 다시 열어 머리 회전과 형상을 검사했다. Unity 재임포트 후 제작 좌표와의 최대 차이는 0.00037mm였다. 스킨 가중치, 양쪽 눈 연결과 얼굴 텍스처 `T1`의 밉 레벨 1개를 확인했고 셰이더 메시지는 0건이었다.

- 비교 창의 768×768 구도에서 붉게 보이는 홍채 영역의 중심이 원화에서 얼마나 떨어져 있는지 쟀다. 화면 왼쪽과 오른쪽 순서로 정면은 26.7·22.7px에서 3.5·0.4px로, 사선은 27.0·26.9px에서 5.8·3.8px로 줄었다. 사선은 두 모델 모두 카메라를 30도 돌려 8.6도 기울이고 눈을 수동으로 4도 돌렸다. 자동 시선과 눈 깜박임은 추가하지 않았다.
- 사선에서 입과 턱 끝의 위치, 은발의 가닥과 반사광에는 원화와 차이가 남는다. 공용 몸체, 눈 분리, 의상과 활 외형은 이전에 사용자 검수를 통과했다.

### 설아 기준 Humanoid 활 동작

[세 화면 동시 재생](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/HumanoidBow.mp4) · [일반 5타의 손과 턱](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/Release.png) · [기술 5의 화살과 시위](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/Gap.png) · [필드 일반 1타](../../ArtSource/ArcherConcepts/Modular/04_review/Portrait/Attack.png)

- 설아와 은설의 플레이용 프리팹이 공유하는 `SeolA_PlayerMotions`에서 대기, 일반 1~5타, 기술 1·3·4·5와 궁극기 11개를 찾았다. Unity 프리뷰에서 실제 Humanoid 아바타 두 개에 같은 클립을 재생하고 장착 보정을 적용했다. 4·5타는 같은 클립에 서로 다른 발사 시각을 쓴다. 영상은 30fps, 706프레임이다. 종료점 11곳과 발사 15회의 1ms 전·당시·1ms 후를 포함해 각 아바타를 762개 시점에서 검사했다. 필드 물리와 이펙트는 제외했다.
- 같은 뼈 자세에서 수정 전후 피부를 검사했다. 시위와 얼굴이 교차하던 1타의 한 프레임은 해소했다. 두 얼굴 모두 화살이 얼굴을 통과하는 장전 장면은 7프레임, 오른손이 턱 아래를 파고드는 장면은 일반 5타의 1프레임이다. 손과 시위가 옆머리와 겹치는 자세도 있다. 비교 화면에서 해당 장면으로 바로 이동할 수 있다.
- 은설의 발사 1ms 전 시위 중심과 오른손 기준점의 최대 간격은 0.00103mm였다. 오른손 기준점에서 손 표면까지는 약 3.18mm였다. 실제 화살은 장착 배율을 적용하면 길이가 546.05mm이고 장착 기준은 670.2mm여서 꼬리가 시위보다 124.15mm 앞에 있었다. 궁극기는 화살촉이 받침까지 52.43mm 모자랐다. 임시 사본에서 장착 기준만 546.05mm로 바꾸면 꼬리가 맞지만 일반 3타와 궁극기에서 각각 62.64mm, 176.58mm 모자라고 기술 5의 마지막 발사에도 손과 턱이 교차했다. 실제 장착 설정, 모션과 이벤트는 변경하지 않았다.
- `RiverBasin4km` 격리 플레이에서 은설을 해금하고 패드로 교체·이동·카메라 회전·일반 1타를 확인했다. 실제 1타는 `Bow_Attack_A_1_All_Fast`였고 0.667초에 화살 꼬리 간격이 124.03mm였다. 필드 근접 사진은 같은 조명과 자세에서 별도 카메라로 촬영했다. 마지막 입장부터 종료까지 오류 0건, 비활성 VideoPlayer와 은설 무게 프로필 누락에 따른 기본 배율 경고 각 1건이었다. 실시간 명중 판정과 다른 기술의 필드 연속 재생은 확인하지 않았다.
- 영상 완성 뒤 별도 재촬영 중 D3D11 장치 오류 `0x887a0005`가 발생해 편집기가 종료됐다. 해당 프레임은 영상에 포함되지 않는다. 재시작 후 추가 렌더 없이 저장된 메시·재질과 셰이더를 확인했다. 원래 설정의 측정 파일 24개와 임시 길이 실험 파일 13개가 각각 재측정 결과와 일치했다. 기존 촬영본으로 다시 인코딩한 영상도 동일했다.

승인 후 촬영 프레임과 시험본, 중복 사본 1,873개(92,728,319바이트)를 추가 정리했다. 최종 비교 화면과 영상, 편집 원본, 재생성 스크립트는 보존했다. [Unity용 FBX](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Model/SilverArcher.fbx)는 같은 파일의 중복 내보내기 사본만 제거했다. 전달 ZIP에는 현재 폴더에 없는 리그 제작 스크립트와 당시 프리팹이 있어 보존했다.

### 제작과 재검사

1. [제작 폴더](../../ArtSource/ArcherConcepts/Modular/02_blender/Portrait)의 `measure.cs.txt`를 Unity MCP에서 실행한다. 기존 몸체와 의상을 `Finish`에서 다시 만들 때는 그 작업을 먼저 마친다. Unity와 Blender는 각각 사용 직전에 AgentBridge 사용권을 받고, 작업이 끝나면 반환한다.
2. 저장소 루트에서 NumPy와 SciPy로 `fringe.py`, `face.py`를 차례로 실행한다. 측정값과 생성 메시의 임시 경로는 `output/EunseolFace/`다.
3. `shoot.cs.txt`의 `// 추가 적용` 위치에 `fit.cs.txt`를 넣어 미리 본다. `apply.cs.txt`에도 같은 내용을 넣고 `previewOnly=true`로 대상을 검사한 뒤 `false`로 저장한다. `verify.cs.txt`로 재임포트 후 검사하고, 적용 코드를 넣지 않은 `shoot.cs.txt`로 저장본을 촬영한다. `field.cs.txt`는 격리 플레이에서 은설이 출전한 동안에만 실행한다.
4. [Blender 편집본](../../ArtSource/ArcherConcepts/Modular/02_blender/Portrait/Eunseol_Portrait.blend)은 백그라운드에서 `SilverArcher_Humanoid_r02.blend`를 열고 `author.py`로 별도 생성한다. 편집본을 다시 열어 `verify_blend.py`로 형상과 머리 회전을 확인한다. Blender의 정점색은 편집용이며 최종 채색은 Unity에서 본다.
5. `humanoid.cs.txt`를 Unity MCP로 실행하고 저장소 루트에서 `bow_eval.py`로 프레임과 교차를 비교한다. 장착 길이만 따로 검사할 때는 먼저 기본값으로 측정한 뒤 `lengthTrial=true`로 사본을 측정하고 `bow_eval.py --length-trial`을 실행한다.
6. `bow-film.cs.txt`는 동작 번호 `idx=0~10`마다 화면 번호 `panel=0~2`로 나누어 촬영한다. `panel=3`과 `4`는 각각 5타와 기술 5의 근접 사진이다. 촬영 후 Node로 `bow_encode.cjs`를 실행하면 FFmpeg로 `output/EunseolFace/BowTest/HumanoidBow.mp4`를 만든다. 재생과 프레임 수를 확인하고 비교 폴더에 반영한다. 얼굴 비교 사진을 교체하면 Pillow·NumPy·SciPy로 `portrait_check.py`를 실행하고 `index.html`의 `irisPoints`도 갱신한다.

## 이전 제작 기록

아래 검수 내용은 각 작업 당시의 모델과 시험 조건을 기준으로 한다.

### 기존 의상·무기와 눈 분리 작업

은설의 기본 활과 플레이어 장착용 활은 `Eunseol_CraneBow` 메시와 재질을 쓴다. [장착](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/BowEquipped.png) · [금학 문양](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/BowDetail.png) · [활 단독](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Bow.png) · [시위 당김](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/BowDraw.png). 프리뷰에서 `StringCenter`를 33cm 옮겨 가중치별 이동을 확인했다. 발사 동작의 최신 검수 결과는 위의 설아 기준 Humanoid 활 동작에 기록했다. 손가락별 접촉은 따로 측정하지 않았다. 재생성 시 `Finish`의 `bowmeasure.cs.txt`, `bow.py`, `bowbuild.cs.txt`, `bowequip.cs.txt`, `bowcheck.cs.txt` 순으로 실행한다.

양쪽 겨드랑이를 덮는 몸판과 겹깃을 만들고 팔 보호대, 허리띠, 안자락, 발등과 밑창을 교체했다. 새 금장과 홍색 보석은 `Eunseol_Guard`, `Eunseol_Sash`, `Eunseol_Vamp`에서 가져온다. [상체](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Blouse.png) · [왼쪽](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/ArmL.png) · [오른쪽](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/ArmR.png) · [보호대](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/GuardR.png) · [허리](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Sash.png) · [발등](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Shoes.png). `uppercheck.cs.txt`와 `tailcheck.cs.txt`로 촬영한다. [팔 올림](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Raised.png)은 왼팔을 39도 올린 의상만 베이크했다.

바지 무릎의 열린 경계를 메우고 본 가중치를 통일했다. 장화는 정강이를 한 곡면으로 다시 만들어 양발에 `Eunseol_GoldBoot`를 적용했다. [금장 확대](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Gold.png) · [사선](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/GoldAngle.png) · [하의 정면](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Legs.png) · [하의 사선](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/LegsAngle.png) · [무릎 굽힘](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/LegsFlex.png). 굽힘 사진은 에디터에서 왼쪽 무릎을 50도 돌리고 바지와 장화만 베이크했다. 재촬영은 `goldcheck.cs.txt`와 `legs.cs.txt`를 쓴다.

플레이용 은설의 겉옷은 `Eunseol_Sleeves`를 바탕으로 만든 `Eunseol_Fit_outfit`이다. 옷깃과 매듭을 다시 만들고 치마에 학과 물결을 이어 배치했다. 양쪽 장화의 금장과 면 방향을 정리했다. [정면](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Full.png) · [사선](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Quarter.png) · [후면](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Rear.png) · [매듭](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Clasp.png) · [옷깃](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Collar.png) · [옷단](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Hem.png) · [장화](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Boots.png)

얼굴에서 눈을 분리해 머리 아래 `LeftEye`와 `RightEye`로 연결했다. 에디터에서 양안 표시와 회전을 바꿔 확인한 뒤 [정면](../../ArtSource/ArcherConcepts/Modular/02_blender/Finish/Eyes.png)을 남겼다. 자동 시선과 눈 깜박임은 연결하지 않았다. 실제 전투 중 옷과 장식 변형은 사용자 테스트 대기.

재생성은 저장소 루트에서 `Finish/measure.cs.txt`를 Unity MCP로 실행한 뒤 `finish.py`(NumPy, SciPy), Unity의 `build.cs.txt`, `verify.cs.txt`, `full.cs.txt`, `toggle.cs.txt` 순으로 진행한다.

### 이전 소매와 몸체 작업

양쪽 어깨에서 보호대까지 소맷부리를 한 곡면으로 이어 만든 `Eunseol_Sleeves`와 왼쪽 보호대의 면 방향을 바로잡은 `Eunseol_BracerL`을 프리팹에 연결했었다. 보호대의 강한 흰 반사를 줄였다. [팔 펼침](../../ArtSource/ArcherConcepts/Modular/02_blender/Sleeves/Front.png) · [팔 내림](../../ArtSource/ArcherConcepts/Modular/02_blender/Sleeves/Lower.png) · [사선](../../ArtSource/ArcherConcepts/Modular/02_blender/Sleeves/Angle.png) · [후면](../../ArtSource/ArcherConcepts/Modular/02_blender/Sleeves/Back.png). [팔꿈치 굽힘](../../ArtSource/ArcherConcepts/Modular/02_blender/Sleeves/Flex.png)은 에디터에서 수동으로 만든 자세다. 원본 FBX는 유지했다.

겉옷 `Silver5_0`에 기존 학·물결 원본 `T5`와 구름 비단 `Eunseol_CloudSilk`를 함께 사용한다. [수정 전](../../ArtSource/ArcherConcepts/Modular/02_blender/Silk/Front.png) · [옷단](../../ArtSource/ArcherConcepts/Modular/02_blender/Silk/Hem.png)

의상을 해제하면 은설의 133본에 맞춘 AsterMotion 파생 메시 4개와 전용 재질 `Eunseol_Aster`를 표시한다. 얼굴은 기존 것을 유지한다. [얼굴과 목](../../ArtSource/ArcherConcepts/Modular/02_blender/AsterFit/Tone.png) · [소매 교체 전 착의](../../ArtSource/ArcherConcepts/Modular/02_blender/AsterFit/Worn.png) · [정면](../../ArtSource/ArcherConcepts/Modular/02_blender/AsterFit/Front.png) · [사선](../../ArtSource/ArcherConcepts/Modular/02_blender/AsterFit/Angle.png) · [후면](../../ArtSource/ArcherConcepts/Modular/02_blender/AsterFit/Back.png). Unity 프리뷰에서 착의 전환을 확인했다. 실제 전투 중 변형은 사용자 테스트 대기.

**6단계 활 모션 정본은 사용자가 지정한 Humanoid r02다.** Blender 리그와 Unity `Revision02` 프리팹을 함께 기준으로 삼는다. 기존 캐릭터와 별도로 등록했다.

[관절·파지·발사축·실제 TPS 검수](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/index.html) · [전달 ZIP](../../ArtSource/ArcherConcepts/Modular/SilverArcher_Humanoid_r02.zip) · [작업 리그](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Humanoid_r02.blend) · [FBX·Avatar](../../Assets/08.Models/Characters/Runtime/Player/Eunseol/Model/SilverArcher.fbx) · [독립 검수 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Eunseol.prefab)

후속 리깅·물리·활 작업은 아래 SHA-256과 대조한 뒤 Humanoid r02의 사본에서 시작한다. Blender 정지 외형 비교에는 별도 정본인 `SilverArcher_Retopo_r02.blend`를 사용한다. 기존 생성기는 정본 경로에 저장하므로 재실행 전에 출력 경로를 분리한다.

| 6단계 정본 파일 | SHA-256 |
|---|---|
| `SilverArcher_Humanoid_r02.blend` | `c2048e625adde3ce65447a1dbddd4d31d3bf94fecc2e0b089dc9fe191b386002` |
| `Revision02/SilverArcher.fbx` | `385177aa2da9cfe6f5e5403a8a7ed275121313fc0ad5047ba35adce1ad6dd6af` |
| `Revision02/SilverArcher.fbx.meta` (Avatar 임포트 설정) | `8ee252a834b3bbf33d0a456affc7b89f99a1448d5916a85910eca87c9deeb3b7` |
| `Revision02/Eunseol.prefab` | `f8ecf2e00231154234553664d010fbdd729f4fa29a11daadb5671b056ed2955e` |
| `BowEquipmentPose.cs` | `647d00625cdfbaeb61502311abab7c1a74cd526a7d18cf166b43b94de1ddbbad` |
| `SilverArcher_Humanoid_r02.zip` | `ea20c0b897de4a377d0a1326c96c205f2fd2f3d86c9f412c01a9dea7f4f5d2d3` |

정본 지정 시 전달 ZIP의 95개 파일 모두 작업 폴더의 같은 경로와 해시가 일치했다. 재질과 텍스처는 `Assets/08.Models/Characters/Production/Player/Eunseol/`에서 공유한다. 다음 검증은 공격 3의 실제 목표점과 투사체 명중 대조다.

- 이전 flex 시험은 양 무릎과 팔꿈치 회전 부호 오류로 무효다. 새 검사는 손목과 무릎이 앞쪽으로 오는지 좌표를 확인한다. 정상 굽힘에서 드러난 허벅지 관통을 앞섶 웨이트로 줄이고 같은 자세를 재촬영했다. 손가락 축, 손잡이 굵기, 소매, 시위 중앙과 화살 받침을 수정했다.
- [BowEquipmentPose](../../Assets/02.Scripts/GameActor/Component/Player/BowEquipmentPose.cs)는 공용 MotionTimelineResolver의 발사 시각에 맞춰 파지, 시위·화살 이동과 표시, 중단 복귀를 처리한다. 전방 발사에는 공용 TwoBoneIk를 사용한다. [보정 전후 영상](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/aim.mp4)에서 공격 1의 0.70초 전방축 차이 22.58° → 0.13°. [26개 항목 1,351표본 재검사](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/recheck.txt)에서 [발사 전환 11회](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/report.json)의 직전 기준점 오차 0.01mm 미만. 같은 자세의 재장착 오차 17.21mm → 0.001mm 미만. 공격 3은 TargetPosition으로 전방과 47.07° 차이가 있어 실제 목표점 대조는 남았다.
- [격리 세션 TPS](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/tps.mp4)는 RiverBasin4km에서 아린 옆에 독립 모델을 띄워 공용 클립·Foot IK를 재생하고 MotionSet 시간을 장비에 직접 전달했다. 초기화 후 120/120 표본에서 물리 4그룹 유효. 14fps 수준이므로 고속 떨림·관통 최종 인수는 보류한다. 실제 플레이어 장비 교체·화살통에 손을 뻗는 동작·목표 추적·투사체 발사와 명중·KCC 접지는 미검증이다.
- 52개 표준 매핑, 유효 Avatar, humanScale 1.010812. 90,012삼각형, Unity 90,708정점, SMR 23개, 서브메시 28개. 기존 17재질 모두 lilToon 그림자 활성 확인. [성능 기록](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid02/perf.csv)에서 렌더러 표시 시 장면 드로우콜 약 108회 증가. CPU BakeMesh 30회 평균 1.13ms이며 실제 GPU 스키닝·물리 단독 비용은 미확정이다. 원거리 LOD·장비 재질 통합 검토 대상이다.

## 이전 Humanoid r01 기록

**Humanoid r01은 이전 비교본이다.** 굽힘 시험의 회전 방향 오류로 관절 검수에는 r02 자료를 사용한다. [사진과 영상 검수](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/index.html) · 리그(정리됨) · [FBX와 내장 Avatar](../../Assets/08.Models/Characters/Production/Player/Eunseol/SilverArcher.fbx) · [독립 프리팹](../../Assets/08.Models/Characters/Production/Player/Eunseol/SilverArcher_Review.prefab). ArtSource와 모델은 로컬 보존 대상이다. 플레이어 정의·소비 프리팹은 교체하지 않았다.

- r02 해시를 작업 전후 대조했다. 리그 제작은 같은 폴더의 Humanoid_source.blend 사본에서 수행했다. 어깨·무릎 국소 분할, 소매 연결에 따른 겨드랑이 늘어짐 보정, 오른손 대칭 기반 왼손 교체, 1m 단위 T 자세, 좌우 손가락 30본과 발끝을 포함한다. 기본 웨이트는 위치·연결 기반 계산 후 부위별 보정했다. [굽힘 검사](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/pose.json)와 팔 내림 사진은 극한 동작 전수 인수를 대신하지 않는다.
- Unity 유효 Human Avatar 52개 매핑, humanScale 1.010812. [설아](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_SeolA.prefab)는 53개, 0.8303174. [설아 정의](../../Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_SeolA.asset)와 [WD_Bow](../../Assets/10.Datas/Item/WeaponDefinition/WD_Bow.asset)의 유형 5를 확인했다. [AbilitySet](../../Assets/10.Datas/Ability/Migrated/PlayerBowAttackData/AbilitySet_PlayerBowAttackData.asset) → [Light_00](../../Assets/10.Datas/Ability/Migrated/PlayerBowAttackData/GA_PlayerBowAttackData_Light_00.asset)의 Bow.Light.00 → [Player 활 세트](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_BowAnimationSet.asset) → [Attack_1](../../Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Bow/Humanoid_Bow_Attack_1.asset) → Bow_Attack_A_1_All_Fast. [GUID·fileID와 검사 수치](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/metrics.json). Attack_4·5는 같은 클립이다.
- 최종 FBX 반영 후 [26개 항목 1,351프레임](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/compare.mp4)을 동일 시각의 원본 클립으로 비교했다. 물리·발 IK OFF, 루트 이동 미적용. 설아의 활은 위치만 설아 손에 맞추고 궁수의 방향을 따른 비교 복제본이다. [추가 9종 289프레임](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/extra.mp4)은 보유 FBX 직접 비교로 조준·점프·착지·방향 전환과 전투 준비를 포함한다. D3D11 장치 재설정으로 Editor가 종료돼 최초 회색 화면은 폐기하고 재연결 후 소량씩 재촬영했다. 최종 영상 4개 디코딩에서 빈 프레임 0개.
- 프리팹의 BowGrip.L 방향을 보정했다. FBX만 다시 조립하면 소켓 보정·재질·물리 설정이 누락된다. 공격 1의 21번 프레임(0.70초, 발사 이벤트 0.708805초 직전)에서 활 양 끝 높이 차 약 1.18m. 양 손목 간격은 설아 0.455m, 궁수 0.679m. 손가락 파지와 오른손 시위 접촉 미해결. 화살 5개는 개별 Slot 본과 렌더러로 분리했다. ArrowGrip.R과 실제 화살 이동·시위 변형·발사축·착탈은 미연결이다. 조사한 플레이어 Bow 세트에서 독립 착탈·꺼내기 클립을 확인하지 못했다.
- RiverBasin4km 격리 세션 20261221_164013_638은 아린으로 시작하고 STOPPED를 확인했다. [실제 TPS](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/live.mp4)와 [근접 촬영](../../ArtSource/ArcherConcepts/Modular/04_review/humanoid01/near.mp4)은 별도 인스턴스에서 공용 클립·Unity Foot IK·MagicaCloth 4그룹 18개 루트와 구 충돌체 12개를 사용했다. 첫 표본 이후 각각 89/89, 91/91에서 네 그룹 유효. 약 11fps라 떨림·관통 전수 판정은 보류했다. 생성 전부터 세션 오류 1건으로 종료 시 동일했다. 직접 조작·프로젝트 IK·KCC 발 미끄러짐·실제 발사와 중단 복귀는 사용자 테스트 대기다.
- 89,037 → 90,000삼각형. Unity 정점 90,696, SMR 23, 서브메시 28, 재질 17, 리그 130본, 최대 4영향. 2K DXT1 12장 Editor 메모리 41,954,112바이트. UV 보정은 색상으로 베이크하고 피부색·금속·광택은 lilToon에서 근사했다. 피부 정점 색 및 광택 재현, 겨드랑이·치맛자락·헤어와 화살통 접촉의 추가 검수가 필요하다. 드로우콜·스키닝·물리 비용 미측정으로 LOD·추가 감량 보류. Player·Addressables 빌드 미수행.

## 승인 정지 외형 r02

[장비 포함 경량화 정본 r02](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Retopo_r02.blend) · [r01과 12시점 비교](../../ArtSource/ArcherConcepts/Modular/04_review/polish02/compare.html) · [얼굴 측면](../../ArtSource/ArcherConcepts/Modular/04_review/polish02/profile.png) · [장비](../../ArtSource/ArcherConcepts/Modular/04_review/polish02/quiver.png) · [전수 검사 기록](../../ArtSource/ArcherConcepts/Modular/04_review/polish02/audit.json) · [재현 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/polish02.py)

사용자가 활·화살통·화살 5개와 표면·텍스처 개선을 포함한 `SilverArcher_Retopo_r02.blend`를 Blender 정지 외형 정본으로 승인했다. SHA-256 `a8979ecf83e251b13960593e43fa7a2c54f80ce1f955db34a304029a65657193`. 정지 외형 작업은 해시를 확인한 뒤 Retopo r02 사본에서 진행한다. 동일 카메라와 조명에서 A 키로 r01과 r02의 표면을 비교한다.

- 저장 후 재개방해 23개 메시의 위치·정점 인덱스·오브젝트 변환·형상 키 해시가 r01과 동일함을 확인했다. 양방향 형상 편차는 모든 정점에서 0 mm다. 총 89,037삼각형과 얼굴 UV를 유지했다. 퇴화면 0개, UV 분리 포함 경계 모서리 45,894개로 동일하다.
- 감량 전 장비 결합본의 법선을 투영하고 급격히 방향이 바뀌는 부위는 원래 법선을 혼합했다. 모디파이어 적용 전 평면 음영 603→12면. 걸쇠와 지지대의 평면은 유지했다. 정점별 평균 법선에서 약 25도 이상 벗어난 면 코너 1,395→697개. 이 수치는 음영 차이의 지표이며 결함 수로 해석하지 않는다. 실루엣의 각과 옷 주름의 일부 가는 경계는 남아 있다.
- UV 면적이 거의 없는 모발 49면·화살통 4면·화살 10면을 재투영했다. 모발은 원형에서 가져온 정점 색을 68% 섞었다. 밝은 삼각형이 덜 드러나고 가는 결도 일부 부드러워진다. 전체 23재질에 색상 대비, 광택 또는 미세 요철을 재질별로 적용했다. 색상 맵 12장을 2048²로 베이크해 내장했다. 좌우 보호대·장화와 화살은 각각 맵을 공유한다. 피부는 정점 색 기반이다.
- 파일 크기는 8.2 MB에서 50.8 MB로 늘었다. 원본 색상 맵 해상도는 유지했다. UV 경계의 색 보정 속성과 재질 노드 효과는 Blender 전용이다. Unity 이식·메모리·동작·성능은 미검증이다.

## 이전 경량화본 r01

경량화본 r01(정리됨) · [장비 결합본](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Armed_r01.blend) · [10개 시점 전후 비교](../../ArtSource/ArcherConcepts/Modular/04_review/armed01/compare.html) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/armed01/angle.png) · [화살통](../../ArtSource/ArcherConcepts/Modular/04_review/armed01/quiver.png) · [검사 기록](../../ArtSource/ArcherConcepts/Modular/04_review/armed01/audit.json) · [조립과 감량](../../ArtSource/ArcherConcepts/Modular/02_blender/armed01.py)

장비 결합본과 경량화 r01은 r02 제작에 사용한 이전 작업본이다. 이전 SilverArcher.blend의 활과 쥔 손을 왼쪽 보호대에 맞추고 몸체 피부 재질을 적용했다. 펼친 왼손은 장비 결합본에서 마스크로 숨긴다. 활은 BowGrip.L, 화살통과 지지대·걸쇠·화살 5개는 Quiver.Belt 아래에 둔 정지 조립이다.

Blender에서 촬영 배경을 제외한 착용 상태의 전체 삼각형을 314,725개에서 89,037개로 줄였다. 경량화본은 착의 마스크와 형상을 적용해 옷 속 피부를 제외했다. 얼굴 24,178개와 구레나룻 524개는 유지하고 부위별 자동 감량, UV 보정과 화살대 팔각 단면 재구성을 적용했다. 전신 관절용 사각 루프 재구성은 하지 않았다.

재개방 후 정본 해시와 얼굴 좌표·인덱스·UV, 내장 이미지, 장비 부모, 교차를 확인했다. 화살 간 교차와 화살통·머리카락 교차는 없다. 손과 손잡이, 손목과 보호대, 의상 겹침부와 지지대에는 맞물림이 남는다. 경량화본은 확대 시 앞머리와 옆머리의 하이라이트가 일부 각져 보이고 옷 주름에 가는 경계가 보인다. 리깅·웨이트·활 당기기·표정·물리·Unity 검증은 미수행이다.

## 착의 정본

사용자가 승인한 착의 정본은 SilverArcher_Dressed_r01.blend다. SHA-256 `98e0a9cf7676ed084f828083b587a40f45dec6dd4fdaa21d1b96731fe0a7db2a`. 궁술 장비와 리토폴로지는 이 정본의 사본에서 진행했다.

[착의본 r01](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Dressed_r01.blend) · [전신과 세부 사진 11장](../../ArtSource/ArcherConcepts/Modular/04_review/dressed01/SilverArcher_Dressed_r01.html) · [정면](../../ArtSource/ArcherConcepts/Modular/04_review/dressed01/front.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/dressed01/angle.png) · [후면](../../ArtSource/ArcherConcepts/Modular/04_review/dressed01/back.png) · [조립 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/dressed01.py) · [검사 기록](../../ArtSource/ArcherConcepts/Modular/04_review/dressed01/audit.json)

헤어 r03 정본의 사본에 이전 SilverArcher.blend의 학 문양 겉옷·바지·허리띠·매듭·좌우 팔 보호대와 장화를 맞췄다. 활·화살통은 제외했다. 목과 손목에 맞게 깃·소매·보호대를 정렬하고 옷 아래 피부는 몸체의 마스크로 숨겼다. 머리의 기본 좌표는 유지했고 착의 시에만 ‘착의 여유’ 셰이프 키를 1로 사용한다. 의상 컬렉션을 끌 때는 몸체의 ‘착의 · 가려지는 피부’ 모디파이어도 끄고 셰이프 키를 0으로 되돌린다.

저장 후 재개방해 두 정본 파일 해시, 몸체·얼굴·모발의 기본 좌표와 UV, 내장 텍스처를 확인했다. 정지 자세에서 의상 8개와 마스크 적용 후 노출 피부·얼굴·헤어·구레나룻·밑머리 간 교차는 0건이다. 겉옷과 허리띠·매듭·팔 보호대, 바지와 장화 사이에는 맞물린 면이 남아 있다. 착의본 정지 외형은 사용자 승인을 받았다. 리깅·물리·Unity·동작 검증 미수행.

## 헤어 정본

사용자가 승인한 헤어 정본은 `SilverArcher_Hair_r03.blend`다. SHA-256 `2be908725a0752fc4419093a11d2b8ed47a30dc12cf604b4f446e2ff5ce3f274`. 기본 몸체 r03과 헤어 r03을 보존하고 착의는 헤어 정본의 사본에서 진행한다.

[헤어 조립본 r03](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Hair_r03.blend) · [r02와 비교](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/compare.html) · [측면](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/side.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/angle.png) · [양쪽 귀 확대](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/ear.png) · [반대편](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/reverse.png) · [보정 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/hair03.py)

r02에서 등 쪽 다발만 높이별로 당기고 귀 주변의 굵은 끝을 뒤로 넘겼다. r01의 가는 구레나룻 네 다발을 UV·재질과 함께 옮겼다. [재개방 검사](../../ArtSource/ArcherConcepts/Modular/04_review/hair03/audit.json)에서 얼굴·몸체와 리본 구간 좌표를 보존했다. 등 중앙 좌우 80mm 안에서 각 높이 ±6mm에 속하는 뒷머리 정점과 몸체의 최단 거리 10백분위는 높이 1.16m에서 77.0→33.7mm, 1.22m에서 73.6→39.0mm다.

정지 자세에서 헤어·구레나룻·밑머리와 머리 및 몸체 사이, 헤어·구레나룻과 밑머리 사이의 교차는 0건이다. 구레나룻과 겉머리끼리는 연결부 등에서 230면 쌍이 겹친다. 정지 외형 사용자 승인. 물리·동작·Unity 검증 미수행.

## 이전 헤어 r02

헤어 조립본 r02(정리됨) · [r01·r02 여덟 각도 비교](../../ArtSource/ArcherConcepts/Modular/04_review/hair02/compare.html) · [정면](../../ArtSource/ArcherConcepts/Modular/04_review/hair02/head.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/hair02/angle.png) · [후면](../../ArtSource/ArcherConcepts/Modular/04_review/hair02/back.png)

[새 헤어 전용 4면도](../../ArtSource/ArcherConcepts/Modular/00_reference/hair02/sheet.png)에서 정면·왼쪽·후면·오른쪽을 분리해 Tripo HD v3.5 표준 형상과 2K 텍스처로 한 번 생성했다. [입력·옵션·작업과 해시 기록](../../ArtSource/ArcherConcepts/Modular/01_tripo/hair02.json) · [새 GLB](../../ArtSource/ArcherConcepts/Modular/01_tripo/hair02.glb) · [조립 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/hair02.py). 실제 크레딧 차감량 미확인. 앞머리 중앙의 늘어난 면을 좁히고 양쪽 리본 다발을 뒷머리와 분리해 몸체에 맞췄다. 뒤쪽 V자 묶음과 다발의 층이 선명해졌다. 앞머리 끝이 원화보다 굵고 측면에서 뒷머리가 등에서 떨어져 보여 착의 후 여유 확인이 필요하다.

[재개방 검사](../../ArtSource/ArcherConcepts/Modular/04_review/hair02/audit.json)에서 r03 정본 해시, 몸체와 얼굴의 좌표·변환·인덱스·UV·셰이프 키 및 새 헤어의 인덱스·UV 보존 확인. 헤어 119,560삼각형, 밑머리 3,204삼각형. 헤어 인접 면 방향 불일치 0개. 정지 상태의 몸체와 헤어·밑머리 교차 및 얼굴 중앙 구간 교차 0건. 머리 메시와의 교차는 귀·두피 등 2,035면 쌍으로 분리 경계와 함께 후속 확인 대상이다. r02는 외형 검수 대기. 의상·장비, 최적화, 리깅·모발 물리·Unity 검증 미수행.

## 이전 헤어 r01

헤어 조립본 r01(정리됨) · [조립 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/hair01.py) · [검사 기록](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/audit.json). 기본 몸체 r03 사본에서 [헤어 4면도](../../ArtSource/ArcherConcepts/Modular/00_reference/hair.png)와 [Tripo 헤어](../../ArtSource/ArcherConcepts/Modular/01_tripo/hair.glb)를 사용했다. 앞머리를 눈 위로 맞추고 양쪽 리본과 긴 다발을 어깨·몸통 밖으로 배치했다. 은회색 밑머리는 별도 메시다.

[얼굴 정면](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/head.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/angle.png) · [앞](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/front.png) · [왼쪽](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/side.png) · [뒤](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/back.png) · [오른쪽](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/other.png) · [후면 사선](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/rear_angle.png) · [전신](../../ArtSource/ArcherConcepts/Modular/04_review/hair01/full.png)

재개방 검사에서 r03 파일 해시, 몸체와 얼굴의 좌표·면 인덱스·UV·변환 및 몸체 셰이프 키, 헤어 원본의 면 인덱스·UV를 확인했다. 헤어 29,419삼각형, 밑머리 3,204삼각형. 정지 자세에서 두 메시 각각 몸체와 교차 0건. 얼굴 중앙 검사 구간은 0건이나 귀·관자놀이와 두개부 등 머리 메시에는 교차 1,365쌍이 남는다. Tripo 헤어의 인접 면 방향 불일치 72개와 측면의 작은 어두운 틈은 후속 정리 대상이다. 헤어 인상·리본 위치 사용자 검수 대기. 의상·장비와의 간섭, 모발 물리·리깅·Unity 검증 미수행.

## 기본 몸체 정본

사용자가 승인한 **기본 몸체 정본은 SilverArcher_Adult_r03.blend**다. 얼굴·피부·체형·목과 양손 보정을 포함한다. SHA-256 `7B713746255A3BF41FA3FA837FB5AA3F62BA9E94332CD968D08D8068AAE5928C`. 후속 조립은 별도 사본에서 진행한다.

[성인형 r03](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_Adult_r03.blend) · [r02 기반 보정](../../ArtSource/ArcherConcepts/Modular/02_blender/adult03.py) · [검사 기록](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/audit.json) · [전신](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/front.png) · [측면](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/side.png)

- 목 [수정 전](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/before_neck.png) · [수정 후](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/neck.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/three.png) · [후면](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/rear_neck.png). 목 위를 후두부까지 연장하고 턱 아래의 색과 접합부 양쪽의 반사 방향을 보간했다. 얼굴 정점·면 인덱스·UV 해시는 r02와 일치한다. 얼굴과 몸은 분리 상태다.
- 손목 [수정 전](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/before_hand.png) · [수정 후](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/hand.png) · [반대쪽](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/other.png) · [정면 사선](../../ArtSource/ArcherConcepts/Modular/04_review/adult03/palm.png). 양손 회전을 팔목까지 분산해 측면에서 아래팔과 손이 같은 방향으로 이어지도록 조정했다.
- 재개방 후 몸체 단일 연결 확인. 비매니폴드 모서리·인접 면 방향 불일치와 목·손목 국소 자체 교차 검출 0건. Blender 정지 외형 승인. Unity 이식 시 접합부 재질과 목 회전·손목 굽힘 재검증 필요. 리깅·Unity·플레이 미수행.

## 이전 성인형 r02

이전 작업본 r02(정리됨) · [재조립 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/adult02.py) · [표시 부위 확대](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/torso.png) · [전신](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/front.png) · [옆](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/side.png) · [뒤](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/back.png) · [얼굴](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/head.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/angle.png)

r01과 같은 원본에서 목을 29mm 늘리고 팔 폭을 줄였다. 오른쪽 화면의 팔을 높이 1.08m ±2mm에서 측정한 폭은 67.4→54.7mm, 1.19m에서는 62.8→55.6mm다. 손과 팔을 이어 붙이고 어깨·흉골·복부·골반을 다듬었다. 몸체에 남은 원본 사용자 지정 법선을 제거해 봉제선처럼 보이던 음영을 정리했다. 외음부 중앙선의 상단 범위·폭·색 대비를 줄였다. 피부 재질과 얼굴 원형은 유지했다.

[재개방 검사](../../ArtSource/ArcherConcepts/Modular/04_review/adult02/audit.json)에서 몸체는 손 포함 단일 연결 메시로 비매니폴드 모서리와 인접 면 방향 불일치가 0개다. 전체 422,666삼각형. 얼굴 정점·면 인덱스·UV는 초기 해시와 일치하며 얼굴의 분리 경계는 유지했다. Blender 정지 화면 6장 확인. 사선 턱 아래 경계와 손목 굽힘은 후속 검토 대상이다. 사용자 미술 검수 대기. UV 재작업·리깅·Unity·플레이 검증 미수행.

## 이전 성인형 r01

[월드·아트 위키](../wiki/world-art.md) · 전달용 제작 기록과 사진 83장 · [제작 기준](../../.claude/skills/uplayground-character-production/SKILL.md)

이전 작업본은 성인형 r01(정리됨)이다. 기존 착의본과 HTML은 이전 비교용으로 보존했다. 얼굴 인상이 다르다는 피드백에 따라 [재조립 스크립트](../../ArtSource/ArcherConcepts/Modular/02_blender/adult.py)에서 Tripo 얼굴·몸체·손을 다시 반입했다. 이전 얼굴 폭 축소와 턱·눈·입 변형은 제외했다. 목을 몸체 쪽에서 연장하고 피팅복 재질을 제거했다. 맨발은 RedLancer의 Adult_Base_TPose_r08.blend에서 발만 추출해 궁수 체형에 맞췄다. 가슴과 유두, 외음부, 복부는 각각 셰이프 키로 조정한다. 얼굴과 몸에 옅은 혈색과 차가운 흰색, 부드러운 광택을 적용했다.

[원화](../../ArtSource/ArcherConcepts/00_reference/r001/colors/silver.png) · [얼굴 정면](../../ArtSource/ArcherConcepts/Modular/04_review/adult01/head.png) · [사선](../../ArtSource/ArcherConcepts/Modular/04_review/adult01/angle.png) · [전신 정면](../../ArtSource/ArcherConcepts/Modular/04_review/adult01/front.png) · [옆](../../ArtSource/ArcherConcepts/Modular/04_review/adult01/side.png) · [뒤](../../ArtSource/ArcherConcepts/Modular/04_review/adult01/back.png)

[저장 후 재검사](../../ArtSource/ArcherConcepts/Modular/04_review/adult01/audit.json)에서 얼굴 정점·면 인덱스·UV 해시가 반입 기록과 일치했다. 전체 378,162 삼각형, 몸체 329,480 삼각형에 비매니폴드 모서리 0개. 얼굴·손은 분리 경계가 있다. 사선 턱끝과 눈매의 원화 일치, 피부톤은 사용자 미술 검수 대기. 손목 단차와 어깨 요철, 턱 아래 접합부가 남았다. 다음은 원형을 유지한 채 헤어와 대조하고 접합부를 정리한다. 몸체 UV 재작업·리깅·Unity 프리팹·플레이 검증은 미수행이다.

## Blender 조립과 전달용 문서

- [원형 배치 비교본](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher_SourceFit.blend)과 [작업 조립본](../../ArtSource/ArcherConcepts/Modular/02_blender/SilverArcher.blend)을 따로 보존했다. [조립](../../ArtSource/ArcherConcepts/Modular/02_blender/assemble.py) 때 원본 13종과 입력 52장의 해시를 대조했다. [맞춤](../../ArtSource/ArcherConcepts/Modular/02_blender/fitting.py)은 사본에 적용했다. 체형은 위치 확인용으로 숨기고 목과 밑머리를 보완했다. 눈꼬리를 낮추고 턱 끝을 올렸으며 중복 장식을 덜어낸 자리에 별도 매듭과 허리띠를 맞췄다.
- 장화·손·보호대를 양쪽에 배치했다. 왼손은 활을 쥔 모양과 편 모양을 구분했다. 화살통은 등 오른쪽에 걸고 화살 다섯 발을 넣었다. [조명](../../ArtSource/ArcherConcepts/Modular/02_blender/studio.py)과 [촬영](../../ArtSource/ArcherConcepts/Modular/02_blender/photograph.py)에 사용한 장면을 다시 열어 장비 착용 전신, 얼굴 정면·사선, 비무장 4면과 세부 사진 등 14장을 촬영했다.
- [검사기](../../ArtSource/ArcherConcepts/Modular/02_blender/check.py)와 [검사 결과](../../ArtSource/ArcherConcepts/Modular/02_blender/audit.json)에서 보관 원형의 정점·인덱스·UV·텍스처가 [반입 기록](../../ArtSource/ArcherConcepts/Modular/02_blender/signatures.json)과 일치했다. 텍스처 13장 내장. 촬영 배경을 제외한 삼각형은 장비 착용 시 192,194개, 미착용 시 162,884개다. 활과 겉옷의 교차는 없었다. 뒷머리와 화살통의 일부 겹침, 손잡이와 손가락의 맞물림, 열린 메시 경계와 면 방향은 추가 보정 대상이다. 앞트임 안쪽의 학 문양과 허리띠 뒤쪽 붉은 끈도 원화와 다르다.
- [문서 생성기](../../ArtSource/ArcherConcepts/Modular/build_gallery.mjs)가 [서식](../../ArtSource/ArcherConcepts/Modular/gallery.css)과 [사진 넘기기](../../ArtSource/ArcherConcepts/Modular/gallery_viewer.js)를 HTML에 내장한다. 기준 원화 2장, 부위 원화 13장, 구조 원화 2장, 초기 모델 사진 52장은 기존 비교 문서와 순서와 바이트가 일치하며 조립 사진 14장도 촬영 원본과 일치한다. GLB와 외부 의존성은 포함하지 않았다.
- HTML만 빈 폴더에 복사해 Chrome 오프라인 환경에서 확인했다. PC 1216×814와 모바일 모의 화면 390×844 각각 83장 디코딩·확대·닫기, 목차 이동, 사진 넘기기, 닫은 뒤 원위치 복귀 통과. 외부 요청과 브라우저 오류는 없었다. 스크립트를 끈 상태에서도 기본 확대·닫기를 확인했다.
- 기존 부위 비교 문서와 원본을 유지했다. 재촬영용 Blender 장면 두 개는 합계 36.45MB, 재생성에 필요한 `04_review/gallery`의 촬영 원본과 기록은 5.77MB, 전달용 HTML은 51.20MB다. 이번 조립의 시험 촬영 40장과 단면 분석용 임시 파일, 브라우저 임시 캡처는 검사 후 정리했다.

## 부위별 원화와 Tripo 초도 모델

[사진 비교 HTML과 GLB 개별 저장](../../ArtSource/ArcherConcepts/Modular/review.html) · [입력 순서와 분리 지시](../../ArtSource/ArcherConcepts/Modular/00_reference/prompts.json) · [보조 원화 지시](../../ArtSource/ArcherConcepts/Modular/00_reference/layers.json) · [생성 옵션과 해시](../../ArtSource/ArcherConcepts/Modular/01_tripo/generation.json)

3단계에서 얼굴, 머리, 체형, 손, 겉옷, 바지, 장화, 팔 보호대, 매듭, 허리띠, 활, 화살, 화살통의 4면도에서 52장을 분리했다. 머리와 겉옷은 한 벌씩 생성하고 [앞머리·묶음·뒷머리](../../ArtSource/ArcherConcepts/Modular/00_reference/hair_layers.png)와 [상의·겉치마](../../ArtSource/ArcherConcepts/Modular/00_reference/robe_layers.png)는 조립 참고용으로 추가 분리했다. 활과 화살통은 원화에 가려진 부분을 새로 디자인했다.

4단계에서 Tripo Smart Mesh Nexus v2 표준 텍스처로 13종 생성·GLB 내보내기 성공. 크레딧 차감량은 미확인이다. [Blender 5.2 촬영](../../ArtSource/ArcherConcepts/Modular/review_render.py)에서 원본 반입, UV와 텍스처, 정면·사선·측면·후면 52장을 확인했다. 촬영 장면만 색을 밝게 보정했다. [문서 생성기](../../ArtSource/ArcherConcepts/Modular/build_review.mjs)로 만든 HTML의 그림 69개와 GLB 13개는 원본과 바이트가 일치한다. Chrome에서 그림 69개 로드, 얼굴 확대와 닫기, 얼굴 GLB 저장 및 원본 대조 통과.

초기 모델의 사선 눈꼬리와 턱, 목 접합부, 앞머리 아래 공간, 겉옷과 중복되는 장식은 조립 단계에서 보정했다. 위 비교 문서에는 부위별 초기 상태를 그대로 남겼다.

## 전신 4면도

사용자가 선택한 [은백발·적안 포트레이트](../../ArtSource/ArcherConcepts/00_reference/r001/colors/silver.png)로 [초안](../../ArtSource/ArcherConcepts/00_reference/r002/draft.png)을 만들고 초안만 입력해 [전신 시트](../../ArtSource/ArcherConcepts/00_reference/r002/sheet.png)를 수정했다. 정면, 화면 왼쪽을 보는 측면, 후면, 화면 오른쪽을 보는 측면 순이다. 1774×887 PNG로 저장했으며 생성 원본과 SHA-256이 일치한다.

정수리와 발바닥 높이, 붉은 눈과 흰 리본을 대조했다. 초안의 화살통 위치가 정면과 후면에서 달라 활과 화살통은 시트에서 제외했다. 뒷자락은 학과 물결이 이어지는 한 폭으로 수정했다. 소매 보호대와 장화, 겉옷 길이는 이번 제안이다. 가슴 매듭 위치는 본인 왼쪽으로 정면을 우선한다. 사용자 지시로 이 시트를 부위 분리 기준으로 사용했다.

### 초안 생성 지시 원문

Beautiful production-quality orthographic full-body four-view character turnaround for 3D modeling of the SAME adult silver-haired ruby-eyed Korean fantasy archer woman in the attached approved portrait. Highest detail, 2:1 wide pure white sheet. Exactly FOUR standing full-length figures in one horizontal row, evenly spaced, identical scale, crowns, belts, hems, knees and soles aligned. Left to right: straight-on FRONT looking at viewer, perfect side profile with nose pointing screen LEFT, straight BACK showing back of hair, opposite strict side profile with nose pointing screen RIGHT. Upright relaxed low A pose, arms slightly away from body, elbows straight, relaxed hands five fingers, feet hip width, balanced weight. No perspective, no head tilt. Entire hair and boots visible with small clear white margins above and below. No text, lines, labels, insets or extra objects.
Prioritize precise likeness of the attached face even at small scale: graceful adult, compact softly rounded cheeks, short midface, tiny nose, short delicate chin, calm narrow horizontal vivid ruby red eyes with dark lashes, and gentle closed smile. Luminous silver-white hair with cool pearl lavender shadow planes, airy parted wispy straight bangs. Two thick front locks tied with ivory bows at clavicles falling to waist. Rest of hair cascades loose in elegant tapered locks to back waist. Elegant realistic anime proportions about 7.5 heads tall, graceful neck, natural shoulders, slender athletic build, balanced torso, long shapely legs.
Faithfully continue her powder blue Korean hanbok inspired silk jacket with white cranes, broad white brocade crossed collar with fine vermilion piping and tiny red knot with twin tassels on HER LEFT chest (viewer right in front). Powder blue sleeves softly gathered into sleek midnight navy archery bracers with subtle gold edging. Bare hands. High fitted deep indigo sash with a slender red silk cord and small gold clasp. Flowing layered split riding skirt, shorter pleated dark navy inner skirt ending just above knees, open-front pale blue outer panels flowing to mid-calf behind, embroidered with a graceful white flying crane above silver mist near hem, fine scarlet lining. Slim dark riding trousers tucked into fitted indigo flat-soled knee boots with ivory and gold trim. A slim cylindrical deep red lacquer quiver with ivory feather arrows suspended at her anatomical RIGHT rear hip, visible on viewer left from front and viewer right from back, visible in right-facing profile, hidden in left-facing profile. No bow in hands so silhouette remains unobstructed. Preserve exact garment construction, lengths, decorations between views. Exquisite Korean anime illustration, same polished fine colored lines, gentle skin and cel shading, sophisticated soft fabric as portrait.

### 전신 수정 지시 원문

Edit this exact four-view model sheet for costume consistency. Remove ALL arrows, fletchings, straps for arrows and red cylindrical quivers from ALL figures including behind the front view shoulder and at the hips. No weapons anywhere. In the THIRD figure only (the back view), fix the back of the blue robe: a continuous CLOSED ankle-skimming blue back panel falling in long graceful folds from waist all the way down to the lowest existing curved hem at lower calf, covering the dark skirt, knees and upper boots. Keep white cranes and silver wave embroidery along the hem. Back of boots is plain navy with a simple heel seam, no frontal emblems. Keep the open front of the FIRST figure and both profiles unchanged. Preserve exact face, silver hair, red eyes, proportions, height, hand positions, white background, outfit color, original image aspect 2:1 with all four figures from crown to soles. No text.

## 초기 포트레이트

[공통 화풍](../../.claude/skills/uplayground-character-production/assets/illustration.png)만 참고한 [네 후보](../../ArtSource/ArcherConcepts/00_reference/r001/portraits.png) 중 사용자가 왼쪽 위를 선택했다. [사용자 지정 정면](../../ArtSource/ArcherConcepts/00_reference/r001/source.png)만 입력해 [정면과 사선](../../ArtSource/ArcherConcepts/00_reference/r001/face.png)을 제작했다.

양쪽에서 푸른 홍채와 옅은 미소, 긴 흑발과 흰 리본, 본인 왼쪽의 붉은 매듭과 학 문양을 대조했다. 사선은 턱 끝이 더 뾰족해 보인다. 얼굴 비율은 지정 정면을 우선한다.

## 머리와 눈 색상 후보

각각 r001/face.png만 입력했다. 정면과 사선에서 눈과 머리의 색이 일치하고 흰 리본과 학 문양, 붉은 매듭이 유지되는지 확인했다. 피부와 잔머리 표현에는 미세한 차이가 있다. 은백발과 루비색 눈을 채택했다.

| 시안 | HAIR | EYES |
|---|---|---|
| [달빛 은발 · 루비색](../../ArtSource/ArcherConcepts/00_reference/r001/colors/silver.png) | luminous pale silver-white hair with cool pearl grey shadows | rich ruby red |
| [샴페인 금발 · 보라색](../../ArtSource/ArcherConcepts/00_reference/r001/colors/blonde.png) | pale champagne blonde hair with warm wheat lowlights | clear amethyst violet |
| [버건디 · 호박색](../../ArtSource/ArcherConcepts/00_reference/r001/colors/plum.png) | deep dark plum burgundy hair with visible wine-red reflections | luminous golden amber |
| [밤갈색 · 비취색](../../ArtSource/ArcherConcepts/00_reference/r001/colors/brown.png) | warm chestnut brown hair with soft cocoa lowlights | bright jade green |

Strict color edit of the provided two-view portrait. ONLY recolor all of her hair including bangs, side locks and rear lengths to HAIR and both irises to EYES in BOTH views. Maintain dark upper iris, visibly colored lower iris, black pupils, tiny catchlights and dark lashes. Preserve the exact face geometry, expression, gaze, skin tone, linework, hair shape and value detail. Keep both full busts, same positions and scale, entire crowns, front on left, three-quarter on right, wide 2:1 canvas. Preserve ivory ribbons, pale blue crane patterned robe, scarlet knots, white arrows, gold and red bow and grey backdrop unchanged. No text.

## 얼굴 쌍 생성 지시 원문

Extend this square portrait into a wide 2:1 paired reference sheet. Preserve the original portrait on the LEFT as closely as possible, identical front face, same expression and proportions, remove thin top border. Add on the RIGHT the exact same adult woman rotated 35 degrees facing screen left, looking gently toward camera. Same crown height with clear top margin, same eye level, same chin height. Match uploaded art exactly, delicate compact soft cheeks, small chin, relaxed horizontal deep sapphire blue eyes, translucent fine straight parted bangs, subtle closed smile, long flowing ink blue hair loose behind with two thick front locks tied low with ivory bows. Preserve powder blue crane patterned silk, white brocade collar edged with a fine red cord, red decorative knot and two tassels on HER LEFT chest (viewer right in both), white feather arrows behind HER right shoulder and vermilion gold crane bow behind HER left. Same light cool grey background and soft front upper left daylight. No labels, no dividing line, no added accessories. Two bust portraits only.

## 후보 생성 지시 원문

Fresh original fantasy RPG archer casting board. Use the reference ONLY as a guide to the delicate hand-painted Korean anime rendering, not its character, costume, layout or hairstyle. Square canvas, 2 by 2 grid of FOUR DIFFERENT exceptionally charming adult women, each a separate head-and-shoulders character illustration. Clear light cool gray backdrop, no writing or borders. Each portrait shows full crown with comfortable breathing space above it and collarbones, charming compact faces, short midfaces, delicate noses, naturally soft cheeks, individually expressive sparkling eyes with crisp upper lashes, beautiful nuanced expressions. Different facial structures and distinct silhouettes. Refined restrained cel shadows with softly luminous skin, finely tapered detailed hair clumps. A few distinctive arrow fletchings peek behind one shoulder of each, a small section of a matching bow at the outside edge, faces take priority.
TOP LEFT: a poised crane shrine archer, front view, cool porcelain skin, soft round cheeks, serene dark blue doe eyes, faint gentle closed smile. Very long sleek midnight blue hair with eyebrow grazing straight airy bangs and blunt sidelocks, low ivory silk ties and a tiny scarlet knotted cord ornament. White wrap collar over mist blue with a thin red cord. White crane feather arrows, vermilion lacquered bow.
TOP RIGHT: a radiant sun coast huntress, 3/4 turned left, warm golden brown skin, broad cheekbones, expressive thick dark brows, honey amber cat eyes, playful confident grin. Thick dark espresso curls in a high voluminous messy puff with gold cuffs, loose curly tendrils. Gold hoops, rich lapis cloth with ochre geometric trim, carved horn bow, ochre arrows.
BOTTOM LEFT: dreamy winter star astronomer archer, 3/4 turned right. Soft pale blush pink long hair in two low flowing tails, side swept curtain bangs, a delicate silver four-point star clip, luminous periwinkle eyes with slightly downturned outer corners, wistful parted lips, heart-shaped face. Pearl grey and deep indigo velvet celestial mantle, crystalline star bow and pale blue arrows.
BOTTOM RIGHT: fearless steppe horse archer with a direct challenging gaze, compact angular face, smoky grey eyes, confident asymmetrical smirk, windblown short layered raven pixie haircut swept up away from brow with one long thin temple braid threaded with red beads. Red and charcoal lamellar leather armor, fur edged shoulder, black and red arrows, dark recurve bow.
No flower accessories, no green capes, no blonde bobs, no long chins. No text or labels.
