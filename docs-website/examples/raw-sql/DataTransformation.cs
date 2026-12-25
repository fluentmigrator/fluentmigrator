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

namespace DocsExamples.RawSqlHelper.DataTransformation;

using FluentMigrator;

[Migration(1)]
public class DataTransformationMigration : Migration
{
    #region DataTransformation
    public override void Up()
    {
        // Transform existing data using database functions
        Update.Table("Products")
            .Set(new {
                Slug = RawSql.Insert("LOWER(REPLACE(REPLACE(Name, ' ', '-'), '&', 'and'))"),
                UpdatedAt = RawSql.Insert("GETUTCDATE()")
            })
            .Where(new { Slug = RawSql.Insert("IS NULL") });

        // Calculate derived values
        Update.Table("Orders")
            .Set(new {
                TotalAmount = RawSql.Insert("Quantity * UnitPrice"),
                Tax = RawSql.Insert("(Quantity * UnitPrice) * 0.08")
            })
            .Where(new {
                TotalAmount = RawSql.Insert("IS NULL"),
                Status = "Pending"
            });
    }
    #endregion DataTransformation

    public override void Down()
    {
    }
}
