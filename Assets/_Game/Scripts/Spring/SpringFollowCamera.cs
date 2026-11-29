using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Spring
{
    [RequireComponent(typeof(Camera))]
    public sealed class SpringFollowCamera : MonoBehaviour
    {
        public Transform player;
        float yaw, pitch = 12f;

        public void Face(float heading)
        {
            yaw = heading;
            pitch = 12f;
        }

        void Start()
        {
            yaw = player.eulerAngles.y;
            Cursor.lockState = CursorLockMode.Locked;
        }

        void LateUpdate()
        {
            float sensitivity = ShadowTan.Core.Services.PlayerSettings.MouseSensitivity;
            var mouse = Mouse.current;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var delta = ShadowTan.Core.Services.PlayerSettings.Look("LookMouse", mouse.delta.ReadValue());
                yaw += delta.x * .13f * sensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * .13f * sensitivity * ShadowTan.Core.Services.PlayerSettings.VerticalSign, -24f, 64f);
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                sensitivity = ShadowTan.Core.Services.PlayerSettings.PadSensitivity;
                Vector2 stick = ShadowTan.Core.Services.PlayerSettings.Look("LookPad", pad.rightStick.ReadValue());
                yaw += stick.x * 170f * sensitivity * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - stick.y * 110f * sensitivity * ShadowTan.Core.Services.PlayerSettings.VerticalSign * Time.deltaTime, -24f, 64f);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivot = player.position + Vector3.up * 1.55f;
            Vector3 backward = rotation * Vector3.back;
            float distance = 4.1f;
            if (Physics.SphereCast(pivot, .16f, backward, out var obstacle, distance, 1, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(.18f, obstacle.distance - .1f);
            transform.SetPositionAndRotation(pivot + backward * distance, rotation);
        }

        void OnDisable() => Cursor.lockState = CursorLockMode.None;
    }
}
