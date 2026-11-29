using System;
using UnityEngine;

namespace TanShadow.MotionMatchingLab
{
    // Receiver for the animation events baked into the Guardian clips (Footstep in Walk and Run).
    // Dust and soft-step effects are driven by toe height in HeroVfx, so nothing else listens yet.
    [DisallowMultipleComponent]
    public sealed class GuardianAnimationEvents : MonoBehaviour
    {
        public event Action FootstepDetected;

        public void Footstep() => FootstepDetected?.Invoke();
    }
}
