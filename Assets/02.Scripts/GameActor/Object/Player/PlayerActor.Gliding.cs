using UnityEngine.InputSystem;

namespace UPlayGround
{
    public partial class PlayerActor
    {
        private bool CanInputGlidingRestrictedAction() => PlayerController?.IsTraversing != true;

        private CompanionActor _linkPartner;
        private MonsterActor _linkEnemy;
        private ulong _linkSequence;

        /// <summary>입력 시점에 다른 대상이나 교대 전 동료를 부르지 않도록 표시한 쌍을 보관한다.</summary>
        public void SetBreakLinkPrompt(MonsterActor enemy, CompanionActor partner)
        {
            _linkEnemy = enemy;
            _linkPartner = partner;
            _linkSequence = enemy && enemy.BreakGauge ? enemy.BreakGauge.ExposureSequence : 0;
        }

        private void OnInputPerformedBreakLink(InputAction.CallbackContext context)
        {
            if (_linkPartner && _linkEnemy && _linkPartner.TryCallLink(_linkEnemy, _linkSequence))
                SetBreakLinkPrompt(null, null);
        }

        private void OnInputPerformedSuperJump(InputAction.CallbackContext context)
        {
            // RB 단독 확정은 기존 조합 중재기를 통과한 뒤에만 온다. LT+RB와 키보드 B는 유지한다.
            if (context.control?.device is Gamepad && _linkPartner && _linkEnemy)
            {
                OnInputPerformedBreakLink(context);
                return;
            }
            PlayerMovementPlayerController?.TryStartSuperJump();
        }

        /// <summary>이동 벡터를 보존하고 활공 중 금지한 행동의 홀드·선입력을 버린다.</summary>
        public void ClearGlidingActionInputs()
        {
            var move = _currentMoveInput;
            ClearAllInputState();
            _currentMoveInput = move;
            PlayerMovementPlayerController?.ClearInputConditions();
            InputMgr?.InputBuffer?.Clear();
        }
    }
}
