using ShadowTan.Core.Save;

namespace ShadowTan.Core.Events
{
    public readonly struct NewGameStarted { }
    public readonly struct RestoreCheckpointRequested
    {
        public readonly SaveData Save;
        public RestoreCheckpointRequested(SaveData save) => Save = save;
    }
}
