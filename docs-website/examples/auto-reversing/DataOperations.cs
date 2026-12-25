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

namespace DocsExamples.AutoReversing.DataOperations;

#region DataOperations
using FluentMigrator;

[Migration(20241201100700)]
public class UpdateSettings : Migration
{
    public override void Up()
    {
        // ❌ Not auto-reversible: Updates and deletes
        Update.Table("Settings").Set(new { Value = "30" }).Where(new { Name = "SessionTimeout" });

        Delete.FromTable("Settings").Row(new { Name = "LegacyLogin" });
    }

    // Must provide explicit Down() method
    public override void Down()
    {
        // Only you know the previous values
        Insert.IntoTable("Settings").Row(new { Name = "LegacyLogin", Value = "false" });

        Update.Table("Settings").Set(new { Value = "20" }).Where(new { Name = "SessionTimeout" });
    }
}
#endregion DataOperations
