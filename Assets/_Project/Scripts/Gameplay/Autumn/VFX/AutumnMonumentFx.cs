using UnityEngine;

namespace ShadowTan.Gameplay.Autumn
{
    [DisallowMultipleComponent]
    public sealed class AutumnMonumentFx : MonoBehaviour
    {
        [SerializeField] ParticleSystem impactDust;
        [SerializeField] ParticleSystem shards;
        [SerializeField] AutumnMonumentVolume volumeDust;
        [SerializeField] BoxCollider monumentShaft;
        [SerializeField] LayerMask arenaGroundMask;
        [SerializeField, Range(0f, 1f)] float impactHeight = .31f;
        [SerializeField] LayerMask groundMask = ~0;

        Vector3 Ground(Vector3 point)
        {
            return Physics.Raycast(point + Vector3.up * 0.75f, Vector3.down, out var hit,
                2f, groundMask, QueryTriggerInteraction.Ignore)
                ? hit.point + hit.normal * 0.045f
                : point + Vector3.up * 0.045f;
        }

        Vector3 ArenaGround(Vector3 point)
        {
            return Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out var hit,
                5f, arenaGroundMask, QueryTriggerInteraction.Ignore)
                ? hit.point + hit.normal * .055f
                : point + Vector3.up * .055f;
        }

        public void ClearVolume()
        {
            if (volumeDust) volumeDust.Stop();
        }

        public void Landing(Vector3 point)
        {
            AutumnParticles.Emit(impactDust, Ground(point), Vector3.up * 0.32f, 14, .96f, .53f, .57f, 1f);
        }

        public void Takeoff(Vector3 point, Vector3 direction)
        {
            AutumnParticles.Emit(impactDust, Ground(point), -direction + Vector3.up * .23f, 10, 1.65f, .29f, .40f, .6f);
        }

        public void Hit(Vector3 point)
        {
            if (!monumentShaft)
            {
                Landing(point);
                AutumnParticles.Emit(shards, point + Vector3.up * .38f, Vector3.up * .85f, 11, 1.8f, .08f, .75f, 1f);
                return;
            }

            var shaft = monumentShaft.transform;
            var outward = Vector3.ProjectOnPlane(point - shaft.position, Vector3.up).normalized;
            if (outward.sqrMagnitude < .01f) outward = shaft.forward;
            var center = shaft.TransformPoint(monumentShaft.center +
                Vector3.up * (monumentShaft.size.y * (impactHeight - .5f)));
            Vector3 raised = monumentShaft.ClosestPoint(center + outward * monumentShaft.bounds.size.magnitude);
            raised += outward * .22f;
            var ground = ArenaGround(point) + outward * .35f;
            if (!volumeDust || !volumeDust.Impact(ground, raised, outward))
            {
                AutumnParticles.Emit(impactDust, raised, outward + Vector3.up * .09f, 38, 4f, 1.55f, .82f, .57f);
                AutumnParticles.Emit(impactDust, ground, outward * .72f + Vector3.up * .27f,
                    41, 3.2f, 2.25f, 1.23f, .72f);
            }
            AutumnParticles.Emit(shards, raised, outward * .84f + Vector3.up * .36f, 16, 5.3f, .17f, .95f, .78f);
        }

        public void MonumentLanded(Vector3 point)
        {
            if (!monumentShaft)
            {
                AutumnParticles.Emit(impactDust, Ground(point), Vector3.up * .62f, 28, 1.25f, .72f, .85f, 1f);
                return;
            }

            var shaft = monumentShaft.transform;
            float height = monumentShaft.size.y * Mathf.Abs(shaft.lossyScale.y);
            var direction = Vector3.ProjectOnPlane(shaft.up, Vector3.up).normalized;
            var across = Vector3.Cross(Vector3.up, direction);
            Vector3 dimensions = Vector3.Scale(monumentShaft.size, shaft.lossyScale);
            float halfWidth = .64f * (dimensions.x * Mathf.Abs(Vector3.Dot(across, shaft.right))
                + dimensions.z * Mathf.Abs(Vector3.Dot(across, shaft.forward)));
            var foot = shaft.position;
            foot.y = point.y;
            if (volumeDust && volumeDust.Landing(ArenaGround(foot), direction, height, halfWidth * 2f)) return;

            for (int i = 0; i < 6; i++)
            {
                Vector3 section = foot + direction * ((i + .65f) / 6f * height);
                Vector3 left = ArenaGround(section - across * halfWidth);
                Vector3 right = ArenaGround(section + across * halfWidth);
                AutumnParticles.Emit(impactDust, left, -across * .75f + Vector3.up * .38f, 12, 4.3f, 2.85f, 1.30f, .66f);
                AutumnParticles.Emit(impactDust, right, across * .75f + Vector3.up * .38f, 12, 4.3f, 2.85f, 1.30f, .66f);
            }
        }
    }
}
