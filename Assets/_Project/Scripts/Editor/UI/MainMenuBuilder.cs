using System;
using System.Collections.Generic;
using System.IO;
using ShadowTan.Narrative;
using ShadowTan.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ShadowTan.EditorTools
{
    // Deliberately operates only on the menu. Never saves any gameplay scene.
    public static class MainMenuBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
        private const string DataPath = "Assets/_Project/Data/UI/Menu";
        private const string ArtPath = "Assets/_Project/Art/UI/Menu";
        private const string RootName = "[MainMenu]";

        [MenuItem("ShadowTan/Setup/UI/Build Main Menu")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("Open 01_MainMenu before building.");
            EnsureFolder(DataPath);
            EnsureFolder(ArtPath);
            var config = Open<UIConfig>(DataPath + "/UIConfig.asset");
            var backdrop = Open<MenuBackdropConfig>(DataPath + "/MenuBackdrop.asset");
            ImportLogo();
            config.logo = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath + "/Logo.png");
            config.mainMenu = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Screens/MainMenu.uxml");
            config.activeTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/UI/Themes/Theme_Default.uss");
            config.bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var stub = Object.FindAnyObjectByType<MainMenuStub>(FindObjectsInactive.Include);
            if (stub != null)
            {
                var serialized = new SerializedObject(stub);
                config.firstScene = serialized.FindProperty("firstScene").stringValue;
                config.loadingCover = serialized.FindProperty("loadingConfig").objectReferenceValue as LoadingCoverConfig;
                Object.DestroyImmediate(stub.gameObject);
            }
            MainMenuServicesBuilder.Build(config);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName) Object.DestroyImmediate(go);
            var root = new GameObject(RootName);
            var camera = Object.FindAnyObjectByType<Camera>();
            if (camera == null) camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = backdrop.cameraPosition;
            camera.transform.LookAt(backdrop.cameraTarget);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = backdrop.background;
            camera.fieldOfView = backdrop.fieldOfView;
            camera.farClipPlane = backdrop.farClip;
            var hd = camera.GetComponent<HDAdditionalCameraData>();
            if (hd == null) hd = camera.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = backdrop.background;
            root.AddComponent<MainMenuBackdrop>().Configure(backdrop, camera);

            var gold = Material("M_Armillary", backdrop.bronze);
            var white = Material("M_Stars", backdrop.starlight);
            var pole = Material("M_Pole", backdrop.poleLight);
            var sphere = Child("Celestial Sphere", root.transform);
            sphere.transform.localPosition = backdrop.sphereCenter;
            var torus = StoreMesh(Torus(backdrop), "ArmillaryRing");
            for (int i = 0; i < backdrop.ringAngles.Length; i++)
            {
                var ring = MeshObject("Ring_" + i, sphere.transform, torus, gold);
                ring.transform.localRotation = Quaternion.Euler(backdrop.ringAngles[i]);
            }
            var ticks = new List<CombineInstance>();
            var cube = PrimitiveMesh(PrimitiveType.Cube);
            for (int i = 0; i < backdrop.ticks; i++)
            {
                float a = i * Mathf.PI * 2f / backdrop.ticks;
                var p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * backdrop.sphereRadius;
                ticks.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p,
                    Quaternion.Euler(0, 0, a * Mathf.Rad2Deg),
                    new Vector3(backdrop.tickLength, backdrop.tickWidth, backdrop.tickWidth)) });
            }
            var tickMesh = Combine(ticks, "ArmillaryTicks");
            MeshObject("Graduations", sphere.transform, tickMesh, gold);
            var poleMesh = PrimitiveMesh(PrimitiveType.Sphere);
            var star = MeshObject("Guiding Star", sphere.transform, poleMesh, pole);
            star.transform.localScale = Vector3.one * backdrop.poleSize;
            var points = new List<CombineInstance>();
            var random = new System.Random(backdrop.randomSeed);
            for (int i = 0; i < backdrop.starCount; i++)
            {
                var p = new Vector3(Signed(random) * backdrop.starBounds.x, Signed(random) * backdrop.starBounds.y,
                    Signed(random) * backdrop.starBounds.z) + backdrop.starCenter;
                float size = Mathf.Lerp(backdrop.starSize.x, backdrop.starSize.y, (float)random.NextDouble());
                points.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * size) });
            }
            MeshObject("Stars · 3D", root.transform, Combine(points, "Starfield"), white);
            SetupVolume(root.transform, backdrop);
            var sun = Child("Main Light", root.transform).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = backdrop.lightColor;
            sun.intensity = backdrop.lightIntensity;
            sun.transform.rotation = Quaternion.Euler(backdrop.lightRotation);
            sun.gameObject.AddComponent<HDAdditionalLightData>();

            var panel = Open<PanelSettings>(DataPath + "/MenuPanelSettings.asset");
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_Project/UI/Themes/MenuRuntime.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = config.referenceResolution;
            var ui = Child("MainMenuScreen", root.transform);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = config.mainMenu;
            ui.AddComponent<MainMenuScreen>().Configure(config);
            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(backdrop);
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MainMenu] Full menu built. Gameplay scene assets untouched.");
        }

        private static void ImportLogo()
        {
            string destination = ArtPath + "/Logo.png";
            if (!File.Exists(destination))
            {
                string source = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads/Telegram Desktop/IMG_5664.PNG");
                if (!File.Exists(source)) throw new FileNotFoundException("Logo source missing", source);
                File.Copy(source, destination);
                AssetDatabase.ImportAsset(destination);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void SetupVolume(Transform parent, MenuBackdropConfig c)
        {
            var path = DataPath + "/MenuVolume.asset";
            var profile = Open<VolumeProfile>(path);
            var exposure = Effect<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(c.exposure);
            Effect<Vignette>(profile).intensity.Override(c.vignetteIntensity);
            Effect<Bloom>(profile).intensity.Override(c.bloomIntensity);
            var dof = Effect<DepthOfField>(profile);
            dof.focusMode.Override(DepthOfFieldMode.Manual);
            dof.nearFocusStart.Override(c.nearFocusStart);
            dof.nearFocusEnd.Override(c.nearFocusEnd);
            dof.farFocusStart.Override(c.farFocusStart);
            dof.farFocusEnd.Override(c.farFocusEnd);
            EditorUtility.SetDirty(profile);
            var volume = Child("Menu Post Processing", parent).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var effect)) return effect;
            effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }

        private static float Signed(System.Random random) => (float)random.NextDouble() * 2f - 1f;

        private static Mesh Torus(MenuBackdropConfig c)
        {
            var vertices = new Vector3[c.ringSegments * c.tubeSegments];
            var triangles = new int[vertices.Length * 6];
            int t = 0;
            for (int i = 0; i < c.ringSegments; i++)
                for (int j = 0; j < c.tubeSegments; j++)
                {
                    float a = i * Mathf.PI * 2f / c.ringSegments;
                    float b = j * Mathf.PI * 2f / c.tubeSegments;
                    float r = c.sphereRadius + Mathf.Cos(b) * c.ringThickness;
                    int k = i * c.tubeSegments + j;
                    vertices[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Sin(b) * c.ringThickness);
                    int next = ((i + 1) % c.ringSegments) * c.tubeSegments + j;
                    int side = i * c.tubeSegments + (j + 1) % c.tubeSegments;
                    int diagonal = ((i + 1) % c.ringSegments) * c.tubeSegments + (j + 1) % c.tubeSegments;
                    triangles[t++] = k; triangles[t++] = next; triangles[t++] = side;
                    triangles[t++] = side; triangles[t++] = next; triangles[t++] = diagonal;
                }
            var mesh = new Mesh { vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Combine(List<CombineInstance> instances, string name)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(instances.ToArray(), true, true);
            return StoreMesh(mesh, name);
        }

        private static Mesh StoreMesh(Mesh mesh, string name)
        {
            mesh.name = name;
            string path = ArtPath + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) AssetDatabase.CreateAsset(mesh, path);
            else { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
            return mesh;
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var temporary = GameObject.CreatePrimitive(type);
            var mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temporary);
            return mesh;
        }

        private static Material Material(string name, Color color)
        {
            string path = ArtPath + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("HDRP/Unlit");
                if (shader == null) throw new InvalidOperationException("HDRP/Unlit missing.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_UnlitColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = Child(name, parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T Open<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
