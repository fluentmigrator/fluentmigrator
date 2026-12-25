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

namespace DocsExamples.Data.BasicUpdate;

#region BasicUpdate
using System;
using System.Collections.Generic;

using FluentMigrator;

[Migration(202401151002)]
public class BasicUpdateOperations : Migration
{
    public override void Up()
    {
        // Update all rows using anonymous object
        Update.Table("Users")
            .Set(new { IsActive = true, UpdatedAt = DateTime.Now })
            .AllRows();

        // Update with WHERE condition using anonymous object
        Update.Table("Users")
            .Set(new { IsActive = false })
            .Where(new { Name = "John Doe" });

        // Update using dictionary (useful for dynamic scenarios)
        var updates = new Dictionary<string, object>
        {
            { "IsActive", true },
            { "UpdatedAt", DateTime.Now }
        };

        Update.Table("Users")
            .Set(updates)
            .AllRows();

        // WHERE clause with dictionary
        var criteria = new Dictionary<string, object>
        {
            { "Name", "John Doe" },
            { "Email", "john.doe@example.com" }
        };

        Update.Table("Users")
            .Set(new { IsActive = false })
            .Where(criteria);

        // For complex operations, using raw SQL helper (Fluent Migrator 7.0+):
        Update.Table("Users")
            .Set(new
            {
                LastLoginAt = RawSql.Insert("GETDATE()"),
            })
            .Where(new
            {
                Email = RawSql.Insert("LIKE '%@company.com'")
            });

        // Equivalent to:
        // Execute.Sql("UPDATE Users SET LastLoginAt = GETDATE() WHERE Email LIKE '%@company.com'");
    }

    public override void Down()
    {
        // The previous values are lost. To be able to restore them, copy them to another table in Up() first
    }
}
#endregion BasicUpdate
