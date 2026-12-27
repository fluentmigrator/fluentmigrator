# Configuration

FluentMigrator provides extensive configuration options to customize the migration runner behavior, database connections, naming conventions, and more. This guide covers all configuration aspects across different runner types.

## Core Configuration Concepts

### Service Registration

FluentMigrator uses .NET dependency injection for configuration:

<<< @/examples/configuration/ServiceRegistration.cs#ServiceRegistration

### Runner Configuration Builder

The `ConfigureRunner` method provides a fluent interface for all configuration options:

<<< @/examples/configuration/RunnerBuilder.cs#RunnerBuilder

## Database Provider Configuration

### Single Provider Setup

<<< @/examples/configuration/RunnerBuilder.cs#SingleProvider

### Available Database Providers

| Provider            | Method               | Package Required                                 |
|---------------------|----------------------|--------------------------------------------------|
| SQL Server          | `.AddSqlServerXXX()` | FluentMigrator.Runner.SqlServer                  |
| PostgreSQL          | `.AddPostgresXXX()`  | FluentMigrator.Runner.Postgres                   |
| MySQL               | `.AddMySqlXXX()`     | FluentMigrator.Runner.MySql                      |
| SQLite              | `.AddSQLite()`       | FluentMigrator.Runner.SQLite                     |
| Oracle              | `.AddOracleXXX()`    | FluentMigrator.Runner.Oracle                     |
| Firebird            | `.AddFirebird()`     | FluentMigrator.Runner.Firebird                   |
| IBM DB2             | `.AddDb2()`          | FluentMigrator.Runner.Db2                        |
| SAP HANA (.NET 8)   | `.AddHana8()`        | FluentMigrator.Runner.Hana + Sap.Data.Hana.Net.v8.0  |
| SAP HANA (.NET 10)  | `.AddHana10()`       | FluentMigrator.Runner.Hana + Sap.Data.Hana.Net.v10.0 |
| Snowflake           | `.AddSnowflake()`    | FluentMigrator.Runner.Snowflake                  |
| Redshift            | `.AddRedshift()`     | FluentMigrator.Runner.Redshift                   |

## Assembly Scanning Configuration

### Single Assembly

<<< @/examples/configuration/AssemblyScanning.cs#SingleAssembly

### Multiple Assemblies

<<< @/examples/configuration/AssemblyScanning.cs#MultipleAssemblies

### Specific Types

`.For.All()` finds everything in the assembly. To choose what to look for, chain these instead:

<<< @/examples/configuration/AssemblyScanning.cs#SpecificTypes

Only `.For.All()` finds [maintenance migrations](../migration-types/maintenance.md).

### Assembly Scanning

<<< @/examples/configuration/AssemblyScanning.cs#MigrationsOnly

To load only the migrations from one namespace, add a filter to the services:

<<< @/examples/configuration/AssemblyScanning.cs#NamespaceFilter

## Global Processor Options

### Basic Processor Configuration

<<< @/examples/configuration/ProcessorOptions.cs#ProcessorOptions

### Available Processor Options

| Option               | Type        | Description                                                                           | Default                                   |
|----------------------|-------------|---------------------------------------------------------------------------------------|-------------------------------------------|
| `Timeout`            | `TimeSpan?` | Command execution timeout                                                             | The database driver's, 30 seconds in most |
| `ProviderSwitches`   | `string`    | [Provider-specific switches](#provider-switches)                                      | None                                      |
| `ConnectionString`   | `string`    | Database connection string. `WithGlobalConnectionString` sets it too                  | None                                      |
| `PreviewOnly`        | `bool`      | Generate SQL without execution                                                        | `false`                                   |
| `StripComments`      | `bool`      | Remove comments from SQL that has batches: `GO` (SQL Server, SQLite), `;` (Snowflake) | `false`                                   |
| `ScriptTransactions` | `bool`      | Write transaction statements into [scripts](#transactions-in-preview-scripts-9-0)     | `true`                                    |

### Provider Switches

Three providers have a switch. It decides which names FluentMigrator quotes in its SQL:

| Provider   | Switch                   | Without it    | With it                                                              |
|------------|--------------------------|---------------|----------------------------------------------------------------------|
| PostgreSQL | `Force Quote=false`      | Every name    | Only keywords, so PostgreSQL stores the other names in lower case    |
| Firebird   | `Force Quote=true`       | Only keywords | Every name, so Firebird keeps upper and lower case as you wrote them |
| Oracle     | `QuotedIdentifiers=true` | Only keywords | Every name, so Oracle keeps upper and lower case as you wrote them   |

<<< @/examples/configuration/ProcessorOptions.cs#ProviderSwitches

On the command line, use `--processor-switches` (dotnet-fm), `--providerswitches` (Migrate.exe) or `ProviderSwitches` (MSBuild task).

FluentMigrator ignores all other switches, without a warning. Options of the database driver, such as `TrustServerCertificate`, belong in the connection string.

## Version Table Configuration

### Default Version Table

FluentMigrator automatically creates a `VersionInfo` table to track applied migrations.

### Custom Version Table

By implementing the `IVersionTableMetaData` interface you can change the defaults for the VersionInfo table
(custom table name, specific schema...).
The interface exposes these properties:

| Property              | Default value   | Description                                                                            |
|-----------------------|-----------------|----------------------------------------------------------------------------------------|
| SchemaName            | (empty)         | The schema where the version table is stored                                           |
| TableName             | `"VersionInfo"` | The table where the version information is stored                                      |
| ColumnName            | `"Version"`     | The name of the column where each migration version number is stored                   |
| DescriptionColumnName | `"Description"` | The name of the column where each migration description is stored                      |
| AppliedOnColumnName   | `"AppliedOn"`   | The name of the column where the datetime of when each migration was applied is stored |
| UniqueIndexName       | `"UC_Version"`  | The name of the unique index on the version column, or of the primary key              |
| CreateWithPrimaryKey  | `false`         | Whether to create the version table with a primary key                                 |
| OwnsSchema            | `true`          | Whether to create/delete the schema at the same time the table is created              |

Create a new public class that implements the `IVersionTableMetaData` interface
and decorate it with the `[VersionTableMetaDataAttribute]`.

<<< @/examples/configuration/VersionTable.cs#CustomVersionTable

Then use it in the runner configuration:

<<< @/examples/configuration/VersionTable.cs#UseCustomVersionTable

### Custom Version Table based on DefaultVersionTableMetaData

You can also inherit from `DefaultVersionTableMetaData` to override only specific properties, but will need to add
a constructor to call the base class and register it differently, as shown below.
`ScanIn(...).For.All()` finds a custom version table in the assembly by itself, so then you don't have to register it.

<<< @/examples/configuration/InheritedVersionTable.cs#InheritedVersionTable

<<< @/examples/configuration/InheritedVersionTable.cs#UseInheritedVersionTable

## Naming Conventions and Convention Sets

### Default Naming Conventions

FluentMigrator uses these default naming patterns:

- **Primary Key**: `PK_<TableName>`
- **Foreign Key**: `FK_<TableName>_<ColumnName>_<ReferencedTable>_<ReferencedColumn>`
- **Index**: `IX_<TableName>_<ColumnName>`, also for `Unique()` on a column
- **Unique Constraint**: `UC_<TableName>_<ColumnName>`
- **Check Constraint**: `CK_<TableName>_<ColumnName>`

With more than one column, all the column names are in the name, in the order of the migration.

### Custom Naming Convention

FluentMigrator supports changing naming conventions for:

 * Columns
 * Constraints, including CHECK constraint names
 * Indexes
 * Sequences
 * Schemas
 * Auto Names
 * Root Paths

While FluentMigrator comes with reasonable naming conventions, some organizations may have strict standards. In such cases, overriding FluentMigrator's opinion may be desirable.

#### High-Level Tasks

1. Implement the `IConventionSet` interface (example: see below)
2. Register it as a singleton. `ScanIn(...).For.All()` finds it in the assembly by itself, so then you don't have to

<<< @/examples/configuration/ConventionSet.cs#RegisterConventionSet

Example `IConventionSet` implementation, with a shorter name for foreign keys:

<<< @/examples/configuration/ConventionSet.cs#ConventionSet

#### Use lower-case CHECK constraint names

To generate names such as `ck_items_quantity` for PostgreSQL, implement
`ICheckConstraintConvention`. Preserve explicit names and use the columns in migration order. `YourConventionSet` above uses this one:

<<< @/examples/configuration/ConventionSet.cs#LowerCaseCheckName

### Override Default Names

<<< @/examples/configuration/NamedConstraints.cs#NamedConstraints

## Logging Configuration

### Console Logging

<<< @/examples/configuration/Logging.cs#ConsoleLogging

### File Logging with Serilog

<!-- no-compile: needs the Serilog.Extensions.Logging.File package -->
```csharp
// Install: Serilog.Extensions.Logging.File. It adds the date: logs/migrations-20241210.log
services.AddLogging(lb => lb.AddFile("logs/migrations.log"));
```

### Custom Logging Provider

<<< @/examples/configuration/Logging.cs#LoggingProviders

### Structured Logging

<!-- no-compile: needs the Serilog packages -->
```csharp
// Install: Serilog.Extensions.Logging, Serilog.Sinks.Console, Serilog.Sinks.File
var logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/migrations.log")
    .CreateLogger();

services.AddLogging(lb => lb.AddSerilog(logger));
```

## Environment-Specific Configuration

### Configuration by Environment

<<< @/examples/configuration/EnvironmentSettings.cs#ConnectionStringByEnvironment

### appsettings.json Configuration

```json
{
  "ConnectionStrings": {
    "Development": "Server=.;Database=MyApp_Dev;Integrated Security=true",
    "Staging": "Server=staging;Database=MyApp_Staging;User Id=user;Password=pass",
    "Production": "Server=prod;Database=MyApp;User Id=produser;Password=prodpass"
  },
  "FluentMigrator": {
    "Timeout": "00:05:00",
    "StripComments": true
  }
}
```

<<< @/examples/configuration/EnvironmentSettings.cs#OptionsFromConfiguration

## Transaction Configuration

### Transaction Mode

A run uses one transaction per migration by default. With transaction per session, the whole run is one transaction: if any migration fails, all of them are rolled back. On some databases, changes made before the failure stay: see [What a Failed Migration Leaves Behind](#what-a-failed-migration-leaves-behind).

<<< @/examples/configuration/TransactionPerSession.cs#TransactionPerSession

On the command line, use `-m Session` (dotnet-fm), `--transaction-per-session` or `--tps` (Migrate.exe), or `TransactionPerSession="true"` (MSBuild task).

### Per-Migration Transaction Behavior

A migration marked `TransactionBehavior.None` doesn't open a transaction of its own; the run's mode decides the rest. With transaction per migration, it runs without a transaction. With transaction per session, it runs inside the session's transaction, like every other migration, maintenance migrations included.

<<< @/examples/configuration/SnapshotIsolation.cs#SnapshotIsolation

A statement that a database refuses to run in a transaction (PostgreSQL's `CREATE INDEX CONCURRENTLY`, SQL Server's `ALTER DATABASE`, SQLite's `VACUUM`) needs `TransactionBehavior.None` and a run with transaction per migration. In a session run it fails, and the whole session rolls back. To keep the rest of your migrations per session, run that migration in a separate invocation.

### What a Failed Migration Leaves Behind

When a migration fails, the runner rolls back its transaction or, with transaction per session, the whole session's. What that undoes depends on the database:

| Database | After a failure |
|---|---|
| SQL Server, PostgreSQL, Redshift, SQLite, DB2 for Linux, Unix and Windows | Schema and data changes are rolled back. On Redshift, `TRUNCATE` commits the transaction, so it stays, along with the changes before it |
| MySQL, MariaDB, Oracle, Snowflake, SAP HANA | Each schema change commits the transaction, so it stays, along with the data changes before it |
| Firebird | By default, FluentMigrator commits after every statement, and after an `Execute.WithConnection` callback that returns without an error. Whatever it committed before the failure stays. See [Firebird](../providers/others.md#firebird) |

On any database, nothing is rolled back for a migration that runs without a transaction, which is `TransactionBehavior.None` with transaction per migration.

A failed migration isn't recorded in the version table, so the next run starts it again from its first statement. If changes stayed, that can fail, for example because a table already exists. Undo those changes before you run the migration again. On databases that keep them, one schema change per migration leaves the least to undo.

### Transactions in Preview Scripts (9.0+)

A preview (`--preview`) or connectionless (`--no-connection`) run executes nothing, so it writes its transactions into the script instead. Each migration and the row it adds to the version table go between the database's begin and commit statements; with transaction per session, the whole script does. A migration with `TransactionBehavior.None` stays outside any transaction with transaction per migration. With transaction per session it is inside the session's transaction, in the script as in a live run. A connected run writes the same statements to its output file, header included. Its console output leaves out the header's comments, which are advice on running the script.

In a connected run, FluentMigrator logs these comments at `Debug` in the `FluentMigrator.Runner.ScriptHeader` category (event 1005). Application logs at `Information` still show the SQL. `AddFluentMigratorCore()` includes the comments in both the file and text writer providers when the processor logger accepts `Information`. At a minimum level of `Warning`, neither the SQL nor the comments appear in either output. If you set up logging separately, add `builder.AddFilter<LogFileFluentMigratorLoggerProvider>(RunnerEventIds.ScriptHeaderCategory, LogLevel.Debug)` to your logging configuration to keep the comments in the file. For a text writer, use `SqlScriptFluentMigratorLoggerProvider` in the filter.

| Database | What the script contains |
|---|---|
| SQL Server | `SET XACT_ABORT ON;` once, then `BEGIN TRANSACTION;` … `COMMIT TRANSACTION;` |
| PostgreSQL, Redshift | `BEGIN;` … `COMMIT;` |
| SQLite | `BEGIN TRANSACTION;` … `COMMIT;` |
| MySQL, Oracle, Snowflake, SAP HANA | No blocks, because DDL commits on its own there. A comment before the first migration says so |
| Firebird, DB2 | No transaction statements yet. A comment before the first migration says so, and that an error partway can leave the earlier statements in place |
| A provider from outside FluentMigrator | Whatever its SQL generator supplies through `IScriptGenerator`. Without that interface, the script has no transaction statements, and a comment says why |

A script has nothing that catches an error and rolls back, so run it with a client that stops at the first error: `sqlcmd -b` for SQL Server (SSMS goes on with the next batch, outside any transaction), `psql -v ON_ERROR_STOP=1` for PostgreSQL, and `sqlite3 -bail` for SQLite, which keeps a transaction open after most errors, so a later `COMMIT` would commit the rest. A comment before the first migration names the setting, also when no migration in the script runs in a transaction.

To get scripts without transaction statements or these comments, as before 9.0, use `--no-script-transactions` (dotnet-fm), `--noScriptTransactions` (Migrate.exe), `NoScriptTransactions="true"` (MSBuild task), or in code:

<<< @/examples/configuration/ProcessorOptions.cs#ScriptTransactions

## Preview and Output Configuration

### Preview Mode (SQL Generation Only)

<<< @/examples/configuration/ProcessorOptions.cs#PreviewOnly

### SQL Output to File

For console and dotnet-fm runners. These commands also run the migrations, unless you add `--preview`:

```bash
# Console runner
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --output --outputFileName "migration.sql"

# dotnet-fm runner
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --output=migration.sql
```

## Advanced Configuration Scenarios

### Multiple Database Support

A runner's connection string can't be changed. To migrate one database per tenant, build a service provider for each:

<<< @/examples/configuration/TenantMigrationRunner.cs#TenantMigrationRunner

### Conditional Configuration

<<< @/examples/configuration/ConditionalConfiguration.cs#ConditionalConfiguration

## Configuration Validation

### Validate Configuration at Startup

<<< @/examples/configuration/StartupCheck.cs#StartupCheck

`IVersionLoader` creates the version table if the database doesn't have one yet.

### Configuration Health Checks

Install the `Microsoft.Extensions.Diagnostics.HealthChecks` package:

<<< @/examples/configuration/HealthCheck.cs#HealthCheck

Then register the health check:

<<< @/examples/configuration/HealthCheck.cs#RegisterHealthCheck

## Best Practices

### ✅ Recommended Practices

- **Environment-specific configuration**: Use different settings for dev/staging/production
- **Connection string security**: Store sensitive connection strings securely (Azure Key Vault, etc.)
- **Timeout configuration**: Set appropriate timeouts based on your migration complexity
- **Logging configuration**: Enable appropriate logging for troubleshooting
- **Transaction behavior**: Use transactions unless you have specific requirements
- **Version table customization**: Use custom version tables for schema organization

### ❌ Avoid These Patterns

- **Hardcoded connection strings**: Always use configuration providers
- **Excessive timeout values**: Don't set extremely high timeouts without good reason
- **Ignoring transaction behavior**: Understand when transactions are and aren't used
- **Missing error handling**: Always handle configuration errors gracefully
- **Provider switches without documentation**: Document any custom provider switches

## Troubleshooting Configuration Issues

### Common Configuration Problems

**Issue**: `ProcessorFactoryNotFoundException: No migration processor registered`
- **Solution**: Ensure you've called the appropriate provider method (`.AddSqlServer()`, etc.)

**Issue**: `ProcessorFactoryNotFoundException: More than one processor registered, but no processor id given`
- **Solution**: Register one provider, or choose one with `services.Configure<SelectingProcessorAccessorOptions>(opt => opt.ProcessorId = ProcessorIdConstants.Postgres)`

**Issue**: `MissingMigrationsException: No migrations found`
- **Solution**: Check the assembly in `ScanIn` and the namespace filter. Migrations are public classes with a `[Migration]` attribute

**Issue**: `UndeterminableConnectionException: Failed to establish database connection`
- **Solution**: Check the connection string, and whether you can reach the server. The rest of the message has the driver's error. `Timeout` is only for commands, so set the time to wait for a connection in the connection string

**Issue**: `CREATE TABLE permission denied` (SQL Server) or `permission denied for schema public` (PostgreSQL)
- **Solution**: Ensure the database user has DDL permissions. FluentMigrator needs them for its version table too

**Issue**: The run succeeds, but the database doesn't change
- **Solution**: Check the connection string. Without one, or with `PreviewOnly`, FluentMigrator generates the SQL and doesn't execute it

### Configuration Debugging

To see each SQL statement and how long it took, turn that on for the FluentMigrator console. Other logging providers get the SQL at the `Information` level, so a lower level doesn't show more.

<<< @/examples/configuration/Logging.cs#ShowSql

## See Also

- [Installation](./installation.md) - Package installation and setup
- [Quick Start](./quick-start.md) - Basic migration runner usage
- [In-Process Runner](../runners/in-process.md) - Detailed in-process runner setup
- [Database Providers](../providers/sql-server.md) - Provider-specific configuration
- [Best Practices](../advanced/best-practices.md) - Migration best practices
