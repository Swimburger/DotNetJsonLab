#!/bin/sh
set -eu
dotnet publish DotNetJsonLab.csproj --configuration Release --output dist --disable-build-servers -p:UseSharedCompilation=false
