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

using DotNet.Testcontainers.Containers;
using System;
using System.Linq;

using DocsExamples.WithConnection.BasicExample;
using DocsExamples.WithConnection.BulkData;
using DocsExamples.WithConnection.DatabaseSpecific;
using DocsExamples.WithConnection.Logging;
using DocsExamples.WithConnection.Portability;
using DocsExamples.WithConnection.PreparedCommand;
using DocsExamples.WithConnection.StoredProcedure;
using DocsExamples.WithConnection.Validation;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/operations/with-connection.md</c>.</summary>
public class WithConnectionExampleTests : DocumentationExampleTestBase
{
    public WithConnectionExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [TestCase(1000, 5)]
    [TestCase(1001, 2002)]
    public void BasicExample(int activeUsers, int expectedMaxUsers)
    {
        Sql("CREATE TABLE Users (Active int)");
        Sql("CREATE TABLE Settings (MaxUsers int)");
        Sql("INSERT INTO Settings VALUES (5)");
        Sql("INSERT INTO Users VALUES (0)");

        // SQL Server inserts at most 1,000 rows with VALUES.
        Sql($"INSERT INTO Users VALUES {Rows(1, 500, _ => "(1)")}");
        Sql($"INSERT INTO Users VALUES {Rows(1, activeUsers - 500, _ => "(1)")}");

        MigrateUp<ExampleMigration>();
        Scalar<int>("SELECT MaxUsers FROM Settings").ShouldBe(expectedMaxUsers);

        Rollback<ExampleMigration>();
        Scalar<int>("SELECT MaxUsers FROM Settings").ShouldBe(1000);
    }

    [Test]
    public void BulkDataCopiesEveryRowAndRollsBackOnlyThose()
    {
        Sql("CREATE TABLE OldUsers (Id int PRIMARY KEY, Name varchar(50) NOT NULL, Email varchar(50))");
        Sql("CREATE TABLE NewUsers (LegacyId int, FullName varchar(50), EmailAddress varchar(50), "
            + $"CreatedDate {(IsSqlServer ? "datetime2" : "timestamp")})");

        Sql("INSERT INTO NewUsers (FullName) VALUES ('earlier')");

        // More rows than one batch, with a gap that is longer than one.
        Sql($"INSERT INTO OldUsers VALUES {Rows(1, 600, User)}");
        Sql($"INSERT INTO OldUsers VALUES {Rows(2601, 600, User)}");

        MigrateUp<BulkDataMigration>();
        Scalar<int>("SELECT COUNT(*) FROM NewUsers").ShouldBe(1201);
        Scalar<int>("SELECT COUNT(*) FROM OldUsers o JOIN NewUsers n ON n.LegacyId = o.Id AND n.FullName = o.Name "
            + "AND COALESCE(n.EmailAddress, '-') = COALESCE(o.Email, '-') AND n.CreatedDate IS NOT NULL").ShouldBe(1200);

        Sql("INSERT INTO NewUsers (FullName) VALUES ('later')");
        Rollback<BulkDataMigration>();
        Scalar<int>("SELECT COUNT(*) FROM NewUsers").ShouldBe(2);
        Scalar<int>("SELECT COUNT(*) FROM NewUsers WHERE FullName IN ('earlier', 'later')").ShouldBe(2);

        static string User(int id) => $"({id}, 'name{id}', {(id % 7 == 0 ? "NULL" : $"'{id}@example.com'")})";
    }

    [Test]
    public void StoredProcedure()
    {
        if (!IsSqlServer)
        {
            Assert.Ignore("The example is for SQL Server");
        }

        const string procedures = "SELECT COUNT(*) FROM sys.procedures WHERE name = 'ComplexDataMigration'";

        MigrateUp<StoredProcedureMigration>();
        Scalar<int>(procedures).ShouldBe(1);

        Rollback<StoredProcedureMigration>();
        Scalar<int>(procedures).ShouldBe(0);
    }

    [Test]
    public void DatabaseSpecific()
    {
        Sql("CREATE TABLE Users (Id int PRIMARY KEY)");

        MigrateUp<DatabaseSpecificMigration>();
        if (!IsSqlServer)
        {
            Scalar<int>("SELECT COUNT(*) FROM pg_extension WHERE extname = 'uuid-ossp'").ShouldBe(1);
        }

        Rollback<DatabaseSpecificMigration>();
    }

    [Test]
    public void ValidationSetsOnlyMissingValuesAndKeepsThemOnRollback()
    {
        Sql("CREATE TABLE Users (Id int, Email varchar(50), EmailVerified int)");
        Sql("INSERT INTO Users VALUES (1, 'a@example.com', 1), (2, 'b@example.com', 0), (3, 'c@example.com', NULL)");

        MigrateUp<ValidatedMigration>();
        CheckValues();

        Rollback<ValidatedMigration>();
        CheckValues();

        void CheckValues()
        {
            Scalar<int?>("SELECT EmailVerified FROM Users WHERE Id = 1").ShouldBe(1);
            Scalar<int?>("SELECT EmailVerified FROM Users WHERE Id = 2").ShouldBe(0);
            Scalar<int?>("SELECT EmailVerified FROM Users WHERE Id = 3").ShouldBe(0);
        }
    }

    [Test]
    public void ValidationStopsAtAnInvalidEmail()
    {
        Sql("CREATE TABLE Users (Id int, Email varchar(50), EmailVerified int)");
        Sql("INSERT INTO Users VALUES (1, '', NULL)");

        Should.Throw<Exception>(MigrateUp<ValidatedMigration>).ToString()
            .ShouldContain("1 users have invalid emails");
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE EmailVerified IS NULL").ShouldBe(1);
    }

    [Test]
    public void PreparedCommandInsertsEveryValue()
    {
        Sql("CREATE TABLE Tags (Name varchar(100))");
        PreparedCommandMigration.Values = ["short", new string('x', 100)];

        MigrateUp<PreparedCommandMigration>();
        Scalar<int>("SELECT COUNT(*) FROM Tags").ShouldBe(2);
        Scalar<int>("SELECT MAX(LENGTH(Name)) FROM Tags".Replace("LENGTH", IsSqlServer ? "LEN" : "LENGTH")).ShouldBe(100);
    }

    [Test]
    public void PreparedCommandRejectsAValueThatIsTooLong()
    {
        Sql("CREATE TABLE Tags (Name varchar(200))");
        PreparedCommandMigration.Values = ["short", new string('x', 101)];

        Should.Throw<Exception>(MigrateUp<PreparedCommandMigration>).ToString()
            .ShouldContain("is longer than 100 characters");
        Scalar<int>("SELECT COUNT(*) FROM Tags").ShouldBe(0);
    }

    [Test]
    public void Portability() => MigrateUp<PortabilityMigration>();

    [Test]
    public void Logging() => MigrateUp<LoggingMigration>();

    private static string Rows(int first, int count, Func<int, string> row)
        => string.Join(", ", Enumerable.Range(first, count).Select(row));
}
