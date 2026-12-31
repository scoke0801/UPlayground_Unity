Shader "UPlayGround/Trials/Motes"
{
 SubShader
 {
  Tags {"Queue"="Transparent+24" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
  Pass
  {
   ZWrite Off Cull Off Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _Player;
   struct Attr {float4 pos:POSITION; float2 uv:TEXCOORD0; half4 c:COLOR;};
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR; float3 ray:TEXCOORD1;};
   V vert(Attr a)
   {
    V o;float3 p=TransformObjectToWorld(a.pos.xyz);
    o.ray=p-_WorldSpaceCameraPos;
    o.pos=TransformWorldToHClip(p);o.uv=a.uv*2-1;
    o.c=a.c;o.c.a*=smoothstep(.42,2.7,distance(_WorldSpaceCameraPos,p));return o;
   }
   float randomCell(float2 v)
   {
    float3 p=frac(v.xyx*float3(.1031,.103,.0973));
    p+=dot(p,p.yxz+33.33);
    return frac((p.x+p.y)*p.z);
   }
   float grain(float2 p)
   {
    float2 cell=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(randomCell(cell),randomCell(cell+float2(1,0)),f.x),
                lerp(randomCell(cell+float2(0,1)),randomCell(cell+1),f.x),f.y);
   }
   half4 frag(V i):SV_Target
   {
    half rr=dot(i.uv,i.uv);
    clip(.99-rr);
    float2 flow=i.uv*3.1;
    half n=grain(flow)*.65+grain(flow*2.65)*.25+grain(flow*6.8)*.1;
    half f=saturate(1-rr);
    half shell=f*f;
    half wisps=smoothstep(.21,.73,n+.17*f-.31*rr);
    half a=i.c.a*shell*(.15+.95*wisps);
    // 플레이어보다 카메라에 가까운 입자만 몸의 윤곽을 따라 부드럽게 줄인다.
    if(_Player.w>0)
    {
      float3 foot=_Player.xyz-_WorldSpaceCameraPos;
      float t=dot(foot.xz,i.ray.xz)/max(.0001,dot(i.ray.xz,i.ray.xz));
      float3 d=t*i.ray-foot;
      d.y-=clamp(d.y,.25,1.59);
      float coverage=(1-smoothstep(.26,_Player.w,length(d)))*smoothstep(.86,1.01,t);
      a*=1-.99*coverage;
    }
    half core=saturate(1-rr*3.8);
    return half4(i.c.rgb*(.62+n*.66+core*core*.74)*a,a*.91);
   }
   ENDHLSL
  }
 }
}
