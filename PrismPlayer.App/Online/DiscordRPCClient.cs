// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using DiscordRPC;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Containers;
using osu.Framework.Logging;
using osu.Framework.Threading;

namespace PrismPlayer.App.Online
{
    /// <summary>
    /// Keeps the Discord rich presence in sync with the player.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Discord accepts only a handful of presence updates per twenty seconds and discards the rest,
    /// so calls are coalesced here instead of being forwarded one by one: <see cref="UpdatePresence"/>
    /// just stores the newest payload and a single scheduled task sends whatever is current once the
    /// rate limit allows it again.
    /// </para>
    /// <para>
    /// The presence is delivered over the IPC endpoint the Discord client hosts on the same machine
    /// (a named pipe on Windows, a unix domain socket on the other desktop platforms). Android has no
    /// such endpoint, so the component is a harmless no-op there: no Discord client is created and
    /// requested presences are simply dropped. This makes it safe to load the component on every platform.
    /// </para>
    /// </remarks>
    public partial class DiscordRPCClient : CompositeDrawable
    {
        public const string DISCORD_APP_ID = "1474920449442840586";

        /// <summary>
        /// Discord drops updates beyond roughly five per twenty seconds, so bursts are spread out.
        /// </summary>
        private const long minimum_update_interval_ms = 4000;

        /// <summary>
        /// Whether the current platform has a Discord IPC endpoint to connect to.
        /// </summary>
        /// <remarks>
        /// <see cref="RuntimeInfo.IsDesktop"/> already excludes the mobile hosts, but Android is also
        /// rejected explicitly, so an accidental change to the framework's platform detection cannot
        /// revive a connection loop that could never succeed on a device.
        /// </remarks>
        public static bool IsPlatformSupported => RuntimeInfo.IsDesktop && !OperatingSystem.IsAndroid();

        private readonly object presenceLock = new object();

        private DiscordRpcClient client;

        private RichPresence pendingPresence;
        private bool hasPendingPresence;
        private ScheduledDelegate pendingFlush;

        private long lastUpdateTime;
        private bool disposed;

        /// <summary>
        /// Set once loading finishes when this platform has no Discord client to hand a presence to.
        /// </summary>
        private bool presenceUnavailable;

        /// <summary>
        /// Whether a presence can currently be sent to Discord.
        /// </summary>
        public bool IsConnected => canSendUpdates;

        private bool canSendUpdates => !disposed && client != null && client.IsInitialized;

        [BackgroundDependencyLoader]
        private void load()
        {
            client = CreateClient();

            if (client == null)
            {
                // Nothing on this platform would ever answer the connection attempt, so every presence
                // update stays a no-op instead of being queued for a connection that cannot happen.
                lock (presenceLock)
                {
                    presenceUnavailable = true;

                    // Requests made while loading may have been queued for a client that will never exist.
                    pendingPresence = null;
                    hasPendingPresence = false;
                }

                Logger.Log("[Discord] Rich presence is unavailable on this platform; the Discord client stays inactive.", LoggingTarget.Runtime);
                return;
            }

            try
            {
                client.OnReady += (_, e) =>
                {
                    Logger.Log($"[Discord] Connected to discord with user {e.User.Username}", LoggingTarget.Runtime);

                    // A presence requested while the connection was still being established is
                    // flushed as soon as Discord accepts one.
                    lock (presenceLock)
                        scheduleFlush();
                };

                client.OnConnectionFailed += (_, _) => Logger.Log("[Discord] Could not reach the Discord client; retrying in the background.", LoggingTarget.Runtime, LogLevel.Important);
                client.OnError += (_, e) => Logger.Log($"[Discord] {e.Message}", LoggingTarget.Runtime, LogLevel.Important);

                client.Initialize();
                Logger.Log("[Discord] Discord RPC initialized.", LoggingTarget.Runtime);
            }
            catch (Exception e)
            {
                // A missing or broken Discord installation must never take the player down with it.
                client = null;
                Logger.Error(e, "[Discord] Failed to initialise the Discord RPC client.");
            }
        }

        /// <summary>
        /// Creates the underlying Discord IPC client.
        /// </summary>
        /// <returns>The client, or <c>null</c> when this platform has no endpoint to connect to.</returns>
        /// <remarks>
        /// Mobile hosts override this to return <c>null</c>; keeping the decision behind a factory means
        /// the platform support can also be simulated in tests without a Discord installation.
        /// </remarks>
        protected virtual DiscordRpcClient CreateClient()
        {
            if (!IsPlatformSupported)
                return null;

            return new DiscordRpcClient(DISCORD_APP_ID, -1)
            {
                Logger = new DiscordRPCLogger(),
                // Identical payloads never reach the pipe, so handlers that fire without changing
                // anything (locale, tray, username display) stay free.
                SkipIdenticalPresence = true,
            };
        }

        /// <summary>
        /// Requests the given presence. Safe to call from any thread.
        /// </summary>
        public void UpdatePresence(RichPresence richPresence) => enqueue(richPresence);

        /// <summary>
        /// Requests the presence to be cleared. Safe to call from any thread.
        /// </summary>
        public void ClearPresence() => enqueue(null);

        private void enqueue(RichPresence richPresence)
        {
            lock (presenceLock)
            {
                // Without a client there is nothing to send the presence to, so it is dropped immediately.
                if (disposed || presenceUnavailable)
                    return;

                pendingPresence = richPresence;
                hasPendingPresence = true;

                scheduleFlush();
            }
        }

        /// <summary>
        /// Sends the queued presence now, or schedules a single flush for when the rate limit allows.
        /// </summary>
        /// <remarks>Must be called with <see cref="presenceLock"/> held.</remarks>
        private void scheduleFlush()
        {
            if (pendingFlush != null || !canSendUpdates)
                return;

            long delay = minimum_update_interval_ms - (Environment.TickCount64 - lastUpdateTime);

            pendingFlush = Scheduler.AddDelayed(flush, Math.Max(0, delay));
        }

        private void flush()
        {
            lock (presenceLock)
            {
                pendingFlush = null;

                if (!hasPendingPresence)
                    return;

                if (!canSendUpdates)
                {
                    // Keep the request around for the next connection attempt (or for OnReady).
                    return;
                }

                RichPresence presence = pendingPresence;

                pendingPresence = null;
                hasPendingPresence = false;
                lastUpdateTime = Environment.TickCount64;

                try
                {
                    if (presence == null)
                        client.ClearPresence();
                    else
                        client.SetPresence(presence);
                }
                catch (Exception e)
                {
                    Logger.Error(e, "[Discord] Failed to update the Discord rich presence.");
                }
            }
        }

        /// <summary>
        /// The Discord user the presence is shown for, or <c>null</c> while Discord is not connected.
        /// </summary>
        /// <remarks>Always <c>null</c> on platforms without a Discord client, such as Android.</remarks>
        public User GetCurrentUser() => client?.CurrentUser;

        protected override void Dispose(bool isDisposing)
        {
            lock (presenceLock)
            {
                disposed = true;

                pendingFlush?.Cancel();
                pendingFlush = null;

                pendingPresence = null;
                hasPendingPresence = false;
            }

            if (isDisposing)
            {
                try
                {
                    client?.Dispose();
                }
                catch (Exception e)
                {
                    Logger.Error(e, "[Discord] Failed to dispose the Discord RPC client.");
                }

                client = null;
            }

            base.Dispose(isDisposing);
        }
    }
}
