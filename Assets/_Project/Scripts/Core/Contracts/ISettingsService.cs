using System.Threading.Tasks;
using ShadowTan.Core.Save;

namespace ShadowTan.Core.Contracts
{
    public interface ISettingsService : IService
    {
        SettingsData Data { get; }
        // DLSS: видеокарта NVIDIA RTX найдена и апскейлер включён в HDRP-ассете текущего качества.
        bool UpscalerAvailable { get; }
        void Apply(bool video = false);
        Task SaveAsync();
        void ResetDefaults();
    }
}
