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

namespace DocsExamples.AutoReversing.ColumnChanges;

#region ColumnChanges
using FluentMigrator;

[Migration(20241201100900)]
public class ModifyUserColumns : Migration
{
    public override void Up()
    {
        // ❌ Not auto-reversible: Column modifications might cause data loss
        Alter.Column("Username").OnTable("Users").AsString(100).NotNullable(); // Was 50
        Alter.Column("Email").OnTable("Users").AsString(320).NotNullable();    // Was 255
    }

    // Must provide explicit Down() method
    public override void Down()
    {
        // Fails if a longer value was added in the meantime
        Alter.Column("Email").OnTable("Users").AsString(255).NotNullable();
        Alter.Column("Username").OnTable("Users").AsString(50).NotNullable();
    }
}
#endregion ColumnChanges
