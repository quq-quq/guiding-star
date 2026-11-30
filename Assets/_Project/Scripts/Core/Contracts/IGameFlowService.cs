using System.Threading.Tasks;
using ShadowTan.Core.Save;

namespace ShadowTan.Core.Contracts
{
    public interface IGameFlowService : IService
    {
        SaveData CurrentSave { get; }
        bool HasSave { get; }
        bool IsBusy { get; }
        string LastError { get; }
        bool SaveRecovered { get; }
        Task<bool> NewGameAsync();
        bool Continue();
        void ReturnToMenu();
        Task SaveCheckpointAsync(CheckpointData checkpoint, string completedBeat = null);
        Task SaveVictoryAsync(string seasonId, CheckpointData checkpoint);
    }

}
