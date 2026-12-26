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

namespace DocsExamples.AlterTables.Dependencies;

#region Dependencies
using FluentMigrator;

[Migration(20241202101300)]
public class HandleDependencies : Migration
{
    public override void Up()
    {
        // Drop dependent objects first
        Delete.Index("IX_Users_OldColumn").OnTable("Users");

        // Alter the column
        Alter.Column("OldColumn").OnTable("Users")
            .AsString(100).Nullable(); // Was 50

        // Recreate dependent objects
        Create.Index("IX_Users_OldColumn")
            .OnTable("Users")
            .OnColumn("OldColumn");
    }

    public override void Down()
    {
        Delete.Index("IX_Users_OldColumn").OnTable("Users");

        Alter.Column("OldColumn").OnTable("Users")
            .AsString(50).Nullable();

        Create.Index("IX_Users_OldColumn")
            .OnTable("Users")
            .OnColumn("OldColumn");
    }
}
#endregion Dependencies
