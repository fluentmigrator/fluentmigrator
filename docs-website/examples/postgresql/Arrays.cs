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

namespace DocsExamples.PostgreSql.Arrays;

#region Arrays
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207101500)]
public class CreateUserPermissions : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("UserPermissions")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UserId").AsInt32().NotNullable()
            .WithColumn("Permissions").AsCustom("TEXT[]").NotNullable()
            .WithColumn("Tags").AsCustom("INTEGER[]").Nullable();

        // GIN index for array operations
        Create.Index("IX_UserPermissions_Permissions").OnTable("UserPermissions")
            .OnColumn("Permissions").Ascending()
            .WithOptions().UsingGin();
    }
}
#endregion Arrays
