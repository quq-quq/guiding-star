using System;
using System.IO;
using TanShadow.GuidingStar;
using TanShadow.MotionMatchingLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

// Звезда-проводник в сцене:
//   Tools/Tan Shadow/Guiding Star/Add to all gameplay scenes — во все сцены с героиней из списка ниже;
//   Tools/Tan Shadow/Guiding Star/Add to open scene — в открытую сцену.
// Ставит звезду (и Custom Pass), находит героиню (MotionLabGuardian или старый герой через HeroBridge), кости ладони и головы,
// старый WeakPointGuide (UGUI) заменяет. Слабое место известных боссов ставит сам (жемчужина Цинлуна, кончик хвоста Чжуцюэ,
// монумент Байху, погремушка/сердце Сюаньу); для нового босса — выделить кость → Mark selected as weak point.
public static class GuidingStarSetup
{
    const string DataDir = "Assets/_Game/Data/GuidingStar";
    const string AudioDir = "Assets/_Game/Audio/GuidingStar";
    const string ConfigPath = DataDir + "/GuidingStarConfig.asset";
    const string ShaderPath = "Assets/_Game/Art/GuidingStar/GuidingStar.shader";
    const string RootName = "Guiding Star";
    const int SampleRate = 44100;

    static readonly string[] GameplayScenes =
    {
        "Assets/_Game/Scenes/Spring_Qinglong.unity",
        "Assets/_Game/Scenes/Summer_Zhuque_01_Dry.unity",
        "Assets/_Game/Scenes/Summer_Zhuque_02_Lava.unity",
        "Assets/_Project/Scenes/Seasons/Autumn/Autumn_Gameplay.unity", // настоящая осень; _Game/Scenes/Autumn_Baihu — старая
        "Assets/_Game/Scenes/Winter_new 1.unity",
        "Assets/_Game/Scenes/Winter_Xuanwu.unity",
    };

    [MenuItem("Tools/Tan Shadow/Guiding Star/Add to all gameplay scenes")]
    public static void AddToAllScenes()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Выйди из Play Mode.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string returnTo = EditorSceneManager.GetActiveScene().path;
        foreach (var path in GameplayScenes)
        {
            if (!File.Exists(path)) { Debug.LogWarning("Guiding Star: нет сцены " + path); continue; }
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            try { AddToOpenScene(); }
            catch (InvalidOperationException error) { Debug.LogWarning($"Guiding Star: {path} пропущена — {error.Message}"); }
        }
        if (!string.IsNullOrEmpty(returnTo)) EditorSceneManager.OpenScene(returnTo);
    }

    [MenuItem("Tools/Tan Shadow/Guiding Star/Add to open scene")]
    public static void AddToOpenScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Выйди из Play Mode.");
        var config = BuildAssets();
        var scene = EditorSceneManager.GetActiveScene();

        MotionLabGuardian guardian = null;
        Transform palm = null, target = null;
        Camera view = null;
        foreach (var old in Object.FindObjectsByType<TanShadow.Player.WeakPointGuide>(FindObjectsInactive.Include))
        {
            var so = new SerializedObject(old);
            guardian = so.FindProperty("guardian").objectReferenceValue as MotionLabGuardian;
            palm = so.FindProperty("leftPalm").objectReferenceValue as Transform;
            target = so.FindProperty("weakPoint").objectReferenceValue as Transform;
            view = so.FindProperty("gameplayCamera").objectReferenceValue as Camera;
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(old.gameObject);
            Object.DestroyImmediate(root != null ? root : old.gameObject);
            Debug.Log("Guiding Star: старый WeakPointGuide убран из " + scene.name);
        }
        if (guardian == null) guardian = Object.FindAnyObjectByType<MotionLabGuardian>(FindObjectsInactive.Include);
        Transform hero = guardian != null ? guardian.transform : Object.FindAnyObjectByType<TanShadow.Seasons.HeroBridge>(FindObjectsInactive.Include)?.Body;
        if (hero == null) throw new InvalidOperationException("в сцене нет героини (MotionLabGuardian / HeroBridge)");
        Transform head = null;
        var animator = hero.GetComponentInChildren<Animator>(true);
        if (animator != null && animator.isHuman)
        {
            if (palm == null) palm = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
        }
        if (palm == null) palm = GuidingStar.FindBone(hero, GuidingStar.LeftHandNames);
        if (head == null) head = GuidingStar.FindBone(hero, GuidingStar.HeadNames);
        if (target != null && target.GetComponent<WeakPoint>() == null) Undo.AddComponent<WeakPoint>(target.gameObject);
        string weak = AutoWeakPoints();

        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == RootName) Object.DestroyImmediate(existing);
        var go = new GameObject(RootName);
        var star = go.AddComponent<GuidingStar>();
        var serialized = new SerializedObject(star);
        serialized.FindProperty("config").objectReferenceValue = config;
        serialized.FindProperty("guardian").objectReferenceValue = guardian;
        serialized.FindProperty("hero").objectReferenceValue = hero;
        serialized.FindProperty("leftPalm").objectReferenceValue = palm;
        serialized.FindProperty("head").objectReferenceValue = head;
        serialized.FindProperty("gameplayCamera").objectReferenceValue = view;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var volume = go.AddComponent<CustomPassVolume>();
        volume.isGlobal = true;
        volume.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
        volume.priority = 100f;
        volume.customPasses.Add(new GuidingStarPass { name = "Guiding star" });

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Guiding Star: добавлена в {scene.name}; героиня — {hero.name}{(guardian ? " (ладонь)" : " (без позы ладони)")}, " +
                  $"ладонь — {(palm ? palm.name : "нет")}, голова — {(head ? head.name : "нет")}, слабое место — {weak}.");
    }

    // Слабые места известных боссов. Уже стоящий WeakPoint не трогается.
    static string AutoWeakPoints()
    {
        var existing = Object.FindObjectsByType<WeakPoint>(FindObjectsInactive.Include);
        if (existing.Length > 0) return existing[0].name;

        var spring = Object.FindAnyObjectByType<TanShadow.Spring.SpringDragonEncounter>(FindObjectsInactive.Include);
        if (spring != null && new SerializedObject(spring).FindProperty("pearl").objectReferenceValue is Component pearl)
            return Mark(pearl.gameObject, Vector3.zero);

        var summer = Object.FindAnyObjectByType<TanShadow.Summer.ZhuqueBird>(FindObjectsInactive.Include);
        if (summer != null)
        {
            var focus = new GameObject("Weak Point - Phoenix Tail Tip").AddComponent<TanShadow.Summer.ZhuqueTailFocus>();
            var so = new SerializedObject(focus);
            so.FindProperty("bird").objectReferenceValue = summer;
            so.ApplyModifiedPropertiesWithoutUndo();
            return Mark(focus.gameObject, Vector3.zero);
        }

        var autumn = Object.FindAnyObjectByType<TanShadow.Autumn.BaihuEncounter>(FindObjectsInactive.Include);
        if (autumn != null && autumn.monument != null)
        {
            // Монумент — цель, о которую тигр бьётся; линия смотрит в середину его высоты.
            var renderers = autumn.monument.GetComponentsInChildren<Renderer>();
            Vector3 offset = Vector3.zero;
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                offset = autumn.monument.transform.InverseTransformPoint(bounds.center);
            }
            return Mark(autumn.monument.gameObject, offset);
        }

        var winter = Object.FindAnyObjectByType<TanShadow.Winter.XuanwuEncounter>(FindObjectsInactive.Include);
        if (winter != null)
        {
            var go = new GameObject("Weak Point - Xuanwu (rattle, then heart)");
            var point = go.AddComponent<WeakPoint>();
            var focus = go.AddComponent<TanShadow.Winter.XuanwuWeakPointFocus>();
            var so = new SerializedObject(focus);
            so.FindProperty("encounter").objectReferenceValue = winter;
            so.FindProperty("weakPoint").objectReferenceValue = point;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go.name;
        }
        return "не задано (босса нет или он неизвестен)";
    }

    static string Mark(GameObject target, Vector3 localOffset)
    {
        if (!target.TryGetComponent(out WeakPoint point)) point = target.AddComponent<WeakPoint>();
        var so = new SerializedObject(point);
        so.FindProperty("localOffset").vector3Value = localOffset;
        so.ApplyModifiedPropertiesWithoutUndo();
        return target.name;
    }

    [MenuItem("Tools/Tan Shadow/Guiding Star/Mark selected as weak point")]
    public static void MarkSelected()
    {
        var selected = Selection.activeGameObject;
        if (selected == null) throw new InvalidOperationException("Выдели кость или пустышку на боссе.");
        if (selected.GetComponent<WeakPoint>() == null) Undo.AddComponent<WeakPoint>(selected);
        EditorSceneManager.MarkSceneDirty(selected.scene);
        Debug.Log("Guiding Star: слабое место — " + selected.name);
    }

    [MenuItem("Tools/Tan Shadow/Guiding Star/Mark selected as weak point", true)]
    static bool CanMarkSelected() => Selection.activeGameObject != null && !EditorApplication.isPlaying;

    // Конфиг, шейдер и временные звуки. Существующие значения конфига и файлы звуков не перезаписываются.
    public static GuidingStarConfig BuildAssets()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(AudioDir);
        AssetDatabase.Refresh();
        var config = AssetDatabase.LoadAssetAtPath<GuidingStarConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GuidingStarConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }
        config.shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (config.shader == null) throw new FileNotFoundException("Нет шейдера " + ShaderPath);
        if (config.appearClip == null) config.appearClip = Wave(AudioDir + "/GuidingStar_Appear.wav", 2.8f, false, Chime);
        if (config.humClip == null) config.humClip = Wave(AudioDir + "/GuidingStar_Hum.wav", 8f, true, Hum);
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        return config;
    }

    // ---------------- Временные звуки (синтез, без чужих сэмплов) ----------------

    // Хрустальный звон: колокольные обертоны C6, мерцание сверху и мягкий подъём снизу.
    static float Chime(double t, double duration)
    {
        double[] ratio = { 1.0, 2.0, 2.76, 4.07, 5.40 };
        double[] amp = { 1.0, 0.5, 0.35, 0.2, 0.12 };
        double[] decay = { 1.6, 1.0, 0.7, 0.45, 0.3 };
        const double f0 = 1046.5;
        double attack = 1.0 - Math.Exp(-t / 0.006);
        double s = 0;
        for (int i = 0; i < ratio.Length; i++)
            s += Math.Sin(2 * Math.PI * f0 * ratio[i] * t) * amp[i] * Math.Exp(-t / decay[i]);
        s *= attack;
        s += Math.Sin(2 * Math.PI * 4186.0 * t) * (0.5 + 0.5 * Math.Sin(2 * Math.PI * 9.0 * t)) * Math.Exp(-t / 1.2) * 0.12 * attack;
        double swell = Math.Min(1.0, t / 0.25) * Math.Exp(-Math.Max(0, t - 0.25) / 1.5);
        s += (Math.Sin(2 * Math.PI * 523.25 * t) + 0.7 * Math.Sin(2 * Math.PI * 783.99 * t)) * swell * 0.18;
        double tail = Math.Min(1.0, (duration - t) / 0.3);
        return (float)(s * tail);
    }

    // Тихий гул, пока звезда висит: квинта и октава с лёгкими биениями; частоты подогнаны под целое число периодов петли.
    static float Hum(double t, double duration)
    {
        double[] hz = { 261.63, 392.0, 523.25, 524.8 };
        double[] amp = { 0.5, 0.35, 0.25, 0.2 };
        double s = 0;
        for (int i = 0; i < hz.Length; i++)
        {
            double f = Math.Round(hz[i] * duration) / duration;
            s += Math.Sin(2 * Math.PI * f * t) * amp[i];
        }
        double lfo = 0.8 + 0.2 * Math.Sin(2 * Math.PI * t / duration * 2);
        return (float)(s * lfo);
    }

    static AudioClip Wave(string path, float duration, bool loop, Func<double, double, float> synth)
    {
        if (!File.Exists(path))
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];
            float peak = 0f;
            for (int i = 0; i < count; i++)
            {
                samples[i] = synth((double)i / SampleRate, duration);
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            float gain = peak > 0f ? (loop ? .4f : .5f) / peak : 0f;
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                writer.Write((short)1); writer.Write((short)1); writer.Write(SampleRate);
                writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                foreach (float sample in samples) writer.Write((short)(Mathf.Clamp(sample * gain, -1f, 1f) * short.MaxValue));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
