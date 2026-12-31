using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using Object = UnityEngine.Object;

namespace UPlayGround.Editor
{
    /// <summary>전투 효과 재생성용. 원본은 읽기 전용이며 기존 모션의 타격과 발사 이벤트는 보존한다.</summary>
    public sealed partial class CombatVfxAuthoring
    {
        private const string Source = "Assets/ExternalAssets/FX/";
        private const string Effects = "Assets/03.Prefabs/Effects/Signature/";
        private const string Output = Effects + "WeaponCues/";
        private const string Data = "Assets/10.Datas/";
        private const string Player = Data + "Actor/Animation/ActorMotion/MotionSet/Player/";
        private const string Label = "무기별 전투 효과 저작";
        private readonly Dictionary<string, byte[]> _backup = new();
        private readonly List<ScriptableObject> _edited = new();
        private readonly Dictionary<string, GameObject> _prefabs = new();
        private readonly Dictionary<string, Mesh> _meshes = new();
        private Material _edge, _spark, _glow, _smoke, _flake;

        private static T Read<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("필수 원본 누락 " + path);
            return asset;
        }

        private void Track(string path)
        {
            if (_backup.ContainsKey(path)) return;
            if (File.Exists(path) && EditorUtility.IsDirty(Read<Object>(path)))
                throw new InvalidOperationException("저장되지 않은 변경 발견 " + path);
            _backup.Add(path, File.Exists(path) ? File.ReadAllBytes(path) : null);
        }

        private T Edit<T>(string path) where T : ScriptableObject
        {
            var data = Read<T>(path);
            Track(path);
            Undo.RegisterCompleteObjectUndo(data, Label);
            _edited.Add(data);
            return data;
        }

        public static string Apply() => new CombatVfxAuthoring().Build();

        /// <summary>지팡이 시전·착탄·파동탄과 파지 데이터만 갱신한다.</summary>
        public static string ApplyStaffBloom() => new CombatVfxAuthoring().Build(true);

        /// <summary>승인된 일반 기술을 다시 굽지 않고 지팡이 궁극기만 갱신한다.</summary>
        public static string ApplyStaffBeam() => new CombatVfxAuthoring().Build(beamOnly: true);

        private string Build(bool staffOnly = false, bool beamOnly = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("컴파일이 끝난 편집 모드에서만 실행합니다.");
            if (!AssetDatabase.IsValidFolder(Output.TrimEnd('/')))
                AssetDatabase.CreateFolder(Effects.TrimEnd('/'), "WeaponCues");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Label);
            try
            {
                if (!staffOnly && !beamOnly)
                {
                    CreatePalette();
                    AuthorFocus();
                    AuthorContacts();
                    AuthorBasics();
                    AuthorSkills();
                }
                if (!beamOnly) AuthorStaffBloom();
                if (!staffOnly) AuthorStaffBeam();
                foreach (var asset in _edited)
                {
                    EditorUtility.SetDirty(asset);
                    AssetDatabase.SaveAssetIfDirty(asset);
                }
                Undo.CollapseUndoOperations(group);
                return $"효과 {_prefabs.Count}종, 변경 데이터 {_edited.Count}개, 모션 {_edited.OfType<MotionSetAsset>().Count()}개";
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                foreach (var pair in _backup.Reverse())
                {
                    if (pair.Value == null)
                    {
                        if (File.Exists(pair.Key)) AssetDatabase.DeleteAsset(pair.Key);
                    }
                    else if (!File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value))
                    {
                        File.WriteAllBytes(pair.Key, pair.Value);
                        AssetDatabase.ImportAsset(pair.Key, ImportAssetOptions.ForceUpdate);
                    }
                }
                throw;
            }
        }

        private void Save(string key, GameObject root)
        {
            string path = Output + key + ".prefab";
            Track(path);
            var asset = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            if (!ok || !asset) throw new InvalidOperationException("프리팹 저장 실패 " + path);
            _prefabs.Add(key, asset);
        }

        private void Make(string key, Action<Transform> layers)
        {
            var root = new GameObject(key);
            try
            {
                var ps = root.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = .05f;
                main.startLifetime = .05f;
                main.loop = main.playOnAwake = false;
                var emission = ps.emission;
                emission.enabled = false;
                ps.GetComponent<ParticleSystemRenderer>().enabled = false;
                layers(root.transform);
                Save(key, root);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // 원본의 바리언트 관계를 유지한 채 연속 동작에서만 짧고 얇게 쓴다.
        private void FastVariant(string name, float speed, float alpha)
        {
            var key = "Quick" + name;
            string path = Output + key + ".prefab";
            Track(path);
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Effects + "Arsenal/" + name + ".prefab", path))
                throw new InvalidOperationException("파생본 생성 실패 " + key);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var original = Read<GameObject>(Effects + "Arsenal/" + name + ".prefab");
                var sources = original.GetComponentsInChildren<ParticleSystem>(true);
                var particles = root.GetComponentsInChildren<ParticleSystem>(true);
                if (sources.Length != particles.Length) throw new InvalidOperationException("원본 구조 변경 " + key);
                for (int i = 0; i < particles.Length; i++)
                {
                    var ps = particles[i];
                    var main = ps.main;
                    var src = sources[i].main;
                    main.simulationSpeed = src.simulationSpeed * speed;
                    var color = src.startColor;
                    if (color.mode == ParticleSystemGradientMode.Color)
                        main.startColor = color.color * new Color(1, 1, 1, alpha);
                    if (ps.name.Contains("Smoke") || ps.name.Contains("Distortion") || ps.name.Contains("Flashes"))
                    {
                        var emission = ps.emission;
                        emission.enabled = false;
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
                    var renderer = ps.GetComponent<ParticleSystemRenderer>();
                    if (renderer.renderMode != ParticleSystemRenderMode.Mesh) continue;
                    if (!renderer.mesh)
                        renderer.enabled = false;
                    else if (renderer.sharedMaterials.Length > renderer.mesh.subMeshCount)
                        renderer.sharedMaterials = renderer.sharedMaterials.Take(renderer.mesh.subMeshCount).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                root.name = key;
                Save(key, root);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private void AuthorFocus()
        {
            var axe = Edit<PlayerGuardRulesSO>(Data + "Combat/PlayerGuard_Axe.asset");
            axe.rotation.bladeProfiles = new[] { new Vector2(.145f, 112), new Vector2(.215f, 143), new Vector2(.29f, 181) };
            axe.rotation.bladeLight = _edge;
            Focus("BowArts", ActorSocketType.LeftHand, Jade, .75f);
            Focus("GreatSwordArts", ActorSocketType.RightHand, Amber, 1.5f, new Vector3(.24f, .08f, .16f));
            Focus("KatanaDraw", ActorSocketType.LeftHand, Ice, .65f);
            Focus("SpearArts", ActorSocketType.RightHand, Vermilion, .85f);
            Focus("SwordShieldArts", ActorSocketType.LeftHand, Gold, .85f);
            Focus("StaffArts", ActorSocketType.RightHand, Violet, 1f);
        }

        private void Focus(string set, ActorSocketType hand, Color color, float size, Vector3 offset = default)
        {
            var draw = Edit<AbilitySetSO>(Data + "Ability/Player/Signature/AbilitySet_" + set + ".asset").charge;
            string key = "Focus" + set;
            Make(key, t =>
            {
                t.localScale = Vector3.one * size;
                Motes(t, color, .42f, .34f, true);
                var core = Layer(t, "응축점", _spark, color, .24f, .39f, 1, true);
                var e = core.emission;
                e.rateOverTime = 9;
                Trace(t, "Glint", color, .94f, .22f, 1.25f);
                Shine(t, color, 1.18f);
            });
            draw.fullChargeVfxKey = string.Empty;
            draw.chargeFocus = _prefabs[key];
            draw.initialFocusScale = .43f;
            draw.fullChargeVfxSocket = hand;
            draw.fullChargeVfxOffset = offset;
        }

        private void Contact(string name, Action<Transform> build)
        {
            string key = "Touch" + name;
            Make(key, build);
            Edit<ContactFeedbackSO>(Data + "Combat/Contact/" + name + ".asset").particles = _prefabs[key];
        }

        private void AuthorContacts()
        {
            Contact("Arrow", t => { Shine(t, Jade, .57f); Spray(t, Jade, 5, 4, .16f); });
            Contact("Mark", t => { Shine(t, Gold, 1.2f); Spray(t, Jade, 13, 6, .25f); Trace(t, "Burst", Gold, .9f); });
            Contact("Bash", t => { Shine(t, Gold, .85f); Spray(t, Gold, 12, 5, .21f); });
            Contact("Spike", t => { Shine(t, Vermilion, .78f); Spray(t, Gold, 6, 4, .16f); });
            Contact("Drive", t => { Shine(t, Gold, 1.2f); Spray(t, Vermilion, 10, 5, .23f); Trace(t, "Burst", Vermilion, .75f); });
            Contact("Cross", t => { Shine(t, Ice, 1.05f); Trace(t, "Cross", Ice, 1.1f); Spray(t, Ice, 7, 5, .18f); });
        }
    }
}
