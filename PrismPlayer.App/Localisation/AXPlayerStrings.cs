// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;
using PrismPlayer.App.Input.Binding;

namespace PrismPlayer.App.Localisation
{
    public static class AXPlayerStrings
    {
        private const string prefix = @"PrismPlayer.App.Resources.Localisation.AXPlayer";

        /// <summary>
        /// "{0} • {1} views • {2}"
        /// </summary>
        public static LocalisableString VideoMetadataDesc(string username, string views, string daysAgo) => new TranslatableString(getKey(@"video_metadata_desc"), "{0} • {1} views • {2}", username, views, daysAgo);

        /// <summary>
        /// "Playback speed"
        /// </summary>
        public static LocalisableString PlaybackSpeedWithoutValue => new TranslatableString(getKey(@"playback_speed_without_value"), "Playback speed");

        /// <summary>
        /// "Speed presets"
        /// </summary>
        public static LocalisableString PlaybackSpeedPresets => new TranslatableString(getKey(@"playback_speed_presets"), "Speed presets");

        /// <summary>
        /// "Add speed preset"
        /// </summary>
        public static LocalisableString AddPlaybackSpeedPreset => new TranslatableString(getKey(@"add_playback_speed_preset"), "Add speed preset");

        /// <summary>
        /// "Quick Action"
        /// </summary>
        public static LocalisableString QuickAction => new TranslatableString(getKey(@"quick_action"), "Quick Action");

        /// <summary>
        /// "Export logs"
        /// </summary>
        public static LocalisableString ExportLogs => new TranslatableString(getKey(@"export_logs"), "Export logs");

        /// <summary>
        /// "Settings backup"
        /// </summary>
        public static LocalisableString SettingsBackup => new TranslatableString(getKey(@"settings_backup"), "Settings backup");

        /// <summary>
        /// "Back up settings"
        /// </summary>
        public static LocalisableString BackUpSettings => new TranslatableString(getKey(@"back_up_settings"), "Back up settings");

        /// <summary>
        /// "Restore settings"
        /// </summary>
        public static LocalisableString RestoreSettings => new TranslatableString(getKey(@"restore_settings"), "Restore settings");

        /// <summary>
        /// "No backups available"
        /// </summary>
        public static LocalisableString SettingsBackupEmpty => new TranslatableString(getKey(@"settings_backup_empty"), "No backups available");

        /// <summary>
        /// "Settings backed up!"
        /// </summary>
        public static LocalisableString SettingsBackupCreated => new TranslatableString(getKey(@"settings_backup_created"), "Settings backed up!");

        /// <summary>
        /// "Could not back up settings."
        /// </summary>
        public static LocalisableString SettingsBackupFailed => new TranslatableString(getKey(@"settings_backup_failed"), "Could not back up settings.");

        /// <summary>
        /// "Restore this backup?"
        /// </summary>
        public static LocalisableString SettingsBackupRestoreConfirmation => new TranslatableString(getKey(@"settings_backup_restore_confirmation"), "Restore this backup?");

        /// <summary>
        /// "{0} will be restored. Your current settings are backed up first."
        /// </summary>
        public static LocalisableString SettingsBackupRestoreConfirmationInfo(string backupName) => new TranslatableString(getKey(@"settings_backup_restore_confirmation_info"), "{0} will be restored. Your current settings are backed up first.", backupName);

        /// <summary>
        /// "Settings restored! Some changes may require a restart."
        /// </summary>
        public static LocalisableString SettingsBackupRestored => new TranslatableString(getKey(@"settings_backup_restored"), "Settings restored! Some changes may require a restart.");

        /// <summary>
        /// "Could not restore the selected backup."
        /// </summary>
        public static LocalisableString SettingsBackupRestoreFailed => new TranslatableString(getKey(@"settings_backup_restore_failed"), "Could not restore the selected backup.");

        /// <summary>
        /// "{0} (App settings)"
        /// </summary>
        public static LocalisableString SettingsBackupAppItem(string timestamp) => new TranslatableString(getKey(@"settings_backup_app_item"), "{0} (App settings)", timestamp);

        /// <summary>
        /// "{0} (Audio effects)"
        /// </summary>
        public static LocalisableString SettingsBackupAudioEffectsItem(string timestamp) => new TranslatableString(getKey(@"settings_backup_audio_effects_item"), "{0} (Audio effects)", timestamp);

        /// <summary>
        /// "Load from video or playlist's ID or URL"
        /// </summary>
        public static LocalisableString LoadFromVideoId => new TranslatableString(getKey(@"load_from_video_id"), "Load from video or playlist's ID or URL");

        /// <summary>
        /// "Load Video or Playlist"
        /// </summary>
        public static LocalisableString LoadVideo => new TranslatableString(getKey(@"load_video"), "Load Video or Playlist");

        /// <summary>
        /// "Video ID must not be empty!"
        /// </summary>
        public static LocalisableString NoVideoIdError => new TranslatableString(getKey(@"error_noVideoId"), "Video ID must not be empty!");

        /// <summary>
        /// "{0} • {1} subscribers"
        /// </summary>
        public static LocalisableString ProfileImageTooltip(string username, string subs) => new TranslatableString(getKey(@"profile_image_tooltip"), "{0} • {1} subscribers", username, subs);

        /// <summary>
        /// "Settings"
        /// </summary>
        public static LocalisableString Settings => new TranslatableString(getKey(@"settings"), "Settings");

        /// <summary>
        /// "Screen resolution"
        /// </summary>
        public static LocalisableString ScreenResolution => new TranslatableString(getKey(@"screen_resolution"), "Screen resolution");

        /// <summary>
        /// "Disabled"
        /// </summary>
        public static LocalisableString CaptionDisabled => new TranslatableString(getKey(@"caption_disabled"), "Disabled");

        /// <summary>
        /// "General"
        /// </summary>
        public static LocalisableString General => new TranslatableString(getKey(@"general"), "General");

        /// <summary>
        /// "Graphics"
        /// </summary>
        public static LocalisableString Graphics => new TranslatableString(getKey(@"graphics"), "Graphics");

        /// <summary>
        /// "Language"
        /// </summary>
        public static LocalisableString Language => new TranslatableString(getKey(@"language"), "Language");

        /// <summary>
        /// "Display"
        /// </summary>
        public static LocalisableString Display => new TranslatableString(getKey(@"display"), "Display");

        /// <summary>
        /// "Screen mode"
        /// </summary>
        public static LocalisableString ScreenMode => new TranslatableString(getKey(@"screen_mode"), "Screen mode");

        /// <summary>
        /// "Closed caption language"
        /// </summary>
        public static LocalisableString CaptionLanguage => new TranslatableString(getKey(@"caption_language"), "Closed caption language");

        /// <summary>
        /// "Closed caption font"
        /// </summary>
        public static LocalisableString CaptionFont => new TranslatableString(getKey(@"caption_font"), "Closed caption font");

        /// <summary>
        /// "Custom closed caption font"
        /// </summary>
        public static LocalisableString CustomCaptionFontEnabled => new TranslatableString(getKey(@"custom_caption_font_enabled"), "Use a custom closed caption font");

        /// <summary>
        /// "Custom closed caption font"
        /// </summary>
        public static LocalisableString CustomCaptionFont => new TranslatableString(getKey(@"custom_caption_font"), "Custom closed caption font");

        /// <summary>
        /// "Custom closed caption font folder"
        /// </summary>
        public static LocalisableString CustomCaptionFontFolder => new TranslatableString(getKey(@"custom_caption_font_folder"), "Custom closed caption font folder");

        /// <summary>
        /// "Refresh custom closed caption fonts"
        /// </summary>
        public static LocalisableString RefreshCustomCaptionFonts => new TranslatableString(getKey(@"refresh_custom_caption_fonts"), "Refresh custom closed caption fonts");

        /// <summary>
        /// "Reads the caption-fonts folder again, so fonts that were added while the player was running can be picked."
        /// </summary>
        public static LocalisableString RefreshCustomCaptionFontsDescription => new TranslatableString(getKey(@"refresh_custom_caption_fonts_description"), "Reads the caption-fonts folder again, so fonts that were added while the player was running can be picked.");

        /// <summary>
        /// "Refresh"
        /// </summary>
        public static LocalisableString Refresh => new TranslatableString(getKey(@"refresh"), "Refresh");

        /// <summary>
        /// "No .ttf or .otf font was found in the caption-fonts folder yet."
        /// </summary>
        public static LocalisableString CustomCaptionFontsEmpty => new TranslatableString(getKey(@"custom_caption_fonts_empty"), "No .ttf or .otf font was found in the caption-fonts folder yet.");

        /// <summary>
        /// "The selected custom closed caption font is no longer in the caption-fonts folder."
        /// </summary>
        public static LocalisableString CustomCaptionFontMissing => new TranslatableString(getKey(@"custom_caption_font_missing"), "The selected custom closed caption font is no longer in the caption-fonts folder.");

        /// <summary>
        /// "Press F11 to exit the full screen."
        /// </summary>
        public static LocalisableString FullscreenEntered => new TranslatableString(getKey(@"fullscreen_entered"), "Press F11 to exit the full screen.");

        /// <summary>
        /// "Audio"
        /// </summary>
        public static LocalisableString Audio => new TranslatableString(getKey(@"audio"), "Audio");

        /// <summary>
        /// "Video volume"
        /// </summary>
        public static LocalisableString VideoVolume => new TranslatableString(getKey(@"video_volume"), "Video volume");

        /// <summary>
        /// "SFX volume"
        /// </summary>
        public static LocalisableString SFXVolume => new TranslatableString(getKey(@"sfx_volume"), "SFX volume");

        /// <summary>
        /// "Selected caption: {0}"
        /// </summary>
        public static LocalisableString SelectedCaption(LocalisableString language) => new TranslatableString(getKey(@"selected_caption"), "Selected caption: {0}", language);

        /// <summary>
        /// "Selected caption: {0} (auto-generated)"
        /// </summary>
        public static LocalisableString SelectedCaptionAutoGen(LocalisableString language) => new TranslatableString(getKey(@"selected_caption_auto_gen"), "Selected caption: {0} (auto-generated)", language);

        /// <summary>
        /// "{0} (auto-generated)"
        /// </summary>
        public static LocalisableString CaptionAutoGen(LocalisableString language) => new TranslatableString(getKey(@"caption_auto_gen"), "{0} (auto-generated)", language);

        /// <summary>
        /// "Fill"
        /// </summary>
        public static LocalisableString Fill => new TranslatableString(getKey(@"fill"), "Fill");

        /// <summary>
        /// "Letterbox"
        /// </summary>
        public static LocalisableString Letterbox => new TranslatableString(getKey(@"letterbox"), "Letterbox");

        /// <summary>
        /// "Aspect ratio method"
        /// </summary>
        public static LocalisableString AspectRatioMethod => new TranslatableString(getKey(@"aspect_ratio_method"), "Aspect ratio method");

        /// <summary>
        /// "Estimated: {0} | Actual: {1}"
        /// </summary>
        public static LocalisableString DislikeCountTooltip(string estimated, string actual) => new TranslatableString(getKey(@"dislike_count_tooltip"), "Estimated: {0} | Actual: {1}", estimated, actual);

        /// <summary>
        /// "Video metadata translate source"
        /// </summary>
        public static LocalisableString VideoMetadataTranslateSource => new TranslatableString(getKey(@"video_metadata_translate_source"), "Video metadata translate source");

        /// <summary>
        /// "Google Translate"
        /// </summary>
        public static LocalisableString GoogleTranslate => new TranslatableString(getKey(@"google_translate"), "Google Translate");

        /// <summary>
        /// "Auto"
        /// </summary>
        public static LocalisableString Auto => new TranslatableString(getKey(@"auto"), "Auto");

        /// <summary>
        /// "Video"
        /// </summary>
        public static LocalisableString Video => new TranslatableString(getKey(@"video"), "Video");

        /// <summary>
        /// "Use hardware acceleration"
        /// </summary>
        public static LocalisableString UseHardwareAcceleration => new TranslatableString(getKey(@"use_hardware_acceleration"), @"Use hardware acceleration");

        /// <summary>
        /// "Minimise video player when switching to another app"
        /// </summary>
        public static LocalisableString MinimiseOnFocusLoss => new TranslatableString(getKey(@"minimise_on_focus_loss"), @"Minimise video player when switching to another app");

        /// <summary>
        /// "Prefer high quality"
        /// </summary>
        public static LocalisableString PreferHighQuality => new TranslatableString(getKey(@"prefer_high_quality"), "Prefer high quality");

        /// <summary>
        /// "Video quality"
        /// </summary>
        public static LocalisableString VideoQuality => new TranslatableString(getKey(@"video_quality"), "Video quality");

        /// <summary>
        /// "Master volume"
        /// </summary>
        public static LocalisableString MasterVolume => new TranslatableString(getKey(@"master_volume"), "Master volume");

        /// <summary>
        /// "Enabled"
        /// </summary>
        public static LocalisableString Enabled => new TranslatableString(getKey(@"enabled"), "Enabled");

        /// <summary>
        /// "Disabled"
        /// </summary>
        public static LocalisableString Disabled => new TranslatableString(getKey(@"disabled"), "Disabled");

        /// <summary>
        /// "UI scaling"
        /// </summary>
        public static LocalisableString UIScaling => new TranslatableString(getKey(@"ui_scaling"), @"UI scaling");

        /// <summary>
        /// "Audio tracks"
        /// </summary>
        public static LocalisableString AudioLanguage => new TranslatableString(getKey(@"audio_language"), @"Audio tracks");

        /// <summary>
        /// "Adjust pitch on speed change"
        /// </summary>
        public static LocalisableString AdjustPitchOnSpeedChange => new TranslatableString(getKey(@"adjust_pitch_on_speed_change"), @"Adjust pitch on speed change");

        /// <summary>
        /// "{0} views  {1}"
        /// </summary>
        public static LocalisableString VideoMetadataDescWithoutChannelName(string views, string daysAgo) => new TranslatableString(getKey(@"video_metadata_desc_without_channel_name"), "{0} views  {1}", views, daysAgo);

        /// <summary>
        /// "Comments ({0})"
        /// </summary>
        public static LocalisableString Comments(LocalisableString count) => new TranslatableString(getKey(@"comments"), "Comments ({0})", count);

        /// <summary>
        /// "Live chat replay ({0})"
        /// </summary>
        public static LocalisableString LiveChatReplay(LocalisableString count) => new TranslatableString(getKey(@"live_chat_replay"), "Live chat replay ({0})", count);

        /// <summary>
        /// "No chat messages here..."
        /// </summary>
        public static LocalisableString LiveChatReplayEmptyTitle => new TranslatableString(getKey(@"live_chat_replay_empty_title"), @"No chat messages here...");

        /// <summary>
        /// "Messages that appeared during the stream or premiere will show up here."
        /// </summary>
        public static LocalisableString LiveChatReplayEmptyDescription => new TranslatableString(getKey(@"live_chat_replay_empty_description"), @"Messages that appeared during the stream or premiere will show up here.");

        /// <summary>
        /// "Loading live chat replay..."
        /// </summary>
        public static LocalisableString LiveChatReplayLoading => new TranslatableString(getKey(@"live_chat_replay_loading"), @"Loading live chat replay...");

        /// <summary>
        /// "Live chat replay is not available for this video."
        /// </summary>
        public static LocalisableString LiveChatReplayUnavailable => new TranslatableString(getKey(@"live_chat_replay_unavailable"), @"Live chat replay is not available for this video.");

        /// <summary>
        /// "Niconico-style comments"
        /// </summary>
        public static LocalisableString NiconicoComments => new TranslatableString(getKey(@"niconico_comments"), @"Niconico-style comments");

        /// <summary>
        /// "Use closed caption font"
        /// </summary>
        public static LocalisableString NiconicoCommentsUseCaptionFont => new TranslatableString(getKey(@"niconico_comments_use_caption_font"), @"Use closed caption font");

        /// <summary>
        /// "Comment text colour"
        /// </summary>
        public static LocalisableString NiconicoCommentsTextColour => new TranslatableString(getKey(@"niconico_comments_text_colour"), @"Comment text colour");

        /// <summary>
        /// "Comment outline colour"
        /// </summary>
        public static LocalisableString NiconicoCommentsOutlineColour => new TranslatableString(getKey(@"niconico_comments_outline_colour"), @"Comment outline colour");

        /// <summary>
        /// "Comment font size"
        /// </summary>
        public static LocalisableString NiconicoCommentsFontSize => new TranslatableString(getKey(@"niconico_comments_font_size"), @"Comment font size");

        /// <summary>
        /// "Fade comments"
        /// </summary>
        public static LocalisableString NiconicoCommentsFade => new TranslatableString(getKey(@"niconico_comments_fade"), @"Fade comments");

        /// <summary>
        /// "SponsorBlock"
        /// </summary>
        public static LocalisableString SponsorBlock => new TranslatableString(getKey(@"sponsorblock"), @"SponsorBlock");

        /// <summary>
        /// "Skip sponsor segments"
        /// </summary>
        public static LocalisableString SponsorBlockEnabled => new TranslatableString(getKey(@"sponsorblock_enabled"), @"Skip sponsor segments");

        /// <summary>
        /// "The categories reported by the SponsorBlock community and the notification are applied immediately. Turning this off unmutes segments that are currently muted."
        /// </summary>
        public static LocalisableString SponsorBlockEnabledDescription => new TranslatableString(getKey(@"sponsorblock_enabled_description"),
            @"The categories reported by the SponsorBlock community and the notification are applied immediately. Turning this off unmutes segments that are currently muted.");

        /// <summary>
        /// "Skip segments automatically"
        /// </summary>
        public static LocalisableString SponsorBlockAutoSkip => new TranslatableString(getKey(@"sponsorblock_auto_skip"), @"Skip segments automatically");

        /// <summary>
        /// "When off, a button to skip each segment is shown instead."
        /// </summary>
        public static LocalisableString SponsorBlockAutoSkipDescription => new TranslatableString(getKey(@"sponsorblock_auto_skip_description"), @"When off, a button to skip each segment is shown instead.");

        /// <summary>
        /// "Skip categories"
        /// </summary>
        public static LocalisableString SponsorBlockCategories => new TranslatableString(getKey(@"sponsorblock_categories"), @"Skip categories");

        /// <summary>
        /// "Show a notification when a segment is skipped"
        /// </summary>
        public static LocalisableString SponsorBlockNotifyOnSkip => new TranslatableString(getKey(@"sponsorblock_notify_on_skip"), @"Show a notification when a segment is skipped");

        /// <summary>
        /// "Skipped segments are also marked on the seek bar."
        /// </summary>
        public static LocalisableString SponsorBlockNotifyOnSkipDescription => new TranslatableString(getKey(@"sponsorblock_notify_on_skip_description"), @"Skipped segments are also marked on the seek bar.");

        /// <summary>
        /// "Unmute muted segments"
        /// </summary>
        public static LocalisableString SponsorBlockUnMuteMutedSegments => new TranslatableString(getKey(@"sponsorblock_unmute_muted_segments"), @"Unmute muted segments");

        /// <summary>
        /// "DeArrow"
        /// </summary>
        public static LocalisableString DeArrow => new TranslatableString(getKey(@"dearrow"), @"DeArrow");

        /// <summary>
        /// "Use community titles and thumbnails"
        /// </summary>
        public static LocalisableString DeArrowEnabled => new TranslatableString(getKey(@"dearrow_enabled"), @"Use community titles and thumbnails");

        /// <summary>
        /// "Uses community-submitted YouTube titles and thumbnails everywhere they are shown: the player, Discord's rich presence, the window title, search results, playlists and the watch history. Videos without a submission show a frame of the video instead of the original thumbnail. Uses DeArrow data from https://sponsor.ajay.app/ under CC BY-NC-SA 4.0."
        /// </summary>
        public static LocalisableString DeArrowEnabledDescription => new TranslatableString(getKey(@"dearrow_enabled_description"),
            @"Uses community-submitted YouTube titles and thumbnails everywhere they are shown: the player, Discord's rich presence, the window title, search results, playlists and the watch history. Videos without a submission show a frame of the video instead of the original thumbnail. Uses DeArrow data from https://sponsor.ajay.app/ under CC BY-NC-SA 4.0.");

        /// <summary>
        /// "Original title format"
        /// </summary>
        public static LocalisableString DeArrowTitleCasing => new TranslatableString(getKey(@"dearrow_title_casing"), @"Original title format");

        /// <summary>
        /// "How the title of a video without a community submission is shown."
        /// </summary>
        public static LocalisableString DeArrowTitleCasingDescription => new TranslatableString(getKey(@"dearrow_title_casing_description"),
            @"How the title of a video without a community submission is shown. Words written entirely in upper case are always lowered.");

        /// <summary>
        /// "Keep the original"
        /// </summary>
        public static LocalisableString DeArrowTitleCasingOriginal => new TranslatableString(getKey(@"dearrow_title_casing_original"), @"Keep the original");

        /// <summary>
        /// "Title Case"
        /// </summary>
        public static LocalisableString DeArrowTitleCasingTitleCase => new TranslatableString(getKey(@"dearrow_title_casing_title_case"), @"Title Case");

        /// <summary>
        /// "Sentence case"
        /// </summary>
        public static LocalisableString DeArrowTitleCasingSentenceCase => new TranslatableString(getKey(@"dearrow_title_casing_sentence_case"), @"Sentence case");

        /// <summary>
        /// "Lower case"
        /// </summary>
        public static LocalisableString DeArrowTitleCasingLowerCase => new TranslatableString(getKey(@"dearrow_title_casing_lower_case"), @"Lower case");

        /// <summary>
        /// "Use frames of the videos as thumbnails"
        /// </summary>
        public static LocalisableString DeArrowFilmstripThumbnails => new TranslatableString(getKey(@"dearrow_filmstrip_thumbnails"), @"Use frames of the videos as thumbnails");

        /// <summary>
        /// "When off, only the thumbnails the community submitted replace the original ones."
        /// </summary>
        public static LocalisableString DeArrowFilmstripThumbnailsDescription => new TranslatableString(getKey(@"dearrow_filmstrip_thumbnails_description"),
            @"When off, only the thumbnails the community submitted replace the original ones.");

        /// <summary>
        /// "Skipped {0}"
        /// </summary>
        public static LocalisableString SponsorBlockSkipped(LocalisableString category) => new TranslatableString(getKey(@"sponsorblock_skipped"), @"Skipped {0}", category);

        /// <summary>
        /// "Undo skip"
        /// </summary>
        public static LocalisableString SponsorBlockUndoSkip => new TranslatableString(getKey(@"sponsorblock_undo_skip"), @"Undo skip");

        /// <summary>
        /// "Skip segment"
        /// </summary>
        public static LocalisableString SponsorBlockSkipNow => new TranslatableString(getKey(@"sponsorblock_skip_now"), @"Skip segment");

        /// <summary>
        /// "Segment: {0}"
        /// </summary>
        public static LocalisableString SponsorBlockSegmentFound(LocalisableString category) => new TranslatableString(getKey(@"sponsorblock_segment_found"), @"Segment: {0}", category);

        /// <summary>
        /// "Sponsored"
        /// </summary>
        public static LocalisableString SponsorBlockCategorySponsor => new TranslatableString(getKey(@"sponsorblock_category_sponsor"), @"Sponsored");

        /// <summary>
        /// "Self promotion"
        /// </summary>
        public static LocalisableString SponsorBlockCategorySelfPromo => new TranslatableString(getKey(@"sponsorblock_category_self_promo"), @"Self promotion");

        /// <summary>
        /// "Interaction reminder"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryInteraction => new TranslatableString(getKey(@"sponsorblock_category_interaction"), @"Interaction reminder");

        /// <summary>
        /// "Intro"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryIntro => new TranslatableString(getKey(@"sponsorblock_category_intro"), @"Intro");

        /// <summary>
        /// "Outro"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryOutro => new TranslatableString(getKey(@"sponsorblock_category_outro"), @"Outro");

        /// <summary>
        /// "Preview or recap"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryPreview => new TranslatableString(getKey(@"sponsorblock_category_preview"), @"Preview or recap");

        /// <summary>
        /// "Filler tangent"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryFiller => new TranslatableString(getKey(@"sponsorblock_category_filler"), @"Filler tangent");

        /// <summary>
        /// "Non-music section"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryMusicOfftopic => new TranslatableString(getKey(@"sponsorblock_category_music_offtopic"), @"Non-music section");

        /// <summary>
        /// "Highlight"
        /// </summary>
        public static LocalisableString SponsorBlockCategoryPoiHighlight => new TranslatableString(getKey(@"sponsorblock_category_poi_highlight"), @"Highlight");

        /// <summary>
        /// "Video dim level"
        /// </summary>
        public static LocalisableString VideoDimLevel => new TranslatableString(getKey(@"dim"), "Video dim level");

        /// <summary>
        /// "Translate to {0}"
        /// </summary>
        public static LocalisableString TranslateTo(LocalisableString targetLang) => new TranslatableString(getKey(@"translate_to"), "Translate to {0}", targetLang);

        /// <summary>
        /// "See original (Translated by Google)"
        /// </summary>
        public static LocalisableString TranslateViewOriginal => new TranslatableString(getKey(@"translate_view_original"), "See original (Translated by Google)");

        /// <summary>
        /// "{0} (Reply to {1})"
        /// </summary>
        public static LocalisableString CommentReply(string from, string to) => new TranslatableString(getKey(@"comment_reply"), "{0} (Reply to {1})", from, to);

        /// <summary>
        /// "You are running the latest release ({0})"
        /// </summary>
        public static LocalisableString RunningLatestRelease(string version) => new TranslatableString(getKey(@"running_latest_release"), @"You are running the latest release ({0})", version);

        /// <summary>
        /// "Updating AX Player ({0}%)"
        /// </summary>
        public static LocalisableString DownloadingUpdate(string percentage) => new TranslatableString(getKey(@"updating"), @"Updating AX Player ({0}%)", percentage);

        /// <summary>
        /// "The update is almost complete. Re-run AX Player to finish the update."
        /// </summary>
        public static LocalisableString RestartRequired => new TranslatableString(getKey(@"restart_required"), "The update is almost complete. Re-run AX Player to finish the update.");

        /// <summary>
        /// "Update failed!"
        /// </summary>
        public static LocalisableString UpdateFailed => new TranslatableString(getKey(@"update_failed"), "Update failed!");

        /// <summary>
        /// "Checking for update..."
        /// </summary>
        public static LocalisableString CheckingUpdate => new TranslatableString(getKey(@"checking_update"), "Checking for update...");

        /// <summary>
        /// "Check for updates"
        /// </summary>
        public static LocalisableString CheckUpdate => new TranslatableString(getKey(@"check_update"), "Check for updates");

        /// <summary>
        /// "Frame limiter"
        /// </summary>
        public static LocalisableString FrameLimiter => new TranslatableString(getKey(@"frame_limiter"), "Frame limiter");

        /// <summary>
        /// "Like count hidden by uploader"
        /// </summary>
        public static LocalisableString LikeCountHidden => new TranslatableString(getKey(@"like_count_hidden"), "Like count hidden by uploader");

        /// <summary>
        /// "Disabled by uploader"
        /// </summary>
        public static LocalisableString DisabledByUploader => new TranslatableString(getKey(@"disabled_by_uploader"), "Disabled by uploader");

        /// <summary>
        /// "Dislike count data is provided by the Return YouTube Dislike API."
        /// </summary>
        public static LocalisableString DislikeCounterCredits_v2 => new TranslatableString(getKey(@"dislike_counter_credits_v2"), @"Dislike count data is provided by the Return YouTube Dislike API.");

        /// <summary>
        /// "Default"
        /// </summary>
        public static LocalisableString Default => new TranslatableString(getKey(@"common_default"), "Default");

        /// <summary>
        /// "Show FPS"
        /// </summary>
        public static LocalisableString ShowFPS => new TranslatableString(getKey(@"show_fps"), "Show FPS");

        /// <summary>
        /// "Cannot play private videos."
        /// </summary>
        public static LocalisableString CannotPlayPrivateVideos => new TranslatableString(getKey(@"cannot_play_private_videos"), "Cannot play private videos.");

        /// <summary>
        /// "Play"
        /// </summary>
        public static LocalisableString Play => new TranslatableString(getKey(@"play"), "Play");

        /// <summary>
        /// "Pause"
        /// </summary>
        public static LocalisableString Pause => new TranslatableString(getKey(@"pause"), "Pause");

        /// <summary>
        /// "Playback speed: {0}"
        /// </summary>
        public static LocalisableString PlaybackSpeed(double value) => new TranslatableString(getKey(@"playback_speed"), "Playback speed: {0}", $@"{value:0.##}x");

        /// <summary>
        /// "Comments"
        /// </summary>
        public static LocalisableString CommentsWithoutCount => new TranslatableString(getKey(@"comments_without_count"), "Comments");

        /// <summary>
        /// "Setting the video quality to 8K may cause performance degradation, GPU overload, and driver crashes on some devices."
        /// </summary>
        public static LocalisableString VideoQuality8KWarning => new TranslatableString(getKey(@"video_quality_8k_warning"), "Setting the video quality to 8K may cause performance degradation, GPU overload, and driver crashes on some devices.");

        /// <summary>
        /// "Renderer"
        /// </summary>
        public static LocalisableString Renderer => new TranslatableString(getKey(@"renderer"), @"Renderer");

        /// <summary>
        /// "Exported logs!"
        /// </summary>
        public static LocalisableString LogsExportFinished => new TranslatableString(getKey(@"logs_export_finished"), @"Exported logs!");

        /// <summary>
        /// "Revert to default"
        /// </summary>
        public static LocalisableString RevertToDefault => new TranslatableString(getKey(@"revert_to_default"), @"Revert to default");

        /// <summary>
        /// "Everything"
        /// </summary>
        public static LocalisableString ScaleEverything => new TranslatableString(getKey(@"scale_everything"), @"Everything");

        /// <summary>
        /// "Video"
        /// </summary>
        public static LocalisableString ScaleVideo => new TranslatableString(getKey(@"scale_video"), @"Video");

        /// <summary>
        /// "Off"
        /// </summary>
        public static LocalisableString ScalingOff => new TranslatableString(getKey(@"scaling_off"), @"Off");

        /// <summary>
        /// "Screen scaling"
        /// </summary>
        public static LocalisableString ScreenScaling => new TranslatableString(getKey(@"screen_scaling"), @"Screen scaling");

        /// <summary>
        /// "Horizontal position"
        /// </summary>
        public static LocalisableString HorizontalPosition => new TranslatableString(getKey(@"horizontal_position"), @"Horizontal position");

        /// <summary>
        /// "Vertical position"
        /// </summary>
        public static LocalisableString VerticalPosition => new TranslatableString(getKey(@"vertical_position"), @"Vertical position");

        /// <summary>
        /// "Horizontal scale"
        /// </summary>
        public static LocalisableString HorizontalScale => new TranslatableString(getKey(@"horizontal_scale"), @"Horizontal scale");

        /// <summary>
        /// "Vertical scale"
        /// </summary>
        public static LocalisableString VerticalScale => new TranslatableString(getKey(@"vertical_scale"), @"Vertical scale");

        /// <summary>
        /// "Thumbnail dim"
        /// </summary>
        public static LocalisableString ThumbnailDim => new TranslatableString(getKey(@"thumbnail_dim"), @"Thumbnail dim");

        /// <summary>
        /// "Username display mode"
        /// </summary>
        public static LocalisableString UsernameDisplayMode => new TranslatableString(getKey(@"username_display_mode"), @"Username display mode");

        /// <summary>
        /// "Shrink app to avoid cameras and notches"
        /// </summary>
        public static LocalisableString ShrinkGameToSafeArea => new TranslatableString(getKey(@"shrink_game_to_safe_area"), @"Shrink app to avoid cameras and notches");

        /// <summary>
        /// "JPG (web-friendly)"
        /// </summary>
        public static LocalisableString Jpg => new TranslatableString(getKey(@"jpg_web_friendly"), @"JPG (web-friendly)");

        /// <summary>
        /// "PNG (lossless)"
        /// </summary>
        public static LocalisableString Png => new TranslatableString(getKey(@"png_lossless"), @"PNG (lossless)");

        /// <summary>
        /// "Screenshot saved!"
        /// </summary>
        public static LocalisableString ScreenshotSaved => new TranslatableString(getKey(@"screenshot_saved"), @"Screenshot saved!");

        /// <summary>
        /// "Screenshot"
        /// </summary>
        public static LocalisableString Screenshot => new TranslatableString(getKey(@"screenshot"), @"Screenshot");

        /// <summary>
        /// "Screenshot format"
        /// </summary>
        public static LocalisableString ScreenshotFormat => new TranslatableString(getKey(@"screenshot_format"), @"Screenshot format");

        /// <summary>
        /// "Show user interface in screenshots"
        /// </summary>
        public static LocalisableString ShowCursorInScreenshots => new TranslatableString(getKey(@"show_cursor_in_screenshots"), @"Show user interface in screenshots");

        /// <summary>
        /// "Prefer display username (2005~2022)"
        /// </summary>
        public static LocalisableString UsernameDisplayMode_DisplayName => new TranslatableString(getKey(@"username_display_mode_nickname"), @"Prefer display username (2005~2022)");

        /// <summary>
        /// "Prefer display handle (2022~)"
        /// </summary>
        public static LocalisableString UsernameDisplayMode_Handle => new TranslatableString(getKey(@"username_display_mode_handle"), @"Prefer display handle (2022~)");

        /// <summary>
        /// "Comment added."
        /// </summary>
        public static LocalisableString CommentAdded => new TranslatableString(getKey(@"comment_added"), "Comment added.");

        /// <summary>
        /// "Write comment..."
        /// </summary>
        public static LocalisableString CommentWith => new TranslatableString(getKey(@"comment_with"), "Write comment...");

        /// <summary>
        /// "Signed in to {0}"
        /// </summary>
        public static LocalisableString SignedIn(string username) => new TranslatableString(getKey(@"signed_in"), "Signed in to {0}", username);

        /// <summary>
        /// "Not logged in"
        /// </summary>
        public static LocalisableString SignedOut => new TranslatableString(getKey(@"signed_out"), "Not logged in");

        /// <summary>
        /// "Google account"
        /// </summary>
        public static LocalisableString GoogleAccount => new TranslatableString(getKey(@"google_account"), "Google account");

        /// <summary>
        /// "Search"
        /// </summary>
        public static LocalisableString Search => new TranslatableString(getKey(@"search"), "Search");

        /// <summary>
        /// "search..."
        /// </summary>
        public static LocalisableString SearchPlaceholder => new TranslatableString(getKey(@"search_placeholder"), "search...");

        /// <summary>
        /// "Search settings"
        /// </summary>
        public static LocalisableString SearchSettings => new TranslatableString(getKey(@"search_settings"), "Search settings");

        /// <summary>
        /// "Clear search"
        /// </summary>
        public static LocalisableString ClearSearch => new TranslatableString(getKey(@"clear_search"), "Clear search");

        /// <summary>
        /// "Search by voice"
        /// </summary>
        public static LocalisableString VoiceSearch => new TranslatableString(getKey(@"voice_search"), "Search by voice");

        /// <summary>
        /// "Listening... Speak now."
        /// </summary>
        public static LocalisableString VoiceSearchListening => new TranslatableString(getKey(@"voice_search_listening"), "Listening... Speak now.");

        /// <summary>
        /// "Voice search is not available on this device."
        /// </summary>
        public static LocalisableString VoiceSearchUnavailable => new TranslatableString(getKey(@"voice_search_unavailable"), "Voice search is not available on this device.");

        /// <summary>
        /// "No speech was recognized. Please try again."
        /// </summary>
        public static LocalisableString VoiceSearchNoSpeech => new TranslatableString(getKey(@"voice_search_no_speech"), "No speech was recognized. Please try again.");

        /// <summary>
        /// "Microphone access was denied. Allow microphone access in your system settings."
        /// </summary>
        public static LocalisableString VoiceSearchPermissionDenied => new TranslatableString(getKey(@"voice_search_permission_denied"), "Microphone access was denied. Allow microphone access in your system settings.");

        /// <summary>
        /// "Voice search failed. Please try again."
        /// </summary>
        public static LocalisableString VoiceSearchFailed => new TranslatableString(getKey(@"voice_search_failed"), "Voice search failed. Please try again.");

        /// <summary>
        /// "No settings match your search"
        /// </summary>
        public static LocalisableString NoMatchingSettings => new TranslatableString(getKey(@"no_matching_settings"), "No settings match your search");

        /// <summary>
        /// "View latest versions"
        /// </summary>
        public static LocalisableString ViewLatestVersions => new TranslatableString(getKey(@"view_latest_versions"), "View latest versions");

        /// <summary>
        /// "Report video"
        /// </summary>
        public static LocalisableString Report => new TranslatableString(getKey(@"report"), "Report video");

        /// <summary>
        /// "What's going on?"
        /// </summary>
        public static LocalisableString WhatsGoingOn => new TranslatableString(getKey(@"whats_going_on"), "What's going on?");

        /// <summary>
        /// "We'll check for all Community Guidelines, so don't worry about making the perfect choice."
        /// </summary>
        public static LocalisableString ReportDesc => new TranslatableString(getKey(@"report_desc"), "We'll check for all Community Guidelines, so don't worry about making the perfect choice.");

        /// <summary>
        /// "Reason"
        /// </summary>
        public static LocalisableString ReportReason => new TranslatableString(getKey(@"report_reason"), "Reason");

        /// <summary>
        /// "Detailed reason"
        /// </summary>
        public static LocalisableString ReportSubReason => new TranslatableString(getKey(@"report_sub_reason"), "Detailed reason");

        /// <summary>
        /// "Submit"
        /// </summary>
        public static LocalisableString Submit => new TranslatableString(getKey(@"submit"), "Submit");

        /// <summary>
        /// "Thank you for your submission."
        /// </summary>
        public static LocalisableString ReportSuccess => new TranslatableString(getKey(@"report_success"), "Thank you for your submission.");

        /// <summary>
        /// "Description"
        /// </summary>
        public static LocalisableString Description => new TranslatableString(getKey(@"description"), "Description");

        /// <summary>
        /// "Windowed"
        /// </summary>
        public static LocalisableString Windowed => new TranslatableString(getKey(@"windowed"), "Windowed");

        /// <summary>
        /// "Borderless"
        /// </summary>
        public static LocalisableString Borderless => new TranslatableString(getKey(@"borderless"), "Borderless");

        /// <summary>
        /// "Fullscreen"
        /// </summary>
        public static LocalisableString Fullscreen => new TranslatableString(getKey(@"fullscreen"), "Fullscreen");

        /// <summary>
        /// "VSync"
        /// </summary>
        public static LocalisableString VSync => new TranslatableString(getKey(@"vertical_sync"), "VSync");

        /// <summary>
        /// "2x refresh rate"
        /// </summary>
        public static LocalisableString RefreshRate2X => new TranslatableString(getKey(@"refresh_rate_2x"), "2x refresh rate");

        /// <summary>
        /// "4x refresh rate"
        /// </summary>
        public static LocalisableString RefreshRate4X => new TranslatableString(getKey(@"refresh_rate_4x"), "4x refresh rate");

        /// <summary>
        /// "8x refresh rate"
        /// </summary>
        public static LocalisableString RefreshRate8X => new TranslatableString(getKey(@"refresh_rate_8x"), "8x refresh rate");

        /// <summary>
        /// "Basically unlimited"
        /// </summary>
        public static LocalisableString Unlimited => new TranslatableString(getKey(@"unlimited"), "Basically unlimited");

        /// <summary>
        /// "Always use original audio"
        /// </summary>
        public static LocalisableString AlwaysUseOriginalAudio => new TranslatableString(getKey(@"always_use_original_audio"), "Always use original audio");

        /// <summary>
        /// "No description has been added to this video."
        /// </summary>
        public static LocalisableString NoDescription => new TranslatableString(getKey(@"no_description"), "No description has been added to this video.");

        /// <summary>
        /// "View changelog for {0}"
        /// </summary>
        public static LocalisableString ViewChangelog(string version) => new TranslatableString(getKey(@"view_version_desc"), "View changelog for {0}", version);

        /// <summary>
        /// "Automatic"
        /// </summary>
        public static LocalisableString RenderTypeAutomatic => new TranslatableString(getKey(@"render_type_automatic"), "Automatic");

        /// <summary>
        /// "Automatic ({0})"
        /// </summary>
        public static LocalisableString RenderTypeAutomaticIsUse(string rendererName) => new TranslatableString(getKey(@"render_type_automatic_is_use"), "Automatic ({0})", rendererName);

        /// <summary>
        /// "Always use system cursor"
        /// </summary>
        public static LocalisableString UseSystemCursor => new TranslatableString(getKey(@"use_system_cursor"), "Always use system cursor");

        /// <summary>
        /// "Use experimental audio mode"
        /// </summary>
        public static LocalisableString WasapiLabel => new TranslatableString(getKey(@"wasapi_label"), @"Use experimental audio mode");

        /// <summary>
        /// "This will attempt to initialise the audio engine in a lower latency mode."
        /// </summary>
        public static LocalisableString WasapiTooltip => new TranslatableString(getKey(@"wasapi_tooltip"), @"This will attempt to initialise the audio engine in a lower latency mode.");

        /// <summary>
        /// "Output device"
        /// </summary>
        public static LocalisableString OutputDevice => new TranslatableString(getKey(@"output_device"), @"Output device");

        /// <summary>
        /// "Volume"
        /// </summary>
        public static LocalisableString Volume => new TranslatableString(getKey(@"volume"), @"Volume");

        /// <summary>
        /// "Debug"
        /// </summary>
        public static LocalisableString Debug => new TranslatableString(getKey(@"debug"), @"Debug");

        /// <summary>
        /// "Show log overlay"
        /// </summary>
        public static LocalisableString ShowLogOverlay => new TranslatableString(getKey(@"show_log_overlay"), @"Show log overlay");

        /// <summary>
        /// "Bypass front-to-back render pass"
        /// </summary>
        public static LocalisableString BypassFTBRenderPass => new TranslatableString(getKey(@"bypass_ftb_render_pass"), @"Bypass front-to-back render pass");

        /// <summary>
        /// "GC mode"
        /// </summary>
        public static LocalisableString GC_Mode => new TranslatableString(getKey(@"gc_mode"), @"GC mode");

        /// <summary>
        /// "Clear all caches"
        /// </summary>
        public static LocalisableString ClearAllCaches => new TranslatableString(getKey(@"clear_all_caches"), @"Clear all caches");

        /// <summary>
        /// "Load from playlist ID or URL"
        /// </summary>
        public static LocalisableString LoadFromPlaylistId => new TranslatableString(getKey(@"load_from_playlist_id"), "Load from playlist ID or URL");

        /// <summary>
        /// "Load Playlist"
        /// </summary>
        public static LocalisableString LoadPlaylist => new TranslatableString(getKey(@"load_playlist"), "Load Playlist");

        /// <summary>
        /// "Playlists"
        /// </summary>
        public static LocalisableString Playlists => new TranslatableString(getKey(@"playlists"), "Playlists");

        /// <summary>
        /// "Previous video"
        /// </summary>
        public static LocalisableString PreviousVideo => new TranslatableString(getKey(@"previous_video"), "Previous video");

        /// <summary>
        /// "Next video"
        /// </summary>
        public static LocalisableString NextVideo => new TranslatableString(getKey(@"next_video"), "Next video");

        /// <summary>
        /// "Hardware acceleration via GPU is enabled. If you experience any issues, please keep hardware acceleration disabled for now."
        /// </summary>
        public static LocalisableString HardwareAccelerationEnabledNote => new TranslatableString(getKey(@"hw_acceleration_enabled_note"), "Hardware acceleration via GPU is enabled. If you experience any issues, please keep hardware acceleration disabled for now.");

        /// <summary>
        /// "Audio effects"
        /// </summary>
        public static LocalisableString AudioEffects => new TranslatableString(getKey(@"audio_effects"), "Audio effects");

        /// <summary>
        /// "Equalizer"
        /// </summary>
        public static LocalisableString Equalizer => new TranslatableString(getKey(@"equalizer"), "Equalizer");

        /// <summary>
        /// "Equalization"
        /// </summary>
        public static LocalisableString Equalization => new TranslatableString(getKey(@"audio_effects_equalization"), "Equalization");

        /// <summary>
        /// "Spatial"
        /// </summary>
        public static LocalisableString Spatial => new TranslatableString(getKey(@"audio_effects_spatial"), "Spatial");

        /// <summary>
        /// "Delay & modulation"
        /// </summary>
        public static LocalisableString DelayAndModulation => new TranslatableString(getKey(@"audio_effects_delay_modulation"), "Delay & modulation");

        /// <summary>
        /// "Distortion & lo-fi"
        /// </summary>
        public static LocalisableString DistortionAndLoFi => new TranslatableString(getKey(@"audio_effects_distortion_lofi"), "Distortion & lo-fi");

        /// <summary>
        /// "Vocal"
        /// </summary>
        public static LocalisableString Vocal => new TranslatableString(getKey(@"audio_effects_vocal"), "Vocal");

        /// <summary>
        /// "Reverb"
        /// </summary>
        public static LocalisableString ReverbEffect => new TranslatableString(getKey(@"reverb"), "Reverb");

        /// <summary>
        /// "Wet mix"
        /// </summary>
        public static LocalisableString WetMix => new TranslatableString(getKey(@"reverb_wet_mix"), "Wet mix");

        /// <summary>
        /// "Stereo width"
        /// </summary>
        public static LocalisableString StereoWidth => new TranslatableString(getKey(@"reverb_stereo_width"), "Stereo width");

        /// <summary>
        /// "High frequency damping"
        /// </summary>
        public static LocalisableString HighFreqDamp => new TranslatableString(getKey(@"reverb_high_frequency_damping"), "High frequency damping");

        /// <summary>
        /// "Room size"
        /// </summary>
        public static LocalisableString RoomSize => new TranslatableString(getKey(@"reverb_room_size"), "Room size");

        /// <summary>
        /// "Rotate rate"
        /// </summary>
        public static LocalisableString RotateParameters_fRate => new TranslatableString(getKey(@"audio_effect_rotate_rate"), "Rotate rate");

        /// <summary>
        /// "3D rotate effect"
        /// </summary>
        public static LocalisableString RotateParameters_Enabled => new TranslatableString(getKey(@"audio_effect_rotate_enabled"), "3D rotate effect");

        /// <summary>
        /// "Dry mix"
        /// </summary>
        public static LocalisableString DryMix => new TranslatableString(getKey(@"echo_dry_mix"), "Dry mix");

        /// <summary>
        /// "Wet mix"
        /// </summary>
        public static LocalisableString EchoWetMix => new TranslatableString(getKey(@"echo_wet_mix"), "Wet mix"); //separated from reverb_wet_mix

        /// <summary>
        /// "Feedback"
        /// </summary>
        public static LocalisableString EchoFeedback => new TranslatableString(getKey(@"echo_feedback"), "Feedback");

        /// <summary>
        /// "Delay"
        /// </summary>
        public static LocalisableString EchoDelay => new TranslatableString(getKey(@"echo_delay"), "Delay");

        /// <summary>
        /// "Echo"
        /// </summary>
        public static LocalisableString EchoEffect => new TranslatableString(getKey(@"echo_effect"), "Echo");

        /// <summary>
        /// "Distortion"
        /// </summary>
        public static LocalisableString DistortionEffect => new TranslatableString(getKey(@"distortion_effect"), "Distortion");

        /// <summary>
        /// "Distortion volume"
        /// </summary>
        public static LocalisableString DistortionVolume => new TranslatableString(getKey(@"distortion_volume"), "Distortion volume");

        /// <summary>
        /// "Video bloom level"
        /// </summary>
        public static LocalisableString VideoBloomLevel => new TranslatableString(getKey(@"bloom"), "Video bloom level");

        /// <summary>
        /// "Chromatic aberration effect strength"
        /// </summary>
        public static LocalisableString ChromaticAberration => new TranslatableString(getKey(@"chromatic_aberration"), "Chromatic aberration effect strength");

        /// <summary>
        /// "Visual effects"
        /// </summary>
        public static LocalisableString VisualEffects => new TranslatableString(getKey(@"visual_effects"), "Visual effects");

        /// <summary>
        /// "Video grayscale level"
        /// </summary>
        public static LocalisableString VideoGrayscaleLevel => new TranslatableString(getKey(@"grayscale"), "Video grayscale level");

        /// <summary>
        /// "Video hue shift"
        /// </summary>
        public static LocalisableString VideoHueShift => new TranslatableString(getKey(@"hue_shift"), "Video hue shift");

        /// <summary>
        /// "CRT video effect"
        /// </summary>
        public static LocalisableString CRTVideoEffect => new TranslatableString(getKey(@"crt_video_effect"), "CRT video effect");

        /// <summary>
        /// "80s TV effect"
        /// </summary>
        public static LocalisableString EightiesTvEffect => new TranslatableString(getKey(@"eighties_tv_effect"), "80s TV effect");

        /// <summary>
        /// "50s TV effect"
        /// </summary>
        public static LocalisableString FiftiesTvEffect => new TranslatableString(getKey(@"fifties_tv_effect"), "50s TV effect");

        /// <summary>
        /// "80s TV effect strength"
        /// </summary>
        public static LocalisableString EightiesTvIntensity => new TranslatableString(getKey(@"eighties_tv_intensity"), "80s TV effect strength");

        /// <summary>
        /// "80s TV screen curvature"
        /// </summary>
        public static LocalisableString EightiesTvCurvature => new TranslatableString(getKey(@"eighties_tv_curvature"), "80s TV screen curvature");

        /// <summary>
        /// "80s TV tape noise"
        /// </summary>
        public static LocalisableString EightiesTvNoise => new TranslatableString(getKey(@"eighties_tv_noise"), "80s TV tape noise");

        /// <summary>
        /// "Video interpolation strength"
        /// </summary>
        public static LocalisableString VideoInterpolation => new TranslatableString(getKey(@"video_interpolation"), "Video interpolation strength");

        /// <summary>
        /// "Video motion blur strength"
        /// </summary>
        public static LocalisableString VideoMotionBlur => new TranslatableString(getKey(@"video_motion_blur"), "Video motion blur strength");

        /// <summary>
        /// "Discord Rich Presence"
        /// </summary>
        public static LocalisableString DiscordRichPresence => new TranslatableString(getKey(@"discord_rich_presence"), @"Discord Rich Presence");

        /// <summary>
        /// "Hide video information"
        /// </summary>
        public static LocalisableString HideIdentifiableInformation => new TranslatableString(getKey(@"hide_identifiable_information"), @"Hide video information");

        /// <summary>
        /// "Full"
        /// </summary>
        public static LocalisableString DiscordPresenceFull => new TranslatableString(getKey(@"discord_presence_full"), @"Full");

        /// <summary>
        /// "Off"
        /// </summary>
        public static LocalisableString DiscordPresenceOff => new TranslatableString(getKey(@"discord_presence_off"), @"Off");

        /// <summary>
        /// "Cancel"
        /// </summary>
        public static LocalisableString Cancel => new TranslatableString(getKey(@"cancel"), @"Cancel");

        /// <summary>
        /// "Yes"
        /// </summary>
        public static LocalisableString Yes => new TranslatableString(getKey(@"yes"), @"Yes");

        /// <summary>
        /// "Are you sure you want to unsubscribe this channel?"
        /// </summary>
        public static LocalisableString UnsubscribeDesc => new TranslatableString(getKey(@"unsubscribe_desc"), @"Are you sure you want to unsubscribe this channel?");

        /// <summary>
        /// "Subscribe"
        /// </summary>
        public static LocalisableString Subscribe => new TranslatableString(getKey(@"subscribe"), @"Subscribe");

        /// <summary>
        /// "Unsubscribe"
        /// </summary>
        public static LocalisableString Unsubscribe => new TranslatableString(getKey(@"unsubscribe"), @"Unsubscribe");

        /// <summary>
        /// "Subscription removed."
        /// </summary>
        public static LocalisableString SubscriptionRemoved => new TranslatableString(getKey(@"subscription_removed"), @"Subscription removed.");

        /// <summary>
        /// "Subscription added."
        /// </summary>
        public static LocalisableString SubscriptionAdded => new TranslatableString(getKey(@"subscription_added"), @"Subscription added.");

        /// <summary>
        /// "Closed captions"
        /// </summary>
        public static LocalisableString ClosedCaptions => new TranslatableString(getKey(@"closed_captions"), @"Closed captions");

        /// <summary>
        /// "Summarize video"
        /// </summary>
        public static LocalisableString SummarizeViaGPT => new TranslatableString(getKey(@"summarize_via_gpt"), @"Summarize video");

        /// <summary>
        /// "{0} Summarize this video"
        /// </summary>
        public static LocalisableString GPTSummarizePrompt(LocalisableString videoUrl) => new TranslatableString(getKey(@"gpt_summarize_prompt"), @"{0} Summarize this video", videoUrl);

        /// <summary>
        /// "Public"
        /// </summary>
        public static LocalisableString Public => new TranslatableString(getKey(@"public"), @"Public");

        /// <summary>
        /// "Unlisted"
        /// </summary>
        public static LocalisableString Unlisted => new TranslatableString(getKey(@"unlisted"), @"Unlisted");

        /// <summary>
        /// "Private"
        /// </summary>
        public static LocalisableString Private => new TranslatableString(getKey(@"private"), @"Private");

        /// <summary>
        /// "Save"
        /// </summary>
        public static LocalisableString Save => new TranslatableString(getKey(@"save"), @"Save");

        /// <summary>
        /// "Save or remove"
        /// </summary>
        public static LocalisableString SaveOrRemove => new TranslatableString(getKey(@"save_or_remove"), @"Save or remove");

        /// <summary>
        /// "Save location"
        /// </summary>
        public static LocalisableString SaveLocation => new TranslatableString(getKey(@"save_location"), @"Save location");

        /// <summary>
        /// "Add new playlist"
        /// </summary>
        public static LocalisableString AddNewPlaylist => new TranslatableString(getKey(@"add_new_playlist"), @"Add new playlist");

        /// <summary>
        /// "Privacy status"
        /// </summary>
        public static LocalisableString PrivacyStatus => new TranslatableString(getKey(@"privacy_status"), @"Privacy status");

        /// <summary>
        /// "Enter title here"
        /// </summary>
        public static LocalisableString TitlePlaceholder => new TranslatableString(getKey(@"title_placeholder"), @"Enter title here");

        /// <summary>
        /// "Title"
        /// </summary>
        public static LocalisableString Title => new TranslatableString(getKey(@"title"), @"Title");

        /// <summary>
        /// "Create"
        /// </summary>
        public static LocalisableString Create => new TranslatableString(getKey(@"create"), @"Create");

        /// <summary>
        /// "Added current video to playlist {0}."
        /// </summary>
        public static LocalisableString VideoSavedToPlaylist(string playlistName) => new TranslatableString(getKey(@"video_saved_to_playlist"), @"Added current video to playlist {0}.", playlistName);

        /// <summary>
        /// "Removed current video from playlist {0}."
        /// </summary>
        public static LocalisableString VideoRemovedFromPlaylist(string playlistName) => new TranslatableString(getKey(@"video_removed_from_playlist"), @"Removed current video from playlist {0}.", playlistName);

        /// <summary>
        /// "Menu"
        /// </summary>
        public static LocalisableString Menu => new TranslatableString(getKey(@"menu"), @"Menu");

        /// <summary>
        /// "Exit"
        /// </summary>
        public static LocalisableString Exit => new TranslatableString(getKey(@"exit"), @"Exit");

        /// <summary>
        /// "Normalize Audio"
        /// </summary>
        public static LocalisableString AudioNormalization => new TranslatableString(getKey(@"audio_normalization"), @"Normalize Audio");

        /// <summary>
        /// "Use SDL3 host (Experimental)"
        /// </summary>
        public static LocalisableString UseSDL3 => new TranslatableString(getKey(@"use_sdl3_host"), "Use SDL3 host (Experimental)");

        /// <summary>
        /// "Logout"
        /// </summary>
        public static LocalisableString Logout => new TranslatableString(getKey(@"logout"), @"Logout");

        /// <summary>
        /// "View channel"
        /// </summary>
        public static LocalisableString ViewChannel => new TranslatableString(getKey(@"view_channel"), @"View channel");

        /// <summary>
        /// "video not loaded!"
        /// </summary>
        public static LocalisableString VideoNotLoaded => new TranslatableString(getKey(@"video_not_loaded"), @"video not loaded!");

        /// <summary>
        /// "please load a video to watch!"
        /// </summary>
        public static LocalisableString VideoNotLoadedDesc => new TranslatableString(getKey(@"video_not_loaded_desc"), @"please load a video to watch!");

        /// <summary>
        /// "My playlists"
        /// </summary>
        public static LocalisableString MyPlaylists => new TranslatableString(getKey(@"my_playlists"), @"My playlists");

        /// <summary>
        /// "Watch history"
        /// </summary>
        public static LocalisableString WatchHistory => new TranslatableString(getKey(@"watch_history"), @"Watch history");

        /// <summary>
        /// "Load more"
        /// </summary>
        public static LocalisableString WatchHistoryLoadMore => new TranslatableString(getKey(@"watch_history_load_more"), @"Load more");

        /// <summary>
        /// "No watch history yet..."
        /// </summary>
        public static LocalisableString WatchHistoryEmptyTitle => new TranslatableString(getKey(@"watch_history_empty_title"), @"No watch history yet...");

        /// <summary>
        /// "Videos you watch will show up here."
        /// </summary>
        public static LocalisableString WatchHistoryEmptyDescription => new TranslatableString(getKey(@"watch_history_empty_description"), @"Videos you watch will show up here.");

        /// <summary>
        /// "playlist not loaded!"
        /// </summary>
        public static LocalisableString PlaylistNotLoaded => new TranslatableString(getKey(@"playlist_not_loaded"), @"playlist not loaded!");

        /// <summary>
        /// "please load a playlist to watch!"
        /// </summary>
        public static LocalisableString PlaylistNotLoadedDesc => new TranslatableString(getKey(@"playlist_not_loaded_desc"), @"please load a playlist to watch!");

        /// <summary>
        /// "Exit options"
        /// </summary>
        public static LocalisableString ExitOptions => new TranslatableString(getKey(@"exit_options"), @"Exit options");

        /// <summary>
        /// "Power off system"
        /// </summary>
        public static LocalisableString PowerOff => new TranslatableString(getKey(@"power_off"), @"Power off system");

        /// <summary>
        /// "Restart system"
        /// </summary>
        public static LocalisableString Restart => new TranslatableString(getKey(@"restart_system"), @"Restart system");

        /// <summary>
        /// "Audio quality"
        /// </summary>
        public static LocalisableString AudioQuality => new TranslatableString(getKey(@"audio_quality"), @"Audio quality");

        /// <summary>
        /// "Prefer high quality"
        /// </summary>
        public static LocalisableString PreferHighQualityAudio => new TranslatableString(getKey(@"prefer_high_quality_audio"), "Prefer high quality");

        /// <summary>
        /// "Prefer opus codecs first"
        /// </summary>
        public static LocalisableString PreferOpus => new TranslatableString(getKey(@"prefer_opus"), @"Prefer opus codecs first");

        /// <summary>
        /// "Prefer mp4a codecs first"
        /// </summary>
        public static LocalisableString PreferMp4a => new TranslatableString(getKey(@"prefer_mp4a"), @"Prefer mp4a codecs first");

        /// <summary>
        /// "Low quality"
        /// </summary>
        public static LocalisableString LowQuality => new TranslatableString(getKey(@"low_quality"), @"Low quality");

        /// <summary>
        /// "Action when the close button is pressed"
        /// </summary>
        public static LocalisableString CloseButtonAction => new TranslatableString(getKey(@"close_button_action"), @"Action when the close button is pressed");

        /// <summary>
        /// "Hide to tray icon"
        /// </summary>
        public static LocalisableString HideToTrayIcon => new TranslatableString(getKey(@"hide_to_tray_icon"), @"Hide to tray icon");

        /// <summary>
        /// "Close the app"
        /// </summary>
        public static LocalisableString CloseApp => new TranslatableString(getKey(@"close_app"), @"Close the app");

        /// <summary>
        /// "Repeat On/Off"
        /// </summary>
        public static LocalisableString Repeat => new TranslatableString(getKey(@"repeat"), @"Repeat On/Off");

        /// <summary>
        /// "When you log in, you may see an "Google hasn’t verified this app" screen. Please feel free to log in."
        /// </summary>
        public static LocalisableString OAuthNote => new TranslatableString(getKey(@"oauth_note"), @"When you log in, you may see an ""Google hasn’t verified this app"" screen. Please feel free to log in.");

        /// <summary>
        /// "System volume"
        /// </summary>
        public static LocalisableString SystemVolume => new TranslatableString(getKey(@"system_volume"), "System volume");

        /// <summary>
        /// "System volume ({0})"
        /// </summary>
        public static LocalisableString SystemVolumeWithDevice(string deviceName) => new TranslatableString(getKey(@"system_volume_with_device"), "System volume ({0})", deviceName);

        /// <summary>
        /// "App colour scheme"
        /// </summary>
        public static LocalisableString ColourScheme => new TranslatableString(getKey(@"colour_scheme"), "App colour scheme");

        /// <summary>
        /// "Dark mode"
        /// </summary>
        public static LocalisableString DarkMode => new TranslatableString(getKey(@"dark_mode"), "Dark mode");

        /// <summary>
        /// "Circle"
        /// </summary>
        public static LocalisableString Circle => new TranslatableString(getKey(@"circle"), @"Circle");

        /// <summary>
        /// "Rounded square"
        /// </summary>
        public static LocalisableString Square => new TranslatableString(getKey(@"square"), @"Rounded square");

        /// <summary>
        /// "Profile image shape"
        /// </summary>
        public static LocalisableString ProfileImageShape => new TranslatableString(getKey(@"profile_image_shape"), @"Profile image shape");

        /// <summary>
        /// "Sort by"
        /// </summary>
        public static LocalisableString SortDefault => new TranslatableString(getKey(@"sort_title"), @"Sort by");

        /// <summary>
        /// "Top"
        /// </summary>
        public static LocalisableString CommentsSortTop => new TranslatableString(getKey(@"sort_top"), @"Top");

        /// <summary>
        /// "Newest"
        /// </summary>
        public static LocalisableString CommentsSortNewest => new TranslatableString(getKey(@"sort_newest"), @"Newest");

        /// <summary>
        /// "User interface"
        /// </summary>
        public static LocalisableString UserInterface => new TranslatableString(getKey(@"user_interface"), @"User interface");

        /// <summary>
        /// "No comments here..."
        /// </summary>
        public static LocalisableString NoComments => new TranslatableString(getKey(@"no_comments"), @"No comments here...");

        /// <summary>
        /// "well played👍"
        /// </summary>
        public static LocalisableString NoCommentsDesc => new TranslatableString(getKey(@"no_comments_desc"), @"well played👍");

        /// <summary>
        /// "Mute system sounds"
        /// </summary>
        public static LocalisableString SystemMute => new TranslatableString(getKey(@"system_sound_mute"), @"Mute system sounds");

        /// <summary>
        /// "This setting mutes AX Player sounds and other apps, and system sounds."
        /// </summary>
        public static LocalisableString SystemMuteDesc => new TranslatableString(getKey(@"system_sound_mute_desc"), @"This setting mutes AX Player sounds and other apps, and system sounds.");

        /// <summary>
        /// "Send a feedback"
        /// </summary>
        public static LocalisableString ReportBugs => new TranslatableString(getKey(@"report_bugs"), @"Send a feedback");

        /// <summary>
        /// "Send a feedback with the app to the developers."
        /// </summary>
        public static LocalisableString ReportBugsDesc => new TranslatableString(getKey(@"report_bugs_desc"), @"Send a feedback with the app to the developers.");

        /// <summary>
        /// "Discord is not installed. Please install Discord and share your activities with your friends!"
        /// </summary>
        public static LocalisableString DiscordNotInstalled => new TranslatableString(getKey(@"discord_not_installed"), @"Discord is not installed. Please install Discord and share your activities with your friends!");

        /// <summary>
        /// "Release stream"
        /// </summary>
        public static LocalisableString ReleaseStream => new TranslatableString(getKey(@"release_stream"), @"Release stream");

        /// <summary>
        /// "Stable"
        /// </summary>
        public static LocalisableString Stable => new TranslatableString(getKey(@"release_stream_stable"), @"Stable");

        /// <summary>
        /// "Beta build (unstable)"
        /// </summary>
        public static LocalisableString Beta => new TranslatableString(getKey(@"release_stream_beta"), @"Beta build (unstable)");

        /// <summary>
        /// "Video quality ({0})"
        /// </summary>
        public static LocalisableString VideoQualityWithLabel(string quality) => new TranslatableString(getKey(@"video_quality_with_label"), @"Video quality ({0})", quality);

        /// <summary>
        /// "Audio quality ({0})"
        /// </summary>
        public static LocalisableString AudioQualityWithLabel(string quality) => new TranslatableString(getKey(@"audio_quality_with_label"), @"Audio quality ({0})", quality);

        /// <summary>
        /// "Jump to {0}"
        /// </summary>
        public static LocalisableString JumpTo(string timestamp) => new TranslatableString(getKey(@"jump_to"), @"Jump to {0}", timestamp);

        /// <summary>
        /// "Edit playlist"
        /// </summary>
        public static LocalisableString EditPlaylist => new TranslatableString(getKey(@"edit_playlist"), @"Edit playlist");

        /// <summary>
        /// "Apply"
        /// </summary>
        public static LocalisableString Apply => new TranslatableString(getKey(@"apply"), @"Apply");

        /// <summary>
        /// "Download video"
        /// </summary>
        public static LocalisableString DownloadVideo => new TranslatableString(getKey(@"download_video"), @"Download video");

        /// <summary>
        /// "Download"
        /// </summary>
        public static LocalisableString Download => new TranslatableString(getKey(@"download"), @"Download");

        /// <summary>
        /// "Downloading video stream: {0}"
        /// </summary>
        public static LocalisableString DownloadingVideoStream(string value) => new TranslatableString(getKey(@"downloading_video_stream"), @"Downloading video stream: {0}", value);

        /// <summary>
        /// "Downloading audio stream: {0}"
        /// </summary>
        public static LocalisableString DownloadingAudioStream(string value) => new TranslatableString(getKey(@"downloading_audio_stream"), @"Downloading audio stream: {0}", value);

        /// <summary>
        /// "Merging streams..."
        /// </summary>
        public static LocalisableString MergingStreams => new TranslatableString(getKey(@"merging_stream"), @"Merging streams...");

        /// <summary>
        /// "The download has been completed."
        /// </summary>
        public static LocalisableString DownloadCompleted => new TranslatableString(getKey(@"download_completed"), @"The download has been completed.");

        /// <summary>
        /// "UI Font"
        /// </summary>
        public static LocalisableString UIFont => new TranslatableString(getKey(@"ui_font"), @"UI Font");

        /// <summary>
        /// "Translating..."
        /// </summary>
        public static LocalisableString Translating => new TranslatableString(getKey(@"translating"), "Translating...");

        /// <summary>
        /// "{0} • {1} likes • {2} views • {3}"
        /// </summary>
        public static LocalisableString VideoMetadataDescWithLikeCount(string username, string likeCount, string views, string daysAgo) => new TranslatableString(getKey(@"video_metadata_desc_with_likecount"), "{0} • {1} likes • {2} views • {3}", username, likeCount, views, daysAgo);

        /// <summary>
        /// "Show video metadata on window title"
        /// </summary>
        public static LocalisableString ShowVideoMetadataOnWindowTitle => new TranslatableString(getKey(@"show_video_metadata_on_window_title"), "Show video metadata on window title");

        /// <summary>
        /// "Show version on window title"
        /// </summary>
        public static LocalisableString ShowVersionOnWindowTitle => new TranslatableString(getKey(@"show_version_on_window_title"), "Show version on window title");

        /// <summary>
        /// "Always show player control"
        /// </summary>
        public static LocalisableString PlayerControlPin => new TranslatableString(getKey(@"player_control_pin"), "Always show player control");

        /// <summary>
        /// "Vocal Remover (Experimental)"
        /// </summary>
        public static LocalisableString KaraokeMode => new TranslatableString(getKey(@"karaoke_mode"), "Vocal Remover (Experimental)");

        /// <summary>
        /// "Chorus"
        /// </summary>
        public static LocalisableString ChorusEffect => new TranslatableString(getKey(@"chorus_effect"), "Chorus");

        /// <summary>
        /// "Minimum sweep"
        /// </summary>
        public static LocalisableString ChorusMinSweep => new TranslatableString(getKey(@"chorus_min_sweep"), "Minimum sweep");

        /// <summary>
        /// "Maximum sweep"
        /// </summary>
        public static LocalisableString ChorusMaxSweep => new TranslatableString(getKey(@"chorus_max_sweep"), "Maximum sweep");

        /// <summary>
        /// "Rate"
        /// </summary>
        public static LocalisableString ChorusRate => new TranslatableString(getKey(@"chorus_rate"), "Rate");

        /// <summary>
        /// "Relevance"
        /// </summary>
        public static LocalisableString SearchSortRelevance => new TranslatableString(getKey(@"sort_relevance"), "Relevance");

        /// <summary>
        /// "Alphabet (A-Z)"
        /// </summary>
        public static LocalisableString SearchSortAlphabet => new TranslatableString(getKey(@"sort_alphabet"), "Alphabet (A-Z)");

        /// <summary>
        /// "Log in to send comments (Menu - Settings - Google account)"
        /// </summary>
        public static LocalisableString LoginToComment => new TranslatableString(getKey(@"login_to_comment"), "Log in to send comments (Menu - Settings - Google account)");

        /// <summary>
        /// "If you changes this settings, app will restart and applied."
        /// </summary>
        public static LocalisableString SettingsItem_RestartRequired => new TranslatableString(getKey(@"settings_item_restart_required"), "If you changes this settings, app will restart and applied.");

        /// <summary>
        /// "Video Settings"
        /// </summary>
        public static LocalisableString VideoSettings => new TranslatableString(getKey(@"video_settings"), "Video Settings");

        /// <summary>
        /// "Note that you've selected a device with an exclusive-access driver, which means that you won't be able to hear sounds from other apps while in use by AXPlayer. Also, to initialize it correctly, first ensure it's not being actively used by other applications. You may need to restart AX Player and wait a moment to for it de-initialize if you've just used it through other audio driver."
        /// </summary>
        public static LocalisableString AlsaExclusiveNotice => new TranslatableString(getKey(@"alsa_exclusive_notice"), @"Note that you've selected a device with an exclusive-access driver, which means that you won't be able to hear sounds from other apps while in use by AXPlayer. Also, to initialize it correctly, first ensure it's not being actively used by other applications. You may need to restart AX Player and wait a moment to for it de-initialize if you've just used it through other audio driver.");

        /// <summary>
        /// "Overlay SFX Type"
        /// </summary>
        public static LocalisableString SFXType => new TranslatableString(getKey(@"sfx_type"), "Overlay SFX Type");

        /// <summary>
        /// "New SFX"
        /// </summary>
        public static LocalisableString SFXNew => new TranslatableString(getKey(@"sfx_new"), "New SFX");

        /// <summary>
        /// "Legacy"
        /// </summary>
        public static LocalisableString SFXLegacy => new TranslatableString(getKey(@"sfx_legacy"), "Legacy");

        /// <summary>
        /// "Play Overlay SFX"
        /// </summary>
        public static LocalisableString PlayOverlaySFX => new TranslatableString(getKey(@"play_overlay_sfx"), "Play Overlay SFX");

        /// <summary>
        /// "Closed captions background opacity"
        /// </summary>
        public static LocalisableString CaptionBGOpacity => new TranslatableString(getKey(@"closed_captions_bg_opacity"), @"Closed captions background opacity");

        /// <summary>
        /// "This is how the subtitles appear."
        /// </summary>
        public static LocalisableString ClosedCaptionPreview => new TranslatableString(getKey(@"closed_captions_preview"), @"This is how the subtitles appear.");

        /// <summary>
        /// "I like this"
        /// </summary>
        public static LocalisableString LikeButton => new TranslatableString(getKey(@"like_button"), "I like this");

        /// <summary>
        /// "I dislike this"
        /// </summary>
        public static LocalisableString DislikeButton => new TranslatableString(getKey(@"dislike_button"), "I dislike this");

        /// <summary>
        /// "About AX Player"
        /// </summary>
        public static LocalisableString AppInfo => new TranslatableString(getKey(@"app_info"), "About AX Player");

        /// <summary>
        /// "View profile for {0}"
        /// </summary>
        public static LocalisableString YouTubeHandleViewProfile(string handle) => new TranslatableString(getKey(@"yt_handle_view_profile"), "View profile for {0}", handle);

        /// <summary>
        /// "Hashtag {0}"
        /// </summary>
        public static LocalisableString Hashtag(string handle) => new TranslatableString(getKey(@"hashtag"), "Hashtag {0}", handle);

        /// <summary>
        /// "View GitHub Profile"
        /// </summary>
        public static LocalisableString ViewGitHubProfile => new TranslatableString(getKey(@"view_github_profile"), "View GitHub Profile");

        /// <summary>
        /// "View more comments"
        /// </summary>
        public static LocalisableString ViewMoreComments => new TranslatableString(getKey(@"view_more_comments"), "View more comments");

        /// <summary>
        /// "Updates"
        /// </summary>
        public static LocalisableString Updates => new TranslatableString(getKey(@"updates"), "Updates");

        /// <summary>
        /// "Reduces latency by leveraging the NVIDIA Reflex API on NVIDIA GPUs. Recommended to have On, turn Off only if experiencing issues."
        /// </summary>
        public static LocalisableString ReflexHint => new TranslatableString(getKey(@"reflex_hint"), "Reduces latency by leveraging the NVIDIA Reflex API on NVIDIA GPUs. Recommended to have On, turn Off only if experiencing issues.");

        /// <summary>
        /// "Boost increases GPU power consumption and may increase latency in some cases. Disable Boost if experiencing issues."
        /// </summary>
        public static LocalisableString ReflexNotice => new TranslatableString(getKey(@"reflex_notice"), "Boost increases GPU power consumption and may increase latency in some cases. Disable Boost if experiencing issues.");

        /// <summary>
        /// "Off"
        /// </summary>
        public static LocalisableString ReflexOff => new TranslatableString(getKey(@"reflex_off"), "Off");

        /// <summary>
        /// "On"
        /// </summary>
        public static LocalisableString ReflexOn => new TranslatableString(getKey(@"reflex_on"), "On");

        /// <summary>
        /// "Boost"
        /// </summary>
        public static LocalisableString ReflexBoost => new TranslatableString(getKey(@"reflex_boost"), "Boost");

        /// <summary>
        /// "This features are experimental, have many bugs, and are not complete."
        /// </summary>
        public static LocalisableString SRV3Notice => new TranslatableString(getKey(@"srv3_notice"), "This features are experimental, have many bugs, and are not complete.");

        /// <summary>
        /// "Reset playback speed when loading a video"
        /// </summary>
        public static LocalisableString ResetPlaybackSpeedWhenLoadingAVideo => new TranslatableString(getKey(@"reset_playback_speed_when_loading_a_video"), "Reset playback speed when loading a video");

        /// <summary>
        /// "Smart crossfade"
        /// </summary>
        public static LocalisableString SmartCrossfade => new TranslatableString(getKey(@"smart_crossfade"), "Smart crossfade");

        /// <summary>
        /// "Skip silence between tracks"
        /// </summary>
        public static LocalisableString SmartCrossfadeSilenceTrim => new TranslatableString(getKey(@"smart_crossfade_silence_trim"), "Skip silence between tracks");

        /// <summary>
        /// "Maximum crossfade duration"
        /// </summary>
        public static LocalisableString SmartCrossfadeDuration => new TranslatableString(getKey(@"smart_crossfade_duration"), "Maximum crossfade duration");

        /// <summary>
        /// "Closed captions background colour"
        /// </summary>
        public static LocalisableString CaptionBGColour => new TranslatableString(getKey(@"closed_captions_bg_colour"), @"Closed captions background colour");

        /// <summary>
        /// "Closed captions corner radius"
        /// </summary>
        public static LocalisableString CaptionCornerRadius => new TranslatableString(getKey(@"closed_captions_radius"), @"Closed captions corner radius");

        /// <summary>
        /// "Use advanced subtitles style"
        /// </summary>
        public static LocalisableString AdvancedSubtitleStyle => new TranslatableString(getKey(@"advanced_subtitle_style"), @"Use advanced subtitles style");

        /// <summary>
        /// "Screenshot quality"
        /// </summary>
        public static LocalisableString ScreenshotQuality => new TranslatableString(getKey(@"screenshot_quality"), @"Screenshot quality");

        /// <summary>
        /// "Notifications"
        /// </summary>
        public static LocalisableString Notifications => new TranslatableString(getKey(@"notifications"), @"Notifications");

        /// <summary>
        /// "Audio tracks"
        /// </summary>
        public static LocalisableString AudioTracks => new TranslatableString(getKey(@"audio_tracks"), @"Audio tracks");

        /// <summary>
        /// "Vocal volume"
        /// </summary>
        public static LocalisableString KaraokeVocalVolume => new TranslatableString(getKey(@"karaoke_vocal_volume"), @"Vocal volume");

        /// <summary>
        /// "8-bit effect"
        /// </summary>
        public static LocalisableString EightBitEffectEnabled => new TranslatableString(getKey(@"eight_bit_effect_enabled"), @"8-bit effect");

        /// <summary>
        /// "Bit depth"
        /// </summary>
        public static LocalisableString BitDepth => new TranslatableString(getKey(@"bit_depth"), @"Bit depth");

        /// <summary>
        /// "Downsample ratio"
        /// </summary>
        public static LocalisableString DownsampleRatio => new TranslatableString(getKey(@"downsample_ratio"), @"Downsample ratio");

        /// <summary>
        /// "VSync (VRR low latency)"
        /// </summary>
        public static LocalisableString VSyncVRR => new TranslatableString(getKey(@"vertical_sync_vrr"), "VSync (VRR low latency)");

        /// <summary>
        /// "Preparing..."
        /// </summary>
        public static LocalisableString Preparing => new TranslatableString(getKey(@"preparing"), "Preparing...");

        /// <summary>
        /// "If the distortion volume exceeds 50%, sound quality loss will occur!"
        /// </summary>
        public static LocalisableString DistortionWarning => new TranslatableString(getKey(@"distortion_warning"), "If the distortion volume exceeds 50%, sound quality loss will occur!");

        /// <summary>
        /// "Modern"
        /// </summary>
        public static LocalisableString Modern => new TranslatableString(getKey(@"modern"), "Modern");

        /// <summary>
        /// "Player controller fade style"
        /// </summary>
        public static LocalisableString PlayerControllerFadeStyle => new TranslatableString(getKey(@"player_controller_fade_style"), "Player controller fade style");

        /// <summary>
        /// "Seek bar wave animation"
        /// </summary>
        public static LocalisableString WavySeekbar => new TranslatableString(getKey(@"wavy_seekbar"), "Seek bar wave animation");

        /// <summary>
        /// "Use legacy audio mode"
        /// </summary>
        public static LocalisableString LegacyAudioLabel => new TranslatableString(getKey(@"legacy_audio_label"), @"Use legacy audio mode");

        /// <summary>
        /// "Use this if you are experiencing audio issues. Note that audio latency will be higher when this is toggled on."
        /// </summary>
        public static LocalisableString LegacyAudioTooltip => new TranslatableString(getKey(@"legacy_audio_tooltip"), @"Use this if you are experiencing audio issues. Note that audio latency will be higher when this is toggled on.");

        /// <summary>
        /// "Version {0}"
        /// </summary>
        public static LocalisableString VersionText(string version) => new TranslatableString(getKey(@"version_text"), "Version {0}", version);

        /// <summary>
        /// "Due to limitations of the official YouTube API, a maximum of 5 replies can be displayed."
        /// </summary>
        public static LocalisableString RepliesLimited => new TranslatableString(getKey(@"limited_replies"), "Due to limitations of the official YouTube API, a maximum of 5 replies can be displayed.");

        /// <summary>
        /// "You need to restart for applying some of the new settings. Restart now?"
        /// </summary>
        public static LocalisableString RestartRequiredDialog => new TranslatableString(getKey(@"restart_required_dialog"), "You need to restart for applying some of the new settings. Restart now?");

        /// <summary>
        /// "Are you sure you want to run a potentially unstable version of the app?"
        /// </summary>
        public static LocalisableString ChangeReleaseStreamConfirmation => new TranslatableString(getKey(@"change_release_stream_confirmation"), @"Are you sure you want to run a potentially unstable version of the app?");

        /// <summary>
        /// "If you run into issues starting the app, you can usually run the installer from the official site to recover."
        /// </summary>
        public static LocalisableString ChangeReleaseStreamConfirmationInfo => new TranslatableString(getKey(@"change_release_stream_confirmation_info"), @"If you run into issues starting the app, you can usually run the installer from the official site to recover.");

        /// <summary>
        /// "Copy YouTube video URL"
        /// </summary>
        public static LocalisableString CopyVideoURL => new TranslatableString(getKey(@"copy_video_url"), "Copy YouTube video URL");

        /// <summary>
        /// "Copied to clipboard."
        /// </summary>
        public static LocalisableString CopiedToClipboard => new TranslatableString(getKey(@"copied_to_clipboard"), "Copied to clipboard.");

        /// <summary>
        /// "Open in File Explorer"
        /// </summary>
        public static LocalisableString OpenInFileExplorer => new TranslatableString(getKey(@"open_in_file_explorer"), "Open in File Explorer");

        /// <summary>
        /// "Close"
        /// </summary>
        public static LocalisableString Close => new TranslatableString(getKey(@"general_close"), "Close");

        /// <summary>
        /// "Waiting for authentication..."
        /// </summary>
        public static LocalisableString WaitingForAuthentication => new TranslatableString(getKey(@"waiting_for_authentication"), "Waiting for authentication...");

        /// <summary>
        /// "Exporting logs..."
        /// </summary>
        public static LocalisableString ExportingLogs => new TranslatableString(getKey(@"exporting_logs"), "Exporting logs...");

        /// <summary>
        /// "Restart later"
        /// </summary>
        public static LocalisableString RestartLater => new TranslatableString(getKey(@"restart_later"), "Restart later");

        /// <summary>
        /// "Restart now"
        /// </summary>
        public static LocalisableString RestartNow => new TranslatableString(getKey(@"restart_now"), "Restart now");

        /// <summary>
        /// "Closed captions smooth animation"
        /// </summary>
        public static LocalisableString ClosedCaptionsSmoothAnimation => new TranslatableString(getKey(@"closed_captions_smooth_animation"), "Closed captions smooth animation");

        /// <summary>
        /// "Take screenshot"
        /// </summary>
        public static LocalisableString TakeScreenshot => new TranslatableString(getKey(@"take_screenshot"), "Take screenshot");

        /// <summary>
        /// "Screenshot saved to {0}."
        /// </summary>
        public static LocalisableString ScreenshotSavedWithFilePath(string filePath) => new TranslatableString(getKey(@"screenshot_saved_with_file_path"), "Screenshot saved to {0}.", filePath);

        /// <summary>
        /// "Only video infomation"
        /// </summary>
        public static LocalisableString DiscordPresenceVideoInfoOnly => new TranslatableString(getKey(@"discord_presence_video_info_only"), @"Only video infomation");

        /// <summary>
        /// "Activity name"
        /// </summary>
        public static LocalisableString DiscordPresenceActivityType => new TranslatableString(getKey(@"discord_presence_activity_type"), @"Activity name");

        /// <summary>
        /// "Prism Player"
        /// </summary>
        public static LocalisableString DiscordActivityPrismPlayer => new TranslatableString(getKey(@"discord_activity_prism_player"), @"Prism Player");

        /// <summary>
        /// "YouTube"
        /// </summary>
        public static LocalisableString DiscordActivityYouTube => new TranslatableString(getKey(@"discord_activity_youtube"), @"YouTube");

        /// <summary>
        /// "Show timestamp"
        /// </summary>
        public static LocalisableString DiscordPresenceShowTimestamps => new TranslatableString(getKey(@"discord_presence_show_timestamps"), @"Show timestamp");

        /// <summary>
        /// "Show buttons"
        /// </summary>
        public static LocalisableString DiscordPresenceShowButtons => new TranslatableString(getKey(@"discord_presence_show_buttons"), @"Show buttons");

        /// <summary>
        /// "First line"
        /// </summary>
        public static LocalisableString DiscordPresenceDetails => new TranslatableString(getKey(@"discord_presence_details"), @"First line");

        /// <summary>
        /// "Second line"
        /// </summary>
        public static LocalisableString DiscordPresenceState => new TranslatableString(getKey(@"discord_presence_state"), @"Second line");

        /// <summary>
        /// "Button label"
        /// </summary>
        public static LocalisableString DiscordPresenceButtonLabel => new TranslatableString(getKey(@"discord_presence_button_label"), @"Button label");

        /// <summary>
        /// "Placeholders: {{video.name}}, {{channel.name}}, {{playbackSpeed}}"
        /// </summary>
        public static LocalisableString DiscordPresencePlaceholders => new TranslatableString(getKey(@"discord_presence_placeholders"), @"Placeholders: {{video.name}}, {{channel.name}}, {{playbackSpeed}}");

        /// <summary>
        /// "Copy"
        /// </summary>
        public static LocalisableString Copy => new TranslatableString(getKey(@"common_copy"), @"Copy");

        /// <summary>
        /// "Open in external browser"
        /// </summary>
        public static LocalisableString OpenInExternalBrowser => new TranslatableString(getKey(@"common_open_in_browser"), @"Open in external browser");

        /// <summary>
        /// "Add at current speed"
        /// </summary>
        public static LocalisableString AddAtCurrentSpeed => new TranslatableString(getKey(@"add_at_current_speed"), @"Add at current speed");

        /// <summary>
        /// "Preset saved"
        /// </summary>
        public static LocalisableString PresetSaved => new TranslatableString(getKey(@"preset_saved"), @"Preset saved");

        /// <summary>
        /// "Audio effect presets"
        /// </summary>
        public static LocalisableString AudioEffectPresets => new TranslatableString(getKey(@"audio_effect_presets"), @"Audio effect presets");

        /// <summary>
        /// "Preset name"
        /// </summary>
        public static LocalisableString AudioEffectPresetName => new TranslatableString(getKey(@"audio_effect_preset_name"), @"Preset name");

        /// <summary>
        /// "Enter a preset name"
        /// </summary>
        public static LocalisableString AudioEffectPresetNamePlaceholder => new TranslatableString(getKey(@"audio_effect_preset_name_placeholder"), @"Enter a preset name");

        /// <summary>
        /// "Save current effects"
        /// </summary>
        public static LocalisableString SaveAudioEffectPreset => new TranslatableString(getKey(@"save_audio_effect_preset"), @"Save current effects");

        /// <summary>
        /// "Delete preset"
        /// </summary>
        public static LocalisableString DeleteAudioEffectPreset => new TranslatableString(getKey(@"delete_audio_effect_preset"), @"Delete preset");

        /// <summary>
        /// "Applied audio effect preset: {0}"
        /// </summary>
        public static LocalisableString AudioEffectPresetApplied(string name) => new TranslatableString(getKey(@"audio_effect_preset_applied"), @"Applied audio effect preset: {0}", name);

        /// <summary>
        /// "No saved presets"
        /// </summary>
        public static LocalisableString NoAudioEffectPresets => new TranslatableString(getKey(@"no_audio_effect_presets"), @"No saved presets");

        /// <summary>
        /// "Closed captions backdrop blur"
        /// </summary>
        public static LocalisableString ClosedCaptionsBackdropBlur => new TranslatableString(getKey(@"closed_captions_backdrop_blur"), @"Closed captions backdrop blur");

        /// <summary>
        /// "Keyboard shortcuts"
        /// </summary>
        public static LocalisableString ShortcutHelpTitle => new TranslatableString(getKey(@"shortcut_help_title"), "Keyboard shortcuts");

        /// <summary>
        /// "Search shortcuts"
        /// </summary>
        public static LocalisableString SearchShortcuts => new TranslatableString(getKey(@"shortcut_search"), "Search shortcuts");

        /// <summary>
        /// "No shortcuts match your search"
        /// </summary>
        public static LocalisableString NoMatchingShortcuts => new TranslatableString(getKey(@"shortcut_no_results"), "No shortcuts match your search");

        /// <summary>
        /// "Playback"
        /// </summary>
        public static LocalisableString ShortcutCategoryPlayback => new TranslatableString(getKey(@"shortcut_category_playback"), "Playback");

        /// <summary>
        /// "Application"
        /// </summary>
        public static LocalisableString ShortcutCategoryApplication => new TranslatableString(getKey(@"shortcut_category_application"), "Application");

        /// <summary>
        /// "Reset all shortcuts"
        /// </summary>
        public static LocalisableString ResetAllShortcuts => new TranslatableString(getKey(@"shortcut_reset_all"), "Reset all shortcuts");

        /// <summary>
        /// "Change"
        /// </summary>
        public static LocalisableString ChangeShortcut => new TranslatableString(getKey(@"shortcut_change"), "Change");

        /// <summary>
        /// "Press a key combination"
        /// </summary>
        public static LocalisableString PressShortcut => new TranslatableString(getKey(@"shortcut_press"), "Press a key combination");

        /// <summary>
        /// "Shortcut is already assigned. Press another key combination."
        /// </summary>
        public static LocalisableString ShortcutAlreadyAssigned => new TranslatableString(getKey(@"shortcut_already_assigned"), "Shortcut is already assigned. Press another key combination.");

        /// <summary>
        /// "Update center"
        /// </summary>
        public static LocalisableString UpdaterTitle => new TranslatableString(getKey(@"updater_title"), "Update center");

        /// <summary>
        /// "You are running the latest release"
        /// </summary>
        public static LocalisableString RunningLatestReleaseWithoutVersion => new TranslatableString(getKey(@"running_latest_release_without_version"), @"You are running the latest release");

        /// <summary>
        /// "Check updates when opening the app"
        /// </summary>
        public static LocalisableString CheckUpdatesOnAppOpen => new TranslatableString(getKey(@"check_updates_on_app_open"), @"Check updates when opening the app");

        /// <summary>
        /// "Updating..."
        /// </summary>
        public static LocalisableString Updating => new TranslatableString(getKey(@"updating_text"), @"Updating...");

        /// <summary>
        /// "Smooth playback speed adjustment"
        /// </summary>
        public static LocalisableString SmoothPlaybackSpeed => new TranslatableString(getKey(@"smooth_playback_speed"), @"Smooth playback speed adjustment");

        /// <summary>
        /// "Show live chats in screenshots"
        /// </summary>
        public static LocalisableString ShowLiveChatsInScreenshots => new TranslatableString(getKey(@"show_live_chats_in_screenshots"), @"Show live chats in screenshots");

        /// <summary>
        /// "Threading mode"
        /// </summary>
        public static LocalisableString ThreadingMode => new TranslatableString(getKey(@"threading_mode"), @"Threading mode");

        /// <summary>
        /// "Single thread"
        /// </summary>
        public static LocalisableString SingleThread => new TranslatableString(getKey(@"single_thread"), @"Single thread");

        /// <summary>
        /// "Multithreaded"
        /// </summary>
        public static LocalisableString Multithreaded => new TranslatableString(getKey(@"multithreaded"), @"Multithreaded");

        /// <summary>
        /// "Generate Innertube dumps"
        /// </summary>
        public static LocalisableString InnertubeDumpToggle => new TranslatableString(getKey(@"innertube_dump_toggle"), @"Generate Innertube dumps");

        /// <summary>
        /// "When this feature is enabled, a dump is created in the temporary folder, which may reduce available storage space."
        /// </summary>
        public static LocalisableString InnertubeDumpToggleDesc => new TranslatableString(getKey(@"innertube_dump_toggle_desc"), @"When this feature is enabled, a dump is created in the temporary folder, which may reduce available storage space.");

        /// <summary>
        /// "Custom Mix"
        /// </summary>
        public static LocalisableString CustomMix => new TranslatableString(getKey(@"custom_mix"), @"Custom Mix");

        /// <summary>
        /// "Trim silence around the transition"
        /// </summary>
        public static LocalisableString CustomMixSilenceTrim => new TranslatableString(getKey(@"custom_mix_silence_trim"), @"Trim silence around the transition");

        /// <summary>
        /// "Default transition duration"
        /// </summary>
        public static LocalisableString CustomMixDefaultDuration => new TranslatableString(getKey(@"custom_mix_default_duration"), @"Default transition duration");

        /// <summary>
        /// "Custom Mix Editor"
        /// </summary>
        public static LocalisableString CustomMixEditor => new TranslatableString(getKey(@"custom_mix_editor"), @"Custom Mix Editor");

        /// <summary>
        /// "Outgoing video"
        /// </summary>
        public static LocalisableString CustomMixOutgoingTrack => new TranslatableString(getKey(@"custom_mix_outgoing_track"), @"Outgoing video");

        /// <summary>
        /// "Incoming video"
        /// </summary>
        public static LocalisableString CustomMixIncomingTrack => new TranslatableString(getKey(@"custom_mix_incoming_track"), @"Incoming video");

        /// <summary>
        /// "Transition start"
        /// </summary>
        public static LocalisableString CustomMixTransitionStart => new TranslatableString(getKey(@"custom_mix_transition_start"), @"Transition start");

        /// <summary>
        /// "Transition duration"
        /// </summary>
        public static LocalisableString CustomMixTransitionDuration => new TranslatableString(getKey(@"custom_mix_transition_duration"), @"Transition duration");

        /// <summary>
        /// "Transition length"
        /// </summary>
        public static LocalisableString CustomMixTransitionLength => new TranslatableString(getKey(@"custom_mix_transition_length"), @"Transition length");

        /// <summary>
        /// "2 bars"
        /// </summary>
        public static LocalisableString CustomMixBars(int bars) => new TranslatableString(getKey(@"custom_mix_bars"), @"{0} bars", bars);

        /// <summary>
        /// "Incoming video start"
        /// </summary>
        public static LocalisableString CustomMixIncomingStart => new TranslatableString(getKey(@"custom_mix_incoming_start"), @"Incoming video start");

        /// <summary>
        /// "Effects"
        /// </summary>
        public static LocalisableString CustomMixEffects => new TranslatableString(getKey(@"custom_mix_effects"), @"Effects");

        /// <summary>
        /// "Add effect"
        /// </summary>
        public static LocalisableString CustomMixAddEffect => new TranslatableString(getKey(@"custom_mix_add_effect"), @"Add effect");

        /// <summary>
        /// "No effects on this track yet."
        /// </summary>
        public static LocalisableString CustomMixNoEffects => new TranslatableString(getKey(@"custom_mix_no_effects"), @"No effects on this track yet.");

        /// <summary>
        /// "Volume"
        /// </summary>
        public static LocalisableString CustomMixEffectVolume => new TranslatableString(getKey(@"custom_mix_effect_volume"), @"Volume");

        /// <summary>
        /// "Low-pass"
        /// </summary>
        public static LocalisableString CustomMixEffectLowPass => new TranslatableString(getKey(@"custom_mix_effect_low_pass"), @"Low-pass");

        /// <summary>
        /// "High-pass"
        /// </summary>
        public static LocalisableString CustomMixEffectHighPass => new TranslatableString(getKey(@"custom_mix_effect_high_pass"), @"High-pass");

        /// <summary>
        /// "Reverb"
        /// </summary>
        public static LocalisableString CustomMixEffectReverb => new TranslatableString(getKey(@"custom_mix_effect_reverb"), @"Reverb");

        /// <summary>
        /// "Bass cutoff"
        /// </summary>
        public static LocalisableString CustomMixEffectBassCutoff => new TranslatableString(getKey(@"custom_mix_effect_bass_cutoff"), @"Bass cutoff");

        /// <summary>
        /// "Click the curve to add a point, drag a point to move it and right-click it to remove it."
        /// </summary>
        public static LocalisableString CustomMixCurveHint => new TranslatableString(getKey(@"custom_mix_curve_hint"), @"Click the curve to add a point, drag a point to move it and right-click it to remove it.");

        /// <summary>
        /// "Curve shape"
        /// </summary>
        public static LocalisableString CustomMixCurveShape => new TranslatableString(getKey(@"custom_mix_curve_shape"), @"Curve shape");

        /// <summary>
        /// "Linear"
        /// </summary>
        public static LocalisableString CustomMixShapeLinear => new TranslatableString(getKey(@"custom_mix_shape_linear"), @"Linear");

        /// <summary>
        /// "Ease in"
        /// </summary>
        public static LocalisableString CustomMixShapeEaseIn => new TranslatableString(getKey(@"custom_mix_shape_ease_in"), @"Ease in");

        /// <summary>
        /// "Ease out"
        /// </summary>
        public static LocalisableString CustomMixShapeEaseOut => new TranslatableString(getKey(@"custom_mix_shape_ease_out"), @"Ease out");

        /// <summary>
        /// "Ease in and out"
        /// </summary>
        public static LocalisableString CustomMixShapeEaseInOut => new TranslatableString(getKey(@"custom_mix_shape_ease_in_out"), @"Ease in and out");

        /// <summary>
        /// "Step"
        /// </summary>
        public static LocalisableString CustomMixShapeStep => new TranslatableString(getKey(@"custom_mix_shape_step"), @"Step");

        /// <summary>
        /// "Remove effect"
        /// </summary>
        public static LocalisableString CustomMixRemoveEffect => new TranslatableString(getKey(@"custom_mix_remove_effect"), @"Remove effect");

        /// <summary>
        /// "Preview"
        /// </summary>
        public static LocalisableString CustomMixPreview => new TranslatableString(getKey(@"custom_mix_preview"), @"Preview");

        /// <summary>
        /// "Stop preview"
        /// </summary>
        public static LocalisableString CustomMixPreviewStop => new TranslatableString(getKey(@"custom_mix_preview_stop"), @"Stop preview");

        /// <summary>
        /// "The audio of the videos is not ready yet, so the transition cannot be previewed."
        /// </summary>
        public static LocalisableString CustomMixPreviewUnavailable => new TranslatableString(getKey(@"custom_mix_preview_unavailable"),
            @"The audio of the videos is not ready yet, so the transition cannot be previewed.");

        /// <summary>
        /// "Save"
        /// </summary>
        public static LocalisableString CustomMixSave => new TranslatableString(getKey(@"custom_mix_save"), @"Save");

        /// <summary>
        /// "Reset"
        /// </summary>
        public static LocalisableString CustomMixReset => new TranslatableString(getKey(@"custom_mix_reset"), @"Reset");

        /// <summary>
        /// "Clear transition"
        /// </summary>
        public static LocalisableString CustomMixClear => new TranslatableString(getKey(@"custom_mix_clear"), @"Clear transition");

        /// <summary>
        /// "Copy JSON"
        /// </summary>
        public static LocalisableString CustomMixCopyJson => new TranslatableString(getKey(@"custom_mix_copy_json"), @"Copy JSON");

        /// <summary>
        /// "Save JSON file"
        /// </summary>
        public static LocalisableString CustomMixSaveJsonFile => new TranslatableString(getKey(@"custom_mix_save_json_file"), @"Save JSON file");

        /// <summary>
        /// "Import JSON"
        /// </summary>
        public static LocalisableString CustomMixImportJson => new TranslatableString(getKey(@"custom_mix_import_json"), @"Import JSON");

        /// <summary>
        /// "The transition was saved."
        /// </summary>
        public static LocalisableString CustomMixSaved => new TranslatableString(getKey(@"custom_mix_saved"), @"The transition was saved.");

        /// <summary>
        /// "The transition was cleared."
        /// </summary>
        public static LocalisableString CustomMixCleared => new TranslatableString(getKey(@"custom_mix_cleared"), @"The transition was cleared.");

        /// <summary>
        /// "The transition JSON was copied to the clipboard."
        /// </summary>
        public static LocalisableString CustomMixJsonCopied => new TranslatableString(getKey(@"custom_mix_json_copied"), @"The transition JSON was copied to the clipboard.");

        /// <summary>
        /// "The transition JSON was saved to {0}"
        /// </summary>
        public static LocalisableString CustomMixJsonSaved(string path) => new TranslatableString(getKey(@"custom_mix_json_saved"), @"The transition JSON was saved to {0}", path);

        /// <summary>
        /// "The clipboard does not contain a valid transition."
        /// </summary>
        public static LocalisableString CustomMixImportFailed => new TranslatableString(getKey(@"custom_mix_import_failed"), @"The clipboard does not contain a valid transition.");

        /// <summary>
        /// "Edit the transition between this video and the next one"
        /// </summary>
        public static LocalisableString CustomMixEditTransition => new TranslatableString(getKey(@"custom_mix_edit_transition"), @"Edit the transition between this video and the next one");

        /// <summary>
        /// "No custom transition between these videos."
        /// </summary>
        public static LocalisableString CustomMixNotMixed => new TranslatableString(getKey(@"custom_mix_not_mixed"), @"No custom transition between these videos.");

        /// <summary>
        /// "Mixed"
        /// </summary>
        public static LocalisableString CustomMixMixed => new TranslatableString(getKey(@"custom_mix_mixed"), @"Mixed");

        /// <summary>
        /// "{0} {1} version"
        /// </summary>
        public static LocalisableString VersionWithOSName(string version, string osName) => new TranslatableString(getKey(@"version_with_os_name"), @"{0} {1} version", version, osName);

        /// <summary>
        /// "made by {0}"
        /// </summary>
        public static LocalisableString MadeByText(string author) => new TranslatableString(getKey(@"made_by_text"), @"made by {0}", author);

        /// <summary>
        /// "Enable advanced blurs"
        /// </summary>
        public static LocalisableString EnableAdvancedBlurs => new TranslatableString(getKey(@"enable_advanced_blurs"), @"Enable advanced blurs");

        /// <summary>
        /// Gets the localized description for a global keyboard shortcut.
        /// </summary>
        public static LocalisableString ShortcutDescription(GlobalAction action) => new TranslatableString(
            getKey($"shortcut_{action.ToString().ToLowerInvariant()}"),
            action switch
            {
                GlobalAction.Back => "Close the current overlay",
                GlobalAction.Select => "Activate the selected item",
                GlobalAction.PlayPause => "Play or pause the video",
                GlobalAction.FastForward_10sec => "Seek forward 10 seconds",
                GlobalAction.FastRewind_10sec => "Seek backward 10 seconds",
                GlobalAction.OpenSettings => "Open settings",
                GlobalAction.ToggleAdjustPitchOnSpeedChange => "Toggle pitch adjustment when changing playback speed",
                GlobalAction.ToggleFPSDisplay => "Toggle the FPS display",
                GlobalAction.CycleCaptionLanguage => "Caption On/Off",
                GlobalAction.CycleAspectRatio => "Cycle the video aspect ratio",
                GlobalAction.CycleScalingMode => "Cycle the video scaling mode",
                GlobalAction.DecreasePlaybackSpeed => "Decrease playback speed by 0.05x",
                GlobalAction.IncreasePlaybackSpeed => "Increase playback speed by 0.05x",
                GlobalAction.DecreasePlaybackSpeed2 => "Decrease playback speed by 0.01x",
                GlobalAction.IncreasePlaybackSpeed2 => "Increase playback speed by 0.01x",
                GlobalAction.OpenDescription => "Open the video description",
                GlobalAction.OpenComments => "Open comments",
                GlobalAction.TakeScreenshot => "Take a screenshot",
                GlobalAction.ReportAbuse => "Report the video",
                GlobalAction.DecreaseVideoVolume => "Decrease video volume",
                GlobalAction.IncreaseVideoVolume => "Increase video volume",
                GlobalAction.OpenPlaylist => "Open the current playlist",
                GlobalAction.PrevVideo => "Play the previous video",
                GlobalAction.NextVideo => "Play the next video",
                GlobalAction.OpenAudioEffects => "Open audio effects",
                GlobalAction.IncreaseVolume => "Increase application volume",
                GlobalAction.DecreaseVolume => "Decrease application volume",
                GlobalAction.ToggleMute => "Toggle mute",
                GlobalAction.RestartApp => "Restart the application",
                GlobalAction.OpenLoadVideo => "Open video or playlist",
                GlobalAction.OpenSearch => "Open search",
                GlobalAction.OpenMyPlaylists => "Open your playlists",
                GlobalAction.OpenWatchHistory => "Open your watch history",
                GlobalAction.AddPlaylistKey => "Create a playlist",
                GlobalAction.SaveVideoToPlaylist => "Save the video to a playlist",
                GlobalAction.ToggleRepeatVideo => "Toggle video repeat",
                GlobalAction.OpenMenu => "Open the menu",
                GlobalAction.ResetPlaybackSpeed => "Reset playback speed to 1x",
                GlobalAction.QuitApp => "Quit the application",
                GlobalAction.ToggleReverbEffect => "Toggle the reverb effect",
                GlobalAction.ToggleRotateEffect => "Toggle the rotate effect",
                GlobalAction.ToggleEchoEffect => "Toggle the echo effect",
                GlobalAction.ToggleDistortionEffect => "Toggle the distortion effect",
                GlobalAction.ToggleKaraokeEffect => "Toggle the karaoke effect",
                GlobalAction.ToggleChorusEffect => "Toggle the chorus effect",
                GlobalAction.ToggleControlsPinState => "Toggle pinned playback controls",
                GlobalAction.Notifications => "Open notifications",
                GlobalAction.CycleProfileShape => "Cycle the profile image shape",
                GlobalAction.ToggleEightBitEffect => "Toggle the 8-bit effect",
                GlobalAction.OpenPlaybackSpeedMenu => "Open playback speed controls",
                GlobalAction.OpenVideoVolumeMenu => "Open video volume controls",
                GlobalAction.DecreaseVideoDim => "Dim the video",
                GlobalAction.IncreaseVideoDim => "Brighten the video",
                GlobalAction.ToggleSmoothPlaybackSpeed => "Toggle smooth playback speed adjustment",
                GlobalAction.SkipCurrentSponsorBlockSegment => "Skip current segment",
                GlobalAction.ApplyCustomPlaybackSpeedPreset1 => "Apply custom playback speed preset 1",
                GlobalAction.ApplyCustomPlaybackSpeedPreset2 => "Apply custom playback speed preset 2",
                GlobalAction.ApplyCustomPlaybackSpeedPreset3 => "Apply custom playback speed preset 3",
                GlobalAction.ApplyCustomPlaybackSpeedPreset4 => "Apply custom playback speed preset 4",
                GlobalAction.ApplyCustomPlaybackSpeedPreset5 => "Apply custom playback speed preset 5",
                GlobalAction.ApplyCustomPlaybackSpeedPreset6 => "Apply custom playback speed preset 6",
                GlobalAction.ApplyCustomPlaybackSpeedPreset7 => "Apply custom playback speed preset 7",
                GlobalAction.ApplyCustomPlaybackSpeedPreset8 => "Apply custom playback speed preset 8",
                GlobalAction.ApplyCustomPlaybackSpeedPreset9 => "Apply custom playback speed preset 9",
                GlobalAction.ApplyCustomPlaybackSpeedPreset10 => "Apply custom playback speed preset 10",
                _ => throw new System.ArgumentOutOfRangeException(nameof(action), action, "No shortcut description is defined."),
            });

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
