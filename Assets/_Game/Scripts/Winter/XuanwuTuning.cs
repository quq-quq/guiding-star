using UnityEngine;

namespace TanShadow.Winter
{
    // Числа боя с Сюаньу (ARCHITECTURE §13.4.10). Всё, что не утверждено GDD, помечено [Tbd].
    // Масштаб — сцены Winter_new 1: героиня (Guardian с motion matching) ≈1,9 м, змея ≈140 м, панцирь ≈230 м в радиусе.
    [CreateAssetMenu(menuName = "Tan Shadow/Winter/Xuanwu Tuning", fileName = "XuanwuTuning")]
    public sealed class XuanwuTuning : ScriptableObject
    {
        [Header("Правило четырёх")]
        [Tooltip("Засчитанных событий всего: 3 по погремушке + 1 в сердце")]
        public int requiredHits = 4;
        [Tooltip("Ударов по погремушке, после которых змея гибнет")]
        public int rattleHitsToKillSnake = 3;

        [Header("Панцирь")]
        [Tooltip("[Tbd] Героиня на панцире, если земля под ней не ниже этой высоты, м")]
        public float shellEntryHeight = 238f;
        [Tooltip("[Tbd] Радиус панциря от центра, м. Змея не выползает дальше")]
        public float shellRadius = 240f;

        [Header("Змея · под снегом")]
        [Tooltip("Расстояние от героини до тела змеи, при котором змея начинает ползти, м")]
        [Min(0f)] public float snakeWakeDistance = 20f;
        [Tooltip("[Tbd] Скорость под снегом, м/с")]
        public float snakeBurrowSpeed = 8f;
        [Tooltip("[Tbd] Самый крутой поворот змеи — дуга такого радиуса, м. Позвонки через ≈8 м, поэтому при 30 м тело гнётся " +
                 "≈15° на сустав и не ломается; разворачивается широкой петлёй")]
        [Min(1f)] public float snakeTurnRadius = 30f;
        [Tooltip("[Tbd] За сколько змея входит в поворот и выходит из него, с: поворот набирается и гаснет плавно")]
        [Min(0.05f)] public float snakeTurnEase = 1.2f;
        [Tooltip("[Tbd] Если змея кружит рядом с героиней (в зоне ныряния) столько секунд и не может подойти на прыжок, " +
                 "прыгает оттуда, где есть, с")]
        [Min(0.5f)] public float strikeOrbitTimeout = 3f;
        [Tooltip("[Tbd] На сколько голова уходит под снег, когда змея ползёт, м")]
        public float headBuryDepth = 3f;
        [Tooltip("[Tbd] Раз в сколько секунд хребет сбрасывает снег, с")]
        public float ridgeShedInterval = 0.35f;

        [Header("Змея · бросок")]
        [Tooltip("[Tbd] Скорость прыжка — во столько раз быстрее ползания (snakeBurrowSpeed); набирается плавно в начале прыжка")]
        [Min(0.1f)] public float strikeLeapSpeedFactor = 2.5f;
        [Tooltip("[Tbd] С какого расстояния до героини голова начинает прыжок из-под снега, м")]
        public float strikeRange = 25f;
        [Tooltip("[Tbd] Ещё на столько дальше strikeRange голова начинает нырять глубже, м")]
        [Min(0f)] public float strikeDiveLead = 25f;
        [Tooltip("[Tbd] На сколько голова уходит под снег перед прыжком, м (обычно headBuryDepth); шея — плавно меньше")]
        [Min(0f)] public float strikeDiveDepth = 9f;
        [Tooltip("[Tbd] За сколько голова плавно уходит на эту глубину, с (змея при этом ползёт дальше)")]
        [Min(0.05f)] public float strikeDiveTime = 1.6f;
        [Tooltip("[Tbd] Угол челюсти в броске, °: 0 — как в модели, меньше нуля — шире (предел рига −18)")]
        [Range(-18f, 32f)] public float strikeJawAngle = -18f;
        [Tooltip("[Tbd] Высота центра головы над снегом в верхней точке прыжка, м. При 6 м подбородок касается снега, " +
                 "при 10 м он ≈4 м над снегом — около двух ростов героини")]
        public float strikeRise = 10f;
        [Tooltip("[Tbd] На сколько за героиней голова снова уходит под снег, м")]
        public float strikeOvershoot = 10f;
        [Tooltip("[Tbd] Героиня ближе этого к траектории головы, пока та летит вниз, — укус, м")]
        public float strikeLethalRadius = 2f;

        [Header("Змея · бугры")]
        [Tooltip("[Tbd] Ширина коллайдера бугра поперёк тела, м: героиня не проходит сквозь бугры, пока змея жива")]
        [Min(0.1f)] public float ridgeColliderWidth = 4f;
        [Tooltip("[Tbd] Высота коллайдера бугра над снегом, м (бугры торчат на 3–8,6 м)")]
        [Min(0.1f)] public float ridgeColliderHeight = 6f;

        [Header("Змея · проход мимо и хвост")]
        [Tooltip("[Tbd] Скорость, с которой тело проходит мимо после броска, м/с")]
        public float passBySpeed = 24f;
        [Tooltip("[Tbd] За сколько змея переходит со скорости прыжка на passBySpeed, с")]
        [Min(0.05f)] public float passByRampTime = 1.5f;
        [Tooltip("[Tbd] Окно, пока хвост с погремушкой над снегом, с")]
        public float tailExposedWindow = 3.5f;
        [Tooltip("[Tbd] На сколько хвост поднимается над снегом, м")]
        public float tailRaise = 3f;
        [Tooltip("[Tbd] Сколько суставов хвоста поднимается")]
        public int tailJoints = 5;
        [Tooltip("[Tbd] Пауза после засчитанного удара, прежде чем змея снова нападает, с")]
        public float rattleHitRecover = 1.2f;
        [Tooltip("[Tbd] Змея принимает позу гибели, с")]
        public float snakeDeathPoseTime = 3f;

        [Header("Сердце: жёсткий красный с самого начала уровня")]
        [Tooltip("[Tbd] Цвет свечения сердца")]
        public Color heartColor = new Color(1f, 0.02f, 0.03f);
        [Tooltip("[Tbd] Яркость самой модели сердца, нит. Подобрано на глаз в Winter_new 1: 1200 — насыщенный красный " +
                 "с ореолом; от ~5000 цвет выгорает в белый, а ореол красит весь кадр")]
        [Min(0f)] public float heartEmissionNits = 1200f;
        [Tooltip("[Tbd] Яркость прозрачной оболочки свечения поверх сердца (0–8)")]
        [Range(0f, 8f)] public float heartGlow = 8f;
        [Tooltip("[Tbd] Глубина пульса свечения после пробуждения черепахи (0 — ровное); до него сердце горит ровно")]
        [Range(0f, 1f)] public float heartAwakePulse = 0.15f;
        [Tooltip("[Tbd] Красный свет от сердца, лм. Солнце в сцене 100 000 лк, поэтому красный отсвет на снегу и на героине " +
                 "у сердца заметен только от десятков миллионов люмен")]
        [Min(0f)] public float heartLightLumens = 30000000f;
        [Tooltip("[Tbd] Дальность красного света от сердца, м")]
        [Min(1f)] public float heartLightRange = 90f;
        [Tooltip("[Tbd] Пока змея жива, героиню ближе этого к сердцу отбрасывает назад, м (от поверхности сердца)")]
        [Min(0f)] public float heartRepelDistance = 3f;
        [Tooltip("[Tbd] Скорость отбрасывания от сердца в начале, м/с; дальше плавно гаснет")]
        [Min(0f)] public float heartRepelSpeed = 16f;
        [Tooltip("[Tbd] Сколько длится отбрасывание (управление в это время выключено), с")]
        [Min(0.05f)] public float heartRepelTime = 0.5f;

        [Header("Удар героини")]
        [Tooltip("[Tbd] Дальность удара от груди героини до цели, м")]
        public float swordReach = 4f;
        [Tooltip("[Tbd] Цель в пределах этого угла от взгляда героини, °")]
        public float swordAngle = 75f;

        [Header("Черепаха")]
        [Tooltip("[Tbd] Рёв после гибели змеи, с")]
        public float roarDuration = 2.5f;
        [Tooltip("[Tbd] Панцирь неподвижен, с")]
        public float calmDuration = 4f;
        [Tooltip("[Tbd] Предупреждение перед раскачиванием, с")]
        public float rockTelegraphLead = 1.5f;
        [Tooltip("[Tbd] Раскачивание, с")]
        public float rockDuration = 3f;
        [Tooltip("[Tbd] Ускорение соскальзывания, м/с²")]
        public float slideForce = 12f;
        [Tooltip("[Tbd] Предельная скорость соскальзывания, м/с")]
        public float slideMaxSpeed = 18f;
        [Tooltip("[Tbd] Доля толчка поперёк склона (раскачивание из стороны в сторону)")]
        [Range(0, 1)] public float rockSideways = 0.35f;
        [Tooltip("Дальность зацепа от груди героини до поверхности шипа, м")]
        public float ridgeGrabRadius = 1.25f;

        [Header("Смерть и обзор")]
        [Tooltip("[Tbd] Падение с такой высоты смертельно (ущелья, обрывы, край панциря), м")]
        public float fallKillHeight = 8f;
        [Tooltip("[Tbd] Во время боя падение с панциря смертельно уже с этой высоты, м (стояла на панцире и сорвалась вниз)")]
        public float shellFallKillHeight = 2f;
        [Tooltip("[Tbd] Во время боя героиня съехала с панциря, если земля под ней ниже shellEntryHeight на столько, м " +
                 "(панцирь — пологий купол: соскользнуть с него можно и не отрываясь от земли)")]
        [Min(0f)] public float shellLeaveDepth = 10f;
        [Tooltip("[Tbd] Сила импульса камеры: рёв, раскачивание, бросок")]
        public float roarShake = 1.5f;
        public float rockShake = 0.8f;
        public float strikeShake = 0.5f;

        [Header("Погода")]
        [Tooltip("[Tbd] За сколько туман сменяется метелью, с")]
        public float blizzardFade = 3f;
    }
}
