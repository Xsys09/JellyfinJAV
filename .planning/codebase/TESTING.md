---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
# Testing Patterns

**Analysis Date:** 2026-11-27

## Test Framework

**Runner:**
- NUnit `4.2.2` (`Directory.Packages.props`), executed through `NUnit3TestAdapter 4.6.0` and `Microsoft.NET.Test.Sdk 17.12.0`.
- Analyzer: `NUnit.Analyzers 4.4.0` (tests only).
- Project: `Tests/Tests.csproj` (`<IsTestProject>true</IsTestProject>`, `<TargetFramework>net10.0</TargetFramework>`).
- No `dotnet test` config file: no `*.runsettings`, no `global.json`, no `coverlet` package, no `NUnit.runsettings`.

**Assertion Library:**
- NUnit's built-in constraint model (`Assert.That(actual, Is.EqualTo(expected))`). No FluentAssertions, no Shouldly.

**Global usings:**
- `Tests/Tests.csproj` adds `<Using Include="NUnit.Framework" />`, so test files need not (and generally do not) import NUnit explicitly — `Tests/R18ClientTest.cs` imports it anyway for clarity.

**Run Commands:**
```bash
dotnet test                                            # all tests in the solution
dotnet test Tests/Tests.csproj                         # tests only
dotnet test Tests/Tests.csproj --filter FullyQualifiedName~R18ClientTest
dotnet test Tests/Tests.csproj --logger "console;verbosity=normal"
```
CI equivalent (`.github/workflows/dotnetcore.yml`) runs from the `Tests` directory:
```bash
dotnet restore
dotnet test --no-restore --verbosity normal
```

## Test File Organization

**Location:**
- Separate `Tests/` project at the repository root, referencing the plugin via `..\JellyfinJav\JellyfinJav.csproj`. Tests are not co-located with source.
- Flat directory: no subfolders, no fixtures directory, no helpers directory.

**Naming:**
- File: `<TypeUnderTest>Test.cs` — currently only `Tests/R18ClientTest.cs`.
- Class: `<TypeUnderTest>Test` (`public class R18ClientTest`), namespace `Tests`.
- No `[TestFixture]` attribute is used; NUnit discovers plain public classes with `[Test]` methods.
- Method: `Test<Operation><Condition>` — `TestSearchMany`, `TestSearchNone`, `TestSearchFirst`, `TestSearchFirstNone`, `TestLoadVideo`, `TestLoadVideoNoActress`, `TestLoadVideoInvalid`.

**Structure:**
```
Tests/
├── Tests.csproj
└── R18ClientTest.cs
```

## Test Structure

**Suite Organization:**
```csharp
#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class R18ClientTest
    {
        [Test]
        public async Task TestSearchNone()
        {
            var results = await R18Client.Search("MIMK-029").ConfigureAwait(false);

            Assert.That(0, Is.EqualTo(results.Count()));
        }
    }
}
```
Notes: `#pragma warning disable SA1600` at the top of the file suppresses "public member needs XML doc" for the whole test class. Follow this when adding test files, and keep `using` directives inside the namespace block.

**Patterns:**
- No `[SetUp]`, `[TearDown]`, `[OneTimeSetUp]`, or `[TestFixture]` anywhere.
- No constructor-based setup, no shared state, no base test class.
- Each test builds its expected value inline with named arguments to the `Video` constructor:
  ```csharp
  var expected = new Video(
      id: "mudr255",
      code: "MUDR-255",
      title: "...",
      actresses: new[] { "Waka Misono" },
      genres: new[] { "Big Tits", "..." },
      studio: "Muku",
      boxArt: "https://pics.dmm.co.jp/mono/movie/adult/mudr255/mudr255ps.jpg",
      cover: "https://pics.dmm.co.jp/mono/movie/adult/mudr255/mudr255pl.jpg",
      releaseDate: DateTime.Parse("2024-04-16"));
  ```
  (`Tests/R18ClientTest.cs`)
- Assertions compare whole value objects (`Assert.That(expected, Is.EqualTo(result))`) relying on `Video`'s custom `==` / `Equals` (`JellyfinJav/Api/Video.cs`).
- `Assert.Multiple` is used to group related assertions in one test:
  ```csharp
  Assert.Multiple(() =>
  {
      Assert.That(results1.First().Id, Is.EqualTo("null"));
      Assert.That(results2.First().Id, Is.EqualTo("null"));
      Assert.That(results3.First().Id, Is.EqualTo("null"));
  });
  ```

## Mocking

**Framework:** None. No Moq, NSubstitute, FakeItEasy, or `HttpMessageHandler` fakes are referenced.

**Patterns:**
- Tests call the real `R18Client` static methods (`R18Client.Search`, `R18Client.SearchFirst`, `R18Client.LoadVideo`), which perform live HTTP requests to `https://r18.dev`.
- `R18Client` is `public static` with a static `HttpClient` and no seam for injecting a transport, so it cannot be mocked without refactoring.

**What to Mock (guidance for new tests):**
- If you add unit tests for parsing helpers, extract the HTTP call behind a `Func<string, Task<string>>` or an `HttpMessageHandler` constructor parameter rather than adding a mocking library to a static class.
- Mock nothing in the existing `R18ClientTest.cs` — it is intentionally an integration suite.

**What NOT to Mock:**
- Jellyfin model types (`Movie`, `Person`, `MetadataResult<T>`, `RemoteSearchResult`) — construct them directly.
- `Video` / `Actress` value objects — construct with named arguments and compare with `Is.EqualTo`.

## Fixtures and Factories

**Test Data:**
- No shared fixtures or factory helpers. Expected values are literals declared inside each test method.
- Test inputs are real JAV codes embedded as strings: `"HAWA-350"`, `"FPRE-094"`, `"MIMK-029"`, `"START-357"`, `"ssni00643"`, `"njvr00023"`, `"invalid"`.
- Expected dates use mixed formats (`DateTime.Parse("2024-04-16")`, `DateTime.Parse("7/12/2019")`), which makes results culture-dependent.

**Location:**
- None. If fixtures are added, create `Tests/Fixtures/` and load JSON/HTML samples as `EmbeddedResource` or files copied to output — do not add more inline literals to `R18ClientTest.cs`.

## Coverage

**Requirements:** None enforced. No coverage threshold, no coverlet/MSBuild coverage integration, no `--collect` step in CI.

**View Coverage:**
```bash
# Requires adding coverlet.collector to Tests/Tests.csproj first
dotnet test Tests/Tests.csproj --collect:"XPlat Code Coverage"
```
Do not claim coverage numbers from `dotnet test` alone — nothing is collected today.

## Test Types

**Unit Tests:**
- Effectively none. No test exercises pure functions such as `Utility.ExtractCodeFromFilename`, `Utility.CreateVideoDisplayName`, `Extensions.Trim/TrimStart/TrimEnd`, `Video`/`Actress` equality, or `R18Client`'s private `NormalizeTitle`/`NormalizeActress`.

**Integration Tests:**
- All 7 tests in `Tests/R18ClientTest.cs` are live-network integration tests against `r18.dev`. They fail or pass based on remote site content and connectivity, not on local code changes.
- They are not marked `[Category("Integration")]` or `[Explicit]`, so `dotnet test` always hits the network.

**E2E Tests:**
- Not used. No Playwright/Selenium, no Jellyfin host harness. Manual verification is done through Docker (`docker-compose.yml` mounts the built DLL into a local Jellyfin at `localhost:8896`, per `build.sh` and `README.md`).

## Common Patterns

**Async Testing:**
```csharp
[Test]
public async Task TestLoadVideoInvalid()
{
    var result = await R18Client.LoadVideo("invalid").ConfigureAwait(false);

#pragma warning disable NUnit2021 // Incompatible types for EqualTo constraint
    Assert.That(null, Is.EqualTo(result));
#pragma warning restore NUnit2021 // Incompatible types for EqualTo constraint
}
```
- Test methods are `public async Task`, never `async void`.
- `ConfigureAwait` is inconsistent (`true` in `TestSearchMany`, `false` elsewhere, omitted in `TestSearchFirst`). Use `.ConfigureAwait(false)` in new tests.

**Error Testing:**
- Invalid input is tested by passing a non-existent code/id (`"invalid"`) and asserting `null`.
- NUnit analyzer warnings caused by comparing `null`/`string` to `Video?` are suppressed inline with `#pragma warning disable NUnit2021` and restored immediately after the assertion. Preserve that scoped pattern; do not disable the analyzer globally.

**Comparison Testing:**
- `TestSearchFirst` compares `result.ToString()` to a `Video` instance (`Assert.That(result.ToString(), Is.EqualTo(expected))`) — a type mismatch masked by the pragma. New tests should compare `result` to `expected` directly, or compare field-by-field with `Assert.Multiple`.

## Known Gaps and Risks in the Current Suite

- `TestSearchFirstNone` is a tautology: `Assert.That(result, Is.EqualTo(result))` always passes (`Tests/R18ClientTest.cs:56`). It provides no signal.
- `TestSearchFirst` searches `"START-357"` but expects `MUDR-255` data, so it cannot pass unless the remote search is wrong; treat it as unreliable.
- Tests depend on live HTML/JSON from `r18.dev`, including specific titles, actresses, and genre lists — any upstream change breaks them.
- `Tests/Tests.csproj` builds the whole plugin project, and `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs` + `AsianscreensPersonImageProvider.cs` reference `Api.AsianscreensClient`, while `JellyfinJav/Api/AsianscreensClient.cs` is a 0-byte file. Expect the test project to fail to compile until that class exists; verify with `dotnet build Tests/Tests.csproj` before blaming a test.
- CI (`.github/workflows/dotnetcore.yml`) installs `dotnet-version: 5.0.x` while both projects target `net10.0`, and it does not build the plugin explicitly. The workflow is stale relative to the project files.
- Untested surface with real logic worth unit tests (highest value first):
  - `JellyfinJav/Providers/Utility.cs` — `ExtractCodeFromFilename` (regex `([A-Za-z]+)-(\d+)`, uppercasing, hyphen normalization), `CreateVideoDisplayName` (switch on config), `GetVideoOriginalTitle`.
  - `JellyfinJav/Extensions.cs` — `Trim`, `TrimStart`, `TrimEnd` (including null/empty and non-matching inputs).
  - `JellyfinJav/Api/Video.cs` and `JellyfinJav/Api/Actress.cs` — `==`, `!=`, `Equals`, `GetHashCode` symmetry.
  - `JellyfinJav/Api/WarashiClient.cs` — `ExtractId`, `NormalizeName`, `ExtractBirthdate` via saved HTML fixtures.
  - `JellyfinJav/Providers/R18/R18ImageProvider.cs` — `GetValidImageUrl` fallback ordering.
- No tests exist for `WarashiClient`, `WarashiPersonProvider`, `WarashiPersonImageProvider`, `R18Provider`, `R18ImageProvider`, `R18ExternalId`, `PluginConfiguration` defaults, or `Plugin.GetPages()`.

## Guidance for New Tests

1. Create `Tests/<TypeUnderTest>Test.cs` with namespace `Tests`, `#pragma warning disable SA1600` at the top, usings inside the namespace, and `public class <TypeUnderTest>Test`.
2. Name methods `Test<Operation><Condition>` to match `Tests/R18ClientTest.cs`.
3. Use `Assert.That(actual, Is.EqualTo(expected))`; group related checks with `Assert.Multiple`.
4. Prefer pure unit tests with literal fixtures over live HTTP. If a test needs the network, mark it `[Category("Integration")]` and document the dependency in a comment.
5. Avoid new analyzer suppressions. If one is unavoidable, scope it with `#pragma warning disable <ID>` / `#pragma warning restore <ID>` around the single line, as the existing file does.
6. Do not add a mocking library without first introducing a seam (inject `HttpMessageHandler` or a `Func<string, Task<string>>` into the client). Static classes with static `HttpClient` are not mockable as-is.

---

*Testing analysis: 2026-11-27*
