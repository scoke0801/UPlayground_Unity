using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Party;
using UPlayGround.Combat;
using UPlayGround.Animation;
using UPlayGround.Data.Path;
using UPlayGround.Data.Event;
using UPlayGround.MovementController;
using UPlayGround.State;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Ability.Tests
{
    public sealed class CompanionMovementTests
    {
        [Test]
        public void 액터_정의가_없는_동료도_투사체가_적을_감지한다()
        {
            var root = new GameObject();
            root.SetActive(false);
            try
            {
                var companion = root.AddComponent<CompanionActor>();
                var serialized = new SerializedObject(companion);
                serialized.FindProperty("_actorType").intValue =
                    (int)(Data.EnumType.ActorType.Companion | Data.EnumType.ActorType.Combat);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreNotEqual(0, companion.GetAttackTargetLayerMask().value & LayerMask.GetMask("Enemy"));
                Assert.Greater(Rules.projectileReach, Rules.reach);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 소수전은_리더를_돕고_다수전은_비어있는_적을_맡는다()
        {
            var rules = Rules;
            float free = CompanionActor.ScoreEnemy(rules, 3, false, false, 0, 3, 0);
            Assert.Greater(CompanionActor.ScoreEnemy(rules, 2, false, true, 0, 2, 1), free);
            Assert.Less(CompanionActor.ScoreEnemy(rules, 2, false, true, 0, 3, 1), free);
        }

        [Test]
        public void 피격_당사자의_반격_우선도는_시간에_따라_사라진다()
        {
            var rules = Rules;
            float Score(float remaining) => CompanionActor.ScoreEnemy(rules, 3, false, false, remaining, 3, 0);
            float protect = CompanionActor.ScoreEnemy(rules, 3, false, true, 0, 3, 0);
            Assert.Greater(Score(rules.retaliationSeconds), protect);
            Assert.Less(Score(rules.retaliationSeconds / 2), Score(rules.retaliationSeconds));
            Assert.Less(Score(0), protect);
            Assert.AreEqual(Score(0), Score(-1));
        }

        [Test]
        public void 도착점이_비어도_도중에_아군을_관통할_수_없다()
        {
            float diameter = Rules.bodyRadius * 2f;
            var step = Vector3.forward * (diameter * 3f);
            Assert.IsFalse(CompanionSteering.CanFinishStride(Vector3.zero, step, step * 0.5f, diameter));
            Assert.IsFalse(CompanionSteering.CanFinishStride(Vector3.zero, step, step * 0.1f, diameter));
            Assert.IsTrue(CompanionSteering.CanFinishStride(Vector3.zero, -step, step * 0.1f, diameter));
        }

        [TestCase(0.333f)]
        [TestCase(0.298f)]
        [TestCase(0.159f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 120f)]
        public void 밀집_교전에서_긴_프레임에도_적과_동료_사이로_접근한다(float delta)
        {
            var rules = Rules;
            // 실전 정체 시점의 상대 좌표다. 표적은 세 동료와의 거리로 추정했다.
            var enemy = new Vector3(-1.34f, 0, 0.722f);
            var near = new Vector3(-0.6f, 0, 0.965f);
            var far = new Vector3(-0.467f, 0, 2.137f);
            var goal = enemy + new Vector3(-3.516f, 0, -1.397f).normalized *
                (rules.reach - rules.stopDistance * 2 - rules.bodyRadius);
            float speed = Mathf.Lerp(rules.walkSpeed, rules.runSpeed,
                Mathf.InverseLerp(rules.stopDistance, rules.brakeDistance, goal.magnitude));
            float distance = Mathf.Min(speed * delta, goal.magnitude - rules.stopDistance);
            int count = CompanionSteering.StrideCount(distance, rules.bodyRadius);
            var point = Vector3.zero;
            int side = 0;
            float diameter = rules.bodyRadius * 2;
            var footwork = new CompanionFootwork();
            float reach = rules.reach - rules.stopDistance;
            Assert.IsTrue(footwork.Approach(enemy.magnitude, reach, 0f, rules));
            for (int i = 0; i < count; i++)
            {
                var stride = (goal - point).normalized * (distance / count);
                var passage = new CompanionPassage(stride);
                var tight = new CompanionPassage(stride);
                foreach (var other in new[] { near, far, enemy })
                {
                    passage.Include(point, other, other == enemy ? diameter : rules.shoulderRoom);
                    tight.Include(point, other, diameter);
                }
                var path = passage.ResolveWithClearance(ref side, tight);
                Assert.Greater(path.magnitude, 0f);
                Assert.LessOrEqual(path.magnitude, rules.bodyRadius + 0.0001f);
                point += path;
                Assert.GreaterOrEqual(Vector3.Distance(point, enemy), diameter);
                Assert.GreaterOrEqual(Vector3.Distance(point, near), diameter);
                Assert.GreaterOrEqual(Vector3.Distance(point, far), diameter);
                if (footwork.HasArrived(Vector3.Distance(point, enemy), reach, rules)) break;
            }
            if (delta >= 0.298f)
            {
                Assert.IsFalse(footwork.Approach(Vector3.Distance(point, enemy), reach, delta, rules));
                Assert.Greater(Vector3.Distance(point, enemy), rules.shoulderRoom);
            }
            Assert.Less(Vector3.Distance(point, goal), goal.magnitude);
            Assert.Less(Vector3.Distance(point, enemy), enemy.magnitude);
            Assert.LessOrEqual(point.magnitude, distance + 0.0001f);
        }

        [Test]
        public void 교대_거리_밖에서는_붙어_싸우던_적만_유지하고_이탈하면_놓는다()
        {
            var rules = Rules;
            float gap = rules.exchangeRange + rules.reach;
            float radius = rules.radius;
            float reach = rules.reach;
            float far = reach + 2 * rules.stopDistance;
            Assert.IsFalse(CompanionSteering.CanEngage(rules, gap * gap, reach * reach, false));
            Assert.IsTrue(CompanionSteering.CanContinueExchange(rules, gap * gap, gap * gap, reach * reach));
            Assert.IsFalse(CompanionSteering.CanContinueExchange(rules, gap * gap, gap * gap, far * far));
            Assert.IsTrue(CompanionSteering.CanContinueExchange(rules, gap * gap, gap * gap, far * far, true));
            float escaped = reach + rules.brakeDistance + rules.stopDistance;
            Assert.IsFalse(CompanionSteering.CanContinueExchange(rules, gap * gap, gap * gap, escaped * escaped, true));
            Assert.IsFalse(CompanionSteering.CanContinueExchange(rules, radius * radius, gap * gap, far * far, true));
            Assert.IsFalse(CompanionSteering.CanContinueExchange(rules, radius * radius, gap * gap, reach * reach));
            Assert.IsFalse(CompanionSteering.CanContinueExchange(rules, gap * gap, radius * radius + 1, reach * reach));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 모퉁이에서_첫_우회가_막히면_열린_쪽으로_계속_나간다(int fps)
        {
            var rules = Rules;
            var root = new GameObject("동료 모퉁이 검사");
            try
            {
                var start = new Vector3(2300, 8000, 987);
                var floor = root.AddComponent<BoxCollider>();
                floor.center = start - Vector3.up;
                floor.size = new Vector3(20, 2, 20);
                float step = rules.runSpeed / fps;
                float offset = rules.bodyRadius + step * 0.5f + 0.5f;
                var front = root.AddComponent<BoxCollider>();
                front.center = start + Vector3.up + Vector3.forward * offset;
                front.size = new Vector3(8, 2, 1);
                var right = root.AddComponent<BoxCollider>();
                right.center = start + Vector3.up + Vector3.right * offset;
                right.size = new Vector3(1, 2, 8);
                Physics.SyncTransforms();
                var steering = new CompanionSteering();
                var point = start;
                for (int i = 0; i < 5; i++)
                {
                    Assert.IsTrue(steering.TryStep(point, Vector3.forward, step, 1, true, rules, out var next));
                    Assert.Less(next.x, point.x);
                    point = next;
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 합류와_교전_중_두_동료_사이에서_몸이_통과할_폭이면_빠져나간다(int fps)
        {
            var rules = Rules;
            float diameter = rules.bodyRadius * 2;
            foreach (float gap in new[] { rules.meleeSpacing, rules.shoulderRoom })
            {
                float offset = (diameter + gap) * 0.5f;
                var origin = Vector3.back * 2;
                int side = 0;
                var step = Vector3.forward * (rules.runSpeed / fps);
                for (int i = 0; i < fps; i++)
                {
                    var passage = new CompanionPassage(step);
                    var tight = new CompanionPassage(step);
                    foreach (var other in new[] { Vector3.left * offset, Vector3.right * offset })
                    {
                        passage.Include(origin, other, gap);
                        tight.Include(origin, other, diameter);
                    }
                    origin += passage.ResolveWithClearance(ref side, tight);
                    Assert.GreaterOrEqual(Vector3.Distance(origin, Vector3.right * offset), diameter);
                    Assert.GreaterOrEqual(Vector3.Distance(origin, Vector3.left * offset), diameter);
                }
                Assert.Greater(origin.z, rules.reach);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 연계_워프는_프레임률과_무관하게_도착한다(int fps)
        {
            var dash = new global::UPlayGround.Data.Combat.SpecialBreakAttackAsset.LinkDash();
            var actor = new GameObject();
            var target = new GameObject();
            try
            {
                target.transform.position = Vector3.back * 12;
                var warp = actor.AddComponent<MotionWarpController>().BeginApproach(target.transform, 1.5f,
                    dash.TravelTime(10.5f), dash.progress);
                Vector3 position = Vector3.zero;
                for (int i = 0; i < fps; i++) position += warp.Step(position, 1f / fps) / fps;
                Assert.That(position.z, Is.EqualTo(-10.5f).Within(.001f));
                Assert.That(dash.anticipation + warp.Elapsed, Is.EqualTo(.4f).Within(.001f));
                Assert.That(dash.anticipation + warp.Elapsed + dash.arrivalPause, Is.LessThanOrEqualTo(.45f));
                Assert.That(dash.Allows(target.transform.position, true, true, false), Is.True);
                Assert.That(dash.Allows(Vector3.back * 13, true, true, false), Is.False);
                Assert.That(dash.Allows(Vector3.up * 2, true, true, false), Is.False);
                Assert.That(dash.Allows(Vector3.back, false, true, false), Is.False);
                Assert.That(dash.Allows(Vector3.back, true, true, true), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actor);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void 노출_잠금은_같은_회차만_해제한다()
        {
            var actor = new GameObject();
            try
            {
                var gauge = actor.AddComponent<global::UPlayGround.Components.MonsterBreakGauge>();
                typeof(global::UPlayGround.Components.MonsterBreakGauge).GetField("_isExposed",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(gauge, true);
                Assert.That(gauge.TryLockExposure(0), Is.True);
                gauge.UnlockExposure(1);
                Assert.That(gauge.ExposureLocked, Is.True);
                gauge.UnlockExposure(0);
                Assert.That(gauge.ExposureLocked, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(actor); }
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void 벽_접선_잔속이_정지_경계를_오가도_몸이_목표로_튀지_않는다(float side)
        {
            var tangent = Vector3.right * side;
            var target = Vector3.forward + Vector3.up;
            Vector3 Facing(float speed) => EnemyLocomotionHelper.SlideFacing(target, tangent * speed + Vector3.down);
            Assert.AreEqual(Vector3.forward, Facing(0f));
            Assert.AreEqual(tangent, Facing(0.5f));
            foreach (float speed in new[] { 0.29892f, 0.37463f, 0.33672f, 0.38101f, 0.33237f })
            {
                var facing = Facing(speed);
                Assert.That(facing.y, Is.Zero);
                Assert.That(Vector3.Angle(facing, tangent), Is.LessThan(CombatTurn.ForwardCone));
            }
        }

        [Test]
        public void 벽을_따라_추격할_때_잔속이_출발_경계를_오가도_선회를_다시_시작하지_않는다()
        {
            Assert.IsFalse(EnemyLocomotionHelper.ContinuesSlide(0.46f * 0.46f, MotionTags.Idle));
            Assert.IsTrue(EnemyLocomotionHelper.ContinuesSlide(0.25f, MotionTags.Idle));
            var slot = MotionTags.Run;
            foreach (float speed in new[] { 0.49f, 0.55f, 0.44f, 0.51f, 0.43f, 0.64f })
            {
                Assert.IsTrue(EnemyLocomotionHelper.ContinuesSlide(speed * speed, slot));
                slot = MotionTags.Walk;
            }
            Assert.IsFalse(EnemyLocomotionHelper.ContinuesSlide(0.34f * 0.34f, slot));
            Assert.IsFalse(EnemyLocomotionHelper.ContinuesSlide(0f, slot));
        }

        [Test]
        public void 추격_중_벽_접촉이_잠깐_풀려도_실제_가속_뒤에_달린다()
        {
            var slot = MotionTags.Run;
            foreach (var (blocked, speed) in new[] { (true, 0.6f), (false, 0.95f), (true, 0.79f),
                         (false, 0.6f), (true, 1.37f), (false, 1.87f), (true, 2.48f) })
            {
                Assert.IsTrue(EnemyLocomotionHelper.PreferWalk(blocked, slot, speed * speed, 3f));
                slot = MotionTags.Walk;
            }
            Assert.IsFalse(EnemyLocomotionHelper.PreferWalk(false, slot, 3.85f * 3.85f, 3f));
            Assert.IsFalse(EnemyLocomotionHelper.PreferWalk(false, MotionTags.Idle, 1f, 3f));
            Assert.IsFalse(EnemyLocomotionHelper.PreferWalk(true, slot, 1f, 0f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 보폭_상한을_쓰는_모든_셋은_출발과_제동에서_한번씩만_걸음을_바꾼다(int fps)
        {
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ActorAnimationMotionSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (!set || !set.UsesStrideLimits) continue;
                checkedCount++;
                Assert.That(set.gaitThresholds.y, Is.LessThanOrEqualTo(set.walkStride.speed * set.maxStrideRate + 0.0001f), set.name);
                float peak = set.LimitTravelSpeed(float.PositiveInfinity, true);
                Assert.That(peak, Is.GreaterThan(set.gaitThresholds.y), set.name);
                float dt = 1f / fps;
                bool run = false;
                bool sprint = false;
                int sprintChanges = 0;
                int changes = 0;
                Vector3 velocity = Vector3.zero;
                foreach (float target in new[] { peak, 0f })
                {
                    int count = Mathf.CeilToInt(peak / (target > 0 ? set.strideAcceleration : set.strideBraking) * fps) + 2;
                    for (int i = 0; i < count; i++)
                    {
                        velocity = set.AdvanceStride(velocity, Vector3.forward * target, dt);
                        bool next = set.ShouldRun(velocity.magnitude, run);
                        if (run != next) changes++;
                        run = next;
                        bool nextSprint = set.ShouldSprint(velocity.magnitude, sprint);
                        if (sprint != nextSprint) sprintChanges++;
                        sprint = nextSprint;
                        float basis = sprint ? set.sprintSpeed : run ? set.runStride.speed : set.walkStride.speed;
                        Assert.That(velocity.magnitude / basis, Is.LessThanOrEqualTo(set.maxStrideRate + 0.0001f), set.name);
                    }
                }
                Assert.That(changes, Is.EqualTo(2), set.name);
                Assert.That(sprintChanges, Is.EqualTo(set.HasSprintStride ? 2 : 0), set.name);
                Assert.That(velocity, Is.EqualTo(Vector3.zero));
            }
            Assert.That(checkedCount, Is.Positive);
        }

        [TestCase("Assets/03.Prefabs/Actor/Monster/MonsterActor_Skeleton_Common.prefab", true)]
        [TestCase("Assets/03.Prefabs/Actor/Monster/MonsterActor_Skeleton_Sword.prefab", true)]
        [TestCase("Assets/03.Prefabs/Characters/GeneratedNpcAppearances/Npc/NPC_Gen_S11_F_07/NPC_Gen_S11_F_07.prefab", false)]
        public void 지지_중_필요한_수평_보정이_다리_허용량을_넘지_않는다(string path, bool includeRun)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                var actor = body.GetComponentInChildren<global::UPlayGround.Animation.ActorAnimator>();
                var set = actor.MotionSet;
                var rig = actor.GetComponentInChildren<Animator>();
                Assert.That(set.UsesStrideLimits, Is.EqualTo(includeRun));
                foreach (var slot in new[] { MotionTags.Walk, MotionTags.Run })
                {
                    if (slot == MotionTags.Run && !includeRun) continue;
                    var stride = slot == MotionTags.Walk ? set.walkStride : set.runStride;
                    var motion = set.GetMotionSet(slot).motions[0];
                    var clip = motion.motionClip;
                    Assert.That(stride.stance.y, Is.Positive);
                    foreach (bool left in new[] { false, true })
                    {
                        var toe = actor.transform.Find(left ? set.leftToePath : set.rightToePath);
                        Assert.That(toe, Is.Not.Null);
                        float start = stride.stance.x + (left ? 0.5f : 0);
                        Vector3 origin = default;
                        for (int i = 0; i <= 32; i++)
                        {
                            float t = stride.stance.y * i / 32;
                            clip.SampleAnimation(rig.gameObject, Mathf.Repeat(start + t, 1) * clip.length);
                            var position = toe.position + actor.transform.forward * (t * clip.length * stride.speed / motion.playbackSpeed);
                            if (i == 0) origin = position;
                            var drift = Vector3.ProjectOnPlane(position - origin, Vector3.up);
                            Assert.That(drift.magnitude, Is.LessThan(set.maxPlantCorrection), path);
                        }
                    }
                }
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void 보폭을_제한해도_보유한_측면과_후진을_고르고_경계에서_떨지_않는다(bool run)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/Actor/Monster/Monster_Imp.prefab");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            ActorAnimationMotionSet set = null;
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var animator = body.GetComponent<global::UPlayGround.Animation.ActorAnimator>();
                set = UnityEngine.Object.Instantiate(animator.MotionSet);
                using var serialized = new SerializedObject(animator);
                serialized.FindProperty("_motionSet").objectReferenceValue = set;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var style = run ? EnemyLocomotionHelper.LocoStyle.Run : EnemyLocomotionHelper.LocoStyle.Walk;
                var forward = EnemyLocomotionHelper.ForwardKey(style);
                var side = EnemyLocomotionHelper.GetKey(90f, style);
                var back = EnemyLocomotionHelper.GetKey(180f, style);
                // 같은 에셋을 여러 슬롯에 연결해도 슬롯 방향과 보행 종류가 섞이지 않아야 한다.
                var slots = (System.Collections.IDictionary)typeof(ActorAnimationMotionSet)
                    .GetField("motionSlots").GetValue(set);
                slots[side] = slots[back] = set.GetMotionSetAsset(forward);
                var current = forward;
                void Check(float angle, global::UPlayGround.Gameplay.Tag.GameplayTag expected)
                {
                    var velocity = Quaternion.AngleAxis(angle, Vector3.up) * body.transform.forward;
                    current = EnemyLocomotionHelper.ResolveDirection(animator, velocity, body.transform, style, current);
                    Assert.That(current, Is.EqualTo(expected));
                }

                Check(90f, forward);
                set.faceTravel = false;
                Check(46f, forward);
                Check(55f, side);
                Check(44f, side);
                Check(140f, back);
                Check(-170f, back);
                Check(0f, forward);
                set.maxStrideRate = 0;
                Check(46f, forward);
                Check(55f, side);
                Check(44f, side);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                if (set != null) UnityEngine.Object.DestroyImmediate(set);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 임프_추격과_배회_사이에서_실제_속도에_따라_한번씩_걸음을_바꾼다(int fps)
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(
                "Assets/10.Datas/Actor/Enemy/Imp/Motion/Imp_MotionSet.asset");
            Assert.That(set.UsesStrideLimits, Is.True);
            float chase = set.LimitTravelSpeed(7.8f, true);
            float circle = set.LimitTravelSpeed(3.25f, false);
            Assert.That(chase, Is.EqualTo(3.9f).Within(0.001f));
            Assert.That(circle, Is.LessThan(set.gaitThresholds.y));
            Assert.That(set.LimitTravelSpeed(chase, true, 0.1f), Is.LessThan(chase));
            Vector3 velocity = Vector3.zero;
            bool running = false;
            int switches = 0;
            for (int i = 0; i < fps * 2; i++)
            {
                float target = i < fps ? chase : circle;
                velocity = set.AdvanceStride(velocity, Vector3.forward * target, 1f / fps);
                bool next = set.ShouldRun(velocity.magnitude, running);
                if (next != running) switches++;
                running = next;
                float basis = running ? set.runStride.speed : set.walkStride.speed;
                Assert.That(velocity.magnitude / basis, Is.LessThanOrEqualTo(1.301f));
                if (i == fps) Assert.That(running, Is.True);
            }
            Assert.That(switches, Is.EqualTo(2));
            Assert.That(running, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void 임프_양발의_지지_구간과_보폭은_실제_클립과_일치한다(bool run)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/Actor/Monster/Monster_Imp.prefab");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var animator = body.GetComponent<global::UPlayGround.Animation.ActorAnimator>();
                var set = animator.MotionSet;
                Assert.That(EnemyLocomotionHelper.Facing(animator, Vector3.right, Vector3.forward),
                    Is.EqualTo(Vector3.right));
                var stride = run ? set.runStride : set.walkStride;
                var clip = set.GetMotionSetAsset(run ? MotionTags.Run : MotionTags.Walk).motionSet.motions[0].motionClip;
                Assert.That(clip.isLooping, Is.True);
                Assert.That(set.maxPlantCorrection, Is.Positive);
                foreach (bool left in new[] { false, true })
                {
                    var toe = body.transform.Find(left ? set.leftToePath : set.rightToePath);
                    Assert.That(toe, Is.Not.Null);
                    float touchdown = stride.stance.x + (left ? 0.5f : 0f);
                    clip.SampleAnimation(body, touchdown * clip.length);
                    float start = toe.position.z;
                    float duration = stride.stance.y * clip.length;
                    Assert.That(duration, Is.Positive);
                    for (int i = 1; i <= 12; i++)
                    {
                        float elapsed = duration * i / 12f;
                        clip.SampleAnimation(body, Mathf.Repeat(touchdown * clip.length + elapsed, clip.length));
                        float drift = toe.position.z + elapsed * stride.speed - start;
                        Assert.That(Mathf.Abs(drift), Is.LessThan(0.055f), toe.name);
                    }
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCase(2f, 4f, 2f, 0.5f)]
        [TestCase(3f, 0f, 2f, 1.5f)]
        [TestCase(1f, 0.01f, 2f, 0.5f)]
        [TestCase(1f, 0f, 0f, 1f)]
        public void 걸음_주기는_실측_속도와_클립_보폭을_따른다(float speed, float clip, float fallback, float expected)
        {
            Assert.That(global::UPlayGround.Animation.ActorAnimator.StrideRate(speed, clip, fallback), Is.EqualTo(expected));
        }

        [Test]
        public void 사거리_경계를_오가는_적을_따라_매번_출발하지_않고_지속_이탈에는_접근한다()
        {
            var rules = Rules;
            var feet = new CompanionFootwork();
            float reach = rules.reach;
            float edge = reach + rules.restartMargin;
            Assert.IsFalse(feet.Approach(reach, reach, 0f, rules));
            for (int i = 1; i <= 10; i++)
                Assert.IsFalse(feet.Approach(i % 2 == 0 ? reach : edge, reach, i * rules.locomotionHold, rules));
            Assert.IsFalse(feet.Approach(edge, reach, 2f, rules));
            Assert.IsTrue(feet.Approach(edge, reach, 2f + 2 * rules.locomotionHold, rules));
            Assert.IsTrue(feet.Approach(reach, reach, 3f, rules));
            Assert.IsFalse(feet.Approach(reach - rules.restartMargin, reach, 4f, rules));
            Assert.IsTrue(feet.Approach(reach + rules.stopDistance, reach, 4f, rules));
        }

        [Test]
        public void 공격_자리_결정_중_짧은_차단은_보행을_끊지_않는다()
        {
            var rules = Rules;
            var state = new CompanionLocomotion();
            float delta = rules.locomotionHold / 3;
            Assert.IsTrue(state.UpdateMotion(rules.runSpeed, delta, rules, true));
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(state.UpdateMotion(0, delta, rules, true));
            Assert.IsTrue(state.UpdateMotion(rules.walkSpeed, delta, rules, true));
            Assert.IsFalse(state.UpdateMotion(0, rules.blend, rules, true));
        }

        [Test]
        public void 정면의_작은_흔들림은_무시하고_회전은_좌우와_뒤를_구분한다()
        {
            Assert.IsTrue(CombatTurn.Select(CombatTurn.ForwardCone) == default);
            Assert.AreEqual(MotionTags.Stand_Idle_Turn_L45, CombatTurn.Select(-40));
            Assert.AreEqual(MotionTags.Stand_Idle_Turn_R45, CombatTurn.Select(50));
            Assert.AreEqual(MotionTags.Stand_Idle_Turn_L90, CombatTurn.Select(-95));
            Assert.AreEqual(MotionTags.Stand_Idle_Turn_R90, CombatTurn.Select(85));
            Assert.AreEqual(MotionTags.Stand_Idle_Turn_180, CombatTurn.Select(-170));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 되치기_접근은_루트를_더하지_않고_표적이_사라지면_멈춘다(int fps)
        {
            var owner = new GameObject("동료");
            var enemy = new GameObject("표적");
            try
            {
                var motion = owner.AddComponent<CompanionMotionWarp>();
                motion.Initialize();
                var clip = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(
                    "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/SwordShield_Move_Scoop.asset");
                var move = (AttackExcursionEvent)clip.motionSet.motions[0].events.Find(e => e is AttackExcursionEvent);
                float delta = 1f / fps;
                enemy.transform.position = Vector3.forward * 2.4f;
                motion.BeginAttack(enemy.transform, null);
                move.Execute(owner);
                Assert.IsFalse(motion.TryStep(Vector3.forward, delta, out _));
                motion.EndAttack();
                motion.BeginAttack(enemy.transform, null, true);
                move.Execute(owner);
                int frames = Mathf.CeilToInt((move.endTime - move.startTime) * fps);
                for (int i = 1; i <= frames; i++)
                {
                    move.Tick(owner, (float)i / frames, delta);
                    Assert.IsTrue(motion.TryStep(Vector3.right, delta, out var step));
                    Assert.LessOrEqual(step.magnitude, move.maxSpeed * delta + .0001f);
                    owner.transform.position += step;
                    motion.CompleteStep();
                }
                Assert.AreEqual(0f, owner.transform.position.x);
                Assert.AreEqual(move.stopDistance, enemy.transform.position.z - owner.transform.position.z, .001f);
                enemy.transform.position += Vector3.forward * 5;
                motion.TryStep(Vector3.forward, delta, out var extra);
                Assert.Less(extra.magnitude, .001f);
                owner.transform.position = Vector3.zero;
                enemy.SetActive(false);
                motion.TryStep(Vector3.forward, delta, out var stopped);
                Assert.AreEqual(Vector3.zero, stopped);
                move.OnCompleteEvent(owner);
                Assert.IsFalse(motion.TryStep(Vector3.forward, delta, out _));
                motion.EndAttack();
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void 동료_워프는_지정한_적에_접근하고_마지막_이동_뒤_종료한다()
        {
            var owner = new GameObject("동료");
            var enemy = new GameObject("표적");
            try
            {
                var motion = owner.AddComponent<CompanionMotionWarp>();
                motion.Initialize();
                var warp = owner.GetComponent<MotionWarpController>();
                var window = new MotionEvent_MotionWarp { targetKey = "followup" };
                enemy.transform.position = Vector3.forward * 2f;
                motion.BeginAttack(enemy.transform, null);
                Assert.IsFalse(motion.TryStep(Vector3.forward, .02f, out _));
                window.Execute(owner);
                Assert.AreSame(enemy.transform, warp.ActiveTarget.anchor);
                Assert.AreEqual("followup", warp.ActiveKey);
                window.OnCompleteEvent(owner);
                Assert.IsTrue(warp.IsPendingEnd);
                Assert.IsTrue(motion.TryStep(Vector3.forward * 3f + Vector3.up, .02f, out var step));
                Assert.That(step.z, Is.GreaterThan(0f).And.LessThan(2f));
                Assert.AreEqual(0f, step.y);
                owner.transform.position += step;
                motion.CompleteStep();
                Assert.IsFalse(warp.IsMotionWarping);
                window.Execute(owner);
                Assert.IsTrue(warp.IsMotionWarping);
                motion.EndAttack();
                window.OnCompleteEvent(owner);
                Assert.IsFalse(warp.HasTarget);
                Assert.IsFalse(warp.IsMotionWarping);
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void 도착_경계의_한_프레임_명령은_무시하고_지속_명령과_회피에는_반응한다()
        {
            var rules = Rules;
            var state = new CompanionLocomotion();
            float edge = rules.stopDistance + rules.restartMargin / 2;
            float delta = rules.locomotionHold / 2;
            for (int i = 0; i < 10; i++)
            {
                Assert.IsFalse(state.CanStep(edge, delta, false, rules));
                Assert.IsFalse(state.CanStep(rules.stopDistance, delta, false, rules));
            }
            Assert.IsFalse(state.CanStep(edge, delta, false, rules));
            Assert.IsTrue(state.CanStep(edge, delta, false, rules));
            Assert.IsTrue(new CompanionLocomotion().CanStep(edge, delta, true, rules));
        }

        [Test]
        public void 실제_속도가_두_문턱_사이에_있으면_기존_모션을_유지하고_정지는_확인한다()
        {
            var rules = Rules;
            var state = new CompanionLocomotion();
            float delta = rules.locomotionHold / 2;
            float middle = (rules.motionStopSpeed + rules.motionStartSpeed) / 2;
            Assert.IsFalse(state.UpdateMotion(middle, delta, rules));
            Assert.IsTrue(state.UpdateMotion(rules.runSpeed, delta, rules));
            Assert.IsTrue(state.UpdateMotion(middle, delta, rules));
            Assert.IsTrue(state.UpdateMotion(0, delta, rules));
            Assert.IsFalse(state.UpdateMotion(0, delta, rules));
        }

        [Test]
        public void 원형_예고는_반응_시간이_지나고_충돌_전일_때만_대응한다()
        {
            var rules = Rules;
            Assert.That(rules.areaEvadeChance, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.IsFalse(CompanionSteering.CanReactToArea(0, 1, rules));
            Assert.IsTrue(CompanionSteering.CanReactToArea(rules.areaReactionDelay, 1, rules));
            Assert.IsFalse(CompanionSteering.CanReactToArea(rules.areaReactionDelay, 0, rules));
        }

        [Test]
        public void 접촉_효과는_방어와_무효_피격을_구분한다()
        {
            Assert.AreEqual(FXKeyType.playerGuardFX.ToKey(),
                CombatFeedbackDispatcher.ResolveContactFx(DefenseOutcome.Block, false, "hit"));
            Assert.AreEqual(FXKeyType.ParryFX.ToKey(),
                CombatFeedbackDispatcher.ResolveContactFx(DefenseOutcome.PerfectGuard, false, "hit"));
            Assert.IsNull(CombatFeedbackDispatcher.ResolveContactFx(DefenseOutcome.Invincible, false, "hit"));
            Assert.AreEqual("hit", CombatFeedbackDispatcher.ResolveContactFx(DefenseOutcome.None, true, "hit"));
            Assert.AreEqual(FXKeyType.DefaultCombatHit.ToKey(),
                CombatFeedbackDispatcher.ResolveContactFx(DefenseOutcome.None, true, ""));
        }

        private static PartyConfigSO.CompanionSettings Rules => AssetDatabase.LoadAssetAtPath<PartyConfigSO>(
            "Assets/10.Datas/Party/PartyConfig.asset").companions;

        [TestCase("Bow_Move_Light0", true)]
        [TestCase("Staff_Move_Light0", true)]
        [TestCase("GreatSword_Move_Light0", false)]
        public void 연계는_사격_모션에서만_발사_이벤트를_사용한다(string key, bool ranged)
        {
            var motion = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(
                "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/" + key + ".asset");
            Assert.IsNotNull(motion);
            float release = CompanionActor.LinkReleaseTime(motion);
            Assert.AreEqual(ranged, release >= 0f);
            if (ranged)
                Assert.Less(release + Rules.linkRange / Rules.linkShotSpeed + Rules.linkRecovery,
                    Rules.linkPauseSeconds);
        }

        [Test]
        public void 근접_연계는_짧아도_대시가_보이고_최대_거리에서도_시간_안에_끝난다()
        {
            var rules = Rules;
            Assert.AreEqual(0f, rules.LinkDashDuration(rules.linkReach));
            Assert.Greater(rules.linkDashMinSeconds, 0f);
            Assert.AreEqual(rules.linkDashMinSeconds, rules.LinkDashDuration(rules.linkReach + .1f));
            Assert.Less(rules.LinkDashDuration(rules.linkRange) + rules.linkStrikeDelay + rules.linkRecovery,
                rules.linkPauseSeconds);
        }

        [Test]
        public void 공격_후_적이_교차해도_한_보폭_밖으로_벗어나기_전까지_대기한다()
        {
            var rules = Rules;
            var footwork = new CompanionFootwork();
            float edge = rules.reach + rules.stopDistance * 0.5f;
            Assert.IsFalse(footwork.Hold(edge * edge, true, rules));
            foreach (float x in new[] { rules.reach, 0f, -rules.reach, -edge, -rules.reach, -edge })
                Assert.IsTrue(footwork.Hold(x * x, true, rules));
            Assert.IsFalse(footwork.Hold(0f, false, rules));
            Assert.IsTrue(footwork.Hold(0f, true, rules));
            float escaped = rules.reach + rules.stopDistance * 2;
            Assert.IsFalse(footwork.Hold(escaped * escaped, true, rules));
            Assert.IsFalse(footwork.Hold(edge * edge, true, rules));
        }

        [Test]
        public void 측면은_한_자리에_고정하고_도착한_뒤_표적이_움직여도_다시_출발하지_않는다()
        {
            var rules = Rules;
            var footwork = new CompanionFootwork();
            Vector3 side = Vector3.right * (rules.reach - rules.stopDistance);
            footwork.ChooseFlank(side);
            foreach (var origin in new[] { Vector3.forward, Vector3.back, Vector3.left })
            {
                var target = Vector3.forward * 0.2f;
                Assert.IsTrue(footwork.ContinueFlank(origin, target, rules.reach, rules.stopDistance, out var slot));
                Assert.AreEqual(side, slot);
            }
            Assert.IsFalse(footwork.ContinueFlank(side + Vector3.up, Vector3.zero, rules.reach, rules.stopDistance, out _));
            Assert.IsFalse(footwork.ContinueFlank(Vector3.left, Vector3.zero, rules.reach, rules.stopDistance, out _));
            Assert.IsTrue(footwork.FlankChosen);
        }

        [Test]
        public void 측면이_막히거나_사거리에서_벗어나면_반대편으로_되짚지_않는다()
        {
            var rules = Rules;
            var footwork = new CompanionFootwork();
            var slot = Vector3.right;
            footwork.ChooseFlank(slot);
            Assert.IsFalse(CompanionSteering.ClosesGap(Vector3.zero, Vector3.left, slot));
            Assert.IsFalse(CompanionSteering.ClosesGap(Vector3.zero, Vector3.forward, slot));
            Assert.IsTrue(CompanionSteering.ClosesGap(Vector3.zero, Vector3.right + Vector3.up, slot));
            Assert.IsFalse(footwork.ContinueFlank(Vector3.zero, Vector3.left * rules.reach,
                rules.reach, rules.stopDistance, out _));
            Assert.IsTrue(footwork.FlankChosen);
            Assert.IsFalse(footwork.ContinueFlank(Vector3.zero, Vector3.zero, rules.reach, rules.stopDistance, out _));
        }

        [Test]
        public void 복귀한_동료의_등_뒤로_붙은_적만_교대_범위_안에서_다시_상대한다()
        {
            var rules = Rules;
            float gap = CompanionSteering.PursuitRange(rules, false) - rules.stopDistance;
            float near = gap + rules.reach;
            Assert.IsTrue(CompanionSteering.CanEngage(rules, near * near, rules.reach * rules.reach, false));
            float far = rules.reach + rules.stopDistance;
            Assert.IsFalse(CompanionSteering.CanEngage(rules, near * near, far * far, false));
            Assert.IsTrue(CompanionSteering.CanEngage(rules, near * near, far * far, true));
            float outside = rules.exchangeRange + rules.stopDistance;
            Assert.IsFalse(CompanionSteering.CanEngage(rules, outside * outside, 1f, true));
            Assert.IsFalse(CompanionSteering.CanEngage(rules, outside * outside, 1f, false));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 등_뒤_표적에게_한_프레임에_돌아서서_공격하지_않는다(int fps)
        {
            float step = Rules.turnSpeed / fps;
            var facing = Quaternion.identity;
            var target = Vector3.back + Vector3.up;
            Assert.IsFalse(CompanionSteering.CanFaceThisFrame(Vector3.forward, target, step));
            for (int frame = 0; frame < Mathf.CeilToInt(180f / step); frame++)
            {
                if (CompanionSteering.CanFaceThisFrame(facing * Vector3.forward, target, step)) break;
                facing = Quaternion.RotateTowards(facing, Quaternion.LookRotation(Vector3.back), step);
            }
            Assert.IsTrue(CompanionSteering.CanFaceThisFrame(facing * Vector3.forward, target, step));
            Assert.IsFalse(CompanionSteering.CanFaceThisFrame(Vector3.forward, Vector3.up, step));
        }

        [Test]
        public void 회피와_짧은_복귀는_적에게_등을_보이지_않는다()
        {
            var rules = Rules;
            var step = Vector3.back * rules.runSpeed / 30f;
            Assert.IsTrue(CompanionSteering.ShouldBackpedal(step, Vector3.forward * rules.reach, rules));
            Assert.IsTrue(CompanionSteering.ShouldBackpedal(step, Vector3.forward * rules.dodgeDistance, rules));
            Assert.IsFalse(CompanionSteering.ShouldBackpedal(step, Vector3.back, rules));
            Assert.IsFalse(CompanionSteering.ShouldBackpedal(step, Vector3.right, rules));
            Assert.IsFalse(CompanionSteering.ShouldBackpedal(step, Vector3.forward * rules.radius, rules));
            Assert.IsFalse(CompanionSteering.ShouldBackpedal(step, Vector3.up, rules));
        }

        [Test]
        public void 자동_추격은_교대_범위에서_끊고_재진입_여유를_둔다()
        {
            var rules = Rules;
            float chase = CompanionSteering.PursuitRange(rules, true);
            Assert.That(chase, Is.LessThanOrEqualTo(rules.exchangeRange));
            Assert.That(chase, Is.LessThanOrEqualTo(rules.radius));
            Assert.That(CompanionSteering.PursuitRange(rules, false), Is.InRange(rules.reach, chase - rules.stopDistance));
            var limited = new PartyConfigSO.CompanionSettings { radius = 2, exchangeRange = 0 };
            Assert.AreEqual(2f, CompanionSteering.PursuitRange(limited, true));
        }

        [Test]
        public void 정지_중_합류해도_세_동료는_리더와_서로의_자리를_피한다()
        {
            var rules = Rules;
            var trail = new CompanionTrail();
            trail.Sample(Vector3.zero, Vector3.right, 0f, rules);
            for (int i = 0; i < 3; i++)
            {
                Vector3 offset = CompanionSteering.FormationOffset(rules, i, trail.Forward, Vector3.right);
                Assert.Less(offset.x, -rules.meleeSpacing);
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector3.Distance(offset,
                        CompanionSteering.FormationOffset(rules, j, trail.Forward, Vector3.right)), rules.meleeSpacing);
            }
        }

        [Test]
        public void 추격_경계에서_적을_놓치면_교대_거리_안쪽까지_복귀한다()
        {
            var rules = Rules;
            bool Return(float distance, bool returning, bool lost) =>
                CompanionSteering.NeedsCombatReturn(rules, distance * distance, returning, lost);
            Assert.IsFalse(Return(7f, false, false));
            Assert.IsTrue(Return(7f, false, true));
            Assert.IsTrue(Return(8.37f, false, false));
            Assert.IsTrue(Return(6f, true, true));
            Assert.IsFalse(Return(5.5f, true, true));
        }

        [Test]
        public void 준비_보폭은_정면에서_약간_벗어난_적만_사거리까지_따라간다()
        {
            var forward = Vector3.forward;
            Vector3 Step(float z) => CompanionSteering.WindupStep(forward, forward * z, 2f, 0.5f);
            Assert.AreEqual(Vector3.zero, Step(-2.2f));
            Assert.AreEqual(Vector3.zero, Step(1.9f));
            Assert.AreEqual(Vector3.zero, Step(2.6f));
            Assert.AreEqual(forward * 0.25f, Step(2.25f));
        }

        [Test]
        public void 촬영_카메라는_플레이_카메라가_몸에_들어가도_동료를_표시한다()
        {
            var root = new GameObject("동료 가시성 검사");
            try
            {
                var body = root.AddComponent<CapsuleCollider>();
                body.height = 1.8f;
                body.radius = Rules.bodyRadius;
                var part = root.AddComponent<MeshRenderer>();
                var hidden = new GameObject("숨김 유지");
                hidden.transform.SetParent(root.transform);
                var inactivePart = hidden.AddComponent<MeshRenderer>();
                inactivePart.forceRenderingOff = true;
                var visibility = root.AddComponent<CompanionCameraVisibility>();
                var near = new GameObject("플레이 카메라");
                near.transform.SetParent(root.transform);
                var play = near.AddComponent<Camera>();
                play.enabled = false;
                var far = new GameObject("촬영 카메라");
                far.transform.SetParent(root.transform);
                far.transform.position = Vector3.back * 10;
                var film = far.AddComponent<Camera>();
                film.enabled = false;
                const System.Reflection.BindingFlags flags =
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var type = typeof(CompanionCameraVisibility);
                type.GetMethod("Bind", flags).Invoke(visibility, new object[] { body });
                void RenderEvent(string name, Camera camera) =>
                    type.GetMethod(name, flags).Invoke(visibility,
                        new object[] { default(UnityEngine.Rendering.ScriptableRenderContext), camera });

                RenderEvent("BeginView", play);
                Assert.IsTrue(part.forceRenderingOff);
                RenderEvent("BeginView", film);
                Assert.IsFalse(part.forceRenderingOff);
                Assert.IsTrue(inactivePart.forceRenderingOff);
                RenderEvent("EndView", film);
                Assert.IsTrue(part.forceRenderingOff);
                RenderEvent("EndView", play);
                Assert.IsFalse(part.forceRenderingOff);
                RenderEvent("BeginView", play);
                // EditMode에서는 비활성화 콜백이 자동 호출되지 않을 수 있다.
                type.GetMethod("OnDisable", flags).Invoke(visibility, null);
                Assert.IsFalse(part.forceRenderingOff);
                Assert.IsTrue(inactivePart.forceRenderingOff);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(24)]
        [TestCase(60)]
        [TestCase(120)]
        public void 같은_속도에서도_걸을_여유에_따라_남은_보폭과_정지_시점이_달라진다(int fps)
        {
            var rules = Rules;
            float arrival = 0;
            for (int i = 0; i < 3; i++)
            {
                float speed = rules.runSpeed;
                float left = rules.CoastDistance(speed, i * 0.5f);
                int frames = 0;
                while (left > 0 && frames < fps * 3)
                {
                    float target = rules.CoastSpeed(left, rules.runSpeed);
                    Assert.LessOrEqual(target, speed + 0.001f);
                    speed = Mathf.MoveTowards(speed, target, rules.acceleration / fps);
                    left -= speed / fps;
                    frames++;
                }
                Assert.LessOrEqual(left, 0);
                float seconds = (float)frames / fps;
                if (i > 0) Assert.Greater(seconds - arrival, 0.15f);
                arrival = seconds;
            }
            Assert.AreEqual(0, rules.CoastDistance(0, 1));
        }

        [Test]
        public void 일행이_멈출_때_도착점은_한_번만_계산한다()
        {
            var rules = Rules;
            var trail = new CompanionTrail();
            var origin = Vector3.zero;
            trail.Sample(origin, Vector3.forward, 0.1f, rules);
            for (int i = 0; i < 2; i++)
            {
                origin += Vector3.forward * 2;
                trail.Sample(origin, Vector3.forward, 0.1f, rules);
                int events = 0;
                for (int tick = 0; tick < 90; tick++)
                {
                    trail.Sample(origin, Vector3.right, 1f / 30, rules);
                    if (trail.JustPaused) events++;
                }
                Assert.AreEqual(1, events);
            }
        }

        [Test]
        public void 제자리_회전과_짧은_발걸음은_새로운_경로가_아니다()
        {
            var trail = new CompanionTrail();
            var rules = Rules;
            var start = new Vector3(2317, 36, 966);
            trail.Sample(start, Vector3.forward, 0.1f, rules);
            int first = trail.Revision;
            trail.Sample(start, Vector3.left, 0.1f, rules);
            trail.Sample(start + Vector3.right * 0.3f, Vector3.right, 0.1f, rules);
            Assert.AreEqual(first, trail.Revision);
            Assert.AreEqual(Vector3.forward, trail.Forward);
            trail.Sample(start + Vector3.right * 3, Vector3.right, 0.1f, rules);
            Assert.AreEqual(first + 1, trail.Revision);
            Assert.AreEqual(Vector3.right, trail.Forward);
            trail.Sample(start + Vector3.right * 3, Vector3.back, 1, rules);
            Assert.AreEqual(1, trail.StillTime);
            Assert.AreEqual(Vector3.right, trail.Forward);
        }

        [Test]
        public void 합류는_자리_오차가_아니라_실제_이동과_개인별_거리로_결정한다()
        {
            var rules = Rules;
            float gap = (rules.departureRange.x + rules.departureRange.y) / 2;
            Assert.IsFalse(rules.ShouldDepart(gap, 0, rules.departureRange.x, 10));
            Assert.IsFalse(rules.ShouldDepart(gap, 0.5f, rules.departureRange.x, 10));
            Assert.IsTrue(rules.ShouldDepart(gap, 3, rules.departureRange.x, 10));
            Assert.IsFalse(rules.ShouldDepart(gap, 3, rules.departureRange.y, 10));
            Assert.IsTrue(rules.ShouldDepart(rules.exchangeRange, 0, rules.departureRange.y, 0));
        }

        [Test]
        public void 플레이어와_적_사이를_비우고_측면과_뒤는_공격할_수_있다()
        {
            var enemy = Vector3.forward * 3;
            float width = Rules.meleeSpacing;
            Assert.IsTrue(CompanionSteering.InApproach(Vector3.zero, enemy, Vector3.forward * 2, width));
            Assert.IsFalse(CompanionSteering.InApproach(Vector3.zero, enemy, enemy + Vector3.left * 1.4f, width));
            Assert.IsFalse(CompanionSteering.InApproach(Vector3.zero, enemy, enemy * 1.5f, width));
        }

        [Test]
        public void 직선에서_앞사람이_비운_자리를_지나가되_멈춰_있으면_양보한다()
        {
            // 마을 직선에서 리안이 정지할 때 바로 앞의 화린도 계속 걷고 있었다.
            var origin = new Vector3(2318.746f, 36, 966.338f);
            var other = new Vector3(2319.311f, 36, 967.528f);
            var step = new Vector3(-1.52f, 0, 3.22f);
            float spacing = Rules.meleeSpacing;
            Assert.IsTrue(CompanionSteering.CanSharePath(origin, step, other,
                new Vector3(-0.144f, 0, 2.314f), spacing));
            Assert.IsFalse(CompanionSteering.CanSharePath(origin, step, other, Vector3.zero, spacing));
        }

        [TestCase(24)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 돌아오는_플레이어의_진로에서만_미리_비킨다(int fps)
        {
            var rules = Rules;
            var trail = new CompanionTrail();
            var player = new Vector3(2317.452f, 36, 981.286f);
            var actor = new Vector3(2319.375f, 36, 978.589f);
            var heading = (actor - player).normalized;
            var side = Vector3.Cross(Vector3.up, heading);
            var start = actor;
            float dt = 1f / fps;
            trail.Sample(player, Vector3.forward, dt, rules);
            Assert.IsFalse(trail.WillPassThrough(player - actor, rules, out _));
            float walk = 0;
            bool yielding = false;
            for (int i = 0; i < fps; i++)
            {
                player += heading * (rules.runSpeed * dt);
                trail.Sample(player, Vector3.forward, dt, rules);
                Assert.IsFalse(trail.WillPassThrough(player - start + side * rules.meleeSpacing,
                    rules, out _));
                if (!yielding && trail.WillPassThrough(player - actor, rules, out var path))
                {
                    Assert.Greater(Vector3.Dot(heading, path), 0.999f);
                    yielding = true;
                }
                if (yielding)
                {
                    walk = Mathf.MoveTowards(walk, rules.walkSpeed, rules.acceleration * dt);
                    actor += side * (walk * dt);
                }
                Assert.Greater((player - actor).magnitude, rules.bodyRadius * 2);
            }
            Assert.IsTrue(yielding);
            trail.Sample(player, heading, dt, rules);
            Assert.IsFalse(trail.WillPassThrough(-heading, rules, out _));
        }

        [Test]
        public void 뒷사람이_출발점_바로_뒤에서_멈춰도_앞사람이_제동하지_않는다()
        {
            var front = new Vector3(2319.326f, 36, 967.277f);
            var behind = new Vector3(2318.746f, 36, 966.338f);
            Assert.IsTrue(CompanionSteering.CanSharePath(front, new Vector3(-0.16f, 0, 2.56f),
                behind, new Vector3(0.1f, 0, 0.7f), Rules.meleeSpacing));
        }

        [Test]
        public void 도중에_교차하거나_앞사람이_먼저_도착하는_자리로는_가지_않는다()
        {
            float spacing = Rules.meleeSpacing;
            Assert.IsFalse(CompanionSteering.CanSharePath(Vector3.zero, Vector3.forward * 4,
                new Vector3(-2, 0, 2), Vector3.right * 4, spacing));
            Assert.IsFalse(CompanionSteering.CanSharePath(Vector3.zero, Vector3.forward * 4,
                new Vector3(3, 0, 1), Vector3.left * 3, spacing));
        }

        [Test]
        public void 동료가_이미_선_자리라면_마지막_보폭을_옆으로_틀지_않고_마친다()
        {
            var origin = new Vector3(2307.943f, 36, 980.331f);
            var other = new Vector3(2307.530f, 36, 981.369f);
            Vector3 step = (other - origin).normalized * 0.12f;
            Assert.IsFalse(CompanionSteering.CanFinishStride(origin, step, other, Rules.meleeSpacing));
            Assert.IsTrue(CompanionSteering.CanFinishStride(origin, -step, other, Rules.meleeSpacing));
        }

        [TestCase(24)]
        [TestCase(60)]
        [TestCase(120)]
        public void 공격_도중_플레이어가_파고든_경우_옆으로_비키고_멈춘다(int fps)
        {
            var rules = Rules;
            Vector3 actor = new Vector3(2316.557f, 36, 974.346f);
            Vector3 player = new Vector3(2316.23f, 36, 974.461f);
            float clearance = rules.shoulderRoom;
            for (int i = 0; i < fps; ++i)
            {
                var shift = CompanionSteering.GiveWay(actor, player, Vector3.forward, clearance);
                actor += Vector3.ClampMagnitude(shift, rules.walkSpeed / fps);
            }
            Assert.That(Vector3.Distance(actor, player), Is.EqualTo(clearance).Within(0.001f));
            Assert.Less(CompanionSteering.GiveWay(actor, player, Vector3.forward, clearance).magnitude, 0.001f);
        }

        [TestCase(24)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 두_동료_사이에서_접근_방향을_뒤집거나_처리_순서에_따라_경로를_바꾸지_않는다(int fps)
        {
            var rules = Rules;
            var origin = Vector3.zero;
            var step = Vector3.forward * (rules.runSpeed / fps);
            int side = 0;
            for (int i = 0; i < fps; i++)
            {
                var left = new Vector3(-rules.shoulderRoom, 0, 0.3f);
                var right = new Vector3(rules.shoulderRoom, 0, 0.3f);
                var passage = new CompanionPassage(step);
                var reverse = new CompanionPassage(step);
                passage.Include(origin, left, rules.shoulderRoom);
                passage.Include(origin, right, rules.shoulderRoom);
                reverse.Include(origin, right, rules.shoulderRoom);
                reverse.Include(origin, left, rules.shoulderRoom);
                int otherSide = side;
                var next = passage.Resolve(ref side);
                Assert.AreEqual(reverse.Resolve(ref otherSide), next);
                Assert.GreaterOrEqual(Vector3.Dot(next, step), 0f);
                origin += next;
            }
            Assert.Greater(origin.z, rules.reach);
        }

        [Test]
        public void 회피가_끝나면_남은_후퇴만_취소하고_다음_접근_명령을_보존한다()
        {
            float until = 1f;
            var order = Vector3.back * Rules.dodgeDistance;
            var position = Vector3.back;
            CompanionFootwork.FinishDodge(0.99f, position, ref until, ref order);
            Assert.AreEqual(Vector3.back * Rules.dodgeDistance, order);
            CompanionFootwork.FinishDodge(1f, position, ref until, ref order);
            Assert.AreEqual(position, order);
            Assert.AreEqual(0f, until);
            order = Vector3.forward;
            CompanionFootwork.FinishDodge(1.03f, position, ref until, ref order);
            Assert.AreEqual(Vector3.forward, order);
        }

        [Test]
        public void 전방과_양옆이_막히면_뒤로_밀리지_않고_통로가_열리면_바로_출발한다()
        {
            var rules = Rules;
            var step = Vector3.forward * (rules.runSpeed / 30);
            int side = 0;
            var passage = new CompanionPassage(step);
            passage.Include(Vector3.zero, Vector3.forward * rules.shoulderRoom, rules.shoulderRoom);
            Assert.IsTrue(passage.Resolve(ref side).x > 0);
            passage.Include(Vector3.zero, Vector3.right * rules.shoulderRoom, rules.shoulderRoom);
            Assert.AreEqual(Vector3.zero, passage.Resolve(ref side));
            passage.Include(Vector3.zero, Vector3.left * rules.shoulderRoom, rules.shoulderRoom);
            side = 0;
            Assert.AreEqual(Vector3.zero, passage.Resolve(ref side));
            var open = new CompanionPassage(step);
            Assert.AreEqual(step, open.Resolve(ref side));
        }

        [TestCase(24)]
        [TestCase(60)]
        [TestCase(120)]
        public void 전투_접근은_아군을_통과하지_않고_뒤로_빠질_수_있다(int fps)
        {
            var rules = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(
                "Assets/10.Datas/Party/PartyConfig.asset").companions;
            var point = Vector3.back * 3;
            var goal = Vector3.forward * 3;
            int side = 0;
            for (int i = 0; i < fps * 2; i++)
            {
                var step = Vector3.ClampMagnitude(goal - point, rules.runSpeed / fps);
                var passage = new CompanionPassage(step);
                passage.Include(point, Vector3.zero, rules.meleeSpacing);
                point += passage.Resolve(ref side);
                Assert.GreaterOrEqual(point.magnitude, rules.meleeSpacing - 0.001f);
            }
            Assert.Less((point - goal).magnitude, rules.stopDistance);
            var retreat = new CompanionPassage(Vector3.back);
            retreat.Include(Vector3.zero, Vector3.forward * 0.1f, rules.meleeSpacing);
            Assert.AreEqual(Vector3.back, retreat.Resolve(ref side));
        }

        [TestCase(24, 0)]
        [TestCase(30, 1)]
        [TestCase(60, 2)]
        [TestCase(120, 3)]
        public void 울타리를_돌아_정지한_뒤_재출발하지_않는다(int fps, int rank)
        {
            var rules = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(
                "Assets/10.Datas/Party/PartyConfig.asset").companions;
            var root = new GameObject("동행 물리 검사");
            try
            {
                var center = new Vector3(2300, 8000, 987);
                var floor = root.AddComponent<BoxCollider>();
                floor.center = center - Vector3.up;
                floor.size = new Vector3(20, 2, 20);
                var wall = root.AddComponent<BoxCollider>();
                wall.center = center + Vector3.up;
                wall.size = new Vector3(4, 2, 0.25f);
                Physics.SyncTransforms();
                var steering = new CompanionSteering();
                Vector3 point = center - Vector3.forward * 3;
                Vector3 goal = center + Vector3.forward * 3;
                bool slid = false;
                for (int i = 0; i < fps * 4; i++)
                {
                    var direction = goal - point;
                    float remaining = direction.magnitude - rules.stopDistance;
                    float step = Mathf.Min(remaining, rules.ApproachSpeed(direction.magnitude) / fps);
                    Assert.IsTrue(steering.TryStep(point, direction, step, rank, true, rules, out var next));
                    Assert.GreaterOrEqual(Vector3.Distance(wall.ClosestPoint(next + Vector3.up),
                        next + Vector3.up), rules.bodyRadius - 0.002f);
                    slid |= steering.Sliding;
                    point = next;
                    if (!steering.Sliding && step >= remaining) break;
                }
                Assert.IsTrue(slid);
                Assert.That(Vector3.Distance(goal, point), Is.EqualTo(rules.stopDistance).Within(0.002f));
                Assert.IsFalse(rules.ShouldDepart(Vector3.Distance(goal + Vector3.forward, point), 1, rules.departureRange.x, 2));
                Assert.IsFalse(steering.TryStep(center + Vector3.right * 10, Vector3.right,
                    0.2f, rank, true, rules, out _));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
