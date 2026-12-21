using UnityEngine;
using UnityEngine.Audio;
using UPlayGround.Data.Config;
using UPlayGround.Core;

namespace UPlayGround.Manager
{
    /// <summary>
    /// SettingsData 값을 Unity 시스템(QualitySettings, Screen, AudioMixer)에 실제로 반영.
    /// UI와 완전히 분리되어 있어 게임 시작 시 초기 적용에도 재사용 가능.
    /// </summary>
    public static class SettingsApplier
    {
        private static readonly (int width, int height)[] LegacyResolutions =
        {
            (1920, 1080),
            (1280, 720),
            (2560, 1440),
        };

        // 마지막으로 적용한 '요청값'. 값이 그대로면 Screen/QualitySettings를 다시 건드리지 않는다.
        // Screen.SetResolution은 스왑체인을, 품질 프리셋은 그림자·AA 렌더 타깃을 다시 만들기 때문에
        // 변경이 없는데도 매번 호출하면 설정 적용 시 눈에 띄는 프리즈가 생긴다.
        // (에디터에서는 Screen.width/height가 Game 뷰 크기라 실제 화면값 비교가 무의미하므로 요청값을 캐시한다.)
        private static int _appliedWidth = -1;
        private static int _appliedHeight = -1;
        private static FullScreenMode? _appliedFullScreenMode;
        private static int _appliedQualityPreset = -1;

        /// <summary>에디터 제한기가 게임에서 요청한 더 낮은 상한을 보존할 때 사용한다.</summary>
        public static int? RequestedFrameRateLimit { get; private set; }

        /// <summary>
        /// 적용 캐시를 비운다. 다음 적용에서 값이 같아도 강제로 다시 반영된다.
        /// 세션이 끝나 SettingsManager가 정리될 때 호출한다.
        /// </summary>
        public static void ResetAppliedCache()
        {
            _appliedWidth = -1;
            _appliedHeight = -1;
            _appliedFullScreenMode = null;
            _appliedQualityPreset = -1;
            RequestedFrameRateLimit = null;
        }

        public static void ApplyAll(SettingsData data, AudioMixer mixer = null)
        {
            ApplyGraphics(data);
            ApplyAudio(data, mixer);
        }

        public static void ApplyGraphics(SettingsData data)
        {
            Application.runInBackground = data.runInBackground;
#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // 촬영 실행은 시작 시 지정한 화면 모드와 해상도를 유지한다.
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-filmPlan") >= 0)
                Application.runInBackground = true;
            else
#endif
                ApplyDisplay(data);

            ApplyQualityPreset(data.qualityIndex);
            ApplyViewDistance(data.qualityIndex);
            ApplyFrameTiming(data);
        }

        private static void ApplyDisplay(SettingsData data)
        {
            int width = data.resolutionWidth;
            int height = data.resolutionHeight;
            if (width <= 0 || height <= 0)
            {
                int legacyIndex = Mathf.Clamp(data.resolutionIndex, 0, LegacyResolutions.Length - 1);
                (width, height) = LegacyResolutions[legacyIndex];
            }

            FullScreenMode fullScreenMode = ToFullScreenMode(data);
            if (width != _appliedWidth
                || height != _appliedHeight
                || fullScreenMode != _appliedFullScreenMode)
            {
                Screen.SetResolution(width, height, fullScreenMode);
                _appliedWidth = width;
                _appliedHeight = height;
                _appliedFullScreenMode = fullScreenMode;
            }

        }

        /// <summary>
        /// 품질 프리셋에 맞춰 오브젝트·풀·그림자가 나타나는 거리를 넓혀 팝인을 줄인다. Player 빌드 전용이다.
        /// 에디터 Play는 EditorPlayModeFrameLimiter·EditorPlayModeShadowReducer가 GPU 부하를 위해 값을 제한하고,
        /// URP 에셋 값을 바꾸면 디스크 에셋이 오염되므로 에디터에서는 아무것도 하지 않는다.
        /// 지형은 씬마다 새로 생기므로 씬 전환 뒤에도 다시 호출해야 한다. 저작된 값보다 줄이지는 않는다.
        /// </summary>
        public static void ApplyViewDistance(int qualityIndex)
        {
#if !UNITY_EDITOR
            int preset = Mathf.Clamp(qualityIndex, 0, 3);

            // 소품·건물의 LOD 전환·컬링 거리. 낮음은 기존 값(1)을 유지한다.
            QualitySettings.lodBias = preset switch { 0 => 1f, 1 => 1.5f, 2 => 2f, _ => 3f };

            // URP는 그림자 거리를 QualitySettings가 아니라 파이프라인 에셋에서 읽는다.
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
                is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urpAsset)
            {
                urpAsset.shadowDistance = preset switch { 0 => 20f, 1 => 40f, 2 => 60f, _ => 100f };
            }

            // 풀·디테일 상한은 250이다. 낮음(0)은 저작된 값을 그대로 둔다.
            float detailDistance = preset switch { 0 => 0f, 1 => 100f, 2 => 160f, _ => 250f };
            float treeDistance = preset switch { 0 => 0f, 1 => 800f, 2 => 1500f, _ => 3000f };
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                terrain.detailObjectDistance = Mathf.Max(terrain.detailObjectDistance, detailDistance);
                terrain.treeDistance = Mathf.Max(terrain.treeDistance, treeDistance);
            }
#endif
        }

        private static void ApplyQualityPreset(int qualityIndex)
        {
            int preset = Mathf.Clamp(qualityIndex, 0, 3);
            if (preset == _appliedQualityPreset)
                return;

            _appliedQualityPreset = preset;

            // 프로젝트의 기본 PC 렌더 파이프라인을 유지한 채 런타임 품질 차이를 적용한다.
            // 현재 QualitySettings 에셋에는 PC 레벨 하나만 있으므로 SetQualityLevel만으로는
            // 드롭다운의 낮음~최고 단계가 구분되지 않는다.
            QualitySettings.globalTextureMipmapLimit = preset == 0 ? 1 : 0;
            QualitySettings.anisotropicFiltering = preset switch
            {
                0 => AnisotropicFiltering.Disable,
                1 => AnisotropicFiltering.Enable,
                _ => AnisotropicFiltering.ForceEnable
            };
            QualitySettings.softParticles = preset >= 1;
            QualitySettings.realtimeReflectionProbes = preset >= 2;
            QualitySettings.shadowDistance = preset switch
            {
                0 => 20f,
                1 => 40f,
                2 => 60f,
                _ => 100f
            };
            QualitySettings.shadows = preset == 0 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = preset switch
            {
                0 => ShadowResolution.Low,
                1 => ShadowResolution.Medium,
                2 => ShadowResolution.High,
                _ => ShadowResolution.VeryHigh
            };
            QualitySettings.antiAliasing = preset switch
            {
                0 => 0,
                1 => 2,
                2 => 4,
                _ => 8
            };
        }

        private static FullScreenMode ToFullScreenMode(SettingsData data)
        {
            return data.windowModeIndex switch
            {
                0 => FullScreenMode.ExclusiveFullScreen,
                1 => FullScreenMode.FullScreenWindow,
                2 => FullScreenMode.Windowed,
                _ => data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed
            };
        }

        private static void ApplyFrameTiming(SettingsData data)
        {
            RequestedFrameRateLimit = Mathf.Clamp(data.targetFrameRate, 30, 144);
            ApplyFrameRateLimit(RequestedFrameRateLimit.Value);
        }

        /// <summary>게임과 에디터에서 동일한 화면 동기화 정책으로 프레임 상한을 적용한다.</summary>
        public static void ApplyFrameRateLimit(int targetFrameRate)
        {
            int frameRate = Mathf.Max(1, targetFrameRate);
            int syncCount = DisplayFrameTiming.GetVSyncCount(Screen.currentResolution.refreshRateRatio.value, frameRate);
            if (QualitySettings.vSyncCount != syncCount)
                QualitySettings.vSyncCount = syncCount;
            // 에디터 Game 뷰의 VSync가 꺼져 있어도 무제한 렌더링으로 바뀌지 않게 한다.
            if (Application.targetFrameRate != frameRate)
                Application.targetFrameRate = frameRate;
        }

        public static void ApplyAudio(SettingsData data, AudioMixer mixer)
        {
            if (mixer == null) return;

            // AudioMixer는 로그 스케일(dB)로 동작 → 슬라이더 선형값(0~10)을 변환
            mixer.SetFloat("MasterVolume", VolumeToDb(data.masterVolume));
            mixer.SetFloat("BGMVolume",    VolumeToDb(data.bgmVolume));
            mixer.SetFloat("SFXVolume",    VolumeToDb(data.sfxVolume));
            mixer.SetFloat("VoiceVolume",  VolumeToDb(data.voiceVolume));
        }

        // volume == 0 → -80dB(무음), 나머지 → 로그 변환
        private static float VolumeToDb(int volume)
            => volume == 0 ? -80f : Mathf.Log10(volume / 10f) * 20f;
    }
}
