using System;
using System.Collections.Generic;

namespace ShadowTan.Core.Contracts
{
    public interface IInputBindingService : IService
    {
        bool IsRebinding { get; }
        IReadOnlyList<InputBindingInfo> GetBindings(bool gamepad);
        void Rebind(InputBindingInfo binding, Action<string> completed);
        void Cancel();
        void Reset(bool gamepad);
    }
}
