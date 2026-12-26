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

namespace DocsExamples.Configuration.NamedConstraints;

using FluentMigrator;

[Migration(20241210100700)]
public class CreateOrders : AutoReversingMigration
{
    public override void Up()
    {
        #region NamedConstraints
        // Custom primary key name
        Create.Table("Customers")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey("PK_Customers_ID")
            .WithColumn("Name").AsString(100).NotNullable();

        Create.Table("Orders")
            .WithColumn("CustomerId").AsInt32().NotNullable();

        // Custom foreign key name
        Create.ForeignKey("FK_Orders_Customer")
            .FromTable("Orders").ForeignColumn("CustomerId")
            .ToTable("Customers").PrimaryColumn("Id");
        #endregion NamedConstraints
    }
}
