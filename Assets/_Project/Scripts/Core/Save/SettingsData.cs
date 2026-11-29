using System;
using ShadowTan.Core.Data;

namespace ShadowTan.Core.Save
{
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
    }
}
