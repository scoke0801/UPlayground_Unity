Shader "UPlayGround/FX/BladeWake" {
Properties { _Noise("소용돌이",2D)="gray"{} _Bend("굴절",Float)=.026 }
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Pass{
Cull Off ZWrite Off Blend One OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 3.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
TEXTURE2D(_Noise);SAMPLER(sampler_Noise);
float _Bend;
struct Out {float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float4 tint:COLOR;};
Out vert(float3 p:POSITION,float4 uv:TEXCOORD0,float4 tint:COLOR){Out o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.tint=tint;return o;}
float N(float2 p){return sqrt(saturate(SAMPLE_TEXTURE2D(_Noise,sampler_Noise,p).r));}
half4 frag(Out i):SV_Target{
float2 uv=i.uv.xy;
// 입자는 UV, AgePercent, StableRandomX 순으로 채운다. 리본은 음수로 나이를 기록한다.
bool isParticle=i.uv.z>=0;
float life=isParticle?i.uv.z:-1-i.uv.z;
float amp=isParticle?i.tint.a*(1-life*life)*saturate(life*17):i.uv.w;
float seed=i.uv.w;
float3 black=float3(.0016,.001,.005);
float3 plum=float3(.055,.016,.102);
if(isParticle){
float2 p=uv*2-1;
float r=length(p);
if(i.tint.r<.5){
float a=saturate(1-abs(p.x)-abs(p.y+.21*p.x)) * amp;
float3 chip=seed>.86?float3(.32,.146,.55):black;
return half4(chip*saturate(a*3),saturate(a*3));}
float2 flow=p*.32+seed*5+float2(life*.19,-life*.36);
float n=N(flow);
float v=N(flow*1.92+n*.32);
float f=smoothstep(.06,.53,1-r+(n-.55)*.8)*saturate(1-r*r);
float smoke=amp*f*smoothstep(.23,.68,n*.57+v*.43);
return half4(lerp(black,plum,.39*v*v)*smoke,smoke);
}
// 가로축은 검끝이 움직인 거리, 세로축은 칼날을 따라 잰 위치
float x=uv.x;
float y=uv.y;
float2 flow=float2(x*.255-life*.39,y*.76+life*.24);
float u=N(flow*.77)-.51;
float v=N(flow*1.45+u*.26)-.51;
float eddy=u+.56*v;
float q=y+eddy*(.07+.31*life)+.036*sin(x*3.5+life*5)*life;
float2 coord=float2(x*.21-life*.47,q);
float threads=N(coord*float2(1.03,4.5)+.12*v);
float fine=N(coord*float2(1.94,12.6)+.087*eddy);
float tide=N(coord*float2(1.12,1.7)+eddy*.13);
float crest=.945-.135*life*life;
float b=crest-q;
float width=saturate(.88-life*.61);
float fade=smoothstep(-.29,-.08,b)*(1-smoothstep(.79,1.01,b));
float mask=smoothstep(-.04,.026,b)*(1-smoothstep(.045,width,b));
float filaments=.54*threads+.26*tide+.2*fine;
float ink=smoothstep(.24,.51,filaments+mask*.31-.49*life-.107)*mask;
ink=saturate(ink*1.24+mask*(1-life)*.27);
float glint=exp2(-97*abs(b+.007+.019*v))*smoothstep(.21,.69,threads+.24*(1-life));
float rim=exp2(-18*abs(b))*saturate(threads+.27);
float3 tint=black+plum*(rim*.75+pow(saturate(filaments),4)*1.46);
float3 luster=(glint*float3(.24,.12,.41)+rim*plum*.91)*saturate(1-life*1.43);
float2 screen=GetNormalizedScreenSpaceUV(i.pos);
float2 normal=normalize(float2(ddy(q),-ddx(q))+.000001);
float2 bend=(float2(u,v)*1.72+normal*(.55+eddy)*sin(14*b+v*4))*_Bend;
bend.x*=_ScreenParams.y/_ScreenParams.x;
float wave=fade*(1-smoothstep(.03,.74,life));
if (_CameraOpaqueTexture_TexelSize.z < 2) return half4((tint*ink+luster)*amp*fade,ink*amp*fade);
float3 refractCol=SampleSceneColor(saturate(screen+bend*wave*amp));
float opacity=amp*fade;
return half4((lerp(refractCol,tint,ink)+luster)*opacity,opacity);
}
ENDHLSL
} }}
