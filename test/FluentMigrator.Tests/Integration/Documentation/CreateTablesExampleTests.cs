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

using DocsExamples.CreateTables.AuditColumns;
using DocsExamples.CreateTables.BasicIndex;
using DocsExamples.CreateTables.BinaryTypes;
using DocsExamples.CreateTables.DatabaseSpecific;
using DocsExamples.CreateTables.DateTypes;
using DocsExamples.CreateTables.DefaultValues;
using DocsExamples.CreateTables.DropTables;
using DocsExamples.CreateTables.ForeignKeyColumn;
using DocsExamples.CreateTables.IdentityColumns;
using DocsExamples.CreateTables.IfNotExists;
using DocsExamples.CreateTables.LookupTable;
using DocsExamples.CreateTables.MeaningfulNames;
using DocsExamples.CreateTables.Nullability;
using DocsExamples.CreateTables.NumericTypes;
using DocsExamples.CreateTables.PrimaryKeys;
using DocsExamples.CreateTables.QueryIndexes;
using DocsExamples.CreateTables.SchemaTables;
using DocsExamples.CreateTables.SeparateConstraints;
using DocsExamples.CreateTables.SimpleTable;
using DocsExamples.CreateTables.SpecialTypes;
using DocsExamples.CreateTables.StringLengths;
using DocsExamples.CreateTables.StringTypes;
using DocsExamples.CreateTables.SystemMethodDefaults;
using DocsExamples.CreateTables.TableDescription;
using DocsExamples.CreateTables.UniqueColumns;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/operations/create-tables.md</c>.</summary>
public class CreateTablesExampleTests : DocumentationExampleTestBase
{
    public CreateTablesExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void SimpleTable()
    {
        MigrateUp<CreateSimpleTable>();
        Sql("INSERT INTO \"Users\" (\"Name\", \"Email\") VALUES ('Ada', 'ada@example.com')");
        Scalar<int>("SELECT \"Id\" FROM \"Users\"").ShouldBe(1);

        RollbackDeletes<CreateSimpleTable>("Users");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DropTables(bool ordersExists)
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int)");
        if (ordersExists)
        {
            Sql("CREATE TABLE \"Orders\" (\"Id\" int)");
        }

        MigrateUp<DropTables>();
        Count("TABLES", "TABLE_NAME IN ('Users', 'Orders')").ShouldBe(0);
    }

    [Test]
    public void NumericTypes()
    {
        MigrateUp<CreateProductsTable>();
        Type("Price").ShouldBe(IsSqlServer ? "decimal" : "numeric");
        Type("Weight").ShouldBe(IsSqlServer ? "float" : "double precision");
        Type("Quantity").ShouldBe("smallint");
        Type("LongId").ShouldBe("bigint");
        Type("Rating").ShouldBe("real");
        Type("IsActive").ShouldBe(Boolean);

        RollbackDeletes<CreateProductsTable>("Products");
    }

    [Test]
    public void StringTypes()
    {
        MigrateUp<CreateArticlesTable>();
        CheckType("Title", "nvarchar(255)", "character varying(255)");
        CheckType("Slug", "varchar(255)", "character varying(255)");
        CheckType("Content", "nvarchar(-1)", "text()");
        CheckType("Tags", "nvarchar(255)", "text()");

        RollbackDeletes<CreateArticlesTable>("Articles");
    }

    [Test]
    public void DateTypes()
    {
        MigrateUp<CreateEventsTable>();
        Type("CreatedAt").ShouldStartWith(DateTimeType);
        Type("EventDate").ShouldBe("date");
        Type("EventTime").ShouldStartWith("time");
        Type("Timestamp").ShouldStartWith(IsSqlServer ? "datetime2" : "timestamp without");
        Type("UtcOffset").ShouldBe(IsSqlServer ? "datetimeoffset" : "timestamp with time zone");

        RollbackDeletes<CreateEventsTable>("Events");
    }

    [Test]
    public void BinaryTypes()
    {
        MigrateUp<CreateFilesTable>();
        CheckType("Data", "varbinary(-1)", "bytea()");
        CheckType("Thumbnail", "varbinary(1000)", "bytea()");
        CheckType("Hash", "char(32)", "character(32)");

        RollbackDeletes<CreateFilesTable>("Files");
    }

    [Test]
    public void SpecialTypes()
    {
        MigrateUp<CreateMetadataTable>();
        Type("UniqueId").ShouldBe(IsSqlServer ? "uniqueidentifier" : "uuid");
        Type("XmlData").ShouldBe("xml");
        CheckType("JsonData", "nvarchar(-1)", "text()");
        Type("Currency").ShouldBe("money");

        RollbackDeletes<CreateMetadataTable>("Metadata");
    }

    [Test]
    public void Nullability()
    {
        MigrateUp<CreateUsersWithOptionalNames>();
        Sql("INSERT INTO \"Users\" (\"Id\", \"Name\", \"Email\") VALUES (1, 'Ada', 'ada@example.com')");
        ShouldFail("INSERT INTO \"Users\" (\"Id\", \"Name\") VALUES (2, 'Bob')", "Email");
        ShouldFail("INSERT INTO \"Users\" (\"Id\", \"Email\") VALUES (2, 'bob@example.com')", "Name");

        RollbackDeletes<CreateUsersWithOptionalNames>("Users");
    }

    [Test]
    public void PrimaryKeys()
    {
        MigrateUp<CreateTablesWithPrimaryKeys>();
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_TYPE = 'PRIMARY KEY' AND TABLE_NAME IN ('Users', 'Countries', 'OrderItems')").ShouldBe(3);
        Sql("INSERT INTO \"OrderItems\" VALUES (1, 1, 1), (1, 2, 1), (2, 1, 1)");
        ShouldFail("INSERT INTO \"OrderItems\" VALUES (1, 1, 5)", "PK_OrderItems");

        RollbackDeletes<CreateTablesWithPrimaryKeys>("Users", "Countries", "OrderItems");
    }

    [Test]
    public void UniqueColumns()
    {
        MigrateUp<CreateUsersWithUniqueColumns>();
        Sql("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('ada', 'ada@example.com')");
        ShouldFail("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('ada', 'other@example.com')", "IX_Users_Username");
        ShouldFail("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('other', 'ada@example.com')", "UQ_Users_Email");
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_TYPE = 'UNIQUE' AND TABLE_NAME = 'Users'").ShouldBe(0, "Unique() on a column creates an index");

        RollbackDeletes<CreateUsersWithUniqueColumns>("Users");
    }

    [Test]
    public void DefaultValues()
    {
        MigrateUp<CreateUsersWithDefaults>();
        Sql("INSERT INTO \"Users\" (\"Name\") VALUES ('Ada')");
        Scalar<int>($"SELECT COUNT(*) FROM \"Users\" WHERE \"IsActive\" = {True} AND \"CreatedAt\" IS NOT NULL AND \"Status\" = 'Pending' AND \"Priority\" = 1").ShouldBe(1);

        RollbackDeletes<CreateUsersWithDefaults>("Users");
    }

    [Test]
    public void SystemMethodDefaults()
    {
        MigrateUp<CreateAuditLogTable>();
        Sql("INSERT INTO \"AuditLog\" (\"Action\") VALUES ('Login'), ('Logout')");
        Scalar<int>("SELECT COUNT(DISTINCT \"EntryId\") FROM \"AuditLog\" WHERE \"Timestamp\" IS NOT NULL").ShouldBe(2);

        RollbackDeletes<CreateAuditLogTable>("AuditLog");
    }

    [Test]
    public void IdentityColumns()
    {
        MigrateUp<CreateTablesWithIdentity>();
        FirstId("Users").ShouldBe(1);
        FirstId("Orders").ShouldBe(IsSqlServer ? 1000 : 1);

        RollbackDeletes<CreateTablesWithIdentity>("Users", "Orders");

        int FirstId(string table)
        {
            Sql($"INSERT INTO \"{table}\" DEFAULT VALUES");
            return Scalar<int>($"SELECT \"Id\" FROM \"{table}\"");
        }
    }

    [Test]
    public void ForeignKeyColumn()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int PRIMARY KEY)");
        Sql("INSERT INTO \"Users\" VALUES (1)");

        MigrateUp<CreateOrdersWithForeignKey>();
        Sql("INSERT INTO \"Orders\" (\"UserId\", \"Total\") VALUES (1, 9.99)");
        ShouldFail("INSERT INTO \"Orders\" (\"UserId\", \"Total\") VALUES (2, 9.99)", "FK_Orders_Users");

        RollbackDeletes<CreateOrdersWithForeignKey>("Orders");
        Scalar<int>("SELECT COUNT(*) FROM \"Users\"").ShouldBe(1);
    }

    [Test]
    public void SeparateConstraints()
    {
        Sql("CREATE TABLE \"Departments\" (\"Id\" int PRIMARY KEY)");

        MigrateUp<CreateUsersThenConstraints>();
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_NAME IN ('PK_Users', 'UQ_Users_Username', 'UQ_Users_Email', 'FK_Users_Departments')").ShouldBe(4);

        RollbackDeletes<CreateUsersThenConstraints>("Users");
        Count("TABLES", "TABLE_NAME = 'Departments'").ShouldBe(1);
    }

    [Test]
    public void BasicIndex()
    {
        MigrateUp<CreateUsersWithIndex>();
        Indexes("Users").ShouldBe(2);

        RollbackDeletes<CreateUsersWithIndex>("Users");
    }

    [Test]
    public void SchemaTables()
    {
        MigrateUp<CreateHrTables>();
        Sql("INSERT INTO hr.\"Departments\" (\"Name\") VALUES ('IT')");
        Sql("INSERT INTO hr.\"Employees\" (\"Name\", \"DepartmentId\") VALUES ('Ada', 1)");
        ShouldFail("INSERT INTO hr.\"Employees\" (\"Name\", \"DepartmentId\") VALUES ('Bob', 2)", "FK_Employees_Departments");

        RollbackDeletes<CreateHrTables>("Departments", "Employees");
        Count("SCHEMATA", "SCHEMA_NAME = 'hr'").ShouldBe(0);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void IfNotExists(bool exists)
    {
        if (exists)
        {
            Sql("CREATE TABLE \"Projects\" (\"Id\" int)");
            Sql("INSERT INTO \"Projects\" VALUES (7)");
        }

        MigrateUp<CreateProjectsTable>();
        Count("COLUMNS", "TABLE_NAME = 'Projects'").ShouldBe(exists ? 1 : 4);
        Scalar<int>("SELECT COUNT(*) FROM \"Projects\"").ShouldBe(exists ? 1 : 0);
    }

    [Test]
    public void DatabaseSpecific()
    {
        MigrateUp<CreateConditionalTables>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(1);
        Count("TABLES", "TABLE_NAME = 'SqlServerSpecific'").ShouldBe(IsSqlServer ? 1 : 0);
        Count("TABLES", "TABLE_NAME = 'PostgresSpecific'").ShouldBe(IsSqlServer ? 0 : 1);
        Type(IsSqlServer ? "XmlData" : "JsonData").ShouldBe(IsSqlServer ? "xml" : "jsonb");

        RollbackDeletes<CreateConditionalTables>("Users", "SqlServerSpecific", "PostgresSpecific");
    }

    [Test]
    public void TableDescription()
    {
        MigrateUp<CreateDescribedTable>();
        if (!IsSqlServer)
        {
            // The query on the page must return only the description of the table.
            Sql("COMMENT ON COLUMN \"Users\".\"Id\" IS 'A column'");
        }

        // The queries on the page
        Scalar<int>($"SELECT COUNT(*) FROM ({DescriptionQuery()}) AS q").ShouldBe(1);
        Scalar<string>(DescriptionQuery()).ShouldBe("System users with authentication and profile information");

        RollbackDeletes<CreateDescribedTable>("Users");

        string DescriptionQuery() => IsSqlServer
            ? "SELECT value as description FROM fn_listextendedproperty('MS_Description', 'SCHEMA', 'dbo', 'TABLE', 'Users', NULL, NULL)"
            : "SELECT description FROM pg_description JOIN pg_class ON pg_description.objoid = pg_class.oid WHERE relname = 'Users' AND objsubid = 0";
    }

    [Test]
    public void MeaningfulNames()
    {
        MigrateUp<CreateUserProfiles>();
        Count("COLUMNS", "TABLE_NAME = 'UserProfiles' AND COLUMN_NAME IN ('UserId', 'DisplayName')").ShouldBe(2);

        RollbackDeletes<CreateUserProfiles>("UserProfiles");
    }

    [Test]
    public void StringLengths()
    {
        MigrateUp<CreateContactsTable>();
        CheckType("Email", "nvarchar(255)", "character varying(255)");
        CheckType("Notes", "nvarchar(-1)", "text()");

        RollbackDeletes<CreateContactsTable>("Contacts");
    }

    [Test]
    public void QueryIndexes()
    {
        MigrateUp<CreateOrdersWithIndexes>();
        Indexes("Orders").ShouldBe(3);

        RollbackDeletes<CreateOrdersWithIndexes>("Orders");
    }

    [Test]
    public void AuditColumns()
    {
        MigrateUp<CreateAuditedProducts>();
        Sql("INSERT INTO \"Products\" (\"Name\", \"Price\", \"CreatedBy\") VALUES ('Chair', 9.99, 1)");
        Scalar<int>($"SELECT COUNT(*) FROM \"Products\" WHERE \"CreatedAt\" IS NOT NULL AND \"UpdatedAt\" IS NULL AND \"IsDeleted\" = {False}").ShouldBe(1);

        RollbackDeletes<CreateAuditedProducts>("Products");
    }

    [Test]
    public void LookupTable()
    {
        MigrateUp<CreateOrderStatuses>();
        Scalar<int>($"SELECT COUNT(*) FROM \"OrderStatuses\" WHERE \"IsActive\" = {True}").ShouldBe(5);
        Scalar<string>("SELECT \"Name\" FROM \"OrderStatuses\" WHERE \"Id\" = 3").ShouldBe("Shipped");

        RollbackDeletes<CreateOrderStatuses>("OrderStatuses");
    }

    private void RollbackDeletes<TMigration>(params string[] tables)
    {
        Rollback<TMigration>();
        Count("TABLES", $"TABLE_NAME IN ('{string.Join("', '", tables)}')").ShouldBe(0);
    }

    private string Type(string column) => Scalar<string>($"SELECT DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = '{column}'");

    /// <summary>Compares the type and the length, which is -1 for MAX, and empty for types without a length.</summary>
    private void CheckType(string column, string sqlServer, string postgreSql)
        => Scalar<string>($"SELECT CONCAT(DATA_TYPE, '(', CHARACTER_MAXIMUM_LENGTH, ')') FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = '{column}'")
            .ShouldBe(IsSqlServer ? sqlServer : postgreSql);

    private void ShouldFail(string sql, string message) => Should.Throw<Exception>(() => Sql(sql)).Message.ShouldContain(message);
}
