---
name: fluentmigrator-dependency-updates
description: How to update, add, pin or review NuGet package versions in FluentMigrator (https://github.com/fluentmigrator/fluentmigrator). Use it for any change to Directory.Packages.props or a VersionOverride, for a Dependabot or NuGet MCP server upgrade plan, for a NuGet Audit warning or error (NU1901-NU1904), for a security advisory against a dependency, and when reviewing a PR that changes package versions. It explains the shipped dependency floors that must not be raised, the Redecker pin hints that record why a version is held, how to check an upgrade with `redecker inspect` before taking it, and which builds prove it (net48 on Windows included).
---

# Updating FluentMigrator's NuGet dependencies

FluentMigrator ships libraries that applications on .NET Framework 4.8 and .NET 8+ consume,
and two tools (`FluentMigrator.Console` and `dotnet-fm`) that carry their own dependencies,
native SQLite included. A version change that restores cleanly can still:

- **raise a public floor**, which breaks every consumer still on .NET 8;
- **ship a package that references files it no longer contains**, which fails only one target
  framework on one OS (SQLitePCLRaw 2.1.12 failed every net48 build with MSB3030);
- **undo a pin whose reason nobody wrote down**.

No update tool catches these on its own, so follow the steps below for every version change.

## The rules

1. **Versions live only in `Directory.Packages.props`** (Central Package Management). No
   `Version=` on a `<PackageReference>`. A `VersionOverride` is allowed only where a project
   needs a different version than the central one, and needs a comment saying why.
2. **Never raise a shipped dependency floor.** The ItemGroup *"Shipped dependency floors -
   raising these is a breaking change"* lists them: `Microsoft.Extensions.*` and
   `Microsoft.Data.Sqlite` at `[8.0.0,)`, `Microsoft.Bcl.AsyncInterfaces`,
   `System.ComponentModel.Annotations` and `System.ValueTuple`. They become the minimum versions
   in the published `.nuspec` files. Only a deliberate breaking-change decision for a major
   release raises them. `.github/dependabot.yml` ignores every package in that ItemGroup, so
   when you add a floor, add an ignore entry too.
   **Roslyn is a floor too.** `FluentMigrator.Analyzers` ships as an analyzer, and the
   `Microsoft.CodeAnalysis.Common`, `.CSharp`, `.CSharp.Workspaces` and `.Workspaces.Common`
   version it compiles against is the oldest compiler it runs in. An older compiler reports
   CS9057 and skips the analyzer. Roslyn's assembly version changes with every minor release,
   and .NET SDK 10.0.400 ships Roslyn 5.9, so raising these past the Roslyn of the oldest
   supported SDK turns the analyzer off for those users (#2511). Dependabot skips their minor
   and major updates.
3. **Read the `Label` before changing a version.** A `Label` of the form
   `<kind>: #:package Id@Version; until: <condition>; note: <text>` is a
   [Redecker pin hint](https://github.com/fluentfoundation/redecker#pin-hints): it says why the
   version is held and when it may move. `until: review` means only a human decision retires it.
   A plain comment above a `<PackageVersion>` carries the same weight.
4. **A known high or critical advisory fails CI.** In CI (`CI=true` or `TF_BUILD=True`),
   `Directory.Build.props` turns NU1903 and NU1904 into errors. Don't suppress them with
   `NoWarn` or `-p:FluentMigratorAuditAsErrors=false` to get a PR green: fix the version, or get
   the maintainers to decide in an issue. The audit mode is the SDK's per-framework default:
   all packages, transitive ones included, for net10.0 and later (dotnet-fm,
   FluentMigrator.MSBuild, Runner.SqlServer, the samples, Tests.Aot), and direct references only
   before that. So a transitive advisory in a net10.0+ graph is an error too. To lift such a
   package, add a direct `<PackageReference>` to it in the affected project, because
   `CentralPackageTransitivePinningEnabled` is off and a `<PackageVersion>` alone doesn't change
   a transitive version. Give its `<PackageVersion>` a `security-floor` hint saying which
   package brings it in and when it can go.

## Step 1: find candidates

Any of these can propose a version. Treat every proposal as a suggestion:

- **Restore output.** NU1901-NU1904 name the package, the advisory and the projects.
- **Dependabot PRs.** NuGet updates are grouped in `.github/dependabot.yml`. Dependabot skips a
  project that its .NET SDK can't build, and the run still succeeds, so no PR doesn't mean no
  update. `.github/dependabot/global.json` gives it the SDK for our newest target framework:
  raise it when a project targets a newer .NET.
- **The NuGet MCP server** (`NuGet.Mcp.Server`), which plans upgrades with
  `upgrade_packages_to_latest`, `fix_vulnerable_packages` and `update_package_version`, and
  never edits files. Tried on this repository with version 1.4.23, its plans:
  - raised every shipped floor (rule 2);
  - proposed prereleases although `includePrerelease` was `false`, one of them
    `SQLitePCLRaw.lib.e_sqlite3 2.1.12-pre…`, which has the broken net48 targets;
  - added transitive packages to project files (`isTransitivePromotion`) and proposed
    unexplained per-framework downgrades;
  - and its `review_supply_chain_security` wrongly said package source mapping comes from
    outside the repository: it is in `nuget.config`.

  To run it, pin the version and turn telemetry off:
  `dnx NuGet.Mcp.Server@<version> --source https://api.nuget.org/v3/index.json --yes`,
  with `DOTNET_CLI_TELEMETRY_OPTOUT=1`. It needs a restored solution, so on Windows it needs
  the .NET 11 SDK.

## Step 2: classify the change

| The package is… | Then |
|---|---|
| a shipped floor, Roslyn included (rule 2) | Stop. Raise the floor only as a breaking change for a major release. A tool or test that needs a newer version uses a `VersionOverride`, with a comment. |
| held by a hint or a comment | Do what its `until:` says. Run `redecker hints . --check` to see whether the condition is now met. |
| part of a family that moves together | Move the whole family at once: `Microsoft.CodeAnalysis.*`, `Testcontainers*`, `SQLitePCLRaw.*` (the bundle brings `lib`, `core` and `provider`), `Oracle.ManagedDataAccess*`, `Net.IBM.Data.Db2` and `Net.IBM.Data.Db2-lnx`, `SourceLink.*`. |
| a database driver | The runner packages load drivers by reflection and must not reference them. Only the tools, tests and samples do. |
| a major version | Read its breaking changes and check its target frameworks against ours (net48, netstandard2.0, net8.0 through net11.0) before planning anything else. |

## Step 3: inspect the package before taking it

[Redecker](https://github.com/fluentfoundation/redecker) reads the package itself, not just
its version number:

```console
dotnet tool install --global dotnet-redecker
redecker inspect <PackageId> --from <current> --to <proposed>
```

- Inspect every package the change moves, not just the one in `Directory.Packages.props`:
  for the SQLite bundle, inspect `SQLitePCLRaw.lib.e_sqlite3` too.
- **RDK0001, RDK0003 and RDK0005 are errors:** don't take that version.
- **RDK0002 (a dropped target framework or runtime identifier):** compare it with what we
  build. The Console's runtime identifiers are `win-x86;win-x64;any` on net48 and
  `win-x86;win-x64;win-arm64` on net8.0, and the libraries target net48 and netstandard2.0.
- **Exit codes:** `redecker inspect` exits 1 on an error. On Windows, run `redecker` or
  `dotnet dnx dotnet-redecker ...`, not bare `dnx`: the `dnx.cmd` in .NET 10 SDKs returns 0
  whatever the tool returned.
- **Known false positive:** `redecker check` 0.4.0 reports RDK0004 for `JetBrains.Annotations`
  and the three `SourceLink.*` packages, because their `PackageReference`s are in
  `Global.props` and `PackageLibrary.props` (fluentfoundation/redecker#8). Don't delete them.

## Step 4: make the change

- Edit the `<PackageVersion>` in `Directory.Packages.props`, and any `VersionOverride` of the
  same package that should move with it (`git grep VersionOverride`).
- Update the hint or comment so it states the new reason, or remove it if the reason is gone.
  A hint's `note:` must not contain `;`, which separates the hint's fields.
- If you add a floor, add the package to the floors ItemGroup with a hint, and to the
  `ignore` list in `.github/dependabot.yml`.

## Step 5: prove it

1. Restore as CI does: `CI=true dotnet restore FluentMigrator.slnx`, with no NU1903 or NU1904.
2. Build every target framework that the change touches. **net48 builds only on Windows.**
   Build it there whenever the package has `build/` or `buildTransitive/` files, native assets
   or framework-specific `lib/` folders: at least `src/FluentMigrator.Console` (`-f net48`) and
   `test/FluentMigrator.Tests`, which targets net48 on Windows. The repository targets net11.0,
   so this needs the .NET 11 SDK.
3. When you fix a build break, show that the build you ran reproduces it with the old
   version. A build that passes with both versions proves nothing.
   **Run the net48 tests, not only the build.** Packages from the same .NET release family
   (`System.Text.Json`, `Microsoft.Bcl.AsyncInterfaces`, `System.Collections.Immutable`,
   `System.Threading.Channels`, ...) can resolve to different majors in one .NET Framework
   graph. If the generated `.dll.config` then lacks a binding redirect, loading throws
   `FileLoadException` at run time, while the build and the net8.0 tests pass. In #2511,
   Roslyn 5.12 lifted `Microsoft.Bcl.AsyncInterfaces` to 10.0.10, while `System.Text.Json`
   8.0.5 (from NuGet.Protocol, under `Microsoft.CodeAnalysis.*.Testing` 1.1.4) still referenced
   8.0.0.0, and all 72 analyzer tests failed on net48. Compare the versions in
   `obj/project.assets.json` and the redirects in `bin/.../*.dll.config`.
4. Run the tests that use the package, such as the SQLite tests
   (`--filter FullyQualifiedName~SQLite`) for SQLitePCLRaw or the provider's integration tests
   for a driver. Compare what ends up in `bin/` (native `runtimes/` folders) with the old
   version.

## Step 6: record it

- **CHANGELOG.md:** add an entry when a shipped package's dependency or a tool's bundled
  dependency changes. Name the advisory for a security fix.
- **PR description:** list what you inspected, what you built and on which OS, what you ran,
  and what you didn't.
