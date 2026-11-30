using ShadowTan.Core.Data;
using ShadowTan.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowTan.UI
{
    [CreateAssetMenu(menuName = "ShadowTan/UI/UI Config", fileName = "UIConfig")]
    public sealed class UIConfig : ScriptableObject
    {
        public VisualTreeAsset mainMenu;
        public StyleSheet activeTheme;
        public Texture2D logo;
        [Tooltip("Горизонтальное затемнение под колонкой меню; генерирует MainMenuBuilder")] public Texture2D leftShade;
        public Font bodyFont;
        public LoadingCoverConfig loadingCover;
        public string firstScene = "Slideshow_Qinglong";
        public bool showInputHints;
        public bool showHitCounter;

        [Header("Локализованные строки (временная таблица до Unity Localization)")]
        public string locale = "ru";
        [Tbd("Временная локализованная таблица и подписи арт-превью; согласовать с автором")]
        public UIString[] strings =
        {
            new UIString("ui.main.continue", "Продолжить", "Continue"),
            new UIString("ui.main.new_game", "Новая игра", "New game"),
            new UIString("ui.main.settings", "Настройки", "Settings"),
            new UIString("ui.main.quit", "Выход", "Quit"),
            new UIString("ui.main.caption", "ЧЕТЫРЕ СЕЗОНА · ОДНА ЗВЕЗДА", "FOUR SEASONS · ONE STAR"),
            new UIString("ui.main.footer", "ПУТЕВОДНАЯ ЗВЕЗДА", "GUIDING STAR"),
            new UIString("ui.main.preview", "Визуальный этап: настройки и сохранения будут подключены после согласования меню.", "Visual preview: settings and saves will be connected after approval."),
            new UIString("ui.common.back", "Назад", "Back")
        };

        [Header("Строки настроек и диалогов")]
        public UIString[] menuStrings =
        {
            new UIString("ui.confirm.overwrite", "Начать заново?", "Start over?"),
            new UIString("ui.confirm.overwrite_body", "Текущий прогресс будет заменён. Настройки и раскладка сохранятся.", "Your current progress will be replaced. Settings and bindings will be kept."),
            new UIString("ui.confirm.reset", "Вернуть настройки по умолчанию?", "Restore defaults?"),
            new UIString("ui.confirm.reset_body", "Громкость, управление, видео и назначения кнопок будут сброшены.", "Audio, controls, video and input bindings will be reset."),
            new UIString("ui.common.yes", "Да", "Yes"),
            new UIString("ui.common.no", "Нет", "No"),
            new UIString("ui.common.ok", "Понятно", "OK"),
            new UIString("ui.common.cancel", "Отмена", "Cancel"),
            new UIString("ui.common.saving", "Сохранение…", "Saving…"),
            new UIString("ui.common.error", "Не удалось выполнить действие", "Could not complete the action"),
            new UIString("ui.common.error_body", "Проверьте доступ к файлам сохранений и повторите попытку. Подробности — в журнале игры.", "Check save-folder permissions and try again. Details are in the game log."),
            new UIString("ui.save.recovered", "Основной файл сохранения повреждён. Доступный прогресс восстановлен из резервной копии; если копии нет, продолжение недоступно.", "The main save is damaged. Available progress was recovered from backup; Continue is unavailable if no backup exists."),
            new UIString("ui.settings.audio", "Звук", "Audio"),
            new UIString("ui.settings.controls", "Управление", "Controls"),
            new UIString("ui.settings.keyboard", "Клавиатура", "Keyboard"),
            new UIString("ui.settings.gamepad", "Геймпад", "Gamepad"),
            new UIString("ui.settings.video", "Видео", "Video"),
            new UIString("ui.settings.master", "Общая громкость", "Master volume"),
            new UIString("ui.settings.music", "Музыка", "Music"),
            new UIString("ui.settings.ambience", "Окружение", "Ambience"),
            new UIString("ui.settings.effects", "Эффекты", "Effects"),
            new UIString("ui.settings.ui", "Интерфейс", "Interface"),
            new UIString("ui.settings.mouse", "Чувствительность мыши", "Mouse sensitivity"),
            new UIString("ui.settings.pad", "Чувствительность стика", "Stick sensitivity"),
            new UIString("ui.settings.invert", "Инверсия вертикального взгляда", "Invert vertical look"),
            new UIString("ui.settings.language", "Язык меню", "Menu language"),
            new UIString("ui.settings.resolution", "Разрешение", "Resolution"),
            new UIString("ui.settings.fullscreen", "Полный экран без рамок", "Borderless fullscreen"),
            new UIString("ui.settings.quality", "Качество графики", "Graphics quality"),
            new UIString("ui.settings.vsync", "Вертикальная синхронизация", "Vertical sync"),
            new UIString("ui.settings.fps", "Ограничение кадров", "Frame-rate limit"),
            new UIString("ui.settings.unlimited", "Без ограничения", "Unlimited"),
            new UIString("ui.settings.aa", "Сглаживание", "Anti-aliasing"),
            new UIString("ui.settings.aa_off", "Выключено", "Off"),
            new UIString("ui.settings.brightness", "Яркость", "Brightness"),
            new UIString("ui.settings.dlss", "DLSS: требуется Windows, NVIDIA RTX и пакет NVIDIA; в этой версии недоступно.", "DLSS requires Windows, NVIDIA RTX and the NVIDIA package; unavailable in this version."),
            new UIString("ui.settings.save", "Сохранить", "Save"),
            new UIString("ui.settings.saved", "Настройки сохранены", "Settings saved"),
            new UIString("ui.settings.apply", "Применить видео", "Apply video"),
            new UIString("ui.settings.keep", "Оставить эти настройки?", "Keep these settings?"),
            new UIString("ui.settings.rollback", "Автоматический возврат через {0} с.", "Automatic rollback in {0} s."),
            new UIString("ui.settings.editor", "В редакторе режим окна и разрешение не меняют Game view. В сборке применяются к окну игры.", "Window mode and resolution do not resize Game view in the Editor. They apply to the game window in a build."),
            new UIString("ui.settings.reset", "По умолчанию", "Restore defaults"),
            new UIString("ui.bind.reset", "Сбросить раскладку", "Reset bindings"),
            new UIString("ui.bind.reset_body", "Сбросить назначения выбранного устройства?", "Reset bindings for the selected device?"),
            new UIString("ui.bind.wait", "Нажмите новую клавишу или кнопку", "Press a new key or button"),
            new UIString("ui.bind.wait_body", "Esc — отмена. Переназначение завершится автоматически по тайм-ауту.", "Esc to cancel. Rebinding also times out automatically."),
            new UIString("ui.bind.saved", "Назначение сохранено", "Binding saved"),
            new UIString("ui.bind.cancelled", "Назначение отменено", "Rebinding cancelled"),
            new UIString("ui.bind.conflict", "Эта кнопка уже занята другим действием в той же раскладке.", "This button is already assigned to another action in the same map."),
            new UIString("ui.bind.failed", "Не удалось изменить назначение", "Could not change the binding"),
            new UIString("ui.bind.unbound", "Не назначено", "Unbound"),
            new UIString("ui.map.Heroine", "Героиня — основное управление", "Heroine — main controls"),
            new UIString("ui.map.Gameplay", "Героиня и пауза — дополнительные сцены", "Heroine and pause — additional scenes"),
            new UIString("ui.map.Player", "Совместимость со старым контроллером", "Legacy controller compatibility"),
            new UIString("ui.input.Move", "Движение", "Move"),
            new UIString("ui.input.Walk", "Шаг", "Walk"),
            new UIString("ui.input.Sprint", "Бег", "Sprint"),
            new UIString("ui.input.Attack", "Удар слева", "Left attack"),
            new UIString("ui.input.AttackRight", "Удар справа", "Right attack"),
            new UIString("ui.input.Roll", "Уклонение", "Dodge"),
            new UIString("ui.input.Dash", "Уклонение", "Dodge"),
            new UIString("ui.input.Grab", "Зацеп", "Grab"),
            new UIString("ui.input.Stab", "Укол", "Stab"),
            new UIString("ui.input.Gesture", "Жест", "Gesture"),
            new UIString("ui.input.Pause", "Пауза", "Pause"),
            new UIString("ui.input.Block", "Блок", "Block"),
            new UIString("ui.input.LockOn", "Захват цели", "Lock on"),
            new UIString("ui.input.Look", "Взгляд", "Look"),
            new UIString("ui.input.LookPad", "Стик взгляда", "Look stick"),
            new UIString("ui.input.up", "вперёд", "forward"),
            new UIString("ui.input.down", "назад", "backward"),
            new UIString("ui.input.left", "влево", "left"),
            new UIString("ui.input.right", "вправо", "right"),
            new UIString("ui.main.hint", "ENTER — ВЫБРАТЬ · ESC — НАЗАД", "ENTER — SELECT · ESC — BACK"),
            new UIString("ui.main.version", "ВЕРСИЯ {0}", "VERSION {0}"),
            new UIString("ui.save.meta", "{0} · {1} · {2}", "{0} · {1} · {2}"),
            new UIString("ui.save.hours", "{0} ч {1:00} мин", "{0} h {1:00} min"),
            new UIString("ui.save.minutes", "{0} мин", "{0} min"),
            new UIString("ui.save.start", "Начало пути", "Beginning"),
            new UIString("ui.season.spring", "Весна", "Spring"),
            new UIString("ui.season.summer", "Лето", "Summer"),
            new UIString("ui.season.autumn", "Осень", "Autumn"),
            new UIString("ui.season.winter", "Зима", "Winter"),
            new UIString("ui.settings.display", "Экран", "Display"),
            new UIString("ui.settings.graphics", "Графика", "Graphics"),
            new UIString("ui.settings.window", "Режим окна", "Window mode"),
            new UIString("ui.window.exclusive", "Полноэкранный", "Fullscreen"),
            new UIString("ui.window.borderless", "Окно без рамок", "Borderless"),
            new UIString("ui.window.windowed", "В окне", "Windowed"),
            new UIString("ui.settings.section.image", "Изображение", "Image"),
            new UIString("ui.settings.section.quality", "Качество", "Quality"),
            new UIString("ui.settings.preset", "Пресет качества", "Quality preset"),
            new UIString("ui.quality.High Fidelity", "Высокое", "High"),
            new UIString("ui.quality.Balanced", "Сбалансированное", "Balanced"),
            new UIString("ui.quality.Performant", "Производительное", "Performance"),
            new UIString("ui.settings.section.scaling", "Разрешение рендера", "Render resolution"),
            new UIString("ui.settings.upscaler", "NVIDIA DLSS", "NVIDIA DLSS"),
            new UIString("ui.upscaler.off", "Выключено", "Off"),
            new UIString("ui.upscaler.dlaa", "DLAA — родное разрешение", "DLAA — native resolution"),
            new UIString("ui.upscaler.quality", "Качество", "Quality"),
            new UIString("ui.upscaler.balanced", "Баланс", "Balanced"),
            new UIString("ui.upscaler.performance", "Производительность", "Performance"),
            new UIString("ui.upscaler.ultra", "Ультрапроизводительность", "Ultra performance"),
            new UIString("ui.settings.dlss_unavailable", "DLSS недоступен на этой системе: нужна видеокарта NVIDIA RTX.", "DLSS is unavailable on this system: an NVIDIA RTX GPU is required."),
            new UIString("ui.settings.dlss_active", "DLSS сам выбирает разрешение рендера и заменяет сглаживание.", "DLSS picks the render resolution and replaces anti-aliasing."),
            new UIString("ui.settings.render_scale", "Масштаб рендера", "Render scale"),
            new UIString("ui.settings.section.textures", "Текстуры", "Textures"),
            new UIString("ui.settings.textures", "Качество текстур", "Texture quality"),
            new UIString("ui.textures.full", "Высокое", "High"),
            new UIString("ui.textures.half", "Среднее", "Medium"),
            new UIString("ui.textures.quarter", "Низкое", "Low"),
            new UIString("ui.settings.anisotropic", "Анизотропная фильтрация", "Anisotropic filtering"),
            new UIString("ui.aniso.off", "Выключена", "Off"),
            new UIString("ui.aniso.per_texture", "По текстурам", "Per texture"),
            new UIString("ui.aniso.forced", "Везде", "Forced"),
            new UIString("ui.settings.section.effects", "Эффекты", "Effects"),
            new UIString("ui.settings.ssao", "Фоновое затенение (SSAO)", "Ambient occlusion (SSAO)"),
            new UIString("ui.settings.ssr", "Экранные отражения (SSR)", "Screen-space reflections"),
            new UIString("ui.settings.ssgi", "Глобальное освещение (SSGI)", "Global illumination (SSGI)"),
            new UIString("ui.settings.contact_shadows", "Контактные тени", "Contact shadows"),
            new UIString("ui.settings.volumetrics", "Объёмный свет и туман", "Volumetric light and fog"),
            new UIString("ui.settings.clouds", "Объёмные облака", "Volumetric clouds"),
            new UIString("ui.settings.bloom", "Свечение (Bloom)", "Bloom"),
            new UIString("ui.settings.motion_blur", "Размытие в движении", "Motion blur"),
            new UIString("ui.settings.dof", "Глубина резкости", "Depth of field"),
            new UIString("ui.settings.effects_note", "Переключатели только выключают эффекты: то, чего нет в выбранном пресете, они не включат.", "These switches only turn effects off: they cannot enable what the selected preset lacks.")
        };

        [Header("Панели настроек и подтверждения")]
        [Tbd] public float settingsWidth = 1180f;
        [Tbd] public float settingsHeightPercent = 84f;
        [Tbd] public float settingsPadding = 36f;
        [Tbd] public float settingsHeadingSize = 32f;
        [Tbd] public float fieldHeight = 54f;
        [Tbd] public float fieldLabelWidth = 400f;
        [Tbd] public float tabFontSize = 20f;
        [Tbd] public float tabHeight = 48f;
        [Tbd] public float videoConfirmSeconds = 15f;
        [Tbd] public float cancelDebounceSeconds = 0.2f;
        [Tbd] public Color fieldBackground = new Color(0.08f, 0.09f, 0.12f, 1f);
        [Tbd, Tooltip("Затемнение под окном настроек: станция остаётся видна")] public Color overlayBackground = new Color(0.008f, 0.016f, 0.035f, 0.55f);
        [Tbd] public Color cardBackground = new Color(0.016f, 0.024f, 0.045f, 0.985f);
        [Tbd] public Color cardBorder = new Color(0.77f, 0.62f, 0.37f, 0.22f);
        [Tbd] public float settingsTitleSpace = 18f;
        [Tbd] public float rowGap = 2f;
        [Tbd, Tooltip("Сдвиг текста кнопки в фокусе, px")] public float focusShift = 10f;
        [Tbd] public float menuLetterSpacing = 4f;
        [Tbd] public float markerSize = 7f;
        [Tbd] public float cornerSize = 18f;
        [Tbd] public float cornerWidth = 2f;
        [Tbd, Tooltip("Задержка между появлением пунктов меню, с")] public float buttonStagger = 0.09f;
        [Tbd, Tooltip("Ширина затемнения слева, % экрана")] public float leftShadeWidthPercent = 48f;
        [Tbd] public Color leftShadeColor = new Color(0.004f, 0.008f, 0.02f, 0.85f);
        public string[] languageOptions = { "Русский", "English" };
        public string[] antialiasingOptions = { "", "FXAA", "SMAA", "TAA" };

        [Header("Композиция; пиксели при referenceResolution")]
        [Tbd] public Vector2Int referenceResolution = new Vector2Int(1920, 1080);
        [Tbd] public float columnLeftPercent = 10f;
        [Tbd] public float columnWidth = 440f;
        [Tbd] public float logoSize = 230f;
        [Tbd] public float logoBottomSpace = 30f;
        [Tbd] public float buttonHeight = 58f;
        [Tbd] public float buttonGap = 8f;
        [Tbd] public float fontSize = 25f;
        [Tbd] public float captionFontSize = 18f;
        [Tbd] public float footerInset = 46f;
        [Tbd] public float letterSpacing = 3f;
        [Tbd] public Vector2 dividerSize = new Vector2(36f, 1f);
        [Tbd] public Vector2 dividerMargins = new Vector2(24f, 34f);
        [Tbd] public float buttonPadding = 26f;
        [Tbd] public float focusBorderWidth = 2f;
        [Tbd] public float disabledOpacity = 0.45f;
        [Tbd] public float modalWidth = 580f;
        [Tbd] public float modalTextBottomMargin = 32f;
        [Tbd] public float fadeInSeconds = 1.6f;

        [Header("Тема; временные значения до согласования")]
        [Tbd] public Color textColor = new Color(0.88f, 0.86f, 0.81f);
        [Tbd] public Color dimColor = new Color(0.47f, 0.50f, 0.56f);
        [Tbd] public Color accentColor = new Color(0.77f, 0.62f, 0.37f);
        [Tbd] public Color focusFill = new Color(0.77f, 0.62f, 0.37f, 0.07f);
        [Tbd] public Color modalBackground = new Color(0.012f, 0.027f, 0.059f, 0.94f);

        public string Text(string key)
        {
            foreach (var entry in strings)
                if (entry.key == key) return locale == "en" ? entry.en : entry.ru;
            foreach (var entry in menuStrings)
                if (entry.key == key) return locale == "en" ? entry.en : entry.ru;
            return key;
        }
    }
}
