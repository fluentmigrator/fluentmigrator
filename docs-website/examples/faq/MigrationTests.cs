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

namespace DocsExamples.Faq.MigrationTests;

using DocsExamples.Faq.AddUserTable;

#region MigrationTests
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

public class MigrationTests
{
    private ServiceProvider _services;
    private IServiceScope _scope;
    private IMigrationRunner _runner;

    [SetUp]
    public void SetUp()
    {
        _services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSQLite()
                .WithGlobalConnectionString("Data Source=:memory:")
                .ScanIn(typeof(AddUserTable).Assembly).For.Migrations())

            // Optional: test only the migrations in this namespace
            .Configure<TypeFilterOptions>(options => options.Namespace = typeof(AddUserTable).Namespace)
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .BuildServiceProvider(false);

        // The in-memory database exists as long as the scope, which keeps its connection open
        _scope = _services.CreateScope();
        _runner = _scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
    }

    [TearDown]
    public void TearDown()
    {
        _scope.Dispose();
        _services.Dispose();
    }

    [Test]
    public void MigratesUp()
    {
        _runner.MigrateUp();

        Assert.That(_runner.HasMigrationsToApplyUp(), Is.False);
        Assert.That(_runner.Processor.TableExists(null, "Users"), Is.True);
    }

    [Test]
    public void MigratesDown()
    {
        _runner.MigrateUp(20231201120000);
        Assert.That(_runner.Processor.TableExists(null, "Users"), Is.True);

        // The version you give stays applied, so 0 rolls everything back
        _runner.MigrateDown(0);
        Assert.That(_runner.Processor.TableExists(null, "Users"), Is.False);
    }
}
#endregion MigrationTests
