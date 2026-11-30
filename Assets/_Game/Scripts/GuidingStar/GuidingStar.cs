using ShadowTan.Core.Contracts;
using ShadowTan.Core.Services;
using ShadowTan.Narrative;
using ShadowTan.UI;
using TanShadow.MotionMatchingLab;
using TanShadow.Seasons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.GuidingStar
{
    // Звезда-проводник: пока зажат жест (Q / Y на геймпаде), над героиней висит звезда, мир гаснет,
    // тонкая линия ведёт к слабому месту (WeakPoint). Работает в любой момент, пока героиня жива и не идёт заливка:
    // если героиня может поднять ладонь (MotionLabGuardian, клип PalmUp) — звезда над ладонью, иначе (бег, удар,
    // полёт на хвосте, старый контроллер) — рядом с ней над левым плечом и перелетает на ладонь, когда рука поднята.
    // Рисует GuidingStarPass (Custom Pass после постобработки), здесь состояние, таймеры и звук.
    [DefaultExecutionOrder(900)]
    public sealed class GuidingStar : MonoBehaviour
    {
        [SerializeField] GuidingStarConfig config;
        [SerializeField, Tooltip("Новая героиня; пусто — звезда без позы ладони")] MotionLabGuardian guardian;
        [SerializeField, Tooltip("Корень тела героини; пусто — guardian или HeroBridge.Body")] Transform hero;
        [SerializeField, Tooltip("Кость левой ладони; пусто — LeftHand гуманоида")] Transform leftPalm;
        [SerializeField, Tooltip("Кость головы; пусто — Head гуманоида")] Transform head;
        [SerializeField, Tooltip("Пусто — Camera.main")] Camera gameplayCamera;

        public static GuidingStar Active { get; private set; }

        public GuidingStarConfig Config => config;
        public Camera ViewCamera => gameplayCamera != null ? gameplayCamera : Camera.main;
        public float Visibility { get; private set; }
        public float VisibleTime { get; private set; }
        public float Time { get; private set; }
        public Vector3 StarPosition { get; private set; }
        public bool HasTarget { get; private set; }
        public Vector3 TargetPosition { get; private set; }
        public float TargetTime { get; private set; }
        public bool Visible => Visibility > 0f && config != null && config.shader != null;
        // Показать звезду без жеста — для настройки вида и автоматических скриншотов.
        public bool Preview { get; set; }

        AudioSource appear, hum;
        bool shown;
        Vector3 anchor, anchorVelocity;

        void OnEnable()
        {
            Active = this;
            Resolve();
            if (guardian != null) guardian.HoldPalmGesture = true;
            appear = Source(false);
            hum = Source(true);
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            if (guardian != null) guardian.HoldPalmGesture = false;
            Visibility = 0f;
            shown = false;
            if (appear != null) Destroy(appear);
            if (hum != null) Destroy(hum);
        }

        void Resolve()
        {
            if (hero == null) hero = guardian != null ? guardian.transform : FindAnyObjectByType<HeroBridge>()?.Body;
            if (hero == null) return;
            var animator = hero.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                if (leftPalm == null) leftPalm = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (head == null) head = animator.GetBoneTransform(HumanBodyBones.Head);
            }
            // Guardian — Generic-риг Rigify: кости ищутся по именам.
            if (leftPalm == null) leftPalm = FindBone(hero, LeftHandNames);
            if (head == null) head = FindBone(hero, HeadNames);
        }

        public static readonly string[] LeftHandNames = { "DEF-hand.L", "LeftHand", "mixamorig:LeftHand" };
        public static readonly string[] HeadNames = { "DEF-spine.006", "Head", "mixamorig:Head" };

        public static Transform FindBone(Transform root, string[] names)
        {
            foreach (string name in names)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            return null;
        }

        AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.clip = config == null ? null : loop ? config.humClip : config.appearClip;
            return source;
        }

        static bool GestureHeld()
        {
            if (Services.TryGet<IGameplayInputService>(out var input)) return input.Held("Gesture");
            return (Keyboard.current?.qKey.isPressed ?? false) || (Gamepad.current?.buttonNorth.isPressed ?? false);
        }

        void LateUpdate()
        {
            if (config == null) return;
            if (hero == null) Resolve();
            bool want = hero != null && hero.gameObject.activeInHierarchy && (GestureHeld() || Preview) &&
                        UnityEngine.Time.timeScale > 0f && !PauseMenu.IsPaused && !LoadingCover.IsCovering;
            float dt = UnityEngine.Time.unscaledDeltaTime;
            Visibility = Mathf.MoveTowards(Visibility, want ? 1f : 0f, dt / Mathf.Max(.01f, want ? config.fadeInSeconds : config.fadeOutSeconds));

            bool appeared = want && !shown;
            if (appeared)
            {
                shown = true;
                VisibleTime = 0f;
                TargetTime = 0f;
                if (appear.clip != null) appear.PlayOneShot(appear.clip, config.appearVolume);
                if (hum.clip != null && !hum.isPlaying) hum.Play();
            }
            if (!want && Visibility <= 0f) shown = false;

            Time += dt;
            if (shown) VisibleTime += dt;
            hum.volume = config.humVolume * Visibility;
            if (Visibility <= 0f && hum.isPlaying) hum.Stop();
            if (Visibility <= 0f || hero == null) { HasTarget = false; return; }

            // Над ладонью, пока рука поднята; иначе рядом с героиней. Переход между точками — плавный перелёт.
            bool onPalm = guardian != null && leftPalm != null && guardian.PalmGuideVisible;
            Vector3 target = onPalm ? leftPalm.position + Vector3.up * config.hoverHeight : CompanionPoint();
            if (appeared) { anchor = target; anchorVelocity = Vector3.zero; }
            else anchor = Vector3.SmoothDamp(anchor, target, ref anchorVelocity, config.anchorSmoothSeconds, Mathf.Infinity, dt);
            StarPosition = anchor + Vector3.up * (Mathf.Sin(Time * config.bobSpeed * Mathf.PI) * config.bobAmplitude);

            var point = WeakPoint.Best(StarPosition);
            bool hadTarget = HasTarget;
            HasTarget = point != null;
            if (HasTarget)
            {
                TargetPosition = point.Position;
                TargetTime = hadTarget ? TargetTime + dt : 0f;
            }
        }

        Vector3 CompanionPoint()
        {
            Vector3 top = head != null ? head.position : hero.position + Vector3.up * config.companionFallbackHeight;
            var flat = Vector3.ProjectOnPlane(hero.forward, Vector3.up);
            var frame = flat.sqrMagnitude > .0001f ? Quaternion.LookRotation(flat.normalized, Vector3.up) : Quaternion.identity;
            return top + frame * config.companionOffset;
        }
    }
}
