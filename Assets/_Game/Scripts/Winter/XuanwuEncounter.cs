using System;
using System.Collections;
using TanShadow.Seasons;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Winter
{
    public enum XuanwuState
    {
        Approach,        // героиня подходит к змее
        Burrowing,       // змея ползёт под снегом к героине
        StrikeTelegraph, // голова выныривает и целится
        Strike,          // бросок
        PassBy,          // тело проходит мимо
        TailExposed,     // хвост с погремушкой над снегом — окно удара
        RattleHit,       // погремушку задели (1–2), змея уходит под снег
        SnakeDying,      // погремушка лопнула, тело ложится в позу гибели
        Roar,            // черепаха просыпается
        Calm,            // панцирь неподвижен
        RockTelegraph,   // предупреждение о раскачивании
        Rocking,         // панцирь качается: держись за хребет или соскользнёшь
        Defeated,        // сердце пронзено, мир серый
        HeroDown         // героиня погибла, идёт чёрная инь
    }

    public enum XuanwuDeath { Bite, Fall }

    // Бой с Сюаньу (ARCHITECTURE §13.4). Фаза A — змея: три удара по погремушке. Фаза B — черепаха:
    // качка панциря, хребты змеи, удар в сердце. Героиню видит только через HeroBridge.
    [DefaultExecutionOrder(160)]
    public sealed class XuanwuEncounter : MonoBehaviour
    {
        [Header("Данные")]
        public XuanwuTuning tuning;

        [Header("Героиня")]
        public HeroBridge hero;
        [Tooltip("Где героиня возрождается после чёрной инь ([Tbd] Q-4: чекпоинты не определены)")]
        public Transform heroSpawn;

        [Header("Колосс")]
        [Tooltip("Центр панциря (на плане)")]
        public Transform shellCenter;
        public XuanwuSnake snake;
        [Tooltip("Свечение змеи; во время открытого хвоста ярче")]
        public WinterLocalizedGlow snakeGlow;
        public Transform heart;
        public WinterLocalizedGlow heartGlow;
        public Light heartLight;
        public XuanwuRidgeGrabPoint[] ridges;

        [Header("Сцена")]
        public YinYangCover cover;
        public DeadWorld world;
        public XuanwuWeather weather;
        public Terrain[] terrains;
        [Tooltip("Снег из-под хребтов, всплеск броска, лопнувшая погремушка")]
        public ParticleSystem snowFx;
        public CinemachineImpulseSource impulse;
        [Tooltip("Серый цвет мёртвого ландшафта")]
        public Color deadGround = new Color(0.5f, 0.51f, 0.53f);

        [Header("Отладка")]
        public bool showDebug = true;

        public event Action<XuanwuState> StateChanged;
        public event Action<int> RattleStruck;     // засчитано ударов по погремушке
        public event Action<XuanwuDeath> HeroKilled;
        public event Action Defeated;
        public event Action EncounterReset;

        public XuanwuState State { get; private set; }
        public int RattleHits { get; private set; }
        public int CountedHits => RattleHits + (State == XuanwuState.Defeated ? 1 : 0);
        public bool Holding => heldRidge != null;
        XuanwuRidgeGrabPoint heldRidge, lastRidge;
        float restingHeartGlow;
        public bool TurtlePhase => State == XuanwuState.Roar || State == XuanwuState.Calm ||
                                   State == XuanwuState.RockTelegraph || State == XuanwuState.Rocking;

        float timer, stateTime, shedTimer, glided, pulseTimer;
        Vector3 strikeStart, strikeEnd, strikeAim;
        bool committed, snakeAwake;
        Vector3 slideVelocity;
        float lastGroundY;
        Vector3[] deathFromPos;
        Quaternion[] deathFromRot;
        AudioSource audioOut;
        AudioClip sBurrow, sStrike, sRattleHit, sRattleBurst, sRoar, sRumble, sPulse, sPierce;

        void Awake()
        {
            restingHeartGlow = heartGlow != null ? heartGlow.GlowIntensity : 0f;
            audioOut = gameObject.AddComponent<AudioSource>();
            audioOut.playOnAwake = false;
            audioOut.spatialBlend = 0f;
            sBurrow = PlaceholderSynth.Noise("Cue_Snake_Burrow", 0.5f, 0.05f, 0.25f, false);
            sStrike = PlaceholderSynth.Noise("Cue_Snake_Strike", 0.35f, 0.35f, 0.5f, false);
            sRattleHit = PlaceholderSynth.Tone("Cue_Rattle_Hit", 0.4f, 880f, 9f, 0.5f, 2.7f);
            sRattleBurst = PlaceholderSynth.Noise("Cue_Rattle_Burst", 0.8f, 0.5f, 0.6f, false);
            sRoar = PlaceholderSynth.Tone("Cue_Turtle_Roar", 2.2f, 55f, 1.2f, 0.9f, 1.5f);
            sRumble = PlaceholderSynth.Noise("Cue_Shell_RockTelegraph", 1.2f, 0.02f, 0.5f, false);
            sPulse = PlaceholderSynth.Tone("Cue_Heart_Pulse", 0.25f, 70f, 12f, 0.6f, 2f);
            sPierce = PlaceholderSynth.Tone("Cue_Heart_Pierce", 1.5f, 440f, 2f, 0.7f, 1.5f);
        }

        void OnEnable() { if (hero != null) hero.SwingStarted += OnHeroSwing; }
        void OnDisable()
        {
            if (hero != null) hero.SwingStarted -= OnHeroSwing;
            ReleaseHold();
        }

        void Start()
        {
            ResetEncounter();
            if (hero != null) lastGroundY = hero.Body.position.y;
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) showDebug = !showDebug;
            if (hero == null || tuning == null || snake == null) return;
            if (State == XuanwuState.Defeated || State == XuanwuState.HeroDown) return;

            float dt = Time.deltaTime;
            stateTime += dt;
            if (CheckFall()) return;

            switch (State)
            {
                case XuanwuState.Approach:
                    if (!snakeAwake)
                    {
                        if (!HeroNearSnake()) break;
                        snakeAwake = true;
                        stateTime = dt;
                    }
                    snake.Crawl(snake.HeadGround + snake.Heading * 50f, tuning.snakeBurrowSpeed, tuning.snakeTurnRate, ShellCenter, tuning.shellRadius, dt);
                    snake.Pose(tuning.headBuryDepth * Mathf.Clamp01(stateTime), 0f, tuning.tailJoints, tuning.tailRaise);
                    ShedSnow(dt);
                    if (HeroOnShell()) StartFight();
                    break;

                case XuanwuState.Burrowing:
                    snake.Crawl(hero.Body.position, tuning.snakeBurrowSpeed, tuning.snakeTurnRate, ShellCenter, tuning.shellRadius, dt);
                    snake.Pose(tuning.headBuryDepth, 0f, tuning.tailJoints, tuning.tailRaise);
                    ShedSnow(dt);
                    if (Flat(snake.HeadGround - hero.Body.position).magnitude < tuning.strikeRange) BeginStrike();
                    break;

                case XuanwuState.StrikeTelegraph:
                    TickTelegraph(dt);
                    break;

                case XuanwuState.Strike:
                    TickStrike(dt);
                    break;

                case XuanwuState.PassBy:
                    snake.Crawl(snake.HeadGround + snake.Heading * 50f, tuning.passBySpeed, tuning.snakeTurnRate, ShellCenter, tuning.shellRadius, dt);
                    glided += tuning.passBySpeed * dt;
                    snake.Pose(tuning.headBuryDepth, 0f, tuning.tailJoints, tuning.tailRaise);
                    ShedSnow(dt);
                    if (glided >= snake.BodyLength - tuning.strikeOvershoot) Enter(XuanwuState.TailExposed, tuning.tailExposedWindow);
                    break;

                case XuanwuState.TailExposed:
                    timer -= dt;
                    float exposure = Mathf.Clamp01(stateTime / 0.3f);
                    snake.Pose(tuning.headBuryDepth, exposure, tuning.tailJoints, tuning.tailRaise);
                    snake.ShakeRattle(stateTime, exposure);
                    if (timer <= 0f) LowerTail(XuanwuState.Burrowing);
                    break;

                case XuanwuState.RattleHit:
                    timer -= dt;
                    snake.Pose(tuning.headBuryDepth, Mathf.Clamp01(timer / tuning.rattleHitRecover), tuning.tailJoints, tuning.tailRaise);
                    if (timer <= 0f) LowerTail(XuanwuState.Burrowing);
                    break;

                case XuanwuState.SnakeDying:
                    snake.BlendToRest(deathFromPos, deathFromRot, stateTime / tuning.snakeDeathPoseTime);
                    if (stateTime >= tuning.snakeDeathPoseTime) SnakeDead();
                    break;

                case XuanwuState.Roar:
                    timer -= dt;
                    TickTurtle(dt);
                    if (timer <= 0f) Enter(XuanwuState.Calm, tuning.calmDuration);
                    break;

                case XuanwuState.Calm:
                    timer -= dt;
                    TickTurtle(dt);
                    if (timer <= 0f)
                    {
                        Enter(XuanwuState.RockTelegraph, tuning.rockTelegraphLead);
                        Play(sRumble);
                        Shake(tuning.rockShake * 0.3f);
                        Burst(hero.Body.position, 30, 4f);
                    }
                    break;

                case XuanwuState.RockTelegraph:
                    timer -= dt;
                    TickTurtle(dt);
                    if (timer <= 0f) Enter(XuanwuState.Rocking, tuning.rockDuration);
                    break;

                case XuanwuState.Rocking:
                    timer -= dt;
                    TickTurtle(dt);
                    if (Mathf.Repeat(stateTime, 0.6f) < dt) Shake(tuning.rockShake);
                    if (timer <= 0f) Enter(XuanwuState.Calm, tuning.calmDuration);
                    break;
            }
        }

        // ---------------- Фаза A: змея ----------------

        void StartFight()
        {
            if (weather != null) weather.SetBlizzard(true, tuning.blizzardFade);
            Enter(XuanwuState.Burrowing, 0f);
        }

        void BeginStrike()
        {
            strikeStart = snake.HeadGround;
            committed = false;
            Enter(XuanwuState.StrikeTelegraph, tuning.strikeTelegraph);
            Burst(snake.HeadGround, 40, 6f);
            Play(sStrike);
            Shake(tuning.strikeShake);
        }

        void TickTelegraph(float dt)
        {
            timer -= dt;
            float t = 1f - Mathf.Clamp01(timer / tuning.strikeTelegraph);
            if (!committed) strikeAim = hero.AimPoint;
            if (!committed && timer <= tuning.strikeCommitTime) committed = true;   // дальше траектория не меняется
            Vector3 ground = snake.HeadGround;
            ground.y = snake.Ground(ground);
            Vector3 head = ground + Vector3.up * Mathf.Lerp(-tuning.headBuryDepth, tuning.strikeRise, Mathf.SmoothStep(0f, 1f, t));
            snake.Pose(tuning.headBuryDepth, 0f, tuning.tailJoints, tuning.tailRaise, head);
            snake.SetJaw(35f * t);
            if (timer <= 0f)
            {
                strikeStart = head;
                Vector3 dir = (strikeAim - head).normalized;
                strikeEnd = strikeAim + dir * tuning.strikeOvershoot;
                Enter(XuanwuState.Strike, tuning.strikeCutTime);
            }
        }

        void TickStrike(float dt)
        {
            timer -= dt;
            float t = 1f - Mathf.Clamp01(timer / tuning.strikeCutTime);
            Vector3 head = Vector3.Lerp(strikeStart, strikeEnd, t * t);
            Vector3 flatDir = Flat(strikeEnd - strikeStart);
            float flatLen = flatDir.magnitude;
            if (flatLen > 0.01f)
            {
                // Тело тянется за головой: след идёт вдоль броска.
                snake.Crawl(snake.HeadGround + flatDir, flatLen / tuning.strikeCutTime, 720f, ShellCenter, tuning.shellRadius * 1.2f, dt);
            }
            snake.Pose(tuning.headBuryDepth, 0f, tuning.tailJoints, tuning.tailRaise, head);
            if (timer > 0f) return;

            snake.SetJaw(0f);
            if (DistanceToSegment(hero.AimPoint, strikeStart, strikeEnd) < tuning.strikeLethalRadius)
            {
                KillHero(XuanwuDeath.Bite);
                return;
            }
            glided = 0f;
            Enter(XuanwuState.PassBy, 0f);
            Burst(snake.HeadGround, 25, 5f);
        }

        void LowerTail(XuanwuState next)
        {
            if (snakeGlow != null)
            {
                snakeGlow.PulseAmount = 0f;
                snakeGlow.GlowIntensity = 1.8f * Mathf.Pow(0.75f, RattleHits);
            }
            Enter(next, 0f);
        }

        void SnakeDead()
        {
            float shortest = float.PositiveInfinity;
            lastRidge = null;
            if (ridges != null)
            {
                foreach (var ridge in ridges)
                {
                    if (ridge == null) continue;
                    ridge.Available = true;
                    if (heart == null || !ridge.Available) continue;
                    float distance = Flat(heart.position - ridge.transform.position).sqrMagnitude;
                    if (distance >= shortest) continue;
                    shortest = distance;
                    lastRidge = ridge;
                }
            }
            SetHeartAwake(true);
            snake.SetJaw(12f);
            Enter(XuanwuState.Roar, tuning.roarDuration);
            Play(sRoar);
            Shake(tuning.roarShake);
        }

        // ---------------- Фаза B: черепаха ----------------

        void TickTurtle(float dt)
        {
            pulseTimer -= dt;
            if (pulseTimer <= 0f) { pulseTimer = 0.9f; Play(sPulse, 0.5f); }

            if (Holding && (!hero.GrabHeld || !heldRidge.Available ||
                            Vector3.Distance(hero.AimPoint, heldRidge.ClosestPoint(hero.AimPoint)) > tuning.ridgeGrabRadius + 0.35f))
                ReleaseHold();

            if (!Holding && hero.GrabHeld && !hero.IsDodging)
            {
                heldRidge = FindReachableRidge();
                if (Holding)
                {
                    slideVelocity = Vector3.zero;
                    hero.SetInputEnabled(false);
                }
            }

            if (Holding)
            {
                var body = hero.Body;
                Vector3 facing = Flat(heldRidge.ClosestPoint(hero.AimPoint) - hero.AimPoint);
                if (facing.sqrMagnitude > 0.01f)
                    body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(facing), 360f * dt);
            }

            if (Holding || BeyondLastRidge())
            {
                slideVelocity = Vector3.zero;
                return;
            }

            if (State == XuanwuState.Rocking)
                Slide(dt);
            else
            {
                slideVelocity = Vector3.MoveTowards(slideVelocity, Vector3.zero, tuning.slideForce * 2f * dt);
                if (slideVelocity.sqrMagnitude > 0.0001f) hero.Push(slideVelocity * dt);
            }
        }

        bool BeyondLastRidge()
        {
            if (lastRidge == null || heart == null) return false;
            Vector3 ridgePosition = lastRidge.transform.position;
            Vector3 towardHeart = Flat(heart.position - ridgePosition).normalized;
            return Vector3.Dot(Flat(hero.Body.position - ridgePosition), towardHeart) > 0f;
        }

        void SetHeartAwake(bool awake)
        {
            if (heartGlow != null)
            {
                heartGlow.GlowIntensity = awake ? 7f : restingHeartGlow;
                heartGlow.PulseAmount = awake ? 0.25f : 0f;
            }
            if (heartLight != null) heartLight.enabled = awake;
        }

        void Slide(float dt)
        {
            Vector3 p = hero.Body.position;
            const float d = 1.5f;
            Vector3 gradient = new Vector3(snake.Ground(p + Vector3.right * d) - snake.Ground(p - Vector3.right * d), 0f,
                                           snake.Ground(p + Vector3.forward * d) - snake.Ground(p - Vector3.forward * d));
            Vector3 downhill = gradient.sqrMagnitude > 0.0001f ? -gradient.normalized : Flat(p - ShellCenter).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, downhill) * Mathf.Sin(stateTime * Mathf.PI * 2f / 1.5f) * tuning.rockSideways;
            slideVelocity += (downhill + side).normalized * tuning.slideForce * dt;
            slideVelocity = Vector3.ClampMagnitude(slideVelocity, tuning.slideMaxSpeed);
            hero.Push(slideVelocity * dt);
        }

        XuanwuRidgeGrabPoint FindReachableRidge()
        {
            if (ridges == null) return null;
            var capsule = hero.Body.GetComponent<CharacterController>();
            if (capsule != null && capsule.enabled && !capsule.isGrounded) return null;

            XuanwuRidgeGrabPoint nearest = null;
            Vector3 hand = hero.AimPoint;
            float reach = tuning.ridgeGrabRadius;
            foreach (var ridge in ridges)
            {
                if (ridge == null || !ridge.Available) continue;
                Vector3 offset = ridge.ClosestPoint(hand) - hand;
                float distance = offset.magnitude;
                if (distance > reach) continue;
                if (distance > 0.1f && Physics.Raycast(hand, offset / distance, distance - 0.05f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

                reach = distance;
                nearest = ridge;
            }
            return nearest;
        }

        // ---------------- Удары героини ----------------

        void OnHeroSwing(Vector3 direction)
        {
            if (tuning == null || snake == null) return;
            if (State == XuanwuState.TailExposed && InReach(snake.RattlePosition, direction))
            {
                RattleHits++;
                RattleStruck?.Invoke(RattleHits);
                Burst(snake.RattlePosition, 20, 4f);
                if (RattleHits >= tuning.rattleHitsToKillSnake)
                {
                    Play(sRattleBurst);
                    Burst(snake.RattlePosition, 80, 9f);
                    Shake(tuning.strikeShake);
                    if (snakeGlow != null) { snakeGlow.PulseAmount = 0f; snakeGlow.GlowIntensity = 0f; }
                    snake.Capture(out deathFromPos, out deathFromRot);
                    Enter(XuanwuState.SnakeDying, 0f);
                }
                else
                {
                    Play(sRattleHit);
                    // Стадии погремушки: каждое попадание заметно тускнее.
                    if (snakeGlow != null) snakeGlow.GlowIntensity *= 0.6f;
                    Enter(XuanwuState.RattleHit, tuning.rattleHitRecover);
                }
                return;
            }
            if (TurtlePhase && heart != null && InReach(ClosestOnHeart(hero.AimPoint), direction)) Win();
        }

        bool InReach(Vector3 target, Vector3 direction)
        {
            Vector3 v = target - hero.AimPoint;
            if (v.magnitude > tuning.swordReach) return false;
            if (Flat(v).magnitude < 2f) return true;
            return Vector3.Angle(Flat(v), Flat(direction)) <= tuning.swordAngle;
        }

        Vector3 ClosestOnHeart(Vector3 from)
        {
            var renderers = heart.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return heart.position;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b.ClosestPoint(from);
        }

        // ---------------- Смерть, сброс, победа ----------------

        bool CheckFall()
        {
            Vector3 p = hero.Body.position;
            var capsule = hero.Body.GetComponent<CharacterController>();
            bool grounded = capsule != null && capsule.enabled ? capsule.isGrounded : Mathf.Abs(p.y - snake.Ground(p)) < 1.5f;
            if (grounded || Holding) { lastGroundY = p.y; return false; }
            if (lastGroundY - p.y > tuning.fallKillHeight) { KillHero(XuanwuDeath.Fall); return true; }
            return false;
        }

        void KillHero(XuanwuDeath reason)
        {
            ReleaseHold();
            Enter(XuanwuState.HeroDown, 0f);
            HeroKilled?.Invoke(reason);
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
            lastGroundY = hero.Body.position.y;
        }

        // Сброс: 0/4, змея в позе сцены, хребты выключены, черепаха спит, туман.
        public void ResetEncounter()
        {
            ReleaseHold();
            RattleHits = 0;
            snakeAwake = false;
            slideVelocity = Vector3.zero;
            if (snake != null)
            {
                snake.ResetToRest();
                snake.SetJaw(0f);
            }
            if (ridges != null) foreach (var r in ridges) if (r != null) r.Available = false;
            if (snakeGlow != null) { snakeGlow.PulseAmount = 0f; snakeGlow.GlowIntensity = 1.8f; }
            lastRidge = null;
            SetHeartAwake(false);
            if (weather != null) weather.ResetWeather();
            Enter(XuanwuState.Approach, 0f);
            EncounterReset?.Invoke();
        }

        void Win()
        {
            ReleaseHold();
            Enter(XuanwuState.Defeated, 0f);
            Play(sPierce);
            hero.SetInputEnabled(false);
            if (cover != null) cover.Run(YinYangCover.Kind.Yang, VictoryUnderCover, () => hero.SetInputEnabled(true));
            else { ApplyVictory(); hero.SetInputEnabled(true); }
        }

        IEnumerator VictoryUnderCover()
        {
            ApplyVictory();
            yield return null;
        }

        // Мир становится серой пустошью: очертания те же, снега, змеи, сердца и свечения нет.
        void ApplyVictory()
        {
            if (world != null) world.ApplyDead();
            GreyTerrains();
            if (weather != null) weather.SetDead();
            SetHeartAwake(false);
            if (heart != null) heart.gameObject.SetActive(false);
            if (snake != null) snake.gameObject.SetActive(false);
            if (ridges != null) foreach (var ridge in ridges) if (ridge != null) ridge.Available = false;
            SeasonProgress.MarkDefeated(Season.Winter);
            Defeated?.Invoke();
        }

        // Копия данных террейна с одним серым слоем: ассет террейна не меняется.
        void GreyTerrains()
        {
            if (terrains == null) return;
            var tex = new Texture2D(2, 2) { name = "Dead ground" };
            tex.SetPixels(new[] { deadGround, deadGround, deadGround, deadGround });
            tex.Apply();
            var layer = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(20f, 20f) };
            foreach (var t in terrains)
            {
                if (t == null) continue;
                var data = Instantiate(t.terrainData);
                data.terrainLayers = new[] { layer };
                int res = data.alphamapResolution;
                var map = new float[res, res, 1];
                for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) map[z, x, 0] = 1f;
                data.SetAlphamaps(0, 0, map);
                t.terrainData = data;
                var col = t.GetComponent<TerrainCollider>();
                if (col != null) col.terrainData = data;
            }
        }

        void ReleaseHold()
        {
            if (!Holding) return;
            heldRidge = null;
            if (hero != null) hero.SetInputEnabled(true);
        }

        // ---------------- Помощники ----------------

        void Enter(XuanwuState next, float duration)
        {
            State = next;
            timer = duration;
            stateTime = 0f;
            if (next == XuanwuState.TailExposed && snakeGlow != null)
            {
                snakeGlow.GlowIntensity = Mathf.Max(3f, 5.5f * Mathf.Pow(0.78f, RattleHits));
                snakeGlow.PulseAmount = 0.25f;
            }
            StateChanged?.Invoke(next);
        }

        bool HeroNearSnake()
        {
            Vector3 position = hero.Body.position;
            for (int i = 1; i < snake.JointCount; i++)
            {
                if (DistanceToSegment(position, snake.JointPosition(i - 1), snake.JointPosition(i)) <= tuning.snakeWakeDistance)
                    return true;
            }
            return false;
        }

        bool HeroOnShell()
        {
            Vector3 p = hero.Body.position;
            return Flat(p - ShellCenter).magnitude <= tuning.shellRadius + 20f && snake.Ground(p) >= tuning.shellEntryHeight;
        }

        Vector3 ShellCenter => shellCenter != null ? shellCenter.position : transform.position;

        void ShedSnow(float dt)
        {
            shedTimer -= dt;
            if (shedTimer > 0f) return;
            shedTimer = tuning.ridgeShedInterval;
            int j = UnityEngine.Random.Range(1, snake.JointCount);
            Vector3 p = snake.JointPosition(j);
            p.y = Mathf.Max(p.y, snake.Ground(p));
            Burst(p, 8, 3f);
            if (UnityEngine.Random.value < 0.25f) Play(sBurrow, 0.4f);
        }

        void Burst(Vector3 at, int count, float speed)
        {
            if (snowFx == null) return;
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                e.position = at + UnityEngine.Random.insideUnitSphere * 2f;
                e.velocity = (Vector3.up + UnityEngine.Random.insideUnitSphere * 0.8f) * speed * UnityEngine.Random.Range(0.5f, 1f);
                e.startSize = UnityEngine.Random.Range(0.3f, 0.9f);
                snowFx.Emit(e, 1);
            }
        }

        void Shake(float force)
        {
            if (impulse != null && force > 0f) impulse.GenerateImpulseWithForce(force);
        }

        void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null && audioOut != null) audioOut.PlayOneShot(clip, volume);
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void OnGUI()
        {
            if (!showDebug || tuning == null) return;
            GUI.depth = -10;
            string text = $"СЮАНЬУ (F3)\nСостояние: {State}\nПогремушка: {RattleHits}/{tuning.rattleHitsToKillSnake}\n" +
                          $"Счёт: {CountedHits}/{tuning.requiredHits}\nДержится за хребет: {(Holding ? "да" : "нет")}";
            if (hero != null && snake != null)
                text += $"\nДо головы змеи: {Flat(snake.HeadGround - hero.Body.position).magnitude:0} м";
            GUI.Box(new Rect(12, 140, 250, 110), text);   // ниже подсказки паузы (ESC) в левом верхнем углу
        }
#endif
    }
}
