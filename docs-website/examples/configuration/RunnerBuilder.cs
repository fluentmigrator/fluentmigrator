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

namespace DocsExamples.Configuration.RunnerBuilder;

using System;

using DocsExamples.Configuration.VersionTable;

using FluentMigrator;
using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static void Configure(IServiceCollection services, string connectionString)
    {
        #region RunnerBuilder
        services.ConfigureRunner(rb => rb
            .AddSqlServer()                                  // Database provider
            .WithGlobalConnectionString(connectionString)    // Connection string
            .ScanIn(typeof(MyMigration).Assembly).For.All()  // Assembly scanning
            .WithVersionTable(new CustomVersionTable())      // Version table
            .ConfigureGlobalProcessorOptions(opt =>          // Processor options
                opt.Timeout = TimeSpan.FromMinutes(5)));
        #endregion RunnerBuilder
    }

    public static void ConfigureSingleProvider(IServiceCollection services)
    {
        #region SingleProvider
        services.ConfigureRunner(rb => rb
            .AddSqlServer()
            .WithGlobalConnectionString("Server=.;Database=MyDb;Integrated Security=true")
            .ScanIn(typeof(MyMigration).Assembly).For.All());
        #endregion SingleProvider
    }
}

[Migration(20241210100100)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Built").WithColumn("Id").AsInt32().NotNullable();
    }
}
