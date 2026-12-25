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

namespace DocsExamples.AutoReversing.CompleteExample;

#region CompleteExample
using FluentMigrator;

[Migration(20241201120000)]
public class CreateOrdersSystem : AutoReversingMigration
{
    public override void Up()
    {
        // Create tables
        Create.Table("Categories")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("Description").AsString(500).Nullable();

        Create.Table("Products")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(200).NotNullable()
            .WithColumn("CategoryId").AsInt32().NotNullable()
            .WithColumn("Price").AsDecimal(10, 2).NotNullable()
            .WithColumn("SKU").AsString(50).NotNullable();

        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UserId").AsInt32().NotNullable()
            .WithColumn("OrderDate").AsDateTime().NotNullable()
            .WithColumn("TotalAmount").AsDecimal(12, 2).NotNullable();

        // Create indexes
        Create.Index("IX_Products_CategoryId").OnTable("Products")
            .OnColumn("CategoryId").Ascending();

        Create.Index("IX_Products_SKU").OnTable("Products")
            .OnColumn("SKU").Ascending()
            .WithOptions().Unique();

        Create.Index("IX_Orders_UserId").OnTable("Orders")
            .OnColumn("UserId").Ascending();

        // Create foreign keys
        Create.ForeignKey("FK_Products_Categories")
            .FromTable("Products").ForeignColumn("CategoryId")
            .ToTable("Categories").PrimaryColumn("Id");

        Create.ForeignKey("FK_Orders_Users")
            .FromTable("Orders").ForeignColumn("UserId")
            .ToTable("Users").PrimaryColumn("Id");
    }

    // No Down() method needed!
    // FluentMigrator will automatically generate the reverse operations
}
#endregion CompleteExample
