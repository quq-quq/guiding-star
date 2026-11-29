#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TanShadow.Spring;

namespace TanShadow.EditorTools
{
    // Переносит «стек весеннего вида» (стиль сцены + атмосфера + небо) в летние сцены.
    // 3D-объекты, локальный туман и VFX не расставляет — это отдельная задача для агента-художника.
    public static class SummerSpringLookSetup
    {
        const string SpringScene = "Assets/_Game/Scenes/Spring_Qinglong.unity";
        const string PrefabDir = "Assets/_Game/Prefabs/Lighting";
        const string StackName = "Spring look stack";

        static readonly string[] SummerScenes =
        {
            "Assets/_Game/Scenes/Summer_Zhuque_01_Dry.unity",
            "Assets/_Game/Scenes/Summer_Zhuque_02_Lava.unity",
        };

        [MenuItem("Tools/Tan Shadow/Summer/Apply spring look stack")]
        public static void Apply()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var stack = BuildStackPrefab();
            if (stack == null)
            {
                Debug.LogError("[SummerLook] Не нашёл стек весеннего вида в Spring_Qinglong.");
                return;
            }

            foreach (var path in SummerScenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var existing = scene.GetRootGameObjects().FirstOrDefault(go => go.name == StackName);
                if (existing != null)
                {
                    Debug.Log($"[SummerLook] {path}: стек уже стоит, пропускаю.");
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(stack, scene);
                instance.name = StackName;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[SummerLook] {path}: стек добавлен.");
            }

            EditorSceneManager.OpenScene(SpringScene, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
        }

        static GameObject BuildStackPrefab()
        {
            EditorSceneManager.OpenScene(SpringScene, OpenSceneMode.Single);

            var style = Object.FindObjectsByType<SpringEnvironmentStyle>(FindObjectsSortMode.None)
                .FirstOrDefault();
            if (style == null) return null;

            if (!AssetDatabase.IsValidFolder(PrefabDir))
                AssetDatabase.CreateFolder("Assets/_Game/Prefabs", "Lighting");
            var root = new GameObject(StackName);

            // Сам объект стиля (SpringEnvironmentStyle + CustomPassVolume с проходом насыщенности).
            var styleCopy = Object.Instantiate(style.gameObject, root.transform);
            styleCopy.name = "Стиль сцены";

            CopyVolumeByName(root.transform, "Spring atmosphere (volumetric)");
            CopyVolumeByName(root.transform, "Sky lighting (spring tint)");

            var prefabPath = $"{PrefabDir}/SpringLookStack.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void CopyVolumeByName(Transform parent, string name)
        {
            var source = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == name);
            if (source == null)
            {
                Debug.LogWarning($"[SummerLook] В весенней сцене нет объекта «{name}».");
                return;
            }

            var copy = Object.Instantiate(source.gameObject, parent);
            copy.name = name;
        }
    }
}
#endif
