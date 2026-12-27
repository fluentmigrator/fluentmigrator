# Maintenance Migrations

Maintenance migrations run at a given stage of every migration run, whatever the target version is. They have no version, so FluentMigrator doesn't record them in the version table, and runs them again the next time.

::: info Key Characteristics
**Maintenance migrations**:
- Run at specific **lifecycle stages** during migration execution
- Execute **every time** you migrate up (not version-tracked)
- Use the `[Maintenance(MigrationStage)]` attribute
- Can have custom transaction behavior
- Are useful for **database maintenance**, **cleanup tasks**, and **validation**
:::

## Migration Stages

Maintenance migrations use the `MigrationStage` enum to determine when they execute:

| Stage            | Description                                    | Use Cases                                         |
|------------------|------------------------------------------------|---------------------------------------------------|
| `BeforeAll`      | Before any standard migrations                 | Backups, session settings, permissions check      |
| `BeforeEach`     | Before each standard migration                 | Logging, pre-migration validation                 |
| `AfterEach`      | After each standard migration                  | Checking the result of the migration              |
| `BeforeProfiles` | After all standard migrations, before profiles | Data validation, data that the profiles need      |
| `AfterAll`       | After all standard migrations and profiles     | Statistics update, cleanup, post-migration tasks  |

Within a stage, they run in the order of their class names.

### When They Run

- **Only when you migrate up.** A rollback or `migrate down` runs no maintenance migrations. `Down()` is never called, so you can derive from `ForwardOnlyMigration`, which has none.
- **Also when no migration is pending.** `BeforeAll`, `BeforeProfiles` and `AfterAll` run every time. `BeforeEach` and `AfterEach` run once for each pending migration.
- **Not after an error.** If something fails, the run stops, and the later stages don't run. So don't rely on `AfterAll` to undo what `BeforeAll` did.

If your application calls `MigrateUp()` only when `HasMigrationsToApplyUp()` returns `true`, no maintenance migration runs unless a migration is pending.

## Basic Maintenance Migration

This one updates the statistics that the database uses to plan queries:

<<< @/examples/maintenance/UpdateStatistics.cs#UpdateStatistics

## Stage-Specific Examples

### BeforeAll - Initial Setup

<<< @/examples/maintenance/CreateMigrationLog.cs#CreateMigrationLog

`BeforeAll` runs before FluentMigrator creates its version table, so it can also create the schema for that table.

The runner uses one connection, so settings of the session apply to the whole run:

<<< @/examples/maintenance/SetLockTimeout.cs#SetLockTimeout

### BeforeEach - Pre-Migration Tasks

<<< @/examples/maintenance/LogMigrationStart.cs#LogMigrationStart

FluentMigrator doesn't tell a maintenance migration which migration comes next. `VersionInfo` has the version of each applied migration, and in `AppliedOn` the time when it finished.

### AfterEach - Post-Migration Checks

This check stops the run directly after the migration that creates a table without a primary key:

<<< @/examples/maintenance/RequirePrimaryKeys.cs#RequirePrimaryKeys

The migration before it stays applied, except with transaction per session, which rolls back the whole run.

Put checks in `Execute.WithConnection`, as here. A [preview](/intro/configuration.md#preview-mode-sql-generation-only) skips it. It doesn't skip an exception that you throw in `Up()` itself, for example because `Schema.Table("Users").Exists()` is `false`, and in a preview the table isn't there yet.

### BeforeProfiles - Data for the Profiles

<<< @/examples/maintenance/AddAdminRole.cs#AddAdminRole

### AfterAll - Final Tasks

<<< @/examples/maintenance/LogEndOfRun.cs#LogEndOfRun

## Custom Transaction Behavior

Maintenance migrations take a transaction behavior, as other migrations do. `TransactionBehavior.None` means the migration doesn't open a transaction of its own. With transaction per migration, the default, it runs without one. With transaction per session, every stage, `BeforeAll` and `AfterAll` included, runs inside the session's transaction, so a statement that can't run in a transaction fails there and rolls back the whole session.

<<< @/examples/maintenance/BackupDatabase.cs#BackupDatabase

This writes a new backup file on every run, also when no migration is pending. The backup must finish within the command timeout, which is 30 seconds by default. See [`Timeout`](/intro/configuration.md#available-processor-options).

## Working with Tags

Maintenance migrations can be combined with tags for conditional execution. This one runs only if you ask for the tag `Production`:

<<< @/examples/maintenance/EnableQueryStore.cs#EnableQueryStore

If you don't filter by tag, maintenance migrations that have a tag don't run. See [Tags](./tags.md).

## Command-Line Usage

Maintenance migrations run automatically with regular migrations. If you filter by tag, the command-line tools leave out maintenance migrations that have no tag, unless you ask for them:

### Console Tool (Migrate.exe)
```bash
# Run with maintenance migrations
Migrate.exe -db SqlServer -conn "connection_string" -assembly "MyMigrations.dll"

# Filter by tag, and also run maintenance migrations without a tag
Migrate.exe -db SqlServer -conn "connection_string" -assembly "MyMigrations.dll" --tag Production --include-untagged
```

### dotnet-fm CLI
```bash
# Run with maintenance migrations
dotnet fm migrate -p SqlServer -c "connection_string" -a "MyMigrations.dll"

# Filter by tag, and also run maintenance migrations without a tag
dotnet fm migrate -p SqlServer -c "connection_string" -a "MyMigrations.dll" --tag Production --include-untagged-maintenances
```

### In-Process Runner

Scan with `.For.All()`. With `.For.Migrations()`, no maintenance migration is found or run.

<<< @/examples/maintenance/InProcess.cs#InProcess

## Namespace Filtering

::: info Available Since
FluentMigrator 7.2.0
:::

A namespace filter applies to regular migrations and to maintenance migrations. Use it to run one module of an application, with its maintenance migrations. Profiles aren't filtered by namespace.

### Organizing Migrations by Namespace

Keep the maintenance migrations of a module below the namespace of its regular migrations:

<<< @/examples/maintenance/Modules.cs#Modules

### Configuring Namespace Filter

This runs `CreateLogins` and `DeleteExpiredLogins`, but not `CreateReports`:

<<< @/examples/maintenance/NamespaceFilter.cs#NamespaceFilter

`NestedNamespaces` decides about the namespaces below:

| Namespace                    | `NestedNamespaces = true` | `NestedNamespaces = false` |
|------------------------------|---------------------------|----------------------------|
| `MyApp.Identity`             | Runs                      | Runs                       |
| `MyApp.Identity.Maintenance` | Runs                      | Doesn't run                |
| `MyApp.Reporting`            | Doesn't run               | Doesn't run                |

::: warning
The filter must leave at least one regular migration. With `MyApp.Identity.Maintenance` as the namespace, the run fails with "No migrations found". So a namespace for each environment works only if it has the regular migrations too. To choose maintenance migrations by environment, use [tags](#working-with-tags).
:::

### Command-Line Namespace Filtering

#### Console Tool (Migrate.exe)
```bash
Migrate.exe -db SqlServer -conn "connection_string" -assembly "MyMigrations.dll" --namespace "MyApp.Identity" --nested
```

`--nested` takes no value. `--nested false` includes the nested namespaces too, so leave the option out instead.

#### dotnet-fm CLI
```bash
dotnet fm migrate -p SqlServer -c "connection_string" -a "MyMigrations.dll" --namespace "MyApp.Identity" --nested
```

## Best Practices

- **Make them safe to repeat.** They run every time, so check first if a table, a schema or a row exists, as [`CreateMigrationLog`](#beforeall-initial-setup) and [`AddAdminRole`](#beforeprofiles-data-for-the-profiles) do.
- **Keep `BeforeEach` and `AfterEach` fast.** They run for every pending migration. Rebuild indexes or update statistics once, in `AfterAll`.
- **Use tags for environments.** See [Working with Tags](#working-with-tags).
- **Use `TransactionBehavior.None` where the database needs it**, for example for `BACKUP` and `ALTER DATABASE` on SQL Server, or `VACUUM` on PostgreSQL.

## Comparison with Other Migration Types

| Feature              | Regular Migrations    | Maintenance Migrations | Profiles                 |
|----------------------|-----------------------|------------------------|--------------------------|
| **Execution**        | Once per version      | Every run              | Every run when specified |
| **Version Tracking** | Yes                   | No                     | No                       |
| **Timing**           | Sequential by version | At specific stages     | After all migrations     |
| **Use Case**         | Schema changes        | Maintenance tasks      | Data seeding             |
| **`Down()`**         | Runs on rollback      | Never runs             | Never runs               |
| **Transaction**      | Configurable          | Configurable           | Always uses one          |
| **Tags Support**     | Yes                   | Yes                    | No                       |

## Troubleshooting

### Common Issues

**1. Maintenance migrations not running**
- In the in-process runner, scan with `.For.All()`, not `.For.Migrations()`
- If you filter by tag, maintenance migrations need a matching tag, or the options in [Command-Line Usage](#command-line-usage)
- If you don't filter by tag, maintenance migrations with a tag don't run
- Verify the migration class is `public` and has the `[Maintenance]` attribute
- Ensure the assembly is being scanned correctly

**2. Order of execution unclear**
- The runner logs the class name of each maintenance migration when it runs, for example `UpdateStatistics migrating`. See [Logging Configuration](/intro/configuration.md#logging-configuration)
- Remember: BeforeAll → (BeforeEach → Migration → AfterEach)* → BeforeProfiles → Profiles → AfterAll

**3. Transaction conflicts**
- For operations that can't run in transactions, use `TransactionBehavior.None` and run with transaction per migration. With transaction per session, maintenance migrations at every stage run inside the session's transaction
