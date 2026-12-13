using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Content.Tests
{
    public sealed class SealHallTests
    {
        private const string Path = "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStoneMaze.prefab";
        private const string Prefix = "river_basin.stone_maze.";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private MonoBehaviour _trial;

        [SetUp]
        public void Open()
        {
            _root = PrefabUtility.LoadPrefabContents(Path);
            _trial = _root.GetComponentsInChildren<MonoBehaviour>(true).Single(b=>b && b.GetType().Name=="SealHallTrial");
        }

        [TearDown]
        public void Close()
        {
            if (_root) PrefabUtility.UnloadPrefabContents(_root);
        }

        [Test]
        public void 네_통로와_전이문과_전장의_연결을_확인한다()
        {
            var scripts = _root.GetComponentsInChildren<MonoBehaviour>(true);
            Assert.That(scripts.All(c=>c), Is.True);
            var lifts = scripts.Where(c=>c.GetType().Name=="DungeonLiftInteractable").ToArray();
            Assert.That(lifts.Length,Is.EqualTo(8));
            foreach(var lift in lifts)
            {
                var route = new SerializedObject(lift).FindProperty("_routes").GetArrayElementAtIndex(0);
                var target = (Transform)route.FindPropertyRelative("landing").objectReferenceValue;
                // Transform은 열거 가능하므로 자식 목록 대신 실제 문과 도착 좌표를 검사한다.
                Assert.That(target.parent, Is.Not.SameAs(lift.transform));
                Assert.That(Vector3.Distance(target.position, lift.transform.position), Is.GreaterThan(10f));
                Assert.That(target.parent.name,Is.EqualTo(lift.name));
            }
            var combat = scripts.Where(c=>c.GetType().Name=="DungeonBossEncounter").Select(c=>new SerializedObject(c)).ToArray();
            Assert.That(combat.Length,Is.EqualTo(14));
            Assert.That(combat.Select(c=>c.FindProperty("_defeatedFlag").stringValue).Distinct().Count(),Is.EqualTo(combat.Length));
            foreach(var (direction,radius,wing) in new[]{("북문",84,"North"),("동문",80,"East"),("남문",76,"South"),("서문",88,"West")})
            {
                var side=_trial.transform.Find(direction);
                Assert.That(side.Find("StoneMazeFloor_진입로").localPosition.z,Is.EqualTo(radius));
                var floor = _trial.transform.Find("Passages/StoneMazeFloor_"+wing).GetComponent<MeshCollider>();
                Assert.That(floor.sharedMesh,Is.Not.Null);
                var center = side.InverseTransformPoint(floor.bounds.center);
                Assert.That(center.z,Is.EqualTo(radius*.5f).Within(.05f));
                Assert.That(side.Find("봉인 철창").GetComponent<BoxCollider>().size.x,Is.EqualTo(6));
            }
        }

        [TestCase("North", "북문", -7, 13, 33, 51)]
        [TestCase("East", "동문", 32, 48, -7, 7)]
        [TestCase("South", "남문", -6, 6, -45, -31)]
        [TestCase("West", "서문", -55, -33, -14, 7)]
        public void 회랑_양끝과_전투_공간은_위아래가_막힌다(string wing, string gate,
            int minX, int maxX, int minZ, int maxZ)
        {
            var hub = _trial.transform;
            var side = hub.Find(gate);
            var roof = hub.Find("Passages/StoneMazeRoof_" + wing).GetComponent<MeshCollider>();
            Assert.That(roof.enabled && roof.gameObject.activeInHierarchy && !roof.isTrigger, Is.True);
            Assert.That(roof.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Ground")));
            Assert.That(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"), roof.gameObject.layer), Is.False);
            Assert.That(roof.sharedMesh, Is.SameAs(roof.GetComponent<MeshFilter>().sharedMesh));
            Assert.That(roof.GetComponent<MeshRenderer>().sharedMaterials.All(m => m), Is.True);

            void Covered(Vector3 p)
            {
                if (!roof.Raycast(new Ray(p + Vector3.up * 50, Vector3.down), out _, 45))
                    Assert.Fail($"{wing} 외부에서 하강할 수 있는 틈 {p}");
                if (!roof.Raycast(new Ray(p + Vector3.up * 2, Vector3.up), out var ceiling, 48)
                    || ceiling.distance < 3.5f)
                    Assert.Fail($"{wing} 천장 안쪽 충돌 누락 또는 높이 부족 {p}");
            }

            // 마당 외곽과 달리 양단의 좁은 연결부는 문 방향을 따라 검사한다.
            float end = side.Find("StoneMazeFloor_진입로").localPosition.z - 24;
            for (float r=24.125f; r<end; r+=.25f)
            for (float x=-2.5f; x<=2.5f; x+=.5f)
                Covered(side.TransformPoint(x, 0, r));
            for (int x=minX*2; x<=maxX*2; x++)
            for (int z=minZ*2; z<=maxZ*2; z++)
                Covered(hub.TransformPoint(x*.5f, 0, z*.5f));
        }

        [Test]
        public void 지붕에_착지해도_회랑_전투가_시작되지_않는다()
        {
            var arenas = _trial.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(c=>c.GetType().Name=="DungeonBossEncounter")
                .Select(c=>new SerializedObject(c))
                .Where(s=>s.FindProperty("_defeatedFlag").stringValue.StartsWith(Prefix+"passage."))
                .Select(s=>(BoxCollider)s.FindProperty("_arena").objectReferenceValue).Distinct().ToArray();
            Assert.That(arenas, Has.Length.EqualTo(2));
            foreach (var arena in arenas)
            {
                Assert.That(arena.bounds.max.y - _trial.transform.position.y, Is.LessThan(6f));
                Assert.That(arena.bounds.max.y - _trial.transform.position.y, Is.GreaterThan(3f));
            }
        }

        [Test]
        public void 회랑_보급품은_파괴할_수_있고_안뜰마다_상자가_독립적이다()
        {
            var scope = _trial.transform.Find("회랑 보급품");
            var scripts = scope.GetComponentsInChildren<MonoBehaviour>(true);
            var items = scripts.Where(c=>c.GetType().Name=="ReactiveEnvironmentObject").ToArray();
            Assert.That(items,Has.Length.EqualTo(24));
            foreach(var item in items)
            {
                var definition = new SerializedObject(item).FindProperty("_definition").objectReferenceValue;
                Assert.That(new SerializedObject(definition).FindProperty("reaction.canBreak").boolValue,Is.True);
            }
            var chests = scripts.Where(c=>c.GetType().Name=="DungeonTreasureChest").Select(c=>new SerializedObject(c)).ToArray();
            Assert.That(chests,Has.Length.EqualTo(4));
            var keys = chests.SelectMany(c=>new[]{c.FindProperty("_openedFlag").stringValue,c.FindProperty("_rewardClaimedFlag").stringValue});
            Assert.That(keys.Distinct().Count(),Is.EqualTo(8));
            Assert.That(chests.Select(c=>c.FindProperty("_requiredFlag").stringValue),
                Is.EquivalentTo(new[]{"","",Prefix+"passage.north",Prefix+"passage.west"}));
        }

        [TestCase(0,false,false,false)]
        [TestCase(1,true,false,false)]
        [TestCase(3,true,false,false)]
        [TestCase(7,true,true,false)]
        [TestCase(7,true,true,true)]
        [TestCase(7,false,true,true)]
        public void 완료한_시험만_복원하고_기존_상자를_보전한다(int seals,bool migrated,bool open,bool reward)
        {
            var type = _trial.GetType();
            var flagsType=type.Assembly.GetType("UPlayGround.Dialogue.GlobalFlagManager",true);
            var go=new GameObject("격리된 저장");
            go.SetActive(false);
            try
            {
                var flags=go.AddComponent(flagsType);
                type.GetField("_flags",Private).SetValue(_trial,flags);
                void Mark(string key) => flagsType.GetMethod("SetFlag").Invoke(flags,new object[]{Prefix+key,true});
                if (migrated) Mark("fourDoors");
                Mark("passage.north.kill.0");
                Mark("passage.west.kill.0");
                Mark("passage.west.kill.1");
                if (reward && migrated) Mark("guardian");
                string[] vows={"mage","knight","archer"};
                for(int i=0;i<3;i++) if((seals&(1<<i))!=0) Mark("vow."+vows[i]);
                type.GetMethod("Awake",Private).Invoke(_trial,null);
                type.GetMethod("Restore",Private).Invoke(_trial,null);
                bool Has(string key) => (bool)flagsType.GetMethod("GetFlag").Invoke(flags,new object[]{Prefix+key});
                Assert.That(Has("passage.north"),Is.False);
                Assert.That(Has("passage.west"),Is.True);
                var gates=(GameObject[])type.GetField("_gates",Private).GetValue(_trial);
                Assert.That(gates.Length,Is.EqualTo(4));
                Assert.That(gates.All(g=>g.activeSelf!=open),Is.True);
                Assert.That(_root.transform.Find("제단과 길 표식/미궁 보물상자").gameObject.activeSelf,Is.EqualTo(reward));
                Assert.That(((GameObject)type.GetField("_bridge",Private).GetValue(_trial)).activeSelf,Is.EqualTo((seals&2)!=0));
            }
            finally
            {
                type.GetField("_flags",Private).SetValue(_trial,null);
                Object.DestroyImmediate(go);
            }
        }
    }
}
