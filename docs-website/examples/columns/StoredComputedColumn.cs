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

namespace DocsExamples.Columns.StoredComputedColumn;

using FluentMigrator;

[Migration(20241209100900)]
public class CreateProductsWithSearchName : Migration
{
    public override void Up()
    {
        #region StoredComputedColumn
        Create.Table("Products")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(255).NotNullable()
            .WithColumn("SearchName").AsString(255).Computed("UPPER(\"Name\")", stored: true);
        #endregion StoredComputedColumn
    }

    public override void Down()
    {
        Delete.Table("Products");
    }
}
