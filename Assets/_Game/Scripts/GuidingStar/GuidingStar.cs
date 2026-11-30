using ShadowTan.Narrative;
using ShadowTan.UI;
using TanShadow.MotionMatchingLab;
using UnityEngine;

namespace TanShadow.GuidingStar
{
    // Звезда-проводник: пока зажат жест (Q / Y на геймпаде) и рука поднята, над левой ладонью висит звезда,
    // мир гаснет, тонкая линия ведёт к слабому месту (WeakPoint). Рисует GuidingStarPass (Custom Pass после постобработки),
    // здесь только состояние, таймеры и звук.
    [DefaultExecutionOrder(900)]
    public sealed class GuidingStar : MonoBehaviour
    {
        [SerializeField] GuidingStarConfig config;
        [SerializeField] MotionLabGuardian guardian;
        [SerializeField, Tooltip("Кость левой ладони; пусто — LeftHand гуманоида")] Transform leftPalm;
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

        void OnEnable()
        {
            Active = this;
            if (leftPalm == null && guardian != null)
            {
                var animator = guardian.GetComponentInChildren<Animator>();
                if (animator != null && animator.isHuman) leftPalm = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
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

        AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.clip = config == null ? null : loop ? config.humClip : config.appearClip;
            return source;
        }

        void LateUpdate()
        {
            if (config == null) return;
            bool want = guardian != null && leftPalm != null && (guardian.PalmGuideVisible || Preview) &&
                        UnityEngine.Time.timeScale > 0f && !PauseMenu.IsPaused && !LoadingCover.IsCovering;
            float dt = UnityEngine.Time.unscaledDeltaTime;
            Visibility = Mathf.MoveTowards(Visibility, want ? 1f : 0f, dt / Mathf.Max(.01f, want ? config.fadeInSeconds : config.fadeOutSeconds));

            if (want && !shown)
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
            if (Visibility <= 0f || leftPalm == null) { HasTarget = false; return; }

            StarPosition = leftPalm.position + Vector3.up * (config.hoverHeight + Mathf.Sin(Time * config.bobSpeed * Mathf.PI) * config.bobAmplitude);
            var point = WeakPoint.Best(StarPosition);
            bool hadTarget = HasTarget;
            HasTarget = point != null;
            if (HasTarget)
            {
                TargetPosition = point.Position;
                TargetTime = hadTarget ? TargetTime + dt : 0f;
            }
        }
    }
}
