Shader "UPlayGround/Trials/GroundImprint"
{
 Properties { _Silk("거미줄",2D)="white"{} [Normal] _Relief("실결",2D)="bump"{} }
 SubShader
 {
  Tags {"Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Front ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   TEXTURE2D(_Silk);SAMPLER(sampler_Silk);
   TEXTURE2D(_Relief);SAMPLER(sampler_Relief);
   float4 _Phase, _Tint;
   struct V {float4 p:SV_POSITION;};
   V vert(float3 p:POSITION) {V v;v.p=TransformObjectToHClip(p);return v;}
   float key(float2 p){float3 h=frac(p.xyx*.1031);h+=dot(h,h.yzx+31.32);return frac((h.x+h.y)*h.z);}
   float noise(float2 p)
   {
    float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
    return lerp(lerp(key(a),key(a+float2(1,0)),b.x),lerp(key(a+float2(0,1)),key(a+1),b.x),b.y);
   }
   half4 frag(V v):SV_Target
   {
    float2 screen=v.p.xy/_ScaledScreenParams.xy;float depth=SampleSceneDepth(screen);
    #if !UNITY_REVERSED_Z
     depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
    #endif
    float3 world=ComputeWorldSpacePosition(screen,depth,UNITY_MATRIX_I_VP);
    float3 p=TransformWorldToObject(world);clip(.5-max(max(abs(p.x),abs(p.z)),abs(p.y)));
    float2 uv=p.xz+.5;
    float fade=1-smoothstep(.31,.49,abs(p.y));
    if(_Phase.x<0)
    {
     half4 tex=SAMPLE_TEXTURE2D(_Silk,sampler_Silk,uv);
     half3 n=UnpackNormal(SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv));
     float spec=pow(saturate(dot(n,normalize(float3(.37,.32,.88)))),22);
     float sparkle=pow(saturate(sin((length(p.xz)*13-_Phase.w*1.9)*3.15)),8);
     float weave=smoothstep(.33,.96,tex.a);
     float3 c=lerp(float3(.082,.012,.112),float3(.87,.6,1.25),weave)*tex.rgb;
     c+=float3(.75,.91,1.5)*spec*weave+float3(.68,.92,1)*sparkle*weave;
     return half4(c,fade*saturate(tex.a*1.24)*smoothstep(.0,.02,min(min(uv.x,uv.y),min(1-uv.x,1-uv.y))));
    }
    float r=abs(p.x)*2/max(.01,lerp(_Phase.x,1,uv.y));clip(1-r);
    float n=noise(world.xz*3.25)*.52+noise(world.xz*11)*.28+noise(world.xz*1.4)*.2;
    float edgeNoise=noise(world.xz*4.9)*.44+noise(world.xz*14)*.16+.4*n;
    float mask=(1-smoothstep(.56+.25*edgeNoise,.87+.13*edgeNoise,r))*smoothstep(0,.066,uv.y);
    if(_Phase.z < -1.5)
    {
       float speed=uv.y-_Phase.w*1.15;
       float flow=noise(float2(uv.x*31,speed*6));
       float foam=smoothstep(.52,.89,r+.19*flow);
       float border=1-smoothstep(0,.11,abs(r-.9));
       float crest=1-smoothstep(.0,.08,abs(_Phase.y-uv.y));
       float tail=smoothstep(0,.12,uv.y)*(1-smoothstep(.87,1,uv.y));
       float3 c=lerp(float3(.48,.035,.013),float3(2,.54,.15),saturate(border+foam*flow+crest*.58));
       return half4(c,fade*tail*(.13+border*.44+flow*foam*.29+crest*.34));
    }
    float edge=smoothstep(.65,.96,r);
    float wave=1-smoothstep(.0,.06,abs(_Phase.y-uv.y));
    if(_Phase.z<0)
       return half4(lerp(_Tint.rgb,float3(1,.31,.085),.25)*(.6+n+wave),mask*fade*(.21+.46*edge+.46*wave));
    float scorch=saturate((n-.27)*2.3+edge*.47);
    float3 c=lerp(float3(.037,.017,.038),_Tint.rgb,scorch*scorch);
    return half4(c+_Tint.rgb*wave*.43,mask*fade*(.29+.59*n)*_Phase.z*(1-smoothstep(_Phase.y-.042,_Phase.y,uv.y)));
   }
   ENDHLSL
  }
 }
}
