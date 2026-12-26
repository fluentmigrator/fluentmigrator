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

namespace DocsExamples.CreateTables.DropTables;

#region DropTables
using FluentMigrator;

// A rollback could create the tables again, but not their rows
[Migration(20241204100100)]
public class DropTables : ForwardOnlyMigration
{
    public override void Up()
    {
        Delete.Table("Users");

        Delete.Table("Orders").IfExists(); // Safely delete if it exists
    }
}
#endregion DropTables
