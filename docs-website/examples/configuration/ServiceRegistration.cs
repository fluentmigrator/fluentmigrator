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

namespace DocsExamples.Configuration.ServiceRegistration;

using FluentMigrator;

#region ServiceRegistration
using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static IServiceCollection AddMigrations(this IServiceCollection services, string connectionString)
        => services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MyMigration).Assembly).For.All())
            .AddLogging(lb => lb.AddFluentMigratorConsole());
}
#endregion ServiceRegistration

[Migration(20241210100000)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Registered").WithColumn("Id").AsInt32().NotNullable();
    }
}
