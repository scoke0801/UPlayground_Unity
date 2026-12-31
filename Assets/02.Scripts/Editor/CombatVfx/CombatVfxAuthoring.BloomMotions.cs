using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Event;
using Object = UnityEngine.Object;

namespace UPlayGround.Editor
{
    public sealed partial class CombatVfxAuthoring
    {
        private GameObject WaveBolt()
        {
            // 복제한 시각 계층만 사용한다. 구매본의 이동·충돌·자동 소멸 스크립트는 가져오지 않는다.
            var waves = Read<GameObject>(Source +
                "Hovl Studio/AAA Projectiles Vol 1/Prefabs/Projectiles(transform)/Projectile 7 pink.prefab");
            var shell = Read<GameObject>("Assets/03.Prefabs/Projectile/Myomyo_Default_Projectile.prefab");
            return Flowers("WaveBolt", t =>
            {
                var visual = Object.Instantiate(waves.transform.Find("Visuals/Projectile"), t, false);
                visual.name = "파동";
                visual.localScale = Vector3.one * .56f;
                foreach (var ps in visual.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.stopAction = ParticleSystemStopAction.None;
                    main.loop = true;
                    main.startColor = ps.name == "Core" ? Color.white : new Color(.63f, .49f, 1);
                }
                Flash(t, Lilac, .71f, loop: true);
                Light(t, "파동의 푸른 심", _gem, Ice, .68f, .34f, loop: true);
                Light(t, "진행 방향의 섬광", _star, Color.white, 1.4f, .37f, loop: true);
                Ribbon(t, "파동의 광심", _coil, _jet, Ice, .83f, .43f, -9.4f, loop: true, axial: true);
                Ribbon(t, "반대 방향으로 감기는 결", _coil, _silk, Lilac, 1.1f, .5f, 8.1f, loop: true, axial: true);
                var stars = Scatter(t, "입자 꼬리", _gem, Ice, 33, .12f, .25f, .17f, 0, .4f, .47f, stream: .15f, loop: true);
                var m = stars.main;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
            }, true, shell);
        }

        // 꽃술은 이 지팡이의 로컬 +Y 끝에 있다. 빠르게 휘둘러도 발사광이 공중에 남지 않도록 고정한다.
        private static void Cast(UPlayGround.Animation.MotionSetAsset motion, GameObject charge,
            GameObject flash, float start, float release, GameObject area = null)
        {
            var track = motion.motionSet.motions[0].events;
            track.RemoveAll(e => e is BeginParticleEvent);
            track.Add(new BeginParticleEvent
            {
                startTime = start, endTime = release, particlePrefab = charge, scale = 1,
                spawnPointName = "Staff", offset = Vector3.up * .73f,
                attachToTarget = true, destroyOnFinish = true
            });
            track.Add(new BeginParticleEvent
            {
                startTime = release, endTime = release + .34f, particlePrefab = flash,
                spawnPointName = "Staff", offset = Vector3.up * .73f,
                attachToTarget = true, destroyOnFinish = true, replacesWeaponTrail = true
            });
            if (!area) return;
            track.Add(new BeginParticleEvent
            {
                startTime = release, endTime = release + .01f, particlePrefab = area,
                attachToTarget = false, destroyOnFinish = false, poolCapacity = 6,
                scale = 1, offset = Vector3.up * .95f, projectToGround = true,
                groundLayers = 9, groundProbeDistance = 4, particleLifeTime = 3.6f
            });
        }

        private void AuthorStaffBloom()
        {
            if (!AssetDatabase.IsValidFolder(Bloom.TrimEnd('/')))
                AssetDatabase.CreateFolder(Effects.TrimEnd('/'), "StaffBloom");
            BloomPalette();
            var fire = Blossom(Sun, "SunBloom");
            var wave = Blossom(Lilac, "MoonBloom");
            var star = Blossom(Ice, "FrostBloom");
            var flower = Blossom(Peach, "PeachBloom");
            var heal = Blossom(Mint, "JadeBloom");

            var map = Edit<ActorAnimationMotionSet>(Player + "Staff/Bom_WeaponMotions.asset");
            var spark = FlowerMotion(map, "Spark");
            var ember = Tracks(spark).SelectMany(t => t).OfType<WeaponTechniqueEvent>().Single();
            ember.fallingVisual = Fall(true);
            ember.landingParticles = Ignition();
            ember.fieldParticles = Cinders();
            Cast(spark, fire, fire, .08f, ember.startTime);

            var pulse = FlowerMotion(map, "Pulse");
            var shot = Tracks(pulse).SelectMany(t => t).OfType<SpawnProjectileEvent>().Single();
            shot.projectilePrefab = WaveBolt().GetComponent<BaseProjectile>();
            shot.trailTint = new Color(.58f, .39f, 1f);
            shot.trailWidth = .22f;
            shot.trailSeconds = .17f;
            Cast(pulse, wave, wave, .04f, shot.startTime);

            var comet = FlowerMotion(map, "Comet");
            var strike = Tracks(comet).SelectMany(t => t).OfType<WeaponTechniqueEvent>().Single();
            strike.fallingVisual = Fall(false);
            strike.landingParticles = StarCrash();
            // 기존 공용 폭발과 착탄 효과가 두 겹으로 나오지 않게 한다. 점화 연쇄는 별도 이벤트다.
            strike.burstKey = string.Empty;
            Cast(comet, Blossom(Ice, "StarGather", true), star, .16f, strike.startTime);

            var nova = FlowerMotion(map, "Nova");
            Cast(nova, flower, flower, .06f, Tracks(nova).SelectMany(t => t).OfType<BeginCollisionEvent>().Single().startTime, Supernova());
            var rain = FlowerMotion(map, "Rain");
            Cast(rain, heal, heal, .12f, Tracks(rain).SelectMany(t => t).OfType<WeaponTechniqueEvent>().Single().startTime, Rain());
            StaffGrip();
        }

        // 같은 기술을 쓰는 다른 모델은 기존 공용 타임라인과 무기 축을 유지한다.
        private MotionSetAsset FlowerMotion(ActorAnimationMotionSet map, string key)
        {
            string path = Player + "Staff/Bom_Art_" + key + ".asset";
            Track(path);
            if (!System.IO.File.Exists(path) &&
                !AssetDatabase.CopyAsset(Player + "Signature/Staff_" + key + ".asset", path))
                throw new InvalidOperationException(path);
            var clip = Edit<MotionSetAsset>(path);
            map.SetAbilityMotionAsset(new MotionKey("Staff.Art." + key), clip);
            return clip;
        }

        // 원본 휴머노이드 손가락 커브만 편집한다. 왼손은 발사 직전부터 원래 펼치는 동작으로 돌아간다.
        private AnimationClip Grasp()
        {
            const string folder = "Assets/07.Animations/Player/UltimateRedesign/";
            const string path = folder + "Bom_CircleImpulse.anim";
            Track(path);
            var source = Read<AnimationClip>(folder + "YeonHoa_CircleImpulse.anim");
            var result = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!result)
            {
                result = Object.Instantiate(source);
                result.name = "Bom_CircleImpulse";
                AssetDatabase.CreateAsset(result, path);
            }
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var name = binding.propertyName;
                if (!name.EndsWith(" Stretched", StringComparison.Ordinal)) continue;
                bool left = name.StartsWith("LeftHand.", StringComparison.Ordinal);
                if (!left && !name.StartsWith("RightHand.", StringComparison.Ordinal)) continue;
                bool thumb = name.Contains("Thumb");
                float closed = name.EndsWith("1 Stretched", StringComparison.Ordinal) ? -.21f :
                    name.EndsWith("2 Stretched", StringComparison.Ordinal) ? -.61f : -.26f;
                if (thumb) closed *= .58f;
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                var keys = new Keyframe[175];
                for (int i = 0; i < keys.Length; ++i)
                {
                    float t = i / 30f;
                    float amount = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(left ? 4 : 0, left ? 12 : 6, i)) *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(left ? 91 : 174, left ? 83 : 168, i));
                    keys[i] = new Keyframe(t, Mathf.Lerp(curve.Evaluate(t), closed, amount));
                }
                AnimationUtility.SetEditorCurve(result, binding, new AnimationCurve(keys));
            }
            EditorUtility.SetDirty(result);
            AssetDatabase.SaveAssetIfDirty(result);
            return result;
        }

        private void StaffGrip()
        {
            var motion = Motion("Staff_FinalArt").motionSet;
            motion.motions[0].motionClip = Grasp();
            var track = motion.globalEvents;
            var grip = track.OfType<WeaponGripOffsetEvent>().Single();
            // 손목 기준의 파지점과 왼손 받침 방향. 두 손을 들어 올렸다가 손을 펼 때 원래 축으로 복귀한다.
            var palm = new Vector3(.00865f, .07353f, .01696f);
            var rotation = Quaternion.Euler(6.35335f, 202.342f, 271.2559f);
            Pose Hold(Vector3 direction, float slide)
            {
                var q = Quaternion.FromToRotation(rotation * Vector3.up, direction) * rotation;
                return new Pose(palm - q * Vector3.up * slide, q);
            }
            var baseGrip = new Pose(palm, rotation);
            var low = Hold(new Vector3(-.115f, -.054f, .062f), .21f);
            var high = Hold(new Vector3(-.145f, -.041f, .124f), .24f);
            var cast = Hold(rotation * Vector3.up, .14f);
            var keys = new (int frame, Pose pose)[] { (0, baseGrip), (10, low), (44, low), (58, high),
                (84, high), (91, cast), (139, cast), (165, baseGrip), (174, baseGrip) };
            grip.gripPoses = new Pose[175];
            for (int k = 1; k < keys.Length; ++k)
            {
                var (start, a) = keys[k - 1];
                var (end, b) = keys[k];
                for (int frame = start; frame <= end; ++frame)
                {
                    float w = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, frame));
                    grip.gripPoses[frame] = new Pose(Vector3.Lerp(a.position, b.position, w),
                        Quaternion.Slerp(a.rotation, b.rotation, w));
                }
            }
            grip.translationOffset = palm;
            grip.overrideRotation = true;
            grip.rotationOffset = rotation.eulerAngles;
            foreach (var fx in track.OfType<BeginParticleEvent>().Where(p => p.spawnPointName == "Staff"))
                fx.offset = Vector3.up * .73f;
        }
    }
}
