using UnityEngine;

namespace TanShadow.Winter
{
    // Пустышка слабого места Сюаньу для звезды-проводника: в фазе змеи — погремушка на конце хвоста,
    // в фазе черепахи — сердце. После победы гаснет.
    [DefaultExecutionOrder(850)]
    public sealed class XuanwuWeakPointFocus : MonoBehaviour
    {
        [SerializeField] XuanwuEncounter encounter;
        [SerializeField] Behaviour weakPoint;

        void LateUpdate()
        {
            if (encounter == null) return;
            bool defeated = encounter.State == XuanwuState.Defeated;
            if (weakPoint != null && weakPoint.enabled == defeated) weakPoint.enabled = !defeated;
            if (encounter.TurtlePhase && encounter.heart != null) transform.position = encounter.heart.position;
            else if (encounter.snake != null) transform.position = encounter.snake.RattlePosition;
        }
    }
}
