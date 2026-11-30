using System;
using System.Collections.Generic;
using ShadowTan.Core.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowTan.Flow
{
    public sealed class InputBindingService : IInputBindingService
    {
        private readonly SettingsService settings;
        private readonly FlowConfig config;
        private InputActionRebindingExtensions.RebindingOperation operation;
        public bool IsRebinding => operation != null;

        public InputBindingService(SettingsService settings, FlowConfig config) { this.settings = settings; this.config = config; }

        public IReadOnlyList<InputBindingInfo> GetBindings(bool gamepad)
        {
            var result = new List<InputBindingInfo>();
            for (int a = 0; a < settings.Inputs.Count; a++)
                foreach (var map in settings.Inputs[a].actionMaps)
                {
                    if (map.name == "UI") continue; // Keep a non-rebindable escape route in every screen.
                    foreach (var action in map.actions)
                        for (int b = 0; b < action.bindings.Count; b++)
                        {
                            var binding = action.bindings[b];
                            if (binding.isComposite || string.IsNullOrEmpty(binding.path)) continue;
                            bool pad = binding.path.Contains("<Gamepad>");
                            if (pad != gamepad || binding.path.Contains("/delta")) continue;
                            result.Add(new InputBindingInfo { assetIndex = a, actionId = action.id.ToString(), bindingIndex = b,
                                mapName = map.name, actionName = action.name, partName = binding.isPartOfComposite ? binding.name : "",
                                display = Display(action, b, pad), gamepad = pad });
                        }
                }
            return result;
        }

        // Клавиатура — по физической клавише (W, а не «Ц» в русской раскладке).
        private static string Display(InputAction action, int index, bool gamepad)
        {
            if (gamepad) return action.GetBindingDisplayString(index);
            return InputControlPath.ToHumanReadableString(action.bindings[index].effectivePath,
                InputControlPath.HumanReadableStringOptions.OmitDevice | InputControlPath.HumanReadableStringOptions.UseShortNames);
        }

        public void Rebind(InputBindingInfo binding, Action<string> completed)
        {
            Cancel();
            var action = settings.Inputs[binding.assetIndex].FindAction(binding.actionId, true);
            bool wasEnabled = action.enabled;
            string previous = action.bindings[binding.bindingIndex].overridePath;
            action.Disable();
            Action<string> finish = result =>
            {
                var old = operation;
                operation = null;
                old?.Dispose();
                if (wasEnabled) action.Enable();
                completed?.Invoke(result);
            };
            try
            {
                operation = action.PerformInteractiveRebinding(binding.bindingIndex)
                    .WithCancelingThrough("<Keyboard>/escape")
                    .WithTimeout(config.rebindTimeout)
                    .OnMatchWaitForAnother(config.rebindMatchWait)
                    .WithControlsExcluding("<Mouse>/position")
                    .WithControlsExcluding("<Mouse>/delta")
                    .OnCancel(_ => finish("ui.bind.cancelled"))
                    .OnComplete(_ =>
                    {
                        string path = action.bindings[binding.bindingIndex].effectivePath;
                        bool duplicate = false;
                        foreach (var other in action.actionMap.actions)
                            if (other != action)
                                foreach (var otherBinding in other.bindings)
                                    if (!otherBinding.isComposite && string.Equals(otherBinding.effectivePath, path, StringComparison.OrdinalIgnoreCase)) duplicate = true;
                        if (duplicate)
                        {
                            if (previous == null) action.RemoveBindingOverride(binding.bindingIndex);
                            else action.ApplyBindingOverride(binding.bindingIndex, previous);
                        }
                        finish(duplicate ? "ui.bind.conflict" : "ui.bind.saved");
                    });
                if (action.bindings[binding.bindingIndex].isPartOfComposite) operation.WithExpectedControlType("Button");
                if (binding.gamepad) operation.WithControlsHavingToMatchPath("<Gamepad>/*");
                else { operation.WithControlsHavingToMatchPath("<Keyboard>/*"); operation.WithControlsHavingToMatchPath("<Mouse>/*"); }
                operation.Start();
            }
            catch (Exception error) { Debug.LogWarning("[Rebind] " + error.Message); finish("ui.bind.failed"); }
        }

        public void Cancel() => operation?.Cancel();

        public void Reset(bool gamepad)
        {
            Cancel();
            foreach (var binding in GetBindings(gamepad))
                settings.Inputs[binding.assetIndex].FindAction(binding.actionId, true).RemoveBindingOverride(binding.bindingIndex);
        }
    }
}
