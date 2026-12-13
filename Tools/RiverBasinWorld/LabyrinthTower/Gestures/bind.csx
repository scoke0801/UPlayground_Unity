var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||scene.isDirty||!scene.path.EndsWith("/Preview/RiverBasin4km.unity"))return "CHECK_SCENE";
var tower=scene.GetRootGameObjects().Single(o=>o.name=="WB_LabyrinthTower_Cloudspire");
var type=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/02.Scripts/GameActor/Interface/InteractionGestureSO.cs").GetClass();
string[] names={"Wheel","Lift","Seal","Sight","Chest","WheelLow","WheelHigh"};
int[] frames={10,10,11,13,15,10,10};
float[] distance={.50f,.51f,1.43f,.42f,.79f,.50f,.50f};
var profiles=new ScriptableObject[names.Length];
var counts=new int[5];
Undo.IncrementCurrentGroup();
int group=Undo.GetCurrentGroup();
try{
for(int i=0;i<names.Length;i++){
string path="Assets/10.Datas/Environment/Cloudspire_"+names[i]+".asset";
var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/07.Animations/Player/Cloudspire/Cloudspire_"+names[i]+".anim");
if(!clip||!clip.humanMotion||clip.isLooping||frames[i]>=clip.length*clip.frameRate)throw new System.Exception(names[i]);
var profile=AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
if(!profile){
profile=ScriptableObject.CreateInstance(type);
var data=new SerializedObject(profile);
data.FindProperty("clip").objectReferenceValue=clip;
data.FindProperty("contactFrame").intValue=frames[i];
data.FindProperty("standOff").floatValue=distance[i];
data.FindProperty("fadeSeconds").floatValue=.12f;
data.FindProperty("approachSpeed").floatValue=3.6f;
data.ApplyModifiedPropertiesWithoutUndo();
AssetDatabase.CreateAsset(profile,path);
Undo.RegisterCreatedObjectUndo(profile,"탑 상호작용 모션");
}
profiles[i]=profile;}
foreach(var c in tower.GetComponentsInChildren<MonoBehaviour>(true)){
if(!c)continue;
int index=-1;
switch(c.GetType().Name){
case "DungeonWaterLevelInteractable":index=0;break;
case "DungeonLiftInteractable":if(c.name=="LiftLever")index=1;break;
case "DungeonSealInteractable":index=c.name=="ReadSight"?3:2;break;
case "DungeonTreasureChest":index=4;break;}
if(index<0)continue;
if(index==0||index==1){
var gripModel=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/CloudspireGrips.fbx");
var mesh=gripModel.transform.Find(index==0?"ValveGrip":"LiftGrip").GetComponent<MeshFilter>().sharedMesh;
var filter=c.GetComponent<MeshFilter>();
if(!mesh||!filter||mesh.subMeshCount!=1||c.GetComponent<MeshRenderer>().sharedMaterials.Length!=1)throw new System.Exception(c.name);
Undo.RecordObject(filter,"탑 손잡이 교체");
filter.sharedMesh=mesh;
PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
}
var so=new SerializedObject(c);
so.FindProperty("_gesture").objectReferenceValue=profiles[index];
if(index==0){
so.FindProperty("_lowGesture").objectReferenceValue=profiles[5];
so.FindProperty("_highGesture").objectReferenceValue=profiles[6];
}
so.ApplyModifiedProperties();
counts[index]++;}
if(!counts.SequenceEqual(new[]{7,12,66,1,2}))throw new System.Exception(string.Join(",",counts));
Undo.CollapseUndoOperations(group);
return new{counts,saved=UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)};
}catch{Undo.RevertAllDownToGroup(group);throw;}
