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

namespace DocsExamples.Columns.ColumnIndexes;

using FluentMigrator;

[Migration(20241209100700)]
public class CreateUsersWithColumnIndexes : Migration
{
    public override void Up()
    {
        #region ColumnIndexes
        Create.Table("Users")
            .WithColumn("LastName")
                .AsString(100)
                .NotNullable()
                .Indexed()          // Index IX_Users_LastName

            .WithColumn("Email")
                .AsString(255)
                .NotNullable()
                .Unique();          // Unique index IX_Users_Email
        #endregion ColumnIndexes
    }

    public override void Down()
    {
        Delete.Table("Users");
    }
}
