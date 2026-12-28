"""격리 Play에서 Unity MCP execute_code로 보낼 본문을 만든다.
uv run python Tools/CharacterSkinRefinement/capture_evening.py after|lil|snow
촬영 기록의 '끝'을 확인한 뒤 다음 회차를 실행한다. 원본 에셋은 바꾸지 않는다.
"""
from pathlib import Path
import sys

SETUP = r'''
// 프로젝트의 설화 Snow_face 원본에서 조명에 관계된 값만 가져온다.
// 투영 채색과 정점 채색을 동일하게 비교하기 위해 조명 전 색을 현재 카메라로 굽는다.
var lil=Shader.Find("lilToon");
if(!lil||!lil.isSupported)return "lilToon 없음";
var folder="Assets/06.Shaders/";
var source=System.IO.File.ReadAllText(folder+"PlayerSkin.shader").Replace("UPlayground/Character/Player Skin","Hidden/PortraitAlbedoCapture");
var lighting=System.IO.File.ReadAllText(folder+"PlayerSkinLighting.hlsl").Replace("return half4(MixFog(color+edge*_ActorDissolveEdgeColor.rgb,i.fogLights.x),1);","return half4(albedo,1);");
source=source.Replace("#include \"PlayerSkinLighting.hlsl\"",lighting).Replace("#include \"Player","#include \"Assets/06.Shaders/Player").Replace("#include \"CharacterSilkFade","#include \"Assets/06.Shaders/CharacterSilkFade");
var flat=ShaderUtil.CreateShaderAsset(source,false);
if(!flat||ShaderUtil.ShaderHasError(flat)){
    string msg=flat?string.Join(" / ",ShaderUtil.GetShaderMessages(flat).Select(m=>m.message)):"없음";
    if(flat)UnityEngine.Object.DestroyImmediate(flat);
    return msg;
}
var priorAsync=ShaderUtil.allowAsyncCompilation;
ShaderUtil.allowAsyncCompilation=false;
var projection=RenderTexture.GetTemporary(HEIGHT*2/3,HEIGHT,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
projection.wrapMode=TextureWrapMode.Clamp;
var settings=System.IO.File.ReadAllText("output/PlayerSkin/Originals/0e760209f5ea4614b96203b4a42b42f8.mat");
var probe=new Material(lil);
foreach(var prop in "_AsUnlit _LightMinLimit _LightMaxLimit _MonochromeLighting _UseShadow _ShadowStrength _ShadowBorder _ShadowBlur _ShadowBorderRange _Shadow2ndBorder _Shadow2ndBlur _Shadow3rdBorder _Shadow3rdBlur _ShadowEnvStrength _ShadowMainStrength _ShadowReceive _Shadow2ndReceive _Shadow3rdReceive".Split(' ')){
    var hit=System.Text.RegularExpressions.Regex.Match(settings,"- "+prop+@": ([0-9.-]+)");
    if(hit.Success&&probe.HasProperty(prop))probe.SetFloat(prop,float.Parse(hit.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture));
}
probe.SetColor("_ShadowColor",new Color(.795f,.779f,.837f,1));
probe.SetColor("_Shadow2ndColor",new Color(.68f,.66f,.79f,1));
probe.SetColor("_Shadow3rdColor",new Color(0,0,0,0));
probe.SetColor("_ShadowBorderColor",new Color(.59f,.55f,.70f,1));
probe.SetTexture("_MainTex",projection);
probe.SetColor("_Color",Color.white);
System.IO.File.WriteAllText(root+"lil.txt",lil.name+" "+probe.GetFloat("_LightMinLimit")+" "+probe.GetFloat("_AsUnlit")+" "+probe.GetFloat("_ShadowStrength")+"\n");
'''
CLEANUP = r'''        ShaderUtil.allowAsyncCompilation=priorAsync;
        UnityEngine.Object.DestroyImmediate(flat);
        UnityEngine.Object.DestroyImmediate(probe);
        RenderTexture.ReleaseTemporary(projection);
'''
RENDER = r'''        var sources=new Dictionary<SkinnedMeshRenderer,Material[]>();
        var copies=new List<UnityEngine.Object>();
        try{
            foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){
                if(!skin.enabled||!skin.sharedMesh)continue;
                var slots=skin.sharedMaterials;
                if(!slots.Any(m=>m&&m.shader.name=="UPlayground/Character/Player Skin"))continue;
                sources.Add(skin,skin.sharedMaterials);
                for(int j=0;j<slots.Length;j++){
                    if(!slots[j]||slots[j].shader.name!="UPlayground/Character/Player Skin")continue;
                    var mat=new Material(flat);
                    copies.Add(mat);
                    mat.CopyPropertiesFromMaterial(slots[j]);
                    slots[j]=mat;
                }
                skin.sharedMaterials=slots;
            }
            if(sources.Count<1)throw new System.Exception("피부 재질 없음");
            cam.targetTexture=projection;
            cam.Render();
            cam.targetTexture=rt;
            foreach(var entry in sources){
                var r=entry.Key;
                var mats=(Material[])entry.Value.Clone();
                var model=new GameObject("lilToon 비교");
                copies.Add(model);
                model.layer=r.gameObject.layer;
                model.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                if(r.bones.Length==0)model.transform.localScale=r.transform.lossyScale;
                var baked=new Mesh();
                copies.Add(baked);
                r.BakeMesh(baked);
                var vertices=baked.vertices;
                var uv=baked.uv;
                if(uv.Length!=vertices.Length)uv=new Vector2[vertices.Length];
                var used=new bool[uv.Length];
                for(int j=0;j<mats.Length;j++){
                    if(!mats[j]||mats[j].shader.name!="UPlayground/Character/Player Skin")continue;
                    foreach(int vtx in baked.GetIndices(System.Math.Min(j,baked.subMeshCount-1)))used[vtx]=true;
                    var mat=new Material(probe);
                    copies.Add(mat);
                    mat.SetFloat("_Cull",mats[j].GetFloat("_Cull"));
                    mats[j]=mat;
                }
                var toClip=cam.projectionMatrix*cam.worldToCameraMatrix*model.transform.localToWorldMatrix;
                for(int j=0;j<vertices.Length;j++){
                    if(!used[j])continue;
                    var q=toClip.MultiplyPoint(vertices[j]);
                    uv[j]=new Vector2(.5f+q.x*.5f,.5f+q.y*.5f);
                }
                baked.uv=uv;baked.RecalculateBounds();
                model.AddComponent<MeshFilter>().sharedMesh=baked;
                var renderer=model.AddComponent<MeshRenderer>();
                renderer.sharedMaterials=mats;
                renderer.shadowCastingMode=r.shadowCastingMode;
                renderer.receiveShadows=r.receiveShadows;
                renderer.renderingLayerMask=r.renderingLayerMask;
                r.enabled=false;
            }
            cam.Render();
            System.IO.File.AppendAllText(root+"lil.txt",shots[k]+" "+sources.Count+"\n");
        }finally{
            foreach(var entry in sources){entry.Key.sharedMaterials=entry.Value;entry.Key.enabled=true;}
            foreach(var copy in copies)if(copy)UnityEngine.Object.DestroyImmediate(copy);
        }
'''
ORIGINAL = r'''            // 보관된 lilToon 얼굴·몸 재질의 값과 텍스처를 메모리에서만 복원한다.
            var originalShader=Shader.Find("lilToon");
            foreach(var rend in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){
                var list=rend.sharedMaterials;
                for(int jj=0;jj<list.Length;jj++){
                    var name=list[jj]?list[jj].name:"";
                    if(name!="Snow_face"&&name!="Snow_Skin")continue;
                    string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(list[jj]));
                    string yaml=System.IO.File.ReadAllText("output/PlayerSkin/Originals/"+guid+".mat");
                    if(!yaml.Contains("df12117ecd77c31469c224178886498e"))throw new System.Exception("셰이더 확인 필요");
                    var m=new Material(originalShader);
                    temp.Add(m);
                    int values=0;
                    foreach(System.Text.RegularExpressions.Match a in System.Text.RegularExpressions.Regex.Matches(yaml,@"(?m)^    - (_\w+): ([\d.eE+-]+)\s*$")){
                        string prop=a.Groups[1].Value;
                        if(m.HasProperty(prop)){
                            m.SetFloat(prop,float.Parse(a.Groups[2].Value,System.Globalization.CultureInfo.InvariantCulture)); ++values;
                        }
                    }
                    foreach(System.Text.RegularExpressions.Match c0 in System.Text.RegularExpressions.Regex.Matches(yaml,@"(?m)^    - (_\w+): \{r: (.+?), g: (.+?), b: (.+?), a: (.+?)\}")){
                        string prop=c0.Groups[1].Value;
                        if(!m.HasProperty(prop))continue;
                        var vec=new Vector4();
                        for(int ch=0;ch<4;ch++)vec[ch]=float.Parse(c0.Groups[ch+2].Value,System.Globalization.CultureInfo.InvariantCulture);
                        if(originalShader.GetPropertyType(originalShader.FindPropertyIndex(prop))==UnityEngine.Rendering.ShaderPropertyType.Color)m.SetColor(prop,vec);
                        else m.SetVector(prop,vec);
                        ++values;
                    }
                    foreach(System.Text.RegularExpressions.Match t0 in System.Text.RegularExpressions.Regex.Matches(yaml,@"(?m)^    - (_\w+):\r?\n        m_Texture: .*guid: (\w+),.*\r?\n        m_Scale: \{x: (.+?), y: (.+?)\}\r?\n        m_Offset: \{x: (.+?), y: (.+?)\}")){
                        string prop=t0.Groups[1].Value;
                        if(!m.HasProperty(prop))continue;
                        var img=AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(t0.Groups[2].Value));
                        if(!img)throw new System.Exception("원본 텍스처 없음 "+prop);
                        var st=new Vector4();
                        for(int ch=0;ch<4;ch++)st[ch]=float.Parse(t0.Groups[ch+3].Value,System.Globalization.CultureInfo.InvariantCulture);
                        m.SetTexture(prop,img);m.SetTextureScale(prop,new Vector2(st.x,st.y));m.SetTextureOffset(prop,new Vector2(st.z,st.w));
                        System.IO.File.AppendAllText(root+"snow.txt",name+" "+prop+" "+img.name+"\n");
                    }
                    System.IO.File.AppendAllText(root+"snow.txt",name+" "+values+" "+m.shader.name+" "+m.GetFloat("_LightMinLimit")+" "+m.GetFloat("_AsUnlit")+"\n");
                    list[jj]=m;
                }
                rend.sharedMaterials=list;
            }
'''


def prepare(mode):
    src=Path(__file__).with_name("Capture.csx").read_text(encoding="utf-8")
    people="Bom Mukhwa Geumhwi Danhong Seolhwa Eunseol Cheongun Woryeong".split()
    views="1230_face 1810_face 1930_face 2250_face" if mode=="lil" else "1230_face 1810_face 1930_face 2250_face 1930_neck 2250_right 1930_upper 2250_neck 0000_face 1930_right 1930_full lamp_face fx_face indoor_face"
    shots=[who+"_"+view for who in people for view in views.split()]
    if mode=="lil":
        # 첫 프레임은 투영용 셰이더 초기화에만 사용한다.
        shots.insert(0, "Seolhwa_0800_face")
        src=src.replace('if(!settled && (scene=="pose"||scene=="talk"||scene=="idle"))','if(!settled)')
        src=src.replace("var shots=",SETUP+"var shots=").replace("        if(actor)",CLEANUP+"        if(actor)",1)
        src=src.replace("        cam.Render();",RENDER)
    elif mode=="snow":
        shots=["Seolhwa_"+t+"_face" for t in "0800 1230 1810 1930 2250".split()]
        src=src.replace("var shots=", "var temp=new List<Material>();\nvar shots=")
        src=src.replace("        if(actor)", "        foreach(var m in temp)if(m)UnityEngine.Object.DestroyImmediate(m);\n        if(actor)",1)
        src=src.replace("            actor.SetActive(true);","            actor.SetActive(true);\n"+ORIGINAL)
    elif mode!="after":
        raise ValueError(mode)
    return (src.replace("CharacterSkinRefinement","CharacterSkinEvening")
            .replace("BATCH",mode).replace("HEIGHT","2160").replace("SHOTS"," ".join(shots)))


if __name__=="__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    print(prepare(sys.argv[1]))
