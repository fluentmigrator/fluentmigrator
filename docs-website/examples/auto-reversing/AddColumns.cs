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

namespace DocsExamples.AutoReversing.AddColumns;

#region AddColumns
using FluentMigrator;

[Migration(20241201100200)]
public class AddUserColumns : AutoReversingMigration
{
    public override void Up()
    {
        // ✅ Auto-reversible: ADD COLUMN → DROP COLUMN
        Alter.Table("Users")
            .AddColumn("FirstName").AsString(100).Nullable()
            .AddColumn("LastName").AsString(100).Nullable()
            .AddColumn("PhoneNumber").AsString(20).Nullable();
    }

    // Automatically generates:
    // Delete.Column("PhoneNumber").FromTable("Users");
    // Delete.Column("LastName").FromTable("Users");
    // Delete.Column("FirstName").FromTable("Users");
}
#endregion AddColumns
