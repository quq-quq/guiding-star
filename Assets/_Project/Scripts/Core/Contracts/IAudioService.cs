namespace ShadowTan.Core.Contracts
{
    public interface IAudioService : IService
    {
        void SetMenuMusic(bool playing);
        void Hover();
        void Click();
    }
}
