using ShadowTan.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Spring
{
    // Кнопка меню геймпада (Start / ≡) открывает и закрывает паузу весны.
    // Читает и Input System, и нативный GameController (macOS): раскладки Xbox на Mac у Unity различаются по моделям,
    // а меню должно открываться на любой. Остальное управление паузой (выбор, подтверждение, B) — в самом PauseMenu.
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class SpringPadMenu : MonoBehaviour
    {
        PauseMenu pauseMenu;
        bool wasPressed;

        void OnEnable() => wasPressed = true;

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        [System.Runtime.InteropServices.DllImport("SpringPadHaptics")] static extern int SpringHaptics_MenuPressed();
        static bool nativeMissing;

        static bool NativeMenuPressed()
        {
            if (nativeMissing) return false;
            try { return SpringHaptics_MenuPressed() != 0; }
            catch (System.Exception e) when (e is System.DllNotFoundException || e is System.EntryPointNotFoundException)
            {
                nativeMissing = true;
                return false;
            }
        }
#else
        static bool NativeMenuPressed() => false;
#endif

        void Update()
        {
            var pad = Gamepad.current;
            // Нативное чтение работает и в фоне, поэтому читаем его только когда окно игры в фокусе.
            bool pressed = pad != null && pad.startButton.isPressed || Application.isFocused && NativeMenuPressed();
            bool edge = pressed && !wasPressed;
            wasPressed = pressed;
            if (!edge) return;

            if (!pauseMenu) pauseMenu = FindFirstObjectByType<PauseMenu>();
            if (pauseMenu) pauseMenu.TogglePause();
        }
    }
}
