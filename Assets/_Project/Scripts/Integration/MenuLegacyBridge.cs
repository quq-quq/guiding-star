using System;
using System.Collections;
using ShadowTan.Core.Contracts;
using ShadowTan.Core.Events;
using ShadowTan.Core.Save;
using ShadowTan.Core.Services;
using ShadowTan.Flow;
using ShadowTan.World;
using TanShadow.Autumn;
using TanShadow.Cosmos;
using TanShadow.MotionMatchingLab;
using TanShadow.Seasons;
using TanShadow.Spring;
using TanShadow.Summer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowTan.Integration
{
    // Adapter for the current vertical slice. No component is added to gameplay scene assets.
    public sealed class MenuLegacyBridge : MonoBehaviour
    {
        private FlowConfig config;
        private string previousScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var config = Resources.Load<FlowConfig>("MenuServices");
            if (config == null) return;
            var go = new GameObject("[Menu Legacy Bridge]");
            DontDestroyOnLoad(go);
            go.AddComponent<MenuLegacyBridge>().config = config;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            SeasonProgress.Defeated += Defeated;
            EventBus.Subscribe<NewGameStarted>(NewGame);
            EventBus.Subscribe<RestoreCheckpointRequested>(Restore);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SeasonProgress.Defeated -= Defeated;
            EventBus.Unsubscribe<NewGameStarted>(NewGame);
            EventBus.Unsubscribe<RestoreCheckpointRequested>(Restore);
        }

        private void NewGame(NewGameStarted _) => SeasonProgress.Clear();

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            string from = previousScene;
            previousScene = scene.name;
            if (config != null && scene.name != config.menuScene) StartCoroutine(Entered(scene, from));
        }

        private IEnumerator Entered(Scene scene, string from)
        {
            yield return null;
            if (SceneManager.GetActiveScene() != scene || !Services.TryGet<IGameFlowService>(out var flow) || !flow.HasSave) yield break;
            if (flow.IsBusy && flow.CurrentSave.checkpoint.sceneId == scene.name && flow.CurrentSave.checkpoint.hasTransform) yield break;
            int beat = Array.IndexOf(config.storyScenes, from);
            _ = flow.SaveCheckpointAsync(Capture(scene.name), beat >= 0 && beat < config.storyBeatIds.Length ? config.storyBeatIds[beat] : null);
        }

        private async void Defeated(Season season)
        {
            if (!Services.TryGet<IGameFlowService>(out var flow)) return;
            int index = (int)season;
            if (index >= 0 && index < config.seasonIds.Length)
                await flow.SaveVictoryAsync(config.seasonIds[index], Capture(SceneManager.GetActiveScene().name));
        }

        private static Transform Actor()
        {
            var hero = FindAnyObjectByType<HeroBridge>();
            if (hero != null) return hero.Body;
            var guardian = FindAnyObjectByType<MotionLabGuardian>();
            if (guardian != null) return guardian.transform;
            var flyer = FindAnyObjectByType<SpaceFlyer>();
            return flyer != null ? flyer.transform : null;
        }

        private static CheckpointData Capture(string scene)
        {
            var actor = Actor();
            return new CheckpointData { sceneId = scene, hasTransform = actor != null,
                position = actor != null ? actor.position : Vector3.zero, rotation = actor != null ? actor.rotation : Quaternion.identity };
        }

        private void Restore(RestoreCheckpointRequested evt)
        {
            var checkpoint = evt.Save.checkpoint;
            string scene = SceneManager.GetActiveScene().name;
            int season = Array.IndexOf(config.seasonScenes, scene);
            if (season >= 0 && evt.Save.defeatedSeasons.Contains(config.seasonIds[season]))
            {
                FindAnyObjectByType<SpringDragonEncounter>()?.RestoreDefeatedState();
                FindAnyObjectByType<ZhuqueEncounter>()?.RestoreDefeatedState();
                FindAnyObjectByType<BaihuEncounter>()?.RestoreDefeatedState();
                foreach (var door in FindObjectsByType<SeasonEntranceDoor>()) door.UnlockAfterVictory();
            }
            if (!checkpoint.hasTransform || checkpoint.sceneId != scene) return;
            var actor = Actor();
            if (actor == null) return;
            var hero = FindAnyObjectByType<HeroBridge>();
            var flyer = FindAnyObjectByType<SpaceFlyer>();
            if (hero != null) hero.Teleport(checkpoint.position, checkpoint.rotation);
            else if (flyer != null) flyer.Place(checkpoint.position, checkpoint.rotation);
            else
            {
                var controller = actor.GetComponent<CharacterController>();
                bool wasEnabled = controller != null && controller.enabled;
                if (controller != null) controller.enabled = false;
                actor.SetPositionAndRotation(checkpoint.position, checkpoint.rotation);
                actor.GetComponent<MotionLabGuardian>()?.ResetPose();
                if (wasEnabled) controller.enabled = true;
            }
            var follow = FindAnyObjectByType<SpringFollowCamera>();
            if (follow != null) follow.Face(checkpoint.rotation.eulerAngles.y);
            var orbit = FindAnyObjectByType<GuardianLabCamera>();
            if (orbit != null) orbit.Configure(actor);
        }
    }
}
