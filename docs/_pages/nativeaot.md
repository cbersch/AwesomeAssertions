---
title: Native AOT
permalink: /nativeaot/
toc: true
layout: single
sidebar:
  nav: "sidebar"
---

## Current validation boundary

The repository includes a strict Native AOT regression project targeting .NET 10 and .NET 11. Its tests validate a focused set of primitive and collection assertions, assertion scopes and failures, exception assertions, explicit test-framework registration, and explicitly registered formatters. These tests are evidence for those paths only, not a guarantee that every Awesome Assertions API or overload is Native AOT compatible.

## Fast inner loop

For a focused managed regression check on .NET 11, restore once, then run the relevant xUnit classes. For caller-identification, scopes, exception failures, and formatter-cycle changes:

```sh
dotnet restore Tests/AwesomeAssertions.Specs/AwesomeAssertions.Specs.csproj -p:TargetFramework=net11.0
dotnet run --project Tests/AwesomeAssertions.Specs/AwesomeAssertions.Specs.csproj --framework net11.0 --no-build -- \
  -noLogo \
  -class AwesomeAssertions.Specs.Execution.CallerIdentificationSpecs \
  -class AwesomeAssertions.Specs.Execution.AssertionScopeSpecs \
  -class AwesomeAssertions.Specs.Exceptions.FunctionExceptionAssertionSpecs \
  -class AwesomeAssertions.Specs.Exceptions.AsyncFunctionExceptionAssertionSpecs \
  -class AwesomeAssertions.Specs.Formatting.FormatterCycleSpecs
```

Pair the managed check with a strict Native AOT publish and execution on Linux:

```sh
dotnet publish Tests/AwesomeAssertions.Aot.Specs/AwesomeAssertions.Aot.Specs.csproj \
  -f net11.0 -r linux-x64 -c Release \
  -p:IlcTreatWarningsAsErrors=true
Tests/AwesomeAssertions.Aot.Specs/bin/Release/net11.0/linux-x64/publish/AwesomeAssertions.Aot.Specs \
  --no-ansi --progress off
```

At source commit `763c3227`, the strict native runner passed 24/24 on .NET 10 and .NET 11 on Linux `linux-x64`. The package-consumer probe passed on Linux for both frameworks: supported paths published and ran with warnings as errors; excluded paths produced call-site IL2026/IL3050 plus IL2104 and failed fast; trimmed-JIT consumers ran while reporting trim warnings. The current-head Windows strict runs are tracked separately in the matrix below. This targeted path is for iteration only and does not replace the full managed/native framework and platform matrix required for release.

## Feature and platform evidence

| Feature family | Tested behavior | Native AOT status and boundary |
| --- | --- | --- |
| Primitive, string, numeric, nullable-boolean, and dictionary assertions | Representative pass and failure cases; dictionary key/value lookup | Tested examples only; all other methods and overloads are unverified |
| Collections and assertion scopes | `Contain`, `HaveCount`, scope aggregation, nested formatter inheritance and isolation | Tested examples only; all other methods and overloads are unverified |
| Exceptions | Synchronous and asynchronous expected/missing-exception paths | Tested examples only; other exception APIs are unverified |
| Formatting | Explicit scope/global formatters and a `ToString()` fallback | Automatic `[ValueFormatter]` discovery and predicate formatting are unverified and outside the validated slice |
| Test-framework integration | Explicit `ITestFramework` registration, reset, and re-registration | Tested in the xUnit v3 AOT runner; automatic framework discovery and other adapters are unverified |
| Global configuration | Unused global equivalency configuration does not disrupt core assertions | Does not validate equivalency assertions; equivalency behavior is excluded below |
| Structural equivalency | Package consumer calls all 18 public overloads across object, collection, dictionary, and comparable assertion families | Excluded; emits IL2026 and IL3050 at consumer call sites and fails fast when dynamic code is unavailable |
| Event monitoring | Package consumer calls both `Monitor` overloads | Excluded; emits IL2026 and IL3050 at consumer call sites and fails fast when dynamic code is unavailable |
| Caller identification | Not covered by the strict AOT regression suite | AOT caller names may be generic or reduced; unverified |
| Every other unlisted API, overload, formatter, or option | No exhaustive API-wide test exists | Unverified |

| Target framework | Runtime identifier | Strict AOT regression suite | Package consumer |
| --- | --- | --- | --- |
| .NET 10 | `linux-x64` | Passed 24/24 at source commit `763c3227` | Supported, excluded, and trimmed probes passed at source commit `763c3227` |
| .NET 11 | `linux-x64` | Passed 24/24 at source commit `763c3227` | Supported, excluded, and trimmed probes passed at source commit `763c3227` |
| .NET 10 | `win-x64` | Current-head CI result pending; earlier source commit `9cd84454` passed 24/24 | Unverified |
| .NET 11 | `win-x64` | Current-head CI result pending; earlier source commit `9cd84454` passed 24/24 | Unverified |
| .NET 10/11 | macOS runtime identifiers | Unverified | Unverified |
| .NET 8 | Any runtime identifier | Unverified; not a target of the AOT regression project | Unverified |
| Other .NET versions or runtime identifiers | Any | Unverified | Unverified |

The package-consumer probe runs only on Linux. Strict Native AOT runs on operating systems other than the listed Linux and Windows targets, all macOS targets, and every other runtime identifier are unverified. Managed tests on another operating system or target framework are not evidence of Native AOT compatibility.

| Test framework or adapter project | AOT evidence |
| --- | --- |
| xUnit v3 AOT MTP v2 runner (`AwesomeAssertions.Aot.Specs`) | Used by the strict regression project on .NET 10/11; current-head Linux tests passed. Windows current-head CI is pending. This validates the listed regression tests, not all framework integration behavior. |
| xUnit v3 MTP (`XUnit3.Specs`) and xUnit v3 core (`XUnit3Core.Specs`) | Native AOT unverified |
| xUnit v2 VSTest (`XUnit2.Specs`) | Native AOT unverified |
| NUnit 3 VSTest (`NUnit3.Specs`), NUnit 5 VSTest (`NUnit4.Specs`), and NUnit 5 MTP (`NUnit4.Mtp.Specs`) | Native AOT unverified |
| MSTest v2 VSTest (`MSTestV2.Specs`), MSTest v4 VSTest (`MSTestV4.Specs`), and MSTest v4 MTP (`MSTestV4.Mtp.Specs`) | Native AOT unverified |
| Machine.Specifications VSTest (`MSpec.Specs`) | Native AOT unverified |
| TUnit (`TUnit.Specs`) | Native AOT unverified |

The framework projects above target managed test frameworks; their managed test coverage does not imply AOT support. Only the xUnit v3 AOT MTP v2 runner is used by the AOT regression project.

## Analyzer warning boundaries

All public structural-equivalency entry points and both event-monitoring `Monitor` overloads carry `RequiresUnreferencedCode` and `RequiresDynamicCode`. A strict .NET 10 and .NET 11 `PackageReference` consumer reports IL2026 and IL3050 at all 20 consumer call sites, plus aggregate IL2104/IL3053 diagnostics. The probe checks for at least 20 call-site diagnostics of each code per target framework. If warnings are allowed, these excluded paths fail fast at runtime with `PlatformNotSupportedException` because dynamic code is unavailable. Do not treat a publish without warnings-as-errors as evidence that they work.

The same packaged consumer published and ran its tested primitive, collection, failure, global equivalency configuration, and explicitly registered formatter paths on .NET 10 and .NET 11 with both `IlcTreatWarningsAsErrors=true` and `TreatWarningsAsErrors=true`. This is focused evidence for those paths on `linux-x64`, not a guarantee for other APIs or platforms.

The package-consumer probe is reproducible from the repository root with `bash Tests/AwesomeAssertions.Aot.PackageConsumer/RunPackageConsumerTests.sh`. Its supported consumer passed strict publish/run on .NET 10 and .NET 11; its excluded consumer reported IL2104, failed the strict publish as expected, and then confirmed both equivalency and event calls fail fast in a non-strict native run. The fixture uses the locally packed NuGet package rather than a project reference.

The same script also publishes and runs a trimmed-JIT `PackageReference` consumer on .NET 10 and .NET 11 with `TrimMode=link`. Both publishes report IL2026 and IL2070 from reflection-based Awesome Assertions and dependency code; IL2072 and IL2075 were also observed. The script checks that IL2026 and IL2070 remain visible and can retain the excluded strict-AOT and trimmed-JIT publish logs when `AOT_PROBE_ARTIFACTS_DIR` is set. The fact that this focused executable runs does not establish trimmed-JIT support. Do not suppress these diagnostics as a substitute for establishing trim safety.

At PR head `9cd84454`, the hosted Windows build and CodeQL checks passed, and the Ubuntu unit-test job passed. The macOS unit-test job was cancelled. Coveralls uploaded successfully but its status reported 97.781% coverage, down 0.1%, so the repository status remains failing pending investigation; this is not evidence that the AOT tests failed.

## Publishing an application

Enable Native AOT in the consuming executable and publish for a supported runtime identifier:

```xml
<PropertyGroup>
  <PublishAot>true</PublishAot>
</PropertyGroup>
```

```sh
dotnet publish -c Release -r linux-x64
```

Use the Native AOT compiler output as the compatibility check for your application's exact assertion paths. Do not ignore or suppress IL warnings as a substitute for validating those paths.

## Test framework initialization

Native AOT cannot rely on Awesome Assertions discovering the test framework by scanning loaded assemblies. Register a compatible `ITestFramework` implementation before the first assertion that can fail:

```csharp
AssertionEngine.TestFramework = new MyAotCompatibleTestFramework();
```

`ResetToDefaults()` clears this registration. Register the framework again after calling it if subsequent assertion failures should use the framework-specific exception. Without an explicit registration, failures use `AssertionFailedException`.

## Formatting and caller names

Explicitly registered `IValueFormatter` implementations remain available, including formatters added to an `AssertionScope`. Automatic discovery of `[ValueFormatter]` methods is not part of the current Native AOT validation. Otherwise-unhandled objects use a simple `ToString()` fallback, which may omit member values. Caller names can be generic or reduced under Native AOT.

These are Native AOT limitations; managed-runtime formatting and caller identification are intended to retain their existing behavior.
