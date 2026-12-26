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

namespace DocsExamples.Configuration.TenantMigrationRunner;

using FluentMigrator;

#region TenantMigrationRunner
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

public class TenantMigrationRunner
{
    public void MigrateTenant(string tenantConnectionString)
    {
        using var serviceProvider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(tenantConnectionString)
                .ScanIn(typeof(MyMigration).Assembly).For.All())

            // Only the migrations for tenants
            .Configure<TypeFilterOptions>(opt => opt.Namespace = typeof(MyMigration).Namespace)
            .BuildServiceProvider(false);

        using var scope = serviceProvider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }
}
#endregion TenantMigrationRunner

[Migration(20241210101100)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("TenantSettings").WithColumn("Id").AsInt32().NotNullable();
    }
}
