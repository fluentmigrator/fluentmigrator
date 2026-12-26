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

namespace DocsExamples.CreateTables.QueryIndexes;

#region QueryIndexes
using FluentMigrator;

[Migration(20241204102200)]
public class CreateOrdersWithIndexes : Migration
{
    public override void Up()
    {
        // Add indexes for frequently queried columns
        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UserId").AsInt32().NotNullable()
            .WithColumn("CreatedAt").AsDateTime().NotNullable()
            .WithColumn("Status").AsString(20).NotNullable();

        // Index for user's orders
        Create.Index("IX_Orders_UserId").OnTable("Orders").OnColumn("UserId");

        // Index for date range queries
        Create.Index("IX_Orders_CreatedAt").OnTable("Orders").OnColumn("CreatedAt");
    }

    public override void Down()
    {
        Delete.Table("Orders");
    }
}
#endregion QueryIndexes
