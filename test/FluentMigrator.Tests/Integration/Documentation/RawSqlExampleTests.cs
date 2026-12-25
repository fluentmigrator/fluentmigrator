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

using DocsExamples.RawSqlHelper.BasicInsert;
using DocsExamples.RawSqlHelper.ConditionalLogic;
using DocsExamples.RawSqlHelper.CrossDatabaseInsert;
using DocsExamples.RawSqlHelper.DatabaseDifferences;
using DocsExamples.RawSqlHelper.DataTransformation;
using DocsExamples.RawSqlHelper.DeleteConditions;
using DocsExamples.RawSqlHelper.DeleteWhere;
using DocsExamples.RawSqlHelper.Performance;
using DocsExamples.RawSqlHelper.PostgreSqlFunctions;
using DocsExamples.RawSqlHelper.SqlServerFunctions;
using DocsExamples.RawSqlHelper.UpdateSet;
using DocsExamples.RawSqlHelper.UpdateWhere;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/basics/raw-sql.md</c>, except the one for MySQL.</summary>
public class RawSqlExampleTests : DocumentationExampleTestBase
{
    public RawSqlExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    private string Guid => IsSqlServer ? "uniqueidentifier" : "uuid";

    /// <summary>The time that is <paramref name="hours"/> hours ago.</summary>
    private string Ago(int hours) => IsSqlServer ? $"DATEADD(hour, -{hours}, GETDATE())" : $"NOW() - INTERVAL '{hours} hours'";

    [Test]
    public void BasicInsert()
    {
        RequireSqlServer();
        Sql("CREATE TABLE AuditLog (Action varchar(50), Timestamp datetime, Username nvarchar(128), SessionId int)");

        MigrateUp<BasicInsertMigration>();
        Scalar<int>("SELECT COUNT(*) FROM AuditLog WHERE Username = SUSER_SNAME() AND SessionId > 0 "
            + "AND ABS(DATEDIFF(minute, Timestamp, GETUTCDATE())) < 5").ShouldBe(1);
    }

    [Test]
    public void SqlServerFunctions()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Events (EventId uniqueidentifier NOT NULL, EventTime datetime NOT NULL, MachineName nvarchar(128) NOT NULL, "
            + "DatabaseName nvarchar(128), ProcessId int NOT NULL)");

        MigrateUp<SqlServerFunctionsMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Events WHERE DatabaseName = DB_NAME()").ShouldBe(1);
    }

    [Test]
    public void PostgreSqlFunctions()
    {
        RequirePostgreSql();
        Sql("CREATE TABLE \"Events\" (\"EventId\" uuid NOT NULL, \"EventTime\" timestamp NOT NULL, \"Username\" text, "
            + "\"DatabaseName\" text, \"ProcessId\" int NOT NULL)");

        MigrateUp<PostgreSqlFunctionsMigration>();
        Scalar<int>("SELECT COUNT(*) FROM \"Events\" WHERE \"DatabaseName\" = current_database() AND \"Username\" = current_user").ShouldBe(1);
    }

    [Test]
    public void CrossDatabaseInsert()
    {
        MigrateUp<CrossDatabaseInsertMigration>();
        Scalar<int>("SELECT COUNT(*) FROM \"SystemEvents\"").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM \"SystemEvents\" WHERE \"EventType\" = 'SystemInitialized' AND \"Username\" = "
            + (IsSqlServer ? "SUSER_SNAME()" : "current_user")).ShouldBe(1);
    }

    [Test]
    public void UpdateSet()
    {
        Sql($"CREATE TABLE \"Users\" (\"Username\" varchar(50), \"IsActive\" {Boolean}, \"LoginCount\" int, "
            + $"\"LastLoginTime\" {DateTimeType}, \"ModifiedAt\" {DateTimeType})");
        Sql($"INSERT INTO \"Users\" VALUES ('admin', {True}, 4, NULL, NULL), ('former', {False}, 7, NULL, NULL)");

        MigrateUp<UpdateSetMigration>();
        Scalar<string>("SELECT \"Username\" FROM \"Users\" WHERE \"ModifiedAt\" IS NOT NULL").ShouldBe("admin");
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"ModifiedAt\" IS NOT NULL").ShouldBe(1);
        Scalar<int>("SELECT \"LoginCount\" FROM \"Users\" WHERE \"Username\" = 'admin'").ShouldBe(IsSqlServer ? 5 : 4);
        Scalar<int>("SELECT \"LoginCount\" FROM \"Users\" WHERE \"Username\" = 'former'").ShouldBe(7);
    }

    [Test]
    public void UpdateWhere()
    {
        Sql($"CREATE TABLE \"TempData\" (\"Id\" int, \"CreatedAt\" {DateTimeType}, \"IsArchived\" {Boolean})");
        Sql($"INSERT INTO \"TempData\" VALUES (1, {Ago(31 * 24)}, {False}), (2, {Ago(29 * 24)}, {False})");
        Sql($"CREATE TABLE \"Orders\" (\"Id\" int, \"Status\" varchar(20), \"CreatedAt\" {DateTimeType})");
        Sql($"INSERT INTO \"Orders\" VALUES (1, 'Pending', {Ago(25)}), (2, 'Pending', {Ago(23)}), (3, 'Shipped', {Ago(25)})");

        MigrateUp<UpdateWhereMigration>();
        Scalar<int>($"SELECT SUM(\"Id\") FROM \"TempData\" WHERE \"IsArchived\" = {True}").ShouldBe(1);
        Scalar<int>("SELECT SUM(\"Id\") FROM \"Orders\" WHERE \"Status\" = 'Expired'").ShouldBe(IsSqlServer ? 1 : 0);
    }

    [Test]
    public void DeleteWhere()
    {
        Sql($"CREATE TABLE \"AuditLog\" (\"Id\" int, \"CreatedAt\" {DateTimeType})");
        Sql($"INSERT INTO \"AuditLog\" VALUES (1, {Ago(190 * 24)}), (2, {Ago(170 * 24)})");

        MigrateUp<DeleteWhereMigration>();
        Scalar<int>("SELECT SUM(\"Id\") FROM \"AuditLog\"").ShouldBe(2);
    }

    [Test]
    public void DeleteConditions()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Sessions (Id int, IsActive bit, LastAccessed datetime, LoginAttempts int)");
        Sql($"INSERT INTO Sessions VALUES (1, 0, {Ago(3)}, 6), (2, 1, {Ago(3)}, 6), (4, 0, {Ago(1)}, 6), (8, 0, {Ago(3)}, 5)");
        Sql("CREATE TABLE Users (Id int, IsDeleted bit)");
        Sql("INSERT INTO Users VALUES (1, 1), (2, 0)");
        Sql("CREATE TABLE UserPreferences (UserId int)");
        Sql("INSERT INTO UserPreferences VALUES (1), (2)");

        MigrateUp<DeleteConditionsMigration>();
        Scalar<int>("SELECT SUM(Id) FROM Sessions").ShouldBe(2 + 4 + 8);
        Scalar<int>("SELECT SUM(UserId) FROM UserPreferences").ShouldBe(2);
    }

    [Test]
    public void ConditionalLogic()
    {
        Sql($"CREATE TABLE \"Users\" (\"Id\" {Guid}, \"Username\" varchar(50), \"Email\" varchar(50), \"CreatedAt\" {DateTimeType}, "
            + $"\"SecurityStamp\" varchar(36), \"IsActive\" {Boolean})");
        Sql("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('admin', 'earlier')");

        MigrateUp<AdvancedRawSqlMigration>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"Email\" = 'admin@company.com' AND \"CreatedAt\" IS NOT NULL "
            + $"AND {(IsSqlServer ? "LEN" : "LENGTH")}(\"SecurityStamp\") = 36").ShouldBe(1);

        Rollback<AdvancedRawSqlMigration>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\"").ShouldBe(1);
        Scalar<string>("SELECT \"Email\" FROM \"Users\"").ShouldBe("earlier");
    }

    [Test]
    public void DataTransformation()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Products (Id int, Name varchar(50), Slug varchar(50), UpdatedAt datetime)");
        Sql("INSERT INTO Products VALUES (1, 'Salt & Pepper', NULL, NULL), (2, 'Sugar', 'sweet', NULL)");
        Sql("CREATE TABLE Orders (Id int, Status varchar(20), Quantity int, UnitPrice decimal(10, 2), TotalAmount decimal(10, 2), Tax decimal(10, 2))");
        Sql("INSERT INTO Orders VALUES (1, 'Pending', 2, 50, NULL, NULL), (2, 'Pending', 2, 50, 90, 1), (3, 'Shipped', 2, 50, NULL, NULL)");

        MigrateUp<DataTransformationMigration>();
        Scalar<string>("SELECT Slug FROM Products WHERE Id = 1").ShouldBe("salt-and-pepper");
        Scalar<int>("SELECT COUNT(*) FROM Products WHERE Slug = 'sweet' AND UpdatedAt IS NULL").ShouldBe(1);
        Scalar<int>("SELECT Id FROM Orders WHERE TotalAmount = 100 AND Tax = 8").ShouldBe(1);
        Scalar<int>("SELECT Id FROM Orders WHERE TotalAmount = 90 AND Tax = 1").ShouldBe(2);
        Scalar<int>("SELECT Id FROM Orders WHERE TotalAmount IS NULL").ShouldBe(3);
    }

    [Test]
    public void DatabaseDifferences()
    {
        Sql($"CREATE TABLE \"Events\" (\"Id\" {Guid} NOT NULL, \"CreatedAt\" {DateTimeType} NOT NULL)");

        MigrateUp<DatabaseDifferencesMigration>();
        Scalar<int>("SELECT COUNT(*) FROM \"Events\"").ShouldBe(1);
    }

    [Test]
    public void Performance()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Status varchar(20), LastLoginTime datetime, IsOnline bit)");
        Sql("INSERT INTO Users VALUES ('LoggedIn', NULL, 0), ('LoggedIn', NULL, 0), ('LoggedOut', NULL, 0)");

        MigrateUp<PerformanceMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE Status = 'LoggedIn' AND IsOnline = 1 AND LastLoginTime IS NOT NULL").ShouldBe(2);
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE Status = 'LoggedOut' AND IsOnline = 0 AND LastLoginTime IS NULL").ShouldBe(1);
    }
}
