using TanShadow.Seasons;
using UnityEngine;

namespace TanShadow.Spring
{
    // Эмбиенс и музыка весны: ветер в ущелье, вода, редкие птицы и тихие ноты. Всё приглушается, когда дракон замечает игрока.
    // Музыки и весеннего эмбиенса в репозитории нет, поэтому ветер и птицы — клипы других сезонов, вода и ноты синтезируются
    // (PlaceholderSynth). Заменить: подставить клипы в SpringSliceConfig. Громкости — там же.
    [DisallowMultipleComponent]
    public sealed class SpringSoundscape : MonoBehaviour
    {
        [SerializeField] SpringSliceConfig config;
        [SerializeField] SpringDragonEncounter encounter;

        AudioSource wind, water, birds, music;
        AudioClip waterClip;
        AudioClip[] notes;
        float fade, nextBird, nextNote;

        void OnEnable()
        {
            if (!config) return;
            wind = NewSource("Spring · wind", config.windClip, true);
            waterClip = PlaceholderSynth.Noise("Spring · water", 4f, .1f, .25f, true);
            water = NewSource("Spring · water", waterClip, true);
            birds = NewSource("Spring · birds", null, false);
            music = NewSource("Spring · music", null, false);
            birds.volume = music.volume = 1f;   // громкость одиночных звуков задаётся при PlayOneShot

            var frequencies = config.musicNotes ?? new float[0];
            notes = new AudioClip[frequencies.Length];
            for (int i = 0; i < notes.Length; i++)
                notes[i] = PlaceholderSynth.Tone("Spring · note " + frequencies[i], config.musicNoteSeconds, frequencies[i],
                    config.musicNoteDecay, .5f, 2f);

            fade = 0f;
            nextBird = Time.time + Random.Range(3f, config.birdMaxInterval);
            nextNote = Time.time + Random.Range(1f, config.musicMinGap);
        }

        void OnDisable()
        {
            foreach (var source in new[] { wind, water, birds, music }) if (source) Destroy(source);
            if (waterClip) Destroy(waterClip);
            if (notes != null) foreach (var note in notes) if (note) Destroy(note);
        }

        AudioSource NewSource(string title, AudioClip clip, bool loop)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            if (clip) source.Play();
            return source;
        }

        void Update()
        {
            if (!config || wind == null) return;
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / config.ambienceFadeInSeconds);
            float awareness = encounter && !encounter.IsDefeated ? encounter.Awareness : 0f;
            float duck = 1f - config.duckAtFullAwareness * awareness;
            float level = fade * duck * config.sfxMaster;

            wind.volume = config.windVolume * level;
            water.volume = config.waterVolume * level;

            if (Time.time >= nextBird && config.birdClips != null && config.birdClips.Length > 0)
            {
                nextBird = Time.time + Random.Range(config.birdMinInterval, config.birdMaxInterval);
                var clip = config.birdClips[Random.Range(0, config.birdClips.Length)];
                if (clip)
                {
                    birds.pitch = Random.Range(.92f, 1.08f);
                    birds.PlayOneShot(clip, config.birdVolume * level);
                }
            }

            if (Time.time >= nextNote && notes.Length > 0)
            {
                nextNote = Time.time + Random.Range(config.musicMinGap, config.musicMaxGap);
                music.PlayOneShot(notes[Random.Range(0, notes.Length)], config.musicVolume * level);
            }
        }
    }
}
