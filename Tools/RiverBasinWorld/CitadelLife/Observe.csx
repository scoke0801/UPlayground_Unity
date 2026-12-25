if(!Application.isPlaying||s.name!="RiverBasin4km")throw new Exception("플레이 확인");var player=UPlayGround.Manager.PartyManager.Instance.ActiveCharacter;var motor=player.ActorController.Motor;var cam=Camera.main;var yard=GameObject.Find("남문 일과");
var file="docs/work-status/evidence/citadel/routine.tsv";
var routines=yard.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcRoutine>();
var lines=new List<string>{"프레임\t초\t주민\t목표\t작업\t좌표\t거리"};
var end=Time.realtimeSinceStartup+65;float next=0;
EditorApplication.CallbackFunction sample=null;
sample=()=>{
var now=Time.realtimeSinceStartup;
if(!Application.isPlaying||!yard||now>end){EditorApplication.update-=sample;System.IO.File.WriteAllLines(file,lines);return;}
if(now<next)return;next=now+.45f;
foreach(var r in routines){var a=r.GetComponentInChildren<UPlayGround.NpcActor>();if(!a)continue;
var dest=r.Target;var pos=a.transform.position;
lines.Add(Time.frameCount+"\t"+now.ToString("F2")+"\t"+r.name+"\t"+(dest?dest.name:"-")+"\t"+r.IsWorking+"\t"+pos.ToString("F3")+"\t"+(dest?Vector3.Distance(pos,dest.position).ToString("F2"):"-"));}};
EditorApplication.update+=sample;return routines.Length;
