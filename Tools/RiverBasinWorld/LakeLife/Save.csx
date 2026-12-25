if(scene.name!="RiverBasin4km"||Application.isPlaying||root.childCount!=31)throw new Exception("씬 확인");
var life=GameObject.Find("RiverBasin · 호수 마을 생활 일과");
if(life.transform.childCount!=27||life.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true).Length!=81)throw new Exception("작업점 확인");
var changes=scene.GetRootGameObjects().Where(g=>g.name.StartsWith("RiverBasin · 호수 마을 ")&&!g.name.Contains("시작 필드")).ToArray();
if(changes.SelectMany(g=>g.GetComponentsInChildren<MeshFilter>()).Any(f=>!f.sharedMesh&&f.name.StartsWith("CatchRack")))throw new Exception("메시 확인");
return UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)+" "+scene.isDirty+" "+life.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcRoutine>().Length;
