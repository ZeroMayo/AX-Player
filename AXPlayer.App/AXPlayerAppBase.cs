// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AXPlayer.App.Audio;
using AXPlayer.App.Audio.Effects;
using AXPlayer.App.Config;
using AXPlayer.App.Extensions;
using AXPlayer.App.Graphics;
using AXPlayer.App.Graphics.Cursor;
using AXPlayer.App.Graphics.Sprites;
using AXPlayer.App.Graphics.UserInterface;
using AXPlayer.App.Input;
using AXPlayer.App.Input.Binding;
using AXPlayer.App.Localisation;
using AXPlayer.App.Online;
using AXPlayer.App.Resources;
using AXPlayer.App.Updater;
using AXPlayer.App.Utils;
using AXPlayer.App.Utils.VoiceSearch;
using ManagedBass;
using ManagedBass.Fx;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Development;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input.Handlers.Mouse;
using osu.Framework.IO.Stores;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osuTK.Graphics;
using YoutubeExplode;

namespace AXPlayer.App
{
    [Cached(typeof(AXPlayerAppBase))]
    public partial class AXPlayerAppBase : Game
    {
        // Anything in this class is shared between the test browser and the game implementation.
        // It allows for caching global dependencies that should be accessible to tests, or changing
        // the screen scaling for all components including the test browser and framework overlays.

        protected override Container<Drawable> Content => content;

        protected AdaptiveTooltipContainer content;

        protected bool LoadFailed { get; set; }

        public YoutubeClient YouTubeClient { get; set; }

        protected YouTubeAPI YouTubeService { get; set; }

        protected GoogleOAuth2 GoogleOAuth2 { get; set; }

        /// <summary>
        /// Creates the Google OAuth client for the current platform.
        /// </summary>
        /// <remarks>
        /// The Android host replaces this with a client that receives the authorization redirect
        /// through a custom URI scheme instead of a loopback listener.
        /// </remarks>
        protected virtual GoogleOAuth2 CreateGoogleOAuth2() => new GoogleOAuth2(LocalConfig, !IsDeployedBuild);

        protected GoogleTranslate TranslateAPI { get; set; }

        /// <summary>
        /// The speech recognition service used by the search interface.
        /// </summary>
        public IVoiceSearchService VoiceSearchService { get; private set; } = new UnsupportedVoiceSearchService();

        /// <summary>
        /// Creates the speech recognition service for the current platform.
        /// </summary>
        protected virtual IVoiceSearchService CreateVoiceSearchService() => new UnsupportedVoiceSearchService();

        /// <summary>
        /// The language in which the app is currently displayed in.
        /// </summary>
        public Bindable<Language> CurrentLanguage { get; } = new Bindable<Language>();

        private Bindable<string> frameworkLocale = null!;

        private IBindable<LocalisationParameters> localisationParameters = null!;

        protected AXPlayerConfigManager LocalConfig { get; private set; }
        protected AudioEffectsConfigManager AudioEffectsConfig { get; private set; }

        protected GlobalCursorDisplay GlobalCursorDisplay { get; private set; }

        public Bindable<LocalisableString> UpdateManagerVersionText = new Bindable<LocalisableString>();
        public Bindable<bool> RestartRequired = new Bindable<bool>();
        public Bindable<double> CurrentTrackNormalizeVolume = new Bindable<double>(1);

        protected AudioNormalizationManager AudioNormalizationManager { get; private set; }

        protected AXPlayerAppBase()
        {
            Name = "AX Player";
        }

        protected Storage Storage { get; set; }

        private int allowableExceptions;

        /// <summary>
        /// Whether this platform provides the external media tools (ffmpeg, yt-dlp) used by the desktop hosts.
        /// </summary>
        public bool SupportsExternalMediaTools => RuntimeInfo.IsDesktop;

        public string GetFFmpegPath()
        {
            if (!SupportsExternalMediaTools)
                return string.Empty;

            switch (RuntimeInfo.OS)
            {
                case RuntimeInfo.Platform.Windows:
                {
                    return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/FFmpeg/bin/win-x64/ffmpeg.exe";
                }
                case RuntimeInfo.Platform.Linux:
                {
                    return "ffmpeg"; //linux uses global ffmpeg
                }
                case RuntimeInfo.Platform.macOS:
                {
                    switch (RuntimeInformation.ProcessArchitecture)
                    {
                        case Architecture.X64:
                            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/FFmpeg/bin/osx-x64/ffmpeg";
                        case Architecture.Arm64:
                            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/FFmpeg/bin/osx-arm64/ffmpeg";
                        default:
                            throw new PlatformNotSupportedException();
                    }
                }
                default:
                {
                    throw new PlatformNotSupportedException();
                }
            }
        }

        public string GetYtDlpPath()
        {
            if (!SupportsExternalMediaTools)
                return string.Empty;

            switch (RuntimeInfo.OS)
            {
                case RuntimeInfo.Platform.Windows:
                {
                    return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/yt-dlp.exe";
                }
                case RuntimeInfo.Platform.Linux:
                {
                    return "yt-dlp"; //linux uses global yt-dlp
                }
                default:
                {
                    throw new PlatformNotSupportedException();
                }
            }
        }

        /// <summary>
        /// Allows a maximum of one unhandled exception, per second of execution.
        /// </summary>
        /// <returns>Whether to ignore the exception and continue running.</returns>
        private bool onExceptionThrown(Exception ex)
        {
            if (Interlocked.Decrement(ref allowableExceptions) < 0)
            {
                Logger.Log("Too many unhandled exceptions, crashing out.");
                return false;
            }

            Logger.Log($"Unhandled exception has been allowed with {allowableExceptions} more allowable exceptions.");
            // restore the stock of allowable exceptions after a short delay.
            Task.Delay(1000).ContinueWith(_ => Interlocked.Increment(ref allowableExceptions));

            return true;
        }

        public Bindable<bool> UseSystemCursor = null!;

        public override void SetHost(GameHost host)
        {
            base.SetHost(host);

            // may be non-null for certain tests
            Storage ??= host.Storage;

            LocalConfig ??= new AXPlayerConfigManager(Storage);

            UseSystemCursor = LocalConfig.GetBindable<bool>(AXPlayerSetting.UseSystemCursor);

            UseSystemCursor.BindValueChanged(enabled =>
            {
                SetCursorVisibility(enabled.NewValue);
            }, true);

            foreach (var handler in host.AvailableInputHandlers)
            {
                if (handler is MouseHandler)
                {
                    (handler as MouseHandler).UseRelativeMode.Value = false; //we don't use raw mouse movement
                }
            }

            host.ExceptionThrown += onExceptionThrown;
        }

        public void SetCursorVisibility(bool visible)
        {
            if (Host.Window != null)
            {
                if (visible)
                {
                    Host.Window.CursorState = CursorState.Default;
                }
                else
                {
                    Host.Window.CursorState |= CursorState.Hidden;
                }
            }
        }

        public string ParseVideoQuality()
        {
            VideoQuality videoQuality = LocalConfig.Get<VideoQuality>(AXPlayerSetting.VideoQuality);

            switch (videoQuality)
            {
                case VideoQuality.Quality_8K:
                    return "4320p";
                case VideoQuality.Quality_4K:
                    return "2160p";
                case VideoQuality.Quality_1440p:
                    return "1440p";
                case VideoQuality.Quality_1080p:
                    return "1080p";
                case VideoQuality.Quality_720p:
                    return "720p";
                case VideoQuality.Quality_480p:
                    return "480p";
                case VideoQuality.Quality_360p:
                    return "360p";
                case VideoQuality.Quality_240p:
                    return "240p";
                case VideoQuality.Quality_144p:
                    return "144p";
            }

            return string.Empty;
        }

        /// <summary>
        /// If supported by the platform, the game will automatically restart after the next exit.
        /// </summary>
        /// <returns>Whether a restart operation was queued.</returns>
        public virtual bool RestartAppWhenExited() => false;

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            sentry.Dispose();

            AudioEffectsConfig?.Dispose();
            LocalConfig?.Dispose();

            if (Host != null)
                Host.ExceptionThrown -= onExceptionThrown;
        }

        protected SessionStatics SessionStatics { get; private set; }

        public virtual Version AssemblyVersion => Assembly.GetEntryAssembly()?.GetName().Version ?? new Version();

        /// <summary>
        /// MD5 representation of the game executable.
        /// </summary>
        public string VersionHash { get; private set; }

        public bool IsDeployedBuild => AssemblyVersion.Major > 0;

        public virtual string Version
        {
            get
            {
                if (!IsDeployedBuild)
                    return @"local " + (DebugUtils.IsDebugBuild ? @"debug" : @"release");

                string informationalVersion = Assembly.GetEntryAssembly()?
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                    .InformationalVersion;

                if (!string.IsNullOrEmpty(informationalVersion))
                    return informationalVersion.Split('+').First();

                Version version = AssemblyVersion;
                return $@"{version.Major}.{version.Minor}.{version.Build}";
            }
        }

        public Action RestartAction;
        public Bindable<bool> UpdateButtonEnabled = new Bindable<bool>();

        private OverlayColourProvider overlayColourProvider;
        private ProjectYomiColour colours = null!;

        private IdleTracker idleTracker;

        /// <summary>
        /// Whether the user is currently in an idle state.
        /// </summary>
        public IBindable<bool> IsIdle => idleTracker.IsIdle;

        public AXPlayerLaunchOptions LaunchOptions;

        private OverlayColourScheme colourScheme;
        private SentryClient sentry { get; set; }

        /// <summary>
        /// The fonts that the user added for the closed captions.
        /// </summary>
        public CustomCaptionFonts CustomCaptionFonts { get; private set; }

        public Bindable<AXPlayerUpdateInfo> UpdateInfo = new Bindable<AXPlayerUpdateInfo>();

        public Bindable<UpdaterStatus> UpdateStatus = new Bindable<UpdaterStatus>();

        [BackgroundDependencyLoader]
        private void load(FrameworkConfigManager frameworkConfig)
        {
            try
            {
                Logger.Log($"Here we go!");
                RestartRequired.Value = false;
                UpdateManagerVersionText.Value = Version;
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                //Logger.Log(Host.CacheStorage.GetStorageForDirectory("videos").GetFullPath("videoId") + @"\video.mp4");
                Resources.AddStore(new DllResourceStore(typeof(AXPlayerAppResources).Assembly));
                //Resources.AddStore(new NamespacedResourceStore<byte[]>(new DllResourceStore(typeof(AXPlayerAppBase).Assembly), "BuiltInResources"));

                InitialiseFonts();

                // For some atlases, its recommended to use LargeTextureStore. e.g: mipmapping, incorrect positioning due to the atlas scale adjust, etc
                IResourceStore<TextureUpload> texUpload = Host.CreateTextureLoaderStore(Resources);
                LargeTextureStore largeTs = new(Host.Renderer, texUpload);
                largeTs.AddTextureSource(texUpload);
                dependencies.CacheAs(largeTs);

                frameworkLocale = frameworkConfig.GetBindable<string>(FrameworkSetting.Locale);
                frameworkLocale.BindValueChanged(_ => updateLanguage());

                localisationParameters = Localisation.CurrentParameters.GetBoundCopy();
                localisationParameters.BindValueChanged(_ => updateLanguage(), true);

                CurrentLanguage.BindValueChanged(val => frameworkLocale.Value = val.NewValue.ToCultureCode());

                BindDeArrowPreferences();

                RequestUpdateWindowTitle(string.Empty);
                showVersionOnWindowTitle = LocalConfig.GetBindable<bool>(AXPlayerSetting.ShowVersionOnWindowTitle);
                showVersionOnWindowTitle.BindValueChanged(_ => RequestUpdateWindowTitle(currentWindowCustomTitle), true);

                dependencies.Cache(LocalConfig);

                // Platform hosts may create a subclass, and Cache() registers the runtime type, so the
                // client has to be registered as the base type the screens resolve.
                dependencies.CacheAs<GoogleOAuth2>(GoogleOAuth2 = CreateGoogleOAuth2());

                dependencies.Cache(AudioNormalizationManager = new AudioNormalizationManager(this, LocalConfig));

                // The fonts the user drops into the caption-fonts folder are registered with the game here,
                // so every caption that is drawn afterwards can use them.
                dependencies.Cache(CustomCaptionFonts = new CustomCaptionFonts(this, Storage, LocalConfig));

                dependencies.Cache(TranslateAPI = new GoogleTranslate(this, frameworkConfig));
                dependencies.Cache(YouTubeService = new YouTubeAPI(this, frameworkConfig, TranslateAPI, LocalConfig, GoogleOAuth2, !IsDeployedBuild, new HttpClient()));
                dependencies.Cache(YouTubeClient = new YoutubeClient());
                dependencies.CacheAs(VoiceSearchService = CreateVoiceSearchService());

                dependencies.Cache(sentry = new SentryClient(this, GoogleOAuth2, YouTubeService, Storage));

                dependencies.Cache(AudioEffectsConfig = new AudioEffectsConfigManager(Storage));
                dependencies.Cache(SessionStatics = new SessionStatics());

                colourScheme = LocalConfig.Get<OverlayColourScheme>(AXPlayerSetting.ColourScheme);

                GlobalActionContainer globalBindings;
                var shortcutManager = new GlobalShortcutManager(LocalConfig);
                dependencies.Cache(shortcutManager);
                LocalConfig.ShortcutManager = shortcutManager;
                AudioEffectsConfig.ShortcutManager = shortcutManager;

                ProjectYomiMenuSamples menuSamples;
                dependencies.Cache(menuSamples = new ProjectYomiMenuSamples());
                base.Content.Add(menuSamples);

                dependencies.CacheAs(idleTracker = new AppIdleTracker(6000));

                dependencies.CacheAs(colours = new ProjectYomiColour());

                dependencies.CacheAs(overlayColourProvider = new OverlayColourProvider(
                    colourScheme,
                    LocalConfig.Get<bool>(AXPlayerSetting.DarkMode)));

                Logger.Log($"🎨 OverlayColourProvider loaded");

                /*
                // Ensure game and tests scale with window size and screen DPI.
                base.Content.Add(
                    new ScalingContainerNew(ScalingMode.Everything)
                    {
                        Child = globalBindings = new GlobalActionContainer(this)
                        {
                            Children = new Drawable[]
                            {
                                (GlobalCursorDisplay = new GlobalCursorDisplay
                                {
                                    RelativeSizeAxes = Axes.Both
                                }).WithChild(content = new AdaptiveTooltipContainer(GlobalCursorDisplay.MenuCursor)
                                {
                                    RelativeSizeAxes = Axes.Both
                                }),
                            }
                        }
                });
                */

                base.Content.Add(SafeAreaContainer = new SafeAreaContainer
                {
                    SafeAreaOverrideEdges = SafeAreaOverrideEdges,
                    RelativeSizeAxes = Axes.Both,
                    Child = CreateScalingContainer().WithChild(globalBindings = new GlobalActionContainer(this, shortcutManager)
                    {
                        Children = new Drawable[]
                        {
                            (GlobalCursorDisplay = new GlobalCursorDisplay
                            {
                                RelativeSizeAxes = Axes.Both
                            }).WithChild(content = new AdaptiveTooltipContainer(GlobalCursorDisplay.MenuCursor)
                            {
                                RelativeSizeAxes = Axes.Both
                            }),
                        }
                    })
                });

                Logger.Log($"Scaling container loaded");

                trackAudioEffects();

                Audio.DeviceInitialisedAction = () =>
                {
                    trackAudioEffects();
                };
            }
            catch (Exception ex)
            {
                LoadFailed = true;
                Logger.Error(ex, "Failed to initialize app!");

                base.Content.Child = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Children = new Drawable[]
                    {
                        new ProjectYomiSpriteText
                        {
                            Text = "Failed to initialize app!",
                            Font = FontUsage.Default.With("Roboto", 32, "Regular"),
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre
                        },
                        new ProjectYomiSpriteText
                        {
                            Text = $"{ex.GetType().Name}: {ex.Message}",
                            Font = FontUsage.Default.With("Roboto", 16, "Regular"),
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Colour = Color4.Red,
                        }
                    }
                };
            }
        }

        public Bindable<double> MuteBindable = new Bindable<double>(0);

        #region Audio Effects
        private Bindable<bool> enableReverb = null!;
        private Bindable<bool> rotateEnabled = null!;
        private Bindable<bool> echoEnabled = null!;
        private Bindable<bool> distortionEnabled = null!;
        private Bindable<bool> chorusEnabled = null!;

        private Bindable<float> reverbWetMix = null!;
        private Bindable<float> reverbRoomSize = null!;
        private Bindable<float> reverbDamp = null!;
        private Bindable<float> reverbStereoWidth = null!;

        private Bindable<float> echoDryMix = null!;
        private Bindable<float> echoWetMix = null!;
        private Bindable<float> echoFeedback = null!;
        private Bindable<float> echoDelay = null!;

        private Bindable<float> rotateRate = null!;

        private Bindable<float> distortionVolume = null!;
        private Bindable<float> distortionDrive = null!;

        private Bindable<bool> karaokeModeEnabled = null!;

        private Bindable<float> chorusDryMix = null!;
        private Bindable<float> chorusWetMix = null!;
        private Bindable<float> chorusFeedback = null!;
        private Bindable<float> chorusMinSweep = null!;
        private Bindable<float> chorusMaxSweep = null!;
        private Bindable<float> chorusRate = null!;

        private Bindable<bool> eightBitEffectEnabled = null!;
        private Bindable<float> eightBitEffectBitDepth = null!;
        private Bindable<float> eightBitEffectDownsampleRatio = null!;

        private Bindable<bool> equalizerEnabled = null!;
        private Bindable<float>[] equalizerGains = null!;
        private TenBandEqualizerEffect equalizerEffect;

        private ReverbParameters reverbParameters = new ReverbParameters();
        private RotateParameters rotateParameters = new RotateParameters();
        private EchoParameters echoParameters = new EchoParameters();
        private DistortionParameters distortionParameters = new DistortionParameters();
        private ChorusParameters chorusParameters = new ChorusParameters();
        private DSPProcedure _karaokeDsp;
        private DSPProcedure _eightBitDsp;

        private void trackAudioEffects()
        {
            Schedule(() =>
            {
                #region Init Step
                if (enableReverb != null && enableReverb.Value)
                    Audio.TrackMixer.RemoveEffect(reverbParameters);

                if (rotateEnabled != null && rotateEnabled.Value)
                    Audio.TrackMixer.RemoveEffect(rotateParameters);

                if (echoEnabled != null && echoEnabled.Value)
                    Audio.TrackMixer.RemoveEffect(echoParameters);

                if (distortionEnabled != null && distortionEnabled.Value)
                    Audio.TrackMixer.RemoveEffect(distortionParameters);

                if (karaokeModeEnabled != null && karaokeModeEnabled.Value)
                    Audio.TrackMixer.RemoveDSP(_karaokeDsp);

                if (chorusEnabled != null && chorusEnabled.Value)
                    Audio.TrackMixer.RemoveEffect(chorusParameters);

                if (eightBitEffectEnabled != null && eightBitEffectEnabled.Value)
                    Audio.TrackMixer.RemoveDSP(_eightBitDsp);

                equalizerEffect?.Dispose();
                equalizerEffect = null;

                enableReverb = null;
                rotateEnabled = null;
                echoEnabled = null;
                distortionEnabled = null;
                chorusEnabled = null;
                reverbWetMix = null;
                reverbRoomSize = null;
                reverbDamp = null;
                reverbStereoWidth = null;
                echoDryMix = null;
                echoWetMix = null;
                echoFeedback = null;
                echoDelay = null;
                rotateRate = null;
                distortionVolume = null;
                distortionDrive = null;
                karaokeModeEnabled = null;
                chorusDryMix = null;
                chorusWetMix = null;
                chorusFeedback = null;
                chorusMinSweep = null;
                chorusMaxSweep = null;
                chorusRate = null;
                eightBitEffectEnabled = null;
                eightBitEffectBitDepth = null;
                eightBitEffectDownsampleRatio = null;
                equalizerEnabled = null;
                equalizerGains = null;
                reverbParameters = new ReverbParameters();
                rotateParameters = new RotateParameters();
                echoParameters = new EchoParameters();
                distortionParameters = new DistortionParameters();
                chorusParameters = new ChorusParameters();
                _karaokeDsp = null;
                _eightBitDsp = null;

                Logger.Log("Tracking audio effects");
                #endregion

                #region Reverb
                enableReverb = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.ReverbEnabled);
                enableReverb.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddEffect(reverbParameters);
                    else
                        Audio.TrackMixer.RemoveEffect(reverbParameters);
                }, true);

                reverbWetMix = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ReverbWetMix);
                reverbWetMix.BindValueChanged(value =>
                {
                    reverbParameters.fWetMix = value.NewValue;

                    if (enableReverb.Value)
                        Audio.TrackMixer.UpdateEffect(reverbParameters);
                }, true);

                reverbRoomSize = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ReverbRoomSize);
                reverbRoomSize.BindValueChanged(value =>
                {
                    reverbParameters.fRoomSize = value.NewValue;

                    if (enableReverb.Value)
                        Audio.TrackMixer.UpdateEffect(reverbParameters);
                }, true);

                reverbDamp = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ReverbDamp);
                reverbDamp.BindValueChanged(value =>
                {
                    reverbParameters.fDamp = value.NewValue;

                    if (enableReverb.Value)
                        Audio.TrackMixer.UpdateEffect(reverbParameters);
                }, true);

                reverbStereoWidth = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ReverbStereoWidth);
                reverbStereoWidth.BindValueChanged(value =>
                {
                    reverbParameters.fWidth = value.NewValue;

                    if (enableReverb.Value)
                        Audio.TrackMixer.UpdateEffect(reverbParameters);
                }, true);
                #endregion

                #region Rotate
                rotateEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.RotateEnabled);
                rotateEnabled.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddEffect(rotateParameters);
                    else
                        Audio.TrackMixer.RemoveEffect(rotateParameters);
                }, true);

                rotateRate = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.RotateRate);
                rotateRate.BindValueChanged(value =>
                {
                    rotateParameters.fRate = value.NewValue;

                    if (rotateEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(rotateParameters);
                }, true);
                #endregion

                #region Echo
                echoEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.EchoEnabled);
                echoEnabled.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddEffect(echoParameters);
                    else
                        Audio.TrackMixer.RemoveEffect(echoParameters);
                }, true);

                echoDryMix = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.EchoDryMix);
                echoDryMix.BindValueChanged(value =>
                {
                    echoParameters.fDryMix = value.NewValue - 2;

                    if (echoEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(echoParameters);
                }, true);

                echoWetMix = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.EchoWetMix);
                echoWetMix.BindValueChanged(value =>
                {
                    echoParameters.fWetMix = value.NewValue - 2;

                    if (echoEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(echoParameters);
                }, true);

                echoFeedback = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.EchoFeedback);
                echoFeedback.BindValueChanged(value =>
                {
                    echoParameters.fFeedback = value.NewValue - 1;

                    if (echoEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(echoParameters);
                }, true);

                echoDelay = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.EchoDelay);
                echoDelay.BindValueChanged(value =>
                {
                    echoParameters.fDelay = value.NewValue;

                    if (echoEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(echoParameters);
                }, true);
                #endregion

                #region Distortion
                distortionEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.DistortionEnabled);
                distortionEnabled.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddEffect(distortionParameters);
                    else
                        Audio.TrackMixer.RemoveEffect(distortionParameters);
                }, true);

                distortionVolume = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.DistortionVolume);
                distortionVolume.BindValueChanged(value =>
                {
                    distortionParameters.fVolume = value.NewValue;

                    if (distortionEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(distortionParameters);
                }, true);

                distortionDrive = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.DistortionDrive);
                distortionDrive.BindValueChanged(value =>
                {
                    distortionParameters.fDrive = value.NewValue;

                    if (distortionEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(distortionParameters);
                }, true);
                #endregion

                #region Karaoke
                KaraokeVocalVolume = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.KaraokeVocalVolume);

                _karaokeDsp = new DSPProcedure(KaraokeDsp);

                karaokeModeEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.KaraokeEnabled);
                karaokeModeEnabled.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddDSP(_karaokeDsp, 1);
                    else
                        Audio.TrackMixer.RemoveDSP(_karaokeDsp);
                }, true);
                #endregion

                #region Chorus
                chorusEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.ChorusEnabled);
                chorusEnabled.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddEffect(chorusParameters);
                    else
                        Audio.TrackMixer.RemoveEffect(chorusParameters);
                }, true);

                chorusDryMix = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ChorusDryMix);
                chorusDryMix.BindValueChanged(value =>
                {
                    chorusParameters.fDryMix = value.NewValue - 2;

                    if (chorusEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(chorusParameters);
                }, true);

                chorusWetMix = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ChorusWetMix);
                chorusWetMix.BindValueChanged(value =>
                {
                    chorusParameters.fWetMix = value.NewValue - 2;

                    if (chorusEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(chorusParameters);
                }, true);

                chorusFeedback = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ChorusFeedback);
                chorusFeedback.BindValueChanged(value =>
                {
                    chorusParameters.fFeedback = value.NewValue - 1;

                    if (chorusEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(chorusParameters);
                }, true);

                chorusMinSweep = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ChorusMinSweep);
                chorusMinSweep.BindValueChanged(value =>
                {
                    chorusParameters.fMinSweep = value.NewValue;

                    if (chorusEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(chorusParameters);
                }, true);

                chorusMaxSweep = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ChorusMaxSweep);
                chorusMaxSweep.BindValueChanged(value =>
                {
                    chorusParameters.fMaxSweep = value.NewValue;

                    if (chorusEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(chorusParameters);
                }, true);

                chorusRate = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.ChorusRate);
                chorusRate.BindValueChanged(value =>
                {
                    chorusParameters.fRate = value.NewValue;

                    if (chorusEnabled.Value)
                        Audio.TrackMixer.UpdateEffect(chorusParameters);
                }, true);
                #endregion

                #region 8-bit Effect
                eightBitEffectBitDepth = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.EightBitEffectBitDepth);
                eightBitEffectDownsampleRatio = AudioEffectsConfig.GetBindable<float>(AudioEffectsSetting.EightBitEffectDownsampleRatio);

                _eightBitDsp = new DSPProcedure(EightBitDspCallback);

                eightBitEffectEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.EightBitEffectEnabled);
                eightBitEffectEnabled.BindValueChanged(enabled =>
                {
                    if (enabled.NewValue)
                        Audio.TrackMixer.AddDSP(_eightBitDsp, 1);
                    else
                        Audio.TrackMixer.RemoveDSP(_eightBitDsp);
                }, true);
                #endregion

                #region Equalizer
                equalizerEffect = new TenBandEqualizerEffect(Audio.TrackMixer);

                equalizerGains = new Bindable<float>[TenBandEqualizer.BAND_COUNT];

                for (int band = 0; band < TenBandEqualizer.BAND_COUNT; band++)
                {
                    int bandIndex = band;

                    equalizerGains[band] = AudioEffectsConfig.GetEqualizerGain(band);
                    equalizerGains[band].BindValueChanged(gain => equalizerEffect.SetGain(bandIndex, gain.NewValue), true);
                }

                equalizerEnabled = AudioEffectsConfig.GetBindable<bool>(AudioEffectsSetting.EqualizerEnabled);
                equalizerEnabled.BindValueChanged(enabled => equalizerEffect.SetAttached(enabled.NewValue), true);
                #endregion
            });
        }
        #endregion

        public Bindable<float> KaraokeVocalVolume { get; set; }

        private unsafe void KaraokeDsp(int handle, int channel, IntPtr buffer, int length, IntPtr user)
        {
            int sampleCount = length / sizeof(float);
            float[] samples = new float[sampleCount];

            Marshal.Copy(buffer, samples, 0, sampleCount);

            for (int i = 0; i < sampleCount; i += 2)
            {
                float left = samples[i];
                float right = samples[i + 1];

                // 보컬이 제거된 반주 소리 (L-R 연산)
                float karaokeSample = (left - right) * 0.5f;

                // VocalVolume이 1.0이면 원본 소리
                // VocalVolume이 0.0이면 보컬 제거 소리
                float vocalVolume = KaraokeVocalVolume.Value;
                float karaokeVolume = 1.0f - vocalVolume;

                samples[i] =
                    left * vocalVolume +
                    karaokeSample * karaokeVolume;

                samples[i + 1] =
                    right * vocalVolume +
                    karaokeSample * karaokeVolume;
            }

            Marshal.Copy(samples, 0, buffer, sampleCount);
        }

        float bitDepth = 8;
        float downsampleRatio = 0.25f; // 원본의 1/4 속도로 갱신 = 거친 chiptune 느낌

        float[] held = new float[2];
        float phase = 0f;

        public unsafe void EightBitDspCallback(int handle, int channel, IntPtr buffer, int length, IntPtr user)
        {
            // BASS DSP는 대체로 float PCM 버퍼를 전달합니다.
            int sampleCount = length / sizeof(float);
            var samples = new float[sampleCount];
            Marshal.Copy(buffer, samples, 0, sampleCount);

            const int channels = 2; // 실제 채널 수에 맞게 지정
            float levels = (1 << (int)eightBitEffectBitDepth.Value) - 1; // 255

            for (int i = 0; i < sampleCount; i += channels)
            {
                bool refresh = phase <= 0f;

                for (int ch = 0; ch < channels; ch++)
                {
                    if (refresh)
                    {
                        float x = Math.Clamp(samples[i + ch], -1f, 1f);

                        // 8-bit quantization: -1..1 → 256 discrete levels
                        held[ch] = MathF.Round(x * levels) / levels;
                    }

                    samples[i + ch] = held[ch];
                }

                phase += downsampleRatio;
                if (phase >= 1f)
                    phase -= 1f;
            }

            Marshal.Copy(samples, 0, buffer, sampleCount);
        }

        public virtual void AttemptExit(bool forceQuit = false)
        {
            if (!OnExiting())
                Exit();
            else
                Scheduler.AddDelayed(() => AttemptExit(forceQuit), 2000);
        }

        public virtual void RegisterMessage(IAXPlayerAppMessageHandler appMessageHandler)
        {
            AppMessageHandler = appMessageHandler;
        }

        protected virtual void ExitApp() => Exit();

        public IAXPlayerAppMessageHandler AppMessageHandler;

        protected virtual Container CreateScalingContainer() => new DrawSizePreservingFillContainer();

        /// <summary>
        /// The <see cref="Edges"/> that the game should be drawn over at a top level.
        /// Defaults to <see cref="Edges.None"/>.
        /// </summary>
        protected virtual Edges SafeAreaOverrideEdges => Edges.None;

        protected SafeAreaContainer SafeAreaContainer { get; private set; }

        private DependencyContainer dependencies;
        private string currentWindowCustomTitle = string.Empty;
        private Bindable<bool> showVersionOnWindowTitle;

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent) =>
            dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

        public void RequestUpdateWindowTitle(string customTitle)
        {
            if (Host.Window == null)
                return;

            currentWindowCustomTitle = customTitle;

            string newTitle = IsDeployedBuild ? $"AX Player{(showVersionOnWindowTitle?.Value == true ? $" {Version}" : string.Empty)}" : $"AX Player{(showVersionOnWindowTitle?.Value == true ? $" {Version}" : string.Empty)} (development)";

            if (!string.IsNullOrEmpty(customTitle))
            {
                newTitle = IsDeployedBuild ? $"AX Player{(showVersionOnWindowTitle?.Value == true ? $" {Version}" : string.Empty)} | {customTitle}" : $"AX Player{(showVersionOnWindowTitle?.Value == true ? $" {Version}" : string.Empty)} (development) | {customTitle}";
            }

            if (newTitle != Host.Window.Title)
                Host.Window.Title = newTitle;
        }

        private void updateLanguage() => CurrentLanguage.Value = LanguageExtensions.GetLanguageFor(frameworkLocale.Value, localisationParameters.Value);

        private Bindable<DeArrowTitleCasingMode> deArrowTitleCasing;
        private Bindable<bool> deArrowFilmstripThumbnails;

        /// <summary>
        /// Applies the DeArrow preferences (and re-applies them whenever the user changes them), so the branding
        /// that is resolved always matches what the user asked for.
        /// </summary>
        private void BindDeArrowPreferences()
        {
            deArrowTitleCasing = LocalConfig.GetBindable<DeArrowTitleCasingMode>(AXPlayerSetting.DeArrowTitleCasing);
            deArrowFilmstripThumbnails = LocalConfig.GetBindable<bool>(AXPlayerSetting.DeArrowFilmstripThumbnails);

            applyDeArrowPreferences();

            deArrowTitleCasing.BindValueChanged(_ => applyDeArrowPreferences());
            deArrowFilmstripThumbnails.BindValueChanged(_ => applyDeArrowPreferences());
        }

        private void applyDeArrowPreferences()
            => DeArrow.Configure(deArrowTitleCasing.Value.ToTitleCasing(), deArrowFilmstripThumbnails.Value);

        protected virtual void InitialiseFonts()
        {
            AXPlayerFontLoader.LoadFonts(this, Resources);
        }

        public void EnableTrackNormlization()
        {
            Audio.Tracks.AddAdjustment(osu.Framework.Audio.AdjustableProperty.Volume, CurrentTrackNormalizeVolume);
        }

        public void DisableTrackNormalization()
        {
            Audio.Tracks.RemoveAdjustment(osu.Framework.Audio.AdjustableProperty.Volume, CurrentTrackNormalizeVolume);
        }
    }
}
