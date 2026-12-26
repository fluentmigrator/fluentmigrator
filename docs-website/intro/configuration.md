# Configuration

FluentMigrator provides extensive configuration options to customize the migration runner behavior, database connections, naming conventions, and more. This guide covers all configuration aspects across different runner types.

## Core Configuration Concepts

### Service Registration

FluentMigrator uses .NET dependency injection for configuration:

```csharp
services.AddFluentMigratorCore()
    .ConfigureRunner(rb => rb
        // Runner configuration here
    )
    .AddLogging(lb => lb.AddFluentMigratorConsole());
```

### Runner Configuration Builder

The `ConfigureRunner` method provides a fluent interface for all configuration options:

```csharp
.ConfigureRunner(rb => rb
    .AddSqlServer()                                   // Database provider
    .WithGlobalConnectionString(connectionString)     // Connection string
    .ScanIn(typeof(MyMigration).Assembly).For.All()   // Assembly scanning
    .WithVersionTable(new CustomVersionTable())       // Version table
    .ConfigureGlobalProcessorOptions(opts => { ... }) // Processor options
)
```

## Database Provider Configuration

### Single Provider Setup

```csharp
.ConfigureRunner(rb => rb
    .AddSqlServer()
    .WithGlobalConnectionString("Server=.;Database=MyDb;Integrated Security=true")
    .ScanIn(typeof(MyMigration).Assembly).For.All())
```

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

```csharp
.ScanIn(typeof(MyMigration).Assembly).For.All()
```

### Multiple Assemblies

```csharp
.ScanIn(typeof(Migration1).Assembly, typeof(Migration2).Assembly).For.All()
```

### Specific Types

`.For.All()` finds everything in the assembly. To choose what to look for, chain these instead:

```csharp
.ScanIn(Assembly.GetExecutingAssembly())
    .For.Migrations()              // Migrations and profiles
    .For.VersionTableMetaData()    // A custom version table
    .For.ConventionSet()           // A custom convention set
    .For.EmbeddedResources()       // Scripts for Execute.EmbeddedScript
```

Only `.For.All()` finds [maintenance migrations](../migration-types/maintenance.md).

### Assembly Scanning

```csharp
.WithMigrationsIn(Assembly.GetExecutingAssembly())
```

To load only the migrations from one namespace, add a filter to the services:

```csharp
services.Configure<TypeFilterOptions>(opt =>
{
    opt.Namespace = "SpecificNamespace";
    opt.NestedNamespaces = true; // Also the namespaces below it
});
```

## Global Processor Options

### Basic Processor Configuration

```csharp
.ConfigureGlobalProcessorOptions(opt => {
    opt.Timeout = TimeSpan.FromMinutes(5);
    opt.ProviderSwitches = "ForceQuote=false";
    opt.ConnectionString = connectionString;
})
```

### Available Processor Options

| Option             | Type       | Description                    | Default     |
|--------------------|------------|--------------------------------|-------------|
| `Timeout`          | `TimeSpan` | Command execution timeout      | 30 seconds  |
| `ProviderSwitches` | `string`   | Provider-specific switches     | Empty       |
| `ConnectionString` | `string`   | Database connection string     | From runner |
| `PreviewOnly`      | `bool`     | Generate SQL without execution | `false`     |
| `StripComments`    | `bool`     | Remove comments from SQL       | `false`     |

### Provider Switches

#### SQL Server Switches
```csharp
opt.ProviderSwitches = "ForceQuote=true;TrustServerCertificate=true";
```

#### PostgreSQL Switches
```csharp
opt.ProviderSwitches = "Force Quote=true;CommandTimeout=60";
```

#### MySQL Switches
```csharp
opt.ProviderSwitches = "MySqlVersion=5.7.17";
```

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
| UniqueIndexName       | `"UC_Version"`  | The name of the unique constraint for the version column                               |
| CreateWithPrimaryKey  | `false`         | Whether to create the version table with a primary key                                 |
| OwnsSchema            | `true`          | Whether to create/delete the schema at the same time the table is created              |

Create a new public class that implements the `IVersionTableMetaData` interface
and decorate it with the `[VersionTableMetaDataAttribute]`.

```csharp
[VersionTableMetaData]
public class CustomVersionTable : IVersionTableMetaData
{
    public bool OwnsSchema => true;
    public string SchemaName => null;
    public string TableName => "CustomVersionInfo";
    public string ColumnName => "Version";
    public string DescriptionColumnName => "Description";
    public string UniqueIndexName => "UC_Version";
    public string AppliedOnColumnName => "AppliedOn";
    public bool CreateWithPrimaryKey => false;
}

// ... and use it in the runner configuration:
services.ConfigureRunner(rb => rb.WithVersionTable(new CustomVersionTable()));
```
### Custom Version Table based on DefaultVersionTableMetaData

You can also inherit from `DefaultVersionTableMetaData` to override only specific properties, but will need to add
a constructor to call the base class and register it differently, as shown below:

```csharp
[VersionTableMetaData]
public class CustomVersionTable : DefaultVersionTableMetaData
{
    /// <inheritdoc />
    public CustomVersionTable(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions) : base(conventionSet, runnerOptions)
    {
    }

    public override string TableName => "CustomVersionInfo";
    public override string SchemaName => "migrations";
}

// ... and use while configuring services
services.AddScoped<IVersionTableMetaData, CustomVersionTable>();
```

## Naming Conventions and Convention Sets

### Default Naming Conventions

FluentMigrator uses these default naming patterns:

- **Primary Key**: `PK_<TableName>`
- **Foreign Key**: `FK_<TableName>_<ReferencedTable>_<ColumnName>`
- **Index**: `IX_<TableName>_<ColumnName>`
- **Unique Constraint**: `UC_<TableName>_<ColumnName>`
- **Check Constraint**: `CK_<TableName>_<ColumnName>`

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
2. Register the `IConventionSet` as singleton: `services.AddSingleton<IConventionSet, YourConventionSet>()`

Example `IConventionSet` implementation :

```csharp
public class YourConventionSet : IConventionSet
{
    public YourConventionSet()
        : this(new DefaultConventionSet())
    {
    }

    public YourConventionSet(IConventionSet innerConventionSet)
    {
        ForeignKeyConventions = new List<IForeignKeyConvention>()
        {
            /* This is where you do your stuff */
            new YourCustomDefaultForeignKeyNameConvention(),
            innerConventionSet.SchemaConvention,
        };

        ColumnsConventions = innerConventionSet.ColumnsConventions;
        ConstraintConventions = innerConventionSet.ConstraintConventions;
        CheckConstraintConventions = innerConventionSet.CheckConstraintConventions;
        IndexConventions = innerConventionSet.IndexConventions;
        SequenceConventions = innerConventionSet.SequenceConventions;
        AutoNameConventions = innerConventionSet.AutoNameConventions;
        SchemaConvention = innerConventionSet.SchemaConvention;
        RootPathConvention = innerConventionSet.RootPathConvention;
    }

    /// <inheritdoc />
    public IRootPathConvention RootPathConvention { get; }

    /// <inheritdoc />
    public DefaultSchemaConvention SchemaConvention { get; }

    /// <inheritdoc />
    public IList<IColumnsConvention> ColumnsConventions { get; }

    /// <inheritdoc />
    public IList<IConstraintConvention> ConstraintConventions { get; }

    /// <inheritdoc />
    public IList<ICheckConstraintConvention> CheckConstraintConventions { get; }

    /// <inheritdoc />
    public IList<IForeignKeyConvention> ForeignKeyConventions { get; }

    /// <inheritdoc />
    public IList<IIndexConvention> IndexConventions { get; }

    /// <inheritdoc />
    public IList<ISequenceConvention> SequenceConventions { get; }

    /// <inheritdoc />
    public IList<IAutoNameConvention> AutoNameConventions { get; }
}
```

#### Use lower-case CHECK constraint names

To generate names such as `ck_items_quantity` for PostgreSQL, implement
`ICheckConstraintConvention`. Preserve explicit names and use the columns in migration order.

```csharp
public class LowerCaseCheckNameConvention : ICheckConstraintConvention
{
    public ICheckConstraintExpression Apply(ICheckConstraintExpression expression)
    {
        var constraint = expression.Constraint;
        if (constraint != null && string.IsNullOrEmpty(constraint.ConstraintName) && constraint.Columns.Count > 0)
        {
            constraint.ConstraintName = ("ck_" + constraint.TableName + "_" +
                string.Join("_", constraint.Columns)).ToLowerInvariant();
        }

        return expression;
    }
}
```

In the `YourConventionSet` constructor, replace the assignment from the inner set with:

```csharp
CheckConstraintConventions = new List<ICheckConstraintConvention> { new LowerCaseCheckNameConvention() };
```

### Override Default Names

```csharp
// Custom primary key name
Create.Table("Users")
    .WithColumn("Id").AsInt32().PrimaryKey("PK_Users_ID")
    .WithColumn("Name").AsString(100);

// Custom foreign key name
Create.ForeignKey("FK_Orders_Customer")
    .FromTable("Orders").ForeignColumn("CustomerId")
    .ToTable("Customers").PrimaryColumn("Id");
```

## Logging Configuration

### Console Logging

```csharp
.AddLogging(lb => lb.AddFluentMigratorConsole())
```

### File Logging with Serilog

```csharp
// Install: Serilog.Extensions.Logging.File
.AddLogging(lb => lb.AddFile("logs/migrations.log"))
```

### Custom Logging Provider

```csharp
.AddLogging(lb => lb
    .AddConsole()
    .AddDebug()
    .SetMinimumLevel(LogLevel.Information))
```

### Structured Logging

```csharp
// Install: Serilog.Extensions.Logging, Serilog.Sinks.Console
var logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/migrations.log")
    .CreateLogger();

.AddLogging(lb => lb.AddSerilog(logger))
```

## Environment-Specific Configuration

### Configuration by Environment

```csharp
public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
    var environment = configuration["Environment"];
    var connectionString = configuration.GetConnectionString(environment == "Production" ? "Production" : "Development");

    services.AddFluentMigratorCore()
        .ConfigureRunner(rb => rb
            .AddSqlServer()
            .WithGlobalConnectionString(connectionString)
            .ScanIn(typeof(MyMigration).Assembly).For.All())
        .AddLogging(lb => lb.AddFluentMigratorConsole());
}
```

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
    "ProviderSwitches": "ForceQuote=true"
  }
}
```

```csharp
// Using configuration
var fluentMigratorConfig = configuration.GetSection("FluentMigrator");
var timeout = fluentMigratorConfig.GetValue<TimeSpan>("Timeout");
var providerSwitches = fluentMigratorConfig.GetValue<string>("ProviderSwitches");

.ConfigureGlobalProcessorOptions(opt => {
    opt.Timeout = timeout;
    opt.ProviderSwitches = providerSwitches;
})
```

## Transaction Configuration

### Transaction Mode

A run uses one transaction per migration by default. With transaction per session, the whole run is one transaction: if any migration fails, all of them are rolled back. On some databases, changes made before the failure stay: see [What a Failed Migration Leaves Behind](#what-a-failed-migration-leaves-behind).

```csharp
services.Configure<RunnerOptions>(opt => {
    opt.TransactionPerSession = true; // one transaction for the whole run
});
```

On the command line, use `-m Session` (dotnet-fm), `--transaction-per-session` or `--tps` (Migrate.exe), or `TransactionPerSession="true"` (MSBuild task).

### Per-Migration Transaction Behavior

A migration marked `TransactionBehavior.None` doesn't open a transaction of its own; the run's mode decides the rest. With transaction per migration, it runs without a transaction. With transaction per session, it runs inside the session's transaction, like every other migration, maintenance migrations included.

```csharp
[Migration(1, TransactionBehavior.None)]
public class EnableSnapshotIsolation : Migration
{
    public override void Up()
    {
        // SQL Server refuses ALTER DATABASE in a transaction, so run this
        // migration with transaction per migration, not per session.
        Execute.Sql("ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON");
    }

    public override void Down()
    {
        Execute.Sql("ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION OFF");
    }
}
```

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

```csharp
.ConfigureGlobalProcessorOptions(opt => opt.ScriptTransactions = false)
```

## Preview and Output Configuration

### Preview Mode (SQL Generation Only)

```csharp
.ConfigureGlobalProcessorOptions(opt => {
    opt.PreviewOnly = true;
})
```

### SQL Output to File

For console and dotnet-fm runners:

```bash
# Console runner
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --output --outputFileName "migration.sql"

# dotnet-fm runner
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --output=migration.sql
```

## Advanced Configuration Scenarios

### Multiple Database Support

A runner's connection string can't be changed. To migrate one database per tenant, build a service provider for each:

```csharp
public class TenantMigrationRunner
{
    public void MigrateTenant(string tenantConnectionString)
    {
        using var serviceProvider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(tenantConnectionString)
                .ScanIn(typeof(MyMigration).Assembly).For.All())
            .BuildServiceProvider(false);

        using var scope = serviceProvider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }
}
```

### Conditional Configuration

```csharp
public void ConfigureServices(IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
{
    services.AddFluentMigratorCore()
        .ConfigureRunner(rb => rb
            .AddSqlServer()
            .WithGlobalConnectionString(configuration.GetConnectionString("Default"))
            .ScanIn(typeof(MyMigration).Assembly).For.All()
            .ConfigureGlobalProcessorOptions(opt => {
                // Shorter timeout in dev, longer timeout in production
                opt.Timeout = env.IsDevelopment()
                    ? TimeSpan.FromMinutes(1)
                    : TimeSpan.FromMinutes(10);
            }))
        .AddLogging(lb => {
            if (env.IsDevelopment())
            {
                lb.AddFluentMigratorConsole();
            }
            else
            {
                // Install: Serilog.Extensions.Logging.File
                lb.AddFile("logs/migrations.log");
            }
        });
}
```

## Configuration Validation

### Validate Configuration at Startup

```csharp
public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
{
    using var scope = app.ApplicationServices.CreateScope();

    // Test the configuration and the database connection
    try
    {
        var versionLoader = scope.ServiceProvider.GetRequiredService<IVersionLoader>();
        var appliedMigrations = versionLoader.VersionInfo.AppliedMigrations();
        Console.WriteLine($"Database connection successful. {appliedMigrations.Count()} migrations applied.");
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException($"FluentMigrator can't use the database: {ex.Message}", ex);
    }
}
```

`IVersionLoader` creates the version table if the database doesn't have one yet.

### Configuration Health Checks

```csharp
// Install: Microsoft.Extensions.Diagnostics.HealthChecks
services.AddHealthChecks()
    .AddCheck<FluentMigratorHealthCheck>("fluentmigrator");

public class FluentMigratorHealthCheck : IHealthCheck
{
    private readonly IServiceProvider _serviceProvider;

    public FluentMigratorHealthCheck(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var versionLoader = _serviceProvider.GetRequiredService<IVersionLoader>();
            var appliedMigrations = versionLoader.VersionInfo.AppliedMigrations();
            return Task.FromResult(HealthCheckResult.Healthy($"{appliedMigrations.Count()} migrations applied"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Migration runner unhealthy", ex));
        }
    }
}
```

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

**Issue**: `InvalidOperationException: No database provider configured`
- **Solution**: Ensure you've called the appropriate provider method (`.AddSqlServer()`, etc.)

**Issue**: `ArgumentException: Assembly cannot be found`
- **Solution**: Verify the assembly path and ensure the assembly contains migrations

**Issue**: `SqlException: Login timeout expired`
- **Solution**: Increase connection timeout or check database connectivity

**Issue**: `FluentMigratorException: Version table cannot be created`
- **Solution**: Ensure database user has DDL permissions

### Configuration Debugging

```csharp
.AddLogging(lb => lb
    .AddConsole()
    .AddFilter("FluentMigrator", LogLevel.Debug)) // Enable debug logging
```

## See Also

- [Installation](./installation.md) - Package installation and setup
- [Quick Start](./quick-start.md) - Basic migration runner usage
- [In-Process Runner](../runners/in-process.md) - Detailed in-process runner setup
- [Database Providers](../providers/sql-server.md) - Provider-specific configuration
- [Best Practices](../advanced/best-practices.md) - Migration best practices
