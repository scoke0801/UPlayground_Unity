using UnityEngine;
using UPlayGround.CameraSystem;
using UPlayGround.Manager;
using UPlayGround.Components.LivingWorld;
using UPlayGround.Gameplay.Interaction.LivingWorld;

namespace UPlayGround.Gameplay.World.LivingWorld
{
    /// <summary>현재 카메라와 전투 상태를 씬 환경의 관측점·집중 감쇠에 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class EnvironmentSceneBinding : MonoBehaviour
    {
        [SerializeField] private EnvironmentController _environment;
        [SerializeField] private SceneEnvironmentRendering _skyRendering;
        [Min(0.1f), SerializeField] private float _alarmInterval = 0.75f;
        [Min(0f), SerializeField] private float _combatRadius = 18f;
        private NpcRoutine[] _residents = System.Array.Empty<NpcRoutine>();
        private float _nextAlarm;
        private bool _alerted;

        private void Start()
        {
            if (_environment == null) return;
            // 이미 별도 날씨 생산자에 연결된 배치는 그대로 둔다.
            var residents = new System.Collections.Generic.List<NpcRoutine>();
            var unbound = new System.Collections.Generic.List<NpcRoutine>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var routine in root.GetComponentsInChildren<NpcRoutine>(true))
                {
                    if (routine.MapId != _environment.MapId) continue;
                    residents.Add(routine);
                    if (!routine.HasEnvironment && routine.HasShelter) unbound.Add(routine);
                }
            _residents = residents.ToArray();
            if (unbound.Count > 0)
                gameObject.AddComponent<NpcRoutineEnvironmentBinding>().BindResidents(_environment, unbound.ToArray());
        }

        private void UpdateAlarm(PlayerActor player, bool inCombat)
        {
            if (!inCombat && !_alerted || Time.time < _nextAlarm) return;
            _nextAlarm = Time.time + _alarmInterval;
            _alerted = inCombat;
            Vector3 origin = inCombat ? player.transform.position : Vector3.zero;
            foreach (var routine in _residents)
                if (routine != null)
                    routine.SetLocalAlarm(inCombat && routine.HasShelter &&
                        (routine.ActorPosition - origin).sqrMagnitude <= _combatRadius * _combatRadius);
        }

        private void LateUpdate()
        {
            if (_environment == null) return;
            if (!Services.TryGet<ICameraViewService>(out var view))
            {
                UpdateAlarm(null, false);
                _environment.BindObserver(null);
                _environment.BindRegionObserver(null);
                _skyRendering?.BindSkyObserver(null);
                _environment.SetFocus(false);
                return;
            }

            var camera = view.GetMainCamera();
            _environment.BindObserver(camera != null ? camera.transform : null);
            _skyRendering?.BindSkyObserver(camera != null ? camera.transform : null);
            Services.TryGet<IActorQueryService>(out var actors);
            _environment.BindRegionObserver(actors?.PlayerTransform);
            var player = actors?.Player as PlayerActor;
            bool inCombat = player != null && player.GetCombat() != null && player.GetCombat().IsInCombat;
            UpdateAlarm(player, inCombat);
            _environment.SetFocus(inCombat || view.CurrentCameraMode != CameraModeType.InGame);
        }

        private void OnDisable()
        {
            foreach (var routine in _residents)
                if (routine != null) routine.SetLocalAlarm(false);
            _alerted = false;
            if (_environment == null) return;
            _environment.BindObserver(null);
            _environment.BindRegionObserver(null);
            _skyRendering?.BindSkyObserver(null);
            _environment.SetFocus(false);
        }
    }
}
