using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    /// <summary>그믐의 피격체. 아군 진영만 빌리고 출전 명단이나 동료 AI에는 등록하지 않는다.</summary>
    internal sealed class WeaponShadowActor : GameActor, IDamageable
    {
        protected override bool RequiresCombatVisuals => false;
        private bool _live;
        internal bool Torn { get; private set; }

        internal static WeaponShadowActor Leave(GameActor owner, WeaponTechniqueEvent data)
        {
            var root = new GameObject("그믐 그림자") { layer = owner.gameObject.layer };
            root.transform.SetPositionAndRotation(owner.transform.position, owner.transform.rotation);
            var shadow = root.AddComponent<WeaponShadowActor>();
            shadow._actorType = ActorType.Companion | ActorType.Combat;
            shadow._live = true;
            var body = root.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.height = data.shadowHeight;
            body.radius = data.shadowWidth;
            body.center = Vector3.up * (data.shadowHeight * 0.5f);
            Transform model = owner.Animator != null ? owner.Animator.transform : owner.transform;
            AfterimageEvent.PlaySingleAt(root, model, model.position, model.rotation,
                data.shadowColor.a, data.duration, data.shadowFade, data.shadowColor);
            return shadow;
        }

        public CombatResult ReceiveHit(in HitRequest request)
        {
            bool hit = CanTakeDamage() && request.Damage > 0 && request.Attacker is MonsterActor;
            if (hit) Torn = true;
            return CombatResult.Build(new HitContext(request, this),
                new DefenseResult(DefenseOutcome.None, hit), default, default, default);
        }

        internal void Dissolve()
        {
            _live = false;
            Destroy(gameObject);
        }

        public bool IsAlive() => _live && !Torn;
        public bool CanTakeDamage() => IsAlive();
        public Transform GetTransform() => transform;
        public void LockOn() { }
        public void UnLockOn() { }
        public float GetHealthPercent() => IsAlive() ? 1f : 0f;
        public float GetCurrentHealth() => GetHealthPercent();
        public void ApplyHealingEffect(float healAmount) { }
    }
}
