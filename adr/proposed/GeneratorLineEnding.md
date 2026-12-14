# `GeneratorLineEnding`: the line ending of the text generators write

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

The separator alone isn't the whole problem:

- **The text of a description has line breaks too.** A team that loads descriptions in a loop from CSV rows gets
  whatever line breaks the file has inside its quoted fields. Excel writes CRLF, and under `core.autocrlf` git
  rewrites the line breaks inside quoted fields on checkout, because it converts the whole file. The same migration
  then stores `\r\n` on a developer's machine and `\n` on a Linux agent: #2477 again, through the data. Converting
  only the separator would store a comment with mixed endings, which nobody asks for.
- **More text FluentMigrator declares is on the way.** The SDK already models views, procedures, functions,
  triggers and types under `Schema/`, and a top-level `Define` syntax (in the direction of #2410) would declare
  definitions much as dbt does. A team that dumps `INFORMATION_SCHEMA.ROUTINES` wants one line ending in that file,
  whether a line came from a comment or a procedure.
- **Some line breaks are data, and must not change.** A team seeds a column with `\n` because the application that
  reads it expects `\n`. No setting should be able to turn that into `\r\n`.

So the line ending should be a setting, it must not depend on the machine that runs the migration, the SDK should
expose it, and it must leave data alone.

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

### 2. It covers the text generators produce, and nothing the processor sends

The setting is named for the component whose output it covers. That's a boundary the code already has: generators
turn expressions into SQL text, and the processor runs it. Some text never passes through a generator:

- `Execute.Sql(...)` calls `processor.Execute` directly (`ExecuteSqlStatementExpression`).
- So do scripts, `Execute.Script` and `Execute.EmbeddedScript` (`ExecuteSqlScriptExpressionBase`), including the
  SDK's `Migrations/Scripts/**/*.sql`.
- The processor's own queries, such as `TableExists` and `SchemaExists`.

That's SQL the author wrote, and FluentMigrator sends it as written. The setting can't reach it, so it doesn't need
a rule to exclude it.

### 3. Inside generator output, line breaks the generator writes are converted, and data is not

| | Converted? |
|---|---|
| Line breaks the generator writes itself: between statements, between the lines of a batch, between descriptions | Yes |
| The text of a description: table, column and additional descriptions | Yes |
| Values from data expressions: `Insert.IntoTable(...).Row(...)`, `Update.Table(...).Set(...).Where(...)`, `Delete.FromTable(...).Row(...)` | Never |
| Default values: `WithDefaultValue(...)` | Never |

"Converted" means every line break of the six in §1, with CRLF as one, becomes the setting's line break. VT, FF and
RS aren't line breaks to .NET, so they're left as they are.

Descriptions are converted although SQL writes them as string literals (`COMMENT ON COLUMN ... IS '...'`,
`sp_addextendedproperty`). They document the schema, and they're dumped with the definitions, which is the case that
started this. Data values aren't converted because the value is what's stored, and something else reads it. A
changed value in a `Where` or a `Delete` row would also match different rows. A default value becomes row data the first time a row
takes it.

### 4. The SDK property, `GeneratorLineEnding`, defaults to `Platform`

```xml
<PropertyGroup>
  <GeneratorLineEnding>CRLF</GeneratorLineEnding>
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

- **The manifest records it,** as `generatorLineEnding`. The lock file and provenance then show the module's
  choice, and a change to it shows in review.
- **It's a contract property.** It's added to `$(SourceModelContractProperties)`, like `DefaultSchema`, so a
  `-p:GeneratorLineEnding=...` that reaches a module through its references warns (`FMSDK106`).
- **It's compiler-visible,** like `DefaultSchema`. The generated module code passes it to the runner (see
  Implementation).

A module that targets both `net10.0` and `net10.0-windows` resolves `Platform` to `LF` for one and `CRLF` for the
other, so its two builds store different comments. That is what the two target frameworks ask for. If the module
keeps a lock file, `FMSDK005` reports it, because two different manifests have no single lock. Setting a name makes
them agree.

### 5. Two warnings for a value that isn't a name

Both are SDK warnings in the `FMSDK1xx` range, so `TreatSourceModelWarningsAsErrors` promotes them and `NoWarn`
hides them, like the others. They're the next free codes on `main` today, and they'll be renumbered if another change
takes them first.

- **`FMSDK107`: the value is a line break written as characters, not by its name.** That covers `\r\n` typed as a
  C# escape, `%0D%0A` (MSBuild's escape), `&#13;&#10;` (XML's), `U+2028`, or the characters themselves. The intent
  is clear, so the build uses that line break, and the message gives the name to write instead, for example: "Use
  `CRLF`, not `\r\n`."
- **`FMSDK108`: the value is none of the six names.** Examples are `VT`, `FF`, `RS`, `LFCR`, `NewLine` and
  `Environment.NewLine`. The build uses the default, `Platform`, and the message lists the six names. For `NewLine`
  and `Environment.NewLine` it also says that `Platform` is the setting that follows the module's platform.

An empty value is the default, with no warning.

### 6. At run time, `GeneratorOptions.GeneratorLineEnding`, default `LF`

The runner gets the setting from `GeneratorOptions`, which every generator already receives as
`IOptions<GeneratorOptions>`. Its type is an enum of the six names, so configuration such as
`"GeneratorLineEnding": "CRLF"` binds by name, and an unknown name fails when the options are bound.

The run-time setting has no `Platform`. A runner on its own knows only the machine it runs on, and choosing by that
is `Environment.NewLine` again. Without the SDK, the default is `LF`, so a migration stores the same comment
wherever it runs. With the SDK, the module's resolved name is passed in, as Implementation describes.

### 7. Every generator uses it

`GenericDescriptionGenerator`, `MySqlColumn` and `SnowflakeColumn` take the line ending from the setting for the
separator and for the text of each description, so no database is left on `Environment.NewLine`. Snowflake matters
most here: #2472 added `SnowflakeColumn.Describe` after #2477 was written, and the generator contract snapshots
normalize `\r\n` to `\n`, so only a test that checks the characters exactly would notice if it were left behind.

Line breaks between statements, and between the lines of a batch, are generator output too.
`SqlServer2005DescriptionGenerator` joins its `Alter.Column` statements with `Environment.NewLine`, and the SQL Server
2000 and 2005 generators build the batch that drops a default constraint line by line with it. They use the setting
instead. Nothing is stored there, but a script written in preview or to a file then has the same line endings on
every machine.

Those structural line breaks take the setting only when it's `LF`, `CRLF` or `CR`. Under `NEL`, `LS` or `PS` they're
`LF`, while descriptions still get the setting. A batch separator has to start a line, and only CR, LF and CRLF end
one for the tools that split batches: FluentMigrator's batch parser reads lines with `TextReader.ReadLine`
(`TextReaderSource`), and `GoSearcher` matches `GO` only as a whole line, as sqlcmd and SSMS do. With
`ALTER TABLE ...;<LS>GO<LS>EXEC ...`, the `GO` sits in the middle of one line, so it reaches the server and fails.
Teaching the batch parser the other three wouldn't help a script written to a file, because sqlcmd and SSMS would
still read it as one line.

### 8. Definitions read the same setting, when a generator renders them

The SDK sends `Schema/` objects as their files are written today. When they, or a `Define` syntax, render through a
generator, they read `GeneratorLineEnding`. There's one setting, not one for descriptions and one for definitions,
because the case behind it is one dump of the catalog.

The rule for the *body* of a definition is left to the ADR that introduces `Define`, because it needs a parser:

- **A routine body can contain data.** A line break inside one of its string literals is part of a value, like the
  data in §3. But git already rewrites those line breaks in a `.sql` file under `core.autocrlf` or `eol=crlf`.
- **"Convert everything except string literals" is wrong.** A PostgreSQL function body *is* a dollar-quoted string,
  so a lexer that skips literals skips the whole body. The rule has to know which string is the body. The schema
  translation #2410 asks for, and the dependency extraction in
  [`SourceControlledDatabaseModel.md`](SourceControlledDatabaseModel.md), need that parser anyway.
- **Only some databases keep the text as sent.** SQL Server's `sys.sql_modules` and PostgreSQL's function bodies
  do. PostgreSQL views don't: `pg_get_viewdef` rebuilds their text. So drift detection against a live database
  can't compare definitions byte for byte.
- **Extraction writes with the same setting.** When definitions are written out from a database, as #2410 proposes,
  they use `GeneratorLineEnding`, so extracting, deploying and extracting again gives the same files.
- **Checksums keep normalizing only CRLF.** The SDK replaces CRLF with LF before hashing a source file, which matches
  what git already does to the file under `core.autocrlf`, literals included. Normalizing the other line breaks
  would hide changes to data. A function that returns `'a<U+0085>b'`, changed to return `'a<LF>b'`, returns a
  different value but would hash the same, so an `onChange` definition wouldn't be redeployed. Normalizing more
  waits for the parser above, which can tell a line break in the code from one inside a literal.

### 9. CSV data files: a separate warning, `FMSDK109`

Data is never converted (§3), so data that comes from a file is only as deterministic as the file's bytes. CSV seeds
and migration data are exactly the files git converts. `FMSDK109`, described in
[`SourceControlledDatabaseModel.md`](SourceControlledDatabaseModel.md#csv-data-files-and-git-line-ending-conversion),
warns when git would convert them, and recommends `*.csv -text`. It's a source model warning and doesn't depend on
this setting, so it can be implemented first.

## Implementation

- **Runtime.**
  - Add `GeneratorLineEnding` to `GeneratorOptions`, defaulting to `LF`.
  - Each generator constructor already receives the options. It passes the line ending to its description
    generator, and to `MySqlColumn` and `SnowflakeColumn`.
  - Description text is converted where the description is quoted, before escaping, with one helper shared by every
    generator. Data values and default values take a different path and never call it.
  - The existing public constructors keep working, with `LF`.
  - #2479's constant becomes the default value.
- **SDK.**
  - A target resolves `Platform` before the manifest is built, and validates the value (`FMSDK107`, `FMSDK108`).
  - It writes the resolved name to the manifest and to `build_property.GeneratorLineEnding`.
- **Generated code.** The module factory that `Conventions.md` (#2461, not merged yet) proposes for `$(DefaultSchema)`
  also sets `GeneratorOptions.GeneratorLineEnding`, so the runner and the manifest use one value.
- **Tests.**
  - For each of the five places, a test checks the exact characters, for each name, without normalizing line
    endings.
  - A description whose text has CRLF, LF and NEL line breaks is stored with one line ending.
  - `Insert`, `Update`, `Delete` and `WithDefaultValue` values with line breaks are sent unchanged under every name.
  - Under every name, a SQL Server script with a default constraint and a description still splits into its batches
    at `GO` (§7).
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

**Converting only the separator between descriptions.** Rejected. A team loads descriptions from a CSV that git
checks out with CRLF on Windows. With `CRLF` set, the comment is consistent there, but on a Linux agent its
separators are `\r\n` and its text is `\n`. Converting the text too gives one line ending on every machine.

**One setting for all SQL.** Rejected. `Execute.Sql("INSERT INTO Notes VALUES ('line 1⏎line 2')")`, where ⏎ is a
line break in the string, would store a different value than the author wrote. FluentMigrator can't tell the line breaks in a statement from the ones in its
literals without a parser for each dialect, and the author already chose the characters.

**`SqlCodeLineEnding` and `SqlDataLineEnding`.** Rejected. Code and data is the right distinction, but:

- A data setting is only safe when it does nothing. A team seeds `\n` because the application that reads it
  expects `\n`, and `SqlDataLineEnding=CRLF`, set for the catalog dump, changes those rows. A setting with one safe
  value is a rule, and §3 states it.
- By SQL's syntax a description is data, a string literal, yet it belongs with the definitions.
- `Execute.Sql("CREATE PROCEDURE ...")` is code by syntax. A setting named for SQL code promises to convert it, and
  that needs the parser §8 defers.

**A name for what it covers, such as `DescriptionLineSeparator` or `DefinitionLineEnding`.** Rejected. Either name
has to list what it covers and what it doesn't, and the list changes as definitions arrive. `GeneratorLineEnding`
names the boundary the code has, and §3 states the one rule inside it.

**Separate settings for descriptions and definitions.** Rejected. A team sets `CRLF` for routines, forgets
descriptions, and gets mixed endings in one dump. A setting per kind can be added if someone needs one.

**A member of `IConventionSet`.** Rejected for two reasons:
- Adding a member to the interface breaks every custom convention set: `net48` and `netstandard2.0` have no default
  interface members. `Conventions.md` (#2461) keeps `IConventionSet` whole for the same reason.
- Conventions rewrite expressions before generation, and the line ending is applied inside the generators.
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

- **SQL the processor sends.** `Execute.Sql`, scripts and the processor's own queries are sent as written (§2).
- **Replacing processor existence checks with `IfNotExists` on generator expressions.** It doesn't affect this
  decision, because existence queries store nothing. It's a separate question, and a narrower one than it looks:
  `if (!Schema.Table("Users").Column("Email").Exists()) { ... }` guards several expressions, which a per-statement
  `IF NOT EXISTS` can't, and MySQL's `ADD COLUMN` and Oracle before 23ai have no `IF NOT EXISTS`.
- **Comments already in the database.** Changing the setting changes what's written from then on. Nothing rewrites
  stored comments.

## Related

- #2477: the bug, and #2479: the fix that makes `\n` the default for code that doesn't use the SDK, and names this
  setting.
- #2410: schema extraction and translation, the direction `Define` takes.
- `Conventions.md`, proposed in #2461 and not merged yet: settings from the project file, and the module factory that carries
  them to the runner.
- [`SourceControlledDatabaseModel.md`](SourceControlledDatabaseModel.md): the SDK, its manifest and contract
  properties, the `Schema/` objects, and `FMSDK109`.

## Status

Proposed. Nothing in this ADR is implemented. #2479 implements the default for code that doesn't use the SDK.
