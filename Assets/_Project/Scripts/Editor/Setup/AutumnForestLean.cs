using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ShadowTan.EditorTools.AutumnVegetationBake;
using Object = UnityEngine.Object;

namespace ShadowTan.EditorTools
{
    // Общий изгиб всего бамбукового леса к открытому пространству (тропа, поляна, арена) — как будто роща целиком
    // клонится, а не отдельные стебли. Профиль ствола (эскиз автора 2026-11-30): от корня до BendHeight (≈ 2/3
    // высоты бамбука) ствол прямой и вертикальный; на BendLength плавный изгиб; выше — прямой под Degrees.
    // F(h) = 0 при h ≤ H0; tan·(h−H0)²/(2L) в изгибе; tan·(L/2 + h − H0 − L) выше. Чтобы верхушки не доходили до середины тропы,
    // профиль масштабируется целиком (форма сохраняется): s = min(1, B / F(FitHeight)), где B — запас до открытого
    // места (расстояние до оси тропы минус AxisGap); выше FitHeight сдвиг ограничен B.
    // Исходный меш не меняется; результат — Generated/Lean/<имя>.asset, путь к исходнику хранится в userData .meta.
    // Шаг идемпотентен: повторный запуск берёт исходник, 0° возвращает его.
    public static class AutumnForestLean
    {
        // Наклон верхней части ствола (после изгиба) от вертикали. [Tbd]
        internal const float Degrees = 20f;
        // Где начинается изгиб: 2/3 от типичной высоты переднего ряда (~16 м). Высота у стеблей разная (12–23 м),
        // а сдвиг считается по вершине меша без знания стебля, поэтому граница общая. [Tbd]
        const float BendHeight = 10.5f;
        // Длина плавного перехода от вертикали к Degrees: почти вся верхняя треть — дуга, а не перелом. [Tbd]
        const float BendLength = 5f;
        // До этой высоты весь профиль помещается в запас B без обрезки; выше (только высокие стебли рощи, до 23 м)
        // сдвиг ограничен B. Меньше значение — сильнее наклон передних рядов.
        const float FitHeight = 17f;
        // Ближе этого к оси тропы ствол не уходит (щель над серединой тропы, решение автора 2026-11-30). [Tbd]
        const float AxisGap = 0.5f;
        // У поляны и арены запас считается от открытого круга, а не от оси тропы.
        const float ClearingOpenRadius = 8f, ArenaOpenRadius = 22f;

        const string Folder = Generated + "/Lean";
        const string SourceKey = "leanSource=";
        static readonly Vector2 ClearingCenter = new Vector2(CenterX, 0.55f);
        static readonly Vector2 ArenaCenter = new Vector2(CenterX, 188f);

        [MenuItem("ShadowTan/Setup/Art/Autumn Fix Pass/13 Forest Lean")]
        public static void Menu() => Apply(Degrees);

        // Для подбора угла: AutumnForestLean.Apply(7f). Сцену сохраняет.
        public static void Apply(float degrees) =>
            Run($"Forest Lean {degrees:F0}°", (props, terrain) => Debug.Log(Lean(Collect(props), terrain, degrees)));

        internal static IEnumerable<MeshFilter> Collect(Transform props)
        {
            Transform greybox = props.parent;
            var roots = new List<Transform>();
            Transform forest = props.Find(AutumnDenseForest.RootName);
            if (forest != null)
                roots.AddRange(forest.Cast<Transform>().Where(t =>
                    t.name.StartsWith("ForestBake_Chunk_", StringComparison.Ordinal) ||
                    t.name.StartsWith("ForestBake_Grove_", StringComparison.Ordinal)));
            Transform polish = props.Find("Autumn_ScenePolish");
            if (polish != null)
                roots.AddRange(polish.Cast<Transform>().Where(t => t.name.StartsWith("Canopy_", StringComparison.Ordinal)));
            foreach (var path in new[]
                     {
                         "Entrance_Root/Entrance_Clearing/Entrance_ClearingCulm",
                         "Entrance_Root/Entrance_Clearing/Entrance_ClearingLeaves",
                         "Entrance_Fix/Entrance_Polish/BambooAtEntrance",
                     })
            {
                Transform t = greybox.Find(path);
                if (t != null) roots.Add(t);
            }
            return roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).Where(f => f.sharedMesh != null);
        }

        // Ненаклонённый меш, из которого получен текущий (или сам меш, если наклона не было).
        internal static Mesh Source(Mesh mesh)
        {
            string path = AssetDatabase.GetAssetPath(mesh);
            if (!path.StartsWith(Folder + "/", StringComparison.Ordinal)) return mesh;
            string data = AssetImporter.GetAtPath(path)?.userData ?? "";
            string sourcePath = data.StartsWith(SourceKey, StringComparison.Ordinal) ? data.Substring(SourceKey.Length) : "";
            return AssetDatabase.LoadAssetAtPath<Mesh>(sourcePath) ??
                   throw new InvalidOperationException($"Lean mesh {path} lost its source ({sourcePath}).");
        }

        internal static string Lean(IEnumerable<MeshFilter> filters, Terrain terrain, float degrees = Degrees)
        {
            EnsureFolder(Folder);
            float bend = Mathf.Tan(degrees * Mathf.Deg2Rad);
            int meshes = 0;
            long vertices = 0;
            var lodGroups = new HashSet<LODGroup>();
            foreach (var filter in filters.ToArray())
            {
                Mesh source = Source(filter.sharedMesh);
                string sourcePath = AssetDatabase.GetAssetPath(source);
                if (string.IsNullOrEmpty(sourcePath)) throw new InvalidOperationException($"{filter.name}: mesh is not an asset.");

                if (Mathf.Approximately(degrees, 0f)) filter.sharedMesh = source;
                else
                {
                    filter.sharedMesh = SaveMesh($"{Folder}/{filter.name}.asset", Bend(source, filter.transform, terrain, bend), sourcePath);
                    vertices += source.vertexCount;
                }
                EditorUtility.SetDirty(filter);
                var group = filter.GetComponentInParent<LODGroup>(true);
                if (group != null) lodGroups.Add(group);
                meshes++;
            }
            foreach (var group in lodGroups) group.RecalculateBounds();

            return $"ShadowTan / Forest Lean: {meshes} meshes ({vertices} vertices) straight to {BendHeight} m, bend over {BendLength} m, then {degrees:F1}°, " +
                   $"toward the trail, clearing and arena; ≥ {AxisGap} m kept from the trail axis. " +
                   "Re-run Autumn Fix Pass → Trail Stem Colliders.";
        }

        // Сдвиг профиля на высоте h при tan наклона прямой части = 1.
        static float Profile(float h)
        {
            float u = h - BendHeight;
            if (u <= 0f) return 0f;
            return u <= BendLength ? u * u / (2f * BendLength) : BendLength * 0.5f + u - BendLength;
        }

        static float ProfileSlope(float h)
        {
            float u = h - BendHeight;
            return u <= 0f ? 0f : Mathf.Min(1f, u / BendLength);
        }

        static Mesh Bend(Mesh source, Transform transform, Terrain terrain, float tan)
        {
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            Matrix4x4 toWorld = transform.localToWorldMatrix, toLocal = transform.worldToLocalMatrix;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 world = toWorld.MultiplyPoint3x4(vertices[i]);
                var p = new Vector2(world.x, world.z);
                Vector2 direction = Direction(p);
                var d = new Vector3(direction.x, 0f, direction.y);
                float height = Mathf.Max(0f, world.y - Ground(terrain, world));
                float budget = Budget(p);
                float offset = 0f, slope = 0f; // сдвиг и его производная по высоте
                if (budget > 0.01f && tan > 0f)
                {
                    float scale = tan * Mathf.Min(1f, budget / (tan * Profile(FitHeight)));
                    offset = scale * Profile(height);
                    slope = scale * ProfileSlope(height);
                    if (offset > budget) { offset = budget; slope = 0f; }
                }
                vertices[i] = toLocal.MultiplyPoint3x4(world + d * offset);
                var k = d * slope;

                // Локально это сдвиг x' = x + k·y: нормаль — через обратную транспонированную, касательная — как точка.
                if (normals.Length == vertices.Length)
                {
                    Vector3 n = toWorld.MultiplyVector(normals[i]);
                    n.y -= k.x * n.x + k.z * n.z;
                    normals[i] = toLocal.MultiplyVector(n).normalized;
                }
                if (tangents.Length == vertices.Length)
                {
                    Vector3 t = toWorld.MultiplyVector(tangents[i]);
                    t += k * t.y;
                    Vector3 local = toLocal.MultiplyVector(t).normalized;
                    tangents[i] = new Vector4(local.x, local.y, local.z, tangents[i].w);
                }
            }

            var mesh = Object.Instantiate(source);
            mesh.vertices = vertices;
            if (normals.Length == vertices.Length) mesh.normals = normals;
            if (tangents.Length == vertices.Length) mesh.tangents = tangents;
            mesh.RecalculateBounds();
            return mesh;
        }

        // Доли зон в точке: тропа → поляна (z 4…16) и тропа → арена (z 150…172), плавный переход.
        static float ToArena(Vector2 p) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(150f, 172f, p.y));
        static float ToClearing(Vector2 p) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 16f, p.y));

        // Куда клонится лес в точке: к оси тропы, у поляны и арены — к их центрам.
        static Vector2 Direction(Vector2 p)
        {
            var trail = new Vector2(Mathf.Clamp((CenterX - p.x) * 0.5f, -1f, 1f), 0f);
            Vector2 clearing = (ClearingCenter - p).normalized;
            Vector2 arena = (ArenaCenter - p).normalized;
            Vector2 d = Vector2.Lerp(Vector2.Lerp(trail, clearing, ToClearing(p)), arena, ToArena(p));
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.zero;
        }

        // Насколько далеко можно увести точку к открытому месту, не заходя в полосу над серединой тропы / в центр круга.
        static float Budget(Vector2 p)
        {
            float trail = Mathf.Abs(p.x - CenterX) - AxisGap;
            float clearing = Vector2.Distance(p, ClearingCenter) - ClearingOpenRadius;
            float arena = Vector2.Distance(p, ArenaCenter) - ArenaOpenRadius;
            return Mathf.Lerp(Mathf.Lerp(trail, clearing, ToClearing(p)), arena, ToArena(p));
        }

        static Mesh SaveMesh(string path, Mesh mesh, string sourcePath)
        {
            mesh.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) AssetDatabase.CreateAsset(mesh, path);
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            var importer = AssetImporter.GetAtPath(path);
            if (importer.userData != SourceKey + sourcePath)
            {
                importer.userData = SourceKey + sourcePath;
                AssetDatabase.WriteImportSettingsIfDirty(path);
            }
            return mesh;
        }
    }
}
