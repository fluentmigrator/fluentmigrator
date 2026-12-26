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

namespace DocsExamples.Columns.ModifyColumns;

#region ModifyColumns
using FluentMigrator;

[Migration(20241209100200)]
public class ModifyColumns : Migration
{
    public override void Up()
    {
        // Change data type
        Alter.Column("Quantity").OnTable("Products")
            .AsInt64().NotNullable();

        // Change nullability
        Alter.Column("Description").OnTable("Products")
            .AsString(500).Nullable();

        // Add default value. It applies only to new rows, so replace existing NULL values first
        Update.Table("Users").Set(new { IsActive = true }).Where(new { IsActive = RawSql.Insert("IS NULL") });
        Alter.Column("IsActive").OnTable("Users")
            .AsBoolean().NotNullable().WithDefaultValue(true);
    }

    public override void Down()
    {
        // Altering a column keeps its default value
        Delete.DefaultConstraint().OnTable("Users").OnColumn("IsActive");
        Alter.Column("IsActive").OnTable("Users")
            .AsBoolean().Nullable();

        Update.Table("Products").Set(new { Description = "" }).Where(new { Description = RawSql.Insert("IS NULL") });
        Alter.Column("Description").OnTable("Products")
            .AsString(500).NotNullable();

        Alter.Column("Quantity").OnTable("Products")
            .AsInt32().NotNullable();
    }
}
#endregion ModifyColumns
