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
namespace DocsExamples.InProcess.QuickStart;

#region QuickStart
using System;
using System.Data.Common;

using FluentMigrator.Runner;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

public static class Program
{
    public static void Main()
    {
        var services = new ServiceCollection();
        AddMigrations(services, "Server=.;Database=MyDb;Integrated Security=true");

        using var serviceProvider = services.BuildServiceProvider();
        UpdateDatabase(serviceProvider);
    }

    public static void AddMigrations(IServiceCollection services, string connectionString)
    {
        services
            // Register the provider data source once in the application container.
            // The data source owns provider-level configuration.
            .AddSingleton<DbDataSource>(_ =>
                SqlClientFactory.Instance.CreateDataSource(connectionString))

            // Add common FluentMigrator services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                // Add database support (choose your provider)
                .AddSqlServer()
                // Use the configured data source for migration connections
                .WithDataSource(sp => sp.GetRequiredService<DbDataSource>())
                // Define the assembly containing the migrations
                .ScanIn(typeof(AddLogTable).Assembly).For.All())
            // Enable logging to console
            .AddLogging(lb => lb.AddFluentMigratorConsole());
    }

    public static void UpdateDatabase(IServiceProvider serviceProvider)
    {
        // The runner is a scoped service
        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

        // Execute the migrations
        runner.MigrateUp();
    }
}
#endregion QuickStart
#endif
