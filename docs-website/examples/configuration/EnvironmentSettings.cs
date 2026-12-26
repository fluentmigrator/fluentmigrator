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

namespace DocsExamples.Configuration.EnvironmentSettings;

using FluentMigrator;

#region ConnectionStringByEnvironment
using System;

using FluentMigrator.Runner;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public static class MigrationServices
{
    public static IServiceCollection AddMigrations(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        // Development, Staging or Production. Without a connection string, the runner only generates SQL
        var connectionString = configuration.GetConnectionString(environment.EnvironmentName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"No connection string for {environment.EnvironmentName}");
        }

        return services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MyMigration).Assembly).For.All())
            .AddLogging(lb => lb.AddFluentMigratorConsole());
    }
}
#endregion ConnectionStringByEnvironment

public static class MigrationOptions
{
    public static void Configure(IServiceCollection services, IConfiguration configuration)
    {
        #region OptionsFromConfiguration
        var settings = configuration.GetSection("FluentMigrator");

        services.ConfigureRunner(rb => rb
            .ConfigureGlobalProcessorOptions(opt =>
            {
                // Null without the setting, so the default applies. TimeSpan.Zero would mean no timeout
                opt.Timeout = settings.GetValue<TimeSpan?>("Timeout");
                opt.StripComments = settings.GetValue<bool>("StripComments");
            }));
        #endregion OptionsFromConfiguration
    }
}

[Migration(20241210100800)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Deployed").WithColumn("Id").AsInt32().NotNullable();
    }
}
