// 뼈 변형 전 좌표는 mm. 입선과 콧등의 색면이 UV 절개를 지나도 이어진다.
float SoftSpot(float2 d)
{
    return exp2(-dot(d,d));
}

float InkStroke(float d, float width)
{
    float pixel = max(.035,.55*fwidth(d));
    return saturate((width+pixel-abs(d))/(2*pixel))-saturate((pixel-width-abs(d))/(2*pixel));
}

half3 GlassEye(float2 uv, half3 view, half3 light)
{
    // 공막, 홍채, 동공은 눈 회전을 따르고 각막의 점광만 시선과 빛을 따른다.
    float2 look = TransformWorldToObjectDir(view).xy;
    float2 sun = TransformWorldToObjectDir(light).xy;
    float2 p = uv-.08*look;
    float radius = length(p);
    float pixel = clamp(.57*fwidth(radius),.014,.46);
    #if defined(_IRIS_MAP)
    // 중심이 0인 안구 UV를 원화 테두리 안으로 맞춘다. 각막 반사는 아래에서 더한다.
    half3 dye = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p*.477+.5).rgb;
    half3 ruby = dye*half3(1.31,1.56,1.36)+half3(.013,.005,.008);
    half arc = SoftSpot((p-float2(.015,-.63))/float2(.42,.235));
    ruby += _IrisColor.rgb*arc*.134;
    #else
    // 원화의 동공 주위는 깊은 적갈색으로 남기고 아래쪽에만 붉은 반사광을 모은다.
    float warmth = smoothstep(-.025,.71,-p.y);
    float angle = atan2(p.y,p.x+.00001);
    float grain = cos(angle*18+radius*.6)*sin(angle*32-radius);
    float caustic = SoftSpot((p-float2(.026,-.68))/float2(.392,.279));
    half3 ruby = lerp(half3(.032,.0055,.014),half3(.376,.021,.04),warmth);
    ruby += _IrisColor.rgb*caustic*.47;
    half gem = SoftSpot((p-float2(-.23,-.71))/float2(.16,.079));
    ruby += half3(.122,.024,.02)*gem;
    ruby *= 1+.12*grain*warmth*(1-smoothstep(.03,.13,pixel));
    // 홍채 바깥쪽의 짧은 반사와 유리 안쪽의 어두운 초승달
    float lowerEdge = length((p-float2(-.036,.235))*float2(.93,1.15));
    half glint = 1-smoothstep(.015,.035+pixel,abs(lowerEdge-.927));
    ruby += half3(.115,.024,.018)*glint*warmth*SoftSpot((p+float2(.34,.49))*float2(2.31,2.19));
    ruby *= 1-.31*SoftSpot((p-float2(.55,-.36))*float2(5.7,4));
    half3 ink = half3(.022,.005,.012);
    ruby = lerp(ruby,ink,smoothstep(.68,.973,radius));
    float pupil = length((p-float2(0,-.006))*float2(1,.903));
    ruby = lerp(half3(.019,.005,.009),ruby,smoothstep(.245-pixel,.295+pixel,pupil));
    #endif
    float roof = smoothstep(-.38,.218,uv.y+.012*uv.x*uv.x);
    half3 white = lerp(half3(.77,.612,.639),half3(.122,.077,.107),roof);
    half tear = smoothstep(1.15,1.96,abs(uv.x))*(1-smoothstep(-.49,.45,uv.y));
    white *= lerp(1,half3(.94,.8,.86),tear);
    white *= 1-.412*smoothstep(1.2,1.99,abs(uv.x));
    half3 iris = lerp(ruby,white,smoothstep(.99-pixel,.99+pixel,radius));
    float2 spot = p-float2(.053,.144)-.14*look-.03*sun;
    float pin = 1-smoothstep(.071-pixel,.071+pixel,length(spot*float2(1.104,.859)));
    float fleck = SoftSpot(float2((abs(p.x)-.79)/.126,(p.y-.073*p.x+.012)/.032));
    fleck += 1.4*SoftSpot((p-float2(.682,-.384))/float2(.087,.025));
    float shine = SoftSpot(spot/float2(.28,.22));
    iris *= lerp(1,half3(.54,.60,.67),smoothstep(-.21,.49,uv.y)*.74);
    iris += _Gloss*(pin*.98+shine*.024+fleck*.136)*saturate(.13/pixel);
    return iris;
}

half3 LipTint(half3 skin, float2 q)
{
    float u = min(2, abs(q.x)/max(_Lips.z,.01));
    float center = exp2(-u*u*19);
    float crest = exp2(-pow(abs(u-.295)*5.2,2));
    float y = q.y+.455*center-.137*crest-1.02*u*u*u*u*u*u*u;
    half mask = 1-smoothstep(.95,1.04,u);
    float stroke = InkStroke(y,_Lips.w*(1+.37*smoothstep(.77,.98,u)));
    half lipstick = SoftSpot(float2(u*1.38,(q.y+1.22)*.416));
    skin *= lerp(1,half3(1.012,.722,.706),lipstick);
    skin *= lerp(1,half3(.98,.85,.872),SoftSpot(float2(u*2.04,(q.y+3.89)*.69)));
    half3 ink = lerp(_LipColor.rgb,half3(.069,.013,.025),smoothstep(.76,.99,u));
    skin = lerp(skin,ink,mask*stroke*(1-.27*center));
    half glint = SoftSpot(float2((q.x-1.75)*1.45,(q.y+2.12)*3.6))
               + SoftSpot(float2((q.x+2.1)*1.71,(q.y+1.93)*4.1));
    return skin+half3(.21,.41,.35)*glint*_Gloss;
}

half3 NoseTint(half3 skin, float2 d, float depth, half facing, half side)
{
    // 삼각형으로 읽히는 작은 코끝 반사면과 반대편 볼에 이어지는 옅은 그림자
    float2 q = (d-float2(-.94,0))/_Nose.zw;
    float left = max(max(-.056*q.y-q.x,q.x+.86*q.y-.88),.68*q.x-q.y-.60);
    float right = max(max(q.x+.13*q.y-.015,-q.x+.98*abs(q.y+.27)-1.04),abs(q.y+.27)-.59);
    float aa = max(.117,.79*fwidth(left));
    half frontal = 1-smoothstep(.157,.538,abs(side));
    half reflection = (1-smoothstep(-aa,aa,left))*smoothstep(.12,.91,facing)*frontal;
    half shadow = (1-smoothstep(-.152,.198,right))*smoothstep(.04,.89,facing)*.81;
    skin *= lerp(1,half3(.902,.715,.779),shadow*frontal);
    skin = lerp(skin,half3(1,.878,.852),saturate(reflection*_Gloss*(.21+.79*frontal)));
    float dot1 = SoftSpot((d-float2(-.13,-6.18))/float2(.254,1.13));
    float dot2 = SoftSpot((d-float2(-3.26,-5.88))/float2(.449,.608));
    float nostril = SoftSpot((d-float2(side*6.6,-6.35))/float2(1.14,.347));
    skin *= 1-saturate((dot1*.64+dot2*.39)*frontal*frontal+nostril*.42*(1-frontal))*saturate(1.12/max(.1,fwidth(d.x)));
    // 사선에서는 코끝을 지나는 수직면에 콧날을 투영한다. 옆얼굴에선 실제 외곽선에 합쳐진다.
    half turn = (1-frontal)*(1-smoothstep(.605,.804,abs(side)))*(1-smoothstep(20,34,abs(d.x)));
    float lateral = d.x*sqrt(saturate(1-side*side))-side*(depth-102.8);
    float apex = d.y+1.92;
    // 코끝은 아주 작게 둥글리고, 눈 사이로 갈수록 콧등의 경사를 완만하게 푼다.
    float contour = 9.88+.524*apex-1.45*sqrt(apex*apex+.315);
    contour += .024*pow(clamp(apex,0,20),2);
    contour *= smoothstep(.12,.461,abs(side))*(1-.91*smoothstep(.514,.797,abs(side)));
    float ridge = -sign(side)*lateral-abs(side)*contour;
    half area = smoothstep(-13,-5,d.y)*(1-smoothstep(3.9,17,d.y));
    half profile = exp2(-abs(apex)*.17-abs(ridge)*.54);
    half bridgeInk = InkStroke(ridge,.225)*area;
    half pale = smoothstep(-.49,.64,ridge)*(1-smoothstep(.65,12.5,ridge))*area;
    skin *= 1-half3(.164,.294,.26)*(.515*profile+1.49*bridgeInk)*turn;
    skin += half3(.077,.112,.093)*pale*turn;
    return skin;
}

half3 SoftSkin(Interp i, half nv, half band)
{
    float3 p = i.rest.xyz;
    half3 tex = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half3 pigment = SRGBToLinear(i.paint.rgb);
    float front = smoothstep(32,60,p.z);
    float side = abs(p.x);
    float cheek = SoftSpot((float2(side,p.y)-_Cheek.xy)/_Cheek.zw)*front;
    float blush = SoftSpot(float2((side-36)*.037,(p.y-1270)*.079))*front;
    half3 skin = half3(.859,.617,.631)*pigment;
    skin *= 1-half3(.022,.07,.069)*cheek*_Blush;
    skin *= lerp(half3(.82,.658,.709),1,i.paint.a);
    half corner = SoftSpot(float2((side-45)/8,(p.y-1271)/6));
    skin *= 1-half3(.14,.261,.226)*corner*front;
    skin *= 1-half3(.038,.15,.127)*blush;
    skin *= lerp(1,half3(.85,.7,.78),smoothstep(1268,1323,p.y)*front);
    // 콧등의 조형과 색면이 겹쳐 두 줄로 보이지 않도록 윤곽 조명을 시점에 따라 인계한다.
    half bridge = (1-smoothstep(7,18,side))*smoothstep(81,90,p.z)*(1-smoothstep(12,23,abs(p.y-_Nose.y)));
    bridge *= 1-smoothstep(.63,.85,abs(i.side));
    skin *= lerp(1,_ShadowColor.rgb,(1-band)*(.57-.38*front)*(1-.89*bridge));
    // 볼 아래는 둥글게 돌아가고 눈 밑과 광대 가까이에서는 투명한 혈색이 남는다.
    float plane = smoothstep(26,57,side)*smoothstep(1195,1232,p.y)*(1-smoothstep(1252,1279,p.y));
    skin *= lerp(1,half3(.972,.909,.915),plane*(1-.47*band));
    skin += half3(.049,.046,.039)*cheek*band*nv;
    half ear = (1-smoothstep(14,41,p.z))*smoothstep(46,58,side);
    half castShadow = smoothstep(1238,1278,p.y)*smoothstep(48,65,side);
    half3 cartilage = tex*half3(.673,.564,.628)*lerp(1,half3(.758,.687,.771),castShadow);
    skin = lerp(skin,cartilage,ear);
    // 이마 아래의 옅은 색과 턱 밑의 자색 반사광
    half jaw = (1-smoothstep(25,60,p.z))*(1-smoothstep(1204,1240,p.y));
    skin *= lerp(1,half3(.66,.48,.57),jaw);
    half rim = (1-smoothstep(.16,.408,nv))*smoothstep(15,48,p.z)*smoothstep(.23,.99,band);
    skin += half3(.17,.229,.204)*rim*(1-bridge);
    float stroke = (1-smoothstep(.04,.269,nv))*(1-bridge);
    half profile = smoothstep(.8,.995,abs(i.side))*smoothstep(81,91,p.z);
    skin *= 1-(.22+.49*profile)*stroke*(1-smoothstep(1256,1272,p.y));
    skin = lerp(skin,NoseTint(skin,p.xy-_Nose.xy,p.z,nv,i.side),front);
    skin = lerp(skin,LipTint(skin,p.xy-_Lips.xy),front);
    // 원래 입 안은 외부 피부의 반사광에서 제외한다.
    half cavity = (1-smoothstep(69,83,p.z))*(1-smoothstep(3,8,abs(p.y-_Lips.y)))
                   *(1-smoothstep(9,17,side))*smoothstep(40,54,p.z);
    skin *= 1-.83*cavity;
    if (i.rest.w>.5)
    {
        float base = min(i.uv.y,1-i.uv.y);
        float core = smoothstep(.04,.26,base);
        half inkGlint = SoftSpot((i.uv-float2(.44,.31))*float2(7,10));
        pigment *= lerp(1.54,.90,core);
        pigment += lerp(.027,.012,core)*inkGlint;
        half shine = SoftSpot((i.uv-float2(.63,.47))*float2(16,23));
        pigment += _Gloss*half3(.041,.028,.046)*shine;
        if (i.rest.w>1.5)
        {
            // 얇은 눈썹 결은 멀리서 하나의 색면으로 합친다.
            float lines = 6.7*i.uv.y+4.6*i.uv.x;
            pigment *= 1+.154*cos(lines*3.1)*saturate(1-.65*fwidth(lines));
            pigment += half3(.055,.042,.044)*inkGlint;
        }
        return pigment*lerp(.87,1,band);
    }
    return skin;
}

half3 NeckShadow(Interp i, half nv, half band)
{
    float3 p = i.rest.xyz;
    float y = p.y-_Jaw.x-_Jaw.y*(sqrt(p.x*p.x+10)-3.16)+.6*max(0,_Jaw.w-p.z);
    float aa = max(_Jaw.z,.62*fwidth(y));
    half shade = smoothstep(-aa,aa,y)*(.35+.65*smoothstep(-14,28,y));
    half3 skin = half3(.861,.606,.618)*lerp(.72,1,band);
    half contact = smoothstep(1179,1203,p.y);
    return skin*lerp(1,_ShadowColor.rgb,shade)*lerp(1,half3(.776,.63,.691),contact);
}

// 각 다발의 U는 단면, V는 뿌리에서 끝까지의 거리다. 가는 선은 픽셀보다 작으면 면색에 합친다.
half3 SilkHair(Interp i, half3 normal, half nv, half nl, half3 view, half3 light, out half opacity)
{
    float3 p=i.rest.xyz;
    float size=abs(p.x);
    float u=i.uv.x, t=i.uv.y;
    float seed=i.paint.g*13.7;
    float edge=abs(2*u-1);
    half band=smoothstep(-.57,.48,nl);
    half spec=pow(saturate(dot(SafeNormalize(view+light),normal)),12);
    half3 pearl=half3(1,.974,1);
    half3 shade=half3(.079,.067,.143);
    half3 silk;
    opacity=1;
    if(i.rest.w>.5)
    {
        bool fringe=i.rest.w<1.5;
        bool longLock=i.rest.w>1.5 && i.rest.w<2.5;
        half under=smoothstep(4.3,4.9,i.rest.w);
        half root=smoothstep(.005,.34,t);
        float dx=clamp(fwidth(u),.001,.4);
        float across=u+.053*sin(seed+5.7*t)+.018*sin(t*11-2*seed);
        float phase=across*49+seed;
        float thin=1-smoothstep(.021,.086,dx);
        half grain=sin(phase)*cos(.611*phase)*thin;
        half fold=.5+.5*sin(10.6*across+seed);
        half width=1-smoothstep(.23,1,edge);
        half outside=smoothstep(.14,.85,i.paint.b);
        half value=(.222+.27*width+.176*fold+.056*grain)*(.62+.44*i.paint.r);
        value*=lerp(.65,1,root)*lerp(.78,1,outside);
        value*=1-.4*under;
        silk=lerp(shade,half3(.805,.757,.969),saturate(value));
        // 큰 곡면의 밝음은 연결하고 반사띠 경계만 다발마다 갈라진다.
        float arch=p.y-1350+.47*size+5.2*sin(seed+t*5);
        float bend=lerp(arch,p.y-1328-.123*size,fringe?1.0:0.0);
        float d=bend+4.8*fold+3.3*grain+4.2*(u-.53);
        float caustic=abs(d+2.4*grain-1.2*fold);
        half wide=exp2(-.0023*bend*bend);
        half flash=1-smoothstep(1.2,4.4,caustic+5*edge-5*fold);
        half blade=1-smoothstep(.047,.165,abs(across-.377)+.006*abs(d));
        half ray=1-smoothstep(.008+dx*.24,.034+dx,abs(across-.718));
        half strand=1-smoothstep(.008+dx*.28,.063+dx,abs(across-.21));
        half sun=wide*(.063+.053*width)+flash*(.156+.19*fold)*thin;
        half crown=smoothstep(1356,1400,p.y);
        half ribbon=(.12*ray+.135*strand)*root*(.42+.58*thin);
        half tipShade=1-smoothstep(.895,1,t);
        half luster=smoothstep(.17,.81,i.paint.r)*lerp(.42,1,band);
        half gleam=.39*sun+.17*blade+.56*ribbon+.15*crown*fold+.103*spec;
        if(fringe)
        {
            half tip=smoothstep(.46,.99,t);
            half fade=smoothstep(1287,1320,p.y)*(1-smoothstep(1335,1360,p.y));
            silk=lerp(silk,half3(.578,.529,.714)+half3(.063,.064,.068)*(fold+grain),fade*.48);
            silk+=half3(.18,.155,.17)*tip;
            gleam=.48*gleam+.04*flash;
            silk*=1-.30*smoothstep(1338,1370,p.y);
            opacity=1-tip*(.66-.29*smoothstep(.7,1,edge));
        }
        else if(longLock)
        {
            float y=p.y-1188+8.2*sin(2.1*seed)+9*fold;
            half streak=1-smoothstep(.025,.19,abs(across-.53)+.0044*abs(y+8*grain));
            silk*=.84+.12*fold;
            gleam+=.296*streak+.217*exp2(-y*y/530)*saturate(.29+fold+.52*grain);
            opacity=1-.13*smoothstep(.56,.97,t);
        }
        // 다발이 흐르는 방향으로 길게 빛을 잇고 좁은 정점에서만 반짝이게 한다.
        float slash=across-.364+.097*sin(seed*1.7+4*t);
        float ridge=abs(slash)+.006*abs(bend+6*grain);
        half filament=1-smoothstep(.003+dx*.21,.022+dx*.8,abs(slash-.217));
        half draw=1-smoothstep(.048,.207,ridge);
        half split=thin*smoothstep(.20,.69,sin(phase+.65)*cos(phase*.37));
        half shine=gleam+.13*filament*thin+.16*draw*(.54+split);
        silk*=1-.116*split;
        // 명암 경계는 큰 덩어리에 맞추고 빛이 닿는 가장자리는 가늘게 갈라 준다.
        float flow=abs(slash-.192)+.003*abs(bend+12*fold);
        half vane=1-smoothstep(.025,.109,flow+.047*grain);
        half brush=smoothstep(.27,.65,fold+.29*grain);
        half cap=smoothstep(1286,1327,p.y)*(1-smoothstep(1376,1409,p.y));
        half brushstroke=(fringe?.15:1)*cap*(.139*brush+.33*vane+.13*flash);
        if(longLock)
        {
            float wave=p.y-1184+sign(p.x)*12+4*grain;
            float h=abs(across-.51+.083*sin(seed+wave*.059));
            half spear=1-smoothstep(.061,.192,h+.0029*abs(wave));
            brushstroke+=(.074+.241*spear+.087*brush)*(1-smoothstep(1204,1244,p.y));
        }
        // 모발을 가로지르는 넓은 반사를 정수리에서 관자놀이로 기울인다.
        // 다발마다 다른 결의 끝만 뾰족하게 갈라져 띠처럼 연결되지 않는다.
        float arc=p.y-1327-.48*size+.19*(p.z-83);
        float stroke=arc+6*fold+6*grain+3*sin(seed+4*t);
        half halo=exp2(-arc*arc*.00149);
        half flare=1-smoothstep(1.3,6.8,abs(stroke)+edge*5.6-4*brush);
        half flicker=1-smoothstep(.035,.195,abs(slash-.19)+.006*abs(stroke));
        half faceLight=smoothstep(1,69,p.z)*(1-under);
        half crest=faceLight*(.098*halo+(.41*flare+.187*flicker)*(.19+.81*thin));
        // 밝은 이랑과 그 아래로 겹친 머리카락을 분리한다. 넓은 면은 빛을 따라 완만하게 변한다.
        half groove=smoothstep(.39,.96,edge)*(.51+.49*(1-fold));
        half hollow=(1-smoothstep(.21,.8,i.paint.r))*root;
        silk*=1-(.30*groove+.19*hollow)*(1-.56*under);
        half comb=thin*(1-smoothstep(.006,.045+dx*.42,abs(slash-.205+.038*grain)));
        crest+=(.163*comb+.031*grain)*root*(1-under);
        crest+=.145*spec*(.45+.55*brush)*root;
        half falloff=lerp(.62,1,faceLight)*lerp(.87,1,crown);
        silk+=pearl*_Gloss*((shine+brushstroke)*falloff*luster+crest*(.7+.3*band))*tipShade;
        silk+=pearl*.074*under*width;
        half trough=smoothstep(.25,.86,abs(sin(phase*.235)))*thin;
        silk*=1-.062*trough;
        // 은백색의 넓은 면을 따라 가장자리에서만 자줏빛 선을 모은다.
        half rule=smoothstep(.842-.35*dx,1.012+.66*dx,edge);
        half pencil=thin*(1-smoothstep(.003,.018,abs(across-.853)))*root;
        silk*=1-.444*rule-.191*pencil;
        silk*=lerp(.81,1,smoothstep(.42,.87,i.paint.r));
    }
    else
    {
        // 뒷머리와 묶은 리본은 원래 채색의 명암 범위만 조정한다.
        half tone=dot(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb,half3(.3,.54,.16));
        half value=smoothstep(.14,.96,tone);
        float wave=p.x+.05*p.y+7.1*sin(.044*p.z+.036*p.y+.011*p.x);
        half lineTint=(.005*cos(wave*1.71)+.013*sin(wave*.48))*(1-smoothstep(.42,1.6,fwidth(wave)));
        silk=lerp(half3(.13,.114,.181),half3(.851,.813,.94),value);
        silk+=lineTint+.112*spec*_Gloss;
    }
    half inward=(1-smoothstep(-16,17,p.z))*(1-smoothstep(51,72,size))*smoothstep(1100,1170,p.y)
        *(1-smoothstep(1238,1257,p.y))*smoothstep(-93,-48,p.z);
    half earShade=SoftSpot(float2((size-59)*.053,(p.y-1254)*.046))*(1-smoothstep(19,64,p.z))*smoothstep(-54,-9,p.z);
    half veil=(1-smoothstep(3,77,p.z))*(1-smoothstep(1272,1390,p.y));
    silk*=lerp(half3(.47,.433,.57),1,1-max(earShade,inward));
    silk*=lerp(1,half3(.835,.81,.916),veil);
    silk+=half3(.043,.043,.067)*smoothstep(1309,1392,p.y)*smoothstep(-64,65,p.z);
    silk*=lerp(_ShadowColor.rgb,1,.22+.78*band);
    silk*=.78+.22*smoothstep(.06,.52,nv);
    half trace=1-smoothstep(.026,.182,nv);
    silk*=1-.53*trace;
    half peak=max(silk.r,max(silk.g,silk.b));
    half extra=max(0,peak-.843);
    return max(.021,silk*((min(peak,.843)+.424*extra/(.424+extra))/max(.001,peak)));
}
