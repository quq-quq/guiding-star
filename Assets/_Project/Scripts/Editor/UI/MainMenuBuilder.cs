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
        private const string SpaceArtPath = "Assets/_Game/Art/Space";
        private const string IssModel = SpaceArtPath + "/ISS/ISS_stationary.glb";
        private const string SkySource = "Space_AfterXuanwu"; // пустая туманность, без созвездий
        private const string SkyLightingLayer = "SkyLighting";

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
            if (backdrop.atmosphere == null) ResetBackdrop(backdrop);
            ImportLogo();
            config.logo = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath + "/Logo.png");
            config.leftShade = LeftShade();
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
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.usePhysicalProperties = true;
            camera.fieldOfView = backdrop.fieldOfView;
            camera.lensShift = backdrop.lensShift;
            camera.nearClipPlane = backdrop.nearClip;
            camera.farClipPlane = backdrop.farClip;
            var hd = camera.GetComponent<HDAdditionalCameraData>();
            if (hd == null) hd = camera.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            root.AddComponent<MainMenuBackdrop>().Configure(backdrop, camera);

            Station(root.transform, backdrop);
            SetupVolume(root.transform, backdrop);
            Lights(root.transform, backdrop);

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

        // Белая маска с плавным спадом альфы слева направо; цвет задаёт UIConfig.leftShadeColor.
        private static Texture2D LeftShade()
        {
            string path = ArtPath + "/LeftShade.png";
            if (!File.Exists(path))
            {
                const int width = 512;
                var texture = new Texture2D(width, 4, TextureFormat.RGBA32, false);
                for (int x = 0; x < width; x++)
                {
                    float t = x / (width - 1f);
                    float alpha = Mathf.Pow(1f - Mathf.SmoothStep(0f, 1f, t), 1.4f);
                    for (int y = 0; y < 4; y++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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

        // Первый запуск после перехода на МКС: старые значения небесной сферы в ассете сбрасываются.
        private static void ResetBackdrop(MenuBackdropConfig backdrop)
        {
            var fresh = ScriptableObject.CreateInstance<MenuBackdropConfig>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), backdrop);
            Object.DestroyImmediate(fresh);
            backdrop.atmosphere = Require<VolumeProfile>(SpaceArtPath + "/Space atmosphere " + SkySource + ".asset");
            backdrop.skyLighting = Require<VolumeProfile>(SpaceArtPath + "/Sky lighting " + SkySource + ".asset");
            EditorUtility.SetDirty(backdrop);
        }

        // Та же модель NASA и те же HDRP-материалы, что собирает SpaceSceneBuilder; без коллайдеров.
        private static void Station(Transform parent, MenuBackdropConfig c)
        {
            var model = Require<GameObject>(IssModel);
            var station = Child("ISS", parent);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "ISS (NASA model)";
            instance.transform.SetParent(station.transform, false);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            instance.transform.localPosition = -bounds.center;
            station.transform.localRotation = Quaternion.Euler(0f, c.stationYaw, 0f);
            int missing = 0;
            foreach (var r in renderers)
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) continue;
                    var lit = AssetDatabase.LoadAssetAtPath<Material>(IssMaterialPath(materials[i].name));
                    if (lit != null) materials[i] = lit; else missing++;
                }
                r.sharedMaterials = materials;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            if (missing > 0)
                Debug.LogWarning($"[MainMenu] {missing} ISS materials are not converted; run Tools/Tan Shadow/Space/Build 4 space scenes.");
        }

        // Имя как в SpaceSceneBuilder.LitFromGltf.
        private static string IssMaterialPath(string source)
        {
            string safe = string.Join("_", source.Replace("*", "").Split(Path.GetInvalidFileNameChars())).Trim();
            return SpaceArtPath + "/ISS/Materials/M_ISS_" + safe.Replace(' ', '_') + ".mat";
        }

        private static void Lights(Transform parent, MenuBackdropConfig c)
        {
            var group = Child("Lighting", parent).transform;
            var sun = Directional("Sun", group, c.sunLux, Quaternion.Euler(c.sunRotation), true);
            var hd = sun.GetComponent<HDAdditionalLightData>();
            hd.angularDiameter = c.sunAngularDiameter;
            hd.shadowDimmer = c.shadowDimmer;
            Directional("Fill from below", group, c.sunLux * c.fillShare, Quaternion.Euler(c.fillRotation), false);
            var forward = sun.transform.forward;
            var back = new Vector3(-forward.x, Mathf.Min(forward.y, -0.3f), -forward.z).normalized;
            Directional("Back fill", group, c.sunLux * c.backFillShare, Quaternion.LookRotation(back), false);
            int layer = LayerMask.NameToLayer(SkyLightingLayer);
            if (layer < 0) throw new InvalidOperationException("Missing layer " + SkyLightingLayer);
            var skyLighting = Child("Sky lighting (soft white)", group);
            skyLighting.layer = layer;
            var volume = skyLighting.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.sharedProfile = c.skyLighting;
        }

        private static Light Directional(string name, Transform parent, float lux, Quaternion rotation, bool shadows)
        {
            var go = Child(name, parent);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            go.AddComponent<HDAdditionalLightData>();
            light.lightUnit = LightUnit.Lux;
            light.intensity = lux;
            light.color = Color.white;
            light.useColorTemperature = false;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        private static void SetupVolume(Transform parent, MenuBackdropConfig c)
        {
            var atmosphere = Child("Space atmosphere", parent).AddComponent<Volume>();
            atmosphere.isGlobal = true;
            atmosphere.priority = 50f;
            atmosphere.sharedProfile = c.atmosphere;

            var profile = Open<VolumeProfile>(DataPath + "/MenuVolume.asset");
            Effect<Vignette>(profile).intensity.Override(c.vignetteIntensity);
            Effect<Bloom>(profile).intensity.Override(c.bloomIntensity);
            if (profile.TryGet<DepthOfField>(out var dof)) dof.active = false;
            if (profile.TryGet<Exposure>(out var exposure)) exposure.active = false;
            EditorUtility.SetDirty(profile);
            var volume = Child("Menu Post Processing", parent).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 60f;
            volume.sharedProfile = profile;
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("Missing " + path + " (build the space scenes first)", path);
            return asset;
        }

        private static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var effect)) return effect;
            effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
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
