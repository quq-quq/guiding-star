using UnityEngine;
using UnityEngine.UI;

namespace ShadowTan.UI
{
    // Кнопка экрана паузы: рамка и подпись RU/ZH. Светящаяся рамка лежит поверх тёмной
    // и плавно проявляется, когда кнопка выбрана; текст так же переходит от тусклого к яркому.
    public sealed class PauseButton : MonoBehaviour
    {
        [SerializeField] private Image frameLit;
        [SerializeField] private Text textRu;
        [SerializeField] private Text textZh;

        private PauseConfig config;
        private float lit;
        private float target;

        public void Setup(PauseConfig value, string ru, string zh, Font ruFont, Font zhFont)
        {
            config = value;
            textRu.text = ru;
            textRu.font = ruFont;
            textZh.text = zh;
            textZh.font = zhFont;
            SetLit(false, instant: true);
        }

        public void SetLit(bool value, bool instant = false)
        {
            target = value ? 1f : 0f;
            if (instant) lit = target;
            Apply();
        }

        private void Update()
        {
            if (Mathf.Approximately(lit, target)) return;
            float seconds = config.selectSeconds;
            lit = seconds > 0f ? Mathf.MoveTowards(lit, target, Time.unscaledDeltaTime / seconds) : target;
            Apply();
        }

        private void Apply()
        {
            var c = frameLit.color;
            c.a = lit;
            frameLit.color = c;
            textRu.color = Color.Lerp(config.dimText, config.litText, lit);
            textZh.color = Color.Lerp(config.dimSecondary, config.litSecondary, lit);
        }
    }
}
