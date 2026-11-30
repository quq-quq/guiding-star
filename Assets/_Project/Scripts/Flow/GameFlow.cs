using System;
using System.Collections;
using System.Threading.Tasks;
using ShadowTan.Core.Contracts;
using ShadowTan.Core.Events;
using ShadowTan.Core.Save;
using ShadowTan.Core.Services;
using ShadowTan.Narrative;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowTan.Flow
{
    public sealed class GameFlow : MonoBehaviour, IGameFlowService
    {
        private FlowConfig config;
        private JsonSaveService storage;
        private Task pendingWrite = Task.CompletedTask;
        private bool sessionActive;
        public SaveData CurrentSave { get; private set; }
        public bool HasSave => CurrentSave != null;
        public bool IsBusy { get; private set; }
        public string LastError { get; private set; }
        public bool SaveRecovered { get; private set; }

        public void Initialize(FlowConfig data)
        {
            config = data;
            storage = new JsonSaveService(Application.persistentDataPath);
            CurrentSave = storage.LoadSave();
            SaveRecovered = !string.IsNullOrEmpty(storage.LastWarning);
            if (SaveRecovered) Debug.LogWarning("[Save] " + storage.LastWarning);
        }

        private void Update()
        {
            if (sessionActive && CurrentSave != null && !IsBusy && SceneManager.GetActiveScene().name != config.menuScene)
                CurrentSave.playTimeSeconds += Time.deltaTime;
        }

        public async Task<bool> NewGameAsync()
        {
            if (IsBusy || LoadingCover.IsCovering) return false;
            string first = config.firstScene;
            var slice = VerticalSliceFlowConfig.Load();
            if (slice != null && slice.startInSpring) first = slice.springScene;
            if (!CanLoad(first)) return false;
            IsBusy = true;
            var fresh = new SaveData { createdAt = DateTime.UtcNow.ToString("O"), updatedAt = DateTime.UtcNow.ToString("O"),
                currentSeasonId = config.seasonIds[0], checkpoint = new CheckpointData { sceneId = first } };
            try
            {
                try { await pendingWrite; } catch { /* A failed older write must not prevent a retry. */ }
                pendingWrite = storage.WriteSaveAsync(fresh);
                await pendingWrite;
                CurrentSave = fresh;
                SaveRecovered = false;
                sessionActive = true;
                EventBus.Publish(new NewGameStarted());
                StartCoroutine(Travel(first, null));
                return true;
            }
            catch (Exception error) { Fail(error); IsBusy = false; return false; }
        }

        public bool Continue()
        {
            if (IsBusy || LoadingCover.IsCovering || CurrentSave == null) return false;
            string scene = CurrentSave.checkpoint.sceneId;
            if (string.IsNullOrEmpty(scene)) scene = MigratedScene();
            if (!CanLoad(scene)) return false;
            IsBusy = true;
            sessionActive = true;
            StartCoroutine(Travel(scene, Restore()));
            return true;
        }

        private string MigratedScene()
        {
            int index = Array.IndexOf(config.seasonIds, CurrentSave.currentSeasonId);
            return index >= 0 ? config.seasonScenes[index] : config.firstScene;
        }

        private IEnumerator Restore()
        {
            yield return null; // All scene Start methods, including encounter reset, must have run.
            EventBus.Publish(new RestoreCheckpointRequested(CurrentSave));
            Physics.SyncTransforms();
        }

        private IEnumerator Travel(string scene, IEnumerator beforeReveal)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            LoadingCover.LoadScene(scene, LoadingCover.Kind.Yin, config.loadingCover, true, -1f, beforeReveal, config.menuFadeSeconds);
            while (LoadingCover.IsCovering) yield return null;
            IsBusy = false;
        }

        public void ReturnToMenu()
        {
            if (IsBusy || LoadingCover.IsCovering || !CanLoad(config.menuScene)) return;
            IsBusy = true;
            _ = SavePlayTimeAsync();
            StartCoroutine(Travel(config.menuScene, null));
        }

        // Точка сохранения не меняется: дописывается только время в игре.
        private async Task SavePlayTimeAsync()
        {
            if (!sessionActive || CurrentSave == null) return;
            CurrentSave.updatedAt = DateTime.UtcNow.ToString("O");
            try { pendingWrite = storage.WriteSaveAsync(CurrentSave); await pendingWrite; }
            catch (Exception error) { Fail(error); }
        }

        public async Task SaveCheckpointAsync(CheckpointData checkpoint, string completedBeat = null)
        {
            if (!sessionActive || CurrentSave == null) return;
            CurrentSave.checkpoint = checkpoint;
            int index = Array.IndexOf(config.seasonScenes, checkpoint.sceneId);
            if (index >= 0) CurrentSave.currentSeasonId = config.seasonIds[index];
            if (!string.IsNullOrEmpty(completedBeat) && !CurrentSave.completedBeats.Contains(completedBeat)) CurrentSave.completedBeats.Add(completedBeat);
            CurrentSave.updatedAt = DateTime.UtcNow.ToString("O");
            try { pendingWrite = storage.WriteSaveAsync(CurrentSave); await pendingWrite; LastError = null; }
            catch (Exception error) { Fail(error); }
        }

        public async Task SaveVictoryAsync(string seasonId, CheckpointData checkpoint)
        {
            if (!sessionActive || CurrentSave == null) return;
            if (!CurrentSave.defeatedSeasons.Contains(seasonId)) CurrentSave.defeatedSeasons.Add(seasonId);
            await SaveCheckpointAsync(checkpoint);
        }

        private bool CanLoad(string scene)
        {
            if (!string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene)) { LastError = null; return true; }
            LastError = "Scene unavailable: " + scene;
            Debug.LogWarning("[GameFlow] " + LastError);
            return false;
        }

        private void Fail(Exception error) { LastError = error.Message; Debug.LogWarning("[Save] " + error.Message); }
        private void OnApplicationQuit()
        {
            try
            {
                pendingWrite.GetAwaiter().GetResult();
                if (sessionActive && CurrentSave != null && SceneManager.GetActiveScene().name != config.menuScene)
                {
                    // Напрямую в хранилище: await с контекстом Unity здесь заблокировал бы главный поток.
                    CurrentSave.updatedAt = DateTime.UtcNow.ToString("O");
                    storage.WriteSaveAsync(CurrentSave).GetAwaiter().GetResult();
                }
            }
            catch (Exception error) { Debug.LogWarning("[Save] " + error.Message); }
        }
        private void OnDestroy() => Services.Unregister<IGameFlowService>();
    }
}
