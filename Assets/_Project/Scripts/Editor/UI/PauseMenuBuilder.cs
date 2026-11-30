using ShadowTan.Narrative;
using ShadowTan.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowTan.EditorTools
{
    // Собирает префаб паузы (Prefabs/UI/PauseMenu) и кладёт его в сцены игры за героиню.
    // Префаб пересобирается целиком; PauseConfig, если уже есть, не трогается.
    public static class PauseMenuBuilder
    {
        private const string SpritesDir = "Assets/_Project/UI/Sprites";
        private const string EscLitPath = SpritesDir + "/Input/UI_Key_Esc_Active.png";
        private const string EscDarkPath = SpritesDir + "/Input/UI_Key_Esc_Inactive.png";
        private const string FrameLitPath = SpritesDir + "/Frames/UI_Frame_Active.png";
        private const string FrameDarkPath = SpritesDir + "/Frames/UI_Frame_Inactive.png";
        private const string ControlsPath = SpritesDir + "/Input/UI_Controls_KeyboardMouse.png";
        private const string ConfigPath = "Assets/_Project/Data/UI/PauseConfig.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/PauseMenu.prefab";
        private const string InputPath = "Assets/_Project/Settings/Input/ShadowTanInput.inputactions";

        // Рамка 830×830 px: обводка начинается в 56 px от края, радиус угла ~150 px, плюс свечение.
        private const int FrameBorderPx = 220;
        // Сколько пикселей текстуры приходится на пиксель экрана в углах рамки.
        private const float FramePixelsPerUnit = 8f;

        // Сцены, где игрок управляет героиней (без космоса и слайд-шоу).
        private static readonly string[] HeroineScenes =
        {
            "Assets/_Game/Scenes/Spring_Qinglong.unity",
            "Assets/_Game/Scenes/Summer_Zhuque_01_Dry.unity",
            "Assets/_Game/Scenes/Summer_Zhuque_02_Lava.unity",
            "Assets/_Game/Scenes/Autumn_Baihu.unity",
            "Assets/_Game/Scenes/Winter_Xuanwu.unity",
            "Assets/_Game/Scenes/Winter_new 1.unity",
        };

        [MenuItem("ShadowTan/Setup/UI/Build Pause Menu Prefab")]
        public static void BuildPrefab()
        {
            ImportSprite(EscLitPath, 0);
            ImportSprite(EscDarkPath, 0);
            ImportSprite(FrameLitPath, FrameBorderPx);
            ImportSprite(FrameDarkPath, FrameBorderPx);
            var config = EnsureConfig();

            var root = new GameObject("PauseMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // ниже LoadingCover (32000)
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            // Подсказка в левом верхнем углу.
            var hint = Child("EscHint", root.transform);
            Place(hint, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -26f), new Vector2(260f, 54f));
            hint.gameObject.AddComponent<CanvasGroup>();
            var escSize = new Vector2(91f, 54f); // пропорции текстуры 1126×666
            var keyDark = AddImage("Key_Esc_Inactive", hint, Load(EscDarkPath));
            Place(keyDark.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, escSize);
            var keyLit = AddImage("Key_Esc_Active", hint, Load(EscLitPath));
            Place(keyLit.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, escSize);
            var hintRu = AddText("HintRu", hint, 20, TextAnchor.MiddleLeft);
            Place(hintRu.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(94f, 8f), new Vector2(160f, 26f));
            var hintZh = AddText("HintZh", hint, 13, TextAnchor.MiddleLeft);
            Place(hintZh.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(94f, -12f), new Vector2(160f, 18f));
            var escHint = hint.gameObject.AddComponent<PauseEscHint>();
            Wire(escHint, ("keyLit", keyLit), ("textRu", hintRu), ("textZh", hintZh));

            // Экран паузы: затемнение и две кнопки внизу справа.
            var panel = Child("Panel", root.transform);
            Place(panel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            var dim = AddImage("Dim", panel, null);
            dim.color = Color.black;
            Place(dim.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var buttons = Child("Buttons", panel);
            Place(buttons, Vector2.right, Vector2.right, Vector2.right, new Vector2(-40f, 30f), new Vector2(380f, 76f));
            var continueButton = AddButton("Button_Continue", buttons, new Vector2(0f, 0f));
            var exitButton = AddButton("Button_Exit", buttons, new Vector2(1f, 0f));

            var controls = AddControls(panel);

            var menu = root.AddComponent<PauseMenu>();
            Wire(menu,
                ("config", config),
                ("input", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath)),
                ("escHint", escHint),
                ("panel", panelGroup),
                ("dim", dim),
                ("continueButton", continueButton),
                ("exitButton", exitButton),
                ("controls", controls));

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[Pause] Префаб собран: {PrefabPath}");
        }

        [MenuItem("ShadowTan/Setup/UI/Add Pause Menu To Heroine Scenes")]
        public static void AddToScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) BuildPrefab();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            var setup = EditorSceneManager.GetSceneManagerSetup();
            foreach (var path in HeroineScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) { Debug.LogWarning($"[Pause] Нет сцены {path}"); continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (HasPause(scene)) { Debug.Log($"[Pause] Уже есть в {scene.name}"); continue; }
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.name = "PauseMenu";
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Pause] Добавлено в {scene.name}");
            }
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        private static bool HasPause(Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.GetComponentInChildren<PauseMenu>(true) != null) return true;
            return false;
        }

        private static PauseButton AddButton(string name, RectTransform parent, Vector2 pivot)
        {
            var rt = Child(name, parent);
            Place(rt, pivot, pivot, pivot, Vector2.zero, new Vector2(180f, 76f));
            var frameDark = AddImage("Frame_Inactive", rt, Load(FrameDarkPath));
            Sliced(frameDark);
            var frameLit = AddImage("Frame_Active", rt, Load(FrameLitPath));
            Sliced(frameLit);
            var ru = AddText("TextRu", rt, 21, TextAnchor.MiddleCenter);
            Place(ru.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(170f, 28f));
            var zh = AddText("TextZh", rt, 13, TextAnchor.MiddleCenter);
            Place(zh.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(170f, 18f));
            var button = rt.gameObject.AddComponent<PauseButton>();
            Wire(button, ("frameLit", frameLit), ("textRu", ru), ("textZh", zh));
            return button;
        }

        // Схема управления: картинка 1240×570 и подписи у хвостов стрелок.
        // Точки — пиксели картинки (от левого верхнего угла); порядок совпадает с PauseConfig.controlLabels.
        private enum LabelSide { Above, Below, Left }

        private static readonly (Vector2 tail, LabelSide side)[] ControlArrows =
        {
            (new Vector2(142f, 32f), LabelSide.Above),   // Q
            (new Vector2(466f, 26f), LabelSide.Above),   // E
            (new Vector2(26f, 290f), LabelSide.Left),    // A
            (new Vector2(115f, 516f), LabelSide.Below),  // нижняя левая клавиша
            (new Vector2(505f, 546f), LabelSide.Below),  // пробел
            (new Vector2(988f, 55f), LabelSide.Above),   // ЛКМ
            (new Vector2(1203f, 70f), LabelSide.Above),  // ПКМ
        };

        private static readonly Vector2 ControlsImagePx = new Vector2(1240f, 570f);
        private const float ControlsWidth = 760f;

        private static PauseControlsHint AddControls(RectTransform panel)
        {
            ImportSprite(ControlsPath, 0);
            var size = new Vector2(ControlsWidth, ControlsWidth * ControlsImagePx.y / ControlsImagePx.x);
            var image = AddImage("Controls", panel, Load(ControlsPath));
            var rt = image.rectTransform;
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), size);

            var ru = new Text[ControlArrows.Length];
            var zh = new Text[ControlArrows.Length];
            for (int i = 0; i < ControlArrows.Length; i++)
            {
                var (tail, side) = ControlArrows[i];
                var anchor = new Vector2(tail.x / ControlsImagePx.x, 1f - tail.y / ControlsImagePx.y);
                var label = Child("Label_" + i, rt);
                Vector2 pivot = side == LabelSide.Above ? new Vector2(0.5f, 0f) : side == LabelSide.Below ? new Vector2(0.5f, 1f) : new Vector2(1f, 0.5f);
                Vector2 offset = side == LabelSide.Above ? new Vector2(0f, 4f) : side == LabelSide.Below ? new Vector2(0f, -4f) : new Vector2(-8f, 0f);
                Place(label, anchor, anchor, pivot, offset, new Vector2(200f, 40f));
                var align = side == LabelSide.Left ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
                ru[i] = AddText("TextRu", label, 22, align);
                Place(ru[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 24f));
                zh[i] = AddText("TextZh", label, 14, align);
                Place(zh[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 16f));
            }

            var hint = rt.gameObject.AddComponent<PauseControlsHint>();
            var so = new SerializedObject(hint);
            SetArray(so.FindProperty("textsRu"), ru);
            SetArray(so.FindProperty("textsZh"), zh);
            so.ApplyModifiedPropertiesWithoutUndo();
            return hint;
        }

        private static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void Sliced(Image image)
        {
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = FramePixelsPerUnit;
            Place(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private static PauseConfig EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<PauseConfig>(ConfigPath);
            if (config != null) return config;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ConfigPath));
            config = ScriptableObject.CreateInstance<PauseConfig>();
            config.fonts = AssetDatabase.LoadAssetAtPath<SlideshowConfig>("Assets/_Project/Data/Narrative/Slideshows/SlideshowConfig.asset");
            config.loadingConfig = AssetDatabase.LoadAssetAtPath<LoadingCoverConfig>("Assets/_Project/Data/Narrative/Slideshows/LoadingCoverConfig.asset");
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static void ImportSprite(string path, int border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogError($"[Pause] Нет текстуры {path}"); return; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
        }

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image AddImage(string name, Transform parent, Sprite sprite)
        {
            var image = Child(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = false;
            image.raycastTarget = false;
            return image;
        }

        private static Text AddText(string name, Transform parent, int size, TextAnchor anchor)
        {
            var text = Child(name, parent).gameObject.AddComponent<Text>();
            text.fontSize = size;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Wire(Object target, params (string field, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in fields)
            {
                var prop = so.FindProperty(field);
                if (prop == null) { Debug.LogError($"[Pause] Нет поля {field} у {target.GetType().Name}"); continue; }
                prop.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
