using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UPlayGround.AI.BehaviorTree.Editor;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Combat;

namespace UPlayGround.Tool.Editor.Combat
{
    public static partial class BossTrialAuthoring
    {
        static Clips _poses;
        static bool _polish;
        static Channels Pose(string key,string move) => _poses.clips.FirstOrDefault(c=>c.name==key+"."+move);

        // 기존 프리팹, 등록부, 일반 액터를 다시 쓰지 않는 대련 전용 갱신.
        public static string Polish(int first,int count)
        {
            _polish=true;
            try { return Import(first,count); }
            finally { _polish=false; }
        }

        static void ApplyField(Move move,BossPatternSO pattern)
        {
            JsonUtility.FromJsonOverwrite(move.spec,pattern);
            if(pattern.hatch>0) pattern.helper=Load<ActorDefinitionSO>(Data+"Actor/DataBase/SpiderMinion_1.asset");
        }

        public static string CheckTrees()
        {
            var rows=Read<Table>("output/BossPort/Trial.json").bosses;
            var issues=new List<string>();
            foreach(var entry in rows)
            {
                var tree=Load<ActorDefinitionSO>(Root+entry.key+"/Actor.asset").EffectiveBehaviorData.behaviorTree;
                foreach(var message in BehaviorTreeAssetValidator.Validate((global::UPlayGround.AI.BehaviorTree.BehaviorTreeAsset)tree))
                    if(message.Level!=BehaviorTreeValidationLevel.Info) issues.Add(entry.key+" "+message.Message);
            }
            return rows.Length+"개 / 오류와 경고 "+issues.Count+" "+string.Join("\n",issues.Take(6));
        }

        // 공격은 방금 구운 원본, 반응은 구매 클립에서 다시 읽는다. 재저작할 때 하중을 중복 합산하지 않는다.
        static void PolishPose(string key,AnimationClip clip,string move,AnimationClip original,float start,float end)
        {
            var data=Pose(key,move);
            if(data==null) return;
            var source=original?original:clip;
            var bindings=AnimationUtility.GetCurveBindings(source);
            var paths=new List<EditorCurveBinding>();
            var output=new List<AnimationCurve>();
            foreach(var channel in data.channels)
            {
                int index=Array.FindIndex(bindings,b=>b.propertyName==channel.key ||
                    (b.propertyName=="m_LocalRotation.x" || b.propertyName=="localEulerAnglesRaw.z") && (b.path==channel.key || b.path.EndsWith("/"+channel.key,StringComparison.Ordinal)));
                if(index<0) throw new InvalidOperationException("자세 채널 누락 "+key+" "+move+" "+channel.key);
                var binding=bindings[index];
                bool muscle=binding.propertyName==channel.key;
                bool euler=binding.propertyName=="localEulerAnglesRaw.z";
                int n=muscle || euler?1:4;
                var curves=new AnimationCurve[n];
                int offset=paths.Count;
                for(int j=0;j<n;j++)
                {
                    if(n==4) binding.propertyName="m_LocalRotation."+"xyzw"[j];
                    curves[j]=AnimationUtility.GetEditorCurve(source,binding);
                    if(curves[j]==null) throw new InvalidOperationException(key+" "+binding.path);
                    paths.Add(binding);
                    output.Add(new AnimationCurve());
                }
                Quaternion last=Quaternion.identity;
                for(int i=0;i<channel.values.Length;i++)
                {
                    float t=Mathf.Lerp(start,Mathf.Min(end,clip.length),i/(float)(channel.values.Length-1));
                    float amount=channel.values[i];
                    if(n==1)
                    {
                        output[offset].AddKey(t,curves[0].Evaluate(t)+(euler?-amount:amount));
                        continue;
                    }
                    var q=new Quaternion(curves[0].Evaluate(t),curves[1].Evaluate(t),curves[2].Evaluate(t),curves[3].Evaluate(t)).normalized
                        *Quaternion.AngleAxis(-amount,Vector3.forward);
                    if(Quaternion.Dot(last,q)<0) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    for(int j=0;j<4;j++) output[offset+j].AddKey(t,q[j]);
                    last=q;
                }
            }
            if(paths.Count==0) throw new InvalidOperationException("자세 바인딩 누락 "+key+" "+move);
            AnimationUtility.SetEditorCurves(clip,paths.ToArray(),output.ToArray());
            clip.EnsureQuaternionContinuity();
        }
    }
}
