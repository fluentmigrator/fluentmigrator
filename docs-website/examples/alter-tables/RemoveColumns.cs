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

namespace DocsExamples.AlterTables.RemoveColumns;

#region RemoveColumns
using FluentMigrator;

[Migration(20241202100300)]
public class RemoveColumns : Migration
{
    public override void Up()
    {
        Delete.Column("ObsoleteField").FromTable("Users");

        // Remove multiple columns at once
        Delete.Column("TempField1")
            .Column("TempField2")
            .FromTable("Products");
    }

    public override void Down()
    {
        Alter.Table("Users")
            .AddColumn("ObsoleteField").AsString(50).Nullable();

        Alter.Table("Products")
            .AddColumn("TempField1").AsInt32().Nullable()
            .AddColumn("TempField2").AsString(100).Nullable();
    }
}
#endregion RemoveColumns
