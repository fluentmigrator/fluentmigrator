# Frequently Asked Questions

This FAQ answers the most common questions about FluentMigrator. If your question isn't covered here, please [open an issue](https://github.com/fluentmigrator/fluentmigrator/issues) on GitHub.

## Migration Discovery Issues

### Why does the migration tool say "No migrations found"?

**Possible reasons:**
- Migration class isn't **public**
- Migration class doesn't inherit from `IMigration` (or `Migration` base class)
- Migration class isn't attributed with `[Migration(version)]`
- The versions of your migration tool and FluentMigrator packages are different
- Assembly isn't being scanned correctly

**Solutions:**
```csharp
// ✅ Correct migration structure
[Migration(20231201120000)]
public class AddUserTable : Migration  // Must be public and inherit from Migration
{
    public override void Up()
    {
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable();
    }

    public override void Down()
    {
        Delete.Table("Users");
    }
}
```

### Why aren't my Maintenance Migrations found by the In-Process Runner?

**Solution**: Use `.For.All()` instead of `.For.Migrations()`:

```csharp
// ❌ Won't find maintenance migrations
.ConfigureRunner(rb => rb
    .AddSqlServer()
    .WithGlobalConnectionString(connectionString)
    .ScanIn(typeof(MyMigration).Assembly).For.Migrations())

// ✅ Finds all migration types
.ConfigureRunner(rb => rb
    .AddSqlServer()
    .WithGlobalConnectionString(connectionString)
    .ScanIn(typeof(MyMigration).Assembly).For.All())
```

## Assembly Loading Issues

### FileLoadException: Could not load assembly 'FluentMigrator...'

**Common scenario**: You installed FluentMigrator.DotNet.Cli globally with one version, but your assembly references a different version.

**Stack trace example:**
```
System.IO.FileLoadException: Could not load file or assembly 'FluentMigrator, Version=3.2.1.0...'
```

**Solutions:**

1. **Use local tool installation** (recommended):
```bash
# Instead of global installation
dotnet tool install FluentMigrator.DotNet.Cli
dotnet tool run dotnet-fm migrate -p sqlserver -c "..." -a "MyApp.dll"
```

2. **Allow dirty assemblies** (temporary fix):
```bash
dotnet fm migrate --allowDirtyAssemblies -p sqlserver -c "..." -a "MyApp.dll"
```

3. **Match versions exactly**:
   - Ensure FluentMigrator NuGet packages and tools have the same version

### How can I run FluentMigrator.DotNet.Cli with different .NET runtime targets?

Use the `--allowDirtyAssemblies` flag:
```bash
dotnet fm migrate --allowDirtyAssemblies -p sqlserver -c "..." -a "MyApp.dll"
```

This allows loading migration assemblies (e.g., .NET 6.0) in a different runtime context (e.g., .NET 5.0).

## Database Support

### What databases are supported?

| Database                | Identifier         | Alternative Identifiers |
|-------------------------|--------------------|-------------------------|
| **SQL Server 2022**     | `SqlServer2016`¹   | `SqlServer`             |
| **SQL Server 2019**     | `SqlServer2016`²   | `SqlServer`             |
| **SQL Server 2017**     | `SqlServer2016`³   | `SqlServer`             |
| **SQL Server 2016**     | `SqlServer2016`    | `SqlServer`             |
| **SQL Server 2014**     | `SqlServer2014`    | `SqlServer`             |
| **SQL Server 2012**     | `SqlServer2012`    | `SqlServer`             |
| **SQL Server 2008**     | `SqlServer2008`    | `SqlServer`             |
| **SQL Server 2005**     | `SqlServer2005`    | `SqlServer`             |
| **PostgreSQL**          | `Postgres`         | `PostgreSQL`            |
| **PostgreSQL 15.0**     | `PostgreSQL15_0`   | `PostgreSQL`            |
| **PostgreSQL 11.0**     | `PostgreSQL11_0`   | `PostgreSQL`            |
| **PostgreSQL 10.0**     | `PostgreSQL10_0`   | `PostgreSQL`            |
| **PostgreSQL 9.2**      | `Postgres92`       | `PostgreSQL92`          |
| **MySQL 8**             | `MySQL8`           | `MySql`, `MariaDB`      |
| **MySQL 5**             | `MySql5`           | `MySql`, `MariaDB`      |
| **MySQL 4**             | `MySql4`           | `MySql`                 |
| **Oracle**              | `Oracle`           |                         |
| **Oracle (managed)**    | `OracleManaged`    | `Oracle`                |
| **Oracle (DotConnect)** | `OracleDotConnect` | `Oracle`                |
| **SQLite**              | `Sqlite`           |                         |
| **Firebird**            | `Firebird`         |                         |
| **Amazon Redshift**     | `Redshift`         |                         |
| **SAP HANA**            | `Hana`             |                         |
| **DB2**                 | `DB2`              |                         |
| **DB2 iSeries**         | `DB2 iSeries`      | `DB2`                   |

**Notes:**
1. ¹² ³ All integration tests pass using SqlServer2016 dialect
2. SQL Server Compact Edition support dropped (end-of-life)
3. SAP SQL Anywhere support dropped (no .NET Core driver)

## Multi-Server Deployments

### How can I run migrations safely from multiple application servers?

When running multiple instances of your application (load-balanced scenarios), you need to prevent concurrent migration execution.

#### Application Locker API (9.0+)

Register an `IApplicationLocker`. The runner then holds the lock for every runner operation and every `BeginScope()` scope, and also while it creates the version table. When several instances start at once, only the first creates `VersionInfo`, and the others wait instead of failing on the duplicate table or index ([#1949](https://github.com/fluentmigrator/fluentmigrator/issues/1949)). A `BeforeAll` maintenance migration (shown in the next section) only protects `MigrateUp`. Other entry points create the version table on first use without running maintenance migrations: `HasMigrationsToApplyUp()`, `ListMigrations()`, `LoadVersionInfoIfRequired()`, or resolving `IVersionLoader`.

```csharp
services
    .AddFluentMigratorCore()
    .ConfigureRunner(rb => rb.AddSqlServer().WithGlobalConnectionString(connectionString))
    .ConfigureApplicationLocker<SqlServerApplicationLocker>(
        options => options.AcquireTimeout = TimeSpan.FromMinutes(10));
```

What an implementation must do:

- **Return only once the lock is held.** The returned handle releases the lock when it is disposed.
- **It doesn't have to be reentrant.** FluentMigrator acquires the lock at most once per dependency-injection scope and shares it among nested operations, open scopes, and work on other threads in that scope.
- **Honour the cancellation token.** Throw `OperationCanceledException` when it is cancelled, and don't hold the lock afterwards. `AcquireTimeout` (infinite by default) works by cancelling the token. When it elapses, the runner throws `ApplicationLockException`, whose inner exception is a `TimeoutException`.
- **Throw when the lock can't be taken.** The runner wraps any other exception in `ApplicationLockException`, so you can tell a locking failure apart from a failed migration.
- **Prefer a lock in the database you are migrating, held on a dedicated connection.** A lock owned by a migration transaction would be released when that transaction commits.

Nothing is locked in preview mode, with or without a connection, or in connectionless mode.

The lock is applied by the `IMigrationRunner` that `AddFluentMigratorCore()` registers. If you register your own `IMigrationRunner` before calling `AddFluentMigratorCore()`, it is not wrapped. Code that resolves `IVersionLoader` or the processor directly, or that uses a runner of its own, can share the scope's lock with `IApplicationLockLease`:

```csharp
using (scope.ServiceProvider.GetRequiredService<IApplicationLockLease>().Enter())
{
    // ...
}
```

A SQL Server implementation using `sp_getapplock`:

```csharp
public sealed class SqlServerApplicationLocker : IApplicationLocker
{
    private const string Resource = "MyApp.Migrations";
    private readonly string _connectionString;

    public SqlServerApplicationLocker(IConnectionStringAccessor connectionStringAccessor)
        => _connectionString = connectionStringAccessor.ConnectionString;

    public IDisposable AcquireLock(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            connection.Open();
            using var command = CreateGetAppLock(connection);

            // Wait on the server one second at a time and check the token in between. Cancellation (and
            // AcquireTimeout) then takes effect within a second as an OperationCanceledException, without
            // cancelling a running command, which surfaces as a provider-specific exception instead.
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                command.ExecuteNonQuery();
            }
            while (!IsGranted(command));

            return new Handle(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public async ValueTask<IAsyncDisposable> AcquireLockAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            using var command = CreateGetAppLock(connection);
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                await command.ExecuteNonQueryAsync();
            }
            while (!IsGranted(command));

            return new Handle(connection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static SqlCommand CreateGetAppLock(SqlConnection connection)
    {
        var command = new SqlCommand("sp_getapplock", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@Resource", Resource);
        command.Parameters.AddWithValue("@LockMode", "Exclusive");
        command.Parameters.AddWithValue("@LockOwner", "Session");
        command.Parameters.AddWithValue("@LockTimeout", 1000);
        command.Parameters.Add(new SqlParameter("@Result", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue });
        return command;
    }

    private static bool IsGranted(SqlCommand command)
    {
        // 0 or 1: granted. -1: timed out, so wait again. Anything else is an error.
        var result = (int)command.Parameters["@Result"].Value;
        if (result == -1)
        {
            return false;
        }

        if (result < 0)
        {
            throw new InvalidOperationException($"sp_getapplock returned {result}.");
        }

        return true;
    }

    private sealed class Handle : IDisposable, IAsyncDisposable
    {
        private SqlConnection _connection;

        public Handle(SqlConnection connection) => _connection = connection;

        public void Dispose()
        {
            var connection = Interlocked.Exchange(ref _connection, null);
            if (connection == null) return;
            using (connection)
            using (var release = new SqlCommand("sp_releaseapplock", connection) { CommandType = CommandType.StoredProcedure })
            {
                release.Parameters.AddWithValue("@Resource", Resource);
                release.Parameters.AddWithValue("@LockOwner", "Session");
                release.ExecuteNonQuery();
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }
    }
}
```

The same pattern works with `pg_advisory_lock`/`pg_advisory_unlock` on PostgreSQL, `GET_LOCK`/`RELEASE_LOCK` on MySQL, and `DBMS_LOCK` on Oracle. A Kubernetes lease or a Redis lock works too, but the database's deadlock detector can't see waits on those.

#### Database-Dependent Application Locking (SQL Server)

**Acquire lock before all migrations:**
```csharp
[Maintenance(MigrationStage.BeforeAll, TransactionBehavior.None)]
public class DbMigrationLockBefore : Migration
{
    public override void Up()
    {
        Execute.Sql(@"
            DECLARE @result INT;
            EXEC @result = sp_getapplock 'MyApp', 'Exclusive', 'Session';

            IF @result < 0
            BEGIN
                DECLARE @msg NVARCHAR(1000) = 'Received error code ' +
                    CAST(@result AS VARCHAR(10)) + ' from sp_getapplock during migrations';
                THROW 99999, @msg, 1;
            END
        ");
    }

    public override void Down()
    {
        throw new NotImplementedException("Down migrations not supported for sp_getapplock");
    }
}
```

**Release lock after all migrations:**
```csharp
[Maintenance(MigrationStage.AfterAll, TransactionBehavior.None)]
public class DbMigrationUnlockAfter : Migration
{
    public override void Up()
    {
        Execute.Sql("EXEC sp_releaseapplock 'MyApp', 'Session'");
    }

    public override void Down()
    {
        throw new NotImplementedException("Down migrations not supported for sp_releaseapplock");
    }
}
```

#### External Distributed Lock (Redis Example)

```csharp
async Task RunMigrationsWithDistributedLock(IMigrationRunner runner)
{
    var resource = "my-app-migrations";
    var expiry = TimeSpan.FromMinutes(5);

    using var redLock = await redlockFactory.CreateLockAsync(resource, expiry);

    if (redLock.IsAcquired)
    {
        runner.MigrateUp();
    }
    else
    {
        throw new InvalidOperationException("Could not acquire migration lock");
    }
}
```

#### Notes for the In-Process Runner

- `MigrateUp` now computes the list of pending migrations **after** the `BeforeAll`
  maintenance migrations have run, and reloads the applied-migration version info
  beforehand. This means a lock acquired in a `BeforeAll` maintenance migration (as
  shown above) correctly prevents a second server from re-running a migration that
  was already applied by another server while it was waiting for the lock.
- Maintenance migrations aren't found unless you scan with `.For.All()` instead of
  `.For.Migrations()` &mdash; see [Why aren't my Maintenance Migrations found by the
  In-Process Runner?](#why-aren-t-my-maintenance-migrations-found-by-the-in-process-runner)
- Use `TransactionBehavior.None` on lock/unlock maintenance migrations (as shown
  above) so the lock isn't tied to, and released early by, the migration transaction.

## Database-Specific Issues

### SQL Server Certificate Errors

**Error**: `The certificate chain was issued by an authority that is not trusted`

Since `Microsoft.Data.SqlClient` 4.0.0, connections are encrypted by default.

**Solutions:**

1. **Disable encryption** (for development):
```
Server=.;Database=MyDb;Integrated Security=true;Encrypt=False
```

2. **Trust server certificate**:
```
Server=.;Database=MyDb;Integrated Security=true;TrustServerCertificate=True
```

3. **Fix certificate** (recommended for production):
   - Install proper SSL certificate on SQL Server

### Oracle Stored Procedure Execution

**Error**: `ORA-00900: Invalid SQL Statement`

**Problem**: Oracle requires stored procedures to be wrapped in PL/SQL blocks.

**Solution:**
```csharp
// ❌ Won't work
Execute.Sql("DBMS_UTILITY.EXEC_DDL_STATEMENT('Create Index Member_AddrId On Member(AddrId)');");

// ✅ Correct approach
Execute.Sql(@"
BEGIN
    DBMS_UTILITY.EXEC_DDL_STATEMENT('Create Index Member_AddrId On Member(AddrId)');
END;");
```

### How do I get the SQL Server database name?

**Use case**: Performing `ALTER DATABASE` operations.

::: warning Important
To ALTER DATABASE, you must switch to `master` database first, then switch back to avoid running subsequent migrations in the wrong database.
:::

```csharp
public override void Up()
{
    Execute.Sql(@"
        DECLARE @DbName sysname = DB_NAME();
        DECLARE @SqlCommand NVARCHAR(MAX) = '
USE [master];
SET DEADLOCK_PRIORITY 10;

-- Your ALTER DATABASE commands here
ALTER DATABASE [' + @DbName + '] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

-- Maintenance operations here

ALTER DATABASE [' + @DbName + '] SET MULTI_USER;
';

        EXEC(@SqlCommand);

        -- Switch back to original database
        SET @SqlCommand = 'USE [' + @DbName + ']';
        EXEC(@SqlCommand);
    ");
}
```

## SQLite-Specific Issues

### Connection Pooling and File Locks

**Issue**: SQLite keeps database file locked after migration due to connection pooling.

**Problem**: Cannot delete or move database file after migration.

**Solution**: Disable connection pooling:
```
Data Source=mydb.db;Pooling=False;
```

With pooling disabled, you can safely delete or move the database file after the FluentMigrator processor is disposed.

## Performance and Optimization

### Large Dataset Migrations

**Issue**: Migration times out on large datasets.

**Solutions:**

* **Increase timeout**:
.ConfigureGlobalProcessorOptions(opt => {
    opt.Timeout = TimeSpan.FromMinutes(30);
})
```

### Index Creation on Large Tables

**Best practice**: Create indexes `ONLINE` when possible (SQL Server):

```csharp
public override void Up()
{
    // For large tables, create indexes online to avoid blocking
    IfDatabase(ProcessorIdConstants.SqlServer)
        .Execute.Sql("CREATE INDEX IX_Users_Email ON Users(Email) WITH (ONLINE=ON)");

    // Fallback for other databases
    IfDatabase(ProcessorIdConstants.PostgreSQL, ProcessorIdConstants.MySql)
        .Create.Index("IX_Users_Email").OnTable("Users").OnColumn("Email");
}
```

## Development and Testing

### In-Memory Testing

**Use case**: Unit testing migrations without a real database.

```csharp
[Test]
public void TestMigration()
{
    var serviceProvider = new ServiceCollection()
        .AddFluentMigratorCore()
        .ConfigureRunner(rb => rb
            .AddSQLite()
            .WithGlobalConnectionString("Data Source=:memory:")
            .ScanIn(typeof(AddUserTable).Assembly).For.Migrations())
        .AddLogging(lb => lb.AddFluentMigratorConsole())
        .BuildServiceProvider(false);

    using var scope = serviceProvider.CreateScope();
    var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

    runner.MigrateUp();

    // Assert migration results
    Assert.That(runner.HasMigrationsToApplyUp(), Is.False);
}
```

### Migration Rollback Testing

**Best practice**: Always test Down() methods:

```csharp
[Test]
public void TestMigrationRollback()
{
    // Migrate up
    runner.MigrateUp(20231201120000);

    // Verify up migration
    Assert.That(runner.Processor.TableExists(null, "Users"), Is.True);

    // Migrate down. The version you give stays applied, so 0 rolls everything back
    runner.MigrateDown(0);

    // Verify down migration
    Assert.That(runner.Processor.TableExists(null, "Users"), Is.False);
}
```

## Troubleshooting Tools

### Enable Verbose Logging

```csharp
.AddLogging(lb => lb
    .AddConsole()
    .SetMinimumLevel(LogLevel.Debug))
```

### Preview Migrations Without Execution

```bash
# Console runner
Migrate.exe --provider sqlserver -c "..." -a "MyApp.dll" --preview

# dotnet-fm
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --preview
```

### Generate SQL Scripts

```bash
# Output SQL to file without executing
dotnet fm migrate -p sqlserver -c "..." -a "MyApp.dll" --preview --output=migration.sql
```

### Why isn't the VersionInfo table in the script when I use `--no-connection`?

Without a connection the runner can't see the database, so it assumes the version table already exists and scripts only your migrations and the rows they add to it. To script a brand-new database, add `--preview-from-nothing` (9.0+). The script then runs your `BeforeAll` maintenance migrations, creates the version table, its unique index and its columns, and then runs every migration ([#2087](https://github.com/fluentmigrator/fluentmigrator/issues/2087)):

```bash
# dotnet-fm
dotnet fm migrate -p SqlServer2016 -a "MyApp.dll" --no-connection --preview --preview-from-nothing --output=create-database.sql

# Console runner
Migrate.exe --db SqlServer2016 --target "MyApp.dll" --task migrate:up --noConnection --preview --previewFromNothing --output --outputFilename create-database.sql
```

```xml
<!-- MSBuild task: Connection is required but never opened -->
<Migrate Database="SqlServer2016" Connection="Server=.;Database=MyApp" Target="MyApp.dll" NoConnection="true"
         PreviewOnly="true" PreviewFromNothing="true" Output="true" OutputFilename="create-database.sql" />
```

The [migration preview workflow](../runners/dotnet-fm.md#github-pull-request-schema-preview) has the same switch: `preview_from_nothing: true`.

In code, set `RunnerOptions.PreviewFromNothing` together with `NoConnection` and `ProcessorOptions.PreviewOnly`. Leaving out the connection string also makes the run connectionless, and then preview mode is optional because nothing can be executed. It throws when the run could execute SQL against a database, with a start version, because a start version contradicts an empty database, and for rollback, migrate down, listing migrations and validating their order, because an empty database has nothing to revert, list or validate. The version table's schema is created only when your `IVersionTableMetaData.OwnsSchema` is `true`, and never when it is one every new database already has (`dbo` on SQL Server, `public` on PostgreSQL and Redshift, `PUBLIC` on Snowflake; an unquoted name counts in any case, because the database folds it). To put the version table in a schema something else owns, create that schema in a `BeforeAll` maintenance migration.

### Validate Migrations

```bash
# Connect and check the order of the applied migrations
dotnet fm validate versions -p sqlserver -c "..." -a "MyApp.dll"
```

## Common Error Messages

### "Migration XYZ has already been applied"
This usually indicates:
- Migration version conflicts
- Version table corruption
- Manual database changes

**Solution**: Check the VersionInfo table and resolve conflicts.

### "Syntax error near 'GO'"
FluentMigrator doesn't support SQL batch separators like `GO`.

**Solution**: Split statements or use `Execute.Sql()` for each batch.

### "Object name 'dbo.VersionInfo' is invalid"
The version tracking table hasn't been created.

**Solution**: Ensure the database user has CREATE TABLE permissions.

## Edge Cases and Advanced Troubleshooting

This section covers common edge cases you might encounter when using FluentMigrator and how to handle them effectively.

### Migration Version Conflicts

#### Problem: Duplicate Migration Versions
```csharp
[Migration(20240101120000)]
public class CreateUsersTable : Migration { /* ... */ }

[Migration(20240101120000)] // Same version!
public class CreateProductsTable : Migration { /* ... */ }
```

**Error**: FluentMigrator will throw an exception about duplicate migration versions.

**Solution**: Use unique version numbers, preferably timestamps:
```csharp
[Migration(20240101120000)]
public class CreateUsersTable : Migration { /* ... */ }

[Migration(20240101120100)] // Different timestamp
public class CreateProductsTable : Migration { /* ... */ }
```

#### Problem: Out-of-Order Migration Versions
```csharp
// Already applied: 20240101120000, 20240101130000
[Migration(20240101125000)] // This is between already applied migrations
public class LateAddition : Migration { /* ... */ }
```

**Solution**: FluentMigrator will still apply this migration, but it's better to use a newer timestamp:
```csharp
[Migration(20240101140000)] // Use a timestamp after the last applied migration
public class LateAddition : Migration { /* ... */ }
```

### Schema and Table Issues

#### Problem: Column Dependencies
```csharp
public override void Down()
{
    // This will fail if there are constraints referencing this column
    Delete.Column("UserId").FromTable("Orders");
}
```

**Solution**: Drop dependent constraints first:
```csharp
public override void Down()
{
    Delete.ForeignKey("FK_Orders_Users").OnTable("Orders");
    Delete.Column("UserId").FromTable("Orders");
}
```

#### Problem: Default Constraints (SQL Server)
```csharp
public override void Down()
{
    // This may fail if there's a default constraint
    Delete.Column("IsActive").FromTable("Users");
}
```

**Solution**: Drop the default constraint first:
```csharp
public override void Down()
{
    Delete.DefaultConstraint().OnTable("Users").OnColumn("IsActive");
    Delete.Column("IsActive").FromTable("Users");
}
```

### Data Migration Issues

#### Problem: Large Dataset Migrations
```csharp
// This can cause timeouts or memory issues
Execute.Sql("UPDATE Users SET Status = 'Active' WHERE Status IS NULL");
```

**Solution**: Use batched operations:
```csharp
[Migration(1)]
public class BatchedUpdate : Migration
{
    public override void Up()
    {
        // SQL Server batch update
        Execute.Sql(@"
            WHILE @@ROWCOUNT > 0
            BEGIN
                UPDATE TOP (1000) Users
                SET Status = 'Active'
                WHERE Status IS NULL
            END");
    }

    public override void Down()
    {
        Execute.Sql(@"
            WHILE @@ROWCOUNT > 0
            BEGIN
                UPDATE TOP (1000) Users
                SET Status = NULL
                WHERE Status = 'Active'
            END");
    }
}
```

#### Problem: Data Loss in Down Migrations
```csharp
public override void Up()
{
    Alter.Table("Users").AddColumn("NewField").AsString(100).Nullable();
    Execute.Sql("UPDATE Users SET NewField = 'Default Value'");
}

public override void Down()
{
    // This loses all data in NewField!
    Delete.Column("NewField").FromTable("Users");
}
```

**Solution**: Consider data preservation strategies:
```csharp
public override void Down()
{
    // Option 1: Warn about data loss
    Execute.Sql("-- WARNING: This will lose data in NewField column");
    Delete.Column("NewField").FromTable("Users");

    // Option 2: Create backup table (if feasible)
    // Execute.Sql("SELECT * INTO Users_NewField_Backup FROM Users WHERE NewField IS NOT NULL");
    // Delete.Column("NewField").FromTable("Users");
}
```

### Cross-Database Compatibility Issues

#### Problem: Database-Specific SQL in Migrations
```csharp
public override void Up()
{
    Execute.Sql("SELECT TOP 10 * FROM Users"); // SQL Server specific
}
```

**Solution**: Use conditional logic:
```csharp
public override void Up()
{
    IfDatabase(ProcessorIdConstants.SqlServer)
        .Execute.Sql("SELECT TOP 10 * FROM Users");

    IfDatabase(ProcessorIdConstants.PostgreSQL, ProcessorIdConstants.MySql)
        .Execute.Sql("SELECT * FROM Users LIMIT 10");
}
```

### Circular Dependencies

#### Problem: Foreign Key Circular References
```csharp
// This creates a circular dependency
Create.Table("Users")
    .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
    .WithColumn("ManagerId").AsInt32().Nullable()
        .ForeignKey("FK_Users_Manager", "Users", "Id");

Create.Table("Departments")
    .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
    .WithColumn("ManagerId").AsInt32().NotNullable()
        .ForeignKey("FK_Departments_Users", "Users", "Id");

Alter.Table("Users")
    .AddColumn("DepartmentId").AsInt32().Nullable()
        .ForeignKey("FK_Users_Departments", "Departments", "Id");
```

**Solution**: Create tables without foreign keys first, then add constraints:
```csharp
public override void Up()
{
    // Create tables without foreign keys
    Create.Table("Users")
        .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
        .WithColumn("ManagerId").AsInt32().Nullable()
        .WithColumn("DepartmentId").AsInt32().Nullable();

    Create.Table("Departments")
        .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
        .WithColumn("ManagerId").AsInt32().NotNullable();

    // Add foreign keys after tables exist
    Create.ForeignKey("FK_Users_Manager")
        .FromTable("Users").ForeignColumn("ManagerId")
        .ToTable("Users").PrimaryColumn("Id");

    Create.ForeignKey("FK_Departments_Users")
        .FromTable("Departments").ForeignColumn("ManagerId")
        .ToTable("Users").PrimaryColumn("Id");

    Create.ForeignKey("FK_Users_Departments")
        .FromTable("Users").ForeignColumn("DepartmentId")
        .ToTable("Departments").PrimaryColumn("Id");
}
```

### Identity Column Edge Cases

#### Problem: Identity Insert Issues
```csharp
public override void Up()
{
    Create.Table("Users")
        .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
        .WithColumn("Username").AsString(50).NotNullable();

    // This will fail because of IDENTITY column
    Insert.IntoTable("Users").Row(new { Id = 1, Username = "admin" });
}
```

**Solution**: Handle identity inserts properly:
```csharp
public override void Up()
{
    Create.Table("Users")
        .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
        .WithColumn("Username").AsString(50).NotNullable();

    IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("SET IDENTITY_INSERT Users ON");
    Insert.IntoTable("Users").Row(new { Id = 1, Username = "admin" });
    IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("SET IDENTITY_INSERT Users OFF");
}
```

### Transaction and Concurrency Issues

#### Problem: Migrations in Transactions
Some database operations can't be performed within transactions:
```csharp
// This might fail in some databases
public override void Up()
{
    Execute.Sql("CREATE INDEX CONCURRENTLY IX_Users_Email ON Users (Email)"); // PostgreSQL
}
```

**Solution**: Put the operation in its own migration, with `TransactionBehavior.None`:
```csharp
[Migration(20240115120000, TransactionBehavior.None)]
public class AddUsersEmailIndex : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Execute.Sql(@"CREATE INDEX CONCURRENTLY ""IX_Users_Email"" ON ""Users"" (""Email"")");

        IfDatabase(ProcessorIdConstants.SqlServer)
            .Create.Index("IX_Users_Email").OnTable("Users").OnColumn("Email");
    }

    public override void Down()
    {
        Delete.Index("IX_Users_Email").OnTable("Users");
    }
}
```

This needs a run with one transaction per migration, which is the default. See [Per-Migration Transaction Behavior](./configuration.md#per-migration-transaction-behavior).

## Getting Help

If you encounter issues not covered in this FAQ:

1. **Search existing issues**: [GitHub Issues](https://github.com/fluentmigrator/fluentmigrator/issues)
2. **Check discussions**: [GitHub Discussions](https://github.com/fluentmigrator/fluentmigrator/discussions)
3. **Ask on Stack Overflow**: Use the `fluentmigrator` tag
4. **Create a new issue**: Include:
   - FluentMigrator version
   - Database provider and version
   - Complete error message and stack trace
   - Minimal reproducible example
