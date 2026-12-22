#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
project_root="$repo_root/Tests/AwesomeAssertions.Aot.PackageConsumer"
temporary_root="$(mktemp -d)"
feed="$temporary_root/feed"
mkdir -p "$feed"
trap 'rm -rf "$temporary_root"' EXIT

dotnet pack "$repo_root/Src/AwesomeAssertions/AwesomeAssertions.csproj" \
  -c Release -o "$feed" -p:PackageVersion=4.2.0-aotprobe -v minimal

dotnet restore "$project_root/SupportedConsumer.csproj" \
  --source "$feed" --source https://api.nuget.org/v3/index.json -v minimal
dotnet restore "$project_root/ExcludedConsumer.csproj" \
  --source "$feed" --source https://api.nuget.org/v3/index.json -v minimal

for framework in net10.0 net11.0; do
  supported_publish="$temporary_root/supported-$framework"
  dotnet publish "$project_root/SupportedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release \
    -p:IlcTreatWarningsAsErrors=true -p:TreatWarningsAsErrors=true \
    -o "$supported_publish" -v minimal
  "$supported_publish/SupportedConsumer"

  strict_log="$temporary_root/excluded-strict-$framework.log"
  if dotnet publish "$project_root/ExcludedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release \
    -p:IlcTreatWarningsAsErrors=true \
    -o "$temporary_root/excluded-strict-$framework" -v minimal >"$strict_log" 2>&1; then
    echo "Excluded APIs unexpectedly passed a strict AOT publish for $framework." >&2
    exit 1
  fi
  if ! grep -q 'IL2104' "$strict_log"; then
    cat "$strict_log" >&2
    echo "Expected the excluded-path strict publish to report IL2104 for $framework." >&2
    exit 1
  fi
  cat "$strict_log"

  excluded_publish="$temporary_root/excluded-$framework"
  dotnet publish "$project_root/ExcludedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release \
    -o "$excluded_publish" -v minimal
  "$excluded_publish/ExcludedConsumer"
done
