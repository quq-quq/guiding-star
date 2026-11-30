using System.Collections.Generic;
using ShadowTan.Core.Events;
using ShadowTan.Core.Services;
using ShadowTan.Narrative;
using ShadowTan.UI;
using TanShadow.Winter;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TanShadow.Seasons
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class SeasonHintOverlay : MonoBehaviour
    {
        [Tooltip("Картинка подсказки для этой локации. Её можно заменить на экземпляре префаба.")]
        [SerializeField] Sprite hintImage;
        [SerializeField] TanShadow.Summer.ZhuqueEncounter birdDetectionSource;

        [Header("Оформление")]
        [SerializeField] PauseConfig pauseStyle;
        [SerializeField] CanvasGroup hintPanel;
        [SerializeField] Image dim;
        [SerializeField] Image hintArtwork;
        [SerializeField] RectTransform prompt;
        [SerializeField] Image keyIcon;
        [SerializeField] GameObject hundunGlow;
        [SerializeField] Sprite activeKey;
        [SerializeField] Sprite inactiveKey;

        const int DeathsToUnlock = 2;

        readonly List<YinYangCover> covers = new();
        readonly List<WinterWalkthrough> winterWalkthroughs = new();
        int deaths;
        int birdDetections;
        bool isOpen;
        bool ownsPause;
        float previousTimeScale;
        bool previousAudioPause;
        bool pausedAudio;

        void Awake()
        {
            hintArtwork.sprite = hintImage;
            dim.color = new Color(0f, 0f, 0f, pauseStyle != null ? pauseStyle.dimAlpha : 0.8f);
        }

        void OnEnable()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                covers.AddRange(root.GetComponentsInChildren<YinYangCover>(true));
                winterWalkthroughs.AddRange(root.GetComponentsInChildren<WinterWalkthrough>(true));
            }

            if (birdDetectionSource != null)
                birdDetectionSource.Alerted += OnBirdAlerted;

            foreach (var cover in covers)
                cover.CoverShown += OnCoverShown;
            foreach (var walkthrough in winterWalkthroughs)
                walkthrough.HeroRespawnedFromFall += RegisterDeath;

            if (covers.Count == 0)
                EventBus.Subscribe<PlayerKilled>(OnPlayerKilled);
        }

        void OnDisable()
        {
            if (birdDetectionSource != null)
                birdDetectionSource.Alerted -= OnBirdAlerted;
            foreach (var cover in covers)
            {
                if (cover != null)
                    cover.CoverShown -= OnCoverShown;
            }
            foreach (var walkthrough in winterWalkthroughs)
            {
                if (walkthrough != null)
                    walkthrough.HeroRespawnedFromFall -= RegisterDeath;
            }

            EventBus.Unsubscribe<PlayerKilled>(OnPlayerKilled);
            covers.Clear();
            winterWalkthroughs.Clear();
            SetOpen(false);
            RestoreTimeAndAudio();
            hintPanel.alpha = 0f;
            prompt.gameObject.SetActive(false);
        }

        void OnValidate()
        {
            if (hintArtwork != null)
                hintArtwork.sprite = hintImage;
        }

        void OnCoverShown(YinYangCover.Kind kind)
        {
            if (kind == YinYangCover.Kind.Yin)
                RegisterDeath();
        }

        void OnPlayerKilled(PlayerKilled _) => RegisterDeath();
        void OnBirdAlerted(Vector3 _)
        {
            if (SceneManager.GetActiveScene() == gameObject.scene && birdDetections < DeathsToUnlock)
                birdDetections++;
        }

        void RegisterDeath()
        {
            if (SceneManager.GetActiveScene() == gameObject.scene && deaths < DeathsToUnlock)
                deaths++;
        }

        void Update()
        {
            if ((deaths < DeathsToUnlock && birdDetections < DeathsToUnlock) || hintArtwork.sprite == null)
                return;

            bool blocked = SceneManager.GetActiveScene() != gameObject.scene ||
                           LoadingCover.IsCovering || PauseMenu.IsPaused || IsDeathOrVictoryCovering();
            if (blocked)
            {
                SetOpen(false);
                hintPanel.alpha = 0f;
            }
            else if (Keyboard.current?.eKey.wasPressedThisFrame == true && (isOpen || Time.timeScale > 0f))
            {
                SetOpen(!isOpen);
            }

            prompt.gameObject.SetActive(!blocked);
            float fadeSeconds = pauseStyle != null ? pauseStyle.panelFadeSeconds : 0.3f;
            float targetAlpha = isOpen ? 1f : 0f;
            hintPanel.alpha = fadeSeconds > 0f
                ? Mathf.MoveTowards(hintPanel.alpha, targetAlpha, Time.unscaledDeltaTime / fadeSeconds)
                : targetAlpha;
        }

        void LateUpdate()
        {
            // Release the pause after gameplay has processed this frame's E press.
            if (!isOpen)
                RestoreTimeAndAudio();
        }

        bool IsDeathOrVictoryCovering()
        {
            foreach (var cover in covers)
            {
                if (cover != null && cover.IsCovering)
                    return true;
            }
            return false;
        }

        void SetOpen(bool open)
        {
            if (isOpen == open)
                return;

            isOpen = open;
            keyIcon.sprite = open ? inactiveKey : activeKey;
            if (hundunGlow != null)
                hundunGlow.SetActive(!open);
            if (!open)
                return;

            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            pausedAudio = pauseStyle != null && pauseStyle.pauseAudio;
            ownsPause = true;
            Time.timeScale = 0f;
            if (pausedAudio)
                AudioListener.pause = true;
        }

        void RestoreTimeAndAudio()
        {
            if (!ownsPause)
                return;

            ownsPause = false;
            if (Mathf.Approximately(Time.timeScale, 0f))
                Time.timeScale = previousTimeScale;
            if (pausedAudio)
                AudioListener.pause = previousAudioPause;
        }
    }
}
