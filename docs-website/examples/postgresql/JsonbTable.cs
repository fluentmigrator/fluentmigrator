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

namespace DocsExamples.PostgreSql.JsonbTable;

#region JsonbTable
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207101200)]
public class CreateUserPreferences : Migration
{
    public override void Up()
    {
        // Table with JSONB column
        Create.Table("UserPreferences")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UserId").AsInt32().NotNullable().Unique()
            .WithColumn("Settings").AsCustom("JSONB").NotNullable();

        // GIN index for JSONB operations
        Create.Index("IX_UserPreferences_Settings_Gin").OnTable("UserPreferences")
            .OnColumn("Settings").Ascending()
            .WithOptions().UsingGin();

        // Index on specific JSON key
        Execute.Sql(@"CREATE INDEX ""IX_UserPreferences_Theme"" ON ""UserPreferences"" ((""Settings""->>'theme'))");
    }

    public override void Down()
    {
        Delete.Table("UserPreferences");
    }
}
#endregion JsonbTable
