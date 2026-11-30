using UnityEngine;
using UnityEngine.AI;
using UPlayGround.Data.ReactiveEnvironment;
using UPlayGround.Data.Save;

namespace UPlayGround.Gameplay.World.ReactiveEnvironment
{
    /// <summary>사전 파손 형상과 안전한 방향성 낙하를 적용한다. Update와 임의 메시 절단을 사용하지 않는다.</summary>
    public sealed class ReactiveEnvironmentDestruction : MonoBehaviour
    {
        private enum FallContact { None, Terrain, Obstacle }

        [SerializeField] private Transform _fallPivot;
        [SerializeField] private GameObject _blockedFallback;
        [SerializeField] private Transform _retainedStump;
        [SerializeField] private Collider[] _shelterColliders;
        [SerializeField] private NavMeshObstacle[] _standingObstacles;
        [SerializeField] private NavMeshObstacle[] _remnantObstacles;
        private readonly Collider[] _overlaps = new Collider[32];
        private Quaternion _initialLocalRotation;
        private bool[] _shelterEnabled, _standingEnabled, _remnantEnabled;
        private bool _hasInitialized;
        private bool _isBroken;
        private EnvironmentDestructionSaveState _state;
        private EnvironmentDestructionRecipeSO _recipe;
        private Vector3 _impactDirection;
        private PhysicsScene _physicsScene;
        private int _playerLayerMask;
        public Vector3 RewardPosition => _fallPivot != null ? _fallPivot.position : transform.position;
        internal Transform RetainedStump => _retainedStump;

        /// <summary>정착한 잔해는 통행을 막지 않고 단말 포즈는 숨긴다.</summary>
        public void ApplyCompletion(bool settled, bool cleared)
        {
            if (settled)
                foreach (var obstacle in _remnantObstacles) if (obstacle != null) obstacle.enabled = false;
            if (!cleared) return;
            if (_fallPivot != null) _fallPivot.gameObject.SetActive(false);
            if (_blockedFallback != null) _blockedFallback.SetActive(false);
        }

        /// <summary>소유 표현의 원래 상태를 한 번만 보관한다.</summary>
        public void Initialize()
        {
            if (_hasInitialized) return;
            _hasInitialized = true;
            int playerLayer = LayerMask.NameToLayer("Player");
            _playerLayerMask = playerLayer >= 0 ? 1 << playerLayer : 0;
            _physicsScene = gameObject.scene.GetPhysicsScene();
            if (_fallPivot != null)
                _initialLocalRotation = _fallPivot.localRotation;
            _shelterColliders ??= System.Array.Empty<Collider>();
            _standingObstacles ??= System.Array.Empty<NavMeshObstacle>();
            _remnantObstacles ??= System.Array.Empty<NavMeshObstacle>();
            _shelterEnabled = new bool[_shelterColliders.Length];
            _standingEnabled = new bool[_standingObstacles.Length];
            _remnantEnabled = new bool[_remnantObstacles.Length];
            for (int i = 0; i < _shelterColliders.Length; i++) _shelterEnabled[i] = _shelterColliders[i] != null && _shelterColliders[i].enabled;
            for (int i = 0; i < _standingObstacles.Length; i++) _standingEnabled[i] = _standingObstacles[i] != null && _standingObstacles[i].enabled;
            for (int i = 0; i < _remnantObstacles.Length; i++) _remnantEnabled[i] = _remnantObstacles[i] != null && _remnantObstacles[i].enabled;
        }

        /// <summary>직접 타격의 수평 방향을 낙하 후보로 기록한다.</summary>
        public void SetImpactDirection(Vector3 direction) => _impactDirection = Vector3.ProjectOnPlane(direction, Vector3.up);

        /// <summary>형상·충돌·지붕·길찾기 결과는 같은 논리 전이에 맞춰 적용한다.</summary>
        public void Apply(EnvironmentDestructionRecipeSO recipe, EnvironmentDestructionSaveState state, bool broken)
        {
            Initialize();
            bool changed = _isBroken != broken || !ReferenceEquals(_state, state);
            _state = state; _recipe = recipe; _isBroken = broken;
            if (recipe == null) return;
            if (broken && !state.initialized)
            {
                state.initialized = true;
                state.direction = new SerializableVector3(ChooseFallDirection(recipe));
                state.usedFallback = recipe.mode == EnvironmentDestructionMode.DirectionalFall && state.direction.ToVector3().sqrMagnitude < 0.5f;
                state.isFalling = recipe.mode == EnvironmentDestructionMode.DirectionalFall && !state.usedFallback;
            }
            if (changed)
            {
                for (int i = 0; i < _shelterColliders.Length; i++)
                    if (_shelterColliders[i] != null) _shelterColliders[i].enabled = !broken && _shelterEnabled[i];
                for (int i = 0; i < _standingObstacles.Length; i++)
                    if (_standingObstacles[i] != null) _standingObstacles[i].enabled = !broken && _standingEnabled[i];
                for (int i = 0; i < _remnantObstacles.Length; i++)
                    if (_remnantObstacles[i] != null) _remnantObstacles[i].enabled = broken && _remnantEnabled[i];
            }
            ApplyPose();
        }

        /// <summary>물리 스텝에서 각도 substep과 충돌을 확인하며 중요 잔해를 안전하게 정착시킨다.</summary>
        public void FixedTick(float deltaTime)
        {
            if (!_isBroken || _state == null || !_state.isFalling || _recipe == null || _fallPivot == null) return;
            // 저장 progress는 각도 비율로 유지해 기존 낙하 중 저장의 포즈도 보존한다.
            float time = Mathf.Pow(_state.progress, 1 / _recipe.fallAcceleration);
            float startAngle = _state.progress;
            float endAngle = Mathf.Pow(Mathf.Min(1, time + deltaTime / _recipe.fallSeconds), _recipe.fallAcceleration);
            int samples = Mathf.Max(1, Mathf.CeilToInt((endAngle - startAngle) * _recipe.fallAngle / _recipe.sweepStepDegrees));
            for (int i = 1; i <= samples; i++)
            {
                float progress = Mathf.Lerp(startAngle, endAngle, (float)i / samples);
                var contact = GetFallContact(_state.direction.ToVector3(), progress);
                if (contact != FallContact.None)
                {
                    _state.isFalling = false;
                    // 지형과 장애물에 닿기 직전의 포즈에서 정착한다.
                    break;
                }
                _state.progress = progress;
            }
            if (_state.progress >= 1) _state.isFalling = false;
            ApplyPose();
        }

        /// <summary>방향성 레시피에 필요한 저작 결과와 소유 계층을 확인한다.</summary>
        public bool IsValid(EnvironmentDestructionRecipeSO recipe)
        {
            Initialize();
            if (recipe == null) return true;
            if (!recipe.IsValid) return false;
            if (recipe.mode == EnvironmentDestructionMode.DirectionalFall
                && (_fallPivot == null || _blockedFallback == null || !_fallPivot.IsChildOf(transform)
                    || _fallPivot == transform || !_blockedFallback.transform.IsChildOf(transform)
                    || _blockedFallback == gameObject)) return false;
            if (_retainedStump != null && (recipe.mode != EnvironmentDestructionMode.DirectionalFall
                || _retainedStump.parent != _fallPivot.parent || _retainedStump == _fallPivot
                || _retainedStump == _blockedFallback.transform)) return false;
            foreach (var collider in _shelterColliders)
                if (collider == null || !collider.transform.IsChildOf(transform)) return false;
            foreach (var obstacle in _standingObstacles)
                if (obstacle == null || !obstacle.transform.IsChildOf(transform)) return false;
            foreach (var obstacle in _remnantObstacles)
                if (obstacle == null || !obstacle.transform.IsChildOf(transform)) return false;
            return true;
        }

        private Vector3 ChooseFallDirection(EnvironmentDestructionRecipeSO recipe)
        {
            if (recipe.mode != EnvironmentDestructionMode.DirectionalFall) return Vector3.zero;
            Vector3 direction = _impactDirection.sqrMagnitude > 0.001f ? _impactDirection.normalized
                : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < 0.5f) direction = Vector3.forward;
            Vector3 partialDirection = Vector3.zero;
            int bestStep = 1;
            // 빈 경로를 우선하되 그루터기가 있는 나무는 장애물 앞의 안전한 각도까지도 낙하시킨다.
            int samples = Mathf.CeilToInt(recipe.fallAngle / recipe.sweepStepDegrees);
            for (int candidate = 0; candidate < 5; candidate++)
            {
                float yaw = ((candidate + 1) / 2) * (candidate % 2 == 0 ? -45 : 45);
                Vector3 option = Quaternion.AngleAxis(yaw, Vector3.up) * direction;
                int step = 0;
                for (; step <= samples; step++)
                {
                    var contact = GetFallContact(option, (float)step / samples);
                    if (contact == FallContact.None) continue;
                    if ((contact == FallContact.Terrain || _retainedStump != null) && step > bestStep)
                    {
                        partialDirection = option;
                        bestStep = step;
                    }
                    break;
                }
                if (step > samples) return option;
            }
            return partialDirection;
        }

        private FallContact GetFallContact(Vector3 direction, float progress)
        {
            if (_fallPivot == null || _recipe == null) return FallContact.None;
            Vector3 axis = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 scale = _fallPivot.lossyScale;
            float radius = _recipe.trunkRadius * (_recipe.useLocalDimensions ? Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) : 1);
            float length = _recipe.trunkLength * (_recipe.useLocalDimensions ? Mathf.Abs(scale.y) : 1);
            Vector3 standingUp = _recipe.useLocalDimensions
                ? _fallPivot.parent.TransformDirection(_initialLocalRotation * Vector3.up) : Vector3.up;
            Vector3 up = Quaternion.AngleAxis(_recipe.fallAngle * progress, axis) * standingUp;
            Vector3 pivot = _fallPivot.position;
            Vector3 start = pivot + (_recipe.useLocalDimensions ? up : Vector3.up) * (radius * 1.1f);
            // 줄기 밑동을 감싼 캡슐이 회전하며 지면 아래로 내려가는 것을 막는다.
            start.y = Mathf.Max(start.y, pivot.y + radius * 1.1f);
            Vector3 end = pivot + up * length;
            int count = _physicsScene.OverlapCapsule(start, end, radius, _overlaps,
                _recipe.fallBlockerLayers.value & ~_playerLayerMask, QueryTriggerInteraction.Ignore);
            if (count == _overlaps.Length) return FallContact.Obstacle;
            bool touchesTerrain = false;
            for (int i = 0; i < count; i++)
            {
                var hit = _overlaps[i];
                if (hit.transform.IsChildOf(transform)) continue;
                if (hit is not TerrainCollider) return FallContact.Obstacle;
                touchesTerrain = true;
            }
            return touchesTerrain ? FallContact.Terrain : FallContact.None;
        }

        private void ApplyPose()
        {
            if (_fallPivot == null) return;
            bool fallback = _isBroken && _state.usedFallback;
            _fallPivot.gameObject.SetActive(_isBroken && !fallback);
            if (_blockedFallback != null) _blockedFallback.SetActive(fallback);
            if (!_isBroken) { _fallPivot.localRotation = _initialLocalRotation; return; }
            Vector3 axis = Vector3.Cross(Vector3.up, _state.direction.ToVector3()).normalized;
            Vector3 localAxis = _fallPivot.parent.InverseTransformDirection(axis);
            _fallPivot.localRotation = Quaternion.AngleAxis(_recipe.fallAngle * _state.progress, localAxis) * _initialLocalRotation;
        }
    }
}
