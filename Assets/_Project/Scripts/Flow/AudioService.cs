using ShadowTan.Core.Contracts;
using ShadowTan.Core.Services;
using UnityEngine;

namespace ShadowTan.Flow
{
    public sealed class AudioService : MonoBehaviour, IAudioService
    {
        private FlowConfig config;
        private AudioSource music, ui;
        private bool playing;

        public void Initialize(FlowConfig data)
        {
            config = data;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.outputAudioMixerGroup = config.musicGroup;
            music.clip = config.menuMusic != null ? config.menuMusic.clip : null;
            music.volume = 0;
            ui = gameObject.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.outputAudioMixerGroup = config.uiGroup;
            ui.ignoreListenerPause = true;
        }

        public void SetMenuMusic(bool value)
        {
            playing = value;
            if (value && music.clip != null && !music.isPlaying) music.Play();
        }

        private void Update()
        {
            if (config == null) return;
            float target = playing && config.menuMusic != null ? config.menuMusic.volume : 0;
            music.volume = config.musicFadeSeconds > 0 ? Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime / config.musicFadeSeconds) : target;
            if (!playing && music.volume <= 0 && music.isPlaying) music.Stop();
        }

        public void Hover() { if (config.hoverSound?.clip != null) ui.PlayOneShot(config.hoverSound.clip, config.hoverSound.volume); }
        public void Click() { if (config.clickSound?.clip != null) ui.PlayOneShot(config.clickSound.clip, config.clickSound.volume); }
        private void OnDestroy() => Services.Unregister<IAudioService>();
    }
}
