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
