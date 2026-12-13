# How to contribute

1. [Fork on GitHub](https://github.com/fluentmigrator/fluentmigrator)
2. [Create a branch](https://git-scm.com/book/en/v2/Git-Branching-Branches-in-a-Nutshell)
3. Code (and add tests)
4. Add an entry to [`CHANGELOG.md`](https://github.com/fluentmigrator/fluentmigrator/blob/main/CHANGELOG.md), under the prerelease heading at the top, for anything a user would notice: a breaking change, a new feature, or changed behavior. Say what changed for the user, and end with the issue and pull request numbers. Changes to tests, CI and the build alone need no entry
5. Create a pull request on GitHub
    * Target the `main` branch for all changes
6. Get the pull request merged
7. Done

# How to build the code

```bash
dotnet build
```

# How to test the code

```bash
dotnet test
```

## Enabling integration tests

The easiest way to enable integration tests is to install Docker. The test suite uses
[Testcontainers](https://dotnet.testcontainers.org/) to create containerized databases for the integration tests,
on demand.

By default, only SQLite integration tests are enabled, you can enable the others explicitly, either via user secrets
or via environment variables.

When using containerized databases, the integration tests will create and destroy databases as needed, and no
connection string changes are required.

Integration tests for the following databases can be enabled:

* SQLite (enabled by default)
* PostgreSQL (`TestConnectionStrings:Postgres`)
* SQL Server (`TestConnectionStrings:SqlServer2016`)
* MySQL (`TestConnectionStrings:MySql`)
* Oracle (`TestConnectionStrings:Oracle`)
* Firebird (`TestConnectionStrings:Firebird`)
* Db2 (`TestConnectionStrings:DB2`; 64-bit only). On Linux, IBM's provider needs its native client on the library
  path, `export LD_LIBRARY_PATH=$PWD/test/FluentMigrator.Tests/bin/Debug/net8.0/clidriver/lib`, and that client
  needs `libxml2.so.2`, which Ubuntu 26.04 no longer has (24.04 does)

### User secrets usage

```bash
# Change into the test project directory
cd test/FluentMigrator.Tests

# Enable PostgreSQL integration tests on Docker
dotnet user-secrets set "TestConnectionStrings:Postgres:ContainerEnabled" True
dotnet user-secrets set "TestConnectionStrings:Postgres:IsEnabled" True
```

### Environment variables usage

```bash
# Enable PostgreSQL integration tests on Docker, this is the way to do it on Linux/macOS
# The environment variables are case-insensitive and must be prefixed with "FM_"
export FM_TestConnectionStrings__Postgres__ContainerEnabled=true
export FM_TestConnectionStrings__Postgres__IsEnabled=true
```

When you run the unit tests, the enabled integration tests are run as well.

### In CI

The pull-request workflow (`.github/workflows/pull-requests.yaml`) starts the SQL Server, PostgreSQL, MySQL, Oracle and Firebird
containers on its Linux leg. To run it with other containers, start it from the Actions tab (**Pull Requests**, **Run
workflow**) or with the GitHub CLI, and list them in `containers`:

```bash
# The pull-request containers, plus Db2
gh workflow run pull-requests.yaml --ref my-branch -f containers=default,DB2

# Db2 alone
gh workflow run pull-requests.yaml --ref my-branch -f containers=DB2
```

The names are the `TestConnectionStrings` keys above. `default` stands for the pull-request set, `all` for every
container, and `none` for none. The **Monthly Integration Tests** workflow runs with `all` on the first of each month.

# How to create NuGet packages

```bash
dotnet pack ./FluentMigrator.slnx --output "absolute-path-to-output-directory"
```

# ReSharper/Rider specific support

There is a new template `ctorc` which creates a StyleCop-compatible constructor summary.

# Code style

Please use an editor that supports the [.editorconfig](https://raw.githubusercontent.com/fluentmigrator/fluentmigrator/main/.editorconfig)
and/or the ReSharper/Rider settings [FluentMigrator.slnx.DotSettings](https://raw.githubusercontent.com/fluentmigrator/fluentmigrator/main/FluentMigrator.slnx.DotSettings).

## Generic

* Use spaces for indentation
* Add a "new line" character when the last line is not empty
* Remove trailing whitespace characters

## For C#

* Indent size is 4 characters
* Use `var` for built-in types
* Use `var` when the type is apparent
* Prefer braces
* Sort using directives
* `System` using directives first
* Empty line between using directive groups
* Line break before open brace
* Add a license header region to every *.cs file

```cs
#region License
//
// Copyright (c) 2026, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
#endregion
```
