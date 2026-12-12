using UnityEngine;
using UPlayGround.State;

namespace UPlayGround.MovementController
{
    public partial class EnemyMovementController
    {
        private static readonly string[] CharacterBodyLayerNames = { "Player", "Enemy", "Npc", "Pet" };
        private static int s_characterBodyLayers = -1;

        /// <summary>
        /// 직선 돌진의 이동 구간에는 캐릭터 몸통에 막히지 않는다. 예고한 경로를 끝까지 지나가며
        /// 대상과의 접촉은 Collision 판정이 처리한다. 지형·벽 충돌은 그대로 유지한다.
        /// </summary>
        public override bool IsColliderValidForCollisions(Collider coll)
        {
            if (!base.IsColliderValidForCollisions(coll)) return false;
            if (CurrentState is not EnemyAttackState) return true;
            if (Actor is not MonsterActor { Combat: { IsLinearRushMoving: true } }) return true;
            return (ResolveCharacterBodyLayers() & (1 << coll.gameObject.layer)) == 0;
        }

        private static int ResolveCharacterBodyLayers()
        {
            if (s_characterBodyLayers < 0)
                s_characterBodyLayers = LayerMask.GetMask(CharacterBodyLayerNames);
            return s_characterBodyLayers;
        }
    }
}
