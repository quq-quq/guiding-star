using System.Collections.Generic;
using UnityEngine;

namespace TanShadow.GuidingStar
{
    // Слабое место босса, на которое указывает звезда. Вешается на кость или пустышку, которая следует за точкой.
    // Активных несколько — берётся с наибольшим priority, при равенстве ближайшее к звезде.
    [DisallowMultipleComponent]
    public sealed class WeakPoint : MonoBehaviour
    {
        [SerializeField] int priority;
        [SerializeField, Tooltip("Смещение от трансформа в его локальных осях, м")] Vector3 localOffset;

        static readonly List<WeakPoint> active = new List<WeakPoint>();

        public Vector3 Position => transform.TransformPoint(localOffset);

        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);

        public static WeakPoint Best(Vector3 from)
        {
            WeakPoint best = null;
            float bestDistance = float.MaxValue;
            foreach (var point in active)
            {
                float distance = (point.Position - from).sqrMagnitude;
                if (best == null || point.priority > best.priority || (point.priority == best.priority && distance < bestDistance))
                {
                    best = point;
                    bestDistance = distance;
                }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(.8f, .9f, 1f);
            Gizmos.DrawWireSphere(Position, .25f);
        }
    }
}
