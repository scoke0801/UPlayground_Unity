using UnityEngine;

namespace UPlayGround
{
    /// <summary>낙하 예약과 같은 위치와 시간을 쓰는 화살, 잔광, 착지 파문이다.</summary>
    public sealed class ArrowShowerView : MonoBehaviour
    {
        public ParticleSystem shaft;
        public ParticleSystem glow;
        public ParticleSystem splash;

        internal void Launch(Vector3 point, float remaining, float speed, Color tint)
        {
            if (remaining <= 0) return;
            var velocity = Vector3.down * speed;
            var shot = new ParticleSystem.EmitParams
            {
                position = point - velocity * remaining, velocity = velocity, startLifetime = remaining,
                startColor = tint
            };
            if (shaft) shaft.Emit(shot, 1);
            if (glow) glow.Emit(shot, 1);
        }

        internal void Touch(Vector3 point)
        {
            if (splash) splash.Emit(new ParticleSystem.EmitParams { position = point }, 1);
        }
    }
}
