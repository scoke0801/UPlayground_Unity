using UnityEngine;
using Settings = UPlayGround.Data.Party.PartyConfigSO.CompanionSettings;

namespace UPlayGround
{
    /// <summary>동료 모델의 휴머노이드 머리만 천천히 돌리고 몸통과 무기 IK는 유지한다.</summary>
    public sealed class CompanionGaze : MonoBehaviour
    {
        private Animator _animator;
        private Transform _head;
        private Settings _rules;
        private Vector3 _direction;
        private float _weight;
        private float _until;
        private Transform _subject;
        private Vector3 _offset;

        internal void Bind(Animator animator, Settings rules)
        {
            _animator = animator;
            _rules = rules;
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        internal void Notice(Transform subject, Vector3 offset, float duration)
        {
            _subject = subject;
            _offset = offset;
            _until = Time.time + duration;
        }

        internal void Release() => _subject = null;

        private void OnDisable()
        {
            Release();
            _weight = 0;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || _head == null) return;
            bool watching = _subject != null && _subject.gameObject.activeInHierarchy && Time.time < _until;
            if (!watching && _weight <= 0) return;
            Vector3 forward = transform.forward;
            if (_weight <= 0) _direction = forward;
            Vector3 toward = watching ? (_subject.position + _offset - _head.position).normalized : forward;
            if (Vector3.Dot(forward, toward) < 0) watching = false;
            float limit = _rules.gazeAngle * Mathf.Deg2Rad;
            Vector3 desired = Vector3.RotateTowards(forward, watching ? toward : forward, limit, 0);
            _direction = Vector3.RotateTowards(_direction, desired, _rules.gazeSpeed * Mathf.Deg2Rad * Time.deltaTime, 0);
            _weight = Mathf.MoveTowards(_weight, watching ? 1 : 0, Time.deltaTime / Mathf.Max(0.01f, _rules.followBlend));
            _animator.SetLookAtWeight(_weight, 0, 1, 0, 0);
            _animator.SetLookAtPosition(_head.position + Vector3.RotateTowards(forward, _direction, limit, 0));
        }
    }
}
