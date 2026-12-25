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

using DocsExamples.Data.BasicDelete;
using DocsExamples.Data.BasicInsert;
using DocsExamples.Data.BasicUpdate;
using DocsExamples.Data.BulkData;
using DocsExamples.Data.ColumnMigration;
using DocsExamples.Data.DynamicUpdate;
using DocsExamples.Data.MixedUpdate;
using DocsExamples.Data.TypeConversion;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/operations/data.md</c>.</summary>
public class DataExampleTests : DocumentationExampleTestBase
{
    public DataExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    private string True => IsSqlServer ? "1" : "true";

    private string False => IsSqlServer ? "0" : "false";

    private string Boolean => IsSqlServer ? "bit" : "boolean";

    private string DateTimeType => IsSqlServer ? "datetime" : "timestamp";

    [Test]
    public void BasicInsert()
    {
        MigrateUp<BasicInsertOperations>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\"").ShouldBe(4);
        Scalar<int>($"SELECT COUNT(*) FROM \"Users\" WHERE \"IsActive\" = {False}").ShouldBe(1);

        Rollback<BasicInsertOperations>();
        Scalar<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void BasicUpdate()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, Name varchar(50), Email varchar(50), IsActive bit, UpdatedAt datetime, LastLoginAt datetime)");
        Sql("INSERT INTO Users VALUES (1, 'John Doe', 'john.doe@example.com', 1, NULL, NULL), (2, 'Jane', 'jane@company.com', 0, NULL, NULL)");

        MigrateUp<BasicUpdateOperations>();
        CheckUsers();

        Rollback<BasicUpdateOperations>();
        CheckUsers();

        void CheckUsers()
        {
            Scalar<int>("SELECT COUNT(*) FROM Users WHERE UpdatedAt IS NOT NULL").ShouldBe(2);
            Scalar<int>("SELECT Id FROM Users WHERE IsActive = 0").ShouldBe(1);
            Scalar<int>("SELECT Id FROM Users WHERE LastLoginAt IS NOT NULL").ShouldBe(2);
        }
    }

    [Test]
    public void DynamicUpdate()
    {
        Sql($"CREATE TABLE \"Configuration\" (\"Environment\" varchar(20), \"IsActive\" {Boolean}, \"MaxConnections\" int, \"Timeout\" int)");
        Sql($"INSERT INTO \"Configuration\" VALUES ('Production', {True}, 1, 1), ('Production', {False}, 1, 1), ('Test', {True}, 1, 1)");

        MigrateUp<DynamicUpdateOperations>();
        Scalar<int>("SELECT COUNT(*) FROM \"Configuration\" WHERE \"MaxConnections\" = 100 AND \"Timeout\" = 30").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM \"Configuration\" WHERE \"MaxConnections\" = 1 AND \"Timeout\" = 1").ShouldBe(2);
    }

    [Test]
    public void MixedUpdate()
    {
        Sql("CREATE TABLE \"Users\" (\"Department\" varchar(20), \"Status\" varchar(20))");
        Sql("INSERT INTO \"Users\" VALUES ('Sales', 'New'), ('Marketing', 'New'), ('IT', 'New')");

        MigrateUp<MixedUpdateOperations>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"Status\" = 'Active'").ShouldBe(1);
        Scalar<string>("SELECT \"Status\" FROM \"Users\" WHERE \"Department\" = 'IT'").ShouldBe("New");
    }

    [Test]
    public void BasicDelete()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int IDENTITY, Name varchar(50), Email varchar(50), IsActive bit, Department varchar(20), CreatedAt datetime)");
        Sql("INSERT INTO Users VALUES ('John Doe', 'john.doe@example.com', 1, 'IT', '2024-01-01'), "
            + "('Inactive in sales', NULL, 0, 'Sales', '2024-01-01'), ('Active in sales', NULL, 1, 'Sales', '2024-01-01'), "
            + "('Inactive in IT', NULL, 0, 'IT', '2024-01-01'), ('Old', NULL, 1, 'IT', '2019-12-31')");

        MigrateUp<BasicDeleteOperations>();
        Scalar<int>("SELECT COUNT(*) FROM Users").ShouldBe(2);
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE Name IN ('Active in sales', 'Inactive in IT')").ShouldBe(2);

        Rollback<BasicDeleteOperations>();
        Scalar<int>("SELECT COUNT(*) FROM Users").ShouldBe(3);
        Scalar<int>("SELECT COUNT(*) FROM Users WHERE Name = 'John Doe'").ShouldBe(1);
    }

    [Test]
    public void ColumnMigration()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, FirstName varchar(50), LastName varchar(50))");
        Sql("INSERT INTO Users VALUES (1, 'Ada', 'Lovelace'), (2, 'Ada', NULL), (3, NULL, 'Lovelace'), (4, NULL, NULL)");

        MigrateUp<DataColumnMigration>();
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 1").ShouldBe("Ada Lovelace");
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 2").ShouldBe("Ada");
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 3").ShouldBe("Lovelace");
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 4").ShouldBe("");

        Rollback<DataColumnMigration>();
        Scalar<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = 'FullName'").ShouldBe(0);
        Scalar<string>("SELECT FirstName FROM Users WHERE Id = 1").ShouldBe("Ada");
    }

    [Test]
    public void TypeConversion()
    {
        Sql("CREATE TABLE \"Products\" (\"Id\" int, \"PriceString\" varchar(50))");
        Sql("INSERT INTO \"Products\" VALUES (1, '12.50'), (2, '7'), (3, 'unknown'), (4, NULL), "
            + "(5, '12x50'), (6, '100000000.00'), (7, '99999999.995'), (8, '99999999.99')");

        MigrateUp<DataTypeConversions>();
        CheckPrice(1, 12.50m);
        CheckPrice(2, 7m);
        CheckPrice(3, 0m);
        CheckPrice(4, 0m);
        CheckPrice(5, 0m);
        CheckPrice(6, 0m);
        CheckPrice(7, 0m);
        CheckPrice(8, 99999999.99m);

        Rollback<DataTypeConversions>();
        Scalar<string>("SELECT \"PriceString\" FROM \"Products\" WHERE \"Id\" = 1").ShouldBe("12.50");

        void CheckPrice(int id, decimal price)
            => Scalar<decimal?>($"SELECT \"Price\" FROM \"Products\" WHERE \"Id\" = {id}").ShouldBe(price);
    }

    [Test]
    public void BulkData()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Categories (Id int IDENTITY, Name varchar(50), IsActive bit)");
        Sql("CREATE TABLE Products (Id int, CategoryId int, CategoryName varchar(50))");
        Sql("INSERT INTO Categories VALUES ('Books', 1)");
        Sql("INSERT INTO Products VALUES (1, NULL, 'Electronics'), (2, 1, 'Books')");

        MigrateUp<BulkDataOperations>();
        CheckProducts();

        Rollback<BulkDataOperations>();
        CheckProducts();

        // The rollback keeps the categories, so they are there already.
        MigrateUp<BulkDataOperations>();
        CheckProducts();

        void CheckProducts()
        {
            Scalar<int>("SELECT COUNT(*) FROM Categories").ShouldBe(3);
            Scalar<string>("SELECT c.Name FROM Products p JOIN Categories c ON c.Id = p.CategoryId WHERE p.Id = 1").ShouldBe("Electronics");
            Scalar<string>("SELECT c.Name FROM Products p JOIN Categories c ON c.Id = p.CategoryId WHERE p.Id = 2").ShouldBe("Books");
        }
    }
}
