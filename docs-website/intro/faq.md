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

<<< @/examples/faq/AddUserTable.cs#AddUserTable

### Why aren't my Maintenance Migrations found by the In-Process Runner?

**Solution**: Use `.For.All()` instead of `.For.Migrations()`:

<<< @/examples/faq/MaintenanceScan.cs#MaintenanceScan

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
| **PostgreSQL 18.0**     | `PostgreSQL18_0`   | `PostgreSQL`, `Postgres` |
| **PostgreSQL 15.0**     | `PostgreSQL15_0`   | `PostgreSQL`            |
| **PostgreSQL 11.0**     | `PostgreSQL11_0`   | `PostgreSQL`            |
| **PostgreSQL 10.0**     | `PostgreSQL10_0`   | `PostgreSQL`            |
| **PostgreSQL 9.2**      | `Postgres92`       | `PostgreSQL92`          |
| **MySQL 8**             | `MySQL8`           | `MySql`, `MariaDB`      |
| **MySQL 5**             | `MySql5`           | `MySql`, `MariaDB`      |
| **MySQL 4**             | `MySql4`           | `MySql`                 |
| **Oracle**              | `Oracle`           |                         |
| **Oracle (managed)**    | `OracleManaged`    | `Oracle`                |
| **Oracle (DotConnect)** | `DotConnectOracle` | `Oracle`                |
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

<<< @/examples/faq/ApplicationLockerServices.cs#ApplicationLockerServices

What an implementation must do:

- **Return only once the lock is held.** The returned handle releases the lock when it is disposed.
- **It doesn't have to be reentrant.** FluentMigrator acquires the lock at most once per dependency-injection scope and shares it among nested operations, open scopes, and work on other threads in that scope.
- **Honour the cancellation token.** Throw `OperationCanceledException` when it is cancelled, and don't hold the lock afterwards. `AcquireTimeout` (infinite by default) works by cancelling the token. When it elapses, the runner throws `ApplicationLockException`, whose inner exception is a `TimeoutException`.
- **Throw when the lock can't be taken.** The runner wraps any other exception in `ApplicationLockException`, so you can tell a locking failure apart from a failed migration.
- **Prefer a lock in the database you are migrating, held on a dedicated connection.** A lock owned by a migration transaction would be released when that transaction commits.

Nothing is locked in preview mode, with or without a connection, or in connectionless mode.

The lock is applied by the `IMigrationRunner` that `AddFluentMigratorCore()` registers. If you register your own `IMigrationRunner` before calling `AddFluentMigratorCore()`, it is not wrapped. Code that resolves `IVersionLoader` or the processor directly, or that uses a runner of its own, can share the scope's lock with `IApplicationLockLease`:

<<< @/examples/faq/ApplicationLockLease.cs#ApplicationLockLease

A SQL Server implementation using `sp_getapplock`:

<<< @/examples/faq/ApplicationLocker.cs#ApplicationLocker

The same pattern works with `pg_advisory_lock`/`pg_advisory_unlock` on PostgreSQL, `GET_LOCK`/`RELEASE_LOCK` on MySQL, and `DBMS_LOCK` on Oracle. A Kubernetes lease or a Redis lock works too, but the database's deadlock detector can't see waits on those.

#### Database-Dependent Application Locking (SQL Server)

**Acquire lock before all migrations:**

<<< @/examples/faq/LockBefore.cs#LockBefore

**Release lock after all migrations:**

<<< @/examples/faq/LockAfter.cs#LockAfter

`sp_getapplock` waits for the lock until the command times out, after 30 seconds by default. If your migrations take longer, raise the [timeout](#large-dataset-migrations), or the other servers fail while they wait.

#### External Distributed Lock (Redis Example)

<!-- no-compile: needs the RedLock.net package -->
```csharp
async Task RunMigrationsWithDistributedLock(IMigrationRunner runner)
{
    var resource = "my-app-migrations";

    // RedLock extends the lock while this process holds it, so the expiry only matters after a crash
    var expiry = TimeSpan.FromMinutes(5);

    // Wait for the other servers, and try again every second. Without these two, it gives up at once
    var wait = TimeSpan.FromMinutes(10);
    var retry = TimeSpan.FromSeconds(1);

    using var redLock = await redlockFactory.CreateLockAsync(resource, expiry, wait, retry);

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

**Problem**: `Execute.Sql("DBMS_UTILITY.EXEC_DDL_STATEMENT('...');")` isn't a SQL statement. Oracle requires stored procedures to be wrapped in PL/SQL blocks.

**Solution:**

<<< @/examples/faq/OracleProcedure.cs#OracleProcedure

### How do I get the SQL Server database name?

**Use case**: Performing `ALTER DATABASE` operations.

<<< @/examples/faq/AlterDatabase.cs#AlterDatabase

::: warning Important
Don't put a `USE` statement into `Execute.Sql`. The connection then stays in that database, and the next migrations run there. If a statement has to run in `master`, use `EXEC (N'USE [master]; ...')`: that `USE` ends with the `EXEC`.
:::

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

* **Increase timeout** in the configuration of the runner:

<!-- no-compile: part of a runner configuration -->
```csharp
.ConfigureGlobalProcessorOptions(opt => opt.Timeout = TimeSpan.FromMinutes(30))
```

* **Update in batches**: see [Large Dataset Updates](#problem-large-dataset-updates).

### Index Creation on Large Tables

**Best practice**: Create indexes `ONLINE` when possible. SQL Server needs the Enterprise edition for it, or Developer for tests, and Azure SQL has it too:

<<< @/examples/faq/OnlineIndex.cs#OnlineIndex

## Development and Testing

### In-Memory Testing

**Use case**: Unit testing migrations without a real database.

SQLite can keep a database in memory. It has its own SQL and data types, so also test migrations on the database that you use in production.

<<< @/examples/faq/MigrationTests.cs#MigrationTests

### Migration Rollback Testing

**Best practice**: Always test `Down()` methods, as `MigratesDown` does in the example above. It also shows that `MigrateDown` keeps the version you give it.

## Troubleshooting Tools

### Enable Verbose Logging

FluentMigrator's console doesn't show the SQL unless you ask for it:

<<< @/examples/configuration/Logging.cs#ShowSql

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

`GO` separates batches, but it isn't SQL. On SQL Server and SQLite, FluentMigrator splits the SQL at each `GO` that is on a line of its own. Other databases get it as part of the SQL.

**Solution**: Put `GO` on its own line, or use one `Execute.Sql()` for each batch.

### "Object name 'dbo.VersionInfo' is invalid"
The version tracking table hasn't been created.

**Solution**: Ensure the database user has CREATE TABLE permissions.

## Edge Cases and Advanced Troubleshooting

This section covers common edge cases you might encounter when using FluentMigrator and how to handle them effectively.

### Migration Version Conflicts

#### Problem: Duplicate Migration Versions
<!-- no-compile: shortened -->
```csharp
[Migration(20240101120000)]
public class CreateUsersTable : Migration { /* ... */ }

[Migration(20240101120000)] // Same version!
public class CreateProductsTable : Migration { /* ... */ }
```

**Error**: FluentMigrator will throw an exception about duplicate migration versions.

**Solution**: Use unique version numbers, preferably timestamps:
<!-- no-compile: shortened -->
```csharp
[Migration(20240101120000)]
public class CreateUsersTable : Migration { /* ... */ }

[Migration(20240101120100)] // Different timestamp
public class CreateProductsTable : Migration { /* ... */ }
```

#### Problem: Out-of-Order Migration Versions
<!-- no-compile: shortened -->
```csharp
// Already applied: 20240101120000, 20240101130000
[Migration(20240101125000)] // This is between already applied migrations
public class LateAddition : Migration { /* ... */ }
```

**Solution**: FluentMigrator will still apply this migration, but it's better to use a newer timestamp:
<!-- no-compile: shortened -->
```csharp
[Migration(20240101140000)] // Use a timestamp after the last applied migration
public class LateAddition : Migration { /* ... */ }
```

### Schema and Table Issues

#### Problem: Column Dependencies

SQL Server refuses to delete a column that a constraint or an index uses.

**Solution**: Drop dependent constraints first:

<<< @/examples/faq/ColumnWithForeignKey.cs#ColumnWithForeignKey

#### Problem: Default Constraints (SQL Server)

`ALTER TABLE ... DROP COLUMN` in your own SQL fails when the column has a default value, because SQL Server stores the default as a constraint.

**Solution**: Use `Delete.Column`. It drops the default constraint first:

<<< @/examples/faq/ColumnWithDefault.cs#ColumnWithDefault

### Data Migration Issues

#### Problem: Large Dataset Updates

<<< @/examples/execute-sql/UpdateAtOnce.cs#UpdateAtOnce

**Solution**: Use batched operations. This is for SQL Server:

<<< @/examples/execute-sql/UpdateInBatches.cs#UpdateInBatches

#### Problem: Data Loss in Down Migrations

If `Up()` adds a column, `Down()` deletes it, together with everything that users have entered since.

**Solution**: Copy the data to another table first:

<<< @/examples/faq/ColumnBackup.cs#ColumnBackup

### Cross-Database Compatibility Issues

#### Problem: Database-Specific SQL in Migrations

SQL with functions such as `GETUTCDATE()` runs on one database only.

**Solution**: Use conditional logic:

<<< @/examples/execute-sql/ConditionalSql.cs#ConditionalSql

### Circular Dependencies

#### Problem: Foreign Key Circular References

A user belongs to a department, and a department has a manager who is a user. Whichever table you create first, its foreign key refers to a table that doesn't exist yet.

**Solution**: Create the first table without that foreign key, and add it at the end:

<<< @/examples/faq/CircularForeignKeys.cs#CircularForeignKeys

### Identity Column Edge Cases

#### Problem: Identity Insert Issues

An insert with a value for an identity column, such as `Row(new { Id = 1, Username = "admin" })`, fails on SQL Server and PostgreSQL.

**Solution**: Allow the explicit value for this insert:

<<< @/examples/faq/IdentityInsert.cs#IdentityInsert

### Transaction and Concurrency Issues

#### Problem: Migrations in Transactions

Some database operations can't be performed within transactions, such as `CREATE INDEX CONCURRENTLY` on PostgreSQL.

**Solution**: Put the operation in its own migration, with `TransactionBehavior.None`:

<<< @/examples/faq/ConcurrentIndex.cs#ConcurrentIndex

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
