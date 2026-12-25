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

using DocsExamples.Indexes.BasicIndexes;
using DocsExamples.Indexes.FilteredIndexes;
using DocsExamples.Indexes.NullsNotDistinct;
using DocsExamples.Indexes.SnowflakeView;
using DocsExamples.Indexes.UniqueIndexes;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/basics/indexes.md</c>.</summary>
public class IndexesExampleTests : DocumentationExampleTestBase
{
    public IndexesExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void BasicIndexes()
    {
        MigrateUp<BasicIndexes>();
        Indexes("Users").ShouldBe(4);
        Scalar<int>(IsSqlServer
            ? "SELECT COUNT(*) FROM sys.indexes i JOIN sys.index_columns c ON c.object_id = i.object_id AND c.index_id = i.index_id WHERE i.name = 'IX_Users_CreatedAt_Desc' AND c.is_descending_key = 1"
            : "SELECT COUNT(*) FROM pg_indexes WHERE indexname = 'IX_Users_CreatedAt_Desc' AND indexdef LIKE '%DESC%'").ShouldBe(1);

        Rollback<BasicIndexes>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void UniqueIndexes()
    {
        MigrateUp<UniqueIndexes>();
        Insert("A-1", 1, "X");
        Insert("A-2", 2, "X");
        Insert("A-3", 1, "Y");
        ShouldFail(() => Insert("A-1", 3, "X"), "UQ_Products_SKU");
        ShouldFail(() => Insert("A-4", 1, "X"), "UQ_Products_CompanyId_InternalCode");

        Rollback<UniqueIndexes>();
        Count("TABLES", "TABLE_NAME = 'Products'").ShouldBe(0);

        void Insert(string sku, int companyId, string code)
            => Sql($"INSERT INTO \"Products\" (\"Name\", \"SKU\", \"CompanyId\", \"InternalCode\") VALUES ('Chair', '{sku}', {companyId}, '{code}')");
    }

    [Test]
    public void NullsNotDistinct()
    {
        Sql("CREATE TABLE \"Prices\" (\"ProductId\" int NOT NULL, \"TierPriceId\" int NULL)");

        MigrateUp<AddPriceIndex>();
        Sql("INSERT INTO \"Prices\" VALUES (1, NULL), (2, NULL), (1, 1)");
        ShouldFail(() => Sql("INSERT INTO \"Prices\" VALUES (1, NULL)"), "UX_Prices_Product_Tier");

        Rollback<AddPriceIndex>();
        Sql("INSERT INTO \"Prices\" VALUES (1, NULL)");
        Scalar<int>("SELECT COUNT(*) FROM \"Prices\"").ShouldBe(4);
    }

    [Test]
    public void SnowflakeView()
    {
        MigrateUp<CreateActiveRecordsView>();
        ExecutedSql.ShouldNotContain(sql => sql.Contains("mv_active_records"));

        Rollback<CreateActiveRecordsView>();
        ExecutedSql.ShouldNotContain(sql => sql.Contains("mv_active_records"));
    }

    [Test]
    public void FilteredIndexes()
    {
        MigrateUp<FilteredIndexes>();
        if (IsSqlServer)
        {
            Scalar<int>("SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID('Orders') AND has_filter = 1").ShouldBe(2);
        }
        else
        {
            Indexes("Orders").ShouldBe(1, "only the primary key");
        }

        Rollback<FilteredIndexes>();
        Count("TABLES", "TABLE_NAME = 'Orders'").ShouldBe(0);
    }

    private static void ShouldFail(Action action, string message) => Should.Throw<Exception>(action).Message.ShouldContain(message);
}
