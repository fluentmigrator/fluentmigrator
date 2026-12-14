#region License
//
// Copyright (c) 2007-2024, Fluent Migrator Project
// Copyright (c) 2010, Nathan Brown
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
#endregion

using System;
using System.Data;
using System.Linq;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Processors.Snowflake;
using FluentMigrator.Runner.Processors.SQLite;
using FluentMigrator.Tests.Integration.TestCases;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration
{
    /// <summary>
    /// A composite foreign key declared in <c>Create.Table(...).WithForeignKey()</c> (#2090) is created with the table,
    /// and the database enforces it. Snowflake records foreign keys without enforcing them.
    /// </summary>
    [TestFixture]
    [Category("TableLevelForeignKey")]
    public class TableLevelForeignKeyTests : IntegrationTestBase
    {
        [Test]
        [TestCaseSource(typeof(ProcessorTestCaseSourceExcept<SnowflakeProcessor>))]
        public void CompositeForeignKeyDeclaredWithTheTableIsEnforced(
            Type processorType,
            Func<IntegrationTestOptions.DatabaseServerOptions> serverOptions)
        {
            ExecuteWithProcessor(
                processorType,
                services =>
                {
                    services.WithMigrationsIn("FluentMigrator.Tests.Integration.Migrations");

                    if (processorType == typeof(SQLiteProcessor))
                    {
                        // SQLite enforces foreign keys only when the connection turns them on.
                        services.AddScoped<IConnectionStringReader>(
                            _ => new PassThroughConnectionStringReader(serverOptions().ConnectionString.TrimEnd(';') + ";Foreign Keys=True"));
                    }
                },
                (serviceProvider, processor) =>
                {
                    var runner = (MigrationRunner)serviceProvider.GetRequiredService<IMigrationRunner>();

                    runner.Up(new AreaTables());
                    try
                    {
                        if (processor is SQLiteProcessor)
                        {
                            AssertSQLiteForeignKey(processor);
                        }

                        runner.Up(new InsertAreaInGroup());
                        Rows(processor, "Area").ShouldBe(1);

                        // No AreaGroup ("b", 9) for this row's key.
                        Assert.That(() => runner.Up(new InsertAreaWithoutGroup()), Throws.InstanceOf<Exception>());
                        Rows(processor, "Area").ShouldBe(1);

                        // ON DELETE CASCADE
                        runner.Up(new DeleteGroup());
                        Rows(processor, "Area").ShouldBe(0);
                    }
                    finally
                    {
                        runner.Down(new AreaTables());
                    }
                },
                serverOptions,
                true);
        }

        private static int Rows(ProcessorBase processor, string tableName)
        {
            using var data = processor.ReadTableData(null, tableName);
            return data.Tables[0].Rows.Count;
        }

        private static void AssertSQLiteForeignKey(ProcessorBase processor)
        {
            using var data = processor.Read("PRAGMA foreign_key_list(\"Area\")");
            var rows = data.Tables[0].Rows.Cast<DataRow>().OrderBy(r => Convert.ToInt32(r["seq"])).ToList();

            // One key (one id) with two columns.
            rows.Count.ShouldBe(2);
            rows.Select(r => Convert.ToInt32(r["id"])).Distinct().Count().ShouldBe(1);
            rows.ShouldAllBe(r => (string)r["table"] == "AreaGroup" && (string)r["on_delete"] == "CASCADE");
            rows.Select(r => (string)r["from"]).ShouldBe(["ArticleId", "AreaGroupIndex"]);
            rows.Select(r => (string)r["to"]).ShouldBe(["ArticleId", "Index"]);
        }

        /// <summary>The tables of #2090.</summary>
        private class AreaTables : Migration
        {
            public override void Up()
            {
                Create.Table("AreaGroup")
                    .WithColumn("ArticleId").AsString(50).NotNullable().PrimaryKey()
                    .WithColumn("Index").AsInt32().NotNullable().PrimaryKey();

                Create.Table("Area")
                    .WithColumn("ArticleId").AsString(50).NotNullable().PrimaryKey()
                    .WithColumn("AreaGroupIndex").AsInt32().NotNullable().PrimaryKey()
                    .WithColumn("Index").AsInt32().NotNullable().PrimaryKey()
                    .WithForeignKey()
                        .ForeignColumns("ArticleId", "AreaGroupIndex")
                        .ToTable("AreaGroup").PrimaryColumns("ArticleId", "Index")
                        .OnDelete(Rule.Cascade);
            }

            public override void Down()
            {
                Delete.Table("Area");
                Delete.Table("AreaGroup");
            }
        }

        private class InsertAreaInGroup : Migration
        {
            public override void Up()
            {
                Insert.IntoTable("AreaGroup").Row(new { ArticleId = "a", Index = 1 });
                Insert.IntoTable("Area").Row(new { ArticleId = "a", AreaGroupIndex = 1, Index = 10 });
            }

            public override void Down()
            {
            }
        }

        private class InsertAreaWithoutGroup : Migration
        {
            public override void Up()
            {
                Insert.IntoTable("Area").Row(new { ArticleId = "b", AreaGroupIndex = 9, Index = 10 });
            }

            public override void Down()
            {
            }
        }

        private class DeleteGroup : Migration
        {
            public override void Up()
            {
                Delete.FromTable("AreaGroup").Row(new { ArticleId = "a", Index = 1 });
            }

            public override void Down()
            {
            }
        }
    }
}
