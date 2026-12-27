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
    float warmth = smoothstep(-.34,.77,-p.y);
    float angle = atan2(p.y,p.x+.00001);
    float grain = cos(angle*18+radius*.6)*sin(angle*32-radius);
    float caustic = SoftSpot((p-float2(.035,-.642))/float2(.558,.316));
    half3 ruby = lerp(half3(.028,.0055,.011),half3(.344,.014,.027),warmth);
    ruby += _IrisColor.rgb*caustic*.58;
    half gem = SoftSpot((p-float2(-.23,-.71))/float2(.16,.079));
    ruby += half3(.17,.024,.02)*gem;
    ruby *= 1+.12*grain*warmth*(1-smoothstep(.03,.13,pixel));
    // 홍채 바깥쪽의 짧은 반사와 유리 안쪽의 어두운 초승달
    float lowerEdge = length((p-float2(-.036,.235))*float2(.93,1.15));
    half glint = 1-smoothstep(.015,.035+pixel,abs(lowerEdge-.927));
    ruby += half3(.115,.024,.018)*glint*warmth*SoftSpot((p+float2(.34,.49))*float2(2.31,2.19));
    ruby *= 1-.31*SoftSpot((p-float2(.55,-.36))*float2(5.7,4));
    half3 ink = half3(.022,.005,.012);
    ruby = lerp(ruby,ink,smoothstep(.74,.986,radius));
    float pupil = length((p-float2(0,-.006))*float2(1,.903));
    ruby = lerp(half3(.019,.006,.009),ruby,smoothstep(.27-pixel,.328+pixel,pupil));
    float roof = smoothstep(-.21,.329,uv.y+.012*uv.x*uv.x);
    half3 white = lerp(half3(.821,.632,.693),half3(.12,.076,.104),roof);
    half tear = smoothstep(1.15,1.96,abs(uv.x))*(1-smoothstep(-.49,.45,uv.y));
    white *= lerp(1,half3(.94,.8,.86),tear);
    white *= 1-.412*smoothstep(1.2,1.99,abs(uv.x));
    half3 iris = lerp(ruby,white,smoothstep(.99-pixel,.99+pixel,radius));
    float2 spot = p-float2(.108,.14)-.14*look-.042*sun;
    float pin = 1-smoothstep(.083-pixel,.083+pixel,length(spot*float2(1.104,.859)));
    float fleck = SoftSpot(float2((abs(p.x)-.79)/.126,(p.y-.073*p.x+.012)/.032));
    fleck += 1.4*SoftSpot((p-float2(.682,-.384))/float2(.087,.025));
    float shine = SoftSpot(spot/float2(.28,.22));
    iris *= lerp(1,half3(.54,.60,.67),smoothstep(-.21,.49,uv.y)*.74);
    iris += _Gloss*(pin*.96+shine*.026+fleck*.148)*saturate(.13/pixel);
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

half3 SilkHair(Interp i, half3 normal, half nv, half nl, half3 view, half3 light, out half opacity)
{
    // 원래 채색한 다발과 새로 다듬은 가닥에 같은 은회색의 명암 기준을 쓴다.
    float3 p = i.rest.xyz;
    half band = smoothstep(-.51,.57,nl);
    half tone = dot(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb,half3(.3,.54,.16));
    half value = smoothstep(.21,.925,tone);
    half3 silk = lerp(half3(.107,.094,.167),half3(.856,.823,.929),value);
    float t = i.uv.y;
    float u = i.uv.x;
    float edge = abs(u*2-1);
    float seed = i.paint.g*13.7;
    half sky = smoothstep(1120,1410,p.y);
    half facing = smoothstep(.05,.47,nv);
    half shine = pow(saturate(dot(SafeNormalize(view+light),normal)),13);
    opacity = 1;
    if (i.rest.w>.5)
    {
        // 한 다발의 둘레와 길이를 따라 흐르는 결. 정수리와 끝은 어둡고 굽은 부분만 밝다.
        float phase = u*51+2.4*sin(t*6+seed)+seed;
        half thread = sin(phase)*cos(phase*.641)*saturate(1-fwidth(phase)*.29);
        half width = 1-smoothstep(.27,.999,edge);
        half lobe = .5+.5*cos(10*u+sin(t*7.2+seed)+seed);
        half front = i.rest.w<1.5;
        float bend = 3.23*sin(7*u+seed)+2.69*thread;
        float high = p.y-1328-.143*abs(p.x)+bend+1.75*cos(seed*4.37);
        float shoulder = p.y-1170+13*sin(p.x*.071+seed*.09)+.8*bend;
        half upper = exp2(-high*high/132);
        half lower = exp2(-shoulder*shoulder/645);
        half slash = exp2(-high*high/21);
        half spread = .236+.322*width+.20*lobe+.084*thread;
        half lit = saturate(spread*(.66+i.paint.r*.41));
        half volume = lerp(.79,1,smoothstep(.2,.89,i.paint.b));
        half root = front ? smoothstep(.0,.32,t) : smoothstep(.05,.28,t);
        half weight = .29+.69*root;
        if (i.rest.w>2.5 && p.z<12) weight *= .64;
        silk = lerp(half3(.091,.081,.149),half3(.763,.728,.891),lit*weight*volume);
        silk *= (.81+.159*width)*lerp(.73,1.056,i.paint.r);
        // 이마에 내린 잔머리는 끝으로 갈수록 빛을 통과시킨다.
        half glow = smoothstep(.31,.77,t);
        silk += half3(.214,.195,.232)*glow*front*(.61+.39*width);
        half wash = (upper+.79*lower)*(.16+.17*width+.12*lobe)*lerp(1,.73,front);
        half peak = slash*width*smoothstep(.1,.8,lobe+.12*thread);
        half jet = exp2(-1300*pow(abs(u-.24-.055*sin(t*9+seed)),2));
        half splash = smoothstep(7,11,high+7*thread+12*width)*(1-smoothstep(12,16,high+7*thread));
        // 굽은 다발에 부딪힌 빛은 큰 색면과 가느다란 선으로 나눈다.
        half stroke = (1-smoothstep(.012,.034,abs(u-.71+.12*sin(5.8*t+seed))))*width;
        half cutLight = smoothstep(1,3.5,high+5*thread+3*lobe)*(1-smoothstep(5,8,high))*lobe;
        silk += _Gloss*half3(.97,.926,1.0)*(.279*peak+.467*wash+.164*jet+.122*splash+.195*cutLight+.156*stroke);
        half crown = smoothstep(1305,1370,p.y)*smoothstep(.43,.79,width);
        float cut = abs(u-.705+.137*sin(t*6.1+seed));
        half streak = (1-smoothstep(.016,.05,cut))*smoothstep(.09,.36,t);
        silk += _Gloss*half3(.96,.931,1)*(.179*streak+.178*crown*lobe);
        silk *= lerp(1,half3(.82,.78,.86),front*(1-smoothstep(0,.31,t)));
        half parting = SoftSpot(float2(p.x/17,(p.y-1371)*.088));
        half sweep = SoftSpot(float2((abs(p.x)-63)/28,(p.y-1314)*.023));
        silk += half3(.105,.107,.117)*(parting+.93*sweep)*(.34+.76*lobe);
        half sideLock = (1-smoothstep(1190,1250,p.y))*smoothstep(34,62,abs(p.x));
        silk *= 1-sideLock*(.19-.09*width+.17*(1-lobe));
        half contrast = .078+.262*sideLock;
        silk = max(half3(.116,.1,.159),silk+(silk-half3(.497,.468,.57))*contrast);
        // 강한 빛은 다발을 가로질러 갈라지고 끝에서 폭이 좁아진다.
        float flare = high+.92*bend+5.9*lobe;
        half shard = smoothstep(-6.8,-2.3,flare)*(1-smoothstep(.18,3.7,flare))*smoothstep(.16,.81,width);
        half filament = (1-smoothstep(.014,.09,abs(u-.41-.153*sin(7*t+seed))));
        silk += half3(.035,.039,.043)*sweep+_Gloss*half3(.251,.27,.259)*
            (shard*saturate(lobe-.21*thread)+.57*filament*lower);
        silk *= 1-.153*front*upper*(1-smoothstep(.22,.67,width));
        if (!front)
        {
            // 관자와 묶은 다발을 따라 붓끝 모양으로 좁아지는 반사광.
            silk *= 1-.17*smoothstep(29,48,abs(p.x))*(.44*crown+.86*upper);
            if (sideLock > 0)
            {
                float lengthwise = p.y-1200.5+sign(p.x)*13.9;
                float slant = abs(p.x)-60.8-.094*lengthwise+.51*bend;
                float strand = abs(slant)+.159*abs(lengthwise+5*thread+4*lobe);
                half brush = 1-smoothstep(3.4,6.8,strand);
                half narrow = 1-smoothstep(.7,1.8,abs(slant-2.57)+.052*abs(lengthwise));
                half shineBand = 1-smoothstep(4,21,abs(shoulder+18*thread+14*lobe+1.37*bend));
                half groove = 1-smoothstep(.21,.66,abs(thread+.54));
                half blade = smoothstep(.31,.64,width+.24*thread)*smoothstep(.2,.81,lobe);
                half wisp = smoothstep(.05,.45,thread+.7*streak);
                silk *= 1-sideLock*(.219*groove+.033+.072*(1-width)+.085*lower);
                half streaks = (.22*jet+.119*wisp*width)*(.81+.67*brush);
                half spot = .237*shineBand*blade+.083*lower*filament+brush*(.28+.17*wisp)+.127*narrow;
                silk += _Gloss*half3(.973,.974,1)*sideLock*(streaks+spot)*(1.033-.14*nl);
            }
        }
        float pix = clamp(fwidth(u),.001,.42);
        float rule = smoothstep(.854-.62*pix,1.008+.92*pix,edge);
        silk *= 1-.485*rule;
        float hairline = smoothstep(.6,.8,abs(sin(phase*.29)))*smoothstep(.8,1,abs(cos(phase*.54)));
        silk *= 1-.14*hairline*(1-smoothstep(.3,1.5,fwidth(phase)))*smoothstep(.15,.56,t);
        if (front)
        {
            // 중앙 가닥의 밝기를 모으고 꺾인 선을 따라 파편처럼 빛이 끊기게 한다.
            half veil = smoothstep(1301,1316,p.y)*(1-smoothstep(1351,1363,p.y));
            float notch = high-1.69+1.92*thread+1.7*width;
            half tuft = (1-smoothstep(1.09,5.18,abs(notch)))*smoothstep(.13,.82,width+.49*thread);
            half valueShift = .113*smoothstep(1328,1338,p.y)+.139*smoothstep(1345,1361,p.y);
            half3 silver = (half3(.611,.568,.716)-valueShift)*(.976+.081*lobe)+.056*thread;
            silver *= 1-.167*rule;
            silk = lerp(silk,silver,veil*.647);
            silk += half3(.37,.39,.36)*tuft*_Gloss;
            half tip = smoothstep(.44,.98,t);
            opacity = lerp(1,.397,tip)+.388*rule*tip;
            silk *= 1-(.071+.22*rule)*tip;
        }
        else if (i.rest.w<2.5) opacity = 1-.13*smoothstep(.56,.97,t);
    }
    else
    {
        // 뒷머리와 매듭에서 원래 색의 계조를 살린다.
        half side = smoothstep(20,62,abs(p.x));
        float d = p.y-1345+.34*abs(p.x);
        half broad = exp2(-d*d/380);
        float wave = p.x+.05*p.y+7.1*sin(.044*p.z+.036*p.y+.011*p.x);
        half fibre = (.004*cos(wave*1.71)+.006*sin(wave*.48))*(1-smoothstep(.42,1.6,fwidth(wave)));
        silk += half3(.87,.88,.93)*(.073*side*broad+fibre*smoothstep(.16,.5,tone));
        // 목 양쪽으로 보이는 뒷머리의 안쪽에 가느다란 결을 남긴다.
        half back = (1-smoothstep(-22,6,p.z))*(1-smoothstep(49,69,abs(p.x)))
                  *smoothstep(1121,1168,p.y)*(1-smoothstep(1230,1260,p.y));
        float nape = -114+71*smoothstep(1160,1240,p.y);
        back *= smoothstep(nape-6,nape+9,p.z);
        float inner = p.x+.036*p.z-1.7*sin(p.y*.051+.14*p.x)+1.19*sin(.54*p.x);
        half detail = saturate(1-.58*fwidth(inner));
        half strand = .032*sin(inner*1.12)-.084*smoothstep(.78,.997,cos(inner*1.61+.42));
        silk += back*half3(.97,.95,1.02)*(.079+detail*strand);
    }
    silk *= lerp(_ShadowColor.rgb,1,band);
    silk *= .764+.236*facing;
    silk *= .768+.232*smoothstep(.01,.155,nv);
    silk *= 1-.11*smoothstep(.8,1.0,sky)*smoothstep(37,70,p.z)*(1-smoothstep(1292,1395,p.y));
    silk += _Gloss*half3(.102,.098,.135)*shine;
    half crownTip = smoothstep(1363,1385,p.y)*(1-smoothstep(27,47,abs(p.x)));
    silk += half3(.068,.062,.075)*crownTip;
    // 귀를 감싼 옆머리 아래에 끊기지 않도록 그늘을 잇는다.
    half earShade = SoftSpot(float2((abs(p.x)-59)*.053,(p.y-1254)*.046))*
        (1-smoothstep(19,64,p.z))*smoothstep(-54,-9,p.z);
    silk *= lerp(1,half3(.494,.453,.586),earShade);
    return max(.024,silk);
}
