using UnityEngine;
using UnityEngine.UI;

namespace ShadowTan.UI
{
    // Строки настроек на экране паузы: громкость, чувствительность камеры, полный экран.
    // Подключается к PauseMenu необязательно: в сценах без неё пауза работает как раньше.
    // Управление: стрелка вниз из кнопок — к настройкам, влево/вправо — изменить, A/Enter — переключить полный экран,
    // стрелка вверх с первой строки — обратно к кнопкам.
    public sealed class PauseSettingsPanel : MonoBehaviour
    {
        const int VolumeRow = 0, SensitivityRow = 1, FullScreenRow = 2, RowCount = 3;

        sealed class Row
        {
            public Image highlight, fill;
            public Text labelRu, labelZh, value;
        }

        [SerializeField] private PauseSettingsConfig config;

        private PauseConfig pause;
        private readonly Row[] rows = new Row[RowCount];
        private RectTransform fillRectVolume, fillRectSensitivity;
        private int focus = -1;
        private int lastVertical, lastHorizontal;
        private float nextRepeat;
        private bool built;

        public bool HasFocus => focus >= 0;

        public void Setup(PauseConfig pauseConfig, Transform parent)
        {
            if (built || config == null) return;
            built = true;
            pause = pauseConfig;
            PauseSettings.Initialize(config);

            Font ru = pause.fonts.RuFont(), zh = pause.fonts.ZhFont();
            var container = new GameObject("Settings", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            var rect = (RectTransform)container.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = config.position;
            rect.sizeDelta = new Vector2(config.rowWidth, 10f);

            float pitch = config.rowHeight + config.rowSpacing;
            for (int i = 0; i < RowCount; i++)
            {
                var row = new Row();
                rows[i] = row;
                var root = NewChild<RectTransform>("Row " + i, container.transform);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
                root.sizeDelta = new Vector2(config.rowWidth, config.rowHeight);
                root.anchoredPosition = new Vector2(0f, ((RowCount - 1) * 0.5f - i) * pitch);

                row.highlight = NewChild<Image>("Highlight", root);
                row.highlight.raycastTarget = false;
                Stretch(row.highlight.rectTransform);

                string labelRu = i == VolumeRow ? config.volumeRu : i == SensitivityRow ? config.sensitivityRu : config.fullScreenRu;
                string labelZh = i == VolumeRow ? config.volumeZh : i == SensitivityRow ? config.sensitivityZh : config.fullScreenZh;
                row.labelRu = Label(root, labelRu, ru, config.labelSize, TextAnchor.MiddleLeft, new Vector2(-config.rowWidth * 0.5f + 40f, 14f), config.labelWidth);
                row.labelZh = Label(root, labelZh, zh, config.secondarySize, TextAnchor.MiddleLeft, new Vector2(-config.rowWidth * 0.5f + 40f, -24f), config.labelWidth);
                row.value = Label(root, "", ru, config.valueSize, TextAnchor.MiddleRight, new Vector2(config.rowWidth * 0.5f - 40f, 0f), config.valueWidth);

                if (i != FullScreenRow)
                {
                    var track = NewChild<Image>("Track", root);
                    track.raycastTarget = false;
                    track.color = config.barTrack;
                    var trackRect = track.rectTransform;
                    trackRect.anchorMin = trackRect.anchorMax = new Vector2(0.5f, 0.5f);
                    trackRect.sizeDelta = new Vector2(config.barWidth, config.barHeight);
                    trackRect.anchoredPosition = new Vector2(config.barCenterX, 0f);

                    row.fill = NewChild<Image>("Fill", trackRect);
                    row.fill.raycastTarget = false;
                    row.fill.color = config.barFill;
                    var fillRect = row.fill.rectTransform;
                    fillRect.anchorMin = Vector2.zero;
                    fillRect.anchorMax = new Vector2(0f, 1f);
                    fillRect.pivot = new Vector2(0f, 0.5f);
                    fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
                    if (i == VolumeRow) fillRectVolume = fillRect; else fillRectSensitivity = fillRect;
                }
            }
            Refresh();
        }

        // Вызывается при открытии паузы.
        public void OnPaused()
        {
            focus = -1;
            lastVertical = lastHorizontal = 0;
            Refresh();
        }

        // Возвращает true, пока фокус на настройках: тогда PauseMenu не трогает выбор кнопок и подтверждение.
        public bool Tick(Vector2 navigate, bool submitPressed)
        {
            if (!built) return false;
            float now = Time.unscaledTime;

            int vertical = navigate.y < -0.5f ? 1 : navigate.y > 0.5f ? -1 : 0;   // 1 — вниз по экрану
            if (vertical != 0 && vertical != lastVertical) focus = Mathf.Clamp(focus + vertical, -1, RowCount - 1);
            lastVertical = vertical;

            int horizontal = navigate.x > 0.5f ? 1 : navigate.x < -0.5f ? -1 : 0;
            if (focus >= 0 && horizontal != 0 && (horizontal != lastHorizontal || now >= nextRepeat))
            {
                Adjust(horizontal);
                nextRepeat = now + (horizontal != lastHorizontal ? config.repeatDelay : config.repeatInterval);
            }
            lastHorizontal = horizontal;

            if (focus == FullScreenRow && submitPressed) Adjust(1);
            Refresh();
            return focus >= 0;
        }

        private void Adjust(int direction)
        {
            switch (focus)
            {
                case VolumeRow:
                    PauseSettings.SetVolume(Mathf.Round((PauseSettings.MasterVolume + direction * config.volumeStep) / config.volumeStep) * config.volumeStep);
                    break;
                case SensitivityRow:
                    PauseSettings.SetSensitivity(Mathf.Clamp(
                        Mathf.Round((PauseSettings.LookSensitivity + direction * config.sensitivityStep) / config.sensitivityStep) * config.sensitivityStep,
                        config.minSensitivity, config.maxSensitivity));
                    break;
                case FullScreenRow:
                    PauseSettings.SetFullScreen(!PauseSettings.FullScreen);
                    break;
            }
        }

        private void Refresh()
        {
            if (!built) return;
            float volume = PauseSettings.MasterVolume;
            float sensitivity = Mathf.InverseLerp(config.minSensitivity, config.maxSensitivity, PauseSettings.LookSensitivity);
            rows[VolumeRow].value.text = Mathf.RoundToInt(volume * 100f) + "%";
            rows[SensitivityRow].value.text = PauseSettings.LookSensitivity.ToString("0.0");
            rows[FullScreenRow].value.text = PauseSettings.FullScreen ? config.onRu : config.offRu;
            SetFill(fillRectVolume, volume);
            SetFill(fillRectSensitivity, sensitivity);

            for (int i = 0; i < RowCount; i++)
            {
                bool lit = i == focus;
                var row = rows[i];
                row.highlight.color = lit ? config.rowLit : Color.clear;
                row.labelRu.color = row.value.color = lit ? pause.litText : pause.dimText;
                row.labelZh.color = lit ? pause.litSecondary : pause.dimSecondary;
            }
        }

        private static void SetFill(RectTransform fill, float amount)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
        }

        private static Text Label(Transform parent, string text, Font font, int size, TextAnchor anchor, Vector2 position, float width)
        {
            var label = NewChild<Text>("Text", parent);
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.alignment = anchor;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position + new Vector2(anchor == TextAnchor.MiddleLeft ? width * 0.5f : anchor == TextAnchor.MiddleRight ? -width * 0.5f : 0f, 0f);
            rect.sizeDelta = new Vector2(width, size * 1.5f);
            return label;
        }

        private static T NewChild<T>(string name, Transform parent) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return typeof(T) == typeof(RectTransform) ? (T)(Component)go.transform : go.AddComponent<T>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
