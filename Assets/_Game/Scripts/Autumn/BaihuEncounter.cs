using System;
using System.Collections;
using TanShadow.Seasons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Autumn
{
    public enum BaihuState
    {
        Dormant,      // начало тропы, нападений нет
        Hidden,       // тигр скрыт, ждёт следующего появления
        Rustle,       // шевелится трава и бамбук, тигра не видно
        Eyes,         // из травы смотрят глаза, растёт агрессия
        Gong,         // агрессия дошла до предела: гонг, через миг прыжок
        Pounce,       // прыжок: тело видно целиком
        Withdraw,     // отпугнут на тропе: морда уходит обратно в бамбук
        Knocked,      // ударился о столб: падает на бок, встаёт, бродит
        Retreat,      // прыжок обратно в лес после столба или промаха
        Stunned,      // четвёртый удар о столб: упал и лежит
        MonumentFall, // столб падает на тигра
        Defeated,     // мир серый, испытание пройдено
        HeroDown      // героиня погибла, идёт чёрная инь
    }

    public enum BaihuZone { Trail, Arena }

    // Испытание Байху. Отвечает только за тигра, столб и исход. Героиню видит через HeroBridge,
    // звук и обратную связь отдаёт событиями — их слушают BaihuSounds и BaihuFeedback.
    [DefaultExecutionOrder(160)]
    public sealed class BaihuEncounter : MonoBehaviour
    {
        [Header("Данные")]
        public BaihuTuning tuning;

        [Header("Героиня")]
        public HeroBridge hero;
        [Tooltip("Точка возрождения после чёрной инь (начало осени)")]
        public Transform heroSpawn;

        [Header("Геометрия уровня")]
        [Tooltip("Когда героиня проходит этот маркер по оси тропы (Z), начинается охота. Начало тропы — без нападений")]
        public Transform trailActivation;
        [Tooltip("Центр круглой арены")]
        public Transform arenaCenter;
        [Tooltip("Радиус песчаной арены до кромки травы, м")]
        public float arenaRadius = 36f;
        [Tooltip("Угол входа с тропы на арену (от центра, ° в плоскости XZ, 0 = +X, 90 = +Z). Здесь тигр не появляется")]
        public float arenaEntranceAngle = -90f;

        [Header("Объекты")]
        [Tooltip("Модель тигра. Видна только в прыжке, после удара о столб и в прыжке обратно в лес")]
        public Transform tigerBody;
        [Tooltip("Поправка поворота модели, если её «вперёд» не совпадает с +Z, °")]
        public float tigerBodyYawOffset;
        [Tooltip("Скелетная модель с клипами. Пусто — тело-болванка, наклон и падение на бок делает код")]
        public BaihuBody body;
        [Tooltip("Часть морды с глазами, выглядывающая из травы")]
        public BaihuPeek peek;
        public BaihuMonument monument;
        public YinYangCover cover;
        public DeadWorld world;
        [SerializeField] bool eyesOnlyInEyesPhase;
        [SerializeField] bool continuousTiger;
        [SerializeField] LayerMask bambooEdgeMask;
        [SerializeField] LayerMask ambushGroundMask;
        [Tooltip("Seconds to show the monument landing before the victory cover. Zero keeps the original cut.")]
        [SerializeField, Min(0f)] float monumentLandingReveal;

        [Header("Отладка")]
        [Tooltip("Показывать состояние тигра в углу экрана (F3 — переключить). Только редактор и dev-сборка")]
        public bool showDebug = true;

        // --- События для звука, VFX и обратной связи ---
        public event Action<BaihuState> StateChanged;
        public event Action<Vector3> Rustled;
        public event Action<Vector3> EyesShown;
        public event Action EyesHidden;
        public event Action<int, int> SwingCounted;          // засчитано, нужно
        public event Action<Vector3> Scared;
        public event Action<Vector3> GongStruck;
        public event Action<Vector3> Pounced;
        public event Action<int, int, Vector3> MonumentHit;   // ударов, нужно, точка
        public event Action<Vector3> PounceMissed;
        public event Action<Vector3> TigerFell;              // отлетел от столба и рухнул на бок
        public event Action<Vector3> TigerGotUp;
        public event Action<Vector3> TigerLeptAway;          // прыжок обратно в лес
        public event Action HeroKilled;
        public event Action<Vector3> MonumentFalling;
        public event Action<Vector3> MonumentLanded;
        public event Action Defeated;
        public event Action EncounterReset;

        public BaihuState State { get; private set; }
        public BaihuZone Zone { get; private set; }
        public float Aggro { get; private set; }           // 0..1: насколько тигр готов прыгнуть
        public int Swings { get; private set; }
        public int Hits => monument != null ? monument.Hits : 0;
        public Vector3 ThreatPoint { get; private set; }    // где сейчас глаза / тигр
        public Vector3 PresentationHeading => State == BaihuState.Pounce
            ? pounceDir
            : State == BaihuState.Retreat
                ? (moveTo - moveFrom).normalized
                : Vector3.forward;
        public bool RustleIsRelocation { get; private set; }
        public bool EyesOnlyInEyesPhase => eyesOnlyInEyesPhase;

        bool HasCommittedAmbush => State == BaihuState.Eyes || State == BaihuState.Gong ||
            State == BaihuState.Pounce || State == BaihuState.Knocked || State == BaihuState.Retreat ||
            State == BaihuState.Stunned || State == BaihuState.MonumentFall || State == BaihuState.Withdraw;

        public bool TryGetTrailBambooOpening(out Vector3 point, out Vector3 direction)
        {
            bool opening = IsTrailPresentation && (State == BaihuState.Rustle || State == BaihuState.Eyes || State == BaihuState.Gong);
            direction = Inward(groundPoint).normalized;
            point = groundPoint - direction * .30f + Vector3.up * 2.35f;
            if (opening)
            {
                point.y = State == BaihuState.Rustle ? point.y : ThreatPoint.y;
                Vector3 view = Flat(hero.Body.position - point).normalized;
                direction = Vector3.RotateTowards(direction, view, 45f * Mathf.Deg2Rad, 0f);
            }
            return opening;
        }

        float timer;
        float flightTime;
        int side;                     // с какой стороны тропы тигр: -1 слева, +1 справа
        float eyesAngle;                  // арена: под каким углом от центра глаза
        Vector3 groundPoint;          // точка на земле под глазами
        Vector3 moveFrom, moveTo;     // прыжок обратно в лес
        float moveDuration;
        Vector3 pounceFrom, pounceTarget, pounceDir;   // прыжок на героиню: откуда, куда приземлится
        float pounceBaseY;
        Vector3 knockFrom, knockTo, wanderTo, knockFacing;
        float knockRoll;              // на какой бок падает: ±
        bool fellEventSent, gotUpEventSent;
        bool monumentLanded;
        const float TrailRevealTime = .43f;
        const float TrailRustleTime = .23f;
        const float TrailPassMargin = 1.1f;
        const float RevealTime = .78f;
        const float WindupTime = .64f;
        Vector3 heading, windupFrom, hideFrom, hideTo, windupDirection, knockStartFacing;
        float revealTime, hideDuration, crouch;
        bool IsTrailPresentation => continuousTiger && Zone == BaihuZone.Trail;
        float CurrentRevealTime => IsTrailPresentation ? TrailRevealTime : RevealTime;
        bool relocating;              // тигр переползает за героиней: агрессия и взмахи не сбрасываются
        bool followingHero;           // тигр прячется не от меча, а чтобы обогнать прошедшую мимо героиню

        void Awake()
        {
            HideTiger();
        }

        void OnEnable()
        {
            if (hero != null) hero.SwingStarted += OnHeroSwing;
        }

        void OnDisable()
        {
            if (hero != null) hero.SwingStarted -= OnHeroSwing;
        }

        void Start() => Enter(BaihuState.Dormant);

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) showDebug = !showDebug;
            if (hero == null || tuning == null) return;
            if (State == BaihuState.Defeated || State == BaihuState.HeroDown) return;

            float dt = Time.deltaTime;
            var zone = IsInArena(hero.Body.position) ? BaihuZone.Arena : BaihuZone.Trail;
            if (zone != Zone && (!continuousTiger || !HasCommittedAmbush))
            {
                Zone = zone;
                // Сменилась зона, пока тигр только готовился: он уходит и появится снова уже по правилам новой зоны.
                if (State == BaihuState.Rustle || State == BaihuState.Eyes) GoHidden(1f);
            }

            switch (State)
            {
                case BaihuState.Dormant:
                    if (trailActivation == null || hero.Body.position.z >= trailActivation.position.z || Zone == BaihuZone.Arena)
                        GoHidden(tuning.firstAppearDelay);
                    break;

                case BaihuState.Hidden:
                    DecayAggro(dt);
                    timer -= dt;
                    if (timer <= 0f) BeginRustle();
                    break;

                case BaihuState.Rustle:
                    // Переползая вслед за героиней, тигр продолжает «заряжаться»: бегство не откладывает прыжок.
                    if (relocating) Aggro = Mathf.Min(1f, Aggro + dt / tuning.aggroFillTime);
                    if (IsTrailPresentation && TrailAmbushPassed()) { FollowPastHero(); break; }
                    if (!IsTrailPresentation && Zone == BaihuZone.Trail && HeroLeftBehind(groundPoint)) { RelocateAhead(); break; }
                    if (Zone == BaihuZone.Arena && HeroOnOtherSide()) { RelocateToHeroSide(); break; }
                    timer -= dt;
                    if (timer <= 0f) ShowEyes();
                    break;

                case BaihuState.Eyes:
                    if (TrailAmbushPassed()) { Conceal(.48f, followHero: true); break; }
                    Aggro = Mathf.Min(1f, Aggro + dt / tuning.aggroFillTime);
                    if (continuousTiger) TickAmbush(dt);
                    else if (peek != null) { peek.Face(hero.Body.position); peek.SetAggro(Aggro); }
                    if (!continuousTiger && Aggro < 1f)
                    {
                        if (IsTrailPresentation && TrailAmbushPassed()) { HideAfterCooldown(); break; }
                    if (!IsTrailPresentation && Zone == BaihuZone.Trail && HeroLeftBehind(groundPoint)) { RelocateAhead(); break; }
                        if (Zone == BaihuZone.Arena && HeroOnOtherSide()) { RelocateToHeroSide(); break; }
                    }
                    if (Aggro >= 1f && (!continuousTiger || revealTime >= CurrentRevealTime))
                    {
                        Enter(BaihuState.Gong);
                        timer = continuousTiger ? WindupTime : tuning.gongToPounce;
                        if (continuousTiger)
                        {
                            windupFrom = tigerBody.position;
                            windupDirection = -heading;
                        }
                        GongStruck?.Invoke(ThreatPoint);
                    }
                    break;

                case BaihuState.Gong:
                    if (TrailAmbushPassed()) { Conceal(.48f, followHero: true); break; }
                    timer -= dt;
                    if (continuousTiger) TickWindup(dt);
                    else if (peek != null) { peek.Face(hero.Body.position); peek.SetAggro(1f); }
                    if (timer <= 0f) BeginPounce();
                    break;

                case BaihuState.Pounce:
                    TickPounce(dt);
                    break;

                case BaihuState.Withdraw:
                    if (!followingHero) DecayAggro(dt);
                    timer -= dt;
                    if (continuousTiger) TickConcealment();
                    else if (timer <= 0f) HideAfterCooldown();
                    break;

                case BaihuState.Knocked:
                    DecayAggro(dt);
                    TickKnocked(dt);
                    break;

                case BaihuState.Retreat:
                    DecayAggro(dt);
                    timer += dt;
                    float t = Mathf.Clamp01(timer / moveDuration);
                    // Прыжок дугой: нос вверх на взлёте, вниз на приземлении.
                    Vector3 leap = Vector3.Lerp(moveFrom, moveTo, t) + Vector3.up * (tuning.retreatLeapHeight * 4f * t * (1f - t));
                    if (continuousTiger)
                        heading = Vector3.RotateTowards(heading, Flat(moveTo - moveFrom).normalized, dt * 7f, 0f);
                    PlaceTiger(leap, continuousTiger ? heading : moveTo - moveFrom, Mathf.Lerp(-20f, 20f, t));
                    if (body != null) body.Leap(t);
                    if (t >= 1f)
                    {
                        HideTiger();
                        GoHidden(UnityEngine.Random.Range(tuning.reappearDelay.x, tuning.reappearDelay.y));
                    }
                    break;

                case BaihuState.Stunned:
                    timer += dt;
                    PoseKnockFall(timer);
                    // Четвёртый удар: тигр так и лежит, не поднимаясь, пока не рухнет столб.
                    if (body != null && timer > tuning.knockFallTime)
                        body.Knock(1f, Mathf.Clamp01((timer - tuning.knockFallTime) / Mathf.Max(0.01f, tuning.stunBeforeFall)), 0f);
                    if (timer >= tuning.knockFallTime + tuning.stunBeforeFall)
                    {
                        monument.BeginFall(knockTo);
                        Enter(BaihuState.MonumentFall);
                        timer = 0f;
                        monumentLanded = false;
                        if (monumentLandingReveal > 0f && body != null) body.Glow(2.4f);
                        MonumentFalling?.Invoke(monument.HitBounds.center);
                    }
                    break;

                case BaihuState.MonumentFall:
                    timer += dt;
                    float fall = Mathf.Clamp01(timer / tuning.monumentFallDuration);
                    monument.SetFall(fall);
                    // Белая янь — за несколько кадров до того, как столб накроет тигра.
                    if (monumentLandingReveal > 0f)
                    {
                        if (fall >= 1f) NotifyMonumentLanded();
                        if (timer >= tuning.monumentFallDuration + monumentLandingReveal) Win();
                    }
                    else if (timer >= tuning.monumentFallDuration - tuning.cutLeadTime) Win();
                    break;
            }
        }

        // ---------------- Появление ----------------

        void GoHidden(float delay)
        {
            HideEyes();
            Swings = 0;
            relocating = false;
            followingHero = false;
            timer = delay;
            Enter(BaihuState.Hidden);
        }

        // Героиня убежала от глаз: вперёд по тропе дальше trailLeaveBehind или просто далеко.
        bool HeroLeftBehind(Vector3 point)
        {
            Vector3 h = hero.Body.position;
            return h.z - point.z > tuning.trailLeaveBehind || Flat(h - point).magnitude > tuning.trailKeepRange;
        }

        // Тигр переползает в траве вперёд, к героине. Агрессия и засчитанные взмахи сохраняются.
        bool TrailAmbushPassed() => IsTrailPresentation && hero.Body.position.z > groundPoint.z + TrailPassMargin;

        // Героиня прошла мимо засады (например, пятясь спиной вперёд или не останавливаясь): тигр не отстаёт,
        // а переползает вперёд с той же агрессией. На тропе спасает только отпугивание (§13.3.6).
        void FollowPastHero()
        {
            followingHero = false;
            Vector3 next = PickTrailPoint();
            // Конец тропы: впереди уже нет травы — тигр уходит и ждёт героиню на арене.
            if (hero.Body.position.z > next.z + TrailPassMargin) { HideAfterCooldown(); return; }
            RelocateAhead(next);
        }

        void RelocateAhead() => RelocateAhead(PickTrailPoint());

        void RelocateAhead(Vector3 point)
        {
            HideEyes();
            relocating = true;
            groundPoint = point;
            ThreatPoint = groundPoint;
            timer = IsTrailPresentation ? TrailRustleTime : tuning.trailRelocateTime;
            Enter(BaihuState.Rustle);
            RustleIsRelocation = true;
            Rustled?.Invoke(groundPoint);
        }

        void BeginRustle()
        {
            groundPoint = Zone == BaihuZone.Arena ? PickArenaPoint() : PickTrailPoint();
            ThreatPoint = groundPoint;
            timer = IsTrailPresentation ? TrailRustleTime : tuning.rustleDuration;
            Enter(BaihuState.Rustle);
            RustleIsRelocation = false;
            Rustled?.Invoke(groundPoint);
        }

        void ShowEyes()
        {
            Vector3 eyesPosition = groundPoint + Vector3.up * tuning.eyesHeight;
            if (continuousTiger)
            {
                revealTime = 0f;
                heading = AmbushHeading();
                TickAmbush(0f);
                eyesPosition = ThreatPoint;
            }
            else if (peek != null) peek.Show(eyesPosition, hero.Body.position, Inward(groundPoint));
            ThreatPoint = eyesPosition;
            if (!relocating) Swings = 0;
            relocating = false;
            Enter(BaihuState.Eyes);
            EyesShown?.Invoke(eyesPosition);
        }

        Vector3 PickTrailPoint()
        {
            Vector3 h = hero.Body.position;
            side = UnityEngine.Random.value < 0.5f ? -1 : 1;
            float z = h.z + (IsTrailPresentation ? UnityEngine.Random.Range(8.5f, 10.5f)
                : UnityEngine.Random.Range(tuning.trailAhead.x, tuning.trailAhead.y));
            if (arenaCenter != null)
                z = Mathf.Min(z, arenaCenter.position.z - arenaRadius - 2f);
            float axisX = arenaCenter != null ? arenaCenter.position.x : 0f;
            var point = new Vector3(axisX + side * tuning.trailEyesSideOffset, h.y, z);
            if (!continuousTiger) return point;

            var center = GroundAt(new Vector3(axisX, h.y, z));
            if (Physics.SphereCast(center + Vector3.up * 1.5f, .55f, Vector3.right * side,
                    out var stem, 7f, bambooEdgeMask, QueryTriggerInteraction.Ignore))
                point.x = stem.point.x + side * .50f;
            return GroundAt(point);
        }

        // Арена: тигр выходит с той же стороны столба, что и героиня, — столб у неё за спиной.
        // Увернётся в последний миг — тигр пролетит мимо и врежется в столб.
        Vector3 PickArenaPoint()
        {
            Vector3 c = arenaCenter.position;
            float spread = continuousTiger ? Mathf.Min(tuning.arenaSameSideSpread, 12f) : tuning.arenaSameSideSpread;
            float angle = HeroArenaAngle() + UnityEngine.Random.Range(-spread, spread);
            // Не из прохода на тропу: там нет травы.
            float fromEntrance = Mathf.DeltaAngle(arenaEntranceAngle, angle);
            if (Mathf.Abs(fromEntrance) < 18f) angle = arenaEntranceAngle + (fromEntrance >= 0f ? 18f : -18f);
            eyesAngle = angle;
            float depth = continuousTiger ? .65f : UnityEngine.Random.Range(tuning.arenaEyesDepth.x, tuning.arenaEyesDepth.y);
            float r = arenaRadius + depth;
            float a = angle * Mathf.Deg2Rad;
            var point = new Vector3(c.x + Mathf.Cos(a) * r, c.y, c.z + Mathf.Sin(a) * r);
            return continuousTiger ? GroundAt(point) : point;
        }

        float HeroArenaAngle()
        {
            Vector3 d = Flat(hero.Body.position - arenaCenter.position);
            return d.sqrMagnitude > 0.01f ? Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg : UnityEngine.Random.Range(0f, 360f);
        }

        bool HeroOnOtherSide() =>
            Mathf.Abs(Mathf.DeltaAngle(eyesAngle, HeroArenaAngle())) > tuning.arenaSideTolerance;

        // Героиня обошла столб: тигр переползает в траве на её сторону. Агрессия сохраняется.
        void RelocateToHeroSide()
        {
            HideEyes();
            relocating = true;
            groundPoint = PickArenaPoint();
            ThreatPoint = groundPoint;
            timer = tuning.arenaRelocateTime;
            Enter(BaihuState.Rustle);
            RustleIsRelocation = true;
            Rustled?.Invoke(groundPoint);
        }

        // ---------------- Отпугивание ----------------

        Vector3 GroundAt(Vector3 point)
        {
            if (Physics.Raycast(point + Vector3.up * 5f, Vector3.down, out var hit,
                    12f, ambushGroundMask, QueryTriggerInteraction.Ignore))
                point.y = hit.point.y;
            return point;
        }

        Vector3 AmbushHeading()
        {
            var inward = Inward(groundPoint).normalized;
            var toHero = Flat(hero.Body.position - groundPoint);
            return toHero.sqrMagnitude < .01f ? inward
                : Vector3.RotateTowards(inward, toHero.normalized, 37f * Mathf.Deg2Rad, 0f);
        }

        void TickAmbush(float dt)
        {
            revealTime += dt;
            heading = Vector3.RotateTowards(heading, AmbushHeading(), dt * 2.3f, 0f);
            float reveal = Mathf.SmoothStep(0f, 1f, revealTime / CurrentRevealTime);
            ShowTiger();
            PlaceTiger(tigerBody.position, heading);
            crouch = Mathf.Lerp(.78f, .30f, reveal) + Aggro * .06f;
            body.Crouch(crouch);

            Vector3 headOffset = Flat(body.HeadPoint - tigerBody.position);
            float depth = IsTrailPresentation ? Mathf.Lerp(2.35f, .30f, reveal) : Mathf.Lerp(3.4f, .72f, reveal);
            Vector3 headBoundary = groundPoint - Inward(groundPoint).normalized * depth;
            PlaceTiger(GroundAt(headBoundary - headOffset), heading);
            body.Glow(IsTrailPresentation ? Mathf.Lerp(.75f, 3f, reveal) : Mathf.Lerp(.35f, 1.9f, reveal));
            ThreatPoint = body.HeadPoint;
        }

        void TickWindup(float dt)
        {
            float t = Mathf.Clamp01(1f - timer / WindupTime);
            heading = Vector3.RotateTowards(heading, AmbushHeading(), dt * 2.8f, 0f);
            Vector3 back = windupFrom + windupDirection * (1.35f * Mathf.SmoothStep(0f, 1f, t / .9f));
            PlaceTiger(GroundAt(back), heading);
            body.Crouch(WindupCrouch(t));
            ThreatPoint = body.HeadPoint;
        }

        float WindupCrouch(float t) => Mathf.Lerp(crouch, 1f, Mathf.SmoothStep(0f, 1f, t));

        void Conceal(float seconds, bool followHero = false)
        {
            followingHero = followHero;
            if (State == BaihuState.Gong)
                crouch = WindupCrouch(Mathf.Clamp01(1f - timer / WindupTime));
            hideFrom = tigerBody.position;
            hideTo = GroundAt(hideFrom - Inward(groundPoint).normalized * 5.3f);
            hideDuration = timer = Mathf.Max(.1f, seconds);
            Enter(BaihuState.Withdraw);
            EyesHidden?.Invoke();
        }

        void TickConcealment()
        {
            float progress = Mathf.SmoothStep(0f, 1f, 1f - timer / hideDuration);
            PlaceTiger(Vector3.Lerp(hideFrom, hideTo, progress), heading);
            body.Crouch(Mathf.Lerp(crouch, .86f, progress));
            body.Glow(Mathf.Lerp(1.9f, .3f, progress));
            if (timer > 0f) return;

            HideTiger();
            if (followingHero && Zone == BaihuZone.Trail) FollowPastHero();
            else HideAfterCooldown();
        }

        void HideAfterCooldown() => GoHidden(UnityEngine.Random.Range(tuning.reappearDelay.x, tuning.reappearDelay.y));

        void OnHeroSwing(Vector3 direction)
        {
            if (State != BaihuState.Eyes && !(IsTrailPresentation && State == BaihuState.Gong)) return;
            Vector3 to = ThreatPoint - hero.Body.position;
            to.y = 0f;
            if (to.magnitude > tuning.scareRange) return;
            if (Vector3.Angle(direction, to) > tuning.scareConeAngle * 0.5f) return;

            if (Zone == BaihuZone.Trail)
            {
                Swings++;
                SwingCounted?.Invoke(Swings, tuning.scareSwingsRequired);
                if (Swings >= tuning.scareSwingsRequired) BeginWithdraw();
            }
            else
            {
                // На арене меч только задерживает прыжок.
                Aggro = Mathf.Max(0f, Aggro - tuning.arenaSwingAggroDrop);
                SwingCounted?.Invoke(0, 0);
            }
        }

        // Отпугнут: тигр не показывается, морда пятится и скрывается в бамбуке.
        void BeginWithdraw()
        {
            if (continuousTiger)
            {
                Conceal(tuning.withdrawDuration);
                Scared?.Invoke(groundPoint);
                return;
            }
            if (peek != null && peek.IsVisible)
            {
                peek.Withdraw(tuning.withdrawBack, tuning.withdrawSink, tuning.withdrawDuration);
                EyesHidden?.Invoke();
            }
            timer = tuning.withdrawDuration;
            Enter(BaihuState.Withdraw);
            Scared?.Invoke(groundPoint);
        }

        // ---------------- Прыжок ----------------

        void BeginPounce()
        {
            HideEyes(true);
            ShowTiger();
            flightTime = 0f;
            // На тропе тигр не прыгает издалека: если героиня успела убежать, он уже в траве рядом с ней.
            if (!continuousTiger && Zone == BaihuZone.Trail && Flat(hero.Body.position - groundPoint).magnitude > tuning.pounceMaxDistance)
            {
                float axisX = arenaCenter != null ? arenaCenter.position.x : 0f;
                Vector3 h = hero.Body.position;
                groundPoint = new Vector3(axisX + side * tuning.trailEyesSideOffset, h.y, h.z + 1.5f);
            }
            pounceFrom = continuousTiger ? tigerBody.position : groundPoint;
            pounceBaseY = pounceFrom.y;
            pounceTarget = PounceAim();
            pounceDir = Flat(pounceTarget - pounceFrom).normalized;
            if (!continuousTiger) PlaceTiger(pounceFrom, pounceDir);
            if (body != null) body.Pounce(0f);
            Enter(BaihuState.Pounce);
            Pounced?.Invoke(pounceFrom);
        }

        Vector3 PounceAim()
        {
            Vector3 aim = hero.Body.position;
            aim.y = pounceBaseY;
            return aim;
        }

        // Где тигр в плане через time секунд полёта. До героини — ровно pounceDuration с любого расстояния,
        // дальше летит с той же скоростью ещё pounceOvershoot метров.
        Vector3 PounceFlatAt(float time)
        {
            if (continuousTiger && time < .13f)
            {
                float t = Mathf.Clamp01(time / .13f);
                // The first part of the leap accelerates out of the crouch and rejoins the normal trajectory.
                time = .13f * t * t * (2f - t);
            }
            return pounceFrom + (pounceTarget - pounceFrom) * (time / tuning.pounceDuration);
        }

        float PounceTotalTime()
        {
            float distance = Mathf.Max(0.5f, Flat(pounceTarget - pounceFrom).magnitude);
            return tuning.pounceDuration * (distance + tuning.pounceOvershoot) / distance;
        }

        void TickPounce(float dt)
        {
            flightTime += dt;
            Vector3 position = tigerBody.position;
            Vector3 heroGround = hero.Body.position;

            // Пока до героини лететь больше pounceCommitTime, тигр доворачивает на неё: ранний рывок не спасает.
            // На тропе — до самого конца: убежать нельзя, спасает только отпугивание.
            // Без наведения на тропе бегущая героиня успевала за pounceDuration уйти из точки прицеливания
            // дальше killCutDistance, и тигр всегда промахивался.
            bool homing = (Zone == BaihuZone.Trail && tuning.trailPounceAlwaysHoming) ||
                          tuning.pounceDuration - flightTime > tuning.pounceCommitTime;
            if (homing) pounceTarget = Vector3.MoveTowards(pounceTarget, PounceAim(), tuning.pounceTrackSpeed * dt);
            pounceDir = Flat(pounceTarget - pounceFrom).normalized;

            // Дуга на весь полёт: над героиней тигр ещё в воздухе, приземляется за ней.
            float total = PounceTotalTime();
            float s = Mathf.Clamp01(flightTime / total);
            Vector3 next = PounceFlatAt(Mathf.Min(flightTime, total));
            next.y = pounceBaseY + tuning.pounceLeapHeight * 4f * s * (1f - s);

            // Столб на пути — тигр врезается в него. Так и побеждают: увернуться, когда за спиной столб.
            if (continuousTiger && TryContinuousImpact(position, next, dt)) return;
            if (!continuousTiger && monument != null && !monument.HasFallen && SegmentHitsBounds(position, next, monument.HitBounds, tuning.monumentHitTolerance))
            {
                ImpactMonument(position);
                return;
            }

            if (continuousTiger) heading = Vector3.RotateTowards(heading, pounceDir, dt * 7f, 0f);
            PlaceTiger(next, continuousTiger ? heading : pounceDir, Mathf.Lerp(-20f, 20f, s));
            if (body != null) body.Pounce(s);
            ThreatPoint = next;

            // Чёрная инь — за cutLeadTime до того, как тигр накроет героиню (если между ними не столб).
            Vector3 soon = PounceFlatAt(Mathf.Min(flightTime + tuning.cutLeadTime, total));
            bool monumentBetween = monument != null && !monument.HasFallen &&
                                   SegmentHitsBounds(next, heroGround, monument.HitBounds, tuning.monumentHitTolerance);
            if (!monumentBetween && Flat(heroGround - soon).magnitude <= tuning.killCutDistance)
            {
                KillHero();
                return;
            }

            if (flightTime >= total)
            {
                PounceMissed?.Invoke(next);
                BeginRetreat(next);
            }
        }

        bool TryContinuousImpact(Vector3 from, Vector3 next, float dt)
        {
            if (!monument || monument.HasFallen) return false;

            Vector3 oldNose = from + Flat(body.HeadPoint - from) + heading * .34f;
            Vector3 facing = Vector3.RotateTowards(heading, pounceDir, dt * 7f, 0f);
            Vector3 newNose = oldNose + next - from
                + (facing - heading) * Mathf.Max(2f, Flat(oldNose - from).magnitude);
            var bounds = monument.HitBounds;
            bounds.center = Flat(bounds.center);
            bounds.size = new Vector3(bounds.size.x + .36f, 1f, bounds.size.z + .36f);
            Vector3 travel = Flat(newNose - oldNose);
            if (travel.sqrMagnitude < .000001f) return false;
            float distance = 0f;
            if (!bounds.Contains(Flat(oldNose)) &&
                (!bounds.IntersectRay(new Ray(Flat(oldNose), travel.normalized), out distance) || distance > travel.magnitude))
                return false;

            float contact = Mathf.Clamp01(distance / travel.magnitude);
            Vector3 root = Vector3.Lerp(from, next, contact);
            PlaceTiger(root, Vector3.Slerp(heading, facing, contact));
            ImpactMonument(root, monument.BasePointToward(Vector3.Lerp(oldNose, newNose, contact)));
            return true;
        }

        void ImpactMonument(Vector3 from, Vector3? contactPoint = null)
        {
            Vector3 hitPoint = contactPoint ?? monument.BasePointToward(from);
            monument.ApplyHit(from);
            ThreatPoint = hitPoint;
            MonumentHit?.Invoke(monument.Hits, tuning.requiredHits, hitPoint);
            BeginKnocked(hitPoint, from, monument.Hits >= tuning.requiredHits);
        }

        // Тигра отбрасывает от столба, он падает на бок. Четвёртый удар — так и лежит, пока не рухнет столб.
        void BeginKnocked(Vector3 hitPoint, Vector3 from, bool final)
        {
            Vector3 away = Flat(from - hitPoint);
            if (away.sqrMagnitude < 0.0001f) away = Flat(hero.Body.position - hitPoint);
            away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.back;
            knockFrom = continuousTiger ? from : hitPoint + away * 1.2f;
            if (!continuousTiger) knockFrom.y = pounceBaseY;
            knockTo = knockFrom + away * tuning.knockback;
            if (continuousTiger) knockTo = GroundAt(knockTo);
            knockStartFacing = tigerBody.forward;
            knockFacing = -away;
            knockRoll = UnityEngine.Random.value < 0.5f ? -85f : 85f;
            // Бредёт вбок вокруг столба, немного отходя от него.
            Vector3 sideways = Vector3.Cross(Vector3.up, away) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            wanderTo = knockTo + (sideways * 0.85f + away * 0.5f).normalized * tuning.wanderDistance;
            fellEventSent = gotUpEventSent = false;
            timer = 0f;
            PoseKnockFall(0f);
            Enter(final ? BaihuState.Stunned : BaihuState.Knocked);
        }

        void PoseKnockFall(float time)
        {
            float k = Mathf.Clamp01(time / tuning.knockFallTime);
            float slide = 1f - (1f - k) * (1f - k);
            Vector3 position = Vector3.Lerp(knockFrom, knockTo, slide) + Vector3.up * (Mathf.Sin(Mathf.PI * k) * 0.8f);
            var facing = continuousTiger ? Vector3.Slerp(knockStartFacing, knockFacing, Mathf.SmoothStep(0f, 1f, k)) : knockFacing;
            PlaceTiger(position, facing, -10f * (1f - k), knockRoll * Mathf.SmoothStep(0f, 1f, k));
            if (body != null) body.Knock(k, 0f, 0f);
            if (k >= 1f && !fellEventSent)
            {
                fellEventSent = true;
                TigerFell?.Invoke(knockTo);
            }
        }

        void TickKnocked(float dt)
        {
            timer += dt;
            float lieEnd = tuning.knockFallTime + tuning.knockLieTime;
            float upEnd = lieEnd + tuning.knockGetUpTime;
            float wanderEnd = upEnd + tuning.wanderTime;

            if (timer < lieEnd)
            {
                PoseKnockFall(timer);
                if (body != null && timer > tuning.knockFallTime)
                    body.Knock(1f, (timer - tuning.knockFallTime) / Mathf.Max(0.01f, tuning.knockLieTime), 0f);
            }
            else if (timer < upEnd)
            {
                if (!gotUpEventSent) { gotUpEventSent = true; TigerGotUp?.Invoke(knockTo); }
                float k = (timer - lieEnd) / tuning.knockGetUpTime;
                PlaceTiger(knockTo, knockFacing, 0f, knockRoll * (1f - Mathf.SmoothStep(0f, 1f, k)));
                if (body != null) body.Knock(1f, 1f, k);
            }
            else if (timer < wanderEnd)
            {
                // Оглушён: идёт медленно, покачиваясь и рыская головой.
                float k = (timer - upEnd) / Mathf.Max(0.01f, tuning.wanderTime);
                Vector3 position = Vector3.Lerp(knockTo, wanderTo, Mathf.SmoothStep(0f, 1f, k));
                // Плавно отворачивается от столба, а к концу — к лесу, куда прыгнет.
                Vector3 walk = Flat(wanderTo - knockTo).normalized;
                Vector3 leap = Flat(RetreatHome(wanderTo) - wanderTo).normalized;
                Vector3 heading = Vector3.Slerp(knockFacing.normalized, walk, Mathf.SmoothStep(0f, 1f, k / 0.35f));
                heading = Vector3.Slerp(heading, leap, Mathf.SmoothStep(0f, 1f, (k - 0.65f) / 0.35f));
                Vector3 facing = Quaternion.Euler(0f, Mathf.Sin(k * Mathf.PI * 3f) * 18f * (1f - k), 0f) * heading;
                PlaceTiger(position, facing, 0f, Mathf.Sin(k * Mathf.PI * 4f) * 6f);
                if (body != null) body.Wander(k);
                ThreatPoint = position;
            }
            else
            {
                BeginRetreat(wanderTo);
            }
        }

        void BeginRetreat(Vector3 from)
        {
            if (!continuousTiger) from.y = pounceBaseY;
            if (continuousTiger) heading = Flat(tigerBody.forward).normalized;
            moveFrom = from;
            moveTo = RetreatHome(from);
            if (continuousTiger) moveTo = GroundAt(moveTo);
            moveDuration = tuning.retreatDuration;
            timer = 0f;
            Enter(BaihuState.Retreat);
            TigerLeptAway?.Invoke(from);
        }

        // Куда тигр прыгает обратно: на арене — за кромку травы, на тропе — в заросли сбоку.
        Vector3 RetreatHome(Vector3 from)
        {
            if (Zone == BaihuZone.Arena && arenaCenter != null)
            {
                Vector3 outward = Flat(from - arenaCenter.position);
                if (outward.sqrMagnitude < 0.01f) outward = Flat(from - hero.Body.position);
                Vector3 home = arenaCenter.position + outward.normalized * (arenaRadius + (continuousTiger ? 8.5f : 6f));
                home.y = from.y;
                return home;
            }
            float axisX = arenaCenter != null ? arenaCenter.position.x : 0f;
            int s = from.x >= axisX ? 1 : -1;
            return new Vector3(axisX + s * (tuning.trailEyesSideOffset + (continuousTiger ? 8.5f : 5f)), from.y, from.z + 3f);
        }

        // ---------------- Исходы ----------------

        void KillHero()
        {
            Enter(BaihuState.HeroDown);
            HeroKilled?.Invoke();
            hero.SetInputEnabled(false);
            if (cover != null) cover.Run(YinYangCover.Kind.Yin, RestartUnderCover, () => hero.SetInputEnabled(true));
            else { ResetEncounter(); RespawnHero(); hero.SetInputEnabled(true); }
        }

        IEnumerator RestartUnderCover()
        {
            ResetEncounter();
            RespawnHero();
            yield return null;
        }

        void RespawnHero()
        {
            if (heroSpawn != null) hero.Teleport(heroSpawn.position, heroSpawn.rotation);
        }

        public void ResetEncounter()
        {
            if (monument != null) monument.ResetMonument();
            if (monumentLandingReveal > 0f && body != null) body.Glow(1f);
            Aggro = 0f;
            Swings = 0;
            HideEyes(true);
            HideTiger();
            Enter(BaihuState.Dormant);
            EncounterReset?.Invoke();
        }

        void Win()
        {
            Enter(BaihuState.Defeated);
            hero.SetInputEnabled(false);
            Aggro = 0f;
            if (cover != null) cover.Run(YinYangCover.Kind.Yang, VictoryUnderCover, () => hero.SetInputEnabled(true));
            else { ApplyVictory(); hero.SetInputEnabled(true); }
        }

        IEnumerator VictoryUnderCover()
        {
            // Столб долетает уже под белой янью.
            if (monument != null) monument.SetFall(1f);
            NotifyMonumentLanded();
            ApplyVictory();
            yield return null;
        }

        void NotifyMonumentLanded()
        {
            if (monumentLanded) return;
            monumentLanded = true;
            MonumentLanded?.Invoke(ThreatPoint);
        }

        void ApplyVictory()
        {
            if (monumentLandingReveal > 0f && body != null) body.Glow(1f);
            HideEyes(true);
            if (world != null) world.ApplyDead();
            SeasonProgress.MarkDefeated(Season.Autumn);
            Defeated?.Invoke();
        }

        public void RestoreDefeatedState()
        {
            Enter(BaihuState.Defeated);
            Aggro = 0f;
            HideEyes(true);
            if (monument != null) monument.SetFall(1f);
            if (tigerBody != null) tigerBody.gameObject.SetActive(false);
            if (world != null) world.ApplyDead();
        }

        // ---------------- Помощники ----------------

        void Enter(BaihuState next)
        {
            if (eyesOnlyInEyesPhase && next == BaihuState.Gong) HideEyes(true);
            State = next;
            StateChanged?.Invoke(next);
        }

        // Куда из засады открытое место: на тропе — к её оси, на арене — к центру.
        Vector3 Inward(Vector3 from)
        {
            if (arenaCenter == null) return Vector3.zero;
            if (Zone == BaihuZone.Arena) return Flat(arenaCenter.position - from);
            return new Vector3(arenaCenter.position.x - from.x, 0f, 0f);
        }

        void DecayAggro(float dt) => Aggro = Mathf.Max(0f, Aggro - tuning.aggroDecayPerSecond * dt);

        bool IsInArena(Vector3 p)
        {
            if (arenaCenter == null) return false;
            return Flat(p - arenaCenter.position).magnitude < arenaRadius - 1f;
        }

        // Морда прячется в траву. instant — сразу (прыжок: дальше видно тело тигра, а не морду).
        void HideEyes(bool instant = false)
        {
            if (peek != null && peek.IsVisible)
            {
                peek.Hide(instant);
                EyesHidden?.Invoke();
            }
        }

        void ShowTiger()
        {
            if (tigerBody != null) tigerBody.gameObject.SetActive(true);
        }

        void HideTiger()
        {
            if (tigerBody != null) tigerBody.gameObject.SetActive(false);
        }

        // pitch > 0 — нос вниз, roll — завалиться на бок.
        void PlaceTiger(Vector3 position, Vector3 facing, float pitch = 0f, float roll = 0f)
        {
            if (tigerBody == null) return;
            // Наклон в полёте и падение на бок уже есть в клипах — поверх них не крутим.
            if (body != null) pitch = roll = 0f;
            facing = Flat(facing);
            var heading = facing.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(facing)
                : tigerBody.rotation * Quaternion.Euler(0f, -tigerBodyYawOffset, 0f);
            tigerBody.SetPositionAndRotation(position,
                heading * Quaternion.Euler(pitch, 0f, roll) * Quaternion.Euler(0f, tigerBodyYawOffset, 0f));
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        static Quaternion LookFlat(Vector3 from, Vector3 to)
        {
            Vector3 d = Flat(to - from);
            return d.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }

        // Пересекает ли отрезок a→b прямоугольник столба в плане (высоту не учитываем: тигр летит низко).
        static bool SegmentHitsBounds(Vector3 a, Vector3 b, Bounds bounds, float tolerance)
        {
            var box = new Bounds(new Vector3(bounds.center.x, 0f, bounds.center.z),
                                 new Vector3(bounds.size.x + tolerance * 2f, 1f, bounds.size.z + tolerance * 2f));
            Vector3 a0 = new Vector3(a.x, 0f, a.z), b0 = new Vector3(b.x, 0f, b.z);
            if (box.Contains(a0) || box.Contains(b0)) return true;
            Vector3 d = b0 - a0;
            float length = d.magnitude;
            if (length < 0.0001f) return false;
            return box.IntersectRay(new Ray(a0, d / length), out float distance) && distance <= length;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void OnGUI()
        {
            if (!showDebug || tuning == null) return;
            GUI.depth = -10;
            var text = $"БАЙХУ (F3)\nСостояние: {State}\nЗона: {Zone}\nАгрессия: {Aggro:0.00}\n" +
                       $"Взмахи: {Swings}/{tuning.scareSwingsRequired}\nУдары о столб: {Hits}/{tuning.requiredHits}\n" +
                       $"Рывок героини: {(hero != null && hero.IsDodging ? "да" : "нет")}";
            GUI.Box(new Rect(12, 12, 230, 128), text);
        }
#endif
    }
}
