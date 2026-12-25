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
using System.Linq;

using DocsExamples.ExecuteSql.BasicParameters;
using DocsExamples.ExecuteSql.BatchUpdate;
using DocsExamples.ExecuteSql.ConditionalData;
using DocsExamples.ExecuteSql.ConditionalSql;
using DocsExamples.ExecuteSql.DatabaseSpecificParameters;
using DocsExamples.ExecuteSql.DateParameter;
using DocsExamples.ExecuteSql.DescribedParameters;
using DocsExamples.ExecuteSql.DynamicSql;
using DocsExamples.ExecuteSql.EmbeddedScriptParameters;
using DocsExamples.ExecuteSql.EnvironmentParameters;
using DocsExamples.ExecuteSql.ErrorHandling;
using DocsExamples.ExecuteSql.EscapedParameters;
using DocsExamples.ExecuteSql.InjectionPrevention;
using DocsExamples.ExecuteSql.InjectionRisk;
using DocsExamples.ExecuteSql.MaintenanceMigration;
using DocsExamples.ExecuteSql.MissingStatus;
using DocsExamples.ExecuteSql.MultipleStatements;
using DocsExamples.ExecuteSql.PostgreSqlFeatures;
using DocsExamples.ExecuteSql.ProfileMigration;
using DocsExamples.ExecuteSql.QuotedParameter;
using DocsExamples.ExecuteSql.ScriptParameters;
using DocsExamples.ExecuteSql.SimpleStatements;
using DocsExamples.ExecuteSql.SqlServerFeatures;
using DocsExamples.ExecuteSql.TaggedMigration;
using DocsExamples.ExecuteSql.TenantScripts;
using DocsExamples.ExecuteSql.UpdateAtOnce;
using DocsExamples.ExecuteSql.UpdateInBatches;
using DocsExamples.ExecuteSql.ValidatedParameters;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/operations/execute-sql.md</c>.</summary>
public class ExecuteSqlExampleTests : DocumentationExampleTestBase
{
    public ExecuteSqlExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void SimpleStatements()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (IsActive bit, CreatedAt datetime)");
        Sql("INSERT INTO Users VALUES (0, '2022-12-31'), (0, '2023-01-01')");
        Sql("CREATE TABLE TempData (ProcessedAt datetime)");
        Sql("INSERT INTO TempData VALUES (DATEADD(day, -8, GETDATE())), (DATEADD(day, -6, GETDATE()))");

        MigrateUp<SimpleStatementsMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE IsActive = 1").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM TempData").ShouldBe(1);
    }

    [Test]
    public void MultipleStatements()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, OrderCount int)");
        Sql("INSERT INTO Users VALUES (1, NULL), (2, NULL)");
        Sql("CREATE TABLE Orders (UserId int)");
        Sql("INSERT INTO Orders VALUES (1), (1)");

        MigrateUp<MultipleStatementsMigration>();
        Scalar<int?>("SELECT OrderCount FROM Users WHERE Id = 1").ShouldBe(2);
        Scalar<int?>("SELECT OrderCount FROM Users WHERE Id = 2").ShouldBeNull();
    }

    [Test]
    public void DateParameter()
    {
        Sql($"CREATE TABLE Audit (CreatedAt {(IsSqlServer ? "datetime" : "timestamp")})");
        Sql("INSERT INTO Audit VALUES ('2001-01-01'), ('2999-01-01')");

        MigrateUp<DateParameterMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Audit").ShouldBe(1);
    }

    [Test]
    public void BasicParameters()
    {
        RequireSqlServer();
        MigrateUp<BasicParametersMigration>();
        Sql("INSERT INTO App_Users (Username) VALUES ('second')");
        Scalar<int>("SELECT COUNT(*) FROM App_Users WHERE Status = 'Active' AND CreatedAt IS NOT NULL").ShouldBe(2);
    }

    [Test]
    public void ScriptParameters()
    {
        RequireSqlServer();
        MigrateUp<ScriptParametersMigration>();
        Scalar<string>("SELECT Value FROM Config.AppSettings WHERE Name = 'Environment'").ShouldBe("Production");
    }

    [Test]
    public void EmbeddedScriptParameters()
    {
        RequireSqlServer();
        MigrateUp<EmbeddedScriptParametersMigration>();
        Scalar<string>("SELECT Name FROM Reporting.Regions").ShouldBe("North");
    }

    [Test]
    public void DescribedParameters()
    {
        RequireSqlServer();
        Sql("CREATE TABLE LargeDataTable (Id int, ProcessedAt datetime)");
        InsertNumbers("LargeDataTable", 2500, "Number, NULL");

        MigrateUp<DescribedParametersMigration>();
        Scalar<int>("SELECT COUNT(*) FROM LargeDataTable WHERE ProcessedAt IS NOT NULL").ShouldBe(2500);
    }

    [Test]
    public void DatabaseSpecificParameters()
    {
        Sql($"CREATE TABLE Users (Username varchar(50), Email varchar(50), CreatedAt {(IsSqlServer ? "datetime" : "timestamp")})");
        MigrateUp<DatabaseSpecificParametersMigration>();
        ExecutedSql.Count(sql => sql.Contains("SELECT TOP (100) *") && sql.Contains("DATEADD(day, -30, GETDATE())")).ShouldBe(IsSqlServer ? 1 : 0);
        ExecutedSql.Count(sql => sql.Contains("LIMIT 100") && sql.Contains("NOW() - INTERVAL '30 days'")).ShouldBe(IsSqlServer ? 0 : 1);
    }

    [Test]
    public void EscapedParameters()
    {
        RequirePostgreSql();
        Sql("CREATE TABLE Users (Username varchar(50))");
        Sql("CREATE TABLE DocumentationTable (Description varchar(200))");

        MigrateUp<EscapedParametersMigration>();
        Scalar<int>("SELECT COUNT(*) FROM DocumentationTable WHERE Description LIKE 'Use $(ParameterName) syntax%'").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM DocumentationTable WHERE Description LIKE 'Use $[ParameterName] syntax%'").ShouldBe(1);
        Scalar<string>("SELECT col_description('users'::regclass, 1)")
            .ShouldBe("This column was created using parameter $(ActualTableName)");
    }

    [TestCase(null, "Development", "300", "DEBUG", "10")]
    [TestCase("Production", "Production", "30", "ERROR", "100")]
    public void EnvironmentParameters(string variable, string environment, string timeout, string logLevel, string connections)
    {
        RequireSqlServer();
        Sql("CREATE TABLE AppSettings (SettingKey varchar(50), SettingValue varchar(50), Environment varchar(50))");

        var previous = Environment.GetEnvironmentVariable("ENVIRONMENT");
        Environment.SetEnvironmentVariable("ENVIRONMENT", variable);
        try
        {
            MigrateUp<EnvironmentParametersMigration>();
        }
        finally
        {
            Environment.SetEnvironmentVariable("ENVIRONMENT", previous);
        }

        Scalar<int>($"SELECT COUNT(*) FROM AppSettings WHERE Environment = '{environment}'").ShouldBe(3);
        Scalar<string>("SELECT SettingValue FROM AppSettings WHERE SettingKey = 'ConnectionTimeout'").ShouldBe(timeout);
        Scalar<string>("SELECT SettingValue FROM AppSettings WHERE SettingKey = 'LogLevel'").ShouldBe(logLevel);
        Scalar<string>("SELECT SettingValue FROM AppSettings WHERE SettingKey = 'MaxConnections'").ShouldBe(connections);
    }

    [Test]
    public void TenantScripts()
    {
        RequireSqlServer();
        const string schemas = "SELECT COUNT(*) FROM sys.schemas WHERE name LIKE 'Tenant[_]Tenant_'";

        MigrateUp<CreateMultiTenantSchema>();
        Scalar<int>(schemas).ShouldBe(3);
        Scalar<string>("SELECT Value FROM Tenant_TenantB.TenantB_Settings WHERE Name = 'TenantName'").ShouldBe("TenantB");

        Rollback<CreateMultiTenantSchema>();
        Scalar<int>(schemas).ShouldBe(0);
    }

    [TestCase("Staging", 30, 0)]
    [TestCase("Production", 365, 1)]
    public void ValidatedParameters(string environment, int retentionDays, int backupJobs)
    {
        RequireSqlServer();
        Sql("CREATE TABLE BackupJobs (TableName varchar(50))");
        Sql("CREATE PROCEDURE CreateBackupJob @TableName varchar(50) AS INSERT INTO BackupJobs VALUES (@TableName)");
        ValidatedParametersMigration.CurrentEnvironment = environment;

        MigrateUp<ValidatedParametersMigration>();
        Sql($"INSERT INTO {environment}_AuditLog (Action) VALUES ('test')");
        Scalar<int>($"SELECT DATEDIFF(day, CreatedAt, RetentionDate) FROM {environment}_AuditLog").ShouldBe(retentionDays);
        Scalar<string>($"SELECT Environment FROM {environment}_AuditLog").ShouldBe(environment);
        Scalar<int>("SELECT COUNT(*) FROM BackupJobs").ShouldBe(backupJobs);
    }

    [Test]
    public void ValidatedParametersRejectsAnUnknownEnvironment()
    {
        ValidatedParametersMigration.CurrentEnvironment = "x; DROP TABLE Users";
        Should.Throw<Exception>(() => MigrateUp<ValidatedParametersMigration>()).ToString().ShouldContain("Invalid environment");
    }

    [Test]
    public void ConditionalSql()
    {
        Sql($"CREATE TABLE Users (Email varchar(50), LastLogin {(IsSqlServer ? "datetime" : "timestamp")})");
        Sql("INSERT INTO Users VALUES ('a@company.com', NULL), ('b@example.com', NULL)");

        MigrateUp<ConditionalSqlMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE LastLogin IS NOT NULL").ShouldBe(1);
    }

    [Test]
    public void MissingStatus()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Status varchar(20), IsActive bit)");
        Sql("INSERT INTO Users VALUES (NULL, 1), (NULL, 0), ('Active', 1), ('Blocked', 1)");

        MigrateUp<MigrateUserData>();
        CheckStatus();

        Rollback<MigrateUserData>();
        CheckStatus();

        void CheckStatus()
        {
            Scalar<int>("SELECT COUNT(*) FROM Users WHERE Status = 'Active'").ShouldBe(2);
            Scalar<int>("SELECT COUNT(*) FROM Users WHERE Status = 'Inactive'").ShouldBe(1);
            Scalar<int>("SELECT COUNT(*) FROM Users WHERE Status = 'Blocked'").ShouldBe(1);
        }
    }

    [TestCase(10)]
    [TestCase(11000)]
    public void ConditionalData(int users)
    {
        RequireSqlServer();
        CheckUpdatedAt<ConditionalDataMigration>(users);
    }

    [Test]
    public void BatchUpdate() => CheckUpdatedAt<ComplexDataMigration>(IsSqlServer ? 6000 : 10);

    [Test]
    public void BatchesDontShareATransaction()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (IsActive bit, UpdatedAt datetime)");
        InsertNumbers("Users", 11000, "1, NULL");
        CheckTransactions<ComplexDataMigration>(3);

        Sql("UPDATE Users SET UpdatedAt = NULL; DELETE FROM VersionInfo");
        CheckTransactions<ConditionalDataMigration>(11);

        Sql("UPDATE Users SET IsActive = 0; DELETE FROM VersionInfo");
        CheckTransactions<ActivateUsers>(11);

        void CheckTransactions<TMigration>(int batches)
        {
            Sql("CREATE TABLE Batches (TransactionId bigint)");
            Sql("CREATE TRIGGER UserBatches ON Users AFTER UPDATE AS INSERT INTO Batches VALUES (CURRENT_TRANSACTION_ID())");
            MigrateUp<TMigration>();
            Sql("DROP TRIGGER UserBatches");
            Scalar<int>("SELECT COUNT(DISTINCT TransactionId) FROM Batches").ShouldBe(batches);
            Sql("DROP TABLE Batches");
        }
    }

    [TestCase("a@example.com", true)]
    [TestCase("no address", false)]
    public void ErrorHandling(string email, bool valid)
    {
        RequireSqlServer();
        const string constraints = "SELECT COUNT(*) FROM sys.check_constraints WHERE name = 'CK_Users_Email'";
        Sql("CREATE TABLE Users (Email varchar(50))");
        Sql($"INSERT INTO Users VALUES ('{email}')");

        if (!valid)
        {
            Should.Throw<Exception>(() => MigrateUp<ErrorHandlingMigration>()).ToString().ShouldContain("The error was The ALTER TABLE statement conflicted");
            Scalar<int>(constraints).ShouldBe(0);
            Scalar<int>("SELECT COUNT(*) FROM VersionInfo").ShouldBe(0);
            return;
        }

        MigrateUp<ErrorHandlingMigration>();
        Scalar<int>(constraints).ShouldBe(1);

        Rollback<ErrorHandlingMigration>();
        Scalar<int>(constraints).ShouldBe(0);
    }

    [Test]
    public void ErrorHandlingLeavesOtherDatabasesAlone()
    {
        RequirePostgreSql();
        MigrateUp<ErrorHandlingMigration>();
        Rollback<ErrorHandlingMigration>();
    }

    [Test]
    public void DynamicSqlKeepsTheColumnsThatWereThereBefore()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int)");
        Sql("CREATE TABLE Orders (Id int, CreatedBy nvarchar(100))");
        Sql("INSERT INTO Orders VALUES (1, 'someone')");
        Sql("CREATE TABLE [Odd]]Name] (Id int)");

        MigrateUp<DynamicSqlMigration>();
        Scalar<int>(Columns("Users")).ShouldBe(1);
        Scalar<int>(Columns("Orders")).ShouldBe(1);
        Scalar<int>(Columns("Odd]Name")).ShouldBe(1);
        Scalar<int>(Columns("VersionInfo")).ShouldBe(0);

        Rollback<DynamicSqlMigration>();
        Scalar<int>(Columns("Orders")).ShouldBe(1);

        static string Columns(string table)
            => $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = 'CreatedBy' AND TABLE_NAME = '{table}'";
    }

    [Test]
    public void SqlServerFeatures()
    {
        RequireSqlServer();
        const string catalogs = "SELECT COUNT(*) FROM sys.fulltext_catalogs WHERE name = 'DocumentCatalog'";

        MigrateUp<SqlServerFeaturesMigration>();
        Scalar<int>("SELECT CAST(is_read_committed_snapshot_on AS int) FROM sys.databases WHERE name = DB_NAME()").ShouldBe(1);
        Scalar<int>("SELECT CAST(snapshot_isolation_state AS int) FROM sys.databases WHERE name = DB_NAME()").ShouldBe(1);
        Scalar<int>(catalogs).ShouldBe(1);

        Rollback<SqlServerFeaturesMigration>();
        Scalar<int>(catalogs).ShouldBe(0);
    }

    [Test]
    public void PostgreSqlFeatures()
    {
        RequirePostgreSql();
        MigrateUp<PostgreSqlFeaturesMigration>();
        Scalar<int>("SELECT COUNT(*) FROM pg_extension WHERE extname = 'uuid-ossp'").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM pg_enum").ShouldBe(3);
    }

    [Test]
    public void UpdateAtOnce() => CheckIsActive<UpdateAtOnceMigration>();

    [Test]
    public void UpdateInBatches() => CheckIsActive<ActivateUsers>();

    [Test]
    public void InjectionRisk()
    {
        Sql("CREATE TABLE TempTable1 (Id int)");
        Sql("CREATE TABLE Users (Id int)");
        InjectionRiskMigration.TableName = "TempTable1; DROP TABLE Users";

        MigrateUp<InjectionRiskMigration>();
        Scalar<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE LOWER(TABLE_NAME) IN ('temptable1', 'users')").ShouldBe(0);
    }

    [TestCase("TempTable1", 0)]
    [TestCase("Users", 1)]
    public void InjectionPrevention(string table, int tables)
    {
        Sql($"CREATE TABLE {table} (Id int)");
        InjectionPreventionMigration.TableName = table;

        MigrateUp<InjectionPreventionMigration>();
        Scalar<int>($"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE LOWER(TABLE_NAME) = '{table.ToLowerInvariant()}'").ShouldBe(tables);
    }

    [Test]
    public void QuotedParameter()
    {
        Sql("CREATE TABLE Users (Status varchar(20))");
        Sql("INSERT INTO Users VALUES (NULL)");

        MigrateUp<QuotedParameterMigration>();
        Scalar<string>("SELECT Status FROM Users").ShouldBe("isn't active");
    }

    [Test]
    public void TaggedMigration()
    {
        Sql("CREATE TABLE UserSettings (Theme varchar(20))");
        Sql("INSERT INTO UserSettings VALUES (NULL), ('Dark'), ('Light')");
        const string dark = "SELECT COUNT(*) FROM UserSettings WHERE Theme = 'Dark'";

        MigrateUp<TaggedSqlMigration>();
        Scalar<int>(dark).ShouldBe(1);

        MigrateUp<TaggedSqlMigration>(o => o.Tags = ["DataMigration", "Production"]);
        Scalar<int>(dark).ShouldBe(2);
    }

    [Test]
    public void ProfileMigrationRunsOnlyForItsProfile()
    {
        RequireSqlServer();
        const string count = "SELECT COUNT(*) FROM Users";

        MigrateUp<DataSeedingSql>();
        Scalar<int>(count).ShouldBe(0);

        MigrateUp<DataSeedingSql>(o => o.Profile = "DataSeed");
        Scalar<int>(count).ShouldBe(2);

        // A profile runs every time.
        MigrateUp<DataSeedingSql>(o => o.Profile = "DataSeed");
        Scalar<int>(count).ShouldBe(2);
    }

    [Test]
    public void MaintenanceMigration()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int PRIMARY KEY)");
        Sql("CREATE TABLE [Odd]]Name] (Id int PRIMARY KEY)");
        InsertNumbers("Users", 1000, "Number");
        const string rebuilt = "SELECT COUNT(*) FROM sys.partitions p JOIN sys.indexes i ON i.object_id = p.object_id AND i.index_id = p.index_id "
            + "WHERE i.object_id = OBJECT_ID('Users') AND p.partition_id = ";
        var partition = Scalar<long>("SELECT partition_id FROM sys.partitions WHERE object_id = OBJECT_ID('Users')");

        MigrateUp<MaintenanceSql>();
        Scalar<int>(rebuilt + partition).ShouldBe(0, "The rebuild gives the index a new partition");
    }

    private void CheckIsActive<TMigration>()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (IsActive bit)");
        InsertNumbers("Users", 1500, "CASE Number % 3 WHEN 0 THEN 0 WHEN 1 THEN 1 END");

        MigrateUp<TMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE IsActive = 1").ShouldBe(1500);

        // Rolling back must not activate a user who was added later.
        Sql("INSERT INTO Users VALUES (0)");
        Rollback<TMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE IsActive = 0").ShouldBe(1);
    }

    private void CheckUpdatedAt<TMigration>(int users)
    {
        Sql($"CREATE TABLE Users (Id int, UpdatedAt {(IsSqlServer ? "datetime" : "timestamp")})");
        InsertNumbers("Users", users, "Number, CASE WHEN Number % 5 = 0 THEN '2001-01-01' END" + (IsSqlServer ? "" : "::timestamp"));
        CheckRows(users - users / 5);

        MigrateUp<TMigration>();
        CheckRows(0);

        Rollback<TMigration>();
        CheckRows(0);

        void CheckRows(int missing)
        {
            Scalar<int>("SELECT COUNT(*) FROM Users WHERE UpdatedAt IS NULL").ShouldBe(missing);
            Scalar<int>("SELECT COUNT(*) FROM Users WHERE UpdatedAt = '2001-01-01'").ShouldBe(users / 5);
        }
    }

    /// <summary>Inserts a row with <paramref name="values"/> for each <c>Number</c> from 1 to <paramref name="count"/>.</summary>
    private void InsertNumbers(string table, int count, string values)
        => Sql(IsSqlServer
            ? $"INSERT INTO {table} SELECT {values} FROM (SELECT TOP ({count}) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS Number "
                + "FROM sys.all_objects a CROSS JOIN sys.all_objects b) n"
            : $"INSERT INTO {table} SELECT {values} FROM generate_series(1, {count}) AS n(Number)");
}
