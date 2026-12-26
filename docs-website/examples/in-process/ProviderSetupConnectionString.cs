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

namespace DocsExamples.InProcess.ProviderSetupConnectionString;

#region ProviderSetup
using System;

using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static IServiceCollection AddMigrations(this IServiceCollection services, string connectionString)
    {
        // Without a connection string, FluentMigrator generates the SQL and doesn't execute it
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("The connection string is missing", nameof(connectionString));
        }

        return services
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                // Database provider
                .AddSqlServer()
                // Connection string
                .WithGlobalConnectionString(connectionString)
                // Assembly scanning
                .ScanIn(typeof(AddLogTable).Assembly).For.All());
    }
}
#endregion ProviderSetup
