if(EditorApplication.isPlayingOrWillChangePlaymode||s.isDirty||s.name!="RiverBasin4km")throw new Exception("편집 씬 확인");
var r=GameObject.Find("성채 생활 시설 일과").transform.Find("WorkShed").GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var so=new SerializedObject(r);var step=so.FindProperty("_steps").GetArrayElementAtIndex(0);
var p=(UPlayGround.Components.LivingWorld.NpcWorkPoint)step.FindPropertyRelative("point").objectReferenceValue;
if(p.PointId!="rb_district_WorkShed_0"||!p.HasSceneProp||!p.Alignment||p.Motion.name!="LW_Repair_P09R3")throw new Exception("이전 수선대 확인");
var point=new SerializedObject(p);
var tool=(Transform)point.FindProperty("_sceneProp").objectReferenceValue;
var table=p.transform.GetComponentsInChildren<Transform>().Single(x=>x.name=="RepairTable");
var timber=table.parent.Find("RepairTimber");
var set=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath("08bedc5265ba32f4c932ab4c6438ffc0"));
var end=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath("033cc6066ed400b4cae6b5f85019c2b5"));
if(!set||!end||!timber||!tool)throw new Exception("수선대 참조 확인");
Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
try{
foreach(var tr in new[]{table,timber,tool})Undo.RecordObject(tr,"목재 수선대 조정");
// 손잡이는 검지와 새끼손가락 사이를 지나고 평평한 머리 면은 목재 위에 놓인다.
tool.SetLocalPositionAndRotation(new Vector3(.188602f,.811609f,.450204f),Quaternion.AngleAxis(180,new Vector3(1,0,1)));
table.localPosition=new Vector3(0,0,.585f);
table.localScale=Vector3.Scale(table.localScale,new Vector3(1,.666f/.7f,1f));
timber.localPosition=new Vector3(-.257f,.671f,.654f);
timber.localScale=Vector3.Scale(timber.localScale,new Vector3(1.38f,1,.6f));
foreach(var tr in new[]{table,timber,tool})PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
point.FindProperty("_motion").objectReferenceValue=set;
step.FindPropertyRelative("endMotion").objectReferenceValue=end;
point.ApplyModifiedProperties();so.ApplyModifiedProperties();
Physics.SyncTransforms();
var actor=r.GetComponentInChildren<UPlayGround.NpcActor>();var cap=actor.GetComponent<CapsuleCollider>();
var route=step.FindPropertyRelative("waypoints");
var prev=((Transform)route.GetArrayElementAtIndex(1).objectReferenceValue).position;
var delta=p.transform.position-prev;
var a=prev+Vector3.up*(cap.radius+.04f);var b=prev+Vector3.up*(cap.height-cap.radius);
var hits=Physics.CapsuleCastAll(a,b,cap.radius,delta.normalized,delta.magnitude,-1,QueryTriggerInteraction.Ignore).Where(x=>!x.transform.IsChildOf(actor.transform)).ToArray();
if(hits.Length>0)throw new Exception(string.Join("/",hits.Select(x=>x.collider.name)));
Undo.CollapseUndoOperations(group);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(s);
return new object[]{p.Motion.name,cap.radius,cap.height,table.localScale.ToString("F4")};
}catch{Undo.RevertAllDownToGroup(group);throw;}
