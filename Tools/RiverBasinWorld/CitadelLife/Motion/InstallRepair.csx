if(Application.isPlaying||s.isDirty||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var r=GameObject.Find("성채 생활 시설 일과").transform.Find("WorkShed").GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var so=new SerializedObject(r);var step=so.FindProperty("_steps").GetArrayElementAtIndex(0);
var pt=(UPlayGround.Components.LivingWorld.NpcWorkPoint)step.FindPropertyRelative("point").objectReferenceValue;
var hub=((Transform)step.FindPropertyRelative("waypoints").GetArrayElementAtIndex(0).objectReferenceValue).position;
var actor=r.GetComponentInChildren<UPlayGround.NpcActor>();var cap=actor.GetComponent<CapsuleCollider>();var pos=pt.transform.position;
var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/LivingWorld/NPC/YeonmokRoutine.prefab").GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true).Single(p=>p.PointId=="lake.repair.work");
var repair=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath("08bedc5265ba32f4c932ab4c6438ffc0"));
if(!repair)throw new Exception("목재 수선 동작 누락");
if(pt.PointId!="rb_district_WorkShed_0"||pt.HasSceneProp||!source.Alignment||actor.ActorId!="NPC_Gen_S02_F_08")throw new Exception("수선 대상 확인");
Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
try{
Func<string,GameObject> put=path=>{
var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
var item=(GameObject)PrefabUtility.InstantiatePrefab(asset,s);
Undo.RegisterCreatedObjectUndo(item,"수선 도구 연결");
item.transform.SetParent(pt.transform,false);return item;
};
var station=put("Assets/03.Prefabs/LivingWorld/NPC/P09RepairWorkstation.prefab");
// 기존 작업대 앞의 좁은 공간에 받침을 맞춘다. 상판과 손 접촉점은 유지한다.
var table=station.transform.Find("RepairTable");
var tableScale=table.localScale;
table.localScale=new Vector3(tableScale.x,tableScale.y*.666f/.7f,tableScale.z*.31f);
table.localPosition=new Vector3(0,0,.585f);
var timber=station.transform.Find("RepairTimber");
timber.localPosition=new Vector3(-.257f,.671f,.654f);
timber.localScale=Vector3.Scale(timber.localScale,new Vector3(1.38f,1,.6f));
PrefabUtility.RecordPrefabInstancePropertyModifications(timber);
PrefabUtility.RecordPrefabInstancePropertyModifications(table);
var tool=put(AssetDatabase.GUIDToAssetPath("3d442d9dcb0a6714b881986ee7043af3")).transform;
tool.SetLocalPositionAndRotation(new Vector3(.188602f,.811609f,.450204f),Quaternion.AngleAxis(180,new Vector3(1,0,1)));
PrefabUtility.RecordPrefabInstancePropertyModifications(tool);
var point=new SerializedObject(pt);point.FindProperty("_sceneProp").objectReferenceValue=tool;
point.FindProperty("_motion").objectReferenceValue=repair;
point.FindProperty("_alignment").objectReferenceValue=source.Alignment;
var end=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath("033cc6066ed400b4cae6b5f85019c2b5"));
if(!end)throw new Exception("종료 모션");
step.FindPropertyRelative("endMotion").objectReferenceValue=end;
// 2초 준비 후 2초짜리 수선 동작을 8회 완료한 경계에서 정리한다.
step.FindPropertyRelative("seconds").floatValue=18f;
var approach=new GameObject("수선대 측면 접근").transform;
Undo.RegisterCreatedObjectUndo(approach.gameObject,"수선대 측면 접근");
approach.SetParent(r.transform,false);
approach.SetPositionAndRotation(pt.transform.TransformPoint(.59f,0,-.16f),pt.transform.rotation);
var route=step.FindPropertyRelative("waypoints");
route.arraySize=2;route.GetArrayElementAtIndex(1).objectReferenceValue=approach;
var pause=new SerializedObject(so.FindProperty("_rest").FindPropertyRelative("point").objectReferenceValue);
var idle=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath("b54ec2311fd7542469a78df5159f20eb"));
if(!idle)throw new Exception("휴식 모션");
pause.FindProperty("_motion").objectReferenceValue=idle;
pause.ApplyModifiedProperties();
point.ApplyModifiedProperties();so.ApplyModifiedProperties();
Physics.SyncTransforms();
var list=new List<string>();
foreach(var c in station.GetComponentsInChildren<Collider>())list.Add(c.name+" "+c.enabled+" "+c.isTrigger);
foreach(var segment in new[]{new[]{pos,hub},new[]{hub,pos},new[]{hub,approach.position},new[]{approach.position,pos},new[]{pos,approach.position},new[]{approach.position,hub}}){
var p=segment[0];
var a=p+Vector3.up*(cap.radius+.02f);var b=p+Vector3.up*(cap.height-cap.radius);var delta=segment[1]-p;
var hits=Physics.OverlapCapsule(a,b,cap.radius,-1,QueryTriggerInteraction.Ignore).Concat(Physics.CapsuleCastAll(a,b,cap.radius,delta.normalized,delta.magnitude,-1,QueryTriggerInteraction.Ignore).Select(h=>h.collider)).Where(c=>!c.transform.IsChildOf(actor.transform)).ToArray();
if(hits.Length!=0)throw new Exception("경로 충돌 "+string.Join("/",hits.Select(c=>c.name)));
}
if(!pt.HasSceneProp||pt.Motion!=repair)throw new Exception("연결 실패");
Undo.CollapseUndoOperations(group);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(s);
return new object[]{pt.Motion.name,tool.localPosition.ToString("F4"),list.ToArray()};
}catch{Undo.RevertAllDownToGroup(group);throw;}
