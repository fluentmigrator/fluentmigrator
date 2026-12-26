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

namespace DocsExamples.ExecuteSql.TaggedMigration;

#region TaggedMigration
using FluentMigrator;

[Migration(1)]
[Tags("DataMigration", "Production")]
public class TaggedSqlMigration : Migration
{
    public override void Up()
    {
        // This SQL will only run when appropriate tags are specified
        Execute.Sql(@"
            UPDATE UserSettings
            SET Theme = 'Dark'
            WHERE Theme IS NULL
        ");
    }

    public override void Down()
    {
        // Leave Theme alone: clearing it would also affect users who chose the dark theme themselves
    }
}
#endregion TaggedMigration

// The runner fails when it finds no migration without tags or a maintenance stage
[Migration(2)]
public class CreateUserSettings : Migration
{
    public override void Up()
    {
    }

    public override void Down()
    {
    }
}
