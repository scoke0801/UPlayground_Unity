using UnityEngine;
using UPlayGround.Components;

namespace UPlayGround.Combat
{
    /// <summary>
    /// 적의 시야를 바닥에 부채꼴로 비춘다. 지형에 맞추는 메시는 예고 장판의 것을 쓰고,
    /// 적이 돌거나 조금 움직이는 것은 셰이더 값으로 따라가 지형 검사를 되풀이하지 않는다.
    /// </summary>
    [RequireComponent(typeof(CircularTelegraphSurface))]
    public sealed class EnemySightView : MonoBehaviour
    {
        // 메시를 시야보다 이만큼 넓게 깔아 두고 그 안에서는 다시 맞추지 않는다.
        private const float Slack = 0.8f;
        private const float RefitInterval = 0.2f;

        private static readonly int RangeId = Shader.PropertyToID("_Range");
        private static readonly int ExtentId = Shader.PropertyToID("_Extent");
        private static readonly int HalfAngleId = Shader.PropertyToID("_HalfAngle");
        private static readonly int FacingId = Shader.PropertyToID("_Facing");
        private static readonly int CenterId = Shader.PropertyToID("_Center");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private CircularTelegraphSurface _surface;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;
        private float _range;
        private float _nextRefit;

        /// <summary>풀에서 쓸 빈 표시를 만든다.</summary>
        public static EnemySightView Create(Transform parent)
        {
            var view = new GameObject("EnemySight", typeof(MeshFilter), typeof(MeshRenderer),
                typeof(CircularTelegraphSurface), typeof(EnemySightView)).GetComponent<EnemySightView>();
            view.transform.SetParent(parent, false);
            view._surface = view.GetComponent<CircularTelegraphSurface>();
            view._renderer = view.GetComponent<MeshRenderer>();
            view._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view._renderer.receiveShadows = false;
            view._properties = new MaterialPropertyBlock();
            view.gameObject.SetActive(false);
            return view;
        }

        /// <summary>적 하나의 시야를 비추기 시작한다.</summary>
        public void Show(EnemyDetection detection, Material material)
        {
            _renderer.sharedMaterial = material;
            _range = Mathf.Min(EnemyDetection.NoticeProfile.crouchingSight, detection.DetectionRadius);
            _properties.SetFloat(RangeId, _range);
            _properties.SetFloat(ExtentId, _range + Slack);
            _properties.SetFloat(HalfAngleId, detection.FieldOfView * 0.5f * Mathf.Deg2Rad);
            gameObject.SetActive(true);
            Refit(detection.transform.position);
        }

        /// <summary>적의 위치와 방향, 낌새를 표시에 반영한다.</summary>
        public void Follow(EnemyDetection detection, float fill, float opacity)
        {
            Vector3 offset = detection.transform.position - transform.position;
            float limit = Slack * 0.6f;
            if ((new Vector2(offset.x, offset.z).sqrMagnitude > limit * limit || Mathf.Abs(offset.y) > 0.5f)
                && Time.time >= _nextRefit)
            {
                Refit(detection.transform.position);
                offset = Vector3.zero;
            }
            _properties.SetVector(CenterId, new Vector4(offset.x, offset.z));
            _properties.SetFloat(FacingId, detection.transform.eulerAngles.y * Mathf.Deg2Rad);
            _properties.SetFloat(FillId, fill);
            _properties.SetFloat(OpacityId, opacity);
            _renderer.SetPropertyBlock(_properties);
        }

        /// <summary>표시를 끈다.</summary>
        public void Hide() => gameObject.SetActive(false);

        private void Refit(Vector3 position)
        {
            _nextRefit = Time.time + RefitInterval;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            transform.localScale = Vector3.one * (_range + Slack);
            _surface.FitToGround();
        }
    }
}
