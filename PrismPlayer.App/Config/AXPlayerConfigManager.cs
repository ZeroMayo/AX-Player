// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using PrismPlayer.App.Audio.CustomMix;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Localisation;
using PrismPlayer.App.Input.Binding;
using PrismPlayer.App.Utils;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Configuration.Tracking;
using osu.Framework.Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Platform;
using osu.Framework;

namespace PrismPlayer.App.Config
{
    public partial class AXPlayerConfigManager : IniConfigManager<AXPlayerSetting>
    {
        internal const string FILENAME = @"app.ini";

        public GlobalShortcutManager? ShortcutManager { get; set; }

        protected override string Filename => FILENAME;

        protected override void InitialiseDefaults()
        {
            SetDefault(AXPlayerSetting.UsernameDisplayMode, UsernameDisplayMode.DisplayName);
            SetDefault(AXPlayerSetting.ClosedCaptionLanguage, ClosedCaptionLanguage.Disabled);
            SetDefault(AXPlayerSetting.ClosedCaptionLanguageNew, 0);
            SetDefault(AXPlayerSetting.CaptionEnabled, false);
            SetDefault(AXPlayerSetting.AspectRatioMethod, AspectRatioMethod.Letterbox);
            SetDefault(AXPlayerSetting.VideoMetadataTranslateSource, VideoMetadataTranslateSource.YouTube);
            SetDefault(AXPlayerSetting.VideoQuality, VideoQuality.PreferHighQuality);
            SetDefault(AXPlayerSetting.AudioLanguage, Language.en);
            SetDefault(AXPlayerSetting.AdjustPitchOnSpeedChange, false);
            SetDefault(AXPlayerSetting.VideoDimLevel, 0, 0, .3, 0.01);
            SetDefault(AXPlayerSetting.ShowFpsDisplay, false);
            SetDefault(AXPlayerSetting.UIFont, UIFont.GoogleSansFlexRounded);

            SetDefault(AXPlayerSetting.Scaling, ScalingMode.Off);
            SetDefault(AXPlayerSetting.SafeAreaConsiderations, true);
            SetDefault(AXPlayerSetting.ScalingBackgroundDim, 0.9f, 0.5f, 1f, 0.01f);

            SetDefault(AXPlayerSetting.ScalingSizeX, 0.8f, 0.2f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.ScalingSizeY, 0.8f, 0.2f, 1f, 0.01f);

            SetDefault(AXPlayerSetting.ScalingPositionX, 0.5f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.ScalingPositionY, 0.5f, 0f, 1f, 0.01f);

            SetDefault(AXPlayerSetting.UIScale, RuntimeInfo.IsMobile ? 1.4f : 1f, 0.8f, 1.4f, 0.01f);

            SetDefault(AXPlayerSetting.ScreenshotFormat, ScreenshotFormat.Jpg);
            SetDefault(AXPlayerSetting.ScreenshotCaptureMenuCursor, true);
            SetDefault(AXPlayerSetting.ScreenshotCaptureLiveChat, true);
            SetDefault(AXPlayerSetting.NiconicoComments, false);
            SetDefault(AXPlayerSetting.NiconicoCommentsUseCaptionFont, false);
            SetDefault(AXPlayerSetting.NiconicoCommentsTextColour, Colour4.White);
            SetDefault(AXPlayerSetting.NiconicoCommentsOutlineColour, Colour4.Black);
            SetDefault(AXPlayerSetting.NiconicoCommentsFontSize, 28, 12, 72);
            SetDefault(AXPlayerSetting.NiconicoCommentsFade, true);

            SetDefault(AXPlayerSetting.CursorRotation, true);

            SetDefault(AXPlayerSetting.FinalLoginState, false);

            SetDefault(AXPlayerSetting.AlwaysUseOriginalAudio, true);

            SetDefault(AXPlayerSetting.UseSystemCursor, true);

            SetDefault(AXPlayerSetting.VideoBloomLevel, 0f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.ChromaticAberrationStrength, 0f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoGrayscaleLevel, 0f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoHueShift, 0, 0, 360, 1);
            SetDefault(AXPlayerSetting.VideoCRTEffectEnabled, false);
            SetDefault(AXPlayerSetting.VideoInterpolationStrength, 0f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoMotionBlurStrength, 0f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoRetroTvEffectEnabled, false);
            SetDefault(AXPlayerSetting.VideoRetroTvIntensity, 0.8f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoRetroTvCurvature, 0.65f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoRetroTvNoise, 0.35f, 0f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.VideoFiftiesTvEffectEnabled, false);

            // Kept so an existing configuration can be migrated to the enabled toggle once.
            SetDefault(AXPlayerSetting.DiscordRichPresence, DiscordRichPresenceMode.Unspecified);
            SetDefault(AXPlayerSetting.DiscordRichPresenceEnabled, true);
            SetDefault(AXPlayerSetting.DiscordPresenceVisibility, DiscordPresenceVisibility.Full);
            SetDefault(AXPlayerSetting.DiscordPresenceActivityType, DiscordActivityType.YouTube);
            SetDefault(AXPlayerSetting.DiscordPresenceShowTimestamps, true);
            SetDefault(AXPlayerSetting.DiscordPresenceShowButtons, true);
            SetDefault(AXPlayerSetting.DiscordPresenceDetails, DiscordPresenceContent.VIDEO_NAME_PLACEHOLDER);
            SetDefault(AXPlayerSetting.DiscordPresenceState, DiscordPresenceContent.CHANNEL_NAME_PLACEHOLDER);
            SetDefault(AXPlayerSetting.DiscordPresenceButtonLabel, AXPlayer_DiscordRPCStrings.WatchOnYouTube);
            SetDefault(AXPlayerSetting.AudioNormalization, true);

            SetDefault(AXPlayerSetting.AccessToken, string.Empty);
            SetDefault(AXPlayerSetting.RefreshToken, string.Empty);
            SetDefault(AXPlayerSetting.AccessTokenExpiresAt, string.Empty);
            SetDefault(AXPlayerSetting.AudioQuality, AudioQuality.PreferHighQuality);
            SetDefault(AXPlayerSetting.CloseButtonAction, CloseButtonAction.HideToTrayIcon);
            SetDefault(AXPlayerSetting.ColourScheme, OverlayColourScheme.Lime);
            SetDefault(AXPlayerSetting.DarkMode, true);
            SetDefault(AXPlayerSetting.ProfileImageShape, ProfileImageShape.Circle);
            SetDefault(AXPlayerSetting.CommentsSortCriteria, CommentsSortCriteria.Top);

            SetDefault(AXPlayerSetting.ReleaseStream, ReleaseStream.Stable);

            SetDefault(AXPlayerSetting.ShowVideoMetadataOnWindowTitle, true);
            SetDefault(AXPlayerSetting.ShowVersionOnWindowTitle, false);
            SetDefault(AXPlayerSetting.CaptionFont, CaptionFonts.GoogleSansFlex);
            SetDefault(AXPlayerSetting.CustomCaptionFontEnabled, false);
            SetDefault(AXPlayerSetting.CustomCaptionFont, string.Empty);

            SetDefault(AXPlayerSetting.VideoMetadataDisplayAlignment, VideoMetadataDisplayAlignment.Left);

            SetDefault(AXPlayerSetting.SearchSortCriteria, SearchSortCriteria.Relevance);

            SetDefault(AXPlayerSetting.PlayOverlaySFX, false);
            SetDefault(AXPlayerSetting.OverlaySFXType, SFXType.Legacy);

            SetDefault(AXPlayerSetting.CaptionBGOpacity, 0.25f, 0.25f, 1f, 0.01f);
            SetDefault(AXPlayerSetting.ResetPlaybackSpeedWhenLoadingAVideo, false);
            // The custom mix replaced the smart crossfade. These settings are the user facing transitions now,
            // while the smart crossfade values below are kept so an existing configuration can be migrated once.
            SetDefault(AXPlayerSetting.CustomMixEnabled, false);
            SetDefault(AXPlayerSetting.CustomMixDefaultDuration, (float)CustomMixTransition.DEFAULT_DURATION, (float)CustomMixBars.ToSeconds(CustomMixBarLength.TwoBars),
                (float)CustomMixBars.ToSeconds(CustomMixBarLength.SixteenBars), (float)CustomMixBars.SECONDS_PER_BAR);
            SetDefault(AXPlayerSetting.CustomMixSilenceTrim, true);
            SetDefault(AXPlayerSetting.CustomMixTransitions, string.Empty);

            // Legacy fixed-duration crossfade settings are kept so existing values can be migrated once.
            SetDefault(AXPlayerSetting.PlaylistCrossfadeEnabled, false);
            SetDefault(AXPlayerSetting.PlaylistCrossfadeDuration, 2f, 1f, 10f, 1f);
            SetDefault(AXPlayerSetting.SmartCrossfadeEnabled, false);
            SetDefault(AXPlayerSetting.SmartCrossfadeDuration, 4f, 1f, 12f, 1f);
            SetDefault(AXPlayerSetting.SmartCrossfadeSilenceTrim, true);
            SetDefault(AXPlayerSetting.CaptionBGColor, Colour4.Black);
            SetDefault(AXPlayerSetting.CaptionCornerRadius, 16, 0, 16);
            SetDefault(AXPlayerSetting.UseNewSubtitlesFeature, true);
            SetDefault(AXPlayerSetting.ScreenshotQuality, 92, 1, 100);
            SetDefault(AXPlayerSetting.PlayerControllerFadeStyle, PlayerControllerFadeStyle.Legacy);
            SetDefault(AXPlayerSetting.WavySeekBar, true);

            SetDefault(AXPlayerSetting.Version, string.Empty);
            SetDefault(AXPlayerSetting.SmoothCaptionAnimation, false);
            SetDefault(AXPlayerSetting.CustomPlaybackSpeedPresets, string.Empty);
            SetDefault(AXPlayerSetting.GlobalShortcutBindings, string.Empty);

            SetDefault(AXPlayerSetting.ClosedCaptionsBackdropBlur, true);
            SetDefault(AXPlayerSetting.CheckUpdatesOnAppOpen, true);
            SetDefault(AXPlayerSetting.SmoothPlaybackSpeed, false);

            SetDefault(AXPlayerSetting.SponsorBlockEnabled, false);
            SetDefault(AXPlayerSetting.SponsorBlockCategories, string.Empty);
            SetDefault(AXPlayerSetting.SponsorBlockAutoSkip, false);
            SetDefault(AXPlayerSetting.SponsorBlockNotifyOnSkip, true);
            SetDefault(AXPlayerSetting.SponsorBlockUnMuteMutedSegments, true);
            SetDefault(AXPlayerSetting.DeArrowEnabled, false);
            SetDefault(AXPlayerSetting.DeArrowTitleCasing, DeArrowTitleCasingMode.TitleCase);
            SetDefault(AXPlayerSetting.DeArrowFilmstripThumbnails, true);

            SetDefault(AXPlayerSetting.AdvancedBlurEnabled, RuntimeInfo.IsMobile ? false : true);

            //debug options
            SetDefault(AXPlayerSetting.InnertubeDumpEnabled, false);
        }

        private readonly Storage storage;

        public AXPlayerConfigManager(Storage storage, IDictionary<AXPlayerSetting, object> defaultOverrides = null) : base(storage, defaultOverrides)
        {
            this.storage = storage;
            migrateLegacyCrossfadeSettings();
            migrateLegacyDiscordRichPresenceSetting();
        }

        /// <summary>
        /// Saves the current configuration and stores a timestamped copy of <c>app.ini</c> in the backups directory.
        /// </summary>
        /// <returns>The name of the created backup.</returns>
        public string CreateBackup()
        {
            Save();
            return ConfigBackupStorage.Create(storage, FILENAME);
        }

        /// <summary>
        /// Returns every backup of <c>app.ini</c>, newest first.
        /// </summary>
        public IReadOnlyList<string> GetBackups() => ConfigBackupStorage.GetAll(storage, FILENAME);

        /// <summary>
        /// Restores a previously created backup and reloads every setting from it.
        /// The current configuration is saved and backed up first, so a restore can be undone.
        /// </summary>
        /// <returns><c>true</c> if the backup existed and was restored.</returns>
        public bool RestoreBackup(string backupFilename)
        {
            byte[] contents = ConfigBackupStorage.Read(storage, FILENAME, backupFilename);

            if (contents == null)
                return false;

            Save();
            ConfigBackupStorage.Create(storage, FILENAME);
            ConfigBackupStorage.Write(storage, FILENAME, contents);
            Load();
            return true;
        }

        /// <summary>
        /// Deletes a backup of <c>app.ini</c>.
        /// </summary>
        /// <returns><c>true</c> if a matching backup was deleted.</returns>
        public bool DeleteBackup(string backupFilename) => ConfigBackupStorage.Delete(storage, FILENAME, backupFilename);

        private void migrateLegacyCrossfadeSettings()
        {
            try
            {
                Bindable<bool> legacyEnabled = GetBindable<bool>(AXPlayerSetting.PlaylistCrossfadeEnabled);

                if (legacyEnabled.Value)
                {
                    Bindable<bool> smartEnabled = GetBindable<bool>(AXPlayerSetting.SmartCrossfadeEnabled);
                    Bindable<float> legacyDuration = GetBindable<float>(AXPlayerSetting.PlaylistCrossfadeDuration);
                    Bindable<float> smartDuration = GetBindable<float>(AXPlayerSetting.SmartCrossfadeDuration);

                    smartEnabled.Value = true;
                    smartDuration.Value = Math.Clamp(legacyDuration.Value, 1f, 12f);
                    legacyEnabled.Value = false;
                }

                migrateSmartCrossfadeToCustomMix();
            }
            catch
            {
                // Migration is best-effort. A malformed legacy value must never prevent the app from starting.
            }
        }

        /// <summary>
        /// Carries an enabled smart crossfade over to the custom mix that replaced it. The analysed crossfade is
        /// still the default transition, so the user keeps the same behaviour until they mix a transition themselves.
        /// </summary>
        private void migrateSmartCrossfadeToCustomMix()
        {
            Bindable<bool> smartEnabled = GetBindable<bool>(AXPlayerSetting.SmartCrossfadeEnabled);

            if (!smartEnabled.Value)
                return;

            GetBindable<bool>(AXPlayerSetting.CustomMixEnabled).Value = true;
            GetBindable<float>(AXPlayerSetting.CustomMixDefaultDuration).Value =
                Math.Clamp(GetBindable<float>(AXPlayerSetting.SmartCrossfadeDuration).Value, (float)CustomMixTransition.MIN_DURATION, (float)CustomMixTransition.MAX_DURATION);
            GetBindable<bool>(AXPlayerSetting.CustomMixSilenceTrim).Value = GetBindable<bool>(AXPlayerSetting.SmartCrossfadeSilenceTrim).Value;

            smartEnabled.Value = false;
        }

        /// <summary>
        /// Carries the single legacy Discord rich presence dropdown over to the enabled toggle and the
        /// separate visibility setting which replaced it.
        /// </summary>
        /// <remarks>
        /// The legacy value is reset to <see cref="DiscordRichPresenceMode.Unspecified"/> once it has been
        /// applied, so a later launch or a restored backup does not apply it a second time over the choices
        /// the user has made since.
        /// </remarks>
        private void migrateLegacyDiscordRichPresenceSetting()
        {
            Bindable<DiscordRichPresenceMode> legacy = GetBindable<DiscordRichPresenceMode>(AXPlayerSetting.DiscordRichPresence);

            if (legacy.Value == DiscordRichPresenceMode.Unspecified)
                return;

            try
            {
                DiscordRichPresenceMode legacyMode = legacy.Value;

                GetBindable<bool>(AXPlayerSetting.DiscordRichPresenceEnabled).Value = legacyMode != DiscordRichPresenceMode.Off;

                GetBindable<DiscordPresenceVisibility>(AXPlayerSetting.DiscordPresenceVisibility).Value =
                    legacyMode is DiscordRichPresenceMode.Full or DiscordRichPresenceMode.VideoInfoOnly
                        ? DiscordPresenceVisibility.Full
                        : DiscordPresenceVisibility.Limited;

                // Only the mode which showed the full video information also counted down the playback progress.
                GetBindable<bool>(AXPlayerSetting.DiscordPresenceShowTimestamps).Value = legacyMode == DiscordRichPresenceMode.Full;

                if (legacyMode == DiscordRichPresenceMode.VideoInfoOnly)
                {
                    // The activity name, state and button already match the defaults of this mode.
                    GetBindable<string>(AXPlayerSetting.DiscordPresenceDetails).Value = $"{DiscordPresenceContent.VIDEO_NAME_PLACEHOLDER} ({DiscordPresenceContent.PLAYBACK_SPEED_PLACEHOLDER} speed)";
                }

                legacy.Value = DiscordRichPresenceMode.Unspecified;
                Save();
            }
            catch
            {
                // Migration is best-effort. A malformed legacy value must never prevent the app from starting.
            }
        }

        public override TrackedSettings CreateTrackedSettings() => new TrackedSettings
        {
            new TrackedSetting<ClosedCaptionLanguage>(AXPlayerSetting.ClosedCaptionLanguage, v => new SettingDescription(v, AXPlayerStrings.CaptionLanguage, v.GetLocalisableDescription(), getShortcut(GlobalAction.CycleCaptionLanguage, "Shift+C"))),
            new TrackedSetting<AspectRatioMethod>(AXPlayerSetting.AspectRatioMethod, v => new SettingDescription(v, AXPlayerStrings.AspectRatioMethod, v.GetLocalisableDescription(), getShortcut(GlobalAction.CycleAspectRatio, "Ctrl+F6"))),
            new TrackedSetting<bool>(AXPlayerSetting.DiscordRichPresenceEnabled, v => new SettingDescription(v, AXPlayerStrings.DiscordRichPresence, v == true ? AXPlayerStrings.Enabled.ToLower() : AXPlayerStrings.Disabled.ToLower())),
            new TrackedSetting<bool>(AXPlayerSetting.AdjustPitchOnSpeedChange, v => new SettingDescription(v, AXPlayerStrings.AdjustPitchOnSpeedChange, v == true ? AXPlayerStrings.Enabled.ToLower() : AXPlayerStrings.Disabled.ToLower(), getShortcut(GlobalAction.ToggleAdjustPitchOnSpeedChange, "Alt+P"))),
            new TrackedSetting<bool>(AXPlayerSetting.CaptionEnabled, v => new SettingDescription(v, AXPlayerStrings.ClosedCaptions, v == true ? AXPlayerStrings.Enabled.ToLower() : AXPlayerStrings.Disabled.ToLower(), getShortcut(GlobalAction.CycleCaptionLanguage, "Shift+C"))),
            new TrackedSetting<float>(AXPlayerSetting.UIScale, v => new SettingDescription(v, AXPlayerStrings.UIScaling, $@"{v:0.##}x")),
            new TrackedSetting<bool>(AXPlayerSetting.ShowFpsDisplay, v => new SettingDescription(v, AXPlayerStrings.ShowFPS, v == true ? AXPlayerStrings.Enabled.ToLower() : AXPlayerStrings.Disabled.ToLower(), getShortcut(GlobalAction.ToggleFPSDisplay, "Ctrl+P"))),
            new TrackedSetting<ScalingMode>(AXPlayerSetting.Scaling, scalingMode => new SettingDescription(
                        rawValue: scalingMode,
                        name: AXPlayerStrings.ScreenScaling,
                        value: scalingMode.GetLocalisableDescription(),
                        shortcut: getShortcut(GlobalAction.CycleScalingMode, "Ctrl+Shift+F5")
                    )
                ),
            new TrackedSetting<ProfileImageShape>(AXPlayerSetting.ProfileImageShape, v => new SettingDescription(v, AXPlayerStrings.ProfileImageShape, v.GetLocalisableDescription(), getShortcut(GlobalAction.CycleProfileShape, "Ctrl+F8"))),
            new TrackedSetting<bool>(AXPlayerSetting.SmoothPlaybackSpeed, v => new SettingDescription(v, AXPlayerStrings.SmoothPlaybackSpeed, v == true ? AXPlayerStrings.Enabled.ToLower() : AXPlayerStrings.Disabled.ToLower(), getShortcut(GlobalAction.ToggleSmoothPlaybackSpeed, "Alt+S"))),
        };

        private string getShortcut(GlobalAction action, string fallback) =>
            ShortcutManager?.GetShortcutLabel(action, fallback) ?? fallback;
    }

    public enum AXPlayerSetting
    {
        UsernameDisplayMode,
        ClosedCaptionLanguage,
        CaptionEnabled,
        AspectRatioMethod,
        VideoMetadataTranslateSource,
        VideoQuality,
        UIScale,
        AudioLanguage,
        AdjustPitchOnSpeedChange,
        VideoDimLevel,
        ShowFpsDisplay,
        UIFont,
        Scaling,
        ScalingPositionX,
        ScalingPositionY,
        ScalingSizeX,
        ScalingSizeY,
        ScalingBackgroundDim,
        SafeAreaConsiderations,

        ScreenshotFormat,
        ScreenshotCaptureMenuCursor,

        CursorRotation,

        FinalLoginState,

        AlwaysUseOriginalAudio,
        UseSystemCursor,

        VideoBloomLevel,
        ChromaticAberrationStrength,
        VideoGrayscaleLevel,
        VideoHueShift,

        /// <summary>
        /// The legacy rich presence dropdown. Only kept so an existing value can be migrated once.
        /// </summary>
        DiscordRichPresence,
        DiscordRichPresenceEnabled,
        DiscordPresenceVisibility,
        DiscordPresenceActivityType,
        DiscordPresenceShowTimestamps,
        DiscordPresenceShowButtons,
        DiscordPresenceDetails,
        DiscordPresenceState,
        DiscordPresenceButtonLabel,
        ClosedCaptionLanguageNew,
        AudioNormalization,

        AccessToken,
        RefreshToken,
        AccessTokenExpiresAt,
        AudioQuality,
        CloseButtonAction,
        ColourScheme,
        ProfileImageShape,
        CommentsSortCriteria,
        ReleaseStream,

        ShowVideoMetadataOnWindowTitle,
        ShowVersionOnWindowTitle,
        CaptionFont,
        CustomCaptionFontEnabled,
        CustomCaptionFont,
        VideoMetadataDisplayAlignment,
        SearchSortCriteria,

        PlayOverlaySFX,
        OverlaySFXType,

        CaptionBGOpacity,
        ResetPlaybackSpeedWhenLoadingAVideo,
        CaptionBGColor,
        CaptionCornerRadius,
        UseNewSubtitlesFeature,
        ScreenshotQuality,
        PlayerControllerFadeStyle,
        WavySeekBar,
        Version,
        SmoothCaptionAnimation,
        DarkMode,
        VideoCRTEffectEnabled,
        VideoInterpolationStrength,
        CustomPlaybackSpeedPresets,
        PlaylistCrossfadeEnabled,
        PlaylistCrossfadeDuration,
        SmartCrossfadeEnabled,
        SmartCrossfadeDuration,
        SmartCrossfadeSilenceTrim,

        //custom mix
        CustomMixEnabled,
        CustomMixDefaultDuration,
        CustomMixSilenceTrim,
        CustomMixTransitions,
        ClosedCaptionsBackdropBlur,
        GlobalShortcutBindings,
        CheckUpdatesOnAppOpen,
        SmoothPlaybackSpeed,
        ScreenshotCaptureLiveChat,
        InnertubeDumpEnabled,
        VideoMotionBlurStrength,
        VideoRetroTvEffectEnabled,
        VideoRetroTvIntensity,
        VideoRetroTvCurvature,
        VideoRetroTvNoise,
        VideoFiftiesTvEffectEnabled,
        NiconicoComments,
        NiconicoCommentsUseCaptionFont,
        NiconicoCommentsTextColour,
        NiconicoCommentsOutlineColour,
        NiconicoCommentsFontSize,
        NiconicoCommentsFade,
        SponsorBlockEnabled,
        SponsorBlockCategories,
        SponsorBlockAutoSkip,
        SponsorBlockNotifyOnSkip,
        SponsorBlockUnMuteMutedSegments,
        DeArrowEnabled,
        DeArrowTitleCasing,
        DeArrowFilmstripThumbnails,
        AdvancedBlurEnabled,
    }
}
