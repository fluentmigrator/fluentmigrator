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

namespace DocsExamples.Configuration.TransactionPerSession;

using FluentMigrator;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationServices
{
    public static void Configure(IServiceCollection services)
    {
        #region TransactionPerSession
        services.Configure<RunnerOptions>(opt => opt.TransactionPerSession = true);
        #endregion TransactionPerSession
    }
}

[Migration(20241210100900)]
public class FirstMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("First").WithColumn("Id").AsInt32().NotNullable();
    }
}

[Migration(20241210100901)]
public class FailingMigration : Migration
{
    public override void Up()
    {
        Execute.Sql("INSERT INTO \"DoesNotExist\" VALUES (1)");
    }

    public override void Down()
    {
    }
}
