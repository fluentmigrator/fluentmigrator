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

namespace DocsExamples.PostgreSql.PartialIndexes;

#region PartialIndexes
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207100600)]
public class AddPartialIndexes : AutoReversingMigration
{
    public override void Up()
    {
        // Index only active users
        Create.Index("IX_Users_Active").OnTable("Users")
            .OnColumn("Email").Ascending()
            .WithOptions().Filter("\"IsActive\" = true");

        // Several conditions
        Create.Index("IX_Orders_LargePending").OnTable("Orders")
            .OnColumn("CreatedAt").Descending()
            .WithOptions().Filter("\"Status\" = 'pending' AND \"Total\" > 1000");
    }
}
#endregion PartialIndexes
