using System;
using System.Collections.Generic;
using ShadowTan.Core.Contracts;
using ShadowTan.Core.Save;
using ShadowTan.Core.Services;
using ShadowTan.Flow;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowTan.UI
{
    public sealed class SettingsScreen : IDisposable
    {
        private readonly MainMenuScreen host;
        private readonly UIConfig config;
        private readonly FlowConfig runtime;
        private readonly VisualElement panel, card, tabs;
        private readonly ScrollView content;
        private readonly Label status;
        private readonly ISettingsService settings;
        private readonly IInputBindingService bindings;
        private readonly Button back, reset;
        private readonly string[] tabKeys = { "ui.settings.audio", "ui.settings.controls", "ui.settings.keyboard", "ui.settings.gamepad", "ui.settings.video" };
        private int tabIndex;
        private bool disposed, saving;
        private float videoDeadline;
        private SettingsData previousVideo;

        public SettingsScreen(MainMenuScreen host, VisualElement panel)
        {
            this.host = host;
            config = host.Config;
            this.panel = panel;
            runtime = Resources.Load<FlowConfig>("MenuServices");
            settings = Services.Get<ISettingsService>();
            bindings = Services.Get<IInputBindingService>();
            card = panel.Q("settings-card");
            tabs = panel.Q("settings-tabs");
            content = panel.Q<ScrollView>("settings-content");
            status = panel.Q<Label>("settings-status");
            panel.style.backgroundColor = config.modalBackground;
            card.style.width = config.settingsWidth;
            card.style.height = Length.Percent(config.settingsHeightPercent);
            card.style.paddingLeft = card.style.paddingRight = card.style.paddingTop = card.style.paddingBottom = config.settingsPadding;
            panel.Q("settings-title").style.fontSize = config.settingsHeadingSize;
            panel.Q("settings-title").style.marginBottom = config.logoBottomSpace;
            status.style.fontSize = config.captionFontSize;
            status.style.color = config.dimColor;
            back = panel.Q<Button>("ui.common.back");
            reset = panel.Q<Button>("ui.settings.reset");
            host.SetupButton(back, "ui.common.back", Close);
            host.SetupButton(reset, "ui.settings.reset", () => host.Ask("ui.confirm.reset", "ui.confirm.reset_body", ResetAll));
        }

        public void Open()
        {
            status.text = "";
            BuildTab(0);
            host.Router.Push(panel, tabs.Q<Button>());
        }

        private void BuildTab(int index)
        {
            if (disposed) return;
            tabIndex = index;
            panel.Q<Label>("settings-title").text = config.Text("ui.main.settings");
            back.text = config.Text("ui.common.back");
            reset.text = config.Text("ui.settings.reset");
            tabs.Clear();
            for (int i = 0; i < tabKeys.Length; i++)
            {
                int selected = i;
                var tab = new Button();
                host.SetupButton(tab, tabKeys[i], () => { BuildTab(selected); tabs.ElementAt(selected).Focus(); });
                tab.style.fontSize = config.tabFontSize;
                tab.style.height = config.tabHeight;
                if (i == tabIndex) tab.style.color = config.accentColor;
                tabs.Add(tab);
            }
            content.Clear();
            switch (index)
            {
                case 0: Audio(); break;
                case 1: Controls(); break;
                case 2: Bindings(false); break;
                case 3: Bindings(true); break;
                case 4: Video(); break;
            }
        }

        private void Audio()
        {
            Slider("ui.settings.master", settings.Data.volumeMaster, 0, 1, v => { settings.Data.volumeMaster = v; settings.Apply(); });
            Slider("ui.settings.music", settings.Data.volumeMusic, 0, 1, v => { settings.Data.volumeMusic = v; settings.Apply(); });
            Slider("ui.settings.ambience", settings.Data.volumeAmbience, 0, 1, v => { settings.Data.volumeAmbience = v; settings.Apply(); });
            Slider("ui.settings.effects", settings.Data.volumeSfx, 0, 1, v => { settings.Data.volumeSfx = v; settings.Apply(); });
            Slider("ui.settings.ui", settings.Data.volumeUi, 0, 1, v => { settings.Data.volumeUi = v; settings.Apply(); });
        }

        private void Controls()
        {
            Slider("ui.settings.mouse", settings.Data.lookSensitivityMouse, runtime.minSensitivity, runtime.maxSensitivity, v => settings.Data.lookSensitivityMouse = v);
            Slider("ui.settings.pad", settings.Data.lookSensitivityPad, runtime.minSensitivity, runtime.maxSensitivity, v => settings.Data.lookSensitivityPad = v);
            Toggle("ui.settings.invert", settings.Data.invertY, v => settings.Data.invertY = v);
            Dropdown("ui.settings.language", new List<string>(config.languageOptions), settings.Data.locale == "en" ? 1 : 0, index =>
            {
                settings.Data.locale = config.locale = index == 1 ? "en" : "ru";
                host.RefreshLabels();
                panel.schedule.Execute(() => BuildTab(tabIndex));
            });
        }

        private void Bindings(bool pad)
        {
            string currentMap = null;
            foreach (var binding in bindings.GetBindings(pad))
            {
                if (binding.mapName != currentMap)
                {
                    currentMap = binding.mapName;
                    Note("ui.map." + currentMap);
                }
                string key = config.Text("ui.input." + binding.actionName);
                if (!string.IsNullOrEmpty(binding.partName)) key += " · " + config.Text("ui.input." + binding.partName);
                var row = Row(key, false);
                var button = new Button();
                host.SetupButton(button, "ui.bind.unbound", () => BeginRebind(binding));
                if (!string.IsNullOrEmpty(binding.display)) button.text = binding.display;
                button.style.height = config.fieldHeight;
                row.Add(button);
            }
            var resetBindings = new Button();
            host.SetupButton(resetBindings, "ui.bind.reset", () => host.Ask("ui.bind.reset", "ui.bind.reset_body", () => ResetBindings(pad)));
            content.Add(resetBindings);
        }

        private void BeginRebind(InputBindingInfo binding)
        {
            host.Ask("ui.bind.wait", "ui.bind.wait_body", null, bindings.Cancel, true);
            bindings.Rebind(binding, async result =>
            {
                if (disposed) return;
                host.CloseModal();
                BuildTab(tabIndex);
                status.text = config.Text(result);
                if (result != "ui.bind.saved") return;
                try { await settings.SaveAsync(); }
                catch (Exception error) { Report(error); }
            });
        }

        private async void ResetBindings(bool pad)
        {
            bindings.Reset(pad);
            BuildTab(tabIndex);
            try { await settings.SaveAsync(); }
            catch (Exception error) { Report(error); }
        }

        private void Video()
        {
            var draft = JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(settings.Data));
            var resolutions = new List<string>();
            foreach (var resolution in Screen.resolutions)
            {
                string name = resolution.width + "x" + resolution.height;
                if (!resolutions.Contains(name)) resolutions.Add(name);
            }
            string current = string.IsNullOrEmpty(draft.resolution) ? Screen.currentResolution.width + "x" + Screen.currentResolution.height : draft.resolution;
            if (!resolutions.Contains(current)) resolutions.Add(current);
            Dropdown("ui.settings.resolution", resolutions, resolutions.IndexOf(current), i => draft.resolution = resolutions[i]);
            Toggle("ui.settings.fullscreen", draft.fullscreenMode != (int)FullScreenMode.Windowed, v => draft.fullscreenMode = (int)(v ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed));
            Dropdown("ui.settings.quality", new List<string>(QualitySettings.names), draft.quality, v => draft.quality = v);
            Toggle("ui.settings.vsync", draft.vsync != 0, v => draft.vsync = v ? 1 : 0);
            var frameRates = new List<string>();
            foreach (int value in runtime.frameRateOptions) frameRates.Add(value < 0 ? config.Text("ui.settings.unlimited") : value.ToString());
            Dropdown("ui.settings.fps", frameRates, Array.IndexOf(runtime.frameRateOptions, draft.frameRate), i => draft.frameRate = runtime.frameRateOptions[i]);
            var aa = new List<string>(config.antialiasingOptions);
            aa[0] = config.Text("ui.settings.aa_off");
            Dropdown("ui.settings.aa", aa, draft.antialiasing, i => draft.antialiasing = i);
            Slider("ui.settings.brightness", draft.brightness, 0, 1, v => draft.brightness = v);
            Note("ui.settings.dlss");
            if (Application.isEditor) Note("ui.settings.editor");
            var apply = new Button();
            host.SetupButton(apply, "ui.settings.apply", () => ApplyVideo(draft));
            content.Add(apply);
        }

        private void ApplyVideo(SettingsData draft)
        {
            previousVideo = JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(settings.Data));
            CopyVideo(draft, settings.Data);
            settings.Apply(true);
            videoDeadline = Time.unscaledTime + config.videoConfirmSeconds;
            host.Ask("ui.settings.keep", "ui.settings.rollback", KeepVideo, RevertVideo);
            Tick();
        }

        public void Tick()
        {
            if (previousVideo == null || disposed) return;
            float remaining = videoDeadline - Time.unscaledTime;
            host.SetModalBody(string.Format(config.Text("ui.settings.rollback"), Mathf.CeilToInt(Mathf.Max(0, remaining))));
            if (remaining <= 0) { host.CloseModal(); RevertVideo(); }
        }

        private async void KeepVideo()
        {
            previousVideo = null;
            try { await settings.SaveAsync(); }
            catch (Exception error) { Report(error); }
        }

        private void RevertVideo()
        {
            if (previousVideo == null) return;
            CopyVideo(previousVideo, settings.Data);
            previousVideo = null;
            settings.Apply(true);
            BuildTab(tabIndex);
        }

        private static void CopyVideo(SettingsData from, SettingsData to)
        {
            to.resolution = from.resolution;
            to.fullscreenMode = from.fullscreenMode;
            to.quality = from.quality;
            to.vsync = from.vsync;
            to.frameRate = from.frameRate;
            to.antialiasing = from.antialiasing;
            to.brightness = from.brightness;
        }

        private async void ResetAll()
        {
            settings.ResetDefaults();
            config.locale = settings.Data.locale;
            host.RefreshLabels();
            BuildTab(tabIndex);
            try { await settings.SaveAsync(); }
            catch (Exception error) { Report(error); }
        }

        public async void Close()
        {
            if (saving || disposed) return;
            if (bindings.IsRebinding) { bindings.Cancel(); return; }
            RevertVideo();
            saving = true;
            status.text = config.Text("ui.common.saving");
            try
            {
                settings.Apply();
                await settings.SaveAsync();
                if (!disposed) host.Router.Pop();
            }
            catch (Exception error) { Report(error); }
            finally { saving = false; }
        }

        private VisualElement Row(string text, bool localized = true)
        {
            var row = new VisualElement();
            row.AddToClassList("settings-row");
            row.style.minHeight = config.fieldHeight;
            row.style.marginBottom = config.buttonGap;
            var label = new Label(localized ? config.Text(text) : text);
            label.style.width = config.fieldLabelWidth;
            label.style.fontSize = config.tabFontSize;
            label.style.color = config.textColor;
            row.Add(label);
            content.Add(row);
            return row;
        }

        private void Slider(string key, float value, float min, float max, Action<float> changed)
        {
            var slider = new Slider(min, max) { value = value, showInputField = true };
            slider.RegisterValueChangedCallback(evt => changed(evt.newValue));
            Row(key).Add(slider);
            StyleControl(slider);
        }

        private void Toggle(string key, bool value, Action<bool> changed)
        {
            var toggle = new Toggle { value = value };
            toggle.RegisterValueChangedCallback(evt => changed(evt.newValue));
            Row(key).Add(toggle);
            StyleControl(toggle);
        }

        private void Dropdown(string key, List<string> choices, int selected, Action<int> changed)
        {
            var dropdown = new DropdownField(choices, Mathf.Clamp(selected, 0, choices.Count - 1));
            dropdown.RegisterValueChangedCallback(_ => changed(dropdown.index));
            Row(key).Add(dropdown);
            StyleControl(dropdown);
        }

        private void StyleControl(VisualElement control)
        {
            control.style.fontSize = config.tabFontSize;
            control.style.color = config.textColor;
            control.RegisterCallback<FocusInEvent>(_ => Services.Get<IAudioService>().Hover());
            foreach (var element in control.Query<VisualElement>(className: "unity-base-field__input").ToList()) element.style.backgroundColor = config.fieldBackground;
        }

        private void Note(string key)
        {
            var label = new Label(config.Text(key));
            label.style.fontSize = config.captionFontSize;
            label.style.color = config.dimColor;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginTop = label.style.marginBottom = config.buttonGap;
            content.Add(label);
        }

        private void Report(Exception error)
        {
            Debug.LogWarning("[Settings] " + error.Message);
            if (!disposed) host.Notice("ui.common.error", "ui.common.error_body");
        }

        public void Dispose() { RevertVideo(); disposed = true; bindings.Cancel(); }
    }
}
