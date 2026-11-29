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
        [Tooltip("[Tbd] Как быстро голова поворачивает под снегом, °/с")]
        public float snakeTurnRate = 70f;
        [Tooltip("[Tbd] На сколько голова уходит под снег, когда змея ползёт, м")]
        public float headBuryDepth = 3f;
        [Tooltip("[Tbd] Раз в сколько секунд хребет сбрасывает снег, с")]
        public float ridgeShedInterval = 0.35f;

        [Header("Змея · бросок")]
        [Tooltip("[Tbd] С какого расстояния до героини голова начинает бросок, м")]
        public float strikeRange = 18f;
        [Tooltip("[Tbd] Предупреждение: голова выныривает и целится, с")]
        public float strikeTelegraph = 0.8f;
        [Tooltip("[Tbd] Траектория фиксируется за столько до конца предупреждения, с")]
        public float strikeCommitTime = 0.4f;
        [Tooltip("[Tbd] Сам бросок, с")]
        public float strikeCutTime = 0.55f;
        [Tooltip("[Tbd] На сколько голова поднимается над снегом перед броском, м")]
        public float strikeRise = 6f;
        [Tooltip("[Tbd] Насколько бросок пролетает дальше точки прицела, м")]
        public float strikeOvershoot = 10f;
        [Tooltip("[Tbd] Героиня ближе этого к траектории пасти в конце броска — укус, м")]
        public float strikeLethalRadius = 2f;

        [Header("Змея · проход мимо и хвост")]
        [Tooltip("[Tbd] Скорость, с которой тело проходит мимо после броска, м/с")]
        public float passBySpeed = 24f;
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
        [Tooltip("[Tbd] Сила импульса камеры: рёв, раскачивание, бросок")]
        public float roarShake = 1.5f;
        public float rockShake = 0.8f;
        public float strikeShake = 0.5f;

        [Header("Погода")]
        [Tooltip("[Tbd] За сколько туман сменяется метелью, с")]
        public float blizzardFade = 3f;
    }
}
