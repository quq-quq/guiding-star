using UnityEngine;
using UnityEngine.UI;

namespace ShadowTan.UI
{
    // Схема управления в центре экрана паузы: картинка клавиатуры и мыши, у каждой стрелки подпись RU/ZH.
    // Подписи берутся из PauseConfig.controlLabels в том же порядке, что и textsRu/textsZh.
    public sealed class PauseControlsHint : MonoBehaviour
    {
        [SerializeField] private Text[] textsRu;
        [SerializeField] private Text[] textsZh;

        public void Setup(PauseConfig config, Font ruFont, Font zhFont)
        {
            for (int i = 0; i < textsRu.Length; i++)
            {
                var label = config.controlLabels != null && i < config.controlLabels.Length ? config.controlLabels[i] : null;
                Fill(textsRu[i], label?.ru, ruFont, config.litText);
                Fill(textsZh[i], label?.zh, zhFont, config.litSecondary);
            }
        }

        private static void Fill(Text text, string value, Font font, Color color)
        {
            text.text = value ?? string.Empty;
            text.font = font;
            text.color = color;
        }
    }
}
