// Copyright (c) 2026 ZeroMayo <boomboxrapsody@gmail.com>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using AXPlayer.App.Utils;
using AXPlayer.Desktop.Windows.LowLatency;
using osu.Framework;
using osu.Framework.Development;
using osu.Framework.Platform;
using Velopack;

namespace AXPlayer.Desktop.Windows
{
    public static class Program
    {
        public static void Main()
        {
            string gameName = @"AXPlayer";

            VelopackApp.Build().Run();

            // NVIDIA profiles are based on the executable name of a process.
            // Stable sets this setting to "Off", which may not be what we want, so let's force it back to the default "Auto" on startup.
            if (OperatingSystem.IsWindows())
                NVAPI.ThreadedOptimisations = NvThreadControlSetting.OGL_THREAD_CONTROL_DEFAULT;

            // This is a safe default. Localised usages should specify lower values as required.
            AppDomain.CurrentDomain.SetData("REGEX_DEFAULT_MATCH_TIMEOUT", TimeSpan.FromMilliseconds(1000));

            HostOptions hostOptions = new HostOptions
            {
                FriendlyGameName = "AX Player",
            };

            if (DebugUtils.IsDebugBuild)
                gameName = "AXPlayer-development";

            string[] args = Environment.GetCommandLineArgs();

            int index = Array.IndexOf(args, "--id");

            string? startVideoid = index >= 0 && index + 1 < args.Length
                ? args[index + 1]
                : null;

            bool exitOnVideoFinished = args.Contains("--exit-on-video-finished");

            bool cmdOptionsHelpArg = args.Contains("--help");

            if (cmdOptionsHelpArg)
            {
                Console.WriteLine("AX Player Command Line Options:");
                Console.WriteLine("  --id <video_id>          - Start playing a specific video by ID");
                Console.WriteLine("  --exit-on-video-finished - Exit the application when the video finishes");
                Console.WriteLine("  --help                     - Show this help message");
                return;
            }

            using (GameHost host = Host.GetSuitableDesktopHost(gameName, hostOptions))
            {
                // Attempt to use the NVAPI Low Latency Provider. This should only succeed on systems with NVIDIA GPUs and the proper drivers installed.
                if (NVAPI.Available)
                    host.SetLowLatencyProvider(new NVAPIDirect3D11LowLatencyProvider());

                //host.AllowBenchmarkUnlimitedFrames = true;
                host.Run(new AXPlayerAppDesktopWindows()
                {
                    LaunchOptions = new AXPlayerLaunchOptions
                    {
                        StartVideoID = startVideoid,
                        ExitOnVideoFinished = exitOnVideoFinished,
                    }
                });
            }
        }
    }
}
