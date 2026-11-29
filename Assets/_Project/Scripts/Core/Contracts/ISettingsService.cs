using System.Threading.Tasks;
using ShadowTan.Core.Save;

namespace ShadowTan.Core.Contracts
{
    public interface ISettingsService : IService
    {
        SettingsData Data { get; }
        void Apply(bool video = false);
        Task SaveAsync();
        void ResetDefaults();
    }
}
