using UnityEngine;
using UnityEngine.Rendering;

namespace TanShadow.Winter
{
    // Погода зимы (ARCHITECTURE §13.4.9): на маршруте туман, на панцире метель, после победы — ничего.
    // Туман и метель — два глобальных Volume, между ними плавный переход; снег метели летит вокруг камеры.
    public sealed class XuanwuWeather : MonoBehaviour
    {
        [Tooltip("Туман маршрута (Atmosphere_Winter_Fog)")]
        public Volume routeFog;
        [Tooltip("Метель на панцире (Atmosphere_Winter_Blizzard)")]
        public Volume blizzard;
        [Tooltip("Снег метели; держится у камеры")]
        public ParticleSystem blizzardSnow;
        [SerializeField] Light keyLight;
        [SerializeField] Light fillLight;
        [SerializeField] Camera view;
        [SerializeField, Range(0f, 1f)] float stormKey = .42f;
        [SerializeField, Range(0f, 1f)] float stormFill = .76f;
        [SerializeField] Color stormLightTint = new Color(.68f, .80f, .98f);

        float target;      // 0 — туман, 1 — метель
        float blend;
        float fadeTime = 3f;
        bool dead;
        float keyIntensity, fillIntensity;
        float snowRate;
        Color keyColor, fillColor;
        public float Storm => dead ? 0f : Mathf.SmoothStep(0f, 1f, blend);

        void Awake()
        {
            if (keyLight != null) { keyIntensity = keyLight.intensity; keyColor = keyLight.color; }
            if (fillLight != null) { fillIntensity = fillLight.intensity; fillColor = fillLight.color; }
            if (blizzardSnow != null) snowRate = blizzardSnow.emission.rateOverTime.constant;
        }

        void Start() => Apply();

        public void SetBlizzard(bool on, float fade)
        {
            target = on ? 1f : 0f;
            fadeTime = Mathf.Max(0.01f, fade);
            if (fade <= 0f) blend = target;
            Apply();
        }

        // Мёртвый мир: ни тумана, ни метели.
        public void SetDead()
        {
            dead = true;
            if (blizzardSnow != null) blizzardSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Apply();
        }

        public void ResetWeather()
        {
            dead = false;
            target = blend = 0f;
            Apply();
        }

        void Update()
        {
            if (!Mathf.Approximately(blend, target))
            {
                blend = Mathf.MoveTowards(blend, target, Time.deltaTime / fadeTime);
                Apply();
            }
        }

        void LateUpdate()
        {
            var cam = view != null ? view : Camera.main;
            if (blizzardSnow != null && cam != null)
                blizzardSnow.transform.position = cam.transform.position + cam.transform.forward * 5.5f + Vector3.up * 1.6f;
        }

        void Apply()
        {
            float storm = Storm;
            if (routeFog != null) routeFog.weight = dead ? 0f : view != null ? 1f : 1f - blend;
            if (blizzard != null) blizzard.weight = storm;
            if (keyLight != null)
            {
                keyLight.intensity = keyIntensity * Mathf.Lerp(1f, stormKey, storm);
                keyLight.color = Color.Lerp(keyColor, stormLightTint, storm);
            }
            if (fillLight != null)
            {
                fillLight.intensity = fillIntensity * Mathf.Lerp(1f, stormFill, storm);
                fillLight.color = Color.Lerp(fillColor, stormLightTint, storm * .55f);
            }
            if (blizzardSnow == null) return;
            var emission = blizzardSnow.emission;
            emission.enabled = storm > 0.04f;
            if (emission.enabled && !blizzardSnow.isPlaying) blizzardSnow.Play();
            if (view != null) emission.rateOverTime = snowRate * storm;
            else
            {
                var main = blizzardSnow.main;
                main.startColor = new Color(1f, 1f, 1f, blend);
            }
        }
    }
}
