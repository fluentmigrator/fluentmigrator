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

namespace DocsExamples.AutoReversing.ReversalOrderDown;

using FluentMigrator;

[Migration(20241201101000)]
public class CreateOrdersWithDown : Migration
{
    public override void Up()
    {
        // Step 1: Create table
        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("UserId").AsInt32().NotNullable()
            .WithColumn("OrderDate").AsDateTime().NotNullable();

        // Step 2: Create index
        Create.Index("IX_Orders_Date").OnTable("Orders")
            .OnColumn("OrderDate").Ascending();

        // Step 3: Create foreign key
        Create.ForeignKey("FK_Orders_Users")
            .FromTable("Orders").ForeignColumn("UserId")
            .ToTable("Users").PrimaryColumn("Id");
    }

    #region ReversalOrderDown
    public override void Down()
    {
        // Step 3 reversed first: Drop foreign key
        Delete.ForeignKey("FK_Orders_Users").OnTable("Orders");

        // Step 2 reversed: Drop index
        Delete.Index("IX_Orders_Date").OnTable("Orders");

        // Step 1 reversed last: Drop table
        Delete.Table("Orders");
    }
    #endregion ReversalOrderDown
}
