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

using DocsExamples.AlterTables.AddColumns;
using DocsExamples.AlterTables.AddUniqueConstraint;
using DocsExamples.AlterTables.AuditColumns;
using DocsExamples.AlterTables.ColumnExists;
using DocsExamples.AlterTables.ColumnProperties;
using DocsExamples.AlterTables.ConditionalAlteration;
using DocsExamples.AlterTables.DataMigration;
using DocsExamples.AlterTables.Dependencies;
using DocsExamples.AlterTables.NotNull;
using DocsExamples.AlterTables.ProviderDescriptions;
using DocsExamples.AlterTables.RemoveColumns;
using DocsExamples.AlterTables.RemoveUniqueConstraint;
using DocsExamples.AlterTables.RenameColumns;
using DocsExamples.AlterTables.RenameTable;
using DocsExamples.AlterTables.RollbackLogic;
using DocsExamples.AlterTables.SoftDelete;
using DocsExamples.AlterTables.TableDescription;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/operations/alter-tables.md</c>.</summary>
public class AlterTablesExampleTests : DocumentationExampleTestBase
{
    public AlterTablesExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void RenameTable()
    {
        CreateTableWithRow("OldTableName");

        MigrateUp<RenameTables>();
        Scalar<int>("SELECT \"Id\" FROM \"NewTableName\"").ShouldBe(1);

        Rollback<RenameTables>();
        Scalar<int>("SELECT \"Id\" FROM \"OldTableName\"").ShouldBe(1);
    }

    [Test]
    public void AddColumns()
    {
        CreateTableWithRow("Users");

        MigrateUp<AddColumnsToTable>();
        Scalar<int>($"SELECT \"Id\" FROM \"Users\" WHERE \"Email\" IS NULL AND \"CreatedAt\" IS NOT NULL AND \"IsActive\" = {True}").ShouldBe(1);

        Rollback<AddColumnsToTable>();
        CheckOnlyId("Users");
    }

    [Test]
    public void RemoveColumns()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int, \"ObsoleteField\" varchar(50))");
        Sql("CREATE TABLE \"Products\" (\"Id\" int, \"TempField1\" int, \"TempField2\" varchar(100))");

        MigrateUp<RemoveColumns>();
        CheckColumns(0);

        Rollback<RemoveColumns>();
        CheckColumns(3);

        void CheckColumns(int count)
            => Count("COLUMNS", "COLUMN_NAME IN ('ObsoleteField', 'TempField1', 'TempField2')").ShouldBe(count);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ConditionalAlteration(bool exists)
    {
        if (exists)
        {
            CreateTableWithRow("Products");
        }

        MigrateUp<AddColumnIfTableExists>();
        Count("COLUMNS", "TABLE_NAME = 'Products' AND COLUMN_NAME = 'Total'").ShouldBe(exists ? 1 : 0);
    }

    [Test]
    public void ColumnProperties()
    {
        Sql("CREATE TABLE \"Products\" (\"Id\" int, \"Description\" varchar(500))");
        Sql("INSERT INTO \"Products\" VALUES (1, 'Chair'), (2, NULL)");
        Sql("CREATE TABLE \"Orders\" (\"Id\" int, \"Status\" varchar(20))");
        Sql("INSERT INTO \"Orders\" VALUES (1, 'Shipped'), (2, NULL)");
        Sql("CREATE TABLE \"Users\" (\"Id\" int, \"MiddleName\" varchar(50) NOT NULL)");
        Sql("INSERT INTO \"Users\" VALUES (1, 'Augusta')");

        MigrateUp<ModifyColumnProperties>();
        Sql("INSERT INTO \"Orders\" (\"Id\") VALUES (3)");
        Sql("INSERT INTO \"Users\" (\"Id\") VALUES (2)");
        CheckRows();
        Length("Products", "Description").ShouldBe(1000);
        Nullable("Description").ShouldBe("NO");
        Nullable("Status").ShouldBe("NO");
        Nullable("MiddleName").ShouldBe("YES");

        Rollback<ModifyColumnProperties>();
        CheckRows();
        Length("Products", "Description").ShouldBe(500);
        Nullable("Description").ShouldBe("YES");
        Nullable("Status").ShouldBe("YES");
        Nullable("MiddleName").ShouldBe("NO");
        Sql("INSERT INTO \"Orders\" (\"Id\") VALUES (4)");
        Scalar<string>("SELECT \"Status\" FROM \"Orders\" WHERE \"Id\" = 4").ShouldBeNull("the column had no default value before");

        void CheckRows()
        {
            Scalar<string>("SELECT \"Description\" FROM \"Products\" WHERE \"Id\" = 1").ShouldBe("Chair");
            Scalar<string>("SELECT \"Status\" FROM \"Orders\" WHERE \"Id\" = 1").ShouldBe("Shipped");
            Scalar<int>("SELECT COUNT(*) FROM \"Orders\" WHERE \"Status\" = 'Pending'").ShouldBe(2);
            Scalar<string>("SELECT \"MiddleName\" FROM \"Users\" WHERE \"Id\" = 1").ShouldBe("Augusta");
        }
    }

    [Test]
    public void RenameColumns()
    {
        Sql("CREATE TABLE \"Users\" (\"FirstName\" varchar(50), \"LastName\" varchar(50))");
        Sql("INSERT INTO \"Users\" VALUES ('Ada', 'Lovelace')");

        MigrateUp<RenameColumns>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"GivenName\" = 'Ada' AND \"FamilyName\" = 'Lovelace'").ShouldBe(1);

        Rollback<RenameColumns>();
        Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"FirstName\" = 'Ada' AND \"LastName\" = 'Lovelace'").ShouldBe(1);
    }

    [Test]
    public void TableDescription()
    {
        CreateTableWithRow("Users");
        MigrateUp<AddTableDocumentation>();
        Description("Users").ShouldBe("Application users with authentication credentials and profile data. "
            + "Central entity linking to user preferences, roles, and activity logs.");
    }

    [Test]
    public void ProviderDescriptions()
    {
        CreateTableWithRow("Analytics");
        CreateTableWithRow("OldTable");
        Sql(IsSqlServer
            ? "EXEC sys.sp_addextendedproperty N'MS_Description', N'Old', N'SCHEMA', 'dbo', N'TABLE', 'OldTable'"
            : "COMMENT ON TABLE \"OldTable\" IS 'Old'");
        Description("OldTable").ShouldBe("Old");

        MigrateUp<ProviderSpecificDocumentation>();
        Description("Analytics").ShouldBe("Performance metrics and usage statistics for business intelligence");
        Description("OldTable").ShouldBeNull();
    }

    [Test]
    public void AddUniqueConstraint()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" varchar(50) NOT NULL)");
        MigrateUp<AddTableConstraints>();
        UniqueConstraints("UQ_Users_Email").ShouldBe(1);

        Rollback<AddTableConstraints>();
        UniqueConstraints("UQ_Users_Email").ShouldBe(0);
    }

    [Test]
    public void RemoveUniqueConstraint()
    {
        Sql("CREATE TABLE \"Products\" (\"SKU\" varchar(50) NOT NULL, CONSTRAINT \"UQ_Products_SKU\" UNIQUE (\"SKU\"))");
        MigrateUp<RemoveConstraints>();
        UniqueConstraints("UQ_Products_SKU").ShouldBe(0);

        Rollback<RemoveConstraints>();
        UniqueConstraints("UQ_Products_SKU").ShouldBe(1);
    }

    [Test]
    public void RollbackLogic()
    {
        Sql("CREATE TABLE \"Products\" (\"Price\" decimal(8, 2) NOT NULL)");
        Sql("INSERT INTO \"Products\" VALUES (12.34)");

        MigrateUp<BestPracticeExample>();
        CheckPrice(4);

        Rollback<BestPracticeExample>();
        CheckPrice(2);

        void CheckPrice(int scale)
        {
            Scalar<int>("SELECT NUMERIC_SCALE FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = 'Price'").ShouldBe(scale);
            Scalar<decimal?>("SELECT \"Price\" FROM \"Products\"").ShouldBe(12.34m);
        }
    }

    [Test]
    public void DataMigration()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, FirstName varchar(50), LastName varchar(50))");
        Sql("INSERT INTO Users VALUES (1, 'Ada', 'Lovelace'), (2, 'Bob', NULL), (3, NULL, NULL)");

        MigrateUp<DataMigrationExample>();
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 1").ShouldBe("Ada Lovelace");
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 2").ShouldBe("Bob");
        Scalar<string>("SELECT FullName FROM Users WHERE Id = 3").ShouldBe("");

        Rollback<DataMigrationExample>();
        Count("COLUMNS", "COLUMN_NAME = 'FullName'").ShouldBe(0);
        Scalar<int>("SELECT COUNT(*) FROM Users").ShouldBe(3);
    }

    [Test]
    public void Dependencies()
    {
        Sql("CREATE TABLE \"Users\" (\"OldColumn\" varchar(50))");
        Sql("INSERT INTO \"Users\" VALUES ('value'), (NULL)");
        Sql("CREATE INDEX \"IX_Users_OldColumn\" ON \"Users\" (\"OldColumn\")");

        MigrateUp<HandleDependencies>();
        Check(100);

        Rollback<HandleDependencies>();
        Check(50);

        void Check(int length)
        {
            Length("Users", "OldColumn").ShouldBe(length);
            Indexes("Users").ShouldBe(1);
            Scalar<int>("SELECT COUNT(*) FROM \"Users\" WHERE \"OldColumn\" IS NULL").ShouldBe(1);
        }
    }

    [Test]
    public void AuditColumns()
    {
        CreateTableWithRow("Users");
        CreateTableWithRow("Products");
        CreateTableWithRow("Orders");
        const string added = "COLUMN_NAME IN ('CreatedAt', 'UpdatedAt', 'CreatedBy', 'UpdatedBy')";

        MigrateUp<AddAuditColumns>();
        Count("COLUMNS", added).ShouldBe(12);
        Scalar<int>("SELECT COUNT(*) FROM \"Orders\" WHERE \"CreatedAt\" IS NOT NULL AND \"UpdatedAt\" IS NOT NULL").ShouldBe(1);

        Rollback<AddAuditColumns>();
        Count("COLUMNS", added).ShouldBe(0);
    }

    [Test]
    public void SoftDelete()
    {
        CreateTableWithRow("Users");

        MigrateUp<AddSoftDelete>();
        Scalar<int>($"SELECT \"Id\" FROM \"Users\" WHERE \"IsDeleted\" = {False} AND \"DeletedAt\" IS NULL AND \"DeletedBy\" IS NULL").ShouldBe(1);

        Rollback<AddSoftDelete>();
        CheckOnlyId("Users");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ColumnExists(bool exists)
    {
        CreateTableWithRow("Users");
        if (exists)
        {
            Sql("ALTER TABLE \"Users\" ADD \"Email\" varchar(50)");
            Sql("UPDATE \"Users\" SET \"Email\" = 'ada@example.com'");
        }

        MigrateUp<SafeColumnAddition>();
        Count("COLUMNS", "COLUMN_NAME = 'Email'").ShouldBe(1);

        Rollback<SafeColumnAddition>();
        if (exists)
        {
            Scalar<string>("SELECT \"Email\" FROM \"Users\"").ShouldBe("ada@example.com");
        }
    }

    [Test]
    public void NotNull()
    {
        Sql("CREATE TABLE \"Users\" (\"Id\" int, \"Status\" varchar(20))");
        Sql("INSERT INTO \"Users\" VALUES (1, 'Active'), (2, NULL)");

        MigrateUp<SafeNotNullConversion>();
        Nullable("Status").ShouldBe("NO");
        CheckStatus();

        Rollback<SafeNotNullConversion>();
        Nullable("Status").ShouldBe("YES");
        CheckStatus();

        void CheckStatus()
        {
            Scalar<string>("SELECT \"Status\" FROM \"Users\" WHERE \"Id\" = 1").ShouldBe("Active");
            Scalar<string>("SELECT \"Status\" FROM \"Users\" WHERE \"Id\" = 2").ShouldBe("Unknown");
        }
    }

    private void CreateTableWithRow(string table)
    {
        Sql($"CREATE TABLE \"{table}\" (\"Id\" int)");
        Sql($"INSERT INTO \"{table}\" VALUES (1)");
    }

    private void CheckOnlyId(string table)
    {
        Count("COLUMNS", $"TABLE_NAME = '{table}'").ShouldBe(1);
        Scalar<int>($"SELECT \"Id\" FROM \"{table}\"").ShouldBe(1);
    }

    private int UniqueConstraints(string name) => Count("TABLE_CONSTRAINTS", $"CONSTRAINT_TYPE = 'UNIQUE' AND CONSTRAINT_NAME = '{name}'");

    private string Nullable(string column) => Scalar<string>($"SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = '{column}'");

    private string Description(string table)
        => Scalar<string>(IsSqlServer
            ? $"SELECT CAST(value AS nvarchar(400)) FROM sys.extended_properties WHERE major_id = OBJECT_ID('{table}') AND minor_id = 0 AND name = 'MS_Description'"
            : $"SELECT obj_description('\"{table}\"'::regclass)");
}
