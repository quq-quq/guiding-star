using System;
using ShadowTan.Narrative;
using UnityEngine;

namespace TanShadow.Spring
{
    // Все числа и тексты вертикального среза весны (джем, 48 часов): цель и подсказки, фидбек боя, звук, финал.
    // Значения по умолчанию совпадают с теми, что раньше были зашиты в SpringDragonEncounter.
    // [Tbd] — не утверждено автором, подобрано на глаз.
    [CreateAssetMenu(menuName = "ShadowTan/Spring/Slice config", fileName = "SpringSliceConfig")]
    public sealed class SpringSliceConfig : ScriptableObject
    {
        [Serializable]
        public struct Hint
        {
            [Tooltip("move / attack / dive — по этому ключу подсказка гаснет, когда игрок это сделал")]
            public string id;
            public string keyboardText;
            public string gamepadText;
        }

        [Header("Цель и подсказки (первая минута)")]
        public string objectiveText = "Убей Цинлуна — 4 попадания";
        [Min(0)] public float objectiveDelay = 1.2f;
        [Min(1)] public float objectiveSeconds = 7f;
        [Min(.1f)] public float textFadeSeconds = .6f;
        [Min(0)] public float hintDelay = 2f;
        [Tooltip("Через сколько подсказка гаснет сама, даже если действие не сделано, с")]
        [Min(5)] public float hintMaxSeconds = 45f;
        [Tooltip("Сколько метров нужно пройти, чтобы подсказка про движение погасла")]
        [Min(.5f)] public float moveDoneMeters = 2.5f;
        public int objectiveFontSize = 46;
        public int hintFontSize = 30;
        public Hint[] hints =
        {
            new Hint { id = "move", keyboardText = "Движение — WASD, камера — мышь", gamepadText = "Движение — левый стик, камера — правый стик" },
            new Hint { id = "attack", keyboardText = "Удар — левая кнопка мыши", gamepadText = "Удар — A" },
            new Hint { id = "dive", keyboardText = "Нырок — пробел", gamepadText = "Нырок — B" },
        };

        [Header("Бой: остановка кадра, тряска, вспышка")]
        [Tooltip("Остановка времени на засчитанном попадании, с (60–80 мс)")]
        [Range(.06f, .08f)] public float hitstopCounted = .08f;
        [Tooltip("Остановка времени на ударе без прогресса, с (60–80 мс)")]
        [Range(.06f, .08f)] public float hitstopOther = .06f;
        [Tooltip("Размах тряски камеры при amount = 1, м")]
        public float shakeAmplitude = .09f;
        [Tooltip("Тряска от нарастающего обнаружения (камера, а не шкала — I-13)")]
        public float shakeFromAwareness = .55f;
        public float shakeHit = .28f;
        public float shakeCounted = .5f;
        public float shakeFinal = .9f;
        public float shakeDragonReturn = .53f;
        public float shakePearlPush = .19f;
        [Tooltip("Как быстро спадает импульс тряски, 1/с")]
        public float shakeDecayPerSecond = .85f;
        [Range(0, 1)] public float flashCounted = .28f;
        [Range(0, 1)] public float flashFinal = .8f;
        [Min(.05f)] public float flashSeconds = .18f;
        public Color flashColor = new Color(1f, .93f, .78f);
        public AudioClip swingClip;
        [Range(0, 1)] public float swingVolume = .45f;
        public AudioClip hitLayerClip;
        [Range(0, 1)] public float hitLayerVolume = .55f;

        [Header("Обнаружение и бросок дракона")]
        [Tooltip("Громкость шипения дракона при полной шкале обнаружения")]
        [Range(0, 1)] public float dangerHissVolume = .28f;
        [Tooltip("Красные края экрана при полном обнаружении. Не шкала: просто потемнение по краям (0 — выключено)")]
        [Range(0, 1)] public float awarenessVignette = .3f;
        [Min(.1f)] public float lungeFlashSeconds = .9f;

        [Header("Громкости эффектов (общий множитель × кью)")]
        [Range(0, 2)] public float sfxMaster = 1f;
        public float wingRushVolume = .68f;
        public float lungeVolume = .88f;
        public float finalImpactVolume = .72f;
        public float pearlImpactVolume = .58f;
        public float pearlCrackVolume = .83f;

        [Header("Эмбиенс и музыка [Tbd] — заглушки: музыки и весеннего эмбиенса в репозитории нет")]
        public AudioClip windClip;
        [Range(0, 1)] public float windVolume = .2f;
        [Range(0, 1)] public float waterVolume = .05f;
        public AudioClip[] birdClips;
        [Range(0, 1)] public float birdVolume = .3f;
        [Min(1)] public float birdMinInterval = 14f;
        [Min(1)] public float birdMaxInterval = 30f;
        [Range(0, 1)] public float musicVolume = .1f;
        [Tooltip("Насколько музыка и эмбиенс приглушаются при полном обнаружении (0 — не приглушаются)")]
        [Range(0, 1)] public float duckAtFullAwareness = .7f;
        [Min(.5f)] public float ambienceFadeInSeconds = 4f;
        public float[] musicNotes = { 220f, 261.63f, 293.66f, 329.63f, 392f, 440f, 523.25f };
        [Min(1)] public float musicNoteSeconds = 5f;
        public float musicNoteDecay = 1.1f;
        [Min(.5f)] public float musicMinGap = 3.5f;
        [Min(.5f)] public float musicMaxGap = 7f;

        [Header("Финал: экран «Победа» (без титров)")]
        public string titleRu = "Победа";
        public string titleZh = "胜利";
        public string timeLabelRu = "Время прохождения";
        public string timeLabelZh = "通关时间";
        public string promptRu = "Нажми A или Enter — в меню";
        [Min(.2f)] public float victoryFadeInSeconds = 1.5f;
        [Tooltip("Через сколько после появления экрана можно выйти в меню, с; тогда же проявляется подсказка")]
        [Min(0)] public float skipLockSeconds = 3f;
        [Tooltip("Через сколько после появления экрана он сам уходит в меню, с")]
        [Min(1)] public float autoReturnSeconds = 20f;
        public int titleFontSize = 96;
        public int bodyFontSize = 40;
        public int promptFontSize = 32;

        [Header("Переходы")]
        public SlideshowConfig fonts;
        public LoadingCoverConfig loadingCover;
        public string mainMenuScene = "01_MainMenu";
    }
}
