using ShadowTan.Core.Contracts;
using ShadowTan.Core.Services;
using UnityEngine;

namespace ShadowTan.Flow
{
    public sealed class BootInstaller : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var config = Resources.Load<FlowConfig>("MenuServices");
            if (config == null) return;
            var root = new GameObject("[Menu Services]");
            DontDestroyOnLoad(root);
            var settings = root.AddComponent<SettingsService>();
            settings.Initialize(config);
            Services.Register<ISettingsService>(settings);
            Services.Register<IGameplayInputService>(settings);
            Services.Register<IInputBindingService>(new InputBindingService(settings, config));
            var audio = root.AddComponent<AudioService>();
            audio.Initialize(config);
            Services.Register<IAudioService>(audio);
            var flow = root.AddComponent<GameFlow>();
            flow.Initialize(config);
            Services.Register<IGameFlowService>(flow);
        }
    }
}
