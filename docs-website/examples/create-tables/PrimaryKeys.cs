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

namespace DocsExamples.CreateTables.PrimaryKeys;

#region PrimaryKeys
using FluentMigrator;

[Migration(20241204100800)]
public class CreateTablesWithPrimaryKeys : Migration
{
    public override void Up()
    {
        // Single column primary key with identity
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity();

        // Single column primary key without identity
        Create.Table("Countries")
            .WithColumn("Code").AsString(2).NotNullable().PrimaryKey()
            .WithColumn("Name").AsString(100).NotNullable();

        // Composite primary key (defined separately)
        Create.Table("OrderItems")
            .WithColumn("OrderId").AsInt32().NotNullable()
            .WithColumn("ProductId").AsInt32().NotNullable()
            .WithColumn("Quantity").AsInt32().NotNullable();

        Create.PrimaryKey("PK_OrderItems")
            .OnTable("OrderItems")
            .Columns("OrderId", "ProductId");
    }

    public override void Down()
    {
        Delete.Table("OrderItems");
        Delete.Table("Countries");
        Delete.Table("Users");
    }
}
#endregion PrimaryKeys
