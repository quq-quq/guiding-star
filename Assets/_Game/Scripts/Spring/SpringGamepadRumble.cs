using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TanShadow.Spring
{
    // Вибрация геймпада в весне: взмахи, удары по жемчужине, нырок, возвращение дракона, тревога, смерть и победа.
    // Только читает состояние стража, встречи и дракона — на игру не влияет.
    [DisallowMultipleComponent]
    public sealed class SpringGamepadRumble : MonoBehaviour
    {
        [SerializeField] MotionLabGuardian guardian;
        [SerializeField] SpringDragonEncounter encounter;
        [SerializeField] QinglongDragon dragon;
        [SerializeField, Range(0f, 1f)] float strength = 1f;

        float low, high, holdUntil;
        float sentLow = -1f, sentHigh = -1f;
        bool wasDiving, wasInput = true, wasDefeated, wasRetreating;
        int lastStrikes;

        void OnEnable()
        {
            if (guardian) guardian.SlashContact += OnSlash;
            if (dragon) dragon.pearlPushed.AddListener(OnPearlPushed);
            if (encounter) lastStrikes = encounter.Strikes;
        }

        void OnDisable()
        {
            if (guardian) guardian.SlashContact -= OnSlash;
            if (dragon) dragon.pearlPushed.RemoveListener(OnPearlPushed);
            Send(0f, 0f);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Send(0f, 0f);
        }

        void OnSlash(MotionLabGuardian actor, MotionLabGuardian.Clip attack) => Pulse(.18f, .5f, .04f);

        void OnPearlPushed(bool right)
        {
            if (guardian && dragon && (guardian.transform.position - dragon.transform.position).sqrMagnitude < 40f * 40f)
                Pulse(.45f, .12f, .12f);
        }

        // hold — сколько секунд держать полную силу, потом затухание.
        void Pulse(float lowMotor, float highMotor, float hold = 0f)
        {
            low = Mathf.Max(low, lowMotor);
            high = Mathf.Max(high, highMotor);
            holdUntil = Mathf.Max(holdUntil, Time.unscaledTime + hold);
        }

        void Update()
        {
            if (Time.timeScale <= 0f && !SpringHitFeedback.HitstopActive)
            {
                Send(0f, 0f);
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (guardian)
            {
                bool diving = guardian.IsDiving;
                if (diving != wasDiving) Pulse(diving ? .4f : .55f, diving ? .15f : .3f, .06f);
                wasDiving = diving;
            }

            float danger = 0f;
            if (encounter)
            {
                if (encounter.Strikes > lastStrikes) Pulse(.8f, 1f, .12f);
                lastStrikes = encounter.Strikes;

                bool input = guardian && guardian.InputEnabled;
                if (wasInput && !input && !encounter.IsDefeated) Pulse(1f, 1f, .45f);
                wasInput = input;

                if (encounter.IsDefeated && !wasDefeated) Pulse(1f, .8f, .8f);
                wasDefeated = encounter.IsDefeated;

                // Тревога — редкое «сердцебиение» на низком моторе, чаще и сильнее ближе к обнаружению.
                float awareness = encounter.Awareness;
                if (awareness > .25f && !encounter.IsDefeated)
                {
                    float rate = Mathf.Lerp(1.1f, 2.4f, awareness);
                    float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * rate * Mathf.PI * 2f)), 8f);
                    danger = beat * Mathf.InverseLerp(.25f, 1f, awareness) * .35f;
                }
            }

            if (dragon)
            {
                bool retreating = dragon.InEncounterRetreat;
                if (wasRetreating && !retreating && encounter && !encounter.IsDefeated) Pulse(.55f, .2f, .35f);
                wasRetreating = retreating;
            }

            if (Time.unscaledTime >= holdUntil)
            {
                float fade = Mathf.Exp(-dt * 9f);
                low *= fade;
                high *= fade * fade;
            }
            Send(Mathf.Max(low, danger) * strength, high * strength);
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
        // The Input System can't drive gamepad motors on macOS; Apple's GameController haptics can.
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
