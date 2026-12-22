// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System.Collections.Generic;

namespace PrismPlayer.App.Input.Binding
{
    /// <summary>
    /// The categories the global keyboard shortcuts are grouped into.
    /// </summary>
    public enum GlobalShortcutCategory
    {
        General,
        UserInterface,
        Playback,
        PlaybackSpeed,
        SpeedPresets,
        Volume,
        AudioEffects,
        Video,
        Playlists,
        Application,
        SponsorBlock,
    }

    /// <summary>
    /// The display order of the shortcut categories and the actions listed under each category.
    /// </summary>
    public static class GlobalShortcutCategories
    {
        /// <summary>
        /// The categories and their actions, in the order they should be displayed.
        /// </summary>
        public static readonly IReadOnlyList<(GlobalShortcutCategory Category, GlobalAction[] Actions)> All = new[]
        {
            (GlobalShortcutCategory.General, new[]
            {
                GlobalAction.Back,
                GlobalAction.Select,
                GlobalAction.OpenMenu,
                GlobalAction.OpenSettings,
                GlobalAction.Notifications,
                GlobalAction.OpenSearch,
                GlobalAction.OpenLoadVideo,
            }),
            (GlobalShortcutCategory.UserInterface, new[]
            {
                GlobalAction.ToggleFPSDisplay,
                GlobalAction.ToggleControlsPinState,
                GlobalAction.CycleProfileShape,
            }),
            (GlobalShortcutCategory.Playback, new[]
            {
                GlobalAction.PlayPause,
                GlobalAction.FastForward_10sec,
                GlobalAction.FastRewind_10sec,
                GlobalAction.PrevVideo,
                GlobalAction.NextVideo,
                GlobalAction.ToggleRepeatVideo,
            }),
            (GlobalShortcutCategory.PlaybackSpeed, new[]
            {
                GlobalAction.DecreasePlaybackSpeed,
                GlobalAction.IncreasePlaybackSpeed,
                GlobalAction.DecreasePlaybackSpeed2,
                GlobalAction.IncreasePlaybackSpeed2,
                GlobalAction.ResetPlaybackSpeed,
                GlobalAction.OpenPlaybackSpeedMenu,
                GlobalAction.ToggleSmoothPlaybackSpeed,
                GlobalAction.ToggleAdjustPitchOnSpeedChange,
            }),
            (GlobalShortcutCategory.SpeedPresets, new[]
            {
                GlobalAction.ApplyCustomPlaybackSpeedPreset1,
                GlobalAction.ApplyCustomPlaybackSpeedPreset2,
                GlobalAction.ApplyCustomPlaybackSpeedPreset3,
                GlobalAction.ApplyCustomPlaybackSpeedPreset4,
                GlobalAction.ApplyCustomPlaybackSpeedPreset5,
                GlobalAction.ApplyCustomPlaybackSpeedPreset6,
                GlobalAction.ApplyCustomPlaybackSpeedPreset7,
                GlobalAction.ApplyCustomPlaybackSpeedPreset8,
                GlobalAction.ApplyCustomPlaybackSpeedPreset9,
                GlobalAction.ApplyCustomPlaybackSpeedPreset10,
            }),
            (GlobalShortcutCategory.Volume, new[]
            {
                GlobalAction.IncreaseVideoVolume,
                GlobalAction.DecreaseVideoVolume,
                GlobalAction.IncreaseVolume,
                GlobalAction.DecreaseVolume,
                GlobalAction.ToggleMute,
                GlobalAction.OpenVideoVolumeMenu,
            }),
            (GlobalShortcutCategory.AudioEffects, new[]
            {
                GlobalAction.OpenAudioEffects,
                GlobalAction.ToggleReverbEffect,
                GlobalAction.ToggleRotateEffect,
                GlobalAction.ToggleEchoEffect,
                GlobalAction.ToggleChorusEffect,
                GlobalAction.ToggleDistortionEffect,
                GlobalAction.ToggleEightBitEffect,
                GlobalAction.ToggleKaraokeEffect,
            }),
            (GlobalShortcutCategory.Video, new[]
            {
                GlobalAction.CycleAspectRatio,
                GlobalAction.CycleScalingMode,
                GlobalAction.CycleCaptionLanguage,
                GlobalAction.DecreaseVideoDim,
                GlobalAction.IncreaseVideoDim,
                GlobalAction.TakeScreenshot,
                GlobalAction.OpenDescription,
                GlobalAction.OpenComments,
                GlobalAction.ReportAbuse,
            }),
            (GlobalShortcutCategory.Playlists, new[]
            {
                GlobalAction.OpenPlaylist,
                GlobalAction.OpenMyPlaylists,
                GlobalAction.OpenWatchHistory,
                GlobalAction.AddPlaylistKey,
                GlobalAction.SaveVideoToPlaylist,
            }),
            (GlobalShortcutCategory.Application, new[]
            {
                GlobalAction.RestartApp,
                GlobalAction.QuitApp,
            }),
            (GlobalShortcutCategory.SponsorBlock, new[]
            {
                GlobalAction.SkipCurrentSponsorBlockSegment,
            }),
        };
    }
}
