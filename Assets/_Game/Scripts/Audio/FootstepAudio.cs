using UnityEngine;

namespace TanShadow.Audio
{
    // Получатель Animation Event «Footstep» на объекте с Animator героини: звук шага по поверхности уровня.
    // Каждый шаг — свой источник из маленького пула с лёгкой вариацией высоты и громкости (профиль STEP).
    // Записи шагов длинные (до 2 с), поэтому звучит только начало: maxSeconds и короткое затухание.
    public sealed class FootstepAudio : MonoBehaviour
    {
        [SerializeField] AudioClip[] clips;
        [SerializeField, Range(0f, 1f)] float volume = .7f;
        [SerializeField] Vector2 pitch = new Vector2(.94f, 1.06f);
        [SerializeField, Tooltip("Отклонение громкости, dB")] Vector2 gainDb = new Vector2(-2f, 0f);
        [SerializeField] float maxSeconds = .45f;
        [SerializeField] float fadeSeconds = .08f;
        [SerializeField, Tooltip("Защита от двойного события при смешивании клипов, с")] float minInterval = .16f;
        [SerializeField, Range(0f, 1f)] float spatialBlend = .4f;

        readonly AudioSource[] pool = new AudioSource[3];
        readonly float[] startedAt = new float[3];
        int next;
        float lastStep = -10f;

        void Awake()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = spatialBlend;
                source.dopplerLevel = 0f;
                source.minDistance = 2f;
                source.maxDistance = 20f;
                source.priority = 100;
                pool[i] = source;
            }
        }

        // Unity вызывает метод по имени события; параметр AnimationEvent подходит к событию с любыми аргументами.
        public void Footstep(AnimationEvent _)
        {
            if (clips == null || clips.Length == 0 || Time.time - lastStep < minInterval) return;
            lastStep = Time.time;
            var source = pool[next];
            startedAt[next] = Time.time;
            next = (next + 1) % pool.Length;
            source.Stop();
            source.clip = clips[Random.Range(0, clips.Length)];
            source.pitch = Random.Range(pitch.x, pitch.y);
            source.volume = volume * Mathf.Pow(10f, Random.Range(gainDb.x, gainDb.y) / 20f);
            source.Play();
        }

        void Update()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                var source = pool[i];
                if (!source.isPlaying) continue;
                float age = Time.time - startedAt[i];
                if (age > maxSeconds + fadeSeconds) source.Stop();
                else if (age > maxSeconds) source.volume *= Mathf.Clamp01(1f - Time.deltaTime / fadeSeconds);
            }
        }
    }
}
