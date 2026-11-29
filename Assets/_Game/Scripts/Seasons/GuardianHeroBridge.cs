using ShadowTan.Player;
using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Seasons
{
    [RequireComponent(typeof(MotionLabGuardian), typeof(CharacterController))]
    public sealed class GuardianHeroBridge : HeroBridge
    {
        [SerializeField] GuardianLabCamera orbitCamera;
        [SerializeField] FootstepEmitter footsteps;
        [SerializeField] bool countSlashesAtContact;

        MotionLabGuardian guardian;
        CharacterController capsule;
        bool inputEnabled = true;
        bool carried;
        Vector3 lastStepPosition;
        float strideDistance;

        public override bool IsDodging => guardian != null && guardian.IsDiving;
        public override bool AttackPressed =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame);

        public override bool GrabHeld => Keyboard.current != null && Keyboard.current.eKey.isPressed;

        void Awake()
        {
            guardian = GetComponent<MotionLabGuardian>();
            capsule = GetComponent<CharacterController>();
            lastStepPosition = transform.position;
        }

        void OnEnable()
        {
            guardian.SlashStarted += OnSlashStarted;
            guardian.SlashContact += OnSlashContact;
        }

        void OnDisable()
        {
            guardian.SlashStarted -= OnSlashStarted;
            guardian.SlashContact -= OnSlashContact;
        }

        void OnSlashStarted(Vector3 direction)
        {
            if (!countSlashesAtContact) RaiseSwingStarted(direction);
        }

        void OnSlashContact(MotionLabGuardian actor, MotionLabGuardian.Clip _)
        {
            if (countSlashesAtContact && inputEnabled && !carried) RaiseSwingStarted(actor.transform.forward);
        }

        void LateUpdate()
        {
            if (!footsteps) return;

            Vector3 position = transform.position;
            Vector3 displacement = position - lastStepPosition;
            lastStepPosition = position;
            if (!guardian.GroundStride)
            {
                strideDistance = 0f;
                return;
            }

            displacement.y = 0f;
            strideDistance += displacement.magnitude;
            if (strideDistance < .78f) return;

            strideDistance %= .78f;
            footsteps.OnFootstep();
        }

        public override void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            guardian.InputEnabled = enabled && !carried;
        }

        public override void Teleport(Vector3 position, Quaternion rotation)
        {
            bool active = capsule.enabled;
            capsule.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            capsule.enabled = active;
            if (!carried) guardian.ResetPose();
            lastStepPosition = position;
            strideDistance = 0f;
            if (orbitCamera) orbitCamera.Configure(transform);
        }

        public override void SetCarried(bool value)
        {
            carried = value;
            guardian.InputEnabled = inputEnabled && !value;
            guardian.SetExternalCarry(value);
            capsule.enabled = !value;
        }
    }
}
