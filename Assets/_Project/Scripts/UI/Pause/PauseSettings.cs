using UnityEngine;

namespace ShadowTan.UI
{
    // Настройки игрока на время сессии: общая громкость, чувствительность камеры, полный экран.
    // Не сохраняются на диск (сохранений в срезе нет): после перезапуска игры возвращаются значения PauseSettingsConfig.
    public static class PauseSettings
    {
        // Камеры других сцен читают это значение; 1 — как было до настроек.
        private static float fallbackSensitivity = 1f, fallbackVolume = 1f;
        private static bool fallbackFullScreen = true;
        private static ShadowTan.Core.Contracts.ISettingsService Service => ShadowTan.Core.Services.Services.TryGet<ShadowTan.Core.Contracts.ISettingsService>(out var service) ? service : null;
        public static float LookSensitivity => Service?.Data.lookSensitivityMouse ?? fallbackSensitivity;
        public static float MasterVolume => Service?.Data.volumeMaster ?? fallbackVolume;
        public static bool FullScreen => Service != null ? Service.Data.fullscreenMode != (int)FullScreenMode.Windowed : fallbackFullScreen;

        static bool initialized;

        public static void Initialize(PauseSettingsConfig config)
        {
            if (Service != null) return;
            if (!initialized)
            {
                initialized = true;
                fallbackVolume = config.defaultVolume;
                fallbackSensitivity = config.defaultSensitivity;
                fallbackFullScreen = Screen.fullScreen;
            }
            Apply();
        }

        public static void SetVolume(float value)
        {
            fallbackVolume = Mathf.Clamp01(value);
            if (Service != null) { Service.Data.volumeMaster = fallbackVolume; Persist(); }
            AudioListener.volume = MasterVolume;
        }

        public static void SetSensitivity(float value)
        {
            fallbackSensitivity = Mathf.Max(0.05f, value);
            if (Service != null) { Service.Data.lookSensitivityMouse = Service.Data.lookSensitivityPad = fallbackSensitivity; Persist(); }
        }

        public static void SetFullScreen(bool value)
        {
            fallbackFullScreen = value;
            if (Service != null) { Service.Data.fullscreenMode = (int)(value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); Persist(true); return; }
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (Screen.fullScreen != FullScreen)
                Screen.fullScreenMode = FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        private static async void Persist(bool video = false)
        {
            try { Service.Apply(video); await Service.SaveAsync(); }
            catch (System.Exception error) { Debug.LogWarning("[Settings] " + error.Message); }
        }
    }
}
