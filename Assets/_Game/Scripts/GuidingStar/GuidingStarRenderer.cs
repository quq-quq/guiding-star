using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TanShadow.GuidingStar
{
    // Всё рисуется процедурно, без объектов в сцене: каждый кадр собираются три меша в координатах относительно камеры
    // (ореолы за звездой, линия и грани, звезда, искры перед ней) и рисуются поверх уже обработанного кадра без теста глубины.
    sealed class GuidingStarRenderer : IDisposable
    {
        const int CopyPass = 0, DarkenPass = 1, GlowPass = 2, LinePass = 3, StarPass = 4;
        const float ReferenceHeight = 1080f;
        enum Shape { Disc = 0, Ring = 1, Sparkle = 2, Streak = 3, Diamond = 4 }

        readonly Material material;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly MeshBuilder back = new MeshBuilder("Guiding star glow (back)");
        readonly MeshBuilder lines = new MeshBuilder("Guiding star lines");
        readonly MeshBuilder star = new MeshBuilder("Guiding star");
        readonly MeshBuilder front = new MeshBuilder("Guiding star glow (front)");
        readonly Vector3[] rim = new Vector3[10];

        Camera camera;
        Vector3 cameraPosition, cameraRight, cameraUp, cameraForward;
        Matrix4x4 viewProjection;
        Vector2 screen;
        float pixelScale, tanHalfFov;

        public GuidingStarRenderer(Shader shader) => material = CoreUtils.CreateEngineMaterial(shader);

        public void Render(CustomPassContext ctx, RTHandle copy, GuidingStar guide)
        {
            var c = guide.Config;
            Setup(ctx);
            float fade = Mathf.SmoothStep(0f, 1f, guide.Visibility);
            float t = guide.Time;
            float pulse = Pulse(t, c.pulsePeriod);
            Vector3 starPos = guide.StarPosition;
            bool starOnScreen = Project(starPos, out Vector2 starPixel);

            // Затемнение мира: копия кадра пиксель в пиксель и обратно с обесцвечиванием, светлым пятном и волной.
            block.SetTexture("_GuideCopy", ctx.cameraColorBuffer);
            HDUtils.DrawFullScreen(ctx.cmd, material, copy, block, CopyPass);
            float wave = c.waveSeconds > 0f ? Mathf.Clamp01(guide.VisibleTime / c.waveSeconds) : 1f;
            block.SetTexture("_GuideSource", copy);
            block.SetVector("_GuideStarPixel", new Vector4(starPixel.x, starPixel.y, starOnScreen ? 1f : 0f, screen.y));
            block.SetVector("_GuideDarken", new Vector4(fade * c.darkness, c.desaturation, c.lightRadius, c.lightStrength * (1f + pulse * c.pulseScale)));
            block.SetVector("_GuideWave", new Vector4(wave * 1.6f, c.waveWidth, c.waveStrength * fade * (1f - wave) * (1f - wave), 0f));
            block.SetColor("_GuideTint", c.darkTint);
            block.SetColor("_GuideGlow", c.glowColor);
            block.SetFloat("_GuideFade", fade);
            HDUtils.DrawFullScreen(ctx.cmd, material, ctx.cameraColorBuffer, block, DarkenPass);

            back.Clear(); lines.Clear(); star.Clear(); front.Clear();
            float grow = Mathf.Lerp(c.appearScale, 1f, EaseOutBack(Mathf.Clamp01(guide.VisibleTime / Mathf.Max(.01f, c.fadeInSeconds * 1.4f))));
            float radius = c.starRadius * grow * (1f + pulse * c.pulseScale);
            Vector3 center = starPos - cameraPosition;

            BuildGlows(c, center, radius, fade, pulse, t, guide.VisibleTime);
            if (guide.HasTarget) BuildLine(c, guide, center, radius, fade, t);
            BuildStar(c, center, radius, fade, t);
            BuildFront(c, center, radius, fade, t);

            block.SetMatrix("_GuideViewProj", viewProjection);
            Draw(ctx, back, GlowPass);
            Draw(ctx, lines, LinePass);
            Draw(ctx, star, StarPass);
            Draw(ctx, front, GlowPass);
        }

        void Setup(CustomPassContext ctx)
        {
            camera = ctx.hdCamera.camera;
            var view = camera.transform;
            cameraPosition = view.position;
            cameraRight = view.right;
            cameraUp = view.up;
            cameraForward = view.forward;
            screen = new Vector2(camera.pixelWidth, camera.pixelHeight); // итоговый размер, после апскейла
            pixelScale = screen.y / ReferenceHeight;
            tanHalfFov = Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad);
            viewProjection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, true) * camera.worldToCameraMatrix * Matrix4x4.Translate(cameraPosition);
        }

        void Draw(CustomPassContext ctx, MeshBuilder mesh, int pass)
        {
            if (mesh.Empty) return;
            ctx.cmd.DrawMesh(mesh.Apply(), Matrix4x4.identity, material, 0, pass, block);
        }

        // ---------------- Слои ----------------

        void BuildGlows(GuidingStarConfig c, Vector3 center, float radius, float fade, float pulse, float t, float shownTime)
        {
            float breathe = .85f + .15f * pulse;
            Billboard(back, center, c.hazeSize * radius, c.hazeColor, c.hazeAlpha * fade * breathe, Shape.Disc);
            Billboard(back, center, c.auraSize * radius, c.glowColor, c.auraAlpha * fade * (.75f + .25f * pulse), Shape.Disc);
            Quad(back, center, cameraRight * c.streakSize.x * radius, cameraUp * c.streakSize.y * radius, c.glowColor, c.streakAlpha * fade * breathe, Shape.Streak, 0f);
            Billboard(back, center, c.innerGlowSize * radius, c.coreColor, c.innerGlowAlpha * fade, Shape.Disc);

            // Кольцо пульса расходится от звезды раз в период.
            float phase = c.pulsePeriod > 0f ? Mathf.Repeat(t / c.pulsePeriod, 1f) : 0f;
            float ringRadius = Mathf.Lerp(c.pulseRingSize.x, c.pulseRingSize.y, EaseOut(phase)) * radius;
            Quad(back, center, cameraRight * ringRadius, cameraUp * ringRadius, c.glowColor, c.pulseRingAlpha * fade * (1f - phase) * (1f - phase), Shape.Ring, .045f);

            // Вспышка при появлении.
            float flash = c.flashSeconds > 0f ? 1f - Mathf.Clamp01(shownTime / c.flashSeconds) : 0f;
            if (flash > 0f) Billboard(back, center, c.flashSize * radius * (1.2f - .4f * flash), c.coreColor, c.flashAlpha * flash * flash, Shape.Disc);
        }

        void BuildFront(GuidingStarConfig c, Vector3 center, float radius, float fade, float t)
        {
            float spin = t * c.sparkleSpin * Mathf.Deg2Rad;
            Vector3 right = cameraRight * Mathf.Cos(spin) + cameraUp * Mathf.Sin(spin);
            Vector3 up = Vector3.Cross(-cameraForward, right);
            float twinkle = .8f + .2f * Mathf.Sin(t * 5.3f);
            Quad(front, center, right * c.sparkleSize * radius, up * c.sparkleSize * radius, c.coreColor, c.sparkleAlpha * fade * twinkle, Shape.Sparkle, 0f);

            for (int i = 0; i < c.moteCount; i++)
            {
                float seed = i * 12.9898f;
                float orbit = Mathf.Lerp(c.moteOrbit.x, c.moteOrbit.y, Hash(seed)) * radius;
                float speed = c.moteSpeed * (Hash(seed + 1f) > .5f ? 1f : -1f) * Mathf.Lerp(.6f, 1.4f, Hash(seed + 2f));
                float angle = Hash(seed + 3f) * Mathf.PI * 2f + t * speed;
                var tilt = Quaternion.AngleAxis(Hash(seed + 4f) * 140f - 70f, cameraRight) * Quaternion.AngleAxis(Hash(seed + 5f) * 360f, cameraForward);
                Vector3 offset = tilt * (cameraRight * Mathf.Cos(angle) + cameraForward * Mathf.Sin(angle)) * orbit;
                float twinkleMote = Mathf.Pow(.5f + .5f * Mathf.Sin(t * Mathf.Lerp(2f, 6f, Hash(seed + 6f)) + seed), 3f);
                float behind = Vector3.Dot(offset, cameraForward) > 0f ? .45f : 1f;
                Billboard(front, center + offset, c.moteSize * radius * (.6f + .6f * twinkleMote), c.coreColor, c.moteAlpha * fade * twinkleMote * behind, Shape.Sparkle);
            }
        }

        void BuildStar(GuidingStarConfig c, Vector3 center, float radius, float fade, float t)
        {
            float roll = t * c.spinSpeed * Mathf.Deg2Rad;
            float yaw = Mathf.Sin(t * c.wobbleSpeed) * c.wobbleAngle;
            Vector3 toCamera = -center.normalized;
            var frame = Quaternion.AngleAxis(yaw, cameraUp);
            Vector3 normal = frame * toCamera;
            Vector3 axisX = frame * cameraRight, axisY = frame * cameraUp;
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * .5f + roll - i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? radius : radius * c.innerRatio;
                rim[i] = center + (axisX * Mathf.Cos(angle) + axisY * Mathf.Sin(angle)) * r;
            }
            Vector3 apex = center + normal * radius * c.facetDepth;
            // Свет на гранях медленно обходит звезду: грани переливаются.
            Vector3 light = (Quaternion.AngleAxis(t * 40f, toCamera) * (cameraUp * .7f - cameraRight * .45f) + toCamera * .8f).normalized;
            var core = c.coreColor * fade;
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % 10];
                Vector3 facetNormal = Vector3.Cross(b - apex, a - apex).normalized;
                if (Vector3.Dot(facetNormal, toCamera) < 0f) facetNormal = -facetNormal;
                float lit = Mathf.Clamp01(.5f + .5f * Vector3.Dot(facetNormal, light));
                var facet = Color.Lerp(c.facetShade, c.facetLight, lit * lit) * fade;
                facet.a = fade;
                var edge = facet * .82f;
                edge.a = fade;
                star.Triangle(apex, a, b, core, edge, edge);
            }
            for (int i = 0; i < 10; i++)
                Segment(lines, rim[i], rim[(i + 1) % 10], c.lineCoreWidth * .8f, c.lineCoreWidth * .8f, c.coreColor, .9f * fade, 0f);
        }

        void BuildLine(GuidingStarConfig c, GuidingStar guide, Vector3 center, float radius, float fade, float t)
        {
            Vector3 target = guide.TargetPosition - cameraPosition;
            float near = Mathf.Max(camera.nearClipPlane * 2f, .05f);
            float startDepth = Vector3.Dot(center, cameraForward), endDepth = Vector3.Dot(target, cameraForward);
            bool targetVisible = endDepth > near;
            if (!targetVisible)
            {
                if (startDepth <= near) return;
                target = Vector3.Lerp(center, target, (startDepth - near) / (startDepth - endDepth));
            }
            Vector3 direction = (target - center).normalized;
            Vector3 start = center + direction * radius * c.lineStartOffset;
            float reveal = c.lineDrawSeconds > 0f ? EaseOut(Mathf.Clamp01(guide.TargetTime / c.lineDrawSeconds)) : 1f;
            Ribbon(c, start, target, reveal, fade, t);

            if (!targetVisible || reveal < 1f || !Project(target + cameraPosition, out _)) return;
            float hit = Mathf.Clamp01((guide.TargetTime - c.lineDrawSeconds) / .35f);
            float pulse = Pulse(t + .4f, c.pulsePeriod);
            float px = WorldPerPixel(target) * pixelScale;
            float size = c.reticleSize * px * (1f + .12f * pulse) * Mathf.Lerp(2.2f, 1f, EaseOut(hit));
            Quad(front, target, cameraRight * size, cameraUp * size, c.coreColor, c.reticleAlpha * fade * hit, Shape.Ring, .09f);
            Quad(front, target, cameraRight * size * .45f, cameraUp * size * .45f, c.coreColor, c.reticleAlpha * fade * hit, Shape.Diamond, 0f);
            Billboard(front, target, size * 2.4f, c.glowColor, .25f * fade * hit, Shape.Disc);
            float ping = c.pulsePeriod > 0f ? Mathf.Repeat((t + .4f) / c.pulsePeriod, 1f) : 0f;
            float pingSize = Mathf.Lerp(c.reticleSize, c.reticlePingSize, EaseOut(ping)) * px;
            Quad(front, target, cameraRight * pingSize, cameraUp * pingSize, c.glowColor, .5f * fade * hit * (1f - ping) * (1f - ping), Shape.Ring, .05f);
        }

        // Лента к цели: ширина в пикселях постоянна на любой глубине; вдоль неё бегут импульсы.
        void Ribbon(GuidingStarConfig c, Vector3 from, Vector3 to, float reveal, float fade, float t)
        {
            const int segments = 40;
            float total = 0f;
            Vector2 previous = Vector2.zero;
            int first = lines.Count;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                Vector3 point = Vector3.Lerp(from, to, u);
                Project(point + cameraPosition, out Vector2 pixel);
                if (i > 0) total += Vector2.Distance(previous, pixel);
                previous = pixel;
                Vector3 side = Vector3.Cross(to - from, point).normalized * (c.lineGlowWidth * .5f * pixelScale * WorldPerPixel(point + cameraPosition));
                var color = c.coreColor;
                color.a = c.lineAlpha * fade;
                var data = new Vector4(reveal, c.flowBoost, c.lineGlowAlpha, 0f);
                var info = new Vector2(total / pixelScale, c.lineCoreWidth / c.lineGlowWidth);
                lines.Vertex(point - side, color, new Vector2(u, -1f), info, data);
                lines.Vertex(point + side, color, new Vector2(u, 1f), info, data);
                if (i > 0) lines.Quad(first + (i - 1) * 2, first + (i - 1) * 2 + 1, first + i * 2 + 1, first + i * 2);
            }
            block.SetVector("_GuideFlow", new Vector4(c.flowSpacing, c.flowSpeed, t, total / pixelScale));
        }

        void Segment(MeshBuilder mesh, Vector3 from, Vector3 to, float coreWidth, float width, Color color, float alpha, float glow)
        {
            int first = mesh.Count;
            color.a = alpha;
            var data = new Vector4(1f, 0f, glow, 1f);
            var info = new Vector2(0f, Mathf.Clamp01(coreWidth / Mathf.Max(.01f, width)));
            Vector3 sideA = Vector3.Cross(to - from, from).normalized * (width * .5f * pixelScale * WorldPerPixel(from + cameraPosition));
            Vector3 sideB = Vector3.Cross(to - from, to).normalized * (width * .5f * pixelScale * WorldPerPixel(to + cameraPosition));
            mesh.Vertex(from - sideA, color, new Vector2(0f, -1f), info, data);
            mesh.Vertex(from + sideA, color, new Vector2(0f, 1f), info, data);
            mesh.Vertex(to + sideB, color, new Vector2(1f, 1f), info, data);
            mesh.Vertex(to - sideB, color, new Vector2(1f, -1f), info, data);
            mesh.Quad(first, first + 1, first + 2, first + 3);
        }

        void Billboard(MeshBuilder mesh, Vector3 center, float halfSize, Color color, float alpha, Shape shape) =>
            Quad(mesh, center, cameraRight * halfSize, cameraUp * halfSize, color, alpha, shape, 0f);

        static void Quad(MeshBuilder mesh, Vector3 center, Vector3 right, Vector3 up, Color color, float alpha, Shape shape, float param)
        {
            if (alpha <= .001f) return;
            int first = mesh.Count;
            color.a = alpha;
            var info = new Vector2((float)shape, param);
            mesh.Vertex(center - right - up, color, new Vector2(-1f, -1f), info, Vector4.zero);
            mesh.Vertex(center - right + up, color, new Vector2(-1f, 1f), info, Vector4.zero);
            mesh.Vertex(center + right + up, color, new Vector2(1f, 1f), info, Vector4.zero);
            mesh.Vertex(center + right - up, color, new Vector2(1f, -1f), info, Vector4.zero);
            mesh.Quad(first, first + 1, first + 2, first + 3);
        }

        // ---------------- Математика ----------------

        float WorldPerPixel(Vector3 world)
        {
            float depth = Mathf.Max(.01f, Vector3.Dot(world - cameraPosition, cameraForward));
            return 2f * depth * tanHalfFov / Mathf.Max(1f, screen.y);
        }

        // Пиксель в той же системе, что и SV_Position шейдера (растеризация через тот же viewProjection).
        bool Project(Vector3 world, out Vector2 pixel)
        {
            Vector4 clip = viewProjection * new Vector4(world.x - cameraPosition.x, world.y - cameraPosition.y, world.z - cameraPosition.z, 1f);
            if (clip.w <= .0001f) { pixel = Vector2.zero; return false; }
            float x = clip.x / clip.w, y = clip.y / clip.w;
            pixel = new Vector2((x * .5f + .5f) * screen.x, (SystemInfo.graphicsUVStartsAtTop ? .5f - .5f * y : .5f + .5f * y) * screen.y);
            return true;
        }

        static float Pulse(float t, float period) => period > 0f ? Mathf.Pow(.5f + .5f * Mathf.Cos(t / period * Mathf.PI * 2f), 2f) : 0f;
        static float EaseOut(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
        static float Hash(float n) => Mathf.Repeat(Mathf.Sin(n) * 43758.5453f, 1f);

        public void Dispose()
        {
            CoreUtils.Destroy(material);
            back.Dispose(); lines.Dispose(); star.Dispose(); front.Dispose();
        }

        sealed class MeshBuilder : IDisposable
        {
            readonly Mesh mesh;
            readonly List<Vector3> positions = new List<Vector3>();
            readonly List<Color> colors = new List<Color>();
            readonly List<Vector2> uv0 = new List<Vector2>(), uv1 = new List<Vector2>();
            readonly List<Vector4> uv2 = new List<Vector4>();
            readonly List<int> indices = new List<int>();

            public MeshBuilder(string name)
            {
                mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                mesh.MarkDynamic();
            }

            public int Count => positions.Count;
            public bool Empty => indices.Count == 0;

            public void Clear()
            {
                positions.Clear(); colors.Clear(); uv0.Clear(); uv1.Clear(); uv2.Clear(); indices.Clear();
            }

            public void Vertex(Vector3 position, Color color, Vector2 a, Vector2 b, Vector4 c)
            {
                positions.Add(position); colors.Add(color); uv0.Add(a); uv1.Add(b); uv2.Add(c);
            }

            public void Quad(int a, int b, int c, int d)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
                indices.Add(a); indices.Add(c); indices.Add(d);
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            {
                int first = positions.Count;
                Vertex(a, ca, Vector2.zero, Vector2.zero, Vector4.zero);
                Vertex(b, cb, Vector2.zero, Vector2.zero, Vector4.zero);
                Vertex(c, cc, Vector2.zero, Vector2.zero, Vector4.zero);
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            }

            public Mesh Apply()
            {
                mesh.Clear();
                mesh.SetVertices(positions);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv0);
                mesh.SetUVs(1, uv1);
                mesh.SetUVs(2, uv2);
                mesh.SetTriangles(indices, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
                return mesh;
            }

            public void Dispose() => CoreUtils.Destroy(mesh);
        }
    }
}
