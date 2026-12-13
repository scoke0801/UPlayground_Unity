using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Gameplay.Encounter;
using Object = UnityEngine.Object;
using Trial = UPlayGround.Gameplay.World.SealHallTrial;

namespace UPlayGround.Editor
{
    public sealed partial class SealHallAuthoring
    {
        private static readonly int[] Radii = { 84, 80, 76, 88 };
        private static readonly float[] Drops = { 6.3f, -4f, 11, 6.4f };
        private static readonly float[] ApproachLengths = { 16, 17, 25, 16 };

        /// <summary>기존 네 수호문을 보존하며 노천 회랑을 삽입한다.</summary>
        public static string AddPassages(bool apply)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("플레이 중");
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var hub = root.transform.Find("네 수호문");
                if (!hub || hub.Find("Passages")) return "이미 이관했거나 대상이 아님";
                var builder = new SealHallAuthoring { _hub = hub, _data = Data() };
                builder.PrepareMaterials();
                builder.Expand();
                if (apply && (!PrefabUtility.SaveAsPrefabAsset(root,Path,out bool ok) || !ok))
                    throw new InvalidOperationException("회랑 저장 실패");
                return $"회랑 구성 {hub.GetComponentsInChildren<DungeonBossEncounter>(true).Length}명, " +
                    $"상자 {hub.GetComponentsInChildren<DungeonTreasureChest>(true).Length}개, 저장 {apply}";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private void Expand()
        {
            string[] wings = { "_Library", "_Gallery", "_Crypt", "_Vestibule" };
            string[] rooms = { "별의 기록실", "활의 회랑", "방패의 석관실", "서문 전실" };
            string[] directions = { "북문", "동문", "남문", "서문" };
            var halls = _hub.Find("Halls").GetComponentsInChildren<MeshFilter>();
            for (int i=0;i<4;i++)
            {
                var side = _hub.Find(directions[i]);
                var shift = side.localRotation * Vector3.forward * (Radii[i] - 48);
                var meshes = halls.Where(m=>m.name.EndsWith(wings[i],StringComparison.Ordinal)).ToArray();
                if (meshes.Length != 4) throw new InvalidOperationException(rooms[i]);
                foreach (var mesh in meshes) mesh.transform.position += _hub.TransformVector(shift);
                _hub.Find(rooms[i]).localPosition += shift;
                foreach (var part in side.Cast<Transform>().Where(c=>c.localPosition.z>=48).ToArray())
                {
                    if (part.GetComponent<Light>()) part.localPosition += Vector3.forward * (Radii[i]-48);
                    else if (part.name.StartsWith("StoneMazeFloor_",StringComparison.Ordinal))
                        Object.DestroyImmediate(part.gameObject);
                }
                BuildRamp(side,Radii[i],ApproachLengths[i],-Drops[i]);
            }
            foreach (Transform t in _hub)
            {
                if (t.name!="수호자 전장" && !t.name.EndsWith(" 전이문",StringComparison.Ordinal)) continue;
                var p = t.localPosition;
                if (p.sqrMagnitude<1) continue;
                int i = p.z>30 ? 0 : p.z<-30 ? 2 : p.x>0 ? 1 : 3;
                t.localPosition += _hub.Find(directions[i]).localRotation * Vector3.forward * (Radii[i]-48);
            }
            var paths = Model("Passages",_hub,Vector3.zero);
            var north = paths.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Floor_North");
            if (north.bounds.center.z < _hub.position.z) paths.localRotation = Quaternion.Euler(0,180,0);
            foreach (var mesh in paths.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name.StartsWith("Decor_",StringComparison.Ordinal)) continue;
                mesh.name = "StoneMaze"+mesh.name;
                mesh.gameObject.layer = 3;
                mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }
            Encounter(Trial.NorthCourt,_data.northCourtGuards,P(3,42),21,20,new[]{P(-3,39),P(8,45)});
            Encounter(Trial.WestCourt,_data.westCourtGuards,P(-44,-3),24,22,new[]{P(-38,2),P(-46,-8)});

            var supplies = Node("회랑 보급품",_hub,Vector3.zero);
            var original = _hub.Find("별의 기록실/기록실 보급함").GetComponent<DungeonTreasureChest>();
            void Supply(string label,string key,Vector3 point,float yaw,bool guarded)
            {
                var chest = Object.Instantiate(original,supplies,false);
                chest.name = label;
                chest.transform.localPosition = point + Vector3.up*.02f;
                chest.transform.localRotation = Quaternion.Euler(0,yaw,0);
                Set(chest,"_openedFlag",key+".opened");
                Set(chest,"_rewardClaimedFlag",key+".claimed");
                Set(chest,"_requiredFlag",guarded ? key : "");
            }
            Supply("별뜰 보급함",Trial.NorthCourt,P(11.8f,42),-90,true);
            Supply("서문 경비대 보급함",Trial.WestCourt,P(-44,-13),0,true);
            Supply("궁수의 보급함",Trial.Prefix+"passage.east",P(40,6),180,false);
            Supply("기사의 보급함",Trial.Prefix+"passage.south",P(-5.6f,-38),90,false);

            const string folder = "Assets/03.Prefabs/Environment/ReactiveProps/PF_ReactiveFarm";
            var barrel = AssetDatabase.LoadAssetAtPath<GameObject>(folder+"Barrel.prefab");
            var vase = AssetDatabase.LoadAssetAtPath<GameObject>(folder+"Vase.prefab");
            void Cluster(float x,float z,float yaw,bool doubleBarrel)
            {
                var group = Node("깨지는 보급품",supplies,P(x,z),yaw);
                void Place(GameObject prefab,float u,float v,float turn,float scale)
                {
                    var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab,group)).transform;
                    t.localPosition=P(u,v);
                    t.localRotation=Quaternion.Euler(0,turn,0);
                    t.localScale=Vector3.one*scale;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                Place(barrel,0,0,18,1);
                Place(doubleBarrel ? barrel : vase,1.34f,.28f,51,doubleBarrel ? .94f : 1.8f);
                Place(vase,.87f,-.83f,118,1.45f);
            }
            Cluster(-6,49,8,true);
            Cluster(10,35,-38,false);
            Cluster(-53,-10,22,true);
            Cluster(-37,5,145,false);
            Cluster(46,-5,170,true);
            Cluster(35,5,12,false);
            Cluster(5,-43,90,false);
            Cluster(-5,-33,-80,true);
        }
    }
}
