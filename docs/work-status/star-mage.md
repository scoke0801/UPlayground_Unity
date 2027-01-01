# 봄(Bom) · 지팡이 마법사

[동료 등록과 출전 검증](party-seven.md) · ID 20 · [출전 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab)

## 현재 상태

**2026-12-31 봄 상체와 저고리 수정 승인 완료**

출전 프리팹은 [몸통](../../Assets/08.Models/Characters/Runtime/Player/Bom/Refine/Bom_Contour_SkinTorso.asset), [저고리](../../Assets/08.Models/Characters/Runtime/Player/Bom/Refine/Bom_DetailFit_jeogori_fit.asset), [자수](../../Assets/08.Models/Characters/Runtime/Player/Bom/Refine/Bom_DetailFit_Dongjeong.asset), [목 재질](../../Assets/08.Models/Characters/Runtime/Player/Bom/Materials/Bom_NeckShade.mat)을 사용한다. 일부 공격·회피 자세에서 옷과 몸이 겹칠 수 있다.

[최종 Blender 편집본](../../ArtSource/StarMage/02_blender/BomCollar/Torso/Bom_Torso.blend)에 몸통과 저고리, 원단과 자수가 들어 있다. [목깃 3면도](../../ArtSource/StarMage/00_reference/Bom_Collar_Turnaround.png)와 [사선 원화](../../ArtSource/StarMage/00_reference/Bom_Collar_Angles.png)를 보존했다. [최초 수정 전 원본 4개](../../ArtSource/StarMage/02_blender/BomCollar/BomCollar_Originals.zip)와 [제작 스크립트](../../ArtSource/StarMage/02_blender/BomCollar/)는 Git 추적 밖에 있다. 중간본과 검수 자료는 삭제했다. 이전 단계를 복구할 때는 프로젝트 사본에서 최초 원본으로 시작해 목깃 밀착, Silk, Jade, Back, Torso 순으로 처리한다.

## 이전 작업

**2026-12-29 봄 한복 치맛단 안감 연결 · 출전 프리팹 반영 · 외형과 움직임 사용자 테스트 대기**

달릴 때 [치맛단 두 곳으로 배경과 밑창이 비쳤다](../../ArtSource/StarMage/02_blender/BomSilkMotion/hem.png). 겉단과 속주름을 안감 342면으로 연결하고 기존 주름의 본과 MagicaCloth2 가중치를 이어받게 했다. 수정 후 달리기 영상 150프레임에서 표시한 두 틈은 다시 보이지 않았다.

봄의 초기 Blender 중간본 4개와 손목 비교 사진 6장(74,796,434바이트)을 정리했다. 보존한 Tripo 원본에서 중간본을 다시 만들어 메시의 좌표·면·UV·노멀과 내장 텍스처를 대조했다. 한복 착의 T포즈, Silk 휴머노이드, 몸체, 채색 전 얼굴과 K13 편집본은 유지했다.

초기 단계가 필요하면 [제작 스크립트](../../ArtSource/StarMage/02_blender/)를 Blender 5.2.2 백그라운드에서 `assemble.py`, `adult.py`, `refine.py`, `tpose.py`, `align_hand.py` 순으로 실행한다. 각 스크립트의 실행 인자는 `-- final fast`다. 이 순서로 r002 조립본, Adult형, 기본 조형, T포즈와 손 정렬본을 복구할 수 있다.

[옷깃 전후](../../ArtSource/StarMage/02_blender/BomSilkMotion/collar.png) · [눈가와 옷깃](../../ArtSource/StarMage/02_blender/BomSilkMotion/fit.png) · [실제 대기](../../ArtSource/StarMage/02_blender/BomSilkMotion/field.jpg) · [대기 영상](../../ArtSource/StarMage/02_blender/BomSilkMotion/Bom_Idle.mp4) · [달리기 영상](../../ArtSource/StarMage/02_blender/BomSilkMotion/Bom_Run.mp4) · [구성과 검사 결과](../../ArtSource/StarMage/02_blender/BomSilkMotion/README.md)

출전 프리팹에 새 본 83개를 연결했다. 앞·옆·뒷머리, 리본, 귀걸이, 노리개와 고름에 14줄의 본을 배치하고 소매와 치마의 천 물리를 조정했다. 치맛단 본 16개는 현재 무릎과 뒤꿈치 위치를 천 계산 전에 반영한다. K13 얼굴과 원형 몸체는 유지했다.

눈꺼풀 텍스처만 밉맵을 꺼서 전신 화면에서 안경테처럼 보이던 검은 경계를 없앴다. 흰 동정은 앞섶으로 이어지는 V자를 좁히고 뒷깃은 목을 감싸도록 낮췄다. 어깨의 겉깃과 옆머리는 팔을 들 때 쇄골을 함께 따라간다. 손 옆 치마의 돌출도 줄였다. 고름과 노리개에 앞자락 본의 가중치를 섞고 무릎 아래 앞자락의 들림을 줄였다.

60개 정적 자세에서 치마와 다리·신발 사이의 교차 삼각형 쌍은 최초 원본 20,610개, 안감 추가 전 3,317개, 추가 후 3,574개였다. 강 유역에서 촬영한 대기 240프레임과 양방향 달리기 316프레임 모두 MagicaCloth2 구성 10개가 활성 상태였다. 큰 보폭에서는 뒤꿈치와 안감이 겹치고 장식 일부가 가려진다. 무게 프로필이 없어 표준 배율을 쓴다는 경고가 있었다.

**2026-12-29 봄 K13 눈썹과 위·아래 속눈썹 · 출전 프리팹 반영 · 외형 사용자 테스트 대기**

[Tripo와 수정 전후 확대](../reviews/BomLashK13.png) · [Blender 편집본](../../ArtSource/StarMage/02_blender/BomLashK13/Bom_LashK13.blend) · [Unity 얼굴 에셋](../../Assets/08.Models/Characters/Runtime/Player/Bom/SkinK10/) · [재생성과 검사](../../ArtSource/StarMage/02_blender/BomLashK13/README.md)

봄의 Tripo 얼굴에서 양쪽 눈썹의 굵기와 농담, 위·아래 속눈썹의 외곽을 가져왔다. 얼굴과 붙은 오른쪽 윗다발은 왼쪽 원본을 반사해 오른쪽 안검에 맞췄다. 아랫속눈썹과 눈썹은 좌우 원본을 각각 사용했다. K12의 얼굴 본체, 독립 안구, 감기 접촉선과 헤어를 유지했다.

[원본 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab)에서 사용하는 `Bom_FaceK10.asset`, `Bom_Skin4K.png`, `Bom_Lids2K.png`를 K13으로 갱신했다. 당시 두 프리팹의 상속 관계와 GUID, 재질, 홍채와 그림자 맵, 본 54개는 그대로다. 얼굴은 38,323정점, 62,172삼각형이다.

Blender에서 1% 간격의 감기 101단계와 상하좌우 시선을 검사했다. Unity 저장 후 출전 프리팹을 다시 열어 원래 렌더러와 BakeMesh로 각각 23장을 확인했다. 양눈과 한쪽 눈을 감는 표정 3개 모두 25·50·75·100% 프레임이 있다. 각 단계에서 좌우 변형의 합이 양눈 변형과 같았다. 시선, 앞머리, 양쪽 사선과 눈을 다시 뜬 모습도 확인했다.

채색 전 원본부터 K13까지 따로 재생성해 텍스처 9장과 얼굴 메시, UV, 노멀, 표정 데이터를 대조했다. 이전 편집본과 내보내기 파일, 이전 텍스처와 대용량 HTML 등 10개 파일을 정리했다. 합계 89,927,736바이트이며 시험 렌더와 임시 재생성 파일은 이 수치에서 제외했다.

K13 검수 때는 다른 세션의 플레이를 유지했다. 이후 한복 물리 검수에서 실제 월드의 봄 교대를 확인했다. 자동 표정은 별도로 검증하지 않았다.

**2026-12-29 봄 K12 얼굴 외형 검수 이력**

[채색 전 조형 원본](../../ArtSource/StarMage/02_blender/BomContour/Bom_Contour.blend) · [원화와 360° 각도 정보](../../ArtSource/StarMage/00_reference/Portrait360/)

K10에서 관자와 광대, 눈 밑 윤곽을 다듬고 독립 안구와 눈꺼풀을 적용했다. K11에서 4K 피부의 혈색, 코 주변의 16단계 SDF와 앞머리 가림을 조정했다. K12에서는 [2K 눈꺼풀 텍스처 보정](../../ArtSource/StarMage/02_blender/BomSkinK12/correct.py)으로 눈을 감을 때 눈꼬리에 남던 그늘과 눈머리의 세로 자국을 줄였다. Unity 경로와 GUID는 그대로다.

출전용 프리팹의 Unity URP 미리보기에서 광원 30방향과 3개 고도, 시선 이동, 양눈 감기 7단계와 한쪽 감기를 확인했다. 앞머리 가림은 기준 자세에 고정된다. 실제 월드의 주야 변화와 게임 내 자동 표정은 별도로 검증하지 않았다.

검수 후 중간 편집본, 비교 사진과 HTML 보고서 45개를 정리했다. 조형 원본에서 Blender 5.2로 `BomSkin/bake.py`, `BomSkinK11/bake.py`, `BomSkinK12/correct.py` 순으로 별도 사본을 재생성했다. 피부·홍채·눈꺼풀 텍스처 7개와 얼굴 형상·노멀·UV·표정 데이터가 보관본과 일치했다.

## 몸체와 의상

2026-12-28 [출전 의상 전후](../../ArtSource/BodyLayers/CombatFit/Bom.jpg) · [측정과 재생성](../../ArtSource/BodyLayers/CombatFit/README.md) · 사용자 테스트 대기. 저고리와 치마를 다시 보정했다. 회피 0.15에서 치마 간격의 하위 1%는 −9.39 → −5.73mm다. 방어와 회피에서 접촉이 남는다.

**2026-12-28 원형 몸체 한복 적용 · 사용자 테스트 대기**

[출전 모델](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab)에 저고리·치마·양쪽 신발·노리개 메시를 연결했다. 몸통·다리·양발은 원래 탈의 상태의 메시와 재질을 항상 사용한다. 착의용 대체 피부는 껐다. 저고리를 벗으면 노리개가 함께 사라지고 치마·신발·머리 리본은 유지된다. 기존 한복 원본과 치마의 MagicaCloth 연결은 보존했다.

[수정 전과 시험본 비교](../../ArtSource/StarMage/02_blender/BodyLayer/OriginalFit/comparison.png) 첫 두 칸은 같은 구도다. [발목 추가 수정 후 저장본](../../ArtSource/StarMage/02_blender/BodyLayer/OriginalFit/saved.png)은 지팡이 대기 첫 자세다. 플레이어 사본의 오브젝트·렌더러 착탈 204회에서 몸체와 남은 의상 정점이 같았다. Unity에서 구운 메시를 Blender에서 비교한 결과 기준 자세와 대기 9개 표본은 피부 교차가 없었다. 달리기·방어·공격·회피에서는 교차가 남았다. 특히 회피 중 치마와 방어 중 저고리를 확인해야 한다. 기본 클립을 단독 샘플링했으며 마스크 합성 및 실시간 천 물리는 미확인이다.

재생성은 [OriginalFit](../../ArtSource/StarMage/02_blender/BodyLayer/OriginalFit)에서 진행한다. Unity 편집 모드에서 capture.csx를 실행하고 저장소 루트에서 Blender 5.2 배경 실행으로 fit.py를 실행한다. 기존 봄 골격과 플레이어 배율 0.8723855 전용이다. prepare.csx 뒤에 photo.csx를 붙이면 시험본을 볼 수 있다. prepare.csx 뒤에 install.csx를 붙여 실행하면 파생 메시 5개와 모델 프리팹을 갱신한다. verify.csx, poses.csx, saved.csx는 각각 prepare.csx의 첫 다섯 줄을 앞에 붙여 실행한다. poses.csx 실행 후 Blender에서 check.py를 실행하면 기준 자세와 대기·달리기·방어·공격·회피 순으로 각 9개 표본의 교차 쌍을 출력한다. 이전 조립 절차로 돌아갈 때는 이 단계를 마지막에 적용한다.

## 이전 검수

**2026-12-27 봄 모델 검수 완료**

사용자 확인으로 현재 플레이어 모델의 외형 검수를 마쳤다. 봄 전용 임시 파일과 검수 자료, 과거 모델 비교본, 중복 내보내기 파일을 삭제했다. 아래 제작 이력의 검수 대기 표시와 자료 목록은 각 단계 당시의 기록이다. 한복 착의 T포즈, Silk 휴머노이드, Bom_Body와 재생성 스크립트에서 읽는 Blender 원본은 유지했다.

플레이어 프리팹은 Bom_Portrait, Bom_Fringe, Bom_HairRibbon, Bom_LotusPin과 양쪽 옥 귀걸이를 사용한다. 이번에는 Bom_Fringe의 어깨 앞 네 다발을 안쪽으로 모으고 귀 앞 잔머리 끝을 올렸다. 원래 정점 227개에 가슴 본의 영향을 최대 76% 섞었다. 정점 수 11,396개와 UV, 삼각형 순서는 유지했다.

15개 클립 722개 자세의 본 변환으로 앞다발 네 개와 잔머리 두 개를 검사했다. 얼굴 교차는 전후 0개, 저고리 교차는 187→88개 자세였다. 달리기와 돌진, 모으기에서는 교차가 사라졌다. 반격 42개 중 32개 자세에는 교차가 남고 약공격 3타의 한 자세에서 교차 삼각형 쌍은 최대 350→437개로 늘었다. 측면에서는 먼 쪽 다발이 턱 아래로 보인다. Unity 저장본 101개 자세의 목 접합과 스킨 검사를 통과했고 같은 구도 6컷에서 시험본과 색상 차이는 채널당 최대 1/255였다. 실시간 물리와 전투는 별도로 재검사하지 않았다.

재생성 도구는 ArtSource/StarMage/02_blender/BodyLayer/BomFace에 있다. 저장소 루트에서 fit.py, locks.py, Blender의 ribbon.py와 bake.py 순으로 생성한 뒤 Unity 편집 모드에서 apply.cs.txt, verify.cs.txt를 실행한다. weave.bin 형식이 전체 정점 가중치를 담도록 바뀌어 이전 임시 파일을 재사용하면 안 된다. 이번에는 모발만 갱신하고 정점 버퍼를 다시 올렸다. 전체 재적용은 실행하지 않았다.

**2026-12-26 꽃신·치마·고름·노리개·연꽃 지팡이**

PlayerModel_Bom.prefab에서 꽃신과 지팡이에 전용 메시를 연결했다. 연꽃과 옥고리를 다듬고 색상과 노멀 맵을 분리했다. 치마 뒤 갈색 자국은 UV를 수정하고 주름의 법선을 완화했다. 치마 정점 순서와 물리 설정은 유지했다. 저고리는 두 고름의 깊이와 법선만 조정했다. 목깃과 어깨는 Collar/Rest 상태다. 고름까지 포함한 재생성에는 프로젝트 루트에서 Finish의 source.zip과 finish.py를 이용한다. NumPy, SciPy, Pillow가 필요하다. 생성 후 Unity 편집 모드에서 textures.cs.txt, apply.cs.txt, verify.cs.txt 순으로 실행한다.

Unity PlayerModel_Bom 저장본의 같은 구도 좌우 비교 6장을 확인했다. 대기·공격·시전·달리기 7클립 각 8시점에서 5개 스킨 메시의 정점 수와 좌표 범위를 확인했다. 외형 검수 완료. 중간 보고용 사진과 영상을 정리했다. 동작 중 관통과 실시간 천 물리는 별도 확인이 필요하다.

**2026-12-26 어깨 경사와 동정 폭**

Line 기준으로 어깨에서 소매로 이어지는 경사와 앞 동정의 폭을 정리했다. 등 중심선, 스킨 가중치, UV와 자세는 유지했다. 최신 재생성 기준은 Collar/Rest의 fit.py, source.npz, uv.npy, weights.npy다. Unity PlayerModel_Bom에서 시험본과 반영본의 96개 자세 좌표가 일치했다. 안쪽 면 포함 피부 교차는 18개에서 16개 자세로 줄었으나 일부 공격·시전에서는 교차 면 수가 늘었다. 플레이 모드 재검증은 하지 않았다. 사용자 테스트 대기.

**2026-12-26 등 중심선과 앞여밈**

Seam 기준으로 허리까지 등 봉제선을 이어 대기 자세의 중심에 맞추고 앞 동정 안쪽의 회색 면을 덮었다. 이 단계의 재생성 기준은 Collar/Line의 fit.py, source.npz, uv.npy, weights.npy다. Unity PlayerModel_Bom에서 시험본과 반영본 96개 자세의 좌표가 일치했고 기존과 같은 18개 자세에서 안쪽 면 포함 피부 교차가 남았다. 플레이 모드 재검증은 하지 않았다. 사용자 테스트 대기.

**2026-12-26 저고리 봉제선과 어깨**

Arc 기준으로 등 안쪽 원단을 최대 4mm 넣고 뒤 중심선의 명도와 법선을 정리했다. 어깨 UV가 비단 텍스처의 검은 여백을 읽던 문제를 고치고 앞깃의 경사와 윗가슴 가중치를 조정했다. 문양용 UV와 텍스처는 유지했다. 이 단계의 재생성 기준은 Collar/Seam의 fit.py, source.npz, uv.npy, weights.npy다. Unity PlayerModel_Bom에서 96개 자세 중 안쪽 면 포함 피부 교차는 기존과 동일한 18개 자세에서 검출됐고 일부 공격에서는 교차 면 수가 늘었다. 플레이 모드 재검증은 하지 않았다. 사용자 테스트 대기.

**2026-12-26 뒷중심과 동정 정리**

Fall 기준으로 등 봉제선과 앞깃 굴곡을 정리하고 뒤 동정의 Head 영향 일부를 Neck으로 옮겼다. 이 단계의 원본과 재생성 도구는 Collar/Arc의 source.npz, weights.npy, fit.py다. PlayerModel_Bom 평상시 대기에서 등 봉제선 정점 3790~3824의 직선 회귀 잔차 범위는 11.0→1.6mm, 뒤 동정 6558번은 2.7mm 낮아졌다. Unity에서 실제 저고리 반영 후 96개 표본의 좌표가 시험본과 일치했다. 안감 포함 피부 교차는 19→18개 표본이며 일부 공격에서 교차 면이 증가했다. 플레이 모드 재검증은 하지 않았다. 사용자 테스트 대기.

**2026-12-26 앞깃 높이와 동정 곡선**

Neckline 기준으로 앞깃과 옆목의 높은 부분을 낮추고 동정의 굴곡을 줄였다. 저고리 정점 최대 이동량은 15.8mm이며 스킨 가중치는 유지했다. 이 단계의 재생성 기준은 Collar/Fall/fit.py, source.npz, weights.npy다. Unity PlayerModel_Bom의 96개 표본 중 기존 19개에서 안쪽 면 포함 피부 교차가 남았으며 일부 공격 시 교차 면 수는 증가했다. 플레이 모드 재검증은 하지 않았다. 사용자 테스트 대기.

**2026-12-26 뒷깃과 어깨 윗선**

Profile에서 목 뒤로 솟은 녹색 깃과 어깨 연결부를 낮추고 해당 부위의 법선, 접선과 스킨 가중치를 조정했다. 바인드 자세에서 저고리 정점 1,232개가 최대 14.5mm 이동했다. 이 단계의 재생성 기준은 Collar/Neckline/fit.py와 같은 폴더의 source.npz, weights.npy다. PlayerModel_Bom의 Unity 미리보기에서 8개 클립 96개 표본을 검사했다. 안쪽 면을 포함해 피부와 교차하는 표본은 전후 동일한 19개로 남았다. 이번 변경은 플레이 모드에서 재확인하지 않았다. 사용자 테스트 대기.

**2026-12-26 평상시 측면 앞깃과 뒷어깨**

Drape 이후 저고리 정점의 앞뒤 깊이를 줄였다. 바인드 자세에서 앞쪽 최대 40.9mm, 뒤쪽 최대 20.1mm 이동했고 UV, 가중치, 몸체, 모션은 유지했다. Profile/fit.py와 같은 폴더의 source.npz가 이 단계의 재생성 기준이다. output/BomCollar/Profile에 결과를 쓴 뒤 저고리에 반영하고 measure.cs.txt와 contact.py로 확인한다. photo.cs.txt의 mode 0은 비교 사진, 2는 video.py용 프레임이다.

Unity 프리뷰에 평상시 대기 12표본을 추가하고 앞섶까지 검사 범위를 넓혔다. 96표본 중 수정 전후 동일한 19표본에서 내부 면 포함 교차가 검출됐다. 평상시 좌우 회전 중 1개, 공격 6개, 스킬 1·4 각각 6개다. 달리기와 지팡이 대기에서는 0개다. 수정 후 실전 외관은 사용자 테스트 대기다.

**2026-12-26 어깨 윗선과 등판 추가 수정**

아래 Collar 작업 이후의 저고리가 Drape의 원본이다. 바인드 자세에서 윗선을 최대 11.9mm 낮추고 등판을 최대 8.9mm 당겼다. 어깨 본 가중치와 법선·탄젠트를 수정하고 등판의 25개 정점에서 기본색 UV를 조정했다. 문양 UV와 치마, 평상시·지팡이 대기는 유지했다. Unity 프리뷰의 목 주변 교차 검출은 84표본 중 19→16개다. 대기·고개 조작과 달리기에서는 0개, 기본 공격 4개와 스킬 1·4 각각 6개에 교차가 남았다. 공격 중 교차 면 수가 늘어난 표본도 있어 실전 외관은 사용자 테스트 대기다.

현재 저고리는 Drape/fit.py로 재생성한다. source.npz, weights.npy, uv.npy를 함께 사용한다. output/BomCollar/Drape의 에셋을 반영하고 Drape/photo.cs.txt로 비교한다. 상위 Collar 결과는 이전 단계다.

**2026-12-26 봄 한복과 평상시 자세**

Shoulder 이후의 저고리 정점에서 시작해 깃과 어깨 안쪽 위치·법선·탄젠트를 수정했다. UV와 본 가중치는 유지했다. PlayerModel_Bom의 Bom_Staff_Idle 첫 자세에서 깃 윗단과 착의 몸체·얼굴 표면 간 거리 중앙값이 뒤 5.14→4.75mm, 옆 11.43→6.53mm로 줄었다. 목 주변에서 삼각형 교차가 검출된 표본은 84개 중 39→19개다. 대기·고개 회전·숙임·들기와 달리기에서 0개, 공격 5개, 스킬 1과 4에서 각각 8개와 6개가 남았다. 내부 면 교차도 포함한다. 큰 굽힘과 공격 전환의 외관은 사용자 테스트 대기.

평상시에는 Bom_PlayerMotions의 기본 슬롯에서 Bom_CommonMotions를 거쳐 Bom_Relaxed_Idle을 사용한다. 나머지 동작은 기존 이동 세트로 이어진다. 지팡이 대기와 공용 클립은 유지했다. PlayerModel_Bom.prefab의 치마는 MagicaCloth 순간이동 초기화와 최대 거리 0.085를 적용했다. RiverBasin4km 격리 플레이에서 봄 해금·교체, 이동·방향 전환·공격과 재교체 후 치마의 비정상 정점 이탈이 재현되지 않았다.

재생성은 [Collar](../../ArtSource/StarMage/02_blender/BodyLayer/HanbokFit/Collar/fit.py)의 source.npz를 유지하고 저장소 루트에서 fit.py를 실행한다. output/BomCollar의 저고리 에셋을 정본 Meshes에 반영한 뒤 Unity 편집 모드에서 measure.cs.txt, 루트에서 check.py와 contact.py를 실행한다. photo.cs.txt의 mode 0은 지팡이 자세, 2는 영상 프레임이며 이후 video.py로 인코딩한다. 깃 확대와 영상에서 머리카락, 프리뷰에서 지팡이를 숨겼다. rest.cs.txt는 평상시 대기 재생성, restphoto.cs.txt는 평상시 비교다. tps.cs.txt는 격리 플레이의 같은 카메라와 자세에서 저고리만 교체한다.

**2026-12-26 봄 피부와 지팡이 대기** · 피부 비교 · 옆모습 · 전신 · 동작 비교. 봄 전용 얼굴 색조 맵 BomComplexion과 얼굴·몸체 재질을 적용했다. 얼굴 기본 맵 두 장은 밉맵 1단계다. PlayerModel_Bom의 Bom_PlayerMotions에서 지팡이 대기만 Bom_WeaponMotions → Bom_Staff_Idle로 연결했다. 기존 지팡이 대기와 비교한 60표본에서 머리 본의 하향각은 14.1~18.4도에서 1.4~5.7도로 바뀌었고 양발 본의 원본 대비 위치 차이는 최대 2.4mm다. Unity 프리뷰에서 지팡이를 숨기고 기본 클립을 촬영했다. 실전 파지·전환은 사용자 테스트 대기.

같은 촬영 폴더의 skin.cs.txt와 create.cs.txt는 Unity 편집 모드에서 봄 재질과 대기 클립을 갱신한다. check.cs.txt는 슬롯을 검사하고 vid.cs.txt는 같은 피부로 동작만 비교한다. 사진 재비교 시 output/BomPoise 폴더를 만들고 변경 전 photo.cs.txt, 변경 후 skinpic.cs.txt와 after.cs.txt를 실행한다.

**목과 어깨 수정** · 수정 전 · 수정 후 · 고개 회전. 머리 위치를 기본 자세에서 2cm 낮추고 봄 전용 Humanoid 아바타를 연결했다. 얼굴과 몸체의 겹친 목을 잘라내고 접합부 70점의 위치·법선·본 가중치를 공유한다. 재생성 직후 verify.cs.txt로 두 착의 상태에서 기본·회전·숙임·들기와 지팡이 대기 24표본을 대조했다. 최대 간격 0.00036mm. 실제 전투 중 검수는 사용자 테스트 대기.

2026-12-26 [PlayerModel_Bom.prefab](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab)에 AsterMotion 공용 몸체를 봄의 52본에 맞춘 메시 5개와 전용 재질 Bom_Aster로 연결했다. 기존 얼굴·한복·지팡이를 유지했다. 얼굴과 목 · 지팡이 대기 자세

재생성은 [AsterFit](../../ArtSource/StarMage/02_blender/BodyLayer/AsterFit)의 measure.cs.txt를 Unity 편집 모드에서 실행하고 저장소 루트에서 NumPy와 SciPy로 fit.py를 실행한 다음 apply.cs.txt를 Unity에서 실행한다. 마지막 단계는 봄의 메시·재질·프리팹을 덮어쓴다. 재임포트 후 플레이용 프리팹의 의상 전환, 팔꿈치 보정과 얼굴 밉맵 1단계를 확인했다. 실제 전투 중 파지와 치마 물리는 사용자 테스트 대기.

## 교체 전 제작 기록

[Adult 몸체와 어깨, 팔 피부색 보정](adult-body-layers.md) · [봄의 착의와 의상 숨김 사진](evidence/adult-body-layers.html#Bom)

**2026-12-21 사용자 지정으로 [PlayerModel_Bom.prefab](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab)을 StarMage 제작 정본으로 확정했다.** 이후 작업은 Bom 프리팹과 수정할 의존 에셋을 복사해 시작한다. 기존 캐릭터와 별도로 등록했다.

- 현재 외형 · Unity 대기·공격 전후 비교 · [Finish SHA-256 목록](star-mage-finish.sha256)
- 이전 제작본 GUID `1299062d26e97ef49aa912e0ba4d1413`, SHA-256 `9DA08BB6B7FBEBD10D9E103A503E7CBAA5DBE2C8FEAB18A81F0A1D58F41FE418`.
- 해시 목록은 저장소 기준 상대 경로로 프리팹을 포함한 StarMage 에셋 41개, 각 메타 파일 41개, Blender 원본 2개를 기록한다. 아트 파일은 Git 제외 대상이다. Blender 원본은 몸체·리깅 기준이며 최종 착용 메시, 재질, Magica Cloth와 지팡이 연결은 Unity 프리팹을 기준으로 삼는다.
- **사용자 테스트 대기**. 최종 다리 면 제거 후에는 Unity 정지 자세만 재확인했다. 연속 공격, 치맛단이 높이 들리는 낮은 시점에서의 빈틈, 실제 TPS 조명과 방어 시 손가락 밀착은 추가 확인이 필요하다.

## Finish 착용 보정과 검증

- Shoulder 저고리와 기존 지팡이 정렬을 유지하고 Finish의 `Worn.asset`, `Skirt.asset`, `SkirtUpper.mat`을 적용했다. Shoulder의 재질 17개와 새 치마 상단 재질까지 18개 모두 lilToon을 사용한다. 기존 얼굴·머리·직물의 명암 설정을 유지했다.
- 손목의 날카로운 색 경계는 팔뚝까지 같은 손목 재질을 적용해 줄였다. 착의용 몸체에서 소매 안쪽 팔과 치마 안쪽 다리의 가려진 면을 제외했다. 공격 중간 자세에서 무릎이 보이던 지점은 수정 전과 수정 후를 대조했다.
- 치마 상단은 뒷면을 그리지 않아 안감이 옆으로 비치는 현상을 줄였고, 펄럭이는 밑단은 양면을 유지했다. Magica Cloth의 치마 정점 11,317개 위치와 충돌체 6개를 유지했다.
- 격리 플레이 기록에서 대기·달리기·방어·공격의 12개 표본 모두 천 시뮬레이션이 유효했다. 마지막 공격 표본은 클립 종료 후다. 지팡이 부착점 오차는 최대 0.031mm지만 방어 시 손가락 겹침이 남았다. 각도를 바꾸면 얼굴을 가려 기존 정렬을 유지했다.

## 이전 제작 정본 Shoulder

2026-12-21에 먼저 확정한 `StarMage_Shoulder.prefab`은 이전 버전 대조용으로 보존했다. Shoulder 외형 · [Shoulder SHA-256 목록](star-mage-shoulder.sha256)

- 프리팹 GUID `19f525c3c00042e096cb1430151a3e91`, SHA-256 `E17DBC68AE7BF2E5D5DF4CA4EDC6185E2F55957BDA3A332DC4FA0F8B7ACEE4D8`.
- Shoulder 저고리, Modern 치마·노리개·손목, Tailored 의상 재질, Hanbok 직조 맵, Toon 재질, Silk 모델·연꽃 지팡이, Fine 텍스처를 함께 보존한다. 해시 목록은 저장소 기준 상대 경로로 StarMage 폴더의 참조 에셋 39개와 각각의 메타 파일, Blender 원본 2개를 기록한다. 아트 파일은 Git 제외 대상이다.

**[어깨·소매 보정 프리팹](../../Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Bom.prefab) · Blender 상체 비교**. 개량 한복 사본의 어깨 봉제선 옆을 완만하게 연결하고 어깨 끝을 낮췄다. 양쪽 소매의 팔꿈치 아래 부피를 줄였다. 기본 자세에서 저고리 정점 최대 이동 15.9mm, 삼각형 반전 0. 인덱스와 본 가중치가 일치하고 프리팹은 이름과 저고리 메시 참조만 달라졌다. 치마·손목 재질·실제 플레이어는 유지했다.

## 이전 개량 한복

**[개량 한복 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/Silk/Toon/Hanbok/Modern/StarMage_Modern.prefab) · 옷선과 손목 전후 비교**. 이전 목깃·소매 보정본을 보존한 별도 로컬 사본이다. 실제 플레이어와 Blender 정본은 유지했다.

- 허리와 허벅지를 따라 내려가고 무릎 아래에서 퍼지도록 저고리·치마·고름·노리개를 조정했다. 기본 자세에서 높이 1.02m, 0.90m, 0.60m, 0.25m 주변 ±2.5cm 구간의 치마 좌우 폭은 각각 31.1→25.2cm, 37.0→33.0cm, 54.2→38.2cm, 75.6→61.1cm다.
- 팔과 손가락의 텍스처는 채도 보정을 거치고 사이의 단색 재질은 기존 붉은 색을 유지해 경계가 생겼다. 해당 슬롯만 전용 Wrist 재질로 교체했다. Blender에서 주변 피부 채도와 단색을 조명 없이 비교해 색 차이가 줄어든 것을 확인했다.
- Unity용 메시를 Blender에서 정지 렌더링했다. 파일 대조 시 저고리·치마·노리개 삼각형 반전 0, 인덱스와 본 가중치 유지, 치마 선택 좌표 11,317개 일치. Unity 셰이더 컴파일 중 MCP 연결이 끊겨 수정본의 Unity 임포트와 착용 화면, 천 물리와 동작 중 관통은 미검증이다. 특히 허벅지 충돌체가 옷을 밀어내는지 확인한다.

## 이전 목깃·소매 보정본

**[목깃·소매·치마 보정본](../../Assets/08.Models/Characters/Production/Player/Bom/Silk/Toon/Hanbok/Tailored/StarMage_Tailored.prefab) · 한복 전후 5구도**. 기존 한복 프리팹의 별도 Unity 사본이다. 실제 플레이어와 Blender 정본은 유지했다.

- 깃 앞을 최대 2.6cm 높이고 목 양옆을 좁혔다. 소매 끝을 기본 자세에서 약 4.9cm 당기고 손목 쪽에 섞인 Chest·UpperChest 가중치를 제거해 양쪽 아래팔을 따라가게 했다. 끝단 구간의 상하 폭은 16.2→14.6cm다.
- 그림자를 끈 화면에서도 치마 앞의 검은 틈이 남았다. 앞주름 안감을 최대 11mm 안쪽으로 물리고 겉감과의 간격을 늘렸다. 저고리와 치마의 lilToon 밝기 하한은 0.74로 올리고 그림자 강도는 각각 0.42와 0.46으로 낮췄다.
- 기본 자세에서 저고리와 치마의 삼각형 반전 0. Unity 재조회 60,544정점, 71,262삼각형, Magica Cloth 선택 위치와 치마 정점의 최대 차이 0, 고정 1,268개, 충돌체 6개, 지팡이 소스 2개. 목깃과 소매 · 앞주름 · 전신. 대기 자세에서 소매가 꺾이던 문제와 안감 돌출은 개선됐다. 손목의 피부색 경계와 가는 앞주름 선이 남는다. 월드 조명과 실제 동작 중 변형은 사용자 테스트 대기다.

## 이전 한복 피팅본

**[한복 피팅 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/Silk/Toon/Hanbok/StarMage_Hanbok.prefab) · Unity 대기 자세 전후 5구도**. 기존 툰 사본에서 저고리·치마·노리개 메시를 분리해 조정했다. 체형과 원본, 실제 플레이어 연결은 유지했다. Unity 전용 로컬 사본이며 Blender 정본에는 반영하지 않았다.

- 기존 색상 맵과 자수 UV를 유지하고 두 번째 UV에 별도 512×512 반복 직조 맵을 연결했다. 저고리와 고름은 넓고 약한 반사, 치마는 주름을 따라 보이는 명암과 더 옅은 꽃무늬로 조정했다. 원본 자수 해상도는 그대로다.
- 기본 자세에서 높이 0.90m, 0.60m, 0.25m 주변 ±2.5cm 구간의 치마 좌우 폭은 각각 42.1→37.0cm, 60.8→54.2cm, 81.5→75.6cm다. 오른쪽 소매의 x 0.50~0.63m 구간 상하 폭은 18.0→16.2cm다. 팔꿈치 주변 여유를 남기고 고름과 노리개를 새 옷 위치에 맞췄다.
- Unity 재조회 결과 71,262삼각형과 정점 60,544개 유지. Magica Cloth 선택 위치 11,317개와 치마 정점의 최대 차이 0, 고정 1,268개, 충돌체 6개, 지팡이 소스 2개다. 촬영 후 치마의 그림자 수신 강도를 0.55에서 0.15로 낮췄다. 최종 그림자, 소매와 팔꿈치, 달리기·공격 중 치마 관통은 사용자 테스트 대기다.

## 이전 툰 비교본

**[전용 lilToon 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/Silk/Toon/StarMage_Cloth_Toon.prefab) · 원화와 Unity 5구도 비교**. Silk 제작 정본과 아래 물리 작업본을 보존한 별도 로컬 사본이다. 기존 캐릭터와 별도로 등록했다.

- 얼굴은 눈가가 어두워지지 않도록 밝기 하한과 그림자 경계를 조정했다. 목과 손의 채도는 별도로 낮췄다. 갈색 머리는 Chestnut MatCap과 약한 발광으로 광택과 어두운 결을 조절했다. 저고리는 연녹색을 유지하고 치마 주름, 고름, 금속 장신구와 지팡이의 반사 강도를 구분했다.
- Unity에서 재질 17개 모두 lilToon, 기존 색상 맵 16개와 단색 슬롯 1개, 헤어 광택 맵, 치마 선택 데이터와 지팡이 제약 소스 2개를 확인했다. 프리팹 이름과 재질 참조를 제외한 직렬화 내용이 물리 작업본과 일치한다.
- 정면 · 역광 · 전신 · 후면. 대기 자세 정지 프리뷰다. 목과 얼굴의 색 차이, 야간 머리 광택, 월드 조명과 실제 TPS 동작은 사용자 검수 대기다. 아래 격리 Play 기록은 기존 Lit 작업본에 한정한다.

## 치마 물리와 연꽃 지팡이

**치마 물리와 지팡이는 [Silk 작업 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/Silk/StarMage_Cloth.prefab)에 적용했다.** 기존 Silk 정본과 실제 플레이어는 유지했다. 작업본은 같은 폴더의 읽기 가능한 SilkSkirt.asset, LotusStaff.fbx, 지팡이 재질과 텍스처 및 기존 Silk·Fine 의존 파일이 필요하다.

- 치마에 Magica Cloth 2 MeshCloth를 적용해 11,317정점 중 허리 1,268개를 고정했다. 양쪽 허벅지·종아리·발의 캡슐 6개와 Edge 방식으로 충돌한다.
- 착의 Blender의 연꽃 지팡이와 매듭을 함께 내보냈다. 파지 중심 앞뒤 12cm의 봉 굵기를 원래의 66%로 조정했다. Staff의 ParentConstraint에 오른손과 가슴을 순서대로 연결하고 WeaponSocketBinding을 지정했다. 기본 상태는 오른손이다.
- 격리 Play에서 별도 개체에 대기·달리기·방어·공격 클립을 재생했다. 12시점 기록은 클립, 표본 번호, 정규화 시간, 물리 활성 여부, 손 기준점 오차(m) 순이다. 전부 활성, 최대 오차 0.031mm 이내. 달리기 26.6%와 공격 50.2%에서 이전 다리 돌출은 보이지 않았다. 전체 표본에서 일부 근접 구도는 옷에 가렸다.
- 달리기 파지 확인. 방어에서 일부 손가락과 봉이 겹쳐 보인다. 연속 전환·급회전·회피 중 관통, 등 착탈, 실제 TPS 입력과 미술 품질은 사용자 테스트 대기다. 세션 시작 시 StarMage 생성 전 Terrain_1_4 나무 원본과 ID 표 불일치 오류가 있었다.

## 이전 Silk 제작 정본

Silk는 어깨·소매 보정 이전에 채택한 외형·리깅 원본이다. 당시 프리팹과 [Fine 재질과 텍스처](../../Assets/08.Models/Characters/Production/Player/Bom/Fine/)를 보존한다.

| 정본 채택 시점 파일 | SHA-256 |
|---|---|
| [Blender](../../ArtSource/StarMage/02_blender/StarMage_Silk_Humanoid.blend) | `02563F8CF916B841DAB9D41773F28C658A12ECD021757CE1625C2E7B6B8728DD` |
| [Unity FBX](../../Assets/08.Models/Characters/Runtime/Player/Bom/StarMage.fbx) | `A775BFE58FA766643246219EB74E1E3CD71662336658332EA413FB885AF54EBB` |
| [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/Silk/StarMage.prefab) | `E0ACF6498449E245E93796E331E27771368116D28F179B554DC88FFBF4D3356F` |

밑단 확대 및 4구도 비교. Fine에서 얼굴과 메시 형상을 유지하고 저고리 밑단과 고름의 UV 경계를 보정했다. [생성기](../../ArtSource/StarMage/02_blender/silk.py)는 정본 경로에 저장하므로 재현할 때는 출력 경로를 분리한다.

FBX 검사 통과. Unity 71,262삼각형 · 정점 60,544개, Humanoid 52본, 12스킨, 참조 누락 0. Unity 근접 프리뷰와 Blender 고정 구도로 확인했다. 연꽃 줄기 오른쪽에 옅은 색 차이가 남아 있다. 이번 검수는 정지 자세에 한정했다. 기존 치마 관통과 TPS 플레이 검증은 남아 있다.

## 이전 얼굴 복원본 Fine

**얼굴 복원본 Fine · 사용자 미술 검수 대기.** 원본·이전 감량본·복원본 15구도 · Blender(정리됨) · [Unity](../../Assets/08.Models/Characters/Production/Player/Bom/Fine/StarMage.prefab). 원본·Third·실제 플레이어 연결을 유지한 별도 로컬 사본이다. 아트 경로는 Git 제외 대상이다.

헤어 03 얼굴 24,433삼각형을 그대로 사용했다. 저장본 직접 대조에서 정점 위치·면 연결·법선·UV·가중치·재질 배정 일치. [생성기](../../ArtSource/StarMage/02_blender/fine.py)에서 동정·연꽃 자수·치마 앞주름의 정점을 보호하고 머리·의상 등은 고밀도 원본의 법선을 보간했다. 치마의 원본 정점에서 감량 표면까지 최대 거리 12.96 → 5.34mm. 얼굴 직접 대조는 근접 표면 거리 추정과 별개다.

활성 스킨 12개 71,262삼각형 / Unity 정점 60,721개. PC에서 얼굴 앞면 535×724 RGBA32, 나머지 색 텍스처 BC7, 이방성 4, 밉 바이어스 -0.25. 원본 색상 파일을 복사해 UV와 임포트 설정을 조정했다. 메모리와 실제 플레이 성능은 미측정. FBX 재반입 통과, Unity Humanoid 52본, 참조 누락 없음. 프리뷰에서 4동작 각 17시점의 8본 좌표 기록 일치. 근접 시 고름·소매 안감·치맛단에 일부 색 경계가 보인다. 기존 다리와 치마 관통, 무기 접촉, 천 물리 및 실제 TPS 플레이 검증은 남아 있다.

## 이전 1/3 감량본 Third

**헤어 03 대비 1/3 감량 후보 · 사용자 미술 검수 대기.** 전후 14구도 · Blender 사본(정리됨) · [Unity 사본](../../Assets/08.Models/Characters/Production/Player/Bom/Third/StarMage.prefab). 원본과 플레이어 연결은 유지했다. Git 제외 경로의 로컬 자료다.

무기·별도 도구 제외, 활성 스킨 기준. 헤어 03 214,257삼각형 / Unity 정점 190,379개에서 55,627삼각형 / 62,128개로 줄였다. Raon은 135,280삼각형 / 87,846개다. [생성기](../../ArtSource/StarMage/02_blender/third.py)에서 부위별 감량 후 원본 UV를 참조해 옷감 색을 보정하고 치마 앞쪽 정점을 보호했다. 기존 재질에 노멀 맵이 없어 Unity 사본의 탄젠트 생성을 껐다. 노멀 맵 추가 시 재설정 및 정점 재측정 필요.

FBX 재반입에서 정점당 최대 4가중치, 면적 0과 법선 이상 없음. Unity Humanoid 52본, 12스킨, 참조 누락 0. 프리뷰에서 대기·달리기·방어·공격 각 17시점의 8개 본 좌표 기록 일치. 정지 교차에서 머리와 저고리 교차 0쌍. 근접 시 옷깃·소매·치마에 색 경계와 각짐이 남는다. 기존 동작 중 다리와 치마 관통은 해결 판정 보류. 무기 접촉, 천 물리와 실제 TPS 플레이는 미검증.

## 이전 헤어 03

**헤어 03 · 사용자 미술 검수 대기.** 표시 부위 6구도 전후 및 Unity 캡처 · 리깅 Blender(정리됨) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage.prefab). 헤어 02의 등 쪽에서 교차하던 가닥을 다시 만들고, 관자머리의 삼각형 틈을 채우고 핀 위쪽 법선을 완화했다. 기존 헤어 텍스처 유지. 보존 검사에서 가시 메시 12개 중 헤어만 달라졌다. 정지 교차 검사에서 저고리와 머리 교차 0쌍. FBX 재반입 면적 0과 법선 이상 없음. Unity 52본, 12스킨, 참조 누락 0개. 헤어 49,406→51,846삼각형, 전체 214,257삼각형. Unity 근접 정지 캡처에서 등 쪽 가닥 사이에 밝은 결이 일부 보인다. 실제 동작·물리 미검증.

[생성기](../../ArtSource/StarMage/02_blender/hair03.py) → rig.py 및 check_fbx.py에 각각 `-- --hair03` → [보존 확인](../../ArtSource/StarMage/02_blender/check_hair03.py). export_hair03의 StarMage.fbx만 기존 경로에 반영했다. 프리뷰 · 이전 FBX.

## 이전 헤어 02 후보

**헤어 02 · 사용자 미술 검수 대기.** 6구도 전후와 Unity 캡처 · 리깅 Blender(정리됨) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage.prefab). 리본 아래 중앙·양옆·아래쪽의 꺾인 다발과 고름·자수 앞쪽의 두 가닥을 다시 만들었다. 기존 헤어 텍스처에서 색을 가져왔다. 이전 리깅본과 대조에서 헤어 외 11개 메시의 정점·가중치·UV·면·법선 일치. 정지 교차 머리와 저고리 0쌍. FBX 검사 이상 법선·면적 0인 면 없음. Unity 52본과 스킨 12개 정상, 헤어 42,269→49,406삼각형, 전체 211,817삼각형. Unity 프리뷰는 Blender보다 어둡다. 이번 수정은 정지 자세만 확인했으며 동작·물리는 미검증이다.

[헤어 생성](../../ArtSource/StarMage/02_blender/hair02.py) → rig.py와 check_fbx.py 각각 Blender 인자 `-- --hair02` → [보존 검사](../../ArtSource/StarMage/02_blender/check_hair02.py) 순으로 진행한다. export_hair02/StarMage.fbx만 기존 FBX 경로에 반영하고 메타와 재질은 유지한다. 재임포트 · 프리뷰 · 이전 FBX.

## 저고리·뒷머리 1차 후보

**저고리·뒷머리 수정본 · 사용자 미술 검수 대기.** 근접 전후와 Unity 화면 · 조형(정리됨) · 리깅(정리됨) · [저고리 원단](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage_Silk.png) · [검수 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage.prefab). [제작 스크립트](../../ArtSource/StarMage/02_blender/polish.py)에서 겨드랑이의 무·법선을 조정하고 저고리의 오염된 부분을 별도 UV에 다시 구웠다. 뒷머리는 겉가닥 5개와 국소 법선 보정으로 끊긴 윤곽을 이었다. 저고리 2048×4096, 전체 204,680삼각형(+3,916). 기존 3단계 정본과 이전 Blender 사본은 유지했다.

재현은 polish.py → rig.py → check_fbx.py 순서로 진행한다. 02_blender/export의 FBX와 원단만 Unity 모델 폴더에 복사한 뒤 재임포트 → 근접 → 동작 순으로 확인한다. FBX 검사에서 면적 0과 비정상 법선 0건. Unity Humanoid 52본, 스킨 12개, 바인드·재질 참조 누락 0개. 정지 자세에서 머리와 저고리 교차 0쌍, 깃과 피부 112쌍은 유지된다. Unity 확대 시 어깨선에 미세한 음영이 남는다.

**별도 문제** 달리기 4/16과 공격 8/16에서 다리가 치마를 관통한다. 이전 후보와 정점·웨이트 대조에서 저고리·모발만 달라졌고 지팡이 4종의 좌표 표본은 이전 68개와 같다. 치마 변형 원인은 별도 진단 대상이며 실제 TPS·물리 검증은 미수행이다.

## 이전 6단계 후보

**6단계 Unity 검수 후보 · 사용자 테스트 대기.** 동작·조형 비교 · 리깅 Blender(정리됨) · [FBX](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage.fbx) · [Unity 프리팹](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage.prefab) · [프리팹 메타](../../Assets/08.Models/Characters/Production/Player/Bom/StarMage.prefab.meta). 3단계 정본 해시 유지. 모델과 작업 원본은 로컬 Git 제외 경로다. 기존 플레이어·스폰 설정은 유지했다.

리그 생성 → FBX 재반입 검사 → Unity MCP 아바타 → 재질과 프리팹. 텍스처 12개, URP Lit 재질 15개. Blender 원본의 피부 정점색 혼합은 Unity에서 단순화했다. 정점당 최대 4본, 합 오차 0.00000005 미만. Unity Avatar 유효, Human 52본, humanScale 0.944484, 스킨 12개, 정점 188,218개, 삼각형 200,764개. 바인드 수 불일치와 본·재질 참조 누락 0건. 루트 모션 꺼짐.

지팡이 비교 절차 · 동작과 좌표 · 카타나 추가 비교. Unity 프리뷰에서 Arin과 동일한 지팡이 대기·달리기·방어·공격 및 카타나 4종을 각각 17시점씩 평가했다. 두 모델의 머리·양손·발·무릎 좌표를 골반 기준으로 옮기고 각 humanScale로 나눈 뒤 거리 차이가 가장 큰 표본은 지팡이 방어 12/16 오른손(0.1642). 체형과 자세 차이를 포함하며 파지 오차를 뜻하지 않는다. 지팡이 비교는 양쪽 무기를 숨겼다. 장비·실행 MotionSet은 미지정이다.

검수할 곳은 겨드랑이 무 경계와 검은 점, 목깃 접촉, 달리기 후면 치맛단과 발 노출, 방어 오른손, 피부와 모발 색감이다. 지팡이 장착·파지, 천·모발 물리, IK와 전환, 실시간 TPS 및 성능 검증은 미수행이다. 검수 후보를 3단계 정본에 덮어쓰지 않았다.

5단계 국소 리토폴로지(정리됨) · 부위별 면 수 · 사선. 양쪽 무의 곡면을 다시 짜고 신발·리본·핀·노리개를 감량했다. 삼각형 214,914→200,764개, 머리와 저고리 0쌍. 사선에서 무 경계와 검은 점, 착의 피부와 깃 112쌍이 남는다. 성능은 미측정.

4단계 조형 02(정리됨) · 검사 · 사선. 뒷목과 깃 85→0, 머리와 저고리 131→4, 착의 피부와 깃 161→112쌍. 겨드랑이 틈은 면 흐름 수정 대상으로 이관. 01과 정본은 보존했다.

**4단계 조형 01 · 사용자 미술 검수 대기.** Blender 후보(정리됨) · 동일 조명 8개 구도 전후 · [원화](../../ArtSource/StarMage/00_reference/r002/face.png) · [생성 스크립트](../../ArtSource/StarMage/02_blender/detail.py) · 검사 기록. 3단계 정본과 GLB 해시 유지. Blender 5.2 백그라운드에서 스크립트를 실행하면 후보를 덮어쓴다. 기준 컷도 다시 찍을 때는 스크립트 인자로 `-- --baseline`을 준다.

눈꼬리·콧등·입꼬리·턱선은 최대 1.61mm 이내로 조정했다. 옆머리는 연결된 가닥별로 깃 앞으로 넘기고 뒷머리는 어깨 뒤로 옮겼다. 착의용 어깨·팔꿈치·손가락 표면, 목깃과 안감, 겨드랑이와 치마 주름을 다듬고 핀·귀걸이·노리개 위치와 피부·모발·직물 색조 및 광택을 조정했다. 완전한 피부와 숨긴 무기 메시, UV, 면 인덱스, 내장 이미지 보존. 재개방 후 가시 메시 12개에서 면적 0과 비정상 코너 법선 0건.

정지 T포즈 교차 삼각형 쌍은 머리와 저고리 1,824→131, 착의 피부와 저고리 507→161(전완 304→0), 얼굴 메시 뒷목과 깃 132→85, 노리개와 치마 23→0. 핀과 모발은 부착부 포함 797쌍이 남는다. 다음 수정은 사선 상반신의 겨드랑이 검은 틈과 뒤쪽 목깃, 측면의 머리끝 간격을 우선한다. 손가락 분리와 치마 주름의 깊은 음영도 추가 검수 대상이다. 정지 화면만 확인했고 동작 중 최악 프레임, 리토폴로지·리깅·Unity 검증은 미수행이다.

## 3단계 정본

2026-12-21 사용자 지정에 따라 [한복 착의 T포즈 Blender](../../ArtSource/StarMage/02_blender/StarMage_TPose_Dressed.blend)를 **StarMage 의상 조립 단계의 작업 정본**으로 확정했다. 의상 조립 당시의 기준으로 보존한다. 후속 작업은 상단의 Silk 정본을 따른다. 착의 GLB는 외형 비교본이며 정면과 사선을 변경 전 기준으로 사용한다. 원본은 Git 추적 밖에 있다. 아직 Unity 소비 프리팹은 지정되지 않았다.

| 정본 채택 시점 파일 | SHA-256 |
|---|---|
| StarMage_TPose_Dressed.blend | `02eb0cc872b70f072415533f601a61bb8c7fd02d35c62c1e39132462f185f32d` |
| StarMage_TPose_Dressed.glb | `6bfbe33f6d8423943299190352dd465e0f3425d0d28079e0f858a1047c96bf7d` |

한복 착의 검수 · [착의 Blender](../../ArtSource/StarMage/02_blender/StarMage_TPose_Dressed.blend) · 착의 GLB. 손 정렬을 마친 T포즈에 저고리와 고름, 치마, 노리개, 버선·꽃신, 머리 장식과 귀걸이를 맞췄다. 완전한 피부는 숨겨 보존하고 착의용 사본에서 가려지는 몸통과 발을 일부 제외했다. 지팡이와 매듭은 Blender에서 숨기고 착의 GLB에서 제외했다.

[조립 스크립트](../../ArtSource/StarMage/02_blender/dress.py)와 검사 기록. `-- final` 실행 시 정본과 같은 경로에 저장되므로 재현은 별도 사본에서 진행한다. 장면 재개방과 12메시 214,914삼각형 GLB 재반입 통과. 법선 이상과 면적 0인 면은 0건이다. 착의 피부와 치마·양쪽 신발의 교차는 0쌍이고 저고리와는 목깃 주변 203쌍, 안감과 전완 304쌍이 겹친다. 겨드랑이 주름과 머리카락·옷의 접촉은 추가 검수 대상이다. 정지 조립본의 정본 지정과 별개로 동작 중 외형은 미검증이다. 리깅·무기 파지·Unity 모션 검증은 미수행.

## 의상 조립에 사용한 기본 조형

손 정렬 전후 · [손 정렬 단계 재생성](../../ArtSource/StarMage/02_blender/align_hand.py) · 기본 조형 GLB. [Unity T-Stance](https://unity.com/blog/engine-platform/mecanim-humanoids)를 참고해 전완 끝에서 양손의 회전과 손가락 처짐을 조정했다. [단면 측정 및 조정](../../ArtSource/StarMage/02_blender/align_hand.py) · 재반입 검사. 손바닥 가로 단면의 기울기 절댓값은 약 27.5°에서 0.17°, 검지와 중지의 길이 방향 기울기는 각각 12.79°에서 0.65°, 13.56°에서 0.51°로 줄었다. 정지 메시 단면 추정값이며 본 각도는 미측정이다. Blender 재개방과 GLB 재반입 통과. 리깅·Unity 검증 미수행.

## 손목 봉합과 코 보정 단계

동양풍 20세 마법사의 기본 조형 T포즈와 손목·코 비교 · Blender(정리됨) · GLB(정리됨). 손과 팔을 한 메시로 봉합하고 손등이 위를 향하게 했다. 위팔과 전완의 굵기를 조정하고 콧대와 코끝을 높였다. 사용자 미술 검수 대기. 착의본은 이전 자세이며 새 자세의 의상 피팅·리깅·Unity 검증은 미수행.

[제작 스크립트](../../ArtSource/StarMage/02_blender/tpose.py)와 검사 기록. Blender 5.2에서 장면 재개방과 GLB 재반입 통과. 3메시 141,170삼각형. 손목 봉합선의 비다양체 모서리와 재반입 법선 이상·면적 0인 면은 각 0건이다. 손목은 정점색을 사용하며 Unity 재질 적용 시 같은 색상인지 확인해야 한다.

## 이전 기본 조형과 착의 비교본

동양풍 20세 여성 마법사의 의상 없는 기본 조형과 원화 비교를 먼저 검수한다. [기본 조형 재생성](../../ArtSource/StarMage/02_blender/refine.py) · 전신 GLB · 몸체 단독 GLB. 기본 장면은 머리·얼굴·양손·맨발 몸체를 표시하며 의상과 장비는 숨겼다.

BlackPlum의 단순화 방식을 참고해 가슴과 외음부의 외곽 굴곡을 몸체의 국소 분할과 정점색으로 표현했다. 배꼽 위 음영과 손목 단면을 보정했다. 원화의 둥근 갈색 눈과 미소는 얼굴 곡면에 투영한 고정 표정이다. 착의 장면(정리됨)과 착의 GLB(정리됨)는 별도 비교본이다. 머리 장식과 치마 앞주름도 조정했다.

[제작 스크립트](../../ArtSource/StarMage/02_blender/refine.py)는 Blender 5.2 백그라운드에서 `-- final`로 실행한다. 검사 기록에 장면 재개방과 GLB 재반입 결과를 남겼다. 손목 색 경계·헤어 틈·치마 옆주름은 사용자 미술 검수 대기. 리깅·실제 파지·물리·Unity 모션 관통 검사는 미수행.

[Adult형 조립 스크립트](../../ArtSource/StarMage/02_blender/adult.py)로 초기 조립본을 다시 만들 수 있다.

## Adult형 피부와 착의 조정

[피부 분리 기준](../../.claude/skills/uplayground-character-production/references/production.md#성인용-스킨과-의상-분리)과 [대검사](moon-oracle.md)·[창술사](red-lancer.md)의 r02를 대조했다. 새 그림 생성은 안전 필터로 중단됐다. 이후 [창술사 Tripo 몸체](../../ArtSource/RedLancer/Modular/01_tripo/body.glb)와 생성 기록을 확인해 추가 전송·생성 없이 [마법사 전용 사본](../../ArtSource/StarMage/02_blender/adult.py)을 제작했다. 초기 r002 장면은 [조립 스크립트](../../ArtSource/StarMage/02_blender/assemble.py)로 재생성할 수 있다.

피팅복 몸체를 새 장면에서 제외하고 목·어깨·팔·다리와 피부색을 맞췄다. 저고리·치마·앞머리·꽃신을 조정하고 손목 끝을 좁혔다. Blender의 숨긴 Adult 기본 피부에는 맨발까지 들어 있고 착의 사본에서만 버선에 덮인 발을 제외했다. 머리와 손은 별도 메시다.

- 기본 피부 정면 · 왼쪽 · 후면 · 오른쪽 · 목과 손목 연결 · 연결 측면
- 착의 정면 · 사선 · 후면. 초기 팔꿈치 갈라짐과 가슴·뒤꿈치 관통을 조정했다. 손목 경계와 팔의 미세한 음영, 치마 앞주름의 검은 선과 헤어 틈은 추가 미술 검수 대상이다.
- 검사 기록. 원화 4장과 원본 해시 확인, 저장 후 정점·인덱스·UV·텍스처 비교, GLB 재반입 통과. 기본 피부 37,638삼각형, 착의 16메시 258,700삼각형. normal_checks는 짧은 정점 법선·면적 0인 면·짧은 코너 법선 순으로 모두 0건이다. Blender 17,726,568바이트, 착의 14,085,876바이트, 피부 2,925,456바이트와 검수 PNG 9장 6,635,173바이트를 보존하고 중간 검사 PNG 4장을 정리했다.

## Blender 정지 조립

[조립 스크립트](../../ArtSource/StarMage/02_blender/assemble.py)를 Blender 5.2.2 백그라운드에서 실행했다. 재현 인자는 `-- final`이다. 키는 머리 묶음까지 약 1.73m로 가정했다. 체형은 숨긴 기준이고 양손·귀걸이·꽃신은 반대편을 대칭 복제했다. 원본 두상과 저고리는 숨겨 두고 사본에서 목 아래를 옷깃 안으로 연장하고 고름을 치마 앞으로 옮겼다. 지팡이는 열린 손 옆에 독립 배치하고 술 고리를 금속 가지에 맞춰 본체에 종속시켰다.

검수 컷은 전신 정면, 사선, 장비를 숨긴 측면, 후면, 얼굴 정면, 얼굴 사선, 지팡이다. 첫 조립의 두피 노출과 눈 가림을 위치·배율로 고쳤다. 사선에서는 원화보다 눈꼬리가 진하고 앞머리 끝이 뜬다.

검사 기록에 입력 49장·원본 GLB 13개 해시 대조, 저장 후 다시 연 장면의 정점·인덱스·UV·내장 이미지 일치, GLB 재반입 메시 15개·삼각형 235,954개·좌표 유한성 검사를 남겼다. 조립본 15,052,342바이트, 비교본 11,181,152바이트, 최종 렌더 7장 6,594,218바이트를 보존했다. 중간 확인용 PNG 7장은 정리했다.

## Tripo 생성

사용자가 개인 Tripo Studio 외부 전송을 승인한 뒤 [제출본 49장](../../ArtSource/StarMage/00_reference/submit/)으로 Nexus v2 표준 텍스처 모델 13종을 생성했다. [부위별 생성 설정·작업 ID·원본 해시](../../ArtSource/StarMage/01_tripo/generation.json)에 생성과 GLB 내보내기 성공을 기록했다. 원본 13개(6,317,832바이트)는 재조립용으로 보존한다. 별도 임시 파일 없음.

## Tripo 입력 준비

[기존 방향별 PNG 45장](../../ArtSource/StarMage/00_reference/r002/parts/views/) 중 지팡이 4장을 [본체와 매듭 분리본](../../ArtSource/StarMage/00_reference/r002/parts/staff-split/) 8장으로 대체했다. [정렬 스크립트](../../ArtSource/StarMage/prepare.py)로 비율을 유지하고 부위별 같은 크기의 정사각형에 배치했다. 리본·핀·귀걸이 3면씩과 나머지 10종 4면씩이다. [입력 목록](../../ArtSource/StarMage/00_reference/submit/inputs.json)과 실제 SHA-256, PNG 열기, 부위별 크기 일치 검사를 통과했다. 제출본 7,564,089바이트를 재사용용으로 보존하고 별도 임시 파일은 없다.

## 지팡이 추가 분리

[본체 4면도](../../ArtSource/StarMage/00_reference/r002/parts/staff-split/staff-main.png)에서 매듭과 술을 지워 기존 측면의 부착 높이 차이를 없앴다. [매듭 4면도](../../ArtSource/StarMage/00_reference/r002/parts/staff-split/staff-knot.png)는 위쪽 고리부터 진주와 술까지 한 부품으로 그렸다. 연결 고리는 분리 조립을 위해 확대 해석했다. 두 시트의 축척은 다르므로 조립할 때 기존 정면의 금색 받침 오른쪽 가지와 술 길이를 기준으로 삼는다.

[입력 순서·지시문·분할 좌표](../../ArtSource/StarMage/00_reference/r002/parts/staff-split/prompts.json)를 기록했다. 네 방향의 본체와 매듭을 육안 대조하고 방향별 8장 재개방, 크기와 좌우 절단 경계 검사를 통과했다. 시트와 분할본 10장(2,952,079바이트)을 보존한다. 정리할 임시 파일 없음.

## 부위별 원화 분리

기준은 [얼굴](../../ArtSource/StarMage/00_reference/r002/parts/../face.png), [전신](../../ArtSource/StarMage/00_reference/r002/parts/../full.png), [4면도](../../ArtSource/StarMage/00_reference/r002/parts/../sheet.png), [지팡이 상세도](../../ArtSource/StarMage/00_reference/r002/parts/../staff.png)다. [ImageGen 입력 순서와 지시문](../../ArtSource/StarMage/00_reference/r002/parts/prompts.json)에 분할 좌표도 기록했다.

[두상](../../ArtSource/StarMage/00_reference/r002/parts/face.png) · [헤어](../../ArtSource/StarMage/00_reference/r002/parts/hair.png) · [체형](../../ArtSource/StarMage/00_reference/r002/parts/body.png) · [왼손](../../ArtSource/StarMage/00_reference/r002/parts/hand.png) · [파지](../../ArtSource/StarMage/00_reference/r002/parts/grip.png) · [저고리](../../ArtSource/StarMage/00_reference/r002/parts/jeogori.png) · [치마](../../ArtSource/StarMage/00_reference/r002/parts/skirt.png) · [꽃신](../../ArtSource/StarMage/00_reference/r002/parts/footwear.png) · [머리장식](../../ArtSource/StarMage/00_reference/r002/parts/ornaments.png) · [노리개](../../ArtSource/StarMage/00_reference/r002/parts/norigae.png) · [지팡이초안](../../ArtSource/StarMage/00_reference/r002/parts/draft.png) · [지팡이](../../ArtSource/StarMage/00_reference/r002/parts/staff.png)

- 두상과 헤어는 눈매와 반묶음 위치를 원화에 맞춰 조립한다. 체형은 가려진 부분을 추정한 비율 참고용이다. 저고리 소매의 늘어짐과 치마 폭은 착의 시 전신 원화를 우선한다.
- 손은 지시와 달리 왼손으로 나왔다. 손등·엄지 쪽·손바닥·새끼손가락 쪽 순이다. 파지 그림은 왼손 손등과 오른손 손바닥으로 구분하며 같은 손의 다면 입력에서 제외했다.
- 리본·핀·귀걸이는 각각 3방향이다. 나머지 일반 4면은 정면·화면 왼쪽·후면·화면 오른쪽 순이다. 지팡이 초안은 물결 제거 전 입력으로만 보존한다. 수정본의 두 번째 면에서 술이 낮아 매듭 높이는 정면을 따른다.
- 시트 12장(11,212,149바이트)과 무손실 분할본 45장(10,254,529바이트)을 보존한다. 분할 경계의 어두운 픽셀 검사와 PNG 재개방·크기 검사를 통과했다. 여백과 중심축은 아직 통일하지 않았다. 별도 정리 대상 없음.

## 원화 비교

사용자가 요청한 18~22세의 부드러운 눈매를 둥근 갈색 눈과 완만한 눈썹으로 표현했다. 정면과 사선에서 왼쪽 연꽃 핀과 반묶음 방향을 확인했다. 전신은 역광으로 얼굴이 밝아져 눈매와 피부색은 얼굴 쌍을 기준으로 삼는다. 넓은 소매와 지팡이가 겹쳐 4면도에서는 장비를 분리한다.

이전 서양풍 r001은 [얼굴](../../ArtSource/StarMage/00_reference/r001/face.png)과 [전신](../../ArtSource/StarMage/00_reference/r001/full.png)을 비교용으로 보존한다. StarMage는 초기 폴더명이다. 정리할 임시 파일 없음.

## 전신과 장비 분리

전신 4면도는 1774×887로 정면, 화면 왼쪽을 보는 측면, 후면, 반대 측면 순이다. 정수리와 발바닥 높이, 왼쪽 연꽃 핀과 노리개의 방향을 육안 대조했다. 후면 리본과 머리 흐름은 원화에서 보이지 않아 새로 해석했다. 측면에서 손가락이 겹쳐 개별 손가락 조형은 별도 확인이 필요하다.

지팡이는 전체 비율과 상단 정면, 연꽃 윗면, 하단 금속 장식을 분리했다. 물결은 마법 효과로 구분한다. 윗면은 꽃잎 배치 참고용이며 매듭 부착 위치는 정면 확대도를 따른다. 두 시트 모두 모델링 참고용으로 보존한다. 정리할 임시 파일 없음.

## ImageGen 입력과 지시문 원문

### r002 전신 4면도 (face.png, full.png 순)

> Create a production character turnaround sheet in a WIDE 2:1 landscape canvas on solid pure white. Exactly FOUR complete full-length orthographic drawings in one horizontal row of the SAME Korean young adult woman mage from these two references. Reference 1 locks her face and hair. Reference 2 locks her full body and clothing. Maintain their elegant Korean anime line art and refined soft cel shading. Order left to right: direct FRONT looking at camera, strict 90 degree PROFILE nose pointing to screen LEFT, straight BACK showing the back of head, strict 90 degree PROFILE nose pointing to screen RIGHT. Absolutely no 3/4. All four stand straight at rest in the same neutral low A pose, arms slightly apart and down, wrists straight, relaxed empty hands with five fingers, parallel feet slightly apart, weight balanced. Same scale, same crown, shoulder, waist, hem and sole heights. Full crowns and both shoes in frame with white clearance, clear space between all silhouettes. No staff, no objects in hands, no VFX or scenery, no text, no lines, no decorative framing.
> Her gentle round brown eyes, kind smile, wispy bangs, long wavy chestnut half up hair falling naturally to waist, pale celadon bow with two tails at crown, jade earrings. Lotus pin ONLY on her anatomical LEFT temple (viewer right in front, visible on the left-facing profile, hidden on the right-facing profile). Match the exact pale sage short jeogori with curved white crossed collar, ivory lotus embroidery on her left chest, apricot goreum tie, long wide hanging curved sleeves with ivory embroidered cuffs; ivory high waistband, single jade disc peach tassel norigae at her LEFT front waist only. No front ornaments on back. Layered flowing pleated ankle length chima with ivory top blending into muted jade green hem, detailed cream lotus blossoms and fine gold water ripple embroidery continuing around entire hem, ivory underskirt. White beoseon socks and embroidered green Korean floral shoes visible. No wind, no dramatic lighting. Keep her original adult proportions.

### r002 지팡이 (full.png)

> Create a high-end Korean fantasy RPG prop design sheet for ONLY the magic staff held at screen left in the reference. Remove the woman and scenery entirely. Portrait 2:3 pure white background. Match the reference's elegant thin colored outlines, hand-painted cel shading and subtle materials. Precise clean art for a 3D modeler. On left third a single FULL LENGTH perfectly upright straight staff, tip to toe with margins. A very long slender smooth dark brown polished wooden cylindrical shaft, uninterrupted comfortable grip, gold engraved short cylinder ferrule with slightly flared foot as original. Crown about 14% of staff width relative to total height. Three curving aged gold stems like curling lotus leaves form an open cradle for a blooming translucent pale celadon carved jade lotus with two concentric layers of pointed petals, a luminous ivory spherical pearl floating right above center of bloom. One salmon peach Korean ornamental knot with tiny pearl and one long silk tassel hangs from a loop on viewer right below the lotus, exactly like reference. Render a very delicate mint wisp around pearl only on the full view. On the right two thirds show the exact SAME crown in a beautiful large enlarged straight front elevation including the entire suspended tassel, without magic effects, then below the closeup a smaller directly overhead plan view of the same lotus showing radial petals and central pearl, and a close detail of the bottom golden ferrule. Keep every detail consistent between views. Generous negative space between objects. NO text, no symbols, no ruler, no characters, no hands, no callout lines or frames.

### 얼굴과 전신 원화

각 버전은 [공통 화풍 그림](../../.claude/skills/uplayground-character-production/assets/illustration.png) 한 장을 얼굴 입력으로, 해당 버전 얼굴 한 장을 전신 입력으로 사용했다.

### r001 얼굴

> Redesign this paired portrait illustration into an original adult woman staff mage, a celestial navigator aged 26. Keep the exact reference art direction, framing, size, light grey backdrop, upper left daylight, delicate tapered colored lines, beautifully controlled planar anime shadows and matte skin. LEFT exact front, RIGHT matching 3/4 turned toward viewer left, same woman, both complete crowns visible, bust length. Give her discerning calm almond-shaped luminous sea-green eyes, a subtle knowing smile, warm ivory skin. Distinctive pale silver ash-blonde hair with cool shadow planes, off-center swept fringe exposing a triangle of forehead, thick softly waved collarbone bob, one slender braid tucked behind her LEFT ear. On her anatomical left temple (image right in both views) a brushed gold open orbital ring hair clip holding a four pointed north star. Long slim teal crystal drop earrings. Deep midnight petrol blue short shoulder mantle with a sculpted standing collar, ivory high-neck silk underlayer and brushed gold compass clasp with a teal gem. Restrained tailoring. No hat. No staff in these face closeups. No text, no dividing line.

### r001 전신

> Expand the woman from this portrait reference into a single exquisite full-body heroic character illustration, vertical 2:3. One adult woman celestial navigator wizard wielding a tall magic staff. Preserve exactly her face, knowing quiet smile, sea green eyes, silver wavy bob, left braid, orbital star clip, earrings and compass brooch, high collar, mantle, same polished delicate anime drawing and crisp planar shading. Pose in slight three quarter toward viewer left, gazing at the viewer. Confident elegant contrapposto, one boot forward. Her RIGHT hand visibly grips the upright slender midnight lacquer staff at waist level on viewer LEFT well apart from body. Entire staff from brass foot on ground to just above her crown, a spectacular open brass astrolabe with two tilted thin intersecting rings cradling a floating long faceted luminous turquoise crystal north star, delicate pinpoint glints. Her other hand relaxed palm up tracing a tiny fine golden constellation. Tailored midnight blue cropped shoulder cape over ivory high neck blouse with billowing sleeves gathered into fitted dark cuffs, shaped navy waist cincher with narrow brown leather belt, brass buckle and small chart case, flared pleated short navy skirt over opaque dark tights, elegant lace-up tall leather travel boots low heels. Long split robe tails from waist flowing to viewer right, teal satin lining, sparse fine gold star map embroidery just at hem. No hat. Clearly readable silhouette, adult 7.5 heads tall. Entire figure and staff uncropped, generous margin above and beneath feet. Soft pale mist grey background with faint oversized celestial chart arcs and subtle ground shadow. No words, no borders, no inset views.

### r002 얼굴

> Reinterpret the paired portrait in this exact polished Korean anime RPG art style as a DIFFERENT character, an East Asian female magic staff wielder aged 20, a gentle young Korean fantasy mage. Highest priority: soft, kind open rounded doe eyes, slightly downturned outer corners LOWER than inner corners, no cat eye or wing tips, soft thin brown lashes, generous round warm honey brown irises, relaxed gently curved brows, soft full cheeks with a small round chin. Innocent warm close-lipped smile. Youthful young adult. Dark chestnut silky hair half up tied by a pale jade silk ribbon, long softly waving locks, airy wispy see-through bangs softly framing her brows, a small translucent celadon carved lotus hairpin with short pearl dangles above her LEFT ear (screen right on both views). Tiny jade drop earrings. Korean historical fantasy hanbok: pale celadon jeogori, crisp curved white dongjeong collar and pale apricot goreum ribbon, subtle ivory lotus needlework. Gentle spring morning colors. Preserve the reference's fine tapered colored linework, cel shading and quiet highlights, matte skin. Left exact front, right matching three quarter facing viewer left, same eye height and same scale, both complete hair crowns with space above on soft light gray background, bust length. No text or staff in these face studies.

### r002 전신

> Create one exquisite vertical 2:3 full body character key illustration of this exact 20 year old Korean fantasy staff mage from the portrait, from head to both shoes, including entire staff, one figure only. Preserve her especially soft rounded gentle puppy eyes with warm honey brown irises, youthful soft cheeks, tender smile, wispy bangs, chestnut half-up long hair to her waist, pale green ribbon and jade lotus hairpin at her left temple, earrings, celadon jeogori, white dongjeong, peach goreum tie and lotus embroidery, same delicate polished anime art direction. She stands facing almost front with one foot stepping forward, gentle breeze to screen right. Her right hand on viewer LEFT firmly holds a tall straight dark brown lacquered wooden magic staff upright clear of body from gold ferrule on the ground to above her head. A gorgeous translucent carved pale jade lotus blooms at its top from elegant antique gold stems cupping a levitating glowing pearl with a looping wisp of mint water, one apricot Korean knot tassel hanging beneath. Her left hand raised palm up conjuring a small magical floating water lotus with a few luminous droplets. Graceful curved sweeping Korean sleeves with ivory cuffs, high waisted layered pleated Korean chima, mist ivory fading into rich deep jade green at lower hem, fine golden water ripple embroidery and lotus petals, a peach and jade norigae at waistband. Skirt sways at lower calf revealing ivory beoseon and embroidered celadon Korean flower shoes with upturned tips. Slender adult natural proportions. Light airy pale grey ivory background with very faint ink wash mountains, a few loose petals, shallow water rippling under shoes. Clean readable silhouette, clear margins, soft upper left light, crisp subtle outlines and luminous cel shadows. No text, no panels.
