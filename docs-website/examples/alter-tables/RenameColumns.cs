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

namespace DocsExamples.AlterTables.RenameColumns;

#region RenameColumns
using FluentMigrator;

[Migration(20241202100600)]
public class RenameColumns : Migration
{
    public override void Up()
    {
        Rename.Column("FirstName").OnTable("Users").To("GivenName");
        Rename.Column("LastName").OnTable("Users").To("FamilyName");
    }

    public override void Down()
    {
        Rename.Column("GivenName").OnTable("Users").To("FirstName");
        Rename.Column("FamilyName").OnTable("Users").To("LastName");
    }
}
#endregion RenameColumns
