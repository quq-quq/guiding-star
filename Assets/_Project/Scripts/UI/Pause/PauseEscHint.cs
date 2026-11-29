using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowTan.UI
{
    // Подсказка в левом верхнем углу: светящаяся клавиша Esc и «Пауза» с китайским переводом.
    // Тёмная клавиша лежит под светящейся; прожатие — светящаяся гаснет и загорается снова.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PauseEscHint : MonoBehaviour
    {
        [SerializeField] private Image keyLit;
        [SerializeField] private Text textRu;
        [SerializeField] private Text textZh;

        private PauseConfig config;
        private CanvasGroup group;
        private Coroutine running;

        public void Setup(PauseConfig value, Font ruFont, Font zhFont)
        {
            config = value;
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
            SetLit(1f);

            textRu.text = config.hintRu;
            textRu.font = ruFont;
            textRu.color = config.litText;
            textZh.text = config.hintZh;
            textZh.font = zhFont;
            textZh.color = config.litSecondary;
        }

        // Esc нажали: клавиша прожимается, отпускается, затем подсказка исчезает.
        public void Press() => Run(PressRoutine());

        // Пауза снята: подсказка плавно возвращается.
        public void Show() => Run(ShowRoutine());

        private void Run(IEnumerator routine)
        {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(routine);
        }

        private IEnumerator PressRoutine()
        {
            yield return Tween(1f, 0f, config.escPressSeconds, SetLit);
            yield return WaitUnscaled(config.escHoldSeconds);
            yield return Tween(0f, 1f, config.escReleaseSeconds, SetLit);
            yield return Tween(group.alpha, 0f, config.hintHideSeconds, a => group.alpha = a);
            running = null;
        }

        private IEnumerator ShowRoutine()
        {
            SetLit(1f);
            yield return Tween(group.alpha, 1f, config.hintShowSeconds, a => group.alpha = a);
            running = null;
        }

        private void SetLit(float alpha)
        {
            var c = keyLit.color;
            c.a = alpha;
            keyLit.color = c;
        }

        // Пауза останавливает время, поэтому всё анимируется по немасштабированному.
        private static IEnumerator Tween(float from, float to, float seconds, System.Action<float> apply)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                apply(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            apply(to);
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }
    }
}
