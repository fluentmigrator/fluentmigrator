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

using DocsExamples.AutoReversing.AddColumns;
using DocsExamples.AutoReversing.ColumnChanges;
using DocsExamples.AutoReversing.CompleteExample;
using DocsExamples.AutoReversing.ConditionalReversal;
using DocsExamples.AutoReversing.CreateIndexes;
using DocsExamples.AutoReversing.CreateSchema;
using DocsExamples.AutoReversing.CreateTable;
using DocsExamples.AutoReversing.CustomDown;
using DocsExamples.AutoReversing.CustomSql;
using DocsExamples.AutoReversing.DataOperations;
using DocsExamples.AutoReversing.ForeignKeys;
using DocsExamples.AutoReversing.ReversalOrder;
using DocsExamples.AutoReversing.ReversalOrderDown;
using DocsExamples.AutoReversing.SchemaEvolution;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/migration-types/auto-reversing.md</c>.</summary>
public class AutoReversingExampleTests : DocumentationExampleTestBase
{
    public AutoReversingExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void CreateTable()
    {
        MigrateUp<CreateUserTable>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(1);

        Rollback<CreateUserTable>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void AddColumns()
    {
        const string added = "TABLE_NAME = 'Users' AND COLUMN_NAME IN ('FirstName', 'LastName', 'PhoneNumber')";
        Sql("CREATE TABLE \"Users\" (\"Id\" int)");
        Sql("INSERT INTO \"Users\" VALUES (1)");

        MigrateUp<AddUserColumns>();
        Count("COLUMNS", added).ShouldBe(3);

        Rollback<AddUserColumns>();
        Count("COLUMNS", added).ShouldBe(0);
        Scalar<int>("SELECT \"Id\" FROM \"Users\"").ShouldBe(1);
    }

    [Test]
    public void CreateIndexes()
    {
        const string insert = "INSERT INTO \"Users\" VALUES ('same', 'same')";
        Sql("CREATE TABLE \"Users\" (\"Username\" varchar(50), \"Email\" varchar(50))");
        Sql(insert);

        MigrateUp<AddUserIndexes>();
        Indexes("Users").ShouldBe(2);
        Should.Throw<Exception>(() => Sql(insert)).Message.ShouldContain("IX_Users_Username");

        Rollback<AddUserIndexes>();
        Indexes("Users").ShouldBe(0);
        Sql(insert);
    }

    [Test]
    public void ForeignKeys()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int PRIMARY KEY)");
        Sql("INSERT INTO \"Users\" VALUES (1), (2)");
        Sql("CREATE TABLE \"Orders\" (\"UserId\" int)");
        Sql("INSERT INTO \"Orders\" VALUES (1), (2)");

        MigrateUp<AddOrderForeignKeys>();
        Sql("DELETE FROM \"Users\" WHERE \"Id\" = 1");
        Scalar<int>("SELECT SUM(\"UserId\") FROM \"Orders\"").ShouldBe(2);

        Rollback<AddOrderForeignKeys>();
        Sql("DELETE FROM \"Users\"");
        Scalar<int>("SELECT SUM(\"UserId\") FROM \"Orders\"").ShouldBe(2);
    }

    [Test]
    public void CreateSchema()
    {
        MigrateUp<CreateReportingSchema>();
        Count("TABLES", "TABLE_SCHEMA = 'Reporting' AND TABLE_NAME = 'Reports'").ShouldBe(1);

        Rollback<CreateReportingSchema>();
        Count("SCHEMATA", "SCHEMA_NAME = 'Reporting'").ShouldBe(0);
    }

    [Test]
    public void CompleteExample()
    {
        const string created = "TABLE_NAME IN ('Categories', 'Products', 'Orders')";
        Sql("CREATE TABLE \"Users\" (\"Id\" int PRIMARY KEY)");

        MigrateUp<CreateOrdersSystem>();
        Count("TABLES", created).ShouldBe(3);
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_NAME IN ('FK_Products_Categories', 'FK_Orders_Users')").ShouldBe(2);

        Rollback<CreateOrdersSystem>();
        Count("TABLES", created).ShouldBe(0);
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(1);
    }

    [Test]
    public void DataOperations()
    {
        Sql("CREATE TABLE \"Settings\" (\"Name\" varchar(50), \"Value\" varchar(50))");
        Sql("INSERT INTO \"Settings\" VALUES ('SessionTimeout', '20'), ('LegacyLogin', 'false'), ('Theme', 'Dark')");

        MigrateUp<UpdateSettings>();
        Settings().ShouldBe("SessionTimeout=30, Theme=Dark");

        Rollback<UpdateSettings>();
        Settings().ShouldBe("LegacyLogin=false, SessionTimeout=20, Theme=Dark");

        string Settings()
            => Scalar<string>("SELECT STRING_AGG(CONCAT(\"Name\", '=', \"Value\"), ', ') "
                + (IsSqlServer ? "WITHIN GROUP (ORDER BY \"Name\") FROM \"Settings\"" : "FROM (SELECT * FROM \"Settings\" ORDER BY \"Name\") s"));
    }

    [Test]
    public void CustomSql()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, Username varchar(50), Status varchar(20))");
        Sql("INSERT INTO Users VALUES (1, 'ada', NULL), (2, 'bob', 'Blocked')");
        Sql("CREATE TABLE Orders (Id int, UserId int)");
        Sql("INSERT INTO Orders VALUES (1, 1), (2, 1)");
        Sql("CREATE TABLE AuditLog (Action varchar(100), Timestamp datetime)");

        MigrateUp<CustomSqlOperations>();
        Scalar<int>("SELECT OrderCount FROM UserOrderSummary WHERE Username = 'ada'").ShouldBe(2);
        Scalar<int>("SELECT OrderCount FROM UserOrderSummary WHERE Username = 'bob'").ShouldBe(0);
        CheckStatus();
        Sql("UPDATE Users SET Username = 'eve' WHERE Id = 2");
        Scalar<string>("SELECT Action FROM AuditLog").ShouldBe("Updated eve");

        Rollback<CustomSqlOperations>();
        Scalar<int>("SELECT COUNT(*) FROM sys.objects WHERE name IN ('UserOrderSummary', 'tr_Users_Audit')").ShouldBe(0);
        CheckStatus();

        void CheckStatus()
        {
            Scalar<string>("SELECT Status FROM Users WHERE Id = 1").ShouldBe("Active");
            Scalar<string>("SELECT Status FROM Users WHERE Id = 2").ShouldBe("Blocked");
        }
    }

    [Test]
    public void ColumnChanges()
    {
        Sql("CREATE TABLE \"Users\" (\"Username\" varchar(50) NOT NULL, \"Email\" varchar(255) NOT NULL)");
        Sql("INSERT INTO \"Users\" VALUES ('ada', 'ada@example.com')");

        MigrateUp<ModifyUserColumns>();
        CheckColumns(100, 320);

        Rollback<ModifyUserColumns>();
        CheckColumns(50, 255);

        MigrateUp<ModifyUserColumns>();
        Sql($"UPDATE \"Users\" SET \"Username\" = '{new string('x', 51)}'");
        Should.Throw<Exception>(() => Rollback<ModifyUserColumns>());

        void CheckColumns(int username, int email)
        {
            Length("Username").ShouldBe(username);
            Length("Email").ShouldBe(email);
            Scalar<string>("SELECT \"Username\" FROM \"Users\"").ShouldBe("ada");
        }

        int Length(string column)
            => Scalar<int>($"SELECT CHARACTER_MAXIMUM_LENGTH FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = '{column}'");
    }

    [Test]
    public void ReversalOrderIsTheSameAsTheDownThatThePageShows()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int PRIMARY KEY)");

        MigrateUp<CreateOrders>();
        Rollback<CreateOrders>();
        var generated = ExecutedSql.Where(sql => sql.Contains("Orders")).ToList();
        Count("TABLES", "TABLE_NAME = 'Orders'").ShouldBe(0);

        MigrateUp<CreateOrdersWithDown>();
        Rollback<CreateOrdersWithDown>();
        generated.Count.ShouldBe(3);
        ExecutedSql.Where(sql => sql.Contains("Orders")).ShouldBe(generated);
    }

    [Test]
    public void CustomDown()
    {
        RequireSqlServer();
        Sql("CREATE TABLE ArchivedAuditLog (Action varchar(100), Timestamp datetime, ArchivedAt datetime)");

        MigrateUp<CreateAuditLog>();
        Sql("INSERT INTO AuditLog (Action, Timestamp) VALUES ('Login', GETDATE())");

        Rollback<CreateAuditLog>();
        Count("TABLES", "TABLE_NAME = 'AuditLog'").ShouldBe(0);
        Scalar<int>("SELECT COUNT(*) FROM ArchivedAuditLog WHERE Action = 'Login' AND ArchivedAt IS NOT NULL").ShouldBe(1);
    }

    [Test]
    public void ConditionalReversal()
    {
        MigrateUp<ConditionalOperations>();
        // The primary key has an index too.
        Indexes("PlatformSpecificTable").ShouldBe(2);

        Rollback<ConditionalOperations>();
        ExecutedSql.Count(sql => sql.Contains("DROP INDEX")).ShouldBe(1);
        Count("TABLES", "TABLE_NAME = 'PlatformSpecificTable'").ShouldBe(0);
    }

    [Test]
    public void SchemaEvolution()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, FirstName varchar(50), LastName varchar(50), Email varchar(50))");
        Sql("INSERT INTO Users VALUES (1, 'Ada', 'Lovelace', 'ada@example.com'), (2, 'Bob', NULL, 'bob@example.com'), (3, NULL, NULL, 'eve@example.com')");

        MigrateUp<CreateV2Users>();
        Scalar<string>("SELECT FullName FROM V2.NewUsers WHERE LegacyUserId = 1").ShouldBe("Ada Lovelace");
        Scalar<string>("SELECT FullName FROM V2.NewUsers WHERE LegacyUserId = 2").ShouldBe("Bob");
        Scalar<int>("SELECT COUNT(*) FROM V2.NewUsers").ShouldBe(3);
        Sql("INSERT INTO V2.NewUsers (FullName, EmailAddress) VALUES ('New', 'new@example.com')");

        Rollback<CreateV2Users>();
        Scalar<int>("SELECT COUNT(*) FROM V2.NewUsers").ShouldBe(1);
        Scalar<string>("SELECT FullName FROM V2.NewUsers").ShouldBe("New");

        Rollback<CreateV2Users>();
        Count("SCHEMATA", "SCHEMA_NAME = 'V2'").ShouldBe(0);
        Scalar<int>("SELECT COUNT(*) FROM Users").ShouldBe(3);
    }

    /// <summary>Counts the rows of a view of <c>INFORMATION_SCHEMA</c>.</summary>
    private int Count(string view, string condition) => Scalar<int>($"SELECT COUNT(*) FROM INFORMATION_SCHEMA.{view} WHERE {condition}");

    private int Indexes(string table)
        => Scalar<int>(IsSqlServer
            ? $"SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID('{table}') AND name IS NOT NULL"
            : $"SELECT COUNT(*) FROM pg_indexes WHERE tablename = '{table}'");
}
