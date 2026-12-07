#!/bin/sh

# Run this script to use a local copy of YoutubeExplode rather than fetching it from nuget.
# It expects the YoutubeExplode-AXPlayer directory to be at the same level as the AX-Player directory

APP_CSPROJ="AXPlayer.App/AXPlayer.App.csproj"
SLN="AXPlayer.sln"

dotnet remove $APP_CSPROJ reference ZeroMayo.YoutubeExplode
dotnet remove $APP_CSPROJ reference ZeroMayo.YoutubeExplode.Converter

dotnet sln $SLN add ../YoutubeExplode-AXPlayer/YoutubeExplode/YoutubeExplode.csproj \
    ../YoutubeExplode-AXPlayer/YoutubeExplode.Converter/YoutubeExplode.Converter.csproj

dotnet add $APP_CSPROJ reference ../YoutubeExplode-AXPlayer/YoutubeExplode/YoutubeExplode.csproj
dotnet add $APP_CSPROJ reference ../YoutubeExplode-AXPlayer/YoutubeExplode.Converter/YoutubeExplode.Converter.csproj