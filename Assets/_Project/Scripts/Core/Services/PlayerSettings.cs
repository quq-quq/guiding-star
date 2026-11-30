using ShadowTan.Core.Contracts;
using UnityEngine;

namespace ShadowTan.Core.Services
{
    public static class PlayerSettings
    {
        public static float MouseSensitivity => Services.TryGet<ISettingsService>(out var settings) ? settings.Data.lookSensitivityMouse : 1f;
        public static float PadSensitivity => Services.TryGet<ISettingsService>(out var settings) ? settings.Data.lookSensitivityPad : 1f;
        public static float VerticalSign => Services.TryGet<ISettingsService>(out var settings) && settings.Data.invertY ? -1f : 1f;
        public static Vector2 Look(string action, Vector2 fallback) => Services.TryGet<IGameplayInputService>(out var input) ? input.ReadVector(action) : fallback;
    }
}
