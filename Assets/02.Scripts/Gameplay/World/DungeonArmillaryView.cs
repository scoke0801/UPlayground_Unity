using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>고리의 각도와 별빛을 봉인의 진행률로 구동한다. 저장과 개방 판정은 봉인이 맡는다.</summary>
    public sealed class DungeonArmillaryView : MonoBehaviour
    {
        [SerializeField] private Transform _outer;
        [SerializeField] private Transform _middle;
        [SerializeField] private Transform _inner;
        [SerializeField] private Transform _core;
        [SerializeField] private Transform[] _tail;
        [SerializeField] private Light _glow;
        [SerializeField] private Transform _receiver;
        [SerializeField] private GameObject _litCrest;

        private Vector3 _start;
        private Vector3 _destination;
        private Vector3 _angles;

        public void Idle(float phase, DungeonMechanismFeedbackSO settings)
        {
            _angles = new Vector3(phase, -phase * 1.5f, phase * 2f);
            Rotate(_angles, settings.orbitTilt);
            float breath = Mathf.Sin(phase * 2 * Mathf.Deg2Rad);
            _core.localRotation = Quaternion.Euler(0, 0, phase);
            _core.localScale = Vector3.one * (1f + .09f * breath);
            _glow.enabled = true;
            _glow.intensity = settings.starIntensity * (.75f + .25f * breath);
        }

        private void Rotate(Vector3 angle, float tilt)
        {
            // 바깥 고리의 기울기를 유지하여 하단이 받침의 축을 관통하지 않게 한다.
            _outer.localRotation = Quaternion.Euler(tilt + 10f, angle.x, 0);
            _middle.localRotation = Quaternion.AngleAxis(angle.y, Vector3.right) * Quaternion.Euler(0, -38f, 0);
            _inner.localRotation = Quaternion.AngleAxis(angle.z, new Vector3(1, 1, 0)) * Quaternion.Euler(-tilt, 22f, 0);
        }

        public void BeginRelease()
        {
            _start = _core.position;
            _destination = _receiver.position;
            _angles = new Vector3(Mathf.Repeat(_angles.x, 360), -Mathf.Repeat(-_angles.y, 360), Mathf.Repeat(_angles.z, 360));
            _glow.enabled = true;
        }

        public void Drive(float charge, float lift, DungeonMechanismFeedbackSO settings)
        {
            float settle = Mathf.SmoothStep(0, 1, charge);
            Rotate(Vector3.Lerp(_angles, new Vector3(360, -360, 720), settle), settings.orbitTilt);
            _core.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(_angles.x, 720, settle));
            _core.localScale = Vector3.one * (1f + .5f * Mathf.Sin(charge * Mathf.PI));
            _glow.intensity = settings.starIntensity * (1f + settle * 2f) * (1f - lift);
            float flight = Mathf.InverseLerp(.25f, 1f, charge);
            for (int i = 0; i < _tail.Length; i++)
            {
                var spark = _tail[i];
                float u = flight - i * .045f;
                if (u <= 0 || flight >= 1)
                {
                    spark.gameObject.SetActive(false);
                    continue;
                }
                spark.gameObject.SetActive(true);
                spark.position = Vector3.Lerp(_start, _destination, u)
                    + Vector3.up * (4 * u * (1 - u) * settings.arcHeight);
                spark.rotation = Quaternion.LookRotation(_destination - _start) * Quaternion.Euler(0, 0, u * 540);
                spark.localScale = Vector3.one * (.85f - .1f * i);
            }
            if (_litCrest != null) _litCrest.SetActive(charge >= 1);
        }

        public void ResetPose(bool open, DungeonMechanismFeedbackSO settings)
        {
            _angles = open ? Vector3.zero : new Vector3(40, -60, 80);
            Rotate(_angles, settings.orbitTilt);
            _core.localScale = Vector3.one;
            _core.localRotation = Quaternion.identity;
            if (_litCrest != null) _litCrest.SetActive(open);
            StopEffects();
        }

        public void StopEffects()
        {
            if (_glow.enabled) _glow.enabled = false;
            foreach (var star in _tail)
                if (star.gameObject.activeSelf) star.gameObject.SetActive(false);
        }
    }
}
