using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Combat;

namespace UPlayGround.Tool.Editor.Combat
{
    public static partial class BossTrialAuthoring
    {
        const string Looks=Root+"Effects/";
        static BossTrialEffects _effects;
#pragma warning disable CS0649
        [Serializable] class EdgeSource
        {
            public Vector3[] points,normals;
            public Vector2[] uv;
            public int[] indices;
        }
#pragma warning restore CS0649

        static Texture2D Strand(string file,bool normal)
        {
            string path=Looks+file;
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(importer.textureType!=type || importer.wrapMode!=TextureWrapMode.Clamp ||
                importer.sRGBTexture==normal || importer.alphaIsTransparency==normal ||
                importer.npotScale!=TextureImporterNPOTScale.None)
            {
                Undo.RegisterCompleteObjectUndo(importer,"거미줄 표면");
                importer.textureType=type;
                importer.sRGBTexture=!normal;
                importer.alphaIsTransparency=!normal;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            return Load<Texture2D>(path);
        }

        static BossTrialEffects PrepareEffects()
        {
            var color=Strand("Snare.png",false);
            var relief=Strand("SnareNormal.png",true);
            var fx=Produce(Looks+"Trials.asset",ScriptableObject.CreateInstance<BossTrialEffects>);
            Material SurfaceOf(string id)
            {
                var shader=Load<Shader>(Looks+id+".shader");
                if(ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException(shader.name);
                return Produce(Looks+id+".mat",()=>new Material(shader));
            }
            fx.steel=SurfaceOf("EclipseSteel");
            fx.decal=SurfaceOf("GroundImprint");
            fx.dust=SurfaceOf("Motes");
            fx.decal.SetTexture("_Silk",color);
            fx.decal.SetTexture("_Relief",relief);
            fx.cyclone=Load<GameObject>("Assets/03.Prefabs/Effects/Griffin/Griffin_SmallTornado.prefab");
            fx.coreShatter=Load<GameObject>("Assets/03.Prefabs/Effects/ImpactLab/AstralHit.prefab");
            fx.groundBurst=Load<GameObject>("Assets/03.Prefabs/Effects/ImpactLab/EarthBreak.prefab");
            fx.plasma=SurfaceOf("EclipsePlasma");
            fx.refraction=SurfaceOf("EclipseRefraction");
            fx.sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            if(!fx.sphere)throw new InvalidOperationException("요격 구체 메시 누락");
            fx.projector=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if(!fx.projector)throw new InvalidOperationException("데칼 투영 상자 누락");
            var model=Read<EdgeSource>("Tools/BossPort/EclipseEdge.json");
            int count=model.points.Length;
            if(count==0 || model.normals.Length!=count || model.uv.Length!=count ||
                model.indices.Length==0 || model.indices.Length%3!=0 ||
                model.indices.Any(i=>i<0 || i>=count) ||
                !Mathf.Approximately(model.points.Max(p=>p.z),fx.bladeLength))
                throw new InvalidOperationException("공중검의 정점, 면 또는 검끝 위치를 확인하세요.");
            fx.sword=Produce(Looks+"EclipseEdge.asset",()=>new Mesh());
            fx.sword.Clear();
            fx.sword.vertices=model.points;
            // 자루의 매끈한 면과 날의 각진 모서리를 Blender에서 정한 대로 유지한다.
            fx.sword.normals=model.normals;
            fx.sword.uv=model.uv;
            fx.sword.triangles=model.indices;
            return fx;
        }

        // 발과 골반은 대기 자세에서 출발한다. 상체 회전을 살리되 투척 전후에도 두 발은 딛고 있다.
        static AnimationClip Plant(string folder,AnimationClip source,bool posed)
        {
            string path=folder+"RockCast.anim";
            // 같은 투척을 공유하면 상체 보정이 들어간 버전이 두 기술에 모두 남아야 한다.
            if(!posed && ClipsByPath.TryGetValue(path,out var existing))return existing;
            var clip=Clone(source,path);
            EditorUtility.CopySerialized(source,clip);
            clip.name="RockCast";
            var idle=Load<AnimationClip>(Data+"Actor/Animation/ActorMotion/MotionSet/Ent/Golem_Stride_Idle.anim");
            var bindings=new List<EditorCurveBinding>();
            var curves=new List<AnimationCurve>();
            foreach(var binding in AnimationUtility.GetCurveBindings(idle))
            {
                var key=binding.propertyName;
                if(!key.StartsWith("Root",StringComparison.Ordinal) && !key.Contains("Leg") &&
                    !key.Contains("Foot") && !key.Contains("Toes"))continue;
                var baseValue=AnimationUtility.GetEditorCurve(idle,binding).Evaluate(0);
                var keys=new Keyframe[61];
                for(int j=0;j<keys.Length;j++)
                {
                    float k=j/60f;
                    float weight=Mathf.Sin(k*Mathf.PI)*Mathf.Sin(k*2*Mathf.PI);
                    float delta=key=="RootT.y"?-.012f:key.Contains("Upper Leg Front-Back")?.02f:
                        key.Contains("Lower Leg Stretch")?-.036f:0;
                    keys[j]=new Keyframe(k*clip.length,baseValue+delta*weight);
                }
                bindings.Add(binding);
                curves.Add(new AnimationCurve(keys));
            }
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
            ClipsByPath[path]=clip;
            return clip;
        }

        // 비행 모션은 골반이 원점인 클립이다. 접지 모션에 섞기 전 높이를 복원한다.
        static void RaiseFlight(AnimationClip clip,AnimationClip source)
        {
            var pelvis=AnimationUtility.GetCurveBindings(source).First(b=>b.path=="root/pelvis" &&
                b.propertyName=="m_LocalPosition.y");
            var keys=AnimationUtility.GetEditorCurve(source,pelvis).keys;
            for(int i=0;i<keys.Length;i++)keys[i].value+=_effects.flightHeight;
            AnimationUtility.SetEditorCurve(clip,pelvis,new AnimationCurve(keys));
        }
    }
}
