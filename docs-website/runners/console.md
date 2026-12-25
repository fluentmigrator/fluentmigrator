# Console Migration Runner (Migrate.exe)

The console migration runner is a standalone executable that works with .NET Framework applications and can be used in build scripts and deployment automation.

## Installation

### Via Package Manager Console
```powershell
Install-Package FluentMigrator.Console
```

### Via NuGet CLI
```bash
nuget install FluentMigrator.Console -ExcludeVersion
```

## Location and Platform Support

After installation, find the tool at:
```
FluentMigrator[.version]/tools/<target-framework>/[platform/]Migrate.exe
```

### Available Platforms

| Target Framework | Platform | Path                          |
|------------------|----------|-------------------------------|
| net48            | x86      | `tools/net48/x86/Migrate.exe` |
| net48            | x64      | `tools/net48/x64/Migrate.exe` |
| net48            | AnyCPU   | `tools/net48/any/Migrate.exe` |

::: warning Platform Compatibility
Choose the correct target framework that matches your migration assembly. Otherwise, the tool might not be able to load your assembly.
:::

::: tip Cross-Platform
On non-Windows platforms, you need to install and use Mono to run the console tool.
:::

## Command Line Configuration

The console runner provides extensive command-line options for configuration. For detailed configuration concepts and advanced scenarios, see the [Configuration Guide](/intro/configuration.md).

### Basic Usage

### Migrate Up (Latest)
```bash
Migrate.exe --provider sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll"
```

### Migrate to Specific Version
```bash
Migrate.exe --provider sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll" --version 20200801120000
```

### Rollback Migrations
```bash
# Roll back the last migration
Migrate.exe --provider sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll" --task rollback

# Roll back to a specific version
Migrate.exe --provider sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll" --task rollback:toversion --version 20200701000000

# Roll back all migrations
Migrate.exe --provider sqlserver -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll" --task rollback:all
```

::: warning
`--task migrate:down` without `--version` reverts **all** migrations.
:::

## Command Line Parameters

Option names are not case-sensitive, and each can start with `--`, `-` or `/`. Options that require a value accept it after a space, `=` or `:`. `--include-untagged`, whose value is optional, takes it only after `=` or `:`: in `--include-untagged mi-` the `mi-` is ignored, and both kinds of untagged items run. Unknown options are ignored without an error, so check the spelling when an option seems to have no effect.

::: warning `-p` and `-t`
`-p` is short for `--preview`, not for the provider, and `-t` is short for `--task`, not for `--tag`. `Migrate.exe -p sqlserver ...` runs a preview with no provider and fails with "Please enter the kind of database you are migrating against".
:::

### Required Parameters

| Parameter            | Aliases                  | Description                | Example                          |
|----------------------|--------------------------|----------------------------|----------------------------------|
| `--provider`         | `--dbType`, `--db`       | Database provider          | `sqlserver`, `postgresql`, `mysql` |
| `--connectionString` | `--connection`, `--conn`, `-c` | Database connection string, or the name of one | `"Server=.;Database=MyDb;..."`   |
| `--assembly`         | `--target`, `-a`         | Path to migration assembly | `"MyApp.dll"`                    |

### Optional Parameters

| Parameter                | Aliases | Description                           | Default         |
|--------------------------|---------|---------------------------------------|-----------------|
| `--task`                 | `-t`    | `migrate` (same as `migrate:up`), `migrate:up`, `migrate:down`, `rollback`, `rollback:toversion`, `rollback:all`, `validateversionorder` or `listmigrations` | `migrate` |
| `--version`              |         | Target version for `migrate`, `migrate:up`, `migrate:down` and `rollback:toversion`, which requires it. With `migrate`, `0` means all migrations | `0` |
| `--steps`                |         | Number of migrations to roll back with `--task rollback` | `1` |
| `--profile`              |         | Profile to execute                    | None            |
| `--tag`                  |         | Filter migrations by tag. Repeat it for several tags | None |
| `--include-untagged`     |         | With `--tag`, which untagged items also run. `--include-untagged` turns on both kinds, `--include-untagged:ma` turns on maintenance migrations, and `--include-untagged:mi-` turns off migrations | Untagged migrations only |
| `--namespace`            | `--ns`  | Only run migrations in this namespace | All             |
| `--nested`               |         | With `--namespace`, also run migrations in nested namespaces | `false` |
| `--output`               | `--out`, `-o` | Output generated SQL to file    | None            |
| `--outputFilename`       | `--outfile`, `--of` | Name of output file       | `<assembly name>.sql` |
| `--outputSemicolonDelimiter` | `--osd` | End each command in the output file with a semicolon | `false` |
| `--preview`              | `-p`    | Preview SQL without execution         | `false`         |
| `--verbose`              |         | Show the SQL statements and execution times. Needs a value: `--verbose true` | `false` |
| `--noConnection`         |         | Don't read the version table: treat every migration as not yet applied, or every migration from `--startVersion` on. Nothing is executed, so it writes a script without a database. Before 9.0, use it only with `--preview`: without that, the runner still connects and runs the migrations | `false` |
| `--previewFromNothing`   |         | With `--noConnection --preview`, also emit the version table SQL, as for an empty database | `false` |
| `--noScriptTransactions` |         | Leave the transaction statements out of preview and `--noConnection` scripts (9.0+). See [Transactions in Preview Scripts](../intro/configuration.md#transactions-in-preview-scripts-9-0) | `false` |
| `--startVersion`         |         | Start from version (connectionless only) | `0`          |
| `--workingdirectory`     | `--wd`  | Directory to load the SQL script files that migrations reference from | Current |
| `--timeout`              |         | Command timeout in seconds            | The driver's default (30 for SQL Server) |
| `--transaction-per-session` | `--tps` | Run all migrations in one transaction | `false`      |
| `--providerswitches`     |         | Provider-specific switches            | None            |
| `--default-schema-name`  |         | Default schema for the version table and the migrations | None |
| `--strip`                | `--strip-comments` | Strip comments from SQL scripts. `--strip-` turns it off | `true` |
| `--allow-breaking-changes` | `--abc` | Allow migrations marked as breaking changes | `false` |
| `--connectionStringConfigPath` | `--configPath` | Path of the `machine.config` that holds the named connection string | The running CLR's |
| `--help`                 | `-h`, `-?` | Show help                          |                 |

## Configuration Options

### Database Provider Configuration

The console runner supports all FluentMigrator database providers through command-line switches. See the [Configuration Guide](/intro/configuration.md#database-provider-configuration) for comprehensive provider setup.

### Database Providers

### SQL Server
```bash
# SQL Server 2016+
Migrate.exe --provider sqlserver2016 -c "Server=.;Database=MyDb;Integrated Security=true" -a "MyApp.dll"

# Older SQL Server versions
Migrate.exe --provider sqlserver2008 -c "..." -a "MyApp.dll"
```

### PostgreSQL
```bash
Migrate.exe --provider postgresql -c "Host=localhost;Database=mydb;Username=user;Password=pass" -a "MyApp.dll"
```

### MySQL
```bash
Migrate.exe --provider mysql5 -c "Server=localhost;Database=mydb;Uid=user;Pwd=password;" -a "MyApp.dll"
```

### SQLite
```bash
Migrate.exe --provider sqlite -c "Data Source=mydb.db" -a "MyApp.dll"
```

### Oracle
```bash
Migrate.exe --provider oracle -c "Data Source=localhost:1521/xe;User Id=user;Password=pass;" -a "MyApp.dll"
```

`oraclemanaged`, `oracle12cmanaged`, `dotconnectoracle` and `dotconnectoracle12c` need Migrate.exe 9.0 or later.

## Advanced Usage Examples

### Output SQL Without Execution
```bash
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --preview --output --outputFilename "migration-script.sql"
```

### Execute Specific Profile
```bash
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --profile Development
```

### Filter by Tags
```bash
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --tag Production
```

### Preview Changes
```bash
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --preview
```

### Roll Back a Number of Migrations
```bash
# Roll back the last 2 migrations
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --task rollback --steps 2
```

`--steps` applies only to `--task rollback`. To migrate up part of the way, give a target version with `--version`.

### Custom Working Directory
```bash
# Load the SQL script files that migrations reference from C:\MyProject
Migrate.exe --provider sqlserver -c "..." -a "bin\Debug\MyApp.dll" --workingDirectory "C:\MyProject"
```

## Batch Scripts

### Windows Batch File
```batch
@echo off
set PROVIDER=sqlserver
set CONNECTION_STRING=Server=.;Database=MyDb;Integrated Security=true
set ASSEMBLY=MyApp.dll

echo Running FluentMigrator migrations...
Migrate.exe --provider %PROVIDER% -c "%CONNECTION_STRING%" -a "%ASSEMBLY%"

if %ERRORLEVEL% neq 0 (
    echo Migration failed with error code %ERRORLEVEL%
    exit /b %ERRORLEVEL%
)

echo Migrations completed successfully!
```

### PowerShell Script
```powershell
$provider = "sqlserver"
$connectionString = "Server=.;Database=MyDb;Integrated Security=true"
$assembly = "MyApp.dll"

Write-Host "Running FluentMigrator migrations..." -ForegroundColor Green

& .\tools\net48\Migrate.exe --provider $provider -c $connectionString -a $assembly

if ($LASTEXITCODE -ne 0) {
    Write-Host "Migration failed with exit code $LASTEXITCODE" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host "Migrations completed successfully!" -ForegroundColor Green
```

## CI/CD Integration

### Azure DevOps Pipeline
```yaml
- task: PowerShell@2
  displayName: 'Run Database Migrations'
  inputs:
    targetType: 'inline'
    script: |
      $migratePath = "$(Build.SourcesDirectory)\packages\FluentMigrator.Console\tools\net48\Migrate.exe"
      $connectionString = "$(DatabaseConnectionString)"
      $assembly = "$(Build.ArtifactStagingDirectory)\MyApp.dll"

      & $migratePath --provider sqlserver -c $connectionString -a $assembly

      if ($LASTEXITCODE -ne 0) {
        throw "Migration failed with exit code $LASTEXITCODE"
      }
```

### Jenkins Pipeline
```groovy
stage('Database Migration') {
    steps {
        bat """
            tools\\net48\\Migrate.exe ^
            --provider sqlserver ^
            -c "${DATABASE_CONNECTION_STRING}" ^
            -a "bin\\Release\\MyApp.dll"
        """
    }
}
```

## Troubleshooting

### Common Issues

**Assembly Loading Errors**
```
Could not load file or assembly 'MyApp'
```
- Ensure all dependencies are in the same directory as your assembly
- Use the correct target framework version of Migrate.exe
- Check that the assembly path is correct

**Database Connection Errors**
```
Unable to connect to database
```
- Verify the connection string is correct
- Ensure the database server is accessible
- Check database user permissions

**No Migrations Found**
```
No migrations found
```
- Verify migrations are public classes
- Ensure migrations inherit from `Migration`
- Check that migrations have the `[Migration]` attribute

### Verbose Logging
```bash
# Enable verbose output for debugging
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --verbose true
```

### Dry Run Testing
```bash
# Test without making changes
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --preview
```

## Best Practices

### ✅ Do
- Use absolute paths for assemblies in automated scripts
- Test migration scripts in a staging environment first
- Include error handling in your deployment scripts
- Use specific database provider versions when possible
- Keep migration assemblies and their dependencies together

### ❌ Don't
- Hardcode sensitive connection strings in scripts
- Run migrations without testing the rollback
- Mix target framework versions
- Ignore exit codes in automated deployments

## Migration to Modern Alternatives

::: tip Consider Upgrading
For new projects, consider using:
- [In-Process Runner](./in-process) for better integration
- [dotnet-fm CLI](./dotnet-fm) for .NET Core/.NET 5+ projects

The console runner is primarily maintained for legacy .NET Framework applications.
:::
