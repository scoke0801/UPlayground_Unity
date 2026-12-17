using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Manager;

namespace UPlayGround.FlowGraph
{
    /// <summary>
    /// 스토리 액터를 호송 대상으로 삼아 지정 지점의 수평 반경에 도착할 때까지 기다린다.
    /// 대상은 <see cref="IEscortFollower"/>를 구현해야 한다. 흐름이 취소되거나 끝나면 호송을 끝낸다.
    /// </summary>
    [Serializable]
    [FlowNodeMenu("스토리/Wait Escort Arrive", Summary = "호송 대상이 목적지에 도착할 때까지 기다립니다.", Keywords = new[] { "escort", "호송", "동행" })]
    public sealed class WaitEscortArriveNode : FlowNode
    {
        public override bool CanSuspendForRegionExit => true;

        public string actorId;
        public Vector3 destination;
        [Min(0.5f)] public float radius = 3f;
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
            IEscortFollower follower = null;
            try
            {
                while (!token.Context.Cancelled)
                {
                    IWorldActor actor = Svc.ActorQuery?.FindActor(actorId);
                    Transform leader = Svc.ActorQuery?.PlayerTransform;
                    if (actor?.Transform != null && leader != null)
                    {
                        follower ??= actor.Transform.GetComponentInChildren<IEscortFollower>();
                        if (follower != null && !follower.IsEscorting)
                            follower.BeginEscort(leader);

                        if (follower != null && WaitPlayerNearPointNode.IsWithin(actor.Transform.position, destination, radius))
                        {
                            token.Emit(FlowPort.Out);
                            yield break;
                        }
                    }

                    yield return wait;
                }
            }
            finally
            {
                follower?.EndEscort();
            }
        }
    }
}
