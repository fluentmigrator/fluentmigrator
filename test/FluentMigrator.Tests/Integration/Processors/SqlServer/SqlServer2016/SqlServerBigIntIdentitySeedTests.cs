#region License
// Copyright (c) 2018, Fluent Migrator Project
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

using FluentMigrator.Runner.Initialization;
using FluentMigrator.Tests.Integration.Migrations.SqlServer.BigIntIdentitySeed;

using JetBrains.Annotations;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Processors.SqlServer.SqlServer2016;

[TestFixture]
public class SqlServerBigIntIdentitySeedTests : SqlServerIntegrationTests
{
    [Test]
    public void BigIntIdentitySeedIsAppliedThroughLongOverload()
    {
        var migrationsNamespace = typeof(AddBigIntSeededIdentity).Namespace;

        try
        {
            Execute(
                services => services
                    .Configure<RunnerOptions>(opt => opt.Task = "migrate")
                    .WithMigrationsIn(migrationsNamespace),
                sp =>
                {
                    var task = sp.GetRequiredService<TaskExecutor>();
                    task.Execute();
                });

            var seedApplied = Processor.Exists(
                """
                SELECT 1
                FROM sys.identity_columns ic
                INNER JOIN sys.objects o ON ic.object_id = o.object_id
                WHERE o.name = '{0}' AND ic.name = '{1}'
                AND CAST(ic.seed_value AS bigint) = {2}
                AND CAST(ic.increment_value AS bigint) = {3}
                """,
                AddBigIntSeededIdentity.TableName,
                AddBigIntSeededIdentity.IdentityColumn,
                AddBigIntSeededIdentity.Seed,
                AddBigIntSeededIdentity.Increment);

            seedApplied.ShouldBeTrue(
                $"Expected identity column {AddBigIntSeededIdentity.TableName}.{AddBigIntSeededIdentity.IdentityColumn} " +
                $"to have seed {AddBigIntSeededIdentity.Seed} and increment {AddBigIntSeededIdentity.Increment}.");
        }
        finally
        {
            Execute(
                services => services.AddScoped<TaskExecutor>()
                    .Configure<RunnerOptions>(opt => opt.Task = "rollback:all")
                    .WithMigrationsIn(migrationsNamespace),
                sp =>
                {
                    var task = sp.GetRequiredService<TaskExecutor>();
                    task.Execute();
                });
        }
    }

    private void Execute(
        [CanBeNull] Action<IServiceCollection> initAction,
        [NotNull] Action<IServiceProvider> executeAction)
    {
        using var serviceProvider = CreateProcessorServices(initAction);
        using var scope = serviceProvider.CreateScope();

        executeAction(scope.ServiceProvider);
    }
}
