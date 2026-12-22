---
title: Native AOT
permalink: /nativeaot/
toc: true
layout: single
sidebar:
  nav: "sidebar"
---

## Current validation boundary

The repository includes a strict Native AOT regression project for .NET 10 and .NET 11. It validates a focused set of primitive and collection assertions, assertion scopes, assertion failures, exception assertions, and explicitly registered formatters. These tests are evidence for those paths, not a guarantee that every Awesome Assertions API or overload is Native AOT compatible.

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

At PR head `9cd84454`, the strict native runner passed 24/24 on both .NET 10 and .NET 11 on Linux `linux-x64` and Windows `win-x64`. The packaged-consumer probes also passed on Linux for both frameworks: supported paths published and ran with warnings as errors, excluded paths produced IL2104 and failed fast, and trimmed-JIT consumers ran while reporting trim warnings. This targeted path is for iteration only and does not replace the full managed/native framework and platform matrix required for release.

## Feature and platform evidence

| Area | Evidence | Boundary |
| --- | --- | --- |
| Primitive, string, numeric, nullable-boolean, and dictionary assertions | Primitive pass/failure paths; passing string, numeric, nullable-boolean, and dictionary paths | Representative cases only; not every assertion or overload |
| Collections and assertion scopes | Basic collection/dictionary assertions, scope aggregation, nested formatter inheritance and isolation | Representative cases only |
| Exceptions | Synchronous and asynchronous expected/missing-exception paths | Other exception APIs are not implied |
| Formatting | Explicit scope/global formatters and a `ToString()` fallback | Automatic `[ValueFormatter]` discovery and predicate formatting are not included |
| Test framework | Explicit `ITestFramework` registration, reset, and re-registration; the AOT test runner uses xUnit v3 | Does not validate automatic discovery or each test-framework adapter |
| Global configuration | Unused global equivalency configuration does not disrupt tested core assertions | Does not validate equivalency assertions |
| Structural equivalency and event monitoring | Package consumer confirms both fail fast when dynamic code is unavailable | Excluded from Native AOT support |

| Consumer target | Strict AOT regression specs | Packaged consumer probe |
| --- | --- | --- |
| .NET 10 `linux-x64` | Strict suite passed 24/24 locally at PR head `9cd84454` | Packaged supported, excluded, and trimmed consumer probes passed at PR head `9cd84454` |
| .NET 11 `linux-x64` | Strict suite passed 24/24 locally at PR head `9cd84454` | Packaged supported, excluded, and trimmed consumer probes passed at PR head `9cd84454` |
| .NET 10/11 `win-x64` | CI passed both strict suites 24/24 at PR head `9cd84454` | Not run |
| .NET 10/11 macOS | Native AOT not run; managed unit tests passed at `dc2d6407`; latest jobs were cancelled | Not run |
| .NET 8 | Not included in the regression project's target frameworks | Not run |

The regression project is run on Windows `win-x64` in CI and has been run locally on Linux `linux-x64`. The package-consumer probe is Linux-only. Managed tests on other operating systems and other assertion families do not establish Native AOT compatibility for those combinations. The evidence above is a focused matrix, not a guarantee for all APIs, frameworks, operating systems, or runtime identifiers.

Structural equivalency and event assertions are outside the initial Native AOT scope. Trimmed JIT applications are also not covered by this validation.

## Analyzer warning boundaries

The current equivalency and event entry points do not carry `RequiresUnreferencedCode` or `RequiresDynamicCode` annotations, so consumers are not guaranteed a warning directly at those call sites. In a .NET 10 `PackageReference` consumer on `linux-x64` without explicit metadata roots, including structural equivalency or `Monitor` produced IL2070 diagnostics in reflection-based library code; a strict publish failed with IL2104. If warnings are allowed, these excluded paths fail fast at runtime with `PlatformNotSupportedException` because dynamic code is unavailable. Do not treat a publish without warnings-as-errors as evidence that they work.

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
