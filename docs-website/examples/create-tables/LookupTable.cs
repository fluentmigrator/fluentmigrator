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

namespace DocsExamples.CreateTables.LookupTable;

#region LookupTable
using FluentMigrator;

[Migration(20241204102400)]
public class CreateOrderStatuses : Migration
{
    public override void Up()
    {
        Create.Table("OrderStatuses")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("Name").AsString(50).NotNullable().Unique()
            .WithColumn("Description").AsString(255).Nullable()
            .WithColumn("IsActive").AsBoolean().NotNullable().WithDefaultValue(true);

        // Insert lookup values
        Insert.IntoTable("OrderStatuses")
            .Row(new { Id = 1, Name = "Pending", Description = "Order is pending processing" })
            .Row(new { Id = 2, Name = "Processing", Description = "Order is being processed" })
            .Row(new { Id = 3, Name = "Shipped", Description = "Order has been shipped" })
            .Row(new { Id = 4, Name = "Delivered", Description = "Order has been delivered" })
            .Row(new { Id = 5, Name = "Cancelled", Description = "Order has been cancelled" });
    }

    public override void Down()
    {
        Delete.Table("OrderStatuses");
    }
}
#endregion LookupTable
