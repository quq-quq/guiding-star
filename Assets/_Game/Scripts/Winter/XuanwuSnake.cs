using System.Collections.Generic;
using UnityEngine;

namespace TanShadow.Winter
{
    // Тело змеи Сюаньу под снегом (ARCHITECTURE §13.4.4). Суставы скелета WinterSnakeRig идут цепочкой
    // по следу головы: каждый сустав стоит на своём расстоянии вдоль пройденного пути и на той же высоте
    // над снегом, что и в позе сцены, — поэтому над снегом видны только хребты.
    // Поза, в которой змея лежит в сцене, — она же поза гибели (DeathPoseSpline): после гибели тело
    // плавно возвращается в неё.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WinterSnakeRig))]
    public sealed class XuanwuSnake : MonoBehaviour
    {
        [Tooltip("Террейны, по которым ползёт змея")]
        public Terrain[] terrains;

        WinterSnakeRig rig;
        Transform[] chain;            // голова, позвонки, хвост, кончик погремушки
        Vector3[] restPos;
        Quaternion[] restRot;
        Quaternion[] rotOffset;       // поворот сустава относительно направления на предыдущий сустав
        float[] arc;                  // расстояние от головы вдоль тела в позе сцены
        float[] restLift;             // высота сустава над снегом в позе сцены
        Vector3 restRootPos;
        Quaternion restRootRot;
        Vector3 rootOffset;           // корень относительно первого позвонка

        readonly List<Vector3> trail = new List<Vector3>();   // след головы, последняя точка — голова
        Vector3 heading;

        public float BodyLength => arc[arc.Length - 1];
        public Vector3 HeadPosition => chain[0].position;
        public Vector3 HeadGround => trail[trail.Count - 1];
        public Vector3 Heading => heading;
        public Vector3 RattlePosition => chain[chain.Length - 1].position;
        public int JointCount => chain.Length;
        public Vector3 JointPosition(int i) => chain[Mathf.Clamp(i, 0, chain.Length - 1)].position;

        void Awake()
        {
            rig = GetComponent<WinterSnakeRig>();
            var list = new List<Transform> { rig.Head };
            foreach (var joint in rig.BodyJoints) if (joint != null) list.Add(joint);
            if (rig.RattleTip != null) list.Add(rig.RattleTip);
            chain = list.ToArray();

            int n = chain.Length;
            restPos = new Vector3[n];
            restRot = new Quaternion[n];
            rotOffset = new Quaternion[n];
            arc = new float[n];
            restLift = new float[n];
            for (int i = 0; i < n; i++)
            {
                restPos[i] = chain[i].position;
                restRot[i] = chain[i].rotation;
                restLift[i] = restPos[i].y - Ground(restPos[i]);
                if (i > 0) arc[i] = arc[i - 1] + Flat(restPos[i] - restPos[i - 1]).magnitude;
            }
            for (int i = 0; i < n; i++) rotOffset[i] = Quaternion.Inverse(Look(Direction(restPos, i))) * restRot[i];
            restRootPos = rig.Root.position;
            restRootRot = rig.Root.rotation;
            rootOffset = restRootPos - restPos[Mathf.Min(1, n - 1)];
            ResetToRest();
        }

        // Змея лежит как в сцене; след начинается из этой позы.
        public void ResetToRest()
        {
            rig.Root.SetPositionAndRotation(restRootPos, restRootRot);
            ApplyPose(restPos, restRot);
            trail.Clear();
            for (int i = chain.Length - 1; i >= 0; i--) trail.Add(Flat(restPos[i]));
            heading = Flat(restPos[0] - restPos[Mathf.Min(1, chain.Length - 1)]).normalized;
            if (heading.sqrMagnitude < 0.5f) heading = Vector3.forward;
        }

        // Голова ползёт под снегом к цели, поворачивая не быстрее turnRate и не выходя из круга roam.
        public void Crawl(Vector3 target, float speed, float turnRate, Vector3 roamCenter, float roamRadius, float dt)
        {
            Vector3 head = HeadGround;
            Vector3 want = Flat(target - head);
            Vector3 fromCenter = Flat(head - roamCenter);
            // За краем панциря змея заворачивает внутрь, даже если героиня снаружи. До края — ползёт куда угодно,
            // иначе героиня у самого края (выход с подъёма) недосягаема.
            float edge = Mathf.InverseLerp(roamRadius, roamRadius + 25f, fromCenter.magnitude);
            if (edge > 0f) want = Vector3.Lerp(want.normalized, -fromCenter.normalized, edge);
            if (want.sqrMagnitude > 0.0001f)
                heading = Vector3.RotateTowards(heading, want.normalized, turnRate * Mathf.Deg2Rad * dt, 0f);
            Advance(speed * dt);
        }

        // Голова идёт прямо, не поворачивая (проход мимо после броска).
        public void Glide(float speed, float dt) => Advance(speed * dt);

        void Advance(float distance)
        {
            Vector3 next = HeadGround + heading * distance;
            if (Flat(next - HeadGround).sqrMagnitude < 0.0001f) return;
            trail.Add(next);
            // Хватит следа на длину тела с запасом.
            float total = 0f;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                total += (trail[i] - trail[i - 1]).magnitude;
                if (total > BodyLength + 30f) { trail.RemoveRange(0, i - 1); break; }
            }
        }

        // Поставить тело по следу. headBury — насколько голова ниже своей обычной высоты.
        // tailExpose 0..1 — насколько хвост вынырнул: кончик погремушки поднимается до tailHeight над снегом,
        // соседние суставы хвоста — плавно меньше. headOverride — голова в этой точке (бросок).
        public void Pose(float headBury, float tailExpose, int tailJoints, float tailHeight, Vector3? headOverride = null)
        {
            int n = chain.Length;
            var pos = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = SampleTrail(arc[i]);
                float ground = Ground(p);
                p.y = ground + restLift[i];
                if (i == 0) p.y -= headBury;
                int fromTail = n - 1 - i;
                if (tailExpose > 0f && fromTail < tailJoints)
                {
                    float k = 1f - fromTail / (float)Mathf.Max(1, tailJoints);
                    p.y = Mathf.Lerp(p.y, ground + tailHeight * k, tailExpose * Mathf.SmoothStep(0f, 1f, k));
                }
                pos[i] = p;
            }
            if (headOverride.HasValue)
            {
                Vector3 delta = headOverride.Value - pos[0];
                const int neck = 5;
                for (int i = 0; i < Mathf.Min(neck, n); i++)
                    pos[i] += delta * Mathf.SmoothStep(1f, 0f, i / (float)neck);
            }
            var rot = new Quaternion[n];
            for (int i = 0; i < n; i++) rot[i] = Look(Direction(pos, i)) * rotOffset[i];
            rig.Root.SetPositionAndRotation(pos[Mathf.Min(1, n - 1)] + rootOffset, restRootRot);
            ApplyPose(pos, rot);
        }

        public void ShakeRattle(float time, float exposure)
        {
            Transform anchor = rig.RattleAnchor;
            if (anchor == null) return;

            float phase = time * 9f * (2f * Mathf.PI);
            float yaw = 9f * Mathf.Sin(phase) * exposure;
            anchor.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * anchor.rotation;
        }

        // Плавное приведение к позе гибели: t от 0 (как сейчас) до 1 (поза сцены).
        public void BlendToRest(Vector3[] fromPos, Quaternion[] fromRot, float t)
        {
            int n = chain.Length;
            var pos = new Vector3[n];
            var rot = new Quaternion[n];
            float k = Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < n; i++)
            {
                pos[i] = Vector3.Lerp(fromPos[i], restPos[i], k);
                rot[i] = Quaternion.Slerp(fromRot[i], restRot[i], k);
            }
            if (t >= 1f) rig.Root.SetPositionAndRotation(restRootPos, restRootRot);
            ApplyPose(pos, rot);
        }

        public void Capture(out Vector3[] pos, out Quaternion[] rot)
        {
            pos = new Vector3[chain.Length];
            rot = new Quaternion[chain.Length];
            for (int i = 0; i < chain.Length; i++) { pos[i] = chain[i].position; rot[i] = chain[i].rotation; }
        }

        public void SetJaw(float degrees) => rig.SetJawAngle(degrees);

        void ApplyPose(Vector3[] pos, Quaternion[] rot)
        {
            // Родители раньше детей: голова и первый позвонок — дети корня, позвонки — цепочка.
            for (int i = 0; i < chain.Length; i++) chain[i].SetPositionAndRotation(pos[i], rot[i]);
        }

        Vector3 SampleTrail(float distanceFromHead)
        {
            float left = distanceFromHead;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                float seg = (trail[i] - trail[i - 1]).magnitude;
                if (left <= seg) return Vector3.Lerp(trail[i], trail[i - 1], seg > 0.0001f ? left / seg : 0f);
                left -= seg;
            }
            return trail[0];
        }

        // Куда «смотрит» сустав: на предыдущий (к голове); голова — вперёд от шеи.
        static Vector3 Direction(Vector3[] pos, int i)
        {
            if (pos.Length < 2) return Vector3.forward;
            Vector3 d = i == 0 ? pos[0] - pos[1] : pos[i - 1] - pos[i];
            return d.sqrMagnitude > 0.0001f ? d : Vector3.forward;
        }

        static Quaternion Look(Vector3 dir) => Quaternion.LookRotation(dir.normalized, Vector3.up);

        public float Ground(Vector3 p)
        {
            foreach (var t in terrains)
            {
                if (t == null) continue;
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z)
                    return t.SampleHeight(p) + o.y;
            }
            return p.y;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
