using ShadowTan.Core.Data;
using UnityEngine;

namespace ShadowTan.UI
{
    // Настройки на экране паузы: диапазоны, шаги, подписи, размеры. Значения не утверждены.
    [CreateAssetMenu(menuName = "ShadowTan/UI/Pause Settings Config", fileName = "PauseSettingsConfig")]
    public sealed class PauseSettingsConfig : ScriptableObject
    {
        [Header("Громкость")]
        public string volumeRu = "Громкость";
        public string volumeZh = "音量";
        [Tbd, Range(0f, 1f)] public float defaultVolume = 0.8f;
        [Tbd, Range(0.01f, 0.25f)] public float volumeStep = 0.05f;

        [Header("Чувствительность камеры")]
        public string sensitivityRu = "Чувствительность";
        public string sensitivityZh = "灵敏度";
        [Tbd, Min(0.05f)] public float defaultSensitivity = 1f;
        [Tbd, Min(0.05f)] public float minSensitivity = 0.3f;
        [Tbd, Min(0.1f)] public float maxSensitivity = 2f;
        [Tbd, Range(0.01f, 0.5f)] public float sensitivityStep = 0.1f;

        [Header("Полный экран")]
        public string fullScreenRu = "Полный экран";
        public string fullScreenZh = "全屏";
        public string onRu = "Вкл";
        public string offRu = "Выкл";

        [Header("Ввод")]
        [Tooltip("Через сколько после первого нажатия начинается повтор при удержании стрелки, с")]
        [Min(0f)] public float repeatDelay = 0.35f;
        [Tooltip("Интервал повтора при удержании, с")]
        [Min(0.02f)] public float repeatInterval = 0.08f;

        [Header("Раскладка (пиксели эталонного экрана 1920×1080)")]
        public Vector2 position = new Vector2(0f, 60f);
        public float rowWidth = 900f;
        public float rowHeight = 96f;
        public float rowSpacing = 16f;
        public int labelSize = 38;
        public int secondarySize = 22;
        public int valueSize = 34;
        public float labelWidth = 340f;
        public float barWidth = 300f;
        public float barHeight = 10f;
        [Tooltip("Центр полосы относительно центра строки")]
        public float barCenterX = 100f;
        public float valueWidth = 130f;
        public Color rowLit = new Color(1f, 1f, 1f, 0.12f);
        public Color barFill = new Color(1f, 1f, 1f, 0.9f);
        public Color barTrack = new Color(1f, 1f, 1f, 0.2f);
    }
}
