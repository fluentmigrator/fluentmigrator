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
using System.Linq;

using MyApp.Identity;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>The examples of <c>docs-website/migration-types/maintenance.md</c> that need no database.</summary>
[TestFixture]
[Category("Documentation")]
public class MaintenanceExampleTests
{
    /// <summary>The table below "NestedNamespaces decides about the namespaces below"</summary>
    [TestCase(true, "CreateLogins", "DeleteExpiredLogins")]
    [TestCase(false, "CreateLogins")]
    public void NamespaceFilter(bool nested, params string[] expected)
    {
        using var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb.AddSqlServer().ScanIn(typeof(CreateLogins).Assembly).For.All())
            .Configure<TypeFilterOptions>(o =>
            {
                o.Namespace = "MyApp.Identity";
                o.NestedNamespaces = nested;
            })
            .BuildServiceProvider(true);
        using var scope = services.CreateScope();

        var migrations = scope.ServiceProvider.GetRequiredService<IMigrationInformationLoader>().LoadMigrations().Values;
        var maintenance = Enum.GetValues(typeof(MigrationStage)).Cast<MigrationStage>()
            .SelectMany(scope.ServiceProvider.GetRequiredService<IMaintenanceLoader>().LoadMaintenance);
        migrations.Concat(maintenance).Select(m => m.Migration.GetType().Name).ShouldBe(expected);
    }
}
