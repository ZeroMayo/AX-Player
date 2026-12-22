// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime;
using System.Threading.Tasks;
using PrismPlayer.App.Audio.CustomMix;
using PrismPlayer.App.Config;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.Caption;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Graphics.UserInterfaceV3;
using PrismPlayer.App.Input.Binding;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Utils;
using FFmpeg.AutoGen;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Rendering.LowLatency;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.Video;
using osu.Framework.Input.Bindings;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Platform.Windows;
using osu.Framework.Statistics;
using osu.Framework.Testing;
using osuTK;
using SharpCompress.Archives.Zip;
using SharpCompress.Common;
using SharpCompress.Writers.Zip;

namespace PrismPlayer.App.Overlays.Containers
{
    public partial class SettingsContainer : SideOverlayContainer
    {
        private ProjectYomiScrollContainer settingsSections;

        private FillFlowContainer settingsContent;

        private ProjectYomiSearchTextBox settingsSearchTextBox;

        private bool settingsSearchExpanded;

        private ProjectYomiSpriteText noMatchingSettingsText;

        private string pendingSettingsSectionName;
        private bool settingsNavigationScheduled;

        private Bindable<ReleaseStream> configReleaseStream;

        private Bindable<bool> darkModeBindable;

        private SponsorBlockCategoryCheckboxes sponsorBlockCategoryCheckboxes;

        [Resolved(canBeNull: true)]
        private LocalisationManager localisationManager { get; set; }

        public void ShowSettingsOverlayAtName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return;

            pendingSettingsSectionName = name;

            // Sections are created during load. Keep the request pending until LoadComplete can resolve it.
            if (!IsLoaded)
                return;

            scheduleSettingsNavigation();
        }

        private void resumePendingSettingsNavigation()
        {
            if (pendingSettingsSectionName != null)
                scheduleSettingsNavigation();
        }

        private void scheduleSettingsNavigation()
        {
            if (settingsNavigationScheduled)
                return;

            settingsNavigationScheduled = true;

            Scheduler.Add(() =>
            {
                settingsNavigationScheduled = false;
                navigateToPendingSettingsSection();
            });
        }

        private void navigateToPendingSettingsSection()
        {
            if (pendingSettingsSectionName == null || !IsLoaded || settingsSections == null || settingsSearchTextBox == null)
                return;

            // An active search can hide the requested section, so clear it and let the resulting filter/layout update settle first.
            if (!string.IsNullOrEmpty(settingsSearchTextBox.Current.Value))
            {
                settingsSearchTextBox.Current.Value = string.Empty;
                scheduleSettingsNavigation();
                return;
            }

            Drawable target = settingsSections.ChildrenOfType<Drawable>()
                                              .FirstOrDefault(drawable => drawable.Name == pendingSettingsSectionName);

            if (target == null)
            {
                pendingSettingsSectionName = null;
                return;
            }

            pendingSettingsSectionName = null;
            settingsSections.ScrollTo(target);
        }

        private void applySettingsSearch(string query)
        {
            bool filtering = !string.IsNullOrWhiteSpace(query);
            bool anyMatch = SettingsSearchFilter.Apply(settingsContent.Children, query, localiseFilterTerm);

            updateSettingsTabs();

            if (filtering && !anyMatch)
                noMatchingSettingsText.FadeIn(150, Easing.OutQuint);
            else
                noMatchingSettingsText.FadeOut(150, Easing.OutQuint);

            if (filtering)
                settingsSections.ScrollToStart(false);
        }

        private void toggleSettingsSearch()
        {
            settingsSearchExpanded = !settingsSearchExpanded;

            if (settingsSearchExpanded)
            {
                searchButton.Icon = MaterialSymbols.Filled.Undo;
                //settingsSearchTextBox.Show();
                settingsSearchTextBox.FadeIn(150, Easing.OutQuint);
                settingsSearchTextBox.TakeFocus();
                return;
            }

            searchButton.Icon = MaterialSymbols.Filled.Search;
            settingsSearchTextBox.KillFocus();
            settingsSearchTextBox.Current.Value = string.Empty;
            settingsSearchTextBox.Hide();
        }

        private string localiseFilterTerm(LocalisableString term) => localisationManager?.GetLocalisedString(term).ToString() ?? term.ToString();

        [Resolved]
        private OnScreenDisplay onScreenDisplay { get; set; }
        private AudioDeviceDropdown audioDeviceDropdown = null!;

        private Storage exportStorage = null!;

#nullable enable
        private void exportLogs()
        {
            Schedule(() =>
            {
                exportLogButton.Text = AXPlayerStrings.ExportingLogs;
                exportLogButton.Enabled.Value = false;
            });
            const string archive_filename = "compressed-logs.zip";

            try
            {
                GlobalStatistics.OutputToLog();
                Logger.Flush();

                var logStorage = Logger.Storage;

                using (var outStream = exportStorage.CreateFileSafely(archive_filename))
                using (var zip = ZipArchive.CreateArchive())
                {
                    foreach (string? f in logStorage.GetFiles(string.Empty, "*.log"))
                        FileUtils.AttemptOperation(z => z.AddEntry(f, logStorage.GetStream(f), closeStream: true), zip, throwOnFailure: false);

                    zip.SaveTo(outStream, new ZipWriterOptions(CompressionType.Deflate));
                }
            }
            catch
            {
                // cleanup if export is failed or canceled.
                exportStorage.Delete(archive_filename);
                throw;
            }

            Schedule(() =>
            {
                exportLogButton.Text = AXPlayerStrings.ExportLogs;
                exportLogButton.Enabled.Value = true;
                popupDialogOverlay.ShowDialog(
                        AXPlayerStrings.ExportLogs,
                        AXPlayerStrings.LogsExportFinished,
                        AXPlayerStrings.OpenInFileExplorer,
                        AXPlayerStrings.Close,
                        okPressedAction: () => exportStorage.PresentFileExternally(archive_filename));
                
            });
        }
#nullable disable

        private Bindable<OverlayColourScheme> colourSchemeBindable;
        private Bindable<ProfileImageShape> profileImageShape;
        private Bindable<CloseButtonAction> closeButtonAction;
        private Bindable<bool> discordRichPresenceEnabled;
        private Bindable<DiscordActivityType> discordPresenceActivityType;
        private Bindable<bool> discordPresenceShowTimestamps;
        private Bindable<bool> discordPresenceShowButtons;
        private Bindable<string> discordPresenceDetails;
        private Bindable<string> discordPresenceState;
        private Bindable<string> discordPresenceButtonLabel;

        private readonly BindableBool discordPresenceButtonLabelCanBeShown = new BindableBool(true);
        private Bindable<bool> adjustPitch, advancedSubtitles;
        private Bindable<VideoMetadataDisplayAlignment> videoMetadataDisplayAlignment;
        private Bindable<AspectRatioMethod> aspectRatioMethod;
        private Bindable<bool> fpsDisplay;

        private FormEnumDropdown<ScalingMode> ScreenScaling;

        private FormGoogleOAuthButton login;

        public Action OAuthSignInAction;
        public Action CheckUpdateAction;
        private readonly BindableBool displayDropdownCanBeShown = new BindableBool(true);
        private FillFlowContainer<SettingsItemV2> scalingSettings = null!;

        public SettingsItemV2 VideoQualitySettingsCore, AudioQualitySettingsCore;
        private FormEnumDropdown<LatencyMode>? reflexSetting;

        [Resolved]
        private CustomCaptionFonts customCaptionFonts { get; set; }

        [Resolved]
        private PopupDialogOverlay popupDialogOverlay { get; set; }

        private void releaseStreamChanged(ValueChangedEvent<ReleaseStream> stream)
        {
            switch (stream.NewValue)
            {
                case ReleaseStream.Stable:
                    configReleaseStream.Value = stream.NewValue;
                    break;

                default:
                    popupDialogOverlay.ShowDialog(
                        AXPlayerStrings.ChangeReleaseStreamConfirmation,
                        AXPlayerStrings.ChangeReleaseStreamConfirmationInfo,
                        AXPlayerStrings.Yes,
                        AXPlayerStrings.Cancel,
                        okPressedAction: () => configReleaseStream.Value = stream.NewValue,
                        cancelPressedAction: () => releaseStreamDropdown.Current.Value = stream.OldValue);
                    break;
            }
        }

        private void onAudioDeviceChanged(string _)
        {
            updateAudioDeviceItems();
        }

        [Resolved]
        private AudioManager audio { get; set; }

        [Resolved]
        private RestartDialogOverlay restartDialogOverlay { get; set; }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            if (audio.IsNotNull())
            {
                audio.OnNewDevice -= onAudioDeviceChanged;
                audio.OnLostDevice -= onAudioDeviceChanged;
            }
        }

        public void UpdateLoginState()
        {
            login.UpdateLoginState();
        }

        private void updateAudioDeviceItems()
        {
            var deviceItems = new List<string> { string.Empty };
            deviceItems.AddRange(audio.AudioDeviceNames.Select(d => d.Name));

            string preferredDeviceName = audio.AudioDevice.Value;
            if (deviceItems.All(kv => kv != preferredDeviceName))
                deviceItems.Add(preferredDeviceName);

            // The option dropdown for audio device selection lists all audio
            // device names. Dropdowns, however, may not have multiple identical
            // keys. Thus, we remove duplicate audio device names from
            // the dropdown. BASS does not give us a simple mechanism to select
            // specific audio devices in such a case anyways. Such
            // functionality would require involved OS-specific code.
            audioDeviceDropdown.Items = deviceItems
                             // Dropdown doesn't like null items. Somehow we are seeing some arrive here (see https://github.com/ppy/osu/issues/21271)
                             .Where(i => i.IsNotNull())
                             .Distinct()
                             .ToList();
        }

        [Resolved]
        private GameHost host { get; set; } = null!;

        private Bindable<double> videoVolume;

        public void UpdateLoginStateText(LocalisableString text)
        {
            login.Text = text;
        }

        public FormButton CheckForUpdatesButton;

        private SettingsItemV2 checkForUpdatesButtonCore, reflexSettingBase, wasapiExperimentalItem, releaseStreamSelectorButtonCore;

        public SettingsItemV2 CaptionLangOptions;

        public Bindable<bool> CaptionLangOptionsEnabled = new Bindable<bool>(false);
        private FormCheckBox wasapiExperimental;
        private Bindable<UsernameDisplayMode> usernameDisplayMode;

        private FormEnumDropdown<ReleaseStream> releaseStreamDropdown;

        private Bindable<UIFont> ui_font;
        private Bindable<CaptionFonts> caption_font;

        private FormDropdown<string> customCaptionFontDropdown;
        private SettingsItemV2 customCaptionFontItem;

        private Bindable<SFXType> overlaySFXType;
        private Bindable<bool> playOverlaySFX, updateButtonEnabled;
        private Bindable<HardwareVideoDecoder> hardwareVideoDecoder;
        private Bindable<Config.AudioQuality> audioQuality;
        private Bindable<bool> alwaysUseOriginalAudio, captionEnabled;
        private Bindable<float> captionBGOpacity;

        private PopoverContainer popoverContainer;

        public Action CloseOverlayAction;

        public YouTubeI18nLangDropdown CaptionLangDropdown;

        private IWindow? window;

        private readonly Bindable<Display> currentDisplay = new Bindable<Display>();

        // An example driver name of an ALSA device will look like this: "hw:4,0".
        // For contrast, Pipewire Server and Default devices will have driver names called respectively "pipewire" and "default".
        public const string LINUX_ALSA_DEVICE_DRIVER_PREFIX = "hw:";

        private readonly Bindable<SettingsNote.Data?> alsaExclusiveDeviceNote = new Bindable<SettingsNote.Data?>();
        private readonly Bindable<SettingsNote.Data?> srv3Notice = new Bindable<SettingsNote.Data?>();

        private readonly Bindable<SettingsNote.Data?> wasapiExperimentalNote = new Bindable<SettingsNote.Data?>();

        private void onDeviceSelected(string selectedDevice)
        {
            string? currentDriver = audio.AudioDeviceNames.Where(d => d.Name == selectedDevice).Select(d => d.Driver).FirstOrDefault();
            if (RuntimeInfo.OS == RuntimeInfo.Platform.Linux && currentDriver.IsNotNull() && currentDriver.StartsWith(LINUX_ALSA_DEVICE_DRIVER_PREFIX, System.StringComparison.Ordinal))
            {
                alsaExclusiveDeviceNote.Value = new SettingsNote.Data(AXPlayerStrings.AlsaExclusiveNotice, SettingsNote.Type.Warning);
            }
            else
            {
                alsaExclusiveDeviceNote.Value = null;
            }
        }

        private void onDisplaysChanged(IEnumerable<Display> displays)
        {
            Scheduler.AddOnce(d =>
            {
                if (!displayDropdown.Items.SequenceEqual(d, DisplayListComparer.DEFAULT))
                    displayDropdown.Items = d;
                updateDisplaySettingsVisibility();
            }, displays);
        }

        private Bindable<WindowMode> windowMode = null!;
        private Bindable<LocalisableString> updateInfomationText;
        private SettingsButtonV2 exportLogButton;

        private Bindable<float> scalingPositionX = null!;
        private Bindable<float> scalingPositionY = null!;
        private Bindable<float> scalingSizeX = null!;
        private Bindable<float> scalingSizeY = null!;
        private FormSliderBar<float> dimSlider = null!;

        private Bindable<float> scalingBackgroundDim = null!;

        public YouTubeQualityDropdown VideoQualitySettings;
        public YouTubeAudioStreamDropdown AudioQualitySettings;
        private Bindable<bool> showVideoMetadataOnWindowTitle;
        private Bindable<bool> showVersionOnWindowTitle;

        private Bindable<ScreenshotFormat> screenshotFormat;

        private Bindable<bool> screenshotUIVisible;

        private void prepareSettingsTabs() => updateSettingsTabs();

        private void updateSettingsTabs()
        {
            if (settingsTabBar == null || settingsSections == null || settingsContent == null)
                return;

            (string SectionName, IconUsage Icon, LocalisableString TooltipText)[] tabDefinitions =
            {
                ("Quick Actions", MaterialSymbols.Filled.Star, AXPlayerStrings.QuickAction),
                ("General Settings", MaterialSymbols.Filled.Cog, AXPlayerStrings.General),
                ("UI Settings", MaterialSymbols.Filled.WindowMaximize, AXPlayerStrings.UserInterface),
                ("Graphics Settings", MaterialSymbols.Filled.Bolt, AXPlayerStrings.Graphics),
                ("Screenshot Settings", MaterialSymbols.Filled.Camera, AXPlayerStrings.Screenshot),
                ("Video Settings", MaterialSymbols.Filled.Video, AXPlayerStrings.Video),
                ("VFX Settings", MaterialSymbols.Filled.Sun, AXPlayerStrings.VisualEffects),
                ("CC Settings", MaterialSymbols.Filled.ClosedCaptioning, AXPlayerStrings.ClosedCaptions),
                ("Audio Settings", MaterialSymbols.Filled.VolumeUp, AXPlayerStrings.Audio),
                ("Debug Settings", MaterialSymbols.Filled.Bug, AXPlayerStrings.Debug),
                ("App Info", MaterialSymbols.Filled.InfoCircle, AXPlayerStrings.AppInfo),
            };

            Drawable[] buttons = tabDefinitions
                                 .Where(definition => SettingsSearchFilter.IsSectionVisible(settingsContent.Children, definition.SectionName))
                                 .Select(definition => (Drawable)new AXPlayerSettingsTabBar.Button
                                 {
                                     Icon = definition.Icon,
                                     TooltipText = definition.TooltipText,
                                     ClickAction = _ => Schedule(() => ShowSettingsOverlayAtName(definition.SectionName)),
                                 })
                                 .ToArray();

            settingsTabBar.SetItems(buttons);
            settingsTabBar.Alpha = buttons.Length > 0 ? 1 : 0;
        }

        private SettingsItemV2 advancedSubtitlesBase, discordPresenceEnabledBase, discordPresenceShowTimestampsBase, discordPresenceShowButtonsBase, discordPresenceActivityBase,
            discordPresenceDetailsBase, discordPresenceStateBase, discordPresenceButtonLabelBase, safeAreaConsiderationsBase, customCaptionFontsToggleBase;

        private SettingsSectionHeader discordPresenceHeader;

        private BindableBool wasapi;

        private Bindable<bool> videoRetroTvEffectEnabled;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider overlayColourProvider, TextureStore textures, ProjectYomiColour colours, FrameworkDebugConfigManager debugConfig, FrameworkConfigManager config, Storage storage, AXPlayerConfigManager appConfig)
        {
            wasapi = audio.UseExperimentalWasapi;
            videoVolume = config.GetBindable<double>(FrameworkSetting.VolumeMusic);
            fpsDisplay = appConfig.GetBindable<bool>(AXPlayerSetting.ShowFpsDisplay);
            closeButtonAction = appConfig.GetBindable<CloseButtonAction>(AXPlayerSetting.CloseButtonAction);
            colourSchemeBindable = appConfig.GetBindable<OverlayColourScheme>(AXPlayerSetting.ColourScheme);
            darkModeBindable = appConfig.GetBindable<bool>(AXPlayerSetting.DarkMode);
            profileImageShape = appConfig.GetBindable<ProfileImageShape>(AXPlayerSetting.ProfileImageShape);
            adjustPitch = appConfig.GetBindable<bool>(AXPlayerSetting.AdjustPitchOnSpeedChange);
            usernameDisplayMode = appConfig.GetBindable<UsernameDisplayMode>(AXPlayerSetting.UsernameDisplayMode);
            windowMode = config.GetBindable<WindowMode>(FrameworkSetting.WindowMode);
            videoMetadataDisplayAlignment = appConfig.GetBindable<VideoMetadataDisplayAlignment>(AXPlayerSetting.VideoMetadataDisplayAlignment);
            hardwareVideoDecoder = config.GetBindable<HardwareVideoDecoder>(FrameworkSetting.HardwareVideoDecoder);
            sizeFullscreen = config.GetBindable<Size>(FrameworkSetting.SizeFullscreen);
            scalingMode = appConfig.GetBindable<ScalingMode>(AXPlayerSetting.Scaling);
            captionBGOpacity = appConfig.GetBindable<float>(AXPlayerSetting.CaptionBGOpacity);
            scalingSizeX = appConfig.GetBindable<float>(AXPlayerSetting.ScalingSizeX);
            audioQuality = appConfig.GetBindable<Config.AudioQuality>(AXPlayerSetting.AudioQuality);
            scalingSizeY = appConfig.GetBindable<float>(AXPlayerSetting.ScalingSizeY);
            scalingPositionX = appConfig.GetBindable<float>(AXPlayerSetting.ScalingPositionX);
            scalingPositionY = appConfig.GetBindable<float>(AXPlayerSetting.ScalingPositionY);
            scalingBackgroundDim = appConfig.GetBindable<float>(AXPlayerSetting.ScalingBackgroundDim);
            alwaysUseOriginalAudio = appConfig.GetBindable<bool>(AXPlayerSetting.AlwaysUseOriginalAudio);
            sizeWindowed = config.GetBindable<Size>(FrameworkSetting.WindowedSize);

            videoRetroTvEffectEnabled = appConfig.GetBindable<bool>(AXPlayerSetting.VideoRetroTvEffectEnabled);

            configReleaseStream = appConfig.GetBindable<ReleaseStream>(AXPlayerSetting.ReleaseStream);

            screenshotFormat = appConfig.GetBindable<ScreenshotFormat>(AXPlayerSetting.ScreenshotFormat);
            screenshotUIVisible = appConfig.GetBindable<bool>(AXPlayerSetting.ScreenshotCaptureMenuCursor);
            window = host.Window;

            var reflexMode = config.GetBindable<LatencyMode>(FrameworkSetting.LatencyMode);
            var frameSyncMode = config.GetBindable<FrameSync>(FrameworkSetting.FrameSync);

            captionEnabled = appConfig.GetBindable<bool>(AXPlayerSetting.CaptionEnabled);
            showVideoMetadataOnWindowTitle = appConfig.GetBindable<bool>(AXPlayerSetting.ShowVideoMetadataOnWindowTitle);
            showVersionOnWindowTitle = appConfig.GetBindable<bool>(AXPlayerSetting.ShowVersionOnWindowTitle);

            windowedPositionX = config.GetBindable<double>(FrameworkSetting.WindowedPositionX);
            windowedPositionY = config.GetBindable<double>(FrameworkSetting.WindowedPositionY);

            aspectRatioMethod = appConfig.GetBindable<AspectRatioMethod>(AXPlayerSetting.AspectRatioMethod);

            advancedSubtitles = appConfig.GetBindable<bool>(AXPlayerSetting.UseNewSubtitlesFeature);

            /*
            advancedSubtitles.BindValueChanged(value =>
            {
                if (value.NewValue)
                    srv3Notice.Value = new SettingsNote.Data(AXPlayerStrings.SRV3Notice, SettingsNote.Type.Warning);
                else
                    srv3Notice.Value = null;
            }, true);
            */

            var renderer = config.GetBindable<RendererType>(FrameworkSetting.Renderer);
            automaticRendererInUse = renderer.Value == RendererType.Automatic;

            windowedResolution.Value = sizeWindowed.Value;

            if (window != null)
            {
                currentDisplay.BindTo(window.CurrentDisplayBindable);
                window.DisplaysChanged += onDisplaysChanged;
            }

            if (host.Renderer is IWindowsRenderer windowsRenderer)
                fullscreenCapability.BindTo(windowsRenderer.FullscreenCapability);

            playOverlaySFX = appConfig.GetBindable<bool>(AXPlayerSetting.PlayOverlaySFX);
            overlaySFXType = appConfig.GetBindable<SFXType>(AXPlayerSetting.OverlaySFXType);

            ui_font = appConfig.GetBindable<UIFont>(AXPlayerSetting.UIFont);
            caption_font = appConfig.GetBindable<CaptionFonts>(AXPlayerSetting.CaptionFont);

            exportStorage = storage.GetStorageForDirectory(@"exports");

            updateInfomationText = game.UpdateManagerVersionText.GetBoundCopy();
            updateButtonEnabled = game.UpdateButtonEnabled.GetBoundCopy();

            discordRichPresenceEnabled = appConfig.GetBindable<bool>(AXPlayerSetting.DiscordRichPresenceEnabled);
            discordPresenceActivityType = appConfig.GetBindable<DiscordActivityType>(AXPlayerSetting.DiscordPresenceActivityType);
            discordPresenceShowTimestamps = appConfig.GetBindable<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps);
            discordPresenceShowButtons = appConfig.GetBindable<bool>(AXPlayerSetting.DiscordPresenceShowButtons);
            discordPresenceDetails = appConfig.GetBindable<string>(AXPlayerSetting.DiscordPresenceDetails);
            discordPresenceState = appConfig.GetBindable<string>(AXPlayerSetting.DiscordPresenceState);
            discordPresenceButtonLabel = appConfig.GetBindable<string>(AXPlayerSetting.DiscordPresenceButtonLabel);

            // A button label is meaningless while the buttons themselves are hidden.
            discordPresenceShowButtons.BindValueChanged(show => discordPresenceButtonLabelCanBeShown.Value = show.NewValue, true);

            //Size = new Vector2(0.34f, 1f);
            Width = 464;
            RelativeSizeAxes = Axes.Y;
            CornerRadius = new CornersInfo(PrismPlayerApp.UI_CORNER_RADIUS, PrismPlayerApp.UI_CORNER_RADIUS, 0, 0);
            Masking = true;
            Origin = Anchor.CentreRight;
            Anchor = Anchor.CentreRight;
            Children = new Drawable[]
            {
                popoverContainer = new PopoverContainer {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[] {
                                new OverlayBackground
                                {
                                    RelativeSizeAxes = Axes.Both,
                                },
                                new Container
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Children = new Drawable[] {
                                        settingsSections = new ProjectYomiScrollContainer
                                        {
                                            RelativeSizeAxes = Axes.Both,
                                            ScrollbarVisible = false,
                                            Padding = new MarginPadding
                                            {
                                                Horizontal = 4,
                                                Top = 56,
                                                Bottom = 48 + 24,
                                            },
                                            Children = new Drawable[]
                                            {
                                                settingsContent = new FillFlowContainer {
                                                    RelativeSizeAxes = Axes.X,
                                                    AutoSizeAxes = Axes.Y,
                                                    Spacing = new Vector2(0, 2),
                                                    Direction = FillDirection.Vertical,
                                                    Children = new Drawable[] {
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Quick Actions",
                                                            Icon = MaterialSymbols.Filled.Star,
                                                            Title = AXPlayerStrings.QuickAction,
                                                        },
                                                        exportLogButton = new SettingsButtonV2
                                                        {
                                                            Padding = new MarginPadding { Horizontal = 30 },
                                                            Text = AXPlayerStrings.ExportLogs,
                                                            BackgroundColour = colours.YellowDarker.Darken(0.5f),
                                                            Action = () => Task.Run(exportLogs),
                                                        },
                                                        new SettingsButtonV2
                                                        {
                                                            Padding = new MarginPadding { Horizontal = 30 },
                                                            Text = AXPlayerStrings.ReportBugs,
                                                            TooltipText = AXPlayerStrings.ReportBugsDesc,
                                                            Action = () => host.OpenUrlExternally("https://zeromayo.featurebase.app/"),
                                                        },
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Settings Backup",
                                                            Icon = MaterialSymbols.Filled.Save,
                                                            Title = AXPlayerStrings.SettingsBackup,
                                                        },
                                                        new SettingsItemV2(settingsBackupDropdown = new SettingsBackupDropdown
                                                        {
                                                            Caption = AXPlayerStrings.SettingsBackup,
                                                            Icon = MaterialSymbols.Filled.Save,
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                        },
                                                        new SettingsButtonV2
                                                        {
                                                            Padding = new MarginPadding { Horizontal = 30 },
                                                            Text = AXPlayerStrings.BackUpSettings,
                                                            TooltipText = AXPlayerStrings.SettingsBackup,
                                                            BackgroundColour = colours.YellowDarker.Darken(0.5f),
                                                            Action = backUpSettings,
                                                        },
                                                        new SettingsButtonV2
                                                        {
                                                            Padding = new MarginPadding { Horizontal = 30 },
                                                            Text = AXPlayerStrings.RestoreSettings,
                                                            TooltipText = AXPlayerStrings.SettingsBackup,
                                                            BackgroundColour = colours.RedDarker.Darken(0.5f),
                                                            Action = confirmRestoreSettingsBackup,
                                                        },
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "General Settings",
                                                            Icon = MaterialSymbols.Filled.Cog,
                                                            Title = AXPlayerStrings.General,
                                                        },
                                                        closeButtonActionBase = new SettingsItemV2(new FormEnumDropdown<CloseButtonAction>
                                                        {
                                                            Caption = AXPlayerStrings.CloseButtonAction,
                                                            Current = closeButtonAction,
                                                            Icon = MaterialSymbols.Outlined.WindowClose,
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Bottom = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(login = new FormGoogleOAuthButton
                                                        {
                                                            Caption = AXPlayerStrings.GoogleAccount,
                                                            Text = AXPlayerStrings.SignedOut,
                                                            Icon = FontAwesomeBrands.Google,
                                                            CornerType = FormControlCornerType.None,
                                                            Action = () => {
                                                                OAuthSignInAction.Invoke();
                                                            },
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = RuntimeInfo.IsDesktop ? 0 : 4,
                                                            }
                                                        },
                                                        /*
                                                        releaseStreamSelectorButtonCore = new SettingsItemV2(releaseStreamDropdown = new FormEnumDropdown<ReleaseStream>
                                                        {
                                                            Caption = AXPlayerStrings.ReleaseStream,
                                                            Current = { Value = configReleaseStream.Value },
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        */
                                                        checkForUpdatesButtonCore = new SettingsItemV2(CheckForUpdatesButton = new FormButton
                                                        {
                                                            Caption = AXPlayerStrings.CheckUpdate,
                                                            Text = game.Version,
                                                            //ButtonIcon = MaterialSymbols.Filled.Sync,
                                                            Icon = MaterialSymbols.Filled.Sync,
                                                            Action = () => {
                                                                CheckUpdateAction.Invoke();
                                                            },
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        discordPresenceHeader = new SettingsSectionHeader
                                                        {
                                                            Name = "Discord Rich Presence",
                                                            Icon = FontAwesomeBrands.Discord,
                                                            Title = AXPlayerStrings.DiscordRichPresence,
                                                        },
                                                        discordPresenceEnabledBase = new SettingsItemV2(discordPresenceEnabledCheckbox = new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.DiscordRichPresence,
                                                            Icon = FontAwesomeBrands.Discord,
                                                            Current = discordRichPresenceEnabled,
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            Note = { BindTarget = discordNotInstalledNote },
                                                        },
                                                        discordPresenceShowTimestampsBase = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.DiscordPresenceShowTimestamps,
                                                            Icon = MaterialSymbols.Filled.Stopwatch,
                                                            Current = discordPresenceShowTimestamps,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        discordPresenceShowButtonsBase = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.DiscordPresenceShowButtons,
                                                            Icon = MaterialSymbols.Filled.Globe,
                                                            Current = discordPresenceShowButtons,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        discordPresenceActivityBase = new SettingsItemV2(new FormEnumDropdown<DiscordActivityType>
                                                        {
                                                            Caption = AXPlayerStrings.DiscordPresenceActivityType,
                                                            Current = discordPresenceActivityType,
                                                            Icon = FontAwesomeBrands.Discord,
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            },
                                                        },
                                                        discordPresenceDetailsBase = new SettingsItemV2(discordPresenceDetailsTextBox = new FormTextBox
                                                        {
                                                            Caption = AXPlayerStrings.DiscordPresenceDetails,
                                                            HintText = AXPlayerStrings.DiscordPresencePlaceholders,
                                                            PlaceholderText = DiscordPresenceContent.VIDEO_NAME_PLACEHOLDER,
                                                            Current = discordPresenceDetails,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        discordPresenceStateBase = new SettingsItemV2(discordPresenceStateTextBox = new FormTextBox
                                                        {
                                                            Caption = AXPlayerStrings.DiscordPresenceState,
                                                            HintText = AXPlayerStrings.DiscordPresencePlaceholders,
                                                            PlaceholderText = DiscordPresenceContent.CHANNEL_NAME_PLACEHOLDER,
                                                            Current = discordPresenceState,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        discordPresenceButtonLabelBase = new SettingsItemV2(discordPresenceButtonLabelTextBox = new FormTextBox
                                                        {
                                                            Caption = AXPlayerStrings.DiscordPresenceButtonLabel,
                                                            PlaceholderText = AXPlayer_DiscordRPCStrings.WatchOnYouTube,
                                                            Current = discordPresenceButtonLabel,
                                                            Icon = MaterialSymbols.Filled.Globe,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            CanBeShown = { BindTarget = discordPresenceButtonLabelCanBeShown },
                                                        },
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "UI Settings",
                                                            Icon = MaterialSymbols.Filled.WindowMaximize,
                                                            Title = AXPlayerStrings.UserInterface,
                                                        },
                                                        new SettingsItemV2(new FormEnumDropdown<Language>
                                                        {
                                                            Caption = AXPlayerStrings.Language,
                                                            Current = game.CurrentLanguage,
                                                            Icon = MaterialSymbols.Filled.Language,
                                                            AlwaysShowSearchBar = true,
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                        },
                                                        new SettingsItemV2(new FormEnumDropdown<UsernameDisplayMode>
                                                        {
                                                            Caption = AXPlayerStrings.UsernameDisplayMode,
                                                            Current = usernameDisplayMode,
                                                            Icon = MaterialSymbols.Filled.User,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Bottom = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormEnumDropdown<VideoMetadataDisplayAlignment>
                                                        {
                                                            Caption = VideoMetadataDisplayAlignmentStrings.VideoMetadataDisplayAlignmentSetting,
                                                            Current = videoMetadataDisplayAlignment,
                                                            Icon = MaterialSymbols.Filled.List,
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormEnumDropdown<OverlayColourScheme>
                                                        {
                                                            Caption = AXPlayerStrings.ColourScheme,
                                                            Current = colourSchemeBindable,
                                                            Icon = MaterialSymbols.Filled.Palette,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormEnumDropdown<UIFont>
                                                        {
                                                            Caption = AXPlayerStrings.UIFont,
                                                            Current = ui_font,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormEnumDropdown<ProfileImageShape>
                                                        {
                                                            Caption = AXPlayerStrings.ProfileImageShape,
                                                            Current = profileImageShape,
                                                            Icon = MaterialSymbols.Filled.Shapes,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.UIScaling,
                                                            Icon = MaterialSymbols.Filled.SlidersH,
                                                            TransferValueOnCommit = true,
                                                            Current = appConfig.GetBindable<float>(AXPlayerSetting.UIScale),
                                                            KeyboardStep = 0.01f,
                                                            LabelFormat = v => $@"{v:0.##}x",
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.PlayOverlaySFX,
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            Current = playOverlaySFX,
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormEnumDropdown<SFXType>
                                                        {
                                                            Caption = AXPlayerStrings.SFXType,
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            Current = overlaySFXType,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsItemV2(new FormEnumDropdown<PlayerControllerFadeStyle>
                                                        {
                                                            Caption = AXPlayerStrings.PlayerControllerFadeStyle,
                                                            Icon = MaterialSymbols.Filled.Eye,
                                                            Current = appConfig.GetBindable<PlayerControllerFadeStyle>(AXPlayerSetting.PlayerControllerFadeStyle),
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.WavySeekbar,
                                                            Icon = MaterialSymbols.Filled.SlidersH,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.WavySeekBar),
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Graphics Settings",
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            Title = AXPlayerStrings.Graphics,
                                                        },
                                                        new SettingsItemV2(new FrameSyncDropdown
                                                        {
                                                            Caption = AXPlayerStrings.FrameLimiter,
                                                            Icon = MaterialSymbols.Filled.SlidersH,
                                                            Current = frameSyncMode,
                                                            Hotkey = new Hotkey(new KeyCombination(new [] { InputKey.Control, InputKey.F7 })),
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new ThreadingModeDropdown
                                                        {
                                                            Caption = AXPlayerStrings.ThreadingMode,
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            Current = config.GetBindable<ExecutionMode>(FrameworkSetting.ExecutionMode),
                                                            Hotkey = new Hotkey(new KeyCombination(new [] { InputKey.Control, InputKey.Alt, InputKey.F7 })),
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        windowModeDropdownSettings = new SettingsItemV2(windowModeDropdown = new WindowModeDropdown
                                                        {
                                                            Caption = AXPlayerStrings.ScreenMode,
                                                            Icon = MaterialSymbols.Outlined.WindowMaximize,
                                                            Items = window?.SupportedWindowModes,
                                                            Current = windowMode,
                                                            Hotkey = new Hotkey(new KeyCombination(new [] { InputKey.F11 })),
                                                            CornerType = FormControlCornerType.Top,
                                                            DynamicCornerType = true,
                                                        })
                                                        {
                                                            CanBeShown = { Value = window?.SupportedWindowModes.Count() > 1 },
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        displayDropdownCore = new SettingsItemV2(displayDropdown = new DisplaySettingsDropdown
                                                        {
                                                            Caption = AXPlayerStrings.Display,
                                                            Icon = MaterialSymbols.Outlined.WindowMaximize,
                                                            Items = window?.Displays,
                                                            Current = currentDisplay,
                                                            CornerType = FormControlCornerType.Center,
                                                        })
                                                        {
                                                            CanBeShown = { BindTarget = displayDropdownCanBeShown }
                                                        },
                                                        resolutionFullscreenDropdownCore = new SettingsItemV2(resolutionFullscreenDropdown = new ResolutionSettingsDropdown
                                                        {
                                                            Caption = AXPlayerStrings.ScreenResolution,
                                                            Icon = MaterialSymbols.Outlined.WindowMaximize,
                                                            ItemSource = resolutionsFullscreen,
                                                            Current = sizeFullscreen,
                                                            CornerType = FormControlCornerType.Center,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                            CanBeShown = { BindTarget = resolutionFullscreenCanBeShown }
                                                        },
                                                        resolutionWindowedDropdownCore = new SettingsItemV2(resolutionWindowedDropdown = new ResolutionSettingsDropdown
                                                        {
                                                            Caption = AXPlayerStrings.ScreenResolution,
                                                            Icon = MaterialSymbols.Outlined.WindowMaximize,
                                                            ItemSource = resolutionsWindowed,
                                                            Current = windowedResolution,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                            CanBeShown = { BindTarget = resolutionWindowedCanBeShown }
                                                        },
                                                        safeAreaConsiderationsBase = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ShrinkGameToSafeArea,
                                                            Icon = MaterialSymbols.Outlined.WindowMaximize,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.SafeAreaConsiderations),
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        minimiseOnFocusLossCheckboxCore = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.MinimiseOnFocusLoss,
                                                            Icon = MaterialSymbols.Outlined.WindowMinimize,
                                                            Current = config.GetBindable<bool>(FrameworkSetting.MinimiseOnFocusLossInFullscreen),
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new RendererSettingsDropdown
                                                        {
                                                            Caption = AXPlayerStrings.Renderer,
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            Current = renderer,
                                                            Items = host.GetPreferredRenderersForCurrentPlatform().Order()
                                                            #pragma warning disable CS0612 // Type or member is obsolete
                                                            .Where(t => t != RendererType.Vulkan && t != RendererType.OpenGLLegacy),
                                                            #pragma warning restore CS0612 // Type or member is obsolete
                                                            CornerType = RuntimeInfo.OS == RuntimeInfo.Platform.Windows ? FormControlCornerType.Top : FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        reflexSettingBase = new SettingsItemV2(reflexSetting = new ReflexDropdown
                                                        {
                                                            Caption = "NVIDIA Reflex",
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            Current = reflexMode,
                                                            HintText = AXPlayerStrings.ReflexHint,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            Note = { BindTarget = reflexNotice },
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.EnableAdvancedBlurs,
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.AdvancedBlurEnabled),
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ShowFPS,
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            Current = fpsDisplay,
                                                            Hotkey = new Hotkey(GlobalAction.ToggleFPSDisplay),
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(ScreenScaling = new FormEnumDropdown<ScalingMode>
                                                        {
                                                            Caption = AXPlayerStrings.ScreenScaling,
                                                            Icon = MaterialSymbols.Filled.WindowMaximize,
                                                            Current = appConfig.GetBindable<ScalingMode>(AXPlayerSetting.Scaling),
                                                            Hotkey = new Hotkey(GlobalAction.CycleScalingMode),
                                                            CornerType = FormControlCornerType.None,
                                                            DynamicCornerType = true,
                                                        })
                                                        {
                                                            Keywords = new[] { "scale", "letterbox" },
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        scalingSettings = new FillFlowContainer<SettingsItemV2>
                                                        {
                                                            Direction = FillDirection.Vertical,
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Masking = true,
                                                            Spacing = new Vector2(0, 2),
                                                            Children = new[]
                                                            {
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.HorizontalPosition,
                                                                    Current = scalingPositionX,
                                                                    Icon = MaterialSymbols.Filled.RulerHorizontal,
                                                                    KeyboardStep = 0.01f,
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                })
                                                                {
                                                                    Keywords = new[] { "screen", "scaling" },
                                                                },
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.VerticalPosition,
                                                                    Current = scalingPositionY,
                                                                    Icon = MaterialSymbols.Filled.RulerVertical,
                                                                    KeyboardStep = 0.01f,
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                })
                                                                {
                                                                    Keywords = new[] { "screen", "scaling" },
                                                                },
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.HorizontalScale,
                                                                    Icon = MaterialSymbols.Filled.RulerHorizontal,
                                                                    Current = scalingSizeX,
                                                                    KeyboardStep = 0.01f,
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                })
                                                                {
                                                                    Keywords = new[] { "screen", "scaling" },
                                                                },
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.VerticalScale,
                                                                    Icon = MaterialSymbols.Filled.RulerVertical,
                                                                    Current = scalingSizeY,
                                                                    KeyboardStep = 0.01f,
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                })
                                                                {
                                                                    Keywords = new[] { "screen", "scaling" },
                                                                },
                                                                new SettingsItemV2(dimSlider = new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.ThumbnailDim,
                                                                    Icon = MaterialSymbols.Outlined.Sun,
                                                                    Current = scalingBackgroundDim,
                                                                    KeyboardStep = 0.01f,
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Bottom,
                                                                })
                                                            }
                                                        },
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Screenshot Settings",
                                                            Icon = MaterialSymbols.Filled.Camera,
                                                            Title = AXPlayerStrings.Screenshot,
                                                        },
                                                        new SettingsItemV2(screenshotOptionsDropdown = new FormEnumDropdown<Config.ScreenshotFormat>
                                                        {
                                                            Caption = AXPlayerStrings.ScreenshotFormat,
                                                            Icon = MaterialSymbols.Filled.WindowMaximize,
                                                            Current = screenshotFormat,
                                                            CornerType = FormControlCornerType.Top,
                                                            DynamicCornerType = true,
                                                        }),
                                                        screenshotOptions = new FillFlowContainer
                                                        {
                                                            Direction = FillDirection.Vertical,
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Masking = true,
                                                            Spacing = new Vector2(0, 2),
                                                            Children = new Drawable[]
                                                            {
                                                                new SettingsItemV2(new FormSliderBar<int>
                                                                {
                                                                    Caption = AXPlayerStrings.ScreenshotQuality,
                                                                    Icon = MaterialSymbols.Filled.SlidersH,
                                                                    Current = appConfig.GetBindable<int>(AXPlayerSetting.ScreenshotQuality),
                                                                    LabelFormat = value => $"{value}%",
                                                                    CornerType = FormControlCornerType.Bottom,
                                                                }),
                                                            }
                                                        },
                                                        new SettingsItemV2(screenshotUIVisibleOption = new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ShowCursorInScreenshots,
                                                            Icon = MaterialSymbols.Filled.WindowMaximize,
                                                            Current = screenshotUIVisible,
                                                            CornerType = FormControlCornerType.Top,
                                                            DynamicCornerType = true,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        screenshotUIOptions = new FillFlowContainer
                                                        {
                                                            Direction = FillDirection.Vertical,
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Masking = true,
                                                            Spacing = new Vector2(0, 2),
                                                            Children = new Drawable[]
                                                            {
                                                                new SettingsItemV2(new FormCheckBox
                                                                {
                                                                    Caption = AXPlayerStrings.ShowLiveChatsInScreenshots,
                                                                    Icon = MaterialSymbols.Filled.CommentAlt,
                                                                    Current = appConfig.GetBindable<bool>(AXPlayerSetting.ScreenshotCaptureLiveChat),
                                                                    CornerType = FormControlCornerType.Bottom,
                                                                }),
                                                            }
                                                        },
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Video Settings",
                                                            Icon = MaterialSymbols.Filled.Video,
                                                            Title = AXPlayerStrings.Video,
                                                        },
                                                        new SettingsItemV2(new FormEnumDropdown<AspectRatioMethod>
                                                        {
                                                            Caption = AXPlayerStrings.AspectRatioMethod,
                                                            Icon = MaterialSymbols.Filled.WindowMaximize,
                                                            Current = aspectRatioMethod,
                                                            Hotkey = new Hotkey(GlobalAction.CycleAspectRatio),
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<double>
                                                        {
                                                            Caption = AXPlayerStrings.VideoDimLevel,
                                                            Icon = MaterialSymbols.Outlined.Sun,
                                                            Current = appConfig.GetBindable<double>(AXPlayerSetting.VideoDimLevel),
                                                            DisplayAsPercentage = true,
                                                            KeyboardStep = 0.05f,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(hwAccelCheckbox = new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.UseHardwareAcceleration,
                                                            Icon = MaterialSymbols.Filled.Bolt,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            Note = { BindTarget = hwAccelNote },
                                                        },
                                                        VideoQualitySettingsCore = new SettingsItemV2(VideoQualitySettings = new YouTubeQualityDropdown
                                                        {
                                                            Caption = AXPlayerStrings.VideoQuality,
                                                            Icon = MaterialSymbols.Filled.Video,
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        AudioQualitySettingsCore = new SettingsItemV2(AudioQualitySettings = new YouTubeAudioStreamDropdown
                                                        {
                                                            Caption = AXPlayerStrings.AudioTracks,
                                                            Icon = MaterialSymbols.Filled.FileAudio,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                        },
                                                        ShowVideoMetadataOnWindowTitleOptionBase = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ShowVideoMetadataOnWindowTitle,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            Current = showVideoMetadataOnWindowTitle,
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        showVersionOnWindowTitleOptionBase = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ShowVersionOnWindowTitle,
                                                            Icon = MaterialSymbols.Filled.InfoCircle,
                                                            Current = showVersionOnWindowTitle,
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ResetPlaybackSpeedWhenLoadingAVideo,
                                                            Icon = MaterialSymbols.Filled.TachometerAlt,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.ResetPlaybackSpeedWhenLoadingAVideo),
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.NiconicoComments,
                                                            Icon = MaterialSymbols.Filled.CommentAlt,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.NiconicoComments),
                                                            CornerType = FormControlCornerType.Top,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.NiconicoCommentsUseCaptionFont,
                                                            Icon = MaterialSymbols.Filled.ClosedCaptioning,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.NiconicoCommentsUseCaptionFont),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormColourPicker
                                                        {
                                                            Caption = AXPlayerStrings.NiconicoCommentsTextColour,
                                                            Icon = MaterialSymbols.Filled.Palette,
                                                            Current = appConfig.GetBindable<Colour4>(AXPlayerSetting.NiconicoCommentsTextColour),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormColourPicker
                                                        {
                                                            Caption = AXPlayerStrings.NiconicoCommentsOutlineColour,
                                                            Icon = MaterialSymbols.Filled.Palette,
                                                            Current = appConfig.GetBindable<Colour4>(AXPlayerSetting.NiconicoCommentsOutlineColour),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<int>
                                                        {
                                                            Caption = AXPlayerStrings.NiconicoCommentsFontSize,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            Current = appConfig.GetBindable<int>(AXPlayerSetting.NiconicoCommentsFontSize),
                                                            KeyboardStep = 1,
                                                            LabelFormat = value => $"{value}px",
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.NiconicoCommentsFade,
                                                            Icon = MaterialSymbols.Filled.Eye,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.NiconicoCommentsFade),
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Bottom = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.SmoothPlaybackSpeed,
                                                            Icon = MaterialSymbols.Filled.TachometerAlt,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.SmoothPlaybackSpeed),
                                                            CornerType = FormControlCornerType.None,
                                                            Hotkey = new Hotkey(GlobalAction.ToggleSmoothPlaybackSpeed)
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "SponsorBlock Settings",
                                                            Icon = MaterialSymbols.Filled.FastForward,
                                                            Title = AXPlayerStrings.SponsorBlock,
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.SponsorBlockEnabled,
                                                            HintText = AXPlayerStrings.SponsorBlockEnabledDescription,
                                                            Icon = MaterialSymbols.Filled.FastForward,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.SponsorBlockEnabled),
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.SponsorBlockAutoSkip,
                                                            HintText = AXPlayerStrings.SponsorBlockAutoSkipDescription,
                                                            Icon = MaterialSymbols.Filled.FastForward,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.SponsorBlockAutoSkip),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.SponsorBlockNotifyOnSkip,
                                                            HintText = AXPlayerStrings.SponsorBlockNotifyOnSkipDescription,
                                                            Icon = MaterialSymbols.Filled.InfoCircle,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.SponsorBlockNotifyOnSkip),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.SponsorBlockUnMuteMutedSegments,
                                                            Icon = MaterialSymbols.Filled.VolumeMute,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.SponsorBlockUnMuteMutedSegments),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(sponsorBlockCategoryCheckboxes = new SponsorBlockCategoryCheckboxes
                                                        {
                                                            Caption = AXPlayerStrings.SponsorBlockCategories,
                                                            Icon = MaterialSymbols.Filled.List,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "DeArrow Settings",
                                                            Icon = MaterialSymbols.Filled.FastForward,
                                                            Title = AXPlayerStrings.DeArrow,
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.DeArrowEnabled,
                                                            HintText = AXPlayerStrings.DeArrowEnabledDescription,
                                                            Icon = MaterialSymbols.Filled.InfoCircle,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.DeArrowEnabled),
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormEnumDropdown<DeArrowTitleCasingMode>
                                                        {
                                                            Caption = AXPlayerStrings.DeArrowTitleCasing,
                                                            HintText = AXPlayerStrings.DeArrowTitleCasingDescription,
                                                            Icon = MaterialSymbols.Filled.Title,
                                                            Current = appConfig.GetBindable<DeArrowTitleCasingMode>(AXPlayerSetting.DeArrowTitleCasing),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.DeArrowFilmstripThumbnails,
                                                            HintText = AXPlayerStrings.DeArrowFilmstripThumbnailsDescription,
                                                            Icon = MaterialSymbols.Filled.Image,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.DeArrowFilmstripThumbnails),
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Custom Mix Settings",
                                                            Icon = MaterialSymbols.Filled.ExchangeAlt,
                                                            Title = AXPlayerStrings.CustomMix,
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.CustomMix,
                                                            Icon = MaterialSymbols.Filled.ExchangeAlt,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.CustomMixEnabled),
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.CustomMixSilenceTrim,
                                                            Icon = MaterialSymbols.Filled.ExchangeAlt,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.CustomMixSilenceTrim),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.CustomMixDefaultDuration,
                                                            Icon = MaterialSymbols.Filled.ExchangeAlt,
                                                            Current = appConfig.GetBindable<float>(AXPlayerSetting.CustomMixDefaultDuration),
                                                            KeyboardStep = (float)CustomMixBars.SECONDS_PER_BAR,
                                                            LabelFormat = value => AXPlayerStrings.CustomMixBars((int)CustomMixBars.FromSeconds(value)),
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "VFX Settings",
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Title = AXPlayerStrings.VisualEffects,
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.CRTVideoEffect,
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.VideoCRTEffectEnabled),
                                                            CornerType = FormControlCornerType.None,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.FiftiesTvEffect,
                                                            Icon = MaterialSymbols.Filled.Video,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.VideoFiftiesTvEffectEnabled),
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(eightiesTvEffectToggle = new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.EightiesTvEffect,
                                                            Icon = MaterialSymbols.Filled.Video,
                                                            Current = videoRetroTvEffectEnabled,
                                                            CornerType = FormControlCornerType.None,
                                                            DynamicCornerType = true
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        eightiesTvEffectOptions = new FillFlowContainer
                                                        {
                                                            Direction = FillDirection.Vertical,
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Masking = true,
                                                            Spacing = new Vector2(0, 2),
                                                            Children = new Drawable[]
                                                            {
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.EightiesTvIntensity,
                                                                    Icon = MaterialSymbols.Filled.Sun,
                                                                    Current = appConfig.GetBindable<float>(AXPlayerSetting.VideoRetroTvIntensity),
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                }),
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.EightiesTvCurvature,
                                                                    Icon = MaterialSymbols.Filled.Palette,
                                                                    Current = appConfig.GetBindable<float>(AXPlayerSetting.VideoRetroTvCurvature),
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                }),
                                                                new SettingsItemV2(new FormSliderBar<float>
                                                                {
                                                                    Caption = AXPlayerStrings.EightiesTvNoise,
                                                                    Icon = MaterialSymbols.Filled.SlidersH,
                                                                    Current = appConfig.GetBindable<float>(AXPlayerSetting.VideoRetroTvNoise),
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Bottom,
                                                                })
                                                                {
                                                                    Margin = new MarginPadding
                                                                    {
                                                                        Bottom = 4,
                                                                    }
                                                                },
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.VideoBloomLevel,
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Current = appConfig.GetBindable<float>(AXPlayerSetting.VideoBloomLevel),
                                                            DisplayAsPercentage = true,
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.ChromaticAberration,
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Current = appConfig.GetBindable<float>(AXPlayerSetting.ChromaticAberrationStrength),
                                                            DisplayAsPercentage = true,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.VideoGrayscaleLevel,
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Current = appConfig.GetBindable<float>(AXPlayerSetting.VideoGrayscaleLevel),
                                                            DisplayAsPercentage = true,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.VideoHueShift,
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Current = appConfig.GetBindable<float>(AXPlayerSetting.VideoHueShift),
                                                            KeyboardStep = 1,
                                                            LabelFormat = value => $"{value:N0}°",
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "CC Settings",
                                                            Icon = MaterialSymbols.Filled.ClosedCaptioning,
                                                            Title = AXPlayerStrings.ClosedCaptions,
                                                        },
                                                        new SettingsFilterableContainer
                                                        {
                                                            Padding = new MarginPadding { Horizontal = 30 },
                                                            RelativeSizeAxes = Axes.X,
                                                            Height = 150,
                                                            Child = new ClosedCaptionPreview
                                                            {
                                                                RelativeSizeAxes = Axes.X,
                                                                Height = 150,
                                                            },
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ClosedCaptions,
                                                            Icon = MaterialSymbols.Filled.ClosedCaptioning,
                                                            Current = captionEnabled,
                                                            Hotkey = new Hotkey(GlobalAction.CycleCaptionLanguage),
                                                            CornerType = RuntimeInfo.IsDesktop ? FormControlCornerType.Top : FormControlCornerType.None,
                                                        }),
                                                        advancedSubtitlesBase = new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.AdvancedSubtitleStyle,
                                                            Icon = MaterialSymbols.Filled.ClosedCaptioning,
                                                            Current = advancedSubtitles,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        })
                                                        {
                                                            Note = { BindTarget = srv3Notice },
                                                        },
                                                        CaptionLangOptions = new SettingsItemV2(CaptionLangDropdown = new YouTubeI18nLangDropdown
                                                        {
                                                            Caption = AXPlayerStrings.CaptionLanguage,
                                                            Icon = MaterialSymbols.Filled.Language,
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            ShowRevertToDefaultButton = false,
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormEnumFontDropdown<CaptionFonts>
                                                        {
                                                            Caption = AXPlayerStrings.CaptionFont,
                                                            Current = caption_font,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            CornerType = RuntimeInfo.IsDesktop ? FormControlCornerType.Top : FormControlCornerType.None,
                                                        })
                                                        {
                                                            Margin = new MarginPadding
                                                            {
                                                                Top = 4,
                                                            }
                                                        },
                                                        customCaptionFontsToggleBase = new SettingsItemV2(customCaptionFontsToggle = new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.CustomCaptionFontEnabled,
                                                            Icon = MaterialSymbols.Filled.Font,
                                                            Current = customCaptionFonts.Enabled,
                                                            CornerType = FormControlCornerType.Center,
                                                            DynamicCornerType = true,
                                                        }),
                                                        customCaptionFontsOptions = new FillFlowContainer
                                                        {
                                                            Direction = FillDirection.Vertical,
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Masking = true,
                                                            Spacing = new Vector2(0, 2),
                                                            Children = new Drawable[]
                                                            {
                                                                customCaptionFontItem = new SettingsItemV2(customCaptionFontDropdown = new FormDropdown<string>
                                                                {
                                                                    Caption = AXPlayerStrings.CustomCaptionFont,
                                                                    Icon = MaterialSymbols.Filled.Font,
                                                                    Current = customCaptionFonts.SelectedFont,
                                                                    Items = customCaptionFonts.AvailableFonts,
                                                                    CornerType = FormControlCornerType.Center,
                                                                })
                                                                {
                                                                    ShowRevertToDefaultButton = false,
                                                                },
                                                                new SettingsItemV2(new FormButton
                                                                {
                                                                    Caption = AXPlayerStrings.CustomCaptionFontFolder,
                                                                    Icon = MaterialSymbols.Filled.Folder,
                                                                    Text = customCaptionFonts.FolderPath,
                                                                    ButtonText = AXPlayerStrings.OpenInFileExplorer,
                                                                    CornerType = FormControlCornerType.Center,
                                                                    Action = () => customCaptionFonts.OpenFolder(),
                                                                })
                                                                {
                                                                    ShowRevertToDefaultButton = false,
                                                                },
                                                                new SettingsItemV2(new FormButton
                                                                {
                                                                    Caption = AXPlayerStrings.RefreshCustomCaptionFonts,
                                                                    Icon = MaterialSymbols.Filled.SyncAlt,
                                                                    Text = AXPlayerStrings.RefreshCustomCaptionFontsDescription,
                                                                    ButtonText = AXPlayerStrings.Refresh,
                                                                    CornerType = FormControlCornerType.Bottom,
                                                                    Action = refreshCustomCaptionFonts,
                                                                })
                                                                {
                                                                    ShowRevertToDefaultButton = false,
                                                                    Margin = new MarginPadding
                                                                    {
                                                                        Bottom = 4,
                                                                    }
                                                                },
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormSliderBar<float>
                                                        {
                                                            Caption = AXPlayerStrings.CaptionBGOpacity,
                                                            Icon = MaterialSymbols.Filled.Sun,
                                                            Current = captionBGOpacity,
                                                            DisplayAsPercentage = true,
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormColourPicker
                                                        {
                                                            Caption = AXPlayerStrings.CaptionBGColour,
                                                            Current = appConfig.GetBindable<Colour4>(AXPlayerSetting.CaptionBGColor),
                                                            Icon = MaterialSymbols.Filled.Palette,
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormSliderBar<int>
                                                        {
                                                            Caption = AXPlayerStrings.CaptionCornerRadius,
                                                            Icon = MaterialSymbols.Filled.SlidersH,
                                                            Current = appConfig.GetBindable<int>(AXPlayerSetting.CaptionCornerRadius),
                                                            KeyboardStep = 1,
                                                            LabelFormat = value => $"{value}px",
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ClosedCaptionsBackdropBlur,
                                                            Icon = MaterialSymbols.Filled.ClosedCaptioning,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.ClosedCaptionsBackdropBlur),
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Audio Settings",
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            Title = AXPlayerStrings.Audio,
                                                        },
                                                        new SettingsItemV2(audioDeviceDropdown = new AudioDeviceDropdown
                                                        {
                                                            Caption = AXPlayerStrings.OutputDevice,
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            CornerType = FormControlCornerType.None,
                                                        })
                                                        {
                                                            Note = { BindTarget = alsaExclusiveDeviceNote },
                                                            Margin = new MarginPadding
                                                            {
                                                                Bottom = 4,
                                                            }
                                                        },
                                                        wasapiExperimentalItem = new SettingsItemV2(wasapiExperimental = new LegacyAudioCheckbox())
                                                        {
                                                            Keywords = new[] { "wasapi", "latency", "exclusive", "legacy", "experimental" },
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.AdjustPitchOnSpeedChange,
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            Current = adjustPitch,
                                                            Hotkey = new Hotkey(GlobalAction.ToggleAdjustPitchOnSpeedChange),
                                                            CornerType = RuntimeInfo.OS == RuntimeInfo.Platform.Windows ? FormControlCornerType.Bottom : FormControlCornerType.None,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            Title = AXPlayerStrings.Volume,
                                                        },
                                                        volumeOptions = new FillFlowContainer
                                                        {
                                                            Direction = FillDirection.Vertical,
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Masking = true,
                                                            Spacing = new Vector2(0, 2),
                                                            Children = new Drawable[]
                                                            {
                                                                new SettingsItemV2(new FormSliderBar<double>
                                                                {
                                                                    Caption = AXPlayerStrings.MasterVolume,
                                                                    Icon = MaterialSymbols.Filled.VolumeUp,
                                                                    Current = config.GetBindable<double>(FrameworkSetting.VolumeUniversal),
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Top,
                                                                }),
                                                                new SettingsItemV2(new FormSliderBar<double>
                                                                {
                                                                    Caption = AXPlayerStrings.VideoVolume,
                                                                    Icon = MaterialSymbols.Filled.VolumeUp,
                                                                    Current = videoVolume,
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Center,
                                                                }),
                                                                new SettingsItemV2(new FormSliderBar<double>
                                                                {
                                                                    Caption = AXPlayerStrings.SFXVolume,
                                                                    Icon = MaterialSymbols.Filled.VolumeUp,
                                                                    Current = config.GetBindable<double>(FrameworkSetting.VolumeEffect),
                                                                    DisplayAsPercentage = true,
                                                                    CornerType = FormControlCornerType.Bottom,
                                                                })
                                                                {
                                                                    Margin = new MarginPadding
                                                                    {
                                                                        Bottom = 4,
                                                                    }
                                                                },
                                                            }
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.AudioNormalization,
                                                            Icon = MaterialSymbols.Filled.VolumeUp,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.AudioNormalization),
                                                            CornerType = FormControlCornerType.None,
                                                        }),
                                                        new SettingsSectionHeader
                                                        {
                                                            Name = "Debug Settings",
                                                            Icon = MaterialSymbols.Filled.Bug,
                                                            Title = AXPlayerStrings.Debug,
                                                        },
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.ShowLogOverlay,
                                                            Icon = MaterialSymbols.Filled.Bug,
                                                            Current = config.GetBindable<bool>(FrameworkSetting.ShowLogOverlay),
                                                            Hotkey = new Hotkey(new KeyCombination(new [] { InputKey.Control, InputKey.F10 })),
                                                            CornerType = FormControlCornerType.Top,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.InnertubeDumpToggle,
                                                            HintText = AXPlayerStrings.InnertubeDumpToggleDesc,
                                                            Icon = MaterialSymbols.Filled.Bug,
                                                            Current = appConfig.GetBindable<bool>(AXPlayerSetting.InnertubeDumpEnabled),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(new FormCheckBox
                                                        {
                                                            Caption = AXPlayerStrings.BypassFTBRenderPass,
                                                            Icon = MaterialSymbols.Filled.Bug,
                                                            Current = debugConfig.GetBindable<bool>(DebugSetting.BypassFrontToBackPass),
                                                            CornerType = FormControlCornerType.Center,
                                                        }),
                                                        new SettingsItemV2(latencyModeDropdown = new FormEnumDropdown<GCLatencyMode>
                                                        {
                                                            Caption = AXPlayerStrings.GC_Mode,
                                                            Icon = MaterialSymbols.Filled.Bug,
                                                            CornerType = FormControlCornerType.Bottom,
                                                        }),
                                                        new SettingsButtonV2
                                                        {
                                                            Text = AXPlayerStrings.ClearAllCaches,
                                                            Padding = new MarginPadding { Horizontal = 30 },
                                                            Action = () =>
                                                            {
                                                                host.Collect();

                                                                // host.Collect() uses GCCollectionMode.Optimized, but we should be as aggressive as possible here.
                                                                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
                                                            }
                                                        },
                                                        new SettingsFilterableContainer
                                                        {
                                                            Name = "App Info",
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Anchor = Anchor.TopCentre,
                                                            Origin = Anchor.TopCentre,
                                                            Direction = FillDirection.Horizontal,
                                                            Margin = new MarginPadding { Top = 12 },
                                                            Children = new Drawable[]
                                                            {
                                                                new Container
                                                                {
                                                                    AutoSizeAxes = Axes.Both,
                                                                    Anchor = Anchor.Centre,
                                                                    Origin = Anchor.Centre,
                                                                    Child = new Container
                                                                    {
                                                                        AutoSizeAxes = Axes.Both,
                                                                        Anchor = Anchor.Centre,
                                                                        Origin = Anchor.Centre,
                                                                        Child = new Sprite
                                                                        {
                                                                            Width = 100,
                                                                            Height = 100,
                                                                            Texture = textures.Get(@"PrismPlayer-Icon"),
                                                                            FillMode = FillMode.Fit,
                                                                        }
                                                                    },
                                                                },
                                                                new FillFlowContainer
                                                                {
                                                                    AutoSizeAxes = Axes.Both,
                                                                    Direction = FillDirection.Vertical,
                                                                    Anchor = Anchor.Centre,
                                                                    Origin = Anchor.Centre,
                                                                    Children = new Drawable[]
                                                                    {
                                                                        new ProjectYomiTextFlowContainer(f => f.Font = PrismPlayerApp.DefaultFont.With(size: 30, weight: "ExtraBold"))
                                                                        {
                                                                            AutoSizeAxes = Axes.Both,
                                                                            Text = "Prism Player",
                                                                            TextAnchor = Anchor.Centre,
                                                                            Colour = overlayColourProvider.Content2,
                                                                        },
                                                                        gameVersion = new LinkFlowContainer(f =>
                                                                        {
                                                                            f.Font = PrismPlayerApp.DefaultFont.With(size: 15);
                                                                            f.Colour = overlayColourProvider.Content2;
                                                                        })
                                                                        {
                                                                            Margin = new MarginPadding { Top = 4 },
                                                                            AutoSizeAxes = Axes.Both,
                                                                        },
                                                                        madeByText = new LinkFlowContainer(f =>
                                                                        {
                                                                            f.Font = PrismPlayerApp.DefaultFont.With(size: 15);
                                                                            f.Colour = overlayColourProvider.Content2;
                                                                        })
                                                                        {
                                                                            Margin = new MarginPadding { Top = 4 },
                                                                            AutoSizeAxes = Axes.Both,
                                                                        },
                                                                    },
                                                                },
                                                            }
                                                        },
                                                        new SettingsFilterableContainer
                                                        {
                                                            RelativeSizeAxes = Axes.X,
                                                            AutoSizeAxes = Axes.Y,
                                                            Padding = new MarginPadding { Horizontal = 30, Vertical = 12 },
                                                            Child = dislikeCounterCredits = new LinkFlowContainer(f =>
                                                            {
                                                                f.Font = PrismPlayerApp.DefaultFont.With(size: 15);
                                                                f.Colour = overlayColourProvider.Content2;
                                                            })
                                                            {
                                                                RelativeSizeAxes = Axes.X,
                                                                AutoSizeAxes = Axes.Y,
                                                                TextAnchor = Anchor.Centre,
                                                            },
                                                        },
                                                    }
                                                }
                                            }
                                        }
                                    }
                                },
                                new Box
                                {
                                    Name = "masking of overlay",
                                    RelativeSizeAxes = Axes.X,
                                    Colour = ColourInfo.GradientVertical(overlayColourProvider.Background5, overlayColourProvider.Background5.Opacity(0)),
                                    Height = 76,
                                },
                                new OverlayTitleContainer
                                {
                                    Origin = Anchor.TopCentre,
                                    Anchor = Anchor.TopCentre,
                                    Text = AXPlayerStrings.Settings,
                                    Icon = MaterialSymbols.Filled.Cog,
                                    Margin = new MarginPadding(16),
                                },
                                settingsSearchTextBox = new ProjectYomiSearchTextBox
                                {
                                    Name = "Settings search",
                                    Anchor = Anchor.TopLeft,
                                    Origin = Anchor.TopLeft,
                                    RelativeSizeAxes = Axes.X,
                                    Width = 0.87f,
                                    Height = 38,
                                    Margin = new MarginPadding { Left = 10, Right = 48, Top = 12 },
                                    PlaceholderText = AXPlayerStrings.SearchSettings,
                                },
                                noMatchingSettingsText = new ProjectYomiSpriteText
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Text = AXPlayerStrings.NoMatchingSettings,
                                    Font = PrismPlayerApp.DefaultFont.With(size: 18),
                                    Colour = overlayColourProvider.Content2,
                                    Margin = new MarginPadding { Top = 116 },
                                    Alpha = 0,
                                },
                                new Box
                                {
                                    Name = "masking of overlay",
                                    RelativeSizeAxes = Axes.X,
                                    Anchor = Anchor.BottomCentre,
                                    Origin = Anchor.BottomCentre,
                                    Colour = ColourInfo.GradientVertical(overlayColourProvider.Background5.Opacity(0), overlayColourProvider.Background5),
                                    Height = 76,
                                },
                                searchButton = new IconButton
                                {
                                    Name = "Search settings",
                                    Enabled = { Value = true },
                                    Origin = Anchor.TopLeft,
                                    Anchor = Anchor.TopLeft,
                                    Size = new Vector2(35, 35),
                                    IconScale = new Vector2(0.8f),
                                    Margin = new MarginPadding(14),
                                    Icon = MaterialSymbols.Filled.Search,
                                    TooltipText = AXPlayerStrings.Search,
                                    BackgroundColour = overlayColourProvider.Background4,
                                    Action = toggleSettingsSearch,
                                },
                                new IconButton
                                {
                                    Enabled = { Value = true },
                                    Origin = Anchor.TopRight,
                                    Anchor = Anchor.TopRight,
                                    Size = new Vector2(35, 35),
                                    IconScale = new Vector2(0.8f),
                                    Margin = new MarginPadding(14),
                                    Icon = MaterialSymbols.Filled.Times,
                                    BackgroundColour = overlayColourProvider.Background4,
                                    Action = () =>
                                    {
                                        CloseOverlayAction.Invoke();
                                    }
                                },
                                settingsTabBar = new AXPlayerSettingsTabBar
                                {
                                    Origin = Anchor.BottomCentre,
                                    Anchor = Anchor.BottomCentre,
                                    Margin = new MarginPadding()
                                    {
                                        Horizontal = 16,
                                        Vertical = 10,
                                    },
                                }
                    }
                }
            };

            settingsSearchExpanded = false;
            settingsSearchTextBox.Hide();

            screenshotUIVisible.BindValueChanged(_ =>
            {
                screenshotUIOptions.ClearTransforms();
                screenshotUIOptions.AutoSizeDuration = 400;
                screenshotUIOptions.AutoSizeEasing = Easing.OutQuint;

                updateScreenshotOptionsVisibility();
            }, true);

            videoRetroTvEffectEnabled.BindValueChanged(_ =>
            {
                eightiesTvEffectOptions.ClearTransforms();
                eightiesTvEffectOptions.AutoSizeDuration = 400;
                eightiesTvEffectOptions.AutoSizeEasing = Easing.OutQuint;

                updateEightiesTvEffectOptionsVisibility();
            }, true);

            customCaptionFonts.Enabled.BindValueChanged(enabled =>
            {
                customCaptionFontsOptions.ClearTransforms();
                customCaptionFontsOptions.AutoSizeDuration = 400;
                customCaptionFontsOptions.AutoSizeEasing = Easing.OutQuint;

                updateCustomCaptionFontsOptionsVisibility();

                if (enabled.NewValue == true)
                    refreshCustomCaptionFonts();
            }, true);

            if (RuntimeInfo.OS != RuntimeInfo.Platform.Windows)
            {
                wasapiExperimentalItem.Hide();
            }

            //releaseStreamDropdown.Current.BindValueChanged(releaseStreamChanged);

            wasapiExperimental.Current.ValueChanged += _ => onAudioDeviceChanged(string.Empty);

            VideoQualitySettingsCore.Hide();
            AudioQualitySettingsCore.Hide();
            CaptionLangOptions.Hide();

            customCaptionFonts.Enabled.BindValueChanged(_ => updateCustomCaptionFontState(), true);
            customCaptionFonts.AvailableFontsChanged += updateCustomCaptionFontState;

            dislikeCounterCredits.AddLink(AXPlayerStrings.DislikeCounterCredits_v2, "https://returnyoutubedislike.com/");

            if (game.IsDeployedBuild)
            {
                gameVersion.AddLink(AXPlayerStrings.VersionWithOSName(game.Version, RuntimeInfo.OS.ToString()), $"https://github.com/ZeroMayo/Prism-Player/releases/{game.Version}", tooltipText: AXPlayerStrings.ViewChangelog(game.Version));
            }
            else
            {
                gameVersion.AddText(AXPlayerStrings.VersionWithOSName(game.Version, RuntimeInfo.OS.ToString()));
            }

            madeByText.AddLink(AXPlayerStrings.MadeByText("ZeroMayo"), "https://github.com/ZeroMayo/", AXPlayerStrings.ViewGitHubProfile);

            screenshotFormat.BindValueChanged(_ =>
            {
                screenshotOptions.ClearTransforms();
                screenshotOptions.AutoSizeDuration = 400;
                screenshotOptions.AutoSizeEasing = Easing.OutQuint;

                updateScreenshotOptionsVisibility();
            }, true);

            if (!RuntimeInfo.IsDesktop)
            {
                discordPresenceHeader.Hide();
                discordPresenceEnabledBase.Hide();
                discordPresenceShowTimestampsBase.Hide();
                discordPresenceShowButtonsBase.Hide();
                discordPresenceActivityBase.Hide();
                discordPresenceDetailsBase.Hide();
                discordPresenceStateBase.Hide();
                discordPresenceButtonLabelBase.Hide();

                customCaptionFontsToggleBase.Hide();
                advancedSubtitlesBase.Hide();
                ShowVideoMetadataOnWindowTitleOptionBase.Hide();
                showVersionOnWindowTitleOptionBase.Hide();
                closeButtonActionBase.Hide();
            }

            if (host.Window?.SafeAreaPadding.Value.Total == Vector2.Zero)
                safeAreaConsiderationsBase.Hide();

            updateInfomationText.BindValueChanged(text =>
            {
                //Schedule(() => CheckForUpdatesButton.Text = text.NewValue);
            });

            updateButtonEnabled.BindValueChanged(enabled =>
            {
                //Schedule(() => CheckForUpdatesButton.Enabled.Value = enabled.NewValue);
            });

            hwAccelCheckbox.Current.Default = hardwareVideoDecoder.Default != HardwareVideoDecoder.None;
            hwAccelCheckbox.Current.Value = hardwareVideoDecoder.Value != HardwareVideoDecoder.None;

            hwAccelCheckbox.Current.BindValueChanged(val =>
            {
                hwAccelNote.Value = val.NewValue ? new SettingsNote.Data(AXPlayerStrings.HardwareAccelerationEnabledNote, SettingsNote.Type.Informational) : null;
                hardwareVideoDecoder.Value = val.NewValue ? HardwareVideoDecoder.Any : HardwareVideoDecoder.None;
            }, true);

            scalingMode.BindValueChanged(_ =>
            {
                scalingSettings.ClearTransforms();
                scalingSettings.AutoSizeDuration = 400;
                scalingSettings.AutoSizeEasing = Easing.OutQuint;

                updateScalingModeVisibility();
            });
            updateScalingModeVisibility();

            // Ensure NVIDIA reflex is turned off and hidden if the resolved renderer isn't Direct3D 11
            if (host.ResolvedRenderer is not (RendererType.Deferred_Direct3D11 or RendererType.Direct3D11))
            {
                reflexMode.Value = LatencyMode.Off;
                reflexSettingBase.Hide();
            }

            // Disable frame limiter if reflex is enabled and add notice when reflex boost is enabled
            reflexMode.BindValueChanged(r =>
            {
                frameSyncMode.Disabled = r.NewValue != LatencyMode.Off;

                //reflexSetting.ClearNoticeText();
                reflexNotice.Value = null;

                if (r.NewValue == LatencyMode.Boost)
                    setReflexBoostNotice();
            }, true);

            captionEnabled.BindValueChanged(enabled =>
            {
                if (CaptionLangOptionsEnabled.Value)
                {
                    if (enabled.NewValue)
                        CaptionLangOptions.Show();
                    else
                        CaptionLangOptions.Hide();
                }
            }, true);

            CaptionLangOptionsEnabled.BindValueChanged(enabled =>
            {
                if (captionEnabled.Value)
                    CaptionLangOptions.Show();
                else
                    CaptionLangOptions.Hide();
            }, true);

            renderer.BindValueChanged(r =>
            {
                if (r.NewValue == host.ResolvedRenderer)
                    return;

                // Need to check startup renderer for the "automatic" case, as ResolvedRenderer above will track the final resolved renderer instead.
                if (r.NewValue == RendererType.Automatic && automaticRendererInUse)
                    return;

                restartDialogOverlay.OpenDialog();
            });

            latencyModeDropdown.Current.BindValueChanged(mode =>
            {
                Logger.Log($"Changing latency mode: {mode.NewValue}");

                switch (mode.NewValue)
                {
                    case GCLatencyMode.Default:
                        // https://github.com/ppy/osu-framework/blob/1d5301018dfed1a28702be56e1d53c4835b199f2/osu.Framework/Platform/GameHost.cs#L703
                        GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
                        break;

                    case GCLatencyMode.Interactive:
                        GCSettings.LatencyMode = System.Runtime.GCLatencyMode.Interactive;
                        break;
                }
            });

            if (RuntimeInfo.OS == RuntimeInfo.Platform.Windows)
            {
#pragma warning disable CA1416 // 플랫폼 호환성 유효성 검사
                discordRichPresenceEnabled.Disabled = !DiscordInstallationChecker.IsDiscordInstalled();

                if (!DiscordInstallationChecker.IsDiscordInstalled())
                {
                    discordNotInstalledNote.Value = new SettingsNote.Data(AXPlayerStrings.DiscordNotInstalled, SettingsNote.Type.Informational);
                }
#pragma warning restore CA1416 // 플랫폼 호환성 유효성 검사
            }

            audio.OnNewDevice += onAudioDeviceChanged;
            audio.OnLostDevice += onAudioDeviceChanged;
            audioDeviceDropdown.Current = audio.AudioDevice;

            audioDeviceDropdown.Current.ValueChanged += d => onDeviceSelected(d.NewValue);

            onDeviceSelected(audioDeviceDropdown.Current.Value);

            onAudioDeviceChanged(string.Empty);

            prepareSettingsTabs();

            settingsSearchTextBox.Current.BindValueChanged(term => applySettingsSearch(term.NewValue), true);

            if (!game.IsDeployedBuild)
            {
                //releaseStreamSelectorButtonCore.Hide();
                //checkForUpdatesButtonCore.Hide();
            }

            if (window?.SupportedWindowModes.Count() > 1)
            {
                windowModeDropdownSettings.Show();
            }
            else
            {
                windowModeDropdownSettings.Hide();
            }

            windowModeDropdown.Current.BindValueChanged(_ =>
            {
                updateDisplaySettingsVisibility();
            }, true);

            /*
            alwaysUseOriginalAudio.BindValueChanged(enabled =>
            {
                if (enabled.NewValue)
                {
                    audioLanguageItem.Hide();
                }
                else
                {
                    audioLanguageItem.Show();
                }
            }, true);
            */

            currentDisplay.BindValueChanged(display => Schedule(() =>
            {
                if (display.NewValue == null)
                {
                    resolutionsFullscreen.Clear();
                    resolutionsWindowed.Clear();
                    return;
                }

                var buffer = new Bindable<Size>(windowedResolution.Value);
                resolutionWindowedDropdown.Current = buffer;

                var fullscreenResolutions = display.NewValue.DisplayModes
                                                   .Where(m => m.Size.Width >= 800 && m.Size.Height >= 600)
                                                   .OrderByDescending(m => Math.Max(m.Size.Height, m.Size.Width))
                                                   .Select(m => m.Size)
                                                   .Distinct()
                                                   .ToList();
                var windowedResolutions = fullscreenResolutions
                                          .Where(res => res.Width <= display.NewValue.UsableBounds.Width && res.Height <= display.NewValue.UsableBounds.Height)
                                          .ToList();

                resolutionsFullscreen.ReplaceRange(1, resolutionsFullscreen.Count - 1, fullscreenResolutions);
                resolutionsWindowed.ReplaceRange(0, resolutionsWindowed.Count, windowedResolutions);

                resolutionWindowedDropdown.Current = windowedResolution;

                updateDisplaySettingsVisibility();
            }), true);

            windowedResolution.BindValueChanged(size =>
            {
                if (size.NewValue == sizeWindowed.Value || windowModeDropdown.Current.Value != WindowMode.Windowed)
                    return;

                if (window?.WindowState == osu.Framework.Platform.WindowState.Maximised)
                {
                    window.WindowState = osu.Framework.Platform.WindowState.Normal;
                }

                // Adjust only for top decorations (assuming system titlebar).
                // Bottom/left/right borders are ignored as invisible padding, which don't align with the screen.
                var dBounds = currentDisplay.Value.Bounds;
                var dUsable = currentDisplay.Value.UsableBounds;
                float topBar = host.Window?.BorderSize.Value.Top ?? 0;

                int w = Math.Min(size.NewValue.Width, dUsable.Width);
                int h = (int)Math.Min(size.NewValue.Height, dUsable.Height - topBar);

                windowedResolution.Value = new Size(w, h);
                sizeWindowed.Value = windowedResolution.Value;

                float adjustedY = Math.Max(
                    dUsable.Y + ((dUsable.Height - h) / 2f),
                    dUsable.Y + topBar // titlebar adjustment
                );
                windowedPositionY.Value = dBounds.Height - h != 0 ? (adjustedY - dBounds.Y) / (dBounds.Height - h) : 0;
                windowedPositionX.Value = dBounds.Width - w != 0 ? (dUsable.X - dBounds.X + ((dUsable.Width - w) / 2f)) / (dBounds.Width - w) : 0;
            });

            sizeWindowed.BindValueChanged(size =>
            {
                if (size.NewValue != windowedResolution.Value)
                    windowedResolution.Value = size.NewValue;
            });

            void updateEightiesTvEffectOptionsVisibility()
            {
                try
                {
                    if (videoRetroTvEffectEnabled.Value == false)
                        eightiesTvEffectOptions.ResizeHeightTo(0, 400, Easing.OutQuint);

                    eightiesTvEffectOptions.AutoSizeAxes = videoRetroTvEffectEnabled.Value != false ? Axes.Y : Axes.None;
                    eightiesTvEffectToggle.CornerType = videoRetroTvEffectEnabled.Value != false ? FormControlCornerType.Top : FormControlCornerType.None;
                }
                catch
                {
                }
            }

            void updateScreenshotOptionsVisibility()
            {
                try
                {
                    if (screenshotFormat.Value == ScreenshotFormat.Png)
                        screenshotOptions.ResizeHeightTo(0, 400, Easing.OutQuint);

                    screenshotOptions.AutoSizeAxes = screenshotFormat.Value != ScreenshotFormat.Png ? Axes.Y : Axes.None;
                    screenshotOptionsDropdown.CornerType = screenshotFormat.Value != ScreenshotFormat.Png ? FormControlCornerType.Top : FormControlCornerType.None;

                    if (screenshotUIVisible.Value != true)
                        screenshotUIOptions.ResizeHeightTo(0, 400, Easing.OutQuint);

                    screenshotUIOptions.AutoSizeAxes = screenshotUIVisible.Value == true ? Axes.Y : Axes.None;
                    screenshotUIVisibleOption.CornerType = screenshotUIVisible.Value == true ? FormControlCornerType.Top : FormControlCornerType.None;
                }
                catch
                {
                }
            }

            void updateCustomCaptionFontsOptionsVisibility()
            {
                try
                {
                    if (customCaptionFonts.Enabled.Value == false)
                        customCaptionFontsOptions.ResizeHeightTo(0, 400, Easing.OutQuint);

                    Scheduler.AddDelayed(() => customCaptionFontsOptions.AutoSizeDuration = 0, 400);

                    customCaptionFontsOptions.AutoSizeAxes = customCaptionFonts.Enabled.Value == true ? Axes.Y : Axes.None;
                    customCaptionFontsToggle.CornerType = customCaptionFonts.Enabled.Value == true ? FormControlCornerType.Center : FormControlCornerType.Bottom;
                }
                catch
                {
                }
            }

            void updateScalingModeVisibility()
            {
                try
                {
                    if (scalingMode.Value == ScalingMode.Off)
                        scalingSettings.ResizeHeightTo(0, 400, Easing.OutQuint);

                    scalingSettings.AutoSizeAxes = scalingMode.Value != ScalingMode.Off ? Axes.Y : Axes.None;
                    ScreenScaling.CornerType = scalingMode.Value != ScalingMode.Off ? FormControlCornerType.Top : FormControlCornerType.None;

                    foreach (SettingsItemV2 item in scalingSettings)
                    {
                        FormSliderBar<float> slider = (FormSliderBar<float>)item.Control;

                        if (slider == dimSlider)
                            item.CanBeShown.Value = scalingMode.Value == ScalingMode.Everything || scalingMode.Value == ScalingMode.Video;
                        else
                        {
                            slider.TransferValueOnCommit = scalingMode.Value == ScalingMode.Everything;
                            item.CanBeShown.Value = scalingMode.Value != ScalingMode.Off;
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private void setReflexBoostNotice() => reflexNotice.Value = new SettingsNote.Data(AXPlayerStrings.ReflexNotice, SettingsNote.Type.Informational);

        /// <summary>
        /// Rescans the caption-fonts folder, so a font that was added while the player was running can be picked.
        /// </summary>
        private void refreshCustomCaptionFonts()
        {
            customCaptionFonts.Refresh();
            updateCustomCaptionFontState();
        }

        /// <summary>
        /// Reflects the fonts that are available for the captions in the settings of the custom caption font.
        /// </summary>
        private void updateCustomCaptionFontState()
        {
            if (customCaptionFontDropdown == null || customCaptionFontItem == null)
                return;

            if (customCaptionFonts.AvailableFonts.Count > 0 && customCaptionFonts.Enabled.Value)
                customCaptionFontDropdown.Items = customCaptionFonts.AvailableFonts;

            customCaptionFontDropdown.Current.Disabled = !customCaptionFonts.Enabled.Value;

            bool selectedFontIsMissing = !string.IsNullOrWhiteSpace(customCaptionFonts.SelectedFont.Value) && !customCaptionFonts.IsSelectedFontAvailable();

            if (customCaptionFonts.AvailableFonts.Count == 0)
                customCaptionFontItem.Note.Value = new SettingsNote.Data(AXPlayerStrings.CustomCaptionFontsEmpty, SettingsNote.Type.Informational);
            else if (selectedFontIsMissing)
                customCaptionFontItem.Note.Value = new SettingsNote.Data(AXPlayerStrings.CustomCaptionFontMissing, SettingsNote.Type.Warning);
            else
                customCaptionFontItem.Note.Value = null;
        }

        private Bindable<double> windowedPositionX = null!;
        private Bindable<double> windowedPositionY = null!;
        private Bindable<ScalingMode> scalingMode = null!;

        private IconButton searchButton;

        private bool automaticRendererInUse;
        private FormCheckBox hwAccelCheckbox;
        private FormCheckBox screenshotUIVisibleOption;
        private FormCheckBox eightiesTvEffectToggle, customCaptionFontsToggle;

        private SettingsItemV2 closeButtonActionBase;

        private SettingsItemV2 ShowVideoMetadataOnWindowTitleOptionBase;
        private SettingsItemV2 showVersionOnWindowTitleOptionBase;
        private Bindable<SettingsNote.Data> hwAccelNote = new Bindable<SettingsNote.Data>();
        private Bindable<SettingsNote.Data> reflexNotice = new Bindable<SettingsNote.Data>();

        private FormEnumDropdown<Config.ScreenshotFormat> screenshotOptionsDropdown;

        private void updateDisplaySettingsVisibility()
        {
            if (windowModeDropdown.Current.Value == WindowMode.Fullscreen && resolutionsFullscreen.Count > 1)
            {
                resolutionFullscreenDropdownCore.Show();
            }
            else
            {
                resolutionFullscreenDropdownCore.Hide();
            }

            if (windowModeDropdown.Current.Value == WindowMode.Windowed && resolutionsFullscreen.Count > 1)
            {
                resolutionWindowedDropdownCore.Show();
            }
            else
            {
                resolutionWindowedDropdownCore.Hide();
            }

            if (displayDropdown.Items.Count() > 1)
            {
                displayDropdownCore.Show();
            }
            else
            {
                displayDropdownCore.Hide();
            }

            if (RuntimeInfo.IsDesktop && windowModeDropdown.Current.Value == WindowMode.Fullscreen)
            {
                minimiseOnFocusLossCheckboxCore.Show();
            }
            else
            {
                minimiseOnFocusLossCheckboxCore.Hide();
            }

            windowModeDropdown.CornerType = windowMode.Value == WindowMode.Borderless ? FormControlCornerType.None : FormControlCornerType.Top;

            /*
        resolutionFullscreenCanBeShown.Value = windowModeDropdown.Current.Value == WindowMode.Fullscreen && resolutionsFullscreen.Count > 1;
        displayDropdownCanBeShown.Value = windowModeDropdown.Current.Value == WindowMode.Windowed && resolutionsWindowed.Count > 1;
        minimiseOnFocusLossCanBeShown.Value = RuntimeInfo.IsDesktop && windowModeDropdown.Current.Value == WindowMode.Fullscreen;
            */
        }

        private readonly BindableList<Size> resolutionsFullscreen = new BindableList<Size>(new[] { new Size(9999, 9999) });
        private readonly BindableList<Size> resolutionsWindowed = new BindableList<Size>();
        private readonly Bindable<Size> windowedResolution = new Bindable<Size>();
        private readonly IBindable<FullscreenCapability> fullscreenCapability = new Bindable<FullscreenCapability>(FullscreenCapability.Capable);

        private Bindable<Size> sizeFullscreen = null!;
        private Bindable<Size> sizeWindowed = null!;

        private readonly BindableBool resolutionFullscreenCanBeShown = new BindableBool(true);
        private readonly BindableBool resolutionWindowedCanBeShown = new BindableBool(true);
        private readonly BindableBool minimiseOnFocusLossCanBeShown = new BindableBool(true);
        private SettingsItemV2 safeAreaConsiderationsCanBeShown;

        private SettingsItemV2 resolutionFullscreenDropdownCore, resolutionWindowedDropdownCore, displayDropdownCore, minimiseOnFocusLossCheckboxCore;

        private FormDropdown<Size> resolutionFullscreenDropdown = null!;
        private FormDropdown<Size> resolutionWindowedDropdown = null!;
        private FormDropdown<osu.Framework.Platform.Display> displayDropdown = null!;
        private FormDropdown<WindowMode> windowModeDropdown = null!;

        private SettingsItemV2 windowModeDropdownSettings;

        private enum GCLatencyMode
        {
            Default,
            Interactive,
        }

        [Resolved]
        private PrismPlayerApp game { get; set; }
        private AXPlayerSettingsTabBar settingsTabBar;
        private Bindable<SettingsNote.Data> discordNotInstalledNote = new Bindable<SettingsNote.Data>();
        private LinkFlowContainer dislikeCounterCredits, madeByText, gameVersion;
        private FormCheckBox discordPresenceEnabledCheckbox;
        private FormTextBox discordPresenceDetailsTextBox, discordPresenceStateTextBox, discordPresenceButtonLabelTextBox;
        private FillFlowContainer volumeOptions, screenshotOptions, screenshotUIOptions, customCaptionFontsOptions, eightiesTvEffectOptions;

        private FormEnumDropdown<GCLatencyMode> latencyModeDropdown;

        private SettingsItemV2 systemMuteSwitchBase;

        [Resolved(canBeNull: true)]
        private Online.DiscordRPCClient? discordRPC { get; set; }
    }
}
