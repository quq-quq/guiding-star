using UnityEngine;

namespace TanShadow.Autumn
{
    // Железный столб на арене. Изначально основание в трещинах; каждый удар тигра добавляет трещины
    // и чуть «осыпает» основание. На последнем ударе столб падает на оглушённого тигра.
    // Трещины на грейбоксе — тонкие тёмные пластины на гранях основания (материал «Basal fractures»).
    public sealed class BaihuMonument : MonoBehaviour
    {
        [Tooltip("Коллайдер ствола: по нему считается попадание тигра")]
        public BoxCollider shaftCollider;
        [SerializeField] MeshRenderer artShaft;
        [SerializeField] Material[] crackStages;
        [SerializeField] Mesh damagedShaft;
        [Tooltip("Ударов до падения (должно совпадать с BaihuTuning.requiredHits)")]
        [Min(1)] public int stages = 4;
        [Tooltip("Насколько основание проседает с каждым ударом, м")]
        [Min(0)] public float sinkPerHit = 0.04f;
        [Tooltip("Наклон столба с каждым ударом, °")]
        [Min(0)] public float tiltPerHit = 0.8f;

        [SerializeField, Min(0f)] float impactShakeDegrees;
        [SerializeField] bool groundedFall;

        public int Hits { get; private set; }
        public bool HasFallen { get; private set; }

        MeshFilter shaftVisual;
        MeshRenderer shaftRenderer;
        Mesh originalShaft;
        Material originalMaterial;
        Vector3 restPosition;
        Quaternion restRotation;
        Vector3 pivot;
        Vector3 fallAxis;
        Quaternion fallStart;
        Vector3 fallStartPosition;
        float fallDegrees;
        float groundCorrection;
        Vector3 artRestPosition;
        Quaternion artRestRotation;
        Vector3 shakeAxis;
        float shakeStart = float.NegativeInfinity;
        const float ShakeDuration = .42f;

        void Awake()
        {
            restPosition = transform.position;
            restRotation = transform.rotation;
            if (shaftCollider != null)
            {
                shaftRenderer = artShaft ? artShaft : shaftCollider.GetComponent<MeshRenderer>();
                if (shaftRenderer != null) shaftVisual = shaftRenderer.GetComponent<MeshFilter>();
                if (shaftVisual != null) originalShaft = shaftVisual.sharedMesh;
                if (shaftRenderer != null) originalMaterial = shaftRenderer.sharedMaterial;
                if (artShaft)
                {
                    artRestPosition = artShaft.transform.localPosition;
                    artRestRotation = artShaft.transform.localRotation;
                }
            }
            ResetMonument();
        }

        public Bounds HitBounds => shaftCollider != null ? shaftCollider.bounds : new Bounds(transform.position, Vector3.one * 3f);

        // Ближайшая точка ствола у земли: туда тигр врезается и там лежит оглушённый.
        public Vector3 BasePointToward(Vector3 from)
        {
            var b = HitBounds;
            Vector3 p = b.ClosestPoint(new Vector3(from.x, b.min.y + 0.5f, from.z));
            p.y = b.min.y;
            return p;
        }

        public void ApplyHit(Vector3 tigerPosition)
        {
            if (HasFallen) return;
            Hits = Mathf.Min(Hits + 1, stages);
            ShowCracks();
            // Столб чуть проседает и клонится в сторону, откуда бил тигр.
            Vector3 away = transform.position - tigerPosition;
            away.y = 0f;
            Vector3 axis = away.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, away.normalized) : Vector3.right;
            transform.SetPositionAndRotation(
                restPosition + Vector3.down * sinkPerHit * Hits,
                Quaternion.AngleAxis(tiltPerHit * Hits, axis) * restRotation);
            PlayImpactShake(tigerPosition);
        }

        // Подготовить падение в сторону точки (туда, где лежит тигр).
        public void BeginFall(Vector3 toward)
        {
            StopShake();
            var b = HitBounds;
            Vector3 dir = toward - b.center;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            pivot = new Vector3(b.center.x, b.min.y, b.center.z) + dir * b.extents.x;
            fallAxis = Vector3.Cross(Vector3.up, dir);
            fallStart = transform.rotation;
            fallStartPosition = transform.position;
            fallDegrees = 88f;
            groundCorrection = 0f;
            if (!groundedFall || !shaftCollider) return;

            var shaft = shaftCollider.transform;
            var half = shaftCollider.size * .5f;
            float right = Vector3.Dot(shaft.right, dir);
            float forward = Vector3.Dot(shaft.forward, dir);
            pivot = shaft.TransformPoint(shaftCollider.center + new Vector3(
                Mathf.Abs(right) < .01f ? 0f : Mathf.Sign(right) * half.x,
                -half.y,
                Mathf.Abs(forward) < .01f ? 0f : Mathf.Sign(forward) * half.z));
            fallDegrees = 90f - Mathf.Atan2(Vector3.Dot(shaft.up, dir), Vector3.Dot(shaft.up, Vector3.up)) * Mathf.Rad2Deg;
            var endRotation = Quaternion.AngleAxis(fallDegrees, fallAxis);
            float lowest = float.PositiveInfinity;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = shaft.TransformPoint(shaftCollider.center + Vector3.Scale(half, new Vector3(x, y, z)));
                lowest = Mathf.Min(lowest, (pivot + endRotation * (corner - pivot)).y);
            }
            groundCorrection = restPosition.y - lowest;
        }

        // t от 0 до 1. Падение с ускорением, как у тяжёлого тела.
        public void SetFall(float t)
        {
            float eased = groundedFall ? t * t * Mathf.Lerp(.24f, 1f, t) : t * t;
            var rotation = Quaternion.AngleAxis(fallDegrees * eased, fallAxis);
            float correction = groundCorrection * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.78f, 1f, t));
            transform.SetPositionAndRotation(
                pivot + rotation * (fallStartPosition - pivot) + Vector3.up * correction, rotation * fallStart);
            if (t >= 1f) HasFallen = true;
        }

        public void ResetMonument()
        {
            StopShake();
            Hits = 0;
            HasFallen = false;
            transform.SetPositionAndRotation(restPosition, restRotation);
            ShowCracks();
        }

        public void PlayImpactShake(Vector3 from)
        {
            if (!artShaft || impactShakeDegrees <= 0f || HasFallen) return;

            var direction = Vector3.ProjectOnPlane(transform.position - from, Vector3.up).normalized;
            shakeAxis = direction.sqrMagnitude > .01f
                ? transform.InverseTransformDirection(Vector3.Cross(Vector3.up, direction))
                : Vector3.right;
            shakeStart = Time.unscaledTime;
        }

        void LateUpdate()
        {
            if (float.IsNegativeInfinity(shakeStart)) return;

            float elapsed = Time.unscaledTime - shakeStart;
            if (elapsed >= ShakeDuration)
            {
                StopShake();
                return;
            }

            float envelope = 1f - elapsed / ShakeDuration;
            float angle = Mathf.Sin(elapsed * 50f) * envelope * envelope * impactShakeDegrees;
            var delta = Quaternion.AngleAxis(angle, shakeAxis);
            artShaft.transform.SetLocalPositionAndRotation(delta * artRestPosition, delta * artRestRotation);
        }

        void StopShake()
        {
            if (float.IsNegativeInfinity(shakeStart)) return;

            shakeStart = float.NegativeInfinity;
            artShaft.transform.SetLocalPositionAndRotation(artRestPosition, artRestRotation);
        }

        void ShowCracks()
        {
            if (shaftRenderer != null)
                shaftRenderer.sharedMaterial = crackStages is { Length: > 0 }
                    ? crackStages[Mathf.Min(Hits, crackStages.Length - 1)]
                    : originalMaterial;
            if (shaftVisual != null)
                shaftVisual.sharedMesh = Hits >= stages && damagedShaft != null ? damagedShaft : originalShaft;
        }
    }
}
