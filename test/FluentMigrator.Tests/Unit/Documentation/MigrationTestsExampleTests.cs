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

using DocsExamples.Faq.ConcurrentIndex;
using DocsExamples.Faq.MigrationTests;
using DocsExamples.Faq.OnlineIndex;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>Runs the NUnit tests that <c>docs-website/intro/faq.md</c> shows. They use an SQLite database in memory.</summary>
[TestFixture]
[Category("Documentation")]
public class MigrationTestsExampleTests
{
    [Test]
    public void MigratesUp() => Run(tests => tests.MigratesUp());

    [Test]
    public void MigratesDown() => Run(tests => tests.MigratesDown());

    /// <summary>These examples create no index on SQLite, so a rollback must not delete one.</summary>
    [TestCase(typeof(AddEmailIndex))]
    [TestCase(typeof(AddUsersEmailIndex))]
    public void IndexExamplesDoNothingOnOtherDatabases(Type migration)
    {
        using var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSQLite()
                .WithGlobalConnectionString("Data Source=:memory:")
                .ScanIn(migration.Assembly).For.Migrations())
            .Configure<TypeFilterOptions>(options => options.Namespace = migration.Namespace)
            .BuildServiceProvider(true);
        using var scope = services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

        runner.MigrateUp();
        Should.NotThrow(() => runner.MigrateDown(0));
    }

    private static void Run(Action<MigrationTests> test)
    {
        var tests = new MigrationTests();
        tests.SetUp();
        try
        {
            test(tests);
        }
        finally
        {
            tests.TearDown();
        }
    }
}
