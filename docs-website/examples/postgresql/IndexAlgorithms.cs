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

namespace DocsExamples.PostgreSql.IndexAlgorithms;

#region IndexAlgorithms
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207100500)]
public class AddIndexes : AutoReversingMigration
{
    public override void Up()
    {
        // B-tree index (default, most common)
        Create.Index("IX_Users_Email_Btree").OnTable("Users")
            .OnColumn("Email").Ascending()
            .WithOptions().UsingBTree();

        // Hash index for equality comparisons only
        Create.Index("IX_Users_Status_Hash").OnTable("Users")
            .OnColumn("Status").Ascending()
            .WithOptions().UsingHash();

        // GIN index for JSONB, arrays and full-text search
        Create.Index("IX_Users_JsonData").OnTable("Users")
            .OnColumn("JsonData").Ascending()
            .WithOptions().UsingGin();

        Create.Index("IX_Users_SearchVector").OnTable("Users")
            .OnColumn("SearchVector").Ascending()
            .WithOptions().UsingGin();

        // GiST index for geometric data and ranges
        Create.Index("IX_Locations_Coordinates").OnTable("Locations")
            .OnColumn("Coordinates").Ascending()
            .WithOptions().UsingGist();
    }
}
#endregion IndexAlgorithms
