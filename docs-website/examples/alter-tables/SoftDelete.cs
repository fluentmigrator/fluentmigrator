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

namespace DocsExamples.AlterTables.SoftDelete;

#region SoftDelete
using FluentMigrator;

[Migration(20241202101500)]
public class AddSoftDelete : Migration
{
    public override void Up()
    {
        Alter.Table("Users")
            .AddColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .AddColumn("DeletedAt").AsDateTime().Nullable()
            .AddColumn("DeletedBy").AsString(100).Nullable();
    }

    public override void Down()
    {
        Delete.Column("IsDeleted").FromTable("Users");
        Delete.Column("DeletedAt").FromTable("Users");
        Delete.Column("DeletedBy").FromTable("Users");
    }
}
#endregion SoftDelete
