using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Manager;

namespace UPlayGround.FlowGraph
{
    /// <summary>살아 있는 플레이어가 지정한 월드 지점의 수평 반경에 들어올 때까지 기다린다.</summary>
    [Serializable]
    [FlowNodeMenu("월드/Wait Player Near Point", Summary = "씬 볼륨 없이 지정 지점 접근을 기다립니다.")]
    public sealed class WaitPlayerNearPointNode : FlowNode
    {
        public override bool CanSuspendForRegionExit => true;

        public Vector3 position;
        [Min(0.5f)] public float radius = 6f;
        [Min(0.1f)] public float pollSeconds = 0.25f;

        public override IEnumerable<FlowPortDef> Ports
        {
            get
            {
                yield return FlowPortDef.Input();
                yield return FlowPortDef.Output();
            }
        }

        public override IEnumerator Execute(FlowToken token)
        {
            var wait = new WaitForSeconds(Mathf.Max(0.1f, pollSeconds));
            while (!token.Context.Cancelled)
            {
                var player = Svc.ActorQuery?.Player;
                Transform body = Svc.ActorQuery?.PlayerTransform;
                if (player?.IsAlive == true && body != null && IsWithin(body.position, position, radius)
                    && Svc.Dialogue?.IsDialogueActive != true)
                {
                    token.Emit(FlowPort.Out);
                    yield break;
                }
                yield return wait;
            }
        }

        public static bool IsWithin(Vector3 actor, Vector3 center, float radius)
        {
            Vector3 offset = actor - center;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }
    }
}
