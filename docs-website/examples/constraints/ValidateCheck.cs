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

namespace DocsExamples.Constraints.ValidateCheck;

#region ValidateCheck
using FluentMigrator;

[Migration(20241203100500)]
public class AddQuantityCheck : Migration
{
    public override void Up()
    {
        // Applies to new and changed rows only
        Create.Check("ck_order_items_quantity").OnTable("order_items")
            .Condition("quantity > 0").WithNoCheck();
    }

    public override void Down()
    {
        Delete.Check("ck_order_items_quantity").FromTable("order_items");
    }
}

[Migration(20241203100600)]
public class ValidateQuantityCheck : Migration
{
    public override void Up()
    {
        // Correct the existing rows, then validate them
        Update.Table("order_items").Set(new { quantity = 1 }).Where(new { quantity = RawSql.Insert("<= 0") });

        Alter.Check("ck_order_items_quantity").OnTable("order_items").Enabled();
    }

    public override void Down()
    {
        // Leave the rows alone: the previous quantities are lost
    }
}
#endregion ValidateCheck
