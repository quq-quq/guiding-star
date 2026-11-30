using ShadowTan.Core.Data;
using ShadowTan.Narrative;
using UnityEngine;

namespace ShadowTan.UI
{
    // Настройки паузы: тексты, цвета, тайминги, затемнение. Шрифты берутся из настроек слайд-шоу.
    [CreateAssetMenu(menuName = "ShadowTan/UI/Pause Config", fileName = "PauseConfig")]
    public sealed class PauseConfig : ScriptableObject
    {
        [Header("Ссылки")]
        [Tooltip("Отсюда берутся шрифты RU и ZH — те же, что у слайд-шоу и меню.")]
        public SlideshowConfig fonts;
        public LoadingCoverConfig loadingConfig;
        [Tooltip("Сцена главного меню (должна быть в Build Profiles).")]
        public string mainMenuScene = "01_MainMenu";

        [Header("Тексты")]
        public string hintRu = "Пауза";
        public string hintZh = "暂停";
        public string continueRu = "Продолжить";
        public string continueZh = "继续";
        public string exitRu = "Выйти";
        public string exitZh = "退出";

        [Tooltip("Подписи к стрелкам схемы управления, по порядку: Q, E, A, нижняя левая клавиша, пробел, ЛКМ, ПКМ.")]
        public ControlLabel[] controlLabels =
        {
            new ControlLabel("Звезда", "星辰"),
            new ControlLabel("Подсказка", "提示"),
            new ControlLabel("Передвижение", "移动"),
            new ControlLabel("Ускорение", "加速"),
            new ControlLabel("Рывок", "冲刺"),
            new ControlLabel("Удар", "攻击"),
            new ControlLabel("Ухватиться", "抓住"),
        };

        [Header("Цвета текста")]
        public Color litText = Color.white;
        public Color litSecondary = new Color(0.6f, 0.6f, 0.6f);
        public Color dimText = new Color(0.45f, 0.45f, 0.45f);
        public Color dimSecondary = new Color(0.28f, 0.28f, 0.28f);

        [Header("Клавиша Esc в углу, секунды")]
        [Tooltip("Светящаяся клавиша плавно гаснет до тёмной (прожатие).")]
        [Tbd, Min(0f)] public float escPressSeconds = 0.12f;
        [Tbd, Min(0f)] public float escHoldSeconds = 0.08f;
        [Tooltip("Клавиша снова загорается.")]
        [Tbd, Min(0f)] public float escReleaseSeconds = 0.15f;
        [Tooltip("После прожатия подсказка целиком плавно исчезает.")]
        [Tbd, Min(0f)] public float hintHideSeconds = 0.35f;
        [Tooltip("После снятия паузы подсказка плавно возвращается.")]
        [Tbd, Min(0f)] public float hintShowSeconds = 0.35f;

        [Header("Экран паузы")]
        [Tooltip("Непрозрачность чёрного слоя. UI смешивается в линейном цвете, поэтому до ~0.6 затемнение почти не видно, а к 0.9 экран уже почти чёрный.")]
        [Tbd, Range(0f, 1f)] public float dimAlpha = 0.8f;
        [Tbd, Min(0f)] public float panelFadeSeconds = 0.3f;
        [Tooltip("Смена выбранной кнопки.")]
        [Tbd, Min(0f)] public float selectSeconds = 0.15f;
        [Tooltip("Глушить весь звук на паузе (AudioListener.pause).")]
        public bool pauseAudio = true;
    }
}
