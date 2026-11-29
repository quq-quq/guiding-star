using System.Collections.Generic;
using ShadowTan.Narrative;
using ShadowTan.UI;
using TanShadow.MotionMatchingLab;
using TanShadow.Seasons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TanShadow.Spring
{
    // Цель на входе одной строкой и три подсказки по управлению. Подсказка гаснет, когда игрок сделал это действие
    // (или по таймеру). Текст подстраивается под последнее устройство: клавиатура и мышь или геймпад.
    // Полного обучения нет. Тексты и тайминги — в SpringSliceConfig.
    [DisallowMultipleComponent]
    public sealed class SpringGuidance : MonoBehaviour
    {
        sealed class Line
        {
            public SpringSliceConfig.Hint hint;
            public Text label;
            public CanvasGroup group;
            public bool done;
            public float doneAt = -1f;
        }

        [SerializeField] SpringSliceConfig config;
        [SerializeField] MotionLabGuardian guardian;
        [SerializeField] SpringDragonEncounter encounter;

        readonly List<Line> lines = new List<Line>();
        CanvasGroup root, objective;
        Canvas canvas;
        Text objectiveLabel;
        YinYangCover cover;
        Vector3 startPosition;
        float revealedAt = -1f;
        bool usePad;
        bool sawSlash, sawDive;

        void OnEnable()
        {
            cover = GetComponent<YinYangCover>();
            Build();
        }

        void OnDisable()
        {
            if (canvas) Destroy(canvas.gameObject);
        }

        void Build()
        {
            if (!config) return;
            Font font = config.fonts ? config.fonts.RuFont() : null;

            var canvasObject = new GameObject("Guidance HUD");
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            root = canvasObject.AddComponent<CanvasGroup>();
            root.interactable = false;
            root.blocksRaycasts = false;

            var objectiveObject = new GameObject("Objective", typeof(RectTransform));
            objectiveObject.transform.SetParent(canvasObject.transform, false);
            objective = objectiveObject.AddComponent<CanvasGroup>();
            objective.alpha = 0f;
            var objectiveRect = (RectTransform)objectiveObject.transform;
            objectiveRect.anchorMin = objectiveRect.anchorMax = new Vector2(.5f, 1f);
            objectiveRect.anchoredPosition = new Vector2(0f, -150f);
            objectiveRect.sizeDelta = new Vector2(1500f, 90f);
            objectiveLabel = NewText(objectiveObject.transform, font, config.objectiveFontSize, TextAnchor.MiddleCenter);
            objectiveLabel.text = config.objectiveText;
            Stretch(objectiveLabel.rectTransform);

            float y = 0f;
            for (int i = config.hints.Length - 1; i >= 0; i--)
            {
                var hint = config.hints[i];
                var lineObject = new GameObject("Hint " + hint.id, typeof(RectTransform));
                lineObject.transform.SetParent(canvasObject.transform, false);
                var group = lineObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                var rect = (RectTransform)lineObject.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
                rect.anchoredPosition = new Vector2(70f, 70f + y);
                rect.sizeDelta = new Vector2(1000f, config.hintFontSize * 1.7f);
                y += config.hintFontSize * 1.9f;
                var text = NewText(lineObject.transform, font, config.hintFontSize, TextAnchor.MiddleLeft);
                Stretch(text.rectTransform);
                lines.Add(new Line { hint = hint, label = text, group = group });
            }
            lines.Reverse();
            UpdateLabels();
        }

        static Text NewText(Transform parent, Font font, int size, TextAnchor anchor)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = new Color(1f, 1f, 1f, .95f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (!config || !canvas) return;
            TrackDevice();

            bool covered = LoadingCover.IsCovering || (cover && cover.IsCovering);
            bool hidden = covered || PauseMenu.IsPaused || (encounter && (encounter.IsDefeated || encounter.PlayerCaught));
            root.alpha = Mathf.MoveTowards(root.alpha, hidden ? 0f : 1f, Time.unscaledDeltaTime / .25f);

            if (revealedAt < 0f)
            {
                if (covered) return;
                revealedAt = Time.unscaledTime;
                if (guardian) startPosition = guardian.transform.position;
            }

            float t = Time.unscaledTime - revealedAt;
            float objectiveEnd = config.objectiveDelay + config.objectiveSeconds;
            float objectiveAlpha = Mathf.Clamp01((t - config.objectiveDelay) / config.textFadeSeconds)
                                   * Mathf.Clamp01((objectiveEnd - t) / config.textFadeSeconds);
            objective.alpha = objectiveAlpha;

            if (guardian)
            {
                sawSlash |= guardian.IsSlashing;
                sawDive |= guardian.IsDiving;
            }
            float hintsStart = config.objectiveDelay + config.hintDelay;
            UpdateLabels();
            foreach (var line in lines)
            {
                if (!line.done && IsDone(line.hint.id)) { line.done = true; line.doneAt = Time.unscaledTime; }
                float show = Mathf.Clamp01((t - hintsStart) / config.textFadeSeconds);
                float expire = Mathf.Clamp01((hintsStart + config.hintMaxSeconds - t) / config.textFadeSeconds);
                float finish = line.done ? 1f - Mathf.Clamp01((Time.unscaledTime - line.doneAt) / config.textFadeSeconds) : 1f;
                line.group.alpha = show * expire * finish;
            }
        }

        bool IsDone(string id)
        {
            if (!guardian) return false;
            switch (id)
            {
                case "move": return (guardian.transform.position - startPosition).sqrMagnitude > config.moveDoneMeters * config.moveDoneMeters;
                case "attack": return sawSlash;
                case "dive": return sawDive;
                default: return false;
            }
        }

        void TrackDevice()
        {
            var pad = Gamepad.current;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            bool padUsed = pad != null && (pad.leftStick.ReadValue().sqrMagnitude > .09f || pad.rightStick.ReadValue().sqrMagnitude > .09f
                || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed);
            bool keysUsed = keyboard != null && keyboard.anyKey.isPressed
                || mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.isPressed);
            if (padUsed) usePad = true;
            else if (keysUsed) usePad = false;
        }

        void UpdateLabels()
        {
            foreach (var line in lines)
            {
                string text = usePad ? line.hint.gamepadText : line.hint.keyboardText;
                if (line.label.text != text) line.label.text = text;
            }
        }
    }
}
