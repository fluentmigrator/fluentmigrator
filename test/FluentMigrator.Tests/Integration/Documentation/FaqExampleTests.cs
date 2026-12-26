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
using System.Threading;
using System.Threading.Tasks;

using DocsExamples.Faq.AddUserTable;
using DocsExamples.Faq.AlterDatabase;
using DocsExamples.Faq.CircularForeignKeys;
using DocsExamples.Faq.ColumnBackup;
using DocsExamples.Faq.ColumnWithDefault;
using DocsExamples.Faq.ColumnWithForeignKey;
using DocsExamples.Faq.ConcurrentIndex;
using DocsExamples.Faq.IdentityInsert;
using DocsExamples.Faq.OnlineIndex;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Runner.Initialization;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

using ApplicationLocker = DocsExamples.Faq.ApplicationLocker;
using MaintenanceLock = DocsExamples.Faq.MaintenanceLock;
using MaintenanceScan = DocsExamples.Faq.MaintenanceScan;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/intro/faq.md</c>.</summary>
public class FaqExampleTests : DocumentationExampleTestBase
{
    public FaqExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void AddUserTable()
    {
        MigrateUp<AddUserTable>();
        Sql("INSERT INTO \"Users\" (\"Name\") VALUES ('Ann')");
        Scalar<int>("SELECT \"Id\" FROM \"Users\"").ShouldBe(1);

        Rollback<AddUserTable>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void MaintenanceScan()
    {
        RequireSqlServer();

        using var services = Services(
            global::DocsExamples.Faq.MaintenanceScan.MigrationServices.AddMigrations(new ServiceCollection(), ConnectionString),
            typeof(MaintenanceScan.MyMigration));
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
        Count("TABLES", "TABLE_NAME IN ('Migrated', 'Maintained')").ShouldBe(2);
    }

    [Test]
    public void ApplicationLocker()
    {
        RequireSqlServer();

        using (var services = LockedServices())
        using (var scope = services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
            Scalar<int>("SELECT Available FROM LockDuringMigration").ShouldBe(0, "the lock is held on another connection");
        }

        using (var services = LockedServices())
        using (var scope = services.CreateScope())
        {
            global::DocsExamples.Faq.ApplicationLocker.LatestVersion.Get(scope).ShouldBe(20241208100100);
        }

        LockIsAvailable().ShouldBeTrue();
    }

    [Test]
    public void ApplicationLockerWaitsForTheLock()
    {
        RequireSqlServer();

        using var connection = new SqlConnection(ConnectionString);
        connection.Open();
        using var command = new SqlCommand("EXEC sp_getapplock 'MyApp.Migrations', 'Exclusive', 'Session'", connection);
        command.ExecuteNonQuery();

        using var services = LockedServices(TimeSpan.FromSeconds(1));
        using var scope = services.CreateScope();
        Should.Throw<ApplicationLockException>(() => scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp())
            .InnerException.ShouldBeOfType<TimeoutException>();
        Count("TABLES", "TABLE_NAME = 'LockDuringMigration'").ShouldBe(0);
    }

    [Test]
    public async Task ApplicationLockerAsync()
    {
        RequireSqlServer();

        // Applications pool their connections, and a connection in the pool keeps a lock that nothing releases.
        var pooled = new SqlConnectionStringBuilder(ConnectionString) { Pooling = true }.ConnectionString;
        try
        {
            using var services = LockedServices(connectionString: pooled);
            using var scope = services.CreateScope();
            var locker = scope.ServiceProvider.GetRequiredService<IApplicationLocker>();
            var handle = await locker.AcquireLockAsync(CancellationToken.None);
            LockIsAvailable().ShouldBeFalse();
            await handle.DisposeAsync();
            LockIsAvailable().ShouldBeTrue();
        }
        finally
        {
            SqlConnection.ClearAllPools();
        }
    }

    [Test]
    public void MaintenanceLock()
    {
        RequireSqlServer();

        MigrateUp<MaintenanceLock.DbMigrationLockBefore>();
        Scalar<string>("SELECT Mode FROM LockDuringMigration").ShouldBe("Exclusive");
        ExecutedSql.ShouldContain("EXEC sp_releaseapplock 'MyApp', 'Session'");
    }

    [Test]
    public void AlterDatabase()
    {
        RequireSqlServer();
        const string options = "SELECT CONCAT(is_read_committed_snapshot_on, ' ', is_auto_update_stats_async_on) FROM sys.databases WHERE name = DB_NAME()";

        MigrateUp<SetDatabaseOptions>();
        Scalar<string>(options).ShouldBe("1 1");

        Rollback<SetDatabaseOptions>();
        Scalar<string>(options).ShouldBe("0 0");
    }

    /// <summary>The FAQ says that <c>GO</c> separates batches on SQL Server.</summary>
    [Test]
    public void GoSeparatesBatches()
    {
        RequireSqlServer();

        MigrateUp<BatchMigration>();
        Count("VIEWS", "TABLE_NAME IN ('FirstView', 'SecondView')").ShouldBe(2);
    }

    [Test]
    public void OnlineIndex()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" varchar(100))");

        MigrateUp<AddEmailIndex>();
        Indexes("Users").ShouldBe(1);
        if (IsSqlServer)
        {
            ExecutedSql.ShouldContain(sql => sql.Contains("ONLINE=ON"));
        }

        Rollback<AddEmailIndex>();
        Indexes("Users").ShouldBe(0);
    }

    [Test]
    public void ColumnWithForeignKey()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int NOT NULL PRIMARY KEY)");
        Sql("CREATE TABLE \"Orders\" (\"Id\" int)");
        Sql("INSERT INTO \"Orders\" VALUES (7)");

        MigrateUp<AddOrderUser>();
        ShouldFail(() => Sql("UPDATE \"Orders\" SET \"UserId\" = 1"), "FK_Orders_Users");

        Rollback<AddOrderUser>();
        Count("COLUMNS", "TABLE_NAME = 'Orders'").ShouldBe(1);
        Scalar<int>("SELECT \"Id\" FROM \"Orders\"").ShouldBe(7);
    }

    [Test]
    public void ColumnWithDefault()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int)");
        Sql("INSERT INTO \"Users\" VALUES (1)");

        MigrateUp<AddIsActive>();
        Scalar<int>($"SELECT COUNT(*) FROM \"Users\" WHERE \"IsActive\" = {True}").ShouldBe(1);

        Rollback<AddIsActive>();
        Count("COLUMNS", "TABLE_NAME = 'Users'").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM \"Users\"").ShouldBe(1);
    }

    [Test]
    public void ColumnBackup()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int)");
        Sql("INSERT INTO \"Users\" VALUES (1), (2)");
        MigrateUp<AddPhoneNumber>();
        Sql("UPDATE \"Users\" SET \"PhoneNumber\" = '555' WHERE \"Id\" = 2");

        Rollback<AddPhoneNumber>();
        Count("COLUMNS", "TABLE_NAME = 'Users'").ShouldBe(1);
        Scalar<string>("SELECT \"PhoneNumber\" FROM \"Users_PhoneNumber_Backup\" WHERE \"Id\" = 2").ShouldBe("555");
        Scalar<int>("SELECT COUNT(*) FROM \"Users_PhoneNumber_Backup\"").ShouldBe(1);
    }

    [Test]
    public void CircularForeignKeys()
    {
        MigrateUp<CreateUsersAndDepartments>();
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_NAME IN ('FK_Departments_Users', 'FK_Users_Departments')").ShouldBe(2);

        Rollback<CreateUsersAndDepartments>();
        Count("TABLES", "TABLE_NAME IN ('Users', 'Departments')").ShouldBe(0);
    }

    [Test]
    public void IdentityInsert()
    {
        MigrateUp<CreateUsersWithAdmin>();
        Sql("INSERT INTO \"Users\" (\"Username\") VALUES ('ann')");
        Scalar<int>("SELECT \"Id\" FROM \"Users\" WHERE \"Username\" = 'admin'").ShouldBe(1);
        Scalar<int>("SELECT \"Id\" FROM \"Users\" WHERE \"Username\" = 'ann'").ShouldBe(2);

        Rollback<CreateUsersWithAdmin>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void ConcurrentIndex()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" varchar(100))");

        MigrateUp<AddUsersEmailIndex>();
        Indexes("Users").ShouldBe(1);

        Rollback<AddUsersEmailIndex>();
        Indexes("Users").ShouldBe(0);
    }

    private static ServiceProvider Services(IServiceCollection services, Type migration)
        => services
            .Configure<TypeFilterOptions>(o => o.Namespace = migration.Namespace)
            .BuildServiceProvider(true);

    private static void ShouldFail(Action action, string message) => Should.Throw<Exception>(action).Message.ShouldContain(message);

    private ServiceProvider LockedServices(TimeSpan? timeout = null, string connectionString = null)
    {
        var services = global::DocsExamples.Faq.ApplicationLocker.MigrationServices.AddMigrations(new ServiceCollection(), connectionString ?? ConnectionString);
        if (timeout.HasValue)
        {
            services.Configure<ApplicationLockerOptions>(o => o.AcquireTimeout = timeout.Value);
        }

        return Services(services, typeof(ApplicationLocker.MyMigration));
    }

    private bool LockIsAvailable() => Scalar<int>("SELECT APPLOCK_TEST('public', 'MyApp.Migrations', 'Exclusive', 'Session')") == 1;

    /// <summary>SQL Server wants <c>CREATE VIEW</c> to be the first statement of a batch.</summary>
    [Migration(1)]
    public class BatchMigration : Migration
    {
        public override void Up()
        {
            Execute.Sql("CREATE VIEW FirstView AS SELECT 1 AS Number;\nGO\nCREATE VIEW SecondView AS SELECT 2 AS Number;");
        }

        public override void Down()
        {
        }
    }
}
