using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Animation;

namespace UPlayGround.Editor.P09Builder
{
    internal sealed class PreviewSceneController : System.IDisposable
    {
        private const string ScenePreviewName = "__P09Builder_ScenePreview";

        private readonly PreviewRenderUtility _preview;
        private GameObject _instance;
        private const float OrbitDegreesPerPixel = 0.4f;
        private const float MaxPitch = 85f;
        private const float ZoomPerWheelStep = 0.05f;
        private const float MinCameraDistance = 0.22f;
        private const float MaxZoomScale = 4f;
        private static readonly int NavigationControlHint = "P09PreviewNavigation".GetHashCode();
        private static readonly Quaternion KeyLightRotation = Quaternion.Euler(35f, 35f, 0f);

        // 부품을 바꿔 외형을 다시 만들어도 보던 부위와 각도를 유지하도록 인물 기준의 상대값으로 보관한다.
        private bool _isFaceFocused;
        private float _yaw;
        private float _pitch;
        private float _zoomScale = 1f;
        private Vector3 _pan;
        private float _worldUnitsPerPixel;
        private float _baseDistance = 1f;
        private int _lastVisualSignature;
        private ParentConstraint _staff;
        private MotionSetAsset _staffMotion;
        private P09PosePreview _posePreview;
        private string _staffMotionName = "Idle";

        public float StaffNormalizedTime { get; set; }

        /// <summary>스태프 손맞춤을 확인할 기존 클립을 선택한다.</summary>
        public void SetStaffMotion(string name)
        {
            _staffMotionName = name;
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<MotionSetAsset>(P09StaffAttachment.MotionRoot + name + ".asset");
            _staffMotion = asset;
        }

        public float CameraFov { get; set; } = 30f;
        public Color BackgroundColor { get; set; } = new Color(0.18f, 0.18f, 0.18f, 1f);
        public string LastError { get; private set; }
        public bool HasInstance => _instance != null;

        public PreviewSceneController()
        {
            _preview = new PreviewRenderUtility();
            _preview.cameraFieldOfView = CameraFov;
            _preview.lights[0].intensity = 1.2f;
            _preview.lights[0].transform.rotation = KeyLightRotation;
            _preview.lights[1].intensity = 0.7f;
        }

        public void Rebuild(CharacterBuildConfig config, P09AssetCatalog catalog, bool force = false)
        {
            if (config == null)
            {
                LastError = "Config가 없습니다.";
                return;
            }

            var signature = GetVisualSignature(config);
            if (!force && _instance != null && _lastVisualSignature == signature)
                return;

            ClearInstance();
            _lastVisualSignature = signature;
            LastError = null;

            var basePath = PathConfig.GetBasePrefabPath(config.Sex, config.UseMagicaCloth);
            var basePrefab = config.ExternalModelPrefab != null
                ? config.ExternalModelPrefab : AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            if (basePrefab == null)
            {
                LastError = $"베이스 프리팹을 찾을 수 없습니다: {basePath}";
                return;
            }

            // Variant 프리팹의 m_RemovedGameObjects 등 오버라이드를 정확히 반영하기 위해
            // 빌드 파이프라인과 동일하게 PrefabUtility.InstantiatePrefab + Unpack 경로를 사용한다.
            // 썸네일을 연속으로 그려도 열려 있는 씬을 건드리지 않도록 미리보기 씬에 바로 만든다.
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, _preview.camera.scene);
            if (_instance == null)
            {
                LastError = "프리팹 인스턴스화에 실패했습니다.";
                return;
            }
            PrefabUtility.UnpackPrefabInstance(_instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            _instance.name = "P09 Preview";
            _preview.AddSingleGO(_instance);

            if (catalog == null)
            {
                catalog = new P09AssetCatalog();
                catalog.Refresh();
            }

            AppearanceApplier.Apply(_instance, config, catalog);
            ApplyWeaponStep.Apply(_instance, config, catalog);
            _staff = P09StaffAttachment.FindActive(_instance);
            if (_staff != null)
            {
                foreach (var skin in _instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    skin.updateWhenOffscreen = true;
                foreach (var animator in _instance.GetComponentsInChildren<Animator>(true))
                {
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Rebind();
                }
                SetStaffMotion(_staffMotionName);
                _posePreview = new P09PosePreview(_instance);
            }
            FrameInstance();
        }

        /// <summary>외부 모델 장비 조합을 저장하기 전에 같은 미리보기 화면에서 보여준다.</summary>
        public void ShowEquipment(ExternalCharacterProfile profile, int[] selections)
        {
            ClearInstance();
            _lastVisualSignature = 0;
            LastError = null;
            if (profile == null)
            {
                LastError = "모델 / 장비 프로필을 선택하세요.";
                return;
            }
            _instance = ExternalCharacterAssembler.CreateInstance(profile, _preview.camera.scene, selections);
            _preview.AddSingleGO(_instance);
            FrameInstance();
        }

        /// <summary>외형을 만들지 못한 이유를 미리보기 자리에 남긴다.</summary>
        public void ShowError(string message)
        {
            ClearInstance();
            _lastVisualSignature = 0;
            LastError = message;
        }

        /// <summary>현재 외형을 정면 전신 또는 얼굴 크기로 그린다.</summary>
        public Texture2D RenderThumbnail(int width, int height, bool isHeadFocused)
        {
            if (_instance == null) return null;
            SampleStaffPose();
            var rect = new Rect(0f, 0f, width, height);
            _preview.BeginStaticPreview(rect);
            GL.Clear(true, true, BackgroundColor);
            FrameInstance();
            _preview.cameraFieldOfView = CameraFov;
            var target = CalculateRendererBounds(_instance);
            Vector3 center = target.center;
            float visibleHeight = target.size.y;
            var head = FindHead();
            if (head != null && isHeadFocused)
            {
                center = GetFaceCenter(head);
                visibleHeight = FaceViewHeight;
            }
            else if (head != null)
            {
                // 긴 무기와 벌린 팔에 맞추면 인물이 작아지므로 발부터 머리 장식까지만 담는다.
                const float SpaceAboveHeadBone = 0.36f;
                const float SpaceBelowFeet = 0.06f;
                Vector3 feet = _instance.transform.position + Vector3.down * SpaceBelowFeet;
                visibleHeight = head.position.y + SpaceAboveHeadBone - feet.y;
                center = new Vector3(feet.x, feet.y + visibleHeight * 0.5f, feet.z);
            }
            float distance = visibleHeight * 0.5f / GetHalfHeightTangent(width, height);
            PlaceCamera(center, distance, target.extents.magnitude, Quaternion.identity);
            P09StaffAttachment.PosePreview(_staff);
            _preview.Render(true);
            return _preview.EndStaticPreview();
        }

        private const float FaceViewHeight = 0.4f;

        private static Vector3 GetFaceCenter(Transform head)
        {
            const float FaceCenterAboveBone = 0.06f;
            return head.position + Vector3.up * FaceCenterAboveBone;
        }

        private Transform FindHead()
        {
            var animator = _instance.GetComponentInChildren<Animator>();
            var bone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (bone != null) return bone;
            foreach (var transform in _instance.GetComponentsInChildren<Transform>(true))
                if (transform.name == "Head") return transform;
            return null;
        }

        private void PlaceCamera(Vector3 target, float distance, float targetExtent, Quaternion rotation)
        {
            var camera = _preview.camera;
            camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = Mathf.Max(100f, distance + targetExtent + 10f);
        }

        public void Draw(Rect rect)
        {
            HandleNavigation(rect);
            // Layout 이벤트의 임시 크기로 카메라를 계산하면 이동·확대 배율이 어긋난다.
            if (Event.current.type != EventType.Repaint) return;

            if (_instance == null)
            {
                EditorGUI.DrawRect(rect, BackgroundColor);
                var message = string.IsNullOrEmpty(LastError) ? "미리보기를 생성하세요." : LastError;
                EditorGUI.LabelField(rect, message, EditorStyles.centeredGreyMiniLabel);
                return;
            }

            _preview.cameraFieldOfView = CameraFov;
            SampleStaffPose();
            _preview.BeginPreview(rect, GUIStyle.none);
            GL.Clear(true, true, BackgroundColor);
            PositionCamera(rect);
            P09StaffAttachment.PosePreview(_staff);
            _preview.Render(true);
            var texture = _preview.EndPreview();
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        /// <summary>전신 또는 얼굴을 정면에서 화면에 맞춘다.</summary>
        public void Focus(bool isFace)
        {
            _isFaceFocused = isFace;
            _yaw = 0f;
            _pitch = 0f;
            _zoomScale = 1f;
            _pan = Vector3.zero;
        }

        public void OpenInSceneView(CharacterBuildConfig config, P09AssetCatalog catalog)
        {
            ClearScenePreview();

            var basePath = PathConfig.GetBasePrefabPath(config.Sex, config.UseMagicaCloth);
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            if (basePrefab == null)
            {
                EditorUtility.DisplayDialog("SceneView 미리보기 실패", $"베이스 프리팹을 찾을 수 없습니다:\n{basePath}", "확인");
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            if (go == null)
            {
                EditorUtility.DisplayDialog("SceneView 미리보기 실패", "프리팹 인스턴스화에 실패했습니다.", "확인");
                return;
            }

            go.name = ScenePreviewName;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            AppearanceApplier.Apply(go, config, catalog);
            ApplyWeaponStep.Apply(go, config, catalog);
            if (_staffMotion != null && P09StaffAttachment.FindActive(go) is { } staff)
            {
                using var pose = new P09PosePreview(go);
                pose.Sample(_staffMotion, StaffNormalizedTime, staff);
            }

            Selection.activeGameObject = go;
            SceneView.lastActiveSceneView?.FrameSelected();
        }

        public void ClearInstance()
        {
            _posePreview?.Dispose();
            _posePreview = null;
            if (_instance == null) return;
            Object.DestroyImmediate(_instance);
            _instance = null;
            _staff = null;
        }

        public void Dispose()
        {
            ClearInstance();
            _preview.Cleanup();
        }

        /// <summary>Scene 뷰와 같은 방식으로 회전·이동·확대한다.</summary>
        private void HandleNavigation(Rect rect)
        {
            var evt = Event.current;
            int controlId = GUIUtility.GetControlID(NavigationControlHint, FocusType.Keyboard, rect);
            switch (evt.GetTypeForControl(controlId))
            {
                case EventType.MouseDown when rect.Contains(evt.mousePosition):
                    // 드래그가 미리보기 밖으로 나가도 조작이 끊기지 않게 한다.
                    GUIUtility.hotControl = controlId;
                    GUIUtility.keyboardControl = controlId;
                    evt.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == controlId:
                    if (evt.button == 2 || evt.shift) Pan(evt.delta);
                    else Orbit(evt.delta);
                    evt.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    evt.Use();
                    break;
                case EventType.ScrollWheel when rect.Contains(evt.mousePosition):
                    ZoomAt(evt.mousePosition - rect.center, evt.delta.y);
                    evt.Use();
                    break;
                case EventType.KeyDown when GUIUtility.keyboardControl == controlId && evt.keyCode is KeyCode.F or KeyCode.A:
                    Focus(evt.keyCode == KeyCode.F);
                    evt.Use();
                    break;
            }
        }

        private Quaternion ViewRotation => Quaternion.Euler(_pitch, _yaw, 0f);

        private void Orbit(Vector2 delta)
        {
            _yaw = Mathf.Repeat(_yaw + delta.x * OrbitDegreesPerPixel, 360f);
            _pitch = Mathf.Clamp(_pitch + delta.y * OrbitDegreesPerPixel, -MaxPitch, MaxPitch);
        }

        private void Pan(Vector2 delta) =>
            _pan += ViewRotation * new Vector3(-delta.x, delta.y, 0f) * _worldUnitsPerPixel;

        /// <summary>커서가 가리키는 부위가 제자리에 머물도록 확대해 이동 없이도 원하는 곳을 자세히 본다.</summary>
        private void ZoomAt(Vector2 cursorFromCenter, float wheelDelta)
        {
            float minScale = MinCameraDistance / _baseDistance;
            float nextScale = Mathf.Clamp(_zoomScale * Mathf.Exp(wheelDelta * ZoomPerWheelStep), minScale, MaxZoomScale);
            float ratio = nextScale / _zoomScale;
            _zoomScale = nextScale;
            Pan(-cursorFromCenter * (1f - ratio));
        }

        private void FrameInstance()
        {
            if (_instance == null) return;
            _instance.transform.position = Vector3.zero;
            _instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private void SampleStaffPose()
        {
            if (_staff == null || _staffMotion == null) return;
            _posePreview?.Sample(_staffMotion, StaffNormalizedTime, _staff);
        }

        private void PositionCamera(Rect rect)
        {
            FrameInstance();
            var bounds = CalculateRendererBounds(_instance);
            float halfHeightTangent = GetHalfHeightTangent(rect.width, rect.height);
            float halfWidthTangent = halfHeightTangent * rect.width / Mathf.Max(rect.height, 1f);
            var head = _isFaceFocused ? FindHead() : null;
            Vector3 target;
            if (head != null)
            {
                target = GetFaceCenter(head);
                _baseDistance = FaceViewHeight * 0.5f / Mathf.Min(halfHeightTangent, halfWidthTangent);
            }
            else
            {
                const float FillRatio = 0.88f;
                target = bounds.center;
                float halfHeight = Mathf.Max(bounds.size.y, 0.5f) * 0.5f;
                float halfWidth = Mathf.Max(bounds.size.x, bounds.size.z, 0.5f) * 0.5f;
                _baseDistance = Mathf.Max(halfHeight / halfHeightTangent / FillRatio, halfWidth / halfWidthTangent / FillRatio, 1.2f);
            }

            float distance = Mathf.Max(_baseDistance * _zoomScale, MinCameraDistance);
            _worldUnitsPerPixel = 2f * distance * halfHeightTangent / Mathf.Max(rect.height, 1f);
            PlaceCamera(target + _pan, distance, bounds.extents.magnitude + _pan.magnitude, ViewRotation);
            // 뒤나 옆에서 볼 때도 어둡지 않도록 주 조명은 시선을 따라간다.
            _preview.lights[0].transform.rotation = Quaternion.Euler(0f, _yaw, 0f) * KeyLightRotation;
        }

        /// <summary>PreviewRenderUtility는 세로로 긴 화면에서 시야각을 높이/너비 비율만큼 넓힌다.</summary>
        private float GetHalfHeightTangent(float width, float height) =>
            Mathf.Max(1f, height / Mathf.Max(width, 1f)) * Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(includeInactive: false);
            if (renderers == null || renderers.Length == 0)
                return new Bounds(root.transform.position + Vector3.up, Vector3.one * 2f);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void ClearScenePreview()
        {
            var existing = GameObject.Find(ScenePreviewName);
            if (existing != null)
                Object.DestroyImmediate(existing);
        }

        private static int GetVisualSignature(CharacterBuildConfig config)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + GetId(config.ExternalModelPrefab);
                hash = hash * 31 + GetId(config.ExternalIrisMaterial);
                hash = hash * 31 + (int)config.Sex;
                hash = hash * 31 + (config.UseMagicaCloth ? 1 : 0);
                hash = hash * 31 + GetId(config.BustSizeSo);
                hash = hash * 31 + GetId(config.HairStyleSo);
                hash = hash * 31 + GetId(config.HairColorSo);
                hash = hash * 31 + GetId(config.FaceTypeSo);
                hash = hash * 31 + GetId(config.FaceMeshProfile);
                hash = hash * 31 + GetId(config.EmotionSo);
                hash = hash * 31 + GetId(config.FacialHairSo);
                hash = hash * 31 + config.FacialHairId;
                hash = hash * 31 + GetId(config.EyeColorSo);
                hash = hash * 31 + GetId(config.SkinColorSo);
                hash = hash * 31 + GetId(config.ToonLookProfile);
                hash = hash * 31 + (config.UseWeaponGroup ? 1 : 0);
                hash = hash * 31 + GetId(config.WeaponGroupSo);
                hash = hash * 31 + GetId(config.SwordSo);
                hash = hash * 31 + GetId(config.SubSwordSo);
                hash = hash * 31 + GetId(config.GreatSwordSo);
                hash = hash * 31 + GetId(config.ShieldSo);
                hash = hash * 31 + GetId(config.BowSo);
                hash = hash * 31 + GetId(config.StaffSo);
                hash = hash * 31 + config.OverrideStaffGrip.GetHashCode();
                hash = hash * 31 + config.StaffGripPosition.GetHashCode();
                hash = hash * 31 + config.StaffGripRotation.GetHashCode();
                hash = hash * 31 + GetId(config.SpearSo);
                hash = hash * 31 + GetId(config.DualAxeSo);
                hash = hash * 31 + GetId(config.WhipSo);
                hash = hash * 31 + (config.ShowArrows ? 1 : 0);

                foreach (var slot in BuilderArmorSlotExtensions.All)
                    hash = hash * 31 + GetId(config.ArmorSelections?.Get(slot));

                return hash;
            }
        }

        private static int GetId(Object obj)
        {
            return obj != null ? obj.GetInstanceID() : 0;
        }
    }
}
