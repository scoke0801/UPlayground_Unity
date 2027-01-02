using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.AI.BehaviorTree.Editor;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Editor.Ability;
using UPlayGround.EditorTools;
using Payload = UPlayGround.Ability.UPlayGround.UPlayGroundMotionAbilityPayloadSO;
using Motion = UPlayGround.Animation.Motion;
using Asset = UnityEngine.Object;

namespace UPlayGround.Tool.Editor.Combat
{
    /// <summary>Tools/BossPort/Port.mjs가 추출한 기술을 전용 훈련 상대에 연결한다.</summary>
    public static partial class BossTrialAuthoring
    {
        const string Data="Assets/10.Datas/";
        const string Root=Data+"Actor/Boss/Trial/";
        const string Audio="Assets/06.Sounds/SFX/BossTrial/";
        const string Bt=Data+"AI/BehaviorTree/";
        const string Source=Data+"Ability/Actor/Golem/";
        const string Template=Source+"GA_Golem_01_Attack_1.asset";
        const string Config=Data+"UI/TrainingGroundConfig.asset";
        const string Database=Data+"Actor/DataBase/ActorDatabase.asset";
        const string Prefabs="Assets/03.Prefabs/Actor/Monster/Trials/";
        const string KeyPrefix="Boss.Trial.";
#pragma warning disable CS0649
        [Serializable] class Table { public Entry[] bosses; }
        [Serializable] class Entry
        {
            public string key,name,source,color;
            public float down,hold;
            public float[] phases;
            public Move[] list;
        }
        [Serializable] class Move
        {
            public string name,id,spec;
            public int clip,style;
            public DuelMove duel;
            public float cd,weight,min,max;
            public bool major,follow;
            public Beat[] fields;
        }
        [Serializable] class Beat { public float start,warn,dmg; }
        [Serializable] class MoveRule { public int rule; }
        [Serializable] class Bake { public Profile[] profiles; public Vector3[] vertices; public int[] triangles; }
        [Serializable] class Profile { public string name; public float[] time,weight; public float contact; }
        [Serializable] class Clips { public Channels[] clips; }
        [Serializable] class Channels { public string name; public int profile; public Channel[] channels; }
        [Serializable] class Channel { public string key; public float[] values; }
#pragma warning restore CS0649

        static T Read<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));
        static T Load<T>(string path) where T:Asset =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
        static readonly HashSet<Asset> Changed=new();
        static readonly List<string> Created=new();
        static readonly Dictionary<string,AnimationClip> ClipsByPath=new();
        static Bake _bake;
        static Clips _channels;

        static T Write<T>(T asset) where T:Asset
        {
            if (Changed.Add(asset)) Undo.RegisterCompleteObjectUndo(asset,"보스 대련");
            return asset;
        }

        static T Produce<T>(string path,Func<T> create) where T:Asset
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                if (File.Exists(path)) throw new InvalidOperationException(path);
                asset=create();
                asset.name=Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(asset,path);
                Created.Add(path);
            }
            return Write(asset);
        }

        static T Clone<T>(T source,string path) where T:Asset =>
            Produce(path,()=>Asset.Instantiate(source));

        static void Folder(string folder)
        {
            string path=folder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent=path.Substring(0,path.LastIndexOf('/'));
            Folder(parent);
            AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }

        [UPlaygroundTool("Combat.AuthorBossTrials")]
        public static void Apply() => Import(0,11);

        /// <summary>원본을 한정해서 가져온다. 호출당 한 Undo 그룹으로 되돌린다.</summary>
        public static string Import(int start,int count)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("편집 모드에서 실행하세요.");
            var data=Read<Table>("output/BossPort/Trial.json");
            _bake=Read<Bake>("Tools/BossPort/Curves.json");
            _channels=Read<Clips>("Tools/BossPort/Golem.json");
            _poses=Read<Clips>("Tools/BossPort/Poses.json");
            Changed.Clear(); Created.Clear(); ClipsByPath.Clear();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                Folder(Root); Folder(Prefabs);
                _effects=PrepareEffects();
                var mesh=Produce(Root+"Basalt.asset",()=>new Mesh());
                var stone=Produce(Root+"Stone.mat",()=>new Material(Shader.Find("Universal Render Pipeline/Lit")));
                if(!_polish) Surface(mesh,stone);
                var field=Produce(Root+"Field.mat",()=>new Material(Load<Shader>(Root+"BossField.shader")));
                var report=new List<string>();
                foreach (var entry in data.bosses.Skip(start).Take(count))
                    report.Add(Build(entry,mesh,stone,field));
                Save();
                Undo.CollapseUndoOperations(group);
                return string.Join("\n",report);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                foreach (string path in Created.AsEnumerable().Reverse()) AssetDatabase.DeleteAsset(path);
                Save();
                throw;
            }
            finally { Changed.Clear(); Created.Clear(); ClipsByPath.Clear(); }
        }

        static void Save()
        {
            using var scope=new AssetDatabase.AssetEditingScope();
            foreach (var asset in Changed)
                if (asset) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
        }

        static string Build(Entry e, Mesh mesh, Material stone, Material field)
        {
            string folder=Root+e.key+"/";
            string id="Trial_"+e.key;
            string prefabPath=Prefabs+id+".prefab";
            Folder(folder);
            var source=Load<ActorDefinitionSO>(e.source);
            var original=source.prefab.GetComponentInChildren<ActorAnimator>(true).MotionSet;
            var map=Clone(original,folder+"Motions.asset");
            var baseSet=Load<AbilitySetSO>(Source+"AbilitySet_Golem.asset");
            var set=Clone(baseSet,folder+"Abilities.asset");
            set.additionalAbilities=baseSet.additionalAbilities.Where(a=>a && a.name.StartsWith("GA_Monster_",StringComparison.Ordinal)).ToList();
            var def=Clone(source,folder+"Actor.asset");
            var profile=Clone(source.monsterProfile,folder+"Profile.asset");
            var gauge=Clone(source.EffectiveBreakGaugeData ? source.EffectiveBreakGaugeData :
                Load<ActorDefinitionSO>("Assets/10.Datas/Actor/DataBase/Golem_Normal.asset").EffectiveBreakGaugeData,folder+"Break.asset");
            gauge.allowRepeatBreak=true;
            gauge.useBreakGauge=true;
            gauge.maxGauge=320;
            gauge.exposedDuration=3.4f;
            gauge.damageTakenMultiplierWhileExposed=1.35f;
            var attrs=Clone(source.attributeProfile,folder+"Attributes.asset");
            var so=new SerializedObject(attrs);
            var entries=so.FindProperty("_entries");
            for (int i=0;i<entries.arraySize;i++)
            {
                var entry=entries.GetArrayElementAtIndex(i);
                if(entry.FindPropertyRelative("_attributeId").stringValue=="Vital.MaxHealth")
                    entry.FindPropertyRelative("_baseValue").floatValue=7500f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var behavior=Clone(source.EffectiveBehaviorData,folder+"Behavior.asset");
            behavior.combatMovement.territoryRadius=36f;
            behavior.actionDelayMin=.42f;
            behavior.actionDelayMax=.82f;
            if(e.list.Any(m=>m.duel!=DuelMove.None))
            {
                // 대련 검술은 패턴 회복에 반격 시간을 이미 포함한다.
                behavior.actionDelayMin=.04f;
                behavior.actionDelayMax=.08f;
                behavior.missActionDelayPenaltyMin=behavior.missActionDelayPenaltyMax=0;
                behavior.comboPressureDelayMin=.04f;
                behavior.comboPressureDelayMax=.08f;
                behavior.optimalCombatDistance=2.2f;
                behavior.circleDuration=.8f;
            }
            behavior.phases=new[] {
                new BehaviorPhase {phaseName="Final", hpThreshold=e.phases[1]},
                new BehaviorPhase {phaseName="Shift", hpThreshold=e.phases[0]},
                new BehaviorPhase {phaseName="Opening",hpThreshold=1}
            };
            string tree="Boss_"+id;
            string btPath=Bt+"Generated/BT_"+tree+".asset";
            var prior=AssetDatabase.LoadMainAssetAtPath(btPath);
            if(prior) Write(prior);
            else Created.Add(btPath);
            behavior.behaviorTree=MonsterBehaviorTreeJsonImporter.ImportFromMonsterBehaviorJson(
                Path.GetFullPath(Bt+"SourceJson/Boss/"+tree+".json"),btPath);
            if(!behavior.behaviorTree) throw new InvalidDataException(tree);
            profile.grade=def.grade=MonsterActorGrade.Boss;
            profile.abilitySet=def.abilitySet=set;
            profile.breakGaugeData=def.breakGaugeData=gauge;
            profile.behaviorData=def.behaviorData=behavior;
            def.actorId=id;
            def.displayName=e.name;
            def.monsterProfile=profile;
            def.attributeProfile=attrs;
            var originals=original.abilityMotions.Values.Where(m=>m && m.motionSet.motions.Count>0)
                .Select(m=>m.motionSet.motions[0].motionClip).Where(c=>c).ToArray();
            var reaction=Reaction(e,original,originals[0],folder);
            if(e.key=="SakuraDragon")
            {
                var all=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(originals[0])).OfType<AnimationClip>();
                originals=new[]{"Bite","Claw","Fire_Breath","Jump","Roar","Land"}
                    .Select(n=>all.First(c=>c.name=="Armature|"+n)).ToArray();
            }
            if(!_polish) map.abilityMotions.Clear();
            foreach(var move in e.list)
            {
                string key="Trial."+e.key+"."+char.ToUpperInvariant(move.id[0])+move.id.Substring(1);
                if (move.clip>=originals.Length) throw new InvalidDataException(key+" 원본 없음");
                var ability=BuildAttack(e,move,key,folder,originals[move.clip],reaction,map,mesh,stone,field);
                set.additionalAbilities.Add(ability);
            }
            if (_polish) return id+" "+e.list.Length;
            if (!File.Exists(prefabPath))
            {
                if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.prefab),prefabPath))
                    throw new IOException(prefabPath);
                Created.Add(prefabPath);
            }
            def.prefab=Load<GameObject>(prefabPath);
            var root=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var binding=root.GetComponentInChildren<ActorAnimator>(true);
                var animator=new SerializedObject(binding);
                animator.FindProperty("_motionSet").objectReferenceValue=map;
                animator.ApplyModifiedPropertiesWithoutUndo();
                foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if(!component || component.GetType().Namespace?.StartsWith("UPlayGround",StringComparison.Ordinal)!=true) continue;
                    var obj=new SerializedObject(component);
                    var it=obj.GetIterator();
                    while(it.Next(true))
                    {
                        if(it.propertyType!=SerializedPropertyType.ObjectReference || !it.objectReferenceValue) continue;
                        var value=it.objectReferenceValue;
                        if(value==source) it.objectReferenceValue=def;
                        else if(value==source.EffectiveAbilitySet) it.objectReferenceValue=set;
                        else if(value==source.EffectiveBehaviorData) it.objectReferenceValue=behavior;
                        else if(value==source.EffectiveBreakGaugeData) it.objectReferenceValue=gauge;
                    }
                    if(obj.hasModifiedProperties) obj.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root,prefabPath,out bool ok);
                if(!ok) throw new IOException(prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var db=Write(Load<ActorDatabase>(Database));
            if(!db.Contains(id)) db.AddDefinition(def);
            var cfg=Write(Load<Data.UI.TrainingGroundConfigSO>(Config));
            if(!cfg.bosses.Contains(def)) cfg.bosses=cfg.bosses.Append(def).ToArray();
            return e.key+" "+e.list.Length+" / "+reaction.motionSet.motions[0].motionClip.name;
        }


        static MotionSetAsset Reaction(Entry e,ActorAnimationMotionSet map,AnimationClip attack,string folder)
        {
            AnimationClip Clip(UPlayGround.Gameplay.Tag.GameplayTag slot) => map.GetMotionSetAsset(slot)?.motionSet.motions[0].motionClip;
            AnimationClip Take(string path,string name=null) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .First(a=>!a.name.StartsWith("__",StringComparison.Ordinal) && (name==null || a.name==name));
            AnimationClip source=e.key switch
            {
                "Golem" or "ForestWarden"=>Clip(MotionTags.Stun),
                "LavaBrute"=>Take(AssetDatabase.GetAssetPath(attack),"sleep_start"),
                "Griffin"=>Clip(MotionTags.Land),
                "Usurper" or "SoulEater" or "TerrorBringer"=>Take(Path.GetDirectoryName(AssetDatabase.GetAssetPath(attack)).Replace('\\','/')+
                    (e.key=="SoulEater"?"/Sleeping.fbx":"/Sleep.fbx")),
                "DarkKnight"=>Clip(MotionTags.Hit_F),
                _=>Clip(MotionTags.Die)
            };
            if(!source || e.down>=source.length) throw new InvalidDataException("반응 클립 확인 필요 "+e.key);
            var clip=Clone(source,folder+"Fatigue.anim");
            AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            var asset=Produce(folder+"Fatigue.asset",ScriptableObject.CreateInstance<MotionSetAsset>);
            asset.motionSet=UPlayGround.Animation.MotionSet.CreateAuthored("Fatigue");
            PolishPose(e.key,clip,"fatigue",source,e.down,e.hold);
            float end=Mathf.Min(e.hold,clip.length);
            asset.motionSet.motions=new List<Motion>{new Motion{ id="fatigue",motionName="Fatigue",motionClip=clip,
                clipStartTime=e.down,clipEndTime=end,playbackSpeed=(end-e.down)/8f }};
            return asset;
        }

        static GameplayAbilitySO BuildAttack(Entry e,Move move,string key,string folder,AnimationClip source,
            MotionSetAsset reaction,ActorAnimationMotionSet map,Mesh mesh,Material stone,Material field)
        {
            string path=folder+"GA_"+move.id+".asset";
            if (!File.Exists(path))
            {
                if(!AssetDatabase.CopyAsset(Template,path)) throw new IOException(path);
                Created.Add(path);
            }
            var ability=Write(Load<GameplayAbilitySO>(path));
            var payload=Write((Payload)ability.variants[0].executionPayload);
            if(AssetDatabase.GetAssetPath(payload)!=path) throw new InvalidDataException("공유 페이로드 "+key);
            var pattern=Produce(folder+"Field_"+move.id+".asset",ScriptableObject.CreateInstance<BossPatternSO>);
            ApplyField(move,pattern);
            ability.abilityId="Boss."+key;
            ability.presentation.displayName=move.name;
            ability.presentation.description=e.name+" · "+move.name;
            ability.cooldown.durationSeconds=move.cd;
            ability.activation.minDistance=move.min;
            ability.activation.maxDistance=move.max;
            var info=payload.attackInfo;
            info.pattern=pattern;
            info.motionKey=new MotionKey(key);
            info.attackCategory=AbilityAttackCategory.Skill;
            info.aiRoles=move.follow || pattern.priority>0 ? AbilityAIRole.Counter : move.major ? AbilityAIRole.Signature : AbilityAIRole.Opener;
            info.selectionWeight=move.weight;
            info.aiSelectable=true;
            info.isMotionContentPending=false;
            info.useDangerRing=info.useTelegraph=info.interruptibleByBreak=false;
            info.baseInfo.attackType=AttackType.Ranged;
            info.defenseType=move.major?AttackDefenseType.Unblockable:AttackDefenseType.Parryable;
            string template=JsonUtility.ToJson(info.baseInfo.hitPhases[0]);
            info.baseInfo.hitPhases=move.fields.Select((b,i)=>{
                var phase=JsonUtility.FromJson<HitPhaseData>(template);
                // 본편 120 체력 기준으로 웹의 1580을 약 40으로 환산한다.
                phase.damage=b.dmg*.025f;
                phase.poiseDamage=move.major?38:20;
                phase.reactionType=b.dmg>=1300?AttackReactionType.Knockdown:AttackReactionType.Heavy;
                if(pattern.IsDuel)
                {
                    var reactionData=phase.reactionProfile;
                    reactionData.useManualOverride=true;
                    var feedback=reactionData.manualOverride;
                    feedback.overrideHitStop=true;
                    feedback.hitStopDuration=pattern.major?.052f:.033f;
                    feedback.hitStopScale=.12f;
                    feedback.overrideCamera=true;
                    feedback.cameraShakeAmplitude=pattern.major?.28f:.15f;
                    feedback.cameraShakeDuration=pattern.major?.16f:.09f;
                }
                phase.targetingRange=pattern.fields[i].radius;
                phase.impactOffset=Vector3.zero;
                phase.projectileDefinition=null;
                return phase;
            }).ToList();
            var timeline=Produce(folder+"Motion_"+move.id+".asset",ScriptableObject.CreateInstance<BossPatternMotion>);
            timeline.fatigue=reaction;
            timeline.cues=move.fields.Select(b=>new StrikeCue{start=b.start,warn=b.warn}).ToArray();
            timeline.fieldMaterial=pattern.rule==CounterRule.Intercept
                ? Load<Material>(Looks+"EclipseIntercept.mat") : field;
            timeline.stone=mesh;
            timeline.stoneMaterial=stone;
            timeline.call=Load<AudioClip>(Audio+(move.major?e.key:"Snap")+".ogg");
            timeline.flinch=Load<AudioClip>(Audio+"Flinch.ogg");
            timeline.impact=Load<AudioClip>("Assets/06.Sounds/SFX/Contact/Quake.wav");
            timeline.voiceVolume=move.major?.85f:.52f;
            timeline.impactVolume=move.major?.68f:.4f;
            timeline.effects=_effects;
            timeline.stoneImpact=e.key=="Golem" || e.key=="LavaBrute";
            timeline.effect=pattern.rule==CounterRule.Lure?"GriffinDiveImpact":null;
            bool toss=pattern.rule is CounterRule.Weight or CounterRule.Pillar;
            timeline.hand=toss?"hand.r":null;
            timeline.release=pattern.rule==CounterRule.Weight?1.12f:toss?timeline.cues[0].start:0;
            timeline.flight=pattern.rule==CounterRule.Weight?.72f:toss?timeline.cues[0].warn:0;
            if(pattern.rule==CounterRule.Breath) BindBreath(timeline,e.key);
            ColorUtility.TryParseHtmlString("#"+e.color,out var accent);
            timeline.accent=accent*1.6f;
            if(pattern.IsDuel)
            {
                AuthorDuel(timeline,pattern,map,folder,key,move.name,source,Load<ActorDefinitionSO>(e.source).prefab);
                map.SetAbilityMotionAsset(info.motionKey,timeline);
                return ability;
            }
            bool pose=Pose(e.key,move.id)!=null;
            var clip=_polish && !toss && !pose && timeline.motionSet?.motions?.Count>0?
                timeline.motionSet.motions[0].motionClip:BakeClip(folder,source,move.style);
            PolishPose(e.key,clip,move.id,null,0,clip.length);
            if(toss)clip=Plant(folder,clip,pose);
            if(pattern.rule==CounterRule.Lure)RaiseFlight(clip,source);
            var profile=_bake.profiles[move.style];
            if (_channels.clips.FirstOrDefault(c=>c.name==source.name) is { } edited)
                profile=_bake.profiles[edited.profile];
            float contact=timeline.cues[0].Impact;
            if(toss) contact=timeline.release;
            timeline.motionSet=UPlayGround.Animation.MotionSet.CreateAuthored(key);
            timeline.motionSet.motions=new List<Motion>{new Motion{id="attack",motionClip=clip,motionName=move.name,
                playbackSpeed=Mathf.Clamp(profile.contact*clip.length/contact,.1f,3f)}};
            map.SetAbilityMotionAsset(info.motionKey,timeline);
            return ability;
        }

        // Blender 액션의 시간 곡선을 원본 Avatar 바인딩에 굽는다. 바위손의 무게중심과 팔은 별도로 편집한 채널을 쓴다.
        static AnimationClip BakeClip(string folder,AnimationClip source,int style)
        {
            var muscle=_channels.clips.FirstOrDefault(c=>c.name==source.name);
            if(muscle!=null) style=muscle.profile;
            var profile=_bake.profiles[style];
            string path=folder+source.name.Replace('|','_').Replace('/','_')+"_"+profile.name+".anim";
            if(ClipsByPath.TryGetValue(path,out var cached))return cached;
            var clip=Clone(source,path);
            var bindings=AnimationUtility.GetCurveBindings(source);
            var curves=new AnimationCurve[bindings.Length];
            for(int j=0;j<bindings.Length;j++)
            {
                var binding=bindings[j];
                var original=AnimationUtility.GetEditorCurve(source,binding);
                var channel=muscle?.channels.FirstOrDefault(c=>c.key==binding.propertyName);
                if(original.length<=1 && channel==null) {curves[j]=original;continue;}
                var keys=new Keyframe[profile.time.Length];
                bool root=binding.propertyName is "RootT.x" or "RootT.z" or "RootQ.x" or "RootQ.y" or "RootQ.z" or "RootQ.w";
                for(int i=0;i<keys.Length;i++)
                {
                    float t=source.length*i/(keys.Length-1);
                    float value=channel!=null ? channel.values[i] : original.Evaluate(root?0:source.length*profile.time[i]);
                    keys[i]=new Keyframe(t,value);
                }
                // 선형 보간 오차를 제한해 정지 채널과 느린 구간에 중복 키를 남기지 않는다.
                var samples=new List<Keyframe>{keys[0]};
                void Reduce(int a,int b)
                {
                    float max=.00035f;
                    int mid=-1;
                    for(int k=a+1;k<b;k++)
                    {
                        float error=Mathf.Abs(keys[k].value-Mathf.Lerp(keys[a].value,keys[b].value,(k-a)/(float)(b-a)));
                        if(error>max) { max=error; mid=k; }
                    }
                    if(mid<0) { samples.Add(keys[b]); return; }
                    Reduce(a,mid);
                    Reduce(mid,b);
                }
                Reduce(0,keys.Length-1);
                for(int i=1;i<samples.Count;i++)
                {
                    var left=samples[i-1];
                    var right=samples[i];
                    left.outTangent=right.inTangent=(right.value-left.value)/(right.time-left.time);
                    samples[i-1]=left;
                    samples[i]=right;
                }
                curves[j]=new AnimationCurve(samples.ToArray());
            }
            AnimationUtility.SetEditorCurves(clip,bindings,curves);
            clip.EnsureQuaternionContinuity();
            AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            ClipsByPath[path]=clip;
            return clip;
        }

        static void Surface(Mesh mesh,Material mat)
        {
            // 삼각형을 평면 투영해 각진 모서리를 보존한다. 편집 원본은 Impact.blend에 있다.
            var points=_bake.triangles.Select(i=>_bake.vertices[i]).ToArray();
            var uv=new Vector2[points.Length];
            for(int i=0;i<points.Length;i+=3)
            {
                var v=points[i+1]-points[i];
                var n=Vector3.Cross(v,points[i+2]-points[i]).normalized;
                var right=Vector3.Cross(n,Mathf.Abs(n.y)>.95f?Vector3.right:Vector3.up).normalized;
                var up=Vector3.Cross(right,n);
                for(int j=i;j<i+3;j++) uv[j]=new Vector2(Vector3.Dot(points[j],right),Vector3.Dot(points[j],up))*.41f+Vector2.one*.5f;
            }
            mesh.Clear();
            mesh.vertices=points;
            mesh.triangles=Enumerable.Range(0,points.Length).ToArray();
            mesh.uv=uv;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            mat.shader=Shader.Find("Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap",Load<Texture2D>("Assets/ExternalAssets/Character/Humanoid Giant/Demo Scene/Textures/Rock/RockExample-BaseColor.png"));
            mat.SetColor("_BaseColor",new Color(.53f,.47f,.44f));
            mat.SetFloat("_Smoothness",.19f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",Load<Texture2D>("Assets/ExternalAssets/Character/Stone_Golem/textures/T_lava.png"));
            mat.SetColor("_EmissionColor",new Color(2.85f,2.37f,1.14f));
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        static void BindBreath(BossPatternMotion motion, string key)
        {
            bool fire=key=="Usurper", petals=key=="SakuraDragon";
            motion.jetForm=petals?BossPatternMotion.BreathForm.Petal:fire?BossPatternMotion.BreathForm.Flame:
                key=="SoulEater"?BossPatternMotion.BreathForm.Vortex:BossPatternMotion.BreathForm.Lightning;
            motion.jetWindow=fire?new Vector2(.38f,.84f):key=="SoulEater"?new Vector2(.68f,.84f):new Vector2(.31f,.78f);
            motion.jetSound=Load<AudioClip>(Audio+(key=="SoulEater"?"Vortex.ogg":key=="TerrorBringer"?"Fork.ogg":"Jet.ogg"));
            motion.jetVolume=.88f;
            motion.jetMuzzle=new Vector2(.29f,fire?.30f:key=="SoulEater"?.60f:petals?.29f:.37f);
            motion.jetWidth=fire?1.38f:key=="SoulEater"?.98f:petals?1.25f:.53f;
            motion.effect=null;
        }

        public static void UpdateVisuals()
        {
            var keys=new[]{"Usurper","SoulEater","TerrorBringer","SakuraDragon"};
            var data=Read<Table>("output/BossPort/Trial.json");
            var fields=keys.Select(k=>Load<BossPatternSO>(Root+k+"/Field_breath.asset")).ToArray();
            var payloads=keys.Select(k=>(Payload)Load<GameplayAbilitySO>(Root+k+"/GA_breath.asset").variants[0].executionPayload).ToArray();
            var clips=keys.Select(k=>Load<BossPatternMotion>(Root+k+"/Motion_breath.asset")).ToArray();
            _bake=Read<Bake>("Tools/BossPort/Curves.json");
            var mesh=Load<Mesh>(Root+"Basalt.asset");
            var mat=Load<Material>(Root+"Stone.mat");
            var behavior=Load<EnemyBehaviorSO>(Root+"Golem/Behavior.asset");
            var assets=clips.Cast<Asset>().Concat(fields).Concat(payloads).Concat(new Asset[]{mesh,mat,behavior}).ToArray();
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterCompleteObjectUndo(assets,"숨결 분출과 돌진 경계");
                for(int i=0;i<clips.Length;i++)
                {
                    var move=data.bosses.Single(b=>b.key==keys[i]).list.Single(m=>m.id=="breath");
                    JsonUtility.FromJsonOverwrite(move.spec,fields[i]);
                    BindBreath(clips[i],keys[i]);
                    clips[i].cues=new[]{new StrikeCue{warn=move.fields[0].warn}};
                    var phases=payloads[i].attackInfo.baseInfo.hitPhases;
                    if(phases.Count>1) phases.RemoveRange(1,phases.Count-1);
                    phases[0].damage=move.fields[0].dmg*.025f;
                    phases[0].targetingRange=fields[i].fields[0].radius;
                }
                Surface(mesh,mat);
                behavior.combatMovement.territoryRadius=36f;
                foreach(var item in assets) { EditorUtility.SetDirty(item); AssetDatabase.SaveAssetIfDirty(item); }
                Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        /// <summary>저장된 스폰 프리팹에서 다시 읽어 MotionKey와 히트 단계를 검증한다.</summary>
        public static string Check()
        {
            var config=Load<Data.UI.TrainingGroundConfigSO>(Config);
            var summary=new List<string>();
            var ids=new HashSet<string>();
            var keys=new HashSet<MotionKey>();
            var issues=new List<string>();
            foreach (var actor in config.bosses.Where(a=>a && AssetDatabase.GetAssetPath(a).StartsWith(Root,StringComparison.Ordinal)))
            {
                var map=actor.prefab.GetComponentInChildren<ActorAnimator>(true).MotionSet;
                int major=0,minor=0;
                if(!actor.EffectiveBehaviorData.behaviorTree || !Load<ActorDatabase>(Database).Contains(actor.actorId))
                    throw new InvalidDataException(actor.name);
                foreach(var ga in actor.EffectiveAbilitySet.additionalAbilities)
                {
                    if (!ga || !ga.abilityId.StartsWith(KeyPrefix,StringComparison.Ordinal)) continue;
                    var info=((Payload)ga.variants[0].executionPayload).attackInfo;
                    var motion=map.GetAbilityMotionAsset(info.motionKey) as BossPatternMotion;
                    var data=info.pattern;
                    if(!ids.Add(ga.abilityId) || !keys.Add(info.motionKey) || !motion ||
                       !ga.taskGraph || !data || !motion.call || !motion.stone ||
                       data.fields.Length!=motion.cues.Length || !motion.motionSet.motions[0].IsValid() ||
                       !motion.fatigue || motion.fatigue.motionSet.motions[0].events.Count!=0 ||
                         !motion.effects || !motion.effects.dust || !motion.effects.cyclone || !motion.effects.steel ||
                         !motion.effects.projector || !motion.effects.sword || !motion.effects.decal ||
                         (data.rule is CounterRule.Pillar or CounterRule.Weight &&
                           (string.IsNullOrEmpty(motion.hand) || motion.flight<=0 || motion.release<=0)) ||
                         (data.rule==CounterRule.Breath && (!motion.jetSound || motion.jetMuzzle.y<=0 ||
                          motion.jetWindow.y<=motion.jetWindow.x || motion.jetWidth<=0)) ||
                       data.fields.Any(f=>f.phase<0 || f.phase>=info.baseInfo.hitPhases.Count || f.radius<=0))
                        throw new InvalidDataException(ga.abilityId);
                    if (data.rule is not (CounterRule.Intercept or CounterRule.Recall or CounterRule.Muster)) { if(data.major) major++; else minor++; }
                    foreach(var issue in AbilityDataValidator.Validate(ga))
                        if(issue.Severity==AbilityValidationSeverity.Error) issues.Add(ga.name+" "+issue.Message);
                }
                summary.Add(actor.actorId+" "+major+"/"+minor);
            }
            return string.Join(", ",summary)+" | "+ids.Count+" | 오류 "+issues.Count+" "+string.Join("\n",issues.Take(4));
        }
    }
}
