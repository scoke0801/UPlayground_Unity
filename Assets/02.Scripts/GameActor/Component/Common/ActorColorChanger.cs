using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace UPlayGround.Components
{
    /// <summary>
    /// GameActor에 부착하여 메테리얼 색상을 변경하기 위한 컴포넌트
    /// </summary>
    public class ActorColorChanger : MonoBehaviour
    {
        // 각 파츠의 정보를 저장하기 위한 구조체
        private struct RendererInfo
        {
            public Renderer renderer;
            public int colorPropertyId; // 해당 렌더러가 사용하는 프로퍼티 ID (_Color 또는 _BaseColor)
            public MaterialPropertyBlock originalProperties;
        }

        private List<RendererInfo> rendererInfos = new List<RendererInfo>();
        private MaterialPropertyBlock propBlock;
        private bool _hasColorOverride;
        private bool _flashing;
        private bool _hasSustainedColor;
        private Color _sustainedColor;
        
        private static readonly int LilToonColorId = Shader.PropertyToID("_Color");
        private static readonly int UrpColorId = Shader.PropertyToID("_BaseColor");
    
        [Header("Settings")]
        [SerializeField] private Color hitColor = Color.red;
        [SerializeField] private float flashDuration = 0.15f;

        void Awake()
        {
            propBlock = new MaterialPropertyBlock();
            
            // 처음에 모든 파츠와 그 색상을 저장합니다.
            InitializeRendererData();
        }

        // 모든 자식의 렌더러를 찾아 원래 색상을 리스트에 저장합니다.
        public void InitializeRendererData()
        {
            if (propBlock == null)
                propBlock = new MaterialPropertyBlock();

            StopAllCoroutines();
            _flashing = false;
            _hasSustainedColor = false;
            RestoreTrackedRenderers();

            rendererInfos.Clear();
            Renderer[] renderers = GetComponentsInChildren<Renderer>();

            foreach (var r in renderers)
            {
                if (r.sharedMaterial == null) continue;
                if (r.CompareTag("Weapon")) continue;  // 추가

                string shaderName = r.sharedMaterial.shader.name;
                int targetId = -1;

                // 셰이더 이름에 "lilToon"이 포함되어 있는지 먼저 확인
                if (shaderName.Contains("lilToon"))
                {
                    // lilToon은 _Color가 메인 컬러 프로퍼티입니다.
                    targetId = LilToonColorId;
                    hitColor = new Color(0.8f, 0, 0);
                }
                // 그 외의 경우(URP Lit 등)는 _BaseColor를 우선적으로 사용
                else if (r.sharedMaterial.HasProperty(UrpColorId))
                {
                    targetId = UrpColorId;
                }
                // 만약 위 둘 다 해당되지 않지만 구형 셰이더 대응이 필요한 경우
                else if (r.sharedMaterial.HasProperty(LilToonColorId))
                {
                    targetId = LilToonColorId;
                }

                // 관리 대상 프로퍼티를 찾은 경우에만 리스트에 추가
                if (targetId != -1)
                {
                    var info = new RendererInfo
                    {
                        renderer = r,
                        colorPropertyId = targetId,
                        originalProperties = new MaterialPropertyBlock()
                    };

                    rendererInfos.Add(info);
                }
            }
        }

        /// <summary>
        /// 하위 렌더러 파츠가 변경되었을 때 호출 필요
        /// </summary>
        public void RefreshRenderers()
        {
            InitializeRendererData();
        }

        /// <summary>
        /// 피격 시 사용
        /// </summary>
        public void OnHit(float duration = 0.0f)
        {
            if (rendererInfos.Count == 0) return;

            if(duration > 0f)
                flashDuration = duration;
            
            StopAllCoroutines();
            CaptureOriginalProperties();
            StartCoroutine(FlashRoutine());
        }

        /// <summary>해제할 때까지 몸빛을 유지한다. 피격 섬광이 끝나면 다시 이 색으로 돌아온다.</summary>
        public void SetSustainedColor(Color color)
        {
            if (rendererInfos.Count == 0) return;
            _hasSustainedColor = true;
            _sustainedColor = color;
            if (_flashing) return;
            CaptureOriginalProperties();
            SetAllColors(color);
        }

        public void ClearSustainedColor()
        {
            if (!_hasSustainedColor) return;
            _hasSustainedColor = false;
            if (!_flashing) RestoreTrackedRenderers();
        }

        IEnumerator FlashRoutine()
        {
            _flashing = true;
            // 모든 파츠를 피격 색상으로 변경
            SetAllColors(hitColor);

            yield return new WaitForSeconds(flashDuration);

            _flashing = false;
            if (_hasSustainedColor)
            {
                SetAllColors(_sustainedColor);
                yield break;
            }

            // 각 파츠가 가지고 있던 원래 색상으로 복구
            RestoreTrackedRenderers();
        }

        private void SetAllColors(Color targetColor)
        {
            foreach (var info in rendererInfos)
            {
                if (info.renderer == null) continue;

                SetRendererColor(info, targetColor);
            }
        }

        private void CaptureOriginalProperties()
        {
            // 연속 피격은 최초의 원본을 유지해야 피격색을 원본으로 저장하지 않는다.
            if (_hasColorOverride)
                return;
            foreach (var info in rendererInfos)
            {
                if (info.renderer != null)
                    info.renderer.GetPropertyBlock(info.originalProperties);
            }
            _hasColorOverride = true;
        }

        private void RestoreTrackedRenderers()
        {
            if (!_hasColorOverride)
                return;
            foreach (var info in rendererInfos)
            {
                if (info.renderer == null) continue;
                // 기본색 MPB가 남으면 피격이 끝난 뒤에도 SRP Batcher 대상에서 제외된다.
                info.renderer.SetPropertyBlock(info.originalProperties.isEmpty ? null : info.originalProperties);
            }
            _hasColorOverride = false;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _flashing = false;
            _hasSustainedColor = false;
            RestoreTrackedRenderers();
        }

        private void SetRendererColor(RendererInfo info, Color color)
        {
            info.renderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(info.colorPropertyId, color);
            info.renderer.SetPropertyBlock(propBlock);
        }
    }
}
