## 게임 탭 원화 제작 기록

내장 ImageGen을 사용했다. [실제 맵](pause-reference.png)과 [합성 배치 비교](pause-layers.jpg)를 구분한다. 아래는 도구에 전달한 원문이다. 저장 위치는 `Assets/04.Images/UI/`다.

### PauseCrossroads.png

카툰풍 갈림길을 참조해 하늘과 흙길의 밝기와 채도를 낮췄다. 아래는 최종 편집 지시문이다.

Color grade ONLY this exact existing cel-shaded landscape. Lock the entire image geometry, framing, details, silhouettes, leaves, asset placements, tower, trees, well, sky and path. Same 1536x1024. Make this noticeably calmer and darker, soft cloudy daylight with restrained colors, about one stop darker overall. Strongly roll off the highlights, especially white clouds, sun, mountains and glaring sandy ground. Subdue the vivid saturation by about 30 percent. Replace electric blue sky with muted slate denim blue, cloud whites with soft silver grey, neon green grass with deep moss and sage, bright orange road with muted medium warm earthy ochre, bright orange roofs with burnt terracotta. Preserve a touch of warm light from upper right but veil the sun in clouds and remove glare and bloom. Keep shadows readable in deep cool indigo. Still daytime. Maintain crisp graphic cel shading and clean shapes. No added objects or figures, no new textures, no text, no vignette.

#### 카툰풍 편집

Restyle this exact 1536x1024 landscape background plate for the same RPG pause screen. Re-render as premium anime 3D game environment with noticeably cleaner stylized cel shading. Keep the composition locked, same lens, horizon line, scale, tower shape and position, cottages, low wall, wooden signpost, winding road and well, amber tree, snowy peaks and sun location. Preserve the serene windy autumn morning mood. Replace the granular watercolor brush texture with confident clean shapes, two to three stepped bands of light per material, precise hard-edged blue-violet cast shadows and warm honey highlights, restrained thin colored contour accents on wood, roof tiles and stone, clustered leaf shapes with graphic light planes, faceted mountains fading into blue air. Sculpt the clouds into luminous stylized rolling forms with crisp light shapes. Delicate atmospheric gradients in the sky. Bright jewel-toned azure and fresh meadow greens, balanced with golden grass. Elegant selective detail on foreground wildflowers and the well, very little noise on the sunlit ochre path. Keep the foreground path open and quiet especially at x28% y82% where a separate hero will stand. Full bleed 3:2. No characters, no UI, no lettering, no borders, no added objects, no thick black outlines.

#### 최초 배경 제작

Paint a 3:2 landscape background plate for an anime RPG menu, based faithfully on the actual location in the reference screenshot. Remove ALL figures, animals and UI. Retain the small humble village at the dirt crossroads in the open green plain, low dry stone wall, post sign, slim green and one amber autumn tree, simple reddish roof timber cottage with chimney at right and partial cottage on far left. The distinctive open dark wooden round well with two upright posts and crank, at x70%, y60%. Beyond them the distant solitary huge square stone tower vanishing into mist and pale jagged mountains, dramatic layered blue grey cumulus clouds breaking with warm sunshine from upper right. No new city, castle or water. Breathtaking art directed, hand painted anime feature film environment, sophisticated atmospheric depth, luminous sage grass, honey gold light, cool indigo shadows, textured gouache and watercolor with fine ink detail. A few blowing orange leaves, tiny wildflowers and grasses in bottom corners. Keep the foreground dirt path open and sunlit at x35% y82% for placing a separate character. Path leads eye toward the center. Horizon 43% down. Full bleed edge to edge, no frames, no text, no characters.

### 투명 시트 공통 지시문

Create one transparent game sprite atlas, 3:2 landscape, THREE full body rear view cutouts arranged EXACTLY as three equal columns like reference, centers at 16.7%, 50%, 83.3%. Keep each fully within own column with generous transparent gutters. Paint these exact three fantasy RPG heroes from BEHIND standing quietly looking away toward a distant vista slightly to our right. No faces. Match each original character's hair color, silhouette, costume, accessories, shoes and order exactly, reconstruct backs naturally, with modest coverage. Natural varied relaxed poses, breeze lifting hair and hems gently to left. Polished Japanese anime key art, delicate ink contours, painterly gouache shadows in deep indigo and fine warm sunlight edging from upper right, detailed vivid colors. Feet level at 96%, tops near 5%, all shoes included. No scenery, no ground, no shadow outside figure, no glow, no borders, no lettering. True transparent alpha.

기본 전신 원화와 아린의 호수 도입부 뒷모습을 세 명씩 순서대로 묶어 참조했다. 각 호출에서 위 문장 뒤에 다음 내용을 붙였다.

- PauseHeroes1.png — Left is a black-haired young man with a long dark coat, burgundy shoulder panels and katana scabbard at left hip. Center short hair oni horns, right long black hair and ornate horns.
- PauseHeroes2.png — Left purple twin braids and cream apron bow. Middle dusty blue sailor collar with long white jacket, right silver hair and purple beret.
- PauseHeroes3.png — Left pale pink hair, middle long violet twin tails, right black cat ears and fluffy tail.
- PauseHeroes4.png — Left rabbit ears, center blue double buns, right long black hair with teal ribbons.

### Tripo 동료 9명

[Unity 프리팹 미리보기](pause-tripo.png)는 일시정지 화면의 왼쪽 영역만 512×360씩 렌더링했다. 위에서부터 시트 5, 6, 7 순서다. 각 줄에서 왼쪽부터 묵화·청운·금희, 월영·단홍·봄, 은설·설화·야월이 보인다. 여화는 현재 화린과 같은 모델과 파티 전신 원화를 사용하므로 시트 1의 가운데 칸을 공유한다.

내장 ImageGen에서 투명 배경을 사용했다. 앞의 세 참조는 `Assets/04.Images/UI/Portrait/Player_{캐릭터 ID}_Full.png`를 시트 순서에 맞게 넣었다. 네 번째 참조는 `PauseHeroes1.png`다. 제작 지시문에서 금희(Geumhwi)를 가리키는 이름은 당시 참조 자료에 따라 금휘로 썼다.

#### 시트 공통 지시문

가로 3:2, 1536×1024, 게임 일시정지 화면에 올릴 투명 배경 전신 일러스트 시트 한 장을 그려줘. 첫 번째, 두 번째, 세 번째 참조가 각각 왼쪽, 가운데, 오른쪽 주인공의 정면 설정화다. 4번 참조는 화풍, 세 칸 배치, 뒷모습 방향, 빛 표현의 기준으로만 쓰고 4번 인물은 그리지 않는다. 세 명 모두 완전히 뒤에서 본 전신, 멀리 오른쪽 앞의 풍경을 바라보며 조용히 서 있는 자연스럽게 서로 다른 자세. 눈과 얼굴은 보이지 않고 등을 보이며 양쪽 신발 뒤꿈치까지 보인다. 각 주인공의 고유한 머리와 옷의 실루엣, 배색, 자수, 신발을 세심하게 지키고 등 쪽의 옷은 자연스럽고 단정하게 완성해 줘. 고급 애니메이션 RPG 키아트, 가늘고 정교한 유색 펜선, 섬세하고 깊은 남보라색 과슈 음영, 오른쪽 위에서 오는 따스한 가을 햇살이 머리칼과 옷의 오른쪽 가장자리를 금빛으로 가늘게 감싼다. 머리카락과 옷자락은 왼쪽으로 살짝 나부낀다. 각자 512px 폭의 독립된 구역 안에 머리부터 신발까지 전부 넣어야 한다. 세 인물의 발 중심 x=256, 768, 1280px. 신발 바닥은 셋 모두 높이 97%, 정수리는 4~7%, 머리 위와 발밑에 투명 여백. 옷자락, 머리카락, 장식까지 각자 칸 안에 넣고 양옆에 50px 이상 투명 여백을 남겨라. 다른 칸과 겹치지 않게. 주변은 완전히 투명한 알파. 배경, 그림자, 바닥, 광채, 안개, 글자, 선, 테두리, 워터마크 없이 세 명만 그린다.

#### [PauseHeroes5.png](../../../../Assets/04.Images/UI/PauseHeroes5.png)

참조 순서는 Mukhwa → Cheongun → Geumhwi이다.

왼쪽 묵화는 허리까지 늘어뜨린 긴 흑자색 머리와 은매화 핀, 짙은 자흑색 한복 원피스에 진홍 테두리와 흰 매화 가지 자수, 무릎 기장의 주름치마, 검정 스타킹과 로퍼. 가운데 청운은 조금 더 큰 청년 검사로 짧게 흩어진 검은 머리, 남색 긴 쾌자 위로 흰 학과 구름 자수, 흰 소매와 바지, 파란 허리띠, 검은 장화, 왼쪽 허리에 칼집에 꽂은 환도 한 자루를 다리 쪽으로 내려서 단다. 오른쪽 금휘는 붉은 끈과 금화 장식으로 높게 묶은 긴 검보라색 포니테일, 짙은 적포도주색 저고리와 금박 장식, 감색 주름치마 위로 비스듬히 덮인 자락, 남색과 빨강 단화.

#### [PauseHeroes6.png](../../../../Assets/04.Images/UI/PauseHeroes6.png)

참조 순서는 Woryeong → Danhong → Bom이다.

왼쪽 월영은 옆머리를 가늘게 땋은 비대칭 보랏빛 숏컷, 민소매 진보라색 무술복과 헐렁한 바지, 자줏빛 허리띠, 양팔에 은색 칼날이 붙은 검은 완갑과 감아올린 부츠. 가운데 단홍은 구릿빛 피부와 짧은 붉은 단발에 한 가닥만 길게 땋은 머리, 흰색 소맷단을 걷어올린 붉은 짧은 재킷, 어깨와 등에 황금색 새 자수, 적색 허리띠 한쪽이 흩날리고 진갈색 바지와 가죽 장화. 오른쪽 봄은 상아색 리본으로 반묶음한 긴 밤색 웨이브 머리와 옅은 연두 저고리, 상아색에서 연한 비취색으로 이어지는 긴 한복 치마에 섬세한 백련과 금 물결 자수, 연두 꽃신.

수정할 때 첫 번째 참조는 위 지시문으로 만든 시트, 두 번째 참조는 `ArtSource/BodyLayers/Review/Bom0.png`를 사용했다.

1번 시트의 세 명과 배치, 크기, 자세, 화풍, 조명을 유지하면서 오른쪽 봄의 치마 폭만 수정해 줘. 2번은 오른쪽 인물의 실제 게임 내 의상 참고. 봄의 치마가 현재 왼쪽으로 지나치게 많이 퍼져 가운데 인물 구역을 침범했다. 봄은 발과 머리 위치 그대로, 한복 치마가 수직으로 차분히 떨어져 2번처럼 폭이 좁은 A라인이 되게 하고 밑단이 좌우 대칭으로 x=1070~1450 사이에만 있게 해줘. 왼쪽과 가운데 인물은 옷과 포즈, 배치를 바꾸지 말 것. 세 명 사이에 넉넉한 투명 간격. 1536x1024 가로 3:2 비율 유지, 세 사람은 같은 키와 발 위치, 오직 뒷모습 전신, 머리부터 신발 바닥까지 화면 안에 여백과 함께 모두 들어오게. 첫 이미지의 섬세하고 정교한 애니메이션 일러스트 그대로. 배경은 진짜 투명한 알파. 그림자, 배경색, 발광, 글자, 테두리 없이.

#### [PauseHeroes7.png](../../../../Assets/04.Images/UI/PauseHeroes7.png)

참조 순서는 Eunseol → Seolhwa → Yawol이다.

왼쪽 은설은 허리까지 풀어 내린 긴 은백색 머리와 작은 하얀 리본, 오른쪽 어깨 위로 하얀 깃털 화살이 올라온 주홍색 금장 화살통, 연청보라 장포 아랫단의 흰 학 자수와 가는 빨간 테두리, 감색 금장 무릎 장화. 가운데 설화는 은발을 굵게 한 갈래로 땋아 왼쪽 어깨 쪽으로 넘기고 청록색 끈으로 묶었다. 풍성한 흰 털깃과 순백색 겹겹의 긴 비대칭 치마에 은빛 설산 자수, 청록 허리끈, 회보라 앵클부츠. 오른쪽 야월은 작은 황갈색 뿔 한 쌍, 검보라 땋은 머리를 목덜미에 올린 쪽머리와 커다란 은색 초승달 비녀, 흰 가장자리에 검보라색과 자주색의 학 자수 한복과 나팔소매, 단정하게 넉넉히 덮는 겹치마, 초승달 장식 검보라색 무릎 장화, 오른손을 허리에 가볍게 얹은 늠름한 자세.

수정할 때 첫 번째 참조는 위 지시문으로 만든 시트, 두 번째 참조는 `ArtSource/Danya/Yawol/08_rig/review/Back.png`를 사용했다.

1번은 수정 대상인 투명 시트. 2번은 오른쪽 인물 야월의 실제 게임 속 뒷모습 복장 참고. 1번에서 맨 오른쪽 인물 한 명의 옷만 2번 뒷모습과 동일하게 고쳐줘. 허리에서 분리된 검보라 저고리와 자주색 주름단이 있는 단정한 무릎 위 짧은 겹치마로 기본 의상 재현. 양쪽 소매의 학 자수와 초승달 비녀, 두 뿔, 장화, 오른손을 허리에 얹은 자세는 유지. 도끼 없이. 왼쪽 은발 궁수와 가운데 털깃과 굵은 땋은 머리 여성은 원래대로 완벽하게 보존. 1번의 고급 애니메이션 일러스트 화풍과 노을빛 가장자리 유지. 각 인물의 전신 크기, 위치, 여백과 3열 레이아웃을 정확히 고정. 1536x1024 가로 3:2 시트, 세 명 전원 뒷모습만 머리부터 발바닥까지, 발은 아래에서 3%, 머리 위 여백 3%. 세 인물 사이 가로 여백 90픽셀 이상을 남겨라. 그림자, 바닥, 글자, 테두리, 광채 없이 투명한 알파 배경.
