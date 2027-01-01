using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.UI;

namespace UPlayGround.UI.Tests
{
    /// <summary>실제 HUD에서 마커를 재사용할 때 등급별 그림과 표시 상태가 함께 바뀌는지 확인한다.</summary>
    public sealed class OffscreenThreatMarkerTests
    {
        private const string Prefab = "Assets/03.Prefabs/UI/HUD/OffScreenIndicator/UI_HUD_OffscreenThreatIndicator.prefab";
        private OffscreenThreatConfigSO _config;
        private UIOffscreenThreatMarker _marker;
        private Image _arrow;

        [SetUp]
        public void SetUp()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            var data = new SerializedObject(hud.GetComponent<UI_HUD_OffscreenThreatIndicator>());
            _config = (OffscreenThreatConfigSO)data.FindProperty("_config").objectReferenceValue;
            var template = (UIOffscreenThreatMarker)data.FindProperty("_markerPrefab").objectReferenceValue;
            _marker = Object.Instantiate(template);
            _arrow = (Image)new SerializedObject(_marker).FindProperty("_arrow").objectReferenceValue;
        }

        [TearDown]
        public void TearDown()
        {
            if (_marker != null)
                Object.DestroyImmediate(_marker.gameObject);
        }

        [Test]
        public void 공격_등급이_바뀌면_원색을_유지하고_인식으로_돌아오면_투명도와_크기를_복원한다()
        {
            CheckMarker(OffscreenThreatLevel.Detected, "Threat_Detected", _config.detectedColor);
            CheckMarker(OffscreenThreatLevel.Attack, "Threat_Light", Color.white);
            CheckMarker(OffscreenThreatLevel.StrongAttack, "Threat_Heavy", Color.white);
            CheckMarker(OffscreenThreatLevel.Detected, "Threat_Detected", _config.detectedColor);
            Assert.That(_marker.Rect.localScale.x, Is.EqualTo(_config.detectedScale));
        }

        [Test]
        public void 숨겼던_마커가_강공격으로_다시_나오면_첫_프레임부터_새_크기와_방향을_쓴다()
        {
            CheckMarker(OffscreenThreatLevel.Attack, "Threat_Light", Color.white);
            _marker.SetActiveMarker(false);
            _marker.Apply(Vector2.up, 90f, OffscreenThreatLevel.StrongAttack, _config);
            _marker.SetActiveMarker(true);
            Assert.That(_arrow.overrideSprite, Is.SameAs(_config.strongAttackSprite));
            Assert.That(_marker.Rect.localScale.x, Is.EqualTo(_config.strongAttackScale));
            Assert.That(_marker.Rect.anchoredPosition, Is.EqualTo(Vector2.up));
            Assert.That(_arrow.rectTransform.localEulerAngles.z, Is.EqualTo(90f).Within(0.01f));
        }

        private void CheckMarker(OffscreenThreatLevel level, string spriteName, Color color)
        {
            _marker.Apply(Vector2.right, 0f, level, _config);
            _marker.SetActiveMarker(true);
            Assert.That(_arrow.overrideSprite, Is.Not.Null);
            Assert.That(_arrow.overrideSprite.name, Is.EqualTo(spriteName));
            Assert.That(_arrow.color, Is.EqualTo(color));
        }
    }
}
