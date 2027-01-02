param(
    [ValidateSet('start','status','stop')] [string]$Action = 'start',
    [ValidatePattern('^[a-zA-Z0-9_-]+(,[a-zA-Z0-9_-]+)*$')] [string]$Actors = 'DitchDog',
    [ValidateSet('baseline','beginner','normal','expert')] [string]$Profile = 'baseline',
    [int]$Seed = 7411,
    [ValidateRange(1,300)] [int]$Seconds = 24,
    [switch]$Record
)
$ErrorActionPreference = 'Stop'
$call = switch ($Action) {
    'start' {
        if ($Actors -match '[^a-zA-Z0-9_,-]') { throw 'Actor ID' }
        $flag = $Record.IsPresent.ToString().ToLowerInvariant()
        $name = $Profile.ToLowerInvariant()
@"
if (UnityEngine.GameObject.Find("UplayDuelRunner")) return "UplayDuelRunner";
var dll = System.IO.File.ReadAllBytes("output/AgentMcp/Duel/UplayDuel.dll");
type = System.Reflection.Assembly.Load(dll).GetType("UplayDuel", true);
domain.SetData(key, type);
return type.GetMethod("Begin").Invoke(null, new object[] { "$Actors", "$name", $Seed, $Seconds, $flag });
"@
    }
    'status' { 'return type == null ? "Idle" : type.GetField("Status").GetValue(null);' }
    'stop' { 'return type == null ? "Idle" : type.GetMethod("Stop").Invoke(null, null);' }
}
@"
var domain = System.AppDomain.CurrentDomain;
const string key = "UPlayGround.AgentMcp.Duel";
var type = domain.GetData(key) as System.Type;
$call
"@
