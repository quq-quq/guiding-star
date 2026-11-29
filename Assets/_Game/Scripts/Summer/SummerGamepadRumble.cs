using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Summer
{
    // Вибрация геймпада в лете: взмахи мечом и рывок-падение.
    // Только читает состояние стража — на игру не влияет.
    [DisallowMultipleComponent]
    public sealed class SummerGamepadRumble : MonoBehaviour
    {
        [SerializeField] MotionLabGuardian guardian;
        [SerializeField, Range(0f, 1f)] float strength = 1f;

        float low, high, holdUntil;
        float sentLow = -1f, sentHigh = -1f;
        bool wasDiving;

        void OnEnable()
        {
            if (!guardian) guardian = GetComponent<MotionLabGuardian>();
            if (guardian) guardian.SlashContact += OnSlash;
        }

        void OnDisable()
        {
            if (guardian) guardian.SlashContact -= OnSlash;
            Send(0f, 0f);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Send(0f, 0f);
        }

        void OnSlash(MotionLabGuardian actor, MotionLabGuardian.Clip attack) => Pulse(.2f, .55f, .05f);

        void Pulse(float lowMotor, float highMotor, float hold = 0f)
        {
            low = Mathf.Max(low, lowMotor);
            high = Mathf.Max(high, highMotor);
            holdUntil = Mathf.Max(holdUntil, Time.unscaledTime + hold);
        }

        void Update()
        {
            if (Time.timeScale <= 0f)
            {
                Send(0f, 0f);
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (guardian)
            {
                bool diving = guardian.IsDiving;
                if (diving != wasDiving)
                {
                    Pulse(diving ? .45f : .6f, diving ? .18f : .35f, .06f);
                    wasDiving = diving;
                }
            }

            if (Time.unscaledTime >= holdUntil)
            {
                float fade = Mathf.Exp(-dt * 9f);
                low *= fade;
                high *= fade * fade;
            }

            Send(low * strength, high * strength);
        }

        void Send(float lowMotor, float highMotor)
        {
            lowMotor = lowMotor < .02f ? 0f : Mathf.Clamp01(lowMotor);
            highMotor = highMotor < .02f ? 0f : Mathf.Clamp01(highMotor);
            if (Mathf.Abs(lowMotor - sentLow) < .01f && Mathf.Abs(highMotor - sentHigh) < .01f) return;
            sentLow = lowMotor;
            sentHigh = highMotor;
            if (SendNative(lowMotor, highMotor)) return;
            Gamepad.current?.SetMotorSpeeds(lowMotor, highMotor);
        }

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        // Input System не умеет моторы на macOS; используем тот же нативный бандл, что и весной.
        [System.Runtime.InteropServices.DllImport("SpringPadHaptics")] static extern int SpringHaptics_SetMotors(float low, float high);
        static bool nativeMissing;

        static bool SendNative(float lowMotor, float highMotor)
        {
            if (nativeMissing) return false;
            try { return SpringHaptics_SetMotors(lowMotor, highMotor) != 0; }
            catch (System.Exception e) when (e is System.DllNotFoundException || e is System.EntryPointNotFoundException)
            {
                nativeMissing = true;
                return false;
            }
        }
#else
        static bool SendNative(float lowMotor, float highMotor) => false;
#endif
    }
}
