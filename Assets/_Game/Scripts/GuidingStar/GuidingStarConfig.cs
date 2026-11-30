using UnityEngine;

namespace TanShadow.GuidingStar
{
    // Все числа звезды-проводника. Подобраны на глаз, не утверждены [Tbd].
    // Размеры звезды и ореолов — в метрах мира (звезда ближе к камере — крупнее), линии и прицела — в пикселях при высоте экрана 1080.
    [CreateAssetMenu(menuName = "Tan Shadow/Guiding Star Config", fileName = "GuidingStarConfig")]
    public sealed class GuidingStarConfig : ScriptableObject
    {
        public Shader shader;

        [Header("Появление и исчезновение, с")]
        public float fadeInSeconds = .45f;
        public float fadeOutSeconds = .22f;

        [Header("Звезда над ладонью")]
        public float hoverHeight = .24f;
        public float bobAmplitude = .022f;
        public float bobSpeed = 1.9f;
        public float starRadius = .105f;
        [Range(.2f, .7f)] public float innerRatio = .42f;
        [Tooltip("Высота грани над плоскостью звезды, доля радиуса")] public float facetDepth = .38f;
        [Tooltip("Медленное вращение в плоскости экрана, град/с")] public float spinSpeed = 14f;
        [Tooltip("Покачивание по горизонтали, град")] public float wobbleAngle = 24f;
        public float wobbleSpeed = .9f;
        [Tooltip("Звезда «вырастает» из точки при появлении: стартовый масштаб")] public float appearScale = .2f;
        [Tooltip("Когда ладонь не поднята: смещение от головы в осях героини (x — вправо, y — вверх, z — вперёд), м")]
        public Vector3 companionOffset = new Vector3(-.32f, .30f, .06f);
        [Tooltip("Без кости головы: высота точки над корнем героини, м")] public float companionFallbackHeight = 1.75f;
        [Tooltip("Плавность перелёта между плечом и ладонью, с")] public float anchorSmoothSeconds = .14f;

        [Header("Цвета (холодный белый)")]
        public Color coreColor = Color.white;
        public Color facetLight = new Color(.97f, .985f, 1f);
        public Color facetShade = new Color(.66f, .80f, .98f);
        public Color glowColor = new Color(.80f, .89f, 1f);
        public Color hazeColor = new Color(.62f, .76f, 1f);

        [Header("Ореолы, множители радиуса звезды")]
        public float innerGlowSize = 1.9f;
        [Range(0f, 1f)] public float innerGlowAlpha = .7f;
        public float auraSize = 4.6f;
        [Range(0f, 1f)] public float auraAlpha = .28f;
        public float hazeSize = 10f;
        [Range(0f, 1f)] public float hazeAlpha = .075f;
        public Vector2 streakSize = new Vector2(16f, .45f);
        [Range(0f, 1f)] public float streakAlpha = .16f;
        public float sparkleSize = 3.4f;
        [Range(0f, 1f)] public float sparkleAlpha = .32f;
        public float sparkleSpin = 9f;

        [Header("Пульс")]
        public float pulsePeriod = 1.9f;
        [Range(0f, .3f)] public float pulseScale = .07f;
        public Vector2 pulseRingSize = new Vector2(1.3f, 6.5f);
        [Range(0f, 1f)] public float pulseRingAlpha = .2f;
        [Tooltip("Вспышка при появлении: размер и длительность")] public float flashSize = 13f;
        [Range(0f, 1f)] public float flashAlpha = .55f;
        public float flashSeconds = .6f;

        [Header("Искры вокруг")]
        public int moteCount = 12;
        public Vector2 moteOrbit = new Vector2(1.6f, 3.4f);
        public float moteSize = .16f;
        [Range(0f, 1f)] public float moteAlpha = .8f;
        public float moteSpeed = .55f;

        [Header("Линия к слабому месту, px")]
        public float lineCoreWidth = 1.7f;
        public float lineGlowWidth = 11f;
        [Range(0f, 1f)] public float lineAlpha = .95f;
        [Range(0f, 1f)] public float lineGlowAlpha = .28f;
        [Tooltip("Линия «прорисовывается» от звезды к цели, с")] public float lineDrawSeconds = .38f;
        [Tooltip("Бегущие по линии импульсы: расстояние между ними и скорость, px и px/с")] public float flowSpacing = 260f;
        public float flowSpeed = 520f;
        [Range(0f, 1f)] public float flowBoost = .55f;
        [Tooltip("Линия начинается у края звезды, доля её радиуса")] public float lineStartOffset = 1.1f;

        [Header("Прицел на слабом месте, px")]
        public float reticleSize = 15f;
        [Range(0f, 1f)] public float reticleAlpha = .9f;
        public float reticlePingSize = 46f;

        [Header("Затемнение мира")]
        [Range(0f, 1f)] public float darkness = .82f;
        [Range(0f, 1f)] public float desaturation = .75f;
        public Color darkTint = new Color(.80f, .87f, 1f);
        [Tooltip("Радиус светлого пятна вокруг звезды, доля высоты экрана")] public float lightRadius = .3f;
        [Range(0f, 1f)] public float lightStrength = .6f;
        [Tooltip("Волна света от звезды по экрану при появлении")] public float waveSeconds = 1.1f;
        public float waveWidth = .09f;
        [Range(0f, 1f)] public float waveStrength = .28f;

        [Header("Звук")]
        public AudioClip appearClip;
        [Range(0f, 1f)] public float appearVolume = .55f;
        public AudioClip humClip;
        [Range(0f, 1f)] public float humVolume = .22f;
    }
}
