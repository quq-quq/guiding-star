using System;
using UnityEngine;

namespace TanShadow.Seasons
{
    // Приёмник Animation Events на аниматоре героини с motion matching (объект Idle внутри Guardian Player).
    // В клипах есть события шагов и окон удара; без приёмника Unity пишет ошибку на каждое событие.
    // Шаг отдаётся событием — к нему подключаются звук и снег из-под ног.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class GuardianAnimationEvents : MonoBehaviour
    {
        public event Action FootstepDetected;

        public void Footstep() => FootstepDetected?.Invoke();
        public void HitWindowOpen() { }
        public void HitWindowClose() { }
        public void RollEnd() { }
        public void StabImpact() { }
    }
}
