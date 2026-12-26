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

namespace DocsExamples.Faq.ApplicationLocker;

using FluentMigrator;

#region ApplicationLockerServices
using System;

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
            .ConfigureApplicationLocker<SqlServerApplicationLocker>(
                options => options.AcquireTimeout = TimeSpan.FromMinutes(10));
}
#endregion ApplicationLockerServices

[Migration(20241208100100)]
public class MyMigration : Migration
{
    public override void Up()
    {
        // 0 when another session holds the lock
        Execute.Sql("SELECT APPLOCK_TEST('public', 'MyApp.Migrations', 'Exclusive', 'Session') AS Available INTO LockDuringMigration");
    }

    public override void Down()
    {
        Delete.Table("LockDuringMigration");
    }
}
