// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System.Threading.Tasks;
using PrismPlayer.App.Online;
using DiscordRPC;
using NUnit.Framework;
using osu.Framework.Testing;

namespace PrismPlayer.App.Tests.Visual.Online
{
    /// <summary>
    /// Covers <see cref="DiscordRPCClient"/> on hosts that have no Discord IPC endpoint, such as Android:
    /// the component must stay inert instead of queueing presences for a connection that cannot happen.
    /// </summary>
    [TestFixture]
    public partial class TestSceneDiscordRPCClient : AXPlayerTestScene
    {
        /// <summary>
        /// A client whose host has no Discord IPC endpoint, which is what the Android host resolves to.
        /// </summary>
        private partial class NoEndpointDiscordRPCClient : DiscordRPCClient
        {
            protected override DiscordRpcClient CreateClient() => null!;
        }

        private NoEndpointDiscordRPCClient rpc = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create a client without a Discord endpoint", () => Add(rpc = new NoEndpointDiscordRPCClient()));
        }

        [TearDownSteps]
        public void TearDownSteps()
        {
            // Disposing twice is a no-op, so the tests that dispose the client themselves can share this step.
            AddStep("dispose the client", () => Remove(rpc, true));
        }

        [Test]
        public void TestDesktopHostIsSupported()
        {
            AddAssert("rich presence is supported on the desktop test host", () => DiscordRPCClient.IsPlatformSupported);
        }

        [Test]
        public void TestNoConnectionIsReported()
        {
            AddAssert("not connected", () => !rpc.IsConnected);
            AddAssert("no user to show", () => rpc.GetCurrentUser() == null);
        }

        [Test]
        public void TestPresenceRequestsAreDropped()
        {
            Task? backgroundRequest = null;

            AddStep("request a presence", () => rpc.UpdatePresence(new RichPresence { Details = "AX Player" }));
            AddStep("clear the presence", () => rpc.ClearPresence());
            AddStep("request a presence from a background thread", () => backgroundRequest = Task.Run(() => rpc.UpdatePresence(new RichPresence { Details = "AX Player" })));

            AddUntilStep("the background request completed", () => backgroundRequest?.IsCompleted == true);

            AddAssert("the background request did not fail", () => backgroundRequest!.IsCompletedSuccessfully);
            AddAssert("still not connected", () => !rpc.IsConnected);
            AddAssert("still no user to show", () => rpc.GetCurrentUser() == null);
        }

        [Test]
        public void TestRequestsAfterDisposalAreIgnored()
        {
            AddStep("dispose the client before requesting anything", () => Remove(rpc, true));

            AddStep("request a presence", () => rpc.UpdatePresence(new RichPresence { Details = "AX Player" }));
            AddStep("clear the presence", () => rpc.ClearPresence());

            AddAssert("still not connected", () => !rpc.IsConnected);
        }
    }
}
