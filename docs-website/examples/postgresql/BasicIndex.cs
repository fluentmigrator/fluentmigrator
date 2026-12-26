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

namespace DocsExamples.PostgreSql.BasicIndex;

#region BasicIndex
using FluentMigrator;

[Migration(20241207100400)]
public class CreateUsersTable : Migration
{
    public override void Up()
    {
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("Email").AsString(255).NotNullable()
            .WithColumn("Status").AsString(20).NotNullable()
            .WithColumn("JsonData").AsCustom("JSONB").Nullable()
            .WithColumn("SearchVector").AsCustom("TSVECTOR").Nullable();

        // B-tree index (default)
        Create.Index("IX_Users_Email").OnTable("Users")
            .OnColumn("Email").Ascending();
    }

    public override void Down()
    {
        Delete.Table("Users");
    }
}
#endregion BasicIndex
