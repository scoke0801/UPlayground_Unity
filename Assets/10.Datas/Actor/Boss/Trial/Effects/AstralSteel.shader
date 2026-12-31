Shader "UPlayGround/Trials/AstralSteel"
{
 SubShader
 {
  Tags {"Queue"="Transparent-35" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   ZWrite On ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A {float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
   struct V {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;};
   float4 _Pulse;
   V vert(A a)
   {
    V o;o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(a.n);o.uv=a.uv;return o;
   }
   half4 frag(V i):SV_Target
   {
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=normalize(i.n);
    float r=i.uv.x;
    float3 metal=r<.5?float3(.048,.019,.096):r<1.5?float3(.68,.74,.99):float3(.99,.49,.096);
    float3 l=normalize(float3(.4,.7,-.36));
    float s=pow(abs(dot(n,normalize(l+v))),17);
    float rim=pow(1-saturate(abs(dot(v,n))),3);
    float sweep=pow(saturate(1-abs(i.uv.y-frac(_Pulse.x*.72)*2.9+.7)*4.5),3);
    float3 shine=metal*(.42+.91*abs(dot(l,n)))+s*.83+float3(.62,.32,1)*rim*.76;
    if(r>2.5)shine=lerp(float3(.42,.05,1.5),float3(2.4,1.2,2.5),.46+.28*sin(_Pulse.x*8-i.uv.y*3)+.26*_Pulse.y);
    return half4(shine+float3(.55,.23,.82)*(sweep+.35*_Pulse.y),1);
   }
   ENDHLSL
  }
 }
}
