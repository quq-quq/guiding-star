using UnityEngine;

namespace TanShadow.Summer
{
    [DefaultExecutionOrder(850)]
    public sealed class ZhuqueTailFocus : MonoBehaviour
    {
        [SerializeField] ZhuqueBird bird;

        void LateUpdate()
        {
            if (bird != null)
                transform.position = bird.TailEnd;
        }
    }
}
