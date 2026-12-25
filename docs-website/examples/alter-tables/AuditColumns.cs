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

namespace DocsExamples.AlterTables.AuditColumns;

#region AuditColumns
using FluentMigrator;

[Migration(20241202101400)]
public class AddAuditColumns : Migration
{
    public override void Up()
    {
        var tables = new[] { "Users", "Products", "Orders" };

        foreach (var table in tables)
        {
            Alter.Table(table)
                .AddColumn("CreatedAt").AsDateTime().NotNullable()
                    .WithDefaultValue(SystemMethods.CurrentDateTime)
                .AddColumn("UpdatedAt").AsDateTime().NotNullable()
                    .WithDefaultValue(SystemMethods.CurrentDateTime)
                .AddColumn("CreatedBy").AsString(100).Nullable()
                .AddColumn("UpdatedBy").AsString(100).Nullable();
        }
    }

    public override void Down()
    {
        var tables = new[] { "Users", "Products", "Orders" };

        foreach (var table in tables)
        {
            Delete.Column("CreatedAt").FromTable(table);
            Delete.Column("UpdatedAt").FromTable(table);
            Delete.Column("CreatedBy").FromTable(table);
            Delete.Column("UpdatedBy").FromTable(table);
        }
    }
}
#endregion AuditColumns
