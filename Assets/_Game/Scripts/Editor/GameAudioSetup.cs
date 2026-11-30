using System.IO;
using TanShadow.Audio;
using TanShadow.MotionMatchingLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Быстрое подключение библиотеки Game_Audio_Balanced (Assets/_Game/Audio/GameAudio, ТЗ Audio_Integration_Guide.md):
// музыка + фон уровня (SceneSoundtrack) и шаги героини по Animation Event «Footstep» (FootstepAudio) в сценах с героиней.
// Остальные события боссов из ТЗ этим меню не подключаются.
public static class GameAudioSetup
{
    const string Root = "Assets/_Game/Audio/GameAudio/";
    const string ObjectName = "Game Audio";

    struct Level { public string scene, music, ambience; public string[] steps; }

    static readonly Level[] Levels =
    {
        new Level { scene = "Assets/_Game/Scenes/Spring_Qinglong.unity", music = "01_Spring/subterranean tense sub-bass cover.mp3",
                    ambience = null, steps = new[] { "01_Spring/StepOnSoftGround.mp3" } },
        new Level { scene = "Assets/_Game/Scenes/Summer_Zhuque_01_Dry.unity", music = "02_Summer/Summer Bird - Phase 1_ Chase.mp3",
                    ambience = "05_Common/Wind.mp3", steps = new[] { "02_Summer/StepOnSand.mp3" } },
        new Level { scene = "Assets/_Project/Scenes/Seasons/Autumn/Autumn_Gameplay.unity", music = "03_Autumn/Autumn Tiger - Phase 1_ Clean Trail.mp3",
                    ambience = null, steps = new[] { "03_Autumn/шаг.mp3", "03_Autumn/StepOnRock.mp3" } },
        new Level { scene = "Assets/_Game/Scenes/Winter_new 1.unity", music = "04_Winter/Winter Snake - Active Climax (Take 1).mp3",
                    ambience = "04_Winter/Wind (2).mp3", steps = new[] { "04_Winter/StepOnSnow.mp3" } },
    };

    [MenuItem("Tools/Tan Shadow/Audio/Apply game audio to levels")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Выйди из Play Mode.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ImportSettings();
        // Синтезированные ноты-заглушки весны заменены настоящей музыкой.
        foreach (var guid in AssetDatabase.FindAssets("t:SpringSliceConfig"))
        {
            var config = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
            var notes = config.FindProperty("musicVolume");
            if (notes != null) { notes.floatValue = 0f; config.ApplyModifiedPropertiesWithoutUndo(); }
        }
        string returnTo = EditorSceneManager.GetActiveScene().path;
        foreach (var level in Levels)
        {
            if (!File.Exists(level.scene)) { Debug.LogWarning("[Audio] нет сцены " + level.scene); continue; }
            var scene = EditorSceneManager.OpenScene(level.scene, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects()) if (go.name == ObjectName) Object.DestroyImmediate(go);
            var track = new GameObject(ObjectName).AddComponent<SceneSoundtrack>();
            var so = new SerializedObject(track);
            so.FindProperty("music").objectReferenceValue = Clip(level.music);
            so.FindProperty("ambience").objectReferenceValue = Clip(level.ambience);
            so.ApplyModifiedPropertiesWithoutUndo();

            string steps = "нет героини";
            var guardian = Object.FindAnyObjectByType<MotionLabGuardian>(FindObjectsInactive.Include);
            var animator = guardian != null ? guardian.GetComponentInChildren<Animator>(true) : null;
            if (animator != null)
            {
                if (!animator.TryGetComponent(out FootstepAudio feet)) feet = animator.gameObject.AddComponent<FootstepAudio>();
                var fs = new SerializedObject(feet);
                var list = fs.FindProperty("clips");
                list.arraySize = level.steps.Length;
                for (int i = 0; i < level.steps.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Clip(level.steps[i]);
                fs.ApplyModifiedPropertiesWithoutUndo();
                steps = animator.name;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Audio] {scene.name}: музыка {Path.GetFileName(level.music)}, фон {(level.ambience ?? "свой у сцены")}, шаги на {steps}.");
        }
        if (!string.IsNullOrEmpty(returnTo)) EditorSceneManager.OpenScene(returnTo);
    }

    static AudioClip Clip(string relative)
    {
        if (string.IsNullOrEmpty(relative)) return null;
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + relative);
        if (clip == null) Debug.LogWarning("[Audio] нет клипа " + Root + relative);
        return clip;
    }

    // Музыка — Streaming/Vorbis; длинные фоны — CompressedInMemory; короткие — DecompressOnLoad. Без нормализации.
    static void ImportSettings()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            var settings = importer.defaultSampleSettings;
            bool music = clip.length > 60f;
            settings.loadType = music ? AudioClipLoadType.Streaming : clip.length > 8f ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = music ? .7f : .85f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = music;
            importer.SaveAndReimport();
        }
    }
}
