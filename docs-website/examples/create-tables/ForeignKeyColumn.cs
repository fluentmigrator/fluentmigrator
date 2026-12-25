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

namespace DocsExamples.CreateTables.ForeignKeyColumn;

#region ForeignKeyColumn
using FluentMigrator;

[Migration(20241204101300)]
public class CreateOrdersWithForeignKey : Migration
{
    public override void Up()
    {
        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UserId").AsInt32().NotNullable()
                .ForeignKey("FK_Orders_Users", "Users", "Id")
            .WithColumn("Total").AsDecimal(10, 2).NotNullable();
    }

    public override void Down()
    {
        Delete.Table("Orders");
    }
}
#endregion ForeignKeyColumn
