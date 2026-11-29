using ShadowTan.Narrative;
using UnityEngine;

namespace TanShadow.Spring
{
    // Время прохождения весны: с первого кадра под управлением до победы, смерти включены.
    // Считает игровое время, поэтому пауза и остановка кадра в него не входят.
    [DisallowMultipleComponent]
    public sealed class SpringRunTimer : MonoBehaviour
    {
        public float Elapsed { get; private set; }
        public bool Running { get; private set; } = true;

        void Update()
        {
            if (Running && !LoadingCover.IsCovering) Elapsed += Time.deltaTime;
        }

        public void Stop() => Running = false;

        public static string Format(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int h = total / 3600, m = total / 60 % 60, s = total % 60;
            return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
        }
    }
}
