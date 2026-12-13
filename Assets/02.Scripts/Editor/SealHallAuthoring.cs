using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Gameplay.World;
using UPlayGround.Gameplay.Encounter;
using Object = UnityEngine.Object;
using Cmd = UPlayGround.Gameplay.World.SealHallControl.Action;
using Trial = UPlayGround.Gameplay.World.SealHallTrial;

namespace UPlayGround.Editor
{
    /// <summary>석조 미궁 원본에서 보존할 내용을 복제하고 새 건물을 연결하는 일회성 저작 도구.</summary>
    public sealed partial class SealHallAuthoring
    {
        private const string Path = "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinStoneMaze.prefab";
        private const string Art = "Assets/WorldBuilder/SealHallsArt/";
        private const string Settings = "Assets/10.Datas/Environment/SealHalls.asset";
        private readonly Dictionary<string, Material> _mats = new();
        private readonly List<GameObject> _markers = new();
        private Transform _source, _hub, _altars;
        private Trial _trial;
        private SealHallSettingsSO _data;
        private GameObject _treasure;
        private Transform[] _original;
        private Terrain[] _terrain;
        private Vector3 _origin;

        /// <summary>일회성 이관. 원본 프리팹은 모든 요소가 연결된 뒤에만 저장한다.</summary>
        public static string Build(bool apply)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("플레이 중");
            var live = GameObject.Find("RiverBasinStoneMaze");
            if (!live || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(live) != Path)
                throw new InvalidOperationException("본편 미궁 인스턴스를 확인할 수 없다.");
            var target = PrefabUtility.LoadPrefabContents(Path);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                var builder = new SealHallAuthoring { _source = target.transform, _terrain = Terrain.activeTerrains,
                    _origin = live.transform.position };
                builder.Compose();
                var output = apply ? Path : Art + "Preview.prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(target, output, out bool saved) || !saved)
                    throw new InvalidOperationException("프리팹 저장 실패");
                return output;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            finally { PrefabUtility.UnloadPrefabContents(target); }
        }

        private void Compose()
        {
            if (_source.GetComponentInChildren<Trial>(true)) throw new InvalidOperationException("이미 이관된 미궁");
            _original = _source.Cast<Transform>().ToArray();
            _data = Data();
            PrepareMaterials();
            _hub = Node("네 수호문", _source, new Vector3(100, 4.55f, 35));
            _origin += _hub.localPosition;
            _trial = _hub.gameObject.AddComponent<Trial>();
            Set(_trial, "_settings", _data);
            var building = Model("Halls", _hub, Vector3.zero);
            var library = building.GetComponentsInChildren<Renderer>().First(r => r.name.StartsWith("Floor_Library"));
            if (library.bounds.center.z < _hub.position.z) building.localRotation = Quaternion.Euler(0,180,0);
            foreach (var mf in building.GetComponentsInChildren<MeshFilter>())
            {
                var t = mf.transform;
                if (t.name.StartsWith("Decor")) continue;
                if (t.name.StartsWith("Floor") || t.name.StartsWith("Wall") || t.name.StartsWith("Roof"))
                {
                    t.name = "StoneMaze" + t.name;
                    t.gameObject.layer = 3;
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
            }
            var bounds = library.bounds;
            if (Mathf.Abs(bounds.size.x - 60) > .2f || Mathf.Abs(bounds.max.y - _hub.position.y) > .05f)
                throw new InvalidOperationException("기준면 오류 " + bounds + " " + _hub.position);
            _altars = _source.Find("제단과 길 표식");
            _treasure = _altars.Find("미궁 보물상자").gameObject;
            _treasure.transform.localPosition = _hub.localPosition + Vector3.up * .025f;
            _treasure.SetActive(false);
            Set(_treasure.GetComponent<DungeonTreasureChest>(), "_requiredFlag", Trial.Defeated);
            Set(_trial, "_treasure", _treasure);
            Approaches();
            Library();
            Crypt();
            Gallery();
            Portals();
            Encounter(Trial.Unlocked, new[] { _data.guardian }, Vector3.zero, 41, 41,
                new[] { P(0,0) }, true);
            foreach (Transform old in _original)
                if (old != _altars) Object.DestroyImmediate(old.gameObject);
            foreach (var old in _altars.Cast<Transform>().ToArray())
                if (old != _treasure.transform) Object.DestroyImmediate(old.gameObject);
        }

        private static SealHallSettingsSO Data()
        {
            var d = AssetDatabase.LoadAssetAtPath<SealHallSettingsSO>(Settings);
            if (d) return d;
            d = ScriptableObject.CreateInstance<SealHallSettingsSO>();
            d.feedback = AssetDatabase.LoadAssetAtPath<DungeonMechanismFeedbackSO>("Assets/10.Datas/Environment/CloudspireMechanism.asset");
            d.initialShields = 2;
            d.linkedShields = new[] {3,7,6};
            d.spell = new[] { Cmd.Moon, Cmd.Star, Cmd.Sun, Cmd.Moon };
            const string squad = "Enemy_P09_Armor06_";
            d.archiveGuards = new[] { squad + "DualSword", squad + "SwordShield", squad + "Staff_F" };
            d.cryptGuards = new[] { squad + "SwordShield", squad + "DualAxe", squad + "DualSword" };
            d.galleryGuards = new[] { "Enemy_P09_Armor07_GreatSword", squad + "Staff_F", squad + "Staff_M" };
            d.northCourtGuards = new[] { squad + "DualSword", squad + "Staff_F" };
            d.westCourtGuards = new[] { squad + "SwordShield", squad + "DualAxe" };
            d.guardian = "BossShrineGuardian";
            AssetDatabase.CreateAsset(d, Settings);
            return d;
        }

        private static Vector3 P(float x, float z, float y = 0) => new(x,y,z);
        private static Transform Node(string name, Transform parent, Vector3 point, float yaw = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition = point;
            t.localRotation = Quaternion.Euler(0,yaw,0);
            return t;
        }

        private static void Set(Object target, string key, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(key) ?? throw new ArgumentException(key);
            switch (value)
            {
                case Object[] refs:
                    prop.arraySize = refs.Length;
                    for (int i = 0; i < refs.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
                    break;
                case string[] list:
                    prop.arraySize = list.Length;
                    for (int i = 0; i < list.Length; i++) prop.GetArrayElementAtIndex(i).stringValue = list[i];
                    break;
                case Object reference: prop.objectReferenceValue = reference; break;
                case string s: prop.stringValue = s; break;
                case bool b: prop.boolValue = b; break;
                case Cmd command: prop.enumValueIndex = (int)command; break;
                default: throw new ArgumentException(key);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>노멀의 탄젠트와 높이·금속 맵의 선형 채널을 보존한다.</summary>
        public static void ImportMaps()
        {
            foreach (string type in new[] { "Color","Normal","Height","Mask","Roughness" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + "Ashlar_" + type + ".png");
                importer.textureType = type == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = type == "Color";
                importer.alphaIsTransparency = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
        }

        private void PrepareMaterials()
        {
            Surface("Stone","d4cbb9",true);
            Surface("Floor","e9ddca",true);
            Surface("Slate","4b6176",true);
            Surface("Trim","ecdec4",true);
            Surface("Gold","c29546",false,.72f);
            Surface("Iron","303749",false,.6f);
            Surface("Banner","163363");
            Surface("Glass","66d4de",glow:1.25f);
            Surface("Moon","0badff",glow:1.18f);
            Surface("Star","9129ff",glow:1.18f);
            Surface("Sun","ff7009",glow:1.18f);
            Surface("Water","18506e",false,.35f,.25f);
        }

        private void Surface(string id, string hex, bool stone=false, float metal=0, float glow=0)
        {
            string path = Art + "SH_" + id + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                ColorUtility.TryParseHtmlString("#" + hex,out Color color);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Metallic",metal);
                mat.SetFloat("_Smoothness",stone ? .64f : .44f);
                if (stone)
                {
                    Texture2D Tex(string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Ashlar_"+kind+".png");
                    mat.SetTexture("_BaseMap",Tex("Color"));
                    mat.SetTexture("_BumpMap",Tex("Normal"));
                    mat.SetFloat("_BumpScale",.86f);
                    mat.SetTexture("_ParallaxMap",Tex("Height"));
                    mat.SetFloat("_Parallax",.012f);
                    mat.SetTexture("_MetallicGlossMap",Tex("Mask"));
                    mat.SetTexture("_OcclusionMap",Tex("Mask"));
                    foreach (string key in new[] { "_NORMALMAP","_PARALLAXMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP" })
                        mat.EnableKeyword(key);
                }
                if (glow > 0)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",(id=="Glass" || id=="Water" ? color : color.linear) * glow);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                AssetDatabase.CreateAsset(mat,path);
            }
            _mats.Add(id,mat);
        }

        private Transform Model(string id, Transform parent, Vector3 point, float yaw=0, string tint=null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Seal"+id+".fbx");
            if (!source) throw new InvalidOperationException("모델 누락 " + id);
            var result = Object.Instantiate(source,parent,false).transform;
            result.name = id;
            result.localPosition = point;
            result.localRotation = Quaternion.Euler(0,yaw,0);
            foreach (var r in result.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => {
                    string key=m.name.Replace("SH_","");
                    return _mats[key == "Glass" && tint != null ? tint : key];
                }).ToArray();
            return result;
        }

        private Transform Prop(string name, Transform parent, Vector3 point, float yaw = 0)
        {
            var source = _original.Select(o=>o.Find(name)).First(o=>o);
            var t = Object.Instantiate(source,parent,false);
            t.name = name;
            t.localPosition = point;
            t.localRotation = Quaternion.Euler(0,yaw,0);
            return t;
        }

        private static BoxCollider Box(Transform t, Vector3 size, bool trigger=false)
        {
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = trigger;
            box.size = size;
            box.center = Vector3.up * (size.y*.5f);
            return box;
        }

        private static Light Lamp(Transform parent, Vector3 p, Color color, float range, float intensity)
        {
            var light = Node("등불",parent,p).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        private Transform Button(Transform room, Vector3 p, Cmd action, string text="", string tint="Sun")
        {
            var t = Node(action.ToString(),room,p);
            t.gameObject.layer = 9;
            Box(t,new Vector3(1.4f,1.2f,1.4f),true);
            var control = t.gameObject.AddComponent<SealHallControl>();
            Set(control,"_trial",_trial);
            Set(control,"_action",action);
            Set(control,"_inscription",text);
            Model("Button",t,Vector3.up*.022f,0,tint);
            return t;
        }

        private void Approaches()
        {
            var gates = new List<GameObject>();
            string[] names = { "북문", "동문", "남문", "서문" };
            string[] hints = { "서가의 파수꾼을 물리치고 마법사의 책을 살피자.", "서고와 석관실의 문을 지나 두 빛을 가져오자.",
                "방패 세 개를 내려 불꽃을 지키자.", "세 석상의 시험을 마치면 대홀의 네 문이 열린다." };
            for (int i=0;i<4;i++)
            {
                var side = Node(names[i],_hub,Vector3.zero,i*90);
                var gate = Node("봉인 철창",side,P(0,23));
                Model("Gate",gate,Vector3.zero);
                gate.gameObject.layer = 3;
                Box(gate,new Vector3(6,6,.46f));
                gates.Add(gate.gameObject);
                Button(side,P(2,26.5f),Cmd.Inspect,hints[i]);
                for (int j=0;j<3;j++)
                {
                    var sigil = Model(new[] {"Star","Shield","Ring"}[j],side,P((j-1)*1.48f,25.27f,6.47f),180);
                    sigil.localScale = Vector3.one*.74f;
                    _markers.Add(sigil.gameObject);
                }
                Lamp(side,P(0,27,5),new Color(1,.71f,.4f),13,3);
                Lamp(side,P(0,13,6),new Color(.65f,.83f,1),19,4);
                Lamp(side,P(0,48.6f,4),new Color(1,.7f,.35f),11,3);
                Ramp(side,i);
            }
            Lamp(_hub,P(0,0,10),new Color(1,.86f,.65f),28,6);
            Set(_trial,"_gates",gates.ToArray());
            Set(_trial,"_lights",_markers.ToArray());
            var west = Node("서문 전실",_hub,P(-36,0));
            for (int sign=-1;sign<=1;sign+=2)
            {
                Prop("Dng_Brazier",west,P(-6,sign*5));
                Prop("Dng_Sarcophagus",west,P(6,sign*13),90);
                Prop("Dng_Pillar",west,P(-1,sign*9)).localScale = new Vector3(1.4f,2.5f,1.4f);
                Prop("Dng_Weapon_Rack",west,P(-9,sign*9),90);
            }
            Prop("기사 석상",west,P(-5,-10),215);
            Prop("궁수 석상",west,P(-5,10),55);
        }

        private float Ground(Vector3 point)
        {
            foreach (var terrain in _terrain)
            {
                var local = point-terrain.transform.position;
                var size = terrain.terrainData.size;
                if (local.x>=0 && local.z>=0 && local.x<size.x && local.z<size.z)
                    return terrain.SampleHeight(point)+terrain.transform.position.y-_origin.y;
            }
            throw new InvalidOperationException("지형 없음 " + point);
        }

        private void Ramp(Transform side,int i)
        {
            // 문턱과 풀밭을 잇는 경사면. 양 가장자리를 따라 별도 석재 띠를 깐다.
            Vector3 forward = side.localRotation*Vector3.forward;
            Vector3 right = side.localRotation*Vector3.right;
            float length = new[] { 14f, 9f, 9f, 16f }[i];
            float end = float.PositiveInfinity;
            for (int j=-3;j<=3;j++) end = Mathf.Min(end,Ground(_origin+forward*(48+length)+right*j));
            end -= .14f;
            BuildRamp(side,48,length,end);
        }

        private void BuildRamp(Transform side,float radius,float length,float end)
        {
            float pitch = Mathf.Atan2(-end,length)*Mathf.Rad2Deg;
            if (Mathf.Abs(pitch)>32) throw new InvalidOperationException("접근로 경사 " + side.name + " " + pitch);
            var ramp = Node("StoneMazeFloor_진입로",side,P(0,radius));
            ramp.localRotation = Quaternion.Euler(pitch,0,0);
            float slope = Mathf.Sqrt(length*length+end*end);
            Slab(ramp,P(0,slope*.5f,-.31f),new Vector3(6.2f,.62f,slope),"Floor",true);
            for (int sign=-1;sign<=1;sign+=2)
            {
                Slab(ramp,P(sign*2.82f,slope*.5f,.012f),new Vector3(.09f,.025f,slope),"Gold");
                Slab(ramp,P(sign*3.09f,slope*.5f,.18f),new Vector3(.4f,.56f,slope),"Trim",true);
                for (int k=0;k<length-1;k+=3)
                {
                    float y=end*(k+.7f)/length;
                    Slab(side,P(sign*3.08f,radius+.7f+k,y-3.52f),new Vector3(.75f,8.4f,.75f),"Stone",true);
                    Slab(side,P(sign*3.08f,radius+.7f+k,y+.71f),new Vector3(.85f,.14f,.85f),"Gold");
                }
            }
            Slab(ramp,P(0,slope*.5f,-4.25f),new Vector3(5.9f,8,slope),"Stone",true);
        }

        private Transform Slab(Transform parent,Vector3 p,Vector3 size,string material,bool solid=false)
        {
            var t = Node("StoneMazeFloor_"+material,parent,p);
            t.localScale = size;
            t.gameObject.layer = 3;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _mats[material];
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            return t;
        }

        private void Library()
        {
            var room = Node("별의 기록실",_hub,P(0,36));
            Prop("마법사 석상",room,P(15,8));
            Lamp(room,P(15,3,5),new Color(.4f,.76f,1),14,5);
            Lamp(room,P(-15,0,6),new Color(1,.68f,.4f),19,6);
            for (int i=0;i<6;i++)
            {
                Prop("Dng_Bookshelf",room,P(-23+i*3.4f,10),180);
                Prop("Dng_Bookshelf",room,P(-22+i*3.4f,-10));
            }
            foreach (int side in new[] {-1,1})
            {
                Prop("Dng_Bookshelf",room,P(-12,side*5),90);
                Prop("Dng_Table_Set",room,P(-18,side*6));
                Button(room,P(-18,side*4),Cmd.Inspect,side==1 ? "해가 떠오르기 바로 전, 별이 빛났다." : "첫 글자와 마지막 글자에는 같은 달이 새겨져 있다.");
            }
            Button(room,P(15,5),Cmd.Inspect,"달, 지워진 글자, 해, 지워진 글자… 두 서탁에 빠진 글자의 단서가 있다.");
            Set(_trial,"_spellCenter",Node("주문 중심",room,P(15,-2,.1f)));
            var letters = new List<GameObject>();
            for (int i=0;i<3;i++)
            {
                Cmd rune = (Cmd)((int)Cmd.Moon+i);
                var pad = Button(room,P(10+i*5,i==1 ? 2 : -1),rune,"",rune.ToString());
                Model(rune.ToString(),pad,P(0,.4f,1.16f));
            }
            for (int i=0;i<_data.spell.Length;i++)
                letters.Add(Model(_data.spell[i].ToString(),room,P(12+i*2,5.55f,3.6f)).gameObject);
            Set(_trial,"_letters",letters.ToArray());
            var supply = _source.GetComponentsInChildren<DungeonTreasureChest>(true).Single(c=>c.name=="기록실 보급함");
            supply.transform.SetParent(room,false);
            supply.transform.localPosition = P(-26,6,.02f);
            Encounter(Trial.Archive,_data.archiveGuards,P(0,36),58,22,new[]{P(-10,34),P(-8,39),P(-21,36)});
        }

        private void Crypt()
        {
            var room = Node("방패의 석관실",_hub,P(0,-36));
            Prop("기사 석상",room,P(-12,-8),180);
            var flames = new List<GameObject>();
            var shields = new List<Transform>();
            for (int i=0;i<3;i++)
            {
                float x=-17+i*5;
                Prop("Dng_Brazier",room,P(x,-4));
                var flame = Node("수호의 불",room,P(x,-4,1.74f));
                Model("Sun",flame,Vector3.zero,180,"Sun").localScale = Vector3.one*.74f;
                Lamp(flame,Vector3.up,new Color(1,.45f,.1f),7,3);
                flames.Add(flame.gameObject);
                var mount=Node("방패 걸이",room,P(x,-2,1.33f));
                var slide=Node("방패 축",mount,Vector3.zero);
                Model("Shield",slide,Vector3.zero,180);
                shields.Add(slide);
                Button(room,P(x,0),(Cmd)((int)Cmd.Left+i));
                for(int j=0;j<3;j++)
                    if ((_data.linkedShields[i] & (1<<j))!=0)
                    {
                        var glyph=Model("Shield",room,P(x+(j-1)*.48f,1.19f,.064f));
                        glyph.localRotation=Quaternion.Euler(90,0,0);
                        glyph.localScale=Vector3.one*.26f;
                    }
            }
            Set(_trial,"_flames",flames.ToArray());
            Set(_trial,"_shields",shields.ToArray());
            Button(room,P(-12,4),Cmd.Test,"","Moon");
            Button(room,P(-20,4),Cmd.Reset,"","Star");
            Button(room,P(-6,4),Cmd.Inspect,"작은 방패를 따라 방패 세 개를 내리고 푸른 돌에서 바람을 부르자. 보랏빛 돌은 처음으로 되돌린다.");
            Lamp(room,P(-12,2,5),new Color(.9f,.69f,.38f),19,6);
            Lamp(room,P(17,0,6),new Color(1,.75f,.4f),20,6);
            var barrier=Node("닫힌 도개교",room,P(6,0));
            barrier.gameObject.layer=3;
            Box(barrier,new Vector3(.46f,9f,22));
            Model("Gate",barrier,Vector3.zero,90).localScale=new Vector3(.84f,.74f,.9f);
            Set(_trial,"_bridgeBarrier",barrier.gameObject);
            var bridge = Node("수호자의 다리",room,P(8,0));
            Model("Bridge",bridge,Vector3.zero);
            bridge.gameObject.layer=3;
            Box(bridge,new Vector3(4,.45f,5)).center = Vector3.down*.225f;
            Set(_trial,"_bridge",bridge.gameObject);
            bridge.gameObject.SetActive(false);
            for(int s=-1;s<=1;s+=2)
            {
                Slab(room,P(10,s*6.85f,.53f),new Vector3(.24f,1.06f,8.6f),"Trim",true);
                var guard=Node("StoneMazeWall_수로 난간",room,P(8,s*6.91f));
                guard.gameObject.layer=3;
                Box(guard,new Vector3(4,5,8.75f));
                Slab(room,P(8,s*2.6f,.64f),new Vector3(4,.82f,.18f),"Trim",true);
            }
            Slab(room,P(8,0,-.68f),new Vector3(3.99f,.16f,21.98f),"Water");
            for(int s=-1;s<=1;s+=2)
            {
                Prop("Dng_Sarcophagus",room,P(17,s*8),90);
                Prop("Dng_Sarcophagus",room,P(-7,s*8),90);
                var fence=Model("Gate",room,P(5.88f,s*6.78f),90);
                fence.localScale = new Vector3(1.42f,.22f,.78f);
                fence.gameObject.layer=3;
                Box(fence,new Vector3(6,6,.45f));
            }
            Encounter(Trial.Crypt,_data.cryptGuards,P(19,-36),20,21,new[]{P(16,-36),P(21,-31),P(21,-41)});
        }

        private void Gallery()
        {
            var room=Node("활의 회랑",_hub,P(36,0));
            Prop("궁수 석상",room,P(-7,6));
            // 석상 모델의 화살 끝을 기준으로 두 고리와 과녁을 맞춘다.
            var horizontal = Node("별빛 조준축",room,P(-2,5.548f,5.125f));
            var vertical = Node("금빛 조준축",room,P(3,5.548f,5.125f));
            var rings = new[] { Node("별빛",horizontal,Vector3.zero),Node("금빛",vertical,Vector3.zero) };
            Model("Ring",rings[0],Vector3.zero,90,"Moon");
            Model("Ring",rings[1],Vector3.zero,90,"Sun");
            Model("Sun",room,P(9,5.548f,5.125f),90,"Sun");
            Set(_trial,"_rings",rings);
            var shot = Slab(room,P(2.3f,5.548f,5.125f),new Vector3(13.4f,.065f,.065f),"Sun");
            Set(_trial,"_shot",shot.gameObject);
            Button(room,P(0,10),Cmd.Horizontal,"","Moon");
            Button(room,P(0,-10),Cmd.Vertical);
            Button(room,P(-4,6),Cmd.Shoot,"","Star");
            Button(room,P(5,-4),Cmd.Inspect,"서고의 별빛과 석관실의 불꽃이 필요하다. 두 원판으로 고리를 맞추고 궁수 앞에 서자.");
            Lamp(room,P(0,0,6),new Color(.64f,.8f,1),20,7);
            Encounter(Trial.Gallery,_data.galleryGuards,P(36,0),22,38,new[]{P(36,-3),P(41,11),P(31,-11)});
        }

        private void Encounter(string key,string[] ids,Vector3 center,float width,float depth,Vector3[] points,bool round=false)
        {
            var t=Node("수호자 전장",_hub,center);
            var arena=Box(t,new Vector3(width,10,depth),true);
            arena.center=Vector3.up*4;
            t.gameObject.layer=2;
            for (int i=0;i<ids.Length;i++)
            {
                var start=Node("수호자 "+i,t,points[i]-center+Vector3.up*.12f);
                var encounter=start.gameObject.AddComponent<DungeonBossEncounter>();
                Set(encounter,"_actorId",ids[i]);
                Set(encounter,"_requiredFlag",round ? key : key+".ready");
                Set(encounter,"_defeatedFlag",round ? Trial.Defeated : key+".kill."+i);
                Set(encounter,"_arena",arena);
                Set(encounter,"_roundArena",round);
                Set(encounter,"_bossStart",start);
                if (round) Crossing(encounter);
                if(key==Trial.Gallery && i==0)
                {
                    Set(encounter,"_protectionFlags",new[]{ key+".kill.1",key+".kill.2" });
                    var ward=Model("Shield",start,P(0,0,3.2f),180,"Star");
                    ward.gameObject.SetActive(false);
                    Set(encounter,"_protectionVisual",ward.gameObject);
                    var protection = new SerializedObject(encounter);
                    protection.FindProperty("_protectionHeight").floatValue = _data.wardHeight;
                    protection.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private void Crossing(DungeonBossEncounter encounter)
        {
            var floor = Node("대홀 교차점",_hub,Vector3.up*.09f);
            var cross = floor.gameObject.AddComponent<SealHallCrossing>();
            var mark = Node("교차 예고",floor,Vector3.zero);
            var circle = Model("Ring",mark,Vector3.zero,0,"Star");
            circle.localRotation = Quaternion.Euler(90,0,0);
            circle.localScale = new Vector3(_data.crossRadius/.75f,_data.crossRadius/.75f,.24f);
            var a = Slab(mark,Vector3.zero,Vector3.one,"Moon");
            var b = Slab(mark,Vector3.up*.015f,Vector3.one,"Sun");
            b.localRotation = Quaternion.Euler(0,90,0);
            var burst = Model("Portal",mark,Vector3.up*.09f,0,"Sun");
            burst.localScale = new Vector3(_data.crossRadius/1.5f,1,_data.crossRadius/1.5f);
            Lamp(burst,Vector3.up,new Color(1,.54f,.14f),10,10);
            mark.gameObject.SetActive(false);
            Set(cross,"_mark",mark);
            Set(cross,"_encounter",encounter);
            Set(cross,"_settings",_data);
            Set(cross,"_rays",new[]{a,b});
            Set(cross,"_burst",burst);
        }

        private void Portals()
        {
            var lights=new List<GameObject>();
            void Pair(string label,Vector3 from, Vector3 to,string tint,string required="",string arrived="")
            {
                var a=Station(label,from,tint);
                var b=Station(label,to,tint);
                Route(a,b,required,arrived);
                if (required=="") Route(b,a,"","");
                else lights.Add(a.Find("Portal").gameObject);
            }
            Pair("서고",P(-36,14),P(-25,36),"Moon");
            Pair("석관실",P(-36,-14),P(-25,-36),"Sun");
            Pair("별빛",P(25,36),P(36,16),"Moon",Trial.Mage,Trial.North);
            Pair("불꽃",P(25,-36),P(36,-16),"Sun",Trial.Crypt,Trial.South);
            Pair("귀환",P(-30,-5),P(43,-6),"Star");
            Set(_trial,"_portalLights",lights.ToArray());
        }

        private Transform Station(string label,Vector3 pos,string tint)
        {
            var t=Node(label+" 전이문",_hub,pos);
            t.gameObject.layer=9;
            Model("Portal",t,Vector3.up*.02f,0,tint);
            var inward=Mathf.Abs(pos.z)>30 ? Vector3.left*Mathf.Sign(pos.x) :
                Mathf.Abs(pos.z)>10 ? Vector3.back*Mathf.Sign(pos.z) : Vector3.left*Mathf.Sign(pos.x);
            Node("도착",t,inward*2.45f+Vector3.up*.12f).localRotation=Quaternion.LookRotation(inward);
            return t;
        }

        private void Route(Transform station,Transform other,string required,string arrival)
        {
            Box(station,new Vector3(2.65f,1.3f,2.65f),true);
            var lift=station.gameObject.AddComponent<DungeonLiftInteractable>();
            var so=new SerializedObject(lift);
            var array=so.FindProperty("_routes");
            array.arraySize=1;
            var route=array.GetArrayElementAtIndex(0);
            route.FindPropertyRelative("landing").objectReferenceValue=other.Find("도착");
            route.FindPropertyRelative("requiredFlag").stringValue=required;
            route.FindPropertyRelative("arrivalFlag").stringValue=arrival;
            so.FindProperty("_feedback").objectReferenceValue=_data.feedback;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
