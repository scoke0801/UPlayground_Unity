using UnityEngine;
using UPlayGround.Components.LivingWorld;
using UPlayGround.Gameplay.World.LivingWorld;

namespace UPlayGround.Gameplay.Interaction.LivingWorld
{
    /// <summary>D의 환경 생산자를 C 일과 입력에 연결한다. Actor 모듈에는 D 구현을 노출하지 않는다.</summary>
    public sealed class NpcRoutineEnvironmentBinding : MonoBehaviour
    {
        [SerializeField] private EnvironmentController _environment;
        [Tooltip("상주 날씨를 공유할 때 소비 지역의 기존 mapId를 보존한다.")]
        [SerializeField] private string _consumerMapId;
        [SerializeField] private NpcRoutine[] _routines = System.Array.Empty<NpcRoutine>();
        [Min(0f), SerializeField] private float _rainEnter = 0.15f;
        [Min(0f), SerializeField] private float _rainExit = 0.05f;
        [Range(0f, 1f), SerializeField] private float _windEnter = 0.65f;
        [Range(0f, 1f), SerializeField] private float _windExit = 0.5f;
        private EnvironmentController _boundEnvironment;
        private object _sourceToken;

        private void OnEnable() => BindEnvironment(_environment);

        public void BindResidents(EnvironmentController environment, NpcRoutine[] residents)
        {
            UnbindEnvironment();
            _routines = residents;
            BindEnvironment(environment);
        }

        /// <summary>씬 생산자 교체 시 기존 구독과 소비 토큰을 해제하고 현재 상태부터 읽는다.</summary>
        public void BindEnvironment(EnvironmentController environment)
        {
            UnbindEnvironment();
            _environment = environment;
            if (!isActiveAndEnabled || environment == null) return;
            _boundEnvironment = environment;
            _sourceToken = new object();
            for (int i = 0; i < _routines.Length; i++) _routines[i]?.BindEnvironment(_sourceToken);
            environment.OnStateChanged += OnStateChanged;
            OnStateChanged(environment);
        }

        private void OnStateChanged(EnvironmentController environment)
        {
            if (environment != _boundEnvironment) return;
            string mapId = string.IsNullOrEmpty(_consumerMapId) ? environment.MapId : _consumerMapId;
            float wind = environment.Current.Wind.sqrMagnitude;
            for (int i = 0; i < _routines.Length; i++)
            {
                var routine = _routines[i];
                if (routine == null) continue;
                // 카메라가 다른 강수 권역으로 건너가도 작업자 위치의 비를 적용한다.
                float rainThreshold = routine.NeedsShelter ? _rainExit : _rainEnter;
                float windThreshold = routine.NeedsShelter ? _windExit : _windEnter;
                bool shelter = wind > windThreshold * windThreshold
                    || environment.GetRainAt(routine.ActorPosition) > rainThreshold;
                routine.ApplyEnvironment(_sourceToken, mapId, environment.Revision, environment.IsReady, shelter);
            }
        }

        private void UnbindEnvironment()
        {
            if (_boundEnvironment != null) _boundEnvironment.OnStateChanged -= OnStateChanged;
            for (int i = 0; i < _routines.Length; i++) _routines[i]?.ReleaseEnvironment(_sourceToken);
            _sourceToken = null;
            _boundEnvironment = null;
        }

        private void OnDisable() => UnbindEnvironment();
    }
}
