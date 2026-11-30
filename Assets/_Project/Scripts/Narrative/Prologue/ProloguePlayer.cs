using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShadowTan.Narrative
{
    // Предисловие при запуске: картинка «живёт» (течение мазков, вихрь и сияние звезды, мерцание, медленная камера
    // по смыслу фраз), текст проявляется по фразам в такт озвучке. Пропуск — зажать Skip, как в слайд-шоу.
    // Время берётся из дорожки озвучки, поэтому текст и камера не уходят от голоса.
    public sealed class ProloguePlayer : MonoBehaviour
    {
        [SerializeField] private PrologueData data;
        [SerializeField] private SlideshowConfig slideshowConfig;
        [SerializeField] private LoadingCoverConfig loadingConfig;
        [SerializeField] private InputActionAsset input;
        [SerializeField] private Shader imageShader;

        [Header("UI")]
        [SerializeField] private RawImage image;
        [SerializeField] private AspectRatioFitter imageFitter;
        [SerializeField] private RawImage vignette;
        [SerializeField] private RawImage textShade;
        [SerializeField] private Image fadeCover;
        [SerializeField] private CanvasGroup titleGroup;
        [SerializeField] private Text titleRu, titleZh;
        [SerializeField] private CanvasGroup textGroup;
        [SerializeField] private Text textRu, textZh;
        [SerializeField] private SkipHoldIndicator skipIndicator;
        [SerializeField] private CanvasGroup skipGroup;
        [SerializeField] private AudioSource voice;

        private static readonly int FlowId = Shader.PropertyToID("_Flow");
        private static readonly int SwirlId = Shader.PropertyToID("_Swirl");
        private static readonly int StarUvId = Shader.PropertyToID("_StarUV");
        private static readonly int StarColorId = Shader.PropertyToID("_StarColor");
        private static readonly int StarGlowId = Shader.PropertyToID("_StarGlow");
        private static readonly int TwinkleId = Shader.PropertyToID("_Twinkle");
        private static readonly int StarsId = Shader.PropertyToID("_Stars");
        private static readonly int StarCountId = Shader.PropertyToID("_StarCount");
        private static readonly int ClockId = Shader.PropertyToID("_Clock");

        private Material material;
        private InputAction skipAction;
        private float clock = -10f, startedAt, skipProgress;
        private bool voiceStarted, leaving;
        private int paragraph = -1;
        private float paragraphShownAt;
        private Vector2 focus, focusVelocity;
        private float zoom = 1f, zoomVelocity;
        private float glow, glowVelocity, twinkle = 1f, twinkleVelocity, flow = 1f, flowVelocity;
        private readonly StringBuilder builder = new StringBuilder();

        private void Awake()
        {
            skipAction = input.FindActionMap("Slideshow", true).FindAction("Skip", true);
            material = new Material(imageShader) { hideFlags = HideFlags.HideAndDontSave };
            image.material = material;
            image.texture = data.image;
            if (data.image != null) imageFitter.aspectRatio = (float)data.image.width / data.image.height;
            vignette.texture = Gradients.Vignette();
            textShade.texture = Gradients.Bottom();

            var ruFont = slideshowConfig.RuFont();
            var zhFont = slideshowConfig.ZhFont();
            titleRu.font = textRu.font = ruFont;
            titleZh.font = textZh.font = zhFont;
            titleRu.text = data.titleRu;
            titleZh.text = data.titleZh;
            titleRu.fontSize = data.titleRuSize;
            titleZh.fontSize = data.titleZhSize;
            textRu.fontSize = data.ruSize;
            textZh.fontSize = data.zhSize;
            titleRu.color = textRu.color = data.ruColor;
            titleZh.color = textZh.color = data.zhColor;
            textRu.supportRichText = true;
            titleGroup.alpha = textGroup.alpha = 0f;
            textRu.text = textZh.text = "";
            skipIndicator.Setup(slideshowConfig, ruFont, zhFont);
            skipGroup.alpha = 0f;

            var first = data.beats.Count > 0 ? data.beats[0] : new PrologueBeat();
            focus = first.focus;
            zoom = first.zoom;
            glow = first.starGlow;
            twinkle = first.twinkle;
            flow = first.flow;
            material.SetVector(StarUvId, data.starUV);
            material.SetColor(StarColorId, data.starColor);
            var stars = new Vector4[8];
            for (int i = 0; i < stars.Length && i < data.twinkleStars.Length; i++) stars[i] = data.twinkleStars[i];
            material.SetVectorArray(StarsId, stars);
            material.SetFloat(StarCountId, Mathf.Min(8, data.twinkleStars.Length));
            SetCover(1f);
        }

        private void OnEnable() => input.FindActionMap("Slideshow", true).Enable();
        private void OnDisable() => input.FindActionMap("Slideshow", true).Disable();
        private void OnDestroy() { if (material != null) Destroy(material); }

        private void Start()
        {
            Cursor.visible = false;
            startedAt = Time.unscaledTime;
        }

        private void Update()
        {
            float since = Time.unscaledTime - startedAt;
            if (!voiceStarted && since >= data.voiceDelay)
            {
                voiceStarted = true;
                if (data.voice != null) { voice.clip = data.voice; voice.Play(); }
            }
            // Часы предисловия = позиция озвучки; без дорожки — просто время.
            clock = voiceStarted && voice.isPlaying ? voice.time : since - data.voiceDelay;

            if (!leaving)
            {
                SetCover(1f - Mathf.SmoothStep(0f, 1f, since / Mathf.Max(.01f, data.fadeInSeconds)));
                UpdateSkip(since);
                float end = (data.voice != null ? data.voice.length : LastBeatTime() + 4f) + data.holdAfterVoice;
                if (clock >= end) Leave();
            }

            UpdateTitle();
            UpdateText();
            UpdateImage();
        }

        private float LastBeatTime() => data.beats.Count > 0 ? data.beats[data.beats.Count - 1].time : 0f;

        private int BeatIndex()
        {
            int index = -1;
            for (int i = 0; i < data.beats.Count; i++) if (clock >= data.beats[i].time) index = i;
            return index;
        }

        private void UpdateTitle()
        {
            float fadeIn = Mathf.Clamp01((clock + .3f) / .9f);
            float fadeOut = 1f - Mathf.Clamp01((clock - data.titleSeconds) / .9f);
            titleGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(fadeIn, fadeOut));
            // Заголовок едва заметно растёт, пока виден.
            titleGroup.transform.localScale = Vector3.one * (1f + Mathf.Clamp01((clock + .3f) / (data.titleSeconds + 1.2f)) * .04f);
        }

        // Абзац собирается из фраз: каждая проявляется в свою секунду. Прозрачность фразы — тегом цвета внутри одного Text,
        // так абзац переносится по словам один раз и не прыгает, когда добавляется следующая фраза.
        private void UpdateText()
        {
            int beat = BeatIndex();
            int start = beat;
            while (start > 0 && !data.beats[start].newParagraph) start--;
            if (beat >= 0 && start != paragraph)
            {
                if (paragraph >= 0 && textGroup.alpha > .01f && !string.IsNullOrEmpty(data.beats[paragraph].ru))
                {
                    textGroup.alpha = Mathf.MoveTowards(textGroup.alpha, 0f, Time.unscaledDeltaTime / data.paragraphFadeSeconds);
                    if (textGroup.alpha > .01f) return;
                }
                paragraph = start;
                paragraphShownAt = clock;
            }
            if (paragraph < 0) return;

            int end = paragraph + 1;
            while (end < data.beats.Count && !data.beats[end].newParagraph) end++;
            builder.Clear();
            for (int i = paragraph; i < end; i++)
            {
                var b = data.beats[i];
                float a = Mathf.SmoothStep(0f, 1f, (clock - b.time) / data.sentenceFadeSeconds);
                if (i > paragraph) builder.Append(' ');
                builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(data.ruColor))
                       .Append(((int)(a * 255f)).ToString("X2")).Append('>').Append(b.ru).Append("</color>");
            }
            textRu.text = builder.ToString();
            textZh.text = data.beats[paragraph].zh;
            float since = clock - paragraphShownAt;
            textGroup.alpha = Mathf.MoveTowards(textGroup.alpha, 1f, Time.unscaledDeltaTime / data.paragraphFadeSeconds);
            // Китайский абзац проявляется чуть позже и медленнее, текст едва заметно всплывает.
            textZh.color = WithAlpha(data.zhColor, Mathf.SmoothStep(0f, 1f, (since - .5f) / 1.6f));
            ((RectTransform)textGroup.transform).anchoredPosition = new Vector2(0f, -10f * (1f - Mathf.SmoothStep(0f, 1f, since / 1.5f)));
        }

        private void UpdateImage()
        {
            int beat = BeatIndex();
            var target = beat >= 0 ? data.beats[beat] : (data.beats.Count > 0 ? data.beats[0] : new PrologueBeat());
            float dt = Time.unscaledDeltaTime;
            focus = Vector2.SmoothDamp(focus, target.focus, ref focusVelocity, data.cameraSmoothSeconds, Mathf.Infinity, dt);
            zoom = Mathf.SmoothDamp(zoom, Mathf.Max(1f, target.zoom), ref zoomVelocity, data.cameraSmoothSeconds, Mathf.Infinity, dt);
            glow = Mathf.SmoothDamp(glow, target.starGlow, ref glowVelocity, data.parameterSmoothSeconds, Mathf.Infinity, dt);
            twinkle = Mathf.SmoothDamp(twinkle, target.twinkle, ref twinkleVelocity, data.parameterSmoothSeconds, Mathf.Infinity, dt);
            flow = Mathf.SmoothDamp(flow, target.flow, ref flowVelocity, data.parameterSmoothSeconds, Mathf.Infinity, dt);

            float t = Time.unscaledTime - startedAt;
            float w = data.breathePeriod > 0f ? t * Mathf.PI * 2f / data.breathePeriod : 0f;
            var center = focus + new Vector2(Mathf.Sin(w), Mathf.Sin(w * .73f + 1.3f)) * data.breatheAmplitude;
            float size = 1f / zoom;
            center.x = Mathf.Clamp(center.x, size * .5f, 1f - size * .5f);
            center.y = Mathf.Clamp(center.y, size * .5f, 1f - size * .5f);
            image.uvRect = new Rect(center - Vector2.one * size * .5f, Vector2.one * size);

            material.SetFloat(FlowId, data.flowStrength * flow);
            material.SetFloat(SwirlId, data.swirlStrength * flow);
            material.SetFloat(StarGlowId, glow);
            material.SetFloat(TwinkleId, twinkle);
            material.SetFloat(ClockId, t);
        }

        private void UpdateSkip(float since)
        {
            skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, since > data.fadeInSeconds ? 1f : 0f, Time.unscaledDeltaTime);
            if (skipAction.IsPressed()) skipProgress += Time.unscaledDeltaTime / slideshowConfig.skipHoldSeconds;
            else if (slideshowConfig.skipReleaseDrainSeconds > 0f) skipProgress -= Time.unscaledDeltaTime / slideshowConfig.skipReleaseDrainSeconds;
            else skipProgress = 0f;
            skipProgress = Mathf.Clamp01(skipProgress);
            skipIndicator.SetProgress(skipProgress);
            if (skipProgress >= 1f) Leave();
        }

        private void Leave()
        {
            if (leaving) return;
            leaving = true;
            StartCoroutine(LeaveRoutine());
        }

        private IEnumerator LeaveRoutine()
        {
            float from = fadeCover.color.a, volume = voice.volume;
            for (float t = 0f; t < data.fadeOutSeconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / data.fadeOutSeconds);
                SetCover(Mathf.Lerp(from, 1f, k));
                skipGroup.alpha = 1f - k;
                voice.volume = volume * (1f - k);
                yield return null;
            }
            SetCover(1f);
            voice.Stop();
            Cursor.visible = true;
            if (Application.CanStreamedLevelBeLoaded(data.nextScene))
                LoadingCover.LoadScene(data.nextScene, LoadingCover.Kind.Yin, loadingConfig, false);
            else Debug.LogWarning("[Prologue] Сцена «" + data.nextScene + "» не в Build Profiles.");
        }

        private void SetCover(float alpha) => fadeCover.color = WithAlpha(Color.black, alpha);
        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        // Градиенты рисуются кодом: виньетка по краям и тёмная подложка под текстом.
        private static class Gradients
        {
            private static Texture2D vignette, bottom;

            public static Texture2D Vignette()
            {
                if (vignette != null) return vignette;
                const int size = 256;
                vignette = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size * 2f - 1f, v = (y + .5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * .8f + v * v);
                    vignette.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, .78f, (d - .55f) / .75f)));
                }
                vignette.Apply();
                return vignette;
            }

            public static Texture2D Bottom()
            {
                if (bottom != null) return bottom;
                const int size = 128;
                bottom = new Texture2D(4, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < size; y++)
                {
                    float a = Mathf.Pow(1f - (y + .5f) / size, 1.4f) * .9f;
                    for (int x = 0; x < 4; x++) bottom.SetPixel(x, y, new Color(.01f, .01f, .04f, a));
                }
                bottom.Apply();
                return bottom;
            }
        }
    }
}
