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

namespace DocsExamples.Data.BulkData;

#region BulkData
using FluentMigrator;

[Migration(202401151008)]
public class BulkDataOperations : Migration
{
    public override void Up()
    {
        // Add only the categories that are missing: some can be there already, because Down() keeps them
        Execute.Sql(@"
            INSERT INTO Categories (Name, IsActive)
            SELECT Name, 1
            FROM (VALUES ('Electronics'), ('Clothing')) AS seed (Name)
            WHERE NOT EXISTS (SELECT 1 FROM Categories c WHERE c.Name = seed.Name)
        ");

        // For complex bulk operations with joins and batch processing, using raw SQL helper (Fluent Migrator 7.0+):
        Update.Table("Products")
            .Set(new
            {
                CategoryId = RawSql.Insert("(SELECT Id FROM Categories WHERE Name = 'Electronics')")
            })
            .Where(new
            {
                CategoryName = "Electronics"
            });

        // Equivalent to:
        // Execute.Sql("UPDATE Products SET CategoryId = (SELECT Id FROM Categories WHERE Name = 'Electronics') WHERE CategoryName = 'Electronics'");
    }

    public override void Down()
    {
        // Keep the categories: products use them now, and their previous CategoryId values are lost.
        // To be able to undo this, copy those values to another table in Up() first
    }
}
#endregion BulkData
