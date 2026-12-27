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

#if NET8_0_OR_GREATER
namespace DocsExamples.InProcess.ProviderSetup;

#region ProviderSetup
using System.Data.Common;

using FluentMigrator.Runner;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static IServiceCollection AddMigrations(this IServiceCollection services, string connectionString)
        => services
            // The data source stays owned by the application
            .AddSingleton<DbDataSource>(_ =>
                SqlClientFactory.Instance.CreateDataSource(connectionString))
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                // Database provider
                .AddSqlServer()
                // Use the configured data source for migration connections
                .WithDataSource(sp => sp.GetRequiredService<DbDataSource>())
                // Assembly scanning
                .ScanIn(typeof(AddLogTable).Assembly).For.All());
}
#endregion ProviderSetup
#endif
