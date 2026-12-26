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

namespace DocsExamples.InProcess.Operations;

using System;

using FluentMigrator;
using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationOperations
{
    public static void MigrateToLatest(IMigrationRunner runner)
    {
        #region MigrateUp
        runner.MigrateUp();
        #endregion MigrateUp
    }

    public static void MigrateToVersion(IMigrationRunner runner)
    {
        #region MigrateUpToVersion
        // Apply the migrations up to this version, and this version too
        runner.MigrateUp(20241211100200);
        #endregion MigrateUpToVersion
    }

    public static void RollbackToVersion(IMigrationRunner runner)
    {
        #region MigrateDown
        // Roll back the migrations after this version. This version stays applied
        runner.MigrateDown(20241211100200);
        #endregion MigrateDown
    }

    public static void RollbackSteps(IMigrationRunner runner)
    {
        #region Rollback
        // Roll back the last 3 migrations
        runner.Rollback(3);
        #endregion Rollback
    }

    public static void List(IMigrationRunner runner, IServiceScope scope)
    {
        #region ListMigrations
        // Log every migration, and whether it is applied
        runner.ListMigrations();

        // Or get the versions of the applied migrations, the latest first
        var versionLoader = scope.ServiceProvider.GetRequiredService<IVersionLoader>();
        foreach (var version in versionLoader.VersionInfo.AppliedMigrations())
        {
            Console.WriteLine($"Applied: {version}");
        }
        #endregion ListMigrations
    }
}

[Migration(20241211100100)]
public class CreateUsers : AutoReversingMigration
{
    public override void Up() => Create.Table("Users").WithColumn("Id").AsInt32().NotNullable();
}

[Migration(20241211100200)]
public class CreateOrders : AutoReversingMigration
{
    public override void Up() => Create.Table("Orders").WithColumn("Id").AsInt32().NotNullable();
}

[Migration(20241211100300)]
public class CreateInvoices : AutoReversingMigration
{
    public override void Up() => Create.Table("Invoices").WithColumn("Id").AsInt32().NotNullable();
}

[Migration(20241211100400)]
public class CreatePayments : AutoReversingMigration
{
    public override void Up() => Create.Table("Payments").WithColumn("Id").AsInt32().NotNullable();
}
