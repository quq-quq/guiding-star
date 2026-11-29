using UnityEngine;
using UnityEngine.UI;

namespace TanShadow.Spring
{
    // Сигналы опасности весны без шкалы обнаружения (I-13, §29.5):
    //  • пока дракон замечает игрока, края экрана слегка темнеют красным (тряску камеры и шипение делает SpringDragonEncounter);
    //  • когда дракон бросается, на кадр вспыхивает красный 危 и края экрана — это и есть «дракон нападает».
    // Только читает состояние встречи, на игру не влияет. Силу задаёт SpringSliceConfig.
    [DisallowMultipleComponent]
    public sealed class SpringDragonAlert : MonoBehaviour
    {
        [SerializeField] SpringDragonEncounter encounter;
        [SerializeField] SpringSliceConfig config;

        Canvas canvas;
        Image vignette;
        Text kanji;
        Texture2D vignetteTexture;
        Sprite vignetteSprite;
        float vignetteAlpha, lunge;
        bool wasCaught;

        void OnEnable() => Build();

        void OnDisable()
        {
            if (canvas) Destroy(canvas.gameObject);
            if (vignetteSprite) Destroy(vignetteSprite);
            if (vignetteTexture) Destroy(vignetteTexture);
        }

        void Build()
        {
            const int size = 128;
            vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + .5f) / size * 2f - 1f, y = (j + .5f) / size * 2f - 1f;
                float t = Mathf.Clamp01((Mathf.Sqrt(x * x + y * y) - .55f) / .6f);
                float a = t * t * (3f - 2f * t);
                pixels[j * size + i] = new Color(1f, 1f, 1f, a * a);
            }
            vignetteTexture.SetPixels32(pixels);
            vignetteTexture.Apply(false, true);
            vignetteSprite = Sprite.Create(vignetteTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));

            var root = new GameObject("Dragon alert HUD");
            root.transform.SetParent(transform, false);
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            vignette = NewChild<Image>("Vignette", root.transform);
            vignette.sprite = vignetteSprite;
            vignette.raycastTarget = false;
            Stretch(vignette.rectTransform);
            vignette.color = new Color(1f, .05f, .03f, 0f);

            kanji = NewChild<Text>("Kanji", root.transform);
            kanji.font = TanShadow.UI.CjkFont.Get();
            kanji.text = "危";
            kanji.fontSize = 260;
            kanji.alignment = TextAnchor.MiddleCenter;
            kanji.raycastTarget = false;
            kanji.horizontalOverflow = HorizontalWrapMode.Overflow;
            kanji.verticalOverflow = VerticalWrapMode.Overflow;
            kanji.color = new Color(1f, .1f, .08f, 0f);
            kanji.rectTransform.anchorMin = kanji.rectTransform.anchorMax = new Vector2(.5f, .5f);
            kanji.rectTransform.sizeDelta = new Vector2(500f, 500f);
        }

        static T NewChild<T>(string name, Transform parent) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            return go.GetComponent<T>();
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void LateUpdate()
        {
            if (!encounter || !config || !canvas) return;
            float dt = Time.unscaledDeltaTime;

            bool caught = encounter.PlayerCaught;
            if (caught && !wasCaught) lunge = 1f;
            wasCaught = caught;
            lunge = Mathf.MoveTowards(lunge, 0f, dt / config.lungeFlashSeconds);

            float awareness = encounter.IsDefeated || caught ? 0f : encounter.Awareness;
            float wanted = Mathf.Max(Mathf.Pow(awareness, 1.3f) * config.awarenessVignette, lunge * .85f);
            vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, wanted, dt * (wanted > vignetteAlpha ? 3.5f : 1.2f));
            vignette.color = new Color(1f, .05f, .03f, vignetteAlpha);
            kanji.color = new Color(1f, .1f, .08f, lunge * lunge);
            kanji.rectTransform.localScale = Vector3.one * (1f + .25f * (1f - lunge));
        }
    }
}
