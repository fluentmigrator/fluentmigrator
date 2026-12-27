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

namespace DocsExamples.Maintenance.NamespaceFilter;

#region NamespaceFilter
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static IServiceCollection AddIdentityMigrations(this IServiceCollection services, string connectionString)
    {
        return services
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MyApp.Identity.CreateLogins).Assembly).For.All())
            .Configure<TypeFilterOptions>(options =>
            {
                options.Namespace = "MyApp.Identity";
                options.NestedNamespaces = true;
            });
    }
}
#endregion NamespaceFilter
