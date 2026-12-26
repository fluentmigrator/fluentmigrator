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

using DocsExamples.Columns.AddColumns;
using DocsExamples.Columns.AdditionalDescriptions;
using DocsExamples.Columns.ColumnDescriptions;
using DocsExamples.Columns.ColumnIndexes;
using DocsExamples.Columns.ComputedColumn;
using DocsExamples.Columns.DataTypes;
using DocsExamples.Columns.DescriptionDictionary;
using DocsExamples.Columns.DescriptionPatterns;
using DocsExamples.Columns.ExistingRows;
using DocsExamples.Columns.ExistingRowsByDatabase;
using DocsExamples.Columns.ExistingRowsCalculated;
using DocsExamples.Columns.ExistingRowsNullable;
using DocsExamples.Columns.ModifyColumns;
using DocsExamples.Columns.NullabilityAndDefaults;
using DocsExamples.Columns.PrimaryKeys;
using DocsExamples.Columns.RemoveColumns;
using DocsExamples.Columns.SparseAndRowGuid;
using DocsExamples.Columns.StoredComputedColumn;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/basics/columns.md</c>.</summary>
public class ColumnsExampleTests : DocumentationExampleTestBase
{
    public ColumnsExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void AddColumns()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int NOT NULL)");
        Sql("INSERT INTO \"Users\" VALUES (1)");

        MigrateUp<AddContactColumns>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"CreatedAt\" IS NOT NULL AND \"Email\" IS NULL AND \"PhoneNumber\" IS NULL").ShouldBe(1);

        Rollback<AddContactColumns>();
        Columns("Users").ShouldBe(1);
        Scalar<int>("SELECT COUNT(*) FROM \"Users\"").ShouldBe(1);
    }

    [Test]
    public void ModifyColumns()
    {
        Sql("CREATE TABLE \"Products\" (\"Id\" int NOT NULL, \"Quantity\" int NOT NULL, \"Description\" varchar(500) NOT NULL)");
        Sql($"CREATE TABLE \"Users\" (\"Id\" int NOT NULL, \"IsActive\" {Boolean} NULL)");
        Sql("INSERT INTO \"Products\" VALUES (1, 5, 'Chair')");
        Sql($"INSERT INTO \"Users\" VALUES (1, NULL), (2, {False})");

        MigrateUp<ModifyColumns>();
        Type("Products", "Quantity").ShouldBe("bigint");
        Scalar<int>("SELECT \"Quantity\" FROM \"Products\"").ShouldBe(5);
        Sql("INSERT INTO \"Products\" VALUES (2, 7, NULL)");
        Sql("INSERT INTO \"Users\" (\"Id\") VALUES (3)");
        ShouldFail("INSERT INTO \"Users\" VALUES (4, NULL)", "IsActive");
        Scalar<int>($"SELECT COUNT(*) FROM \"Users\" WHERE \"IsActive\" = {True} AND \"Id\" IN (1, 3)").ShouldBe(2);
        Scalar<int>($"SELECT COUNT(*) FROM \"Users\" WHERE \"IsActive\" = {False} AND \"Id\" = 2").ShouldBe(1);

        Rollback<ModifyColumns>();
        Type("Products", "Quantity").ShouldBe("int" + (IsSqlServer ? "" : "eger"));
        Scalar<string>("SELECT \"Description\" FROM \"Products\" WHERE \"Id\" = 1").ShouldBe("Chair");
        ShouldFail("INSERT INTO \"Products\" VALUES (3, 1, NULL)", "Description");
        Sql("INSERT INTO \"Users\" (\"Id\") VALUES (5)");
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"Id\" = 5 AND \"IsActive\" IS NULL").ShouldBe(1, "the default value is gone");
    }

    [Test]
    public void RemoveColumns()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int NOT NULL, \"ObsoleteField\" varchar(100) NULL)");
        Sql("INSERT INTO \"Users\" VALUES (1, 'x')");

        MigrateUp<RemoveObsoleteColumn>();
        Columns("Users").ShouldBe(1);

        Rollback<RemoveObsoleteColumn>();
        Length("Users", "ObsoleteField").ShouldBe(100);
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"ObsoleteField\" IS NULL").ShouldBe(1);
    }

    [Test]
    public void DataTypes()
    {
        MigrateUp<CreateSamples>();
        Type("Samples", "StringCol").ShouldBe(IsSqlServer ? "nvarchar" : "character varying");
        Length("Samples", "StringCol").ShouldBe(100);
        Type("Samples", "AnsiStringCol").ShouldBe(IsSqlServer ? "varchar" : "character varying");
        Type("Samples", "TextCol").ShouldBe(IsSqlServer ? "nvarchar" : "text");
        Length("Samples", "TextCol").ShouldBe(IsSqlServer ? -1 : 0, "no length limit");
        Type("Samples", "IntCol").ShouldBe(IsSqlServer ? "int" : "integer");
        Type("Samples", "LongCol").ShouldBe("bigint");
        Type("Samples", "ShortCol").ShouldBe("smallint");
        Type("Samples", "ByteCol").ShouldBe(IsSqlServer ? "tinyint" : "smallint");
        Type("Samples", "DecimalCol").ShouldBe(IsSqlServer ? "decimal" : "numeric");
        Type("Samples", "MoneyCol").ShouldBe("money");
        Type("Samples", "FloatCol").ShouldBe("real");
        Type("Samples", "DoubleCol").ShouldBe(IsSqlServer ? "float" : "double precision");
        Type("Samples", "DateCol").ShouldBe("date");
        Type("Samples", "DateTimeCol").ShouldStartWith(DateTimeType);
        Type("Samples", "DateTime2Col").ShouldStartWith(IsSqlServer ? "datetime2" : "timestamp");
        Type("Samples", "TimeCol").ShouldStartWith("time");
        Type("Samples", "BoolCol").ShouldBe(Boolean);
        Type("Samples", "GuidCol").ShouldBe(IsSqlServer ? "uniqueidentifier" : "uuid");
        Type("Samples", "BinaryCol").ShouldBe(IsSqlServer ? "varbinary" : "bytea");
        Type("Samples", "BlobCol").ShouldBe(IsSqlServer ? "varbinary" : "bytea");
        Length("Samples", "BlobCol").ShouldBe(IsSqlServer ? -1 : 0, "no length limit");
        Type("Samples", "XmlCol").ShouldBe("xml");
        Type("Samples", "JsonCol").ShouldBe(IsSqlServer ? null : "jsonb");
        Type("Samples", "EnumCol").ShouldBeNull();

        // "A column that you create is NOT NULL unless you call Nullable()"
        Count("COLUMNS", "TABLE_NAME = 'Samples' AND IS_NULLABLE = 'YES' AND COLUMN_NAME NOT IN ('XmlCol', 'JsonCol')").ShouldBe(0);

        RollbackDeletes<CreateSamples>("Samples");
    }

    [Test]
    public void NullabilityAndDefaults()
    {
        MigrateUp<CreateProductsWithDefaults>();
        Sql("INSERT INTO \"Products\" DEFAULT VALUES");
        Scalar<int>("SELECT COUNT(*) FROM \"Products\" WHERE \"Name\" = 'Unknown' AND \"CreatedAt\" IS NOT NULL AND \"Count\" = 0").ShouldBe(1);
        Sql("INSERT INTO \"Products\" (\"Count\") VALUES (NULL)");
        ShouldFail("INSERT INTO \"Products\" (\"Name\") VALUES (NULL)", "Name");

        RollbackDeletes<CreateProductsWithDefaults>("Products");
    }

    [Test]
    public void PrimaryKeys()
    {
        MigrateUp<CreateTablesWithKeys>();
        Sql("INSERT INTO \"Users\" DEFAULT VALUES");
        Scalar<int>("SELECT \"Id\" FROM \"Users\"").ShouldBe(1);
        Sql("INSERT INTO \"Countries\" VALUES ('NL')");
        ShouldFail("INSERT INTO \"Countries\" VALUES ('NL')", "PK_Countries");
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_TYPE = 'PRIMARY KEY' AND TABLE_NAME IN ('Users', 'Countries')").ShouldBe(2);

        RollbackDeletes<CreateTablesWithKeys>("Users", "Countries");
    }

    [Test]
    public void ColumnIndexes()
    {
        MigrateUp<CreateUsersWithColumnIndexes>();
        Indexes("Users").ShouldBe(2);
        Sql("INSERT INTO \"Users\" VALUES ('Lovelace', 'ada@example.com'), ('Lovelace', 'annabella@example.com')");
        ShouldFail("INSERT INTO \"Users\" VALUES ('Byron', 'ada@example.com')", "IX_Users_Email");

        RollbackDeletes<CreateUsersWithColumnIndexes>("Users");
    }

    [Test]
    public void ComputedColumn()
    {
        RequireSqlServer();

        MigrateUp<CreateOrdersWithTotal>();
        Sql("INSERT INTO \"Orders\" (\"Subtotal\", \"Tax\") VALUES (10, 2.10)");
        Scalar<decimal>("SELECT \"Total\" FROM \"Orders\"").ShouldBe(12.10m);

        RollbackDeletes<CreateOrdersWithTotal>("Orders");
    }

    [Test]
    public void StoredComputedColumn()
    {
        MigrateUp<CreateProductsWithSearchName>();
        Sql("INSERT INTO \"Products\" (\"Name\") VALUES ('Chair')");
        Scalar<string>("SELECT \"SearchName\" FROM \"Products\"").ShouldBe("CHAIR");
        Scalar<int>(IsSqlServer
            ? "SELECT COUNT(*) FROM sys.computed_columns WHERE name = 'SearchName' AND is_persisted = 1"
            : "SELECT COUNT(*) FROM pg_attribute WHERE attname = 'SearchName' AND attgenerated = 's'").ShouldBe(1);

        RollbackDeletes<CreateProductsWithSearchName>("Products");
    }

    [Test]
    public void ColumnDescriptions()
    {
        Sql("CREATE TABLE \"Orders\" (\"Status\" varchar(20) NOT NULL)");

        MigrateUp<DescribeColumns>();
        Description("Users", "Email").ShouldBe("User's primary email address for authentication");
        Description("Users", "CreatedAt").ShouldBe("Timestamp when the user account was created");
        Description("Orders", "Status").ShouldBe("Current order status: Pending, Processing, Shipped, or Delivered");
        Length("Orders", "Status").ShouldBe(50);

        RollbackDeletes<DescribeColumns>("Users");
        Length("Orders", "Status").ShouldBe(20);
        Description("Orders", "Status").ShouldBeNull();
    }

    [Test]
    public void AdditionalDescriptions()
    {
        MigrateUp<CreateProductsWithMetadata>();
        Description("Products", "Price").ShouldBe(
            "Description:Product price in USD\nCurrency:USD\nLastUpdated:2024-01-01\nValidationRule:Must be positive value");

        RollbackDeletes<CreateProductsWithMetadata>("Products");
    }

    [Test]
    public void DescriptionDictionary()
    {
        MigrateUp<CreateExternalData>();
        Description("ExternalData", "ExternalId").ShouldBe(
            "Description:Unique identifier from external system\nDataSource:External API\nRefreshFrequency:Daily\nOwner:DataTeam\nSensitivityLevel:Internal");

        RollbackDeletes<CreateExternalData>("ExternalData");
    }

    [Test]
    public void DescriptionPatterns()
    {
        MigrateUp<CreateDocumentedTables>();
        Description("Configuration", "Setting").ShouldEndWith("\nEnvironment:Production\nExample:timeout=30000");
        Description("Analytics", "MetricValue").ShouldContain("\nFormula:SUM(revenue) / COUNT(orders)\n");
        Description("Employees", "Salary").ShouldStartWith("Description:Employee annual salary\nRange:30000-200000\n");

        RollbackDeletes<CreateDocumentedTables>("Configuration", "Analytics", "Employees");
    }

    [Test]
    public void ExistingRows()
    {
        CreateTableWithRow("Users");

        MigrateUp<AddLastLoginDate>();
        Scalar<DateTime>("SELECT \"LastLoginDate\" FROM \"Users\"").TimeOfDay.ShouldBe(TimeSpan.Zero);
        ShouldFail("INSERT INTO \"Users\" (\"Id\") VALUES (2)", "LastLoginDate");

        RollbackDeletesColumn<AddLastLoginDate>("Users");
    }

    [Test]
    public void ExistingRowsNullable()
    {
        CreateTableWithRow("Products");

        MigrateUp<AddOptionalField>();
        Scalar<string>("SELECT \"Category\" FROM \"Products\"").ShouldBe("Uncategorized");

        // "The value is for existing rows only"
        Sql("INSERT INTO \"Products\" (\"Id\") VALUES (2)");
        Scalar<int>("SELECT COUNT(*) FROM \"Products\" WHERE \"Id\" = 2 AND \"Category\" IS NULL").ShouldBe(1);

        RollbackDeletesColumn<AddOptionalField>("Products");
    }

    [Test]
    public void ExistingRowsByDatabase()
    {
        CreateTableWithRow("Orders");

        MigrateUp<AddTimestampField>();
        Columns("Orders").ShouldBe(2);
        Scalar<DateTime>("SELECT \"CreatedAt\" FROM \"Orders\"").Year.ShouldBeGreaterThan(2000);
        ShouldFail("INSERT INTO \"Orders\" (\"Id\") VALUES (2)", "CreatedAt");

        RollbackDeletesColumn<AddTimestampField>("Orders");
    }

    [Test]
    public void ExistingRowsCalculated()
    {
        Sql("CREATE TABLE \"Employees\" (\"Id\" int NOT NULL, \"FirstName\" varchar(50) NULL, \"LastName\" varchar(50) NULL)");
        Sql("INSERT INTO \"Employees\" VALUES (1, 'Ada', 'Lovelace'), (2, 'Bob', NULL), (3, NULL, 'Jones')");

        MigrateUp<AddCalculatedField>();
        Scalar<string>("SELECT \"FullName\" FROM \"Employees\" WHERE \"Id\" = 1").ShouldBe("Ada Lovelace");
        Scalar<int>("SELECT COUNT(*) FROM \"Employees\" WHERE \"FullName\" = 'Unknown'").ShouldBe(2);
        ShouldFail("INSERT INTO \"Employees\" (\"Id\") VALUES (4)", "FullName");

        Rollback<AddCalculatedField>();
        Columns("Employees").ShouldBe(3);
        Scalar<int>("SELECT COUNT(*) FROM \"Employees\"").ShouldBe(3);
    }

    [Test]
    public void SparseAndRowGuid()
    {
        RequireSqlServer();

        MigrateUp<CreateDevices>();
        Scalar<string>("SELECT name FROM sys.columns WHERE object_id = OBJECT_ID('Devices') AND is_sparse = 1").ShouldBe("Remarks");
        Scalar<string>("SELECT name FROM sys.columns WHERE object_id = OBJECT_ID('Devices') AND is_rowguidcol = 1").ShouldBe("Id");

        RollbackDeletes<CreateDevices>("Devices");
    }

    private void CreateTableWithRow(string table)
    {
        Sql($"CREATE TABLE \"{table}\" (\"Id\" int NOT NULL)");
        Sql($"INSERT INTO \"{table}\" VALUES (1)");
    }

    private void RollbackDeletesColumn<TMigration>(string table)
    {
        Rollback<TMigration>();
        Columns(table).ShouldBe(1);
        Scalar<int>($"SELECT COUNT(*) FROM \"{table}\" WHERE \"Id\" = 1").ShouldBe(1);
    }

    private void RollbackDeletes<TMigration>(params string[] tables)
    {
        Rollback<TMigration>();
        Count("TABLES", $"TABLE_NAME IN ('{string.Join("', '", tables)}')").ShouldBe(0);
    }

    private int Columns(string table) => Count("COLUMNS", $"TABLE_NAME = '{table}'");

    private string Type(string table, string column)
        => Scalar<string>($"SELECT DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '{table}' AND COLUMN_NAME = '{column}'");

    private string Description(string table, string column)
        => Scalar<string>(IsSqlServer
            ? $"SELECT value FROM fn_listextendedproperty('MS_Description', 'SCHEMA', 'dbo', 'TABLE', '{table}', 'COLUMN', '{column}')"
            : $"SELECT col_description('\"{table}\"'::regclass, attnum) FROM pg_attribute WHERE attrelid = '\"{table}\"'::regclass AND attname = '{column}'");

    private void ShouldFail(string sql, string message) => Should.Throw<Exception>(() => Sql(sql)).Message.ShouldContain(message);
}
