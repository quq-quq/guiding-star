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

        float target;      // 0 — туман, 1 — метель
        float blend;
        float fadeTime = 3f;
        bool dead;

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
            var cam = Camera.main;
            if (blizzardSnow != null && cam != null) blizzardSnow.transform.position = cam.transform.position + cam.transform.forward * 8f;
        }

        void Apply()
        {
            if (routeFog != null) routeFog.weight = dead ? 0f : 1f - blend;
            if (blizzard != null) blizzard.weight = dead ? 0f : blend;
            if (blizzardSnow == null) return;
            var emission = blizzardSnow.emission;
            emission.enabled = !dead && blend > 0.05f;
            if (emission.enabled && !blizzardSnow.isPlaying) blizzardSnow.Play();
            var main = blizzardSnow.main;
            main.startColor = new Color(1f, 1f, 1f, blend);
        }
    }
}
