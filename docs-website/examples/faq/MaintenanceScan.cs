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

namespace DocsExamples.Faq.MaintenanceScan;

using FluentMigrator;

#region MaintenanceScan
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

                // .For.Migrations() would leave the maintenance migrations out
                .ScanIn(typeof(MyMigration).Assembly).For.All());
}
#endregion MaintenanceScan

[Migration(20241208100000)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Migrated").WithColumn("Id").AsInt32().NotNullable();
    }
}

[Maintenance(MigrationStage.AfterAll)]
public class MyMaintenanceMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Maintained").WithColumn("Id").AsInt32().NotNullable();
    }
}
