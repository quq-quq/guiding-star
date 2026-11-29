using UnityEngine;

namespace ShadowTan.Narrative
{
    // Вертикальный срез джема: «Новая игра» ведёт прямо в весну, минуя слайд-шоу.
    // Лежит в Resources, поэтому сцену главного меню менять не нужно. Выключить срез — снять флаг или удалить ассет.
    [CreateAssetMenu(menuName = "ShadowTan/Narrative/Vertical Slice Flow", fileName = "VerticalSliceFlow")]
    public sealed class VerticalSliceFlowConfig : ScriptableObject
    {
        public const string ResourceName = "VerticalSliceFlow";

        [Tooltip("Новая игра грузит springScene вместо первой сцены меню")]
        public bool startInSpring = true;
        [Tooltip("Сцена весны (должна быть в Build Profiles)")]
        public string springScene = "Spring_Qinglong";

        public static VerticalSliceFlowConfig Load() => Resources.Load<VerticalSliceFlowConfig>(ResourceName);
    }
}
