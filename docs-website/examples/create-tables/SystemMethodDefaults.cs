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

namespace DocsExamples.CreateTables.SystemMethodDefaults;

#region SystemMethodDefaults
using FluentMigrator;

[Migration(20241204101100)]
public class CreateAuditLogTable : Migration
{
    public override void Up()
    {
        // On PostgreSQL, SystemMethods.NewGuid needs this extension
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Execute.Sql("CREATE EXTENSION IF NOT EXISTS \"uuid-ossp\"");

        Create.Table("AuditLog")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Timestamp").AsDateTime().NotNullable().WithDefault(SystemMethods.CurrentDateTime)
            .WithColumn("EntryId").AsGuid().NotNullable().WithDefault(SystemMethods.NewGuid)
            .WithColumn("Action").AsString(100).NotNullable();
    }

    public override void Down()
    {
        // Keep the extension: other tables may use it
        Delete.Table("AuditLog");
    }
}
#endregion SystemMethodDefaults
