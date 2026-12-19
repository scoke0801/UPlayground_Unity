// 정수리·앞머리·옆머리 다발의 UV를 가로 방향으로 통일해 끝단 외곽선을 정리한다.
void PortraitHair(float3 p, float2 uv, float group, half3 pigment, half3 tex,
                  half3 strand, half3 h, half facing, half nh, out half3 base,
                  out half3 gloss, out half3 edge, out half3 shade)
{
    float w=uv.x;
    float seed=frac(group)*7.7;
    float mode=floor(group);
    float width=abs(w*2-1);
    float tip=1-smoothstep(.0,.32,uv.y);
    float ink=smoothstep(.81,.99,width);
    float v=sin(seed*2+uv.y*7+w*14);
    float taper=saturate(1-.63*ink-.13*tip);
    float band=smoothstep(.32,.42,w)*(1-smoothstep(.67,.70,w));
    float focus=abs(dot(SafeNormalize(strand),h));
    float glint=pow(saturate(1-focus*focus),26)*smoothstep(.04,.75,nh);
    float swing=sin(w*8+seed)+.45*sin(w*19+seed);
    float fringe=mode==3?1:0;
    float arc=p.z-1538-.24*abs(p.x)-5.6*sin(p.x*.043)-2.25*swing;
    float hi=bell(arc/25)*smoothstep(.08,.67,facing)*smoothstep(-18,64,-p.y);
    float broad=bell((arc-1.6)/11)*smoothstep(-40,69,-p.y);
    float silk=bell((p.z-1497-16*sin(p.x*.027))/39)*smoothstep(48,105,p.y);
    float stroke=bell((w-.2-.04*sin(uv.y*13+seed))/.043);
    float peak=1-smoothstep(2,6,abs(arc+3));
    float streak=lerp(.34,1,band)*(.87+.13*v);
    float bounce=bell((p.z-1428)/84)*(.48+.52*band);
    half3 dye=max(pigment,half3(.006,.005,.011));
    base=dye*taper*(.47+.13*tex+.14*band+.032*v);
    base+=half3(.006,.004,.010)*bounce;
    base+=half3(.040,.019,.032)*fringe*tip;
    base+=half3(.016,.017,.029)*taper*(hi+silk)*(.62+.62*band);
    base+=half3(.012,.014,.021)*stroke*smoothstep(.12,.85,facing)*saturate(.40+hi+silk);
    gloss=half3(.70,.76,1.03)*taper*(.016*glint+.079*hi*(.40+.60*streak)+.042*broad*peak*streak+.022*silk*streak);
    gloss+=half3(.010,.010,.019)*smoothstep(.72,.96,nh)*streak;
    // 두꺼운 다발에만 비스듬한 붓자국을 남긴다.
    float flick=bell((arc+6-8*w)/3)*bell((w-.43-.18*sin(seed))/.16);
    gloss+=half3(.063,.062,.089)*flick*hi;
    // 등이 역광을 받을 때에도 큰 다발의 흐름을 따라 두 줄의 반사가 보인다.
    if(mode==5)
    {
        float crest=p.z-1510-.0026*p.x*p.x-9*sin(p.x*.033)-4*swing;
        float backGloss=bell(crest/24)+.72*bell((crest-2)/9);
        float backRim=bell((p.z-1190+26*sin(p.x*.046+.4*w))/42);
        float widthLight=taper*(.47+.53*streak);
        base+=half3(.010,.010,.016)*taper*band;
        base+=half3(.012,.010,.019)*backRim*widthLight;
        gloss+=half3(.039,.043,.064)*widthLight*(backGloss+.30*backRim);
    }
    edge=half3(.085,.094,.138)*(1-.62*ink);
    shade=half3(.46,.43,.60);
}

// 기존 눈동자와 속눈썹의 메시 경계에 맞춰 채색한다.
float PortraitDisc(float2 p, float r)
{
    float d=length(p);
    float aa=max(.022,.5*fwidth(d));
    return 1-smoothstep(r-aa,r+aa,d);
}

void PortraitFace(float3 p, float part, half3 occlusion, half3 tex,
                  half nl, half facing, inout half band, inout half3 base,
                  inout half3 gloss, inout half3 edge, inout half3 shade)
{
    float u=abs(p.x);
    float frontMask=smoothstep(18,46,-p.y);
    float z=p.z;
    float scalp=smoothstep(25,49,p.y)*smoothstep(1430,1462,z);
    // 흰자와 눈가에 드리운 그림자는 홍채 위치와 독립적으로 유지한다.
    float occ=1-dot(occlusion,half3(.54,.23,.23));
    float shadow=smoothstep(.16,.56,occ);
    float cheek=bell((u-52)/22)*bell((z-1464)/12)*frontMask;
    float blush=.65+.35*smoothstep(.24,.85,facing);
    float lip=bell((z-1426)/3.25)*bell(p.x/16)*frontMask;
    float mouthZone=bell((z-1426)/6)*bell(p.x/22)*frontMask;
    float nose=bell((z-1458)/6.4)*bell(u/6)*frontMask;
    float face=frontMask*(1-smoothstep(70,95,u));
    shade=half3(.88,.65,.70);
    band=lerp(smoothstep(-.16,.05,nl),.84+.16*smoothstep(-.4,.1,nl),face);
    base=lerp(base,half3(1,.80,.759),face*.15);
    base*=lerp(1,half3(.82,.59,.64),shadow*.82+.15*occ);
    base*=lerp(1,half3(1.008,.874,.923),cheek*blush);
    base=lerp(base,half3(.96,.62,.57),.78*mouthZone);
    base*=lerp(1,half3(1.02,.905,.95),lip);
    base*=lerp(1,half3(1,.805,.82),nose);
    float crease=bell((z-1425.3-.004*u*u+.45*bell(u/4.8))/.64)*(1-smoothstep(12.7,18.4,u))*frontMask;
    base=lerp(base,half3(.060,.013,.023),.93*crease);
    base=lerp(base,half3(.012,.010,.023),scalp);
    gloss+=.21*bell((z-1461.3)/1.28)*bell((p.x-1)/2.4)*frontMask;
    gloss+=.13*bell((z-1422.65)/.85)*bell((p.x+2.7)/3.2)*frontMask;
    gloss+=.15*bell((z-1467.1)/.82)*bell((u-54)/2.6)*frontMask;
    edge=half3(.12,.055,.061)*(1-scalp);
    if(part>.5 && part<1.5)
    {
        float2 iris=float2((p.x+.42-sign(p.x)*_Iris.x)/_Iris.z,(z-_Iris.y)/_Iris.w);
        float2 pupil=iris-float2(.0,.12);
        float rad=length(iris);
        float red=smoothstep(.0,.95,-iris.y+.46);
        float ring=1-smoothstep(.79,.97,rad);
        float petal=pow(abs(sin(atan2(iris.x,iris.y+.0001)*8)),7)*smoothstep(.25,.75,rad);
        float core=PortraitDisc(pupil*float2(1.26,.88),.283);
        half3 ruby=lerp(half3(.072,.013,.038),half3(.562,.049,.095),red);
        ruby+=half3(.20,.058,.039)*petal*red;
        ruby+=half3(.22,.072,.082)*bell((rad-.69)/.12)*red;
        // 홍채 아래에서 반사되는 반달과 바깥쪽의 가는 짙은 테.
        float crescent=bell((length(iris-float2(0,.13))-.74)/.051)*red*smoothstep(.1,.41,-iris.y);
        ruby+=half3(.28,.139,.071)*crescent;
        base=lerp(half3(.041,.009,.022),ruby,ring);
        base=lerp(base,half3(.030,.004,.021),core);
        base*=lerp(.86,1.0,smoothstep(.18,.92,-iris.y+.4));
        float pin=PortraitDisc(iris-float2(-.34,.252),.158);
        float spark=PortraitDisc(iris-float2(-.56,.125),.055);
        float reflected=PortraitDisc(iris-float2(.545,-.395),.089);
        gloss=(pin+spark*.69)*half3(1.44,1.28,1.24)+reflected*half3(.95,.69,.60);
        gloss+=half3(.21,.063,.042)*bell((iris.y+.63)/.13)*ring;
        edge=0;
        band=1;
    }
    else if(part>1.5 && part<2.5)
    {
        base=lerp(half3(.014,.005,.013),half3(.021,.009,.018),smoothstep(14,68,u));
        float sheen=bell((u-48)/10)*bell((z-1493)/2.6);
        gloss=half3(.051,.017,.027)*sheen;
        base+=half3(.017,.005,.008)*smoothstep(1490,1497,z);
        edge=0;
    }
    else if(part>2.5 && part<3.5)
    {
        base=lerp(half3(.115,.055,.066),half3(.043,.025,.045),smoothstep(18,36,u));
        gloss=0;
        edge=0;
    }
    else if(part>4.5)
    {
        base=lerp(half3(.42,.195,.18),half3(.034,.012,.021),smoothstep(1479,1492,z));
        gloss=0;
        edge=0;
    }
}
// 동정 단면의 밝은 실과 안쪽 먹선, 저고리와 고름 사이의 접촉 그림자.
void PortraitFabric(int id, float3 p, float2 uv, int region, half satin, half shine, half facing,
                    inout half3 base, inout half3 gloss, inout half3 edge)
{
    if(id==8 && region==4)
    {
        float u=uv.x;
        float seam=bell((u-.267)/.022)+.62*bell((u-.913)/.019);
        float contact=smoothstep(.86,1,u);
        half pale=(1-smoothstep(.217,.224,u));
        half3 silk=half3(.023,.020,.038)*(.75+.25*bell((u-.52)/.27));
        silk+=half3(.041,.035,.052)*seam;
        float piping=bell((u-.837)/.030);
        float thread=bell((u-.898)/.011);
        silk=lerp(silk,half3(.125,.012,.031),piping);
        silk+=half3(.19,.13,.080)*thread;
        float2 weave=frac(float2((u-.32)*2.55,uv.y*32))-.5;
        float twill=bell((abs(weave.x)+abs(weave.y)-.31)/.044);
        silk+=half3(.012,.010,.014)*twill*smoothstep(.30,.43,u)*(1-smoothstep(.65,.76,u));
        base=lerp(silk,half3(.825,.752,.714),pale)*(1-.46*contact);
        gloss=half3(.014,.013,.024)*shine*(.54+.46*seam);
        edge=half3(.04,.035,.052);
    }
    if(id==0)
    {
        float upper=smoothstep(1090,1150,p.z)*smoothstep(0,85,-p.y);
        float x=p.x-.64*(p.z-1329);
        float fold=bell((x+33)/4)*smoothstep(1260,1290,p.z);
        float knot=bell((p.x+20)/62)*bell((p.z-1262)/22);
        float ribbon=bell((p.x+38)/24)*smoothstep(1020,1093,p.z)*(1-smoothstep(1247,1279,p.z));
        base*=1-(.32*fold+.42*knot+.24*ribbon)*upper*(1-satin);
        base*=lerp(1,half3(.83,.78,.92),satin);
        // 어깨에서 소매로 넘어가는 봉제선과 허리단의 좁은 실선.
        float shoulder=abs(p.x)-142+.18*(p.z-1300);
        float side=smoothstep(1224,1282,p.z)*(1-smoothstep(1335,1368,p.z));
        float belt=bell((p.z-1139)/.92)+.58*bell((p.z-1134)/.68);
        float fore=smoothstep(3,30,-p.y);
        float coat=bell((abs(p.x)-83)/15)*bell((p.z-1282)/58);
        base*=1-.34*coat*fore;
        base*=1-.42*side*bell(shoulder/2.4);
        base+=half3(.027,.024,.038)*side*bell((shoulder-3.5)/1.3);
        if(region==3)base+=half3(.105,.035,.042)*belt;
        // 고름 매듭에서 양 갈래로 떨어지는 주름과 빛의 차이를 살린다.
        float cord=satin*fore*smoothstep(1030,1090,p.z)*(1-smoothstep(1260,1281,p.z));
        float bands=.5+.5*cos((p.x+.104*(p.z-1190))*.245);
        base*=1-cord*.22*bands;
        gloss+=half3(.056,.017,.021)*cord*pow(1-bands,3)*shine;
        gloss*=1-.21*satin;
        edge*=.64;
    }
}
// 꽃잎의 단면에 은테와 잎맥을 그린다. 머리핀과 고름이 같은 무늬를 쓴다.
void PortraitJewel(int id, float group, float2 uv, half nh, half nl, half facing, half3 n,
                   inout half3 base, inout half3 gloss, inout half3 edge)
{
    if(id==6)
    {
        float gem=pow(saturate(nh),75);
        float glow=bell((n.y+.52)*4.1)*smoothstep(.3,.87,facing);
        base=half3(.20,.004,.021)+half3(.41,.012,.049)*glow;
        base*=.44+.56*smoothstep(.05,.45,facing);
        gloss=half3(1,.87,.82)*gem+half3(.18,.022,.044)*pow(nh,16);
        edge=half3(.072,.013,.03);
    }
    if(id==6 && group>8.5)
    {
        base=half3(.075,.041,.054);
        gloss*=.12;
    }
    if(id==5 && group>5.5)
    {
        float s=abs(uv.x-.5)*2;
        float rim=smoothstep(.79,.94,s)+smoothstep(.90,.98,uv.y);
        float stripe=bell((s-.27)*18)*smoothstep(.1,.55,uv.y)*(1-smoothstep(.67,.91,uv.y));
        float groove=bell(s*8)*(1-smoothstep(.5,.99,uv.y));
        float core=smoothstep(.09,.61,uv.y);
        half3 metal=lerp(half3(.145,.078,.096),half3(.59,.52,.51),core);
        metal*=1-.39*groove-.24*stripe;
        metal=lerp(metal,half3(.72,.61,.51),saturate(rim));
        if(group>7.5)metal=half3(.64,.43,.25);
        float reflection=bell((n.y-.07)*6)*smoothstep(.02,.42,nl);
        base=metal*(.46+.38*smoothstep(0,.8,nl));
        gloss=half3(.81,.84,.93)*(.32*reflection+.73*pow(nh,48)+.15*pow(nh,9));
        edge=half3(.11,.09,.075);
    }
}
