using System.Collections.Generic;
using ShadowTan.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowTan.UI
{
    // Пауза в игре за героиню (ARCHITECTURE.md §20.3.2).
    // Esc (Gameplay/Pause) — время стоит, экран темнеет, внизу справа «Продолжить» и «Выйти».
    // A/D или стрелки (UI/Navigate) — выбор, Enter (UI/Submit) — действие, Esc (UI/Cancel) — продолжить.
    // Пока пауза открыта, все остальные действия ввода выключены.
    public sealed class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        [SerializeField] private PauseConfig config;
        [SerializeField] private InputActionAsset input;
        [SerializeField] private PauseEscHint escHint;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private UnityEngine.UI.Image dim;
        [SerializeField] private PauseButton continueButton;
        [SerializeField] private PauseButton exitButton;
        [Tooltip("Необязательно: схема управления в центре экрана.")]
        [SerializeField] private PauseControlsHint controls;
        [Tooltip("Необязательно: громкость, чувствительность, полный экран. Пусто — пауза без настроек.")]
        [SerializeField] private PauseSettingsPanel settings;

        private const float NavigateThreshold = 0.5f;

        private InputAction pauseAction, navigate, submit, cancel;
        private readonly List<InputAction> suspended = new List<InputAction>();
        private int selected;
        private int lastNavigate;
        private int ignorePauseFrame = -1;
        private bool settingsFocused;
        private bool leaving;
        private float timeScaleBefore = 1f;
        private CursorLockMode gameplayLock;
        private bool gameplayCursorVisible;

        private void Awake()
        {
            pauseAction = input.FindAction("Gameplay/Pause", true);
            navigate = input.FindAction("UI/Navigate", true);
            submit = input.FindAction("UI/Submit", true);
            cancel = input.FindAction("UI/Cancel", true);

            var ru = config.fonts.RuFont();
            var zh = config.fonts.ZhFont();
            escHint.Setup(config, ru, zh);
            continueButton.Setup(config, config.continueRu, config.continueZh, ru, zh);
            exitButton.Setup(config, config.exitRu, config.exitZh, ru, zh);
            if (controls != null) controls.Setup(config, ru, zh);

            var c = dim.color;
            c.a = config.dimAlpha;
            dim.color = c;
            panel.alpha = 0f;
            if (settings != null) settings.Setup(config, panel.transform);
        }

        private void OnEnable() => pauseAction.Enable();

        private void OnDisable()
        {
            // Сцену выгружают (в том числе при выходе в меню): вернуть время, звук и ввод.
            if (IsPaused) Restore();
            pauseAction.Disable();
        }

        private void Update()
        {
            float panelTarget = IsPaused && !leaving ? 1f : 0f;
            panel.alpha = config.panelFadeSeconds > 0f
                ? Mathf.MoveTowards(panel.alpha, panelTarget, Time.unscaledDeltaTime / config.panelFadeSeconds)
                : panelTarget;

            if (leaving) return;
            if (!IsPaused)
            {
                if (pauseAction.WasPressedThisFrame() && CanPause() && Time.frameCount != ignorePauseFrame) Pause();
                return;
            }

            if (cancel.WasPressedThisFrame()) { Resume(); return; }

            Vector2 stick = navigate.ReadValue<Vector2>();
            float x = stick.x;
            int dir = x > NavigateThreshold ? 1 : x < -NavigateThreshold ? -1 : 0;

            if (settings != null)
            {
                bool focused = settings.Tick(stick, submit.WasPressedThisFrame());
                if (focused != settingsFocused)
                {
                    settingsFocused = focused;
                    if (focused) { continueButton.SetLit(false, instant: false); exitButton.SetLit(false, instant: false); }
                    else { Select(selected, instant: false); lastNavigate = dir; }
                }
                if (focused) return;
            }
            if (dir != 0 && dir != lastNavigate) Select(dir > 0 ? 1 : 0, instant: false);
            lastNavigate = dir;

            if (submit.WasPressedThisFrame())
            {
                if (selected == 0) Resume();
                else ExitToMenu();
            }
        }

        // Состояние курсора запоминается каждый кадр до паузы: камеры сами отпускают курсор по Esc,
        // и в кадр нажатия он может быть уже отпущен.
        private void LateUpdate()
        {
            if (IsPaused) return;
            gameplayLock = Cursor.lockState;
            gameplayCursorVisible = Cursor.visible;
        }

        private bool CanPause() => !LoadingCover.IsCovering && Time.timeScale > 0f;

        // Открыть паузу или закрыть, если уже открыта. Для внешних источников ввода (кнопка меню геймпада).
        public void TogglePause()
        {
            if (leaving) return;
            if (IsPaused)
            {
                // Нажатие, закрывшее паузу, не должно в этом же кадре открыть её снова через Gameplay/Pause.
                ignorePauseFrame = Time.frameCount;
                Resume();
            }
            else if (CanPause()) Pause();
        }

        private void Pause()
        {
            IsPaused = true;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            if (config.pauseAudio) AudioListener.pause = true;
            SuspendOtherInput();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Select(0, instant: true);
            lastNavigate = 0;
            settingsFocused = false;
            if (settings != null) settings.OnPaused();
            escHint.Press();
        }

        private void Resume()
        {
            Restore();
            Cursor.lockState = gameplayLock;
            Cursor.visible = gameplayCursorVisible;
            escHint.Show();
        }

        private void ExitToMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(config.mainMenuScene))
            {
                Debug.LogWarning($"[Pause] Сцена «{config.mainMenuScene}» не в Build Profiles.", this);
                return;
            }
            // Ввод героини остаётся выключенным до выгрузки сцены (OnDisable вернёт его).
            leaving = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (ShadowTan.Core.Services.Services.TryGet<ShadowTan.Core.Contracts.IGameFlowService>(out var flow)) flow.ReturnToMenu();
            else LoadingCover.LoadScene(config.mainMenuScene, LoadingCover.Kind.Yin, config.loadingConfig);
        }

        private void Restore()
        {
            IsPaused = false;
            if (!leaving) Time.timeScale = timeScaleBefore;
            AudioListener.pause = false;
            ResumeOtherInput();
            navigate.Disable();
            submit.Disable();
            cancel.Disable();
        }

        private void Select(int index, bool instant)
        {
            selected = index;
            continueButton.SetLit(index == 0, instant);
            exitButton.SetLit(index == 1, instant);
        }

        private void SuspendOtherInput()
        {
            suspended.Clear();
            foreach (var action in InputSystem.ListEnabledActions())
                if (action != pauseAction) suspended.Add(action);
            foreach (var action in suspended) action.Disable();
            navigate.Enable();
            submit.Enable();
            cancel.Enable();
        }

        private void ResumeOtherInput()
        {
            foreach (var action in suspended)
                if (action != null) action.Enable();
            suspended.Clear();
        }
    }
}
