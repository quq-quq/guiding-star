using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowTan.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ShadowTan.EditorTools.Narrative
{
    // Сцена 00_Prologue — предисловие «Пророчество Паньгу» при запуске игры, первой в Build Profiles; после неё — главное меню.
    // Повторный запуск пересобирает сцену; заполненный ассет данных (тексты, тайминги, камера) не трогает.
    public static class PrologueBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/00_Prologue.unity";
        private const string DataPath = "Assets/_Project/Data/Narrative/Prologue.asset";
        private const string ImagePath = "Assets/_Project/Art/Prologue/Prologue_Pangu.jpg";
        private const string VoicePath = "Assets/_Project/Audio/Narrative/Prologue_Pangu_RU.mp3";
        private const string ShaderPath = "Assets/_Project/Art/Prologue/PrologueImage.shader";
        private const string SlideshowConfigPath = "Assets/_Project/Data/Narrative/Slideshows/SlideshowConfig.asset";
        private const string LoadingConfigPath = "Assets/_Project/Data/Narrative/Slideshows/LoadingCoverConfig.asset";
        private const string InputPath = "Assets/_Project/Settings/Input/ShadowTanInput.inputactions";
        private const string SourceImage = "Downloads/photo_2026-11-30_04-53-42.jpg";
        private const string SourceVoice = "Downloads/Telegram Desktop/ElevenLabs_2026_11_29T18_33_38_Stanislav_Deep,_Empathetic_and_Warm.mp3";

        [MenuItem("ShadowTan/Narrative/Build Prologue Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Выйди из Play Mode.");
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) throw new InvalidOperationException("Сохрани открытую сцену и запусти снова.");
            string returnTo = active.path;

            var image = ImportImage();
            var voice = ImportVoice();
            var data = Data(image, voice);
            BuildScene(data);
            AddFirstToBuild();
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(returnTo) && returnTo != ScenePath) EditorSceneManager.OpenScene(returnTo);
            Debug.Log("[Prologue] Сцена 00_Prologue собрана и стоит первой в Build Profiles.");
        }

        private static Texture2D ImportImage()
        {
            CopyIfMissing(SourceImage, ImagePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ImagePath);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ImagePath);
        }

        private static AudioClip ImportVoice()
        {
            CopyIfMissing(SourceVoice, VoicePath);
            var importer = (AudioImporter)AssetImporter.GetAtPath(VoicePath);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .8f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(VoicePath);
        }

        private static void CopyIfMissing(string relativeSource, string destination)
        {
            if (File.Exists(destination)) return;
            string source = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), relativeSource);
            if (!File.Exists(source)) throw new FileNotFoundException("Нет исходника", source);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(source, destination);
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        }

        // Тайминги фраз сняты с дорожки: паузы > 0.45 с при −38 dB (ffmpeg silencedetect).
        private static PrologueData Data(Texture2D image, AudioClip voice)
        {
            var data = AssetDatabase.LoadAssetAtPath<PrologueData>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PrologueData>();
                Directory.CreateDirectory(Path.GetDirectoryName(DataPath));
                AssetDatabase.CreateAsset(data, DataPath);
            }
            data.image = image;
            data.voice = voice;
            if (data.beats.Count == 0) data.beats = DefaultBeats();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static List<PrologueBeat> DefaultBeats()
        {
            var star = new Vector2(.496f, .55f);
            return new List<PrologueBeat>
            {
                Beat(0f, true, "", "", new Vector2(.5f, .5f), 1f, .25f, 1f, .8f),
                Beat(2.03f, true, "На заре времён, великий Паньгу сотворил мир, установив в нём порядок и гармонию.",
                    "在时间的黎明，伟大的盘古创造了世界，为天地立下秩序，赋予万物和谐。他将所有原初的混沌驱逐至宇宙的尽头，使其永世囚禁于此。",
                    new Vector2(.52f, .40f), 1.12f, .35f, 1f, 1f),
                Beat(7.94f, false, "Весь первозданный хаос он изгнал на самый край космоса, где тот был обречён на вечное заточение.", "",
                    new Vector2(.5f, .5f), 1.02f, .25f, .8f, 2.2f),
                Beat(14.96f, true, "Однажды на краю космоса появится девушка из далёкого мира.",
                    "终有一日，一位来自遥远世界的少女将出现在宇宙的尽头。混沌将试图欺骗她，利用她心中的希望来对付她自己，并险些得逞。",
                    new Vector2(.21f, .45f), 1.45f, .3f, 1f, 1f),
                Beat(19.49f, false, "Хаос попытается обмануть её, обратив её надежду против неё самой. И почти преуспеет в этом.", "",
                    new Vector2(.32f, .52f), 1.25f, .15f, .5f, 2.6f),
                Beat(26.36f, true, "Но в её руках окажется Полярная звезда — символ надежды и верного пути для русского народа, и символ незыблемого центра и вечного порядка для китайского народа.",
                    "然而，北极星将落入她的手中——它是俄罗斯民族希望与正确方向的象征，也是中华民族永恒不变的中心与恒久秩序的象征。",
                    star, 1.5f, .85f, 1f, .7f),
                Beat(37.53f, true, "И даже там, где угаснет свет остальных звёзд, она укажет ей путь.",
                    "即使在其他星辰的光芒皆已熄灭的地方，北极星仍将为她指引前路。借助它的力量，少女终将对抗混沌，重建世间被打破的和谐。",
                    new Vector2(.5f, .53f), 1.25f, 1.1f, 0f, .6f),
                Beat(42.44f, false, "С её помощью девушка сумеет противостоять хаосу и восстановить нарушенную гармонию мира.", "",
                    new Vector2(.6f, .53f), 1.1f, .9f, 1f, 1f),
                Beat(46f, false, "", "", new Vector2(.5f, .5f), 1f, .7f, 1f, .9f),
            };
        }

        private static PrologueBeat Beat(float time, bool paragraph, string ru, string zh, Vector2 focus, float zoom, float glow, float twinkle, float flow) =>
            new PrologueBeat { time = time, newParagraph = paragraph, ru = ru, zh = zh, focus = focus, zoom = zoom, starGlow = glow, twinkle = twinkle, flow = flow };

        private static void BuildScene(PrologueData data)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            var root = new GameObject("Prologue", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var voice = root.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;

            Stretch(NewImage("Background", root.transform).rectTransform).GetComponent<Image>().color = Color.black;
            var area = new GameObject("ImageArea", typeof(RectTransform), typeof(RectMask2D));
            area.transform.SetParent(root.transform, false);
            Stretch((RectTransform)area.transform);
            var image = NewRaw("Image", area.transform);
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;
            var vignette = NewRaw("Vignette", root.transform);
            Stretch(vignette.rectTransform);
            var shade = NewRaw("TextShade", root.transform);
            Stretch(shade.rectTransform, new Vector2(0f, 0f), new Vector2(1f, .48f));

            var title = Group("Title", root.transform, new Vector2(.1f, .4f), new Vector2(.9f, .62f));
            var titleRu = NewText("TitleRu", title.transform, TextAnchor.LowerCenter);
            Stretch(titleRu.rectTransform, new Vector2(0f, .42f), Vector2.one);
            var titleZh = NewText("TitleZh", title.transform, TextAnchor.UpperCenter);
            Stretch(titleZh.rectTransform, Vector2.zero, new Vector2(1f, .4f));

            // Абзац по левому краю узкой колонки: невидимые ещё фразы занимают место, и центровка «гуляла» бы.
            var text = Group("Text", root.transform, new Vector2(.17f, .035f), new Vector2(.83f, .33f));
            var textRu = NewText("TextRu", text.transform, TextAnchor.LowerLeft);
            Stretch(textRu.rectTransform, new Vector2(0f, .34f), Vector2.one);
            textRu.lineSpacing = 1.1f;
            var textZh = NewText("TextZh", text.transform, TextAnchor.UpperLeft);
            Stretch(textZh.rectTransform, Vector2.zero, new Vector2(1f, .27f));

            var cover = NewImage("FadeCover", root.transform);
            Stretch(cover.rectTransform);
            cover.color = Color.black;

            var skip = Group("SkipHold", root.transform, Vector2.one, Vector2.one);
            var skipRt = (RectTransform)skip.transform;
            skipRt.pivot = Vector2.one;
            skipRt.anchoredPosition = new Vector2(-48f, -40f);
            skipRt.sizeDelta = new Vector2(720f, 90f);
            var hintRu = NewText("HintRu", skip.transform, TextAnchor.LowerRight);
            hintRu.fontSize = 26;
            Stretch(hintRu.rectTransform, new Vector2(0f, .5f), Vector2.one, Vector2.zero, new Vector2(-86f, 0f));
            var hintZh = NewText("HintZh", skip.transform, TextAnchor.UpperRight);
            hintZh.fontSize = 20;
            Stretch(hintZh.rectTransform, Vector2.zero, new Vector2(1f, .5f), Vector2.zero, new Vector2(-86f, -4f));
            var rings = new[] { NewImage("RingBackground", skip.transform), NewImage("RingGlow", skip.transform), NewImage("RingFill", skip.transform) };
            foreach (var ring in rings)
            {
                var rt = ring.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, .5f);
                rt.anchoredPosition = new Vector2(-32f, 0f);
                rt.sizeDelta = new Vector2(64f, 64f);
            }
            rings[1].rectTransform.sizeDelta = new Vector2(92f, 92f);
            foreach (var ring in new[] { rings[1], rings[2] })
            {
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillClockwise = true;
            }
            var indicator = skip.gameObject.AddComponent<SkipHoldIndicator>();
            Assign(indicator, ("hintRu", hintRu), ("hintZh", hintZh), ("ringBackground", rings[0]), ("ringGlow", rings[1]), ("ringFill", rings[2]));

            var player = root.AddComponent<ProloguePlayer>();
            Assign(player,
                ("data", data),
                ("slideshowConfig", AssetDatabase.LoadAssetAtPath<SlideshowConfig>(SlideshowConfigPath)),
                ("loadingConfig", AssetDatabase.LoadAssetAtPath<LoadingCoverConfig>(LoadingConfigPath)),
                ("input", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath)),
                ("imageShader", AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath)),
                ("image", image), ("imageFitter", fitter), ("vignette", vignette), ("textShade", shade), ("fadeCover", cover),
                ("titleGroup", title), ("titleRu", titleRu), ("titleZh", titleZh),
                ("textGroup", text), ("textRu", textRu), ("textZh", textZh),
                ("skipIndicator", indicator), ("skipGroup", skip), ("voice", voice));

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void AddFirstToBuild()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static CanvasGroup Group(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform, min, max);
            var group = go.GetComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            return group;
        }

        private static Image NewImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static RawImage NewRaw(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        private static Text NewText(string name, Transform parent, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .65f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private static RectTransform Stretch(RectTransform rt) => Stretch(rt, Vector2.zero, Vector2.one);
        private static RectTransform Stretch(RectTransform rt, Vector2 min, Vector2 max) => Stretch(rt, min, max, Vector2.zero, Vector2.zero);

        private static RectTransform Stretch(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            return rt;
        }

        private static void Assign(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
