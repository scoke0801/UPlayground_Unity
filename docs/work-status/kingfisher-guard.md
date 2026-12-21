# 중앙마을 출신 검과 방패 캐릭터

[사용자 채택 전신 정본 r002](../../ArtSource/KingfisherGuard/00_reference/r002/full.png)는 사용자 첨부 1번만 참조해 외곽선과 셀 명암을 강화했다. 부유한 중앙마을 출신을 비단 상인 가문의 딸로 해석했다. 붉은 비단과 옥 장신구, 검 가드와 원형 방패의 은행잎 문양은 정본의 특징이다. [생성 지시문](../../ArtSource/KingfisherGuard/00_reference/r002/prompt.txt)
정본 SHA-256은 507337866CA33C8775F37F2D6CC6140918E0AAC4EA3F0370C3F2DE67938FAF0A.

## 장비 포함 최적화·재질 r14 · 사용자 채택 작업 정본

2026-12-21 사용자 채택. 이후 리깅과 Unity 작업은 아래 r14 Blender 파일의 사본에서 시작한다. 전신 원화 r002, 몸체 r09, 감량 전 장비 조립 r12는 각 단계의 정본으로 보존한다. r13은 경량화 비교본이다. 이번 채택 범위는 Blender 외형과 재질까지다.

[같은 구도 비교 18쌍과 부위별 검사표](../../ArtSource/KingfisherGuard/Modular/04_review/finish-r14/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Finish_r14.blend) · [검사 기록](../../ArtSource/KingfisherGuard/Modular/04_review/finish-r14/audit.json) · [맵 베이크](../../ArtSource/KingfisherGuard/Modular/02_blender/bake14.py) · [법선과 재질 적용 및 재개방 검사](../../ArtSource/KingfisherGuard/Modular/02_blender/finish14.py)

r13의 24개 메시를 그대로 사용했다. 표시 76,766삼각형, 가려진 부분 포함 79,743삼각형이다. 재개방 뒤 정점과 삼각형 순서, 배치, UV, 손 셰이프 키 일치. 정지 자세의 몸체·의상·장비 간 검사와 검·방패 간 검사에서 교차 0건, 양쪽 신발 바닥 높이 0이다. SHA-256은 `55700ab877b559f107d9c28dc631c81cfe23e83223c1dbec5c2aaafa1ebf4645`이다.

면 사이 각도 45° 미만에서 끝점 법선 차이가 15°를 넘는 쌍을 집계했다. 두 면 공유 모서리는 724→24건으로 남은 것은 모두 검날이다. 평면 음영을 쓰는 폴리곤은 1,237→34개다. 세 면 이상이 만나는 모서리는 모든 면 쌍을 따로 계산해 525→457건이다. 머리카락 328, 의상 80, 양쪽 부츠 합계 12, 검 37쌍은 서로 다른 층까지 섞이지 않도록 보존했다. 원본 열린 경계와 좌표 기준 다중 접합 모서리 523개, UV 면적이 거의 없는 몸체 1,387면·머리 20면·의상 5면은 남아 있다. 퇴화·중복 삼각형은 0건이다.

얼굴·머리·의상·부츠·검·방패의 2,048² 색상 맵 6장을 원래 해상도에서 국소 대비를 조정해 다시 베이크하고 파일에 내장했다. 재질 20개에 걸쳐 피부와 눈동자, 비단 능화문, 허리 옥 장식, 금속, 가죽 결 및 박음질 등을 Blender 노드로 조정했다. 근접 시 리본과 금장에 기존 색 번짐이 일부 보인다. 절차적 재질의 Unity용 변환과 최종 베이크, 리깅·동작 확인은 미수행이다.

## 다음 세션 요청문

```text
$uplayground-character-production

중앙마을 검방패 검사 KingfisherGuard의 사용자 채택 정본 r14에서 스킬 6단계인 Unity 표준 Humanoid 제작과 프로젝트 대상 모션 비교를 진행해줘. 계획에 그치지 말고 실제 제작과 검증까지 진행해.

AGENTS.md, docs/wiki/world-art.md, docs/work-status/kingfisher-guard.md와 제작 스킬의 references/resources.md, references/review.md 중 Humanoid 제작과 대상 모션 비교 절을 먼저 확인해.

입력은 ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Finish_r14.blend야. 상태 문서의 SHA-256과 대조하고 r15 사본에서 작업해. 원화 r002와 r14의 외형, 장비 포함 76,766삼각형 수준, 손 포즈와 착의 마스크를 보존해. 다중 접합부와 UV 문제는 스키닝·베이크에 실제 영향을 주는 부위부터 확인해.

1. 실제 플레이어 프리팹과 검·방패 장비, 기준 캐릭터를 확인해. 공격은 AbilitySetSO → AbilityAttackInfo.motionKey → 실행 MotionSet → AnimationClip으로 추적하고 이동·방어도 실제 사용 클립을 찾아.
2. 리깅과 스키닝, 검·방패 소켓, 의상·모발 보조 본을 구성하고 Blender 절차적 재질을 Unity용으로 베이크·변환해. FBX를 Humanoid로 임포트하고 본 매핑, T 자세, 손가락·발끝, Avatar 유효성과 humanScale을 확인해. r14와 Unity 외형을 같은 구도에서 비교해.
3. 기존 플레이어 연결은 보존하고 기준과 대상 프리팹에 동일한 공용 모션을 적용해. 물리를 끄고 같은 시점의 자세를 대조한 뒤 공용 IK와 물리를 켜고 실제 TPS 시점에서 원속도로 촬영해. 이동 두 주기 이상, 방어, 공격 진입·접촉·회수와 중단 후 복귀를 확인해.
4. 발 미끄러짐, 무릎·손목 변형, 양손 파지, 검 끝 궤적과 판정 시점, 방패·의상·헤어 관통을 점검해. 문제가 있으면 매핑·기준 자세, 스케일·바인드, 소켓·제약, IK·물리 순으로 원인을 찾아 수정하고 같은 클립으로 재검사해. 기존 공용 모션은 유지해.
5. 비교 HTML과 연속 영상, 클립 경로와 최대 오차 프레임, 작업 파일을 제시해. Blender 검사, Unity 프리뷰, 실제 플레이 검증, 미수행 항목을 구분하고 상태 문서와 위키를 갱신해.
```

## 장비 포함 경량본 r13 · 기준 비교본

[정본과 경량본 10쌍 및 와이어 2장](../../ArtSource/KingfisherGuard/Modular/04_review/lite-r13/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Lite_r13.blend) · [감량 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/lite13.py) · [기준 촬영](../../ArtSource/KingfisherGuard/Modular/02_blender/reference13.py) · [재개방 및 부위별 양방향 표면 검사](../../ArtSource/KingfisherGuard/Modular/04_review/lite-r13/audit.json)

r12 사본에서 얼굴·목 접합부와 착의 마스크 경계, 손잡이 근접부, 치맛단과 소매 일부를 보호하고 부위별로 면을 줄였다. 속머리 세분화를 줄이고 편 손과 파지 셰이프 키를 유지했다. Blender 표시 기준 24개 메시 합계 306,787→76,766삼각형, 224,103→41,496정점이다. 마스크로 가린 몸체까지 포함하면 79,743삼각형이다. r13 SHA-256은 `b31d881e02dc0593e787c36ba4e853360fd2f7a4d16778b7fcf9820d27f807c5`이다.

재개방 후 얼굴 앞쪽 정점 6,911개 위치 일치. 정지 자세에서 장비와 몸체·착의 부품, 몸체와 의상, 검과 방패 간 교차 0건. 퇴화·중복 삼각형 0건. 좌표 기준으로 면이 3개 이상 모이는 모서리 523개와 열린 경계가 남는다. 머리카락 끝과 금장·옷 무늬에 근접 차이가 있다. 편 손 최대 편차 1.99mm. 동일 가중치의 90도 간이 굽힘 최대 편차는 왼쪽 화면 무릎 부근 3.28mm, 팔꿈치 1.79mm다. 전신 쿼드 재구성, 최종 UV 베이크, 리깅·실제 동작 및 Unity 성능 검증은 미수행이다.

## 검과 방패 장착 r12 · 감량 전 조립 정본

착의와 장비 및 파지 자세를 포함한 정본이다. SHA-256은 `499c1aebdd38a0f5619aac7152443f94b755ea1def4fceda9bf9a62fa9c02f26`이다. 경량화는 별도 사본에서 진행한다.

[전신 정본과 장착 렌더 10장](../../ArtSource/KingfisherGuard/Modular/04_review/equipped-r12/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Equipped_r12.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/equip12.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/equipped-r12/audit.json)

r11 파일과 기본 정점을 보존했다. 오른손은 [검](../../ArtSource/KingfisherGuard/Modular/01_tripo/sword.glb)의 은행잎 가드와 손잡이 장식을 살리고 중심에서 벗어난 검날을 교체했다. 왼손은 [원형 방패](../../ArtSource/KingfisherGuard/Modular/01_tripo/shield.glb)에 내피와 손잡이, 금속 고정대를 추가했다. Body의 Equipment grip 셰이프 키 1이 양손 파지 자세이고 0은 장비를 그대로 둔 채 손을 편 자세다.

저장 후 정지 자세 검사에서 장비와 몸체, 장비와 착의 부품, 몸체와 의상, 검과 방패의 교차는 각각 0건이다. 손 정점과 원통 손잡이의 최소 반경 차이는 오른손 0.50mm, 왼손 0.55mm다. 리깅과 손 본에 장비 연결, 공격·방어 동작 중 소매와 장비 간섭 및 Unity 검증은 미진행이다.

## 착의 보완 r11 · 이전 비교본

[전후 비교와 착의 렌더 15장](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r11/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Dressed_r11.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/dress11.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r11/audit.json)

몸체 r09와 착의 r10 파일의 해시를 유지했다. 허리와 겨드랑이 안쪽 면을 정리하고 의상·안감의 여유를 조정했다. 금테 목깃과 매듭을 다시 만들고 금화 술 귀걸이를 추가했다. 재개방 후 기존 Boots·Skirt 마스크를 적용한 정지 자세에서 몸체와 의상 8개 부품의 교차 면 쌍이 2,144건에서 0건으로 줄었다. 귀걸이의 귓불 접촉과 매듭의 목깃 접촉은 별도다. 검·방패 조립, 리깅 후 관통과 Unity 동작 검증은 남아 있다.

## 첫 착의 r10 · 이전 비교본

[정본 원화와 착의 렌더 11장](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r10/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Dressed_r10.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/dress10.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/dressed-r10/audit.json)

몸체 정본 r09를 별도로 보존했다. Tripo 의상과 부츠를 맞추고 목끈 두 개와 치마 안감을 만들었다. 착의본의 Boots·Skirt 마스크는 해제할 수 있다. 재개방 후 몸체·헤어·속머리 정점 일치, 두 밑창 높이 0, 외부 헤어와 의상 본체 교차 0건을 확인했다. 마스크 적용 후 몸체와 의상 본체 교차 2,125면 쌍, 안감 19면 쌍이 남았다. 목깃·소매 등 교차 정리와 귀걸이·검·방패 조립, 리깅·Unity 동작 검증은 남아 있다.

## 몸체 r09 · 사용자 채택 정본

얼굴·헤어·속머리·양손을 포함한 조립본을 몸체 정본으로 보존한다. SHA-256은 `35c33866602597f6bc1bdb4cab318d1b3c42d28c5d37cb4c4b1d1c2eeba0fd74`이다. 착의본은 별도 파일로 관리한다.

[전후 비교 5쌍](../../ArtSource/KingfisherGuard/Modular/04_review/base-r09/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r09.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit09.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r09/audit.json)

r08의 속머리만 수정했다. 최하단이 13mm 내려갔고 양쪽에 굵은 머리와 잔머리를 겹쳤다. 재개방 후 몸체와 기존 외부 헤어의 정점 및 변환 행렬 일치를 검사했다. 정지 렌더로 귀 뒤와 측면 확인. 리깅 후 목 회전은 미검증.

## 귀 뒤 속머리 r08 · 이전 비교본

[전후 비교 5쌍](../../ArtSource/KingfisherGuard/Modular/04_review/base-r08/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r08.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit08.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r08/audit.json)

양쪽 귀 뒤에서 목덜미까지 두피를 따라 속머리 Nape를 추가해 hair에 연결했다. 재개방 후 r07 몸체와 헤어의 정점 및 변환 행렬이 그대로임을 확인했다. 정지 자세에서 측면과 사선을 확인했다. 기존 장식과 리본은 유지했다. 리깅 후 동작은 미검증.

## 헤어 재생성 r07 · 이전 비교본

[헤어 4면도](../../ArtSource/KingfisherGuard/Modular/00_reference/hair-r07/sheet.png) · [Tripo 기록](../../ArtSource/KingfisherGuard/Modular/01_tripo/hairb-generation.json) · [헤어 GLB](../../ArtSource/KingfisherGuard/Modular/01_tripo/hairb.glb) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit07.py) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r07.blend) · [전후 비교 10쌍](../../ArtSource/KingfisherGuard/Modular/04_review/base-r07/index.html) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r07/audit.json)

새 4방향 입력으로 Tripo Nexus에서 헤어 1종을 다시 생성했다. r06 몸체에 균일 배율과 회전·이동만 적용한 헤어를 조립했다. 재개방 후 몸체 50,553개와 헤어 47,545개 정점이 각각 입력과 일치했다. 정지 자세에서 높이 1.37m 아래 몸체와 머리카락 교차 0건. 측면 금화가 두 줄이며 리본 안쪽에 검은 얼룩이 남았다. 착의·리깅·Unity 동작은 미검증.

## 양손 방향 r06 · 이전 비교본

[수정 전후 18장](../../ArtSource/KingfisherGuard/Modular/04_review/base-r06/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r06.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit06.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r06/audit.json)

r05의 뒤바뀐 좌우 손을 교환했다. 엄지가 앞쪽을 향하고 손바닥은 허벅지를 바라보도록 전완에 맞춰 양쪽 손목을 다시 연결했다. 양손 손날에서 벌어진 경계를 용접했다. 후면과 측면 정지 렌더, 손목 연결면과 손날 경계 검사 통과. 리깅 후 손목 회전과 검·방패 파지는 미검증.

## 헤어 원본 재결합과 몸체 r05 · 이전 비교본

[수정 전후 20장](../../ArtSource/KingfisherGuard/Modular/04_review/base-r05/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r05.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit05.py) · [검사 기록](../../ArtSource/KingfisherGuard/Modular/04_review/base-r05/audit.json)

r04 헤어 국소 보정은 미채택. r03 몸체에 Tripo 헤어 원본을 최초 균일 축척으로 다시 붙이고 위치와 회전만 조정했다. 저장 후 원본 정점 41,129개 좌표 일치. 양쪽 손목 끝을 절단해 여섯 줄의 면으로 잇고 연결부 모서리 검사를 통과했다. 몸통 잔굴곡을 국소 완화하고 기존 분할 법선을 초기화했다. 목과 손목 UV 정리, 어깨 주변 헤어 접촉과 손목 동작 검증은 남아 있다.

## 앞머리 위치 r04 · 이전 비교본

[수정 전후 7방향](../../ArtSource/KingfisherGuard/Modular/04_review/base-r04/index.html) · [Blender](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r04.blend) · [조정 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit04.py) · [재개방 검사](../../ArtSource/KingfisherGuard/Modular/04_review/base-r04/audit.json)

r03의 오른쪽으로 치우친 앞머리를 정면 콧대에 맞추고, 양쪽 측면에서 이마 곡선을 따르도록 안으로 당겼다. 얼굴 중앙 폭 80mm, 높이 1490~1538mm 구간에서 앞머리 최전단이 12.8mm 뒤로 이동했다. 머리·몸통 통합 메시 정점 위치 동일. 화면 오른쪽으로 뻗는 옆머리 형태는 유지했다. 정지 비교만 수행했다.

## 두상·헤어·목 r03 · 이전 비교본

[수정 전후 20장](../../ArtSource/KingfisherGuard/Modular/04_review/base-r03/index.html) · [r03 조립본](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r03.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/fit03.py) · [재개방 기록](../../ArtSource/KingfisherGuard/Modular/04_review/base-r03/audit.json)

r02에서 과도하게 축소한 윗머리를 원래 비율로 복원하고 두상을 기준으로 앞머리와 관자놀이를 조정했다. 후면에서 보이던 목 틈을 여섯 줄의 면으로 잇고 피부 바탕색을 맞췄다. 귀 앞 구멍 보정 후 재개방과 9점 표면 검사, 연결부와 피부 정점색 검사 통과. 정지 렌더에서 확인했다. 손목 이음과 목의 변형·UV 정리, 리깅·착의·Unity 검증은 남아 있다.

## 의상 전 조립 r02 · 이전 비교본

[사진 14장과 부위별 검토](../../ArtSource/KingfisherGuard/Modular/04_review/base-r02/index.html) · [Blender 조립본](../../ArtSource/KingfisherGuard/Modular/02_blender/KingfisherGuard_Base_r02.blend) · [조립 스크립트](../../ArtSource/KingfisherGuard/Modular/02_blender/assemble.py) · [검사 기록](../../ArtSource/KingfisherGuard/Modular/04_review/base-r02/audit.json)

같은 원본을 보정한 StarMage_Refined_Base.blend의 StarMage_Adult 몸체만 복사했다. 허리·가슴·외음부의 곡면과 정점색, 피부 명도, 손목 폭을 조정하고 전용 머리·헤어·손을 조립했다. 정면 눈과 어깨의 헤어 관통을 수정했다. 손목 접합선, 목 경계, 앞머리 틈과 일부 비매니폴드 모서리가 남아 있다. Blender 5.2.2 재개방과 메시 5개, 내장 이미지 4개 및 사진 14장 확인. 귀걸이·의상·무기와 리깅·Unity는 미진행.

## 파생 원화 · 사용자 미술 검수 대기

- [얼굴 정면과 사선](../../ArtSource/KingfisherGuard/00_reference/r002/face.png)과 [단독 포트레이트](../../ArtSource/KingfisherGuard/00_reference/r002/portrait.png)에서 초록 눈과 미소, 인물 오른쪽 옥빗과 엽전 세 개를 비교했다.
- [착의 4면도](../../ArtSource/KingfisherGuard/00_reference/r002/sheet.png)는 정면, 화면 왼쪽을 보는 측면, 후면, 화면 오른쪽을 보는 측면 순서다. 무기를 제외하고 뒤 옷자락은 두 폭으로 해석했다. 마지막 측면에서 빠졌던 머리 장식과 주머니를 복원했다. 검과 방패는 전신 정본을 따른다.
- [입력 순서와 생성 지시문](../../ArtSource/KingfisherGuard/00_reference/r002/derivatives.txt). PNG 열기와 크기 확인. Unity 적용은 진행하지 않았다.

## Tripo 생성 및 GLB 저장 완료

[GLB 8종 묶음](../../ArtSource/KingfisherGuard/Modular/01_tripo/KingfisherGuard-r002-GLB.zip) · [생성 설정·작업 ID·파일 해시](../../ArtSource/KingfisherGuard/Modular/01_tripo/generation.json)

Nexus v2 표준 2K 텍스처로 머리·헤어·의상·부츠는 4방향, 손·검·방패는 단일 이미지로 생성했다. 신규 7건과 내보내기 7건 성공. 재사용 몸체 포함 8개 GLB에서 헤더·메시·UV·내장 기본 색상 텍스처 참조를 확인했다. 신규 원본 합계 153,687삼각형은 조립 전 수치다. 사용 크레딧은 미확인.

[검토 화면](../../ArtSource/KingfisherGuard/Modular/00_reference/index.html) · [입력 묶음](../../ArtSource/KingfisherGuard/Modular/00_reference/Tripo-r002.zip) · [파일과 해시](../../ArtSource/KingfisherGuard/Modular/00_reference/manifest.json) · [입력 순서와 지시문](../../ArtSource/KingfisherGuard/Modular/00_reference/layers/prompts.json)

- r002의 face와 sheet에서 머리·헤어·의상·부츠를 분리했다. front, left, back, right 순이며 left는 화면 왼쪽을 본다. 머리 장식과 주머니는 인물 오른쪽이다. 얼굴 윤곽이 남은 hair 대신 hair02를 분할했다. 손은 sheet, 검과 방패는 full을 기준으로 단일 입력을 만들었다.
- PNG 19장 열기·가장자리·해시 중복 검사 통과. 제출 ZIP은 신규 7종 19장만 포함한다.
- 사용자 결정으로 StarMage와 동일한 적발 창술사 [몸체 GLB 사본](../../ArtSource/KingfisherGuard/Modular/01_tripo/body.glb)을 조립용으로 채택했다. [생성 이력](../../ArtSource/KingfisherGuard/Modular/01_tripo/body-source.json)과 원본·사본 해시 일치. 몸체 재제출 없이 검방패 원화에 맞춰 체형과 피부색을 조정한다. 적발 창술사의 [이전 지시문과 이번 요청문](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/prompts.json)을 대조했다. r01 문장에 이 캐릭터의 착의 4면도만 넣은 [신규 체형 비교본](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/sheet.png)을 4방향으로 분리했다. 청회색 피팅복이 있어 제출 ZIP에는 넣지 않았다. 착의 원화 기반 요청과 [검방패 A자 몸체·얼굴 기반 요청](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/guardian-request.json) 및 [영문 요청](../../ArtSource/KingfisherGuard/Modular/00_reference/body-fit/guardian-request-en.json)은 모두 이미지 생성 도구의 출력 안전 검사에서 차단됐다.
- 원화의 귀걸이는 별도 조립 대상이다. 방패 뒷면 손잡이와 검의 길이, 소매와 옷자락 분리는 모델 단계에서 확인한다. 사용자 미술 검수 대기. 착의 조립과 Unity 검증은 미실행.

## 이전 시안 · 화풍과 의상 재작업으로 미채택

검과 방패를 사용하는 신규 캐릭터의 [전신 시안 r001](../../ArtSource/KingfisherGuard/00_reference/r001/full.png). 사용자 첨부 1번의 셀 채색과 동세, [프로젝트 얼굴 기준](../../.claude/skills/uplayground-character-production/assets/illustration.png)의 선과 명암 순으로 참조했다. [생성 지시문](../../ArtSource/KingfisherGuard/00_reference/r001/prompt.txt)

은청색 묶음머리와 주황 스카프, 물총새 방패와 날개 모양 검 가드로 구분했다. 사선 전신에서 두 무기의 외곽을 확인했다.
