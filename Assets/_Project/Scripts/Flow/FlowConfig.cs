using ShadowTan.Core.Data;
using ShadowTan.Core.Audio;
using ShadowTan.Core.Save;
using ShadowTan.Narrative;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace ShadowTan.Flow
{
    [CreateAssetMenu(menuName = "ShadowTan/Game/Menu Services", fileName = "MenuServices")]
    public sealed class FlowConfig : ScriptableObject
    {
        public string menuScene = "01_MainMenu";
        public string firstScene = "Slideshow_Qinglong";
        public LoadingCoverConfig loadingCover;
        public InputActionAsset heroineInput;
        public InputActionAsset[] legacyInputs;
        public SettingsData defaults = new SettingsData();
        public AudioMixer mixer;
        public AudioMixerGroup musicGroup, effectsGroup, uiGroup, ambienceGroup;
        [Tbd] public float menuFadeSeconds = 0.7f;
        [Tbd] public float minSensitivity = 0.1f;
        [Tbd] public float maxSensitivity = 3f;
        [Tbd, Tooltip("Нижняя граница масштаба рендера; не ниже minPercentage в HDRP-ассетах")] public float minRenderScale = 0.5f;
        [Tbd] public float rebindTimeout = 12f;
        [Tbd] public float rebindMatchWait = 0.1f;
        [Tbd] public float audioScanSeconds = 1f;
        [Tbd] public float muteDecibels = -80f;
        [Tbd] public float audioLogFactor = 20f;
        [Tbd] public float brightnessStops = 4f;
        [Tbd] public float settingsVolumePriority = 100f;
        [Tbd] public float analogWalkThreshold = 0.55f;
        [Tbd] public float activeStickThreshold = 0.02f;
        public string[] seasonIds = { "spring", "summer", "autumn", "winter" };
        public string[] seasonScenes = { "Spring_Qinglong", "Summer_Zhuque_01_Dry", "Autumn_Gameplay", "Winter_new 1" };
        public string[] storyScenes = { "Slideshow_Qinglong", "Slideshow_Zhuque", "Slideshow_Baihu", "Slideshow_Xuanwu", "Slideshow_Finale" };
        public string[] storyBeatIds = { "intro", "after_spring", "after_summer", "after_autumn", "after_winter" };
        public int[] frameRateOptions = { -1, 30, 60, 120, 144 };
        public AudioCue menuMusic, hoverSound, clickSound;
        [Tbd] public float musicVolume = 0.3f;
        [Tbd] public float hoverVolume = 0.18f;
        [Tbd] public float clickVolume = 0.22f;
        [Tbd] public float musicFadeSeconds = 1.5f;

        [Header("Редакторский синтез собственных звуков меню")]
        [Tbd] public int audioSampleRate = 22050;
        [Tbd] public float ambientSeconds = 64f;
        [Tbd] public float[] ambientFrequencies = { 73.416f, 110f, 146.832f, 196f, 220f };
        [Tbd] public float ambientAmplitude = 0.11f;
        [Tbd] public float bellSeconds = 8f;
        [Tbd] public float bellDecay = 1.6f;
        [Tbd] public float bellAmplitude = 0.08f;
        [Tbd] public float hoverFrequency = 880f;
        [Tbd] public float clickFrequency = 660f;
        [Tbd] public float uiSoundSeconds = 0.09f;
        [Tbd] public float uiSoundDecay = 55f;
    }
}
