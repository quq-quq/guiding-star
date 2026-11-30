using ShadowTan.Narrative;
using ShadowTan.UI;
using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.UI;

namespace TanShadow.Player
{
    [DefaultExecutionOrder(900)]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WeakPointGuide : Graphic
    {
        [Header("Scene bindings")]
        [SerializeField] MotionLabGuardian guardian;
        [SerializeField] Transform leftPalm;
        [SerializeField] Transform weakPoint;
        [SerializeField] Camera gameplayCamera;

        [Header("Appearance")]
        [SerializeField, Min(0f)] float hoverHeight = .24f;
        [SerializeField, Min(1f)] float starRadius = 29f;
        [SerializeField, Range(0f, 1f)] float darkness = .79f;

        float visibility;
        float phase;
        Vector2 starPosition;
        Vector2 lineEnd;
        bool hasLine;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (Application.isPlaying && guardian != null && leftPalm != null && weakPoint != null)
                guardian.HoldPalmGesture = true;
        }

        protected override void OnDisable()
        {
            if (Application.isPlaying && guardian != null)
                guardian.HoldPalmGesture = false;
            visibility = 0f;
            phase = 0f;
            base.OnDisable();
        }

        void LateUpdate()
        {
            bool visible = guardian != null && guardian.PalmGuideVisible &&
                           Time.timeScale > 0f && !PauseMenu.IsPaused && !LoadingCover.IsCovering;
            if (visibility <= 0f && !visible)
                return;

            float dt = Time.unscaledDeltaTime;
            visibility = Mathf.MoveTowards(visibility, visible ? 1f : 0f, dt / (visible ? .30f : .16f));
            phase += dt;
            var view = gameplayCamera != null ? gameplayCamera : Camera.main;
            if (visibility > 0f && (view == null || leftPalm == null || !ProjectGuide(view)))
                visibility = 0f;
            if (visibility == 0f)
                phase = 0f;
            SetVerticesDirty();
        }

        bool ProjectGuide(Camera view)
        {
            Vector3 palmWorld = leftPalm.position + Vector3.up * (hoverHeight + Mathf.Sin(phase * 2.8f) * .025f);
            Vector3 palmScreen = view.WorldToScreenPoint(palmWorld);
            if (palmScreen.z <= view.nearClipPlane ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, palmScreen, null, out starPosition))
                return false;

            hasLine = weakPoint != null && weakPoint.gameObject.activeInHierarchy;
            if (!hasLine)
                return true;

            Vector3 aim = weakPoint.position;
            float nearDepth = Mathf.Max(view.nearClipPlane, .05f);
            float targetDepth = view.transform.InverseTransformPoint(aim).z;
            if (targetDepth < nearDepth)
                aim = Vector3.Lerp(palmWorld, aim, (palmScreen.z - nearDepth) / (palmScreen.z - targetDepth));
            Vector3 targetScreen = view.WorldToScreenPoint(aim);
            hasLine = RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, targetScreen, null, out lineEnd);
            lineEnd = LimitLineToScreen(starPosition, lineEnd, rectTransform.rect);
            return true;
        }

        static Vector2 LimitLineToScreen(Vector2 start, Vector2 end, Rect rect)
        {
            if (!rect.Contains(start))
                return end;

            Vector2 delta = end - start;
            float fraction = 1f;
            if (delta.x > 0f)
                fraction = Mathf.Min(fraction, (rect.xMax - start.x) / delta.x);
            else if (delta.x < 0f)
                fraction = Mathf.Min(fraction, (rect.xMin - start.x) / delta.x);
            if (delta.y > 0f)
                fraction = Mathf.Min(fraction, (rect.yMax - start.y) / delta.y);
            else if (delta.y < 0f)
                fraction = Mathf.Min(fraction, (rect.yMin - start.y) / delta.y);
            return start + delta * fraction;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (visibility <= 0f)
                return;

            float fade = Mathf.SmoothStep(0f, 1f, visibility);
            Rect bounds = rectTransform.rect;
            AddQuad(mesh, bounds.min, new Vector2(bounds.xMin, bounds.yMax), bounds.max,
                new Vector2(bounds.xMax, bounds.yMin), new Color(.018f, .026f, .045f, fade * darkness));

            if (hasLine)
            {
                AddLine(mesh, starPosition, lineEnd, 7f, new Color(.68f, .80f, 1f, fade * .10f));
                AddLine(mesh, starPosition, lineEnd, 3f, new Color(.79f, .89f, 1f, fade * .26f));
                float pixelsPerUnit = canvas != null ? canvas.scaleFactor : 1f;
                float coreWidth = Mathf.Max(1.35f, 1.5f / Mathf.Max(.1f, pixelsPerUnit));
                AddLine(mesh, starPosition, lineEnd, coreWidth, new Color(1f, 1f, 1f, fade * .96f));
            }

            float pulse = .5f + .5f * Mathf.Sin(phase * 4.2f);
            float radius = starRadius * Mathf.Lerp(.78f, 1f, fade) * (1f + pulse * .045f);
            var halo = new Color(.72f, .84f, 1f, fade * (.17f + .10f * pulse));
            AddHalo(mesh, starPosition, radius * 2.4f, halo);
            AddHalo(mesh, starPosition, radius * 1.48f, new Color(.87f, .93f, 1f, fade * .26f));
            AddStar(mesh, starPosition, radius, Mathf.Sin(phase * 1.5f) * .12f, fade);
        }

        static void AddLine(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 direction = to - from;
            if (direction.sqrMagnitude < .01f)
                return;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * (width * .5f);
            AddQuad(mesh, from - normal, from + normal, to + normal, to - normal, color);
        }

        static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        static void AddHalo(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            const int segments = 32;
            int first = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            var edge = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i < segments; i++)
                mesh.AddVert(center + Polar(i * (2f * Mathf.PI / segments)) * radius, edge, Vector2.zero);
            for (int i = 0; i < segments; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % segments);
        }

        static void AddStar(VertexHelper mesh, Vector2 center, float radius, float angle, float fade)
        {
            var white = new Color(1f, 1f, 1f, fade);
            for (int i = 0; i < 10; i++)
            {
                Vector2 a = StarVertex(center, radius, angle, i);
                Vector2 b = StarVertex(center, radius, angle, i + 1);
                Color facet = i % 2 == 0
                    ? new Color(.96f, .985f, 1f, fade)
                    : new Color(.72f, .84f, .98f, fade);
                int first = mesh.currentVertCount;
                mesh.AddVert(center, white, Vector2.zero);
                mesh.AddVert(a, facet, Vector2.zero);
                mesh.AddVert(b, facet, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                AddLine(mesh, a, b, 1.3f, white);
            }
        }

        static Vector2 StarVertex(Vector2 center, float radius, float angle, int i) =>
            center + Polar(Mathf.PI * .5f + angle - i * Mathf.PI / 5f) * (i % 2 == 0 ? radius : radius * .45f);

        static Vector2 Polar(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }
}
