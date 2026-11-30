using System;
using ShadowTan.Core.Data;

namespace ShadowTan.Core.Save
{
    // Новые поля добавляются с значением по умолчанию: старые settings.json читаются без миграции.
    [Serializable]
    public sealed class SettingsData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        [Tbd] public float volumeMaster = 1f;
        [Tbd] public float volumeMusic = 0.8f;
        [Tbd] public float volumeAmbience = 1f;
        [Tbd] public float volumeSfx = 1f;
        [Tbd] public float volumeUi = 0.8f;
        [Tbd] public float lookSensitivityMouse = 1f;
        [Tbd] public float lookSensitivityPad = 1f;
        public bool invertY;
        public string bindingOverrides;
        public string resolution;
        public int fullscreenMode = 1;
        public int vsync = 1;
        public int quality = -1;
        public int frameRate = -1;
        public int antialiasing = 3;
        public float brightness = 0.5f;
        public float cameraShake = 1f;
        public bool subtitles = true;
        public int textSize;
        public bool inputHints;
        public string locale = "ru";

        // 0 — выкл., 1 — DLAA, 2 — DLSS «Качество», 3 — «Баланс», 4 — «Производительность», 5 — «Ультрапроизводительность».
        public int upscaler;
        [Tbd] public float renderScale = 1f;
        // QualitySettings.globalTextureMipmapLimit: 0 — полные, 1 — половина, 2 — четверть.
        public int textureQuality;
        // AnisotropicFiltering: 0 — выкл., 1 — по текстурам, 2 — везде.
        public int anisotropic = 1;
        public bool ambientOcclusion = true;
        public bool reflections = true;
        public bool globalIllumination = true;
        public bool contactShadows = true;
        public bool volumetrics = true;
        public bool volumetricClouds = true;
        public bool bloom = true;
        public bool motionBlur = true;
        public bool depthOfField = true;
    }
}
