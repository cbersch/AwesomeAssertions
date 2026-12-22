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

| Consumer target | Native AOT regression project | Current claim |
| --- | --- | --- |
| .NET 10 | Included; publish uses `IlcTreatWarningsAsErrors=true` | Focused paths covered by the AOT specs |
| .NET 11 | Included; publish uses `IlcTreatWarningsAsErrors=true` | Focused paths covered by the AOT specs |
| .NET 8 | Not included in this project's target frameworks | Not currently validated |

Structural equivalency and event assertions are outside the initial Native AOT scope. Trimmed JIT applications are also not covered by this validation.

## Analyzer warning boundaries

The current equivalency and event entry points do not carry `RequiresUnreferencedCode` or `RequiresDynamicCode` annotations, so consumers are not guaranteed a warning directly at those call sites. In a .NET 10 `PackageReference` consumer on `linux-x64` without explicit metadata roots, using structural equivalency or `Monitor` produced linker/AOT diagnostics including IL2060, IL2070, and IL3050. The native executable also failed at runtime: an equivalency assertion reported that no members were available for comparison, and event monitoring reported that the type exposed no events. These paths are unsupported; do not treat a publish without warnings-as-errors as evidence that they work.

The same packaged consumer published and ran its tested primitive, collection, failure, global equivalency configuration, and explicitly registered formatter paths on .NET 10 and .NET 11 with both `IlcTreatWarningsAsErrors=true` and `TreatWarningsAsErrors=true`. This is focused evidence for those paths on `linux-x64`, not a guarantee for other APIs or platforms.

A trim-only publish of the core assertion and explicit-formatter consumer emitted IL2026 and IL2070 diagnostics from reflection-based library code, although that particular executable ran. Trimmed JIT applications are not supported by this validation. Do not suppress these diagnostics as a substitute for establishing trim safety.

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
