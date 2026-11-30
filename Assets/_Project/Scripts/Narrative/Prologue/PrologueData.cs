using System;
using System.Collections.Generic;
using ShadowTan.Core.Data;
using UnityEngine;

namespace ShadowTan.Narrative
{
    // Одна фраза озвучки: с какой секунды дорожки она звучит, её текст и куда в этот момент смотрит «камера» по картинке.
    [Serializable]
    public sealed class PrologueBeat
    {
        [Tooltip("Секунда начала фразы в дорожке озвучки")] public float time;
        [Tooltip("Новый абзац: прошлый текст гаснет")] public bool newParagraph;
        [TextArea(2, 5)] public string ru;
        [Tooltip("Китайский текст всего абзаца; задаётся у первой фразы абзаца")]
        [TextArea(2, 5)] public string zh;
        [Tooltip("Точка картинки в центре кадра, UV (0,0 — низ слева)")] public Vector2 focus = new Vector2(.5f, .5f);
        [Tooltip("Приближение: 1 — картинка целиком")] public float zoom = 1.05f;
        [Tooltip("Сила свечения звезды")] public float starGlow = .4f;
        [Tooltip("Яркость мерцающих звёзд фона (0 — гаснут)")] public float twinkle = 1f;
        [Tooltip("Течение мазков: 1 — обычное, больше — «хаос»")] public float flow = 1f;
    }

    // Предисловие при запуске игры (сцена 00_Prologue): одна картинка, озвучка, текст RU/ZH по фразам.
    [CreateAssetMenu(menuName = "ShadowTan/Narrative/Prologue", fileName = "Prologue")]
    public sealed class PrologueData : ScriptableObject
    {
        public Texture2D image;
        public AudioClip voice;
        public string nextScene = "01_MainMenu";

        [Header("Заголовок")]
        public string titleRu = "Пророчество Паньгу";
        public string titleZh = "盘古的预言";
        [Tbd] public float titleSeconds = 2.4f;

        public List<PrologueBeat> beats = new List<PrologueBeat>();

        [Header("Тайминги, с")]
        [Tbd] public float fadeInSeconds = 1.6f;
        [Tbd, Tooltip("Озвучка начинается через столько после начала проявления")] public float voiceDelay = .9f;
        [Tbd, Tooltip("Пауза после конца озвучки")] public float holdAfterVoice = 2.6f;
        [Tbd] public float fadeOutSeconds = 1.6f;
        [Tbd] public float sentenceFadeSeconds = .9f;
        [Tbd] public float paragraphFadeSeconds = .7f;
        [Tbd, Tooltip("Плавность движения камеры по картинке (SmoothDamp)")] public float cameraSmoothSeconds = 2.8f;
        [Tbd] public float parameterSmoothSeconds = 1.6f;
        [Tbd, Tooltip("Медленное «дыхание» камеры: амплитуда в UV и период")] public float breatheAmplitude = .006f;
        [Tbd] public float breathePeriod = 11f;

        [Header("Картинка")]
        [Tooltip("Центр Полярной звезды на картинке, UV")] public Vector2 starUV = new Vector2(.496f, .535f);
        public Color starColor = new Color(1f, .93f, .78f);
        [Tbd, Tooltip("Течение мазков, доля UV")] public float flowStrength = .0028f;
        [Tbd, Tooltip("Вихрь вокруг звезды, радианы")] public float swirlStrength = .05f;
        [Tooltip("Мелкие звёзды картинки: xy — UV, z — размер, w — скорость мерцания")]
        public Vector4[] twinkleStars =
        {
            new Vector4(.707f, .944f, .012f, 1.7f), new Vector4(.207f, .594f, .011f, 2.3f), new Vector4(.116f, .181f, .009f, 1.3f),
            new Vector4(.461f, .757f, .006f, 2.9f), new Vector4(.808f, .521f, .006f, 2.1f), new Vector4(.367f, .639f, .005f, 3.4f),
        };

        [Header("Текст")]
        [Tbd] public int ruSize = 34;
        [Tbd] public int zhSize = 24;
        [Tbd] public int titleRuSize = 70;
        [Tbd] public int titleZhSize = 40;
        public Color ruColor = new Color(1f, .93f, .80f);
        public Color zhColor = new Color(.85f, .74f, .52f);
    }
}
