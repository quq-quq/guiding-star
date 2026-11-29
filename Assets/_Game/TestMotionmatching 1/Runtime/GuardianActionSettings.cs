using UnityEngine;

namespace TanShadow.MotionMatchingLab
{
    // Numbers for starting an action (slash, dive, gesture) while moving. Without this asset the body stops dead
    // on the frame the action is requested.
    [CreateAssetMenu(menuName = "ShadowTan/Guardian action settings", fileName = "GuardianActionSettings")]
    public sealed class GuardianActionSettings : ScriptableObject
    {
        [Header("Остановка перед действием [Tbd]")]
        [Tooltip("[Tbd] За сколько секунд гасится скорость бега, когда нажат удар, нырок или жест. 0 — мгновенно (I-3: бег и удар несовместимы). Не больше IdleBridgeDuration (0,14 с), иначе скольжение дойдёт до самого удара.")]
        [Min(0f)] public float actionStopTime = .12f;
    }
}
