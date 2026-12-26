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
using System.IO;

using DocsExamples.Columns.DataTypes;
using DocsExamples.Columns.ExistingRowsByDatabase;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Tests.SyntaxRoots;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>
/// The parts of the examples in <c>docs-website/basics/columns.md</c> that are for other databases than SQL Server and
/// PostgreSQL.
/// </summary>
[TestFixture]
[Category("Documentation")]
public class ColumnsOtherDatabasesExampleTests
{
    private string _file;

    [SetUp]
    public void SetUp() => _file = Path.Combine(Path.GetTempPath(), $"fm-docs-columns-{Guid.NewGuid():N}.db");

    [TearDown]
    public void TearDown() => File.Delete(_file);

    [Test]
    public void ExistingRowsByDatabase()
    {
        Scalar("CREATE TABLE \"Orders\" (\"Id\" int NOT NULL); INSERT INTO \"Orders\" VALUES (1)");

        Run(runner => runner.MigrateUp());
        Scalar("SELECT COUNT(*) FROM \"Orders\" WHERE \"CreatedAt\" IS NOT NULL").ShouldBe(1L);
        Scalar("SELECT \"notnull\" FROM pragma_table_info('Orders') WHERE name = 'CreatedAt'").ShouldBe(0L);

        Run(runner => runner.Rollback(1));
        Scalar("SELECT COUNT(*) FROM pragma_table_info('Orders')").ShouldBe(1L);
        Scalar("SELECT COUNT(*) FROM \"Orders\"").ShouldBe(1L);
    }

    /// <summary>The databases without XML have every other type of the example.</summary>
    [TestCase(ProcessorIdConstants.MySql5, "`EnumCol` ENUM('A','B','C')")]
    [TestCase(ProcessorIdConstants.MySql8, "`EnumCol` ENUM('A','B','C')")]
    [TestCase(ProcessorIdConstants.SQLite, null)]
    [TestCase(ProcessorIdConstants.Firebird, null)]
    public void DataTypes(string database, string customColumn)
    {
        var sql = Script(database, new CreateSamples());
        sql.ShouldContain("BlobCol");
        sql.ShouldNotContain("XmlCol");
        sql.ShouldNotContain("JsonCol");
        if (customColumn == null)
        {
            sql.ShouldNotContain("EnumCol");
        }
        else
        {
            sql.ShouldContain(customColumn);
        }

        // "If a provider has no type for a column, the migration fails with a NotSupportedException"
        Should.Throw<Exception>(() => Script(database, new CreateDocuments()))
            .GetBaseException().ShouldBeOfType<NotSupportedException>();
    }

    /// <summary>Returns the SQL of the migration's <c>Up</c>, without a database.</summary>
    private static string Script(string database, IMigration migration)
    {
        var capture = new SqlCaptureLoggerProvider();
        using var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddMySql5()
                .AddMySql8()
                .AddSQLite()
                .AddFirebird())
            .Configure<SelectingProcessorAccessorOptions>(options => options.ProcessorId = database)
            .Configure<RunnerOptions>(options => options.NoConnection = true)
            .AddSingleton<ILoggerProvider>(capture)
            .BuildServiceProvider(true);
        using var scope = services.CreateScope();
        ((MigrationRunner)scope.ServiceProvider.GetRequiredService<IMigrationRunner>()).Up(migration);
        return string.Join("\n", capture.Sql);
    }

    private void Run(Action<IMigrationRunner> action)
    {
        using var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSQLite()
                .WithGlobalConnectionString($"Data Source={_file};Pooling=False")
                .ScanIn(typeof(AddTimestampField).Assembly).For.Migrations())
            .Configure<TypeFilterOptions>(options => options.Namespace = typeof(AddTimestampField).Namespace)
            .BuildServiceProvider(true);
        using var scope = services.CreateScope();
        action(scope.ServiceProvider.GetRequiredService<IMigrationRunner>());
    }

    private object Scalar(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={_file};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private class CreateDocuments : AutoReversingMigration
    {
        public override void Up()
        {
            Create.Table("Documents").WithColumn("Content").AsXml();
        }
    }
}
