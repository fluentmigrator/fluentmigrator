# The separator between a column's description lines

## Context

A column with additional descriptions gets one comment, one line per description:

```
Description:What the thing is called
Owner:Catalog team
```

FluentMigrator chooses the character between those lines. It's written into a database comment, and git never sees
it, so `core.autocrlf` and `.gitattributes` can't change it. Five places write it:

- `GenericDescriptionGenerator`, three of them: for `Create.Table`, `Create.Column` and `Alter.Column`. This covers PostgreSQL,
  Redshift, Oracle, SAP HANA, SQL Server's `MS_Description` and Snowflake's `COMMENT ON`.
- `MySqlColumn.FormatDescription`, MySQL's inline `COMMENT`.
- `SnowflakeColumn.Describe`, Snowflake's `ALTER TABLE ... ALTER COLUMN ... COMMENT`, which `Create.Column`,
  `Alter.Table(...).AddColumn`, `Alter.Column` and `Alter.Table(...).AlterColumn` use.

Until #2479 all of them used `Environment.NewLine`. So the same migration stored `\r\n` when a developer ran it on
Windows, and `\n` when a Linux build agent ran it (#2477). #2479 makes it `\n` everywhere. That's deterministic, but
it doesn't suit every team. A team that works on Windows and dumps catalog views to files wants `\r\n` there, the
same line ending as the rest of its files.

So the separator should be a setting. It must not depend on the machine that runs the migration, and the SDK should
expose it.

## Decision

### 1. A named setting, with six values

The setting is a name:

| Name | Characters | |
|---|---|---|
| `LF` | `\n`, U+000A | |
| `CRLF` | `\r\n`, U+000D U+000A | |
| `CR` | `\r`, U+000D | |
| `NEL` | U+0085 | Next Line |
| `LS` | U+2028 | Line Separator |
| `PS` | U+2029 | Paragraph Separator |

These are the line breaks that .NET 11's `RegexOptions.AnyNewLine` recognizes (dotnet/runtime#25598, implemented in
#124701). Each one is a single line break to .NET, so code that reads the comment back splits it into the same lines
FluentMigrator wrote. The names are the abbreviations Unicode and the
[Wikipedia article on newlines](https://en.wikipedia.org/wiki/Newline) use. Names are matched in any case and
written in their canonical spelling, as the SDK already does for `Execution` (`FMSDK104`).

### 2. The SDK property, `DescriptionLineSeparator`, defaults to `Platform`

```xml
<PropertyGroup>
  <DescriptionLineSeparator>CRLF</DescriptionLineSeparator>
</PropertyGroup>
```

`Platform` is the default. The SDK resolves it at build time, from the platform the *module* declares:

1. If `$(RuntimeIdentifier)` is set, a `win` RID (`win-x64`, `win-arm64`) gives `CRLF`, and any other RID gives
   `LF`.
2. Otherwise, a platform-specific target framework decides. The SDK reads the platform from the target framework
   itself, `$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)'))`. `windows` (`net10.0-windows`) gives
   `CRLF`, and any other platform (`android`, `ios`, `browser`) gives `LF`.
3. Otherwise the module is portable, and it gets `LF`, as #2479 does.

So `Platform` follows the module's project file, never the machine that builds it or runs it. Take a portable
module built on a Windows laptop and on a Linux agent: it resolves to `LF` on both. A team that wants `\r\n` from a
portable module sets `CRLF`.

The resolved name, never `Platform`, is what the rest of the pipeline sees:

- **The manifest records it,** as `descriptionLineSeparator`. The lock file and provenance then show the module's
  choice, and a change to it shows in review.
- **It's a contract property.** It's added to `$(SourceModelContractProperties)`, like `DefaultSchema`, so a
  `-p:DescriptionLineSeparator=...` that reaches a module through its references warns (`FMSDK106`).
- **It's compiler-visible,** like `DefaultSchema`. The generated module code passes it to the runner (see
  Implementation).

A module that targets both `net10.0` and `net10.0-windows` resolves `Platform` to `LF` for one and `CRLF` for the
other, so its two builds store different comments. That is what the two target frameworks ask for. If the module
keeps a lock file, `FMSDK005` reports it, because two different manifests have no single lock. Setting a name makes
them agree.

### 3. Two warnings for a value that isn't a name

Both are SDK warnings in the `FMSDK1xx` range, so `TreatSourceModelWarningsAsErrors` promotes them and `NoWarn`
hides them, like the others. They're the next free codes on `main` today, and they'll be renumbered if another change
takes them first.

- **`FMSDK107`: the value is a separator written as characters, not by its name.** That covers `\r\n` typed as a
  C# escape, `%0D%0A` (MSBuild's escape), `&#13;&#10;` (XML's), `U+2028`, or the characters themselves. The intent
  is clear, so the build uses that separator, and the message gives the name to write instead, for example: "Use
  `CRLF`, not `\r\n`."
- **`FMSDK108`: the value is none of the six names.** Examples are `VT`, `FF`, `RS`, `LFCR`, `NewLine` and
  `Environment.NewLine`. The build uses the default, `Platform`, and the message lists the six names. For `NewLine`
  and `Environment.NewLine` it also says that `Platform` is the setting that follows the module's platform.

An empty value is the default, with no warning.

### 4. At run time, `GeneratorOptions.DescriptionLineSeparator`, default `LF`

The runner gets the setting from `GeneratorOptions`, which every generator already receives as
`IOptions<GeneratorOptions>`. Its type is an enum of the six names, so configuration such as
`"DescriptionLineSeparator": "CRLF"` binds by name, and an unknown name fails when the options are bound.

The run-time setting has no `Platform`. A runner on its own knows only the machine it runs on, and choosing by that
is `Environment.NewLine` again. Without the SDK, the default is `LF`, so a migration stores the same comment
wherever it runs. With the SDK, the module's resolved name is passed in, as Implementation describes.

### 5. Every generator that joins description lines uses it

`GenericDescriptionGenerator`, `MySqlColumn` and `SnowflakeColumn` all take the separator from the setting, so no
database is left on `Environment.NewLine`. Snowflake matters most here: #2472 added `SnowflakeColumn.Describe` after
#2477 was written, and the generator contract snapshots normalize `\r\n` to `\n`, so only a test that checks for
the separator exactly would notice if it were left behind.

SQL Server's `Alter.Column` path in `SqlServer2005DescriptionGenerator` joins whole *statements* with
`Environment.NewLine`. That's whitespace between statements, not text in a comment, so this setting doesn't cover
it.

## Implementation

- **Runtime.**
  - Add `DescriptionLineSeparator` to `GeneratorOptions`, defaulting to `LF`.
  - Each generator constructor already receives the options. It passes the separator to its description generator,
    and to `MySqlColumn` and `SnowflakeColumn`.
  - The existing public constructors keep working, with `LF`.
  - #2479's constant becomes the default value.
- **SDK.**
  - A target resolves `Platform` before the manifest is built, and validates the value (`FMSDK107`, `FMSDK108`).
  - It writes the resolved name to the manifest and to `build_property.DescriptionLineSeparator`.
- **Generated code.** The module factory that `Conventions.md` (#2461, not merged yet) proposes for `$(DefaultSchema)`
  also sets `GeneratorOptions.DescriptionLineSeparator`, so the runner and the manifest use one value.
- **Tests.**
  - For each of the five places, a test checks the exact characters, for each name, without normalizing line
    endings.
  - SDK tests cover:
    - `Platform` with a `win` RID, with a non-Windows RID, with `net10.0-windows`, and portable;
    - each form `FMSDK107` accepts;
    - `FMSDK108` with `NewLine`.

## Alternatives considered

**`Environment.NewLine`, as before #2479, or as a setting value.** Rejected. A team that builds on Windows adds a
Linux CI agent or a dev container. The same migrations then store `\n` there and `\r\n` on developer machines, and
nothing in the migrations shows why. That's #2477. `Platform` gives the per-platform behaviour people want from
`Environment.NewLine`, but from the module's project file, so every machine agrees.

**`Platform` resolved from the build machine's OS.** Rejected for the same reason, one step earlier: a portable
module would produce a different manifest, and different stored comments, depending on who built it.

**A member of `IConventionSet`.** Rejected for two reasons:
- Adding a member to the interface breaks every custom convention set: `net48` and `netstandard2.0` have no default
  interface members. `Conventions.md` (#2461) keeps `IConventionSet` whole for the same reason.
- Conventions rewrite expressions before generation, and the separator is applied inside the generators.
`GeneratorOptions` already reaches every generator, and adding a property to it breaks nothing.

**Characters as the value, not names.** Rejected. Characters are hard to write and hard to see:
- A raw `\r\n` needs escaping in MSBuild (`%0D%0A`), XML (`&#13;&#10;`), JSON and environment variables.
- It's invisible in build logs and binlogs, so a reviewer can't tell `CR` from `CRLF`.
- A name can be searched for.
`FMSDK107` still accepts the characters, because what they mean is clear.

**Every newline on Wikipedia's list.** Rejected. VT, FF, RS and LF CR are on it, but .NET doesn't read any of them
as exactly one line break:
- `AnyNewLine` reads LF CR as two line breaks, with an empty line between them.
- It doesn't treat VT, FF or RS as line breaks at all.
A comment written with one of them reads back as a different set of lines. Unicode's own `\R` (UTS #18 RL1.6)
includes VT and FF, but .NET declined to add it (dotnet/runtime#125363). The six names are the set .NET and
FluentMigrator agree on.

**Validating with `RegexOptions.AnyNewLine`.** Rejected. It's in .NET 11 only. `FluentMigrator.Runner.Core` targets
`net48` and `netstandard2.0`, and the SDK's tasks target `netstandard2.0` and also run in `MSBuild.exe` on .NET
Framework. The six names are written out instead, and they're the same set.

**An error, not a warning, for a value that isn't a name.** Rejected, to match the SDK's other value checks
(`FMSDK104`). A team that wants a failed build sets `TreatSourceModelWarningsAsErrors`.

## Not in scope

- **The line endings of SQL objects.** A view or procedure is sent as its `.sql` file is written, so
  `INFORMATION_SCHEMA.ROUTINES` and the other catalog views show the file's line endings. The SDK normalizes them only
  to compute checksums. A team that wants `\r\n` there on every machine sets `*.sql text eol=crlf` in
  `.gitattributes`. Rewriting SQL object text would be a separate decision, because it would interact with
  checksums and `onChange`.
- **Comments already in the database.** Changing the setting changes what's written from then on. Nothing rewrites
  stored comments.
- **Line breaks inside a description.** A multi-line description is the author's text, with the line endings of the
  `.cs` file it came from. Only the separator FluentMigrator adds between descriptions is covered.

## Related

- #2477: the bug, and #2479: the fix that makes `\n` the default for code that doesn't use the SDK.
- `Conventions.md`, proposed in #2461 and not merged yet: settings from the project file, and the module factory that carries
  them to the runner.
- [`SourceControlledDatabaseModel.md`](SourceControlledDatabaseModel.md): the SDK, its manifest and contract
  properties.

## Status

Proposed. Nothing in this ADR is implemented. #2479 implements the default for code that doesn't use the SDK.
