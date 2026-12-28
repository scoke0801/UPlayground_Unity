// Unity MCP execute_code로 실행. 복제본만 변형한다. 결과 바이너리는 mesh.py에서 읽는다.
var folder = "output/CharacterSkinRefinement/";
System.IO.Directory.CreateDirectory(folder);
var info = new System.Text.StringBuilder();
if (Application.isPlaying)
{
    var session = UPlayGround.Tool.Editor.AgentMcp.UplaySession.Current;
    if (session == null || string.IsNullOrEmpty(session.saveFolder)) return "격리 세션 필요";
}
var preview = Application.isPlaying ? default(UnityEngine.SceneManagement.Scene) :
    UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var stage = new GameObject("피부 연결 검사");
if(preview.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage, preview);
stage.SetActive(false);
stage.hideFlags = HideFlags.HideAndDontSave;
var mesh = new Mesh();
var idle = AssetDatabase.GetDependencies(AssetDatabase.GUIDToAssetPath("68e508f578320314fa36b7bb3e77ff2a"))
    .Select(path=>AssetDatabase.LoadAssetAtPath<AnimationClip>(path)).FirstOrDefault(c=>c!=null);
// BakeMesh가 이미 로컬 스케일을 정점에 적용한다. 중복 적용하면 Head의 이동량이 왜곡된다.
// 본이 없는 표정 전용 렌더러는 보통의 모델 행렬을 사용한다.
Func<SkinnedMeshRenderer,Matrix4x4> toWorld = renderer=>renderer.bones.Length==0
    ? renderer.transform.localToWorldMatrix : Matrix4x4.TRS(renderer.transform.position,renderer.transform.rotation,Vector3.one);
try
{
    using(var writer = new System.IO.BinaryWriter(System.IO.File.Create(folder+"mesh.bin")))
    foreach(var id in "Bom Danhong Eunseol Cheongun Geumhwi Mukhwa Woryeong Seolhwa".Split(' '))
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/03.Prefabs/Actor/Player/Models/PlayerModel_"+id+".prefab");
        var actor = UnityEngine.Object.Instantiate(prefab,stage.transform,false);
        try
        {
            actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var anim = actor.GetComponentInChildren<Animator>(true);
            if(idle)idle.SampleAnimation(anim.gameObject,.5f);
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            var neck = anim.GetBoneTransform(HumanBodyBones.Neck);
            var origin = head.position;
            info.AppendLine(id+" "+origin.ToString("F4")+" "+(neck ? neck.position.ToString("F4") : "-"));
            foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var source = r.sharedMesh;
                var mats = r.sharedMaterials;
                if(!source || !mats.Any(m=>m && m.shader.name=="UPlayground/Character/Player Skin")) continue;
                if(!r.enabled){ info.AppendLine(r.name+" 렌더러 꺼짐"); continue; }
                mesh.Clear();
                r.BakeMesh(mesh);
                var convert = toWorld(r);
                var normal = convert.inverse.transpose;
                var p = mesh.vertices;
                var n = mesh.normals;
                var t = mesh.tangents;
                var c = mesh.colors;
                var uv = new List<Vector4>[4];
                for(int a=0;a<4;a++){ uv[a]=new List<Vector4>(); mesh.GetUVs(a,uv[a]); }
                var slots = new Dictionary<int,int[]>();
                for(int s=0;s<Math.Min(mats.Length,mesh.subMeshCount);s++)
                {
                    if(mats[s] && mats[s].shader.name=="UPlayground/Character/Player Skin")
                        slots[s] = mesh.GetTriangles(s);
                }
                var ids = slots.Values.SelectMany(x=>x).Distinct().Where(i=>{
                    var q=convert.MultiplyPoint3x4(p[i])-origin;
                    return Mathf.Abs(q.x)<.153f && q.y<.225f && q.y>-.215f && Mathf.Abs(q.z)<.205f;
                }).ToArray();
                if(ids.Length==0){info.AppendLine(r.name+" 범위 밖");continue;}
                var bones = r.bones;
                var bind = source.bindposes;
                var headRot = head.rotation;
                var headPos = head.position;
                var neckPos = neck ? neck.position : Vector3.zero;
                var keys = Enumerable.Range(0,source.blendShapeCount).Select(a=>source.GetBlendShapeName(a)).ToArray();
                var expr = Enumerable.Range(0,keys.Length).Where(a=>
                    System.Text.RegularExpressions.Regex.IsMatch(keys[a],@"smile|blink|mouth.?open|jaw.?open|(^|[_.])aa?$|웃|깜빡",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToArray();
                bool worn = true;
                for(var t0 = r.transform; t0 && t0!=actor.transform; t0=t0.parent) worn &= t0.gameObject.activeSelf;
                info.AppendLine(r.name+" "+(worn ? "활성" : "비활성")+" "+r.transform.lossyScale.ToString("F4")+" "+ids.Length+" / "+p.Length+" "+string.Join(" ",slots.Keys.Select(s=>mats[s].name))+" 키 "+string.Join(",",keys));
                writer.Write(id);
                writer.Write(r.name);
                writer.Write(string.Join(",",expr.Select(a=>keys[a])));
                writer.Write((neckPos.y-origin.y)*1000);
                writer.Write(slots.Count);
                foreach(var pair in slots)
                {
                    var m=mats[pair.Key];
                    writer.Write(m.name);
                    writer.Write(m.GetFloat("_Face"));
                    writer.Write(m.GetFloat("_Layout"));
                    writer.Write(pair.Value.Length);
                    foreach(int index in pair.Value)writer.Write(index);
                }
                foreach(var bone in new[]{head,neck})
                {
                    int b=Array.IndexOf(bones,bone);
                    var delta=b>=0 && b<bind.Length && bone?bone.localToWorldMatrix*bind[b]*r.transform.worldToLocalMatrix:Matrix4x4.zero;
                    for(int a=0;a<16;a++)writer.Write(delta[a]);
                }
                writer.Write(ids.Length);
                foreach(int i in ids) writer.Write(i);
                foreach(int i in ids)
                {
                    var q=(convert.MultiplyPoint3x4(p[i])-origin)*1000;
                    var v=n.Length>i?normal.MultiplyVector(n[i]).normalized:Vector3.zero;
                    var tan=t.Length>i?convert.MultiplyVector((Vector3)t[i]).normalized:Vector3.zero;
                    var color=c.Length>i?c[i]:Color.clear;
                    for(int a=0;a<3;a++)writer.Write(q[a]);
                    for(int a=0;a<3;a++)writer.Write(v[a]);
                    for(int a=0;a<3;a++)writer.Write(tan[a]);
                    for(int a=0;a<4;a++)writer.Write(color[a]);
                    foreach(var channel in uv)
                        for(int a=0;a<4;a++)writer.Write(channel.Count>i?channel[i][a]:float.NaN);
                }
                // Head와 Neck을 각각 10cm 옮겨, 실제 적용된 정점별 영향도를 얻는다.
                // Neck을 옮길 때 Head의 월드 위치를 고정해 자식의 영향을 분리한다.
                for(int pose=0;pose<7;pose++)
                {
                    if(neck)neck.position=neckPos+(pose==1?Vector3.right*.1f:Vector3.zero);
                    head.position=headPos+(pose==0?Vector3.right*.1f:Vector3.zero);
                    head.rotation=Quaternion.Euler(pose==4?30:pose==5?-30:0,pose==2?50:pose==3?-50:0,0)*headRot;
                    if(pose==6)foreach(int a in expr)r.SetBlendShapeWeight(a,85);
                    r.BakeMesh(mesh);
                    var pos=mesh.vertices;
                    var matrix=toWorld(r);
                    foreach(int i in ids)
                    {
                        var point=(matrix.MultiplyPoint3x4(pos[i])-origin)*1000;
                        for(int a=0;a<3;a++)writer.Write(point[a]);
                    }
                }
                if(neck)neck.position=neckPos;
                head.SetPositionAndRotation(headPos,headRot);
            }
        }
        catch(Exception e){info.AppendLine(e.ToString());}
        finally{UnityEngine.Object.DestroyImmediate(actor);}
    }
}
finally
{
    UnityEngine.Object.DestroyImmediate(mesh);
    UnityEngine.Object.DestroyImmediate(stage);
    if(preview.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
}
System.IO.File.WriteAllText(folder+"mesh-log.txt",info.ToString());
return info.Length+" 글자";
