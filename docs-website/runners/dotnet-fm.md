# dotnet-fm CLI Tool

The `dotnet-fm` CLI tool provides cross-platform migration execution for .NET Core and .NET 5+ applications, integrating seamlessly with the .NET CLI toolchain.

## Installation

### Global Installation (Recommended)
```bash
dotnet tool install -g FluentMigrator.DotNet.Cli
```

### Local Installation
```bash
# Create tool manifest (if not exists)
dotnet new tool-manifest

# Install locally
dotnet tool install FluentMigrator.DotNet.Cli

# Use via dotnet run
dotnet tool run dotnet-fm --help
```

### Update Tool
```bash
# Update global tool
dotnet tool update -g FluentMigrator.DotNet.Cli

# Update local tool
dotnet tool update FluentMigrator.DotNet.Cli
```

::: tip Requirements
You need at least .NET Core 2.1 preview 2 SDK or later to use this tool.
:::

## Configuration

The dotnet-fm CLI tool provides comprehensive configuration options through command-line parameters. For configuration concepts and advanced scenarios, see the [Configuration Guide](/intro/configuration.md).

## Basic Usage

### Migrate to Latest Version
```bash
dotnet fm migrate -p sqlite -c "Data Source=test.db" -a "MyApp.dll"
```

### Migrate to Specific Version
```bash
dotnet fm migrate -p sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll" up --target 20200801120000
```

### List Available Migrations
```bash
dotnet fm list migrations -p sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll"
```

## Command Reference

### migrate Command
Executes database migrations.

```bash
# Apply all migrations
dotnet fm migrate [options]

# Apply migrations up to a version
dotnet fm migrate [options] up --target <TARGET_VERSION>

# Revert migrations down to a version
dotnet fm migrate [options] down --target <TARGET_VERSION>
```

Options such as `-p`, `-c` and `-a` belong to `migrate`, so they go before `up` or `down`. After the subcommand they are rejected as unrecognized. The same applies to `rollback` and its `to`, `by` and `all` subcommands.

**Options:**
| Option | Short | Description | Required |
|--------|-------|-------------|----------|
| `--processor` | `-p` | Database processor, as listed by `dotnet fm list processors` | Yes |
| `--generator` | | SQL generator to use instead of the one that matches the processor | No |
| `--connection` | `-c` | Connection string, or the name of one | Yes |
| `--assembly` | `-a` | Migration assembly path | Yes |
| `--namespace` | `-n` | Only run migrations in this namespace | No |
| `--nested` | | With `--namespace`, also run migrations in nested namespaces | No |
| `--profile` | | Profile name to execute | No |
| `--tag` | `-t` | Filter by tag. Repeat it for several tags | No |
| `--include-untagged-migrations[=false]` | | With `--tag`, migrations that have no tags also run. This is the default; `=false` leaves them out | No |
| `--include-untagged-maintenances` | | With `--tag`, also run maintenance migrations that have no tags (off by default) | No |
| `--output[=<FILENAME>]` | `-o` | Write the SQL to a file, `<assembly name>.sql` unless a file name is given | No |
| `--preview` | | Preview without execution | No |
| `--verbose` | `-V` | Show the SQL statements and execution times | No |
| `--working-directory` | | Directory to load the SQL script files that migrations reference from | No |
| `--timeout` | | Command timeout (seconds) | No |
| `--transaction-mode` | `-m` | `Migration` (default): one transaction per migration. `Session`: one transaction for the whole run | No |
| `--processor-switches` | `-s` | Processor-specific switches | No |
| `--default-schema-name` | | Default schema for the version table and the migrations | No |
| `--strip[=false]` | | Strip comments from SQL scripts. On by default; `=false` keeps them | No |
| `--allow-breaking-changes` | `-b` | Allow migrations marked as breaking changes | No |
| `--allowDirtyAssemblies` | | Allow version mismatches | No |
| `--start-version` | | Start from version (connectionless only) | No |
| `--no-connection` | | Don't read the version table: treat every migration as not yet applied, or every migration from `--start-version` on. Nothing is executed, so it writes a script without a database. Before 9.0, use it only with `--preview`: without that, the runner still connects and runs the migrations | No |
| `--preview-from-nothing` | | With `--no-connection --preview`, also emit the SQL that creates the version table, as for an empty database. `migrate` only: `rollback`, `migrate down`, `list migrations` and `validate versions` reject it | No |
| `--no-script-transactions` | | Leave the transaction statements out of preview and `--no-connection` scripts (9.0+). See [Transactions in Preview Scripts](../intro/configuration.md#transactions-in-preview-scripts-9-0) | No |
| `--help` | `-h` | Show help | No |

**`up` and `down` options:**
| Option | Short | Description |
|--------|-------|-------------|
| `--target <TARGET_VERSION>` | `-t` | The version to migrate up or down to. For `up` it is optional, and without it every migration is applied |

### Processor and generator selection

A migration runner uses two parts to talk to a database:

- The **processor** wires in the database driver and runs the SQL. `-p` selects it.
- The **generator** produces the SQL for one database engine version, such as `SqlServer2016` or `Oracle12c`. It does not depend on the driver.

By default `-p` is a shorthand that selects both. The generator is the one whose id or alias matches the processor id. For most processors the ids are the same, so you only pass `-p`.

When no generator has the processor's id, for example because the id names a driver, the CLI selects the generator that the processor uses:

| `-p` | Generator selected |
|------|--------------------|
| `Oracle` | `Oracle` |
| `OracleManaged` | `OracleManaged` |
| `Oracle12c` | `Oracle12c` |
| `Oracle12cManaged` | `Oracle12c` |
| `DotConnectOracle` | `Oracle` |
| `DotConnectOracle12c` | `Oracle12c` |

To choose the two parts independently, pass `--generator`. It overrides the default choice, and `-p` still selects the processor:

```bash
dotnet fm migrate -p Oracle12cManaged --generator Oracle12c -c "..." -a "MyApp.dll"
```

Run `dotnet fm list processors` to see the processor ids.

### list Command
Lists migrations and their status, or the available processors.

```bash
# List all migrations, marking the current one and those not applied yet
dotnet fm list migrations -p sqlserver -c "..." -a "MyApp.dll"

# List the processor ids accepted by -p
dotnet fm list processors
```

### rollback Command
Rollback migrations. The connection options go before the subcommand.

```bash
# Rollback the last migration
dotnet fm rollback -p sqlserver -c "..." -a "MyApp.dll"

# Rollback to specific version
dotnet fm rollback -p sqlserver -c "..." -a "MyApp.dll" to 20200701000000

# Rollback by steps
dotnet fm rollback -p sqlserver -c "..." -a "MyApp.dll" by 3

# Rollback all migrations
dotnet fm rollback -p sqlserver -c "..." -a "MyApp.dll" all
```

::: warning
`dotnet fm migrate ... down` without `--target` reverts **all** migrations. To revert to a specific version, pass it: `down --target 20200701000000`. `rollback ... to` and `rollback ... by` fail when their value is missing.
:::

### validate Command
Checks that the applied migrations are in version order, without executing any.

```bash
dotnet fm validate versions -p sqlserver -c "..." -a "MyApp.dll"
```

## Database Providers

### SQL Server
```bash
# SQL Server 2016+
dotnet fm migrate -p sqlserver2016 -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll"

# SQL Server with specific version
dotnet fm migrate -p sqlserver2014 -c "..." -a "MyApp.dll"
```

### PostgreSQL
```bash
# PostgreSQL
dotnet fm migrate -p postgresql -c "Host=localhost;Database=mydb;Username=user;Password=pass" -a "MyApp.dll"

# PostgreSQL with specific version
dotnet fm migrate -p postgresql15_0 -c "..." -a "MyApp.dll"
```

### MySQL
```bash
# MySQL 5.x
dotnet fm migrate -p mysql5 -c "Server=localhost;Database=mydb;Uid=user;Pwd=password;" -a "MyApp.dll"

# MySQL 8.x
dotnet fm migrate -p mysql8 -c "..." -a "MyApp.dll"
```

### SQLite
```bash
dotnet fm migrate -p sqlite -c "Data Source=mydb.db" -a "MyApp.dll"
```

### Oracle
```bash
# Oracle managed driver
dotnet fm migrate -p oraclemanaged -c "Data Source=localhost:1521/xe;User Id=user;Password=pass;" -a "MyApp.dll"
```

`oraclemanaged`, `oracle12cmanaged`, `dotconnectoracle` and `dotconnectoracle12c` need dotnet-fm 9.0 or later.

## Project Integration

### .NET Core Project Setup

**MyApp.csproj**
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net6.0</TargetFramework>
  </PropertyGroup>
  
  <ItemGroup>
    <PackageReference Include="FluentMigrator" Version="3.3.2" />
    <PackageReference Include="FluentMigrator.Runner" Version="3.3.2" />
    <PackageReference Include="FluentMigrator.Runner.SqlServer" Version="3.3.2" />
  </ItemGroup>
  
  <!-- Local tool installation -->
  <ItemGroup>
    <DotNetCliToolReference Include="FluentMigrator.DotNet.Cli" Version="3.3.2" />
  </ItemGroup>
</Project>
```

### Build Script Integration
```bash
#!/bin/bash

# Build the project
dotnet build --configuration Release

# Run migrations
dotnet fm migrate \
  -p sqlserver \
  -c "$CONNECTION_STRING" \
  -a "./bin/Release/net6.0/MyApp.dll"
```

## Advanced Usage Examples

### Environment-Specific Migrations
```bash
# Development environment
dotnet fm migrate -p sqlite -c "Data Source=dev.db" -a "MyApp.dll" --profile Development

# Production environment
dotnet fm migrate -p sqlserver -c "$PROD_CONNECTION_STRING" -a "MyApp.dll" --profile Production
```

### Output SQL Script
```bash
# Generate SQL script without execution
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --preview --output=migration-script.sql
```

### Preview Mode
```bash
# Preview what would be executed
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --preview
```

### Step-by-Step Migration
```bash
# Migrate up to a specific version
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" up --target 20200801120000

# Rollback 1 version
dotnet fm rollback -p sqlserver -c "..." -a "MyApp.dll" by 1
```

### SQL Script Files
```bash
# Load the SQL script files that migrations reference from this directory
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --working-directory "./bin/Release/net6.0/"
```

## CI/CD Integration

### GitHub Actions
```yaml
name: Database Migration

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  migrate:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 6.0.x
        
    - name: Install dotnet-fm
      run: dotnet tool install -g FluentMigrator.DotNet.Cli
      
    - name: Build
      run: dotnet build --configuration Release
      
    - name: Run migrations
      run: |
        dotnet fm migrate \
          -p sqlserver \
          -c "${{ secrets.DATABASE_CONNECTION_STRING }}" \
          -a "./bin/Release/net6.0/MyApp.dll"
```

### GitHub Pull Request Schema Preview
FluentMigrator includes a reusable workflow at
`.github/workflows/migration-preview.yml` that generates SQL previews for the
base and PR refs, computes a schema SQL diff, and posts it as a sticky pull
request comment using the repository-owned .NET action at
`.github/actions/sticky-pr-comment`.

```yaml
name: Migration Preview

on:
  pull_request:
    branches: [ main ]

jobs:
  preview:
    strategy:
      matrix:
        include:
          - processor: postgresql
            connectionStringSecret: POSTGRES_PREVIEW_CONNECTION_STRING
          - processor: mysql8
            connectionStringSecret: MYSQL_PREVIEW_CONNECTION_STRING
          - processor: sqlite
            connectionStringSecret: SQLITE_PREVIEW_CONNECTION_STRING
          - processor: sqlserver2016
            connectionStringSecret: SQLSERVER_PREVIEW_CONNECTION_STRING

    uses: fluentmigrator/fluentmigrator/.github/workflows/migration-preview.yml@main
    with:
      processor: ${{ matrix.processor }}
      migration_project: src/MyApp.Migrations/MyApp.Migrations.csproj
      migration_assembly: src/MyApp.Migrations/bin/Release/net8.0/MyApp.Migrations.dll
      comment_header: fluentmigrator-preview-${{ matrix.processor }}
    secrets:
      connection_string: ${{ secrets[matrix.connectionStringSecret] }}
```

By default each preview reads the database behind `connection_string`, so it shows only the migrations that
database hasn't applied yet. To preview without a database, set `preview_from_nothing: true` (dotnet-fm 9.0+).
The workflow then adds `--no-connection --preview-from-nothing`, so each preview is the full script for an
empty database: the version table, then every migration. The connection string becomes optional:

```yaml
jobs:
  preview:
    uses: fluentmigrator/fluentmigrator/.github/workflows/migration-preview.yml@main
    with:
      processor: postgresql
      migration_project: src/MyApp.Migrations/MyApp.Migrations.csproj
      migration_assembly: src/MyApp.Migrations/bin/Release/net8.0/MyApp.Migrations.dll
      preview_from_nothing: true
```

### Azure DevOps Pipeline
```yaml
trigger:
- main

pool:
  vmImage: 'ubuntu-latest'

variables:
  buildConfiguration: 'Release'

steps:
- task: UseDotNet@2
  inputs:
    version: '6.0.x'

- script: dotnet tool install -g FluentMigrator.DotNet.Cli
  displayName: 'Install dotnet-fm'

- script: dotnet build --configuration $(buildConfiguration)
  displayName: 'Build project'

- script: |
    dotnet fm migrate \
      -p sqlserver \
      -c "$(DatabaseConnectionString)" \
      -a "./bin/$(buildConfiguration)/net6.0/MyApp.dll"
  displayName: 'Run database migrations'
```

### Docker Integration
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /app

# Install dotnet-fm
RUN dotnet tool install -g FluentMigrator.DotNet.Cli
ENV PATH="$PATH:/root/.dotnet/tools"

# Copy and build
COPY . .
RUN dotnet build --configuration Release

# Migration entrypoint
ENTRYPOINT ["dotnet", "fm", "migrate"]
```

**Usage:**
```bash
docker run --rm my-migration-image \
  -p sqlserver \
  -c "Server=db;Database=MyDb;User=sa;Password=MyPass;" \
  -a "./bin/Release/net6.0/MyApp.dll"
```

## Configuration Files

### appsettings.json Integration
While `dotnet-fm` doesn't directly read configuration files, you can use environment variables:

```bash
# Load from environment
export CONNECTION_STRING="Server=.;Database=MyDb;Integrated Security=true"
dotnet fm migrate -p sqlserver -c "$CONNECTION_STRING" -a "MyApp.dll"
```

### Custom Scripts
```bash
#!/bin/bash
# migrate.sh - Custom migration script

set -e

PROVIDER="sqlserver"
ASSEMBLY="./bin/Release/net6.0/MyApp.dll"

# Load connection string from config
CONNECTION_STRING=$(dotnet run --project ./ConfigReader/ -- --connectionString)

echo "Running migrations with provider: $PROVIDER"
echo "Assembly: $ASSEMBLY"

dotnet fm migrate -p "$PROVIDER" -c "$CONNECTION_STRING" -a "$ASSEMBLY" "$@"

echo "Migration completed successfully!"
```

## Troubleshooting

### Version Compatibility Issues
```bash
# Allow loading assemblies with different .NET versions
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --allowDirtyAssemblies
```

### Assembly Loading Problems
Keep the migration assembly in the same directory as its dependencies, for example by publishing to one directory first. See [Missing Dependencies](#missing-dependencies). `--working-directory` does not affect assembly loading: it only sets where SQL script files are loaded from.

### Connection Testing
```bash
# Connect and check the order of the applied migrations
dotnet fm validate versions -p sqlserver -c "..." -a "MyApp.dll"
```

### Verbose Output
```bash
# Enable detailed logging (if supported by specific version)
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --verbose
```

## Common Issues

### `FileLoadException`
If you encounter version conflicts:
```bash
# Use allowDirtyAssemblies flag
dotnet fm migrate --allowDirtyAssemblies -p sqlserver -c "..." -a "MyApp.dll"
```

### Missing Dependencies
Ensure all dependencies are in the same directory:
```bash
# Publish to single directory first
dotnet publish --configuration Release --output ./publish
dotnet fm migrate -p sqlserver -c "..." -a "./publish/MyApp.dll"
```

### Target Framework Mismatches
Use the correct .NET version:
```bash
# Check your target framework
dotnet --info
# Ensure dotnet-fm tool matches your project's target framework
```

## Best Practices

### ✅ Do
- Use global tool installation for consistent CLI experience
- Include dotnet-fm in your CI/CD pipelines
- Test migrations with `--preview` flag first
- Use environment variables for sensitive connection strings
- Pass `--working-directory` when migrations load SQL script files by relative path

### ❌ Don't
- Hardcode sensitive information in command lines
- Skip testing migrations in staging environments
- Ignore tool version compatibility
- Mix local and global tool installations without purpose

## Migration from Other Tools

### From Migrate.exe
```bash
# Old: Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll"
# New: 
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll"
```

### From In-Process Runner
Consider keeping both approaches - use `dotnet-fm` for deployment scripts and in-process for application integration.