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

using DocsExamples.Columns.ExistingRowsByDatabase;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>The part of an example in <c>docs-website/basics/columns.md</c> that is only for SQLite.</summary>
[TestFixture]
[Category("Documentation")]
public class ColumnsSQLiteExampleTests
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
}
