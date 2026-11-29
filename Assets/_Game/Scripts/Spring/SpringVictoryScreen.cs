using System.Collections;
using ShadowTan.Narrative;
using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TanShadow.Spring
{
    // Финал среза вместо перехода в космос: экран «Победа» с временем прохождения, затем меню (титров нет).
    // Появляется, когда игрок после победы дошёл до выхода (возврат пешком — I-8). Всё строится кодом.
    [DisallowMultipleComponent]
    public sealed class SpringVictoryScreen : MonoBehaviour
    {
        [SerializeField] SpringSliceConfig config;
        [SerializeField] SpringRunTimer timer;
        [SerializeField] MotionLabGuardian guardian;

        public bool IsShown { get; private set; }

        Canvas canvas;

        public void Show()
        {
            if (IsShown || !config) return;
            IsShown = true;
            if (timer) timer.Stop();
            if (guardian) guardian.InputEnabled = false;
            StartCoroutine(Run());
        }

        void OnDisable()
        {
            if (canvas) Destroy(canvas.gameObject);
        }

        static bool SubmitPressed()
        {
            var pad = Gamepad.current;
            var keyboard = Keyboard.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame
                || keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                                        || keyboard.spaceKey.wasPressedThisFrame);
        }

        IEnumerator Run()
        {
            Font ru = config.fonts ? config.fonts.RuFont() : null;
            Font zh = config.fonts ? config.fonts.ZhFont() : null;

            var canvasObject = new GameObject("Victory screen");
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var background = NewImage("Background", canvasObject.transform, Color.black);
            Stretch(background.rectTransform);

            var result = NewGroup("Result", canvasObject.transform);
            Label(result.transform, config.titleRu, ru, config.titleFontSize, new Vector2(0f, 150f), Color.white);
            Label(result.transform, config.titleZh, zh, config.bodyFontSize, new Vector2(0f, 60f), new Color(1f, 1f, 1f, .6f));
            string time = SpringRunTimer.Format(timer ? timer.Elapsed : 0f);
            Label(result.transform, config.timeLabelRu + "   " + time, ru, config.bodyFontSize + 8, new Vector2(0f, -70f), Color.white);
            Label(result.transform, config.timeLabelZh, zh, config.bodyFontSize - 14, new Vector2(0f, -125f), new Color(1f, 1f, 1f, .5f));

            var prompt = NewGroup("Prompt", canvasObject.transform);
            Label(prompt.transform, config.promptRu, ru, config.promptFontSize, new Vector2(0f, -330f), new Color(1f, 1f, 1f, .85f));
            prompt.alpha = 0f;

            float opened = Time.unscaledTime;
            while (group.alpha < 1f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / config.victoryFadeInSeconds);
                yield return null;
            }

            // Итог остаётся на экране; через skipLockSeconds проявляется подсказка и можно выйти в меню.
            while (Time.unscaledTime - opened < config.skipLockSeconds) yield return null;
            yield return Fade(prompt, 1f);
            while (Time.unscaledTime - opened < config.autoReturnSeconds && !SubmitPressed())
                yield return null;
            GoToMenu();
        }

        IEnumerator Fade(CanvasGroup group, float target)
        {
            while (!Mathf.Approximately(group.alpha, target))
            {
                group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / .5f);
                yield return null;
            }
        }

        void GoToMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(config.mainMenuScene))
            {
                Debug.LogWarning($"[Victory] Сцена «{config.mainMenuScene}» не в Build Profiles.", this);
                return;
            }
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            LoadingCover.LoadScene(config.mainMenuScene, LoadingCover.Kind.Yin, config.loadingCover);
        }

        static CanvasGroup NewGroup(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            return go.AddComponent<CanvasGroup>();
        }

        static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(Transform parent, string content, Font font, int size, Vector2 position, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1500f, size * 1.6f);
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
