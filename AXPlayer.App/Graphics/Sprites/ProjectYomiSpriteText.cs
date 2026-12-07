// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics.Sprites;

namespace AXPlayer.App.Graphics.Sprites
{
    public partial class ProjectYomiSpriteText : SpriteText
    {
        [Obsolete("Use TruncatingSpriteText instead.")]
        public new bool Truncate
        {
            set => throw new InvalidOperationException($"Use {nameof(TruncatingSpriteText)} instead.");
        }

        public ProjectYomiSpriteText(bool enableShadow = true)
        {
            Font = AXPlayerApp.DefaultFont;

            // the default font may have changed since this text was constructed (e.g. on a background thread), so catch up with it.
            FontContainer = this;

            Shadow = enableShadow;
        }

        /// <summary>
        /// A container whose hierarchy this text should follow the <see cref="AXPlayerApp.DefaultFont"/> of.
        /// A text created on a background thread can't schedule yet, so it is refreshed together with its container instead.
        /// </summary>
        internal SpriteText FontContainer
        {
            set
            {
                if (IsLoaded)
                    AXPlayerApp.ScheduleRefreshFonts(value, Font);
                else
                    value.OnLoadComplete += _ => AXPlayerApp.ScheduleRefreshFonts(value, Font);
            }
        }
    }
}
