using System.Collections;
using ShadowTan.UI;
using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.UI;

namespace TanShadow.Spring
{
    // Фидбек удара по жемчужине: остановка кадра, вспышка по экрану, звук взмаха и попадания.
    // Тряску камеры и искры/трещины на жемчужине делают SpringDragonEncounter и SpringPearlPulse.
    // Числа — в SpringSliceConfig.
    [DisallowMultipleComponent]
    public sealed class SpringHitFeedback : MonoBehaviour
    {
        [SerializeField] SpringSliceConfig config;
        [SerializeField] MotionLabGuardian guardian;

        // Остановка кадра обнуляет Time.timeScale на доли секунды; вибрация и пауза должны отличать её от настоящей паузы.
        public static bool HitstopActive { get; private set; }

        AudioSource audioSource;
        Image flash;
        float flashAlpha, flashPeak;
        bool wasSlashing;
        Coroutine hitstop;

        void OnEnable()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            var canvasObject = new GameObject("Hit flash HUD");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var imageObject = new GameObject("Flash", typeof(RectTransform));
            imageObject.transform.SetParent(canvasObject.transform, false);
            flash = imageObject.AddComponent<Image>();
            flash.raycastTarget = false;
            var rect = flash.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            flash.color = new Color(1f, 1f, 1f, 0f);
        }

        void OnDisable()
        {
            EndHitstop();
            // При выходе из Play канвас может быть уже уничтожен раньше картинки.
            if (flash && flash.canvas) Destroy(flash.canvas.gameObject);
            if (audioSource) Destroy(audioSource);
        }

        public void Hit(bool counted, bool final)
        {
            if (!config) return;
            if (config.hitLayerClip && counted) audioSource.PlayOneShot(config.hitLayerClip, config.hitLayerVolume * config.sfxMaster);

            flashPeak = final ? config.flashFinal : counted ? config.flashCounted : 0f;
            flashAlpha = flashPeak;

            float stop = counted ? config.hitstopCounted : config.hitstopOther;
            if (hitstop == null && stop > 0f && !PauseMenu.IsPaused && Time.timeScale > 0f)
                hitstop = StartCoroutine(Hitstop(stop));
        }

        IEnumerator Hitstop(float seconds)
        {
            float before = Time.timeScale;
            HitstopActive = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            hitstop = null;
            RestoreTime(before);
        }

        void EndHitstop()
        {
            if (hitstop != null) { StopCoroutine(hitstop); hitstop = null; }
            RestoreTime(1f);
        }

        static void RestoreTime(float scale)
        {
            if (!HitstopActive) return;
            HitstopActive = false;
            // Если за эти доли секунды успели открыть паузу, время вернёт она.
            if (!PauseMenu.IsPaused && Time.timeScale == 0f) Time.timeScale = scale;
        }

        void Update()
        {
            if (!config) return;

            if (guardian)
            {
                bool slashing = guardian.IsSlashing;
                if (slashing && !wasSlashing && config.swingClip)
                    audioSource.PlayOneShot(config.swingClip, config.swingVolume * config.sfxMaster);
                wasSlashing = slashing;
            }

            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, flashPeak / Mathf.Max(.05f, config.flashSeconds) * Time.unscaledDeltaTime);
                var c = config.flashColor;
                flash.color = new Color(c.r, c.g, c.b, flashAlpha);
            }
        }
    }
}
