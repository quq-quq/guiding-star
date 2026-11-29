using UnityEngine;
using UnityEngine.Events;

namespace TanShadow.Autumn
{
    [DisallowMultipleComponent]
    public sealed class BaihuVfxBridge : MonoBehaviour
    {
        [SerializeField] BaihuEncounter encounter;
        [SerializeField] UnityEvent<Vector3> rustled = new();
        [SerializeField] UnityEvent eyesShown = new();
        [SerializeField] UnityEvent scared = new();
        [SerializeField] UnityEvent<Vector3, Vector3> pounced = new();
        [SerializeField] UnityEvent<Vector3, Vector3> leaptAway = new();
        [SerializeField] UnityEvent<Vector3> landed = new();
        [SerializeField] UnityEvent<Vector3> impact = new();
        [SerializeField] UnityEvent<Vector3> monumentLanded = new();
        [SerializeField] UnityEvent stopped = new();
        [SerializeField] UnityEvent reset = new();
        [SerializeField] Transform pinnedEyeGlints;
        [SerializeField] ShadowTan.Gameplay.Autumn.AutumnWindController bambooWind;

        void OnEnable()
        {
            if (!encounter) return;
            encounter.Rustled += OnRustled;
            encounter.EyesShown += OnEyes;
            encounter.Scared += OnScared;
            encounter.Pounced += OnPounced;
            encounter.TigerLeptAway += OnLeaptAway;
            encounter.PounceMissed += OnLanded;
            encounter.TigerFell += OnLanded;
            encounter.MonumentHit += OnImpact;
            encounter.MonumentFalling += OnMonumentFalling;
            encounter.MonumentLanded += OnMonumentLanded;
            encounter.HeroKilled += OnStopped;
            encounter.Defeated += OnStopped;
            encounter.EncounterReset += OnReset;
        }

        void OnDisable()
        {
            HidePinnedEyes();
            if (bambooWind) bambooWind.SetBambooOpening(default, default, 0f);
            if (!encounter) return;
            encounter.Rustled -= OnRustled;
            encounter.EyesShown -= OnEyes;
            encounter.Scared -= OnScared;
            encounter.Pounced -= OnPounced;
            encounter.TigerLeptAway -= OnLeaptAway;
            encounter.PounceMissed -= OnLanded;
            encounter.TigerFell -= OnLanded;
            encounter.MonumentHit -= OnImpact;
            encounter.MonumentFalling -= OnMonumentFalling;
            encounter.MonumentLanded -= OnMonumentLanded;
            encounter.HeroKilled -= OnStopped;
            encounter.Defeated -= OnStopped;
            encounter.EncounterReset -= OnReset;
        }

        void LateUpdate()
        {
            if (!bambooWind) return;
            bool opening = encounter.TryGetTrailBambooOpening(out var point, out var direction);
            bambooWind.SetBambooOpening(point, direction, opening ? 1f : 0f);
        }

        void OnRustled(Vector3 point) => rustled.Invoke(point);
        void OnEyes(Vector3 _) => eyesShown.Invoke();
        void OnScared(Vector3 _) => scared.Invoke();
        void OnPounced(Vector3 point) => pounced.Invoke(point, encounter.PresentationHeading);
        void OnLeaptAway(Vector3 point) => leaptAway.Invoke(point, encounter.PresentationHeading);
        void OnLanded(Vector3 point) => landed.Invoke(point);
        void OnImpact(int hits, int required, Vector3 point) => impact.Invoke(point);
        void OnMonumentFalling(Vector3 _)
        {
            if (!encounter.EyesOnlyInEyesPhase && encounter.peek && encounter.tigerBody && encounter.hero)
                encounter.peek.ShowPinned(encounter.tigerBody.position + Vector3.up * .42f, encounter.hero.Body.position);
        }
        void OnMonumentLanded(Vector3 point)
        {
            if (pinnedEyeGlints && encounter.monument && encounter.tigerBody && encounter.hero)
            {
                var shaft = encounter.monument.shaftCollider;
                var fallen = shaft.transform;
                Vector3 axis = Vector3.ProjectOnPlane(fallen.up, Vector3.up).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, axis);
                Vector3 towardPlayer = encounter.hero.Body.position - fallen.position;
                float side = Vector3.Dot(towardPlayer, across) < 0f ? -1f : 1f;
                float edge = .5f * (shaft.size.x * Mathf.Abs(Vector3.Dot(across, fallen.right))
                    + shaft.size.z * Mathf.Abs(Vector3.Dot(across, fallen.forward)));
                float along = Vector3.Dot(encounter.tigerBody.position - fallen.position, axis);
                Vector3 eyePoint = fallen.position + axis * along + across * side * (edge + .09f);
                eyePoint.y = point.y + .31f;
                Vector3 face = Vector3.ProjectOnPlane(encounter.hero.Body.position - eyePoint, Vector3.up);
                if (face.sqrMagnitude < .01f) face = across * side;
                pinnedEyeGlints.SetPositionAndRotation(eyePoint, Quaternion.LookRotation(face) * Quaternion.Euler(0f, 0f, 13f));
                encounter.tigerBody.gameObject.SetActive(false);
                pinnedEyeGlints.gameObject.SetActive(true);
            }

            monumentLanded.Invoke(point);
        }

        void OnStopped()
        {
            HidePinnedEyes();
            stopped.Invoke();
        }

        void OnReset()
        {
            HidePinnedEyes();
            reset.Invoke();
        }

        void HidePinnedEyes()
        {
            if (pinnedEyeGlints) pinnedEyeGlints.gameObject.SetActive(false);
        }
    }
}
