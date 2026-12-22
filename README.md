**English** | [한국어](README_ko.md)

<h1 align="center">Prism Player</h1>
<p align="center"><img width="250" alt="Prism Player Logo" src="assets/PrismPlayer-Icon.png"></p>
<p align="center">A new era of YouTube Video Player with a focus on design and creativity.</p>
<p align="center">Some resources(samples) in this app are using <a href="https://github.com/ppy/osu-resources">ppy/osu-resources</a>.</p>

<p align="center">
<a href="https://github.com/ZeroMayo/ZeroMayo/blob/main/docs/project-status.md"><img src="https://img.shields.io/badge/status-active-47c219.svg" alt="Status"></a>
<a href="https://github.com/ZeroMayo/Prism-Player/actions/workflows/ci.yml"><img src="https://github.com/ZeroMayo/Prism-Player/actions/workflows/ci.yml/badge.svg?branch=master&event=push" alt="Build status"></a>
<a href="https://github.com/ZeroMayo/Prism-Player/releases/latest"><img src="https://img.shields.io/github/release/ZeroMayo/Prism-Player.svg" alt="GitHub release"></a>
<a href="https://github.com/ZeroMayo/Prism-Player/blob/master/LICENSE.md"><img src="https://img.shields.io/github/license/ZeroMayo/Prism-Player.svg" alt="Licence"></a>
<a href="https://discord.gg/UZWDqQ29ch"><img src="https://discordapp.com/api/guilds/1474931183854026812/widget.png?style=shield" alt="dev chat"></a>
<a href="https://www.codefactor.io/repository/github/ZeroMayo/Prism-Player"><img src="https://www.codefactor.io/repository/github/ZeroMayo/Prism-Player/badge" alt="CodeFactor"></a>
</p>

## Downloading and installing the app

### Latest release:

| [Windows 11+ (x64)](https://github.com/ZeroMayo/Prism-Player/releases/latest/download/PrismPlayer-win-Setup.exe) | [Android 10+ (Experimental)](https://github.com/ZeroMayo/Prism-Player/releases/latest/download/io.zeromayo.axplayer.apk) | [Linux (x64)](https://github.com/ZeroMayo/Prism-Player/releases/latest/download/PrismPlayer-linux-x64.AppImage) |
|--------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------|

If your platform is unsupported or not listed above, there is still a chance you can run the release or manually build it by following the instructions below.

## Developing Prism Player

### Prerequisites

Please make sure you have the following prerequisites:

- A desktop platform with the [.NET 10.0 SDK](https://dotnet.microsoft.com/download) installed.
- When targeting Android, the `android` .NET workload and an Android SDK.
- When running on linux, please have a system-wide ffmpeg installation available to support video decoding.

When working with the codebase, we recommend using an IDE with intelligent code completion and syntax highlighting, such as the latest version of [Visual Studio](https://visualstudio.microsoft.com/vs/), [Visual Studio Code](https://code.visualstudio.com/) with the [EditorConfig](https://marketplace.visualstudio.com/items?itemName=EditorConfig.EditorConfig) and [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) plugin installed.

### Downloading the source code

Clone the repository including submodules:

```shell
git clone https://github.com/ZeroMayo/Prism-Player
cd Prism-Player
```

To update the source code to the latest commit, run the following command inside the `Prism-Player` directory:

```shell
git pull
```

### Building

#### From an IDE

You should load the solution via one of the platform-specific `.slnf` files, rather than the main `.sln`. This will reduce dependencies and hide platforms that you don't care about. Valid `.slnf` files are:

- `PrismPlayer.Desktop.Windows.slnf` (Windows platform with WinRT extensions, most common)
- `PrismPlayer.Desktop.slnf` (Linux and other platform)
- `PrismPlayer.Android.slnf` (Android)

Run configurations for the recommended IDEs (listed above) are included. You should use the provided Build/Run functionality of your IDE to get things going. When testing or building new components, it's highly encouraged you use the `AX Player (Tests)` project/configuration. More information on this is provided [below](#contributing).

#### From CLI

You can also build and run *Prism Player* from the command-line with a single command:

```shell
dotnet run --project PrismPlayer.Desktop.Windows (for Windows)
dotnet run --project PrismPlayer.Desktop (for Linux and other platform)
dotnet build PrismPlayer.Android (for Android)
```

On Android the app downloads the original MP4/AAC streams and plays them with the framework's built-in decoders, so no external `ffmpeg` or `yt-dlp` installation is required. Debug APKs are written to `PrismPlayer.Android/bin/Debug/net10.0-android/`.

When running locally to do any kind of performance testing, make sure to add `-c Release` to the build command, as the overhead of running with the default `Debug` configuration can be large (especially when testing with local framework modifications as below).

If the build fails, try to restore NuGet packages with `dotnet restore`.

### Testing with framework modifications

Sometimes it may be necessary to cross-test changes in [osu-framework](https://github.com/ZeroMayo/osu-framework). This can be quickly achieved using included commands:

Windows:

```ps
UseLocalFramework.ps1
```

macOS / Linux:

```ps
UseLocalFramework.sh
```

Note that these commands assume you have the relevant project(s) checked out in adjacent directories:

```
|- Prism-Player            // this repository
|- osu-framework
```

## Translation

To help translate *Prism Player*, we no longer accept translation contributions via Crowdin. All translations are now handled using LLMs.

If you would like to add support for a new language, feel free to open a PR. Please note that modifications to existing English and Korean translations are not accepted.

## Contributing

When it comes to contributing to the project, the two main things you can do to help out are reporting issues and submitting pull requests. Please refer to the [contributing guidelines](CONTRIBUTING.md) to understand how to help in the most effective way possible.

## Licence

*Prism Player*'s codes are licensed under the [MIT licence](https://opensource.org/licenses/MIT). Please see [the licence file](LICENCE) for more information. [tl;dr](https://tldrlegal.com/license/mit-license) you can do whatever you want as long as you include the original copyright and license notice in any copy of the software/source.

**Note:** FFmpeg binaries are distributed under their original licenses (GPL/LGPL) from the source.
Please refer to [FFmpeg License](https://www.ffmpeg.org/legal.html) for details.

Please also note that app resources are covered by a separate licence. Please see [the licence file](https://github.com/ZeroMayo/Prism-Player/blob/master/Prism-Player.App.Resources/LICENSE.md) for more information.

## Star History

<a href="https://www.star-history.com/?repos=ZeroMayo%2FPrism-Player&type=date&legend=top-left">
 <picture>
   <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/image?repos=ZeroMayo/Prism-Player&type=date&theme=dark&legend=top-left" />
   <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/image?repos=ZeroMayo/Prism-Player&type=date&legend=top-left" />
   <img alt="Star History Chart" src="https://api.star-history.com/image?repos=ZeroMayo/Prism-Player&type=date&legend=top-left" />
 </picture>
</a>