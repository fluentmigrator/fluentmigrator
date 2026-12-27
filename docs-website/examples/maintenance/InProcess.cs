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

namespace DocsExamples.Maintenance.InProcess;

#region InProcess
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static IServiceCollection AddMigrations(this IServiceCollection services, string connectionString)
    {
        return services
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                // .For.Migrations() would leave out the maintenance migrations
                .ScanIn(typeof(MigrationServices).Assembly).For.All())
            .Configure<RunnerOptions>(options =>
            {
                options.Tags = new[] { "Production" };
                // Leave out maintenance migrations without a tag. The default is true.
                options.IncludeUntaggedMaintenances = false;
            });
    }
}
#endregion InProcess
