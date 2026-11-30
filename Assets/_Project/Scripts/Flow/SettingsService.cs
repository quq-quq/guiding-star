using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ShadowTan.Core.Contracts;
using ShadowTan.Core.Save;
using ShadowTan.Core.Services;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace ShadowTan.Flow
{
    public sealed class SettingsService : MonoBehaviour, ISettingsService, IGameplayInputService
    {
        [Serializable] private sealed class OverrideEntry { public string asset; public string json; }
        [Serializable] private sealed class OverrideSet { public List<OverrideEntry> entries = new List<OverrideEntry>(); }
        private FlowConfig config;
        private JsonSaveService storage;
        private float nextAudioScan;
        private ColorAdjustments brightness;
        private VolumeProfile brightnessProfile;
        public SettingsData Data { get; private set; }
        public IReadOnlyList<InputActionAsset> Inputs => inputs;
        private readonly List<InputActionAsset> inputs = new List<InputActionAsset>();
        public bool UsingGamepad { get; private set; }
        public bool Walking => Held("Walk") || (UsingGamepad && ReadVector("Move").magnitude < config.analogWalkThreshold);

        public void Initialize(FlowConfig value)
        {
            config = value;
            storage = new JsonSaveService(Application.persistentDataPath);
            Data = storage.LoadSettings() ?? Clone(config.defaults);
            if (config.heroineInput != null) inputs.Add(config.heroineInput);
            foreach (var input in config.legacyInputs) if (input != null && !inputs.Contains(input)) inputs.Add(input);
            LoadBindings();
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = config.settingsVolumePriority;
            brightnessProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            brightness = brightnessProfile.Add<ColorAdjustments>();
            volume.sharedProfile = brightnessProfile;
            Apply(true);
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        private void Start() => Apply();

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (config == null) return;
            var map = config.heroineInput.FindActionMap("Heroine");
            if (scene.name == config.menuScene) map.Disable(); else map.Enable();
            ApplyCameras();
            nextAudioScan = 0;
        }

        private void Update()
        {
            if (config == null) return;
            var pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > config.activeStickThreshold || pad.rightStick.ReadValue().sqrMagnitude > config.activeStickThreshold || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed || pad.rightShoulder.isPressed || pad.leftShoulder.isPressed || pad.rightTrigger.isPressed || pad.leftStickButton.isPressed)) UsingGamepad = true;
            if (Keyboard.current?.anyKey.isPressed == true || Mouse.current?.delta.ReadValue().sqrMagnitude > 0) UsingGamepad = false;
            if (Time.unscaledTime >= nextAudioScan)
            {
                nextAudioScan = Time.unscaledTime + config.audioScanSeconds;
                ApplyCameras(); // камеры, включённые после загрузки сцены
                foreach (var source in FindObjectsByType<AudioSource>())
                {
                    if (source.outputAudioMixerGroup == null) source.outputAudioMixerGroup = config.effectsGroup;
                    else
                    {
                        AudioMixer mixer = source.outputAudioMixerGroup.audioMixer;
                        if (mixer != null && mixer != config.mixer && mixer.outputAudioMixerGroup == null)
                            mixer.outputAudioMixerGroup = config.ambienceGroup;
                    }
                }
            }
        }

        public void Apply(bool video = false)
        {
            Data.volumeMaster = FiniteClamp(Data.volumeMaster, 0, 1, config.defaults.volumeMaster);
            Data.volumeMusic = FiniteClamp(Data.volumeMusic, 0, 1, config.defaults.volumeMusic);
            Data.volumeAmbience = FiniteClamp(Data.volumeAmbience, 0, 1, config.defaults.volumeAmbience);
            Data.volumeSfx = FiniteClamp(Data.volumeSfx, 0, 1, config.defaults.volumeSfx);
            Data.volumeUi = FiniteClamp(Data.volumeUi, 0, 1, config.defaults.volumeUi);
            Data.lookSensitivityMouse = FiniteClamp(Data.lookSensitivityMouse, config.minSensitivity, config.maxSensitivity, config.defaults.lookSensitivityMouse);
            Data.lookSensitivityPad = FiniteClamp(Data.lookSensitivityPad, config.minSensitivity, config.maxSensitivity, config.defaults.lookSensitivityPad);
            Data.brightness = FiniteClamp(Data.brightness, 0, 1, config.defaults.brightness);
            AudioListener.volume = Data.volumeMaster;
            SetVolume("Music", Data.volumeMusic);
            SetVolume("Ambience", Data.volumeAmbience);
            SetVolume("Effects", Data.volumeSfx);
            SetVolume("UI", Data.volumeUi);
            if (brightness != null) brightness.postExposure.Override((Data.brightness - config.defaults.brightness) * config.brightnessStops);
            if (!video) return;
            if (Data.quality < 0) Data.quality = QualitySettings.GetQualityLevel();
            Data.quality = Mathf.Clamp(Data.quality, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != Data.quality) QualitySettings.SetQualityLevel(Data.quality, true);
            QualitySettings.vSyncCount = Mathf.Clamp(Data.vsync, 0, 1);
            Application.targetFrameRate = Array.IndexOf(config.frameRateOptions, Data.frameRate) >= 0 ? Data.frameRate : -1;
            Data.textureQuality = Mathf.Clamp(Data.textureQuality, 0, 2);
            if (QualitySettings.globalTextureMipmapLimit != Data.textureQuality) QualitySettings.globalTextureMipmapLimit = Data.textureQuality;
            Data.anisotropic = Mathf.Clamp(Data.anisotropic, 0, 2);
            QualitySettings.anisotropicFiltering = (AnisotropicFiltering)Data.anisotropic;
            Data.renderScale = FiniteClamp(Data.renderScale, config.minRenderScale, 1f, 1f);
            Data.upscaler = Mathf.Clamp(Data.upscaler, 0, 5);
            DynamicResolutionHandler.SetDynamicResScaler(() => Data.renderScale * 100f, DynamicResScalePolicyType.ReturnsPercentage);
            DynamicResolutionHandler.SetActiveDynamicScalerSlot(DynamicResScalerSlot.User);
            ApplyCameras();
            if (!Application.isEditor)
            {
                var mode = WindowMode(Data.fullscreenMode);
                if (!TryResolution(Data.resolution, out int width, out int height)) { width = Screen.width; height = Screen.height; }
                if (Screen.width != width || Screen.height != height || Screen.fullScreenMode != mode) Screen.SetResolution(width, height, mode);
            }
        }

        public bool UpscalerAvailable
        {
            get
            {
                if (!HDDynamicResolutionPlatformCapabilities.DLSSDetected) return false;
                var asset = QualitySettings.renderPipeline as HDRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as HDRenderPipelineAsset;
                if (asset == null) return false;
                var drs = asset.currentPlatformRenderPipelineSettings.dynamicResolutionSettings;
                return drs.enabled && drs.advancedUpscalerNames != null && drs.advancedUpscalerNames.Contains("DLSS");
            }
        }

        public static FullScreenMode WindowMode(int value) =>
            value == (int)FullScreenMode.ExclusiveFullScreen || value == (int)FullScreenMode.Windowed ? (FullScreenMode)value : FullScreenMode.FullScreenWindow;

        private void ApplyCameras()
        {
            bool dlss = Data.upscaler > 0 && UpscalerAvailable;
            foreach (var camera in FindObjectsByType<HDAdditionalCameraData>(FindObjectsInactive.Include))
            {
                camera.antialiasing = (HDAdditionalCameraData.AntialiasingMode)Mathf.Clamp(Data.antialiasing, 0, 3);
                camera.allowDynamicResolution = true;
                camera.allowDeepLearningSuperSampling = dlss;
                camera.deepLearningSuperSamplingUseCustomQualitySettings = true;
                camera.deepLearningSuperSamplingQuality = DlssQuality(Data.upscaler);
                camera.deepLearningSuperSamplingUseCustomAttributes = true;
                camera.deepLearningSuperSamplingUseOptimalSettings = true;
                camera.customRenderingSettings = true;
                var mask = camera.renderingPathCustomFrameSettingsOverrideMask;
                ref var frame = ref camera.renderingPathCustomFrameSettings;
                Feature(ref mask, ref frame, FrameSettingsField.SSAO, Data.ambientOcclusion);
                Feature(ref mask, ref frame, FrameSettingsField.SSR, Data.reflections);
                Feature(ref mask, ref frame, FrameSettingsField.SSGI, Data.globalIllumination);
                Feature(ref mask, ref frame, FrameSettingsField.ContactShadows, Data.contactShadows);
                Feature(ref mask, ref frame, FrameSettingsField.Volumetrics, Data.volumetrics);
                Feature(ref mask, ref frame, FrameSettingsField.VolumetricClouds, Data.volumetricClouds);
                Feature(ref mask, ref frame, FrameSettingsField.Bloom, Data.bloom);
                Feature(ref mask, ref frame, FrameSettingsField.MotionBlur, Data.motionBlur);
                Feature(ref mask, ref frame, FrameSettingsField.DepthOfField, Data.depthOfField);
                camera.renderingPathCustomFrameSettingsOverrideMask = mask;
            }
        }

        private static void Feature(ref FrameSettingsOverrideMask mask, ref FrameSettings frame, FrameSettingsField field, bool enabled)
        {
            mask.mask[(uint)field] = true;
            frame.SetEnabled(field, enabled);
        }

        // Пункт меню → UnityEngine.NVIDIA.DLSSQuality.
        private static uint DlssQuality(int upscaler)
        {
#if ENABLE_NVIDIA && ENABLE_NVIDIA_MODULE
            switch (upscaler)
            {
                case 1: return (uint)UnityEngine.NVIDIA.DLSSQuality.DLAA;
                case 3: return (uint)UnityEngine.NVIDIA.DLSSQuality.Balanced;
                case 4: return (uint)UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance;
                case 5: return (uint)UnityEngine.NVIDIA.DLSSQuality.UltraPerformance;
                default: return (uint)UnityEngine.NVIDIA.DLSSQuality.MaximumQuality;
            }
#else
            return 0;
#endif
        }

        private void SetVolume(string parameter, float value)
        {
            if (config.mixer != null) config.mixer.SetFloat(parameter, value <= 0 ? config.muteDecibels : Mathf.Log10(value) * config.audioLogFactor);
        }

        public static bool TryResolution(string text, out int width, out int height)
        {
            width = height = 0;
            if (string.IsNullOrEmpty(text)) return false;
            var parts = text.Split('x');
            return parts.Length == 2 && int.TryParse(parts[0], out width) && int.TryParse(parts[1], out height) && width > 0 && height > 0;
        }

        private static float FiniteClamp(float value, float min, float max, float fallback) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
        private static SettingsData Clone(SettingsData data) => JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(data));

        public async Task SaveAsync()
        {
            var set = new OverrideSet();
            foreach (var asset in inputs) set.entries.Add(new OverrideEntry { asset = asset.name, json = asset.SaveBindingOverridesAsJson() });
            Data.bindingOverrides = JsonUtility.ToJson(set);
            await storage.WriteSettingsAsync(Data).ConfigureAwait(false);
        }

        private void LoadBindings()
        {
            foreach (var input in inputs) input.RemoveAllBindingOverrides();
            if (string.IsNullOrEmpty(Data.bindingOverrides)) return;
            try
            {
                var set = JsonUtility.FromJson<OverrideSet>(Data.bindingOverrides);
                if (set?.entries == null) return;
                foreach (var entry in set.entries)
                    foreach (var input in inputs)
                        if (input.name == entry.asset && !string.IsNullOrEmpty(entry.json)) input.LoadBindingOverridesFromJson(entry.json);
            }
            catch (Exception error) { Debug.LogWarning("[Bindings] " + error.Message); foreach (var input in inputs) input.RemoveAllBindingOverrides(); }
        }

        public void ResetDefaults()
        {
            Data = Clone(config.defaults);
            foreach (var input in inputs) input.RemoveAllBindingOverrides();
            Apply(true);
        }

        public Vector2 ReadVector(string action) => config.heroineInput.FindAction("Heroine/" + action, false)?.ReadValue<Vector2>() ?? Vector2.zero;
        public bool Pressed(string action) => config.heroineInput.FindAction("Heroine/" + action, false)?.WasPressedThisFrame() ?? false;
        public bool Held(string action) => config.heroineInput.FindAction("Heroine/" + action, false)?.IsPressed() ?? false;

        private void OnApplicationQuit()
        {
            // A final synchronous wait is only used at shutdown, never on a gameplay frame.
            try { SaveAsync().GetAwaiter().GetResult(); } catch (Exception error) { Debug.LogWarning("[Settings] " + error.Message); }
        }

        private void OnDestroy()
        {
            Services.Unregister<ISettingsService>();
            Services.Unregister<IGameplayInputService>();
            if (brightnessProfile != null) Destroy(brightnessProfile);
        }
    }
}
