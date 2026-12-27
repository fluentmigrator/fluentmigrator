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

namespace DocsExamples.Maintenance.Stages;

#region CreateMigrationLog
using FluentMigrator;

[Maintenance(MigrationStage.BeforeAll)]
public class CreateMigrationLog : ForwardOnlyMigration
{
    public override void Up()
    {
        // This runs every time, so it creates only what doesn't exist yet
        if (!Schema.Schema("audit").Exists())
        {
            Create.Schema("audit");
        }

        if (!Schema.Schema("audit").Table("MigrationLog").Exists())
        {
            Create.Table("MigrationLog").InSchema("audit")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Message").AsString(200).NotNullable()
                .WithColumn("LoggedAt").AsDateTime().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime);
        }
    }
}
#endregion CreateMigrationLog
