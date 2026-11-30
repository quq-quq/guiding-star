using UnityEngine;

namespace ShadowTan.Core.Contracts
{
    public interface IGameplayInputService : IService
    {
        Vector2 ReadVector(string action);
        bool Pressed(string action);
        bool Held(string action);
        bool UsingGamepad { get; }
        bool Walking { get; }
    }
}
