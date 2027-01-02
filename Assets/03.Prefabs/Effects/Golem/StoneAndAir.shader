Shader "UPlayGround/Effects/GolemStudy/StoneAndAir"
{
    Properties
    {
        _Noise ("난류", 2D) = "gray" {}
        _Dust ("흙먼지", 2D) = "white" {}
        _RubbleMap ("암석",2D) = "gray" {}
        _Crack ("주 균열",2D) = "black" {}
        _Vein ("잔금",2D) = "black" {}
        _Mode ("형태",Float) = 0
        _Bend ("굴절", Range(0,.05)) = .019
        [HideInInspector] _Depth ("깊이", Float) = 0
        [HideInInspector] _Cull ("면", Float) = 0
        _Heat ("잔열", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull [_Cull] ZWrite [_Depth] Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Mode, _Bend, _Heat;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Dust); SAMPLER(sampler_Dust);
            TEXTURE2D(_RubbleMap); SAMPLER(sampler_RubbleMap);
            TEXTURE2D(_Crack); SAMPLER(sampler_Crack);
            TEXTURE2D(_Vein); SAMPLER(sampler_Vein);
            struct Input
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float3 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            struct Data
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                half4 tint : COLOR;
            };
            Data Vert(Input v)
            {
                Data o;
                o.world = TransformObjectToWorld(v.pos);
                if (_Mode > 4.5 && _Mode < 5.5)
                {
                    float a = v.uv.z;
                    float delay = .086*v.uv.x;
                    float lift = smoothstep(delay,delay+.08,a);
                    float settle = smoothstep(.52+delay,.89+delay,a);
                    o.world.y -= (1-lift+settle)*.58;
                    o.world.y += .042*sin(saturate((a-delay)*5)*3.14159)*v.uv.x;
                }
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.tint = v.tint;
                return o;
            }
            float noiseAt(float2 uv)
            {
                return sqrt(saturate(SAMPLE_TEXTURE2D(_Noise,sampler_Noise,uv).r));
            }
            half4 Frag(Data i) : SV_Target
            {
                float a = saturate(i.uv.z);
                float2 uv = i.uv.xy;
                float2 p = uv*2-1;
                float r = length(p);
                float alpha = i.tint.a;
                half3 col = i.tint.rgb;
                half3 ember = half3(1,.32,.046)*_Heat;
                if (_Mode < 1.5)
                {
                    // 주먹 앞의 압축면은 짧게 유지하고 뒤쪽의 소용돌이는 빠르게 찢는다.
                    float t = uv.x;
                    float y = p.y;
                    float flight = step(.5,_Mode);
                    float advect = a * lerp(1.52,6.8,flight);
                    float lag = lerp(a*2.05-t,t,flight);
                    float behind = saturate(lag*1.55);
                    float2 flow = float2(t-advect,y);
                    float swirl = noiseAt(flow*float2(.78,.33)+a*.24)-.5;
                    float eddy = noiseAt(flow*float2(1.7,.67)+swirl*.33)-.5;
                    float bend = (swirl+.48*eddy)*(.16+behind*.46);
                    float crossWind = y+bend-.08*sin(t*10+advect*2);
                    float2 coord=float2((t-advect)*1.85,crossWind+behind*.27*noiseAt(flow*1.6));
                    float mist = noiseAt(coord*float2(.76,1.2)+eddy*.08);
                    float streak = noiseAt(coord*float2(.75,3.9)+.077*swirl);
                    float fine = noiseAt(coord*float2(.87,9.5)+.04*eddy);
                    float edge = smoothstep(.04,.23,t)*(1-smoothstep(.8,1,t));
                    float front = smoothstep(-.065,.057,lag+.05*swirl-.09*y*y);
                    float end = 1-smoothstep(.11,.63,lag+.53*eddy+.24*mist+.13*swirl);
                    float body = lerp(front*end,1-smoothstep(a*24,a*24+.23,t),flight);
                    float3 faceNormal = normalize(i.normal);
                    float facing = abs(dot(faceNormal, GetWorldSpaceNormalizeViewDir(i.world)));
                    float vanish = smoothstep(.09,.54,facing);
                    float envelope = edge*body*(1-smoothstep(.51,.95,abs(y)))*vanish;
                    float core = exp2(-7.3*crossWind*crossWind);
                    float vapor = smoothstep(.20,.82,.53*mist+.32*streak+.15*fine+.4*swirl);
                    float pressure = exp2(-39*abs(lag-.03+.05*swirl-.09*y*y));
                    float ribbons = smoothstep(.45,.89,streak*.7+fine*.3+.15*mist);
                    float streams = noiseAt(coord*float2(1.26,16.7)+eddy*.13);
                    float swept = smoothstep(.36,.84,ribbons*.28+fine*.36+streams*.31+mist*.24);
                    float opacity = core*(.11*vapor+.57*swept+.19*ribbons*mist)*(.38+1.1*vapor) + pressure*.26;
                    float2 screen = GetNormalizedScreenSpaceUV(i.pos);
                    float2 direction = normalize(float2(ddx(y),ddy(y))+1e-7);
                    float2 tangent = float2(-direction.y,direction.x);
                    float2 shift = direction*(.64*sin(6*crossWind)+.63*eddy+.42*swirl)+tangent*(.76*swirl+pressure);
                    half3 refractCol = SampleSceneColor(saturate(screen+shift*_Bend*envelope*alpha));
                    float mask = saturate(envelope*alpha*(.8+.2*mist));
                    float shine = saturate(opacity*mask*lerp(.78,.59,flight));
                    return half4(lerp(refractCol*mask,col*1.14,shine), mask+shine*(1-mask));
                }
                if (_Mode < 2.5 || (_Mode > 4.5 && _Mode < 5.5))
                {
                    // 깨진 상단과 마모된 모서리, 어두운 틈을 구별한다.
                    float slab = step(4.5,_Mode);
                    float3 norm = normalize(i.normal);
                    float2 st = lerp(uv,i.world.xz*.38+i.world.y*float2(.48,.31),slab);
                    float3 albedo = SAMPLE_TEXTURE2D(_RubbleMap,sampler_RubbleMap,st).rgb;
                    float grain = noiseAt(st*4.6);
                    float chip = noiseAt(st*11.3);
                    float shade = lerp(1,uv.y,slab);
                    float key = saturate(dot(norm,float3(-.54,.81,.26)));
                    float rim = saturate(dot(norm,float3(.65,.52,-.55)));
                    float glint = smoothstep(.7,.9,grain)*chip;
                    float3 fresh = float3(1,.91,.8)*(.21+2.06*albedo)*(.35+.76*grain+.61*chip);
                    col = fresh*(.045+.26*key+.15*pow(rim,5)+glint*.12)*shade;
                    col += float3(.035,.059,.08)*shade*(.38+key);
                    col += ember*pow(1-a,11)*(.09+.64*saturate(-norm.y));
                    if (slab > .5) alpha = 1;
                }
                else if (_Mode < 3.5)
                {
                    float n = noiseAt(uv*.54+float2(.1,-.22)*a);
                    float billow = noiseAt(uv*1.1+float2(-.12,.05)*a+n*.07);
                    float smoke = SAMPLE_TEXTURE2D(_Dust,sampler_Dust,uv+(.13*a)*(n-.45)).r;
                    float density = sqrt(smoke)*(.73+.49*n+.21*billow);
                    alpha *= smoothstep(.07+.29*a,.74+.31*a,density)*(1-smoothstep(.46,1,r));
                    col *= .34+.56*n+.31*billow+.24*p.y;
                    col += ember*pow(1-a,8)*.34;
                }
                else if (_Mode < 4.5)
                {
                    // 깊은 틈, 부서진 부스러기와 접지 그림자를 같은 평면에서 합친다.
                    float n = noiseAt(uv*1.9);
                    float grit = noiseAt(uv*9.6);
                    float coarse = noiseAt(uv*.76);
                    float d = r+.19*(n-.5)+.16*(coarse-.5)+.064*(grit-.5);
                    float2 coord = uv+float2(grit-.5,n-.5)*.008;
                    float cut = sqrt(SAMPLE_TEXTURE2D(_Crack,sampler_Crack,coord).r);
                    float hair = sqrt(SAMPLE_TEXTURE2D(_Vein,sampler_Vein,coord*1.4-.2).r);
                    float crevice = saturate(1.93*cut+hair*.93);
                    float bed = (1-smoothstep(.32,.72,d));
                    float edge = 1-smoothstep(.66,.98,d);
                    float reach = smoothstep(-.04,.11,a*12-d);
                    float sand = smoothstep(.53,.84,grit)*edge;
                    float shade = max(.83*bed,edge*crevice*.86);
                    alpha *= saturate(shade+.28*sand)*reach;
                    float glow = pow(1-a,18)*saturate(1.5*cut+.15*hair)*(.45+1.9*n);
                    col = lerp(half3(.083,.068,.055)*(.41+grit),half3(.008,.006,.005),crevice);
                    col += ember*glow + .14*sand*(1-crevice);
                }
                else if (_Mode < 6.5)
                {
                    float n = noiseAt(uv*2.5+a*.085);
                    float d = abs(r-.78+.095*(n-.45));
                    float rim = exp2(-41*d)*(.64+n);
                    alpha *= (rim+.55*exp2(-10*d))*smoothstep(.08,.49,n)*(1-a);
                    col += ember*pow(1-a,3);
                }
                else if (_Mode < 7.5)
                {
                    alpha *= 1-smoothstep(.12,.96,r);
                    col *= 1.76;
                }
                else if (_Mode > 8.5)
                {
                    col = half3(.009,.008,.007);
                    alpha *= (1-smoothstep(.15,1,r))*.56*smoothstep(.067,.17,a)*(1-smoothstep(.53,.71,a));
                    return half4(col*alpha,alpha);
                }
                else
                {
                    alpha *= exp2(-7*r*r)*(1-smoothstep(.62,.98,r));
                    col *= 2.6;
                }
                // 바닥과 만나는 섬광과 먼지에 부드러운 경계를 만든다.
                if ((_Mode > 2.5 && _Mode < 3.5) || _Mode > 7.5)
                {
                    float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
                    float gap = LinearEyeDepth(depth, _ZBufferParams) - i.pos.w;
                    if (unity_OrthoParams.w < .5 && depth > 0 && depth < 1)
                        alpha *= smoothstep(0,.32,gap);
                }
                return half4(col*alpha,alpha);
            }
            ENDHLSL
        }
    }
}