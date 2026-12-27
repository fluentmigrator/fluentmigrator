#region License
// Copyright (c) 2024, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
#endregion

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using DocsExamples.Maintenance.BackupDatabase;
using DocsExamples.Maintenance.EnableQueryStore;
using DocsExamples.Maintenance.InProcess;
using DocsExamples.Maintenance.NamespaceFilter;
using DocsExamples.Maintenance.Stages;
using DocsExamples.Maintenance.UpdateStatistics;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using MyApp.Identity;
using MyApp.Identity.Maintenance;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/migration-types/maintenance.md</c>.</summary>
public class MaintenanceExampleTests : DocumentationExampleTestBase
{
    private const string Before = nameof(CreateMigrationLog) + "," + nameof(SetLockTimeout);
    private const string After = nameof(AddAdminRole) + "," + nameof(LogEndOfRun);

    public MaintenanceExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void UpdateStatistics()
    {
        Run<CreateProducts>().ShouldBe("20241212100000: CreateProducts,UpdateStatistics");

        // SQL Server has no date, and PostgreSQL has -1 rows, before the first update.
        (IsSqlServer
            ? Scalar<int>("SELECT COUNT(STATS_DATE(OBJECT_ID('Products'), 1))")
            : Scalar<int>("SELECT CASE WHEN reltuples = 2 THEN 1 ELSE 0 END FROM pg_class WHERE relname = 'Products'"))
            .ShouldBe(1);
    }

    /// <summary>"Within a stage, they run in the order of their class names"</summary>
    [Test]
    public void Stages()
    {
        Run<CreateRoles>(profile: "Development").ShouldBe(string.Join(
            ",",
            Before,
            nameof(LogMigrationStart), "20241212100100: CreateRoles", nameof(RequirePrimaryKeys),
            nameof(LogMigrationStart), "20241212100200: CreateUsers", nameof(RequirePrimaryKeys),
            nameof(AddAdminRole),
            nameof(AddDevelopmentUser),
            nameof(LogEndOfRun)));

        Scalar<string>("SELECT \"Name\" FROM \"Users\"").ShouldBe("Ann");
        Messages("A migration starts").ShouldBe(2);
        Messages("The database is up to date").ShouldBe(1);

        // "The session's settings apply to the whole run". A stage after the migrations added this row.
        Scalar<string>("SELECT \"LockTimeout\" FROM \"Roles\"").ShouldBe(IsSqlServer ? "5000" : "5s");
    }

    [Test]
    public void StagesWithTargetVersion()
        => Run<CreateRoles>(runner => runner.MigrateUp(20241212100100)).ShouldBe(
            $"{Before},{nameof(LogMigrationStart)},20241212100100: CreateRoles,{nameof(RequirePrimaryKeys)},{After}");

    [Test]
    public void StagesWithoutPendingMigrations()
    {
        Run<CreateRoles>();
        Run<CreateRoles>().ShouldBe($"{Before},{After}");
        Messages("The database is up to date").ShouldBe(2);
        Scalar<int>("SELECT COUNT(*) FROM \"Roles\"").ShouldBe(1);
    }

    /// <summary>"If your application calls MigrateUp() only when HasMigrationsToApplyUp() returns true"</summary>
    [Test]
    public void HasMigrationsToApplyUpIgnoresMaintenance()
    {
        var pending = new List<bool>();
        Run<CreateRoles>(runner =>
        {
            pending.Add(runner.HasMigrationsToApplyUp());
            runner.MigrateUp();
        });
        Run<CreateRoles>(runner => pending.Add(runner.HasMigrationsToApplyUp()));
        pending.ShouldBe(new[] { true, false });
    }

    /// <summary>"BeforeAll runs before FluentMigrator creates its version table"</summary>
    [Test]
    public void BeforeAllRunsBeforeTheVersionTable()
    {
        var log = new List<string>();
        Run<CreateRoles>(log: log);
        var version = log.FindIndex(line => line.StartsWith("VersionMigration migrating", StringComparison.Ordinal));
        version.ShouldBeGreaterThan(log.FindIndex(line => line.StartsWith(nameof(SetLockTimeout) + " migrating", StringComparison.Ordinal)));
        version.ShouldBeLessThan(log.FindIndex(line => line.StartsWith(nameof(LogMigrationStart) + " migrating", StringComparison.Ordinal)));
    }

    /// <summary>"Put checks in Execute.WithConnection, as here. A preview skips it."</summary>
    [Test]
    public void PreviewSkipsTheCheck()
    {
        Sql("CREATE TABLE \"NoKey\" (\"Id\" int)");
        Run<CreateRoles>(preview: true).ShouldContain(nameof(RequirePrimaryKeys));
        Count("TABLES", "TABLE_NAME = 'Roles'").ShouldBe(0);
    }

    [Test]
    public void StagesDoNotRunOnRollback()
    {
        Run<CreateRoles>();
        Run<CreateRoles>(runner => runner.Rollback(1)).ShouldBeEmpty();
        Run<CreateRoles>(runner => runner.MigrateDown(0)).ShouldBeEmpty();
        Messages("The database is up to date").ShouldBe(1);
        Count("TABLES", "TABLE_NAME = 'Roles'").ShouldBe(0);
    }

    /// <summary>"If something fails, the run stops, and the later stages don't run"</summary>
    [TestCase(TransactionBehaviorOfRun.PerMigration)]
    [TestCase(TransactionBehaviorOfRun.PerSession)]
    public void StagesAfterAnError(TransactionBehaviorOfRun transactions)
    {
        Run<CreateRoles>(runner => runner.MigrateUp(20241212100100));
        Sql("CREATE TABLE \"NoKey\" (\"Id\" int)");

        var log = new List<string>();
        Should.Throw<InvalidOperationException>(() => Run<CreateRoles>(log: log, transactionPerSession: transactions == TransactionBehaviorOfRun.PerSession))
            .Message.ShouldBe("The table NoKey has no primary key");

        Migrated(log).ShouldBe($"{Before},{nameof(LogMigrationStart)},20241212100200: CreateUsers,{nameof(RequirePrimaryKeys)}");
        Messages("The database is up to date").ShouldBe(1);

        // "The migration before it stays applied, except with transaction per session"
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(transactions == TransactionBehaviorOfRun.PerSession ? 0 : 1);
    }

    [Test]
    public void BackupDatabase()
    {
        RequireSqlServer();

        Run<CreateOrders>().ShouldBe("BackupDatabase,20241212100300: CreateOrders");

        // "This writes a new backup file on every run, also when no migration is pending"
        Run<CreateOrders>().ShouldBe("BackupDatabase");

        const string Backup = "FROM msdb.dbo.backupset s JOIN msdb.dbo.backupmediafamily f ON f.media_set_id = s.media_set_id WHERE s.database_name = DB_NAME()";
        Scalar<int>($"SELECT COUNT(DISTINCT f.physical_device_name) {Backup} AND s.is_copy_only = 1").ShouldBe(2);
        foreach (var order in new[] { "MIN", "MAX" })
        {
            var file = Scalar<string>($"SELECT {order}(f.physical_device_name) {Backup}");
            file.ShouldMatch(@"docs_\w{32}_\d{8}_\d{6}_\d{3}\.bak$");
            Sql($"EXEC master.sys.xp_delete_file 0, N'{file}'");
        }

        Sql("DECLARE @database sysname = DB_NAME(); EXEC msdb.dbo.sp_delete_database_backuphistory @database");
    }

    /// <summary>"With transaction per session, every stage runs inside the session's transaction"</summary>
    [Test]
    public void BackupDatabaseWithTransactionPerSession()
    {
        RequireSqlServer();

        Should.Throw<Exception>(() => Run<CreateOrders>(transactionPerSession: true))
            .InnerException.Message.ShouldContain("Cannot perform a backup or restore operation within a transaction");
    }

    [TestCase("Production", "20241212100400: CreateInvoices,EnableQueryStore,UntaggedMaintenance", 1)]
    [TestCase("Development", "20241212100400: CreateInvoices,UntaggedMaintenance", 0)]
    [TestCase(null, "20241212100400: CreateInvoices,UntaggedMaintenance", 0)]
    public void EnableQueryStore(string tag, string migrated, int isOn)
    {
        RequireSqlServer();

        // The default of SQL Server 2022 is on.
        Sql("ALTER DATABASE CURRENT SET QUERY_STORE = OFF");
        Run<CreateInvoices>(tags: tag).ShouldBe(migrated);
        Scalar<int>("SELECT is_query_store_on FROM sys.databases WHERE name = DB_NAME()").ShouldBe(isOn);
    }

    [Test]
    public void InProcess()
    {
        RequireSqlServer();

        var log = new List<string>();
        Migrate(new ServiceCollection().AddMigrations(ConnectionString), log, typeof(CreateInvoices).Namespace);
        Migrated(log).ShouldBe("20241212100400: CreateInvoices,EnableQueryStore");
    }

    [Test]
    public void NamespaceFilter()
    {
        RequireSqlServer();

        var log = new List<string>();
        Migrate(new ServiceCollection().AddIdentityMigrations(ConnectionString), log);
        Migrated(log).ShouldBe("20241212100500: CreateLogins,DeleteExpiredLogins");
    }

    [Test]
    public void DeleteExpiredLogins()
    {
        Run<CreateLogins>(nested: true);
        Sql("INSERT INTO \"Logins\" (\"Token\", \"ExpiresAt\") VALUES ('old', '2020-01-01'), ('new', '2999-01-01')");
        Run<CreateLogins>(nested: true).ShouldBe("DeleteExpiredLogins");
        Scalar<string>("SELECT \"Token\" FROM \"Logins\"").ShouldBe("new");

        // Without the nested namespaces
        Run<CreateLogins>().ShouldBeEmpty();
    }

    /// <summary>"The run fails if the namespace has no other migrations"</summary>
    [Test]
    public void NamespaceWithOnlyMaintenanceMigrations()
        => Should.Throw<MissingMigrationsException>(() => Run<DeleteExpiredLogins>()).Message.ShouldBe("No migrations found");

    /// <summary>"Profiles aren't filtered by namespace"</summary>
    [Test]
    public void ProfilesAreNotFilteredByNamespace()
    {
        Sql("CREATE TABLE \"Roles\" (\"Name\" varchar(50) PRIMARY KEY)");
        Sql("CREATE TABLE \"Users\" (\"Name\" varchar(50) PRIMARY KEY, \"Role\" varchar(50))");
        Run<CreateLogins>(profile: "Development").ShouldBe("20241212100500: CreateLogins,AddDevelopmentUser");
    }

    public enum TransactionBehaviorOfRun
    {
        PerMigration,
        PerSession,
    }

    private int Messages(string message) => Scalar<int>($"SELECT COUNT(*) FROM audit.\"MigrationLog\" WHERE \"Message\" = '{message}'");

    /// <summary>Runs the migrations in the namespace of <typeparamref name="TMigration"/>, and returns what ran.</summary>
    private string Run<TMigration>(
        Action<IMigrationRunner> action = null,
        string profile = null,
        string tags = null,
        bool transactionPerSession = false,
        bool nested = false,
        bool preview = false,
        List<string> log = null)
    {
        log ??= new List<string>();
        var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => (IsSqlServer ? rb.AddSqlServer() : rb.AddPostgres())
                .WithGlobalConnectionString(ConnectionString)
                .ScanIn(typeof(TMigration).Assembly).For.All())
            .Configure<TypeFilterOptions>(o => o.NestedNamespaces = nested)
            .Configure<ProcessorOptions>(o => o.PreviewOnly = preview)
            .Configure<RunnerOptions>(o =>
            {
                o.Profile = profile;
                o.Tags = tags == null ? null : new[] { tags };
                o.TransactionPerSession = transactionPerSession;
            });
        Migrate(services, log, typeof(TMigration).Namespace, action);
        return Migrated(log);
    }

    private static void Migrate(IServiceCollection services, List<string> log, string @namespace = null, Action<IMigrationRunner> action = null)
    {
        if (@namespace != null)
        {
            services.Configure<TypeFilterOptions>(o => o.Namespace = @namespace);
        }

        using var provider = services.AddSingleton<ILoggerProvider>(new TextLineLoggerProvider(log)).BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        (action ?? (runner => runner.MigrateUp()))(scope.ServiceProvider.GetRequiredService<IMigrationRunner>());
    }

    /// <summary>The names in the log, without the migration that creates the version table.</summary>
    private static string Migrated(IEnumerable<string> log) => string.Join(
        ",",
        log.Select(line => Regex.Match(line, @"^(.+) migrating\b"))
            .Where(m => m.Success)
            .Select(m => m.Groups[1].Value)
            .Where(name => !name.StartsWith("Version", StringComparison.Ordinal)));
}
