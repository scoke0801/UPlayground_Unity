// 깊이 및 그림자 패스와 같은 위치에서 자른다.
float DissolveHash(float3 cell)
{
 cell=frac(cell*0.3183099+0.17);
 cell*=19;
 return frac(cell.x*cell.y*cell.z*(cell.x+cell.y+cell.z));
}
half ClipDeathDissolve(float3 positionWS)
{
 half edgeIntensity=0;
 UNITY_BRANCH if (_ActorDissolve.x > 0)
 {
     float3 grid=positionWS*12;
     float3 cell=floor(grid);
     float3 t=frac(grid);
     t=t*t*(3-2*t);
     float2 row0=lerp(float2(DissolveHash(cell),DissolveHash(cell+float3(0,1,0))),
                      float2(DissolveHash(cell+float3(1,0,0)),DissolveHash(cell+float3(1,1,0))),t.x);
     float2 row1=lerp(float2(DissolveHash(cell+float3(0,0,1)),DissolveHash(cell+float3(0,1,1))),
                      float2(DissolveHash(cell+float3(1,0,1)),DissolveHash(cell+float3(1,1,1))),t.x);
     float noise=lerp(lerp(row0.x,row0.y,t.y),lerp(row1.x,row1.y,t.y),t.z);
     float height=saturate((positionWS.y-_ActorDissolve.y)*_ActorDissolve.z);
     float distanceToEdge=height+noise*0.22-lerp(-0.06,1.24,_ActorDissolve.x);
     clip(distanceToEdge);
     edgeIntensity=1-smoothstep(0,0.06,distanceToEdge);
 }
 return edgeIntensity;
}
void ClipCameraFade(float2 pixel)
{
 if (_ActorCameraVisibility < 1)
 {
  int2 cell=int2(fmod(floor(pixel),max(_DitherTex_TexelSize.zw,1)));
  half threshold=(LOAD_TEXTURE2D(_DitherTex,cell).r*255+1)/257;
  clip(_ActorCameraVisibility-threshold);
 }
}
