// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Input.Events;

namespace PrismPlayer.App.Graphics.Containers
{
    public partial class ProjectYomiScrollContainerWithEvents : ProjectYomiScrollContainer
    {
        public Action OnScrollUp;
        public Action OnScrollDown;

        private bool handlingScrollEvent;

        protected override bool OnScroll(ScrollEvent e)
        {
            // The base implementation may route wheel input through OnUserScroll too.
            // Suppress that second notification so each input invokes the action once.
            handlingScrollEvent = true;
            bool handled;

            try
            {
                handled = base.OnScroll(e);
            }
            finally
            {
                handlingScrollEvent = false;
            }

            invokeScrollAction(e.ScrollDelta.Y * -1);
            return handled;
        }

        protected override void OnUserScroll(double value, bool animated = true, double? distanceDecay = null)
        {
            if (!handlingScrollEvent)
                invokeScrollAction(value);

            base.OnUserScroll(value, animated, distanceDecay);
        }

        private void invokeScrollAction(double delta)
        {
            if (delta < 0)
                OnScrollUp?.Invoke();
            else if (delta > 0)
                OnScrollDown?.Invoke();
        }
    }
}
