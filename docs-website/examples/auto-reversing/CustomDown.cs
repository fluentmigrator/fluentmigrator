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

namespace DocsExamples.AutoReversing.CustomDown;

#region CustomDown
using FluentMigrator;

[Migration(20241201101100)]
public class CreateAuditLog : Migration
{
    public override void Up()
    {
        Create.Table("AuditLog")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Action").AsString(100).NotNullable()
            .WithColumn("Timestamp").AsDateTime().NotNullable();
    }

    public override void Down()
    {
        // Custom logic: Archive audit data before dropping table
        Execute.Sql(@"
            INSERT INTO ArchivedAuditLog (Action, Timestamp, ArchivedAt)
            SELECT Action, Timestamp, GETDATE()
            FROM AuditLog");

        Delete.Table("AuditLog");
    }
}
#endregion CustomDown
