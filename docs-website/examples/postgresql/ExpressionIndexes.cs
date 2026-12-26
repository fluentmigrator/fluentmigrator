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

namespace DocsExamples.PostgreSql.ExpressionIndexes;

#region ExpressionIndexes
using FluentMigrator;

[Migration(20241207100700)]
public class AddExpressionIndexes : Migration
{
    public override void Up()
    {
        // Case-insensitive searches
        Execute.Sql(@"CREATE INDEX ""IX_Users_LowerEmail"" ON ""Users"" (lower(""Email""))");

        // Several columns in one expression
        Execute.Sql(@"CREATE INDEX ""IX_Users_FullName"" ON ""Users"" (lower(""FirstName"" || ' ' || ""LastName""))");

        // One key of a JSONB column
        Execute.Sql(@"CREATE INDEX ""IX_UserPreferences_Theme"" ON ""UserPreferences"" ((""Settings""->>'theme'))");
    }

    public override void Down()
    {
        Delete.Index("IX_UserPreferences_Theme").OnTable("UserPreferences");
        Delete.Index("IX_Users_FullName").OnTable("Users");
        Delete.Index("IX_Users_LowerEmail").OnTable("Users");
    }
}
#endregion ExpressionIndexes
