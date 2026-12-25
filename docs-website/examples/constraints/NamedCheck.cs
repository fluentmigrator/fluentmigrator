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

namespace DocsExamples.Constraints.NamedCheck;

#region NamedCheck
using FluentMigrator;

[Migration(20241203100300)]
public class AddSalesQuantityCheck : Migration
{
    public override void Up()
    {
        Create.Check("ck_order_items_quantity")
            .OnTable("order_items").InSchema("sales")
            .Condition("quantity > 0");
    }

    public override void Down()
    {
        Delete.Check("ck_order_items_quantity")
            .FromTable("order_items").InSchema("sales");
    }
}
#endregion NamedCheck
