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

namespace DocsExamples.Data.BasicDelete;

#region BasicDelete
using FluentMigrator;

[Migration(202401151005)]
public class BasicDeleteOperations : Migration
{
    public override void Up()
    {
        // Delete every row that has this value
        Delete.FromTable("Users")
            .Row(new { Name = "John Doe" });

        // With more than one value, a row must match all of them
        Delete.FromTable("Users")
            .Row(new { IsActive = false, Department = "Sales" });

        // For complex operations, using raw SQL helper (Fluent Migrator 7.0+):
        Delete.FromTable("Users")
            .Row(new
            {
                CreatedAt = RawSql.Insert("< '2020-01-01'")
            });

        // Equivalent to (on PostgreSQL, quote the names):
        // Execute.Sql("DELETE FROM Users WHERE CreatedAt < '2020-01-01'");
    }

    public override void Down()
    {
        // Re-insert deleted data if needed (typically not possible in real scenarios)
        Insert.IntoTable("Users")
            .Row(new
            {
                Name = "John Doe",
                Email = "john.doe@example.com",
                IsActive = true
            });
    }
}
#endregion BasicDelete
