#ifndef UPG_ACTOR_SURFACE_CLIP
#define UPG_ACTOR_SURFACE_CLIP
  float DissolveHash(float3 cell)
  {
   cell=frac(cell*0.3183099+0.17);
   cell*=19;
   return frac(cell.x*cell.y*cell.z*(cell.x+cell.y+cell.z));
  }
  void ActorSurfaceClip_float(float3 positionWS, float4 state, out float alpha)
  {
   alpha = 1;
   UNITY_BRANCH if (state.x <= 0) return;
   float3 grid=positionWS*12;
   float3 cell=floor(grid);
   float3 t=frac(grid);
   t=t*t*(3-2*t);
   float2 row0=lerp(float2(DissolveHash(cell),DissolveHash(cell+float3(0,1,0))),
                    float2(DissolveHash(cell+float3(1,0,0)),DissolveHash(cell+float3(1,1,0))),t.x);
   float2 row1=lerp(float2(DissolveHash(cell+float3(0,0,1)),DissolveHash(cell+float3(0,1,1))),
                    float2(DissolveHash(cell+float3(1,0,1)),DissolveHash(cell+float3(1,1,1))),t.x);
   float noise=lerp(lerp(row0.x,row0.y,t.y),lerp(row1.x,row1.y,t.y),t.z);
   float height=saturate((positionWS.y-state.y)*state.z);
   float distanceToEdge=height+noise*0.22-lerp(-0.06,1.24,state.x);
   alpha = step(0, distanceToEdge);
  }
  // 소품의 기존 알파와 컷오프는 그대로 사용한다.
  void ActorPropClip_float(float3 positionWS, float4 state, float source, out float alpha)
  {
   float visible;
   ActorSurfaceClip_float(positionWS, state, visible);
   alpha = lerp(-1, source, visible);
  }
#endif
