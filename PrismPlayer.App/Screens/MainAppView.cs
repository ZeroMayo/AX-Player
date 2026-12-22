// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System.Collections.Generic;
using System.Threading;
using PrismPlayer.App.Config;
using PrismPlayer.App.Extensions;
using PrismPlayer.App.Graphics;
using PrismPlayer.App.Graphics.Containers;
using PrismPlayer.App.Graphics.Shaders;
using PrismPlayer.App.Graphics.Sprites;
using PrismPlayer.App.Graphics.Sprites.Odometer;
using PrismPlayer.App.Graphics.Transitions;
using PrismPlayer.App.Graphics.UserInterface;
using PrismPlayer.App.Graphics.UserInterfaceV2;
using PrismPlayer.App.Graphics.UserInterfaceV3;
using PrismPlayer.App.Input;
using PrismPlayer.App.Input.Binding;
using PrismPlayer.App.Online;
using PrismPlayer.App.Overlays;
using PrismPlayer.App.Overlays.Containers;
using PrismPlayer.App.Utils;
using PrismPlayer.App.Utils.VoiceSearch;
using Google.Apis.YouTube.v3.Data;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shaders;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Video;
using osu.Framework.Input.Bindings;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Framework.Threading;
using Container = osu.Framework.Graphics.Containers.Container;
using PrismPlayer.App.Online;
using Language = PrismPlayer.App.Localisation.Language;
using OverlayContainer = PrismPlayer.App.Graphics.Containers.OverlayContainer;

namespace PrismPlayer.App.Screens
{
    public partial class MainAppView : AXPlayerScreen, IKeyBindingHandler<GlobalAction>, IPrismPlayerAppMessageHandler
    {
        private BufferedContainer videoContainer;
        private SharedElementTransitionLayer sharedElementTransitionLayer;
        private ProjectYomiButton commentSendButton, searchButton, loadPlaylistBtn, downloadBtn;
        private RoundedButton acceptButton, updatePlaylistButton, loadBtn, viewChannelButton;
        private RoundedAltButton logoutButton, declineButton;
        private ControlBarIconButton prevVideoButton, nextVideoButton;
        private ControlBarIconButton sponsorBlockUndoButton;
        private SponsorBlockSegment undoSkippedSponsorBlockSegment;
        private EnhancedFocusedTextBox videoIdBox, playlistIdBox, searchTextBox;
        private VoiceSearchButton voiceSearchButton;
        private EnhancedFocusedTextBoxWithProfileImage commentTextBox;
        //private NekoPlayerLoadingSpinner spinner;
        private ScheduledDelegate spinnerShow;
        private IdleTracker idleTracker;
        private Container uiContainer;
        private DrawSizePreservingFillContainer uiGradientContainer;
        private SettingsContainer settingsContainer;
        private OverlayContainer loadVideoContainer, videoDescriptionContainer, commentsContainer, searchContainer, reportAbuseOverlay, loadPlaylistContainer, unsubscribeDialog, addPlaylistOverlay, videoSaveLocationOverlay, myChannelDialog, editPlaylistOverlay, downloadReadyContainer, downloadOverlay, downloadCompletedOverlay;
        private SideOverlayContainer playlistOverlay, audioEffectsOverlay, menuOverlay, myPlaylistsOverlay, watchHistoryOverlay, exitOptions;
        private CustomMixEditorOverlay customMixEditorOverlay;
        private LiveChatReplayOverlay liveChatReplayOverlay;
        private ShortcutHelpOverlay shortcutHelpOverlay;
        private UpdaterOverlay updaterOverlay;
        private IconButtonWithBackdropBlur menuOverlayShow;

        private Bindable<bool> smoothPlaybackSpeed;

        private Bindable<double> masterVolume;

        [Resolved]
        private AXPlayerConfigManager config { get; set; }

        [Resolved]
        private PopupDialogOverlay popupDialogOverlay { get; set; }

        private MenuButtonItem loadBtnOverlayShow, settingsOverlayShowBtn, commentOpenButton, searchOpenButton, reportOpenButton, playlistOpenButton, audioEffectsOpenButton, saveVideoOpenButton, newPlaylistOpenButton, myPlaylistsOpenButton, watchHistoryOpenButton, copyVideoUrlButton, liveChatOpenButton, keyboardShortcutsOpenButton;
        private VideoMetadataDisplayWithoutProfile videoMetadataDisplay;
        private VideoMetadataDisplay videoMetadataDisplayDetails;
        private RoundedButtonContainer commentOpenButtonDetails, likeButton;

        private static readonly string[] empty_comments_samples =
        {
            @"usagi",
        };

        private FormEnumDropdown<PrivacyStatus> playlistPrivacyStatusDropdown, editPlaylistPrivacyStatusDropdown;

        private YouTubeChannelMetadataDisplay youtubeChannelMetadataDisplay, youtubeChannelMetadataDisplay2;

        private SettingsItemV2 audioLanguageItem, audioLanguageItem2;

        private Sample overlayShowSample, overlayHideSample;
        private ProjectYomiMaterialButton reportButton;
        private FormTextBox reportComment, playlistTitleBox, editPlaylistTitleBox;

        private FormDropdown<Playlist> myPlaylistsDropdown;

        private Container overlayFadeContainer;
        private Container commentsEmpty;
        private RoundedButtonContainer dislikeButton;

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            // Be sure to dispose the track, otherwise memory will be leaked!
            // This is automatic for DrawableTrack.
            overlayShowSample.Dispose();
            overlayHideSample.Dispose();

            watchHistoryTrackingProcess?.Cancel();

            currentVideoSource?.Dispose();
            currentVideoSource = null;
        }

        [Resolved]
        private AudioManager audio { get; set; } = null!;

        [Resolved]
        private RestartDialogOverlay restartDialogOverlay { get; set; }

        [Resolved]
        private Clipboard clipboard { get; set; } = null!;

        [Resolved]
        private IVoiceSearchService voiceSearchService { get; set; } = null!;

        private SmoothFadeInOutContainer videoLoadingProgressBase, muteStateOverlay;
        private AXPlayerLoadingSpinner videoLoadingProgressSpinner;
        private Box videoLoadingProgressBaseBG;

        private Bindable<float> DistortionVolume;
        private FormSliderBar<float> DistortionVolumeSlider;
        private readonly Bindable<SettingsNote.Data?> DistortionVolumeNotice = new Bindable<SettingsNote.Data?>();

        private ProjectYomiSpriteText videoLoadingProgress, videoInfoDetails, likeCount, dislikeCount, commentCount, currentTime, totalTime;

        private OverlayTitleContainer commentsContainerTitle;
        private OdometerTextTicker volumeText;
        private OdometerTextTicker speedText;
        private LinkFlowContainer videoDescription;
        private FillFlowContainer commentContainer, searchResultContainer, playlistItemsView, myPlaylistItemsView, watchHistoryItemsView;
        private RoundedButton watchHistoryLoadMoreButton;
        private Container watchHistoryEmpty;

        private Container videoMetadataFoldingContainer;
        private ProjectYomiScrollContainerWithEvents videoDescriptionScrollingContainer, commentContainerScrollContainer;
        private Box videoDescriptionFade, commentContainerBottomFade;

        [Resolved]
        private GoogleOAuth2 googleOAuth2 { get; set; } = null!;

        private ReportDropdown reportReason, reportSubReason;

        private BindableNumber<double> videoProgress = new BindableNumber<double>()
        {
            MinValue = 0,
            MaxValue = 1,
        };

        private Bindable<double> windowedPositionX = null!;
        private Bindable<double> windowedPositionY = null!;
        private Bindable<WindowMode> windowMode = null!;
        private Bindable<List<InternalShader>> appliedEffects = new Bindable<List<InternalShader>>();

        private Bindable<ClosedCaptionLanguage> captionLanguage = null!;
        private bool isControlVisible = true;

        private Bindable<Config.AudioQuality> audioQuality;
        private Bindable<Config.VideoQuality> videoQuality;
        private Bindable<HardwareVideoDecoder> hardwareVideoDecoder;
        private Bindable<Localisation.Language> audioLanguage;
        private Bindable<bool> adjustPitch;
        private Bindable<string> localeBindable = new Bindable<string>();
        private ThumbnailContainerBackground thumbnailContainer;
        private WavySeekBar<double> seekbar;
        private Bindable<LocalisableString> updateInfomationText;
        private Bindable<bool> updateButtonEnabled, fpsDisplay, captionEnabled, use_sdl3;
        private Bindable<AspectRatioMethod> aspectRatioMethod;
        private Bindable<bool> discordRichPresenceEnabled;
        private Bindable<DiscordPresenceVisibility> discordPresenceVisibility;
        private Bindable<DiscordActivityType> discordPresenceActivityType;
        private Bindable<bool> discordPresenceShowTimestamps;
        private Bindable<bool> discordPresenceShowButtons;
        private Bindable<string> discordPresenceDetails;
        private Bindable<string> discordPresenceState;
        private Bindable<string> discordPresenceButtonLabel;

        /// <summary>
        /// Used to resolve the presence texts in the user's locale from the background presence worker.
        /// </summary>
        [Resolved(canBeNull: true)]
        private LocalisationManager localisationManager { get; set; }

        [Resolved]
        private AudioEffectsConfigManager audioEffectsConfig { get; set; } = null!;

        private ProjectYomiTextFlowContainer debugInfo;

        private FormCheckBox reverbToggle, rotateToggle, echoToggle, distortionToggle, karaokeToggle, chorusToggle, eightBitToggle, equalizerToggle;

        private BufferedContainer videoScalingContainer;

        private Box likeButtonBackground, dislikeButtonBackground, likeButtonBackgroundSelected, dislikeButtonBackgroundSelected, speedBarBG, volumeBarBG, timeBG, speedBarBGGradient, volumeBarBGGradient, timeBGGradient;

        private FillFlowContainer likeButtonForeground, dislikeButtonForeground;

        private RoundedAdaptiveButtonV2 subscribeButton;
        private ProfileImage profileImage;

        private Container userInterfaceContainer;

        private Bindable<bool> alwaysUseOriginalAudio;

        [Resolved]
        private ProjectYomiColour colours { get; set; } = null!;

        private Bindable<SettingsNote.Data> videoQualityWarning = new Bindable<SettingsNote.Data>();
        private Bindable<SettingsNote.Data> oauth_note = new Bindable<SettingsNote.Data>();
        private Bindable<SettingsNote.Data> hwAccelNote = new Bindable<SettingsNote.Data>();

        private Bindable<OverlayColourScheme> colourSchemeBindable;
        private Bindable<bool> darkModeBindable;
        private Bindable<ProfileImageShape> profileImageShape;
        private Bindable<CloseButtonAction> closeButtonAction;

        private Bindable<VideoMetadataDisplayAlignment> videoMetadataDisplayAlignment;

        private Bindable<UIFont> ui_font;
        private Bindable<CaptionFonts> caption_font;

        private Bindable<float> scalingBackgroundDim = null!;

        private Bindable<double> speedTextRolling;
        private Bindable<double> volumeTextRolling;

        private SpriteIcon volumeIcon, speedBarIcon, speedBarExpandIcon, volumeBarExpandIcon;

        private PlaybackSpeedContainer playbackSpeedContainer;
        private VideoVolumeControlContainer videoVolumeControlContainer;

        private FastCircle myChannelDialog_bgGradient;

        private LinkFlowContainer playlistAuthor;

        private Bindable<bool> signedIn;

        //private ParallaxContainer thumbnailContainerBase;

        [Resolved]
        private ShaderManager shaderManager { get; set; } = null!;

        private Bindable<double> videoVolume;

        private GhostIcon ghostIcon, ghostIcon2;

#nullable enable
        [Resolved(canBeNull: true)]
        private Online.DiscordRPCClient? discordRPC { get; set; }
#nullable disable

        //effects
        private Bindable<bool> reverbEnabled, rotateEnabled, echoEnabled, distortionEnabled, karaokeEnabled, chorusEnabled, eightBitEnabled, equalizerEnabled;
        private FillFlowContainer reverbSettings, rotateSettings, echoSettings, distortionSettings, karaokeSettings, chorusSettings, eightBitSettings, equalizerSettings;

        //audio effect presets
        private FormTextBox audioEffectPresetNameBox;
        private FillFlowContainer audioEffectPresetList;

        private Bindable<bool> repeat = new Bindable<bool>();
        private Bindable<bool> alwaysShowControl = new Bindable<bool>();

        protected T GetShaderByType<T>() where T : InternalShader, new()
            => shaderManager.LocalInternalShader<T>();

        private ControlBarIconButton repeatButton, pinButton, captionButton, videoSettingsButton, playlistButton, quickLikeButton, quickDislikeButton, quickCommentOpenButton, quickLiveChatOpenButton, takeScreenshotButton;

        private OdometerTimeDisplay timeText;

        private Bindable<bool> trayIconVisible;

        private Bindable<CommentsSortCriteria> commentsSort;
        private Bindable<SearchSortCriteria> searchSort;

        protected Bindable<ReleaseStream> ReleaseStream;

        private Bindable<SFXType> overlaySFXType;
        private Bindable<bool> playOverlaySFX, resetPlaybackSpeedWhenLoadingAVideo, advancedCaptions;

        private Bindable<float> captionBGOpacity;

        private Bindable<double> videoDim;

        private CancellationTokenSource videoLoadProcess;

        private Bindable<Language> uiLanguage;

        private bool commentTextBoxContainerFocused, searchTextBoxContainerFocused;
        private Container commentTextBoxContainer, searchTextBoxContainer;

        private Container topUIContainer, bottomUIContainer, videoMetadataDisplayBase;

        private Sprite playlistThumbnail;

        [Resolved]
        private PushNotificationOverlay notificationOverlay { get; set; }

        [Resolved]
        private NewToastOverlay newToastOverlay { get; set; }

    }
}
