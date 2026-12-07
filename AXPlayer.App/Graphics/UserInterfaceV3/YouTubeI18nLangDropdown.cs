// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AXPlayer.App.Config;
using AXPlayer.App.Graphics.UserInterfaceV2;
using AXPlayer.App.Online;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Localisation;
using osu.Framework.Logging;

namespace AXPlayer.App.Graphics.UserInterfaceV3
{
    public partial class YouTubeI18nLangDropdown : FormDropdown<YouTubeI18nLangItem>
    {
        [Resolved]
        private AXPlayerApp app { get; set; }

        [Resolved]
        private AXPlayerConfigManager config { get; set; }

        [Resolved]
        private YoutubeExplode.YoutubeClient youtubeService { get; set; }

        [Resolved]
        private GoogleTranslate googleTranslate { get; set; }

        private Bindable<int> closedCaptionLanguageValue;

        private Bindable<Localisation.Language> uiLanguage;

        [BackgroundDependencyLoader]
        private void load()
        {
            uiLanguage = app.CurrentLanguage.GetBoundCopy();
        }

        public async Task RefreshCaptionLanguages(string videoId)
        {
            uiLanguage.UnbindEvents();
            try
            {
                var trackManifest = await youtubeService.Videos.ClosedCaptions.GetManifestAsync(videoId);

                List<YouTubeI18nLangItem> items = new List<YouTubeI18nLangItem>();

                var trackLists = trackManifest.Tracks;

                foreach (var item in trackLists)
                {
                    YouTubeI18nLangItem youTubeI18NLangItem = new YouTubeI18nLangItem
                    {
                        Hl = item.Language.Code,
                        Name = item.Language.Name,
                    };

                    items.Add(youTubeI18NLangItem);
                }

                Items = items;

                if (!Current.Disabled && items.Count > 0)
                {
                    YouTubeI18nLangItem localised = items.FirstOrDefault(lang => lang.Hl.Contains(CultureInfo.CurrentCulture.Name)) ?? items[0];

                    Current.Value = localised;
                    Current.Default = localised;

                    uiLanguage.BindValueChanged(locale =>
                    {
                        Task.Run(async () =>
                        {
                            Schedule(async () =>
                            {
                                await RefreshCaptionLanguages(videoId);
                            });
                        });
                    });
                }
            }
            catch (Exception e)
            {
                Current.Disabled = false;
                Logger.Error(e, e.GetDescription());
            }
        }

        protected override LocalisableString GenerateItemText(YouTubeI18nLangItem item)
        {
            try
            {
                return item.Name;
            }
            catch
            {
                return base.GenerateItemText(item);
            }
        }
    }
}
