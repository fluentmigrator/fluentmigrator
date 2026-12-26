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

namespace DocsExamples.Configuration.ConditionalConfiguration;

using FluentMigrator;

#region ConditionalConfiguration
using System;

using FluentMigrator.Runner;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

public static class MigrationServices
{
    public static IServiceCollection AddMigrations(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
        => services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(configuration.GetConnectionString("Default"))
                .ScanIn(typeof(MyMigration).Assembly).For.All()

                // Shorter timeout in development, longer timeout in production
                .WithGlobalCommandTimeout(environment.IsDevelopment()
                    ? TimeSpan.FromMinutes(1)
                    : TimeSpan.FromMinutes(10)))
            .AddLogging(lb =>
            {
                if (environment.IsDevelopment())
                {
                    lb.AddFluentMigratorConsole();
                }
                else
                {
                    lb.AddConsole();
                }
            });
}
#endregion ConditionalConfiguration

[Migration(20241210101200)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Conditional").WithColumn("Id").AsInt32().NotNullable();
    }
}
