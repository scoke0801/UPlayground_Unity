using System.Collections;
using UPlayGround.Manager;
using UnityEngine;
using UnityEngine.AI;

namespace UPlayGround.Gameplay.Encounter
{
    [DisallowMultipleComponent]
    public sealed class DungeonPortcullis : MonoBehaviour
    {
        [SerializeField] private string _chestOpenedFlag;
        [SerializeField] private string _mimicDefeatedFlag;
        [SerializeField] private Transform _bars;
        [SerializeField] private Collider _barrier;
        [SerializeField] private NavMeshObstacle _obstacle;
        [SerializeField] private Light _chestIndicator;
        [SerializeField] private Light _mimicIndicator;
        [SerializeField] private Vector3 _lift;
        [Min(0.1f), SerializeField] private float _liftSpeed;

        private IGlobalFlagService _flags;
        private Vector3 _closedPosition;
        private Coroutine _liftRoutine;

        private void Awake() => _closedPosition = _bars.localPosition;

        private void OnEnable()
        {
            if (_flags != null) Restore();
        }

        private IEnumerator Start()
        {
            while (!Services.TryGet(out _flags)) yield return null;
            _flags.OnFlagChanged += OnFlagChanged;
            _flags.OnFlagsReloaded += Restore;
            Restore();
        }

        private void OnDestroy()
        {
            if (_flags == null) return;
            _flags.OnFlagChanged -= OnFlagChanged;
            _flags.OnFlagsReloaded -= Restore;
        }

        private void OnFlagChanged(string key, bool value)
        {
            if (key == _chestOpenedFlag || key == _mimicDefeatedFlag)
                Refresh(value);
        }

        private void Restore() => Refresh(false);

        private void Refresh(bool animate)
        {
            bool chestOpened = _flags.GetFlag(_chestOpenedFlag);
            bool mimicDefeated = _flags.GetFlag(_mimicDefeatedFlag);
            _chestIndicator.enabled = chestOpened;
            _mimicIndicator.enabled = mimicDefeated;

            if (_liftRoutine != null)
            {
                StopCoroutine(_liftRoutine);
                _liftRoutine = null;
            }
            if (chestOpened && mimicDefeated && animate && isActiveAndEnabled)
                _liftRoutine = StartCoroutine(Lift());
            else
                ApplyPosition(chestOpened && mimicDefeated);
        }

        private IEnumerator Lift()
        {
            Vector3 target = _closedPosition + _lift;
            while (_bars.localPosition != target)
            {
                _bars.localPosition = Vector3.MoveTowards(_bars.localPosition, target, _liftSpeed * Time.deltaTime);
                yield return null;
            }
            ApplyPosition(true);
            _liftRoutine = null;
        }

        private void ApplyPosition(bool open)
        {
            _bars.localPosition = open ? _closedPosition + _lift : _closedPosition;
            _barrier.enabled = !open;
            _obstacle.enabled = !open;
        }
    }
}
