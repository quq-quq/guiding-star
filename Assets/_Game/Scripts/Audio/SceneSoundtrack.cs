using ShadowTan.Flow;
using UnityEngine;

namespace TanShadow.Audio
{
    // Музыка и фон уровня из библиотеки Game_Audio_Balanced: два 2D-источника в петле с плавным входом.
    // Громкость клипов уже сведена, поэтому источники стоят на 1, уровень задают группы микшера Music/Ambience.
    public sealed class SceneSoundtrack : MonoBehaviour
    {
        [SerializeField] AudioClip music;
        [SerializeField] AudioClip ambience;
        [SerializeField, Range(0f, 1f)] float musicVolume = 1f;
        [SerializeField, Range(0f, 1f)] float ambienceVolume = .8f;
        [SerializeField] float fadeInSeconds = 2.5f;

        AudioSource musicSource, ambienceSource;
        float elapsed;

        void Start()
        {
            var flow = Resources.Load<FlowConfig>("MenuServices");
            musicSource = Source(music, flow != null ? flow.musicGroup : null);
            ambienceSource = Source(ambience, flow != null ? flow.ambienceGroup : null);
        }

        AudioSource Source(AudioClip clip, UnityEngine.Audio.AudioMixerGroup group)
        {
            if (clip == null) return null;
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 64;
            source.volume = 0f;
            source.outputAudioMixerGroup = group;
            source.Play();
            return source;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float k = fadeInSeconds > 0f ? Mathf.SmoothStep(0f, 1f, elapsed / fadeInSeconds) : 1f;
            if (musicSource != null) musicSource.volume = musicVolume * k;
            if (ambienceSource != null) ambienceSource.volume = ambienceVolume * k;
        }
    }
}
