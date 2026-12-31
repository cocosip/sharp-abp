# Repository Guidelines

## Project Structure & Module Organization

SharpAbp is a .NET/ABP package collection. Infrastructure packages and tests live in `framework/src` and `framework/test`; the solution is `framework/SharpAbp.slnx`. Business modules use `modules/<name>/src`, `test`, and individual `.slnx` solutions. Documentation belongs in `docs` or module READMEs.

Shared settings live in `Directory.Build.props`, `Directory.Packages.props`, `common.props`, and `common.test.props`. The current checkout uses .NET 10 and ABP 10.x; some infrastructure packages also target .NET Standard. Check each project's targets before using framework-specific APIs.

## Build, Test, and Development Commands

Run from the repository root with the .NET 10 SDK:

- `dotnet restore framework/SharpAbp.slnx` — restore framework dependencies.
- `dotnet build framework/SharpAbp.slnx -c Release` — build infrastructure packages.
- `dotnet build modules/account/SharpAbp.Abp.Account.slnx -c Release` — build one module.
- `dotnet test modules/account/test/SharpAbp.Abp.Account.Application.Tests/SharpAbp.Abp.Account.Application.Tests.csproj -c Release` — run focused tests.
- `powershell -ExecutionPolicy Bypass -File scripts/windows-ci/Build-All.ps1` — build the framework and module CI list.
- `git diff --check` — check whitespace errors.

Keep `Build-All.ps1` aligned with `.github/workflows/ci-cd.yml`.

ConfigureAwait weaving is configured centrally in `configureawait.props` through the shared Fody
`WeaverConfiguration` property and only runs in `Release` builds; `FodyGenerateXsd` is set to `false`.
Do not add per-project `FodyWeavers.xml` or `FodyWeavers.xsd` files unless a component assembly
(`Blazor` or `AspNetCore.Components`) needs its own synchronization-context settings.

## Coding Style & Naming Conventions

Follow nearby formatting: C# typically uses four spaces. Use PascalCase for public members, camelCase for locals, `Async` suffixes, and `SharpAbp.*` namespaces. Respect shared `LangVersion` settings. Centralize NuGet versions in `Directory.Packages.props`; omit inline package versions.

Use Mapperly, never AutoMapper. Follow existing `[Mapper]`, `MapperBase`, and `AddMapperlyObjectMapper<TModule>()` patterns. Use `[MapExtraProperties]` for extensible pairs and preserve ABP definition checks for nested mappings. Preserve DTO contracts and protected extension points.

## Testing Guidelines

Tests use xUnit and existing ABP test bases; follow names such as `SomeServiceTest` or `SomeModule_Tests`. Add focused regression coverage beside the affected module. Mapping tests should cover both overloads, nested fields, and extension properties. Run focused tests before broader builds; report warnings and validation limits.


## Agent Execution & Security

In Codex, run `dotnet build` and `dotnet test` outside the sandbox with `sandbox_permissions: "require_escalated"` and `prefix_rule: ["dotnet"]`. Reuse approved permissions; do not repeatedly retry sandbox hangs. Build scripts need equivalent execution access.

Never commit credentials or machine-specific endpoints; keep example configuration generic.

## Branch, Version & Release Policy

Three long-lived branches, each pinned to one dependency baseline:

| Branch | Baseline | Role | Package upgrades |
| --- | --- | --- | --- |
| `master` | .NET 10 / ABP 10.x | Main line; receives merges from `dev`; releases are tagged here | through `dev` only |
| `dev` | .NET 10 / ABP 10.x | Primary feature development | the only branch that upgrades packages |
| `net9` | .NET 9 / ABP 9.3.x | Maintenance only: bug and security fixes for the `4.x` line | frozen |

- Feature work happens on `dev` only and then merges into `master`.
- A bug fixed on `net9` must also reach `dev` when the affected feature exists there and is expected to behave the same, so shared features behave identically on both lines. Land it as a real merge of the `net9` commit into `dev`, not a cherry-pick or a re-implementation; when the migration already rewrote the file, resolve the ABP 9 vs ABP 10 differences in the merge commit and run the affected tests on `dev`. `dev`-only fixes are not back-ported to `net9` unless they close a security issue.
- Never upgrade packages on `net9`: keep `Directory.Build.props`, `Directory.Packages.props`, and third-party SDK versions as they are. Exceptions are limited to security advisories or hard blockers and must be stated in the commit, for example `net9: pin <package> <reason>`.
- Adopt a new .NET or ABP major on `dev` by moving `NetCoreFx` and `VoloAbpPackageVersion` in `Directory.Build.props`. Do not open a new branch per .NET version.
- `common.props` `<Version>` is the single version source for `4.x` on `net9` and `6.x` on `dev`/`master`. A release tag `v<Version>` must equal it and point at the built commit. CI fails before building if either check fails.
- Package major versions track the dependency baseline. The `4.x` line includes `4.7.x` and `4.8.x` and uses .NET 9 / ABP 9.3.x. The `6.x` line uses .NET 10 / ABP 10.x. API changes within a baseline ship in its next minor or patch release.
- `BREAKING CHANGE:` footers inside a baseline line are migration notes for the next `6.x` release; they do not require a major version. Document the migration in the commit body and release it with the line's next version.

CI/CD conventions in `.github/workflows/ci-cd.yml`:

- CI runs for `master`, `net9`, and `v*` tags; `dev` and other branches do not trigger it.
- A tag push packs every solution and publishes to nuget.org through **NuGet Trusted Publishing**: `NuGet/login@v1` exchanges the GitHub OIDC token for a one-hour key, so the `id-token: write` permission is required and no long-lived `NUGET_API_KEY` secret may be added. nuget.org needs a trusted publishing policy for `cocosip/sharp-abp` + `ci-cd.yml`.
