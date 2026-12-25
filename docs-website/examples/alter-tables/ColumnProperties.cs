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

namespace DocsExamples.AlterTables.ColumnProperties;

#region ColumnProperties
using FluentMigrator;

[Migration(20241202100500)]
public class ModifyColumnProperties : Migration
{
    public override void Up()
    {
        // Existing NULL values have to be replaced first, because a default value applies only to new rows
        Update.Table("Products").Set(new { Description = "" }).Where(new { Description = RawSql.Insert("IS NULL") });
        Update.Table("Orders").Set(new { Status = "Pending" }).Where(new { Status = RawSql.Insert("IS NULL") });

        // Change column type and size
        Alter.Column("Description").OnTable("Products")
            .AsString(1000).NotNullable();

        // Make a nullable column not nullable with default value
        Alter.Column("Status").OnTable("Orders")
            .AsString(20).NotNullable().WithDefaultValue("Pending");

        // Change column to nullable
        Alter.Column("MiddleName").OnTable("Users")
            .AsString(50).Nullable();
    }

    public override void Down()
    {
        Alter.Column("Description").OnTable("Products")
            .AsString(500).Nullable();

        // Altering a column keeps its default value
        Delete.DefaultConstraint().OnTable("Orders").OnColumn("Status");
        Alter.Column("Status").OnTable("Orders")
            .AsString(20).Nullable();

        Update.Table("Users").Set(new { MiddleName = "" }).Where(new { MiddleName = RawSql.Insert("IS NULL") });
        Alter.Column("MiddleName").OnTable("Users")
            .AsString(50).NotNullable();
    }
}
#endregion ColumnProperties
