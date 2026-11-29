using UnityEngine;

namespace TanShadow.Winter
{
    // Шип становится препятствием и точкой зацепа после гибели змеи.
    [RequireComponent(typeof(Collider))]
    public sealed class XuanwuRidgeGrabPoint : MonoBehaviour
    {
        Collider surface;

        public bool Available
        {
            get => isActiveAndEnabled && surface != null && surface.enabled;
            set
            {
                if (surface == null) surface = GetComponent<Collider>();
                if (surface != null) surface.enabled = value;
            }
        }

        void Awake() => Available = false;
        void OnDisable() => Available = false;

        public Vector3 ClosestPoint(Vector3 position) => surface.ClosestPoint(position);
    }
}
