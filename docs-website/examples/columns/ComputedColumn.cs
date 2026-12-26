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

namespace DocsExamples.Columns.ComputedColumn;

using FluentMigrator;

[Migration(20241209100800)]
public class CreateOrdersWithTotal : Migration
{
    public override void Up()
    {
        #region ComputedColumn
        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Subtotal").AsDecimal(10, 2).NotNullable()
            .WithColumn("Tax").AsDecimal(10, 2).NotNullable()
            .WithColumn("Total").AsDecimal(10, 2).Nullable().Computed("Subtotal + Tax");
        #endregion ComputedColumn
    }

    public override void Down()
    {
        Delete.Table("Orders");
    }
}
