#!/usr/bin/env bash
set -euo pipefail

cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."
project=dotnet/Desktop2026/Desktop2026.csproj
publish_dir="${1:-artifacts/publish-win-x64}"
runtime_version=8.0.34

dotnet restore "$project" -r win-x64 -p:SelfContained=true "-p:RuntimeFrameworkVersion=$runtime_version"
dotnet build "$project" -c Release -r win-x64 --no-restore
dotnet publish "$project" -c Release -r win-x64 --self-contained true --no-restore \
  "-p:RuntimeFrameworkVersion=$runtime_version" --output "$publish_dir"
