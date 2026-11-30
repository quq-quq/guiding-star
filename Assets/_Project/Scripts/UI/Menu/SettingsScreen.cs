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
        private readonly Button back, reset, save;
        private readonly string[] tabKeys = { "ui.settings.audio", "ui.settings.controls", "ui.settings.keyboard", "ui.settings.gamepad", "ui.settings.display", "ui.settings.graphics" };
        private static readonly string[] upscalerKeys = { "ui.upscaler.off", "ui.upscaler.dlaa", "ui.upscaler.quality", "ui.upscaler.balanced", "ui.upscaler.performance", "ui.upscaler.ultra" };
        private static readonly FullScreenMode[] windowModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        private static readonly string[] windowKeys = { "ui.window.exclusive", "ui.window.borderless", "ui.window.windowed" };
        private int tabIndex;
        private bool disposed, saving;
        private float videoDeadline;
        private SettingsData previousVideo, videoDraft;
        private VisualElement renderScaleRow, antialiasingRow;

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
            content.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            status = panel.Q<Label>("settings-status");
            panel.style.backgroundColor = config.overlayBackground;
            card.style.width = config.settingsWidth;
            card.style.height = Length.Percent(config.settingsHeightPercent);
            card.style.paddingLeft = card.style.paddingRight = card.style.paddingTop = card.style.paddingBottom = config.settingsPadding;
            card.style.backgroundColor = config.cardBackground;
            card.style.borderTopWidth = card.style.borderBottomWidth = card.style.borderLeftWidth = card.style.borderRightWidth = 1;
            card.style.borderTopColor = card.style.borderBottomColor = card.style.borderLeftColor = card.style.borderRightColor = config.cardBorder;
            panel.Q("settings-title").style.fontSize = config.settingsHeadingSize;
            panel.Q("settings-title").style.marginBottom = config.settingsTitleSpace;
            panel.Q("settings-title").style.letterSpacing = config.letterSpacing;
            status.style.fontSize = config.captionFontSize;
            status.style.color = config.dimColor;
            back = panel.Q<Button>("ui.common.back");
            reset = panel.Q<Button>("ui.settings.reset");
            save = panel.Q<Button>("ui.settings.save");
            host.SetupButton(save, "ui.settings.save", SaveFromButton);
            host.Outline(save);
            host.SetupButton(back, "ui.common.back", Close);
            host.SetupButton(reset, "ui.settings.reset", () => host.Ask("ui.confirm.reset", "ui.confirm.reset_body", ResetAll));
            host.Outline(back);
            host.Outline(reset);
            back.style.marginLeft = reset.style.marginRight = config.buttonGap;
            host.Frame(card);
        }

        public void Open()
        {
            status.text = "";
            videoDraft = null;
            BuildTab(0);
            card.AddToClassList("settings-card--enter");
            host.Router.Push(panel, tabs.Q<Button>());
            card.schedule.Execute(() => card.RemoveFromClassList("settings-card--enter")).StartingIn(16);
        }

        private void BuildTab(int index)
        {
            if (disposed) return;
            tabIndex = index;
            panel.Q<Label>("settings-title").text = config.Text("ui.main.settings").ToUpperInvariant();
            back.text = config.Text("ui.common.back").ToUpperInvariant();
            reset.text = config.Text("ui.settings.reset").ToUpperInvariant();
            save.text = config.Text("ui.settings.save").ToUpperInvariant();
            tabs.Clear();
            for (int i = 0; i < tabKeys.Length; i++)
            {
                int selected = i;
                var tab = new Button();
                host.SetupButton(tab, tabKeys[i], () => { BuildTab(selected); tabs.ElementAt(selected).Focus(); });
                tab.text = tab.text.ToUpperInvariant();
                tab.style.letterSpacing = config.letterSpacing * 0.7f;
                tab.AddToClassList("settings-tab");
                tab.style.fontSize = config.tabFontSize;
                tab.style.height = config.tabHeight;
                tab.style.marginBottom = 0;
                tab.style.borderLeftWidth = 0;
                tab.style.borderBottomWidth = 2;
                tab.style.borderBottomColor = i == tabIndex ? config.accentColor : Color.clear;
                if (i == tabIndex) { tab.AddToClassList("settings-tab--active"); host.MarkSelected(tab); }
                tabs.Add(tab);
            }
            content.Clear();
            renderScaleRow = antialiasingRow = null;
            switch (index)
            {
                case 0: Audio(); break;
                case 1: Controls(); break;
                case 2: Bindings(false); break;
                case 3: Bindings(true); break;
                case 4: Display(); break;
                case 5: Graphics(); break;
            }
            content.scrollOffset = Vector2.zero;
        }

        private void Audio()
        {
            Percent("ui.settings.master", settings.Data.volumeMaster, v => { settings.Data.volumeMaster = v; settings.Apply(); });
            Percent("ui.settings.music", settings.Data.volumeMusic, v => { settings.Data.volumeMusic = v; settings.Apply(); });
            Percent("ui.settings.ambience", settings.Data.volumeAmbience, v => { settings.Data.volumeAmbience = v; settings.Apply(); });
            Percent("ui.settings.effects", settings.Data.volumeSfx, v => { settings.Data.volumeSfx = v; settings.Apply(); });
            Percent("ui.settings.ui", settings.Data.volumeUi, v => { settings.Data.volumeUi = v; settings.Apply(); });
        }

        private void Controls()
        {
            Slider("ui.settings.mouse", settings.Data.lookSensitivityMouse, runtime.minSensitivity, runtime.maxSensitivity, v => "×" + v.ToString("0.00"), v => settings.Data.lookSensitivityMouse = v);
            Slider("ui.settings.pad", settings.Data.lookSensitivityPad, runtime.minSensitivity, runtime.maxSensitivity, v => "×" + v.ToString("0.00"), v => settings.Data.lookSensitivityPad = v);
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
                    Section("ui.map." + currentMap);
                }
                string key = config.Text("ui.input." + binding.actionName);
                if (!string.IsNullOrEmpty(binding.partName)) key += " · " + config.Text("ui.input." + binding.partName);
                var row = Row(key, false);
                var button = new Button();
                host.SetupButton(button, "ui.bind.unbound", () => BeginRebind(binding));
                if (!string.IsNullOrEmpty(binding.display)) button.text = binding.display;
                button.style.height = config.fieldHeight - 10;
                button.style.marginBottom = 0;
                button.style.unityTextAlign = TextAnchor.MiddleCenter;
                button.style.backgroundColor = config.fieldBackground;
                Track(row, button);
                row.Add(button);
            }
            var resetBindings = new Button();
            host.SetupButton(resetBindings, "ui.bind.reset", () => host.Ask("ui.bind.reset", "ui.bind.reset_body", () => ResetBindings(pad)));
            resetBindings.text = resetBindings.text.ToUpperInvariant();
            host.Outline(resetBindings);
            resetBindings.style.marginTop = config.buttonGap * 2;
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

        // Разрешение, режим окна, синхронизация и лимит кадров — через «Применить» с автоматическим откатом.
        private void Display()
        {
            var draft = videoDraft ??= JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(settings.Data));
            var resolutions = new List<string>();
            for (int i = Screen.resolutions.Length - 1; i >= 0; i--)
            {
                string name = Screen.resolutions[i].width + "x" + Screen.resolutions[i].height;
                if (!resolutions.Contains(name)) resolutions.Add(name);
            }
            string current = string.IsNullOrEmpty(draft.resolution) ? Screen.width + "x" + Screen.height : draft.resolution;
            if (!resolutions.Contains(current)) resolutions.Insert(0, current);
            Dropdown("ui.settings.resolution", resolutions, resolutions.IndexOf(current), i => draft.resolution = resolutions[i]);
            Dropdown("ui.settings.window", Texts(windowKeys), Array.IndexOf(windowModes, SettingsService.WindowMode(draft.fullscreenMode)),
                i => draft.fullscreenMode = (int)windowModes[i]);
            Toggle("ui.settings.vsync", draft.vsync != 0, v => draft.vsync = v ? 1 : 0);
            var frameRates = new List<string>();
            foreach (int value in runtime.frameRateOptions) frameRates.Add(value < 0 ? config.Text("ui.settings.unlimited") : value.ToString());
            Dropdown("ui.settings.fps", frameRates, Array.IndexOf(runtime.frameRateOptions, draft.frameRate), i => draft.frameRate = runtime.frameRateOptions[i]);
            if (Application.isEditor) Note("ui.settings.editor");
            var apply = new Button();
            host.SetupButton(apply, "ui.settings.apply", () => ApplyVideo(draft));
            apply.text = apply.text.ToUpperInvariant();
            host.Outline(apply);
            apply.style.marginTop = config.buttonGap * 2;
            content.Add(apply);
            Section("ui.settings.section.image");
            Percent("ui.settings.brightness", settings.Data.brightness, v => { settings.Data.brightness = v; settings.Apply(); });
        }

        // Графика применяется сразу: игрок видит разницу на фоне меню.
        private void Graphics()
        {
            var data = settings.Data;
            Section("ui.settings.section.quality");
            var presets = new List<string>();
            foreach (string name in QualitySettings.names) presets.Add(Optional("ui.quality." + name, name));
            Dropdown("ui.settings.preset", presets, data.quality < 0 ? QualitySettings.GetQualityLevel() : data.quality, i => { data.quality = i; ApplyGraphics(); });

            Section("ui.settings.section.scaling");
            bool available = settings.UpscalerAvailable;
            var upscaler = Dropdown("ui.settings.upscaler", Texts(upscalerKeys), available ? data.upscaler : 0, i => { data.upscaler = i; ApplyGraphics(); RefreshScaling(); });
            upscaler.SetEnabled(available);
            if (!available) Note("ui.settings.dlss_unavailable");
            renderScaleRow = Slider("ui.settings.render_scale", data.renderScale, runtime.minRenderScale, 1f, v => Mathf.RoundToInt(v * 100f) + "%", v => { data.renderScale = v; ApplyGraphics(); });
            var aa = new List<string>(config.antialiasingOptions);
            aa[0] = config.Text("ui.settings.aa_off");
            antialiasingRow = Dropdown("ui.settings.aa", aa, data.antialiasing, i => { data.antialiasing = i; ApplyGraphics(); });
            RefreshScaling();

            Section("ui.settings.section.textures");
            Dropdown("ui.settings.textures", Texts("ui.textures.full", "ui.textures.half", "ui.textures.quarter"), data.textureQuality, i => { data.textureQuality = i; ApplyGraphics(); });
            Dropdown("ui.settings.anisotropic", Texts("ui.aniso.off", "ui.aniso.per_texture", "ui.aniso.forced"), data.anisotropic, i => { data.anisotropic = i; ApplyGraphics(); });

            Section("ui.settings.section.effects");
            Toggle("ui.settings.ssao", data.ambientOcclusion, v => { data.ambientOcclusion = v; ApplyGraphics(); });
            Toggle("ui.settings.ssr", data.reflections, v => { data.reflections = v; ApplyGraphics(); });
            Toggle("ui.settings.ssgi", data.globalIllumination, v => { data.globalIllumination = v; ApplyGraphics(); });
            Toggle("ui.settings.contact_shadows", data.contactShadows, v => { data.contactShadows = v; ApplyGraphics(); });
            Toggle("ui.settings.volumetrics", data.volumetrics, v => { data.volumetrics = v; ApplyGraphics(); });
            Toggle("ui.settings.clouds", data.volumetricClouds, v => { data.volumetricClouds = v; ApplyGraphics(); });
            Toggle("ui.settings.bloom", data.bloom, v => { data.bloom = v; ApplyGraphics(); });
            Toggle("ui.settings.motion_blur", data.motionBlur, v => { data.motionBlur = v; ApplyGraphics(); });
            Toggle("ui.settings.dof", data.depthOfField, v => { data.depthOfField = v; ApplyGraphics(); });
            Note("ui.settings.effects_note");
        }

        private void ApplyGraphics() => settings.Apply(true);

        private void RefreshScaling()
        {
            bool dlss = settings.UpscalerAvailable && settings.Data.upscaler > 0;
            renderScaleRow?.SetEnabled(!dlss);
            antialiasingRow?.SetEnabled(!dlss);
            status.text = dlss ? config.Text("ui.settings.dlss_active") : "";
        }

        private void ApplyVideo(SettingsData draft)
        {
            if (saving || disposed || previousVideo != null) return;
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

        private void KeepVideo()
        {
            previousVideo = null;
            SaveSettings(false);
        }

        private void RevertVideo()
        {
            if (previousVideo == null) return;
            CopyVideo(previousVideo, settings.Data);
            previousVideo = null;
            videoDraft = null;
            settings.Apply(true);
            BuildTab(tabIndex);
        }

        private static void CopyVideo(SettingsData from, SettingsData to)
        {
            to.resolution = from.resolution;
            to.fullscreenMode = from.fullscreenMode;
            to.vsync = from.vsync;
            to.frameRate = from.frameRate;
        }

        private async void ResetAll()
        {
            settings.ResetDefaults();
            videoDraft = null;
            config.locale = settings.Data.locale;
            host.RefreshLabels();
            BuildTab(tabIndex);
            try { await settings.SaveAsync(); }
            catch (Exception error) { Report(error); }
        }

        private void SaveFromButton()
        {
            if (saving || disposed || bindings.IsRebinding || previousVideo != null) return;
            var current = settings.Data;
            if (videoDraft != null &&
                (videoDraft.resolution != current.resolution || videoDraft.fullscreenMode != current.fullscreenMode ||
                 videoDraft.vsync != current.vsync || videoDraft.frameRate != current.frameRate))
            {
                ApplyVideo(videoDraft);
                return;
            }
            SaveSettings(false);
        }

        public void Close()
        {
            if (saving || disposed) return;
            if (bindings.IsRebinding) { bindings.Cancel(); return; }
            RevertVideo();
            SaveSettings(true);
        }

        private async void SaveSettings(bool close)
        {
            saving = true;
            save.SetEnabled(false);
            status.text = config.Text("ui.common.saving");
            try
            {
                settings.Apply();
                await settings.SaveAsync();
                if (disposed) return;
                status.text = close ? "" : config.Text("ui.settings.saved");
                if (close) host.Router.Pop();
            }
            catch (Exception error)
            {
                if (!disposed) status.text = "";
                Report(error);
            }
            finally
            {
                saving = false;
                if (!disposed) save.SetEnabled(true);
            }
        }

        private List<string> Texts(params string[] keys)
        {
            var list = new List<string>();
            foreach (string key in keys) list.Add(config.Text(key));
            return list;
        }

        private string Optional(string key, string fallback)
        {
            string text = config.Text(key);
            return text == key ? fallback : text;
        }

        private VisualElement Row(string text, bool localized = true)
        {
            var row = new VisualElement();
            row.AddToClassList("settings-row");
            row.style.minHeight = config.fieldHeight;
            row.style.marginBottom = config.rowGap;
            var label = new Label(localized ? config.Text(text) : text);
            label.style.width = config.fieldLabelWidth;
            label.style.fontSize = config.tabFontSize;
            label.style.color = config.textColor;
            row.Add(label);
            content.Add(row);
            return row;
        }

        // Подсветка строки и прокрутка к ней при фокусе с клавиатуры или геймпада.
        private void Track(VisualElement row, VisualElement control)
        {
            control.RegisterCallback<FocusInEvent>(_ =>
            {
                row.AddToClassList("settings-row--focused");
                content.ScrollTo(row);
                Services.Get<IAudioService>().Hover();
            });
            control.RegisterCallback<FocusOutEvent>(_ => row.RemoveFromClassList("settings-row--focused"));
            row.RegisterCallback<PointerEnterEvent>(_ => { if (row.enabledInHierarchy) control.Focus(); });
        }

        private VisualElement Percent(string key, float value, Action<float> changed) =>
            Slider(key, value, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%", changed);

        private VisualElement Slider(string key, float value, float min, float max, Func<float, string> format, Action<float> changed)
        {
            var row = Row(key);
            var slider = new Slider(min, max) { value = Mathf.Clamp(value, min, max), pageSize = (max - min) / 20f };
            var display = new Label(format(slider.value));
            display.AddToClassList("settings-value");
            display.style.fontSize = config.tabFontSize;
            slider.RegisterValueChangedCallback(evt => { display.text = format(evt.newValue); changed(evt.newValue); });
            row.Add(slider);
            row.Add(display);
            StyleControl(row, slider);
            return row;
        }

        private VisualElement Toggle(string key, bool value, Action<bool> changed)
        {
            var row = Row(key);
            var toggle = new Toggle { value = value };
            toggle.RegisterValueChangedCallback(evt => changed(evt.newValue));
            row.Add(toggle);
            StyleControl(row, toggle);
            row.RegisterCallback<ClickEvent>(evt => { if (evt.target == row || evt.target is Label) toggle.value = !toggle.value; });
            return row;
        }

        private VisualElement Dropdown(string key, List<string> choices, int selected, Action<int> changed)
        {
            var row = Row(key);
            var dropdown = new DropdownField(choices, Mathf.Clamp(selected, 0, choices.Count - 1));
            dropdown.RegisterValueChangedCallback(_ => changed(dropdown.index));
            row.Add(dropdown);
            StyleControl(row, dropdown);
            return row;
        }

        private void StyleControl(VisualElement row, VisualElement control)
        {
            control.style.fontSize = config.tabFontSize;
            control.style.color = config.textColor;
            Track(row, control);
        }

        private void Section(string key)
        {
            var label = new Label(config.Text(key).ToUpperInvariant());
            label.AddToClassList("settings-section");
            content.Add(label);
        }

        private void Note(string key)
        {
            var label = new Label(config.Text(key));
            label.AddToClassList("settings-note");
            label.style.fontSize = config.captionFontSize;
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
