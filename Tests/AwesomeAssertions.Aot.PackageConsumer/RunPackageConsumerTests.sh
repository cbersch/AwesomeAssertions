#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
project_root="$repo_root/Tests/AwesomeAssertions.Aot.PackageConsumer"
temporary_root="$(mktemp -d)"
feed="$temporary_root/feed"
artifacts_dir="${AOT_PROBE_ARTIFACTS_DIR:-$temporary_root}"
mkdir -p "$feed"
mkdir -p "$artifacts_dir"
trap 'rm -rf "$temporary_root"' EXIT

dotnet pack "$repo_root/Src/AwesomeAssertions/AwesomeAssertions.csproj" \
  -c Release -o "$feed" -p:PackageVersion=4.2.0-aotprobe -v minimal

dotnet restore "$project_root/SupportedConsumer.csproj" \
  --source "$feed" --source https://api.nuget.org/v3/index.json -v minimal
dotnet restore "$project_root/ExcludedConsumer.csproj" \
  --source "$feed" --source https://api.nuget.org/v3/index.json -v minimal
dotnet restore "$project_root/Trimmed/TrimmedConsumer.csproj" \
  --source "$feed" --source https://api.nuget.org/v3/index.json -v minimal

if [[ -n "${AOT_PROBE_ARTIFACTS_DIR:-}" ]]; then
  echo "Diagnostic logs will be retained in: $artifacts_dir"
fi

for framework in net10.0 net11.0; do
  supported_publish="$temporary_root/supported-$framework"
  dotnet publish "$project_root/SupportedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release \
    -p:IlcTreatWarningsAsErrors=true -p:TreatWarningsAsErrors=true \
    -o "$supported_publish" -v minimal
  "$supported_publish/SupportedConsumer"

  strict_log="$artifacts_dir/excluded-strict-$framework.log"
  if dotnet publish "$project_root/ExcludedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release \
    -p:IlcTreatWarningsAsErrors=true \
    -o "$temporary_root/excluded-strict-$framework" -v minimal >"$strict_log" 2>&1; then
    echo "Excluded APIs unexpectedly passed a strict AOT publish for $framework." >&2
    exit 1
  fi
  for diagnostic in IL2026 IL3050 IL2104; do
    if ! grep -q "$diagnostic" "$strict_log"; then
      cat "$strict_log" >&2
      echo "Expected the excluded-path strict publish to report $diagnostic for $framework." >&2
      exit 1
    fi
  done
  for diagnostic in IL2026 IL3050; do
    callsite_warnings=$(grep -E -c "ExcludedConsumer\\.cs.*$diagnostic|$diagnostic.*ExcludedConsumer\\.cs" "$strict_log" || true)
    if [[ "$callsite_warnings" -lt 20 ]]; then
      cat "$strict_log" >&2
      echo "Expected call-site $diagnostic diagnostics for all excluded APIs on $framework; found $callsite_warnings." >&2
      exit 1
    fi
  done
  cat "$strict_log"

  excluded_publish="$temporary_root/excluded-$framework"
  dotnet publish "$project_root/ExcludedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release \
    -o "$excluded_publish" -v minimal
  "$excluded_publish/ExcludedConsumer"

  trim_log="$artifacts_dir/trimmed-$framework.log"
  trim_publish="$temporary_root/trimmed-$framework"
  if ! dotnet publish "$project_root/Trimmed/TrimmedConsumer.csproj" \
    -f "$framework" -r linux-x64 -c Release --self-contained true \
    -p:TrimMode=link -p:TrimmerSingleWarn=false \
    -o "$trim_publish" -v minimal >"$trim_log" 2>&1; then
    cat "$trim_log" >&2
    exit 1
  fi
  cat "$trim_log"
  for diagnostic in IL2026 IL2070; do
    if ! grep -q "$diagnostic" "$trim_log"; then
      echo "Expected trimmed publish to report $diagnostic for $framework." >&2
      exit 1
    fi
  done
  "$trim_publish/TrimmedConsumer"
done
