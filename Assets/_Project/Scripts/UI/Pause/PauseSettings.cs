using UnityEngine;

namespace ShadowTan.UI
{
    // Настройки игрока на время сессии: общая громкость, чувствительность камеры, полный экран.
    // Не сохраняются на диск (сохранений в срезе нет): после перезапуска игры возвращаются значения PauseSettingsConfig.
    public static class PauseSettings
    {
        // Камеры других сцен читают это значение; 1 — как было до настроек.
        public static float LookSensitivity { get; private set; } = 1f;
        public static float MasterVolume { get; private set; } = 1f;
        public static bool FullScreen { get; private set; } = true;

        static bool initialized;

        public static void Initialize(PauseSettingsConfig config)
        {
            if (!initialized)
            {
                initialized = true;
                MasterVolume = config.defaultVolume;
                LookSensitivity = config.defaultSensitivity;
                FullScreen = Screen.fullScreen;
            }
            Apply();
        }

        public static void SetVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            AudioListener.volume = MasterVolume;
        }

        public static void SetSensitivity(float value) => LookSensitivity = Mathf.Max(0.05f, value);

        public static void SetFullScreen(bool value)
        {
            FullScreen = value;
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (Screen.fullScreen != FullScreen)
                Screen.fullScreenMode = FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
    }
}
