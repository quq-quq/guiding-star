using System;
using ShadowTan.Core.Contracts;
using ShadowTan.Core.Services;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowTan.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private UIConfig config;
        private VisualElement root, column, modal;
        private Label saveInfo;
        private Button continueButton, yes, no;
        private SettingsScreen settings;
        private IGameFlowService flow;
        private IAudioService audio;
        private IInputBindingService bindings;
        private Action accept, decline;
        private float elapsed, ignoreCancelUntil;
        private bool working;
        public UIRouter Router { get; } = new UIRouter();
        public UIConfig Config => config;

        public void Configure(UIConfig data) => config = data;

        private void Start()
        {
            flow = Services.Get<IGameFlowService>();
            audio = Services.Get<IAudioService>();
            bindings = Services.Get<IInputBindingService>();
            config.locale = Services.Get<ISettingsService>().Data.locale;
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(config.activeTheme);
            root.style.color = config.textColor;
            root.style.fontSize = config.fontSize;
            root.style.unityFont = config.bodyFont;
            column = root.Q("menu-column");
            column.style.left = Length.Percent(config.columnLeftPercent);
            column.style.width = config.columnWidth;
            column.style.opacity = 0;
            var logo = root.Q("logo");
            logo.style.backgroundImage = new StyleBackground(config.logo);
            logo.style.width = logo.style.height = config.logoSize;
            logo.style.marginBottom = config.logoBottomSpace;
            foreach (var label in column.Query<Label>().ToList()) StyleCaption(label);
            var footer = root.Q("footer");
            foreach (var label in footer.Query<Label>().ToList()) StyleCaption(label);
            root.Q("ui.main.caption").style.letterSpacing = config.letterSpacing;
            footer.style.left = footer.style.right = footer.style.bottom = config.footerInset;
            footer.style.letterSpacing = config.letterSpacing;
            var divider = root.Q("divider");
            divider.style.backgroundColor = config.accentColor;
            divider.style.width = config.dividerSize.x;
            divider.style.height = config.dividerSize.y;
            divider.style.marginTop = config.dividerMargins.x;
            divider.style.marginBottom = config.dividerMargins.y;
            modal = root.Q("confirm-modal");
            modal.style.backgroundColor = config.modalBackground;
            var modalCard = root.Q(className: "modal-card");
            modalCard.style.width = config.modalWidth;
            modalCard.style.backgroundColor = config.cardBackground;
            modalCard.style.paddingLeft = modalCard.style.paddingRight = modalCard.style.paddingTop = modalCard.style.paddingBottom = config.settingsPadding;
            modalCard.style.borderTopWidth = modalCard.style.borderBottomWidth = modalCard.style.borderLeftWidth = modalCard.style.borderRightWidth = 1;
            modalCard.style.borderTopColor = modalCard.style.borderBottomColor = modalCard.style.borderLeftColor = modalCard.style.borderRightColor = config.cardBorder;
            saveInfo = root.Q<Label>("save-info");
            saveInfo.style.paddingLeft = config.buttonPadding;
            root.Q("confirm-title").style.fontSize = config.settingsHeadingSize;
            root.Q("confirm-body").style.marginTop = root.Q("confirm-body").style.marginBottom = config.modalTextBottomMargin;
            modal.style.display = DisplayStyle.None;
            root.Q("settings-panel").style.display = DisplayStyle.None;
            continueButton = root.Q<Button>("ui.main.continue");
            SetupButton(continueButton, "ui.main.continue", Continue);
            SetupButton(root.Q<Button>("ui.main.new_game"), "ui.main.new_game", NewGame);
            SetupButton(root.Q<Button>("ui.main.settings"), "ui.main.settings", OpenSettings);
            SetupButton(root.Q<Button>("ui.main.quit"), "ui.main.quit", Quit);
            yes = root.Q<Button>("confirm-yes");
            no = root.Q<Button>("confirm-no");
            SetupButton(yes, "ui.common.yes", () => { var action = accept; CloseModal(); action?.Invoke(); });
            SetupButton(no, "ui.common.no", () => { var action = decline; CloseModal(); action?.Invoke(); });
            Decorate(modalCard);
            settings = new SettingsScreen(this, root.Q("settings-panel"));
            RefreshLabels();
            RefreshContinue();
            root.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                if (Time.unscaledTime < ignoreCancelUntil) { evt.StopPropagation(); return; }
                if (bindings.IsRebinding) bindings.Cancel();
                else if (Router.Current == modal) { var action = decline; CloseModal(); action?.Invoke(); }
                else if (Router.Count > 1) settings.Close();
                evt.StopPropagation();
            });
            Router.Push(column, flow.HasSave ? continueButton : root.Q("ui.main.new_game"));
            audio.SetMenuMusic(true);
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            if (flow.SaveRecovered) root.schedule.Execute(() => Notice("ui.common.error", "ui.save.recovered"));
        }

        // Затемнение слева, ромб-маркеры и выезд пунктов, уголки и обводка у диалога.
        private void Decorate(VisualElement modalCard)
        {
            var shade = new VisualElement { name = "left-shade", pickingMode = PickingMode.Ignore };
            shade.AddToClassList("left-shade");
            shade.style.width = Length.Percent(config.leftShadeWidthPercent);
            if (config.leftShade != null) shade.style.backgroundImage = new StyleBackground(config.leftShade);
            shade.style.unityBackgroundImageTintColor = config.leftShadeColor;
            root.Q("menu-root").Insert(0, shade);

            int index = 0;
            foreach (var button in column.Query<Button>().ToList())
            {
                button.AddToClassList("menu-button");
                button.style.letterSpacing = config.menuLetterSpacing;
                MenuDecor.Marker(button, config.accentColor, config.markerSize);
                button.AddToClassList("menu-enter");
                button.schedule.Execute(() => button.RemoveFromClassList("menu-enter"))
                    .StartingIn((long)((config.fadeInSeconds * 0.35f + index++ * config.buttonStagger) * 1000f));
            }

            MenuDecor.Corners(modalCard, config.accentColor, config.cornerSize, config.cornerWidth);
            root.Q("confirm-title").style.letterSpacing = config.letterSpacing;
            foreach (var button in new[] { yes, no })
            {
                MenuDecor.Outline(button, config.cardBorder);
                button.style.unityTextAlign = TextAnchor.MiddleCenter;
                button.style.marginLeft = button.style.marginRight = config.buttonGap;
            }
        }

        private void StyleCaption(Label label)
        {
            label.text = config.Text(label.name);
            label.style.color = config.dimColor;
            label.style.fontSize = config.captionFontSize;
        }

        public void SetupButton(Button button, string key, Action action)
        {
            button.text = config.Text(key);
            button.style.height = config.buttonHeight;
            button.style.marginBottom = config.buttonGap;
            button.style.paddingLeft = button.style.paddingRight = config.buttonPadding;
            button.style.borderLeftWidth = config.focusBorderWidth;
            button.clicked += () => { audio.Click(); action?.Invoke(); };
            button.RegisterCallback<FocusInEvent>(_ => { Highlight(button, true); audio.Hover(); });
            button.RegisterCallback<FocusOutEvent>(_ => Highlight(button, false));
            button.RegisterCallback<PointerEnterEvent>(_ => { if (button.enabledInHierarchy) button.Focus(); });
            Highlight(button, false);
        }

        private const string SelectedClass = "settings-tab--active";

        private void Highlight(Button button, bool focused)
        {
            bool selected = button.ClassListContains(SelectedClass);
            button.style.color = !button.enabledSelf ? config.dimColor : focused || selected ? config.accentColor : config.textColor;
            button.style.backgroundColor = focused && button.parent != column ? config.focusFill : Color.clear;
            button.EnableInClassList(MenuDecor.FocusedClass, focused);
            if (button.ClassListContains(MenuDecor.OutlinedClass)) MenuDecor.SetBorder(button, focused ? config.accentColor : config.cardBorder);
            else button.style.borderLeftColor = focused && button.parent != column ? config.accentColor : Color.clear;
            if (button.parent == column) button.style.paddingLeft = config.buttonPadding + (focused ? config.focusShift : 0f);
        }

        // Обводка и уголки для карточек настроек (вызывает SettingsScreen).
        public void Frame(VisualElement card) => MenuDecor.Corners(card, config.accentColor, config.cornerSize, config.cornerWidth);
        public void Outline(Button button)
        {
            MenuDecor.Outline(button, config.cardBorder);
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.style.letterSpacing = config.letterSpacing;
        }

        // Выбранная вкладка: акцентный цвет и без фокуса.
        public void MarkSelected(Button button)
        {
            button.AddToClassList(SelectedClass);
            Highlight(button, false);
        }

        private void RefreshContinue()
        {
            continueButton.SetEnabled(flow.HasSave && !working);
            continueButton.style.opacity = continueButton.enabledSelf ? 1f : config.disabledOpacity;
            Highlight(continueButton, continueButton.panel?.focusController.focusedElement == continueButton);
            RefreshSaveInfo();
        }

        public void RefreshLabels()
        {
            foreach (var button in column.Query<Button>().ToList()) button.text = config.Text(button.name).ToUpperInvariant();
            foreach (var label in column.Query<Label>().ToList()) label.text = config.Text(label.name);
            root.Q<Label>("ui.main.footer").text = config.Text("ui.main.footer");
            root.Q<Label>("ui.main.hint").text = config.Text("ui.main.hint");
            root.Q<Label>("footer-version").text = string.Format(config.Text("ui.main.version"), Application.version);
            RefreshSaveInfo();
        }

        // Под «Продолжить»: сезон, время в игре и дата последней записи.
        private void RefreshSaveInfo()
        {
            if (saveInfo == null) return;
            var save = flow.CurrentSave;
            saveInfo.style.display = save != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (save == null) return;
            string season = string.IsNullOrEmpty(save.currentSeasonId) || (save.completedBeats.Count == 0 && save.defeatedSeasons.Count == 0)
                ? config.Text("ui.save.start") : config.Text("ui.season." + save.currentSeasonId);
            var time = TimeSpan.FromSeconds(save.playTimeSeconds);
            string played = time.TotalHours >= 1
                ? string.Format(config.Text("ui.save.hours"), (int)time.TotalHours, time.Minutes)
                : string.Format(config.Text("ui.save.minutes"), Math.Max(1, (int)time.TotalMinutes));
            string date = DateTime.TryParse(save.updatedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var updated)
                ? updated.ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "";
            saveInfo.text = string.Format(config.Text("ui.save.meta"), season, played, date).TrimEnd(' ', '·');
        }

        private void Update()
        {
            if (root == null) return;
            elapsed += Time.unscaledDeltaTime;
            column.style.opacity = config.fadeInSeconds <= 0 ? 1 : Mathf.Clamp01(elapsed / config.fadeInSeconds);
            settings?.Tick();
        }

        private void OpenSettings() => settings.Open();

        public void Ask(string title, string body, Action accepted, Action cancelled = null, bool cancelOnly = false)
        {
            accept = accepted;
            decline = cancelled;
            root.Q<Label>("confirm-title").text = config.Text(title).ToUpperInvariant();
            root.Q<Label>("confirm-body").text = config.Text(body);
            yes.style.display = cancelOnly ? DisplayStyle.None : DisplayStyle.Flex;
            no.text = config.Text(cancelOnly ? "ui.common.cancel" : "ui.common.no");
            yes.text = config.Text("ui.common.yes");
            Router.Push(modal, no, true);
        }

        public void SetModalBody(string text) => root.Q<Label>("confirm-body").text = text;
        public void CloseModal()
        {
            if (Router.Current == modal) Router.Pop();
            ignoreCancelUntil = Time.unscaledTime + config.cancelDebounceSeconds;
            accept = decline = null;
        }

        public void Notice(string title, string body)
        {
            Ask(title, body, null, null, true);
            no.text = config.Text("ui.common.ok");
        }

        private void NewGame()
        {
            if (working || flow.IsBusy) return;
            if (flow.HasSave) Ask("ui.confirm.overwrite", "ui.confirm.overwrite_body", StartNewGame);
            else StartNewGame();
        }

        private async void StartNewGame()
        {
            if (working) return;
            working = true;
            column.SetEnabled(false);
            bool succeeded = await flow.NewGameAsync();
            if (this == null) return;
            working = false;
            if (!succeeded) { column.SetEnabled(true); RefreshContinue(); Notice("ui.common.error", "ui.common.error_body"); }
        }

        private void Continue()
        {
            if (!flow.Continue()) Notice("ui.common.error", "ui.common.error_body");
            else column.SetEnabled(false);
        }

        private async void Quit()
        {
            if (working) return;
            working = true;
            try { await Services.Get<ISettingsService>().SaveAsync(); }
            catch (Exception error) { Debug.LogWarning("[Settings] " + error.Message); working = false; Notice("ui.common.error", "ui.common.error_body"); return; }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            settings?.Dispose();
            audio?.SetMenuMusic(false);
        }
    }
}
